using System.IO.Compression;
using SAIN.Preset.Shared.Models;
using SAINServerMod.Services;

static void Check(bool ok, string what)
{
    if (!ok)
        throw new Exception(what);
}

static string Zip(params string[] entries)
{
    using var bytes = new MemoryStream();
    using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, true))
        foreach (var name in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write("x");
        }

    return Convert.ToBase64String(bytes.ToArray());
}

string folder = Path.Combine(Path.GetTempPath(), "sain-debugzips-" + Guid.NewGuid().ToString("N"));
try
{
    var store = DebugZipStore.In(folder);
    int changes = 0;
    store.Changed += () => changes++;
    Check(store.List().Length == 0, "no folder yet is an empty list");
    string good = Zip("report.txt", "fights.csv", "settings.json");
    string name = DebugZips.FileName("bigmap", "headless", DateTime.UtcNow, "A1B2C3");

    Check(store.Receive(new DebugZipUpload { Name = name, Data = good }), "takes a debug zip");
    Check(store.List().Single().Name == name && changes == 1, "lists it and tells the page");
    Check(Convert.ToBase64String(store.Read(name)!) == good, "gives it back unchanged");

    foreach (var (n, d, why) in new (string?, string?, string)[]
    {
        (null, good, "no name"),
        ("../" + name, good, "a path"),
        ("evil.exe", good, "another name"),
        (name, null, "nothing in it"),
        (name, "not base64!", "no base64"),
        (name, Convert.ToBase64String(new byte[100]), "no zip"),
        (name, Zip("report.txt", "fights.csv"), "a file missing"),
        (name, Zip("report.txt", "fights.csv", "settings.json", "more.dll"), "a file too many"),
        (name, Zip("../report.txt", "fights.csv", "settings.json"), "a path in the zip"),
        (name, new string('A', DebugZips.MaxZipBytes * 2), "too big"),
    })
        Check(!store.Receive(new DebugZipUpload { Name = n!, Data = d! }), "took one with " + why);
    Check(!store.Receive(null) && changes == 1 && store.List().Length == 1, "a refused one changes nothing");
    Check(store.Read("../ServerConfig.json") == null && store.Read("SAIN-debug-x.zip") == null, "reads only its own files");

    for (int i = 0; i < 9; i++)
        Check(store.Receive(new DebugZipUpload { Name = DebugZips.FileName("Woods", "solo", DateTime.UtcNow, "00000" + i), Data = good }), "takes number " + i);
    Check(store.List().Length == DebugZips.KeepFiles, "keeps five");
    Console.WriteLine("DebugZipStore passed");
}
finally
{
    if (Directory.Exists(folder))
        Directory.Delete(folder, true);
}
