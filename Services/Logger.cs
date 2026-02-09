using System.Collections.Concurrent;

namespace ProjekatZastita.Services;

public sealed class Logger : IDisposable
{
    private readonly BlockingCollection<string> _queue = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _writerTask;

    public event Action<string>? LineLogged;

    public string LogFilePath { get; }

    public Logger(string logFilePath)
    {
        LogFilePath = logFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);

        _writerTask = Task.Run(async () => await WriterLoopAsync(_cts.Token));
    }

    public void Info(string message) => Enqueue("INFO", message);
    public void Warn(string message) => Enqueue("WARN", message);
    public void Error(string message) => Enqueue("ERROR", message);
    public void Error(Exception ex, string message) => Enqueue("ERROR", $"{message} | {ex.GetType().Name}: {ex.Message}");

    private void Enqueue(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
        if (!_queue.IsAddingCompleted)
        {
            _queue.Add(line);
        }
        LineLogged?.Invoke(line);
    }

    private async Task WriterLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            string line;
            try
            {
                line = _queue.Take(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await File.AppendAllTextAsync(LogFilePath, line + Environment.NewLine, ct);
            }
            catch
            {
                // ignore logging failures
            }
        }

        while (_queue.TryTake(out var remaining))
        {
            try
            {
                File.AppendAllText(LogFilePath, remaining + Environment.NewLine);
            }
            catch
            {
                // ignore
            }
        }
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _cts.Cancel();
        try { _writerTask.Wait(TimeSpan.FromSeconds(2)); } catch { }
        _cts.Dispose();
        _queue.Dispose();
    }
}
