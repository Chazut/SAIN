using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SAIN.Preset.Shared.Models;

/// <summary>What the game sends the server after a raid.</summary>
public class DebugZipUpload
{
    public string Name { get; set; }

    /// <summary>The zip, base64.</summary>
    public string Data { get; set; }
}

/// <summary>Names and limits of the debug zips, the same for the game and the server.</summary>
public static class DebugZips
{
    public const string Route = "/sain/debug/zip";
    public const int KeepFiles = 5;
    public const long KeepBytes = 5_000_000;
    public const int MaxZipBytes = 2_000_000;
    private const string Prefix = "SAIN-debug-";
    private static readonly Regex _name = new("^SAIN-debug-[A-Za-z0-9]{1,40}-[A-Za-z0-9_]{1,30}-[0-9]{8}-[0-9]{4}-[0-9A-F]{6}\\.zip$", RegexOptions.CultureInvariant);

    /// <param name="host">The SPT profile name of whoever ran the raid.</param>
    public static string FileName(string location, string host, DateTime utc, string code)
    {
        string map = MapName(location);
        return Prefix + (map.Length == 0 ? "Raid" : map) + "-" + Plain(host) + "-" + utc.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + "-" + code + ".zip";
    }

    public static string MapName(string location)
    {
        return location.ToLowerInvariant() switch
        {
            "bigmap" => "Customs",
            "factory4_day" or "factory4_night" => "Factory",
            "tarkovstreets" => "Streets",
            "rezervbase" => "Reserve",
            "laboratory" => "Labs",
            "sandbox" or "sandbox_high" => "GroundZero",
            _ => new string(location.Where(c => c < 128 && char.IsLetterOrDigit(c)).Take(40).ToArray()),
        };
    }

    public static bool ValidName(string name)
    {
        return name != null && _name.IsMatch(name) && !name.EndsWith("\n", StringComparison.Ordinal);
    }

    public static string MapOf(string name)
    {
        return ValidName(name) ? name.Split('-')[2] : "";
    }

    public static string HostOf(string name)
    {
        return ValidName(name) ? name.Split('-')[3] : "";
    }

    /// <summary>A profile name with only what every file system and forum takes.</summary>
    private static string Plain(string host)
    {
        string plain = new string((host ?? "").Select(c => c < 128 && char.IsLetterOrDigit(c) ? c : '_').Take(30).ToArray());
        return plain.Trim('_').Length == 0 ? "host" : plain;
    }

    /// <summary>Writes the zip and drops the oldest ones past the limits. Only ever touches its own files.</summary>
    public static string Save(string folder, string name, byte[] zip)
    {
        if (!ValidName(name) || zip.Length > MaxZipBytes)
        {
            throw new InvalidDataException("Not a SAIN debug zip.");
        }

        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name);
        string draft = path + ".tmp";
        File.WriteAllBytes(draft, zip);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        File.Move(draft, path);
        long bytes = 0;
        int kept = 0;
        foreach (var file in List(folder))
        {
            bytes += file.Length;
            if (kept > 0 && (kept >= KeepFiles || bytes > KeepBytes))
            {
                file.Delete();
            }
            else
            {
                kept++;
            }
        }

        return path;
    }

    /// <summary>Newest first.</summary>
    public static FileInfo[] List(string folder)
    {
        return Directory.Exists(folder)
            ? new DirectoryInfo(folder)
                .GetFiles(Prefix + "*.zip")
                .Where(f => ValidName(f.Name))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ToArray()
            : Array.Empty<FileInfo>();
    }
}
