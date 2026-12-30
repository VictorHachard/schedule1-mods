using Il2CppScheduleOne.Management;
using Prop = Il2CppScheduleOne.Property.Property;

namespace AutoDeliveries;

/// <summary>The routes of a whole property, when the Supply Lines mod is there. It is not required.</summary>
internal static class SharedRoutes
{
    private static readonly Lazy<Func<Prop, AdvancedTransitRoute[]>?> Read = new(() =>
        (Func<Prop, AdvancedTransitRoute[]>?)AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "SupplyLines")
            ?.GetType("SupplyLines.Api")?.GetMethod("RoutesOf")?.CreateDelegate(typeof(Func<Prop, AdvancedTransitRoute[]>)));

    public static AdvancedTransitRoute[] Of(Prop property) => Read.Value?.Invoke(property) ?? Array.Empty<AdvancedTransitRoute>();
}
