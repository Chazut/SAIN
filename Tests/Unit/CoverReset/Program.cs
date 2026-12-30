using EFT;
using SAIN.Components;
using SAIN.Layers;
using SAIN.Layers.Combat.Solo;
using SAIN.Layers.Combat.Solo.Cover;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.SubComponents.CoverFinder;
using UnityEngine;

int failed = 0, checks = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok)
    {
        failed++;
        Console.WriteLine("FAIL: " + what);
    }
}

// In cover or on the way there, a new self action or target keeps the action and its cover
foreach (var decision in new[] { ECombatDecision.SeekCover, ECombatDecision.Retreat })
{
    foreach (bool arrived in new[] { true, false })
    {
        foreach (var self in new[] { ESelfActionType.Reload, ESelfActionType.FirstAid, ESelfActionType.Surgery, ESelfActionType.None })
        {
            string state = $"{decision}, {(arrived ? "in cover" : "running to cover")}, ";
            var brain = new Brain();
            brain.Decide(decision, ESelfActionType.None);
            var action = brain.Bot.CurrentAction;
            var cover = brain.TakeCover(arrived);
            int observed = brain.Bot.Decision.Observed;
            brain.Decide(decision, self, newTarget: self == ESelfActionType.None);
            Check(brain.HasCover(cover), $"{state}{(self == ESelfActionType.None ? "new target" : self)}: cover kept");
            Check(ReferenceEquals(brain.Bot.CurrentAction, action), state + "same action goes on");
            Check(brain.Bot.Decision.Observed > observed, state + "tactics hear about it");
            brain.Decide(decision, ESelfActionType.None);
            Check(brain.HasCover(cover), $"{state}{self} over: cover kept");
        }
    }
}

// A real change of action still resets
foreach (var next in new[] { ECombatDecision.Search, ECombatDecision.StandAndShoot, ECombatDecision.Retreat })
{
    var brain = new Brain();
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.None);
    var action = brain.Bot.CurrentAction;
    var cover = brain.TakeCover(true);
    brain.Decide(next, ESelfActionType.None);
    Check(!brain.HasCover(cover) && !ReferenceEquals(brain.Bot.CurrentAction, action), $"SeekCover to {next} resets");
}

// The other actions set themselves up for one target, so they still restart
foreach (var decision in new[] { ECombatDecision.Search, ECombatDecision.RushEnemy, ECombatDecision.StandAndShoot, ECombatDecision.ShiftCover })
{
    var brain = new Brain();
    brain.Decide(decision, ESelfActionType.None);
    var action = brain.Bot.CurrentAction;
    brain.Decide(decision, ESelfActionType.None, newTarget: true);
    Check(!ReferenceEquals(brain.Bot.CurrentAction, action), $"{decision} restarts on a new target");
}

// Went for cover to operate, and the surgery is called off on the way
{
    var brain = new Brain();
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.Surgery);
    var cover = brain.TakeCover(false);
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.None);
    Check(brain.HasCover(cover), "surgery called off: cover kept");
}

// Surgery still starts in cover, and ends with its decision
{
    var brain = new Brain();
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.None);
    brain.TakeCover(true);
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.Surgery);
    Check(brain.Bot.CurrentAction is SeekCoverAction, "no surgery before the spot is safe");
    brain.Bot.Cover.CanTreat = true;
    brain.Tick(1f);
    Check(brain.Bot.CurrentAction is DoSurgeryAction, "surgery starts in cover");
    brain.Tick(1f);
    Check(brain.Bot.CurrentAction is DoSurgeryAction, "surgery goes on");
    brain.Decide(ECombatDecision.SeekCover, ESelfActionType.None);
    Check(brain.Bot.CurrentAction is SeekCoverAction, "back to cover after surgery");
}

Console.WriteLine(failed == 0 ? $"CoverReset: {checks} checks passed" : $"CoverReset: {failed} of {checks} checks failed");
return failed == 0 ? 0 : 1;

// Runs the layer the way BigBrain does: an ending action is stopped, then the next one is made and started
internal sealed class Brain
{
    internal readonly BotComponent Bot = new();
    private readonly CombatSoloLayer _layer;
    private readonly BotOwner _owner;
    private BotAction _action;

    internal Brain()
    {
        _owner = new BotOwner { Component = Bot };
        Bot.GoalEnemy = new Enemy();
        _layer = new CombatSoloLayer(_owner, 1);
        _layer.IsActive();
    }

    internal void Decide(ECombatDecision solo, ESelfActionType self, bool newTarget = false)
    {
        Bot.Decision.Make(Bot, solo, self, newTarget ? new Enemy() : Bot.GoalEnemy);
        Tick(0.1f);
        Tick(0.1f);
    }

    internal void Tick(float seconds)
    {
        Time.time += seconds;
        if (!_layer.IsActive())
        {
            return;
        }

        if (_action != null && !_layer.IsCurrentActionEnding())
        {
            return;
        }

        _action?.Stop();
        _action = (BotAction)Activator.CreateInstance(_layer.GetNextAction().Type, _owner);
        _action.Start();
    }

    internal CoverPoint TakeCover(bool arrived)
    {
        var point = new CoverPoint();
        Bot.Cover.CoverInUse = arrived ? point : null;
        Bot.Cover.CoverPoint_MovingTo = arrived ? null : point;
        return point;
    }

    internal bool HasCover(CoverPoint point)
    {
        return ReferenceEquals(Bot.Cover.CoverInUse ?? Bot.Cover.CoverPoint_MovingTo, point);
    }
}
