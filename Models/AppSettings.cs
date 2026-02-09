namespace ProjekatZastita.Models;

public sealed class AppSettings
{
    public string TargetDirectory { get; set; } = string.Empty;
    public string EncodedDirectory { get; set; } = string.Empty;
    public string ReceivedDirectory { get; set; } = string.Empty;

    public int TcpPort { get; set; } = 9000;
    public string TcpHost { get; set; } = "127.0.0.1";

    public string DefaultCipher { get; set; } = "LEA-128-PCBC";
    public string DefaultHash { get; set; } = "SHA-256";

    public static AppSettings CreateDefault(string baseDir)
    {
        var target = Path.Combine(baseDir, "Target");
        var encoded = Path.Combine(baseDir, "Encoded");
        var received = Path.Combine(baseDir, "Received");

        Directory.CreateDirectory(target);
        Directory.CreateDirectory(encoded);
        Directory.CreateDirectory(received);

        return new AppSettings
        {
            TargetDirectory = target,
            EncodedDirectory = encoded,
            ReceivedDirectory = received
        };
    }
}
