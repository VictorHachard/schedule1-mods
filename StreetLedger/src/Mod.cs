using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(StreetLedger.Mod), "Street Ledger", StreetLedger.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace StreetLedger;

public sealed class Mod : MelonMod
{
    public const string Version = "1.0.1";
    private const float LookSeconds = 1f;

    internal static MelonLogger.Instance Log = null!;
    private static readonly HashSet<string> Reported = new();
    private static bool _inGame;
    private float _next;

    internal static bool IsInGame => _inGame && Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsGameLoaded;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        _inGame = sceneName == "Main";
        Book.Reset();
        PhoneApp.Reset();
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (!_inGame || Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + LookSeconds;
        if (!IsInGame) return;
        Guard("book", Book.Tick);
        Guard("app", PhoneApp.Tick);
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
