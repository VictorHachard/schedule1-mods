using HighTide;

int passed = 0, total = 0;
void Check(string name, bool ok) { total++; if (ok) passed++; else Console.WriteLine($"FAIL {name}"); }
bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;

foreach (int t in new[] { 630, 700, 1200, 1330, 1800, 1930 }) Check($"day at {t}", Rules.Daylight(t) == 1f);
foreach (int t in new[] { 0, 100, 459, 500, 2100, 2200, 2359 }) Check($"night at {t}", Rules.Daylight(t) == 0f);
Check("half way at dawn", Near(Rules.Daylight(545), 0.5f));
Check("half way at dusk", Near(Rules.Daylight(2015), 0.5f));

// No jump that would show from one minute to the next.
float last = Rules.Daylight(0);
bool smooth = true, whole = true;
for (int m = 1; m <= 1440; m++)
{
    float now = Rules.Daylight(m % 1440 / 60 * 100 + m % 60);
    smooth &= Math.Abs(now - last) < 0.02f;
    whole &= now is >= 0f and <= 1f;
    last = now;
}
Check("no jump in a whole day", smooth);
Check("always between 0 and 1", whole);

Check("by day: the game's value", Near(Rules.Dim(0.5f, 0.1f, 1f), 0.5f));
Check("at night: the part asked for", Near(Rules.Dim(0.5f, 0.1f, 0f), 0.05f));
Console.WriteLine($"{passed}/{total} passed");
return passed == total ? 0 : 1;
