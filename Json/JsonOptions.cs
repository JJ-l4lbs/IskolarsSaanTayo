using System.Text.Json;

namespace IskolarsSaanTayo.Json;

public static class JsonOptions
{
    public static JsonSerializerOptions Default { get; } = CreateOptions(indented: false);
    public static JsonSerializerOptions Indented { get; } = CreateOptions(indented: true);

    private static JsonSerializerOptions CreateOptions(bool indented)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = indented
        };
        options.Converters.Add(new JavaLocalDateTimeConverter());
        return options;
    }
}
