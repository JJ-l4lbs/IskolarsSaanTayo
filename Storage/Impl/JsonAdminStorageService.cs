using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage.Impl;

public class JsonAdminStorageService : IAdminStorageService
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "data", "admins", "admins.json");

    private static Dictionary<string, AdminData> ReadAll()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return new Dictionary<string, AdminData>();
            }

            string json = File.ReadAllText(FilePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, AdminData>>(json, JsonOptions.Default);
            return data ?? new Dictionary<string, AdminData>();
        }
        catch (Exception e)
        {
            throw new StorageReadException("Failed to read admin data", e);
        }
    }

    private static void WriteAll(Dictionary<string, AdminData> data)
    {
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(data, JsonOptions.Default);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception e)
        {
            throw new StorageWriteException("Failed to write admin data", e);
        }
    }

    public AdminData GetAdminData(string username)
    {
        var data = ReadAll();
        if (!data.TryGetValue(username, out var adminData))
        {
            throw new UserNotFoundException("Admin not found");
        }

        return adminData;
    }

    public bool UsernameExists(string username)
    {
        return ReadAll().ContainsKey(username);
    }

    public bool EmailExists(string email)
    {
        return ReadAll().Values.Any(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public void SaveAdmin(AdminData admin)
    {
        try
        {
            var data = ReadAll();
            data[admin.Username] = admin;
            WriteAll(data);
        }
        catch (StorageReadException e)
        {
            throw new StorageWriteException("Save failed", e);
        }
    }

    public void UpdatePassword(string adminId, string newPassword)
    {
        var data = ReadAll();
        bool updated = false;

        foreach (var entry in data.ToList())
        {
            var old = entry.Value;
            if (old.AdminId == adminId)
            {
                data[entry.Key] = new AdminData(old.AdminId, old.Username, newPassword, old.Email);
                updated = true;
                break;
            }
        }

        if (!updated)
        {
            throw new StorageReadException("Admin not found for password update");
        }

        WriteAll(data);
    }
}
