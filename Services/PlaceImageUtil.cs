using System;
using System.IO;

namespace IskolarsSaanTayo.Services;

public static class PlaceImageUtil
{
    private static readonly string BaseDir = Path.Combine(AppContext.BaseDirectory, "data", "place-images");

    public static string SaveImage(string placeId, string sourceFilePath)
    {
        Directory.CreateDirectory(BaseDir);

        string ext = Path.GetExtension(sourceFilePath);
        string targetPath = Path.Combine(BaseDir, placeId + ext);
        File.Copy(sourceFilePath, targetPath, overwrite: true);

        return targetPath;
    }
}
