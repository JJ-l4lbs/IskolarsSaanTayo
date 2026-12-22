using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage.Impl;

public class JsonPlaceRatingStorageService : IPlaceRatingStorageService
{
    private readonly string _baseDir;
    private const string FileName = "ratings.json";

    public JsonPlaceRatingStorageService() : this(Path.Combine(AppContext.BaseDirectory, "data", "place-ratings"))
    {
    }

    public JsonPlaceRatingStorageService(string baseDir)
    {
        if (string.IsNullOrWhiteSpace(baseDir))
        {
            throw new ArgumentException("Base directory cannot be null or whitespace", nameof(baseDir));
        }

        _baseDir = baseDir;
    }

    private string ResolveFile(string placeId)
    {
        return Path.Combine(_baseDir, placeId, FileName);
    }

    public List<PlaceRating> LoadRatings(string placeId)
    {
        try
        {
            string filePath = ResolveFile(placeId);
            if (!File.Exists(filePath))
            {
                return new List<PlaceRating>();
            }

            string json = File.ReadAllText(filePath);
            var ratings = JsonSerializer.Deserialize<List<PlaceRating>>(json, JsonOptions.Indented);
            return ratings ?? new List<PlaceRating>();
        }
        catch (Exception e)
        {
            throw new StorageReadException($"Failed to load ratings for place {placeId}", e);
        }
    }

    public void SaveRatings(string placeId, List<PlaceRating> ratings)
    {
        try
        {
            string filePath = ResolveFile(placeId);
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(ratings, JsonOptions.Indented);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e)
        {
            throw new StorageWriteException($"Failed to save ratings for place {placeId}", e);
        }
    }
}
