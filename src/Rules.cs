namespace DealerLogistics;

/// <summary>Decisions that need nothing from the game, so they can be tested without it.</summary>
public static class Rules
{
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
