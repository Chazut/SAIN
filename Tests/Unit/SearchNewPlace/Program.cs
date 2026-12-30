using SAIN.Classes.Bot.Search;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
using UnityEngine.AI;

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

(SearchPathFinder, Enemy, EnemyPlace) Start()
{
    var seen = new EnemyPlace { Position = new(20, 0, 0), DistanceToBot = 20 };
    var enemy = new Enemy { LastKnownPlace = seen };
    enemy.WalkTo(seen.Position);
    var finder = new SearchPathFinder(new SearchClass());
    Check(finder.HasPathToSearchTarget(enemy, out _) && finder.TargetPlace == seen, "search starts at the last known place");
    finder.UpdateSearchDestination(enemy);
    Check(finder.TargetPlace == seen, "search goes on");
    return (finder, enemy, seen);
}

// A new sound while searching: go there, and finish there
{
    var (finder, enemy, _) = Start();
    finder.FinishedPeeking = true;
    var heard = enemy.LastKnownPlace = new EnemyPlace { Position = new(0, 0, 30), DistanceToBot = 30 };
    finder.UpdateSearchDestination(enemy);
    Check(finder.TargetPlace == heard && !finder.SearchedTargetPosition, "search moves on to the new place");
    Check(!finder.FinishedPeeking, "new place gets its own peek");
    Check(!heard.HasArrivedPersonal, "new place isn't searched yet");

    enemy.WalkTo(heard.Position);
    heard.DistanceToBot = 1;
    finder.UpdateSearchDestination(enemy);
    Check(heard.HasArrivedPersonal && finder.TargetPlace == null, "search ends at the new place");
}

// The bot is 1.8 m from an old partial path's end when it hears a noise 30 m away.
// EnemyKnownPlaces can also update a place in place.
foreach (bool reusePlace in new[] { false, true })
{
    var (finder, enemy, old) = Start();
    enemy.PathToEnemy.status = NavMeshPathStatus.PathPartial;
    enemy.WalkTo(new Vector3(1.8f, 0, 0));
    var heard = enemy.LastKnownPlace = reusePlace ? old : new EnemyPlace();
    heard.Position = new(0, 0, 30);
    heard.DistanceToBot = 30;
    for (int tick = 0; tick < 3; tick++)
    {
        finder.UpdateSearchDestination(enemy);
        Check(finder.WaitingForPath && finder.TargetPlace == heard && !heard.HasArrivedPersonal, "old endpoint cannot complete a new search");
    }

    Check(!finder.HasPathToSearchTarget(enemy, out _), "a new search cannot start on stale corners");
    enemy.WalkTo(new Vector3(0, 0, 12));
    finder.UpdateSearchDestination(enemy);
    Check(!finder.WaitingForPath && finder.TargetPlace == heard && !heard.HasArrivedPersonal, "the current partial path is usable");
    enemy.WalkTo(new Vector3(0, 0, 1.8f));
    finder.UpdateSearchDestination(enemy);
    Check(heard.HasArrivedPersonal && finder.TargetPlace == null, "the current partial endpoint completes the search");
}

// The old place is already searched when the new one comes in
{
    var (finder, enemy, seen) = Start();
    seen.HasArrivedPersonal = true;
    var heard = enemy.LastKnownPlace = new EnemyPlace { Position = new(0, 0, 30), DistanceToBot = 30 };
    finder.UpdateSearchDestination(enemy);
    Check(finder.TargetPlace == heard, "search goes from a searched place to the new one");
}

// Nothing new to search: the search ends as before
foreach (var end in new[] { "arrived", "squad arrived", "forgotten", "newer place searched" })
{
    var (finder, enemy, seen) = Start();
    switch (end)
    {
        case "arrived":
            seen.DistanceToBot = 1;
            break;
        case "squad arrived":
            enemy.LastKnownPlace = new EnemyPlace { HasArrivedSquad = true, DistanceToBot = 30 };
            break;
        case "forgotten":
            enemy.LastKnownPlace = null;
            break;
        default:
            enemy.LastKnownPlace = new EnemyPlace { HasArrivedPersonal = true, DistanceToBot = 30 };
            break;
    }

    finder.UpdateSearchDestination(enemy);
    Check(finder.TargetPlace == null && finder.SearchedTargetPosition, end + " ends the search");
}

Console.WriteLine(failed == 0 ? $"SearchNewPlace: {checks} checks passed" : $"SearchNewPlace: {failed} of {checks} checks failed");
return failed == 0 ? 0 : 1;

namespace UnityEngine
{
    internal static class Time { public static float time; }

    internal static class Physics
    {
        public static bool SphereCast(Vector3 from, float radius, Vector3 direction, out bool hit, float distance) => hit = false;
    }
}

namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public class NavMeshPath { public NavMeshPathStatus status; }
}

namespace SAIN.SAINComponent
{
    public abstract class BotSubClass<T>(T parent)
    {
        protected T BaseClass { get; } = parent;
        protected BotDouble Bot { get; } = new();
    }

    public class BotDouble { public Vector3 Position; }
}

namespace SAIN.Classes.Bot.Search
{
    public class SearchClass { public void Reset() { } }
}

namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    public class EnemyPlace
    {
        public Vector3 Position;
        public float DistanceToBot;
        public bool HasArrivedPersonal, HasArrivedSquad;
    }

    public class Enemy
    {
        public EnemyPlace LastKnownPlace;
        public Enemy KnownPlaces => this;
        public void SetPlaceAsSearched(EnemyPlace place) => place.HasArrivedPersonal = true;

        public Enemy Path => this;
        public NavMeshPath PathToEnemy = new();
        public NavMeshPathStatus PathToEnemyStatus => PathToEnemy.status;
        public Vector3[] PathCorners;
        public int PathCornerCount => PathCorners.Length;
        private Vector3 _destination;
        public bool TryUseSearchPath(Vector3 destination) => PathCornerCount > 0 && (_destination - destination).sqrMagnitude < .1f;
        public void WalkTo(Vector3 end)
        {
            _destination = LastKnownPlace.Position;
            PathCorners = [Vector3.zero, end];
        }
    }
}
