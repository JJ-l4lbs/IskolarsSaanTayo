namespace IskolarsSaanTayo.Services;

public class AuthResult<T>
{
    public bool IsSuccess { get; }
    public T? Data { get; }
    public AuthFailureReason? Reason { get; }

    private AuthResult(bool isSuccess, T? data, AuthFailureReason? reason)
    {
        IsSuccess = isSuccess;
        Data = data;
        Reason = reason;
    }

    public static AuthResult<T> Success(T? data) => new(true, data, null);

    public static AuthResult<T> Failure(AuthFailureReason reason) => new(false, default, reason);
}
