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

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
