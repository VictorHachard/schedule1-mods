using System.Text.Json;
using System.Text.Json.Serialization;

namespace StreetLedger;

public enum Seller { Player, Dealer, Cartel }

public sealed record Line(string Product, int Units, float Amount);

/// <summary>One sale. Amount is what the customer paid; Cut is the dealer's share, between 0 and 1.</summary>
public sealed record Sale(int Id, int Day, int Time, Seller By, string Dealer, string Customer, string Region, float Amount, float Cut, List<Line> Lines)
{
    [JsonIgnore] public float Net => By == Seller.Cartel ? 0f : Amount * (1f - Cut);
    /// <summary>Minutes since the first day. The game's clock reads 1530 for half past three.</summary>
    [JsonIgnore] public int Minute => Day * 1440 + Time / 100 * 60 + Time % 100;
}

public sealed record Rank(string Key, float Net, int Units, int Sales);
public sealed record Bar(int FirstDay, int LastDay, float Net, int Sales);

public sealed class Summary
{
    public float Net, Paid, Commission, PerDay, LostToCartel;
    public int Sales, Units, Days, CartelSales;
    /// <summary>Against the same length of time just before, or nothing when the history doesn't reach that far.</summary>
    public float? Change;
    public List<Bar> Bars = new();
    public List<Rank> Products = new(), Dealers = new(), Customers = new(), Regions = new();
}

/// <summary>The arithmetic, free of any game type so that it can be tested alone.</summary>
public static class Stats
{
    public const int All = 0;
    public const string ByHand = "";
    private const int MaxBars = 31;

    /// <param name="days">1 for today, 7, 30, or <see cref="All"/>.</param>
    public static Summary Of(IReadOnlyCollection<Sale> sales, int today, int time, int days)
    {
        var s = new Summary();
        int oldest = sales.Count == 0 ? today : Math.Min(today, sales.Min(x => x.Day));
        int first = days == All ? oldest : today - days + 1;
        var inside = sales.Where(x => x.Day >= first && x.Day <= today).ToList();
        var mine = inside.Where(x => x.By != Seller.Cartel).ToList();

        s.Net = mine.Sum(x => x.Net);
        s.Paid = mine.Sum(x => x.Amount);
        s.Commission = s.Paid - s.Net;
        s.Sales = mine.Count;
        s.Units = mine.Sum(x => x.Lines.Sum(l => l.Units));
        s.CartelSales = inside.Count - mine.Count;
        s.LostToCartel = inside.Where(x => x.By == Seller.Cartel).Sum(x => x.Amount);
        // Days from before the first known sale would only lower the average.
        s.Days = today - Math.Max(first, oldest) + 1;
        s.PerDay = s.Net / s.Days;

        // Today isn't over: the period before stops at the same time of day.
        if (days != All && oldest < first - days + 1)
        {
            int end = (today - days) * 1440 + time / 100 * 60 + time % 100;
            float before = sales.Where(x => x.Day >= first - days && x.Minute <= end).Sum(x => x.Net);
            if (before > 0f) s.Change = s.Net / before - 1f;
        }

        s.Bars = Bars(mine, Math.Max(first, days == All ? oldest : first), today);
        s.Products = mine.SelectMany(x => x.Lines.Select(l => (x, l))).GroupBy(p => p.l.Product)
            .Select(g => new Rank(g.Key, g.Sum(p => p.l.Amount * (1f - p.x.Cut)), g.Sum(p => p.l.Units), g.Select(p => p.x.Id).Distinct().Count()))
            .OrderByDescending(r => r.Net).ToList();
        s.Dealers = Ranks(mine, x => x.By == Seller.Player ? ByHand : x.Dealer);
        s.Customers = Ranks(mine, x => x.Customer);
        s.Regions = Ranks(mine, x => x.Region);
        return s;
    }

    private static List<Rank> Ranks(IEnumerable<Sale> sales, Func<Sale, string> key) =>
        sales.GroupBy(key).Select(g => new Rank(g.Key, g.Sum(x => x.Net), g.Sum(x => x.Lines.Sum(l => l.Units)), g.Count())).OrderByDescending(r => r.Net).ToList();

    /// <summary>One bar per day, or per group of whole weeks once there would be too many.</summary>
    private static List<Bar> Bars(List<Sale> sales, int first, int last)
    {
        int width = 1;
        if (last - first + 1 > MaxBars) for (width = 7; (last - first) / width + 1 > MaxBars; width += 7) { }
        var bars = new List<Bar>();
        for (int d = first; d <= last; d += width)
        {
            int from = d, to = Math.Min(d + width - 1, last);
            var part = sales.Where(x => x.Day >= from && x.Day <= to).ToList();
            bars.Add(new Bar(from, to, part.Sum(x => x.Net), part.Count));
        }
        return bars;
    }

    /// <summary>What was paid, divided between the products by their price and quantity.</summary>
    public static List<Line> Split(float amount, IEnumerable<(string Product, int Units, float Price)> items)
    {
        var lines = items.Where(i => i.Units > 0).GroupBy(i => i.Product).Select(g => (g.Key, Units: g.Sum(i => i.Units), Price: Math.Max(g.First().Price, 0f))).ToList();
        float total = lines.Sum(l => l.Units * l.Price);
        int units = lines.Sum(l => l.Units);
        return lines.Select(l => new Line(l.Key, l.Units, amount * (total > 0f ? l.Units * l.Price / total : (float)l.Units / units))).ToList();
    }

    /// <summary>A round number at or above the tallest bar, for the top of the chart.</summary>
    public static float Ceiling(float value)
    {
        if (value <= 0f) return 100f;
        float unit = MathF.Pow(10f, MathF.Floor(MathF.Log10(value)));
        foreach (float step in new[] { 1f, 2f, 2.5f, 5f, 10f }) if (value <= step * unit * 1.0001f) return step * unit;
        return 10f * unit;
    }
}

/// <summary>StreetLedger.json, in the save's folder: every sale since the mod is there.</summary>
public static class SalesFile
{
    private sealed class Document
    {
        public int Version { get; set; } = 1;
        public List<Sale> Sales { get; set; } = new();
    }

    public static string Write(IEnumerable<Sale> sales) => JsonSerializer.Serialize(new Document { Sales = sales.ToList() });

    public static List<Sale> Read(string json)
    {
        var doc = JsonSerializer.Deserialize<Document>(json) ?? new Document();
        if (doc.Version != 1) throw new InvalidDataException($"unknown version {doc.Version}");
        return doc.Sales;
    }
}
