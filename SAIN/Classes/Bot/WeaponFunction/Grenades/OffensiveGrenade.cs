using System;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace SAIN.SAINComponent.Classes.WeaponFunction;

public partial class GrenadeThrowDecider
{
    private ThrowWeap _pendingRelease;
    private float _releaseDeadline;

    internal void ProjectileLeftHand(Grenade projectile)
    {
#if SPT5
        if (_pendingRelease == null || projectile?.WeaponSource?.TryCast<ThrowWeap>() is not { } item || item.Id != _pendingRelease.Id)
#else
        if (_pendingRelease == null || projectile?.WeaponSource is not ThrowWeap item || item.Id != _pendingRelease.Id)
#endif
        {
            return;
        }

        _pendingRelease = null;
        if (UnityEngine.Time.time <= _releaseDeadline && TacticalRoleScope.Supports(Bot) && TacticalIntegration.Allows(Bot))
        {
            Bot.OnTacticalManeuver("G01", "projectile released");
        }
    }

    private readonly HashSet<string> _candidateIds = new(StringComparer.Ordinal);

    // Higher rank is preferred when the previously selected item cannot be used.
    private static int Rank(ThrowWeap item, bool allowFlash)
    {
        if (
            item == null
            || item.IsDummy
            || item.EmitTime != 0
            || !float.IsFinite(item.MaxExplosionDistance)
            || !float.IsFinite(item.Blindness.y)
            || !float.IsFinite(item.Contusion.y)
            || item.MaxExplosionDistance < 0
            || item.Blindness.y < 0
            || item.Contusion.y < 0
            || item.FragmentsCount < 0
        )
        {
            return 0;
        }

        return item.ThrowType switch
        {
            ThrowWeapType.frag_grenade when item.MaxExplosionDistance > 0 => 2,
            ThrowWeapType.flash_grenade
                when allowFlash && item.Blindness.y > 0 && item.MaxExplosionDistance == 0 && item.FragmentsCount == 0 => 1,
            _ => 0,
        };
    }

    private bool FilterGrenades
    {
        get { return GlobalSettings.General.FilterOffensiveGrenades && TacticalRoleScope.Supports(Bot) && TacticalIntegration.Allows(Bot); }
    }

    private ThrowWeap ChooseCarriedGrenade(ThrowWeap current)
    {
        _candidateIds.Clear();
        int visited = 0;
        int bestRank = 0;
        ThrowWeap best = null;
        foreach (var carried in Player.Inventory.GetPlayerItems(EPlayerItems.Equipment))
        {
            if (++visited > 256)
            {
                return null;
            }

#if SPT5
            if (carried?.TryCast<ThrowWeap>() is not { } item)
#else
            if (carried is not ThrowWeap item)
#endif
            {
                continue;
            }

            string id = item.Id.ToString();
            if (_candidateIds.Count >= 32 || string.IsNullOrEmpty(id) || !_candidateIds.Add(id))
            {
                return null;
            }

            int rank = Rank(item, GlobalSettings.General.AllowOffensiveFlash);
            if (rank == 0)
            {
                continue;
            }

#if SPT5
            if (GameIdentity.Same(item, current))
#else
            if (ReferenceEquals(item, current))
#endif
            {
                rank = 3;
            }

            if (rank > bestRank || (rank == bestRank && string.CompareOrdinal(id, best.Id.ToString()) < 0))
            {
                bestRank = rank;
                best = item;
            }
        }

        return best;
    }

    private bool PrepareCarriedGrenade(BotGrenadeController controller)
    {
        if (!FilterGrenades)
        {
            return true;
        }

        if (controller.ThrowindNow)
        {
            return false;
        }

        // A multi-frame arc is already bound to this item. Ownership is checked again at release.
        if (
            _throwEnemy != null
#if SPT5
            && GameIdentity.Same(_throwItem, controller.grenade)
#else
            && ReferenceEquals(_throwItem, controller.grenade)
#endif
            && Rank(controller.grenade, GlobalSettings.General.AllowOffensiveFlash) > 0
        )
        {
            return true;
        }

        var best = ChooseCarriedGrenade(controller.grenade);
        if (best == null)
        {
            return false;
        }

#if SPT5
        if (!GameIdentity.Same(best, controller.grenade))
#else
        if (!ReferenceEquals(best, controller.grenade))
#endif
        {
            ResetTacticalThrow();
            if (controller.AIGreanageThrowData != null)
            {
                controller.AIGreanageThrowData.ThrowComplete = true;
            }

            controller.SetThrowParams(best);
        }

#if SPT5
        return GameIdentity.Same(best, controller.grenade);
#else
        return ReferenceEquals(best, controller.grenade);
#endif
    }

    // COMET G03 applied to the exact EFT item and its already prepared destination.
    // Equal timers keep inventory order. With no timed alternative EFT keeps its item.
    internal ThrowWeap PreferredTimedGrenade(float distance, bool underRoof)
    {
        var settings = GlobalSettings.General;
        bool shortest = underRoof && settings.PreferShortGrenadeIndoors || distance < settings.ShortGrenadeDistance;
        ThrowWeap best = null;
        foreach (var carried in Player.Inventory.GetPlayerItems(EPlayerItems.Equipment))
        {
            if (
#if SPT5
                carried?.TryCast<ThrowWeap>() is not { } item
#else
                carried is not ThrowWeap item
#endif
                || Rank(item, false) != 2
                || !float.IsFinite(item.MinTimeToContactExplode)
                || item.MinTimeToContactExplode >= 0
                || !float.IsFinite(item.GetExplDelay)
                || item.GetExplDelay < settings.MinimumGrenadeTimer
            )
            {
                continue;
            }

            if (best == null || (shortest ? item.GetExplDelay < best.GetExplDelay : item.GetExplDelay > best.GetExplDelay))
            {
                best = item;
            }
        }

        return best;
    }

    private bool ApplyTimedGrenade(BotGrenadeController controller, AIGreanageThrowData arc)
    {
        if (!GlobalSettings.General.ChooseTimedGrenade || !TacticalRoleScope.Supports(Bot) || !TacticalIntegration.Allows(Bot))
        {
            return true;
        }

        var contact = Bot.GoalEnemy;
        var places = contact?.KnownPlaces;
        if (
            places?.LastKnownPlace == null
            || contact.TimeSinceLastKnownUpdated is < 0 or > 20
            || !(
#if SPT5
                GameIdentity.Same(places.LastKnownPlace, places.LastSeenPlace)
                || GameIdentity.Same(places.LastKnownPlace, places.LastHeardPlace)
#else
                ReferenceEquals(places.LastKnownPlace, places.LastSeenPlace)
                || ReferenceEquals(places.LastKnownPlace, places.LastHeardPlace)
#endif
            )
        )
        {
            return true;
        }

        bool indoors = Bot.Memory.Location.IsIndoors || Player.Environment == EnvironmentType.Indoor;
#if SPT5
        var best = PreferredTimedGrenade(UnityEngine.Vector3.Distance(arc.ThrowPositions.ThrowFromPosition, arc.Target), indoors);
#else
        var best = PreferredTimedGrenade(UnityEngine.Vector3.Distance(arc.Position, arc.Target), indoors);
#endif
        if (best == null)
        {
            return true;
        }

#if SPT5
        if (!GameIdentity.Same(controller.grenade, best))
#else
        if (!ReferenceEquals(controller.grenade, best))
#endif
        {
            float previousPower = controller.MaxPower;
            controller.SetThrowParams(best);
            if (
#if SPT5
                !GameIdentity.Same(controller.grenade, best)
#else
                !ReferenceEquals(controller.grenade, best)
#endif
                || !float.IsFinite(controller.MaxPower)
                || UnityEngine.Mathf.Abs(controller.MaxPower - previousPower) > .001f
#if SPT5
                || !GameIdentity.Same(controller.AIGreanageThrowData, arc)
#else
                || !ReferenceEquals(controller.AIGreanageThrowData, arc)
#endif
            )
            {
                arc.ThrowComplete = true;
                ResetTacticalThrow();
                return false;
            }

            if (_throwEnemy != null)
            {
                _throwItem = best;
            }
        }

#if SPT5
        arc.GrenadeType = new Il2CppSystem.Nullable<EFT.InventoryLogic.ThrowWeapType>();
#else
        arc.GrenadeType = null;
#endif
        return true;
    }
}
