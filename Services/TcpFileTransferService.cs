using System.Net;
using System.Net.Sockets;
using ProjekatZastita.Models;
using ProjekatZastita.Services.Crypto;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace ProjekatZastita.Services;

public sealed class TcpFileTransferService : IDisposable
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private string _sharedKey;

    public event Action<string>? Status;
    public event Action<string>? FileReceived;
    public event Action<string, byte[]>? FileReceivedWithHash;

    public bool IsListening => _listener is not null;

    public TcpFileTransferService(string sharedKey)
    {
        _sharedKey = sharedKey ?? string.Empty;
    }

    public void SetSharedKey(string sharedKey)
    {
        if (string.IsNullOrWhiteSpace(sharedKey))
            throw new ArgumentException("Shared key cannot be empty", nameof(sharedKey));

        _sharedKey = sharedKey;
        Status?.Invoke($"Shared key updated (length: {sharedKey.Length})");
    }

    public Task StartListeningAsync(int port, string receivedDirectory, CancellationToken ct = default)
    {
        if (IsListening) return Task.CompletedTask;

        Directory.CreateDirectory(receivedDirectory);

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();

        Status?.Invoke($"TCP listen on 0.0.0.0:{port}");

        _ = Task.Run(async () => await AcceptLoopAsync(receivedDirectory, _cts.Token));
        return Task.CompletedTask;
    }

    public void StopListening()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listener = null;
        _cts?.Dispose();
        _cts = null;
        Status?.Invoke("TCP listener stopped");
    }

    private async Task AcceptLoopAsync(string receivedDirectory, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener is not null)
        {
            TcpClient? client = null;
            try
            {
                client = await _listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(async () => await HandleClientAsync(client, receivedDirectory, ct), ct);
            }
            catch (OperationCanceledException)
            {
                client?.Dispose();
                break;
            }
            catch (Exception ex)
            {
                client?.Dispose();
                Status?.Invoke($"TCP accept error: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(
        TcpClient client,
        string receivedDirectory,
        CancellationToken ct)
    {
        using var _ = client;
        await using var stream = client.GetStream();

        string? fileName = null;
        string? outPath = null;

        try
        {
            // TCP protocol:
            // [int32 headerJsonLen][headerJson UTF8]
            // [encryptedData bytes] (length = metadata.fileSizeBytes)
            // Response: [int32 responseJsonLen][responseJson]

            var lenBuf = new byte[4];
            await stream.ReadExactlyAsync(lenBuf, ct);
            var headerLen = BitConverter.ToInt32(lenBuf, 0);
            if (headerLen <= 0 || headerLen > 4 * 1024 * 1024) throw new InvalidOperationException("Invalid header length");

            var headerBytes = new byte[headerLen];
            await stream.ReadExactlyAsync(headerBytes, ct);
            var headerJson = Encoding.UTF8.GetString(headerBytes);

            using var doc = JsonDocument.Parse(headerJson);
            if (!doc.RootElement.TryGetProperty("metadata", out var meta))
                throw new InvalidOperationException("Missing metadata");

            var header = JsonSerializer.Deserialize<FileMetadataHeader>(meta.GetRawText(), FileMetadataHeader.JsonOptions)
                         ?? throw new InvalidOperationException("Invalid metadata");

            fileName = Path.GetFileName(header.FileName);
            long originalPlaintextSize = header.FileSizeBytes; // ALWAYS original plaintext size

            // Calculate expected encrypted size
            int encryptedBlocks = (int)((originalPlaintextSize + 15) / 16);
            int encryptedDataLength = encryptedBlocks * 16;

            // crypto-project-api sends .enc file which has its own header!
            // Format: [4 bytes length][.enc metadata JSON][encrypted blocks]
            // We need to SKIP .enc header and read ONLY encrypted blocks

            // Try to detect if data starts with .enc header (4 bytes length)
            var firstBytes = new byte[4];
            int firstRead = await stream.ReadAsync(firstBytes, ct);

            byte[] encryptedPayload;

            if (firstRead == 4)
            {
                int possibleHeaderLen = BitConverter.ToInt32(firstBytes, 0);

                // If it looks like a valid .enc header length (reasonable size)
                if (possibleHeaderLen > 0 && possibleHeaderLen < 10000)
                {
                    Status?.Invoke($"Detected .enc file format, skipping internal header ({possibleHeaderLen} bytes)...");

                    // Skip .enc metadata JSON
                    var headerBuffer = new byte[possibleHeaderLen];
                    await stream.ReadExactlyAsync(headerBuffer, ct);

                    // Now read encrypted blocks
                    encryptedPayload = new byte[encryptedDataLength];
                    await stream.ReadExactlyAsync(encryptedPayload, ct);
                }
                else
                {
                    // Not a valid header, treat first 4 bytes as encrypted data
                    Status?.Invoke("Raw encrypted data (no .enc header)");
                    encryptedPayload = new byte[encryptedDataLength];
                    Array.Copy(firstBytes, encryptedPayload, 4);
                    await stream.ReadExactlyAsync(encryptedPayload, 4, encryptedDataLength - 4, ct);
                }
            }
            else
            {
                throw new InvalidOperationException("Failed to read encrypted data from stream");
            }

            Status?.Invoke($"Received: {fileName} ({encryptedPayload.Length} bytes encrypted, {originalPlaintextSize} bytes original) | decrypting...");

            // Colleague sends ONLY encrypted payload (raw cipher blocks)
            // Decrypt it using shared key
            byte[] decryptedData;
            string computedHash;

            try
            {
                // Extract algorithm from metadata - USE EXACTLY what sender specified!
                var algo = header.EncryptionAlgorithm?.ToUpperInvariant() ?? "LEA-128-PCBC";

                Status?.Invoke($"Decrypting with algorithm: {algo}");
                Status?.Invoke($"Using shared key (first 4 chars): {_sharedKey.Substring(0, Math.Min(4, _sharedKey.Length))}***");

                // Create cipher EXACTLY as specified in metadata
                ICipher cipher;

                if (algo.Contains("FOURSQUARE"))
                {
                    // Foursquare uses plain cipher (NO PCBC mode!)
                    Status?.Invoke("Creating Foursquare cipher (plain, no PCBC)...");
                    cipher = new FoursquareCipher(_sharedKey);
                }
                else if (algo == "LEA-128-PCBC")
                {
                    // Explicitly PCBC mode
                    cipher = new PcbcModeCipher(new LeaCipher(_sharedKey), _sharedKey);
                }
                else if (algo == "LEA-128" || algo == "LEA")
                {
                    // Plain LEA without PCBC (crypto-project-api default)
                    cipher = new LeaCipher(_sharedKey);
                    Status?.Invoke("Using plain LEA-128 (NO PCBC mode)");
                }
                else if (algo.Contains("LEA") && algo.Contains("PCBC"))
                {
                    // Any LEA variant with PCBC
                    cipher = new PcbcModeCipher(new LeaCipher(_sharedKey), _sharedKey);
                }
                else if (algo.Contains("LEA"))
                {
                    // Any other LEA variant - assume no PCBC
                    cipher = new LeaCipher(_sharedKey);
                }
                else
                {
                    // Unknown algorithm - default to LEA-128-PCBC
                    Status?.Invoke($"WARNING: Unknown algorithm '{algo}', defaulting to LEA-128-PCBC");
                    cipher = new PcbcModeCipher(new LeaCipher(_sharedKey), _sharedKey);
                }

                // IMPORTANT: Reset PCBC state before processing new file
                if (cipher is PcbcModeCipher pcbc)
                {
                    pcbc.ResetState();
                    Status?.Invoke("PCBC state reset");
                }

                // Decrypt blocks
                using var encStream = new MemoryStream(encryptedPayload);
                using var decStream = new MemoryStream();

                var block = new byte[16];
                int blockNum = 0;
                while (true)
                {
                    var read = await encStream.ReadAsync(block, ct);
                    if (read == 0) break;
                    if (read != 16) throw new InvalidOperationException("Invalid encrypted block size");

                    var decBlock = cipher.DecryptBlock(block);
                    await decStream.WriteAsync(decBlock, ct);

                    blockNum++;
                    if (blockNum == 1)
                    {
                        // Log first decrypted block for debugging
                        Status?.Invoke($"First decrypted block (hex): {Convert.ToHexString(decBlock.Take(8).ToArray())}...");
                    }
                }

                Status?.Invoke($"Decrypted {blockNum} block(s)");

                decryptedData = decStream.ToArray();

                Status?.Invoke($"Total decrypted bytes (before trim): {decryptedData.Length}");
                Status?.Invoke($"Original plaintext size: {originalPlaintextSize}");

                // Trim to original size (remove zero padding)
                if (decryptedData.Length > originalPlaintextSize)
                {
                    var trimmed = new byte[originalPlaintextSize];
                    Array.Copy(decryptedData, trimmed, originalPlaintextSize);
                    decryptedData = trimmed;
                    Status?.Invoke($"Trimmed to {decryptedData.Length} bytes");
                }

                // DEBUG: Show decrypted content
                if (decryptedData.Length <= 100)
                {
                    // If small enough, show as text
                    try
                    {
                        var textContent = System.Text.Encoding.UTF8.GetString(decryptedData);
                        Status?.Invoke($"Decrypted content (text): {textContent}");
                    }
                    catch
                    {
                        Status?.Invoke($"Decrypted content (hex): {Convert.ToHexString(decryptedData)}");
                    }
                }
                else
                {
                    Status?.Invoke($"Decrypted content (first 32 bytes hex): {Convert.ToHexString(decryptedData.Take(32).ToArray())}");
                }

                // Compute hash of decrypted data
                using var sha = SHA256.Create();
                var hashBytes = sha.ComputeHash(decryptedData);
                computedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

                Status?.Invoke($"Computed hash: {computedHash}");
                Status?.Invoke($"Expected hash: {header.FileHash}");

                // Verify hash
                if (!string.IsNullOrEmpty(header.FileHash) &&
                    !computedHash.Equals(header.FileHash, StringComparison.OrdinalIgnoreCase))
                {
                    Status?.Invoke("WARNING: Hash mismatch!");

                    var failResponse = new TcpTransferAck
                    {
                        Success = false,
                        Hash = computedHash,
                        Message = "Hash mismatch - file corrupted or wrong key"
                    };

                    await WriteAckAsync(stream, failResponse, ct);
                    return;
                }

                // Hash matches - save decrypted file
                outPath = Path.Combine(receivedDirectory, fileName);
                Directory.CreateDirectory(receivedDirectory);
                await File.WriteAllBytesAsync(outPath, decryptedData, ct);

                Status?.Invoke($"TCP file saved: {outPath}");

                FileReceived?.Invoke(outPath);
                FileReceivedWithHash?.Invoke(outPath, hashBytes);

                // Send success response to sender
                var response = new TcpTransferAck
                {
                    Success = true,
                    Hash = computedHash,
                    Message = "File received and verified successfully"
                };

                await WriteAckAsync(stream, response, ct);
                Status?.Invoke($"Saved: {outPath}");
            }
            catch (Exception ex)
            {
                Status?.Invoke($"Decryption error: {ex.Message}");
                
                var errorResponse = new TcpTransferAck
                {
                    Success = false,
                    Hash = null,
                    Message = $"Decryption failed: {ex.Message}"
                };

                await WriteAckAsync(stream, errorResponse, ct);
            }
        }
        catch (OperationCanceledException)
        {
            Status?.Invoke("TCP receive canceled");
        }
        catch (Exception ex)
        {
            var fileTag = fileName is null ? "" : $" ({fileName})";
            Status?.Invoke($"TCP receive error{fileTag}: {ex.Message}");
        }
    }

    public async Task SendFileAsync(string host, int port, string filePath, CancellationToken ct = default)
        => await SendFileAsync(host, port, filePath, expectedPlaintextSha256: null, ct);

    public async Task SendFileAsync(
        string host,
        int port,
        string filePath,
        byte[]? expectedPlaintextSha256,
        CancellationToken ct = default)
    {
        var fi = new FileInfo(filePath);
        if (!fi.Exists) throw new FileNotFoundException("File to send not found.", filePath);

        // Check if this is a .pze file or plaintext file
        bool isPzeFile = filePath.EndsWith(".pze", StringComparison.OrdinalIgnoreCase);
        
        byte[] expectedPlainHash;
        FileMetadataHeader header;
        byte[] encryptedPayload;
        long originalFileSize;

        if (isPzeFile)
        {
            // Read .pze file: parse header and extract encrypted payload
            var (pzeHeader, payloadStream) = await new FileHeaderService().OpenAndReadHeaderAsync(filePath, ct);
            await using (payloadStream)
            {
                using var ms = new MemoryStream();
                await payloadStream.CopyToAsync(ms, ct);
                encryptedPayload = ms.ToArray();
            }
            
            header = pzeHeader;
            originalFileSize = pzeHeader.FileSizeBytes;

            // Backward compatibility: Convert old algorithm names to new standard
            if (header.EncryptionAlgorithm == "LEA-PCBC")
            {
                header.EncryptionAlgorithm = "LEA-128-PCBC";
                Status?.Invoke("Converting old algorithm name: LEA-PCBC → LEA-128-PCBC");
            }

            Status?.Invoke($"Loaded .pze file: {header.FileName}, original size: {originalFileSize}, encrypted size: {encryptedPayload.Length}");
            Status?.Invoke($"Algorithm from .pze: {header.EncryptionAlgorithm}");
            Status?.Invoke($"Hash from .pze: {pzeHeader.FileHash}");

            if (encryptedPayload.Length >= 8)
            {
                Status?.Invoke($"First encrypted bytes (hex): {Convert.ToHexString(encryptedPayload.Take(8).ToArray())}...");
            }

            // Use hash from .pze metadata
            if (!string.IsNullOrEmpty(pzeHeader.FileHash))
            {
                expectedPlainHash = Convert.FromHexString(pzeHeader.FileHash);
            }
            else if (expectedPlaintextSha256 != null)
            {
                expectedPlainHash = expectedPlaintextSha256;
            }
            else
            {
                throw new InvalidOperationException("No hash available for .pze file");
            }
        }
        else
        {
            // Plaintext file - need to encrypt it first
            if (string.IsNullOrEmpty(_sharedKey))
                throw new InvalidOperationException("Shared key not set");

            originalFileSize = fi.Length; // Plaintext size
            
            // Compute hash of plaintext
            expectedPlainHash = expectedPlaintextSha256 ?? await CryptoPipeline.ComputeSha256Async(filePath, ct);

            // Create cipher and encrypt
            var cipher = new PcbcModeCipher(new LeaCipher(_sharedKey), _sharedKey);
            
            // IMPORTANT: Reset state before encrypting new file
            cipher.ResetState();
            
            await using var input = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var encryptedStream = new MemoryStream();
            
            var block = new byte[16];
            while (true)
            {
                var read = await input.ReadAsync(block, ct);
                if (read == 16)
                {
                    var enc = cipher.EncryptBlock(block);
                    await encryptedStream.WriteAsync(enc, ct);
                    continue;
                }

                if (read == 0)
                    break;

                // Final partial block: zero padding
                var final = new byte[16];
                Array.Copy(block, final, read);
                var encFinal = cipher.EncryptBlock(final);
                await encryptedStream.WriteAsync(encFinal, ct);
                break;
            }
            
            encryptedPayload = encryptedStream.ToArray();
            
            Status?.Invoke($"Encrypted plaintext file: {fi.Name}, original: {originalFileSize}, encrypted: {encryptedPayload.Length}");
            
            // Create header for plaintext file
            header = new FileMetadataHeader
            {
                FileName = fi.Name,
                FileSizeBytes = originalFileSize,
                CreatedDate = fi.CreationTime,
                EncryptionAlgorithm = "LEA-128-PCBC",  // Match crypto-project-api naming
                HashAlgorithm = "SHA256",
                FileHash = Convert.ToHexString(expectedPlainHash).ToLowerInvariant()
            };
        }

        using var client = new TcpClient();
        await client.ConnectAsync(host, port, ct);

        await using var net = client.GetStream();

        // Send metadata - fileSizeBytes MUST be original plaintext size (for trimming after decrypt)
        // The encrypted payload length is implicit (read until stream ends)
        var networkMeta = new
        {
            fileName = header.FileName,
            fileSizeBytes = originalFileSize,  // ORIGINAL plaintext size (for trimming padding)
            createdDate = header.CreatedDate,
            encryptionAlgorithm = header.EncryptionAlgorithm,
            hashAlgorithm = header.HashAlgorithm,
            fileHash = Convert.ToHexString(expectedPlainHash).ToLowerInvariant()
        };

        var headerRequest = new
        {
            metadata = networkMeta,
            encryptedData = Array.Empty<byte>(),
            senderName = Environment.UserName
        };

        var headerJson = JsonSerializer.Serialize(headerRequest);
        var headerBytes = Encoding.UTF8.GetBytes(headerJson);
        
        await net.WriteAsync(BitConverter.GetBytes(headerBytes.Length), ct);
        await net.WriteAsync(headerBytes, ct);

        // Send ONLY encrypted payload
        await net.WriteAsync(encryptedPayload, ct);
        await net.FlushAsync(ct);

        // Read ACK response (JSON)
        var ack = await ReadAckAsync(net, ct);
        Status?.Invoke($"TCP ACK: success={ack.Success} hash={ack.Hash} msg={ack.Message}");

        Status?.Invoke($"Sent: {fi.Name} ({encryptedPayload.Length} bytes encrypted) to {host}:{port}");
    }

    private static async Task WriteAckAsync(NetworkStream stream, TcpTransferAck ack, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(ack);
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        await stream.WriteAsync(BitConverter.GetBytes(bytes.Length), ct);
        await stream.WriteAsync(bytes, ct);
    }

    private static async Task<TcpTransferAck> ReadAckAsync(NetworkStream stream, CancellationToken ct)
    {
        var lenBuf = new byte[4];
        await stream.ReadExactlyAsync(lenBuf, ct);
        var len = BitConverter.ToInt32(lenBuf, 0);
        if (len <= 0 || len > 1024 * 1024) throw new InvalidOperationException("Invalid ACK length");
        var buf = new byte[len];
        await stream.ReadExactlyAsync(buf, ct);
        var json = System.Text.Encoding.UTF8.GetString(buf);
        return System.Text.Json.JsonSerializer.Deserialize<TcpTransferAck>(json)
               ?? throw new InvalidOperationException("Invalid ACK payload");
    }

    private static async Task CopyExactlyAsync(Stream input, Stream output, long bytes, CancellationToken ct)
    {
        var buffer = new byte[81920];
        long remaining = bytes;
        while (remaining > 0)
        {
            var toRead = (int)Math.Min(buffer.Length, remaining);
            var read = await input.ReadAsync(buffer.AsMemory(0, toRead), ct);
            if (read <= 0) throw new EndOfStreamException();
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            remaining -= read;
        }
    }

    private static async Task<byte[]> CopyExactlyAndHashSha256Async(Stream input, Stream output, long bytes, CancellationToken ct)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var buffer = new byte[81920];
        long remaining = bytes;
        while (remaining > 0)
        {
            var toRead = (int)Math.Min(buffer.Length, remaining);
            var read = await input.ReadAsync(buffer.AsMemory(0, toRead), ct);
            if (read <= 0) throw new EndOfStreamException();

            sha.TransformBlock(buffer, 0, read, null, 0);
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            remaining -= read;
        }

        sha.TransformFinalBlock([], 0, 0);
        return sha.Hash ?? throw new InvalidOperationException("SHA256 failed");
    }

    public void Dispose() => StopListening();
}

public sealed class TcpTransferAck
{
    [System.Text.Json.Serialization.JsonPropertyName("success")]
    public bool Success { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("hash")]
    public string? Hash { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("message")]
    public string? Message { get; set; }
}
