"""Writes city-epic-amren-2026-12-20.edits.json: Albion city epics 1-5 for the Defenders of Albion (Sir Amren).

DR-659 / board D8. Patch 1.79 added the city epics: one chapter every five levels from 5 to 30 per guild path, a class
reward each time. This file builds the Defenders of Albion path's first five chapters (Armsman, Scout, Friar,
Theurgist; Albion Mauler on chapter 1) as plain DataQuest rows, from Codex's walkthroughs
(Research/Sources/Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/Albion.md, archive accounts 2723-2727)
and award table (test-findings/Rewards-194-2026-12-20/epic-steps.csv). The dialogue is ours, written from the
walkthrough steps; places come from the walkthrough coordinates (zone offset x 8192 added).

Not here: chapter 6 (General Vaul's Last Stand) needs an instance; the Albion Mauler belt and bracer (chapters 2-3)
are not in the world, so Maulers stop after chapter 1 for now; the trips through Guardian Jenna and the recall charms
are left to the player's own travel.

    python make_city_epic_amren_edits.py      (writes the edits file next to this script)
"""
import json
from pathlib import Path

DATE = "2026-12-20"
GIVER = "Sir Amren;10"
NIMUE = "Lady Nimue;1"

# class -> rewards for chapters 1..5 (Herald 1.126 ids, AllowedClasses already the class)
REWARDS = {
    "Armsman":   ["lv46991", "lv46992", "lv46993", "lv46994", "lv46995"],
    "Scout":     ["lv46959", "lv46960", "lv46961", "lv46962", "lv46963"],
    "Friar":     ["lv47007", "lv47008", "lv47009", "lv47010", "lv47011"],
    "Theurgist": ["lv47047", "lv47048", "lv47049", "lv47050", "lv47051"],
    "MaulerAlb": ["lv57879"],
}

# BMS = Black Mountains South (zone offset 59,53), IoG = Isle of Glass (60,60), Salisbury Plains (67,67)
STONE_BMS = (1, 503016, 468850)       # 19688,34674 north of Humberton
CHEST_BMS = (1, 487699, 439694)       # 4371,5518 ruined house west of Tepok's Mine
STONE_IOG = (51, 544762, 519050)      # 53242,27530 lake south of Caifelle
STONE_SALIS = (1, 589911, 579903, 2096)   # 41047,31039 northeast of Stonehenge
HILL_IOG = (51, 497300, 512426, 3390)     # 5780,20906 hill of dead trees
DRAKORAN_TEMPLATE = 999666659            # free; 659 for DR-659


def search(step, text, point, radius=500, seconds=5):
    region, x, y = point
    return f"SEARCH;{step};{text};{region};{x};{y};{radius};{seconds}"


def step(kind, target, journal, said="", item="", collect="", advance=""):
    return {"type": kind, "target": target, "journal": journal, "said": said, "item": item, "collect": collect,
            "advance": advance}


KILL, DELIVER, INTERACT, FINISH, WHISPER, SEARCH = 0, 2, 4, 5, 6, 8

CHAPTERS = [
    {
        "name": "Stones of Power", "min": 5, "xp": 704, "keyword": "stones", "after": "",
        "offer": "<Player>, the Defenders of Albion have need of a willing hand. Something is stirring among the old [stones] of our land.",
        "accept": "Lady Nimue sends word that someone has been tampering with the standing stones. Go to her at the pond north of Nob's stable in Camelot Hills and hear what she knows.",
        "searches": [search(3, "You run your hands over the weathered carvings of the stone.", STONE_BMS)],
        "steps": [
            step(INTERACT, NIMUE, "Speak with Lady Nimue at the pond north of Nob's stable in Camelot Hills.",
                 "Sir Amren sent you? Good. Someone has been reading the carvings on the old stones near Humberton. Captain Ryder keeps watch there. Find him by the bind stone and whisper the word power, so he knows I sent you."),
            step(WHISPER, "Captain Ryder;1", "Find Captain Ryder near the Humberton bind stone in Black Mountains South and /whisper power to him.",
                 "Power, is it? Then Nimue's worry has reached Camelot. A robed stranger was seen at the standing stone north of here, before the farm. Go there and /search the stone.",
                 advance="power"),
            step(SEARCH, "", "Go north of Humberton to the standing stone before the farm and /search it.",
                 "Fresh carvings glow under the moss. A druid seeker steps out from behind the stone!"),
            step(KILL, "druid seeker;1", "Defeat the druid seeker at the standing stone north of Humberton.",
                 "The druid seeker falls. Report what you found to Sir Amren in Camelot."),
            step(FINISH, GIVER, "Return to Sir Amren in Camelot."),
        ],
        "finish": "Druids reading the old stones. This is worse than we feared. You have served the Defenders well, <Player>. Take this as a sign of our thanks.",
    },
    {
        "name": "Island Holiday", "min": 10, "xp": 61440, "keyword": "island", "after": "Stones of Power",
        "offer": "The druid you met was not alone, <Player>. More have been seen across the water, on the [island] they call the Isle of Glass.",
        "accept": "Take the portal at Cotswold to Gothwaite Harbor and travel on to Caifelle. A standing stone sits by the lake south of the town. Search it and see who comes. They may well fight.",
        "searches": [search(1, "You brush the moss from the standing stone.", STONE_IOG)],
        "steps": [
            step(SEARCH, "", "Travel to Caifelle on the Isle of Glass and /search the standing stone by the lake south of the town.",
                 "As you touch the stone, a druid seeker rises from the reeds to stop you!"),
            step(KILL, "druid seeker;51", "Defeat the druid seeker by the lake south of Caifelle.",
                 "Another druid seeker slain. Sir Amren will want to hear of this."),
            step(FINISH, GIVER, "Return to Sir Amren in Camelot."),
        ],
        "finish": "Two stones and two druids. They are looking for something, <Player>. Keep this, and keep your eyes open.",
    },
    {
        "name": "Defensive Measures", "min": 15, "xp": 409600, "keyword": "measures", "after": "Island Holiday",
        "offer": "The druids grow bold, <Player>. General Vaul must look to our defenses. Will you carry my orders for these defensive [measures]?",
        "accept": "Take these orders to General Vaul. He keeps the guard tower east of Tepok's Mine, near the northern edge of Black Mountains South.",
        "searches": [search(2, "You pry at the lid of an old wooden chest.", CHEST_BMS, radius=400)],
        "steps": [
            step(DELIVER, "General Vaul;1", "Deliver the orders to General Vaul in the guard tower east of Tepok's Mine.",
                 "Orders from Camelot. They want me to watch the ley lines, but my map of them was lost when goblins raided a house west of here, outside the mine. Search the old chest in that ruined house and bring the map back. Mind the goblins.",
                 item="dr_epic_vaul_orders", collect="dr_epic_vaul_orders"),
            step(SEARCH, "", "Search the wooden chest in the ruined house west of Tepok's Mine for General Vaul's Ley Line Map. Goblins camp nearby.",
                 "Under the rags in the chest you find a folded map of the ley lines.", item="dr_epic_ley_line_map"),
            step(DELIVER, "General Vaul;1", "Bring the Ley Line Map to General Vaul in his tower.",
                 "Good work. With this I can see where the druids will strike. Tell Sir Amren the tower is ready.",
                 collect="dr_epic_ley_line_map"),
            step(FINISH, GIVER, "Return to Sir Amren in Camelot."),
        ],
        "finish": "Vaul has his map, and Albion is safer for it. Take this, <Player>. You have earned it.",
    },
    {
        "name": "A Friend in Need", "min": 20, "xp": 1966080, "keyword": "friend", "after": "Defensive Measures",
        "offer": "Someone has tried to take Lady Nimue's life, <Player>. She is a [friend] of the Defenders, and we must learn who did this.",
        "accept": "Go to Lady Nimue at her pond in Camelot Hills. She will tell you where to look.",
        "searches": [],
        "steps": [
            step(INTERACT, NIMUE, "Speak with Lady Nimue at her pond in Camelot Hills.",
                 "It was druids, I am certain of it. Northeast of the great circle on Salisbury Plains stands a lone stone where three of their disenchanters gather. Strike one and the others will join. Bring me whatever they carry."),
            step(KILL, "druid disenchanter;1", "Defeat the first of the three druid disenchanters at the lone stone northeast of Stonehenge on Salisbury Plains.",
                 "One disenchanter falls. Two remain."),
            step(KILL, "druid disenchanter;1", "Defeat the second druid disenchanter at the lone stone.",
                 "Only one disenchanter remains."),
            step(KILL, "druid disenchanter;1", "Defeat the last druid disenchanter at the lone stone.",
                 "The last disenchanter falls, and a sealed letter slips from its robes.", item="dr_epic_druids_letter"),
            step(DELIVER, NIMUE, "Bring the Druid's Letter to Lady Nimue at her pond.",
                 "They mean to wake a menhir and turn it against Camelot. Tell Sir Amren at once.",
                 collect="dr_epic_druids_letter"),
            step(FINISH, GIVER, "Return to Sir Amren in Camelot."),
        ],
        "finish": "A menhir turned against us. Thank you for standing by Nimue, <Player>. Wear this with pride.",
    },
    {
        "name": "Menhir Menace", "min": 25, "xp": 5779914, "keyword": "menhir", "after": "A Friend in Need",
        "offer": "The druids have found a second [menhir], <Player>, and Vaul's scouts say they are working it already. Lady Nimue knows more.",
        "accept": "Go to Lady Nimue. She has a letter for a friend of ours on the Isle of Glass.",
        "searches": [],
        "steps": [
            step(INTERACT, NIMUE, "Speak with Lady Nimue at her pond in Camelot Hills.",
                 "Take this letter to Laeryn, a druid who still keeps faith with Albion. He lives on the hill east of Anniogel on the Isle of Glass.",
                 item="dr_epic_nimues_letter"),
            step(DELIVER, "Laeryn;51", "Deliver Lady Nimue's letter to Laeryn on the hill east of Anniogel, Isle of Glass.",
                 "Nimue writes that the menhir must be silenced. Drakoran disenchanters are working it on the hill of dead trees, west past the forts and the palisade. There are three of them, and all three must die or the menhir will wake.",
                 collect="dr_epic_nimues_letter"),
            step(KILL, "drakoran disenchanter;51", "Defeat the first of the three drakoran disenchanters on the hill of dead trees, west past the forts and palisade.",
                 "One disenchanter falls. Two remain."),
            step(KILL, "drakoran disenchanter;51", "Defeat the second drakoran disenchanter on the hill of dead trees.",
                 "Only one disenchanter remains."),
            step(KILL, "drakoran disenchanter;51", "Defeat the last drakoran disenchanter on the hill of dead trees.",
                 "With the last disenchanter dead, the menhir falls silent."),
            step(INTERACT, NIMUE, "Return to Lady Nimue and tell her the menhir is silent.",
                 "Then Albion can breathe again, for now. Sir Amren is waiting for you."),
            step(FINISH, GIVER, "Return to Sir Amren in Camelot."),
        ],
        "finish": "Two menhirs silenced. Vaul's name keeps coming up in all this, and I do not like it. For now, take this ring, <Player>.",
    },
]

ITEMS = [
    ("dr_epic_vaul_orders", "cq_arawnite_orders", "Orders for General Vaul"),
    ("dr_epic_ley_line_map", "cq_citadel_map", "Ley Line Map"),
    ("dr_epic_druids_letter", "cq_aegan_s_letter", "Druid's Letter"),
    ("dr_epic_nimues_letter", "cq_aegan_s_letter", "Lady Nimue's Letter"),
]


def pipes(values):
    return "|".join(values)


def quest_row(ch, cls, reward, giver="Sir Amren", region=10):
    steps = ch["steps"]
    n = len(steps)
    source_texts = [ch["accept"]] + [""] * (n - 1)
    target_texts = [s["said"] for s in steps]
    journals = [s["journal"] for s in steps]
    for i, s in enumerate(steps[:-1]):
        # DataQuest says nothing when a whisper step advances (OnPlayerWhisper); the new step's SourceText is said
        # by the NPC that advanced it, so a whisper's answer goes there.
        if s["type"] == WHISPER:
            source_texts[i + 1], target_texts[i] = s["said"], ""
        # a search step advances with no NPC to speak (QuestCommandCompleted), so what it finds opens the next
        # journal step instead
        if s["type"] == SEARCH:
            journals[i + 1], target_texts[i] = s["said"] + " " + journals[i + 1], ""
    return {
        "Name": ch["name"],
        "StartType": 0,
        "StartName": giver,
        "StartRegionID": region,
        "AcceptText": ch["keyword"],
        "Description": ch["offer"],
        "SourceName": pipes(ch["searches"]),
        "SourceText": pipes(source_texts),
        "StepType": pipes(str(s["type"]) for s in steps),
        "StepText": pipes(journals),
        "StepItemTemplates": pipes(s["item"] for s in steps),
        "AdvanceText": pipes(s["advance"] for s in steps),
        "TargetName": pipes(s["target"] for s in steps),
        "TargetText": pipes(target_texts),
        "CollectItemTemplate": pipes(s["collect"] for s in steps),
        "MaxCount": 1,
        "MinLevel": ch["min"],
        "MaxLevel": 50,
        "RewardMoney": pipes(["0"] * n),
        "RewardXP": pipes(["0"] * (n - 1) + [str(ch["xp"])]),
        "OptionalRewardItemTemplates": "",
        "FinalRewardItemTemplates": reward,
        "FinishText": ch["finish"],
        "QuestDependency": ch["after"],
        "AllowedClasses": [cls],
    }


def edits():
    out = []
    for item_id, like, name in ITEMS:
        out.append({"recipe": "item", "id": item_id, "like": like, "name": name})
    # druid seekers (chapters 1 and 2): plain mobs that attack whoever comes to their stone
    for region, x, y, z, level, why in [(1, 503166, 468950, 2418, 6, "Stones of Power step 4, beside the stone north of Humberton"),
                                        (51, 544862, 519150, 3160, 11, "Island Holiday step 2, by the lake south of Caifelle")]:
        out.append({"recipe": "spawn", "like": "druid seer", "name": "druid seeker", "level": level,
                    "at": [region, x, y, z, 0],
                    "set": {"NPCTemplateID": -1, "Model": 263, "Size": 52, "AggroLevel": 100, "AggroRange": 400,
                            "RespawnInterval": 60}})
    # three druid disenchanters at the lone stone (chapter 4): the one Druid Disenchanter template, level 20
    out.append({"recipe": "spawn", "like": "Druid Disenchanter", "name": "druid disenchanter",
                "at": [STONE_SALIS[0], STONE_SALIS[1] + 150, STONE_SALIS[2] + 150, STONE_SALIS[3], 0],
                "count": 3, "spread": 250, "set": {"RespawnInterval": 60}})
    # drakoran disenchanters (chapter 5): the drakoran mage template, renamed and raised to 26
    out.append({"table": "NpcTemplate", "copy": "*", "where": {"TemplateId": 60160091}, "expect": 1,
                "set": {"TemplateId": DRAKORAN_TEMPLATE, "Name": "drakoran disenchanter", "Level": "26"},
                "why": "drakoran mage spells and looks for the Menhir Menace casters (template id tagged with the issue number)"})
    out.append({"recipe": "spawn", "template": DRAKORAN_TEMPLATE, "at": [HILL_IOG[0], HILL_IOG[1] - 200, HILL_IOG[2], HILL_IOG[3], 0],
                "count": 3, "spread": 250, "set": {"RespawnInterval": 60}})
    for i, ch in enumerate(CHAPTERS):
        for cls, rewards in REWARDS.items():
            if i >= len(rewards):
                continue
            out.append({"table": "DataQuest", "insert": quest_row(ch, cls, rewards[i]),
                        "unless": {"Name": ch["name"], "StartName": "Sir Amren", "AllowedClasses": [cls]},
                        "why": f"{ch['name']} (city epic {i + 1}, level {ch['min']}) for {cls}: reward {rewards[i]}"})
    return out


def main():
    doc = {
        "about": "Albion city epics 1-5 on the Defenders of Albion path (Sir Amren, Camelot): Stones of Power, Island Holiday, "
                 "Defensive Measures, A Friend in Need, Menhir Menace for Armsman, Scout, Friar and Theurgist (Albion Mauler: "
                 "chapter 1, its later rewards are not in the world). Four quest items, two druid seekers, three druid "
                 "disenchanters, three drakoran disenchanters. Chapter 6 needs an instance and is not here. DR-659 / D8.",
        "issue": "DR-659",
        "edits": edits(),
    }
    out = Path(__file__).with_name(f"city-epic-amren-{DATE}.edits.json")
    out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(out, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
