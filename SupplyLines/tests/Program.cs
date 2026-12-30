using SupplyLines;

int run = 0, failed = 0;
void Check(string what, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAILED " + what); } }

Check("small place", Rules.Limit(3, 10, 25, 50) == 10);
Check("medium place", Rules.Limit(10, 10, 25, 50) == 25);
Check("large place", Rules.Limit(11, 10, 25, 50) == 50);

Candidate<string> C(string n, float d, float since) => new(n, d, since);
Check("nearest first", Rules.Order(new[] { C("far", 20, 95), C("near", 2, 99) }, 100).SequenceEqual(new[] { "near", "far" }));
Check("forgotten before nearest", Rules.Order(new[] { C("near", 2, 99), C("old", 20, 30) }, 100).SequenceEqual(new[] { "old", "near" }));
Check("oldest of the forgotten", Rules.Order(new[] { C("old", 1, 30), C("older", 50, 10) }, 100).SequenceEqual(new[] { "older", "old" }));
Check("nothing ready", Rules.Order(Array.Empty<Candidate<string>>(), 5).Count == 0);

// Two routes always ready, one next door: the far one is served within the patience plus one trip.
float now = 0, sinceNear = 0, sinceFar = 0, worst = 0;
for (int i = 0; i < 100; i++, now += 10)
{
    if (Rules.Order(new[] { C("near", 1, sinceNear), C("far", 30, sinceFar) }, now)[0] == "near") sinceNear = now;
    else { worst = Math.Max(worst, now - sinceFar); sinceFar = now; }
}
Check("nobody starves", worst > 0 && worst <= Rules.Patience + 10);

Check("incomplete", Rules.StateOf(false, true, true, true, true) == State.Incomplete);
Check("moving", Rules.StateOf(true, true, true, false, false) == State.Moving);
Check("empty", Rules.StateOf(true, false, true, false, true) == State.Empty);
Check("full", Rules.StateOf(true, false, true, true, false) == State.Full);
Check("unreachable", Rules.StateOf(true, false, false, true, true) == State.Unreachable);
Check("ready", Rules.StateOf(true, false, true, true, true) == State.Ready);

Check("one page when empty", Rules.Pages(0, 5) == 1);
Check("full page", Rules.Pages(5, 5) == 1);
Check("next page", Rules.Pages(6, 5) == 2 && Rules.Pages(50, 5) == 10);

var a = new SavedRoute("a", "b", 1, new() { "x", "y" });
var places = new Dictionary<string, List<SavedRoute>> { ["barn"] = new() { a, new("a", "", 0, new()) }, ["empty"] = new() };
var back = RouteFile.Read(RouteFile.Write(places));
Check("file round trip", back.Count == 1 && back["barn"].Count == 2 && back["barn"][0].Items.SequenceEqual(a.Items) && back["barn"][0].Mode == 1 && back["barn"][1].To == "");
Check("half a route survives", RouteFile.Read("{\"Version\":1,\"Places\":{\"p\":[{\"From\":\"a\"}]}}")["p"][0] is { To: "", Items.Count: 0 });
bool threw = false; try { RouteFile.Read("{\"Version\":9}"); } catch (InvalidDataException) { threw = true; }
Check("newer file refused", threw);

Check("copy skips doubles", RouteFile.Missing(new[] { a }, new[] { new SavedRoute("a", "b", 1, new() { "y", "x" }) }, 10).Count == 0);
Check("copy skips halves", RouteFile.Missing(Array.Empty<SavedRoute>(), new[] { new SavedRoute("a", "", 0, new()) }, 10).Count == 0);
Check("copy other filter", RouteFile.Missing(new[] { a }, new[] { new SavedRoute("a", "b", 0, new()) }, 10).Count == 1);
Check("copy stops at limit", RouteFile.Missing(new[] { a }, new[] { new SavedRoute("c", "d", 0, new()), new SavedRoute("e", "f", 0, new()) }, 2).Count == 1);

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
