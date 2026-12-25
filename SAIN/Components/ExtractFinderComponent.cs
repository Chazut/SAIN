using System.Collections;
using System.Collections.Generic;
using Comfort.Common;
using CommonAssets.Scripts.Game;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SAIN.Helpers;
using UnityEngine;

namespace SAIN.Components.Extract;

public class ExtractFinderComponent : MonoBehaviour
{
#if SPT5
    // SPT 5.0: injected IL2CPP type; Il2CppInterop builds the managed side through this constructor.
    public ExtractFinderComponent(System.IntPtr pointer)
        : base(pointer) { }

#endif
    public bool IsFindingExtracts { get; private set; } = false;

    private ExfiltrationPoint[] AllExfils;
    private ExfiltrationPoint[] AllScavExfils;
    private Dictionary<ExfiltrationPoint, Vector3> ValidExfils = new();
    private Dictionary<ExfiltrationPoint, Vector3> ValidScavExfils = new();
    private Dictionary<ExfiltrationPoint, ExtractPositionFinder> extractPositionFinders = new();

    private float CheckExtractDelay = 10f;
    private float NextCheckExtractTime = 0f;
    private bool hasExfilControl = false;

    public void ManualUpdate(float currentTime, float deltaTime)
    {
        if (!hasExfilControl && !GetExfilControl())
        {
            // This is important! Need to wait a couple frames for Waypoints to add NavMeshObstacles to locked doors.
            NextCheckExtractTime = Time.time + 0.1f;

            return;
        }

        hasExfilControl = true;

        if (NextCheckExtractTime > Time.time)
        {
            return;
        }

        NextCheckExtractTime = Time.time + CheckExtractDelay;

        if (!IsFindingExtracts)
        {
            StartCoroutine(FindAllExfils());
        }
    }

#if SPT5
    // SPT 5.0: the exfil lists are IL2CPP arrays (either may be null); join them into one managed array.
    private static ExfiltrationPoint[] JoinExfils(IEnumerable<ExfiltrationPoint> first, IEnumerable<ExfiltrationPoint> second)
    {
        List<ExfiltrationPoint> result = [];
        if (first != null)
        {
            result.AddRange(first);
        }
        if (second != null)
        {
            result.AddRange(second);
        }
        return result.ToArray();
    }

#endif
    public void OnDisable()
    {
        StopAllCoroutines();
    }

#if SPT5
    // SPT 5.0: the debug label OnGUI is gone. IMGUI is mostly missing on this IL2CPP build, and an injected OnGUI
    // would be a per-frame IMGUI hook for nothing (upstream 2d1d9257 has the 4.1 code).
#else
    public void OnGUI()
    {
#if DEBUG
        DebugGizmos.OnGUI();

        if (!DebugMode || !SAINPlugin.DebugSettings.Logs.DrawDebugLabels)
        {
            return;
        }

        GUIStyle guiStyle = new(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 14,
            margin = new RectOffset(3, 3, 3, 3),
        };

        foreach (ExfiltrationPoint ex in extractPositionFinders.Keys)
        {
            IReadOnlyList<Vector3> pathEndpoints = extractPositionFinders[ex].PathEndpoints;
            for (int i = 0; i < pathEndpoints.Count; i++)
            {
                Vector3 worldPos = pathEndpoints[i] + new Vector3(0, 1, 0);
                DebugGizmos.OnGUIDrawLabel(worldPos, "Path Endpoint " + (i + 1) + ": " + ex.Settings.Name, guiStyle);
            }

            if (extractPositionFinders[ex].ExtractPosition.HasValue)
            {
                Vector3 worldPos = extractPositionFinders[ex].ExtractPosition.Value + new Vector3(0, 1, 0);
                DebugGizmos.OnGUIDrawLabel(worldPos, "Extract point: " + ex.Settings.Name, guiStyle);
            }
        }
#endif
    }
#endif

    private void DrawGizmoSpheres(ExtractPositionFinder finder)
    {
#if DEBUG
        if (!DebugGizmos.DrawGizmos || !DebugMode)
        {
            return;
        }

        foreach (Vector3 pathEndPoint in finder.PathEndpoints)
        {
            DebugGizmos.DrawSphere(pathEndPoint, 1f, Color.blue, CheckExtractDelay);
        }

        if (finder.ExtractPosition.HasValue)
        {
            Color color = finder.ValidPathFound ? Color.green : Color.red;
            DebugGizmos.DrawSphere(finder.ExtractPosition.Value, 1f, color, CheckExtractDelay);
        }
#endif
    }

    public int CountValidExfilsForBot(BotComponent bot)
    {
        return GetValidExfilsForBot(bot).Count;
    }

    public IDictionary<ExfiltrationPoint, Vector3> GetValidExfilsForBot(BotComponent bot)
    {
        return bot.Info.Profile.IsScav ? ValidScavExfils : ValidExfils;
    }

    private bool GetExfilControl()
    {
        if (Singleton<AbstractGame>.Instance?.GameTimer == null)
        {
            return false;
        }

        ExfiltrationController ExfilController = Singleton<GameWorld>.Instance.ExfiltrationController;
        if (ExfilController == null)
        {
            return false;
        }

        // Wait for exfiltration points to be initialized to prevent NRE spam
        if (ExfilController.ExfiltrationPoints == null)
        {
            return false;
        }

#if SPT5
        // SPT 5.0: the exfil lists are IL2CPP arrays; join them into a managed array.
        AllExfils = JoinExfils(ExfilController.ExfiltrationPoints, ExfilController.SecretExfiltrationPoints);
#else
        AllExfils = ExfilController.ExfiltrationPoints.AddRangeToArray(ExfilController.SecretExfiltrationPoints);
#endif
#if DEBUG
        if (DebugMode)
        {
            Logger.LogInfo($"Found {AllExfils?.Length} possible Exfil Points in this map.");
        }
#endif

#if SPT5
        var secretScavExfils = ExfilController.GetScavSecretExits();
        AllScavExfils = JoinExfils(ExfilController.ScavExfiltrationPoints, secretScavExfils);
#else
        ExfiltrationPoint[] secretScavExfils = ExfilController.GetScavSecretExits();
        AllScavExfils = ExfilController.ScavExfiltrationPoints.AddRangeToArray(secretScavExfils);
#endif
#if DEBUG
        if (DebugMode)
        {
            Logger.LogInfo($"Found {AllScavExfils?.Length} possible Scav Exfil Points in this map.");
        }
#endif

        return true;
    }

    private IEnumerator FindAllExfils()
    {
        bool completedCoroutine = false;
        try
        {
            IsFindingExtracts = true;

            yield return UpdateValidExfils(ValidExfils, AllExfils);
            yield return UpdateValidExfils(ValidScavExfils, AllScavExfils);

            completedCoroutine = true;
        }
        finally
        {
            IsFindingExtracts = false;

            if (!completedCoroutine)
            {
#if DEBUG
                Logger.LogError("An error occurred when searching for extracts.");
#endif
            }
        }
    }

    private IEnumerator UpdateValidExfils(IDictionary<ExfiltrationPoint, Vector3> validExfils, ExfiltrationPoint[] allExfils)
    {
        if (allExfils == null)
        {
            yield break;
        }

        foreach (var ex in allExfils)
        {
            ExtractPositionFinder finder = GetExtractPositionSearchJob(ex);

            if (validExfils.ContainsKey(ex))
            {
                DrawGizmoSpheres(finder);

                continue;
            }

            yield return finder.SearchForExfilPosition();

            DrawGizmoSpheres(finder);

            if (finder.ValidPathFound)
            {
                validExfils.Add(ex, finder.ExtractPosition.Value);
                continue;
            }
        }
    }

    private ExtractPositionFinder GetExtractPositionSearchJob(ExfiltrationPoint ex)
    {
        if (extractPositionFinders.ContainsKey(ex))
        {
            return extractPositionFinders[ex];
        }

        ExtractPositionFinder job = new(ex);
        extractPositionFinders.Add(ex, job);

        return job;
    }

    public static bool DebugMode
    {
        get { return SAINPlugin.DebugSettings.Logs.DebugExtract; }
    }
}
