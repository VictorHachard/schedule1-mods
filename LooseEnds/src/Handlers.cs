using HarmonyLib;
using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.Management;

namespace LooseEnds;

/// <summary>The game looks for a route once the stations have nothing to do: a stuck station goes first.</summary>
[HarmonyPatch(typeof(Packager), nameof(Packager.GetTransitRouteReady))]
internal static class BeforeRoutes
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Packager __instance, ref AdvancedTransitRoute? __result)
    {
        bool wanted = false;
        Mod.Guard("station", () => wanted = Stations.Prepare(__instance));
        if (wanted) __result = null;
    }
}

/// <summary>Containers waiting to be put away are not goods for the routes that start at the station.</summary>
[HarmonyPatch(typeof(AdvancedTransitRoute), nameof(AdvancedTransitRoute.GetItemReadyToMove))]
internal static class OtherRoutes
{
    private static void Prefix(AdvancedTransitRoute __instance, out bool __state)
    {
        bool hidden = false;
        Mod.Guard("hide", () => hidden = Stations.Hide(__instance.Source));
        __state = hidden;
    }

    private static void Postfix(AdvancedTransitRoute __instance, bool __state)
    {
        if (__state) Mod.Guard("show", () => Stations.ShowAgain(__instance.Source));
    }
}

[HarmonyPatch(typeof(Packager), nameof(Packager.UpdateBehaviour))]
internal static class AfterUpdate
{
    // Before the mods that give a free handler something else to do.
    [HarmonyPriority(Priority.First)]
    private static void Postfix(Packager __instance) => Mod.Guard("trip", () => Stations.Start(__instance));
}
