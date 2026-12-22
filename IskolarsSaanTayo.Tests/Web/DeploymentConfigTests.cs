using System.IO;
using System.Text.Json;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

/// <summary>
/// Static validation tests for Vercel deployment configuration, build script,
/// line-ending rules, GitHub Actions CI workflow, and tracked placeholder
/// <c>appsettings.json</c>.
/// </summary>
public class DeploymentConfigTests
{
    private const string SolutionFileName = "IskolarsSaanTayo.slnx";
    private static readonly string RepoRoot = LocateRepoRoot();

    [Fact]
    public void VercelJson_HasRequiredSchemaBuildCommandOutputAndRouting()
    {
        string path = Path.Combine(RepoRoot, "vercel.json");
        Assert.True(File.Exists(path), "Expected vercel.json to exist at repo root.");

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;

        Assert.Equal("https://openapi.vercel.sh/vercel.json", root.GetProperty("$schema").GetString());
        Assert.Equal("bash scripts/vercel-build.sh", root.GetProperty("buildCommand").GetString());
        Assert.Equal("dist/wwwroot", root.GetProperty("outputDirectory").GetString());

        JsonElement rewrites = root.GetProperty("rewrites");
        Assert.Contains(
            rewrites.EnumerateArray(),
            r => r.GetProperty("source").GetString() == "/((?!_framework/).*)"
                 && r.GetProperty("destination").GetString() == "/index.html");

        JsonElement headers = root.GetProperty("headers");
        JsonElement globalHeaders = headers.EnumerateArray()
            .First(h => h.GetProperty("source").GetString() == "/(.*)")
            .GetProperty("headers");

        Dictionary<string, string?> globalHeaderMap = globalHeaders.EnumerateArray()
            .ToDictionary(
                h => h.GetProperty("key").GetString()!,
                h => h.GetProperty("value").GetString(),
                StringComparer.OrdinalIgnoreCase);

        Assert.Equal("nosniff", globalHeaderMap["X-Content-Type-Options"]);
        Assert.Equal("DENY", globalHeaderMap["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", globalHeaderMap["Referrer-Policy"]);

        JsonElement appSettingsHeaders = headers.EnumerateArray()
            .First(h => h.GetProperty("source").GetString() == "/appsettings.json")
            .GetProperty("headers");

        Assert.Contains(
            appSettingsHeaders.EnumerateArray(),
            h => string.Equals(h.GetProperty("key").GetString(), "Cache-Control", StringComparison.OrdinalIgnoreCase)
                 && (h.GetProperty("value").GetString()?.Contains("no-cache", StringComparison.OrdinalIgnoreCase) ?? false));
    }

    [Fact]
    public void VercelBuildScript_UsesLfAndConfiguresWebPublishSafely()
    {
        string path = Path.Combine(RepoRoot, "scripts", "vercel-build.sh");
        Assert.True(File.Exists(path), "Expected scripts/vercel-build.sh to exist.");

        string content = File.ReadAllText(path);

        Assert.False(content.Contains('\r'), "scripts/vercel-build.sh must use strict LF line endings (no \\r).");
        Assert.StartsWith("#!/usr/bin/env bash\n", content, StringComparison.Ordinal);
        Assert.Contains("set -euo pipefail", content, StringComparison.Ordinal);
        Assert.Contains("IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj", content, StringComparison.Ordinal);
        Assert.Contains("SUPABASE_URL", content, StringComparison.Ordinal);
        Assert.Contains("SUPABASE_ANON_KEY", content, StringComparison.Ordinal);
        Assert.Contains("GOOGLE_MAPS_API_KEY", content, StringComparison.Ordinal);
        Assert.Contains("GOOGLE_MAPS_MAP_ID", content, StringComparison.Ordinal);
        Assert.Contains("appsettings.json.br", content, StringComparison.Ordinal);
        Assert.Contains("appsettings.json.gz", content, StringComparison.Ordinal);
        Assert.DoesNotContain("SUPABASE_SERVICE_ROLE_KEY", content, StringComparison.Ordinal);
    }

    [Fact]
    public void GitAttributes_EnforcesLfForShellScripts()
    {
        string path = Path.Combine(RepoRoot, ".gitattributes");
        Assert.True(File.Exists(path), "Expected .gitattributes to exist at repo root.");

        string content = File.ReadAllText(path);
        Assert.Contains("*.sh text eol=lf", content, StringComparison.Ordinal);
    }

    [Fact]
    public void TrackedAppSettings_ContainsOnlyEmptyPlaceholders()
    {
        string path = Path.Combine(RepoRoot, "IskolarsSaanTayo.Web", "wwwroot", "appsettings.json");
        Assert.True(File.Exists(path), "Expected IskolarsSaanTayo.Web/wwwroot/appsettings.json to exist.");

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;

        JsonElement supabase = root.GetProperty("Supabase");
        Assert.Equal(string.Empty, supabase.GetProperty("Url").GetString());
        Assert.Equal(string.Empty, supabase.GetProperty("AnonKey").GetString());

        JsonElement googleMaps = root.GetProperty("GoogleMaps");
        Assert.Equal(string.Empty, googleMaps.GetProperty("ApiKey").GetString());
        Assert.Equal(string.Empty, googleMaps.GetProperty("MapId").GetString());
    }

    [Fact]
    public void GitHubCiWorkflow_VerifiesSolutionAndVercelBuildScript()
    {
        string path = Path.Combine(RepoRoot, ".github", "workflows", "ci.yml");
        Assert.True(File.Exists(path), "Expected .github/workflows/ci.yml to exist.");

        string content = File.ReadAllText(path);
        Assert.Contains("IskolarsSaanTayo.slnx", content, StringComparison.Ordinal);
        Assert.Contains("dotnet test", content, StringComparison.Ordinal);
        Assert.Contains("scripts/vercel-build.sh", content, StringComparison.Ordinal);
    }

    private static string LocateRepoRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, SolutionFileName)))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the repository root (looking for {SolutionFileName}) from {AppContext.BaseDirectory}.");
    }
}
