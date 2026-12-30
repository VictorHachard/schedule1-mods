namespace DealerLogistics;

/// <summary>Decisions that need nothing from the game, so they can be tested without it.</summary>
public static class Rules
{
    /// <summary>Above this, the game's single-precision amounts start losing dollars.</summary>
    public const float MaxStack = 8_000_000f;

    /// <summary>The new balance of each stack once an amount is added, or null if it doesn't fit.</summary>
    public static List<float>? Spread(IReadOnlyList<float> held, float amount)
    {
        if (!(amount > 0f)) return null;
        var after = held.ToList();
        for (int i = 0; i < after.Count && amount > 0f; i++)
        {
            float room = Math.Min(amount, MaxStack - after[i]);
            if (room <= 0f) continue;
            after[i] += room;
            amount -= room;
        }
        return amount > 0f ? null : after;
    }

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
