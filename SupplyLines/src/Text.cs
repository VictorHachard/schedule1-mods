using UnityEngine.Localization.Settings;

namespace SupplyLines;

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

    public static string Title(string place, int count, int limit) => T($"Routes of {place} ({count}/{limit})", $"Routes : {place} ({count}/{limit})");
    public static string Add => T("New route", "Nouvelle route");
    public static string Open => T("Property routes", "Routes de la propriété");
    public static string Copy => T("Copy the handlers' routes", "Copier celles des manutentionnaires");
    public static string Copied(int n) => n == 0 ? T("Nothing new to copy", "Rien de nouveau à copier") : T($"{n} copied", $"{n} copiées");
    public static string Hint => T("Every handler here takes the nearest route that is ready.", "Chaque manutentionnaire d'ici prend la route prête la plus proche.");
    public static string Empty => T("No route yet: each handler follows its own.", "Aucune route : chaque manutentionnaire suit les siennes.");
    public static string NoHandler => T("No handler works here.", "Aucun manutentionnaire ne travaille ici.");

    public static string Of(State state) => state switch
    {
        State.Incomplete => T("To complete", "À compléter"),
        State.Ready => T("Waiting for a handler", "Attend quelqu'un"),
        State.Moving => T("On its way", "En cours"),
        State.Empty => T("Nothing to take", "Rien à prendre"),
        State.Full => T("Destination full", "Arrivée pleine"),
        _ => T("Can't be reached", "Inaccessible"),
    };
}
