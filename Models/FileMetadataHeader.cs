using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjekatZastita.Models;

public sealed class FileMetadataHeader
{
    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    [JsonPropertyName("fileSizeBytes")]
    public long FileSizeBytes { get; set; }

    [JsonPropertyName("createdDate")]
    public DateTime CreatedDate { get; set; }

    [JsonPropertyName("encryptionAlgorithm")]
    public string EncryptionAlgorithm { get; set; } = string.Empty;

    [JsonPropertyName("hashAlgorithm")]
    public string? HashAlgorithm { get; set; }

    [JsonPropertyName("fileHash")]
    public string? FileHash { get; set; }

    public string ToJson()
        => JsonSerializer.Serialize(this, JsonOptions);

    public static FileMetadataHeader FromJson(string json)
        => JsonSerializer.Deserialize<FileMetadataHeader>(json, JsonOptions)
           ?? throw new InvalidOperationException("Failed to deserialize file metadata header.");

    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };
}
