using SAIN.Helpers;
using UnityEngine;

static void Check(bool ok, string what)
{
    if (!ok)
        throw new Exception(what);
}

// A head 1.5 m beside the path, with the bullet covering 27 m a frame.
var head = new Vector3(1.5f, 0, 40);
Vector3 At(float z) => new(0, 0, z);
Check(!BulletFlyBy.TryGetMiss(At(0), At(0), head, false, out _), "a bullet that hasn't moved was judged");
Check(!BulletFlyBy.TryGetMiss(At(0), At(27), head, false, out _), "an approaching bullet was judged early");
Check(BulletFlyBy.TryGetMiss(At(27), At(54), head, false, out float miss) && Math.Abs(miss - 1.5f) < .001f,
    "a miss between two frames was not measured");
Check(BulletFlyBy.TryGetMiss(At(27), At(39), head, true, out miss) && miss < 1.81f, "the final stretch of a hit was lost");
Check(BulletFlyBy.TryGetMiss(At(54), At(81), head, false, out miss) && miss > 14, "a passed point uses the stretch start");
Check(BulletFlyBy.TryGetMiss(At(39), At(39), head, true, out miss) && miss < 1.81f, "a finished, unmoved bullet was skipped");

// A wall at 41 m stops the bullet, but the game's position runs on to 54 m. The bot stands behind it at 53 m.
var behindWall = new Vector3(0, 0, 53);
Vector3 end = BulletFlyBy.EndOfStretch(true, true, At(41), At(54));
Check(BulletFlyBy.TryGetMiss(At(27), end, behindWall, true, out miss) && miss > 10, "a bullet stopped by a wall passed the bot behind it");
Check(BulletFlyBy.EndOfStretch(false, false, At(0), At(54)) == At(54), "a flying bullet has no hit point yet");
Check(BulletFlyBy.EndOfStretch(true, false, At(0), At(54)) == At(54), "a bullet that ran out hit nothing");

// A squadmate half a metre ahead, with the muzzle already past them.
Vector3 forward = At(1), muzzle = new(0, 1.4f, .9f);
float reach = FireLane.BarrelReach(At(0), muzzle, forward);
Check(Math.Abs(reach - .9f) < .001f, "the lane doesn't start at the body");
Vector3 laneStart = muzzle - forward * reach;
bool Blocked(float x, float z) => FireLane.Blocks(new Vector3(x, 1.4f, z) - laneStart, forward, 30 + reach, reach, .55f);
Check(Blocked(0, .5f), "a squadmate at the muzzle doesn't block");
Check(Blocked(.5f, 10), "a squadmate downrange doesn't block");
Check(!Blocked(.5f, .5f), "a squadmate shoulder to shoulder blocks");
Check(!Blocked(0, -1), "a squadmate behind blocks");
Check(!Blocked(0, 40), "a squadmate past the target blocks");
Console.WriteLine("Bullet fly-by geometry: passed");
