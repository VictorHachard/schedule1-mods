using System.Text.Json;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using MelonLoader.Utils;
using Shared;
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

        var saved = File.Read(json => JsonSerializer.Deserialize<List<Stock>>(json) ?? new(), out string? problem);
        if (problem != null) Mod.Log.Warning(problem);
        if (saved == null) return;
        _all = saved;
        Mod.Log.Msg($"{_all.Count} stock lists loaded.");
    }

    private static SaveFile File => new(Singleton<LoadManager>.Instance.LoadedGameFolderPath, "AutoDeliveries.json", Path.Combine(MelonEnvironment.UserDataDirectory, "AutoDeliveries"));

    private static void Save()
    {
        if (!_loaded || !Mod.IsHostInGame) return;
        File.Write(JsonSerializer.Serialize(_all, new JsonSerializerOptions { WriteIndented = true }));
    }
}
