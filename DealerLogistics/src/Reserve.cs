using System.Text.Json.Nodes;

namespace DealerLogistics;

/// <summary>
/// What a dealer carries, as the game would write it without this mod. It reads five pockets and drops the rest,
/// but every dealer also has a reserve of ten, that the game fills and empties by itself: the extra
/// pockets are written there. Knows nothing of the game.
/// </summary>
public static class Reserve
{
    public const int GamePockets = 5;

    /// <param name="dealer">The dealer's own data, with "OverflowItems".</param>
    /// <param name="pockets">The "Inventory" data.</param>
    /// <returns>Both texts, or nothing when there is nothing to change, and how many items found no room.</returns>
    public static (string Dealer, string Pockets, int Left)? Fill(string dealer, string pockets)
    {
        var pocketsDoc = JsonNode.Parse(pockets)!;
        var items = pocketsDoc["Items"]!.AsArray();
        var extra = new List<int>();
        for (int i = GamePockets; i < items.Count; i++) if (!IsEmpty((string)items[i]!)) extra.Add(i);
        if (extra.Count == 0) return null;

        var dealerDoc = JsonNode.Parse(dealer)!;
        var reserve = dealerDoc["OverflowItems"]!["Items"]!.AsArray();
        int next = 0;
        int moved = 0;
        foreach (int i in extra)
        {
            while (next < reserve.Count && !IsEmpty((string)reserve[next]!)) next++;
            // Full, which takes more than ten kinds of items: the others stay where they are.
            if (next == reserve.Count) break;
            string item = (string)items[i]!, empty = (string)reserve[next]!;
            reserve[next] = item;
            items[i] = empty;
            moved++;
        }
        return (dealerDoc.ToJsonString(), pocketsDoc.ToJsonString(), extra.Count - moved);
    }

    private static bool IsEmpty(string item) => item == "" || string.IsNullOrEmpty((string?)JsonNode.Parse(item)?["ID"]);
}
