using System;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;
using IskolarsSaanTayo.Validation;

namespace IskolarsSaanTayo.Services;

public static class AdminAuthService
{
    private static readonly IAdminStorageService Storage = new JsonAdminStorageService();

    public static AuthResult<Admin> Authenticate(string username, string password, string adminCode)
    {
        string? normalized = UsernameValidator.Normalize(username);

        if (!string.Equals("ISKOLAR", adminCode, StringComparison.Ordinal))
        {
            return AuthResult<Admin>.Failure(AuthFailureReason.AdminCodeInvalid);
        }

        try
        {
            AdminData data = Storage.GetAdminData(normalized ?? string.Empty);

            if (!string.Equals(data.Password, password, StringComparison.Ordinal))
            {
                return AuthResult<Admin>.Failure(AuthFailureReason.PasswordIncorrect);
            }

            var admin = new Admin(
                data.AdminId,
                data.Username,
                data.Password,
                adminCode,
                data.Email);

            return AuthResult<Admin>.Success(admin);
        }
        catch (UserNotFoundException)
        {
            return AuthResult<Admin>.Failure(AuthFailureReason.UsernameNotFound);
        }
        catch (StorageReadException)
        {
            return AuthResult<Admin>.Failure(AuthFailureReason.SystemError);
        }
    }

    public static AuthResult<object?> CreateAdmin(string username, string password, string email)
    {
        string? normalized = UsernameValidator.Normalize(username);

        if (!UsernameValidator.IsValid(normalized) || normalized == null || !normalized.StartsWith("admin"))
        {
            return AuthResult<object?>.Failure(AuthFailureReason.InvalidUsername);
        }

        if (!PasswordValidator.IsValid(password))
        {
            return AuthResult<object?>.Failure(AuthFailureReason.InvalidPassword);
        }

        if (!EmailValidator.IsValid(email))
        {
            return AuthResult<object?>.Failure(AuthFailureReason.InvalidEmail);
        }

        try
        {
            if (Storage.UsernameExists(normalized))
            {
                return AuthResult<object?>.Failure(AuthFailureReason.UsernameAlreadyExists);
            }

            if (Storage.EmailExists(email))
            {
                return AuthResult<object?>.Failure(AuthFailureReason.EmailAlreadyExists);
            }

            string adminId = Guid.NewGuid().ToString();
            var data = new AdminData(adminId, normalized, password, email);
            Storage.SaveAdmin(data);

            return AuthResult<object?>.Success(null);
        }
        catch (Exception)
        {
            return AuthResult<object?>.Failure(AuthFailureReason.SystemError);
        }
    }
}
