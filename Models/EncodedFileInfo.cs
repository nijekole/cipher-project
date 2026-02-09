namespace ProjekatZastita.Models;

public sealed class EncodedFileInfo
{
    public required FileMetadataHeader Header { get; init; }
    public required string EncodedFilePath { get; init; }
}
