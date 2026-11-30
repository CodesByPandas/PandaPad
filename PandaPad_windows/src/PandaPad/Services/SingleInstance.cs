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

    /// <param name="waitForPrevious">
    /// How long to wait for a running copy to close before giving way to it. Used right after an
    /// update, when the old version is still closing while the new one starts.
    /// </param>
    public SingleInstance(Action onShowRequested, TimeSpan waitForPrevious = default)
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsFirst = createdNew;
        if (!IsFirst && waitForPrevious > TimeSpan.Zero)
        {
            try
            {
                IsFirst = _mutex.WaitOne(waitForPrevious);
            }
            catch (AbandonedMutexException)
            {
                // The old copy ended without letting go: the mutex is ours now.
                IsFirst = true;
            }
        }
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
