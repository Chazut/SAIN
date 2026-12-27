"""Build the two SAIN release archives without an installed game or a GitHub token."""

import argparse
import hashlib
from pathlib import Path
import re
import subprocess
import tempfile
import urllib.request
import zipfile


ROOT = Path(__file__).resolve().parents[1]
BIGBRAIN_URL = (
    "https://github.com/ArchangelWTF/SPT-BigBrain/releases/download/"
    "v2.0.0/DrakiaXYZ-BigBrain-2.0.0-SPT5.0.zip"
)
BIGBRAIN_SHA256 = "c64f9e87bfbdc4ad273b00df2265cff5c87fb0d1708038bd43867b37f19aa763"
CLIENT = "BepInEx/plugins/SAIN/"
SERVER = "SPT_Runtime/user/mods/Solarint-SAIN-ServerMod/"
TARGETS = ("4.1", "5.0")


def parse_version(raw):
    version = raw.removeprefix("v")
    number = r"(?:0|[1-9][0-9]*)"
    pattern = rf"{number}\.{number}\.{number}(?:-[a-zA-Z0-9-]+(?:\.[a-zA-Z0-9-]+)*)?"
    if not re.fullmatch(pattern, version) or "spt5" in version.lower():
        raise ValueError("Use one shared version such as v5.0.0-rc4 or v5.0.0.")
    return version


def bigbrain_reference(folder):
    archive = folder / "BigBrain.zip"
    urllib.request.urlretrieve(BIGBRAIN_URL, archive)
    if hashlib.sha256(archive.read_bytes()).hexdigest() != BIGBRAIN_SHA256:
        raise ValueError("BigBrain download does not match the pinned release.")
    dll = folder / "DrakiaXYZ-BigBrain.dll"
    with zipfile.ZipFile(archive) as source:
        dll.write_bytes(source.read("BepInEx/plugins/" + dll.name))
    return dll


def build(target, version, stage, bigbrain):
    prefix, _, suffix = version.partition("-")
    options = [
        f"-p:SPTVersion={target}", f"-p:VersionPrefix={prefix}",
        f"-p:SPTPackageDir={stage.as_posix()}/",
        f"-p:RestoreConfigFile={ROOT / 'nuget.config'}",
    ]
    if target == "5.0":
        options.extend(["-p:UseSPT5Packages=true", f"-p:SPT5BigBrainPath={bigbrain}"])
        if suffix:
            suffix += ".spt5"
    # An environment variable named VERSION would otherwise override the SDK default.
    full_version = f"{prefix}-{suffix}" if suffix else prefix
    subprocess.run(
        ["dotnet", "build", "SAIN.slnx", "-c", "Release", *options,
         f"-p:VersionSuffix={suffix}", f"-p:Version={full_version}"],
        cwd=ROOT, check=True,
    )


def package(stage, target, version, output):
    # Both copies of the shared preset assembly must come from this same build.
    common = ("SAIN.Preset.Shared.dll", "LICENSE", "THIRD_PARTY_NOTICES.md")
    client = [*common, "SAIN.dll"]
    if target == "4.1":
        client.extend(["SAIN.Burst.dll", "SAIN.Burst_win_x86_64.dll"])
    server = [*common, "SAINServerMod.dll", "SAIN.ServerInterop.dll",
              "Data/NicknamePersonalities.json", "wwwroot/css/sain.css"]
    expected = {CLIENT + name for name in client} | {SERVER + name for name in server}
    actual = {p.relative_to(stage).as_posix() for p in stage.rglob("*") if p.is_file()}
    if expected != actual:
        raise ValueError(f"SPT {target} missing {expected - actual}, unexpected {actual - expected}")
    shared = "SAIN.Preset.Shared.dll"
    if (stage / CLIENT / shared).read_bytes() != (stage / SERVER / shared).read_bytes():
        raise ValueError(f"SPT {target} has mismatched preset DLLs.")

    path = output / f"SAIN.{version}-SPT-{target}.zip"
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as archive:
        for name in sorted(expected):
            if not (stage / name).stat().st_size:
                raise ValueError(f"Empty file in SPT {target}: {name}")
            archive.write(stage / name, name)
    with zipfile.ZipFile(path) as archive:
        if archive.testzip() or archive.namelist() != sorted(expected):
            raise ValueError(f"Failed to verify {path.name}")
    return path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("version", type=parse_version)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        root = Path(work)
        bigbrain = bigbrain_reference(root)
        for target in TARGETS:
            stage = root / target
            build(target, args.version, stage, bigbrain)
            path = package(stage, target, args.version, args.output)
            print(f"Verified {path.name}", flush=True)


if __name__ == "__main__":
    main()
