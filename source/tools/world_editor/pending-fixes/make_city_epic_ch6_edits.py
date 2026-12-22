"""Writes city-epic-ch6-{alb,mid,hib}-2026-12-21.edits.json: chapter 6 (level 30) of all twelve city epic paths.

DR-659 / board D8, from Codex's walkthroughs (Research/Sources/Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/,
the Level 30 sections). Live ran these in group instances; here they are fixed encounters in each realm's "30 dungeon",
which the 1.130 client ships and our world already lists, empty: 326 (Albion), 328 (Midgard), 325 (Hibernia).

Each dungeon is four separate areas, one per path. The client's own dat<zone>.mpk/zonejump.csv names every exit:
    326  alb30epicvault (702), alb30epictoz0 (699, Ardrya), alb30epicmorrys (700), alb30epicansgar (701)
    328  mid30epicvis siv (688), guri (691), sigyn (692), magna (693); Ingmar's archived spot 18368,30170 is in magna's area
    325  hib30epic to z202 (684, the grove), z201 (686, the Silvermine cliff), z206 (685 and 687, Valley of Bri Leith)
Which of 685 and 687 is whose is our reading: 685's area is built from mine rooms (Cethlenn's abandoned mine), 687's from
cave tunnels (Danyc's tunnels). Players arrive beside the exit; the boss is in the area's farthest open room. Spots were
picked and path-checked on navmeshes built for the zones (Source/artifacts/epic30-navmesh-2026-12-21).

Plain DataQuest has no /use, /turn or group instance: the wand, key, brooch, charm, rod, report and stone become a
teleporter NPC at the walkthrough's entrance, and another inside sends the player back. The client's exit circles work too
(ZonePoint rows). Morrys's surrender becomes a kill. The dialogue is ours.

Rewards: each class's jewel (the item after its chapter 5 reward). Chapter 7 (level 35) now waits for chapter 6 instead of
chapter 5. Maulers are left out: their path stops at chapter 1.

    python make_city_epic_ch6_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, quest_row, search, step
from make_city_epic_midgard_edits import foe, friendly
from make_city_epic_shared_edits import CLASSES, port_row, porter

DATE = "2026-12-21"
XP = 23119656                       # archive award lines at level 30
CH7 = {"alb": "A New Threat", "mid": "Visions of Red", "hib": "A Foot in the Door"}
NOTE, THING = "cq_aegan_s_letter", "cq_ebony_fellwood_heart"
BOSS, GUARD = 35, 31


def enemy(like, name, at, level):
    """foe(), also for a look copied from a realm NPC."""
    f = foe(like, name, at, level)
    f["set"]["Realm"] = 0
    return f


def path(key, giver, region, name, keyword, offer, accept, steps, finish, dungeon, exit_id, wing, wing_porter, spawns,
         entry, items=(), searches=()):
    return dict(key=key, giver=giver, region=region, dungeon=dungeon, exit_id=exit_id, wing=wing, wing_porter=wing_porter,
                spawns=spawns, entry=entry, items=list(items),
                chapter={"name": name, "min": 30, "xp": XP, "keyword": keyword, "offer": offer, "accept": accept,
                         "steps": steps + [step(FINISH, f"{giver};{region}", f"Return to {giver}.")],
                         "finish": finish, "searches": list(searches)})


# entry: (look, name, spot of the teleporter, keyword, where a returning player lands); None as spot = the teleporter is there
NIMUE = "Lady Nimue;1"
KUSTAN, NARUDOS, DOSTRAM = "Bishop Kustan;10", "Master Narudos;10", "Dostram;10"
ALB = [
    path("vaul", "Sir Amren", 10, "General Vaul's Last Stand", "Vaul",
         "<Player>, there is no doubt left. General [Vaul] has sold us to the druids, and he must be stopped.",
         "Lady Nimue has found where he hides. Meet her at the pond north of Nob's stable in Camelot Hills, and bring friends.",
         [step(INTERACT, NIMUE, "Speak with Lady Nimue at the pond north of Nob's stable in Camelot Hills.",
               "Vaul has gone to ground with his drakorans and druids. My handmaiden can send you to [the hidden lair]. "
               "Bring me whatever he carries."),
          step(KILL, "General Vaul;326", "Ask the Handmaiden of the Lake for [the hidden lair], fight past the drakorans "
                                         "and druids, and kill General Vaul.",
               "Vaul falls. A sealed parchment slips from his coat.", item="dr_epic_vaul_parchment"),
          step(DELIVER, NIMUE, "Bring the mysterious parchment to Lady Nimue.",
               "This is an old hand, older than Vaul. Someone was giving him orders. Tell Sir Amren he is dead.",
               collect="dr_epic_vaul_parchment")],
         "Vaul was a friend once. Take this jewel, <Player>, and pray we never see another like him.",
         326, 702, (27582, 32988, 10656), (27692, 32988, 10655),
         [enemy("drakoran fighter", "Vaul's drakoran", (326, 29822, 33884, 10673), GUARD),
          enemy("drakoran fighter", "Vaul's drakoran", (326, 31294, 33884, 10622), GUARD),
          enemy("druid seeker", "Vaul's druid", (326, 32574, 34396, 10656), GUARD),
          enemy("druid seeker", "Vaul's druid", (326, 34110, 34332, 10655), GUARD),
          enemy("General Vaul", "General Vaul", (326, 35198, 31644, 10907), BOSS)],
         ("Lady Nimue", "Handmaiden of the Lake", None, "the hidden lair", (1, 574097, 498308, 2427)),
         [("dr_epic_vaul_parchment", NOTE, "Mysterious Parchment")]),
    path("morrys", "Dostram", 10, "Into the Serpent's Lair", "serpent",
         "<Player>, we know where Morrys the Snake sleeps. It is time to walk into the [serpent]'s lair.",
         "The way in is in Camelot itself. Search the nook by the church and the eastern wall for a loose brick.",
         [step(SEARCH, "", "Search the nook by the church and the eastern wall of Camelot for a loose brick.",
               "One brick turns under your hand, and part of the wall swings inward. Dostram's lookout steps out of the dark."),
          step(KILL, "Morrys the Snake;326", "Ask Dostram's Lookout for [the serpent's lair], clear the rogues and defeat "
                                             "Morrys the Snake.",
               "Morrys drops his blades. 'Enough! The guild is yours. I was only ever paid to keep you busy.'")],
         "Paid to keep us busy? I will look into who was paying. This jewel is yours, <Player>.",
         326, 700, (28222, 31452, 16003), (28332, 31452, 16003),
         [enemy("bandit henchman", "serpent rogue", (326, 29822, 32348, 16049), GUARD),
          enemy("bandit henchman", "serpent rogue", (326, 31102, 31836, 15933), GUARD),
          enemy("bandit henchman", "serpent rogue", (326, 32062, 32028, 16003), GUARD),
          enemy("bandit henchman", "serpent rogue", (326, 34174, 31644, 15750), GUARD),
          enemy("Dostram", "Morrys the Snake", (326, 35390, 30236, 15747), BOSS)],
         ("bandit henchman", "Dostram's Lookout", (10, 38981, 27696, 8319), "the serpent's lair", (10, 38835, 27342, 8319)),
         searches=[search(1, "You run your fingers along the old bricks.", (10, 38981, 27696))]),
    path("ardrya", "Master Narudos", 10, "Into the Spider's Lair", "spider",
         "<Player>, Ardrya's web is cut, but the [spider] still sits in her lair.",
         "Gather your friends. My apprentice will hold the way open to Ardrya's lair. Bring me her documents.",
         [step(KILL, "Ardrya;326", "Ask Narudos's Apprentice, beside Master Narudos, for [the spider's lair] and kill Ardrya.",
               "Ardrya crumples. The chest behind her stands unlocked."),
          step(SEARCH, "", "Search the chest in Ardrya's chamber for her documents.",
               "Under a false bottom lies a bundle of letters.", item="dr_epic_ardrya_documents"),
          step(DELIVER, NARUDOS, "Bring Ardrya's documents to Master Narudos.",
               "These are letters from a patron, unsigned. Speak with me again.", collect="dr_epic_ardrya_documents")],
         "Ardrya is dead, and the Academy can sleep. Take this jewel, <Player>.",
         326, 699, (32766, 34844, 12712), (32876, 34844, 12715),
         [enemy("Ardrya's zombie", "Ardrya's servant", (326, 34558, 34396, 12704), GUARD),
          enemy("Ardrya's zombie", "Ardrya's servant", (326, 35710, 33820, 12651), GUARD),
          enemy("Ardrya's channeler", "Ardrya's acolyte", (326, 37502, 33820, 12395), GUARD),
          enemy("Magess Cormac", "Ardrya", (326, 39166, 34332, 12125), BOSS)],
         ("Magess Cormac", "Narudos's Apprentice", (10, 33804, 31067, 7958), "the spider's lair", (10, 33705, 31356, 7992)),
         [("dr_epic_ardrya_documents", NOTE, "Ardrya's Documents")],
         [search(2, "You lift the lid of the chest.", (326, 40062, 34332))]),
    path("ansgar", "Bishop Kustan", 10, "Closing the Way", "portal",
         "<Player>, Ansgar has opened a [portal] for the dead. It must be closed.",
         "My acolyte can send you to Ansgar's lair. Kill his pet first: while it lives, he hides behind his barrier.",
         [step(KILL, "Ansgar's pet;326", "Ask Kustan's Acolyte, beside Bishop Kustan, for [Ansgar's lair], go through the "
                                         "spectral defenders and kill Ansgar's pet.",
               "The beast fades, and the barrier fades with it."),
          step(KILL, "Ansgar;326", "Kill Ansgar and close the portal.",
               "Ansgar falls. The portal folds in on itself and is gone.")],
         "The way is closed. Church and Temple both owe you, <Player>. Take this jewel.",
         326, 701, (34430, 37852, 21638), (34558, 37852, 21638),
         [enemy("spectral Briton invader", "spectral defender", (326, 32894, 37852, 21638), GUARD),
          enemy("spectral Briton invader", "spectral defender", (326, 31934, 37788, 21398), GUARD),
          enemy("spectral feline", "Ansgar's pet", (326, 31038, 37788, 21366), 33),
          enemy("Arawnite Messenger", "Ansgar", (326, 29630, 37788, 21368), BOSS)],
         ("Arawnite Messenger", "Kustan's Acolyte", (10, 38391, 27707, 8319), "Ansgar's lair", (10, 38481, 27456, 8319))),
]

SIV, MAGNA, SIGYN, GURI = (f"Visindakona {n};101" for n in ("Siv", "Magna", "Sigyn", "Guri"))
MID = [
    path("siv", "Visindakona Siv", 101, "Caught Redhanded", "Redhands",
         "<Player>, the Blodfelag answer to one man: Arngeir [Redhands]. The gods want him caught.",
         "Gudlor in Huginfel has been watching their hideout. Ask him where it is.",
         [step(INTERACT, "Gudlor;100", "Speak with Gudlor in Huginfel, in West Svealand.",
               "There is a concealed door at the Blodfelag camp west-northwest of here. My scout waits beside it with the "
               "key, and can take you into [the hideout]."),
          step(KILL, "Arngeir Redhands;328", "Find Gudlor's Scout at the Blodfelag camp west-northwest of Huginfel, ask for "
                                             "[the hideout] and kill Arngeir Redhands.",
               "Arngeir falls. A note is crushed in his red glove.", item="dr_epic_arngeir_note"),
          step(DELIVER, SIV, "Bring Arngeir's note to Visindakona Siv in Jordheim.",
               "He was taking orders after all. Speak with me again.", collect="dr_epic_arngeir_note")],
         "The Blodfelag have lost their head. Take this jewel, <Player>.",
         328, 688, (22261, 31934, 9123), (22261, 32044, 9123),
         [enemy("blodfelag svard", "Redhands follower", (328, 21621, 30462, 9123), GUARD),
          enemy("blodfelag svard", "Redhands follower", (328, 21621, 28926, 9123), GUARD),
          enemy("blodfelag svard", "Redhands follower", (328, 22261, 26430, 9151), GUARD),
          enemy("blodfelag svard", "Redhands follower", (328, 19509, 26494, 9578), GUARD),
          enemy("blodfelag wolfwarrior", "Arngeir Redhands", (328, 18037, 27390, 9635), BOSS)],
         ("Garon", "Gudlor's Scout", (100, 688851, 776367, 6282), "the hideout", (100, 688851, 776517, 6282)),
         [("dr_epic_arngeir_note", NOTE, "Arngeir's Note")]),
    path("magna", "Visindakona Magna", 101, "Eliminating Ingmar", "Ingmar",
         "<Player>, Matillo's babble was true. There is a man named [Ingmar], and he drives the tomte against us.",
         "Dwarven Guard Eske stands at Audliten. He has a report on Ingmar's lair. Go to him.",
         [step(INTERACT, "Dwarven Guard Eske;100", "Speak with Dwarven Guard Eske at Audliten, in East Svealand.",
               "Ingmar is under the tomte fortress, northeast of Nisse's Lair. One of my guards watches the door and can "
               "take you into [Ingmar's lair]."),
          step(KILL, "Ingmar;328", "Find Eske's Guard at the tomte fortress northeast of Nisse's Lair, ask for [Ingmar's "
                                   "lair] and kill Ingmar.",
               "Ingmar falls. Beneath his cloak is a letter with a strange seal.", item="dr_epic_ingmar_letter"),
          step(DELIVER, MAGNA, "Bring the mysterious letter to Visindakona Magna in Jordheim.",
               "So Ingmar was not alone after all. Speak with me again.", collect="dr_epic_ingmar_letter")],
         "Ingmar is gone, and the tomte are only tomte again. Take this jewel, <Player>.",
         328, 693, (34613, 38206, 9250), (34503, 38206, 9251),
         [enemy("tomte guard", "tomte zealot", (328, 32053, 39038, 9214), GUARD),
          enemy("tomte guard", "tomte zealot", (328, 30133, 39038, 9113), GUARD),
          enemy("tomte guard", "tomte zealot", (328, 29045, 38654, 8944), GUARD),
          enemy("tomte jager", "Ingmar's guard", (328, 28533, 35902, 9074), GUARD),
          enemy("tomte jager", "Ingmar's guard", (328, 26805, 36350, 9255), GUARD),
          enemy("Garon", "Ingmar", (328, 26549, 37886, 9102), BOSS)],
         ("Dwarven Guard Eske", "Eske's Guard", (100, 763222, 782606, 4939), "Ingmar's lair", (100, 763372, 782606, 4939)),
         [("dr_epic_ingmar_letter", NOTE, "Ingmar's Letter")]),
    path("sigyn", "Visindakona Sigyn", 101, "Finding Freyvid", "Freyvid",
         "<Player>, the svartalf plans were in [Freyvid]'s hand. We must find him before he finds us.",
         "Finni, the hunter at Fort Atla, has tracked him. Ask him where to look.",
         [step(INTERACT, "Finni;100", "Speak with Finni in the northeast hut at Fort Atla, in Gotar.",
               "Nymvayas's tower, southwest of the meandering ruins. Take three or four friends. My partner waits at the "
               "doors and can take you into [the tower]."),
          step(KILL, "Freyvid;328", "Find Finni's Partner at Nymvayas's tower, ask for [the tower] and kill Freyvid.",
               "Freyvid falls. A letter burns at one corner in his hand; you stamp it out.", item="dr_epic_freyvid_letter"),
          step(DELIVER, SIGYN, "Bring the mysterious letter to Visindakona Sigyn in Jordheim.",
               "The seal is the same one my sisters have seen. Speak with me again.", collect="dr_epic_freyvid_letter")],
         "Freyvid is found and finished. Take this jewel, <Player>.",
         328, 692, (26549, 31934, 10655), (26659, 31934, 10656),
         [enemy("svartalf hunter", "Freyvid's svartalf", (328, 27893, 32830, 10659), GUARD),
          enemy("svartalf hunter", "Freyvid's svartalf", (328, 30389, 33854, 10627), GUARD),
          enemy("svartalf thrall", "Freyvid's thrall", (328, 31349, 33918, 10618), GUARD),
          enemy("svartalf thrall", "Freyvid's thrall", (328, 34357, 34366, 10586), GUARD),
          enemy("Garon", "Freyvid", (328, 34613, 31358, 10940), BOSS)],
         ("Finni", "Finni's Partner", (100, 742296, 844616, 4745), "the tower", (100, 742296, 844316, 4745)),
         [("dr_epic_freyvid_letter", NOTE, "Freyvid's Letter")]),
    path("guri", "Visindakona Guri", 101, "Searching for Skelder", "Skelder",
         "<Player>, the vendo's shaman has a name now, and I have found his door. Will you go after [Skelder]?",
         "There is a hidden way beside the entrance to the Vendo Caverns. My seer waits there with an enchanted wand and can "
         "open [the hidden caverns]. Do not go alone.",
         [step(KILL, "Skelder;328", "Find Guri's Seer outside the Vendo Caverns in the Vale of Mularn, ask for [the hidden "
                                    "caverns] and kill Skelder.",
               "The shaman falls. A letter is tied among the bones at his belt.", item="dr_epic_skelder_letter"),
          step(DELIVER, GURI, "Bring the mysterious letter to Visindakona Guri in Jordheim.",
               "Vendo do not write letters. Someone wrote this to him. Speak with me again.",
               collect="dr_epic_skelder_letter")],
         "Skelder is dead, but his master is not. Take this jewel, <Player>.",
         328, 691, (33141, 30782, 10021), (33141, 30892, 10005),
         [enemy("vendo warrior", "vendo marauder", (328, 31541, 29822, 10264), GUARD),
          enemy("vendo warrior", "vendo marauder", (328, 29109, 29182, 10269), GUARD),
          enemy("vendo warrior", "vendo marauder", (328, 27125, 29182, 10220), GUARD),
          enemy("vendo shaman", "Skelder", (328, 27637, 27134, 9944), BOSS)],
         ("Garon", "Guri's Seer", (100, 778630, 679204, 6601), "the hidden caverns", (100, 778736, 679110, 6578)),
         [("dr_epic_skelder_letter", NOTE, "Skelder's Letter")]),
]

CATHBAD, LOBAIS, RASA = "Cathbad;200", "Lobais;201", "Keeper Rasa;200"
HIB = [
    path("druids", "Druid Torrance", 201, "Downfall of the Dark Druids", "elders",
         "<Player>, the seal is broken and the Draoi Dorcha's grove lies open. Their [elders] must fall.",
         "Cathbad in Howth has made ready for the assault. Go to him.",
         [step(INTERACT, CATHBAD, "Speak with Cathbad in Howth.",
               "The way in is a grove of dead trees in the Shannon Estuary. My apprentice holds the wand there and can open "
               "[the grove]. Lurraent, Aethin and Owain must all die."),
          step(KILL, "Lurraent;325", "Find Cathbad's Apprentice at the dead trees in the Shannon Estuary, ask for [the "
                                     "grove] and kill the elder Lurraent.", "Lurraent falls. Two elders remain."),
          step(KILL, "Aethin;325", "Kill the elder Aethin.", "Aethin falls. Only Owain is left."),
          step(KILL, "Owain;325", "Kill the elder Owain.",
               "Owain falls. In his sleeve is a sealed note, signed by Gweoran.", item="dr_epic_gweoran_note"),
          step(DELIVER, CATHBAD, "Bring Gweoran's note to Cathbad in Howth.",
               "Great Druid Gweoran left before you came. He was warned. Tell Torrance the elders are dead.",
               collect="dr_epic_gweoran_note")],
         "The Draoi Dorcha are finished, but Gweoran walks free. Take this jewel, <Player>.",
         325, 684, (10539, 10428, 2024), (10461, 10350, 2020),
         [enemy("Draoi Dorcha acolyte", "Draoi Dorcha guardian", (325, 11819, 10300, 2014), GUARD),
          enemy("Draoi Dorcha acolyte", "Draoi Dorcha guardian", (325, 11755, 11580, 2017), GUARD),
          enemy("dragonsworn druid", "Lurraent", (325, 13163, 12092, 1996), 33),
          enemy("dragonsworn druid", "Aethin", (325, 13355, 13436, 1964), 33),
          enemy("dragonsworn druid", "Owain", (325, 13355, 12796, 1698), BOSS)],
         ("Cathbad", "Cathbad's Apprentice", (200, 315820, 624150, 4988), "the grove", (200, 315608, 623938, 4995)),
         [("dr_epic_gweoran_note", NOTE, "Gweoran's Note")]),
    path("geddyn", "Dian Cecht", 200, "Reclaiming the Mines", "mines",
         "<Player>, the sheevra hold the silver [mines], and Nuada's silver hand with them.",
         "Chief Proinnsias in Howth has a plan to follow their prince inside. Speak with him.",
         [step(INTERACT, "Chief Proinnsias;200", "Speak with Chief Proinnsias in Howth.",
               "Crown Prince Geddyn goes in by a trapdoor in the cliffs of the Silvermine Mountains. My scout watches it "
               "with a brooch of shadows and can take you into [the silver mine]. Kill him and take back the hand."),
          step(KILL, "Crown Prince Geddyn;325", "Find Proinnsias's Scout at the cliffs in the northeast of the Silvermine "
                                                "Mountains, ask for [the silver mine] and kill Crown Prince Geddyn.",
               "Geddyn falls. Wrapped in his cloak is a hand of bright silver.", item="dr_epic_silver_hand"),
          step(INTERACT, "Chief Proinnsias;200", "Tell Chief Proinnsias in Howth that Geddyn is dead.",
               "Then the mines are ours again. Take the hand to Dian Cecht; he made it."),
          step(DELIVER, "Dian Cecht;200", "Bring Nuada's Silver Hand to Dian Cecht in Mag Mell.",
               "I had not hoped to hold it again. Speak with me once more.", collect="dr_epic_silver_hand")],
         "The king's hand is home. Take this jewel, <Player>, with my thanks.",
         325, 686, (14251, 20988, 4114), (14173, 21066, 4119),
         [enemy("sheevra swordsman", "Silver Hand guard", (325, 15083, 19644, 4099), GUARD),
          enemy("sheevra swordsman", "Silver Hand guard", (325, 14251, 16572, 3737), GUARD),
          enemy("sheevra swordsman", "Silver Hand guard", (325, 13995, 15996, 3865), GUARD),
          enemy("sheevra swordsman", "Silver Hand guard", (325, 14507, 14012, 3865), GUARD),
          enemy("sheevra chieftain", "Crown Prince Geddyn", (325, 15403, 13372, 3609), BOSS)],
         ("Tracker Tremain", "Proinnsias's Scout", (200, 380158, 555914, 8186), "the silver mine", (200, 380158, 556064, 8195)),
         [("dr_epic_silver_hand", THING, "Nuada's Silver Hand")]),
    path("cethlenn", "Brigit", 201, "Confronting Cethlenn", "Cethlenn",
         "<Player>, the assassin's note names a mine, and [Cethlenn] will be there with Fragarach.",
         "Lobais has translated the rest of the note. Speak with him here in Tir na Nog.",
         [step(INTERACT, LOBAIS, "Speak with Lobais in Tir na Nog.",
               "It speaks of a meeting place near Caille. Saraid lives there and knows every stone of the valley."),
          step(INTERACT, "Saraid;200", "Speak with Saraid in Caille, in the Valley of Bri Leith.",
               "The abandoned mine, north of here at the end of the valley. My ranger watches the fence and can show you "
               "into [the Fomorian lair]."),
          step(KILL, "Cethlenn;325", "Find Saraid's Ranger at the abandoned mine north of Caille, ask for [the Fomorian "
                                     "lair] and kill Cethlenn.",
               "Cethlenn falls, and Fragarach rings on the stone. A paychest stands behind her.", item="dr_epic_fragarach"),
          step(SEARCH, "", "Search the paychest behind Cethlenn.",
               "Among the coins is a note in Fomorian script.", item="dr_epic_fomorian_note"),
          step(DELIVER, LOBAIS, "Bring the Fomorian note to Lobais in Tir na Nog.",
               "It will take time to read, but one word is plain: invasion. Take the sword to Brigit.",
               collect="dr_epic_fomorian_note"),
          step(DELIVER, "Brigit;201", "Bring Fragarach to Brigit in Tir na Nog.",
               "The Answerer, after all these years. Speak with me again.", collect="dr_epic_fragarach")],
         "Fragarach is home. Take this jewel, <Player>; you have earned a place in its story.",
         325, 685, (20395, 19452, 3670), (20505, 19452, 3682),
         [enemy("fomorian militar", "Fomorian mercenary", (325, 20267, 17852, 3645), GUARD),
          enemy("fomorian militar", "Fomorian mercenary", (325, 20267, 17084, 3654), GUARD),
          enemy("fomorian militar", "Fomorian mercenary", (325, 18603, 17084, 3654), GUARD),
          enemy("fomorian scein", "Cethlenn", (325, 18219, 18620, 3395), BOSS)],
         ("Tracker Tremain", "Saraid's Ranger", (200, 415024, 489658, 1734), "the Fomorian lair", (200, 415024, 489258, 1760)),
         [("dr_epic_fragarach", THING, "Fragarach"), ("dr_epic_fomorian_note", NOTE, "Fomorian Note")],
         [search(4, "You lift the lid of the paychest.", (325, 19243, 18748))]),
    path("danyc", "Fagan", 200, "The Empyrean Dilemma", "Empyrean",
         "<Player>, our [Empyrean] friends are in trouble, and they are too proud to say so.",
         "Olane in Caille will tell you more than their elders would. Go to him.",
         [step(INTERACT, "Olane;200", "Speak with Olane in Caille, in the Valley of Bri Leith.",
               "Sioldar is missing. Keeper Rasa, at the huts northeast of here, thinks the siog have him."),
          step(INTERACT, RASA, "Speak with Keeper Rasa at the huts northeast of Caille.",
               "Chieftain Danyc took him. There are tunnels beside the Coruscating Mine, and my watcher there can send you "
               "into [Danyc's tunnels]. Bring Sioldar back to us."),
          step(KILL, "Chieftain Danyc;325", "Find Rasa's Watcher outside the Coruscating Mine, ask for [Danyc's tunnels] "
                                            "and kill Chieftain Danyc.",
               "Danyc falls. Someone calls out from the next chamber."),
          step(INTERACT, "Sioldar;325", "Find Sioldar in Danyc's tunnels and speak with him.",
               "Danyc is dead? Then I can walk out on my own feet. Tell Keeper Rasa I am coming."),
          step(INTERACT, RASA, "Tell Keeper Rasa that Sioldar is free.",
               "You have done what we would not ask. Take this moonstone to Fagan, so he knows our friendship is real.",
               item="dr_epic_radiant_moonstone"),
          step(DELIVER, "Fagan;200", "Bring the Radiant Moonstone to Fagan in Mag Mell.",
               "A moonstone! They do not give these lightly. Speak with me again.", collect="dr_epic_radiant_moonstone")],
         "The Empyreans will stand with us now. Take this jewel, <Player>.",
         325, 687, (10475, 19452, 2226), (10475, 19580, 2226),
         [enemy("siog seeker", "siog tribesman", (325, 11243, 18300, 2226), GUARD),
          enemy("siog seeker", "siog tribesman", (325, 10283, 16188, 2239), GUARD),
          enemy("siog seeker", "siog tribesman", (325, 11243, 14332, 2229), GUARD),
          enemy("siog waylayer", "Chieftain Danyc", (325, 11371, 15548, 1870), BOSS),
          friendly("Olane", "Sioldar", (325, 11371, 16316, 1882), 30, Realm=3)],
         ("Tracker Tremain", "Rasa's Watcher", (200, 397471, 488916, 7520), "Danyc's tunnels", (200, 397621, 489066, 7514)),
         [("dr_epic_radiant_moonstone", THING, "Radiant Moonstone")]),
]

REALMS = {"alb": (1, "Albion", ALB), "mid": (2, "Midgard", MID), "hib": (3, "Hibernia", HIB)}


def edits(key):
    realm, _, paths = REALMS[key]
    out = []
    if key == "hib":
        # Keeper Rasa is a quest contact (here and in Sile's Sight) but carried the hostile Empyrean faction and attacked a
        # level 30 visitor in the trial; the template would overwrite the row's own values, so the row leaves it.
        out.append({"table": "Mob", "where": {"Name": "Keeper Rasa", "Region": 200},
                    "set": {"NPCTemplateID": -1, "FactionID": 0, "AggroLevel": 0, "Flags": 16, "RoamingRange": 0},
                    "why": "Keeper Rasa attacked players who came to talk; now peaceful"})
    for p in paths:
        look, name, spot, keyword, back = p["entry"]
        out += [{"recipe": "item", "id": i, "like": like, "name": n} for i, like, n in p["items"]]
        wing, inside = (p["dungeon"],) + p["wing"], (p["dungeon"],) + p["wing_porter"]
        if spot:
            out.append(porter(look, name, spot, realm, name, "Say the word and I will take you there:"))
        out.append(port_row(name, keyword, realm, wing, f"dr659_{p['key']}_ch6_in"))
        home = f"Return: {name}"
        out.append(porter(look, name, inside, realm, home, "Whenever you are ready, I can send you [back]."))
        out.append(port_row(home, "back", realm, back, f"dr659_{p['key']}_ch6_out"))
        # the client's own exit circle beside the arrival point
        region, x, y, z = back
        out.append({"table": "ZonePoint", "insert": {"Id": p["exit_id"], "TargetX": x, "TargetY": y, "TargetZ": z,
                                                     "TargetRegion": region, "TargetHeading": 0, "SourceX": 0, "SourceY": 0,
                                                     "SourceZ": 0, "SourceRegion": 0, "Realm": 0, "ClassType": "",
                                                     "ZonePoint_ID": f"dr659-ch6-{p['exit_id']}"},
                    "unless": {"Id": p["exit_id"]}, "why": f"exit circle {p['exit_id']} in region {p['dungeon']}"})
        out += p["spawns"]
        for cls, giver, region, ch5, ch5_reward in CLASSES[key]:
            if giver != p["giver"]:
                continue
            c = dict(p["chapter"], after=ch5)
            reward = f"lv{ch5_reward + 1}"
            out.append({"table": "DataQuest", "insert": quest_row(c, cls, reward, giver, region),
                        "unless": {"Name": c["name"], "StartName": giver, "AllowedClasses": [cls]},
                        "why": f"{c['name']} (city epic 6, level 30) for {cls} from {giver}: reward {reward}"})
            out.append({"table": "DataQuest", "where": {"Name": CH7[key], "StartName": giver, "AllowedClasses": [cls],
                                                        "QuestDependency": ch5},
                        "set": {"QuestDependency": c["name"]},
                        "why": f"{CH7[key]} for {cls} now waits for chapter 6 ({c['name']}) instead of chapter 5"})
    return out


def main():
    for key, (_, realm, paths) in REALMS.items():
        titles = ", ".join(p["chapter"]["name"] for p in paths)
        n = sum(1 for c in CLASSES[key] if any(c[1] == p["giver"] for p in paths))
        assert n == len(CLASSES[key]), (key, n)
        doc = {"about": f"{realm} city epics chapter 6 at level 30 ({titles}) for {n} classes; each path has its own area of "
                        f"region {paths[0]['dungeon']} with a teleporter in and out and the client's exit circle; "
                        f"{CH7[key]} (chapter 7) now waits for chapter 6. DR-659 / D8.",
               "issue": "DR-659", "edits": edits(key)}
        out = Path(__file__).with_name(f"city-epic-ch6-{key}-{DATE}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(out.name, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
