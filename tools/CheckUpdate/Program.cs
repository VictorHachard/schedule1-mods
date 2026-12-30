// Compares the installed game with the one the mods were last tested on.
//   CheckUpdate <game folder> <folder with the mods' dll> <baseline.json> [--save]
// Every game method the mods call or patch is looked up: gone, changed inside, or the same.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Iced.Intel;
using Mono.Cecil;

if (args.Length < 3) { Console.WriteLine("CheckUpdate <game folder> <mods folder> <baseline.json> [--save]"); return 2; }
string game = args[0], mods = args[1], baseline = args[2];
bool save = args.Contains("--save");

// ---- what the mods use ----
var used = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
void Use(string type, string member, string mod)
{
    string key = $"{Clean(type)}::{member}";
    if (!used.TryGetValue(key, out var by)) used[key] = by = new();
    by.Add(mod);
}
foreach (var dll in Directory.GetFiles(mods, "*.dll"))
{
    var module = ModuleDefinition.ReadModule(dll);
    string mod = Path.GetFileNameWithoutExtension(dll);
    if (module.GetTypes().All(t => t.BaseType?.Name != "MelonMod")) continue;
    foreach (var m in module.GetMemberReferences())
        if (m.DeclaringType.GetElementType().FullName.StartsWith("Il2CppScheduleOne.")) Use(m.DeclaringType.GetElementType().FullName, m.Name, mod);
    foreach (var a in module.GetTypes().SelectMany(t => t.CustomAttributes).Where(a => a.AttributeType.Name == "HarmonyPatch"))
        if (a.ConstructorArguments.Count >= 2 && a.ConstructorArguments[0].Value is TypeReference t && a.ConstructorArguments[1].Value is string name) Use(t.FullName, name, mod + " (hook)");
}
if (used.Count == 0) { Console.WriteLine("No mod found in " + mods); return 2; }

// ---- what the game has now ----
string temp = Directory.CreateTempSubdirectory("s1check").FullName;
var now = new SortedDictionary<string, string>(StringComparer.Ordinal);
try
{
    string tool = Path.Combine(game, @"MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\Cpp2IL.exe");
    var start = new ProcessStartInfo(tool) { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = temp };
    foreach (var a in new[] { "--game-path", game, "--exe-name", "Schedule I", "--use-processor", "attributeinjector", "--output-as", "dll_empty", "--output-to", temp }) start.ArgumentList.Add(a);
    using (var p = Process.Start(start)!)
    {
        p.ErrorDataReceived += (_, _) => { };
        p.BeginErrorReadLine();
        p.StandardOutput.ReadToEnd();
        p.WaitForExit();
    }
    byte[] code = File.ReadAllBytes(Path.Combine(game, "GameAssembly.dll"));
    var sections = Sections(code);
    foreach (var dll in Directory.GetFiles(temp, "*.dll").Where(f => Path.GetFileName(f) is "Assembly-CSharp.dll" or "ScheduleOne.Core.dll"))
        foreach (var type in ModuleDefinition.ReadModule(dll, new ReaderParameters { InMemory = true }).GetTypes())
        {
            string owner = Clean(type.FullName);
            foreach (var f in type.Fields)
                foreach (var name in new[] { "get_" + f.Name, "set_" + f.Name }) if (used.ContainsKey($"{owner}::{name}")) now[$"{owner}::{name}"] = "field " + f.FieldType.Name;
            foreach (var group in type.Methods.GroupBy(m => m.Name == ".ctor" ? ".ctor" : m.Name))
            {
                string key = $"{owner}::{group.Key}";
                if (used.ContainsKey(key)) now[key] = string.Join(" ", group.Select(m => Shape(m, code, sections)).OrderBy(x => x, StringComparer.Ordinal));
            }
        }
}
finally { Directory.Delete(temp, true); }

string build = Build(game);
Console.WriteLine($"Installed game: build {build}. {used.Count} game members used by the mods.");
if (now.Count == 0) { Console.WriteLine("The game could not be read. Start it once with MelonLoader, then try again."); return 2; }

// Names made up by Il2CppInterop never appear in the game itself.
var unknown = used.Keys.Where(k => !now.ContainsKey(k)).ToList();
if (save)
{
    File.WriteAllText(baseline, JsonSerializer.Serialize(new Baseline(build, now, unknown), new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine($"Saved: {now.Count} members, {unknown.Count} that only exist in the generated assemblies.");
    return 0;
}
var old = JsonSerializer.Deserialize<Baseline>(File.ReadAllText(baseline))!;
Console.WriteLine($"Last tested on: build {old.Build}.");
int problems = 0;
foreach (var (key, by) in used)
{
    string who = string.Join(", ", by);
    if (!old.Members.TryGetValue(key, out var before))
    {
        if (!old.Generated.Contains(key)) { problems++; Console.WriteLine($"NEW      {key}  [{who}]: not in the baseline"); }
    }
    else if (!now.TryGetValue(key, out var after)) { problems++; Console.WriteLine($"GONE     {key}  [{who}]"); }
    else if (after != before) { problems++; Console.WriteLine($"CHANGED  {key}  [{who}]"); }
}
Console.WriteLine(problems == 0 ? "Everything the mods use is the same." : $"{problems} to look at.");
return problems == 0 ? 0 : 1;

// ---- helpers ----
static string Clean(string type) => Regex.Replace(type.Replace("Il2CppScheduleOne", "ScheduleOne"), "<.*?>|[<>]", "_");

static string Build(string game)
{
    var manifest = Path.Combine(game, @"..\..\appmanifest_3164500.acf");
    var m = File.Exists(manifest) ? Regex.Match(File.ReadAllText(manifest), "\"buildid\"\\s+\"(\\d+)\"") : Match.Empty;
    return m.Success ? m.Groups[1].Value : "unknown";
}

static List<(uint Rva, uint Size, uint Raw)> Sections(byte[] f)
{
    int pe = BitConverter.ToInt32(f, 0x3C), count = BitConverter.ToUInt16(f, pe + 6), at = pe + 24 + BitConverter.ToUInt16(f, pe + 20);
    return Enumerable.Range(0, count).Select(i => at + i * 40).Select(o => (BitConverter.ToUInt32(f, o + 12), BitConverter.ToUInt32(f, o + 16), BitConverter.ToUInt32(f, o + 20))).ToList();
}

// The kinds of instructions, their registers and small constants: addresses move at every build and are left out.
static string Shape(MethodDefinition m, byte[] code, List<(uint Rva, uint Size, uint Raw)> sections)
{
    string sign = $"({string.Join(",", m.Parameters.Select(p => p.ParameterType.Name))}){m.ReturnType.Name}";
    var a = m.CustomAttributes.FirstOrDefault(c => c.AttributeType.Name == "AddressAttribute");
    string Field(string n) => a?.Fields.FirstOrDefault(f => f.Name == n).Argument.Value?.ToString() ?? "";
    if (!Field("RVA").StartsWith("0x") || !Field("Length").StartsWith("0x")) return sign;
    uint rva = Convert.ToUInt32(Field("RVA"), 16), length = Convert.ToUInt32(Field("Length"), 16);
    var s = sections.FirstOrDefault(s => rva >= s.Rva && rva < s.Rva + s.Size);
    if (s.Size == 0) return sign;
    var text = new StringBuilder();
    var decoder = Iced.Intel.Decoder.Create(64, new ByteArrayCodeReader(code, (int)(rva - s.Rva + s.Raw), (int)length), rva);
    while (decoder.IP < rva + length)
    {
        var i = decoder.Decode();
        if (i.IsInvalid || i.Mnemonic == Mnemonic.Int3 || i.Mnemonic == Mnemonic.Nop) continue;
        text.Append((int)i.Code);
        if (!i.IsIPRelativeMemoryOperand && i.MemoryBase != Register.None) text.Append('@').Append(i.MemoryDisplacement64);
        text.Append(';');
    }
    return $"{sign}#{Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(text.ToString())))[..12]}";
}

internal sealed record Baseline(string Build, SortedDictionary<string, string> Members, List<string> Generated);
