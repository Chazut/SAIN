using System.IO.Compression;
using System.Reflection;
using SAIN.Preset.Shared.Models;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Server;

namespace SAINServerMod.Services;

/// <summary>Keeps the last debug zips the game or the headless sent, for the Debug report page.</summary>
[Injectable(InjectionType.Singleton)]
public sealed class DebugZipStore
{
    private static readonly HashSet<string> _entries = ["report.txt", "fights.csv", "settings.json"];
    private readonly string _folder;
    private readonly object _gate = new();

    public event Action? Changed;

    public DebugZipStore(ModHelper modHelper)
        : this(Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "DebugZips")) { }

    private DebugZipStore(string folder)
    {
        _folder = folder;
    }

    public static DebugZipStore In(string folder)
    {
        return new DebugZipStore(folder);
    }

    public bool Receive(DebugZipUpload? upload)
    {
        if (upload?.Data == null || upload.Data.Length > DebugZips.MaxZipBytes * 4L / 3 + 4 || !DebugZips.ValidName(upload.Name))
        {
            return false;
        }

        try
        {
            var bytes = Convert.FromBase64String(upload.Data);
            using (var zip = new ZipArchive(new MemoryStream(bytes)))
            {
                if (zip.Entries.Count != _entries.Count || zip.Entries.Any(e => !_entries.Contains(e.FullName)))
                {
                    return false;
                }
            }

            lock (_gate)
            {
                DebugZips.Save(_folder, upload.Name, bytes);
            }
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return false;
        }

        Changed?.Invoke();
        return true;
    }

    public FileInfo[] List()
    {
        lock (_gate)
        {
            return DebugZips.List(_folder);
        }
    }

    public byte[]? Read(string name)
    {
        lock (_gate)
        {
            string path = Path.Combine(_folder, name);
            return DebugZips.ValidName(name) && File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
    }
}
