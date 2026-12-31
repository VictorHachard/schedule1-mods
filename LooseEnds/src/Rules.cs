namespace LooseEnds;

public enum Step
{
    None,
    /// <summary>Bring the few units missing to fill one more container.</summary>
    FetchProduct,
    /// <summary>Take the containers that can't be filled back to a shelf.</summary>
    SetAside,
    /// <summary>Bring packaging to the empty slot.</summary>
    BringPackaging,
    /// <summary>What is left needs a smaller packaging, and the property has none.</summary>
    NoPackaging,
}

/// <param name="Size">Units per container, for a packaging step.</param>
public readonly record struct Decision(Step Step, int Amount = 0, int Size = 0);

/// <summary>A packing station and what the property can offer it, in plain numbers.</summary>
public sealed class Bench
{
    /// <summary>Units of product waiting on the station.</summary>
    public int Product;
    /// <summary>Units held by the containers on the station (a jar: 5), or 0 when there are none.</summary>
    public int Size;
    /// <summary>How many containers are on the station.</summary>
    public int Containers;
    /// <summary>The same product, unpacked, elsewhere in the property.</summary>
    public int Elsewhere;
    /// <summary>What is on the output: 0 nothing, otherwise units per container.</summary>
    public int Output;
    /// <summary>The containers on the shelves: units held, and how many.</summary>
    public Dictionary<int, int> Shelves = new();
}

/// <summary>The decisions, free of any game type so that they can be tested alone.</summary>
public static class Rules
{
    /// <summary>
    /// The biggest container that can be filled, always. A smaller one only for what is left once the
    /// property has no more of the product.
    /// </summary>
    public static Decision Next(Bench b)
    {
        // Nothing to pack, or the game packs it without help.
        if (b.Product <= 0 || (b.Size > 0 && b.Product >= b.Size)) return default;

        if (b.Size > 0)
        {
            if (b.Product + b.Elsewhere >= b.Size) return new(Step.FetchProduct, b.Size - b.Product);
            int smaller = Biggest(b, b.Product);
            if (smaller == 0) return new(Step.NoPackaging);
            return Fits(b, smaller) ? new(Step.SetAside, b.Containers, b.Size) : default;
        }

        int full = Biggest(b, b.Product + b.Elsewhere);
        if (full == 0) return new(Step.NoPackaging);
        if (b.Product < full) return new(Step.FetchProduct, full - b.Product);
        // Exactly what will be used, so that the slot is empty again for the next batch.
        return Fits(b, full) ? new(Step.BringPackaging, Math.Min(b.Product / full, b.Shelves[full]), full) : default;
    }

    private static int Biggest(Bench b, int units) =>
        b.Shelves.Where(s => s.Value > 0 && s.Key <= units).Select(s => s.Key).DefaultIfEmpty(0).Max();

    // The output takes one kind at a time: a jar waiting there would block the baggies.
    private static bool Fits(Bench b, int size) => b.Output == 0 || b.Output == size;
}
