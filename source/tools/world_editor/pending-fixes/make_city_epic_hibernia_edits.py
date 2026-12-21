"""Writes city-epic-hib-{torrance,diancecht,brigit,fagan}-2026-12-20.edits.json: Hibernia city epics 1-5 on all four
paths.

DR-659 / board D8, from Codex's walkthroughs (Research/Sources/Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/
Hibernia.md). The steps follow the walkthroughs, shortened where plain DataQuest has no matching step (/use prompts and
rituals become /search steps, "beat him until he submits" becomes a kill); the dialogue is ours. Chapter 6 on each path
needs an instance and is not here. Mauler (Hib) gets chapter 1 only: its later rewards are not in the world.

    Torrance   Blademaster, Druid, Mentalist                      Echoes of Cad Goddeau .. Breaking the Seal
    Dian Cecht Hero, Ranger, Warden, Eldritch (Mauler chapter 1)  The Hand of Nuada Airgedlamh .. Mining for Information
    Brigit     Animist, Bainshee, Valewalker, Vampiir             The Legacy of Fragarach .. Reprisal
    Fagan      Bard, Champion, Enchanter, Nightshade              The Treasures of Tir na mBeo .. The Elf Lord's Vengeance

Brigit (Alainn Cuir, Tir na Nog) and Fagan (Mag Mell) are the world's own NPCs. Druid Torrance is placed in Tir na Nog's
gardens beside Lovernios (the world's Torrance in Ardee is a Druid trainer, so he is left alone) and Dian Cecht in Mag
Mell. Merchants, trainers, enchanters and guards are never quest targets here. Every placed NPC is a plain
DOL.GS.GameNPC with no merchant list (the Albion lesson). Each path's file stands alone: no path needs another's NPCs.

    python make_city_epic_hibernia_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, WHISPER, quest_row, search, step  # noqa: F401
from make_city_epic_midgard_edits import ch, foe, friendly

DATE = "2026-12-20"


def h(name):
    return f"{name};200"


def tnn(name):
    return f"{name};201"


# ---------------------------------------------------------------- Torrance
TOR = tnn("Druid Torrance")
TORRANCE_PATH = {
    "key": "torrance", "giver": "Druid Torrance", "region": 201,
    "place": friendly("Lovernios", "Druid Torrance", (201, 34857, 32150, 8000), 60, Guild="Path of Harmony"),
    "rewards": {
        "Blademaster": ["lv46749", "lv46750", "lv46751", "lv46752", "lv46753"],
        "Druid":       ["lv46781", "lv46782", "lv46783", "lv46784", "lv46785"],
        "Mentalist":   ["lv46701", "lv46702", "lv46703", "lv46704", "lv46705"],
    },
    "items": [("dr_epic_irewood_seedling", "cq_ebony_fellwood_heart", "Irewood Seedling"),
              ("dr_epic_apple_wand", "cq_ebony_fellwood_heart", "Apple Wand"),
              ("dr_epic_corrupted_heartwood", "cq_ebony_fellwood_heart", "Corrupted Heartwood"),
              ("dr_epic_ritual_implements", "cq_ebony_fellwood_heart", "Draoi Dorcha Ritual Implements"),
              ("dr_epic_irewood_branch", "cq_ebony_fellwood_heart", "Irewood Branch")],
    "spawns": [
        friendly("Kaylee", "Aibhaill Treesworn", (200, 304950, 477642, 5157), 40, Realm=3),
        foe("young irewood", "Huathe", (200, 305650, 477642, 5249), 11),
        foe("siabra enchanter", "Draoi Dorcha acolyte", (200, 332398, 551049, 5295), 16),
        foe("siabra enchanter", "Draoi Dorcha acolyte", (200, 332398, 551249, 5295), 16),
        foe("wrath sprite", "Filimenth", (200, 285411, 469402, 5251), 21),
        foe("grovewood", "Guardian of the Grove", (200, 316520, 624150, 4929), 26),
    ],
    "chapters": [
        ch(0, "Echoes of Cad Goddeau", "history",
           "<Player>, the [history] of Cad Goddeau is waking in the trees again. Will you hear it?",
           "Bow to Lovernios in the gardens behind Alainn Cuir first; the Path of Harmony keeps the old songs.",
           [step(INTERACT, tnn("Lovernios"), "Find Lovernios in the gardens behind Alainn Cuir.",
                 "Torrance sent you. North-east of Mag Mell an Irewood Seedling has stirred. Bring it to him before it grows."),
            step(KILL, h("Irewood Seedling"), "Find the stirring Irewood Seedling in Connacht and take it.",
                 "The seedling stills, and you lift it from the earth.", item="dr_epic_irewood_seedling"),
            step(DELIVER, TOR, "Bring the Irewood Seedling to Druid Torrance in Tir na Nog.",
                 "The trees remember Cad Goddeau, <Player>, the battle where trees fought. Some change is irrevocable. Speak with me again.",
                 collect="dr_epic_irewood_seedling"),
            step(FINISH, TOR, "Speak with Druid Torrance again.")],
           "Remember what the trees remember, <Player>. Take this jewel."),
        ch(1, "The Apple's Kiss", "apple",
           "One of the old trees has gone bad, <Player>. The [apple] wand will find it.",
           "Aibhaill Treesworn walks among the redwoods west of the road in Connacht. She keeps the apple wand.",
           [step(INTERACT, h("Aibhaill Treesworn"), "Find Aibhaill Treesworn among the redwoods in Connacht.",
                 "Take the apple wand. Where the bark is rough, /search with it, and the rotten one will show itself.",
                 item="dr_epic_apple_wand"),
            step(SEARCH, "", "Search the rough-barked trees beside Aibhaill with the apple wand (/search).",
                 "The wand glows, and a tree tears itself from the ground: Huathe!"),
            step(KILL, h("Huathe"), "Destroy Huathe, the corrupted tree.", "Huathe falls. Its heartwood is black.",
                 item="dr_epic_corrupted_heartwood"),
            step(DELIVER, TOR, "Bring the corrupted heartwood to Druid Torrance.",
                 "Corrupted from within. This is druid work, and not ours. Speak with me again.",
                 collect="dr_epic_corrupted_heartwood"),
            step(FINISH, TOR, "Speak with Druid Torrance again.")],
           "Someone is poisoning the groves, <Player>. Wear this belt.",
           searches=[search(2, "You raise the apple wand to the rough bark.", (200, 304950, 477642))]),
        ch(2, "Return of the Draoi Dorcha", "cult",
           "A [cult] of dark druids, the Draoi Dorcha, has returned, <Player>.",
           "Their camp lies west of Ardagh in the Silvermine Mountains. Wait there for the two who come to tend it.",
           [step(SEARCH, "", "Go to the Draoi Dorcha camp west of Ardagh and /search it.",
                 "Footsteps from the south-east: two robed druids come to tend the fire."),
            step(KILL, h("Draoi Dorcha acolyte"), "Kill the Draoi Dorcha acolytes.", "One acolyte falls."),
            step(KILL, h("Draoi Dorcha acolyte"), "Kill the second acolyte.", "The second acolyte falls, and you gather their ritual implements.",
                 item="dr_epic_ritual_implements"),
            step(DELIVER, TOR, "Bring the ritual implements to Druid Torrance.",
                 "These are older than I feared. The hermit south of Brynach knows the cult. Ask him.",
                 collect="dr_epic_ritual_implements"),
            step(INTERACT, h("Old Hermit"), "Visit the Old Hermit in his tent south of Brynach.",
                 "The Draoi Dorcha? They bind the ley lines to feed their grove. Tell Torrance."),
            step(FINISH, TOR, "Report to Druid Torrance in Tir na Nog.")],
           "They feed on the ley lines. Take this bracer, <Player>.",
           searches=[search(1, "You crouch by the cold fire and wait.", (200, 331698, 551049))]),
        ch(3, "Ley Line Legerdemain", "ley lines",
           "We must follow the [ley lines] to the Draoi Dorcha's hidden grove, <Player>.",
           "Cathbad in Howth has studied the lines. Start with him.",
           [step(INTERACT, h("Cathbad"), "Ask Cathbad in Howth about the Draoi Dorcha stronghold.",
                 "The lines cross at a withered grove near the Cliffs of Moher. A demi-fey lives there, guarded by Filimenth."),
            step(KILL, h("Filimenth"), "Go to the withered grove at the Cliffs of Moher border and defeat Filimenth.",
                 "Filimenth falls, and the demi-fey creeps out to look at you."),
            step(INTERACT, h("demi-fey"), "Ask the demi-fey to trace the ley lines.",
                 "The lines run south, to a grove of dead trees west of the Howth road. That is where they hide."),
            step(INTERACT, h("Cathbad"), "Return to Cathbad in Howth.", "A dead grove. Of course. Tell Torrance."),
            step(FINISH, TOR, "Return to Druid Torrance in Tir na Nog.")],
           "Now we know where they hide, <Player>. Take this cloak."),
        ch(4, "Breaking the Seal", "seal",
           "The dead grove is sealed, <Player>. An irewood branch can break the [seal].",
           "Cut a branch from an irewood sapling in the south, then bring it to me.",
           [step(KILL, h("Irewood Sapling"), "Kill an irewood sapling in the south and take a branch.",
                 "The sapling falls, and you cut a living branch.", item="dr_epic_irewood_branch"),
            step(DELIVER, TOR, "Bring the irewood branch to Druid Torrance.",
                 "I have bound it into a bundle with my own charm. Take it to the dead-tree grove west of the Howth road and /search there.",
                 collect="dr_epic_irewood_branch"),
            step(SEARCH, "", "Go to the dead-tree grove west of the Howth road and /search to break the seals.",
                 "The seals crack, and the Guardian of the Grove tears free of the earth!"),
            step(KILL, h("Guardian of the Grove"), "Defeat the Guardian of the Grove.", "The guardian falls. The way is open. Tell Torrance."),
            step(FINISH, TOR, "Return to Druid Torrance in Tir na Nog.")],
           "The seals are broken, <Player>. Take this ring.",
           searches=[search(3, "You hold Torrance's bundle to the dead trees.", (200, 315820, 624150))]),
    ],
}

# ---------------------------------------------------------------- Dian Cecht
DC = h("Dian Cecht")
DIANCECHT_PATH = {
    "key": "diancecht", "giver": "Dian Cecht", "region": 200,
    "place": friendly("Greagoir", "Dian Cecht", (200, 349346, 491376, 5296), 60, Guild="Healer of the Tuatha", Realm=3),
    "rewards": {
        "Hero":      ["lv46757", "lv46758", "lv46759", "lv46760", "lv46761"],
        "Ranger":    ["lv46725", "lv46726", "lv46727", "lv46728", "lv46729"],
        "Warden":    ["lv46773", "lv46774", "lv46775", "lv46776", "lv46777"],
        "Eldritch":  ["lv46717", "lv46718", "lv46719", "lv46720", "lv46721"],
        "MaulerHib": ["lv57879"],
    },
    "items": [("dr_epic_silver_nugget", "cq_ebony_fellwood_heart", "Silver Nugget"),
              ("dr_epic_glowing_arrow", "cq_ebony_fellwood_heart", "Glowing Silver Arrow"),
              ("dr_epic_dacyn_weapons", "cq_ebony_fellwood_heart", "Dacyn's Weapons"),
              ("dr_epic_shackle_key", "cq_ebony_fellwood_heart", "Shackle Key"),
              ("dr_epic_camlin_report", "cq_aegan_s_letter", "Overseer's Report"),
              ("dr_epic_forged_report", "cq_aegan_s_letter", "Forged Report")],
    "spawns": [
        friendly("Greagoir", "Wounded Sentinel", (200, 340500, 490500, 5283), 30, Realm=3),
        foe("Champion Weaponsmith", "Goronwy", (200, 385854, 492486, 5200), 18),
        friendly("mist wraith", "Goronwy's ghost", (200, 385654, 492486, 5200), 18, Realm=3),
        foe("sheevra swordsman", "Sheevra slave guard", (200, 370339, 598752, 5201), 21),
        foe("sheevra swordsman", "Sheevra slave guard", (200, 370439, 598752, 5220), 21),
        foe("sheevra chieftain", "Sheevra Slave Master", (200, 370439, 599052, 5201), 22),
        friendly("Kaylee", "Hibernian prisoner", (200, 370239, 599052, 5201), 15, Realm=3),
        friendly("siabra", "Siabra Messenger", (200, 372584, 582068, 5220), 25, Realm=3),
    ],
    "chapters": [
        ch(0, "The Hand of Nuada Airgedlamh", "silver",
           "<Player>, I am making King Nuada a hand of [silver], and I need silver from the earth itself.",
           "The mudmen in the hills of Connacht carry nuggets in their bellies. Bring me one.",
           [step(KILL, h("Mudman"), "Kill a mudman in Connacht and take its silver nugget.",
                 "The mudman crumbles, leaving a silver nugget.", item="dr_epic_silver_nugget"),
            step(DELIVER, DC, "Bring the silver nugget to Dian Cecht in Mag Mell.",
                 "Pure silver. The hand will be fine work. Speak with me again.", collect="dr_epic_silver_nugget"),
            step(FINISH, DC, "Speak with Dian Cecht again.")],
           "The king thanks you, <Player>, and so do I. Take this jewel."),
        ch(1, "Argent Arrowheads", "arrowheads",
           "Silver [arrowheads] were found in a wounded sentinel, <Player>. Silver that should be mine.",
           "The wounded sentinel lies in the hut west of Mag Mell. Ask him where he was shot.",
           [step(INTERACT, h("Wounded Sentinel"), "Find the wounded sentinel west of Mag Mell.",
                 "We fought at the three standing stones south-west of here. Search there; we left arrows behind."),
            step(SEARCH, "", "Search the three standing stones south-west of Mag Mell (/search).",
                 "Among the grass, an arrow glows with silver light.", item="dr_epic_glowing_arrow"),
            step(DELIVER, DC, "Bring the glowing arrow to Dian Cecht.",
                 "My silver! Dacyn, west of Mardagh, has been selling such weapons. Take what he carries.",
                 collect="dr_epic_glowing_arrow"),
            step(KILL, h("Dacyn"), "Kill Dacyn west of Mardagh and take his weapons.", "Dacyn falls; his pack holds silver-tipped weapons.",
                 item="dr_epic_dacyn_weapons"),
            step(DELIVER, DC, "Bring Dacyn's weapons to Dian Cecht.",
                 "Silver from Nuada's own mines. Someone smelts it for the Sheevra. Speak with me again.",
                 collect="dr_epic_dacyn_weapons"),
            step(FINISH, DC, "Speak with Dian Cecht again.")],
           "We will find the smith, <Player>. Wear this belt.",
           searches=[search(2, "You search among the standing stones.", (200, 337488, 505328))]),
        ch(2, "Sweating the Smith", "smith",
           "The [smith] is Goronwy, <Player>, and he works south-west of the Coruscating Mine.",
           "Defeat Goronwy at his workshop, then bind his ghost and make it talk.",
           [step(KILL, h("Goronwy"), "Defeat Goronwy at his workshop south-west of the Coruscating Mine.",
                 "Goronwy falls across his anvil."),
            step(SEARCH, "", "Uncork the binding potion over his body (/search).",
                 "A pale shape rises from the body: Goronwy's ghost, bound to answer."),
            step(INTERACT, h("Goronwy's ghost"), "Question Goronwy's ghost.",
                 "The weapons went to the Sheevra. They keep slaves in a camp east of Howth, and they plan to strike. Let me rest."),
            step(FINISH, DC, "Report to Dian Cecht in Mag Mell.")],
           "Slaves, and an attack. Take this bracer, <Player>.",
           searches=[search(2, "You uncork the binding potion.", (200, 385854, 492486))]),
        ch(3, "Emancipation", "captives",
           "The Sheevra hold Hibernian [captives], <Player>. Chief Proinnsias in Howth will help you free them.",
           "Go to Chief Proinnsias in the centre hut at Howth.",
           [step(INTERACT, h("Chief Proinnsias"), "Report to Chief Proinnsias in the Circle of Howth.",
                 "The slave camp lies over the hills east of the water. Kill the guards and the master; he carries the key."),
            step(KILL, h("Sheevra slave guard"), "Kill the Sheevra camp guards.", "One guard falls."),
            step(KILL, h("Sheevra slave guard"), "Kill the second guard.", "The second guard falls. The slave master comes out."),
            step(KILL, h("Sheevra Slave Master"), "Kill the Sheevra Slave Master and take his shackle key.",
                 "The slave master falls, and his key is yours.", item="dr_epic_shackle_key"),
            step(DELIVER, h("Hibernian prisoner"), "Free the Hibernian prisoner with the shackle key.",
                 "Free! We will make for Howth. Tell the chief to expect us.", collect="dr_epic_shackle_key"),
            step(INTERACT, h("Chief Proinnsias"), "Warn Chief Proinnsias in Howth to expect the freed prisoners.",
                 "We will have food and fires ready. Go and tell Dian Cecht."),
            step(FINISH, DC, "Return to Dian Cecht in Mag Mell.")],
           "They are free, <Player>. Take this cloak."),
        ch(4, "Mining for Information", "report",
           "Overseer Camlin sends a [report] on the silver mines to the Siabra, <Player>. We will send our own.",
           "Kill Overseer Camlin north of the Sheevra village and take his report to Chief Proinnsias.",
           [step(KILL, h("Overseer Camlin"), "Kill Overseer Camlin north of the Sheevra village and take his report.",
                 "Camlin falls; his report names every guard in the mines.", item="dr_epic_camlin_report"),
            step(DELIVER, h("Chief Proinnsias"), "Bring the report to Chief Proinnsias in Howth.",
                 "Good. My scribe will copy it with a few changes. Speak with me again.", collect="dr_epic_camlin_report"),
            step(INTERACT, h("Chief Proinnsias"), "Speak with Chief Proinnsias again.",
                 "Here is the forgery. The Siabra messenger waits south of the village. Give it to him as if you were Camlin's runner.",
                 item="dr_epic_forged_report"),
            step(DELIVER, h("Siabra Messenger"), "Give the forged report to the Siabra Messenger south of the Sheevra village.",
                 "The messenger takes it without a second look and hurries off.", collect="dr_epic_forged_report"),
            step(FINISH, DC, "Return to Dian Cecht in Mag Mell.")],
           "The Siabra will guard the wrong tunnels, <Player>. Take this ring."),
    ],
}

# ---------------------------------------------------------------- Brigit
BR = tnn("Brigit")
BRIGIT_PATH = {
    "key": "brigit", "giver": "Brigit", "region": 201, "place": None,
    "rewards": {
        "Animist":    ["lv46797", "lv46798", "lv46799", "lv46800", "lv46801"],
        "Bainshee":   ["lv46813", "lv46814", "lv46815", "lv46816", "lv46817"],
        "Valewalker": ["lv46789", "lv46790", "lv46791", "lv46792", "lv46793"],
        "Vampiir":    ["lv46805", "lv46806", "lv46807", "lv46808", "lv46809"],
    },
    "items": [("dr_epic_spirit_essence", "cq_ebony_fellwood_heart", "Spirit Essence"),
              ("dr_epic_inscribed_ring", "cq_ebony_fellwood_heart", "Inscribed Ring"),
              ("dr_epic_rathil_confession", "cq_aegan_s_letter", "Rathil's Confession"),
              ("dr_epic_ritual_map", "cq_ajniollia_s_scrolls", "Map of the Ritual Sites"),
              ("dr_epic_assassin_belongings", "cq_ebony_fellwood_heart", "Assassin's Belongings"),
              ("dr_epic_pure_water", "cq_ebony_fellwood_heart", "Vial of Pure Water")],
    "spawns": [
        foe("fog phantom", "malicious spirit", (200, 327344, 443277, 5998), 11),
        friendly("mist wraith", "spirit of Cuchulainn's man", (200, 326444, 443277, 6042), 15, Realm=3),
        foe("fomorian militar", "Fomorian Sacrificer", (200, 275594, 447121, 5204), 21),
        foe("siog waylayer", "Fomorian assassin", (200, 391198, 538565, 5186), 23),
    ],
    "chapters": [
        ch(0, "The Legacy of Fragarach", "Fragarach",
           "<Player>, the sword [Fragarach] was lost long ago, and I mean to find it. First I need a spirit's essence.",
           "Take Channeler Garl's road to the Shrouded Isles. Celendir haunts the lakeshore north-east of the Grove of Domnann.",
           [step(KILL, "Celendir;181", "Find Celendir on the lakeshore north-east of the Grove of Domnann and take its essence.",
                 "Celendir fades, leaving a glowing spirit essence.", item="dr_epic_spirit_essence"),
            step(DELIVER, BR, "Bring the spirit essence to Brigit at Alainn Cuir.",
                 "Watch the centre of the room, <Player>... There. The essence shows the sword's last bearer. Speak with me again.",
                 collect="dr_epic_spirit_essence"),
            step(FINISH, BR, "Speak with Brigit again.")],
           "The search for Fragarach begins, <Player>. Take this jewel."),
        ch(1, "The Sword of Cuchulainn", "Cuchulainn",
           "The essence showed me [Cuchulainn], <Player>. His bones lie on the hill south of the Darkness Falls portal.",
           "Search the hill where he fell. The dead there may still talk.",
           [step(SEARCH, "", "Search Cuchulainn's resting place on the hill south of the Darkness Falls portal (/search).",
                 "The air turns cold. A malicious spirit rises from the grass!"),
            step(KILL, h("malicious spirit"), "Destroy the malicious spirit.", "The malicious spirit is gone. A gentler ghost waits nearby."),
            step(INTERACT, h("spirit of Cuchulainn's man"), "Speak to the spirit of Cuchulainn's man.",
                 "Fragarach? A blademaster stole it from his hand. Take this ring; it bears the thief's mark.",
                 item="dr_epic_inscribed_ring"),
            step(DELIVER, BR, "Bring the inscribed ring to Brigit.",
                 "The mark of Rathil O'Carolan, the light-fingered blademaster. Speak with me again.", collect="dr_epic_inscribed_ring"),
            step(FINISH, BR, "Speak with Brigit again.")],
           "A thief's name at last, <Player>. Wear this belt.",
           searches=[search(1, "You kneel among the old bones.", (200, 326644, 443277))]),
        ch(2, "The Light-Fingered Blademaster", "Rathil",
           "[Rathil] O'Carolan camps south-east of the Parthanan farm, <Player>. Beat the truth out of him.",
           "Find Rathil west of Darkness Falls and make him talk. Bring friends.",
           [step(KILL, h("Rathil O'Carolan"), "Find Rathil O'Carolan south-east of the Parthanan farm and beat him until he talks.",
                 "Rathil yields: 'I sold it! I sold Fragarach to Cethlenn! Take my word in writing, only stop!'",
                 item="dr_epic_rathil_confession"),
            step(DELIVER, BR, "Bring Rathil's confession to Brigit.", "Cethlenn, the Fomorian. Then it is worse than I feared. Speak with me again.",
                 collect="dr_epic_rathil_confession"),
            step(FINISH, BR, "Speak with Brigit again.")],
           "Cethlenn has the sword, <Player>. Take this bracer."),
        ch(3, "Following Fragarach", "ritual",
           "Cethlenn's Fomorians use Fragarach in a [ritual], <Player>. The hermit south of Brynach knows their sites.",
           "Ask the Old Hermit south of Brynach for his map of the ritual sites.",
           [step(INTERACT, h("Old Hermit"), "Ask the Old Hermit south of Brynach for the map of the ritual sites.",
                 "Here. The freshest site is the tall rock with the mushrooms in the Cliffs of Moher.", item="dr_epic_ritual_map"),
            step(SEARCH, "", "Go to the ritual stone in the Cliffs of Moher and /search it with the map.",
                 "The stone is wet with fresh blood. A Fomorian Sacrificer steps out of the rocks!"),
            step(KILL, h("Fomorian Sacrificer"), "Kill the Fomorian Sacrificer.", "The sacrificer falls. Tell Brigit what you saw."),
            step(FINISH, BR, "Report the fresh sacrifice to Brigit at Alainn Cuir.")],
           "Fresh blood. They are close, <Player>. Take this cloak.",
           searches=[search(2, "You unroll the hermit's map at the stone.", (200, 274894, 447121))]),
        ch(4, "Reprisal", "assassin",
           "A Fomorian [assassin] came for me in the night, <Player>. Find him.",
           "He hides in the south-west of the Valley of Bri Leith. Kill him, keep his belongings, and bring pure water from a mist sheerie.",
           [step(KILL, h("Fomorian assassin"), "Hunt down the Fomorian assassin in the south-west of the Valley of Bri Leith.",
                 "The assassin falls. You take his belongings.", item="dr_epic_assassin_belongings"),
            step(KILL, h("mist sheerie"), "Kill a mist sheerie for a vial of pure water.", "The sheerie dissolves into a vial of pure water.",
                 item="dr_epic_pure_water"),
            step(DELIVER, tnn("Lobais"), "Bring the assassin's belongings to Lobais at Alainn Cuir.",
                 "There is a note in here, written in a hidden hand. Pure water will show it.", collect="dr_epic_assassin_belongings"),
            step(DELIVER, tnn("Lobais"), "Give the vial of pure water to Lobais.",
                 "There: 'Cethlenn pays on delivery, at the abandoned mine north of Caille.' Tell Brigit.", collect="dr_epic_pure_water"),
            step(FINISH, BR, "Return to Brigit at Alainn Cuir.")],
           "The abandoned mine. Now we can strike, <Player>. Take this ring."),
    ],
}

# ---------------------------------------------------------------- Fagan
FG = h("Fagan")
FAGAN_PATH = {
    "key": "fagan", "giver": "Fagan", "region": 200, "place": None,
    "rewards": {
        "Bard":       ["lv46765", "lv46766", "lv46767", "lv46768", "lv46769"],
        "Champion":   ["lv46741", "lv46742", "lv46743", "lv46744", "lv46745"],
        "Enchanter":  ["lv46709", "lv46710", "lv46711", "lv46712", "lv46713"],
        "Nightshade": ["lv46733", "lv46734", "lv46735", "lv46736", "lv46737"],
    },
    "items": [("dr_epic_sprite_message", "cq_aegan_s_letter", "Sprite's Message"),
              ("dr_epic_siabra_insignia", "cq_ebony_fellwood_heart", "Siabra Insignia"),
              ("dr_epic_ultan_scroll", "cq_ajniollia_s_scrolls", "Ultan's Scroll"),
              ("dr_epic_moonstone_shard", "cq_ebony_fellwood_heart", "Moonstone Shard"),
              ("dr_epic_kirwyn_head", "cq_ebony_fellwood_heart", "Kirwyn's Head")],
    "spawns": [
        foe("siabra archer", "Rhaegit", (200, 319501, 440978, 5744), 11),
    ],
    "chapters": [
        ch(0, "The Treasures of Tir na mBeo", "treasures",
           "<Player>, someone is after the [treasures] of Tir na mBeo, and a mad sprite has heard who.",
           "The Mad Sprite hides in the trees south of Tir na Nog's east gate. Get its message.",
           [step(INTERACT, h("Mad Sprite"), "Find the Mad Sprite in the trees south of Tir na Nog's east gate.",
                 "Moonstone, moonstone, Siabra want the moonstone! Take the message to the man in Mag Mell, take it!",
                 item="dr_epic_sprite_message"),
            step(DELIVER, FG, "Bring the sprite's message to Fagan in Mag Mell.", "The Moonstone. I feared as much. Speak with me again.",
                 collect="dr_epic_sprite_message"),
            step(FINISH, FG, "Speak with Fagan again.")],
           "The Siabra want the Moonstone, <Player>. Take this jewel."),
        ch(1, "Assessing the Threat", "threat",
           "We must assess the [threat], <Player>. The Siabra have a camp north-west of Ardee.",
           "Kill Rhaegit, the camp's leader, and bring me his insignia.",
           [step(KILL, h("Rhaegit"), "Kill Rhaegit at the Siabra camp south-west of Darkness Falls.",
                 "Rhaegit falls; his insignia bears a moonstone.", item="dr_epic_siabra_insignia"),
            step(DELIVER, FG, "Bring Rhaegit's insignia to Fagan.", "A moonstone on their insignia. They are organised. Speak with me again.",
                 collect="dr_epic_siabra_insignia"),
            step(FINISH, FG, "Speak with Fagan again.")],
           "Now we know their mark, <Player>. Wear this belt."),
        ch(2, "Settling the Score", "score",
           "Time to settle the [score] with the Siabra, <Player>. Chieftain Ultan leads them.",
           "Ultan camps north-east of the Parthanan farm. Kill him and take his scroll to Lobais at Alainn Cuir.",
           [step(KILL, h("Chieftain Ultan"), "Kill Chieftain Ultan north-east of the Parthanan farm.",
                 "Ultan falls; a scroll in an old script is tucked in his belt.", item="dr_epic_ultan_scroll"),
            step(DELIVER, tnn("Lobais"), "Take Ultan's scroll to Lobais at Alainn Cuir for translation.",
                 "It names a search party sent to the withered grove across from Connla. Tell Fagan.", collect="dr_epic_ultan_scroll"),
            step(FINISH, FG, "Bring the translation to Fagan in Mag Mell.")],
           "A search party. We will follow it, <Player>. Take this bracer."),
        ch(3, "A Ring and a Prayer", "Moonstone",
           "The search party went after the [Moonstone], <Player>, and found Srandamar.",
           "Srandamar guards a hoard on the river's east bank in the north-east of the Shannon Estuary. Defeat him and search his hoard.",
           [step(KILL, h("Srandamar"), "Defeat Srandamar on the river's east bank.", "Srandamar falls. His hoard lies open."),
            step(SEARCH, "", "Search Srandamar's hoard (/search).", "Among the coins lies a shard of moonstone.",
                 item="dr_epic_moonstone_shard"),
            step(DELIVER, FG, "Bring the moonstone shard to Fagan.",
                 "A shard of the Moonstone. Kirwyn, the elf lord of the dead grove, must have the rest. Speak with me again.",
                 collect="dr_epic_moonstone_shard"),
            step(FINISH, FG, "Speak with Fagan again.")],
           "Kirwyn. I should have known, <Player>. Take this cloak.",
           searches=[search(2, "You dig through Srandamar's hoard.", (200, 345387, 617309))]),
        ch(4, "The Elf Lord's Vengeance", "vengeance",
           "Kirwyn swears [vengeance] on Mag Mell, <Player>. We strike first.",
           "Win a lucky charm from a luricaduane across the river from Howth, then kill Kirwyn in the dead grove across from Connla.",
           [step(KILL, h("Luricaduane"), "Kill a luricaduane across the river from Howth and take its lucky charm.",
                 "The luricaduane falls. Its charm will keep you safe."),
            step(KILL, h("Kirwyn"), "Kill Kirwyn in the dead grove across from Connla and take his head.",
                 "Kirwyn falls.", item="dr_epic_kirwyn_head"),
            step(DELIVER, FG, "Bring Kirwyn's head to Fagan in Mag Mell.", "The elf lord is dead. Speak with me again.",
                 collect="dr_epic_kirwyn_head"),
            step(FINISH, FG, "Speak with Fagan again.")],
           "Mag Mell is safe, <Player>. Take this ring."),
    ],
}

PATHS = [TORRANCE_PATH, DIANCECHT_PATH, BRIGIT_PATH, FAGAN_PATH]


def edits(path):
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in path["items"]]
    if path["place"]:
        out.append(path["place"])
    out += path["spawns"]
    prev = ""
    for c in path["chapters"]:
        c = dict(c, after=prev)
        for cls, rewards in path["rewards"].items():
            if c["index"] >= len(rewards):
                continue
            reward = rewards[c["index"]]
            out.append({"table": "DataQuest", "insert": quest_row(c, cls, reward, path["giver"], path["region"]),
                        "unless": {"Name": c["name"], "StartName": path["giver"], "AllowedClasses": [cls]},
                        "why": f"{c['name']} (city epic {c['index'] + 1}, level {c['min']}) for {cls}: reward {reward}"})
        prev = c["name"]
    return out


def main():
    for path in PATHS:
        classes = ", ".join(path["rewards"])
        names = ", ".join(c["name"] for c in path["chapters"])
        placed = f"{path['giver']} placed; " if path["place"] else ""
        doc = {"about": f"Hibernia city epics 1-5 from {path['giver']} for {classes}: {names}. {placed}the missing "
                        f"contacts and foes placed as plain NPCs; quest items added. Chapter 6 needs an instance and is "
                        f"not here. DR-659 / D8.",
               "issue": "DR-659", "edits": edits(path)}
        out = Path(__file__).with_name(f"city-epic-hib-{path['key']}-{DATE}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(out.name, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
