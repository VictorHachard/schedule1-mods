using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ExtraShift.Mod), "Extra Shift", ExtraShift.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ExtraShift;

public sealed class Mod : MelonMod
{
    public const string Version = "1.0.0";

    internal static MelonLogger.Instance Log = null!;
    private static MelonPreferences_Entry<int> _stations = null!;
    private static readonly HashSet<string> Reported = new();

    internal static int Limit => Rules.Limit(_stations.Value);

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        var c = MelonPreferences.CreateCategory("ExtraShift", "Extra Shift");
        _stations = c.CreateEntry("ChemistStations", 6, "Stations per chemist", "The game gives 4. From 4 to 8.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName) => Reported.Clear();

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
