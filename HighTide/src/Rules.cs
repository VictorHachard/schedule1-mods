namespace HighTide;

/// <summary>What the sea looks like through the day. Knows nothing of the game.</summary>
public static class Rules
{
    // The reflected sky keeps some of the evening's colour: at night it would glow on the horizon.
    private const float DawnStart = 5f, DawnEnd = 6.5f, DuskStart = 19.5f, DuskEnd = 21f;

    /// <param name="time">The game's clock: 1330 is half past one.</param>
    /// <returns>0 in the middle of the night, 1 by day.</returns>
    public static float Daylight(int time)
    {
        float hour = time / 100 + time % 100 / 60f;
        if (hour < 12f) return Math.Clamp((hour - DawnStart) / (DawnEnd - DawnStart), 0f, 1f);
        return Math.Clamp((DuskEnd - hour) / (DuskEnd - DuskStart), 0f, 1f);
    }

    /// <summary>Between the value at night, a part of the day's, and the day's.</summary>
    public static float Dim(float day, float nightPart, float daylight) => day * (nightPart + (1f - nightPart) * daylight);
}
