namespace IskolarsSaanTayo.Services;

public enum AuthFailureReason
{
    UsernameNotFound,
    PasswordIncorrect,
    AdminCodeInvalid,
    SystemError,
    UsernameAlreadyExists,
    InvalidUsername,
    InvalidPassword,
    InvalidEmail,
    EmailAlreadyExists
}
