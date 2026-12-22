namespace IskolarsSaanTayo.Web.Services.UI;

public interface IToastService
{
    IReadOnlyList<ToastMessage> Toasts { get; }

    event Action? OnChange;

    void Show(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null);

    void ShowSuccess(string message, TimeSpan? duration = null);

    void ShowError(string message, TimeSpan? duration = null);

    void ShowWarning(string message, TimeSpan? duration = null);

    void Dismiss(Guid id);

    void Clear();
}
