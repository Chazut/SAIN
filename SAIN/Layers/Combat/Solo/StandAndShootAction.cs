using DrakiaXYZ.BigBrain.Brains;
using EFT;
using SAIN.Helpers;
using SAIN.Models.PlayerData;
using SAIN.SAINComponent.Classes;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.Classes.Mover;
using UnityEngine;
using UnityEngine.AI;

namespace SAIN.Layers.Combat.Solo;

public class StandAndShootAction(BotOwner bot) : BotAction(bot, nameof(StandAndShootAction)), IBotAction
{
    public override void Update(CustomLayer.ActionData data)
    {
        Enemy enemy = Bot.GoalEnemy;
        if (Bot.ActiveContactMotion()?.CloseFight(Bot.GoalEnemy, "StandAndShoot") == true)
        {
            return;
        }

        //if (!shallMoveShoot)
        //{
        Bot.Mover.Pose.SetPoseToCover(enemy);
        //}
#if SPT5
        if (SAINPlugin.FriendlySidestep)
        {
            CheckFriendlySidestep(enemy);
        }
#endif
    }

    private bool shallMoveShoot = false;

#if SPT5
    // SPT 5.0 port addition (friendly sidestep). A squadmate in the line of fire stops the shot (SAIN's friendly-fire
    // check, or COMET's when COMET runs), but nothing moved the bot, so it stood blocked while its decisions flipped.
    // After the block has lasted BLOCK_SECONDS, step SIDESTEP_DISTANCE metres sideways, away from the squadmate.
    private const float BLOCK_SECONDS = 0.75f;
    private const float SIDESTEP_COOLDOWN = 2.5f;
    private const int SIDESTEP_MAX = 2;
    private float _blockedSince = -1f;
    private float _nextSidestep;
    private int _sidesteps;

    private void CheckFriendlySidestep(Enemy enemy)
    {
        if (enemy == null || Bot.FriendlyFire.FriendlyFireStatus != SAIN.Preset.Shared.Enums.FriendlyFireStatus.FriendlyBlock)
        {
            _blockedSince = -1f;
            return;
        }
        float now = Time.time;
        if (_blockedSince < 0f)
        {
            _blockedSince = now;
            return;
        }
        if (now - _blockedSince < BLOCK_SECONDS || now < _nextSidestep || _sidesteps >= SIDESTEP_MAX || Bot.Mover.Moving)
        {
            return;
        }
        _nextSidestep = now + SIDESTEP_COOLDOWN;
        _blockedSince = -1f;
        bool moved = TrySidestep(enemy);
        if (moved)
        {
            _sidesteps++;
        }
        SAIN.Plugin.DecisionStats.Sidestep(moved);
    }

    private bool TrySidestep(Enemy enemy)
    {
        if (Bot.Player.IsInPronePose || !Bot.Transform.NavData.IsOnNavMesh)
        {
            return false;
        }
        Vector3 pos = Bot.Position;
        Vector3 toEnemy = enemy.EnemyPosition - pos;
        toEnemy.y = 0f;
        float len = (float)System.Math.Sqrt(toEnemy.x * toEnemy.x + toEnemy.z * toEnemy.z);
        if (len < 0.5f)
        {
            return false;
        }
        toEnemy /= len;
        Vector3 right = default;
        right.x = toEnemy.z;
        right.z = -toEnemy.x;

        // the blocking friend: the squadmate ahead of us nearest the line to the enemy
        float friendSide = 0f;
        float nearest = float.MaxValue;
        var members = Bot.Squad.Members;
        if (members != null)
        {
            foreach (var member in members.Values)
            {
                if (member == null || member == Bot || member.IsDead)
                {
                    continue;
                }
                Vector3 d = member.Position - pos;
                float along = d.x * toEnemy.x + d.z * toEnemy.z;
                if (along <= 0f || along > len)
                {
                    continue;
                }
                float lateral = d.x * right.x + d.z * right.z;
                if (System.Math.Abs(lateral) < nearest)
                {
                    nearest = System.Math.Abs(lateral);
                    friendSide = lateral;
                }
            }
        }
        float away = friendSide > 0f ? -1f : friendSide < 0f ? 1f : (EFTMath.RandomBool() ? 1f : -1f);

        // away from the friend first; the other side only if that is blocked
        foreach (float sign in new[] { away, -away })
        {
            foreach (float dist in SIDESTEP_DISTANCES)
            {
                Vector3 target = pos + right * (sign * dist);
                if (!NavMesh.SamplePosition(target, out var hit, 0.8f, -1))
                {
                    continue;
                }
                Vector3 p = hit.position;
                if (SAIN.Helpers.NavMeshCompat.Raycast(pos, p, out var wall, -1))
                {
                    continue; // something in the way on the navmesh
                }
                if ((p - pos).sqrMagnitude < 1f)
                {
                    continue;
                }
                if (Bot.Mover.WalkToPoint(p, true))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static readonly float[] SIDESTEP_DISTANCES = { 2f, 3f };

#endif
    public override void Start()
    {
        const float STAND_AND_SHOOT_HOLDLEAN_DURATION = 0.66f;
#if SPT5
        _blockedSince = -1f;
        _nextSidestep = 0f;
        _sidesteps = 0;
#endif
        base.Start();
        shallMoveShoot = moveShoot(Bot.GoalEnemy);
        if (!shallMoveShoot)
        {
            Bot.Mover.Stop();
        }

        Bot.Mover.Lean.HoldLean(STAND_AND_SHOOT_HOLDLEAN_DURATION);
    }

    private bool moveShoot(Enemy enemy)
    {
        if (Bot.Player.IsInPronePose)
        {
            return false;
        }

        if (FindSwingMovePosition(Bot.Transform.NavData, enemy, out Vector3 movePosition))
        {
            if (TacticalRoleScope.Supports(Bot) && TacticalIntegration.Allows(Bot) && !DoorPanelClearance.IsClear(movePosition))
            {
                return false;
            }

            return Bot.Mover.WalkToPoint(movePosition, false);
        }

        return false;
    }

    private bool FindSwingMovePosition(PlayerNavData navData, Enemy enemy, out Vector3 movePosition)
    {
        movePosition = Vector3.zero;
        if (enemy != null && navData.IsOnNavMesh && enemy.RealDistance < 50)
        {
            float angle = UnityEngine.Random.Range(70, 110);
            if (EFTMath.RandomBool())
            {
                angle *= -1;
            }

            Vector3 directionToEnemy = enemy.EnemyDirection.normalized;
            Vector3 rotated = Vector.Rotate(directionToEnemy, 0, angle, 0);
            rotated.y = 0;
            rotated *= 6f;
            rotated += Random.insideUnitSphere;
            if (NavMesh.SamplePosition(navData.Position + rotated, out var hit, 3f, -1))
            {
                movePosition = hit.position;
#if SPT5
                if (SAIN.Helpers.NavMeshCompat.Raycast(Bot.Mover.PathOrigin(navData.Position), movePosition, out var rayHit, -1))
#else
                if (NavMesh.Raycast(Bot.Mover.PathOrigin(navData.Position), movePosition, out var rayHit, -1))
#endif
                {
                    movePosition = rayHit.position;
                }

                if ((movePosition - navData.Position).sqrMagnitude > 0.75f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public override void Stop()
    {
        base.Stop();
    }
}
