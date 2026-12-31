using UnityEngine.Localization.Settings;

namespace AutoDeliveries;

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

    public static string Edit => T("Keep in stock", "Garder en stock");
    public static string Save => T("Save", "Enregistrer");
    public static string Cancel => T("Cancel", "Annuler");
    public static string PickPlace => T("Pick the property to keep in stock.", "Choisis la propriété à garder en stock.");
    public static string Hint => T("Enter how much of each item to keep here. Below half, an order goes out by itself. 0 means never.",
        "Indique combien garder de chaque article. Sous la moitié, la commande part toute seule. 0 : jamais.");
    public static string HintOff => T("Automatic orders are off here. Your amounts are kept, and you order yourself.",
        "Commande automatique coupée ici. Tes quantités sont gardées, et tu commandes toi-même.");
    public static string Auto(bool on) => on ? T("Auto order: on", "Commande auto : oui") : T("Auto order: off", "Commande auto : non");
    public static string Here(int n) => T($"{n} here", $"{n} ici");
    public static string Kept(int have, int target, int coming) => coming > 0 ? $"stock {have}/{target} (+{coming})" : $"stock {have}/{target}";
    public static string Ordered(float cost) => T($"Ordered: ${cost:N0}", $"Commandé : ${cost:N0}");

    public static string Problem(State s) => s switch
    {
        State.Stocked => T("Stocked up.", "Stock suffisant."),
        State.Off => T("Automatic orders off.", "Commande auto coupée."),
        State.OnTheWay => T("Delivery under way.", "Livraison en cours."),
        State.ShopClosed => T("Shop not unlocked yet.", "Boutique pas encore débloquée."),
        State.NoDock => T("No loading dock", "Pas de quai"),
        State.NoRoute => T("No handler on dock", "Personne au quai"),
        State.Unpaid => T("No bed or no pay", "Sans lit ou paie"),
        State.DockBusy => T("Dock in use.", "Quai occupé."),
        State.NoRoom => T("Shelves are full", "Étagères pleines"),
        State.NoMoney => T("Bank balance too low", "Solde trop bas"),
        _ => T("Order refused.", "Commande refusée."),
    };
}
