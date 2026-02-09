namespace ProjekatZastita.Services;

public sealed class FswService : IDisposable
{
    private FileSystemWatcher? _watcher;

    public event Action<string>? FileDetected;

    public bool IsRunning => _watcher is not null;

    public void Start(string directory)
    {
        if (IsRunning) return;

        Directory.CreateDirectory(directory);

        _watcher = new FileSystemWatcher(directory)
        {
            IncludeSubdirectories = false,
            EnableRaisingEvents = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime | NotifyFilters.Size,
        };

        _watcher.Created += OnCreated;
    }

    private void OnCreated(object sender, FileSystemEventArgs e)
    {
        // Fire-and-forget: consumer decides what to do.
        FileDetected?.Invoke(e.FullPath);
    }

    public static async Task WaitForFileReadyAsync(
        string path,
        TimeSpan timeout,
        CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Exception? last = null;

        while (sw.Elapsed < timeout)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists)
                {
                    await Task.Delay(200, ct);
                    continue;
                }

                await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length > 0 || fi.Length == 0)
                {
                    return;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                last = ex;
            }

            await Task.Delay(300, ct);
        }

        throw new TimeoutException($"File not ready within {timeout.TotalSeconds:0.##}s: {path}. {last?.Message}");
    }

    public void Stop()
    {
        if (_watcher is null) return;
        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnCreated;
        _watcher.Dispose();
        _watcher = null;
    }

    public void Dispose() => Stop();
}
