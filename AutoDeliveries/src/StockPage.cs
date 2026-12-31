using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI.Phone.Delivery;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace AutoDeliveries;

/// <summary>
/// "Keep in stock" on a shop's page: the page's own quantities become the amounts to keep at the chosen
/// property. The player's cart is set aside meanwhile, and comes back when they are done.
/// </summary>
internal static class StockPage
{
    private sealed class Page
    {
        public DeliveryShop Shop = null!;
        public Button Edit = null!, Save = null!, Auto = null!;
        public TextMeshProUGUI Info = null!;
        public List<GameObject> OrderRows = new();
        public List<TextMeshProUGUI> Tags = new();
        public List<int>? Cart;
        public string? Place;
        public bool Automatic = true;
        public bool Editing => Cart != null;
    }

    private static readonly Color On = new(0.25f, 0.6f, 0.35f), Dim = new(1f, 1f, 1f, 0.12f);
    private static readonly Dictionary<string, Page> Pages = new();
    private const float CountSeconds = 1f;
    private static Page? _shown;
    private static float _nextCount;

    public static void Reset()
    {
        Pages.Clear();
        _shown = null;
    }

    public static void Tick()
    {
        var app = PlayerSingleton<DeliveryApp>.Instance;
        DeliveryShop? open = null;
        if (app != null && app.isOpen)
            foreach (var s in app.deliveryShops) if (s.IsOpen) open = s;

        if (_shown != null && _shown.Shop != open)
        {
            if (_shown.Editing) Leave(_shown);
            _shown = null;
        }
        if (open == null || !Mod.IsHostInGame) return;
        Stocks.EnsureLoaded();

        string code = open.MatchingShopInterfaceCode;
        if (!Pages.TryGetValue(code, out var page)) Pages[code] = page = Build(open);
        if (_shown != page) Preselect(open);
        string? place = open.destinationProperty?.PropertyCode;
        bool same = _shown == page && page.Place == place;
        // The shelves and the vans go on living while the page is open.
        if (same && Time.time < _nextCount) return;
        _nextCount = Time.time + CountSeconds;
        if (same)
        {
            Refresh(page);
            return;
        }
        _shown = page;
        page.Place = place;
        if (page.Editing) FillIn(page);
        Refresh(page);
    }

    /// <summary>
    /// The game forgets the destination each time it starts, and without one the page has no stock to
    /// show. A destination the player has chosen is never changed.
    /// </summary>
    private static void Preselect(DeliveryShop shop)
    {
        if (shop.destinationProperty != null) return;
        foreach (var stock in Stocks.All)
        {
            if (stock.Shop != shop.MatchingShopInterfaceCode || Site.Find(stock.Property) is not { } property) continue;
            shop.destinationProperty = property;
            shop.RefreshDestinationUI();
            return;
        }
    }

    private static void Enter(Page p)
    {
        p.Cart = new List<int>();
        foreach (var e in p.Shop.listingEntries) p.Cart.Add(e.SelectedQuantity);
        FillIn(p);
        Refresh(p);
    }

    private static void Leave(Page p)
    {
        for (int i = 0; i < p.Cart!.Count; i++) p.Shop.listingEntries[i].SetQuantity(p.Cart[i], true);
        p.Cart = null;
        Refresh(p);
    }

    private static void FillIn(Page p)
    {
        var stock = p.Place == null ? null : Stocks.Find(p.Shop.MatchingShopInterfaceCode, p.Place);
        p.Automatic = stock?.Automatic ?? true;
        foreach (var e in p.Shop.listingEntries)
            e.SetQuantity(stock != null && stock.Items.TryGetValue(e.MatchingListing.Item.ID, out int n) ? n : 0, true);
    }

    private static void Keep(Page p)
    {
        if (p.Place == null) return;
        var items = new Dictionary<string, int>();
        foreach (var e in p.Shop.listingEntries)
            if (e.SelectedQuantity > 0) items[e.MatchingListing.Item.ID] = e.SelectedQuantity;
        Stocks.Set(p.Shop.MatchingShopInterfaceCode, p.Place, items, p.Automatic);
        Leave(p);
    }

    private static void Refresh(Page p)
    {
        foreach (var row in p.OrderRows) row.SetActive(!p.Editing);
        p.Save.gameObject.SetActive(p.Editing);
        p.Save.interactable = p.Place != null;
        p.Info.gameObject.SetActive(p.Editing);
        p.Auto.gameObject.SetActive(p.Editing && p.Place != null);
        p.Auto.GetComponent<Image>().color = p.Automatic ? On : Dim;
        Caption(p.Auto).text = Text.Auto(p.Automatic);
        Caption(p.Edit).text = p.Editing ? Text.Cancel : Text.Edit;

        var property = p.Place == null ? null : Site.Find(p.Place);
        var stock = p.Place == null ? null : Stocks.Find(p.Shop.MatchingShopInterfaceCode, p.Place);
        var site = property != null && (p.Editing || stock != null) ? new Site(property) : null;
        for (int i = 0; i < p.Tags.Count; i++)
        {
            string id = p.Shop.listingEntries[i].MatchingListing.Item.ID;
            p.Tags[i].text = site == null ? ""
                : p.Editing ? Text.Here(site.Here(id))
                : stock!.Items.TryGetValue(id, out int target) ? Text.Kept(site.Here(id), target, site.Coming(id)) : "";
        }
        if (!p.Editing) return;
        if (property == null) { p.Info.text = Text.PickPlace; return; }
        if (!p.Automatic) { p.Info.text = Text.HintOff; return; }
        string problem = "";
        if (property.LoadingDockCount == 0) problem = Text.Problem(State.NoDock);
        else
        {
            site!.FreeDocks();
            if (!site.HasRoute) problem = Text.Problem(State.NoRoute);
            else if (stock is { Automatic: true } && Orders.StateOf(stock) is State s) problem = Text.Problem(s);
        }
        p.Info.text = problem == "" ? Text.Hint : $"{Text.Hint}\n<color=#8CBFF2>{problem}</color>";
    }

    // ---- built once per shop, from copies of the page's own widgets ----

    private static Page Build(DeliveryShop shop)
    {
        var p = new Page { Shop = shop };
        var order = shop.OrderButton.gameObject;
        var column = order.transform.parent;

        p.Save = Copy(order, column, Text.Save, () => Keep(p));
        p.Edit = Copy(order, column, Text.Edit, () => { if (p.Editing) Leave(p); else Enter(p); });
        p.Edit.GetComponent<Image>().color = Dim;
        Shrink(p.Edit);
        p.Auto = Copy(order, column, "", () => { p.Automatic = !p.Automatic; Refresh(p); });
        p.Auto.transform.SetSiblingIndex(shop.OrderButtonNote.transform.GetSiblingIndex());
        Shrink(p.Auto);

        // Everything about the price of an order gives way to the explanation while editing.
        var info = UnityEngine.Object.Instantiate(shop.OrderButtonNote.gameObject, column);
        info.name = "AutoDeliveries";
        info.transform.SetSiblingIndex(shop.OrderButtonNote.transform.GetSiblingIndex());
        p.Info = info.GetComponent<TextMeshProUGUI>();
        p.Info.color = Color.white;
        p.Info.enableAutoSizing = true;
        p.Info.fontSizeMin = 12f;
        p.Info.fontSizeMax = 17f;
        var tall = info.GetComponent<LayoutElement>();
        tall.minHeight = tall.preferredHeight = 190f;

        for (int i = 0; i < column.childCount; i++)
        {
            var child = column.GetChild(i).gameObject;
            // The two empty rows make space for the extra button. The mod picks the dock itself.
            if (child.name == "Spacer") child.SetActive(false);
            else if (child == order || child == shop.OrderButtonNote.gameObject
                || child.name is "ItemTotal" or "DeliveryFee" or "OrderTotal" or "DeliveryTime" or "LoadingDock") p.OrderRows.Add(child);
        }

        foreach (var e in shop.listingEntries)
        {
            var price = e.ItemPriceLabel;
            var tag = UnityEngine.Object.Instantiate(price.gameObject, price.transform.parent).GetComponent<TextMeshProUGUI>();
            tag.name = "AutoDeliveries";
            tag.color = new Color(0.55f, 0.75f, 0.95f);
            tag.text = "";
            var from = price.rectTransform;
            tag.rectTransform.anchoredPosition = from.anchoredPosition + new Vector2(48f, 0f);
            p.Tags.Add(tag);
        }
        return p;
    }

    private static void Shrink(Button b)
    {
        var size = b.GetComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 34f;
        Caption(b).fontSize = 18f;
    }

    private static Button Copy(GameObject like, Transform parent, string text, Action click)
    {
        var go = UnityEngine.Object.Instantiate(like, parent);
        go.name = "AutoDeliveries";
        foreach (var s in go.GetComponentsInChildren<LocalizeStringEvent>(true)) UnityEngine.Object.DestroyImmediate(s);
        var button = go.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("page", click)));
        button.interactable = true;
        Caption(button).text = text;
        return button;
    }

    private static TextMeshProUGUI Caption(Button b) => b.GetComponentInChildren<TextMeshProUGUI>(true);
}
