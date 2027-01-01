namespace ExtraShift;

/// <summary>The decisions, free of any game type so that they can be tested alone.</summary>
public static class Rules
{
    /// <summary>What the game gives a chemist, and the most whose icons stay readable.</summary>
    public const int GameLimit = 4, Most = 8;

    private const float Pitch = 85f, RowHeight = 85f, Width = 184f;

    /// <summary>Never below the game's own limit: stations already given would not fit any more.</summary>
    public static int Limit(int wanted) => Math.Clamp(wanted, GameLimit, Most);

    /// <summary>
    /// Where the icon of a station goes above the chemist. Up to 4, exactly the game's two by two.
    /// More stay on two rows, smaller, so that the frame keeps its size.
    /// </summary>
    public static (float X, float Y, float Scale) Icon(int index, int count)
    {
        int columns = Math.Max(2, (count + 1) / 2);
        float pitch = Math.Min(Pitch, Width / columns);
        return ((index % columns - (columns - 1) / 2f) * pitch, -RowHeight * (index / columns), pitch / Pitch);
    }
}
