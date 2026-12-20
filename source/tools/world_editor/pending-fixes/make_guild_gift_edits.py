"""Write the guild-gift-<realm>-<date>.edits.json files: the level-10 '<Class> Guild Gift' reward quests
(DR-659, board A23 / D8).

Live (patch 1.88, 2007-03-28): each class's primary trainer in the capital gives a weapon of the player's choice
every five levels from 10 to 29. These files build the level-10 tier (the Novice's weapons) as DataQuest
RewardQuest rows (StartType 200):

  talk to the trainer -> offer window (story + the weapons) -> Accept -> talk again -> reward window -> pick one.

Albion (14 classes, 2026-12-14) was the pilot; Midgard and Hibernia (12 classes each, 2026-12-19) follow it.

Sources: the Allakhazam quest pages (Wayback captures) held in
Research/Sources/Quest-Catalog-2026-11-08/sources/allakhazam-wayback-details.json (ids in the tables below):
trainer, guild, level 10-29, no XP or coin, story text and the 'lvl 10' reward list. Codex's study
Research/Sources/Quest-Catalog-2026-11-08/guild-gifts-2026-12-19 (menus.csv) compares each list with the
2019 Herald item export (1.126). Where the two differ, the export wins, as the newer live list (owner goal G1):
Healer and Shaman (Arch Hammer / Great Arch Hammer, not Hammer / Great Hammer / Arch Hammer), Hunter
(Sword / Great Sword / Spear / Composite Bow, no Axe or Hammer) and Druid (Arch Hammer / Arch Longsword, not
Longsword / Mace / Arch Mace). The Albion pilot is left as it was written.

Left out on purpose (no archived gift page, or the item is ambiguous): Mauler (two Fist Wrap ids, one missing
here), Heretic, Bainshee, Nightshade, Vampiir, Bonedancer and Warlock. The reward items and the trainers exist
in the world (checked 2026-12-14 for Albion and 2026-12-19 for the others: one trainer of each name, in the
capital's region, every Id_nb present with the right realm).

Run: python make_guild_gift_edits.py   (rewrites the three edits files next to this script)
"""
import json
from pathlib import Path

# realm: (file tag, date, capital region id)
REALMS = {
    "Albion": ("alb", "2026-12-14", 10),    # City of Camelot
    "Midgard": ("mid", "2026-12-19", 101),  # Jordheim
    "Hibernia": ("hib", "2026-12-19", 201),  # Tir na Nog
}

# Novice's weapons (level-10 tier) by name -> Id_nb in our ItemTemplate, per realm.
ITEMS = {
    "Albion": {
        "Arch Mace": "lv61148", "Claymore": "lv61139", "Great Hammer": "lv61140", "Halberd": "lv61142",
        "Hammer": "lv61136", "Longbow": "lv61274", "Longsword": "lv61135", "Morning Star": "lv61137",
        "Pike": "lv61141", "Quarterstaff": "lv61146", "Rapier": "lv61134", "Spiked Hammer": "lv61143",
        "Stave": "lv61147", "War Pick": "lv61138",
    },
    "Midgard": {
        "Axe": "lv61194", "Sword": "lv61195", "Hammer": "lv61196", "Great Axe": "lv61197",
        "Great Sword": "lv61198", "Great Hammer": "lv61199", "Spear": "lv61200", "Arch Hammer": "lv61201",
        "Greave": "lv61202", "Stave": "lv61203", "Composite Bow": "lv61278", "Great Arch Hammer": "lv63729",
    },
    "Hibernia": {
        "Longsword": "lv61234", "Rapier": "lv61235", "Mace": "lv61236", "Great Sword": "lv61238",
        "Great Mace": "lv61239", "Hooked Spear": "lv61240", "Scythe": "lv61241", "Arch Hammer": "lv61242",
        "Stave": "lv61243", "Recurve Bow": "lv61282", "Arch Longsword": "lv63734",
    },
}

# realm -> class: (Allakhazam id, trainer, guild as the story names it, reward names in the page's order)
QUESTS = {
    "Albion": {
        "Armsman": (3133, "Captain Alphin", "The Defenders of Albion",
                    ["Halberd", "Longsword", "Hammer", "War Pick", "Claymore", "Great Hammer", "Pike", "Spiked Hammer"]),
        "Cabalist": (3152, "Magus Agyfen", "the Guild of Shadows", ["Stave"]),
        "Cleric": (3146, "Lady Winchell", "The Church of Albion", ["Arch Mace"]),
        "Friar": (3142, "Brother Ethelbald", "The Defenders of Albion", ["Quarterstaff"]),
        "Infiltrator": (3149, "Master Eadig", "the Guild of Shadows", ["Longsword", "Rapier"]),
        "Mercenary": (3143, "Master Arenis", "the Guild of Shadows", ["Longsword", "Hammer", "Rapier"]),
        "Minstrel": (3148, "Master Berwick", "The Academy", ["Longsword", "Rapier"]),
        "Necromancer": (3150, "Tatia", "the Temple of Arawn", ["Stave"]),
        "Paladin": (3144, "Lady Triss", "The Church of Albion",
                    ["Longsword", "Hammer", "War Pick", "Claymore", "Great Hammer", "Rapier"]),
        "Reaver": (3145, "Charone", "the Temple of Arawn", ["Hammer", "Morning Star", "Arch Mace"]),
        "Scout": (3147, "Lieutenant Rydderac", "The Defenders of Albion", ["Longsword", "Rapier", "Longbow"]),
        "Sorcerer": (3153, "Magess Cormac", "The Academy", ["Stave"]),
        "Theurgist": (3154, "Mistress Welss", "The Defenders of Albion", ["Stave"]),
        "Wizard": (3151, "Master Grundelth", "The Academy", ["Stave"]),
    },
    "Midgard": {
        "Berserker": (3125, "Haaken", "the House of Modi",
                      ["Axe", "Sword", "Hammer", "Great Axe", "Great Sword", "Great Hammer"]),
        "Healer": (3129, "Per", "the House of Eir", ["Arch Hammer", "Great Arch Hammer"]),  # export list
        "Hunter": (3126, "Hauk", "the House of Skadi",
                   ["Sword", "Great Sword", "Spear", "Composite Bow"]),  # export list
        "Runemaster": (3132, "Bera", "the House of Odin", ["Stave"]),
        "Savage": (3128, "Pirkko", "the House of Kelgor",
                   ["Axe", "Sword", "Hammer", "Greave", "Great Axe", "Great Sword", "Great Hammer"]),
        "Shadowblade": (3127, "Elin", "the House of Loki", ["Axe", "Sword", "Great Axe", "Great Sword"]),
        "Shaman": (3130, "Dane", "the House of Ymir", ["Arch Hammer", "Great Arch Hammer"]),  # export list
        "Skald": (3124, "Leif", "the House of Bragi",
                  ["Axe", "Sword", "Hammer", "Great Axe", "Great Sword", "Great Hammer"]),
        "Spiritmaster": (3131, "Dyre", "the House of Hel", ["Stave"]),
        "Thane": (3122, "Frode", "the House of Thor",
                  ["Axe", "Sword", "Hammer", "Great Axe", "Great Sword", "Great Hammer"]),
        "Valkyrie": (3434, "Brienda", "the House of Odin", ["Sword", "Great Sword", "Spear"]),
        "Warrior": (3123, "Osten", "the House of Tyr",
                    ["Axe", "Sword", "Hammer", "Great Axe", "Great Sword", "Great Hammer"]),
    },
    # The Hibernia pages write the guild with and without 'the' (and Hero's has a stray '*'): always 'the' here.
    "Hibernia": {
        "Animist": (3169, "Fuinshata", "the Path of Affinity", ["Stave"]),
        "Bard": (3173, "Selia", "the Path of Essence", ["Longsword", "Mace"]),
        "Blademaster": (3157, "Luighseach", "the Path of Harmony", ["Longsword", "Rapier", "Mace"]),
        "Champion": (3156, "Lasairiona", "the Path of Essence",
                     ["Longsword", "Rapier", "Mace", "Great Sword", "Great Mace"]),
        "Druid": (3174, "Daray", "the Path of Harmony", ["Arch Hammer", "Arch Longsword"]),  # export list
        "Eldritch": (3184, "Aodh", "the Path of Focus", ["Stave"]),
        "Enchanter": (3185, "Anwar", "the Path of Essence", ["Stave"]),
        "Hero": (3155, "Riofach", "the Path of Focus",
                 ["Longsword", "Rapier", "Mace", "Great Sword", "Great Mace", "Hooked Spear"]),
        "Mentalist": (3183, "Ena", "the Path of Harmony", ["Stave"]),
        "Ranger": (3158, "Mavelle", "the Path of Focus", ["Longsword", "Rapier", "Recurve Bow"]),
        "Valewalker": (3168, "Fuinhel", "the Path of Affinity", ["Scythe"]),
        "Warden": (3170, "Labhras", "the Path of Essence", ["Longsword", "Mace"]),
    },
}

EXPORT_LIST = {"Healer", "Shaman", "Hunter", "Druid"}

# Higher tiers (2026-12-20): the same weapons as each class's level-10 list, one tier up. Names in our ItemTemplate:
# 15 "Neophyte's X", 20 "X of the Tyro", 25 "X of the Adept" (each resolved to one Id_nb in the realm, or realm
# All for the Savage Greave, on the test world 2026-12-20). They match Codex's menus.csv herald_ids wherever the
# level-10 list followed the same source (checked by check_tiers below); Friar's level 20 "Stave" in the 2007 body
# is the Quarterstaff, as the link, the export and the other three tiers show.
TIER_ITEMS = {
    "Albion": {
        "Arch Mace": ("lv61163", "lv61178", "lv61193"), "Claymore": ("lv61154", "lv61169", "lv61184"),
        "Great Hammer": ("lv61155", "lv61170", "lv61185"), "Halberd": ("lv61157", "lv61172", "lv61187"),
        "Hammer": ("lv61151", "lv61166", "lv61181"), "Longbow": ("lv61275", "lv61276", "lv61277"),
        "Longsword": ("lv61150", "lv61165", "lv61180"), "Morning Star": ("lv61152", "lv61167", "lv61182"),
        "Pike": ("lv61156", "lv61171", "lv61186"), "Quarterstaff": ("lv61161", "lv61176", "lv61191"),
        "Rapier": ("lv61149", "lv61164", "lv61179"), "Spiked Hammer": ("lv61158", "lv61173", "lv61188"),
        "Stave": ("lv61162", "lv61177", "lv61192"), "War Pick": ("lv61153", "lv61168", "lv61183"),
    },
    "Midgard": {
        "Axe": ("lv61204", "lv61214", "lv61224"), "Sword": ("lv61205", "lv61215", "lv61225"),
        "Hammer": ("lv61206", "lv61216", "lv61226"), "Great Axe": ("lv61207", "lv61217", "lv61227"),
        "Great Sword": ("lv61208", "lv61218", "lv61228"), "Great Hammer": ("lv61209", "lv61219", "lv61229"),
        "Spear": ("lv61210", "lv61220", "lv61230"), "Arch Hammer": ("lv61211", "lv61221", "lv61231"),
        "Greave": ("lv61212", "lv61222", "lv61232"), "Stave": ("lv61213", "lv61223", "lv61233"),
        "Composite Bow": ("lv61279", "lv61280", "lv61281"), "Great Arch Hammer": ("lv63730", "lv63731", "lv63732"),
    },
    "Hibernia": {
        "Longsword": ("lv61244", "lv61254", "lv61264"), "Rapier": ("lv61245", "lv61255", "lv61265"),
        "Mace": ("lv61246", "lv61256", "lv61266"), "Great Sword": ("lv61248", "lv61258", "lv61268"),
        "Great Mace": ("lv61249", "lv61259", "lv61269"), "Hooked Spear": ("lv61250", "lv61260", "lv61270"),
        "Scythe": ("lv61251", "lv61261", "lv61271"), "Arch Hammer": ("lv61252", "lv61262", "lv61272"),
        "Stave": ("lv61253", "lv61263", "lv61273"), "Recurve Bow": ("lv61283", "lv61284", "lv61285"),
        "Arch Longsword": ("lv63735", "lv63736", "lv63737"),
    },
}
TIERS = (15, 20, 25)
TIERS_DATE = "2026-12-20"


def tier_edits(realm, cls, aid, trainer, rewards):
    """Levels 15, 20 and 25 as copies of the class's applied level-10 quest. Each copy waits for the tier below
    (QuestDependency "#<its ID>", filled in from the copied row), so the trainer offers one gift at a time and a
    player who arrives late collects the missed tiers in order; all four end at level 29 as on live."""
    name = f"{cls} Guild Gift"
    tag = cls.lower()
    edits = []
    for n, level in enumerate(TIERS):
        source = {"copy": "*", "where": {"Name": name, "StartName": trainer, "MinLevel": 10}, "expect": 1} \
            if level == 15 else {"copy": f"@{tag}{TIERS[n - 1]}"}
        why = f"Allakhazam cquest={aid} (patch 1.88 class guild gift, level-{level} tier; same weapons as level 10)"
        if cls in EXPORT_LIST:
            why += "; weapons from the 2019 Herald export (1.126), as at level 10"
        edits.append({
            "table": "DataQuest",
            **source,
            "set": {
                "MinLevel": level,
                "OptionalRewardItemTemplates": "1" + "|".join(TIER_ITEMS[realm][r][n] for r in rewards),
                "QuestDependency": "#{ID}",
            },
            "as": f"{tag}{level}",
            "why": why,
        })
    return edits


def check_tiers():
    """Every tier list against Codex's menus.csv (herald_ids) where the level-10 list used the same source."""
    import csv
    rel = Path("Research", "Sources", "Quest-Catalog-2026-11-08", "guild-gifts-2026-12-19", "menus.csv")
    # the research folder sits beside Source (local only, not in Git); find it from any checkout or worktree
    menus = next((p / rel for p in Path(__file__).resolve().parents if (p / rel).exists()), None)
    if menus is None:
        print("menus.csv not found; tier lists not compared")
        return
    rows = {(r["realm"], r["character_class"], int(r["gift_level"])): r
            for r in csv.DictReader(menus.open(encoding="utf-8-sig"))}
    differ = []
    for realm in QUESTS:
        for cls, (_, _, _, rewards) in QUESTS[realm].items():
            for n, level in enumerate(TIERS):
                ours = sorted(TIER_ITEMS[realm][r][n][2:] for r in rewards)
                theirs = sorted(rows[(realm, cls, level)]["herald_ids"].split())
                if ours != theirs:
                    differ.append(f"{realm} {cls} {level}: ours {ours} export {theirs}")
    print(f"tier lists vs export: {len(differ)} differ" + "".join("\n  " + d for d in differ))


def quest_edit(cls, aid, trainer, guild, rewards, items, region):
    name = f"{cls} Guild Gift"
    story = (f"<Player>, word of your deeds has reached us here. To thank you for your efforts, on behalf of "
             f"{guild}, I am authorized to give you a brand new weapon! You should take your time and peruse the "
             f"selection. When you make your decision, speak with me again and point out the weapon you want.")
    summary = (f"Speak again to {trainer} to select your new weapon. When offered the weapon of your choice, "
               f"choose the one that best matches your weapon specialization.")
    assert len(summary) <= 255 and len(story) <= 1000 and 1 <= len(rewards) <= 8
    why = f"Allakhazam cquest={aid} (patch 1.88 class guild gift, level-10 tier)"
    if cls in EXPORT_LIST:
        why += "; weapons from the 2019 Herald export (1.126), which differs from the 2007 page"
    return {
        "table": "DataQuest",
        "insert": {
            "Name": name,
            "StartType": 200,  # RewardQuest
            "StartName": trainer,
            "StartRegionID": region,
            "Description": summary,
            "SourceName": "",
            "SourceText": story,
            "StepType": "5",  # InteractFinish: talk to the trainer again, reward window
            "StepText": f"Speak again to {trainer} to select your new weapon.",
            "StepItemTemplates": "",
            "AdvanceText": "",
            "TargetName": f"{trainer};{region}",
            "TargetText": "",
            "CollectItemTemplate": "",
            "MaxCount": 1,
            "MinLevel": 10,
            "MaxLevel": 29,
            "RewardMoney": "0",
            "RewardXP": "0",
            "OptionalRewardItemTemplates": "1" + "|".join(items[r] for r in rewards),
            "FinalRewardItemTemplates": "",
            "FinishText": "May it serve you well.",
            "QuestDependency": "",
            "AllowedClasses": [cls],
        },
        "unless": {"Name": name, "StartName": trainer},
        "why": why,
    }


ABOUT = {
    "Albion": "Level-10 Guild Gift reward quests for the 14 Albion classes (live patch 1.88), pilot of DR-659 / board A23. "
              "Generated by make_guild_gift_edits.py",
    "Midgard": "Level-10 Guild Gift reward quests for 12 Midgard classes (live patch 1.88), DR-659 / board D8, "
               "same build as the Albion pilot. Generated by make_guild_gift_edits.py",
    "Hibernia": "Level-10 Guild Gift reward quests for 12 Hibernia classes (live patch 1.88), DR-659 / board D8, "
                "same build as the Albion pilot. Generated by make_guild_gift_edits.py",
}
TIER_ABOUT = ("Level 15, 20 and 25 Guild Gift reward quests for the {n} {realm} classes that have the level-10 gift "
              "(DR-659 / board D8): copies of the applied level-10 quest, one tier up (Neophyte's, of the Tyro, of "
              "the Adept), each waiting for the tier below. Needs the level-10 file applied first. Generated by "
              "make_guild_gift_edits.py")


def main():
    for realm, (tag, date, region) in REALMS.items():
        edits = [quest_edit(c, *QUESTS[realm][c], ITEMS[realm], region) for c in QUESTS[realm]]
        doc = {"about": ABOUT[realm], "issue": "DR-659", "edits": edits}
        out = Path(__file__).with_name(f"guild-gift-{tag}-{date}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"{out.name}: {len(edits)} quests")
    for realm, (tag, _, _) in REALMS.items():
        edits = [e for c, (aid, trainer, _, rewards) in QUESTS[realm].items()
                 for e in tier_edits(realm, c, aid, trainer, rewards)]
        doc = {"about": TIER_ABOUT.format(realm=realm, n=len(QUESTS[realm])), "issue": "DR-659", "edits": edits}
        out = Path(__file__).with_name(f"guild-gift-tiers-{tag}-{TIERS_DATE}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"{out.name}: {len(edits)} quests")
    check_tiers()


if __name__ == "__main__":
    main()
