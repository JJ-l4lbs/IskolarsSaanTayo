using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Validation;
using Xunit;

namespace IskolarsSaanTayo.Tests.Supabase;

/// <summary>
/// Static validation tests for the Supabase backend under <c>supabase/</c> and
/// the legacy seed helper under <c>scripts/</c>. These tests do not require a
/// running Postgres instance; they assert that the SQL assets stay aligned with
/// <see cref="PlaceConstants"/>, that RLS/view settings are declared, and that
/// no admin secret or service-role token is committed.
/// </summary>
public class SchemaValidationTests
{
    private const string SolutionFileName = "IskolarsSaanTayo.slnx";

    private static readonly string[] RequiredSqlAssets =
    [
        "supabase/migrations/20261222000001_initial_schema.sql",
        "supabase/migrations/20261222000002_rls_and_rpcs.sql",
        "supabase/migrations/20261222000003_storage_place_images.sql",
        "supabase/seed.sql",
    ];

    private static readonly string[] RlsEnabledTables =
    [
        "alter table private.app_secrets enable row level security",
        "alter table public.profiles enable row level security",
        "alter table public.places enable row level security",
        "alter table public.place_ratings enable row level security",
        "alter table public.saved_places enable row level security",
    ];

    private static readonly string RepoRoot = LocateRepoRoot();

    private static readonly Regex JwtPattern =
        new(@"eyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}", RegexOptions.CultureInvariant);

    [Theory]
    [InlineData("supabase/migrations/20261222000001_initial_schema.sql")]
    [InlineData("supabase/migrations/20261222000002_rls_and_rpcs.sql")]
    [InlineData("supabase/migrations/20261222000003_storage_place_images.sql")]
    [InlineData("supabase/seed.sql")]
    public void RequiredSqlAssets_ExistAndAreNotEmpty(string relativePath)
    {
        string fullPath = Path.Combine(RepoRoot, relativePath);

        Assert.True(File.Exists(fullPath), $"Expected SQL asset to exist: {relativePath}");
        Assert.False(string.IsNullOrWhiteSpace(File.ReadAllText(fullPath)), $"SQL asset is empty: {relativePath}");
    }

    [Fact]
    public void SeedSql_SeedsAtLeastThreePlacesCoveringAllConstants()
    {
        List<Dictionary<string, string>> places = ParseSeededPlaces();

        Assert.True(places.Count >= 3, $"Expected at least 3 seeded places but found {places.Count}.");
        Assert.True(places.Count == 6, $"FEAT-004 expects 6 curated sample places but found {places.Count}.");

        HashSet<string> categories = CollectColumn(places, "category");
        HashSet<string> budgets = CollectColumn(places, "budget");
        HashSet<string> venueTypes = CollectColumn(places, "venue_type");

        foreach (string category in PlaceConstants.Categories)
        {
            Assert.True(categories.Contains(category), $"Seed data does not cover category \"{category}\".");
        }

        foreach (string budget in PlaceConstants.Budgets)
        {
            Assert.True(budgets.Contains(budget), $"Seed data does not cover budget \"{budget}\".");
        }

        foreach (string venueType in PlaceConstants.VenueTypes)
        {
            Assert.True(venueTypes.Contains(venueType), $"Seed data does not cover venue type \"{venueType}\".");
        }
    }

    [Fact]
    public void SeedSql_UsesOnlyConstantsDefinedInPlaceConstants()
    {
        List<Dictionary<string, string>> places = ParseSeededPlaces();
        Assert.NotEmpty(places);

        foreach (Dictionary<string, string> place in places)
        {
            string name = place["name"];
            string category = place["category"];
            string budget = place["budget"];
            string venueType = place["venue_type"];

            Assert.True(
                PlaceConstants.Categories.Contains(category, StringComparer.Ordinal),
                $"Place \"{name}\" has invalid category \"{category}\".");
            Assert.True(
                PlaceConstants.Budgets.Contains(budget, StringComparer.Ordinal),
                $"Place \"{name}\" has invalid budget \"{budget}\".");
            Assert.True(
                PlaceConstants.VenueTypes.Contains(venueType, StringComparer.Ordinal),
                $"Place \"{name}\" has invalid venue_type \"{venueType}\".");
            Assert.False(string.IsNullOrWhiteSpace(name), "Seeded place has an empty name.");
            Assert.True(Guid.TryParse(place["id"], out _), $"Place \"{name}\" does not use a UUID id.");
        }
    }

    [Fact]
    public void SeedSql_CoordinatesAreWithinPupRadius()
    {
        List<Dictionary<string, string>> places = ParseSeededPlaces();
        Assert.NotEmpty(places);

        foreach (Dictionary<string, string> place in places)
        {
            double latitude = double.Parse(place["latitude"], CultureInfo.InvariantCulture);
            double longitude = double.Parse(place["longitude"], CultureInfo.InvariantCulture);

            Assert.True(CoordinateValidator.IsValidCoordinate(latitude, longitude), $"Place \"{place["name"]}\" has invalid coordinates ({latitude}, {longitude}).");
            Assert.True(
                CoordinateValidator.IsWithinPupRadius(latitude, longitude),
                $"Place \"{place["name"]}\" at ({latitude}, {longitude}) is outside the 1 km PUP radius.");
        }
    }

    [Fact]
    public void Migrations_EnableRowLevelSecurityOnAllTables()
    {
        string normalizedSql = NormalizeSql(ReadAllMigrations());

        foreach (string expected in RlsEnabledTables)
        {
            Assert.True(
                normalizedSql.Contains(expected, StringComparison.Ordinal),
                $"Expected migration statement was not found: \"{expected};\"");
        }
    }

    [Fact]
    public void Migrations_DefineRankingsViewWithSecurityInvoker()
    {
        string normalizedSql = NormalizeSql(ReadAllMigrations());

        Assert.Contains("create or replace view public.place_rankings_view", normalizedSql, StringComparison.Ordinal);
        Assert.Contains("security_invoker = true", normalizedSql, StringComparison.Ordinal);
    }

    [Fact]
    public void Migrations_ExposeRequiredSecurityDefinerRpcs()
    {
        string normalizedSql = NormalizeSql(ReadAllMigrations());

        string[] expectedFunctions =
        [
            "create or replace function public.verify_admin_code(p_code text)",
            "create or replace function public.promote_to_admin(p_code text)",
            "create or replace function public.resolve_username_email(p_username text)",
            "create or replace function private.is_admin()",
        ];

        foreach (string expected in expectedFunctions)
        {
            Assert.True(
                normalizedSql.Contains(expected, StringComparison.Ordinal),
                $"Expected RPC definition was not found: \"{expected}\"");
        }
    }

    [Fact]
    public void SupabaseAndScripts_ContainNoHardcodedAdminSecretOrServiceRoleJwt()
    {
        string supabaseDirectory = Path.Combine(RepoRoot, "supabase");
        string scriptsDirectory = Path.Combine(RepoRoot, "scripts");

        Assert.True(Directory.Exists(supabaseDirectory), "Expected the supabase/ directory to exist.");
        Assert.True(Directory.Exists(scriptsDirectory), "Expected the scripts/ directory to exist.");

        string[] files =
        [
            .. Directory.EnumerateFiles(supabaseDirectory, "*", SearchOption.AllDirectories),
            .. Directory.EnumerateFiles(scriptsDirectory, "*", SearchOption.AllDirectories),
        ];

        Assert.NotEmpty(files);

        foreach (string file in files)
        {
            string relativePath = Path.GetRelativePath(RepoRoot, file);
            string content = File.ReadAllText(file);

            Assert.False(
                content.Contains("ISKOLAR", StringComparison.Ordinal),
                $"Forbidden hardcoded legacy admin code detected in {relativePath}.");
            Assert.False(
                JwtPattern.IsMatch(content),
                $"Possible hardcoded JWT/service-role token detected in {relativePath}.");
        }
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

    private static string ReadAllMigrations()
    {
        StringBuilder builder = new();

        foreach (string relativePath in RequiredSqlAssets)
        {
            if (relativePath.EndsWith("seed.sql", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            builder.AppendLine(File.ReadAllText(Path.Combine(RepoRoot, relativePath)));
        }

        return builder.ToString();
    }

    private static string NormalizeSql(string sql)
    {
        return Regex.Replace(sql, @"\s+", " ").ToLowerInvariant();
    }

    private static HashSet<string> CollectColumn(List<Dictionary<string, string>> rows, string column)
    {
        HashSet<string> values = new(StringComparer.Ordinal);

        foreach (Dictionary<string, string> row in rows)
        {
            Assert.True(row.TryGetValue(column, out string? value), $"Seeded row is missing column \"{column}\".");
            values.Add(value!);
        }

        return values;
    }

    /// <summary>
    /// Parses every <c>insert into public.places (...) values (...)</c> row from
    /// <c>supabase/seed.sql</c>. Handles SQL string literals (including doubled
    /// single quotes) and parentheses inside values such as the budget labels.
    /// </summary>
    private static List<Dictionary<string, string>> ParseSeededPlaces()
    {
        string sql = File.ReadAllText(Path.Combine(RepoRoot, "supabase", "seed.sql"));
        List<Dictionary<string, string>> rows = [];
        int searchIndex = 0;

        while (true)
        {
            int insertIndex = sql.IndexOf("insert into public.places", searchIndex, StringComparison.OrdinalIgnoreCase);
            if (insertIndex < 0)
            {
                break;
            }

            int columnListStart = sql.IndexOf('(', insertIndex);
            Assert.True(columnListStart > insertIndex, "Could not find the column list of an insert into public.places statement.");
            int columnListEnd = FindClosingParen(sql, columnListStart);

            string columnText = sql.Substring(columnListStart + 1, columnListEnd - columnListStart - 1);
            List<string> columns = SplitTopLevel(columnText, ',')
                .Select(column => Unquote(column.Trim()).Trim().ToLowerInvariant())
                .ToList();

            int valuesIndex = sql.IndexOf("values", columnListEnd, StringComparison.OrdinalIgnoreCase);
            Assert.True(valuesIndex > columnListEnd, "Could not find a values clause after the public.places column list.");

            int statementEnd = FindStatementEnd(sql, valuesIndex);
            string valuesClause = sql.Substring(
                valuesIndex + "values".Length,
                statementEnd - valuesIndex - "values".Length);

            foreach (string tuple in ExtractTuples(valuesClause))
            {
                List<string> fields = SplitTopLevel(tuple, ',');
                Assert.True(
                    fields.Count == columns.Count,
                    $"Seeded place tuple has {fields.Count} field(s) but {columns.Count} column(s) were declared.");

                Dictionary<string, string> row = new(StringComparer.Ordinal);

                for (int i = 0; i < columns.Count; i++)
                {
                    row[columns[i]] = Unquote(fields[i].Trim());
                }

                rows.Add(row);
            }

            searchIndex = statementEnd;
        }

        return rows;
    }

    private static List<string> ExtractTuples(string valuesClause)
    {
        List<string> tuples = [];
        int i = 0;

        while (i < valuesClause.Length)
        {
            char current = valuesClause[i];

            if (char.IsWhiteSpace(current) || current == ',')
            {
                i++;
                continue;
            }

            if (current != '(')
            {
                // Reached trailing clauses such as `on conflict (id) do nothing`.
                break;
            }

            int close = FindClosingParen(valuesClause, i);
            tuples.Add(valuesClause.Substring(i + 1, close - i - 1));
            i = close + 1;
        }

        return tuples;
    }

    private static int FindClosingParen(string text, int openIndex)
    {
        int depth = 0;
        int i = openIndex;

        while (i < text.Length)
        {
            char current = text[i];

            if (current == '\'')
            {
                i = FindStringLiteralEnd(text, i) + 1;
                continue;
            }

            if (current == '(')
            {
                depth++;
            }
            else if (current == ')')
            {
                depth--;

                if (depth == 0)
                {
                    return i;
                }
            }

            i++;
        }

        throw new InvalidOperationException("Unbalanced parentheses while parsing supabase/seed.sql.");
    }

    private static int FindStatementEnd(string text, int startIndex)
    {
        int depth = 0;
        int i = startIndex;

        while (i < text.Length)
        {
            char current = text[i];

            if (current == '\'')
            {
                i = FindStringLiteralEnd(text, i) + 1;
                continue;
            }

            if (current == '(')
            {
                depth++;
            }
            else if (current == ')')
            {
                depth--;
            }
            else if (current == ';' && depth == 0)
            {
                return i;
            }

            i++;
        }

        throw new InvalidOperationException("Unterminated insert statement in supabase/seed.sql.");
    }

    private static int FindStringLiteralEnd(string text, int openingQuoteIndex)
    {
        int i = openingQuoteIndex + 1;

        while (i < text.Length)
        {
            if (text[i] == '\'')
            {
                if (i + 1 < text.Length && text[i + 1] == '\'')
                {
                    i += 2;
                    continue;
                }

                return i;
            }

            i++;
        }

        throw new InvalidOperationException("Unterminated string literal in supabase/seed.sql.");
    }

    private static List<string> SplitTopLevel(string text, char separator)
    {
        List<string> parts = [];
        StringBuilder current = new();
        int depth = 0;
        int i = 0;

        while (i < text.Length)
        {
            char character = text[i];

            if (character == '\'')
            {
                int end = FindStringLiteralEnd(text, i);
                current.Append(text, i, end - i + 1);
                i = end + 1;
                continue;
            }

            if (character == '(')
            {
                depth++;
            }
            else if (character == ')')
            {
                depth--;
            }

            if (character == separator && depth == 0)
            {
                parts.Add(current.ToString());
                current.Clear();
                i++;
                continue;
            }

            current.Append(character);
            i++;
        }

        parts.Add(current.ToString());

        return parts;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
        {
            return value.Substring(1, value.Length - 2).Replace("''", "'", StringComparison.Ordinal);
        }

        return value;
    }
}
