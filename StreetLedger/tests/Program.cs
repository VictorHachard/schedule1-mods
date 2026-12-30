using StreetLedger;

int run = 0, failed = 0, id = 0;
void Check(string what, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAILED " + what); } }
bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;
Sale S(int day, float amount, Seller by = Seller.Player, string dealer = "", string product = "kush", int units = 1, int time = 1200, string who = "ann", string region = "Docks") =>
    new(++id, day, time, by, dealer, who, region, amount, by == Seller.Dealer ? 0.2f : 0f, new() { new(product, units, amount) });

var none = Stats.Of(Array.Empty<Sale>(), 5, 1200, 7);
Check("no sale", none.Net == 0 && none.Sales == 0 && none.PerDay == 0 && none.Change == null && none.Bars.Count == 7 && none.Products.Count == 0);
Check("no sale, all", Stats.Of(Array.Empty<Sale>(), 5, 1200, Stats.All).Bars.Count == 1);

var day = Stats.Of(new[] { S(10, 100), S(10, 100, Seller.Dealer, "brad"), S(10, 500, Seller.Cartel), S(9, 70) }, 10, 1200, 1);
Check("net takes the cut off", Near(day.Net, 180) && Near(day.Paid, 200) && Near(day.Commission, 20));
Check("cartel is not income", day.Sales == 2 && day.CartelSales == 1 && Near(day.LostToCartel, 500));
Check("only today", day.Bars.Count == 1 && day.Days == 1);
Check("by hand and by dealer", day.Dealers.Count == 2 && day.Dealers[0].Key == Stats.ByHand && Near(day.Dealers[1].Net, 80) && day.Dealers[1].Key == "brad");
Check("ranks add up", new[] { day.Products, day.Dealers, day.Customers, day.Regions }.All(r => Near(r.Sum(x => x.Net), day.Net)));

var week = Stats.Of(new[] { S(4, 70), S(10, 70) }, 10, 1200, 7);
Check("seven days", week.Bars.Count == 7 && Near(week.Net, 140) && Near(week.PerDay, 20) && week.Bars[0].FirstDay == 4 && week.Bars[6].LastDay == 10);
Check("short history, fair average", Near(Stats.Of(new[] { S(9, 100), S(10, 100) }, 10, 1200, 30).PerDay, 100));

// The day before counts up to the same time only.
var fair = Stats.Of(new[] { S(8, 1), S(9, 100, time: 1000), S(9, 900, time: 2000), S(10, 150, time: 900) }, 10, 1200, 1);
Check("change at the same time of day", fair.Change is float c && Near(c, 0.5f));
Check("no change without history", Stats.Of(new[] { S(9, 100), S(10, 100) }, 10, 1200, 7).Change == null);
Check("no change for all", Stats.Of(new[] { S(1, 100), S(10, 100) }, 10, 1200, Stats.All).Change == null);
Check("cartel not in change", Stats.Of(new[] { S(8, 1), S(9, 100, Seller.Cartel), S(10, 1) }, 10, 1200, 1).Change == null);

var longRun = Stats.Of(Enumerable.Range(0, 300).Select(d => S(d, 10)).ToList(), 299, 1200, Stats.All);
Check("long history in weeks", longRun.Bars.Count <= 31 && (longRun.Bars[0].LastDay - longRun.Bars[0].FirstDay + 1) % 7 == 0 && Near(longRun.Bars.Sum(b => b.Net), 3000) && longRun.Bars[^1].LastDay == 299);
Check("31 days stay days", Stats.Of(Enumerable.Range(0, 31).Select(d => S(d, 10)).ToList(), 30, 1200, Stats.All).Bars.Count == 31);

var split = Stats.Split(300, new[] { ("a", 1, 100f), ("b", 2, 25f), ("a", 1, 100f) });
Check("split by price", split.Count == 2 && Near(split[0].Amount, 240) && split[0].Units == 2 && Near(split[1].Amount, 60));
Check("split without price", Near(Stats.Split(90, new[] { ("a", 1, 0f), ("b", 2, 0f) })[1].Amount, 60));
Check("split nothing", Stats.Split(90, Array.Empty<(string, int, float)>()).Count == 0);

Check("ceiling", Stats.Ceiling(0) == 100 && Near(Stats.Ceiling(21470), 25000) && Near(Stats.Ceiling(1000), 1000) && Near(Stats.Ceiling(5100), 10000) && Near(Stats.Ceiling(180), 200));

var some = new List<Sale> { S(3, 10.5f, Seller.Dealer, "brad", "é \"x\"", 5) };
var back = SalesFile.Read(SalesFile.Write(some));
Check("file round trip", back.Count == 1 && back[0] with { Lines = some[0].Lines } == some[0] && back[0].Lines.SequenceEqual(some[0].Lines));
bool threw = false; try { SalesFile.Read("{\"Version\":2}"); } catch (InvalidDataException) { threw = true; }
Check("newer file refused", threw);
Console.WriteLine($"file size per sale {SalesFile.Write(Enumerable.Range(0, 1000).Select(d => S(d, 10))).Length / 1000} bytes");

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
