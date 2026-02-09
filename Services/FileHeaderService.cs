using System.Text;
using ProjekatZastita.Models;

namespace ProjekatZastita.Services;

public sealed class FileHeaderService
{
    private const string Magic = "PZ1";

    public async Task WriteHeaderAndPayloadAsync(
        string outputPath,
        FileMetadataHeader header,
        Stream payload,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        var headerJson = header.ToJson();
        var headerBytes = Encoding.UTF8.GetBytes(headerJson);

        await using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        // Compatible with colleague: [int32 headerLen][headerJson][payload]
        await fs.WriteAsync(BitConverter.GetBytes(headerBytes.Length), ct);
        await fs.WriteAsync(headerBytes, ct);

        await payload.CopyToAsync(fs, ct);
    }

    public async Task<(FileMetadataHeader Header, Stream PayloadStream)> OpenAndReadHeaderAsync(
        string encodedFilePath,
        CancellationToken ct = default)
    {
        var fs = new FileStream(encodedFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        // Accept both formats:
        // - new/colleague: [int32 headerLen][json][payload]
        // - legacy: ["PZ1"][int32 headerLen][json][payload]
        var first4 = new byte[4];
        await fs.ReadExactlyAsync(first4, ct);

        int headerLen;
        if (first4[0] == (byte)'P' && first4[1] == (byte)'Z' && first4[2] == (byte)'1')
        {
            // legacy: we already read 3 bytes of magic + 1 byte of length prefix, so read remaining 3 bytes
            var lenBytes = new byte[4];
            lenBytes[0] = first4[3];
            await fs.ReadExactlyAsync(lenBytes.AsMemory(1, 3), ct);
            headerLen = BitConverter.ToInt32(lenBytes, 0);
        }
        else
        {
            headerLen = BitConverter.ToInt32(first4, 0);
        }

        if (headerLen <= 0 || headerLen > 1024 * 1024)
        {
            fs.Dispose();
            throw new InvalidOperationException("Invalid header length.");
        }

        var headerBytes = new byte[headerLen];
        await fs.ReadExactlyAsync(headerBytes, ct);

        var json = Encoding.UTF8.GetString(headerBytes);
        var header = FileMetadataHeader.FromJson(json);

        if (!string.IsNullOrEmpty(header.EncryptionAlgorithm))
        {
            header.EncryptionAlgorithm = header.EncryptionAlgorithm switch
            {
                "LEA-PCBC" => "LEA-128-PCBC",
                _ => header.EncryptionAlgorithm
            };
        }

        // payload is the remaining stream starting at current position
        return (header, fs);
    }
}
