using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using Il2CppFishNet;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.UI.Phone.Messages;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace DealerLogistics;

/// <summary>
/// The game's Dealers app: one line for what the dealer is doing, room for more customers,
/// and a button to hand over a whole district.
/// </summary>
[HarmonyPatch(typeof(DealerManagementApp), nameof(DealerManagementApp.SetDisplayedDealer))]
internal static class DealerApp
{
    private const int GameLimit = 10;
    private const float ListHeight = 613f, Gap = 4f;

    private static TextMeshProUGUI? _label, _title, _district;
    private static GameObject? _button;
    private static float _next;
    private static string _drawn = "";

    // The app fills as many rows as it has.
    private static void Prefix(DealerManagementApp __instance, Dealer dealer) => Mod.Guard("dealer rows", () => { if (dealer != null) AddRows(__instance, Districts.Limit(dealer)); });

    private static void Postfix(DealerManagementApp __instance) => Mod.Guard("dealer app", () =>
    {
        _drawn = Content(__instance.SelectedDealer);
        Refresh(__instance);
        Fit(__instance);
    });

    public static void Tick()
    {
        if (Time.time < _next || _label == null) return;
        _next = Time.time + 0.25f;
        var app = PlayerSingleton<DealerManagementApp>.Instance;
        if (app == null || !app._isOpen || app.SelectedDealer == null) return;
        // The game only draws the page when it opens: a customer added a moment later, a sale or a
        // deposit would not show. Left alone while the player is choosing in a list.
        if (Content(app.SelectedDealer) != _drawn && !app._dropdown.IsExpanded && !app.CustomerSelector.gameObject.activeInHierarchy)
            app.SetDisplayedDealer(app.SelectedDealer);
        else Refresh(app);
    }

    /// <summary>What the page shows of a dealer, to know when it has changed.</summary>
    private static string Content(Dealer? dealer)
    {
        if (dealer == null) return "";
        var text = new StringBuilder(dealer.ID).Append('|').Append((int)dealer.Cash);
        foreach (var c in dealer.AssignedCustomers) if (c != null && c.NPC != null) text.Append('|').Append(c.NPC.ID);
        foreach (var s in dealer.GetAllSlots()) if (s.ItemInstance != null) text.Append('|').Append(s.ItemInstance.ID).Append(s.Quantity);
        return text.ToString();
    }

    private static void Refresh(DealerManagementApp app)
    {
        var dealer = app.SelectedDealer;
        if (dealer == null) return;
        if (_label == null) _label = Build(app);
        if (_button == null) BuildDistrict(app);
        Show(_label, Dispatcher.StatusOf(dealer));
        Retitle(dealer);
        // The list of choices belongs to the host, like the trips.
        _button!.SetActive(InstanceFinder.IsServer);
        Show(_district!, Text.District(Assignments.Districts.Contains(dealer.ID)));
        app.AssignCustomerButton.gameObject.SetActive(dealer.AssignedCustomers.Count < Districts.Limit(dealer));
    }

    private static void Retitle(Dealer dealer) =>
        Show(_title!, Regex.Replace(_title!.text, @"/\d+\)", $"/{Districts.Limit(dealer)})"));

    private static void Show(TextMeshProUGUI label, string text)
    {
        if (label.text != text) label.text = text;
    }

    // ---- customers ----

    private static void AddRows(DealerManagementApp app, int wanted)
    {
        var rows = app.CustomerEntries;
        if (rows.Length >= wanted) return;
        var all = new Il2CppReferenceArray<RectTransform>(wanted);
        for (int i = 0; i < wanted; i++)
            all[i] = i < rows.Length ? rows[i] : UnityEngine.Object.Instantiate(rows[0].gameObject, rows[0].parent).GetComponent<RectTransform>();
        app.CustomerEntries = all;
    }

    /// <summary>Ten rows keep the game's look. More are drawn smaller, so that the page still fits the phone.</summary>
    private static void Fit(DealerManagementApp app)
    {
        int count = app.SelectedDealer == null ? 0 : app.SelectedDealer.AssignedCustomers.Count;
        float height = count <= GameLimit ? 55f : ListHeight / count - Gap;
        float scale = height / 55f;
        foreach (var row in app.CustomerEntries)
        {
            var size = row.sizeDelta;
            row.sizeDelta = new Vector2(size.x, height);
            foreach (var name in new[] { "Mugshot", "Remove" })
            {
                var part = row.Find(name);
                if (part != null) part.localScale = new Vector3(scale, scale, 1f);
            }
            var label = row.Find("Name")?.GetComponent<TextMeshProUGUI>();
            if (label != null) label.fontSize = 28f * Math.Max(scale, 0.8f);
        }
        var list = app.CustomerEntries[0].parent;
        var layout = list.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.spacing = count <= GameLimit ? 7f : Gap;
        LayoutRebuilder.MarkLayoutForRebuild(list.Cast<RectTransform>());
    }

    // The button shares the line of the title, which moves to the left.
    private static void BuildDistrict(DealerManagementApp app)
    {
        _title = app._assignedCustomers.GetComponent<TextMeshProUGUI>();
        // The game writes its own limit of ten again whenever the text is translated, a moment after
        // the page opens. Corrected in the same frame, before it can be seen.
        app._assignedCustomers.OnUpdateString.AddListener((UnityAction<string>)(_ => Mod.Guard("customer title", () =>
        {
            var d = PlayerSingleton<DealerManagementApp>.Instance.SelectedDealer;
            if (d != null) Retitle(d);
        })));
        _title.alignment = TextAlignmentOptions.MidlineLeft;
        _title.margin = new Vector4(6f, 0f, 262f, 0f);
        _title.enableAutoSizing = true;
        _title.fontSizeMin = 14f;
        _title.fontSizeMax = 26f;

        var look = app.CustomerEntries[0].GetComponent<Image>();
        _button = new GameObject("DealerLogistics") { layer = _title.gameObject.layer };
        var rect = _button.AddComponent<RectTransform>();
        rect.SetParent(_title.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(254f, 40f);
        var image = _button.AddComponent<Image>();
        image.sprite = look.sprite;
        image.type = look.type;
        image.pixelsPerUnitMultiplier = look.pixelsPerUnitMultiplier;
        image.color = new Color(0.25f, 0.42f, 0.62f);
        var button = _button.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("district", () =>
        {
            var d = PlayerSingleton<DealerManagementApp>.Instance.SelectedDealer;
            if (d == null) return;
            Districts.Set(d, !Assignments.Districts.Contains(d.ID));
            Refresh(PlayerSingleton<DealerManagementApp>.Instance);
        })));

        var text = new GameObject("Label") { layer = _button.layer };
        var area = text.AddComponent<RectTransform>();
        area.SetParent(rect, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(8f, 2f);
        area.offsetMax = new Vector2(-8f, -2f);
        _district = text.AddComponent<TextMeshProUGUI>();
        _district.font = _title.font;
        _district.color = Color.white;
        _district.alignment = TextAlignmentOptions.Center;
        _district.raycastTarget = false;
        _district.enableAutoSizing = true;
        _district.fontSizeMin = 12f;
        _district.fontSizeMax = 24f;
    }

    // ---- status ----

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
