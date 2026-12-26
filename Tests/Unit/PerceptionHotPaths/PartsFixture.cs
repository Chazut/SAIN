using SAIN.Models.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

namespace SAIN.Components.PlayerComponentSpace;

public sealed class PlayerComponent
{
    public PlayerComponent BodyParts => this;
    public Dictionary<EBodyPart, (BifacialTransform Transform, List<BodyPartCollider> Colliders)> Parts { get; } =
        Enumerable.Range(0, 7).ToDictionary(i => (EBodyPart)i, _ => (new BifacialTransform(), new List<BodyPartCollider> { new() }));
}

internal static class PartsFixture
{
    private static void CheckPrefireMemory()
    {
        var player = new PlayerComponent();
        var group = new EnemyPartsClass(player);
        var other = new EnemyPartsClass(player);
        var chest = group.Parts[EBodyPart.Chest];
        var clear = new Vector3(3, 1.3f, 4);
        var hidden = new Vector3(4, 1.3f, 4);
        var blocked = new RaycastHit(new Collider());
        bool Remembered(float now) => group.TryGetPrefirePoint(now, 2.5, out _);
        chest.ApplyRaycastHits(clear, default, default, default, default, 9);
        if (Remembered(9)) throw new Exception("Unidentified target granted prefire");
        group.OnVisibilityChanged(true);
        chest.ApplyRaycastHits(clear, default, default, default, default, 10);
        if (Remembered(10)) throw new Exception("Live sight granted prefire");
        player.Parts[EBodyPart.Chest].Colliders[0].transform.position = new Vector3(1, 0, 0);
        chest.ApplyRaycastHits(hidden, default, blocked, default, default, 10.02f);
        chest.ApplyRaycastHits(hidden, default, default, blocked, default, 10.04f);
        chest.ApplyRaycastHits(hidden, default, default, default, blocked, 10.06f);
        group.Parts[EBodyPart.Head].ApplyRaycastHits(hidden, default, default, default, default, 10.08f);
        group.Update(10.1f);
        if (!chest.CanBeSeen || chest.ShootPoint == clear) throw new Exception("Missing moving target during sight grace");
        group.OnVisibilityChanged(false);
        chest.ApplyRaycastHits(hidden, default, default, default, default, 10.2f);
        if (!group.TryGetPrefirePoint(10.3f, 2.5, out var remembered) || remembered != clear)
            throw new Exception("Occlusion or target movement shifted the prefire point");
        if (other.TryGetPrefirePoint(10.3f, 2.5, out _) || Remembered(9) || Remembered(12.5f))
            throw new Exception("Shared, future, or stale prefire point");
        group.OnVisibilityChanged(true);
        group.OnVisibilityChanged(false);
        if (Remembered(11)) throw new Exception("New contact inherited previous prefire point");
        Console.WriteLine("Passed personal corner prefire memory and visibility grace checks.");
    }

    internal static void Verify()
    {
        CheckPrefireMemory();
        var player = new PlayerComponent();
        var group = new EnemyPartsClass(player);
        var reference = new EnemyPartsClass(player);
        var random = new System.Random(348);
        var wall = new Collider();
        for (int i = 0; i < 25000; i++)
        {
            float now = Time.time = (i % 800) * .03125f;
            int k = random.Next(7);
            RaycastHit Hit() => new(random.Next(2) == 1 ? wall : null);
            var (a, v, s) = (Hit(), Hit(), Hit());
            var type = (ERaycastCheck)random.Next(3);
            foreach (var set in new[] { group, reference })
            {
                var part = set.PartsArray[k];
                if (i % 29 == 0) part.ApplyRaycastHits(default, default, a, v, s, now);
                if (i % 37 == 0) part.SetLineOfSight(default, default, a, type, now);
                if (i % 43 == 0) part.Update(0f);
            }
            group.Update(now);
            var parts = reference.PartsArray;
            foreach (var part in parts) part.Update(now);
            if ((group.LineOfSight, group.CanBeSeen, group.CanShoot) !=
                (parts.Any(p => p.LineOfSight), parts.Any(p => p.CanBeSeen), parts.Any(p => p.CanShoot)))
                throw new Exception($"Aggregate visibility diverged at {i}");
            for (int j = 0; j < parts.Length; j++)
            {
                var x = group.PartsArray[j];
                var y = parts[j];
                if ((x.LineOfSight, x.CanBeSeen, x.CanShoot, x.ShootPoint, x.TimeSeen) !=
                    (y.LineOfSight, y.CanBeSeen, y.CanShoot, y.ShootPoint, y.TimeSeen))
                    throw new Exception($"Part {j} diverged at {i}");
            }
        }
        Console.WriteLine("Passed 25,000 visibility frames with independent and batched rays, expiry and clock resets.");
    }
}
