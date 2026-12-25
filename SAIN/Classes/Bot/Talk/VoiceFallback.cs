#if SPT5
using System.Collections.Generic;
using EFT;
using SAIN.Helpers;

namespace SAIN.SAINComponent.Classes.Talk;

/// <summary>
/// SPT 5.0 (game 1.3.5): the voices of the new roles (Black Division, RUAF, Wedge, Scourge) lack many of the squad lines
/// SAIN asks for: Black Division has no Going, Gogogo, GetBack, Regroup, FollowMe, CoverMe, NeedHelp, Ready or Silence,
/// Wedge and Scourge lack even more, RUAF lacks Regroup, FollowMe, GoForward and others. The game then plays nothing, so
/// these squads go quiet in fights. When a new-role bot asks for a line its voice has no bank for, a close line it does
/// have plays instead. What a voice has is read from the speaker at run time (<c>BaseSpeaker.PhrasesBanks</c>), once per
/// bot and line. Other roles are unchanged.
/// </summary>
public sealed class VoiceFallback
{
    // Ordered stand-ins: the first one the voice has plays. Lines with no sensible stand-in (sides, sniper, doors,
    // extracts, frag requests) stay silent, as before.
    private static readonly Dictionary<EPhraseTrigger, EPhraseTrigger[]> _standIns = new()
    {
        [EPhraseTrigger.Going] = [EPhraseTrigger.GoForward, EPhraseTrigger.Gogogo],
        [EPhraseTrigger.Gogogo] = [EPhraseTrigger.GoForward, EPhraseTrigger.Going, EPhraseTrigger.Suppress],
        [EPhraseTrigger.GoForward] = [EPhraseTrigger.Gogogo, EPhraseTrigger.Going],
        [EPhraseTrigger.GetBack] = [EPhraseTrigger.GetInCover, EPhraseTrigger.Spreadout, EPhraseTrigger.HoldPosition],
        [EPhraseTrigger.Regroup] = [EPhraseTrigger.HoldPosition, EPhraseTrigger.FollowMe, EPhraseTrigger.Look],
        [EPhraseTrigger.FollowMe] = [EPhraseTrigger.Regroup, EPhraseTrigger.HoldPosition, EPhraseTrigger.GoForward],
        [EPhraseTrigger.CoverMe] = [EPhraseTrigger.Suppress, EPhraseTrigger.Covering],
        [EPhraseTrigger.Covering] = [EPhraseTrigger.Suppress, EPhraseTrigger.CoverMe],
        [EPhraseTrigger.NeedHelp] = [EPhraseTrigger.CoverMe, EPhraseTrigger.Suppress, EPhraseTrigger.UnderFire],
        [EPhraseTrigger.UnderFire] = [EPhraseTrigger.OnFight, EPhraseTrigger.GetInCover],
        [EPhraseTrigger.Ready] = [EPhraseTrigger.Roger, EPhraseTrigger.OnPosition],
        [EPhraseTrigger.OnPosition] = [EPhraseTrigger.Ready, EPhraseTrigger.Roger],
        [EPhraseTrigger.Silence] = [EPhraseTrigger.HoldFire, EPhraseTrigger.Stop],
        [EPhraseTrigger.HoldFire] = [EPhraseTrigger.Silence, EPhraseTrigger.Stop],
        [EPhraseTrigger.OnYourOwn] = [EPhraseTrigger.Negative],
        [EPhraseTrigger.BadWork] = [EPhraseTrigger.OnBeingHurtDissapoinment, EPhraseTrigger.Negative],
        [EPhraseTrigger.GoodWork] = [EPhraseTrigger.OnGoodWork, EPhraseTrigger.Roger],
        [EPhraseTrigger.OnGoodWork] = [EPhraseTrigger.GoodWork, EPhraseTrigger.Roger],
        [EPhraseTrigger.Rat] = [EPhraseTrigger.Look, EPhraseTrigger.CheckHim],
        [EPhraseTrigger.Look] = [EPhraseTrigger.CheckHim, EPhraseTrigger.InTheFront],
        [EPhraseTrigger.CheckHim] = [EPhraseTrigger.Look],
        [EPhraseTrigger.InTheFront] = [EPhraseTrigger.Look],
        [EPhraseTrigger.NoisePhrase] = [EPhraseTrigger.Look, EPhraseTrigger.CheckHim],
        [EPhraseTrigger.OnEnemyConversation] = [EPhraseTrigger.Look, EPhraseTrigger.CheckHim],
        [EPhraseTrigger.OnEnemyShot] = [EPhraseTrigger.EnemyHit, EPhraseTrigger.Hit],
        [EPhraseTrigger.LostVisual] = [EPhraseTrigger.OnLostVisual],
        [EPhraseTrigger.OnLostVisual] = [EPhraseTrigger.LostVisual],
        [EPhraseTrigger.Clear] = [EPhraseTrigger.EnemyDown, EPhraseTrigger.OnEnemyDown],
        [EPhraseTrigger.HurtNearDeath] = [EPhraseTrigger.HurtHeavy, EPhraseTrigger.OnBeingHurt],
        [EPhraseTrigger.OnOutOfAmmo] = [EPhraseTrigger.NeedAmmo, EPhraseTrigger.OnWeaponReload],
        [EPhraseTrigger.OnLoot] = [EPhraseTrigger.LootBody, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootGeneric] = [EPhraseTrigger.OnLoot, EPhraseTrigger.LootBody, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootContainer] = [EPhraseTrigger.LootGeneric, EPhraseTrigger.OnLoot, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootWeapon] = [EPhraseTrigger.LootGeneric, EPhraseTrigger.OnLoot, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootMoney] = [EPhraseTrigger.LootGeneric, EPhraseTrigger.OnLoot, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootKey] = [EPhraseTrigger.LootGeneric, EPhraseTrigger.OnLoot, EPhraseTrigger.GoLoot],
        [EPhraseTrigger.LootNothing] = [EPhraseTrigger.Negative],
    };

    public static bool AppliesTo(WildSpawnType role)
    {
        return EnumValues.WildSpawn.IsBlackDivision(role)
            || EnumValues.WildSpawn.IsRUAF(role)
            || EnumValues.WildSpawn.IsWedge(role)
            || role == WildSpawnType.sentry;
    }

    // Per bot: the line actually played for each requested line.
    private readonly Dictionary<EPhraseTrigger, EPhraseTrigger> _resolved = new();

    public EPhraseTrigger Resolve(BaseSpeaker speaker, EPhraseTrigger trigger)
    {
        if (_resolved.TryGetValue(trigger, out var cached))
        {
            return cached;
        }

        var banks = speaker?.PhrasesBanks;
        if (banks == null)
        {
            // Not loaded yet: play the line as asked and look again next time.
            return trigger;
        }

        EPhraseTrigger result = trigger;
        if (!banks.ContainsKey(trigger) && _standIns.TryGetValue(trigger, out var candidates))
        {
            foreach (var candidate in candidates)
            {
                if (banks.ContainsKey(candidate))
                {
                    result = candidate;
                    break;
                }
            }
        }
        _resolved[trigger] = result;
        return result;
    }
}
#endif
