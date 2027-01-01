using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Interaction;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.State;
using Il2CppScheduleOne.Tools;
using Il2CppScheduleOne.UI.Management;
using Prop = Il2CppScheduleOne.Property.Property;

namespace SupplyLines;

/// <summary>
/// The game opens the clipboard only on something aimed at or selected. With neither, the same key
/// opens the routes of the place.
/// </summary>
internal static class OpenPage
{
    /// <summary>The place whose routes can be set from here, or null.</summary>
    public static Prop? Here()
    {
        if (!Mod.IsHostInGame || Player.Local == null) return null;
        var property = Player.Local.CurrentProperty;
        return property != null && property.IsOwned && property.EmployeeCapacity > 0 ? property : null;
    }

    /// <summary>Nothing under the crosshair that the key would act on, and no other screen open.</summary>
    public static bool Free(ManagementWorldspaceCanvas canvas)
    {
        if (canvas.HoveredConfigurable != null || canvas.SelectedConfigurables.Count > 0) return false;
        if (Singleton<InteractionManager>.Instance.HoveredValidInteractableObject != null) return false;
        if (GameInput.IsTyping || PlayerSingleton<PlayerCamera>.Instance.ActiveUIElementCount > 0) return false;
        // The check the game makes before it opens the clipboard.
        return SceneState.ActiveState?.ContainsFlag(IState.EFlag.CanToggleClipboard) == true;
    }
}

[HarmonyPatch(typeof(ManagementClipboard_Equippable), nameof(ManagementClipboard_Equippable.Update))]
internal static class OpenKey
{
    private static void Prefix(out bool __state) => __state = Singleton<ManagementClipboard>.InstanceExists && Singleton<ManagementClipboard>.Instance.IsOpen;

    private static void Postfix(ManagementClipboard_Equippable __instance, bool __state)
    {
        // Open before: this press closed it.
        if (__state || !GameInput.GetButtonDown(GameInput.ButtonCode.Interact)) return;
        Mod.Guard("open", () =>
        {
            var board = Singleton<ManagementClipboard>.Instance;
            if (board.IsOpen || OpenPage.Here() == null || !OpenPage.Free(Singleton<ManagementWorldspaceCanvas>.Instance)) return;
            RoutesPage.Opening();
            board.Open(new Il2CppSystem.Collections.Generic.List<IConfigurable>(), __instance);
        });
    }
}

/// <summary>The game's own prompt, so that the page can be found.</summary>
[HarmonyPatch(typeof(ManagementWorldspaceCanvas), nameof(ManagementWorldspaceCanvas.UpdateInputPrompt))]
internal static class OpenPrompt
{
    private static bool Prefix(ManagementWorldspaceCanvas __instance)
    {
        bool ours = false;
        Mod.Guard("prompt", () =>
        {
            if (OpenPage.Here() == null || !OpenPage.Free(__instance)) return;
            ours = true;
            string message = Text.Open;
            if (!__instance._isPromptActive) __instance.ShowCrosshairPrompt(message);
            else if (__instance._currentPromptMessage != message) __instance.SetCrosshairPromptMessage(message);
        });
        // Otherwise the game goes on, and replaces or hides it as usual.
        return !ours;
    }
}
