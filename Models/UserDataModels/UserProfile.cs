using System.Collections.Generic;

namespace IskolarsSaanTayo.Models.UserDataModels;

public class UserProfile
{
    public string DisplayName { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;

    private List<string> _savedPlaceIds = new();

    public List<string> SavedPlaceIds
    {
        get
        {
            _savedPlaceIds ??= new List<string>();
            return _savedPlaceIds;
        }
        set => _savedPlaceIds = value ?? new List<string>();
    }

    public UserProfile()
    {
    }

    public UserProfile(string displayName, string bio)
    {
        DisplayName = displayName;
        Bio = bio;
        _savedPlaceIds = new List<string>();
    }

    public bool HasSavedPlace(string? placeId)
    {
        if (placeId == null) return false;
        return SavedPlaceIds.Contains(placeId);
    }

    public void SavePlace(string? placeId)
    {
        if (placeId == null) return;
        if (!SavedPlaceIds.Contains(placeId))
        {
            SavedPlaceIds.Add(placeId);
        }
    }

    public void RemoveSavedPlace(string? placeId)
    {
        if (placeId == null) return;
        SavedPlaceIds.Remove(placeId);
    }

    public void ToggleSavedPlace(string? placeId)
    {
        if (placeId == null) return;
        if (HasSavedPlace(placeId))
        {
            RemoveSavedPlace(placeId);
        }
        else
        {
            SavePlace(placeId);
        }
    }
}
