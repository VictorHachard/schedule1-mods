using System.Text.Json;

namespace DealerLogistics;

/// <summary>Who may use one storage: everyone, or a list of dealer IDs, and from how much cash. Knows nothing of the game.</summary>
public sealed class Access
{
    private const string Everyone = "*";
    private readonly HashSet<string> _ids = new();

    public bool All { get; private set; }
    public bool Nobody => !All && _ids.Count == 0;

    /// <summary>What this storage allows when never touched. Unknown (null) until it is seen in the game.</summary>
    public bool? DefaultAll { get; set; }

    /// <summary>For a safe: the cash that sends a dealer there. Null follows the general setting.</summary>
    public int? MinCash { get; set; }

    private bool IsDefault => DefaultAll == All && _ids.Count == 0 && MinCash == null;

    public Access(bool all = false) => All = all;

    public bool Allows(string id) => All || _ids.Contains(id);

    public void SetAll(bool all)
    {
        All = all;
        _ids.Clear();
    }

    /// <summary>Unticking one dealer while everyone is allowed keeps the others, as listed on the page.</summary>
    public void Set(string id, bool allowed, IEnumerable<string> hired)
    {
        if (All && !allowed)
        {
            All = false;
            _ids.UnionWith(hired);
        }
        if (allowed) { if (!All) _ids.Add(id); }
        else _ids.Remove(id);
    }

    // ---- file ----

    private sealed class Document
    {
        public int Version { get; set; } = 1;
        public Dictionary<string, List<string>> Storages { get; set; } = new();
        public Dictionary<string, int> MinCash { get; set; } = new();
        public List<string> Districts { get; set; } = new();
    }

    /// <param name="districts">The dealers in charge of their whole district.</param>
    public static string Write(IReadOnlyDictionary<string, Access> all, IEnumerable<string>? districts = null)
    {
        var doc = new Document();
        if (districts != null) doc.Districts.AddRange(districts.OrderBy(x => x));
        foreach (var (guid, access) in all)
        {
            if (access.IsDefault) continue;
            doc.Storages[guid] = access.All ? new List<string> { Everyone } : access._ids.OrderBy(x => x).ToList();
            if (access.MinCash is { } min) doc.MinCash[guid] = min;
        }
        return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
    }

    public static HashSet<string> ReadDistricts(string json) => new((JsonSerializer.Deserialize<Document>(json) ?? new Document()).Districts);

    public static Dictionary<string, Access> Read(string json)
    {
        var doc = JsonSerializer.Deserialize<Document>(json) ?? new Document();
        var all = new Dictionary<string, Access>();
        foreach (var (guid, ids) in doc.Storages)
        {
            var access = new Access(ids.Contains(Everyone));
            if (!access.All) access._ids.UnionWith(ids);
            if (doc.MinCash.TryGetValue(guid, out int min)) access.MinCash = Math.Max(1, min);
            all[guid] = access;
        }
        return all;
    }
}
