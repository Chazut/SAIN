"""Port SAIN 4.3/4.4 folder presets to the SAIN 5.0 single-file bundle format.

Rules:
- Start from SAIN 5.0's generated default for the preset's BaseSAINDifficulty (so settings added since then get
  their current default).
- Copy every value the old preset has onto it where the setting still exists (the author's tuning is kept as is).
- Dictionary settings keyed by sound type / caliber / enum are copied whole; keys this version no longer has are
  dropped and reported.
- Renamed settings are translated (AimCenterMassGlobal -> AimTarget.Enabled).
- Bot types the old preset doesn't have are left out: SAIN fills them from the base difficulty when it loads.
Usage: port.py defaults.json <old preset dir> <out dir>
"""
import copy
import json
import os
import sys
import glob

DICT_FIELDS = {
    "AILimitRanges", "MaxVisionRanges", "MaxHearingRanges", "HEAR_DISPERSION_VALUES", "HEARINGDELAY_SETTINGS",
    "HearingDistances", "ForcePersonality", "PERS_BOSSES", "SUPPRESSION_STATES", "SUPP_AMOUNTS", "LocationSettings",
    "AmmoCaliberShootability", "AmmoCaliberFullAutoMaxDistances", "WeaponClassShootability", "WeaponPerMeter",
    "EngagementDistance", "SMOOTHING_BY_STATE",
}
SOUND_TYPES = {"None", "Generic", "FootStep", "Sprint", "Prone", "Looting", "Reload", "GearSound", "GrenadePin",
               "GrenadeExplosion", "GrenadeDraw", "Jump", "Door", "DoorBreach", "Shot", "SuppressedShot", "Heal", "Food",
               "Conversation", "Surgery", "DryFire", "TurnSound", "Breathing", "Pain", "Bush", "BulletImpact", "Land"}
CALIBER_DICTS = {"HearingDistances", "SUPP_AMOUNTS", "AmmoCaliberShootability", "AmmoCaliberFullAutoMaxDistances"}


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def same_kind(a, b):
    if isinstance(b, bool) or isinstance(a, bool):
        return isinstance(a, bool) and isinstance(b, bool)
    if isinstance(b, (int, float)):
        return isinstance(a, (int, float))
    return type(a) is type(b)


class Report:
    def __init__(self):
        self.dropped = []
        self.translated = []
        self.kept_custom = 0
        self.filled = []

    def drop(self, path, value, why):
        self.dropped.append(f"{path} = {json.dumps(value)} ({why})")


def overlay(old, new, path, rep, field=None):
    """Copy old values onto new (in place)."""
    if field in DICT_FIELDS and isinstance(old, dict) and isinstance(new, dict):
        valid = set(new.keys())
        for k, v in old.items():
            if field in CALIBER_DICTS and k not in valid:
                rep.drop(f"{path}.{k}", v, "caliber no longer in the game")
                continue
            if field in ("HEAR_DISPERSION_VALUES", "HEARINGDELAY_SETTINGS") and k not in SOUND_TYPES:
                rep.drop(f"{path}.{k}", v, "sound type no longer exists")
                continue
            if k in new and isinstance(v, dict) and isinstance(new[k], dict):
                overlay(v, new[k], f"{path}.{k}", rep)
            else:
                new[k] = copy.deepcopy(v)
        return
    for k, v in old.items():
        p = f"{path}.{k}"
        if k not in new:
            rep.drop(p, v, "setting removed")
            continue
        if isinstance(v, dict) and isinstance(new[k], dict):
            overlay(v, new[k], p, rep, field=k)
        elif same_kind(v, new[k]):
            new[k] = copy.deepcopy(v)
        else:
            rep.drop(p, v, f"type changed to {type(new[k]).__name__}")


def missing_paths(old, new, path=""):
    out = []
    if isinstance(new, dict) and isinstance(old, dict):
        for k, v in new.items():
            if k not in old:
                out.append(f"{path}.{k}")
            elif path.split(".")[-1] not in DICT_FIELDS:
                out += missing_paths(old[k], v, f"{path}.{k}")
    return out


def port(defaults_path, src, out_dir):
    defaults = {p["Info"]["BaseSAINDifficulty"]: p for p in load(defaults_path)}
    info = load(os.path.join(src, "Info.json"))
    base = defaults[info["BaseSAINDifficulty"]]
    rep = Report()

    # Info: keep the author's identity, mark it as current.
    new_info = copy.deepcopy(base["Info"])
    for k in ("Name", "Description", "Creator", "DateCreated", "BaseSAINDifficulty"):
        new_info[k] = info[k]
    new_info["IsCustom"] = True
    new_info["CanEditName"] = True
    new_info["Description"] = info["Description"] + f" (ported from SAIN {info['SAINVersion']})"

    # Global settings.
    old_global = load(os.path.join(src, "GlobalSettings.json"))
    glob_new = copy.deepcopy(base["GlobalSettings"])
    aim = old_global.get("Aiming", {})
    if "AimCenterMassGlobal" in aim:
        # Old: false = vanilla aim point (no SAIN centre-mass clamp). New: AimTarget.Enabled false = vanilla aim.
        glob_new["Aiming"]["AimTarget"]["Enabled"] = bool(aim.pop("AimCenterMassGlobal"))
        rep.translated.append(f"GlobalSettings.Aiming.AimCenterMassGlobal={str(glob_new['Aiming']['AimTarget']['Enabled']).lower()}"
                              f" -> GlobalSettings.Aiming.AimTarget.Enabled={str(glob_new['Aiming']['AimTarget']['Enabled']).lower()}")
    if "CenterMassVal" in aim:
        rep.drop("GlobalSettings.Aiming.CenterMassVal", aim.pop("CenterMassVal"),
                 "replaced by the body-part weights in Aiming.AimTarget")
    rep.filled += ["GlobalSettings" + p for p in missing_paths(old_global, glob_new)]
    overlay(old_global, glob_new, "GlobalSettings", rep)

    # Bot settings.
    bots = {}
    center_mass = {}
    no_head = set()
    old_aim_global = load(os.path.join(src, "GlobalSettings.json")).get("Aiming", {}).get("AimCenterMassGlobal", True)
    legacy_per_bot = info["SAINVersion"].startswith("4.3") and not old_aim_global
    if legacy_per_bot:
        # Per-bot centre mass needs the new aim-target system on; bots without it get its default weights.
        glob_new["Aiming"]["AimTarget"]["Enabled"] = True
    for f in sorted(glob.glob(os.path.join(src, "BotSettings", "*.json"))):
        old = load(f)
        wst = old.get("WildSpawnType")
        if wst not in base["BotSettings"]:
            rep.drop(f"BotSettings/{os.path.basename(f)}", wst, "bot type no longer exists")
            continue
        group = copy.deepcopy(base["BotSettings"][wst])
        for diff, s in old.get("Settings", {}).items():
            a = s.get("Aiming", {})
            if "AimCenterMass" in a:
                cm = a.pop("AimCenterMass")
                center_mass[True] = True
                # SAIN 4.3.x: with the global switch off, a bot with AimCenterMass on (and AimForHead off) still had its
                # aim point capped at chest height against players: no headshots. 4.4.0 ignored the per-bot switch.
                # New equivalent: per-bot weight override with the head weight at 0.
                if legacy_per_bot and cm and not a.get("AimForHead", False) and diff in group["Settings"]:
                    tgt = group["Settings"][diff]["Aiming"]
                    tgt["OverrideAimTargetWeights"] = True
                    w = copy.deepcopy(glob_new["Aiming"]["AimTarget"]["Weights"])
                    w["Head"] = 0
                    tgt["AimTargetWeights"] = w
                    no_head.add(wst)
        for k in ("Name", "DifficultyModifier"):
            if k in old:
                group[k] = old[k]
        if "hard" in old.get("Settings", {}):
            rep.filled += ["BotSettings[*].Settings.<difficulty>" + p
                           for p in missing_paths(old["Settings"]["hard"], group["Settings"]["hard"])]
        overlay(old["Settings"], group["Settings"], f"BotSettings.{wst}.Settings", rep, field=None)
        bots[wst] = group
    if no_head:
        rep.translated[0] = ("GlobalSettings.Aiming.AimCenterMassGlobal=false (SAIN 4.3: per-bot switches decide) -> "
                             "GlobalSettings.Aiming.AimTarget.Enabled=true")
        rep.translated.append(f"BotSettings[*].Aiming.AimCenterMass=true -> OverrideAimTargetWeights=true with Head weight 0 "
                              f"(no headshots, as the 4.3 chest-height cap) for {len(no_head)} bot types: {', '.join(sorted(no_head))}")
    elif center_mass:
        rep.translated.append("BotSettings[*].Aiming.AimCenterMass dropped: with the global switch off it did nothing; "
                              "per-bot body-part choice is now Aiming.OverrideAimTargetWeights / AimTargetWeights")
    not_in_old = sorted(set(base["BotSettings"]) - set(bots))

    # Personalities.
    pers = copy.deepcopy(base["Personalities"])
    for f in sorted(glob.glob(os.path.join(src, "Personalities", "*.json"))):
        name = os.path.splitext(os.path.basename(f))[0]
        if name not in pers:
            rep.drop(f"Personalities/{name}", None, "personality no longer exists")
            continue
        overlay(load(f), pers[name], f"Personalities.{name}", rep)

    # Gear stealth values: replace with the preset's own list.
    stealth = {}
    for f in sorted(glob.glob(os.path.join(src, "ItemStealthValues", "*.json"))):
        item = load(f)
        stealth.setdefault(item["EquipmentType"], []).append(item)
    if not stealth:
        stealth = copy.deepcopy(base["GearStealthValues"])

    bundle = {"Info": new_info, "GlobalSettings": glob_new, "BotSettings": bots, "Personalities": pers,
              "GearStealthValues": stealth}
    os.makedirs(out_dir, exist_ok=True)
    safe = "".join(c for c in info["Name"] if c not in '<>:"/\\|?*')
    out = os.path.join(out_dir, safe + ".json")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        json.dump(bundle, f, indent=2, ensure_ascii=False)

    lines = [f"# {info['Name']}", "", f"Source: SAIN {info['SAINVersion']} folder preset. Base: `{info['BaseSAINDifficulty']}`.", ""]
    lines += ["## Translated", ""] + [f"- {t}" for t in rep.translated] + [""]
    lines += ["## Dropped (no longer in SAIN 5.0)", ""] + [f"- `{d}`" for d in sorted(set(
        d.split(".hard.")[0] + ".<difficulty>." + d.split(".hard.")[1] if ".hard." in d else d for d in rep.dropped
        if not any(x in d for x in (".easy.", ".normal.", ".impossible."))))] + [""]
    lines += ["## New settings, filled with the current default", ""] + [f"- `{p}`" for p in sorted(set(rep.filled))] + [""]
    lines += ["## Bot types the preset never had (SAIN uses its own default for them)", "", ", ".join(not_in_old), ""]
    with open(os.path.join(out_dir, safe + ".port-report.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print(out, "bots", len(bots), "dropped", len(rep.dropped), "filled", len(set(rep.filled)))


if __name__ == "__main__":
    port(sys.argv[1], sys.argv[2], sys.argv[3])
