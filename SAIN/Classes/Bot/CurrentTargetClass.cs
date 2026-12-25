using SAIN.Components;
using UnityEngine;

namespace SAIN.SAINComponent.Classes;

public class CurrentTargetClass : BotComponentClassBase
{
    public CurrentTargetClass(BotComponent bot)
        : base(bot)
    {
        TickRequirement = ESAINTickState.OnlyBotActive;
    }

    public override void ManualUpdate()
    {
        UpdateGoalTarget();
    }

    private void UpdateGoalTarget()
    {
        if (_updateGoalTargetTime < Time.time)
        {
            _updateGoalTargetTime = Time.time + 0.5f;

            var goalTarget = BotOwner.Memory.GoalTarget;
            // SPT 5.0: Position is an Il2CppSystem.Nullable<Vector3> object, so "!= null" is always true; check HasValue.
            var Target = goalTarget?.Position;
#if SPT5
            if (Target != null && Target.HasValue)
#else
            if (Target != null)
#endif
            {
                if ((Target.Value - Bot.Position).sqrMagnitude < 1f || Time.time - goalTarget.CreatedTime > 120f)
                {
                    goalTarget.Clear();
                    //BotOwner.CalcGoal();
                }
            }
        }
    }

    private float _updateGoalTargetTime;
}
