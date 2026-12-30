using SAIN.SAINComponent.Classes.Mover;

int checks = 0;
void Check(bool ok, string what)
{
    if (!ok)
        throw new Exception(what);
    checks++;
}

var random = new Random(7);
float Roll() => (float)random.NextDouble();

// A minute of standing, stepping and shooting at each distance, 60 frames a second.
foreach (var (distance, leastMoving, mostMoving) in new[] { (60f, 0.2, 0.5), (130f, 0.2, 0.45) })
{
    double moving = 0, total = 0;
    int steps = 0, turns = 0, quickTurns = 0;
    for (int bot = 0; bot < 200; bot++)
    {
        var step = new LongRangeSidestep();
        step.Start(0f, 2f, distance, Roll());
        float arrive = 0f, lastTurn = -10f;
        int last = 0;
        for (float now = 0f; now < 60f; now += 1f / 60f)
        {
            total++;
            if (step.Moving)
            {
                moving++;
                step.Finish(now, now < arrive, 2f, distance, Roll());
                continue;
            }

            if (!step.Due(now, false) || step.Skip(now, 2f, distance, Roll(), Roll()))
                continue;
            int side = step.Side(Roll());
            float length = LongRangeSidestep.Length(distance, Roll());
            Check(length is >= 1.5f and <= 4f, $"step of {length} m");
            step.Moved(now, side);
            arrive = now + length / 1.7f;
            steps++;
            if (last != 0 && side != last)
            {
                turns++;
                if (now - lastTurn < 1f)
                    quickTurns++;
                lastTurn = now;
            }
            last = side;
        }
    }

    double share = moving / total;
    Check(share >= leastMoving && share <= mostMoving, $"{distance} m: moving {share:P0} of the time");
    Check(quickTurns == 0, $"{distance} m: turned round twice within a second");
    Check(turns < steps * 0.5, $"{distance} m: {turns} turns in {steps} steps");
    Console.WriteLine($"{distance} m: moving {share:P0}, a step every {60.0 * 200 / steps:0.0} s, {100.0 * turns / steps:0}% turn round");
}

// A burst is finished first, but not for ever.
var wait = new LongRangeSidestep();
wait.Start(0f, 2f, 60f, 0f);
Check(!wait.Due(0.8f, false), "moved before its time");
Check(wait.Due(1f, false), "didn't move when due");
Check(!wait.Due(1f, true), "moved in the middle of a burst");
Check(wait.Due(3f, true), "never moved while firing");

// A bot that never arrives stops trying.
wait.Moved(10f, 1);
Check(!wait.Finish(12f, true, 2f, 60f, 0f) && wait.Finish(13.1f, true, 2f, 60f, 0f) && !wait.Moving, "stuck in a step");

// Not every step is fired from, and none keeps the gun down for long.
Check(LongRangeSidestep.HoldFire(2f, 0.9f) == 0f, "never fires on the move");
Check(LongRangeSidestep.HoldFire(4f, 0f) == LongRangeSidestep.HOLD_FIRE_MAX, "holds fire too long");
Console.WriteLine($"Long range sidestep: {checks} checks passed.");
