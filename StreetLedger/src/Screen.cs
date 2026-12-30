using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Map;
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.UI.Phone.Messages;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using GameTime = Il2CppScheduleOne.GameTime.TimeManager;

namespace StreetLedger;

/// <summary>The page: a period, the total, one bar per day, and who or what earned it.</summary>
internal static class Screen
{
    private const float Width = 575f, ChartHeight = 190f, RowHeight = 62f;
    private const int Rows = 6, MostBars = 31;
    private static readonly int[] Periods = { 1, 7, 30, Stats.All };

    private static readonly Color Back = new(0.115f, 0.115f, 0.115f), Card = new(0.18f, 0.18f, 0.18f), Chosen = new(0.33f, 0.33f, 0.33f);
    private static readonly Color Ink = Color.white, Soft = new(0.68f, 0.68f, 0.68f), Green = new(0.31f, 0.64f, 0.32f), Bright = new(0.55f, 0.86f, 0.55f), Red = new(0.93f, 0.47f, 0.42f);

    private sealed record Row(GameObject Root, Image Face, TextMeshProUGUI Name, TextMeshProUGUI Detail, TextMeshProUGUI Amount, RectTransform Bar);
    private sealed record Tile(TextMeshProUGUI Title, TextMeshProUGUI Value);

    private static TMP_FontAsset _font = null!;
    private static Sprite? _round;
    private static float _corner = 1f;
    private static readonly List<Image> _periods = new(), _tabs = new(), _bars = new();
    private static readonly List<TextMeshProUGUI> _periodNames = new(), _tabNames = new();
    private static readonly List<Row> _rows = new();
    private static readonly List<Tile> _tiles = new();
    private static TextMeshProUGUI _earned = null!, _total = null!, _change = null!, _chart = null!, _top = null!, _half = null!, _first = null!, _last = null!, _empty = null!, _cartel = null!;
    private static int _period = 1, _tab, _hover = -1;
    private static (int Revision, int Day, int Time, int Period, int Tab) _shown;
    private static Summary _summary = new();
    private static bool _built;

    public static void Reset()
    {
        _built = false;
        _hover = -1;
        _shown = default;
        _periods.Clear(); _periodNames.Clear(); _tabs.Clear(); _tabNames.Clear(); _bars.Clear(); _rows.Clear(); _tiles.Clear();
    }

    /// <summary>Counts and draws again, only if something changed since.</summary>
    public static void Refresh()
    {
        if (!_built) return;
        var clock = NetworkSingleton<GameTime>.Instance;
        var now = (Book.Revision, clock.ElapsedDays, clock.CurrentTime / 100, _period, _tab);
        if (now == _shown) return;
        _shown = now;
        _summary = Stats.Of(Book.Sales, clock.ElapsedDays, clock.CurrentTime, Periods[_period]);
        Draw();
    }

    private static void Draw()
    {
        var s = _summary;
        int days = Periods[_period];
        for (int i = 0; i < Periods.Length; i++)
        {
            _periods[i].color = i == _period ? Chosen : Card;
            _periodNames[i].text = Text.Period(Periods[i]);
        }
        _earned.text = Text.Earned;
        _total.text = $"${s.Net:N0}";
        _change.gameObject.SetActive(days != Stats.All);
        _change.text = s.Change is float c ? Text.Change(c, days) : Text.NoChange;
        _change.color = s.Change is float d ? d >= 0f ? Bright : Red : Soft;
        (string, string)[] tiles = { (Text.PerDay, $"${s.PerDay:N0}"), (Text.Sales, $"{s.Sales}"), (Text.Commission, $"${s.Commission:N0}") };
        for (int i = 0; i < 3; i++) { _tiles[i].Title.text = tiles[i].Item1; _tiles[i].Value.text = tiles[i].Item2; }

        float top = Stats.Ceiling(s.Bars.Count == 0 ? 0f : s.Bars.Max(b => b.Net));
        _top.text = Text.Axis(top);
        _half.text = Text.Axis(top / 2f);
        const float left = 74f;
        float slot = (Width - left) / Math.Max(s.Bars.Count, 1), width = Math.Clamp(slot - 3f, 3f, 24f);
        for (int i = 0; i < _bars.Count; i++)
        {
            var hit = _bars[i].transform.parent.Cast<RectTransform>();
            hit.gameObject.SetActive(i < s.Bars.Count);
            if (i >= s.Bars.Count) continue;
            hit.anchoredPosition = new Vector2(left + i * slot, 0f);
            hit.sizeDelta = new Vector2(slot, ChartHeight);
            _bars[i].rectTransform.sizeDelta = new Vector2(width, Math.Max(s.Bars[i].Net, 0f) / top * ChartHeight);
        }
        _first.text = s.Bars.Count > 1 ? Text.Day(s.Bars[0].FirstDay, s.Bars[0].FirstDay) : "";
        _last.text = s.Bars.Count > 0 ? Text.Day(s.Bars[^1].LastDay, s.Bars[^1].LastDay) : "";
        Point(_hover);

        for (int i = 0; i < 4; i++) { _tabs[i].color = i == _tab ? Chosen : Card; _tabNames[i].text = Text.Tab(i); }
        var ranks = _tab switch { 0 => s.Products, 1 => s.Dealers, 2 => s.Customers, _ => s.Regions };
        for (int i = 0; i < Rows; i++)
        {
            var row = _rows[i];
            row.Root.SetActive(i < ranks.Count);
            if (i >= ranks.Count) continue;
            var (name, face) = Who(ranks[i].Key);
            row.Name.text = $"{i + 1}. {name}";
            row.Detail.text = _tab == 0 ? Text.Units(ranks[i].Units) : Text.Count(ranks[i].Sales);
            row.Amount.text = $"${ranks[i].Net:N0}";
            row.Face.sprite = face;
            row.Face.enabled = face != null;
            row.Bar.sizeDelta = new Vector2(ranks[0].Net <= 0f ? 0f : (Width - 20f) * ranks[i].Net / ranks[0].Net, 4f);
        }
        _empty.text = ranks.Count == 0 ? Text.None : "";
        _cartel.text = s.CartelSales > 0 ? Text.Cartel(s.CartelSales, s.LostToCartel) : "";
    }

    /// <summary>The bar under the mouse is lit, and its amount takes the place of the title.</summary>
    private static void Point(int bar)
    {
        _hover = bar;
        var bars = _summary.Bars;
        for (int i = 0; i < _bars.Count; i++) _bars[i].color = i == bar ? Bright : Green;
        bool one = bar >= 0 && bar < bars.Count;
        _chart.text = one ? Text.Bar(bars[bar]) : Text.Chart(bars.Count == 0 || bars[0].FirstDay == bars[0].LastDay);
        _chart.color = one ? Ink : Soft;
    }

    private static (string, Sprite?) Who(string key)
    {
        switch (_tab)
        {
            case 0:
                var item = Registry.GetItem(key);
                return item == null ? (key, null) : (item.Name, item.Icon);
            case 3:
                if (!Enum.TryParse<EMapRegion>(key, out var region)) return (Text.Unknown, null);
                return (Singleton<Map>.Instance.GetRegionData(region).Name, null);
            default:
                if (_tab == 1 && key == Stats.ByHand) return (Text.You, null);
                var npc = NPCManager.GetNPC(key);
                return npc == null ? (key == "" ? Text.Unknown : key, null) : (npc.LongDisplayName, npc.MugshotSprite);
        }
    }

    // ---- drawing ----

    public static void Build(RectTransform page, DealerManagementApp model)
    {
        _font = model.CashLabel.font;
        var look = model.CustomerEntries[0].GetComponent<Image>();
        _round = look.sprite;
        _corner = look.pixelsPerUnitMultiplier;

        var back = page.gameObject.AddComponent<Image>();
        back.color = Back;
        Label(page, 34f, 0f, -26f, Width, 44f, Bright, TextAlignmentOptions.Center).text = Text.App;

        float step = (Width + 8f) / 4f;
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            float x = -Width / 2f + step * i + (step - 8f) / 2f;
            _periods.Add(Button(page, x, -84f, step - 8f, 50f, () => _period = index, out var name));
            _periodNames.Add(name);
        }
        _earned = Label(page, 22f, 0f, -148f, Width, 28f, Soft, TextAlignmentOptions.Center);
        _total = Label(page, 62f, 0f, -174f, Width, 70f, Ink, TextAlignmentOptions.Center);
        _change = Label(page, 21f, 0f, -244f, Width, 28f, Soft, TextAlignmentOptions.Center);

        float third = (Width + 8f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            var card = Box(page, "Tile", -Width / 2f + third * i + (third - 8f) / 2f, -284f, third - 8f, 84f, Card, true);
            _tiles.Add(new Tile(Label(card.transform, 20f, 0f, -8f, third - 24f, 28f, Soft, TextAlignmentOptions.MidlineLeft),
                Label(card.transform, 30f, 0f, -38f, third - 24f, 38f, Ink, TextAlignmentOptions.MidlineLeft)));
        }

        _chart = Label(page, 22f, 0f, -382f, Width, 30f, Soft, TextAlignmentOptions.MidlineLeft);
        var plot = Place(page, "Chart", 0f, -424f, Width, ChartHeight);
        for (int i = 0; i < 3; i++)
            Box(plot, "Line", 37f, -i * ChartHeight / 2f, Width - 74f, 2f, new Color(1f, 1f, 1f, i == 2 ? 0.3f : 0.14f), false).raycastTarget = false;
        _top = Label(plot, 17f, -Width / 2f + 33f, 11f, 66f, 22f, Soft, TextAlignmentOptions.MidlineRight);
        _half = Label(plot, 17f, -Width / 2f + 33f, 11f - ChartHeight / 2f, 66f, 22f, Soft, TextAlignmentOptions.MidlineRight);
        for (int i = 0; i < MostBars; i++) Column(plot, i);
        _first = Label(plot, 17f, -Width / 2f + 74f + 80f, -ChartHeight - 4f, 160f, 24f, Soft, TextAlignmentOptions.MidlineLeft);
        _last = Label(plot, 17f, Width / 2f - 80f, -ChartHeight - 4f, 160f, 24f, Soft, TextAlignmentOptions.MidlineRight);

        for (int i = 0; i < 4; i++)
        {
            int index = i;
            float x = -Width / 2f + step * i + (step - 8f) / 2f;
            _tabs.Add(Button(page, x, -654f, step - 8f, 46f, () => _tab = index, out var name));
            _tabNames.Add(name);
        }
        for (int i = 0; i < Rows; i++)
        {
            var row = Box(page, "Row", 0f, -708f - i * RowHeight, Width, RowHeight - 6f, Card, true);
            row.raycastTarget = false;
            var face = Box(row.transform, "Face", -Width / 2f + 32f, -5f, 42f, 42f, Color.white, false);
            face.preserveAspect = true;
            face.raycastTarget = false;
            var bar = Box(row.transform, "Share", 0f, 0f, 0f, 4f, Green, false).rectTransform;
            bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.zero;
            bar.anchoredPosition = new Vector2(10f, 2f);
            _rows.Add(new Row(row.gameObject, face, Label(row.transform, 23f, -48f, -3f, 340f, 28f, Ink, TextAlignmentOptions.MidlineLeft),
                Label(row.transform, 17f, -48f, -28f, 340f, 20f, Soft, TextAlignmentOptions.MidlineLeft),
                Label(row.transform, 25f, 200f, -6f, 150f, 40f, Ink, TextAlignmentOptions.MidlineRight), bar));
        }
        _empty = Label(page, 22f, 0f, -740f, Width, 40f, Soft, TextAlignmentOptions.Center);
        _cartel = Label(page, 19f, 0f, -708f - Rows * RowHeight, Width, 30f, Red, TextAlignmentOptions.Center);
        _built = true;
    }

    // Each bar listens over its whole height, or the small ones would be hard to point at.
    private static void Column(Transform plot, int index)
    {
        var hit = Box(plot, "Bar", 0f, 0f, 0f, ChartHeight, Color.clear, false);
        hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = hit.rectTransform.pivot = new Vector2(0f, 1f);
        var bar = Box(hit.transform, "Fill", 0f, 0f, 0f, 0f, Green, false);
        bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.raycastTarget = false;
        var trigger = hit.gameObject.AddComponent<EventTrigger>();
        void On(EventTriggerType type, Action act)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener((UnityAction<BaseEventData>)(_ => Mod.Guard("hover", act)));
            trigger.triggers.Add(entry);
        }
        On(EventTriggerType.PointerEnter, () => Point(index));
        On(EventTriggerType.PointerExit, () => { if (_hover == index) Point(-1); });
        _bars.Add(bar);
    }

    private static Image Button(Transform parent, float x, float y, float w, float h, Action click, out TextMeshProUGUI label)
    {
        var image = Box(parent, "Button", x, y, w, h, Card, true);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("click", () => { click(); _hover = -1; Refresh(); })));
        label = Label(image.transform, 23f, 0f, 0f, w - 10f, h, Ink, TextAlignmentOptions.Center);
        return image;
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

    private static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color, bool round)
    {
        var image = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        if (round && _round != null) { image.sprite = _round; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = _corner; }
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI Label(Transform parent, float size, float x, float y, float w, float h, Color color, TextAlignmentOptions align)
    {
        var label = Place(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = _font;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12f;
        label.fontSizeMax = size;
        return label;
    }
}
