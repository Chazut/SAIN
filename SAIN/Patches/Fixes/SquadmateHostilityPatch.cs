using System.Reflection;
using EFT;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches;

internal sealed class SquadmateHostilityPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // IL2CPP inlines the single-argument overload into this entry point.
        return AccessTools.Method(typeof(BotsGroup), nameof(BotsGroup.AddMember), new[] { typeof(BotOwner), typeof(bool) });
#else
        return AccessTools.Method(typeof(BotsGroup), nameof(BotsGroup.AddMember), new[] { typeof(BotOwner) });
#endif
    }

    [PatchPostfix]
    internal static void AfterJoin(BotsGroup __instance, BotOwner __0)
    {
        BotOwner joining = __0;
        int count = __instance.MembersCount;
        if (count < 2 || joining == null || joining.GetPlayer == null)
        {
            return;
        }

        // AddMember may reject a join. A shared group reference alone does not establish membership.
        bool joined = false;
        bool managed = false;
        for (int i = 0; i < count; i++)
        {
            BotOwner member = Member(__instance, i);
            if (member == null)
            {
                continue;
            }

            joined |= member == joining;
            // Group creation can precede SAIN's component registration.
            managed = managed || !SAINEnableClass.IsSAINDisabledForBot(member);
        }

        if (!joined || !managed)
        {
            return;
        }

        // Drop the stale enemy without promoting the newcomer to a permanent ally.
        RemoveGroupEnemy(__instance, joining.GetPlayer);
        for (int i = 0; i < count; i++)
        {
            BotOwner member = Member(__instance, i);
            if (member == null || member == joining || member.GetPlayer == null)
            {
                continue;
            }

            Forget(member, joining.GetPlayer);
            Forget(joining, member.GetPlayer);
        }
    }

    private static BotOwner Member(BotsGroup group, int index)
    {
#if SPT5
        return group.Member(index)?.TryCast<BotOwner>();
#else
        return group.Member(index);
#endif
    }

    private static void RemoveGroupEnemy(BotsGroup group, IPlayer player)
    {
#if SPT5
        var hostility = group.BotGroupHostility;
        if (hostility?.Enemies?.ContainsKey(player) == true)
        {
            hostility.RemoveEnemyAction(player);
            hostility.Enemies.Remove(player);
        }
#else
        if (group.Enemies.ContainsKey(player))
        {
            group.RemoveEnemy(player, EBotEnemyCause.AddNewMember);
        }
#endif
    }

    private static void Forget(BotOwner owner, IPlayer player)
    {
        string id = player.ProfileId;
        if (string.IsNullOrEmpty(id) || SAINEnableClass.IsSAINDisabledForBot(owner))
        {
            return;
        }

        // The group removal event can dispose the enemy info before EFT clears its goals.
        if (SAINEnableClass.GetSAIN(owner.ProfileId, out var bot) && bot?.BotOwner == owner)
        {
            bot.EnemyController?.RemoveEnemy(id);
        }
        var memory = owner.Memory;
        if (memory?.GoalEnemy?.ProfileId == id)
        {
            memory.GoalEnemy = null;
        }
        if (memory?.LastEnemy?.ProfileId == id)
        {
            memory.LastEnemy = null;
        }
        if (owner.EnemiesController?.EnemyInfos?.ContainsKey(player) == true)
        {
            owner.EnemiesController.Remove(player);
        }
    }
}
