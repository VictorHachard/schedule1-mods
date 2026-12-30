namespace DealerLogistics;

/// <summary>Decisions that need nothing from the game, so they can be tested without it.</summary>
public static class Rules
{
    public const string StockPrefix = "dealer";

    /// <summary>
    /// Reads a storage name set with the Management Clipboard. "Dealer" serves everyone,
    /// "Dealer Molly" serves Molly only (reservedFor = "Molly"). Anything else is not ours.
    /// </summary>
    public static bool IsStockName(string name, out string reservedFor)
    {
        reservedFor = "";
        name = (name ?? "").Trim();
        if (!name.StartsWith(StockPrefix, StringComparison.OrdinalIgnoreCase)) return false;
        string rest = name.Substring(StockPrefix.Length);
        if (rest.StartsWith("s", StringComparison.OrdinalIgnoreCase)) rest = rest.Substring(1);
        if (rest.Length > 0 && !char.IsWhiteSpace(rest[0]) && !char.IsPunctuation(rest[0])) return false;
        reservedFor = rest.Trim().Trim('-', ':', '_', '(', ')').Trim();
        // "Dealer 2" is a second shared shelf, not one for somebody called "2".
        if (reservedFor.All(char.IsDigit)) reservedFor = "";
        return true;
    }

    public static bool Serves(string reservedFor, string firstName) =>
        reservedFor.Length == 0 || string.Equals(reservedFor, firstName, StringComparison.OrdinalIgnoreCase);

    public static bool NeedsStock(int packagedUnits, int restockBelow) => packagedUnits < restockBelow;

    /// <summary>
    /// Order in which stock is offered to a dealer: complete what they already carry, then
    /// one stack of each product they lack, then whatever is left.
    /// </summary>
    public static List<int> PickOrder(IReadOnlyList<string> stock, ICollection<string> carried)
    {
        var known = new List<int>();
        var fresh = new List<int>();
        var rest = new List<int>();
        var seen = new HashSet<string>();
        for (int i = 0; i < stock.Count; i++)
        {
            if (carried.Contains(stock[i])) known.Add(i);
            else if (seen.Add(stock[i])) fresh.Add(i);
            else rest.Add(i);
        }
        known.AddRange(fresh);
        known.AddRange(rest);
        return known;
    }

    /// <summary>Seconds allowed for a walk before the dealer is placed at the destination.</summary>
    public static float WalkBudget(float metres) => Math.Clamp(30f + metres * 1.6f, 40f, 300f);
}
