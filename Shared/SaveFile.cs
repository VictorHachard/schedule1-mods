using System.Text.Json.Nodes;

namespace Shared;

/// <summary>
/// A mod's file in the save's folder. A second copy is kept outside of it, where the game never cleans up:
/// it is read when the first one is damaged or missing, and a damaged file is set aside, never written over.
/// Compiled into each mod, so that they stay independent.
/// </summary>
internal sealed class SaveFile
{
    private readonly string _path, _copy;
    /// <summary>When this game was started, or nothing if it can't be known.</summary>
    private readonly string _started;

    /// <param name="folder">The save's folder.</param>
    /// <param name="copies">The mod's own folder, outside the saves.</param>
    public SaveFile(string folder, string name, string copies)
    {
        folder = Path.TrimEndingDirectorySeparator(folder);
        _path = Path.Combine(folder, name);
        // Slots have the same names for every player of the machine.
        string slot = Path.GetFileName(Path.GetDirectoryName(folder) ?? "") + "_" + Path.GetFileName(folder);
        _started = Started(Path.Combine(folder, "Metadata.json"));
        _copy = Path.Combine(copies, slot + _started + ".json");
    }

    // The same slot is used again for a new game: this date, written once by the game, tells them apart.
    private static string Started(string metadata)
    {
        try
        {
            var d = JsonNode.Parse(Text(metadata))!["CreationDate"]!;
            return "_" + string.Join("-", new[] { "Year", "Month", "Day", "Hour", "Minute", "Second" }.Select(x => (int)d[x]!));
        }
        catch { return ""; }
    }

    /// <summary>
    /// The content, or nothing when this save has none. A missing file is normal in a new game. In a game
    /// that has a copy, the save was cut short, or made without the mod: the game cleans the folder first.
    /// </summary>
    /// <param name="problem">What to write in the log, when the file could not be read.</param>
    public T? Read<T>(Func<string, T> parse, out string? problem) where T : class
    {
        problem = null;
        if (!File.Exists(_path))
        {
            if (_started == "" || !File.Exists(_copy)) return null;
            problem = $"{Path.GetFileName(_path)} is missing from the save.";
        }
        else
        {
            try { return parse(Text(_path)); }
            catch (Exception e) { problem = $"{Path.GetFileName(_path)} can't be read ({e.Message}). {SetAside()}"; }
        }
        try
        {
            if (File.Exists(_copy))
            {
                var saved = parse(Text(_copy));
                problem += " The second copy is used instead.";
                return saved;
            }
        }
        catch (Exception e) { problem += $" The second copy can't be read either ({e.Message})."; }
        return null;
    }

    private string SetAside()
    {
        try
        {
            string aside = Path.ChangeExtension(_copy, $".damaged-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_copy)!);
            File.Copy(_path, aside, true);
            return $"It is kept as {aside}.";
        }
        // Not a reason to give up on the second copy.
        catch (Exception e) { return $"It can't be kept either ({e.Message})."; }
    }

    // A backup tool or an antivirus may hold the file for a moment.
    private static string Text(string path)
    {
        for (int tries = 1; ; tries++)
        {
            try { return File.ReadAllText(path); }
            catch (IOException) when (tries < 5) { Thread.Sleep(50); }
        }
    }

    /// <summary>Written aside, then swapped: a crash leaves the old file or the new one, never half of it.</summary>
    public void Write(string text)
    {
        Swap(_path, text);
        Directory.CreateDirectory(Path.GetDirectoryName(_copy)!);
        Swap(_copy, text);
    }

    private static void Swap(string path, string text)
    {
        using (var stream = new FileStream(path + ".tmp", FileMode.Create, FileAccess.Write))
        using (var writer = new StreamWriter(stream))
        {
            writer.Write(text);
            writer.Flush();
            // On the disk, not only in the system's memory: a power cut would leave an empty file.
            stream.Flush(true);
        }
        File.Move(path + ".tmp", path, true);
    }
}
