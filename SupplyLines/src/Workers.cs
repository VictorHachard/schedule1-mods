using HarmonyLib;
using Il2CppFishNet;
using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.ItemFramework;
using UnityEngine;

namespace SupplyLines;

/// <summary>
/// Gives a free handler the next route of the place. The walk, the hands and the slots booked at the
/// destination are the game's own.
/// </summary>
internal static class Workers
{
    private const float RetrySeconds = 30f;

    public static bool IsMoving(Packager handler, PlaceRoute route)
    {
        var move = handler.MoveItemBehaviour;
        return !handler.Fired && move.Enabled && move.assignedRoute != null && move.assignedRoute.Pointer == route.Game.Pointer;
    }

    public static bool HasPlaceRoutes(Packager handler, out Place place)
    {
        place = null!;
        var property = handler.AssignedProperty;
        if (property == null || !Mod.IsHostInGame) return false;
        place = Places.For(property);
        return place.Routes.Count > 0;
    }

    /// <summary>After the game found nothing at the stations for this handler.</summary>
    public static void Serve(Packager handler)
    {
        if (!HasPlaceRoutes(handler, out var place)) return;
        if (handler.Fired || !handler.PaidForToday || handler.GetHome() == null || !handler.CanWork()) return;
        if (handler.MoveItemBehaviour.Enabled || handler.IsAnyWorkInProgress()) return;

        var at = handler.transform.position;
        var ready = place.Routes.Where(r => r.State == State.Ready && r.Mover == null && r.Complete)
            .Select(r => new Candidate<PlaceRoute>(r, Distance(at, r.Game), r.WaitingSince)).ToList();
        if (ready.Count == 0) return;
        foreach (var r in Rules.Order(ready, Time.time))
        {
            var item = r.Game.GetItemReadyToMove();
            if (item == null) continue;
            var move = handler.MoveItemBehaviour;
            if (!move.CanGetToSource(r.Game) || !move.CanGetToDestination(r.Game))
            {
                r.BlockedUntil = Time.time + RetrySeconds;
                continue;
            }
            move.Initialize(r.Game, item, item.Quantity, false);
            move.Enable_Networked();
            handler.MarkIsWorking();
            r.Mover = handler;
            r.State = State.Moving;
            r.WaitingSince = -1f;
            return;
        }
    }

    private static float Distance(Vector3 from, AdvancedTransitRoute route)
    {
        var points = route.Source.AccessPoints;
        return points == null || points.Length == 0 ? 0f : Vector3.Distance(from, points[0].position);
    }
}

[HarmonyPatch(typeof(Packager), nameof(Packager.UpdateBehaviour))]
internal static class AfterStations
{
    private static void Postfix(Packager __instance) => Mod.Guard("handler", () => { if (InstanceFinder.IsServer) Workers.Serve(__instance); });
}

/// <summary>Once the place has routes, those written on the handlers rest.</summary>
[HarmonyPatch(typeof(Packager), nameof(Packager.GetTransitRouteReady))]
internal static class OwnRoutesRest
{
    private static void Postfix(Packager __instance, ref AdvancedTransitRoute? __result)
    {
        AdvancedTransitRoute? result = __result;
        Mod.Guard("own routes", () => { if (result != null && Workers.HasPlaceRoutes(__instance, out _)) result = null; });
        __result = result;
    }
}
