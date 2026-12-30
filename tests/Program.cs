using AutoDeliveries;

int passed = 0, failed = 0;
void Check(string name, bool ok) { if (ok) passed++; else { failed++; Console.WriteLine("FAILED " + name); } }

// A shelf of n slots holding stacks of 10, some already started.
List<Route> Shelf(int empty, params (string Item, int Has)[] started)
{
    var slots = started.Select(s => new Slot(s.Item, id => id == s.Item ? 10 - s.Has : 0)).ToList();
    for (int i = 0; i < empty; i++) slots.Add(new Slot(null, _ => 10));
    return new List<Route> { new(slots, id => id != "refused") };
}
Need N(string item, int have, int target) => new(item, have, target, 10);

Check("half is enough", !Planner.IsLow(10, 20));
Check("below half is low", Planner.IsLow(9, 20));
Check("no target is never low", !Planner.IsLow(0, 0));
Check("one of one", Planner.IsLow(0, 1) && !Planner.IsLow(1, 1));

Check("nothing low, no order", Planner.Order(new[] { N("a", 10, 20) }, Shelf(8), 16).Count == 0);
Check("up to the target", Planner.Order(new[] { N("a", 4, 20) }, Shelf(8), 16)["a"] == 16);
var both = Planner.Order(new[] { N("a", 4, 20), N("b", 15, 20), N("c", 20, 20) }, Shelf(8), 16);
Check("tops up the rest of the shop", both["a"] == 16 && both["b"] == 5 && !both.ContainsKey("c"));

Check("started stacks first", Planner.Book(Shelf(1, ("a", 4)), "a", 6) == 6);
var shared = Shelf(1, ("a", 4)); Planner.Book(shared, "a", 6);
Check("empty slot left for another", Planner.Book(shared, "b", 10) == 10 && Planner.Book(shared, "c", 1) == 0);
Check("room is not counted twice", Planner.Book(Shelf(2), "a", 50) == 20);
Check("filtered out", Planner.Book(Shelf(2), "refused", 5) == 0);

Check("full shelf, no order", Planner.Order(new[] { N("a", 0, 20) }, Shelf(0), 16).Count == 0);
Check("no fee for a crumb", Planner.Order(new[] { N("a", 0, 100) }, Shelf(1), 16).Count == 0);
Check("limited room still worth it", Planner.Order(new[] { N("a", 0, 40) }, Shelf(2), 16)["a"] == 20);
var full = Planner.Order(new[] { N("a", 0, 500), N("b", 9, 20) }, Shelf(99), 16);
Check("van full", full["a"] == 160 && !full.ContainsKey("b"));
var van = Planner.Order(new[] { N("a", 5, 20), N("b", 0, 100) }, Shelf(99), 11);
Check("emptiest first", van["b"] == 100 && van["a"] == 10);
Check("only what sells what is low", Planner.Order(new[] { N("refused", 0, 20), N("b", 15, 20) }, Shelf(9), 16).Count == 0);

Console.WriteLine($"{passed}/{passed + failed} passed");
return failed;
