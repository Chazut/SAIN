#if SPT5
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx.Logging;
using Il2CppInterop.Common;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;

namespace SAIN.Plugin;

/// <summary>
/// SPT 5.0: finds patch targets whose native code is shared with other methods, so they are not patched.
///
/// The IL2CPP build's C++ linker folds methods with identical machine code (empty methods, "return true" getters,
/// small wrappers) into one function. A Harmony detour on such a target hits every method folded with it, and SAIN's
/// prefix then runs for unrelated game code. Seen in game 2026-11-29: FirearmController.RegisterShot and
/// StubAIData.SetEnvironment are both the game's shared empty function (GameAssembly.dll+0x6C2000, also used by 24
/// Odin serializer methods such as OnAfterDeserialize), and patching them crashed the game at startup inside Odin.
///
/// The check walks every class of every IL2CPP image through the IL2CPP API (no class initialisation, so no game
/// static constructors run) and counts the methods at each native address.
/// </summary>
internal static class PatchDiagnostics
{
    /// <summary>When set, Analyze also writes every native method's RVA and name here (crash symbolication).</summary>
    public static string MapPath;

    public sealed class Target
    {
        public ModulePatch Patch;
        public MethodBase Method;
        public IntPtr MethodInfo;
        public long Rva = -1;
        public int SharedWith;
        public readonly List<string> SharedNames = [];
    }

    /// <summary>Resolves each patch's target and counts other native methods at the same address.</summary>
    public static List<Target> Analyze(ManualLogSource log, IEnumerable<ModulePatch> patches)
    {
        var stopwatch = Stopwatch.StartNew();
        long baseAddress = 0;
        foreach (ProcessModule module in Process.GetCurrentProcess().Modules)
        {
            if (string.Equals(module.ModuleName, "GameAssembly.dll", StringComparison.OrdinalIgnoreCase))
            {
                baseAddress = module.BaseAddress.ToInt64();
                break;
            }
        }

        var targets = new List<Target>();
        foreach (ModulePatch patch in patches)
        {
            var target = new Target { Patch = patch };
            try
            {
                target.Method = (MethodBase)typeof(ModulePatch)
                    .GetMethod("GetTargetMethod", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(patch, null);
                FieldInfo field = target.Method == null ? null : Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(target.Method);
                if (field != null)
                {
                    target.MethodInfo = (IntPtr)field.GetValue(null);
                    if (target.MethodInfo != IntPtr.Zero)
                    {
                        // Il2CppMethodInfo starts with the native method pointer.
                        long pointer = Marshal.ReadIntPtr(target.MethodInfo).ToInt64();
                        target.Rva = pointer == 0 ? -1 : pointer - baseAddress;
                    }
                }
            }
            catch (Exception ex)
            {
                log.LogWarning($"[SAIN] native: {patch.GetType().Name}: could not resolve target ({ex.InnerException?.Message ?? ex.Message})");
            }
            targets.Add(target);
        }

        var byRva = targets.Where(t => t.Rva > 0).GroupBy(t => t.Rva).ToDictionary(g => g.Key, g => g.ToList());
        int scanned = 0;
        // Optional symbol map (RVA -> method) so native crash addresses in tushonka.fault.*.log can be named.
        var map = MapPath == null ? null : new List<(long rva, string name)>(250_000);
        unsafe
        {
            uint count = 0;
            IntPtr* assemblies = IL2CPP.il2cpp_domain_get_assemblies(IL2CPP.il2cpp_domain_get(), ref count);
            for (uint a = 0; a < count; a++)
            {
                IntPtr image = IL2CPP.il2cpp_assembly_get_image(assemblies[a]);
                uint classCount = IL2CPP.il2cpp_image_get_class_count(image);
                for (uint c = 0; c < classCount; c++)
                {
                    IntPtr klass = IL2CPP.il2cpp_image_get_class(image, c);
                    if (klass == IntPtr.Zero)
                    {
                        continue;
                    }
                    IntPtr iter = IntPtr.Zero;
                    IntPtr method;
                    while ((method = IL2CPP.il2cpp_class_get_methods(klass, ref iter)) != IntPtr.Zero)
                    {
                        long pointer = Marshal.ReadIntPtr(method).ToInt64();
                        if (pointer == 0)
                        {
                            continue;
                        }
                        scanned++;
                        if (map != null)
                        {
                            string ns = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_namespace(klass));
                            string cls = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass));
                            string mname = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(method));
                            map.Add((pointer - baseAddress, $"{(string.IsNullOrEmpty(ns) ? "" : ns + ".")}{cls}.{mname}"));
                        }
                        if (!byRva.TryGetValue(pointer - baseAddress, out var hits))
                        {
                            continue;
                        }
                        foreach (Target t in hits)
                        {
                            if (method == t.MethodInfo)
                            {
                                continue;
                            }
                            t.SharedWith++;
                            if (t.SharedNames.Count < 4)
                            {
                                string ns = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_namespace(klass));
                                string cls = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass));
                                string name = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(method));
                                t.SharedNames.Add($"{(string.IsNullOrEmpty(ns) ? "" : ns + ".")}{cls}.{name}");
                            }
                        }
                    }
                }
            }
        }

        if (map != null)
        {
            try
            {
                System.IO.File.WriteAllLines(MapPath, map.OrderBy(m => m.rva).Select(m => $"{m.rva:X8} {m.name}"));
                log.LogInfo($"[SAIN] native map: {map.Count} methods written to {System.IO.Path.GetFileName(MapPath)}");
            }
            catch (Exception ex)
            {
                log.LogWarning($"[SAIN] native map not written: {ex.Message}");
            }
        }

        foreach (Target t in targets.OrderBy(t => t.Rva))
        {
            string name = t.Method == null ? "?" : $"{t.Method.DeclaringType?.FullName}.{t.Method.Name}";
            string shared = t.SharedWith > 0 ? $" SHARED native code with {t.SharedWith} other methods: {string.Join(", ", t.SharedNames)}" : "";
            log.LogInfo($"[SAIN] native 0x{t.Rva:X} {t.Patch.GetType().Name} -> {name}{shared}");
        }
        log.LogInfo(
            $"[SAIN] native report: {targets.Count} targets, {targets.Count(t => t.SharedWith > 0)} share code; scanned {scanned} native methods in {stopwatch.ElapsedMilliseconds} ms"
        );
        return targets;
    }
}
#endif
