using HarmonyLib;
using Il2CppScheduleOne.Economy;
using UnityEngine;

namespace DealerLogistics;

/// <summary>A dealer on a trip finishes it before leaving for a deal, as long as the deal can wait.</summary>
[HarmonyPatch(typeof(Dealer), nameof(Dealer.CheckAttendStart))]
internal static class DealStart
{
    private static bool Prefix(Dealer __instance)
    {
        bool hold = false;
        Mod.Guard("deal start", () => hold = Dispatcher.HoldsDeals(__instance));
        return !hold;
    }
}

/// <summary>
/// One outing: walk to the property's entrance, then to the storage. Many interiors are cut off
/// from the walkable map, so when the storage can't be reached on foot the dealer steps in out of
/// sight for a moment, the way NPCs enter buildings in this game, and comes back out at the entrance.
/// </summary>
internal sealed class Trip
{
    private enum Stage { Leave, ToEntrance, ToStorage, Inside, Working }

    private const float WorkSeconds = 2.5f, Near = 2.5f;

    public readonly Store? Vault, Stock;
    public bool Interrupted { get; private set; }

    private readonly Dealer _dealer;
    private readonly Queue<(Store Store, bool Deposit)> _stops = new();
    private Stage _stage = Stage.Leave;
    private float _deadline, _repath;
    private bool _holding, _hidden;
    private float _usualSpeed;

    public Trip(Dealer dealer, Store? vault, Store? stock)
    {
        _dealer = dealer;
        Vault = vault;
        Stock = stock;
        if (vault != null) _stops.Enqueue((vault, true));
        if (stock != null) _stops.Enqueue((stock, false));
    }

    public string Status
    {
        get
        {
            if (_stops.Count == 0) return Text.Idle;
            var (store, deposit) = _stops.Peek();
            return deposit ? Text.ToVault(store.Place) : Text.ToStock(store.Place);
        }
    }

    public static bool OnDeal(Dealer d) => d._attendDealBehaviour != null && d._attendDealBehaviour.Enabled;

    /// <summary>Free to go: awake, not on a deal and not doing anything but following their routine.</summary>
    public static bool CanLeave(Dealer d)
    {
        if (!d.IsConscious || OnDeal(d) || d.DialogueHandler.IsDialogueInProgress) return false;
        var active = d.Behaviour.activeBehaviour;
        return active == null || active.Name == "Follow Schedule";
    }

    /// <summary>Returns false when the trip is over, finished or not.</summary>
    public bool Step()
    {
        if (_dealer == null) return false;
        // Talking to the dealer pauses the trip; a deal, a fight or an arrest ends it.
        if (_dealer.DialogueHandler.IsDialogueInProgress) { _deadline += 0.2f; return true; }
        if (!_hidden && !CanLeave(_dealer))
        {
            Interrupted = true;
            return Finish();
        }
        if (_stops.Count == 0) return Finish();
        var (store, deposit) = _stops.Peek();
        // Picked up, sold, or unticked on the clipboard while they were on their way.
        if (!store.Alive || !store.Access.Allows(_dealer.ID))
        {
            Hide(false);
            _stops.Dequeue();
            _stage = Stage.Leave;
            return true;
        }

        switch (_stage)
        {
            case Stage.Leave:
                Hold();
                WalkTo(store.Entrance, Stage.ToEntrance);
                break;

            case Stage.ToEntrance:
                if (!Arrived(store.Entrance)) break;
                if (_dealer.Movement.CanGetTo(store.AccessPoint, Near)) WalkTo(store.AccessPoint, Stage.ToStorage);
                else
                {
                    _dealer.Movement.Stop();
                    Hide(true);
                    Wait(Stage.Inside);
                }
                break;

            case Stage.ToStorage:
                if (!Arrived(store.AccessPoint)) break;
                _dealer.Movement.Stop();
                _dealer.Movement.FacePoint(store.Entity.transform.position, 0.4f);
                Wait(Stage.Working);
                break;

            case Stage.Inside:
            case Stage.Working:
                if (Time.time < _deadline) break;
                if (deposit) Dispatcher.Deposit(_dealer, store); else Dispatcher.Restock(_dealer, store);
                _stops.Dequeue();
                // Next stop in the same property: no need to walk out and back in.
                if (_stops.Count > 0 && _stops.Peek().Store.Property == store.Property)
                {
                    if (_stage == Stage.Inside) Wait(Stage.Inside);
                    else WalkTo(_stops.Peek().Store.AccessPoint, Stage.ToStorage);
                    break;
                }
                Hide(false);
                _stage = Stage.Leave;
                break;
        }
        return true;
    }

    public void Release()
    {
        Hide(false);
        if (!_holding) return;
        _holding = false;
        _dealer.Movement.SpeedController.SetSpeedMultiplier(_usualSpeed);
        _dealer.Behaviour.ScheduleManager.EnableSchedule();
    }

    private bool Finish()
    {
        Release();
        return false;
    }

    // The routine is switched off for the trip, otherwise it sends the dealer back home at once.
    private void Hold()
    {
        if (_holding) return;
        _holding = true;
        _dealer.Behaviour.ScheduleManager.DisableSchedule();
        var speed = _dealer.Movement.SpeedController;
        _usualSpeed = speed._speedMultiplier;
        speed.SetSpeedMultiplier(_usualSpeed * Math.Clamp(Mod.TripSpeed.Value, 0.5f, 4f));
        if (_dealer.isInBuilding) _dealer.ExitBuilding(_dealer.CurrentBuilding);
    }

    private void Hide(bool hidden)
    {
        if (_hidden == hidden) return;
        _hidden = hidden;
        _dealer.SetVisible(!hidden, true);
    }

    private void Wait(Stage next)
    {
        _stage = next;
        _deadline = Time.time + WorkSeconds;
    }

    private void WalkTo(Vector3 target, Stage stage)
    {
        _stage = stage;
        _deadline = Time.time + Rules.WalkBudget(Vector3.Distance(_dealer.transform.position, target));
        _repath = 0f;
    }

    private bool Arrived(Vector3 target)
    {
        if (Vector3.Distance(_dealer.Movement.FootPosition, target) < Near) return true;
        if (Time.time > _deadline)
        {
            Mod.Log.Msg($"{_dealer.FirstName}: no way on foot, placed at the destination.");
            _dealer.Movement.Warp(target);
            return true;
        }
        if (Time.time >= _repath && !_dealer.Movement.IsMoving)
        {
            _repath = Time.time + 2f;
            _dealer.Movement.SetDestination(target);
        }
        return false;
    }
}
