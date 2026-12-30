using HarmonyLib;
using Il2CppFishNet;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DealerLogistics;

/// <summary>
/// Fills the clipboard's page for storages, which the game leaves blank, with the list of
/// dealers to tick. Drawn with the page's own font, ink and frame.
/// </summary>
[HarmonyPatch(typeof(ManagementInterface), nameof(ManagementInterface.InitializeConfigPanel))]
internal static class ClipboardPage
{
    private const float Width = 330f, MaxRow = 46f, Top = -8f, Header = 40f, Footer = 60f;

    private static void Postfix(ManagementInterface __instance) => Mod.Guard("clipboard", () => Fill(__instance));

    private static void Fill(ManagementInterface page)
    {
        if (page.loadedPanel == null || !InstanceFinder.IsServer || !Dispatcher.GameReady) return;
        var stores = new List<PlaceableStorageEntity>();
        foreach (var c in page.Configurables)
        {
            var store = c.TryCast<PlaceableStorageEntity>();
            if (store == null || !Storages.CanBeUsed(store)) return;
            stores.Add(store);
        }
        if (stores.Count == 0) return;

        Assignments.EnsureLoaded();
        var access = stores.Select(Assignments.For).ToList();
        var hired = new List<Dealer>();
        foreach (var d in Dealer.AllPlayerDealers) if (d != null && d.IsRecruited) hired.Add(d);
        var ids = hired.Select(d => d.ID).ToList();

        var root = page.loadedPanel.transform;
        var ink = page.NothingSelectedLabel;
        var frame = page.RenameButton.transform.Find("SelectedFrame")?.GetComponent<Image>();
        bool vaults = stores.All(Storages.IsVault);

        Label(root, ink, vaults ? Text.WhoStores : Text.WhoTakes, 24f, 0f, Top, Width, Header, TextAlignmentOptions.Center);
        int rows = hired.Count + (vaults ? 2 : 1);
        float row = Math.Min(MaxRow, (475f - Header - Footer) / rows);

        var refresh = new List<Action>();
        void Line(int index, string name, Sprite? face, Func<bool> ticked, Action<bool> set)
        {
            float y = Top - Header - index * row;
            var line = Box(root, "Row", 0f, y, Width, row - 4f, null, new Color(0f, 0f, 0f, 0.05f));
            float size = Math.Min(row - 14f, 30f);
            var box = Box(line.transform, "Box", -Width / 2f + 24f, -(row - 4f - size) / 2f, size, size, frame?.sprite, ink.color);
            if (frame != null) box.type = frame.type;
            var tick = Box(box.transform, "Tick", 0f, -size * 0.25f, size * 0.5f, size * 0.5f, null, ink.color);
            if (face != null) Box(line.transform, "Face", -Width / 2f + 62f, -(row - 4f - size) / 2f, size, size, face, Color.white);
            Label(line.transform, ink, name, 22f, 46f, 0f, Width - 100f, row - 4f, TextAlignmentOptions.MidlineLeft);
            tick.raycastTarget = box.raycastTarget = false;
            var button = line.gameObject.AddComponent<Button>();
            button.targetGraphic = line;
            button.onClick.AddListener((UnityAction)(() => Mod.Guard("clipboard", () =>
            {
                set(!ticked());
                foreach (var r in refresh) r();
                Storages.ScanAll();
            })));
            void Show() => tick.gameObject.SetActive(ticked());
            Show();
            refresh.Add(Show);
        }

        // Several storages selected: a tick means all of them, and a click sets them all alike.
        Line(0, Text.Everyone, null, () => access.All(a => a.All), on => access.ForEach(a => a.SetAll(on)));
        for (int i = 0; i < hired.Count; i++)
        {
            var d = hired[i];
            Line(i + 1, d.FirstName, d.MugshotSprite, () => access.All(a => a.Allows(d.ID)), on => access.ForEach(a => a.Set(d.ID, on, ids)));
        }
        if (vaults) Minimum(root, ink, access, Top - Header - (hired.Count + 1) * row, row - 4f);
        Label(root, ink, vaults ? Text.VaultHint : Text.ShelfHint, 17f, 0f, Top - Header - rows * row, Width, Footer, TextAlignmentOptions.Center);
    }

    /// <summary>The cash from which dealers come to this safe, with a button on each side.</summary>
    private static void Minimum(Transform root, TextMeshProUGUI ink, List<Access> access, float y, float height)
    {
        var line = Box(root, "Minimum", 0f, y, Width, height, null, new Color(0f, 0f, 0f, 0.05f));
        line.raycastTarget = false;
        Label(line.transform, ink, Text.DropFrom, 22f, -92f, 0f, 126f, height, TextAlignmentOptions.MidlineLeft);
        var amount = Label(line.transform, ink, "", 22f, 60f, 0f, 92f, height, TextAlignmentOptions.Midline);
        int Current(Access a) => a.MinCash ?? Mod.MinCash.Value;
        // Several safes with different amounts: shown as such, and a click aligns them on the first.
        void Show() => amount.text = access.All(a => Current(a) == Current(access[0])) ? $"${Current(access[0]):N0}" : "...";
        void Step(string sign, float x, bool up)
        {
            float size = Math.Min(height - 6f, 34f);
            var box = Box(line.transform, up ? "More" : "Less", x, -(height - size) / 2f, size, size, null, new Color(0f, 0f, 0f, 0.1f));
            Label(box.transform, ink, sign, 26f, 0f, 0f, size, size, TextAlignmentOptions.Midline);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            button.onClick.AddListener((UnityAction)(() => Mod.Guard("clipboard", () =>
            {
                int next = Rules.NextAmount(Current(access[0]), up);
                access.ForEach(a => a.MinCash = next);
                Show();
            })));
        }
        Step("-", -8f, false);
        Step("+", 128f, true);
        Show();
    }

    private static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        var rect = go.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static Image Box(Transform parent, string name, float x, float y, float w, float h, Sprite? sprite, Color color)
    {
        var image = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        if (sprite != null) image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI Label(Transform parent, TextMeshProUGUI like, string text, float size, float x, float y, float w, float h, TextAlignmentOptions align)
    {
        var label = Place(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = like.font;
        label.color = like.color;
        label.text = text;
        label.alignment = align;
        label.raycastTarget = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 10f;
        label.fontSizeMax = size;
        return label;
    }
}
