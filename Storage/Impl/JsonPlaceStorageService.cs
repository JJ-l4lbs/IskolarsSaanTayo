using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage.Impl;

public class JsonPlaceStorageService : IPlaceStorageService
{
    private static readonly string DataDir = Path.Combine(AppContext.BaseDirectory, "data", "places");
    private const string FileName = "places.json";

    private static string ResolveFile()
    {
        Directory.CreateDirectory(DataDir);
        return Path.Combine(DataDir, FileName);
    }

    private static Dictionary<string, Place> LoadMap()
    {
        string filePath = ResolveFile();
        if (!File.Exists(filePath))
        {
            return new Dictionary<string, Place>();
        }

        try
        {
            string json = File.ReadAllText(filePath);
            var map = JsonSerializer.Deserialize<Dictionary<string, Place>>(json, JsonOptions.Default);
            return map ?? new Dictionary<string, Place>();
        }
        catch (Exception e)
        {
            throw new StorageReadException("Failed to read places.json", e);
        }
    }

    private static void WriteMap(Dictionary<string, Place> map)
    {
        string filePath = ResolveFile();
        try
        {
            string json = JsonSerializer.Serialize(map, JsonOptions.Default);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e)
        {
            throw new StorageWriteException("Failed to write places.json", e);
        }
    }

    public List<Place> LoadAll()
    {
        return new List<Place>(LoadMap().Values);
    }

    public Place? LoadById(string placeId)
    {
        LoadMap().TryGetValue(placeId, out var place);
        return place;
    }

    public void Save(Place place)
    {
        Dictionary<string, Place> map;
        try
        {
            map = LoadMap();
        }
        catch (StorageReadException e)
        {
            throw new StorageWriteException(e.Message, e);
        }

        map[place.PlaceId] = place;
        WriteMap(map);
    }

    public void Update(Place place)
    {
        Save(place);
    }

    public void Delete(string placeId)
    {
        Dictionary<string, Place> map;
        try
        {
            map = LoadMap();
        }
        catch (StorageReadException e)
        {
            throw new StorageWriteException(e.Message, e);
        }

        map.Remove(placeId);
        WriteMap(map);
    }
}
