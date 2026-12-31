using Il2CppFishNet;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.Product;
using MelonLoader.Utils;
using Shared;
using UnityEngine.Events;

namespace StreetLedger;

/// <summary>
/// Every sale. The game keeps the last 500 and sends them to all the players: new ones are copied from there,
/// and the host writes the whole history in the save's folder.
/// </summary>
internal static class Book
{
    private static readonly List<Sale> _sales = new();
    private static readonly HashSet<int> _known = new();
    private static UnityAction? _onSaved;
    private static bool _loaded;

    public static IReadOnlyList<Sale> Sales => _sales;
    /// <summary>Grows with each change, so that the screen knows when to draw again.</summary>
    public static int Revision { get; private set; }

    public static void Reset()
    {
        _sales.Clear();
        _known.Clear();
        _loaded = false;
        Revision++;
    }

    public static void Tick()
    {
        if (!_loaded)
        {
            _loaded = true;
            Load();
        }
        // The newest are at the end: going back stops at the first one already known.
        var receipts = NetworkSingleton<ProductManager>.Instance.ContractReceipts;
        int from = receipts.Count;
        while (from > 0 && !_known.Contains(receipts[from - 1].ReceiptId)) from--;
        if (from == receipts.Count) return;
        for (int i = from; i < receipts.Count; i++)
            if (_known.Add(receipts[i].ReceiptId)) _sales.Add(Copy(receipts[i]));
        Revision++;
    }

    private static Sale Copy(ContractReceipt r)
    {
        var products = NetworkSingleton<ProductManager>.Instance;
        var customer = NPCManager.GetNPC(r.CustomerId)?.GetComponent<Customer>();
        // The game doesn't say which dealer it was: the one who has this customer now.
        var dealer = r.CompletedBy == EContractParty.PlayerDealer ? customer?.AssignedDealer : null;
        var items = new List<(string, int, float)>();
        foreach (var i in r.Items)
        {
            var product = Registry.GetItem(i.String)?.TryCast<ProductDefinition>();
            items.Add((i.String, i.Int, product == null ? 0f : product.MarketValue));
        }
        float cut = r.CompletedBy != EContractParty.PlayerDealer ? 0f : dealer == null ? 0.2f : dealer.DealerData.SalesCutPercentage;
        return new Sale(r.ReceiptId, r.CompletionTime.elapsedDays, r.CompletionTime.time, (Seller)(int)r.CompletedBy, dealer == null ? "" : dealer.ID,
            r.CustomerId, customer == null ? "" : customer.NPC.Region.ToString(), r.AmountPaid, cut, Stats.Split(r.AmountPaid, items));
    }

    // ---- file ----

    private static SaveFile File => new(Singleton<LoadManager>.Instance.LoadedGameFolderPath, "StreetLedger.json", Path.Combine(MelonEnvironment.UserDataDirectory, "StreetLedger"));

    private static void Load()
    {
        if (!InstanceFinder.IsServer) return;
        // The game deletes files it doesn't know from the save folder each time it saves,
        // so ours is written again right after.
        _onSaved ??= (UnityAction)(() => Mod.Guard("save", Save));
        var saves = Singleton<SaveManager>.Instance;
        saves.onSaveComplete.RemoveListener(_onSaved);
        saves.onSaveComplete.AddListener(_onSaved);
        var saved = File.Read(SalesFile.Read, out string? problem);
        if (problem != null) Mod.Log.Warning(problem);
        if (saved == null) return;
        // An older save put back by hand: what came after it never happened.
        int today = NetworkSingleton<TimeManager>.Instance.ElapsedDays;
        foreach (var s in saved) if (s.Day <= today && _known.Add(s.Id)) _sales.Add(s);
        Revision++;
        Mod.Log.Msg($"{_sales.Count} sales loaded.");
    }

    private static void Save()
    {
        if (!_loaded || !Mod.IsInGame || !InstanceFinder.IsServer) return;
        Tick();
        File.Write(SalesFile.Write(_sales));
    }
}
