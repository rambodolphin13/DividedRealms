"""Writes city-epic-kustan-2026-12-20.edits.json: Albion city epics 1-5 on the church path (Bishop Kustan and the
Arawnite Envoy) for Paladin, Cleric, Necromancer, Heretic and Reaver.

DR-659 / board D8, the last of Albion's four guild paths, from Codex's walkthroughs (Research/Sources/
Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/Albion.md, accounts 2903-2909): Fragile Alliance (two
openings), Trouble at the Abbey, The Search at Snowdonia, Lost Souls, Finding the Way. The dialogue is ours.

Patch 1.87: Heretics, Necromancers and Reavers start chapters 1 and 2 with the Arawnite Envoy (chapter 1 is their own
opening, account 2906); Paladins and Clerics start both with Bishop Kustan (account 2903). Patch 1.82: chapter 3 on
goes back to Bishop Kustan for everyone. Both openings are named Fragile Alliance, so chapter 2's name dependency holds
for either.

The world has Scryer Alice, Brother Don, Odaro Hengist and Heretic Elam where the walkthroughs put them. New: Bishop
Kustan in Camelot's church and the Arawnite Envoy by the North Gate (Camelot zone offset 1,1), Loteth behind the
Prydwen graveyard, the Inconnu Ghost east of Prydwen Keep, the Wandering Bandit west of Vetusta Abbey, Kohr'Mos at
West Downs, three rogue spirits east of the stone circle, Nohra'gar in Prios. Brother Don's /say relics is a whisper
(no say step in plain DataQuest); the Soultracker Charm's visions are left to the journal. Chapter 6 (Closing the
Way) needs an instance and is not here.

    python make_city_epic_kustan_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, WHISPER, quest_row, step

DATE = "2026-12-20"
KUSTAN, ENVOY = ("Bishop Kustan", 10), ("Arawnite Envoy", 10)
K, E = "Bishop Kustan;10", "Arawnite Envoy;10"
CHURCH = ["Paladin", "Cleric"]
ARAWN = ["Necromancer", "Heretic", "Reaver"]

REWARDS = {
    "Paladin":     ["lv46975", "lv46976", "lv46977", "lv46978", "lv46979"],
    "Cleric":      ["lv47015", "lv47016", "lv47017", "lv47018", "lv47019"],
    "Necromancer": ["lv47031", "lv47032", "lv47033", "lv47034", "lv47035"],
    "Heretic":     ["lv47039", "lv47040", "lv47041", "lv47042", "lv47043"],
    "Reaver":      ["lv47023", "lv47024", "lv47025", "lv47026", "lv47027"],
}

ALLIANCE_CHURCH = {
    "giver": KUSTAN, "name": "Fragile Alliance", "min": 5, "xp": 5120, "keyword": "alliance", "after": "",
    "offer": "<Player>, the Church has made an uneasy [alliance] with the followers of Arawn. Someone must keep it from breaking.",
    "accept": "Find the Arawnite Envoy near the North Gate, by the Catacombs entrance, and offer her the Church's help.",
    "searches": [],
    "steps": [
        step(INTERACT, E, "Find the Arawnite Envoy near Camelot's North Gate.",
             "The Church sends help? How novel. A dead thing named Loteth lurks behind the graveyard near Prydwen Keep. It carries a skull that belongs to us. Bring it here."),
        step(KILL, "Loteth;1", "Defeat Loteth behind the graveyard near Prydwen Keep and take the skull.",
             "Loteth falls, and the skull rolls free.", item="dr_epic_loteth_skull"),
        step(DELIVER, E, "Bring the skull to the Arawnite Envoy near the North Gate.",
             "You kept your word. Tell your bishop the alliance holds, for now.", collect="dr_epic_loteth_skull"),
        step(FINISH, K, "Tell Bishop Kustan that you helped the Envoy."),
    ],
    "finish": "The alliance holds, then. Well done, <Player>. Take this with the Church's blessing.",
}
ALLIANCE_ARAWN = {
    "giver": ENVOY, "name": "Fragile Alliance", "min": 5, "xp": 5120, "keyword": "alliance", "after": "",
    "offer": "<Player>, Arawn's servants and the Church of Albion share an uneasy [alliance]. Prove to both of us that you can be trusted.",
    "accept": "Scryer Alice sits behind the bind stone in Prydwen Keep. She has seen a soul bound where it should not be.",
    "searches": [],
    "steps": [
        step(INTERACT, "Scryer Alice;1", "Find Scryer Alice behind the bind stone in Prydwen Keep.",
             "The Envoy sent you. East of the keep, at its base, an Inconnu ghost is chained to this world. Free it."),
        step(KILL, "Inconnu Ghost;1", "Free the Inconnu Ghost east of Prydwen Keep by defeating it.",
             "The ghost fades with a sigh. Return to the Arawnite Envoy."),
        step(FINISH, E, "Return to the Arawnite Envoy near Camelot's North Gate."),
    ],
    "finish": "One soul freed, and freed properly. Arawn notices such things, <Player>. Take this.",
}


def abbey(giver):
    return {
        "giver": giver, "name": "Trouble at the Abbey", "min": 10, "xp": 61440, "keyword": "abbey", "after": "Fragile Alliance",
        "offer": "Holy relics have gone missing from Vetusta Abbey, <Player>. There is trouble at the [abbey], and the alliance needs it settled.",
        "accept": "Go to Vetusta Abbey in Black Mountains South. In the main building, whisper relics to Brother Don.",
        "searches": [],
        "steps": [
            step(WHISPER, "Brother Don;1", "Find Brother Don in the main building of Vetusta Abbey and /whisper relics to him.",
                 "The relics, yes. A bandit wanders the valley west of the abbey; he was seen with one of our scrolls. Take it back, and bring it to Bishop Kustan in Camelot.",
                 advance="relics"),
            step(KILL, "Wandering Bandit;1", "Search the north-west corner of the valley west of Vetusta Abbey for the wandering bandit and take the scroll.",
                 "The bandit falls, and a rolled scroll drops from his pack.", item="dr_epic_abbey_scroll"),
            step(DELIVER, K, "Bring the abbey's scroll to Bishop Kustan in Camelot's church.",
                 "This is a list of relics, and some were not stolen but sold. Speak with me again.", collect="dr_epic_abbey_scroll"),
            step(FINISH, K, "Speak with Bishop Kustan again."),
        ],
        "finish": "Knowledge, <Player>, is worth more than any relic. Take this.",
    }


LATER = [
    {
        "giver": KUSTAN, "name": "The Search at Snowdonia", "min": 15, "xp": 409600, "keyword": "Snowdonia", "after": "Trouble at the Abbey",
        "offer": "The relic list points north, <Player>, to Snowdonia Station. Will you lead the search at [Snowdonia]?",
        "accept": "Go upstairs at Snowdonia Station in Black Mountains North and ask Odaro Hengist about the missing relics.",
        "searches": [],
        "steps": [
            step(INTERACT, "Odaro Hengist;1", "Find Odaro Hengist upstairs at Snowdonia Station and ask about the relics.",
                 "Relics? A robed man has been buying them, a heretic named Elam. He camps in the forest to the east and calls up the dead to guard him."),
            step(KILL, "Heretic Elam;1", "Hunt Heretic Elam in the forest east of Snowdonia Station and take his report.",
                 "Elam falls and his ghosts fade with him. You take his report.", item="dr_epic_elam_report"),
            step(DELIVER, K, "Bring Heretic Elam's report to Bishop Kustan.",
                 "Elam was buying relics for someone in the Deadlands. Speak with me again.", collect="dr_epic_elam_report"),
            step(FINISH, K, "Speak with Bishop Kustan again."),
        ],
        "finish": "We are getting closer, <Player>. Take this for your trouble.",
    },
    {
        "giver": KUSTAN, "name": "Lost Souls", "min": 20, "xp": 1966080, "keyword": "lost souls", "after": "The Search at Snowdonia",
        "offer": "Souls are going missing from the Deadlands, <Player>. Arawn's people say they are being herded. Will you look for these [lost souls]?",
        "accept": "Kohr'Mos waits at West Downs on Salisbury Plains. He has a charm that can follow the lost.",
        "searches": [],
        "steps": [
            step(INTERACT, "Kohr'Mos;1", "Find Kohr'Mos at West Downs on Salisbury Plains.",
                 "Kustan's messenger. The charm pulls south-east, past the stone ring and a copse, to a hill where three rogue spirits wait. Make them talk, even if you must break them first."),
            step(KILL, "rogue spirit;1", "Follow the charm's pull east of the stone circle and subdue the rogue spirits.", "One rogue spirit breaks apart. Two remain."),
            step(KILL, "rogue spirit;1", "Subdue the rogue spirits.", "Only one rogue spirit remains."),
            step(KILL, "rogue spirit;1", "Subdue the last rogue spirit.", "The last spirit wails a name as it fades: the soul shepherd."),
            step(INTERACT, "Kohr'Mos;1", "Tell Kohr'Mos what the spirits said.",
                 "A soul shepherd. Someone is herding them through a way that should not exist. Tell Kustan."),
            step(FINISH, K, "Report to Bishop Kustan in Camelot's church."),
        ],
        "finish": "A shepherd of souls, and a way between worlds. Wear this, <Player>.",
    },
    {
        "giver": KUSTAN, "name": "Finding the Way", "min": 25, "xp": 5779914, "keyword": "way", "after": "Lost Souls",
        "offer": "If souls are being herded through a portal, <Player>, someone has written how. Help me find the [way].",
        "accept": "Go by the Isle of Glass to Avalon Isle and the abandoned town of Prios near the Haunted Appletrees. A scholar of portals, Nohra'gar, hides there with a tome.",
        "searches": [],
        "steps": [
            step(KILL, "Nohra'gar;51", "Find Nohra'gar in the far house of Prios on Avalon Isle and take his tome.",
                 "Nohra'gar falls, and his tome of portals is yours.", item="dr_epic_nohragar_tome"),
            step(DELIVER, K, "Bring Nohra'gar's tome to Bishop Kustan in Camelot.",
                 "Ansgar. The tome names him. Speak with me again.", collect="dr_epic_nohragar_tome"),
            step(FINISH, K, "Speak with Bishop Kustan again."),
        ],
        "finish": "Now we know the way and the man who opened it, <Player>. Take this ring.",
    },
]

ITEMS = [
    ("dr_epic_loteth_skull", "cq_ebony_fellwood_heart", "Loteth's Skull"),
    ("dr_epic_abbey_scroll", "cq_ajniollia_s_scrolls", "Vetusta Abbey Scroll"),
    ("dr_epic_elam_report", "cq_aegan_s_letter", "Heretic Elam's Report"),
    ("dr_epic_nohragar_tome", "cq_ajniollia_s_scrolls", "Nohra'gar's Tome"),
]


def edits():
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in ITEMS]
    out.append({"recipe": "spawn", "like": "Lady Winchell", "name": "Bishop Kustan", "at": [10, 38481, 27696, 8318, 0],
                "set": {"NPCTemplateID": -1, "Level": 60, "Flags": 16, "Guild": "Church of Albion"}})
    out.append({"recipe": "spawn", "like": "Tatia", "name": "Arawnite Envoy", "at": [10, 40276, 26900, 8255, 0],
                "set": {"NPCTemplateID": -1, "Level": 50, "Flags": 16, "Guild": "Arawn"}})
    for like, name, level, region, x, y, z in [
        ("skeleton", "Loteth", 6, 1, 565158, 528743, 2160),
        ("putrid zombie", "Inconnu Ghost", 7, 1, 576753, 530715, 2293),
        ("poacher", "Wandering Bandit", 12, 1, 486632, 484977, 1000),
        ("tomb raider", "rogue spirit", 22, 1, 602571, 561460, 2558),
        ("tomb raider", "rogue spirit", 22, 1, 602821, 561460, 2558),
        ("tomb raider", "rogue spirit", 22, 1, 602321, 561460, 2558),
        ("gray ghost", "Nohra'gar", 27, 51, 483587, 479935, 3070),
    ]:
        out.append({"recipe": "spawn", "like": like, "name": name, "level": level, "at": [region, x, y, z, 0],
                    "set": {"NPCTemplateID": -1, "AggroLevel": 100, "AggroRange": 400, "RespawnInterval": 60}})
    out.append({"recipe": "spawn", "like": "Radella Fletcher", "name": "Kohr'Mos", "at": [1, 576561, 556885, 2187, 0],
                "set": {"NPCTemplateID": -1, "Level": 40, "Flags": 16, "Guild": ""}})

    def quests(ch, chapter, classes):
        giver, region = ch["giver"]
        for cls in classes:
            reward = REWARDS[cls][chapter - 1]
            out.append({"table": "DataQuest", "insert": quest_row(ch, cls, reward, giver, region),
                        "unless": {"Name": ch["name"], "StartName": giver, "AllowedClasses": [cls]},
                        "why": f"{ch['name']} (city epic {chapter}, level {ch['min']}) for {cls}: reward {reward}"})

    quests(ALLIANCE_CHURCH, 1, CHURCH)
    quests(ALLIANCE_ARAWN, 1, ARAWN)
    quests(abbey(KUSTAN), 2, CHURCH)
    quests(abbey(ENVOY), 2, ARAWN)
    for i, ch in enumerate(LATER):
        quests(ch, i + 3, CHURCH + ARAWN)
    return out


def main():
    doc = {
        "about": "Albion city epics 1-5 on the church path: Fragile Alliance (Bishop Kustan for Paladin and Cleric, the "
                 "Arawnite Envoy for Necromancer, Heretic and Reaver), Trouble at the Abbey (same split), The Search at "
                 "Snowdonia, Lost Souls and Finding the Way (Bishop Kustan for all five). Bishop Kustan, the Arawnite Envoy "
                 "and Kohr'Mos placed; Loteth, the Inconnu Ghost, the Wandering Bandit, three rogue spirits and Nohra'gar "
                 "added; four quest items. Chapter 6 needs an instance and is not here. DR-659 / D8.",
        "issue": "DR-659",
        "edits": edits(),
    }
    out = Path(__file__).with_name(f"city-epic-kustan-{DATE}.edits.json")
    out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(out, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
