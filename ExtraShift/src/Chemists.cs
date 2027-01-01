using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.UI.Management;
using UnityEngine;
using UnityEngine.UI;

namespace ExtraShift;

/// <summary>
/// Only the clipboard page enforces the limit: the network, the save file and the chemist's work
/// take the whole list. Raising it when the page opens is enough. The page has ten rows, and hides
/// those above the limit by itself.
/// </summary>
[HarmonyPatch(typeof(ChemistConfigPanel), nameof(ChemistConfigPanel.BindInternal))]
internal static class StationPage
{
    private static void Prefix(ChemistConfigPanel __instance, Il2CppSystem.Collections.Generic.List<EntityConfiguration> configs) => Mod.Guard("page", () =>
    {
        int limit = Math.Min(Mod.Limit, __instance.StationsUI.Entries.Length);
        foreach (var c in configs)
        {
            var chemist = c?.TryCast<ChemistConfiguration>();
            // A longer list than the limit (setting lowered since) is kept whole.
            if (chemist != null) chemist.Stations.MaxItems = Math.Max(limit, chemist.Stations.SelectedObjects.Count);
        }
    });
}

/// <summary>The icons above a chemist while the clipboard is in hand. The game has four, each in its frame.</summary>
[HarmonyPatch(typeof(ChemistUIElement), nameof(ChemistUIElement.RefreshUI))]
internal static class StationIcons
{
    private static void Prefix(ChemistUIElement __instance) => Mod.Guard("icons", () =>
    {
        var config = __instance.AssignedChemist?.configuration;
        if (config == null) return;
        var icons = __instance.StationsIcons;
        int count = Math.Max(Rules.GameLimit, config.Stations.SelectedObjects.Count);
        if (icons.Length == Rules.GameLimit && count == Rules.GameLimit) return;
        if (icons.Length < count) __instance.StationsIcons = icons = Extend(icons, count);
        for (int i = 0; i < icons.Length; i++)
        {
            var frame = icons[i].transform.parent.Cast<RectTransform>();
            frame.gameObject.SetActive(i < count);
            if (i >= count) continue;
            var (x, y, scale) = Rules.Icon(i, count);
            frame.anchoredPosition = new Vector2(x, y);
            frame.localScale = new Vector3(scale, scale, 1f);
        }
    });

    private static Il2CppReferenceArray<Image> Extend(Il2CppReferenceArray<Image> now, int wanted)
    {
        var all = new Il2CppReferenceArray<Image>(wanted);
        var model = now[0].transform;
        for (int i = 0; i < wanted; i++)
        {
            if (i < now.Length) { all[i] = now[i]; continue; }
            var frame = UnityEngine.Object.Instantiate(model.parent.gameObject, model.parent.parent);
            all[i] = frame.transform.GetChild(model.GetSiblingIndex()).GetComponent<Image>();
        }
        return all;
    }
}
