using UnityEngine.Localization.Settings;

namespace DealerLogistics;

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

    public static string Ask => T("Drop off the cash and restock.", "Dépose l'argent et refais le plein.");
    public static string OnMyWay => T("On my way, boss.", "J'y vais, patron.");
    public static string AfterDeal => T("I'll go right after this deal.", "J'y vais juste après ce deal.");
    public static string NothingToDo => T("I've got nowhere to go, boss.", "J'ai rien à faire là-bas, patron.");
    public static string NeedSetup => T("I need a safe or a shelf. Tick my name on your clipboard.", "Il me faut un coffre ou une étagère. Coche mon nom sur ton clipboard.");

    public static string WhoTakes => T("Who restocks here?", "Qui se sert ici ?");
    public static string WhoStores => T("Who drops cash here?", "Qui dépose l'argent ici ?");
    public static string Everyone => T("All dealers", "Tous les dealers");
    public static string ShelfHint => T("Packaged product only, shared between the ticked dealers.", "Produit emballé seulement, partagé entre les dealers cochés.");
    public static string DropFrom => T("Drop from", "Dépôt dès");
    public static string VaultHint => T("No limit on the amount.", "Aucune limite de montant.");

    public static string District(bool on) => on ? T("Whole district: yes", "Tout le quartier : oui") : T("Whole district: no", "Tout le quartier : non");

    public static string Idle => T("Available", "Disponible");
    public static string Dealing => T("On a deal", "En plein deal");
    public static string Waiting => T("Leaving after the deal", "Part après le deal");
    public static string ToVault(string place) => T($"Taking cash to: {place}", $"Dépose l'argent : {place}");
    public static string ToStock(string place) => T($"Restocking at: {place}", $"Se réapprovisionne : {place}");

    public static string NeedVault => T("No safe for the cash", "Pas de coffre");
    public static string NeedStock => T("Nothing left to sell", "Plus de stock");

    public static string TakeAll => T("Take all", "Tout prendre");
    public static string StoreAll => T("Store all", "Tout déposer");
    public static string InVault(string amount) => T($"{amount} in the safe", $"{amount} dans le coffre");
}
