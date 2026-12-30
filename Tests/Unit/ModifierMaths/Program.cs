using EFT;
using SAIN.Components;
using SAIN.Components.BotComponentSpace.Classes.EnemyClasses;
using SAIN.Helpers;
using SAIN.SAINComponent.Classes;
using UnityEngine;

static void Near(float actual, float expected, string what)
{
    if (Math.Abs(actual - expected) > .001f)
        throw new Exception($"{what}: expected {expected}, got {actual}");
}

Near(CombatModifiers.InjuryAim(1f), 1f, "healthy aim");
Near(CombatModifiers.InjuryAim(1.6f), .625f, "injured arms must slow aim");
Near(CombatModifiers.PoseAim(true, 0, 1.3f, 1.2f), 1.3f, "prone");
Near(CombatModifiers.PoseAim(false, 0, 1.3f, 1.2f), 1.2f, "crouched");
Near(CombatModifiers.PoseAim(false, 1, 1.3f, 1.2f), 1f, "standing");
Near(CombatModifiers.PeripheralVision(15, 15, 95), 1.5f, "edge of focus");
Near(CombatModifiers.PeripheralVision(55, 15, 95), .875f, "half way out");
Near(CombatModifiers.PeripheralVision(95, 15, 95), .25f, "edge of view");
Near(CombatModifiers.DistanceScaledPenalty(3, 500, 30, 200), 3, "'up to 3x' at long range");
Near(CombatModifiers.DistanceScaledPenalty(3, 115, 30, 200), 2, "mid range");
Near(CombatModifiers.DistanceScaledPenalty(3, 10, 30, 200), 1, "close range");
Near(CombatModifiers.SuppressionCoef(1.5f, .5f), 1.25f, "weak penalty stays a penalty");
Near(CombatModifiers.SuppressionCoef(.8f, 1), .8f, "default strength");
Near(CombatModifiers.SuppressionCoef(.8f, 100), .01f, "positive floor");
// A light in the face gives the preset's full value, fades from half the range on, and does nothing past the end.
Near(CombatModifiers.DazzleStrength(3, 40, false), 1, "light in the face");
Near(CombatModifiers.DazzleStrength(20, 40, false), 1, "half the range");
Near(CombatModifiers.DazzleStrength(30, 40, false), .5f, "fading");
Near(CombatModifiers.DazzleStrength(40, 40, false), 0, "end of the range");
Near(CombatModifiers.DazzleStrength(70, 40, true), 0, "past the range, night vision too");
Near(CombatModifiers.DazzleStrength(3, 40, true), 1.5f, "night vision makes it worse");
Near(CombatModifiers.DazzleStrength(3, 0, false), 0, "range 0 turns it off");
Near(CombatModifiers.DazzleCoef(1, 3), 3, "full dazzle is the preset's value");
Near(CombatModifiers.DazzleCoef(0, 3), 1, "no dazzle changes nothing");
Near(CombatModifiers.DazzleCoef(1.5f, 3), 4, "night vision dazzle");
Near(CombatModifiers.DazzleCoef(1.5f, .25f), 1, "a weak setting never helps the bot");

// The limit is on the whole sight distance, not on the extra.
Near(CombatModifiers.LimitExtraSight(75, 150, float.MaxValue), 75, "no limit");
Near(CombatModifiers.LimitExtraSight(75, 150, 100), -50, "150 m sight cut to 100 m");
Near(CombatModifiers.LimitExtraSight(-80, 150, 100), -80, "already below the limit");

Near(CombatModifiers.Resist(1, .5f), .5f, "an amount of 1 is resisted too");

Near(CombatModifiers.FasterAim(.05f, .33f, .2f), .2f, "the CQB floor must not slow a quick bot");
Near(CombatModifiers.FasterAim(.1f, .33f, 1f), .33f, "the CQB floor");
Near(CombatModifiers.FasterAim(.6f, .33f, 1f), .6f, "faster CQB aim");

// Far enemy: give up, stay given up on old news, start over on new contact.
var far = new FarEnemyGiveUp();
bool GiveUp(float now, bool known, float info) => far.ShallGiveUp(now, known, info, false, 60);
void Expect(bool actual, bool expected, string what) => Near(actual ? 1 : 0, expected ? 1 : 0, what);
Expect(GiveUp(10, false, 10), false, "first contact");
Expect(GiveUp(71, true, 50), true, "timer runs out despite glimpses");
Expect(GiveUp(72, false, 50), true, "old position alone must not bring it back");
Expect(GiveUp(90, false, 89), true, "a sound soon after must not bring it back");
Expect(GiveUp(200, false, 199), false, "a later contact starts a fresh minute");
Expect(GiveUp(259, true, 220), false, "within the fresh minute");
Expect(GiveUp(261, true, 220), true, "fresh minute over");

// An expired aim knock must not halve the next hit or be stacked under it.
var hits = new AimHitEffectClass(new BotComponent());
var damage = new DamageInfo { Damage = 50, HitPoint = new Vector3(1, 0, 0) };
Time.time = 1;
hits.GetHit(damage);
float first = hits.ApplyEffect(Vector3.forward).x;
Time.time = 100;
hits.GetHit(damage);
Near(hits.ApplyEffect(Vector3.forward).x, first, "hit after an expired one");
Console.WriteLine("Combat modifier rules: passed");

namespace UnityEngine
{
    public record struct Vector3(float x, float y, float z)
    {
        public static Vector3 zero => default;
        public static Vector3 forward => new(0, 0, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized => magnitude > 1e-5f ? this * (1 / magnitude) : zero;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }
    public static class Time { public static float time; }
    public static class Random { public static float Range(float a, float b) => (a + b) / 2; }
    public static class Mathf
    {
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v, a, b);
        public static float Clamp01(float v) => Math.Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => Clamp01((v - a) / (b - a));
    }
}
namespace EFT
{
    public struct DamageInfo { public float Damage; public Vector3 HitPoint; }
    public static class EFTMath { public static int RandomSing() => 1; }
}
namespace EFT.Ballistics { }
namespace SAIN.Helpers { public static class Vector { public static Vector3 Rotate(Vector3 v, float x, float y, float z) => v; } }
namespace SAIN.Preset.Shared.GlobalSettings
{
    public class GlobalSettingsClass
    {
        public static GlobalSettingsClass Instance = new();
        public Categories.Aim Aiming = new();
    }
}
namespace SAIN.Preset.Shared.GlobalSettings.Categories
{
    public class Aim { public HitEffectSettings HitEffects = new(); }
    public class HitEffectSettings
    {
        public float DAMAGE_BASE_MIN_ANGLE, DAMAGE_BASE_MAX_ANGLE, DAMAGE_RECEIVED_BASELINE = 50;
        public float DAMAGE_MIN_MOD = .5f, DAMAGE_MAX_MOD = 2, DAMAGE_MANUAL_MODIFIER = 1;
        public float HIT_POINT_DIRECTION_BASE_DISTANCE = 1;
        public bool USE_HIT_POINT_DIRECTION = true;
    }
}
namespace SAIN.Components
{
    public class BotComponent
    {
        public Body Transform = new();
        public Owner BotOwner = new();
    }
    public class Body { public Vector3 BodyPosition, LookDirection; }
    public class Owner { public OwnerSettings Settings = new(); }
    public class OwnerSettings { public FileSettings FileSettings = new(); }
    public class FileSettings { public AimingFile Aiming = new(); }
    public class AimingFile { public float BASE_HIT_AFFECTION_DELAY_SEC = 1; }
}
namespace SAIN.SAINComponent.Classes
{
    public class BotBase(SAIN.Components.BotComponent bot)
    {
        protected SAIN.Components.BotComponent Bot => bot;
        protected SAIN.Components.Owner BotOwner => bot.BotOwner;
    }
}
