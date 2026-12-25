#if SPT5
// Exercise the actual combat action separately from the kit cancellation code.
// The native item effect is the only operation allowed to restore limb health.
internal class MedicalAction
{
    public virtual void Start() { }
    public virtual void Stop() { }
}

internal partial class SurgeryActionProbe
{
    private static class Time
    {
        internal static float time;
    }

    private sealed class BotComponent
    {
        internal BotComponent BotOwner => this;
        internal BotComponent Player => this;
        internal BotComponent ActiveHealthController => this;
        internal BotComponent Medecine => this;
        internal BotComponent SurgicalKit => this;
        internal BotComponent Medical => this;
        internal BotComponent Surgery => this;
        internal BotComponent Decision => this;
        internal BotComponent SelfActionDecisions => this;
        internal BotComponent Mover => this;
        internal BotComponent ActivePath => this;
        internal BotComponent Cover => this;
        internal BotComponent DogFight => this;
        internal BotComponent GoalEnemy => null;
        internal float TimeSinceSeen => 100f;
        internal bool Tactical, SurgeryStarted, Using, HaveWork = true, Available = true;
        internal int Used, FreeHeals, Resets, Resumes;
        internal Action Finished;
        internal bool AreaClearForSurgery => true;
        internal bool CheckAreaClearForSurgery() => true;
        internal bool CanStartTreatmentHere() => true;
        internal bool ShallStartUse() => Available;
        internal void ApplyToCurrentPart(Action done) { Used++; Using = true; Finished = done; }
        internal void RestoreBodyPart(SurgeryProbe.Limb part, float penalty) => FreeHeals++;
        internal void RestoreFullHealth() => FreeHeals++;
        internal void ResetDecisions(bool force) => Resets++;
        internal void AwaitNextSurgery() => Resumes++;
        internal void ClearMedicalCover() { }
        internal void TryCancelHeal() { }
        internal void TrySetProneConditional(BotComponent enemy) { }
        internal void Cancel(float delay) { }
        internal void UnPause() { }
        internal void PauseMovement(float seconds) { }
        internal void SetTargetMoveSpeed(float speed) { }
        internal void SetTargetPose(float pose) { }
        internal void DogFightMove(bool active, BotComponent enemy) { }
    }

    private readonly BotComponent Bot = new();
    private BotComponent BotOwner => Bot;
    private bool _usesNativeKit;
    private float _startSurgeryTime, _actionStartedTime;
    private static readonly SurgeryProbe.Limb[] SurgeryParts = [SurgeryProbe.Limb.Arm, SurgeryProbe.Limb.Leg];

    internal static void Verify(Action<bool, string> check)
    {
        var action = new SurgeryActionProbe();
        var bot = action.Bot;

        Time.time = 0;
        bot.Tactical = true;
        action.Start();
        Time.time = 2;
        action.checkDoSurgery();
        check(bot.Used == 1, "tactical surgery still starts the native operation");
        bot.Using = false;
        action.Stop();

        // After the interruption the player moves away. The next brief AI-vs-AI
        // surgery action ends before the one second preparation delay elapses.
        bot.Tactical = false;
        action.Start();
        Time.time += .4f;
        action.checkDoSurgery();
        action.Stop();
        check(bot.Used == 1 && bot.FreeHeals == 0, "ending a distant action cannot repair an interrupted limb");

        bot.Available = false;
        action.Start();
        Time.time += 31f;
        action.checkDoSurgery();
        check(bot.Resets == 1 && bot.FreeHeals == 0, "timeout releases the decision without healing");
        action.Stop();

        bot.Available = true;
        action.Start();
        Time.time += 2f;
        action.checkDoSurgery();
        check(bot.Used == 2 && bot.Using, "distant AI still uses an available kit");
        bot.Using = false;
        bot.Finished();
        action.Stop();
        check(bot.Resets == 2 && bot.FreeHeals == 0, "a kit callback cannot repair other destroyed limbs");

        bot.Tactical = true;
        action.Start();
        Time.time += 2f;
        action.checkDoSurgery();
        bot.Using = false;
        bot.Finished();
        check(bot.Used == 3 && bot.Resumes == 1 && bot.FreeHeals == 0, "tactical surgery can still schedule the next kit");
    }
}
#endif
