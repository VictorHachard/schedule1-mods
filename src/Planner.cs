namespace AutoDeliveries;

/// <summary>One item to keep in stock at one property.</summary>
public sealed record Need(string Item, int Have, int Target, int Stack);

/// <summary>A storage slot, and what the orders already placed will put in it.</summary>
public sealed class Slot
{
    private readonly Func<string, int> _capacity;
    private string? _item;
    private int _added;

    /// <param name="item">What it holds now, or null.</param>
    /// <param name="capacity">How many more units of an item it takes right now.</param>
    public Slot(string? item, Func<string, int> capacity)
    {
        _item = item;
        _capacity = capacity;
    }

    public bool Holds(string item) => _item == item;

    public int Take(string item, int wanted)
    {
        if (_item != null && _item != item) return 0;
        int taken = Math.Min(wanted, _capacity(item) - _added);
        if (taken <= 0) return 0;
        _item = item;
        _added += taken;
        return taken;
    }
}

/// <summary>Where a handler brings what arrives at a dock.</summary>
public sealed record Route(IReadOnlyList<Slot> Slots, Func<string, bool> Accepts);

/// <summary>What to order. Knows nothing of the game.</summary>
public static class Planner
{
    /// <summary>An order goes out below half of the target, so that one delivery fee buys a decent amount.</summary>
    public static bool IsLow(int have, int target) => target > 0 && have * 2 < target;

    /// <summary>Books room for an item, topping up the slots that already hold it first, as handlers do.</summary>
    public static int Book(IReadOnlyList<Route> routes, string item, int quantity)
    {
        int left = quantity;
        foreach (bool started in new[] { true, false })
            foreach (var route in routes)
            {
                if (!route.Accepts(item)) continue;
                foreach (var slot in route.Slots)
                {
                    if (left == 0) return quantity;
                    if (slot.Holds(item) == started) left -= slot.Take(item, left);
                }
            }
        return quantity - left;
    }

    /// <summary>
    /// The order that brings everything back to its target, emptiest first, within what fits in the van and
    /// on the shelves. Empty when nothing is low, or when there is too little room to be worth a delivery.
    /// </summary>
    public static Dictionary<string, int> Order(IEnumerable<Need> needs, IReadOnlyList<Route> routes, int vanSlots)
    {
        var order = new Dictionary<string, int>();
        var missing = needs.Where(n => n.Have < n.Target).OrderBy(n => (float)n.Have / n.Target).ToList();
        if (!missing.Any(n => IsLow(n.Have, n.Target))) return order;

        bool useful = false;
        foreach (var n in missing)
        {
            int quantity = Book(routes, n.Item, Math.Min(n.Target - n.Have, vanSlots * n.Stack));
            if (quantity == 0) continue;
            order[n.Item] = quantity;
            vanSlots -= (quantity + n.Stack - 1) / n.Stack;
            if (IsLow(n.Have, n.Target) && !IsLow(n.Have + quantity, n.Target)) useful = true;
            if (vanSlots == 0) { useful = true; break; }
        }
        return useful ? order : new Dictionary<string, int>();
    }
}
