namespace IskolarsSaanTayo.Web.Services.UI;

public sealed record ToastMessage(
    Guid Id,
    string Message,
    ToastLevel Level,
    DateTimeOffset CreatedAtUtc);
