"""Writes city-epic-shared-{alb,mid,hib}-2026-12-21.edits.json: the realm-wide city epics at levels 35, 40 and 45.

DR-659 / board D8, from Codex's walkthroughs (Research/Sources/Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/,
the Level 35/40/45 sections of Albion.md, Midgard.md and Hibernia.md). The 1.79 notes give one title per realm at 35, 40 and
45 for every guild path; each class starts and ends them with its own path contact, as in chapters 1-5.

    Albion    A New Threat (35), Confronting Vortimer (40), Rest for the Dead (45)
    Midgard   Visions of Red (35), Ragnarok Now (40), Let Sleeping Serpents Lie (45)
    Hibernia  A Foot in the Door (35), Shattering the Alliance (40), The Final Strike (45)

Live ran these in group instances. Here they are fixed encounters in each realm's own "45 dungeon", which the 1.130 client
ships and our world already lists, empty: 356 Barrow of the Restless Dead (Albion), 359 Red Dagger Hideout (Midgard),
355 Tethra's Stronghold (Hibernia). Each chapter has its own wing. A teleporter beside the walkthrough's contact (Lady Nimue,
Lynnleigh, the Nightshade Commander) sends a player to a wing by name, and a teleporter in each wing sends them back.
Spots were picked on navmeshes built for the three zones (Source/artifacts/epic45-navmesh-2026-12-21) and every target was
path-checked from its wing's arrival point.

Rewards follow the Herald runs (cloak at 35, belt at 40: the two items after each class's chapter 5 reward) and the level 51
city epic armor at 45 (the live_epic_<class>_* sets; the Cleric helm is CliericEpicHelm, Bainshee takes the Keening Spirit
set, the only candidate the research found). Chapter 6 (level 30) needs its own instances and is not built, so chapter 7
waits for the class's chapter 5. Maulers are left out: their path stops at chapter 1.

    python make_city_epic_shared_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, quest_row, search, step
from make_city_epic_midgard_edits import PLAIN, foe, friendly

DATE = "2026-12-21"
XP = [69180220, 540376960, 1303262080]   # archive award lines at 35, 40 and 45

# class, path contact, its region, chapter 5 title, chapter 5 reward (the run's 5th item; cloak +2, belt +3)
CLASSES = {
    "alb": [
        ("Armsman", "Sir Amren", 10, "Menhir Menace", 46995), ("Scout", "Sir Amren", 10, "Menhir Menace", 46963),
        ("Friar", "Sir Amren", 10, "Menhir Menace", 47011), ("Theurgist", "Sir Amren", 10, "Menhir Menace", 47051),
        ("Mercenary", "Dostram", 10, "Bait for a Bandit", 46987), ("Cabalist", "Dostram", 10, "Bait for a Bandit", 46947),
        ("Infiltrator", "Dostram", 10, "Bait for a Bandit", 46971),
        ("Wizard", "Master Narudos", 10, "The Web and the Weaver", 46939),
        ("Sorcerer", "Master Narudos", 10, "The Web and the Weaver", 46955),
        ("Minstrel", "Master Narudos", 10, "The Web and the Weaver", 47003),
        ("Paladin", "Bishop Kustan", 10, "Finding the Way", 46979), ("Cleric", "Bishop Kustan", 10, "Finding the Way", 47019),
        ("Necromancer", "Bishop Kustan", 10, "Finding the Way", 47035),
        ("Heretic", "Bishop Kustan", 10, "Finding the Way", 47043), ("Reaver", "Bishop Kustan", 10, "Finding the Way", 47027),
    ],
    "mid": [
        ("Warrior", "Visindakona Siv", 101, "Blodfelag Brouhaha", 46882),
        ("Berserker", "Visindakona Siv", 101, "Blodfelag Brouhaha", 46874),
        ("Hunter", "Visindakona Siv", 101, "Blodfelag Brouhaha", 46850),
        ("Savage", "Visindakona Siv", 101, "Blodfelag Brouhaha", 46914),
        ("Thane", "Visindakona Magna", 101, "Tomte Tumult", 46866),
        ("Runemaster", "Visindakona Magna", 101, "Tomte Tumult", 46826),
        ("Valkyrie", "Visindakona Magna", 101, "Tomte Tumult", 46898),
        ("Spiritmaster", "Visindakona Sigyn", 101, "Svartalf Suppression", 46834),
        ("Bonedancer", "Visindakona Sigyn", 101, "Svartalf Suppression", 46842),
        ("Warlock", "Visindakona Sigyn", 101, "Svartalf Suppression", 46922),
        ("Skald", "Visindakona Guri", 101, "Vendo Vengeance", 46890),
        ("Shadowblade", "Visindakona Guri", 101, "Vendo Vengeance", 46858),
        ("Healer", "Visindakona Guri", 101, "Vendo Vengeance", 46906),
        ("Shaman", "Visindakona Guri", 101, "Vendo Vengeance", 46930),
    ],
    "hib": [
        ("Blademaster", "Druid Torrance", 201, "Breaking the Seal", 46753),
        ("Druid", "Druid Torrance", 201, "Breaking the Seal", 46785),
        ("Mentalist", "Druid Torrance", 201, "Breaking the Seal", 46705),
        ("Hero", "Dian Cecht", 200, "Mining for Information", 46761),
        ("Ranger", "Dian Cecht", 200, "Mining for Information", 46729),
        ("Warden", "Dian Cecht", 200, "Mining for Information", 46777),
        ("Eldritch", "Dian Cecht", 200, "Mining for Information", 46721),
        ("Animist", "Brigit", 201, "Reprisal", 46801), ("Bainshee", "Brigit", 201, "Reprisal", 46817),
        ("Valewalker", "Brigit", 201, "Reprisal", 46793), ("Vampiir", "Brigit", 201, "Reprisal", 46809),
        ("Bard", "Fagan", 200, "The Elf Lord's Vengeance", 46769),
        ("Champion", "Fagan", 200, "The Elf Lord's Vengeance", 46745),
        ("Enchanter", "Fagan", 200, "The Elf Lord's Vengeance", 46713),
        ("Nightshade", "Fagan", 200, "The Elf Lord's Vengeance", 46737),
    ],
}

SLOTS = ["vest", "arms", "legs", "helm", "gloves", "boots"]


def armor(cls):
    if cls == "Bainshee":
        return "|".join(f"BainsheeEpic{s}" for s in ["Vest", "Arms", "Legs", "Helm", "Gloves", "Boots"])
    ids = [f"live_epic_{cls.lower()}_{s}" for s in SLOTS]
    if cls == "Cleric":
        ids[3] = "CliericEpicHelm"
    return "|".join(ids)


def ch(i, name, keyword, offer, accept, steps, finish, searches=()):
    return {"index": i, "name": name, "min": 35 + 5 * i, "xp": XP[i], "keyword": keyword, "offer": offer,
            "accept": accept, "steps": steps, "finish": finish, "searches": list(searches)}


def porter(like, name, at, realm, guild, greeting):
    """A SimpleTeleporter: its guild name picks its Teleport rows, PackageID is what it says on a right-click."""
    return {"recipe": "spawn", "like": like, "name": name, "level": 50, "at": list(at) + [0],
            "set": dict(PLAIN, ClassType="DOL.GS.SimpleTeleporter", Flags=16, AggroLevel=0, RoamingRange=0, PathID="",
                        Realm=realm, Guild=guild, PackageID=greeting)}


def port_row(guild, keyword, realm, at, key):
    region, x, y, z = at
    return {"table": "Teleport", "insert": {"Type": guild, "TeleportID": keyword, "Realm": realm, "RegionID": region,
                                            "X": x, "Y": y, "Z": z, "Heading": 0, "Teleport_ID": key},
            "unless": {"Type": guild, "TeleportID": keyword}, "why": f"{guild}: [{keyword}]"}


# ---------------------------------------------------------------- Albion: 356 Barrow of the Restless Dead
def alb(giver):
    NIMUE = "Lady Nimue;1"
    GIVER = f"{giver};10"
    home = f"Return to {giver} in Camelot."
    return [
        ch(0, "A New Threat", "threat",
           "<Player>, you have served this guild well. Lady Nimue has seen a new [threat] gathering beneath Salisbury.",
           "Go to Lady Nimue at the pond north of Nob's stable in Camelot Hills. She will tell you what she has seen.",
           [step(INTERACT, NIMUE, "Speak with Lady Nimue at the pond north of Nob's stable in Camelot Hills.",
                 "Vortimer has called his captains to a war council in the old barrow. My handmaiden can send you to "
                 "[the meeting]. Listen first, then strike at his general, Promotus."),
            step(SEARCH, "", "Ask the Handmaiden of the Lake for [the meeting], then creep along the barrow's lower hall "
                             "and listen to the council.",
                 "You hear Vortimer order Promotus to hold the barrow while he gathers the old legions. Promotus is alone "
                 "with his guards now."),
            step(KILL, "General Promotus;356", "Kill General Promotus in the far hall of the barrow.",
                 "Promotus falls. Somewhere deeper in the barrow, Vortimer curses and flees."),
            step(FINISH, GIVER, home)],
           "Promotus is dead and Vortimer is on the run. Wear this cloak; the guild will need you again soon.",
           [search(2, "You press close to the wall and listen.", (356, 32704, 35072))]),
        ch(1, "Confronting Vortimer", "Vortimer",
           "<Player>, Vortimer has gone to ground with what is left of his legion. It is time to confront [Vortimer] himself.",
           "Laeryn on the Isle of Glass has watched the barrow for Lady Nimue. Speak to her east of Anniogel.",
           [step(INTERACT, "Laeryn;51", "Speak with Laeryn east of Anniogel on the Isle of Glass.",
                 "Vortimer hides past the barrow's legion hall. Ask Lady Nimue's handmaiden for [Vortimer's hall] and "
                 "bring back whatever he carries; Nimue must see it."),
            step(KILL, "Vortimer;356", "Ask the Handmaiden of the Lake for [Vortimer's hall], fight through the "
                                       "legionnaires and kill Vortimer.",
                 "Vortimer falls. Around his neck hangs an amulet carved with a king's face.",
                 item="dr_epic_vortimer_amulet"),
            step(DELIVER, NIMUE, "Bring Vortimer's amulet to Lady Nimue in Camelot Hills.",
                 "This is the seal of his father, King Vortigern. If the son wore it, the father is waking. Tell your "
                 "guild what you found.", collect="dr_epic_vortimer_amulet"),
            step(FINISH, GIVER, home)],
           "Vortimer is dead, and his father stirs. Take this belt, and be ready."),
        ch(2, "Rest for the Dead", "rest",
           "<Player>, King Vortigern rises in his burial chambers. Help us lay the dead to [rest] for good.",
           "Lady Nimue has found the way into Vortigern's burial chambers. Go to her in Camelot Hills.",
           [step(INTERACT, NIMUE, "Speak with Lady Nimue in Camelot Hills.",
                 "My handmaiden can send you to [the burial chambers]. A whirlwind guards the passage: only the right "
                 "alcove will still it. Beyond it waits Chancellor Etham, who served the king and does not love him."),
            step(SEARCH, "", "Ask the Handmaiden of the Lake for [the burial chambers] and find the alcove that stills "
                             "the whirlwind.",
                 "The wind drops as you step into the alcove. The passage to Chancellor Etham lies open."),
            step(INTERACT, "Chancellor Etham;356", "Speak with Chancellor Etham beyond the winds.",
                 "The king will not rest while his champion stands. End them both and Albion is free of his line."),
            step(KILL, "Vortigern's Champion;356", "Kill Vortigern's Champion.",
                 "The champion falls. King Vortigern rises from his throne."),
            step(KILL, "King Vortigern;356", "Kill King Vortigern.",
                 "The king falls and his crown rolls into the dust. Lady Nimue will want to know."),
            step(INTERACT, NIMUE, "Tell Lady Nimue that King Vortigern is dead.",
                 f"Then the barrow is quiet at last. Go to {giver}; I have sent word ahead of you."),
            step(FINISH, GIVER, home)],
           "Vortigern rests, and his line with him. This armor was made for the guild's champions. It is yours.",
           [search(2, "You step into the alcove nearest the hall.", (356, 38592, 33920))]),
    ]


ALB = {
    "realm": 1, "region": 356,
    "porter": ("Lady Nimue", "Handmaiden of the Lake", (1, 574247, 498308, 2427)),
    "out_guild": "Handmaiden of the Lake", "in_guild": "Lake's Return",
    "wings": [("the meeting", (356, 29440, 33088, 4106)), ("Vortimer's hall", (356, 31872, 41216, 4137)),
              ("the burial chambers", (356, 36800, 32896, 5951))],
    "items": [("dr_epic_vortimer_amulet", "cq_ebony_fellwood_heart", "Vortimer's Amulet")],
    "spawns": [
        foe("Legionnaire Commander", "General Promotus", (356, 34432, 35584, 3591), 40),
        foe("legionnaire", "barrow legionnaire", (356, 34368, 36352, 3658), 36),
        foe("legionnaire", "barrow legionnaire", (356, 30464, 35520, 3831), 36),
        foe("legionnaire", "barrow legionnaire", (356, 31872, 38912, 4135), 42),
        foe("legionnaire", "barrow legionnaire", (356, 31872, 37440, 4167), 42),
        foe("legionnaire", "barrow legionnaire", (356, 33024, 37440, 4166), 42),
        foe("Legionnaire Commander", "Vortimer", (356, 34432, 37440, 4167), 45),
        friendly("spectral wizard", "Chancellor Etham", (356, 38528, 35072, 5915), 50, Realm=1),
        foe("tomb wight", "Vortigern's Champion", (356, 37504, 37248, 6424), 48),
        foe("King's Wight", "King Vortigern", (356, 36800, 35008, 6416), 50),
    ],
    "chapters": alb,
}


# ---------------------------------------------------------------- Midgard: 359 Red Dagger Hideout
def mid(giver):
    LYNN = "Lynnleigh;100"
    GIVER = f"{giver};101"
    home = f"Return to {giver} in Jordheim."
    return [
        ch(0, "Visions of Red", "red",
           "<Player>, our scouts took papers from a Red Dagger courier. My visions are full of [red] since I read them.",
           "Lynnleigh keeps watch from the island southwest of Vasudheim. Take the papers to her.",
           [step(INTERACT, LYNN, "Find Lynnleigh by the standing stone on the island southwest of Vasudheim.",
                 "These are drill orders. The Red Daggers train fighters in a hidden hall. My seer can send you to "
                 "[the training hall]; their armsmaster, Samdal, will carry the real orders."),
            step(KILL, "Armsmaster Samdal;359", "Ask the Seer of the Isle for [the training hall] and kill Armsmaster Samdal.",
                 "Samdal falls with his orders still in his fist. Take them before the guards come running.",
                 item="dr_epic_samdal_orders"),
            step(DELIVER, LYNN, "Bring Samdal's orders to Lynnleigh.",
                 "They mean to march when the serpent wakes. Take this word to your Visindakona.",
                 collect="dr_epic_samdal_orders"),
            step(FINISH, GIVER, home)],
           "So the Red Daggers prepare for war. Wear this cloak; we will need you."),
        ch(1, "Ragnarok Now", "Ragnarok",
           "<Player>, the Red Daggers have taken scholars and the books they guard. They talk of [Ragnarok] now.",
           "Lynnleigh has found the hideout. Go to her island southwest of Vasudheim.",
           [step(INTERACT, LYNN, "Speak with Lynnleigh on the island southwest of Vasudheim.",
                 "The scholars are held in their hideout with the stolen books. My seer can send you to [the hideout]. "
                 "Free Finn first; he will know where the books are."),
            step(INTERACT, "Finn;359", "Ask the Seer of the Isle for [the hideout] and find the captive scholar Finn.",
                 "They made us read the books aloud to them. Take the books! Aermir, their leader, waits in the high hall.",
                 item="dr_epic_stolen_books"),
            step(KILL, "Aermir;359", "Kill Aermir in the hideout's high hall.",
                 "Aermir falls. The scholars slip away toward the exit."),
            step(DELIVER, LYNN, "Bring the stolen books to Lynnleigh.",
                 "Every one of them is here. Tell your Visindakona the scholars are free.",
                 collect="dr_epic_stolen_books"),
            step(FINISH, GIVER, home)],
           "The books are safe and Aermir is dead. Take this belt."),
        ch(2, "Let Sleeping Serpents Lie", "serpents",
           "<Player>, Hagall leads the Red Daggers now, and his seithkonas are waking the serpent. Some [serpents] must be left to sleep.",
           "Lynnleigh can send you to Hagall's den. Go to her island southwest of Vasudheim.",
           [step(INTERACT, LYNN, "Speak with Lynnleigh on the island southwest of Vasudheim.",
                 "My seer can send you to [the serpent's den]. Silence Fronda and her seithkonas first, then Hagall's "
                 "champion, then Hagall himself."),
            step(KILL, "Fronda;359", "Ask the Seer of the Isle for [the serpent's den] and kill the seithkona Fronda.",
                 "Fronda's chant breaks off. The den shakes, then falls still."),
            step(KILL, "Champion of Hagall;359", "Kill the Champion of Hagall.",
                 "The champion falls. Hagall roars from the deepest chamber."),
            step(KILL, "Hagall;359", "Kill Hagall in the deepest chamber of the den.",
                 "Hagall is dead, and the serpent sleeps on."),
            step(INTERACT, LYNN, "Tell Lynnleigh that Hagall is dead.",
                 f"Then Midgard can breathe again. Go to {giver}; your reward is waiting."),
            step(FINISH, GIVER, home)],
           "The serpent sleeps and the Red Daggers are broken. This armor is yours."),
    ]


MID = {
    "realm": 2, "region": 359,
    "porter": ("Lynnleigh", "Seer of the Isle", (100, 760268, 758453, 4737)),
    "out_guild": "Seer of the Isle", "in_guild": "Seer's Return",
    "wings": [("the training hall", (359, 25160, 26783, 5013)), ("the hideout", (359, 31048, 21023, 6029)),
              ("the serpent's den", (359, 34688, 26560, 9633))],
    "items": [("dr_epic_samdal_orders", "cq_aegan_s_letter", "Samdal's Orders"),
              ("dr_epic_stolen_books", "cq_aegan_s_letter", "Stolen Books")],
    "spawns": [
        foe("Red Dagger", "Armsmaster Samdal", (359, 21504, 25536, 4961), 40),
        foe("Red Dagger", "Red Dagger guard", (359, 22400, 25408, 5001), 36),
        foe("Red Dagger", "Red Dagger guard", (359, 28736, 26112, 3940), 36),
        friendly("Lynnleigh", "Finn", (359, 32904, 22751, 6021), 30, Realm=2),
        friendly("Lynnleigh", "Ornolf", (359, 32904, 22623, 6022), 30, Realm=2),
        friendly("Lynnleigh", "Saehild", (359, 33224, 22751, 6045), 30, Realm=2),
        foe("Red Dagger", "Red Dagger guard", (359, 28040, 22943, 6027), 42),
        foe("Red Dagger", "Red Dagger guard", (359, 29248, 22912, 5962), 42),
        foe("Hagall the Red Dagger", "Aermir", (359, 27904, 20160, 6470), 45),
        foe("dark seithkona", "Fronda", (359, 35712, 28544, 9643), 48),
        foe("dark seithkona", "Red Dagger seithkona", (359, 34688, 28480, 9643), 46),
        foe("dark seithkona", "Red Dagger seithkona", (359, 33920, 25536, 9890), 46),
        foe("Red Dagger", "Champion of Hagall", (359, 34688, 30144, 9888), 48),
        foe("Hagall the Red Dagger", "Hagall", (359, 36800, 30592, 9614), 50),
    ],
    "chapters": mid,
}


# ---------------------------------------------------------------- Hibernia: 355 Tethra's Stronghold
def hib(giver, region):
    BRIGIT = "Brigit;201"
    GIVER = f"{giver};{region}"
    home = f"Return to {giver}."
    return [
        ch(0, "A Foot in the Door", "invasion",
           "<Player>, the Fomorians are gathering for an [invasion]. Brigit has asked every guild for help.",
           "Speak with Brigit at Alainn Cuir in Tir na Nog.",
           [step(INTERACT, BRIGIT, "Speak with Brigit at Alainn Cuir in Tir na Nog.",
                 "Our Nightshades have watched the Fomorian fortress for weeks. Their commander waits by the Parthanan "
                 "stables north of Innis Carthaig in Lough Gur."),
            step(INTERACT, "Nightshade Commander;200", "Find the Nightshade Commander by the Parthanan stables in Lough Gur.",
                 "My scout can take you to [the fortress]. Kill Haelad, their gatekeeper, and take his key: his logbook "
                 "is locked in a trunk down the long hall."),
            step(KILL, "Gatekeeper Haelad;355", "Ask the Nightshade Scout for [the fortress] and kill Gatekeeper Haelad.",
                 "Haelad falls. A heavy iron key hangs from his belt.", item="dr_epic_haelad_key"),
            step(SEARCH, "", "Find the storage trunk down the long hall and unlock it with Haelad's key.",
                 "The trunk opens. Under a pile of furs lies Haelad's logbook.", item="dr_epic_haelad_logbook"),
            step(DELIVER, BRIGIT, "Bring Haelad's logbook to Brigit in Tir na Nog.",
                 "Great Druid Gweoran has been letting them through. One of our own.", collect="dr_epic_haelad_logbook"),
            step(FINISH, GIVER, home)],
           "Now we know who opened the door. Wear this cloak; the guild will call on you again.",
           [search(4, "You kneel at the trunk and try Haelad's key.", (355, 24621, 23075))]),
        ch(1, "Shattering the Alliance", "Gweoran",
           "<Player>, Great Druid [Gweoran] has sold us to the Fomorians. Brigit wants him stopped.",
           "Speak with Brigit at Alainn Cuir in Tir na Nog.",
           [step(INTERACT, BRIGIT, "Speak with Brigit at Alainn Cuir in Tir na Nog.",
                 "Gweoran hides in the fortress's inner chamber with four followers. Ask the Nightshade Scout in Lough "
                 "Gur for [the inner chamber]."),
            step(KILL, "Great Druid Gweoran;355", "Ask the Nightshade Scout for [the inner chamber] and kill Great Druid Gweoran.",
                 "Gweoran falls. The stair to the floor above stays sealed."),
            step(INTERACT, BRIGIT, "Tell Brigit that Gweoran is dead.",
                 "Then Prince Sephius and King Tethra are still above us. Their alliance is broken, but not their army."),
            step(FINISH, GIVER, home)],
           "The traitor is dead. Take this belt."),
        ch(2, "The Final Strike", "strike",
           "<Player>, the Fomorian king sits in the fortress above us. Brigit is ready for the final [strike].",
           "Speak with Brigit at Alainn Cuir in Tir na Nog.",
           [step(INTERACT, BRIGIT, "Speak with Brigit at Alainn Cuir in Tir na Nog.",
                 "Lobais has found a way up to the king's floor. Go to him."),
            step(INTERACT, "Lobais;201", "Speak with Lobais in Tir na Nog.",
                 "The Nightshade Scout can now send you to [the king's floor]. Prince Sephius holds the hall; the King's "
                 "Herald guards the barrier before the throne."),
            step(KILL, "Prince Sephius;355", "Ask the Nightshade Scout for [the king's floor] and kill Prince Sephius.",
                 "Sephius falls. A letter slips from his belt: the herald answers only to the prince's seal."),
            step(INTERACT, "King's Herald;355", "Show the prince's letter to the King's Herald.",
                 "The prince is dead? Then I serve no one. The barrier is down; the king is yours."),
            step(KILL, "King Tethra;355", "Kill King Tethra in the throne room.",
                 "King Tethra falls. The fortress shudders."),
            step(INTERACT, BRIGIT, "Tell Brigit that King Tethra is dead.",
                 f"Hibernia is safe. Go to {giver}; you have earned your reward."),
            step(FINISH, GIVER, home)],
           "The Fomorian king is dead. This armor was made for Hibernia's champions. Wear it well."),
    ]


HIB = {
    "realm": 3, "region": 355,
    "porter": ("Nightshade Commander", "Nightshade Scout", (200, 343381, 706329, 6336)),
    "out_guild": "Nightshade Scout", "in_guild": "Nightshade Return",
    "wings": [("the fortress", (355, 23744, 26816, 3890)), ("the inner chamber", (355, 29376, 26304, 4163)),
              ("the king's floor", (355, 31872, 26304, 4708))],
    "items": [("dr_epic_haelad_key", "cq_ebony_fellwood_heart", "Haelad's Key"),
              ("dr_epic_haelad_logbook", "cq_aegan_s_letter", "Haelad's Logbook")],
    "spawns": [
        foe("fomorian condler", "Gatekeeper Haelad", (355, 25024, 24064, 4488), 40),
        foe("fomorian slylore", "Fomorian trodach", (355, 25024, 25216, 4181), 36),
        foe("fomorian slylore", "Fomorian trodach", (355, 25408, 23168, 4160), 36),
        foe("dragonsworn druid", "follower of Gweoran", (355, 30080, 28672, 3987), 42),
        foe("dragonsworn druid", "follower of Gweoran", (355, 30016, 27968, 3987), 42),
        foe("dragonsworn druid", "follower of Gweoran", (355, 30912, 27968, 3987), 42),
        foe("dragonsworn druid", "follower of Gweoran", (355, 31616, 27904, 3987), 42),
        foe("dragonsworn druid", "Great Druid Gweoran", (355, 31104, 31552, 3719), 45),
        foe("siabra venator", "Prince Sephius", (355, 33280, 26240, 4731), 48),
        foe("siabra wayguard", "Siabra delegate", (355, 33532, 25396, 4742), 46),
        foe("siabra wayguard", "Siabra delegate", (355, 33532, 27124, 4742), 46),
        friendly("siabra lookout", "King's Herald", (355, 34500, 26240, 4744), 50, Realm=3),
        foe("fomorian viln", "Champion of Tethra", (355, 31936, 24256, 4951), 48),
        foe("fomorian gristler", "King Tethra", (355, 35200, 26240, 4789), 50),
    ],
    "chapters": hib,
}

REALMS = {"alb": ALB, "mid": MID, "hib": HIB}


def edits(key):
    r = REALMS[key]
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in r["items"]]
    like, name, at = r["porter"]
    out.append(porter(like, name, at, r["realm"], r["out_guild"],
                      "Where would you go? I can send you to any of these places:"))
    for n, (keyword, wing) in enumerate(r["wings"]):
        out.append(port_row(r["out_guild"], keyword, r["realm"], wing, f"dr659_{key}_epic_in_{n + 1}"))
        region, x, y, z = wing
        out.append(porter(like, name, (region, x + 120, y, z), r["realm"], r["in_guild"], "Whenever you are ready, I can send you [back]."))
    out.append(port_row(r["in_guild"], "back", r["realm"], (at[0], at[1] - 150, at[2], at[3]), f"dr659_{key}_epic_out"))
    out += r["spawns"]
    for cls, giver, region, ch5, ch5_reward in CLASSES[key]:
        chapters = r["chapters"](giver, region) if key == "hib" else r["chapters"](giver)
        rewards = [f"lv{ch5_reward + 2}", f"lv{ch5_reward + 3}", armor(cls)]
        prev = ch5
        for c in chapters:
            c = dict(c, after=prev)
            reward = rewards[c["index"]]
            out.append({"table": "DataQuest", "insert": quest_row(c, cls, reward, giver, region),
                        "unless": {"Name": c["name"], "StartName": giver, "AllowedClasses": [cls]},
                        "why": f"{c['name']} (city epic {c['index'] + 7}, level {c['min']}) for {cls} from {giver}: "
                               f"reward {reward}"})
            prev = c["name"]
    return out


def main():
    names = {"alb": "Albion", "mid": "Midgard", "hib": "Hibernia"}
    for key, r in REALMS.items():
        titles = ", ".join(c["name"] for c in (r["chapters"]("x", 0) if key == "hib" else r["chapters"]("x")))
        doc = {"about": f"{names[key]} shared city epics at levels 35, 40 and 45 ({titles}) for the "
                        f"{len(CLASSES[key])} classes with chapters 1-5, each from its own path contact; the encounters "
                        f"sit in region {r['region']} (one wing per chapter), reached through the {r['porter'][1]} beside "
                        f"{r['porter'][0]}, with a {r['porter'][1]} in each wing to go back. Chapter 7 waits for chapter 5 "
                        f"until the level 30 chapter exists. DR-659 / D8.",
               "issue": "DR-659",
               "edits": edits(key)}
        out = Path(__file__).with_name(f"city-epic-shared-{key}-{DATE}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(out.name, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
