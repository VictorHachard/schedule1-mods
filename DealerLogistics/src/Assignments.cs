using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.Persistence;
using UnityEngine.Events;

namespace DealerLogistics;

/// <summary>
/// The choices made on the clipboard, by the unique ID the game gives each piece of furniture.
/// They live in the save folder, so they follow the save and its backups.
/// </summary>
internal static class Assignments
{
    private const string FileName = "DealerLogistics.json";
    private static Dictionary<string, Access> _all = new();
    private static UnityAction? _onSaved;
    private static bool _loaded;

    /// <summary>The IDs of the dealers in charge of their whole district.</summary>
    public static HashSet<string> Districts { get; private set; } = new();

    public static void Reset()
    {
        _all = new();
        Districts = new();
        _loaded = false;
    }

    /// <summary>Safes are open to every dealer until told otherwise, shelves to none.</summary>
    public static Access For(PlaceableStorageEntity entity)
    {
        string guid = entity.GUID.ToString();
        bool all = Storages.IsVault(entity);
        if (!_all.TryGetValue(guid, out var access)) _all[guid] = access = new Access(all);
        access.DefaultAll = all;
        return access;
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        // The game deletes files it doesn't know from the save folder each time it saves,
        // so ours is written again right after.
        if (_onSaved == null) _onSaved = (UnityAction)(() => Mod.Guard("save", Save));
        var saves = Singleton<SaveManager>.Instance;
        saves.onSaveComplete.RemoveListener(_onSaved);
        saves.onSaveComplete.AddListener(_onSaved);

        string path = FilePath;
        if (!File.Exists(path)) return;
        string json = File.ReadAllText(path);
        _all = Access.Read(json);
        Districts = Access.ReadDistricts(json);
        Mod.Log.Msg($"{_all.Count} storage settings loaded.");
    }

    private static string FilePath => Path.Combine(Singleton<LoadManager>.Instance.LoadedGameFolderPath, FileName);

    private static void Save()
    {
        // Leaving the game, or a client in someone else's: nothing of ours to write.
        if (!_loaded || !Dispatcher.GameReady) return;
        string path = FilePath;
        File.WriteAllText(path + ".tmp", Access.Write(_all, Districts));
        File.Move(path + ".tmp", path, true);
    }
}
