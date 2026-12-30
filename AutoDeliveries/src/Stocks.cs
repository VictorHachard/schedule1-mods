using System.Text.Json;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using UnityEngine.Events;

namespace AutoDeliveries;

/// <summary>The quantities to keep, per shop and property. Stored in the save folder, so they follow the save.</summary>
internal static class Stocks
{
    public sealed class Stock
    {
        public string Shop { get; set; } = "";
        public string Property { get; set; } = "";
        /// <summary>Off: the quantities are kept, but only the player orders.</summary>
        public bool Automatic { get; set; } = true;
        public Dictionary<string, int> Items { get; set; } = new();
    }

    private const string FileName = "AutoDeliveries.json";
    private static List<Stock> _all = new();
    private static UnityAction? _onSaved;
    private static bool _loaded;

    public static IReadOnlyList<Stock> All => _all;

    public static Stock? Find(string shop, string property) =>
        _all.Find(s => s.Shop == shop && s.Property == property);

    public static void Set(string shop, string property, Dictionary<string, int> items, bool automatic)
    {
        _all.RemoveAll(s => s.Shop == shop && s.Property == property);
        if (items.Count > 0) _all.Add(new Stock { Shop = shop, Property = property, Items = items, Automatic = automatic });
    }

    public static void Reset()
    {
        _all = new();
        _loaded = false;
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        // The game deletes files it doesn't know from the save folder each time it saves,
        // so ours is written again right after.
        _onSaved ??= (UnityAction)(() => Mod.Guard("save", Save));
        var saves = Singleton<SaveManager>.Instance;
        saves.onSaveComplete.RemoveListener(_onSaved);
        saves.onSaveComplete.AddListener(_onSaved);

        string path = FilePath;
        if (!File.Exists(path)) return;
        _all = JsonSerializer.Deserialize<List<Stock>>(File.ReadAllText(path)) ?? new();
        Mod.Log.Msg($"{_all.Count} stock lists loaded.");
    }

    private static string FilePath => Path.Combine(Singleton<LoadManager>.Instance.LoadedGameFolderPath, FileName);

    private static void Save()
    {
        if (!_loaded || !Mod.IsHostInGame) return;
        string path = FilePath;
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(_all, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }
}
