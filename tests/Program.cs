using DealerLogistics;

int failed = 0, run = 0;
void Check(string what, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAIL " + what); } }

void Name(string? name, bool stock, string reserved = "") =>
    Check($"name '{name}'", Rules.IsStockName(name!, out string r) == stock && r == reserved);

Name("Dealer", true);
Name("  dealers ", true);
Name("DEALER 2", true);
Name("Dealer Molly", true, "Molly");
Name("Dealer: Molly", true, "Molly");
Name("Dealer (Molly)", true, "Molly");
Name("Dealership", false);
Name("My dealer", false);
Name("Casier", false);
Name("", false);
Name(null, false);

Check("shared serves all", Rules.Serves("", "Molly"));
Check("reserved ignores case", Rules.Serves("molly", "Molly"));
Check("reserved refuses others", !Rules.Serves("Molly", "Benji"));

Check("restock below limit", Rules.NeedsStock(4, 5) && !Rules.NeedsStock(5, 5));

var order = Rules.PickOrder(new[] { "a", "a", "b", "c", "c" }, new HashSet<string> { "c" });
Check("carried, then new kinds, then the rest", order.SequenceEqual(new[] { 3, 4, 0, 2, 1 }));
Check("empty shelf", Rules.PickOrder(Array.Empty<string>(), new HashSet<string>()).Count == 0);

Check("walk budget bounds", Rules.WalkBudget(0) == 40f && Rules.WalkBudget(10000) == 300f);

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
