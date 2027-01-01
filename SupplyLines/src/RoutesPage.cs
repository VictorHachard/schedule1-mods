using HarmonyLib;
using Il2CppFishNet;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.Management.UI;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.UI.Management;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Prop = Il2CppScheduleOne.Property.Property;

namespace SupplyLines;

/// <summary>
/// The clipboard opened with nothing selected: the routes of the place you stand in.
/// The rows are the game's own, so picking a source, a destination or a filter works as on a handler.
/// </summary>
[HarmonyPatch(typeof(ManagementInterface), nameof(ManagementInterface.UpdateMainLabels))]
internal static class RoutesPage
{
    private const int PerPage = 6;
    private const float Width = 330f, StateHeight = 16f;

    private static GameObject? _root;
    private static Place? _place;
    // Whose route is being picked. A loading dock is outside: the page has to come back all the same.
    private static Prop? _picking;
    private static readonly List<(RouteEntryUI Row, TextMeshProUGUI State)> _rows = new();
    private static TextMeshProUGUI _title = null!, _hint = null!, _number = null!, _copy = null!;
    private static GameObject _add = null!, _previous = null!, _following = null!;
    private static int _page;
    private static float _next;

    private static void Postfix(ManagementInterface __instance) => Mod.Guard("clipboard", () => Show(__instance));

    public static void Reset()
    {
        _root = null;
        _place = null;
        _picking = null;
        _rows.Clear();
        _page = 0;
    }

    /// <summary>The game closes the clipboard to pick a source or a destination, then opens it again wherever the player is.</summary>
    public static void Picking() => _picking = _root != null && _root.activeInHierarchy ? _place?.Property : null;

    /// <summary>The player opens the page: it is about the place they stand in.</summary>
    public static void Opening() => _picking = null;

    private static void Show(ManagementInterface page)
    {
        if (page.Configurables.Count > 0) _picking = null;
        var property = page.Configurables.Count > 0 ? null : _picking ?? OpenPage.Here();
        if (property == null)
        {
            if (_root != null) _root.SetActive(false);
            return;
        }
        if (_root == null) Build(page);
        var place = Places.For(property);
        if (place != _place) { _place = place; _page = 0; }
        page.NothingSelectedLabel.gameObject.SetActive(false);
        _copy.text = Text.Copy;
        _root!.SetActive(true);
        Refresh();
    }

    /// <summary>While the page is open, the states follow what happens in the place.</summary>
    public static void Tick()
    {
        if (_root == null || Time.unscaledTime < _next || !_root.activeInHierarchy) return;
        _next = Time.unscaledTime + 0.5f;
        States();
    }

    private static void Refresh()
    {
        var routes = _place!.Routes;
        int pages = Rules.Pages(routes.Count, PerPage);
        _page = Math.Clamp(_page, 0, pages - 1);
        _title.text = Text.Title(_place.Property.PropertyName, routes.Count, _place.Limit);
        for (int i = 0; i < PerPage; i++)
        {
            int n = _page * PerPage + i;
            var row = _rows[i].Row;
            row.gameObject.SetActive(n < routes.Count);
            if (n < routes.Count) row.AssignRoute(routes[n].Game); else row.ClearRoute();
        }
        _add.SetActive(routes.Count < _place.Limit);
        _previous.SetActive(_page > 0);
        _following.SetActive(_page < pages - 1);
        _number.text = pages > 1 ? $"{_page + 1}/{pages}" : "";
        _hint.text = !_place.Handlers().Any() ? Text.NoHandler : routes.Count == 0 ? Text.Empty : Text.Hint;
        States();
    }

    private static void States()
    {
        for (int i = 0; i < PerPage; i++)
        {
            int n = _page * PerPage + i;
            string text = n < _place!.Routes.Count ? Text.Of(_place.Routes[n].State) : "";
            if (_rows[i].State.text != text) _rows[i].State.text = text;
        }
    }

    private static void Delete(int index)
    {
        int n = _page * PerPage + index;
        if (n >= _place!.Routes.Count) return;
        // A handler already on it finishes the trip: what they carry has to go somewhere.
        var route = _place.Routes[n];
        _place.Routes.RemoveAt(n);
        // Otherwise the game's clock keeps it alive.
        if (route.Mover == null) route.Game.Destroy();
        Refresh();
    }

    private static void New()
    {
        if (_place!.Routes.Count >= _place.Limit) return;
        _place.Routes.Add(new PlaceRoute(new AdvancedTransitRoute((ITransitEntity)null!, (ITransitEntity)null!)));
        _page = int.MaxValue;
        Refresh();
    }

    // ---- drawing ----

    private static void Build(ManagementInterface page)
    {
        var ink = page.NothingSelectedLabel;
        var root = Place(page.PanelContainer, "SupplyLines", 0f, 0f, Width, 475f);
        _root = root.gameObject;
        _title = Label(root, ink, 24f, 0f, -4f, Width, 34f);

        var model = page.GetConfigPanelPrefab(EConfigurableType.Packager).Cast<PackagerConfigPanel>().RoutesUI.RouteEntries[0];
        float height = model.GetComponent<RectTransform>().rect.height, step = height + StateHeight + 2f;
        _rows.Clear();
        for (int i = 0; i < PerPage; i++)
        {
            int index = i;
            var line = Place(root, "Route", 0f, -44f - i * step, Width, height);
            var row = UnityEngine.Object.Instantiate(model.gameObject, line).GetComponent<RouteEntryUI>();
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            // The model takes its width from the list it is in.
            rect.sizeDelta = new Vector2(Width, height);
            row.OnDeleteClicked = (Action)(() => Mod.Guard("clipboard", () => Delete(index)));
            _rows.Add((row, Label(line, ink, 14f, 0f, -height, Width, StateHeight)));
        }
        float y = -44f - PerPage * step;
        _previous = Button(root, ink, "<", -145f, y, 34f, () => { _page--; Refresh(); }, out _);
        _add = Button(root, ink, Text.Add, 0f, y, 180f, New, out _);
        _following = Button(root, ink, ">", 145f, y, 34f, () => { _page++; Refresh(); }, out _);
        _number = Label(root, ink, 16f, 112f, y - 6f, 40f, 24f);
        Button(root, ink, Text.Copy, 0f, y - 38f, 290f, () =>
        {
            int n = Places.CopyFromHandlers(_place!);
            Refresh();
            _copy.text = Text.Copied(n);
        }, out _copy);
        _hint = Label(root, ink, 16f, 0f, y - 74f, Width, 36f);
    }

    private static GameObject Button(Transform parent, TextMeshProUGUI ink, string text, float x, float y, float w, Action click, out TextMeshProUGUI label)
    {
        var rect = Place(parent, "Button", x, y, w, 34f);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.1f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("clipboard", click)));
        label = Label(rect, ink, 20f, 0f, 0f, w - 8f, 34f);
        label.text = text;
        return rect.gameObject;
    }

    private static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name) { layer = parent.gameObject.layer };
        var rect = go.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static TextMeshProUGUI Label(Transform parent, TextMeshProUGUI like, float size, float x, float y, float w, float h)
    {
        var label = Place(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = like.font;
        label.color = like.color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 10f;
        label.fontSizeMax = size;
        return label;
    }
}

[HarmonyPatch(typeof(TransitEntitySelector), nameof(TransitEntitySelector.Open))]
internal static class PickStart
{
    private static void Prefix() => Mod.Guard("pick", RoutesPage.Picking);
}
