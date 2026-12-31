using Shared;

int run = 0, failed = 0;
void Check(string what, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAILED " + what); } }

string root = Path.Combine(Path.GetTempPath(), "savefile-" + Guid.NewGuid().ToString("N"));
string save = Path.Combine(root, "player", "SaveGame_1"), copies = Path.Combine(root, "copies");
Directory.CreateDirectory(save);
string main = Path.Combine(save, "Mod.json"), copy = Path.Combine(copies, "player_SaveGame_1.json");
string Parse(string s) => s.StartsWith("ok") ? s : throw new FormatException("bad");
int Damaged() => Directory.Exists(copies) ? Directory.GetFiles(copies, "*.damaged-*").Length : 0;
try
{
    var f = new SaveFile(save, "Mod.json", copies);
    Check("no file", f.Read(Parse, out var problem) == null && problem == null);
    f.Write("ok 1");
    Check("read back", f.Read(Parse, out problem) == "ok 1" && problem == null);
    Check("two copies", File.ReadAllText(main) == "ok 1" && File.ReadAllText(copy) == "ok 1");
    Check("nothing left over", Directory.GetFiles(save).Length == 1);

    foreach (var bad in new[] { "", "\0\0\0\0", "{\"half" })
    {
        File.WriteAllText(main, bad);
        int before = Damaged();
        Check("damaged: the copy", f.Read(Parse, out problem) == "ok 1" && problem != null);
        Check("damaged: kept", Damaged() == before + 1 && Directory.GetFiles(copies, "*.damaged-*").Any(x => File.ReadAllText(x) == bad));
        Thread.Sleep(5);
    }
    File.WriteAllText(copy, "bad too");
    Check("both damaged: starts empty", f.Read(Parse, out problem) == null && problem!.Contains("either"));
    File.Delete(copy);
    Check("no copy: starts empty", f.Read(Parse, out problem) == null && problem != null);

    f.Write("ok 2");
    File.Delete(main);
    Check("missing, and nothing tells which game it is: starts empty", f.Read(Parse, out problem) == null && problem == null);

    // The game's own file, with the date the game was started.
    void Game(int second) => File.WriteAllText(Path.Combine(save, "Metadata.json"),
        $"{{\"CreationDate\":{{\"Year\":2026,\"Month\":1,\"Day\":2,\"Hour\":3,\"Minute\":4,\"Second\":{second}}},\"LastPlayedDate\":{{\"Year\":{second}}}}}");
    SaveFile Open() => new(save, "Mod.json", copies);
    Game(5);
    Check("first save of this game: no file", Open().Read(Parse, out problem) == null && problem == null);
    Open().Write("ok 5");
    File.Delete(main);
    Check("save cut short: the copy", Open().Read(Parse, out problem) == "ok 5" && problem != null);
    Game(6);
    Check("new game in the same slot: not the old settings", Open().Read(Parse, out problem) == null && problem == null);
    Open().Write("ok 6");
    Game(5);
    File.Delete(main);
    Check("each game has its own copy", Open().Read(Parse, out problem) == "ok 5");
    File.Delete(Path.Combine(save, "Metadata.json"));

    var other = new SaveFile(save.Replace("SaveGame_1", "SaveGame_2") + Path.DirectorySeparatorChar, "Mod.json", copies);
    Directory.CreateDirectory(save.Replace("SaveGame_1", "SaveGame_2"));
    other.Write("ok other");
    f.Write("ok 3");
    using (var held = new FileStream(main, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        Check("held by another program: the copy", f.Read(Parse, out problem) == "ok 3" && problem != null);
    Check("released: read again", f.Read(Parse, out problem) == "ok 3" && problem == null);
    f.Write("ok 2");
    Check("slots don't mix", File.ReadAllText(copy) == "ok 2" && File.Exists(Path.Combine(copies, "player_SaveGame_2.json")));
}
finally { Directory.Delete(root, true); }
Console.WriteLine($"{run - failed}/{run} passed");
return failed == 0 ? 0 : 1;
