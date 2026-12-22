using IskolarsSaanTayo.Web.Services.UI;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public sealed class ToastServiceTests
{
    [Fact]
    public void ShowAndConvenienceMethods_TrimMessagesRaiseChangeAndPreserveLevels()
    {
        using ToastService service = new(DelayWithoutWaiting);
        int changes = 0;
        service.OnChange += () => changes++;

        service.Show(" info ", ToastLevel.Info);
        service.ShowSuccess(" success ");
        service.ShowWarning(" warning ");
        service.ShowError(" error ");

        Assert.Equal(4, changes);
        Assert.Collection(
            service.Toasts,
            toast => AssertToast(toast, "info", ToastLevel.Info),
            toast => AssertToast(toast, "success", ToastLevel.Success),
            toast => AssertToast(toast, "warning", ToastLevel.Warning),
            toast => AssertToast(toast, "error", ToastLevel.Error));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t\r\n")]
    public void Show_WhitespaceOrNullMessageDoesNotAddToastOrRaiseChange(string? message)
    {
        using ToastService service = new(DelayWithoutWaiting);
        int changes = 0;
        service.OnChange += () => changes++;

        service.Show(message!);

        Assert.Empty(service.Toasts);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Show_WhenQueueIsFull_EvictsAndCancelsOldestToast()
    {
        List<CancellationToken> tokens = [];
        using ToastService service = new((_, token) =>
        {
            tokens.Add(token);
            return Task.Delay(Timeout.InfiniteTimeSpan, token);
        });

        for (int index = 1; index <= 5; index++)
        {
            service.Show($"Toast {index}");
        }

        Assert.Equal(4, service.Toasts.Count);
        Assert.Equal(["Toast 2", "Toast 3", "Toast 4", "Toast 5"], service.Toasts.Select(toast => toast.Message));
        Assert.True(tokens[0].IsCancellationRequested);
        Assert.All(tokens.Skip(1), token => Assert.False(token.IsCancellationRequested));
    }

    [Fact]
    public async Task Dismiss_RemovesToastAndCancelsItsPendingTimer()
    {
        TaskCompletionSource<CancellationToken> timerStarted = NewCompletionSource<CancellationToken>();
        using ToastService service = new((_, token) =>
        {
            timerStarted.TrySetResult(token);
            return Task.Delay(Timeout.InfiniteTimeSpan, token);
        });
        int changes = 0;
        service.OnChange += () => changes++;

        service.Show("Dismiss me");
        ToastMessage toast = Assert.Single(service.Toasts);
        CancellationToken token = await timerStarted.Task;

        service.Dismiss(toast.Id);

        Assert.Empty(service.Toasts);
        Assert.True(token.IsCancellationRequested);
        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task Clear_RemovesAllToastsAndCancelsPendingTimers()
    {
        List<CancellationToken> tokens = [];
        using ToastService service = new((_, token) =>
        {
            tokens.Add(token);
            return Task.Delay(Timeout.InfiniteTimeSpan, token);
        });

        service.Show("First");
        service.Show("Second");

        service.Clear();

        Assert.Empty(service.Toasts);
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.True(token.IsCancellationRequested));
    }

    [Fact]
    public async Task AutoDismiss_RemovesToastAfterInjectedDelayCompletes()
    {
        TaskCompletionSource completion = NewCompletionSource();
        TaskCompletionSource<int> changedTwice = NewCompletionSource<int>();
        int changes = 0;
        using ToastService service = new((_, _) => completion.Task);
        service.OnChange += () =>
        {
            if (Interlocked.Increment(ref changes) == 2)
            {
                changedTwice.TrySetResult(changes);
            }
        };

        service.Show("Timed toast", duration: TimeSpan.FromSeconds(7));
        Assert.Single(service.Toasts);

        completion.SetResult();
        await changedTwice.Task;

        Assert.Empty(service.Toasts);
    }

    [Fact]
    public async Task Dispose_CancelsPendingTimersAndCanBeCalledMoreThanOnce()
    {
        List<CancellationToken> tokens = [];
        ToastService service = new((_, token) =>
        {
            tokens.Add(token);
            return Task.Delay(Timeout.InfiniteTimeSpan, token);
        });

        service.Show("Pending");
        Assert.Single(tokens);

        service.Dispose();
        service.Dispose();
        await Task.Yield();

        Assert.True(tokens[0].IsCancellationRequested);
        Assert.Empty(service.Toasts);
        service.Show("Ignored after disposal");
        Assert.Empty(service.Toasts);
    }

    private static Task DelayWithoutWaiting(TimeSpan _, CancellationToken cancellationToken) =>
        Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

    private static TaskCompletionSource<T> NewCompletionSource<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static TaskCompletionSource NewCompletionSource() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static void AssertToast(ToastMessage toast, string message, ToastLevel level)
    {
        Assert.Equal(message, toast.Message);
        Assert.Equal(level, toast.Level);
        Assert.NotEqual(Guid.Empty, toast.Id);
        Assert.NotEqual(default, toast.CreatedAtUtc);
    }
}
