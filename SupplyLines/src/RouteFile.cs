using System.Text.Json;

namespace SupplyLines;

/// <summary>One route as saved. Both ends are the game's own identifiers; an end not chosen yet is empty.</summary>
public sealed record SavedRoute(string From, string To, int Mode, List<string> Items);

/// <summary>SupplyLines.json, in the save's folder: the routes of each place, by its code.</summary>
public static class RouteFile
{
    private sealed class Document
    {
        public int Version { get; set; } = 1;
        public SortedDictionary<string, List<SavedRoute>> Places { get; set; } = new(StringComparer.Ordinal);
    }

    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    public static string Write(IReadOnlyDictionary<string, List<SavedRoute>> places)
    {
        var doc = new Document();
        foreach (var (code, routes) in places) if (routes.Count > 0) doc.Places[code] = routes;
        return JsonSerializer.Serialize(doc, Pretty);
    }

    public static Dictionary<string, List<SavedRoute>> Read(string json)
    {
        var doc = JsonSerializer.Deserialize<Document>(json) ?? new Document();
        if (doc.Version != 1) throw new InvalidDataException($"unknown version {doc.Version}");
        return doc.Places.ToDictionary(p => p.Key, p => p.Value.Select(r => r with { From = r.From ?? "", To = r.To ?? "", Items = r.Items ?? new() }).ToList());
    }

    /// <summary>The routes to copy from the handlers: those with both ends that the place does not have yet, up to its limit.</summary>
    public static List<SavedRoute> Missing(IReadOnlyList<SavedRoute> have, IEnumerable<SavedRoute> handlers, int limit)
    {
        static string Key(SavedRoute r) => $"{r.From}>{r.To}|{r.Mode}|{string.Join(",", r.Items.OrderBy(x => x, StringComparer.Ordinal))}";
        var seen = have.Select(Key).ToHashSet();
        var add = new List<SavedRoute>();
        foreach (var r in handlers)
        {
            if (have.Count + add.Count >= limit) break;
            if (r.From != "" && r.To != "" && seen.Add(Key(r))) add.Add(r);
        }
        return add;
    }
}
