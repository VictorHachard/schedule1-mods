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

    /// <summary>Game minutes kept for each deal still to be made, on top of the walk there.</summary>
    public const int MinutesPerDeal = 90;

    /// <summary>
    /// Whether a dealer on a trip can let their deals wait a little longer.
    /// </summary>
    /// <param name="minutesLeft">For each deal, the game minutes before it is too late for it.</param>
    public static bool DealsCanWait(IEnumerable<int> minutesLeft) =>
        minutesLeft.OrderBy(x => x).Select((left, i) => left >= MinutesPerDeal * (i + 1)).All(x => x);

    /// <summary>Game minutes a customer will still wait for their dealer.</summary>
    public static int DealMinutes(int now, int? untilExpiry, int? windowEnd)
    {
        int left = untilExpiry ?? 1440;
        // The clock stops at four in the morning until the player sleeps, and the night is then skipped.
        if (windowEnd is > 400 and <= 600) windowEnd = 400;
        return windowEnd is { } end ? Math.Min(left, MinutesUntil(now, end)) : left;
    }

    /// <summary>Minutes from one time to the next, both written like the game's clock: 1530 for half past three.</summary>
    public static int MinutesUntil(int now, int then)
    {
        static int Minutes(int clock) => clock / 100 * 60 + clock % 100;
        return ((Minutes(then) - Minutes(now)) % 1440 + 1440) % 1440;
    }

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

    /// <summary>
    /// How much of a product one dealer may take so that everyone who uses the shelf ends up with
    /// about the same, counting what each already carries. What the others leave stays on the shelf for them.
    /// </summary>
    public static int FairShare(int stock, int own, IEnumerable<int> others)
    {
        if (stock <= 0) return 0;
        // Fill the emptiest pockets first, up to a common level.
        var held = others.Append(own).OrderBy(x => x).ToList();
        int left = stock, level = held[0], extra = 0;
        for (int i = 1; i <= held.Count; i++)
        {
            if (i < held.Count && (long)(held[i] - level) * i <= left)
            {
                left -= (held[i] - level) * i;
                level = held[i];
                continue;
            }
            level += left / i;
            extra = left % i;
            break;
        }
        // The odd units go to whoever comes first.
        return Math.Max(0, level - own + (own <= level && extra > 0 ? 1 : 0));
    }

    private static readonly int[] Amounts = { 100, 250, 500, 1000, 2000, 3000, 5000, 10000, 20000, 50000 };

    /// <summary>The amount before or after this one on the clipboard's scale.</summary>
    public static int NextAmount(int amount, bool up) =>
        up ? Amounts.FirstOrDefault(x => x > amount, Amounts[^1]) : Amounts.LastOrDefault(x => x < amount, Amounts[0]);

    /// <summary>
    /// The next amount with the wheel, from $1,000 up: round numbers, in steps that grow with it.
    /// </summary>
    public static float NextCash(float now, float held, bool up)
    {
        // Going down from a round number, the step is the one below it.
        float at = up ? now : now - 1f;
        float step = at < 5_000f ? 500f : at < 20_000f ? 1_000f : at < 100_000f ? 5_000f : at < 1_000_000f ? 50_000f : 500_000f;
        float next = up ? (MathF.Floor(now / step) + 1f) * step : (MathF.Ceiling(now / step) - 1f) * step;
        return Math.Min(Math.Max(next, 1_000f), held);
    }

    /// <summary>Seconds allowed for a walk before the dealer is placed at the destination.</summary>
    public static float WalkBudget(float metres) => Math.Clamp(30f + metres * 1.6f, 40f, 300f);
}
