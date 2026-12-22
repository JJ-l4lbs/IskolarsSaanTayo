using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage.Impl;

public class JsonUserStorageService : IUserStorageService
{
    private readonly string _dataDir;

    public JsonUserStorageService() : this(Path.Combine(AppContext.BaseDirectory, "data", "users"))
    {
    }

    public JsonUserStorageService(string dataDir)
    {
        if (string.IsNullOrWhiteSpace(dataDir))
        {
            throw new ArgumentException("Data directory cannot be null or whitespace", nameof(dataDir));
        }

        _dataDir = dataDir;
    }

    private string ResolveFile(string username)
    {
        if (string.IsNullOrEmpty(username))
        {
            throw new ArgumentException("Username cannot be null or empty", nameof(username));
        }

        char firstChar = username[0];
        return Path.Combine(_dataDir, $"{firstChar}.json");
    }

    private static Dictionary<string, UserData> LoadUsers(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return new Dictionary<string, UserData>();
            }

            string json = File.ReadAllText(filePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, UserData>>(json, JsonOptions.Default);
            return data ?? new Dictionary<string, UserData>();
        }
        catch (Exception e)
        {
            throw new StorageReadException("Failed to read user storage", e);
        }
    }

    public bool UsernameExists(string username)
    {
        string normalized = username.ToLowerInvariant();
        string filePath = ResolveFile(normalized);
        var users = LoadUsers(filePath);
        return users.ContainsKey(normalized);
    }

    public UserData GetUserData(string username)
    {
        string normalized = username.ToLowerInvariant();
        string filePath = ResolveFile(normalized);
        var users = LoadUsers(filePath);

        if (!users.TryGetValue(normalized, out var userData))
        {
            throw new UserNotFoundException($"User not found: {normalized}");
        }

        return userData;
    }

    public void SaveUser(UserData data)
    {
        string normalizedUsername = data.Username.ToLowerInvariant();
        string filePath = ResolveFile(normalizedUsername);

        try
        {
            Directory.CreateDirectory(_dataDir);
            var users = LoadUsers(filePath);
            users[normalizedUsername] = data;

            string json = JsonSerializer.Serialize(users, JsonOptions.Default);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e) when (e is not StorageWriteException)
        {
            throw new StorageWriteException("Failed to write user storage", e);
        }
    }

    public bool EmailExists(string? email)
    {
        if (email == null)
        {
            return false;
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();

        try
        {
            if (!Directory.Exists(_dataDir))
            {
                return false;
            }

            foreach (string filePath in Directory.EnumerateFiles(_dataDir, "*.json"))
            {
                var users = LoadUsers(filePath);
                if (users.Values.Any(data => string.Equals(data.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception e) when (e is not StorageReadException)
        {
            throw new StorageReadException("Failed to check email uniqueness", e);
        }
    }

    public void UpdatePassword(string userId, string newPassword)
    {
        if (!Directory.Exists(_dataDir))
        {
            return;
        }

        foreach (string filePath in Directory.EnumerateFiles(_dataDir, "*.json"))
        {
            var users = LoadUsers(filePath);
            bool updated = false;

            foreach (var entry in users.ToList())
            {
                var oldData = entry.Value;
                if (oldData.UserId == userId)
                {
                    users[entry.Key] = new UserData(
                        oldData.UserId,
                        oldData.Username,
                        newPassword,
                        oldData.Email);
                    updated = true;
                    break;
                }
            }

            if (updated)
            {
                try
                {
                    string json = JsonSerializer.Serialize(users, JsonOptions.Default);
                    File.WriteAllText(filePath, json);
                }
                catch (IOException e)
                {
                    throw new StorageWriteException("Error writing to file", e);
                }
                return;
            }
        }
    }

    public UserData? Load(string userId)
    {
        if (!Directory.Exists(_dataDir))
        {
            return null;
        }

        foreach (string filePath in Directory.EnumerateFiles(_dataDir, "*.json"))
        {
            var users = LoadUsers(filePath);
            foreach (var data in users.Values)
            {
                if (data.UserId == userId)
                {
                    return data;
                }
            }
        }

        return null;
    }
}
