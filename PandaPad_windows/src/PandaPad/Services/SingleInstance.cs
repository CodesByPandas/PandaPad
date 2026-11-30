namespace PandaPad.Services;

/// <summary>
/// Keeps PandaPad to one running copy. Starting it again (Start menu, shortcut)
/// signals the running copy to show its window, then the new copy exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\CodesByPandas.PandaPad";
    private const string ShowEventName = @"Local\CodesByPandas.PandaPad.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private readonly RegisteredWaitHandle? _wait;

    public bool IsFirst { get; }

    public SingleInstance(Action onShowRequested)
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsFirst = createdNew;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

        if (IsFirst)
        {
            _wait = ThreadPool.RegisterWaitForSingleObject(
                _showEvent, (_, _) => onShowRequested(), null, Timeout.Infinite, executeOnlyOnce: false);
        }
        else
        {
            _showEvent.Set();
        }
    }

    public void Dispose()
    {
        _wait?.Unregister(null);
        _showEvent.Dispose();
        if (IsFirst) _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
