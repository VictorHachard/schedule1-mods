namespace SupplyLines;

public enum State { Incomplete, Ready, Moving, Empty, Full, Unreachable }

/// <summary>A route that could be served now: how far it is from the handler, and since when it has been waiting.</summary>
public sealed record Candidate<T>(T Route, float Distance, float WaitingSince);

/// <summary>The decisions, free of any game type so that they can be tested alone.</summary>
public static class Rules
{
    /// <summary>A route that has waited this long goes first, or a busy one next door would starve it.</summary>
    public const float Patience = 60f;

    /// <summary>How many routes a place can hold, from the number of employees it takes.</summary>
    public static int Limit(int employees, int small, int medium, int large) => employees switch { <= 5 => small, <= 10 => medium, _ => large };

    /// <summary>The order in which a free handler tries the routes: the forgotten ones, oldest first, then the nearest.</summary>
    public static List<T> Order<T>(IEnumerable<Candidate<T>> ready, float now)
    {
        var all = ready.ToList();
        var late = all.Where(c => now - c.WaitingSince >= Patience).OrderBy(c => c.WaitingSince);
        var rest = all.Where(c => now - c.WaitingSince < Patience).OrderBy(c => c.Distance);
        return late.Concat(rest).Select(c => c.Route).ToList();
    }

    public static State StateOf(bool complete, bool moving, bool reachable, bool hasItem, bool hasRoom) =>
        !complete ? State.Incomplete : moving ? State.Moving : !hasItem ? State.Empty : !hasRoom ? State.Full : !reachable ? State.Unreachable : State.Ready;

    public static int Pages(int routes, int perPage) => Math.Max(1, (routes + perPage - 1) / perPage);
}
