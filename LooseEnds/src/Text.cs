using UnityEngine.Localization.Settings;

namespace LooseEnds;

/// <summary>The few sentences the mod adds, in the language the game is set to (French or English).</summary>
internal static class Text
{
    private static bool French
    {
        get
        {
            try { return LocalizationSettings.SelectedLocale?.Identifier.Code?.StartsWith("fr") == true; }
            catch { return false; }
        }
    }

    private static string T(string en, string fr) => French ? fr : en;

    public static string NoPackaging(int units, string product) => T($"{units} {product} left to pack, and no baggies on the shelves.", $"Il reste {units} {product} à emballer, et aucun sachet sur les étagères.");
    public static string NoRoom => T("No room on the shelves to set the jars aside.", "Pas de place sur les étagères pour ranger les pots.");
}
