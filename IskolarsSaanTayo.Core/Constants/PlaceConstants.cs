using System.Collections.Generic;

namespace IskolarsSaanTayo.Constants;

public static class PlaceConstants
{
    public const double PupMainCampusLatitude = 14.5975;
    public const double PupMainCampusLongitude = 121.0107;
    public const int PupDefaultMapZoom = 16;
    public const double MaxCampusRadiusMeters = 1000.0;

    public static readonly IReadOnlyList<string> Categories = ["Chill & Fun", "Study Nook", "Food Trip"];
    public static readonly IReadOnlyList<string> Budgets = ["Petsa de Peligro (₱1–100)", "Sakto Lang (₱100–150)", "Treat Yourself (₱150+)"];
    public static readonly IReadOnlyList<string> VenueTypes = ["Air-Conditioned", "Open Air"];
}
