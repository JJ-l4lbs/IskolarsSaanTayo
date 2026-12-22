namespace IskolarsSaanTayo.Web.Services.UI;

public sealed class ToastService : IToastService, IDisposable
{
    private const int MaximumToastCount = 4;
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromMilliseconds(3500);

    private readonly object _gate = new();
    private readonly List<ActiveToast> _activeToasts = [];
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private bool _disposed;

    public ToastService()
        : this(static (duration, cancellationToken) => Task.Delay(duration, cancellationToken))
    {
    }

    public ToastService(Func<TimeSpan, CancellationToken, Task> delayAsync)
    {
        ArgumentNullException.ThrowIfNull(delayAsync);
        _delayAsync = delayAsync;
    }

    public IReadOnlyList<ToastMessage> Toasts
    {
        get
        {
            lock (_gate)
            {
                return _activeToasts.Select(static toast => toast.Message).ToArray();
            }
        }
    }

    public event Action? OnChange;

    public void Show(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        ActiveToast? evictedToast = null;
        ActiveToast toast;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            if (_activeToasts.Count == MaximumToastCount)
            {
                evictedToast = _activeToasts[0];
                _activeToasts.RemoveAt(0);
            }

            toast = new ActiveToast(
                new ToastMessage(Guid.NewGuid(), message.Trim(), level, DateTimeOffset.UtcNow),
                new CancellationTokenSource());
            _activeToasts.Add(toast);
        }

        CancelAndDispose(evictedToast);
        OnChange?.Invoke();
        _ = AutoDismissAsync(toast, duration ?? DefaultDuration);
    }

    public void ShowSuccess(string message, TimeSpan? duration = null) =>
        Show(message, ToastLevel.Success, duration);

    public void ShowError(string message, TimeSpan? duration = null) =>
        Show(message, ToastLevel.Error, duration);

    public void ShowWarning(string message, TimeSpan? duration = null) =>
        Show(message, ToastLevel.Warning, duration);

    public void Dismiss(Guid id)
    {
        ActiveToast? toast;
        lock (_gate)
        {
            int index = _activeToasts.FindIndex(item => item.Message.Id == id);
            if (index < 0)
            {
                return;
            }

            toast = _activeToasts[index];
            _activeToasts.RemoveAt(index);
        }

        CancelAndDispose(toast);
        OnChange?.Invoke();
    }

    public void Clear()
    {
        ActiveToast[] toasts;
        lock (_gate)
        {
            toasts = _activeToasts.ToArray();
            _activeToasts.Clear();
        }

        foreach (ActiveToast toast in toasts)
        {
            CancelAndDispose(toast);
        }

        OnChange?.Invoke();
    }

    public void Dispose()
    {
        ActiveToast[] toasts;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            toasts = _activeToasts.ToArray();
            _activeToasts.Clear();
        }

        foreach (ActiveToast toast in toasts)
        {
            CancelAndDispose(toast);
        }
    }

    private async Task AutoDismissAsync(ActiveToast toast, TimeSpan duration)
    {
        try
        {
            await _delayAsync(duration, toast.Cancellation.Token);
            Dismiss(toast.Message.Id);
        }
        catch (OperationCanceledException)
        {
            // The toast was dismissed, evicted, or the scoped service was disposed.
        }
        catch (ObjectDisposedException)
        {
            // Cancellation can race with completion while the scope is being torn down.
        }
    }

    private static void CancelAndDispose(ActiveToast? toast)
    {
        if (toast is null)
        {
            return;
        }

        try
        {
            toast.Cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // A concurrent completion already disposed this token source.
        }
        catch (AggregateException)
        {
            // Cancellation callbacks are external to this service; cleanup still proceeds.
        }
        finally
        {
            toast.Cancellation.Dispose();
        }
    }

    private sealed record ActiveToast(ToastMessage Message, CancellationTokenSource Cancellation);
}
