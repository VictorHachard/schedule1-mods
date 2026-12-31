using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(HighTide.Mod), "High Tide", HighTide.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace HighTide;

public sealed class Mod : MelonMod
{
    public const string Version = "1.0.0";
    private const float LookSeconds = 1f;

    internal static MelonLogger.Instance Log = null!;
    private static readonly HashSet<string> Reported = new();
    private static MelonPreferences_Category _settings = null!;
    private static MelonPreferences_Entry<bool> _on = null!;
    private static bool _inGame;
    private static float _next;

    /// <summary>The switch in the game's graphics settings.</summary>
    internal static bool On
    {
        get => _on.Value;
        set
        {
            if (_on.Value == value) return;
            _on.Value = value;
            _settings.SaveToFile(false);
            _next = 0f;
        }
    }

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        _settings = MelonPreferences.CreateCategory("HighTide", "High Tide");
        _on = _settings.CreateEntry("Ocean", true, "New ocean", "Also in the game: Settings, Graphics.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        Guard("leave", Sea.Leave);
        _inGame = sceneName == "Main";
        _next = 0f;
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + LookSeconds;
        Guard("switch", Switch.Tick);
        if (_inGame) Guard("sea", Sea.Tick);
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
