using LooseEnds;

int run = 0, failed = 0;
void Check(string what, Decision got, Decision want) { run++; if (got != want) { failed++; Console.WriteLine($"FAILED {what}: {got}"); } }
Bench B(int product, int size, int containers, int elsewhere, int output, int jars, int bags) => new()
{
    Product = product, Size = size, Containers = containers, Elsewhere = elsewhere, Output = output, Shelves = new() { [5] = jars, [1] = bags },
};

Check("nothing to pack", Rules.Next(B(0, 5, 10, 40, 0, 10, 10)), default);
Check("the game packs jars", Rules.Next(B(12, 5, 10, 0, 0, 0, 0)), default);
Check("the game packs baggies", Rules.Next(B(3, 1, 3, 0, 0, 0, 0)), default);
Check("baggies wait for nobody", Rules.Next(B(8, 1, 3, 0, 0, 10, 0)), default);

Check("more on a shelf: fill the jar", Rules.Next(B(3, 5, 10, 40, 0, 0, 99)), new(Step.FetchProduct, 2));
Check("exactly enough", Rules.Next(B(3, 5, 10, 2, 0, 0, 99)), new(Step.FetchProduct, 2));
Check("not enough for a jar", Rules.Next(B(3, 5, 10, 1, 0, 0, 99)), new(Step.SetAside, 10, 5));
Check("no more: jars leave", Rules.Next(B(3, 5, 10, 0, 0, 0, 99)), new(Step.SetAside, 10, 5));
Check("no more, no baggies", Rules.Next(B(3, 5, 10, 0, 0, 40, 0)), new(Step.NoPackaging));
Check("jars on the output: wait", Rules.Next(B(3, 5, 10, 0, 5, 0, 99)), default);

Check("jars are gone: baggies", Rules.Next(B(3, 0, 0, 0, 0, 10, 99)), new(Step.BringPackaging, 3, 1));
Check("fewer baggies than units", Rules.Next(B(3, 0, 0, 0, 0, 10, 2)), new(Step.BringPackaging, 2, 1));
Check("new batch: jars first", Rules.Next(B(23, 0, 0, 0, 0, 10, 99)), new(Step.BringPackaging, 4, 5));
Check("few jars left", Rules.Next(B(23, 0, 0, 0, 0, 2, 99)), new(Step.BringPackaging, 2, 5));
Check("no jars at all", Rules.Next(B(23, 0, 0, 0, 0, 0, 99)), new(Step.BringPackaging, 23, 1));
Check("empty slot, one jar away", Rules.Next(B(4, 0, 0, 6, 0, 10, 99)), new(Step.FetchProduct, 1));
Check("no packaging anywhere", Rules.Next(B(4, 0, 0, 0, 0, 0, 0)), new(Step.NoPackaging));
Check("empty slot, jars on the output", Rules.Next(B(3, 0, 0, 0, 5, 10, 99)), default);
Check("more jars on the output is fine", Rules.Next(B(10, 0, 0, 0, 5, 10, 99)), new(Step.BringPackaging, 2, 5));

// Whole batches, from the first jar to the last baggie: everything gets packed, with as few containers as possible.
for (int units = 1; units <= 60; units++)
{
    int product = units, size = 5, held = 20, jars = 0, bags = 40, packedJars = 0, packedBags = 0;
    for (int guard = 0; guard < 200 && product > 0; guard++)
    {
        if (size > 0 && product >= size) { product -= size; held--; if (size == 5) packedJars++; else packedBags++; if (held == 0) size = 0; continue; }
        var d = Rules.Next(B(product, size, held, 0, 0, jars, bags));
        if (d.Step == Step.SetAside) { jars += held; held = 0; size = 0; }
        else if (d.Step == Step.BringPackaging) { size = d.Size; held = d.Amount; if (size == 5) jars -= held; else bags -= held; }
        else break;
    }
    run++;
    if (product != 0 || packedJars != units / 5 || packedBags != units % 5) { failed++; Console.WriteLine($"FAILED batch of {units}: {product} left, {packedJars} jars, {packedBags} baggies"); }
}

Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
