using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI.Phone;
using Il2CppScheduleOne.UI.Phone.Messages;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace StreetLedger;

/// <summary>
/// The app's place in the phone: an icon on the home screen, a page opened and closed like the game's.
/// </summary>
[HarmonyPatch(typeof(Phone), nameof(Phone.RequestCloseApp))]
internal static class PhoneApp
{
    private static GameObject? _page;
    private static Texture2D? _picture;
    private static bool _open;

    private static Phone Phone => PlayerSingleton<Phone>.Instance;

    // The button under the screen closes whatever is open.
    private static void Postfix() => Mod.Guard("close", () => SetOpen(false));

    public static void Reset()
    {
        _page = null;
        _open = false;
        Screen.Reset();
    }

    public static void Tick()
    {
        if (_page == null)
        {
            // The game builds its own icons first.
            var model = PlayerSingleton<DealerManagementApp>.Instance;
            if (model == null || model.appIconButton == null) return;
            Build(model);
        }
        if (_open && Phone.IsOpen) Screen.Refresh();
    }

    private static void Build(DealerManagementApp model)
    {
        var place = model.appContainer;
        _page = new GameObject("StreetLedger") { layer = place.gameObject.layer };
        var rect = _page.AddComponent<RectTransform>();
        rect.SetParent(place.parent, false);
        rect.anchorMin = place.anchorMin;
        rect.anchorMax = place.anchorMax;
        rect.pivot = place.pivot;
        rect.anchoredPosition = place.anchoredPosition;
        rect.sizeDelta = place.sizeDelta;
        _page.SetActive(false);
        Screen.Build(rect, model);

        var icon = UnityEngine.Object.Instantiate(model.appIconButton.gameObject, model.appIconButton.transform.parent);
        icon.name = "StreetLedger";
        foreach (var s in icon.GetComponentsInChildren<LocalizeStringEvent>(true)) UnityEngine.Object.DestroyImmediate(s);
        foreach (var image in icon.GetComponentsInChildren<Image>(true)) if (image.sprite == model.AppIcon) image.sprite = Picture();
        foreach (var label in icon.GetComponentsInChildren<TextMeshProUGUI>(true)) if (label.text == model.appIconButton.GetComponentInChildren<TextMeshProUGUI>().text) label.text = Text.App;
        var badge = icon.transform.Find("Notifications");
        if (badge != null) badge.gameObject.SetActive(false);
        var button = icon.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("open", () => SetOpen(true))));

        GameInput.RegisterExitListener((Action)(() => Mod.Guard("exit", () => SetOpen(false))), (Func<bool>)(() => _open && _page != null && Phone.IsOpen), 1, false);
    }

    /// <summary>The same steps as the game's own apps.</summary>
    public static void SetOpen(bool open)
    {
        if (_page == null || _open == open) return;
        if (open && Phone.ActiveApp != null) return;
        _open = open;
        PlayerSingleton<AppsCanvas>.Instance.SetIsOpen(open);
        PlayerSingleton<HomeScreen>.Instance.SetIsOpen(!open);
        Phone.SetIsHorizontal(false);
        Phone.SetLookOffsetMultiplier(1f);
        if (open) Phone.ActiveApp = _page;
        else if (Phone.ActiveApp == _page) Phone.ActiveApp = null;
        _page.SetActive(open);
        if (open) Screen.Refresh();
    }

    /// <summary>Three rising bars on green.</summary>
    private static Sprite Picture()
    {
        const int size = 128;
        if (_picture == null)
        {
            _picture = new Texture2D(size, size, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int bar = (x - 26) / 27;
                    bool white = x >= 26 && bar < 3 && (x - 26) % 27 < 21 && y >= 28 && y < 28 + 26 + bar * 23;
                    byte shade = (byte)(y / 4);
                    pixels[y * size + x] = white ? new Color32(255, 255, 255, 255) : new Color32((byte)(38 + shade), (byte)(120 + shade), (byte)(56 + shade), 255);
                }
            _picture.SetPixels32(pixels);
            _picture.Apply();
        }
        return Sprite.Create(_picture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}
