using ExtraShift;

int run = 0, failed = 0;
void Check<T>(string what, T got, T want) { run++; if (!Equals(got, want)) { failed++; Console.WriteLine($"FAILED {what}: {got}"); } }

Check("the default", Rules.Limit(6), 6);
Check("the game's own", Rules.Limit(4), 4);
Check("never below the game", Rules.Limit(1), 4);
Check("a typo", Rules.Limit(-60), 4);
Check("the most", Rules.Limit(8), 8);
Check("too many", Rules.Limit(600), 8);

// Up to four, the positions the game uses.
Check("icon 1 of 4", Rules.Icon(0, 4), (-42.5f, 0f, 1f));
Check("icon 2 of 4", Rules.Icon(1, 4), (42.5f, 0f, 1f));
Check("icon 3 of 4", Rules.Icon(2, 4), (-42.5f, -85f, 1f));
Check("icon 4 of 4", Rules.Icon(3, 4), (42.5f, -85f, 1f));
Check("one station keeps the look", Rules.Icon(0, 1), Rules.Icon(0, 4));

for (int count = 5; count <= Rules.Most; count++)
{
    var all = Enumerable.Range(0, count).Select(i => Rules.Icon(i, count)).ToList();
    Check($"{count} icons, none on another", all.Select(i => (i.X, i.Y)).Distinct().Count(), count);
    Check($"{count} icons on two rows", all.Select(i => i.Y).Distinct().Count(), 2);
    Check($"{count} icons inside the frame", all.All(i => Math.Abs(i.X) + 35f * i.Scale <= 93f), true);
    Check($"{count} icons don't touch", all[1].X - all[0].X > 70f * all[0].Scale, true);
}

Console.WriteLine(failed == 0 ? $"{run} checks passed." : $"{failed} of {run} failed.");
return failed == 0 ? 0 : 1;
