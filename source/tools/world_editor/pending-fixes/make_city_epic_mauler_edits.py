"""DR-659: city epic chapters 2-9 for the three Mauler classes (chapter 1 is already in the world).

Quests: each realm's Mauler walks the path live's quest headers put it on (Sir Amren, Visindakona Siv, Dian Cecht), so
every row is a copy of that path's other melee class (Armsman, Warrior, Hero) with the class and the reward changed.
NPCs, monsters, quest items and dungeons are the ones those classes already use. The Hibernian Mauler is only implied by
the sources after chapter 1 (its headers leave it out); Albion's from chapter 4.

Rewards: the archive (class-rewards.csv, Midgard Mauler rows) names all eight accessories. Two are in the Herald 1.126
export with stats: Initiate Mauler Jewel 57879 and Brawler Cloak 57885. THE STATS OF THE OTHER SIX ARE OURS: no source has
them. They follow the set every other class gets (46701-47054, eight items per class, one stat budget per piece),
taken from the Armsman/Warrior pieces, which match both known Mauler items' stats, with two changes:
  - Parry becomes All Magic Skills, as on the real Brawler Cloak (Maulers have no Parry);
  - Shield becomes Power Strikes, a Mauler line that staff and fist wrap Maulers both train.
Chapter 9 gives the Iron Hide set of the class (live_epic_mauler_<realm>_*).

Writes city-epic-mauler-2026-12-21.edits.json beside this file.
"""
import copy
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE / "city-epic-mauler-2026-12-21.edits.json"
MAULERS = ["MaulerAlb", "MaulerMid", "MaulerHib"]

# id, the Armsman piece it copies (slot, model, level, price), name, bonuses
ITEMS = [
    ("dr_mauler_stone_palm_belt", "lv46992", "Stone Palm Belt",
     {"Constitution": 9, "Quickness": 6, "ConCapBonus": 1, "MeleeDamage": 2}),
    ("dr_mauler_five_paws_bracer", "lv46993", "Five Paws Bracer",
     {"Skill_Power_Strikes": 2, "Strength": 7, "Constitution": 7, "Quickness": 7, "QuiCapBonus": 2, "ArmorFactor": 5}),
    ("dr_mauler_pugilist_cloak", "lv46994", "Pugilist Cloak",
     {"AllMagicSkills": 2, "Strength": 10, "Constitution": 9, "Quickness": 9, "StrCapBonus": 2, "MeleeSpeed": 2,
      "MaxHealth": 20}),
    ("dr_mauler_aggressor_ring", "lv46995", "Aggressor Ring",
     {"AllMeleeWeaponSkills": 3, "Strength": 9, "Constitution": 12, "ConCapBonus": 3, "MaxHealth": 24,
      "MaxHealthCapBonus": 24}),
    ("dr_mauler_ten_hands_jewel", "lv46996", "Ten Hands Jewel",
     {"Skill_Power_Strikes": 3, "Strength": 18, "Constitution": 15, "StrCapBonus": 3, "MaxHealth": 24,
      "StyleDamage": 5}),
    ("dr_mauler_iron_fist_belt", "lv46998", "Iron Fist Belt",
     {"AllMeleeWeaponSkills": 3, "Strength": 21, "Constitution": 15, "StrCapBonus": 5, "MeleeDamage": 5,
      "MaxHealth": 40, "MaxHealthCapBonus": 40}),
]
SLOTS = ["vest", "arms", "legs", "helm", "gloves", "boots"]
# class -> (donor class, its files in chapter order)
PATHS = {
    "MaulerAlb": ("Armsman", ["amren-2026-12-20", "ch6-alb-2026-12-21", "shared-alb-2026-12-21"]),
    "MaulerMid": ("Warrior", ["mid-siv-2026-12-20", "ch6-mid-2026-12-21", "shared-mid-2026-12-21"]),
    "MaulerHib": ("Hero", ["hib-diancecht-2026-12-20", "ch6-hib-2026-12-21", "shared-hib-2026-12-21"]),
}


def rewards(cls):
    """Chapters 1-9."""
    i = [x[0] for x in ITEMS]
    armor = "|".join(f"live_epic_mauler_{cls[-3:].lower()}_{s}" for s in SLOTS)
    return ["lv57879", i[0], i[1], i[2], i[3], i[4], "lv57885", i[5], armor]


def donor_rows(donor, files):
    rows = []
    for name in files:
        doc = json.loads((HERE / f"city-epic-{name}.edits.json").read_text(encoding="utf-8"))
        rows += [e["insert"] for e in doc["edits"]
                 if e.get("table") == "DataQuest" and e.get("insert", {}).get("AllowedClasses") == [donor]]
    if [r["MinLevel"] for r in rows] != [5, 10, 15, 20, 25, 30, 35, 40, 45]:
        raise SystemExit(f"{donor}: expected nine chapters, got {[(r['MinLevel'], r['Name']) for r in rows]}")
    return rows


def edits():
    out = [{"recipe": "item", "id": i, "like": like, "name": name, "classes": MAULERS, "bonuses": bonuses,
            "set": {"PackageID": "DR-659 Mauler city epics",
                    "Description": "Name from the live quest archive; stats modelled on the other classes' epic set"}}
           for i, like, name, bonuses in ITEMS]
    for cls, (donor, files) in PATHS.items():
        prev = ""
        for n, (row, reward) in enumerate(zip(donor_rows(donor, files), rewards(cls)), 1):
            if n > 1:
                q = dict(copy.deepcopy(row), AllowedClasses=[cls], QuestDependency=prev, FinalRewardItemTemplates=reward)
                out.append({"table": "DataQuest", "insert": q,
                            "unless": {"Name": q["Name"], "StartName": q["StartName"], "AllowedClasses": [cls]},
                            "why": f"{q['Name']} (city epic {n}, level {q['MinLevel']}) for {cls} from {q['StartName']}, "
                                   f"as the {donor}'s: reward {reward}"})
            prev = row["Name"]
    return out


def main():
    rows = edits()
    doc = {"about": "City epics chapters 2-9 for Maulers in all three realms: 24 quest rows copied from the Armsman, Warrior "
                    "and Hero paths, and six Mauler rewards (live names, our stats, after the other classes' epic set). "
                    "DR-659 / D8.",
           "issue": "DR-659", "edits": rows}
    OUT.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    print(OUT.name, len(rows), "edits")


if __name__ == "__main__":
    main()
