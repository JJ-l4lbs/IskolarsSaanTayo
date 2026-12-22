using System;

namespace IskolarsSaanTayo.Models;

public class Place
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;

    public string Budget { get; set; } = string.Empty;
    public string VenueType { get; set; } = string.Empty;

    public bool HasWifi { get; set; }
    public bool HasCharging { get; set; }
    public bool AcceptsCash { get; set; }
    public bool AcceptsOnlinePayment { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string Address { get; set; } = string.Empty;

    public Place()
    {
    }

    public Place(
        string name,
        string category,
        string description,
        string photoUrl,
        string budget,
        string venueType,
        bool hasWifi,
        bool hasCharging,
        bool acceptsCash,
        bool acceptsOnlinePayment)
    {
        PlaceId = Guid.NewGuid().ToString();
        Name = name;
        Category = category;
        Description = description;
        PhotoUrl = photoUrl;
        Budget = budget;
        VenueType = venueType;
        HasWifi = hasWifi;
        HasCharging = hasCharging;
        AcceptsCash = acceptsCash;
        AcceptsOnlinePayment = acceptsOnlinePayment;
    }

    public Place(
        string placeId,
        string name,
        string category,
        string description,
        string photoUrl,
        string budget,
        string venueType,
        bool hasWifi,
        bool hasCharging,
        bool acceptsCash,
        bool acceptsOnlinePayment)
    {
        PlaceId = placeId;
        Name = name;
        Category = category;
        Description = description;
        PhotoUrl = photoUrl;
        Budget = budget;
        VenueType = venueType;
        HasWifi = hasWifi;
        HasCharging = hasCharging;
        AcceptsCash = acceptsCash;
        AcceptsOnlinePayment = acceptsOnlinePayment;
    }

    public void UpdateBasicInfo(string name, string category, string description, string photoUrl)
    {
        Name = name;
        Category = category;
        Description = description;
        PhotoUrl = photoUrl;
    }

    public void UpdateTags(
        string budget,
        string venueType,
        bool hasWifi,
        bool hasCharging,
        bool acceptsCash,
        bool acceptsOnlinePayment)
    {
        Budget = budget;
        VenueType = venueType;
        HasWifi = hasWifi;
        HasCharging = hasCharging;
        AcceptsCash = acceptsCash;
        AcceptsOnlinePayment = acceptsOnlinePayment;
    }

    public void UpdateLocation(double? latitude, double? longitude, string? address)
    {
        Latitude = latitude;
        Longitude = longitude;
        Address = address ?? string.Empty;
    }
}
