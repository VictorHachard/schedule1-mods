using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.Storage;
using Il2CppScheduleOne.UI;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Localization.Components;

namespace DealerLogistics;

/// <summary>
/// Turns the game's Safe into a vault: two buttons, copies of the menu's own "Done", move any
/// amount at once. The cash stays an ordinary stack in an ordinary slot, so a save made with
/// the mod still opens without it.
/// </summary>
[HarmonyPatch(typeof(StorageMenu), nameof(StorageMenu.Open), typeof(StorageEntity), typeof(Il2CppSystem.Action))]
internal static class VaultMenu
{
    private static GameObject? _take, _store;
    private static StorageEntity? _open;

    public static bool IsOpen =>
        _open != null && Singleton<StorageMenu>.InstanceExists && Singleton<StorageMenu>.Instance.IsOpen;

    /// <summary>True for a slot of the vault on screen.</summary>
    public static bool Holds(ItemSlot slot)
    {
        if (_open == null) return false;
        foreach (var s in _open.ItemSlots) if (s.Pointer == slot.Pointer) return true;
        return false;
    }

    public static bool Add(float amount) => _open != null && Storages.AddCash(_open.ItemSlots, amount);

    /// <summary>Keeps the total right when cash is dragged by hand.</summary>
    public static void Tick()
    {
        if (IsOpen) ShowTotal();
    }

    public static void Show(bool visible)
    {
        if (!visible) _open = null;
        if (_take != null) _take.SetActive(visible);
        if (_store != null) _store.SetActive(visible);
    }

    private static void Postfix(StorageMenu __instance, StorageEntity entity) => Mod.Guard("vault menu", () =>
    {
        if (!Storages.IsVault(entity.GetComponentInParent<PlaceableStorageEntity>())) return;
        _open = entity;
        if (_take == null)
        {
            // Both are copied before either is attached, or the second would contain the first.
            _take = Copy(__instance, Text.TakeAll, TakeAll);
            _store = Copy(__instance, Text.StoreAll, StoreAll);
            Attach(__instance, _take, -165f);
            Attach(__instance, _store, 165f);
        }
        Show(true);
        ShowTotal();
    });

    private static GameObject Copy(StorageMenu menu, string text, Action click)
    {
        var done = menu.CloseButtonContainer;
        var copy = UnityEngine.Object.Instantiate(done.gameObject, done.parent);
        copy.name = "DealerLogistics";
        foreach (var s in copy.GetComponentsInChildren<LocalizeStringEvent>(true)) UnityEngine.Object.DestroyImmediate(s);
        copy.GetComponentInChildren<TextMeshProUGUI>(true).text = text;
        var button = copy.GetComponentInChildren<UnityEngine.UI.Button>(true);
        button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)(() => Mod.Guard("vault button", click)));
        return copy;
    }

    // Follows "Done", which the game moves with the number of rows.
    private static void Attach(StorageMenu menu, GameObject button, float x)
    {
        button.transform.SetParent(menu.CloseButtonContainer, true);
        button.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
    }

    private static void TakeAll()
    {
        if (_open == null) return;
        var slots = _open.ItemSlots;
        float total = 0f;
        for (int i = 0; i < slots.Count; i++)
        {
            var cash = slots[i].ItemInstance?.TryCast<CashInstance>();
            if (cash == null || slots[i].IsLocked || slots[i].IsRemovalLocked) continue;
            total += cash.Balance;
            slots[i].ClearStoredInstance();
        }
        if (total > 0f) NetworkSingleton<MoneyManager>.Instance.ChangeCashBalance(total, true, true);
        ShowTotal();
    }

    private static void StoreAll()
    {
        if (_open == null) return;
        var money = NetworkSingleton<MoneyManager>.Instance;
        float cash = money.cashBalance;
        if (cash >= 1f && Storages.AddCash(_open.ItemSlots, cash)) money.ChangeCashBalance(-cash, true, true);
        ShowTotal();
    }

    private static void ShowTotal()
    {
        if (_open == null) return;
        var label = Singleton<StorageMenu>.Instance.SubtitleLabel;
        string total = Text.InVault(MoneyManager.FormatAmount(Storages.CashIn(_open.ItemSlots)));
        if (label.text != total) label.text = total;
    }
}

/// <summary>The menu is shared with car boots, dealer trades and more: it always starts without the buttons.</summary>
[HarmonyPatch]
internal static class VaultMenuReset
{
    private static IEnumerable<MethodBase> TargetMethods() =>
        typeof(StorageMenu).GetMethods().Where(m => m.Name == nameof(StorageMenu.Open));

    private static void Prefix() => VaultMenu.Show(false);
}
