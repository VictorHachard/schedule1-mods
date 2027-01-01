using DealerLogistics;

int failed = 0, run = 0;
void Check(string what, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAIL " + what); } }

var hired = new[] { "molly", "benji", "jane" };
var a = new Access();
Check("nobody at first", a.Nobody && !a.Allows("molly"));
a.Set("molly", true, hired); a.Set("benji", true, hired);
Check("several dealers", a.Allows("molly") && a.Allows("benji") && !a.Allows("jane"));
a.Set("molly", false, hired);
Check("untick one", !a.Allows("molly") && a.Allows("benji"));
a.SetAll(true);
Check("all includes later hires", a.Allows("someone new"));
a.Set("jane", false, hired);
Check("all but one", !a.All && a.Allows("molly") && a.Allows("benji") && !a.Allows("jane"));
a.SetAll(false);
Check("none", a.Nobody);

var some = new Access(); some.Set("molly", true, hired);
var back = Access.Read(Access.Write(new Dictionary<string, Access> { ["g1"] = new Access(true), ["g2"] = some, ["g3"] = new Access() }));
Check("file keeps all", back["g1"].All);
Check("file keeps a list", back["g2"].Allows("molly") && !back["g2"].Allows("benji"));
Check("file keeps an emptied safe", back["g3"].Nobody);
Check("untouched is left out", Access.Read(Access.Write(new Dictionary<string, Access> { ["shelf"] = new Access() { DefaultAll = false }, ["safe"] = new Access(true) { DefaultAll = true } })).Count == 0);
Check("emptied safe is written", Access.Read(Access.Write(new Dictionary<string, Access> { ["safe"] = new Access() { DefaultAll = true } }))["safe"].Nobody);

Check("restock below limit", Rules.NeedsStock(4, 5) && !Rules.NeedsStock(5, 5));

Check("no deal: free to finish", Rules.DealsCanWait(Array.Empty<int>()));
Check("one deal waits until it is at risk", Rules.DealsCanWait(new[] { 90 }) && !Rules.DealsCanWait(new[] { 89 }) && !Rules.DealsCanWait(new[] { -10 }));
Check("several deals need time for each", Rules.DealsCanWait(new[] { 180, 90 }) && !Rules.DealsCanWait(new[] { 170, 170 }));
Check("minutes on the clock", Rules.MinutesUntil(1130, 1200) == 30 && Rules.MinutesUntil(2330, 400) == 270 && Rules.MinutesUntil(600, 600) == 0 && Rules.MinutesUntil(1201, 1200) == 1439);
Check("a deal lasts until its window closes", Rules.DealMinutes(1248, 312, 1800) == 312 && Rules.DealMinutes(1130, 390, 1800) == 390);
Check("the earliest limit counts", Rules.DealMinutes(1200, 100, 1800) == 100 && Rules.DealMinutes(1200, null, 1800) == 360);
Check("night deals end when the clock stops", Rules.DealMinutes(100, 300, 600) == 180 && Rules.DealMinutes(400, 120, 600) == 0);
Check("five hours left, an hour's walk: the trip goes on", Rules.DealsCanWait(new[] { Rules.DealMinutes(1248, 312, 1800) - 60 }));

var order = Rules.PickOrder(new[] { "a", "a", "b", "c", "c" }, new HashSet<string> { "c" });
Check("carried, then new kinds, then the rest", order.SequenceEqual(new[] { 3, 4, 0, 2, 1 }));
Check("empty shelf", Rules.PickOrder(Array.Empty<string>(), new HashSet<string>()).Count == 0);

Check("walk budget bounds", Rules.WalkBudget(0) == 40f && Rules.WalkBudget(10000) == 300f);

var spread = Rules.Spread(new[] { 100f, 0f }, 500f)!;
Check("cash on the started stack", spread[0] == 600f && spread[1] == 0f);
spread = Rules.Spread(new[] { Rules.MaxStack - 100f, 0f }, 500f)!;
Check("cash spills over", spread[0] == Rules.MaxStack && spread[1] == 400f);
Check("cash that doesn't fit is refused", Rules.Spread(new[] { Rules.MaxStack - 100f }, 500f) == null);
Check("no slot, no cash", Rules.Spread(Array.Empty<float>(), 5f) == null);
Check("an old huge stack is left alone", Rules.Spread(new[] { 5e8f, 0f }, 500f)![1] == 500f);
Check("nothing to add", Rules.Spread(new[] { 0f }, 0f) == null && Rules.Spread(new[] { 0f }, float.NaN) == null);

int Share(int stock, int own, params int[] others) => Rules.FairShare(stock, own, others);
Check("equal parts", Share(200, 0, 0, 0, 0) == 50);
Check("alone takes all", Share(80, 0) == 80);
Check("counts what is carried", Share(30, 10, 0, 0) == 4 && Share(30, 0, 10, 0) == 14);
Check("nothing for a full one", Share(20, 40, 0, 0) == 0);
Check("odd units to the first", Share(3, 0, 0, 0, 0) == 1 && Share(5, 0, 0, 0, 0) == 2);
Check("empty shelf shares nothing", Share(0, 0, 0) == 0);
var rnd = new Random(1);
bool exact = true, fair = true;
for (int t = 0; t < 20000; t++)
{
    var start = Enumerable.Range(0, rnd.Next(1, 9)).Select(_ => rnd.Next(0, 40)).ToArray();
    var held = start.ToArray();
    int shelf = rnd.Next(0, 300), all = shelf;
    for (int i = 0; i < held.Length; i++)
    {
        int n = Rules.FairShare(shelf, held[i], held.Where((_, j) => j != i));
        if (n < 0 || n > shelf) exact = false;
        held[i] += n; shelf -= n;
    }
    // Everyone served in turn: the shelf is empty, and nobody who was served is ahead of another by more than one.
    if (shelf != 0 || held.Sum() != start.Sum() + all) exact = false;
    int lowest = held.Min();
    for (int i = 0; i < held.Length; i++) if (held[i] > start[i] && held[i] > lowest + 1) fair = false;
}
Check("shares add up", exact);
Check("shares are even", fair);

Check("amount steps", Rules.NextAmount(500, true) == 1000 && Rules.NextAmount(500, false) == 250);
Check("amount from the settings file", Rules.NextAmount(700, true) == 1000 && Rules.NextAmount(700, false) == 500);
Check("amount bounds", Rules.NextAmount(100, false) == 100 && Rules.NextAmount(50000, true) == 50000);

var safe = new Access(true) { DefaultAll = true, MinCash = 2000 };
var kept = Access.Read(Access.Write(new Dictionary<string, Access> { ["safe"] = safe, ["other"] = new Access(true) { DefaultAll = true } }));
Check("file keeps the minimum", kept.Count == 1 && kept["safe"].All && kept["safe"].MinCash == 2000);
Check("older file still opens", Access.Read("{\"Version\":1,\"Storages\":{\"g\":[\"molly\"]}}")["g"] is { MinCash: null } old && old.Allows("molly"));

string both = Access.Write(new Dictionary<string, Access> { ["safe"] = safe }, new[] { "molly", "brad" });
Check("file keeps districts", Access.ReadDistricts(both).SetEquals(new[] { "brad", "molly" }) && Access.Read(both)["safe"].MinCash == 2000);
Check("file without districts", Access.ReadDistricts("{\"Version\":1,\"Storages\":{}}").Count == 0);

Check("wheel up from the game's limit", Rules.NextCash(1000, 50000, true) == 1500 && Rules.NextCash(4500, 50000, true) == 5000 && Rules.NextCash(5000, 50000, true) == 6000);
Check("wheel up stops at what is held", Rules.NextCash(20000, 22300, true) == 22300 && Rules.NextCash(22300, 22300, true) == 22300);
Check("wheel down to round numbers", Rules.NextCash(22300, 22300, false) == 20000 && Rules.NextCash(20000, 22300, false) == 19000 && Rules.NextCash(1250, 1250, false) == 1000);
Check("wheel down stops at the game's limit", Rules.NextCash(1500, 9000, false) == 1000 && Rules.NextCash(1001, 9000, false) == 1000);
bool level = true;
for (float x = 1000; x < 3_000_000; x = Rules.NextCash(x, 9e6f, true)) level &= Rules.NextCash(Rules.NextCash(x, 9e6f, true), 9e6f, false) == x;
Check("wheel down undoes wheel up", level);

// What the save holds without the mod: five pockets and the game's own reserve.
string Item(string id, int n) => System.Text.Json.JsonSerializer.Serialize(new { DataType = "ItemData", ID = id, Quantity = n, Note = "\"quoted\" é" });
string Set(params string[] items) => System.Text.Json.JsonSerializer.Serialize(new { Items = items, SlotFilters = new[] { 1, 2 } });
string DealerDoc(params string[] reserve) => System.Text.Json.JsonSerializer.Serialize(new { ID = "benji", Cash = 12.5f, OverflowItems = new { Items = reserve } });
string[] Pack(int count, params (int At, string Item)[] held)
{
    var all = Enumerable.Repeat(Item("", 0), count).ToArray();
    foreach (var (at, item) in held) all[at] = item;
    return all;
}
(string, int)[] Held(string json, bool reserve)
{
    var root = System.Text.Json.Nodes.JsonNode.Parse(json)!;
    return (reserve ? root["OverflowItems"]! : root)["Items"]!.AsArray().Select(x => System.Text.Json.Nodes.JsonNode.Parse((string)x!)!).Select(x => ((string)x["ID"]!, (int)x["Quantity"]!)).ToArray();
}
Check("five pockets: nothing to do", Reserve.Fill(DealerDoc(Pack(10)), Set(Pack(5, (4, Item("a", 1))))) == null);
Check("extra pockets empty: nothing to do", Reserve.Fill(DealerDoc(Pack(10)), Set(Pack(10, (4, Item("a", 1))))) == null);
var filled = Reserve.Fill(DealerDoc(Pack(10, (0, Item("old", 2)))), Set(Pack(10, (0, Item("a", 1)), (5, Item("b", 20)), (9, Item("c", 3)))))!.Value;
Check("extra pockets go to the reserve", Held(filled.Dealer, true).Where(x => x.Item1 != "").SequenceEqual(new[] { ("old", 2), ("b", 20), ("c", 3) }));
Check("and only there", Held(filled.Pockets, false).Where(x => x.Item1 != "").SequenceEqual(new[] { ("a", 1) }) && Held(filled.Pockets, false).Length == 10);
Check("the rest is as it was", filled.Dealer.Contains("12.5") && filled.Pockets.Contains("SlotFilters") && (string)System.Text.Json.Nodes.JsonNode.Parse((string)System.Text.Json.Nodes.JsonNode.Parse(filled.Dealer)!["OverflowItems"]!["Items"]![1]!)!["Note"]! == "\"quoted\" é");
var tight = Reserve.Fill(DealerDoc(Pack(1)), Set(Pack(7, (5, Item("b", 20)), (6, Item("c", 3)))))!.Value;
Check("reserve full: the others stay, and it says so", tight.Left == 1 && filled.Left == 0 && Held(tight.Dealer, true)[0] == ("b", 20) && Held(tight.Pockets, false)[6] == ("c", 3) && Held(tight.Pockets, false)[5].Item1 == "");

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
