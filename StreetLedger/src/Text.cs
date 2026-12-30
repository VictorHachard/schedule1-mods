using UnityEngine.Localization.Settings;

namespace StreetLedger;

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

    public static string App => "Stats";
    public static string Period(int days) => days switch { 1 => T("Today", "Jour"), Stats.All => T("All", "Tout"), _ => T($"{days} days", $"{days} jours") };
    public static string Earned => T("Earned, after dealers' cuts", "Gagné, commissions déduites");
    public static string Axis(float value) => value >= 10000f ? $"${value / 1000f:0.#}K" : $"${value:N0}";
    public static string PerDay => T("Per day", "Par jour");
    public static string Sales => T("Sales", "Ventes");
    public static string Commission => T("Dealers' cuts", "Commissions");
    public static string Change(float change, int days) => $"{Math.Round(change * 100):+0;-0;0} % " +
        (days == 1 ? T("against yesterday at this time", "par rapport à hier à la même heure") : T($"against the {days} days before", $"par rapport aux {days} jours d'avant"));
    public static string NoChange => T("Not enough history to compare yet", "Pas encore assez d'historique pour comparer");
    public static string Cartel(int sales, float amount) => T($"The cartel took {sales} sales (${amount:N0})", $"Le cartel t'a pris {sales} ventes (${amount:N0})");
    public static string Day(int from, int to) => from == to ? T($"Day {from}", $"Jour {from}") : T($"Days {from} to {to}", $"Jours {from} à {to}");
    public static string Bar(Bar b) => T($"{Day(b.FirstDay, b.LastDay)}: ${b.Net:N0}, {b.Sales} sales", $"{Day(b.FirstDay, b.LastDay)} : ${b.Net:N0}, {b.Sales} ventes");
    public static string Chart(bool days) => days ? T("Earned per day", "Gagné par jour") : T("Earned per group of days", "Gagné par groupe de jours");
    public static string Tab(int i) => i switch { 0 => T("Products", "Produits"), 1 => "Dealers", 2 => T("Customers", "Clients"), _ => T("Districts", "Quartiers") };
    public static string Units(int n) => T($"{n} sold", n > 1 ? $"{n} vendus" : $"{n} vendu");
    public static string Count(int n) => T(n > 1 ? $"{n} sales" : $"{n} sale", n > 1 ? $"{n} ventes" : $"{n} vente");
    public static string You => T("You", "Toi");
    public static string Unknown => T("Other", "Autre");
    public static string None => T("No sale in this period", "Aucune vente sur cette période");
}
