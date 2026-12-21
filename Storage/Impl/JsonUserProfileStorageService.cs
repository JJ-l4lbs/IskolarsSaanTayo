using System;
using System.IO;
using System.Text.Json;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models.UserDataModels;

namespace IskolarsSaanTayo.Storage.Impl;

public class JsonUserProfileStorageService : IUserProfileStorageService
{
    private static readonly string BaseDir = Path.Combine(AppContext.BaseDirectory, "data", "user-data");
    private const string ProfileFile = "profile.json";

    private static string ResolveProfileFile(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            throw new ArgumentException("userId is required", nameof(userId));
        }

        return Path.Combine(BaseDir, userId, ProfileFile);
    }

    public UserProfile Load(string userId)
    {
        try
        {
            string filePath = ResolveProfileFile(userId);
            if (!File.Exists(filePath))
            {
                return new UserProfile();
            }

            string json = File.ReadAllText(filePath);
            var profile = JsonSerializer.Deserialize<UserProfile>(json, JsonOptions.Default) ?? new UserProfile();
            _ = profile.SavedPlaceIds;
            return profile;
        }
        catch (Exception e)
        {
            throw new StorageReadException("Failed to load user profile", e);
        }
    }

    public void Save(String userId, UserProfile profile)
    {
        if (profile == null)
        {
            throw new ArgumentNullException(nameof(profile), "profile cannot be null");
        }

        try
        {
            string filePath = ResolveProfileFile(userId);
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            _ = profile.SavedPlaceIds;
            string json = JsonSerializer.Serialize(profile, JsonOptions.Default);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e)
        {
            throw new StorageWriteException("Failed to save user profile", e);
        }
    }
}
