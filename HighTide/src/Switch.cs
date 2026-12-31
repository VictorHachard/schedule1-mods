using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.UI.Settings;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;

namespace HighTide;

/// <summary>One more switch on the game's graphics page, under its own.</summary>
[HarmonyPatch(typeof(SSRToggle), nameof(SSRToggle.Start))]
internal static class Switch
{
    private const string Name = "HighTide";
    // The main menu and the pause menu each have their page.
    private static readonly List<(UIToggle Toggle, TextMeshProUGUI Label)> Rows = new();

    private static string Label => LocalizationSettings.SelectedLocale?.Identifier.Code?.StartsWith("fr") == true ? "Nouvel océan" : "New Ocean";

    private static void Postfix(SSRToggle __instance) => Mod.Guard("settings", () => Add(__instance));

    private static void Add(SSRToggle model)
    {
        var page = model.transform.parent;
        if (page.Find(Name) != null) return;
        var row = UnityEngine.Object.Instantiate(model.gameObject, page);
        row.name = Name;
        row.transform.SetSiblingIndex(model.transform.GetSiblingIndex() + 1);
        // What ties the copy to the reflections setting goes at once.
        UnityEngine.Object.DestroyImmediate(row.GetComponent<SSRToggle>());
        var toggle = row.GetComponent<UIToggle>();
        toggle.OnChanged.RemoveAllListeners();

        var texts = row.GetComponentsInChildren<LocalizeStringEvent>(true);
        var label = texts[0].GetComponent<TextMeshProUGUI>();
        UnityEngine.Object.DestroyImmediate(texts[0]);
        label.text = Label;

        toggle.SetStateWithoutNotify(Mod.On);
        toggle.OnChanged.AddListener((UnityAction<bool>)(on => Mod.Guard("switch", () => Mod.On = on)));
        Rows.Add((toggle, label));
    }

    public static void Tick()
    {
        for (int i = Rows.Count - 1; i >= 0; i--)
        {
            var (toggle, label) = Rows[i];
            if (toggle == null || label == null) { Rows.RemoveAt(i); continue; }
            if (toggle.state != Mod.On) toggle.SetStateWithoutNotify(Mod.On);
            if (label.text != Label) label.text = Label;
        }
    }
}
