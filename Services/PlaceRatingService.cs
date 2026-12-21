using System;
using System.Collections.Generic;
using System.Linq;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Services;

public class PlaceRatingService
{
    public static PlaceRatingService Instance { get; } = new();

    private readonly IPlaceRatingStorageService _storage = new JsonPlaceRatingStorageService();
    private readonly Dictionary<string, List<PlaceRating>> _cache = new();

    private PlaceRatingService()
    {
    }

    private List<PlaceRating> GetRatings(string placeId)
    {
        if (_cache.TryGetValue(placeId, out var cached))
        {
            return cached;
        }

        List<PlaceRating> loaded;
        try
        {
            loaded = _storage.LoadRatings(placeId);
        }
        catch (StorageReadException)
        {
            loaded = new List<PlaceRating>();
        }

        _cache[placeId] = loaded;
        return loaded;
    }

    private void Persist(string placeId)
    {
        try
        {
            _storage.SaveRatings(placeId, GetRatings(placeId));
        }
        catch (StorageWriteException)
        {
            // Logged/ignored to match JavaFX behavior
        }
    }

    public void AddOrUpdateRating(string placeId, string userId, int stars, string comment)
    {
        var ratings = GetRatings(placeId);
        ratings.RemoveAll(r => r.UserId == userId);
        ratings.Add(new PlaceRating(placeId, userId, stars, comment));
        Persist(placeId);
    }

    public void RemoveRating(string placeId, string userId)
    {
        var ratings = GetRatings(placeId);
        ratings.RemoveAll(r => r.UserId == userId);
        Persist(placeId);
    }

    public PlaceRating? GetUserRating(string placeId, string userId)
    {
        return GetRatings(placeId).FirstOrDefault(r => r.UserId == userId);
    }

    public bool HasUserRated(string placeId, string userId)
    {
        return GetRatings(placeId).Any(r => r.UserId == userId);
    }

    public int GetReviewCount(string placeId)
    {
        return GetRatings(placeId).Count;
    }

    public double GetAverageRating(string placeId)
    {
        var ratings = GetRatings(placeId);
        if (ratings.Count == 0)
        {
            return 0.0;
        }

        return ratings.Average(r => r.Stars);
    }

    public List<PlaceRating> GetTopAndBottomReviews(string placeId)
    {
        var ratings = GetRatings(placeId);

        if (ratings.Count == 0)
        {
            return new List<PlaceRating>();
        }

        if (ratings.Count == 1)
        {
            return new List<PlaceRating> { ratings[0] };
        }

        var highest = ratings.MaxBy(r => r.Stars);
        var lowest = ratings.MinBy(r => r.Stars);

        if (highest != null && lowest != null && highest.Stars == lowest.Stars)
        {
            return new List<PlaceRating> { highest };
        }

        var result = new List<PlaceRating>();
        if (highest != null) result.Add(highest);
        if (lowest != null) result.Add(lowest);
        return result;
    }
}
