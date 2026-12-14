"""Write guild-gift-alb-2026-12-14.edits.json: the level-10 '<Class> Guild Gift' reward quests (DR-659, board A23).

Live (patch 1.88, 2007-03-28): each class's primary trainer in the capital gives a weapon of the player's choice
every five levels from 10 to 29. This pilot builds the level-10 tier (the Novice's weapons) for the 14 Albion
classes as DataQuest RewardQuest rows (StartType 200):

  talk to the trainer -> offer window (story + the weapons) -> Accept -> talk again -> reward window -> pick one.

Source for every row: the Allakhazam quest pages (Wayback captures) held in
Research/Sources/Quest-Catalog-2026-11-08/sources/allakhazam-wayback-details.json (ids in QUESTS below):
trainer, guild, level 10-29, no XP or coin, story text and the 'lvl 10' reward list. The reward items and the
trainers already exist in the world (checked 2026-12-14 with dr edit cli sql / dr lookup).

Run: python make_guild_gift_edits.py   (rewrites the edits file next to this script)
"""
import json
from pathlib import Path

DATE = "2026-12-14"
REGION = {"Albion": 10}  # City of Camelot

# Novice's weapons (level-10 tier) by name -> Id_nb in our ItemTemplate (Albion rows).
ALB = {
    "Arch Mace": "lv61148", "Claymore": "lv61139", "Great Hammer": "lv61140", "Halberd": "lv61142",
    "Hammer": "lv61136", "Longbow": "lv61274", "Longsword": "lv61135", "Morning Star": "lv61137",
    "Pike": "lv61141", "Quarterstaff": "lv61146", "Rapier": "lv61134", "Spiked Hammer": "lv61143",
    "Stave": "lv61147", "War Pick": "lv61138",
}

# class: (Allakhazam id, trainer, guild as the story names it, reward names in the page's order)
QUESTS = {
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
}


def quest_edit(cls, aid, trainer, guild, rewards, items, region):
    name = f"{cls} Guild Gift"
    story = (f"<Player>, word of your deeds has reached us here. To thank you for your efforts, on behalf of "
             f"{guild}, I am authorized to give you a brand new weapon! You should take your time and peruse the "
             f"selection. When you make your decision, speak with me again and point out the weapon you want.")
    summary = (f"Speak again to {trainer} to select your new weapon. When offered the weapon of your choice, "
               f"choose the one that best matches your weapon specialization.")
    assert len(summary) <= 255 and len(story) <= 1000 and 1 <= len(rewards) <= 8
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
        "why": f"Allakhazam cquest={aid} (patch 1.88 class guild gift, level-10 tier)",
    }


def main():
    edits = [quest_edit(c, *QUESTS[c], ALB, REGION["Albion"]) for c in QUESTS]
    doc = {
        "about": "Level-10 Guild Gift reward quests for the 14 Albion classes (live patch 1.88), pilot of DR-659 / board A23. "
                 "Generated by make_guild_gift_edits.py",
        "issue": "DR-659",
        "edits": edits,
    }
    out = Path(__file__).with_name(f"guild-gift-alb-{DATE}.edits.json")
    out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{out.name}: {len(edits)} quests")


if __name__ == "__main__":
    main()
