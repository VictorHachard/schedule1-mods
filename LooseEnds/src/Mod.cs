using Il2CppFishNet;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(LooseEnds.Mod), "Loose Ends", LooseEnds.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace LooseEnds;

public sealed class Mod : MelonMod
{
    public const string Version = "1.0.0";
    private const float LookSeconds = 0.25f;

    internal static MelonLogger.Instance Log = null!;
    internal static MelonPreferences_Entry<float> Patience = null!;
    internal static MelonPreferences_Entry<bool> Notify = null!;

    private static readonly HashSet<string> Reported = new();
    private static bool _inGame;
    private float _next;

    internal static bool IsHostInGame =>
        _inGame && InstanceFinder.IsServer && Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsGameLoaded;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        var c = MelonPreferences.CreateCategory("LooseEnds", "Loose Ends");
        Patience = c.CreateEntry("Patience", 20f, "Patience", "Seconds a station waits for its usual routes before the handler steps in.");
        Notify = c.CreateEntry("Notifications", true, "Notifications", "When a station can't be finished, once a day.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        _inGame = sceneName == "Main";
        Stations.Reset();
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (!_inGame || Time.time < _next) return;
        _next = Time.time + LookSeconds;
        Guard("stations", () => { if (IsHostInGame) Stations.Tick(); });
    }

    /// <summary>A failure is logged once per place and never reaches the game.</summary>
    internal static void Guard(string where, Action action)
    {
        try { action(); }
        catch (Exception e)
        {
            if (Reported.Add(where + e.GetType().Name)) Log.Error($"[{where}] {e}");
        }
    }
}
