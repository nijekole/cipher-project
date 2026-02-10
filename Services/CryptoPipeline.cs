using System.Security.Cryptography;
using ProjekatZastita.Models;
using ProjekatZastita.Services.Crypto;

namespace ProjekatZastita.Services;

public sealed class CryptoPipeline
{
    private readonly FileHeaderService _headerService;

    public CryptoPipeline(FileHeaderService headerService)
    {
        _headerService = headerService;
    }

    public async Task<EncodedFileInfo> EncodeFileAsync(
        string inputPath,
        string outputDirectory,
        string appliedCipher,
        string hashAlgorithm,
        string keyMaterial,
        CancellationToken ct = default)
    {
        var fi = new FileInfo(inputPath);
        if (!fi.Exists) throw new FileNotFoundException("Input file not found.", inputPath);

        var header = new FileMetadataHeader
        {
            FileName = fi.Name,
            FileSizeBytes = fi.Length,
            CreatedDate = fi.CreationTime,
            EncryptionAlgorithm = appliedCipher,
            HashAlgorithm = hashAlgorithm,
            FileHash = Convert.ToHexString(await ComputeSha256Async(inputPath, ct)).ToLowerInvariant()
        };

        var outputPath = Path.Combine(outputDirectory, fi.Name + ".pze");

        await using var input = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read);

        var cipher = CreateCipher(appliedCipher, keyMaterial);
        if (cipher is PcbcModeCipher pcbcEnc)
            pcbcEnc.ResetState();
        await using var payloadStream = new MemoryStream();
        await EncryptStreamZeroPadAsync(input, payloadStream, cipher, ct);
        payloadStream.Position = 0;

        await _headerService.WriteHeaderAndPayloadAsync(outputPath, header, payloadStream, ct);

        return new EncodedFileInfo { Header = header, EncodedFilePath = outputPath };
    }

    public async Task<string> DecodeFileAsync(
        string encodedFilePath,
        string outputDirectory,
        string keyMaterial,
        CancellationToken ct = default)
    {
        var (header, payloadStream) = await _headerService.OpenAndReadHeaderAsync(encodedFilePath, ct);

        await using (payloadStream)
        {
            var outPath = Path.Combine(outputDirectory, header.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);

            await using var output = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None);

            var cipher = CreateCipher(header.EncryptionAlgorithm, keyMaterial);
            if (cipher is PcbcModeCipher pcbcDec)
                pcbcDec.ResetState();
            await DecryptStreamZeroPadAsync(payloadStream, output, cipher, header.FileSizeBytes, ct);
            return outPath;
        }
    }

    private static ICipher CreateCipher(string appliedCipher, string keyMaterial)
    {
        // keyMaterial == SHARED_KEY (identical mechanism as colleague for compatibility)
        var upperCipher = appliedCipher.ToUpperInvariant();

        // Foursquare uses plain cipher (NO PCBC)
        if (upperCipher == "FOURSQUARE")
            return new FoursquareCipher(keyMaterial);

        // LEA with PCBC mode
        if (upperCipher.Contains("LEA") && upperCipher.Contains("PCBC"))
            return new PcbcModeCipher(new LeaCipher(keyMaterial), keyMaterial);

        // Plain LEA (no PCBC)
        if (upperCipher == "LEA-128" || upperCipher == "LEA")
            return new LeaCipher(keyMaterial);

        // Default: LEA-128-PCBC
        return new PcbcModeCipher(new LeaCipher(keyMaterial), keyMaterial);
    }

    private static async Task EncryptStreamZeroPadAsync(Stream input, Stream output, ICipher cipher, CancellationToken ct)
    {
        // Reset PCBC state before encrypting a new file
        if (cipher is PcbcModeCipher pcbc)
            pcbc.ResetState();
        
        var block = new byte[16];
        while (true)
        {
            var read = await input.ReadAsync(block, ct);
            if (read == 16)
            {
                var enc = cipher.EncryptBlock(block);
                await output.WriteAsync(enc, ct);
                continue;
            }

            if (read == 0)
                break;

            // final partial block: zero padding (same as colleague)
            var final = new byte[16];
            Array.Copy(block, final, read);
            var encFinal = cipher.EncryptBlock(final);
            await output.WriteAsync(encFinal, ct);
            break;
        }
    }

    private static async Task DecryptStreamZeroPadAsync(
        Stream input,
        Stream output,
        ICipher cipher,
        long originalSizeBytes,
        CancellationToken ct)
    {
        if (originalSizeBytes < 0) throw new InvalidOperationException("Invalid original size.");

        // Reset PCBC state before decrypting a new file
        if (cipher is PcbcModeCipher pcbc)
            pcbc.ResetState();

        var block = new byte[16];
        long remaining = originalSizeBytes;
        long totalWritten = 0;

        while (remaining > 0)
        {
            var read = await ReadExactlyOrEofAsync(input, block, ct);
            if (read == 0) throw new EndOfStreamException($"EOF while {remaining} bytes remain to decrypt.");
            if (read != 16) throw new InvalidOperationException($"Invalid ciphertext block size: {read} (expected 16).");

            var plain = cipher.DecryptBlock(block);
            var toWrite = (int)Math.Min(16, remaining);
            await output.WriteAsync(plain.AsMemory(0, toWrite), ct);
            remaining -= toWrite;
            totalWritten += toWrite;
        }

        if (totalWritten != originalSizeBytes)
            throw new InvalidOperationException($"Decrypted size mismatch: wrote {totalWritten}, expected {originalSizeBytes}");
    }

    private static async Task<int> ReadExactlyOrEofAsync(Stream s, byte[] buffer, CancellationToken ct)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await s.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct);
            if (read == 0) return total;
            total += read;
        }
        return total;
    }

    public static async Task<byte[]> ComputeSha256Async(string filePath, CancellationToken ct = default)
    {
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return await SHA256.HashDataAsync(fs, ct);
    }

    public static string ToHex(byte[] bytes)
        => Convert.ToHexString(bytes);
}
