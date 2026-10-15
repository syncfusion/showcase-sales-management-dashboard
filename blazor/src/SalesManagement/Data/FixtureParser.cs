// Mirrors the reference's src/data/loadFixtures.ts (the pure part: parse, validate, rebase; fetching is done by the UI)
using System.Text.Json;
using System.Text.Json.Nodes;
using SalesManagement.Domain;

namespace SalesManagement.Data;

public sealed class FixtureException(string message, Exception? inner = null) : Exception(message, inner);

public static class FixtureParser
{
    /// <summary>The fixture file names (without .json), fetched from data/&lt;name&gt;.json.</summary>
    public static readonly IReadOnlyList<string> Files =
        ["manifest", "jobTitles", "employees", "outlets", "clients", "productCategories", "products", "orders", "orderItems", "appointments"];

    /// <summary>The reference message for a file that could not be fetched (HTTP status).</summary>
    public static string LoadFailedMessage(string name, int status) => $"The demo data file {name}.json could not be loaded ({status}).";

    /// <summary>Builds SalesData from the ten JSON texts keyed by file name, validates it, and rebases dates to <paramref name="today"/>.</summary>
    public static SalesData Parse(IReadOnlyDictionary<string, string> jsonByName, DateTime today)
    {
        var obj = new JsonObject();
        foreach (var name in Files)
        {
            if (!jsonByName.TryGetValue(name, out var text)) continue;
            try { obj[name] = JsonNode.Parse(text); }
            catch (JsonException ex) { throw new FixtureException($"The demo data file {name}.json could not be loaded ({ex.Message}).", ex); }
        }
        SalesData? data;
        try { data = obj.Deserialize<SalesData>(Json.Options); }
        catch (JsonException ex) { throw new FixtureException($"The demo data is invalid: {ex.Message}", ex); }
        return ValidateAndRebase(data!, today);
    }

    /// <summary>Validates already-deserialized data and rebases dates to <paramref name="today"/>.</summary>
    public static SalesData ValidateAndRebase(SalesData data, DateTime today)
    {
        var problems = FixtureValidator.ValidateFixtures(data);
        if (problems.Count > 0) throw new FixtureException($"The demo data is invalid: {problems[0]}");
        return Rebasing.Rebase(data, today);
    }
}
