using System;

namespace IskolarsSaanTayo.Models;

public class PlaceRating
{
    public string PlaceId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public int Stars { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }

    public PlaceRating()
    {
    }

    public PlaceRating(string placeId, string userId, int stars, string comment)
    {
        PlaceId = placeId;
        UserId = userId;
        Stars = stars;
        Comment = comment;
        Timestamp = DateTime.Now;
    }

    public void Update(int stars, string comment)
    {
        Stars = stars;
        Comment = comment;
        Timestamp = DateTime.Now;
    }
}
