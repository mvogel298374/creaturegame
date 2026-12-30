namespace creaturegame.Web.Battle;

/// <summary>A prompt asked again until an action closes it: the shop, the PC (<c>ARCHITECTURE.md</c> §2.7).</summary>
internal sealed class RepeatingPrompt<TAction>(Func<TAction, bool> closes, Action onClosed)
{
    private readonly object _lock = new();
    private readonly Queue<TAction> _backlog = new();
    private TaskCompletionSource<TAction>? _pending;
    private bool _open;

    public async Task<TAction> AskAsync()
    {
        TaskCompletionSource<TAction> pending;
        lock (_lock)
        {
            _open = true;
            if (_backlog.TryDequeue(out var queued))
            {
                CloseIfDone(queued);
                return queued;
            }
            pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending = pending;
        }

        var action = await pending.Task; // throws OperationCanceledException if Cancel() ran
        lock (_lock)
        {
            _pending = null;
            CloseIfDone(action);
        }
        return action;
    }

    public void Answer(TAction action)
    {
        lock (_lock)
        {
            // Fails when the last answer completed it but the run hasn't resumed yet.
            if (_pending is { } pending && pending.TrySetResult(action))
                return;
            if (_open)
                _backlog.Enqueue(action);
        }
    }

    public void Cancel()
    {
        lock (_lock)
        {
            _pending?.TrySetCanceled();
            _open = false;
            _backlog.Clear();
        }
    }

    // Clears the backlog too, so a stray click never reaches the next visit. Caller holds _lock.
    private void CloseIfDone(TAction action)
    {
        if (!closes(action))
            return;
        _open = false;
        _backlog.Clear();
        onClosed();
    }
}
