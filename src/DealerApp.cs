using HarmonyLib;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI.Phone.Messages;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Components;

namespace DealerLogistics;

/// <summary>One line in the game's Dealers app: what the dealer is doing.</summary>
[HarmonyPatch(typeof(DealerManagementApp), nameof(DealerManagementApp.SetDisplayedDealer))]
internal static class DealerApp
{
    private static TextMeshProUGUI? _label;
    private static float _next;

    private static void Postfix(DealerManagementApp __instance) => Mod.Guard("dealer app", () => Refresh(__instance));

    public static void Tick()
    {
        if (Time.time < _next || _label == null) return;
        _next = Time.time + 0.5f;
        var app = PlayerSingleton<DealerManagementApp>.Instance;
        if (app != null && app._isOpen) Refresh(app);
    }

    private static void Refresh(DealerManagementApp app)
    {
        if (app.SelectedDealer == null) return;
        if (_label == null) _label = Build(app);
        string status = Dispatcher.StatusOf(app.SelectedDealer);
        if (_label.text != status) _label.text = status;
    }

    // A copy of the app's own row, so that it follows the game's look.
    private static TextMeshProUGUI Build(DealerManagementApp app)
    {
        var row = UnityEngine.Object.Instantiate(app.AssignCustomerButton.gameObject, app.AssignCustomerButton.transform.parent);
        row.name = "DealerLogistics";
        foreach (var s in row.GetComponentsInChildren<LocalizeStringEvent>(true)) UnityEngine.Object.DestroyImmediate(s);
        foreach (var s in row.GetComponentsInChildren<Selectable>(true)) UnityEngine.Object.DestroyImmediate(s);
        row.transform.Find("Image")?.gameObject.SetActive(false);
        // Right under the inventory card, with that card's background.
        var card = app._inventoryEntryContainer.transform;
        while (card.parent != null && card.parent != row.transform.parent) card = card.parent;
        row.transform.SetSiblingIndex(card.GetSiblingIndex() + 1);
        var look = card.GetComponentInChildren<Image>(true);
        var background = row.GetComponent<Image>();
        background.sprite = look.sprite;
        background.color = look.color;
        background.material = look.material;
        row.SetActive(true);
        var label = row.GetComponentInChildren<TextMeshProUGUI>(true);
        label.color = Color.white;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 26f;
        return label;
    }
}
