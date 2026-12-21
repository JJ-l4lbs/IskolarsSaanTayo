using System;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;
using IskolarsSaanTayo.Validation;

namespace IskolarsSaanTayo.Services;

public static class UserAuthService
{
    private static readonly IUserStorageService Storage = new JsonUserStorageService();

    public static AuthResult<User> Authenticate(string username, string password)
    {
        string normalizedUsername = username.ToLowerInvariant();

        try
        {
            UserData data = Storage.GetUserData(normalizedUsername);

            if (!string.Equals(data.Password, password, StringComparison.Ordinal))
            {
                return AuthResult<User>.Failure(AuthFailureReason.PasswordIncorrect);
            }

            var authenticatedUser = new User(
                data.UserId,
                data.Username,
                data.Password,
                data.Email);

            return AuthResult<User>.Success(authenticatedUser);
        }
        catch (UserNotFoundException)
        {
            return AuthResult<User>.Failure(AuthFailureReason.UsernameNotFound);
        }
        catch (StorageReadException)
        {
            return AuthResult<User>.Failure(AuthFailureReason.SystemError);
        }
    }

    public static AuthResult<object?> Register(string username, string password, string email)
    {
        string? normalizedUsername = UsernameValidator.Normalize(username);

        if (!UsernameValidator.IsValid(normalizedUsername))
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
            if (Storage.UsernameExists(normalizedUsername!))
            {
                return AuthResult<object?>.Failure(AuthFailureReason.UsernameAlreadyExists);
            }

            if (Storage.EmailExists(email))
            {
                return AuthResult<object?>.Failure(AuthFailureReason.EmailAlreadyExists);
            }

            string userId = Guid.NewGuid().ToString();
            var data = new UserData(userId, normalizedUsername!, password, email);
            Storage.SaveUser(data);

            return AuthResult<object?>.Success(null);
        }
        catch (Exception e) when (e is StorageReadException or StorageWriteException)
        {
            return AuthResult<object?>.Failure(AuthFailureReason.SystemError);
        }
    }
}
