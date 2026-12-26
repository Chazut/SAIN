using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.Decision;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.Classes.Tactics;
using UnityEngine;
using UnityEngine.AI;

int checks = 0;
void Check(bool passes, string name)
{
    checks++;
    if (!passes) throw new InvalidOperationException(name);
}

(SAINDecisionClass actor, DoorTacticClass door) Begin(bool coverHere)
{
    Time.Advance(1f);
    Physics.Covered = coverHere;
    NavMesh.Blocked = DoorEntryClearance.Blocked = false;
    NavMesh.Segments.Clear();
    var actor = new SAINDecisionClass();
    var door = new DoorTacticClass(actor.Bot);
    door.BeginRecoveredEpisode();
    actor.EnemyDecisions.Offer = door.ChooseFromExistingEpisode;
    actor.Manager.ManualUpdate();
    return (actor, door);
}

void Next(SAINDecisionClass actor)
{
    Time.Advance(.11f);
    actor.Manager.ManualUpdate();
}

// No native response interrupts the already owned animation. Both physical outcomes follow
// the same game callbacks and route ownership as the installed component.
{
    var (actor, door) = Begin(true);
    Check(actor.Manager.CurrentCombatDecision == ECombatDecision.Freeze, "Covered actor requests hold");
    Check(door.TickRecovery(ECombatDecision.Freeze), "Hold callback consumes this tick");
    Check(door.TickRecovery(ECombatDecision.Freeze), "Hold remains active before recovery");
    Check(door.Observations.SequenceEqual(["emergencyRetreat.hold"]), "Record one physical hold only");
    Check(!actor.Bot.Mover.Moving, "Hold never registers a path");
    door.HasReadyWeapon = true;
    Check(door.TickRecovery(ECombatDecision.Freeze), "Stabilizing hands retain a short hold");
    Time.Advance(.5f);
    Check(!door.TickRecovery(ECombatDecision.Freeze) && !door.Active, "Restored hands relinquish hold");
}
{
    var (actor, door) = Begin(false);
    Check(actor.Manager.CurrentCombatDecision == ECombatDecision.Retreat, "Uncovered actor accepts a valid route");
    Check(!door.TickRecovery(ECombatDecision.Freeze) && door.Active, "Wrong late action cannot consume the route");
    Check(door.TickRecovery(ECombatDecision.Retreat) && actor.Bot.Mover.Moving, "Matching callback owns the native route");
    Check(door.Observations.SequenceEqual(["emergencyRetreat.move"]), "Move recorded only after the mover accepted the path");
    var path = actor.Bot.Mover.Current;
    Check(path.PathPoints.Count == 0 && path.PathCorners.Count == 1 && path.CurrentIndex == 0,
        "Single-segment mover starts at its first destination with no separate point list");
    int reads = path.Route.Reads;
    NavMesh.Segments.Clear();
    actor.Bot.Position = new(0,0,-.4f);
    Time.Advance(.20f);
    Check(door.TickRecovery(ECombatDecision.Retreat) && NavMesh.Segments.Count == 0, "Respect the recheck interval");
    foreach (float z in new[] { -.7f, -1.1f })
    {
        actor.Bot.Position = new(0,0,z);
        Time.Advance(.26f);
        Check(door.TickRecovery(ECombatDecision.Retreat) && actor.Bot.Mover.Current == path,
            "Direct retreat stays owned through periodic checks");
        Check(NavMesh.Segments.SequenceEqual([(actor.Bot.Position, new Vector3(0,0,-2))]),
            "Check only the remaining segment from the moving bot");
        NavMesh.Segments.Clear();
    }
    Check(path.Route.Reads == reads, "Revalidation never requests fresh copies of native corners");
    actor.Bot.Position = new(0,0,-2);
    Check(door.TickRecovery(ECombatDecision.Retreat) && !actor.Bot.Mover.Moving, "Arrival releases only that route");
    Check(door.Observations.SequenceEqual(["emergencyRetreat.move", "emergencyRetreat.arrived"]), "Exactly one arrival");
}
{
    Vector3 bend = new(1,0,-1), target = new(0,0,-2);
    NavMesh.Bend = bend;
    var (actor, door) = Begin(false);
    NavMesh.Bend = null;
    Check(door.TickRecovery(ECombatDecision.Retreat), "Start a two-segment retreat");
    actor.Bot.Position = new(.4f,0,-.4f);
    NavMesh.Segments.Clear();
    Time.Advance(.26f);
    Check(door.TickRecovery(ECombatDecision.Retreat) &&
        NavMesh.Segments.SequenceEqual([(actor.Bot.Position,bend), (bend,target)]), "Keep the bend before passing it");
    actor.Bot.Mover.Current.CurrentIndex = 1;
    actor.Bot.Position = new(.8f,0,-1.2f);
    NavMesh.Segments.Clear();
    Time.Advance(.26f);
    Check(door.TickRecovery(ECombatDecision.Retreat) && NavMesh.Segments.SequenceEqual([(actor.Bot.Position,target)]),
        "Skip the completed bend after the mover advances");
}
foreach (string cause in new[] { "replacement", "partial", "negative", "pastEnd", "missing", "index", "position",
    "nonfinite", "length", "navmesh", "obstacle" })
{
    var (actor, door) = Begin(false);
    Check(door.TickRecovery(ECombatDecision.Retreat), $"{cause}: acquire retreat before invalidation");
    var mover = actor.Bot.Mover;
    var path = mover.Current;
    var corner = path.PathCorners[0];
    switch (cause)
    {
        case "replacement":
            mover.WalkToPointByWay(new NavMeshPath { corners = path.Route.corners }, true, .4f, false);
            break;
        case "partial": path.PathStatus = NavMeshPathStatus.PathPartial; break;
        case "negative": path.CurrentIndex = -1; break;
        case "pastEnd": path.CurrentIndex = path.PathCorners.Count; break;
        case "missing": path.PathCorners.Clear(); break;
        case "index": path.PathCorners[0] = corner with { Index = 0 }; break;
        case "position": path.PathCorners[0] = corner with { Position = new(.2f,0,-2) }; break;
        case "nonfinite": path.PathCorners[0] = corner with { Position = new(float.NaN,0,-2) }; break;
        case "length": actor.Bot.Position = new(10,0,0); break;
        case "navmesh": NavMesh.Blocked = true; break;
        case "obstacle": DoorEntryClearance.Blocked = true; break;
    }
    Time.Advance(.26f);
    Check(!door.TickRecovery(ECombatDecision.Retreat) && !door.Active, $"{cause}: reject unsafe or stale movement");
    Check(mover.Moving == (cause == "replacement") && mover.Current != path, $"{cause}: release only the owned route");
    Check(door.Observations.SequenceEqual(["emergencyRetreat.move"]), $"{cause}: no false arrival");
}

// Raid 2f03bf47 episode 6: FreezeAction started; native close combat preempted it on the next
// selection while the hand item was still in use. The late callback cannot fabricate a hold.
{
    var (actor, door) = Begin(true);
    int calls = actor.EnemyDecisions.Calls;
    actor.DogFightDecision.DogFightActive = true;
    Next(actor);
    Check(actor.Manager.CurrentCombatDecision == ECombatDecision.DogFight, "Native close combat preempts D13");
    Check(actor.EnemyDecisions.Calls == calls, "The lower priority decision is not reconsidered");
    Check(!door.TickRecovery(ECombatDecision.Freeze) && !door.Active, "Stale action releases recovery ownership");
    Check(door.Observations.Count == 0, "A preempted action cannot count as a completed hold");
}
foreach (string cause in new[] { "danger", "medical", "contact", "layer", "timeout" })
{
    var (actor, door) = Begin(false);
    Check(door.TickRecovery(ECombatDecision.Retreat) && actor.Bot.Mover.Moving, $"{cause}: acquire route");
    switch (cause)
    {
        case "danger":
            actor.Bot.Grenade.GrenadeReactionClass.Avoid = true;
            Next(actor);
            Check(actor.Manager.CurrentCombatDecision == ECombatDecision.AvoidGrenade, "Native danger precedes recovery");
            break;
        case "medical":
            actor.SelfActionDecisions.Selected = ESelfActionType.FirstAid;
            Next(actor);
            Check(actor.Manager.CurrentSelfDecision == ESelfActionType.FirstAid, "Native medical decision precedes recovery");
            break;
        case "contact": actor.Bot.EnemyController.Selected = new Enemy(); break;
        case "layer": actor.Bot.SAINLayersActive = false; break;
        case "timeout": Time.Advance(3f); break;
    }
    Check(!door.TickRecovery(ECombatDecision.Retreat) && !door.Active, $"{cause}: old action no longer owns execution");
    Check(!actor.Bot.Mover.Moving, $"{cause}: release the outstanding recovery route");
    Check(door.Observations.SequenceEqual(["emergencyRetreat.move"]), $"{cause}: no false arrival");
}
{
    var (actor, _) = Begin(false);
    actor.EnemyDecisions.Offer = () => ECombatDecision.MoveToEngage;
    actor.SquadDecisions.Selected = ESquadDecision.GroupSearch;
    for (int i = 0; i < 8; i++) Next(actor);
    Check(actor.Manager.CurrentSquadDecision == ESquadDecision.GroupSearch, "Ordinary squad search remains active");
    actor.EnemyDecisions.PostBlocked = true;
    actor.EnemyDecisions.ProposesManeuver = true;
    Next(actor);
    Check(actor.Manager.CurrentSquadDecision == ESquadDecision.None &&
        actor.Manager.CurrentCombatDecision == ECombatDecision.MoveToEngage, "Blocked group search yields to personal detour");
}
Console.WriteLine($"{checks} native arbitration and recovery checks passed");
