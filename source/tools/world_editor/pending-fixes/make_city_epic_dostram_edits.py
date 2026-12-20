"""Writes city-epic-dostram-2026-12-20.edits.json: Albion city epics 1-5 on Dostram's path (Mercenary, Cabalist,
Infiltrator).

DR-659 / board D8, the second of Albion's four guild paths (the first is make_city_epic_amren_edits.py, whose step
helpers this uses). Built from Codex's walkthroughs (Research/Sources/Quest-Catalog-2026-11-08/
city-epic-walkthroughs-2026-12-19/Albion.md, accounts 2618-2622): Lost Passages, Haunted Hills, Which Difwych?,
Coat for a Turncoat, Bait for a Bandit. The dialogue is ours. XP: 5,120 recorded for chapter 1; chapters 2-5 use the
Amren path's recorded amounts for the same levels.

Dostram stands only in Black Mountains North in this world; the walkthroughs put him in Camelot by the Mercenary
trainers' door (24358,18835, Camelot's zone offset 1,1), so a copy is placed there. Gregg Miller, Captain Taff, the
caravan ambushers and Mick are new; the stealthed shady pilferer behind the Ludlow tavern gets a visible twin.
Chapter 5's caravan escort is played as clearing the ambush on the road east of Caer Ulfwych (no escort in plain
DataQuest). Chapter 6 (Into the Serpent's Lair) needs an instance and is not here.

    python make_city_epic_dostram_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, WHISPER, quest_row, search, step

DATE = "2026-12-20"
GIVER, GIVER_REGION = "Dostram", 10
DOSTRAM = "Dostram;10"

REWARDS = {
    "Mercenary":   ["lv46983", "lv46984", "lv46985", "lv46986", "lv46987"],
    "Cabalist":    ["lv46943", "lv46944", "lv46945", "lv46946", "lv46947"],
    "Infiltrator": ["lv46967", "lv46968", "lv46969", "lv46970", "lv46971"],
}

GREGG = (1, 530806, 477719, 2232)          # Ludlow tavern, Black Mountains South 47478,43543

CHAPTERS = [
    {
        "name": "Lost Passages", "min": 5, "xp": 5120, "keyword": "passages", "after": "",
        "offer": "<Player>, a friend of mine in Ludlow has lost something that should never have left his keeping: a book of hidden [passages]. Will you help him?",
        "accept": "Gregg Miller keeps rooms at the tavern in Ludlow. Go and ask him what happened.",
        "searches": [search(2, "You look through Gregg Miller's room.", GREGG[:3], radius=400)],
        "steps": [
            step(INTERACT, "Gregg Miller;1", "Find Gregg Miller at the tavern in Ludlow, Black Mountains South.",
                 "Dostram sent you? Thank the stars. My book of passages is gone from my room. Have a look around and /search the room for whatever the thief left."),
            step(SEARCH, "", "Search Gregg Miller's room in the Ludlow tavern.",
                 "Muddy footprints lead out the back of the tavern and north along the treeline."),
            step(KILL, "shady pilferer;1", "Follow the tracks north behind the Ludlow tavern and catch the thief.",
                 "The pilferer falls, still clutching Gregg's book of passages.", item="dr_epic_gregg_book"),
            step(DELIVER, DOSTRAM, "Bring the book of passages to Dostram in Camelot.",
                 "Good. This book stays with me now; Gregg will understand. Speak with me again.", collect="dr_epic_gregg_book"),
            step(FINISH, DOSTRAM, "Speak with Dostram again."),
        ],
        "finish": "You move quietly and ask no foolish questions, <Player>. I like that. Wear this.",
    },
    {
        "name": "Haunted Hills", "min": 10, "xp": 61440, "keyword": "haunted hills", "after": "Lost Passages",
        "offer": "Strange lights burn at night in the hills west of Humberton, <Player>. The farmers call them the [haunted hills]. I call it someone's work.",
        "accept": "Start at Humberton Castle. Steward Willie hears every rumor; whisper events to him.",
        "searches": [],
        "steps": [
            step(WHISPER, "Steward Willie;1", "Find Steward Willie in Humberton Castle and /whisper events to him.",
                 "Events? The only event worth the name is the lights in the western hills. Captain Ryder in the village has the whole story; whisper story to him.",
                 advance="events"),
            step(WHISPER, "Captain Ryder;1", "Find Captain Ryder in Humberton village and /whisper story to him.",
                 "The story? A summoner named Salizern calls up the dead in the hills west of here, mostly by night. Stop him, and bring Dostram whatever he carries.",
                 advance="story"),
            step(KILL, "Summoner Salizern;1", "Defeat Summoner Salizern in the hills west of Humberton. He is said to walk by night.",
                 "Salizern falls. His notes are full of the names of the old stones.", item="dr_epic_salizern_notes"),
            step(DELIVER, DOSTRAM, "Bring Salizern's notes to Dostram in Camelot.",
                 "Stones again. Speak with me again.", collect="dr_epic_salizern_notes"),
            step(FINISH, DOSTRAM, "Speak with Dostram again."),
        ],
        "finish": "These notes will keep me busy for weeks. Take this for your trouble, <Player>.",
    },
    {
        "name": "Which Difwych?", "min": 15, "xp": 409600, "keyword": "Difwych", "after": "Haunted Hills",
        "offer": "A sealed text has been stolen from us, <Player>, and one of the Difwych brothers has it. But which [Difwych]?",
        "accept": "Hunter Derwyn knows the brothers. Find him in Camelot Hills and whisper Difwych brothers to him.",
        "searches": [],
        "steps": [
            step(WHISPER, "Hunter Derwyn;1", "Find Hunter Derwyn in Camelot Hills and /whisper Difwych brothers to him.",
                 "The Difwych brothers? Cleddyf is harmless enough, but Cilydd and Daffyd are trouble. Ask Cleddyf where they have gone; he camps to the northeast.",
                 advance="Difwych brothers"),
            step(INTERACT, "Cleddyf Difwych;1", "Find Cleddyf Difwych northeast of Hunter Derwyn and ask after his brothers.",
                 "My brothers? Cilydd went east with a sealed letter, and Daffyd waits for it farther on. Do not tell them I said so."),
            step(KILL, "Cilydd Difwych;1", "Find Cilydd Difwych east of Cleddyf's camp and take the sealed letter.",
                 "Cilydd falls. The sealed letter he carried is addressed to Daffyd.", item="dr_epic_sealed_difwych_letter"),
            step(KILL, "Daffyd Difwych;1", "Find Daffyd Difwych farther east and defeat him.",
                 "Daffyd falls, and with him a second letter written in Dostram's own cipher.", item="dr_epic_daffyd_letter"),
            step(DELIVER, DOSTRAM, "Bring Daffyd's letter to Dostram in Camelot.",
                 "My own cipher, in a Difwych's hand. Speak with me again.", collect="dr_epic_daffyd_letter"),
            step(FINISH, DOSTRAM, "Speak with Dostram again."),
        ],
        "finish": "Someone close to me is talking, <Player>. That is a problem for another day. This is for today.",
    },
    {
        "name": "Coat for a Turncoat", "min": 20, "xp": 1966080, "keyword": "turncoat", "after": "Which Difwych?",
        "offer": "The cipher came from one of our own, <Player>. A [turncoat] named Taff sells our secrets in the north.",
        "accept": "Go to Swanton Keep in Black Mountains North and find Timmo. Whisper my name to him so he knows you.",
        "searches": [],
        "steps": [
            step(WHISPER, "Timmo;1", "Find Timmo at Swanton Keep and /whisper Dostram to him.",
                 "Dostram sent you, then. Captain Taff hides with the smugglers in the woods east of Snowdonia Station. He wears an earring Dostram gave him in better days. Bring it to me.",
                 advance="Dostram"),
            step(KILL, "Captain Taff;1", "Hunt down Captain Taff in the woods east of Snowdonia Station.",
                 "Taff falls. You take the earring from his ear.", item="dr_epic_taff_earring"),
            step(DELIVER, "Timmo;1", "Bring Taff's earring to Timmo at Swanton Keep.",
                 "That's the one. Tell Dostram the coat is cut.", collect="dr_epic_taff_earring"),
            step(FINISH, DOSTRAM, "Return to Dostram in Camelot."),
        ],
        "finish": "So Taff is done. Good. Wear this, <Player>, and remember what happens to turncoats.",
    },
    {
        "name": "Bait for a Bandit", "min": 25, "xp": 5779914, "keyword": "bait", "after": "Coat for a Turncoat",
        "offer": "The bandits on the Campacorentin road answer to someone, <Player>, and I mean to draw him out. I need someone to play [bait].",
        "accept": "Report to Lord Ulfwych at Caer Ulfwych in Campacorentin Forest. His caravan needs a guard.",
        "searches": [],
        "steps": [
            step(INTERACT, "Lord Ulfwych;1", "Report to Lord Ulfwych at Caer Ulfwych in Campacorentin Forest.",
                 "Dostram's guard? Good. The ambushers wait along the caravan road east of the caer. Clear them out; their leader, Mick, will show himself once his men are dead."),
            step(KILL, "caravan ambusher;1", "Clear the caravan ambushers on the road east of Caer Ulfwych.", "One ambusher down."),
            step(KILL, "caravan ambusher;1", "Clear the caravan ambushers on the road east of Caer Ulfwych.", "Two ambushers down."),
            step(KILL, "caravan ambusher;1", "Clear the last caravan ambusher on the road east of Caer Ulfwych.",
                 "The last ambusher falls. Somewhere nearby, Mick curses."),
            step(KILL, "Mick;1", "Find Mick, the ambushers' leader, near the caravan road and defeat him.",
                 "Mick falls, and a letter slips from his coat.", item="dr_epic_mick_letter"),
            step(DELIVER, DOSTRAM, "Bring Mick's letter to Dostram in Camelot.",
                 "Now we see who pays the bandits. Speak with me again.", collect="dr_epic_mick_letter"),
            step(FINISH, DOSTRAM, "Speak with Dostram again."),
        ],
        "finish": "You made fine bait, <Player>, and lived. Take this ring.",
    },
]

ITEMS = [
    ("dr_epic_gregg_book", "cq_ajniollia_s_scrolls", "Gregg's Book of Passages"),
    ("dr_epic_salizern_notes", "cq_aegan_s_letter", "Salizern's Notes"),
    ("dr_epic_sealed_difwych_letter", "cq_aegan_s_letter", "Sealed Difwych Letter"),
    ("dr_epic_daffyd_letter", "cq_aegan_s_letter", "Daffyd's Letter"),
    ("dr_epic_taff_earring", "cq_ebony_fellwood_heart", "Taff's Earring"),
    ("dr_epic_mick_letter", "cq_aegan_s_letter", "Mick's Letter"),
]


def edits():
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in ITEMS]
    # Dostram in Camelot by the Mercenary trainers (a peaceful copy of the Swanton one)
    out.append({"recipe": "spawn", "like": "Dostram", "at": [10, 32550, 27000, 7995, 0],
                "set": {"Flags": 16, "Level": 50}})
    out.append({"recipe": "spawn", "like": "Guy Reed", "name": "Gregg Miller", "at": [GREGG[0], GREGG[1], GREGG[2], GREGG[3], 0],
                "set": {"NPCTemplateID": -1, "Level": 20, "Flags": 16, "Guild": ""}})
    # mobs: (like, name, level, at, extra)
    for like, name, level, at, extra in [
        ("Shady Pilferer", "shady pilferer", 6, [1, 534100, 472900, 2654, 0], {"Flags": 0}),
        ("forest smuggler", "Captain Taff", 22, [1, 534400, 410400, 5629, 0], {}),
        ("bandit leader", "Mick", 27, [1, 525900, 615200, 1790, 0], {}),
    ]:
        out.append({"recipe": "spawn", "like": like, "name": name, "level": level, "at": at,
                    "set": dict({"NPCTemplateID": -1, "AggroLevel": 100, "AggroRange": 400, "RespawnInterval": 60}, **extra)})
    # three ambushers on the road east of Caer Ulfwych, each on its own floor height (sandbox trial fe0470d4)
    for x, z in [(525250, 1686), (525500, 1712), (525750, 1715)]:
        out.append({"recipe": "spawn", "like": "bandit henchman", "name": "caravan ambusher", "level": 25,
                    "at": [1, x, 615500, z, 0],
                    "set": {"NPCTemplateID": -1, "AggroLevel": 100, "AggroRange": 400, "RespawnInterval": 60}})
    for i, ch in enumerate(CHAPTERS):
        for cls, rewards in REWARDS.items():
            out.append({"table": "DataQuest", "insert": quest_row(ch, cls, rewards[i], GIVER, GIVER_REGION),
                        "unless": {"Name": ch["name"], "StartName": GIVER, "AllowedClasses": [cls]},
                        "why": f"{ch['name']} (city epic {i + 1}, level {ch['min']}) for {cls}: reward {rewards[i]}"})
    return out


def main():
    doc = {
        "about": "Albion city epics 1-5 on Dostram's path: Lost Passages, Haunted Hills, Which Difwych?, Coat for a Turncoat, "
                 "Bait for a Bandit for Mercenary, Cabalist and Infiltrator. Dostram placed in Camelot, Gregg Miller, Captain "
                 "Taff, Mick, three caravan ambushers and a visible shady pilferer added; six quest items. Chapter 6 needs an "
                 "instance and is not here. DR-659 / D8.",
        "issue": "DR-659",
        "edits": edits(),
    }
    out = Path(__file__).with_name(f"city-epic-dostram-{DATE}.edits.json")
    out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(out, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
