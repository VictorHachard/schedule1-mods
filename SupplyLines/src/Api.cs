using Il2CppScheduleOne.Management;
using Prop = Il2CppScheduleOne.Property.Property;

namespace SupplyLines;

/// <summary>For other mods. Auto Deliveries reads this to know which docks are emptied.</summary>
public static class Api
{
    /// <summary>The routes every handler of this property follows. Empty: each handler follows their own.</summary>
    public static AdvancedTransitRoute[] RoutesOf(Prop property) =>
        Mod.IsHostInGame ? Places.For(property).Routes.Where(r => r.Complete).Select(r => r.Game).ToArray() : Array.Empty<AdvancedTransitRoute>();
}
