"""Writes city-epic-myron-2026-12-20.edits.json: Albion city epics 1-5 on the Academy path (Myron, Master Narudos) for
Wizard, Sorcerer and Minstrel.

DR-659 / board D8, the third of Albion's four guild paths, from Codex's walkthroughs (Research/Sources/
Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/Albion.md, accounts 2636-2640): Pledge to the Academy, The
Ring, Imperiled Wizard, Help from Beyond, The Web and the Weaver. The dialogue is ours.

The world already has this path's people under their own spellings: Myron Troilus upstairs in Prydwen Keep (the
walkthroughs' Myron, after the 1.112 move), Laius at the campfire south-east of Prydwen Bridge (the walkthroughs'
Lauis) and Laius' Spirit north of the Fallen Tower on Salisbury Plains. New: Master Narudos in the Academy by the
Wizard trainers, the zombie Ruug at Prydwen Ossuary, two of Ardrya's zombies by Laius's campfire (not aggressive, so
The Ring's level 10 players are left alone), a tomb raider commander, three of Ardrya's channelers. The counterspell is
a /search at the ritual's centre (plain DataQuest has no /use step). Chapter 6 (Into the Spider's Lair) needs an
instance and is not here.

    python make_city_epic_myron_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, quest_row, search, step

DATE = "2026-12-20"
MYRON, NARUDOS = ("Myron Troilus", 1), ("Master Narudos", 10)
LAIUS, SPIRIT = "Laius;1", "Laius' Spirit;1"

REWARDS = {
    "Wizard":   ["lv46935", "lv46936", "lv46937", "lv46938", "lv46939"],
    "Sorcerer": ["lv46951", "lv46952", "lv46953", "lv46954", "lv46955"],
    "Minstrel": ["lv46999", "lv47000", "lv47001", "lv47002", "lv47003"],
}

RITUAL = (1, 557775, 606225)                # Salisbury Plains 8911,57361, south of the south-west guard tower

CHAPTERS = [
    {
        "giver": MYRON, "name": "Pledge to the Academy", "min": 5, "xp": 12800, "keyword": "pledge", "after": "",
        "offer": "<Player>, the Academy takes only those who prove themselves. Will you make your [pledge]?",
        "accept": "Then prove it. A dead thing called Ruug walks outside the Prydwen Ossuary wall, wearing a signet ring that belongs to the Academy. Bring it to me.",
        "searches": [],
        "steps": [
            step(KILL, "Ruug;1", "Defeat the zombie Ruug just outside the Prydwen Ossuary wall and take the signet ring.",
                 "Ruug falls, and the signet ring slides off his finger.", item="dr_epic_ruug_signet"),
            step(DELIVER, "Myron Troilus;1", "Bring the signet ring to Myron Troilus upstairs in Prydwen Keep.",
                 "The Academy's seal, on a zombie's hand. Speak with me again.", collect="dr_epic_ruug_signet"),
            step(FINISH, "Myron Troilus;1", "Speak with Myron Troilus again."),
        ],
        "finish": "Your pledge is accepted, <Player>. Wear this, and come back to me when you have grown.",
    },
    {
        "giver": MYRON, "name": "The Ring", "min": 10, "xp": 61440, "keyword": "ring", "after": "Pledge to the Academy",
        "offer": "That signet ring troubles me, <Player>. A wizard named Laius may know how it came to Ruug. Will you take him the [ring]?",
        "accept": "Take the signet to Laius. He camps by the river south-east of Prydwen Bridge.",
        "searches": [],
        "steps": [
            step(DELIVER, LAIUS, "Take the signet ring to Laius at his campfire south-east of Prydwen Bridge.",
                 "My old ring! To read what was done to it I need dust from a boulderling. They roam the hills north-west of the bridge.",
                 item="dr_epic_ruug_signet", collect="dr_epic_ruug_signet"),
            step(KILL, "boulderling;1", "Gather dust from a boulderling in the hills north-west of Prydwen Bridge.",
                 "The boulderling crumbles, leaving a handful of glittering dust.", item="dr_epic_boulderling_dust"),
            step(DELIVER, LAIUS, "Bring the boulderling dust to Laius.",
                 "The dust shows it plainly: a sorceress bound Ruug, and she wanted the Academy to know it. Speak with me again.",
                 collect="dr_epic_boulderling_dust"),
            step(FINISH, LAIUS, "Speak with Laius again."),
        ],
        "finish": "Take this for your help, <Player>. Tell the Academy someone is hunting its wizards.",
    },
    {
        "giver": NARUDOS, "name": "Imperiled Wizard", "min": 15, "xp": 409600, "keyword": "imperiled", "after": "The Ring",
        "offer": "<Player>, Laius has sent word that he is in danger. One of our wizards [imperiled], and I cannot leave the Academy. Will you go?",
        "accept": "Laius camps by the river south-east of Prydwen Bridge. Find him and bring back his journal.",
        "searches": [],
        "steps": [
            step(INTERACT, LAIUS, "Find Laius at his campfire south-east of Prydwen Bridge.",
                 "Narudos sent you? Take my journal, quickly. She has sent her dead after me. There! Stop them!",
                 item="dr_epic_laius_journal"),
            step(KILL, "Ardrya's zombie;1", "Destroy the zombies sent against Laius.", "One zombie falls. Another shambles out of the river."),
            step(KILL, "Ardrya's zombie;1", "Destroy the last zombie sent against Laius.", "The last zombie falls. Laius is pale and shaking. Take his journal to Master Narudos."),
            step(DELIVER, "Master Narudos;10", "Bring Laius's journal to Master Narudos in the Academy.",
                 "A sorceress, raising the dead against the Academy. Speak with me again.", collect="dr_epic_laius_journal"),
            step(FINISH, "Master Narudos;10", "Speak with Master Narudos again."),
        ],
        "finish": "You may well have saved Laius's life, <Player>. The Academy thanks you.",
    },
    {
        "giver": NARUDOS, "name": "Help from Beyond", "min": 20, "xp": 1966080, "keyword": "beyond", "after": "Imperiled Wizard",
        "offer": "Laius did not survive the sorceress's next attack, <Player>, but his spirit lingers on Salisbury Plains. He may help us yet, from [beyond].",
        "accept": "Find Laius' Spirit on the west bank north of the Fallen Tower on Salisbury Plains. Bring a friend or two.",
        "searches": [],
        "steps": [
            step(INTERACT, SPIRIT, "Find Laius' Spirit north of the Fallen Tower on Salisbury Plains.",
                 "I cannot rest while the tomb raiders who sold me to her live. Their commander hides in a small hut to the south. End him."),
            step(KILL, "tomb raider commander;1", "Defeat the tomb raider commander in his hut south of the Fallen Tower.",
                 "The commander falls. Return to Laius' Spirit."),
            step(INTERACT, SPIRIT, "Return to Laius' Spirit.",
                 "It is done, and I remember now. Her name is Ardrya. Tell Narudos."),
            step(FINISH, "Master Narudos;10", "Bring Ardrya's name to Master Narudos in the Academy."),
        ],
        "finish": "Ardrya. At last we know whom we fight, <Player>. Take this, with the Academy's gratitude.",
    },
    {
        "giver": NARUDOS, "name": "The Web and the Weaver", "min": 25, "xp": 5779914, "keyword": "weaver", "after": "Help from Beyond",
        "offer": "Ardrya is weaving a ritual on Salisbury Plains, <Player>. We must cut her web before we face the [weaver].",
        "accept": "Her channelers work south of the south-west guard tower on Salisbury Plains. Kill every one of them, then stand at the centre of the ritual and /search for its heart to break it.",
        "searches": [search(4, "You feel the threads of Ardrya's ritual.", RITUAL, radius=500)],
        "steps": [
            step(KILL, "Ardrya's channeler;1", "Kill Ardrya's channelers south of the south-west guard tower on Salisbury Plains.", "One channeler falls. Two remain."),
            step(KILL, "Ardrya's channeler;1", "Kill Ardrya's channelers south of the south-west guard tower on Salisbury Plains.", "Only one channeler remains."),
            step(KILL, "Ardrya's channeler;1", "Kill the last of Ardrya's channelers.", "The last channeler falls."),
            step(SEARCH, "", "Stand at the centre of the ritual and /search for its heart to break it.",
                 "The ritual's threads snap one by one. Ardrya's web is broken."),
            step(FINISH, "Master Narudos;10", "Return to Master Narudos in the Academy."),
        ],
        "finish": "Her web is broken, <Player>. Next we go after the weaver herself. Until then, take this ring.",
    },
]

ITEMS = [
    ("dr_epic_ruug_signet", "cq_ebony_fellwood_heart", "Academy Signet Ring"),
    ("dr_epic_boulderling_dust", "cq_ebony_fellwood_heart", "Boulderling Dust"),
    ("dr_epic_laius_journal", "cq_ajniollia_s_scrolls", "Laius's Journal"),
]


def edits():
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in ITEMS]
    out.append({"recipe": "spawn", "like": "Master Grundelth", "name": "Master Narudos", "at": [10, 33705, 31166, 7967, 0],
                "set": {"NPCTemplateID": -1, "Level": 60, "Flags": 16, "Guild": "Academy"}})
    for like, name, level, at, extra in [
        ("putrid zombie", "Ruug", 6, [1, 567113, 528041, 2175, 0], {"AggroLevel": 100, "AggroRange": 400}),
        ("putrid zombie", "Ardrya's zombie", 16, [1, 595600, 545300, 2622, 0], {"AggroLevel": 0}),
        ("putrid zombie", "Ardrya's zombie", 16, [1, 596050, 545300, 2622, 0], {"AggroLevel": 0}),
        ("tomb raider", "tomb raider commander", 22, [1, 593566, 606668, 2248, 0], {"AggroLevel": 100, "AggroRange": 400}),
    ]:
        out.append({"recipe": "spawn", "like": like, "name": name, "level": level, "at": at,
                    "set": dict({"NPCTemplateID": -1, "RespawnInterval": 60}, **extra)})
    for x, y in [(557575, 606225), (557975, 606225), (557775, 606475)]:
        out.append({"recipe": "spawn", "like": "tomb raider", "name": "Ardrya's channeler", "level": 26, "at": [1, x, y, 2100, 0],
                    "set": {"NPCTemplateID": -1, "AggroLevel": 100, "AggroRange": 400, "RespawnInterval": 60}})
    for i, ch in enumerate(CHAPTERS):
        giver, region = ch["giver"]
        for cls, rewards in REWARDS.items():
            out.append({"table": "DataQuest", "insert": quest_row(ch, cls, rewards[i], giver, region),
                        "unless": {"Name": ch["name"], "StartName": giver, "AllowedClasses": [cls]},
                        "why": f"{ch['name']} (city epic {i + 1}, level {ch['min']}) for {cls}: reward {rewards[i]}"})
    return out


def main():
    doc = {
        "about": "Albion city epics 1-5 on the Academy path: Pledge to the Academy and The Ring (Myron Troilus), Imperiled "
                 "Wizard, Help from Beyond and The Web and the Weaver (Master Narudos) for Wizard, Sorcerer and Minstrel. "
                 "Master Narudos placed in the Academy; Ruug, two of Ardrya's zombies, a tomb raider commander and three of "
                 "Ardrya's channelers added; three quest items. Chapter 6 needs an instance and is not here. DR-659 / D8.",
        "issue": "DR-659",
        "edits": edits(),
    }
    out = Path(__file__).with_name(f"city-epic-myron-{DATE}.edits.json")
    out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(out, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
