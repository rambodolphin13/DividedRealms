"""Writes city-epic-mid-{siv,magna,sigyn,guri}-2026-12-20.edits.json: Midgard city epics 1-5 on all four Visindakona
paths.

DR-659 / board D8, from Codex's walkthroughs (Research/Sources/Quest-Catalog-2026-11-08/city-epic-walkthroughs-2026-12-19/
Midgard.md). The steps follow the walkthroughs, shortened where plain DataQuest has no matching step (disguises, /use
prompts and frightening become /search steps or kills); the dialogue is ours. Chapter 6 on each path needs an instance
and is not here. Mauler (Mid) gets chapter 1 only: its later rewards are not in the world.

    Siv    Warrior, Berserker, Hunter, Savage (Mauler chapter 1)   Whispers of Conflict .. Blodfelag Brouhaha
    Magna  Thane, Runemaster, Valkyrie                              Vision of the Visindakona .. Tomte Tumult
    Sigyn  Spiritmaster, Bonedancer, Warlock                        Stone of the Visindakona .. Svartalf Suppression
    Guri   Skald, Shadowblade, Healer, Shaman                       Carved in Bone .. Vendo Vengeance

The four Visindakonar stand in Jordheim's Temple of the Aesir (Jordheim zone offset 1,1). Every placed NPC is set to a
plain DOL.GS.GameNPC with no merchant list, so a copy never keeps a trainer's or merchant's job (the Albion lesson).

    python make_city_epic_midgard_edits.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_city_epic_amren_edits import DELIVER, FINISH, INTERACT, KILL, SEARCH, WHISPER, quest_row, search, step

DATE = "2026-12-20"
XP = [5120, 61440, 409600, 1966080, 5779914]
PLAIN = {"ClassType": "DOL.GS.GameNPC", "ItemsListTemplateID": None, "NPCTemplateID": -1, "Brain": ""}


def giver(name):
    return f"{name};101"


def m(name):
    return f"{name};100"


def ch(i, name, keyword, offer, accept, steps, finish, searches=()):
    return {"index": i, "name": name, "min": 5 * (i + 1), "xp": XP[i], "keyword": keyword, "offer": offer,
            "accept": accept, "steps": steps, "finish": finish, "searches": list(searches)}


def friendly(like, name, at, level=50, **extra):
    return {"recipe": "spawn", "like": like, "name": name, "level": level, "at": list(at) + [0],
            "set": dict(PLAIN, Flags=16, AggroLevel=0, RoamingRange=0, PathID="", **extra)}


def foe(like, name, at, level):
    return {"recipe": "spawn", "like": like, "name": name, "level": level, "at": list(at) + [0],
            "set": dict(PLAIN, Flags=0, AggroLevel=100, AggroRange=400, RespawnInterval=60)}


# ---------------------------------------------------------------- Siv
SIV = giver("Visindakona Siv")
SIV_PATH = {
    "key": "siv", "giver": "Visindakona Siv", "at": (101, 31853, 34674, 8031),
    "rewards": {
        "Warrior":   ["lv46878", "lv46879", "lv46880", "lv46881", "lv46882"],
        "Berserker": ["lv46870", "lv46871", "lv46872", "lv46873", "lv46874"],
        "Hunter":    ["lv46846", "lv46847", "lv46848", "lv46849", "lv46850"],
        "Savage":    ["lv46910", "lv46911", "lv46912", "lv46913", "lv46914"],
        "MaulerMid": ["lv57879"],
    },
    "items": [("dr_epic_merchant_vest", "cq_ebony_fellwood_heart", "Merchant Vest"),
              ("dr_epic_hound_message", "cq_aegan_s_letter", "Hound's Message"),
              ("dr_epic_loki_phial", "cq_ebony_fellwood_heart", "Phial of Loki Sight")],
    "spawns": [
        foe("blodfelag svard", "Fjolg", (100, 795500, 708300, 4761), 6),
        foe("blodfelag svard", "Svardfel", (100, 795700, 708300, 4761), 6),
        foe("blodfelag svard", "Muspel", (100, 795600, 708500, 4761), 6),
        foe("rabid wolfhound", "messenger hound", (100, 742914, 750744, 4610), 10),
        foe("blodfelag dreng", "Bjorgnerfell", (100, 760140, 751569, 4623), 12),
        friendly("Garon", "Siegloden", (100, 731180, 760250, 4615), 40),
        friendly("Olgara", "Varn", (100, 710083, 781606, 4713), 45),
        friendly("blodfelag dreng", "Banished Blodfelag", (100, 691308, 770527, 5696), 18, Realm=2),
        foe("blodfelag wolfwarrior", "Blodvakt", (100, 847600, 651684, 9262), 26),
        foe("blodfelag wolfwarrior", "Blodvakt", (100, 847900, 651684, 9262), 26),
    ],
    "chapters": [
        ch(0, "Whispers of Conflict", "vision",
           "<Player>, the gods have sent me a [vision] of blood on the road to Haggerfel. Will you look into it?",
           "Oslin waits by the bind stone in Mularn. He will dress you as a merchant; walk the road and see who comes.",
           [step(INTERACT, m("Oslin"), "Find Oslin by the Mularn bind stone.",
                 "Siv sent you. Put on this vest and walk the road toward Haggerfel like a merchant. Three of them have been robbing travelers there: Fjolg, Svardfel and Muspel.",
                 item="dr_epic_merchant_vest"),
            step(KILL, m("Fjolg"), "Walk the road toward Haggerfel in the merchant vest and kill the ambushers.", "Fjolg falls. Svardfel charges!"),
            step(KILL, m("Svardfel"), "Kill Svardfel.", "Svardfel falls. Arrows fly from the side: Muspel!"),
            step(KILL, m("Muspel"), "Kill Muspel, who shoots from the side of the road.", "The last ambusher falls. Return the vest to Oslin."),
            step(DELIVER, m("Oslin"), "Return the merchant vest to Oslin in Mularn.",
                 "Those three wore the colors of no clan, but they fought like soldiers. Tell Siv.", collect="dr_epic_merchant_vest"),
            step(FINISH, SIV, "Report the ambush to Visindakona Siv in Jordheim's temple.")],
           "Soldiers playing at banditry. My vision was true, <Player>. Take this jewel."),
        ch(1, "The Shadow of War", "war",
           "Someone is recruiting for a [war], <Player>, right under our noses in Svealand.",
           "Silvertone at the tavern in Vasudheim hears much. Ask him what troubles him.",
           [step(INTERACT, m("Silvertone"), "Find Silvertone in Vasudheim and ask what troubles him.",
                 "Hounds run messages along the road west to Audliten. Catch one coming back and bring me what it carries."),
            step(KILL, m("messenger hound"), "Intercept a messenger hound on the road west of Vasudheim.",
                 "The hound falls, a message tied to its collar.", item="dr_epic_hound_message"),
            step(DELIVER, m("Silvertone"), "Bring the hound's message to Silvertone.",
                 "Bjorgnerfell! The recruiter hides in the lone house west of Vasudheim. End him.", collect="dr_epic_hound_message"),
            step(KILL, m("Bjorgnerfell"), "Defeat Bjorgnerfell at the isolated house west of Vasudheim.", "The recruiter falls. Tell Siv."),
            step(FINISH, SIV, "Return to Visindakona Siv in Jordheim.")],
           "One recruiter fewer. Well done, <Player>."),
        ch(2, "Armed and Dangerous", "armed",
           "The recruits are being [armed], <Player>, and the weapons come from our own merchants.",
           "Armond sells weapons by the tents in Audliten. Whisper buyers to him and learn who has been buying.",
           [step(WHISPER, m("Armond"), "Find Armond by the tents in Audliten and /whisper buyers to him.",
                 "Buyers? Ask Josli beside me. She keeps the ledger, if she will speak.", advance="buyers"),
            step(WHISPER, m("Josli"), "/whisper ledger to Josli beside Armond.",
                 "I cannot say. Siegloden sanctioned those sales. Speak to him first.", advance="ledger"),
            step(INTERACT, m("Siegloden"), "Confront Siegloden in Audliten.",
                 "Sanctioned? Not to bandits. The trade stops now. The buyers left north with a pack horse: Thorsgir, Henrek and Skalheng."),
            step(KILL, m("Skalheng"), "Find the arms buyers on the road north-west of Audliten. Kill Skalheng first.", "Skalheng falls. Henrek is next."),
            step(KILL, m("Henrek"), "Kill Henrek.", "Henrek falls. Thorsgir remains."),
            step(KILL, m("Thorsgir"), "Kill Thorsgir.", "The arms buyers are dead. Return to Siv."),
            step(FINISH, SIV, "Return to Visindakona Siv in Jordheim.")],
           "No more weapons for the Blodfelag from our own stalls. Take this, <Player>."),
        ch(3, "Blodfelag Jailbreak", "jailbreak",
           "The Blodfelag keep one of their own captive, <Player>, and he may talk to us. Will you plan a [jailbreak]?",
           "Varn in northern Huginfel has a phial that lets you pass unseen. Go to him.",
           [step(INTERACT, m("Varn"), "Find Varn in northern Huginfel.",
                 "Drink this phial at the end of the path into the Blodfelag camp, and they will not see you. Then find the banished one.",
                 item="dr_epic_loki_phial"),
            step(SEARCH, "", "Walk to the end of the path into the Blodfelag camp and /search to drink the Phial of Loki Sight.",
                 "The phial's taste is bitter; the camp's guards look straight through you."),
            step(INTERACT, m("Banished Blodfelag"), "Speak to the banished Blodfelag captive in the camp.",
                 "You are not one of them. Good. Their Konung, Botolf Redhands, plans to march on Jordheim. Tell Varn."),
            step(INTERACT, m("Varn"), "Return to Varn in Huginfel.", "Botolf Redhands himself. Siv must hear this."),
            step(FINISH, SIV, "Return to Visindakona Siv in Jordheim.")],
           "Botolf Redhands. Then we know where to strike, <Player>. Wear this.",
           searches=[search(2, "You raise the phial to your lips.", (100, 691360, 770146))]),
        ch(4, "Blodfelag Brouhaha", "Botolf",
           "It is time to deal with Konung [Botolf] Redhands, <Player>. Bring friends.",
           "Botolf holds the back of the Blodfelag fortress with two of his Blodvakt. Kill them all.",
           [step(KILL, m("Blodvakt"), "Assault the back of the Blodfelag fortress and kill Botolf's Blodvakt.", "One Blodvakt falls."),
            step(KILL, m("Blodvakt"), "Kill the second Blodvakt.", "The second Blodvakt falls. Botolf roars."),
            step(KILL, m("Konung Botolf Redhands"), "Kill Konung Botolf Redhands.",
                 "Botolf gasps as he falls: 'My son... will finish this.'"),
            step(FINISH, SIV, "Bring Botolf's dying words to Visindakona Siv in Jordheim.")],
           "His son. So this is not over, <Player>, but you have done all I asked. Take this ring."),
    ],
}

# ---------------------------------------------------------------- Magna
MAGNA = giver("Visindakona Magna")
MAGNA_PATH = {
    "key": "magna", "giver": "Visindakona Magna", "at": (101, 31943, 34836, 8031),
    "rewards": {
        "Thane":      ["lv46862", "lv46863", "lv46864", "lv46865", "lv46866"],
        "Runemaster": ["lv46822", "lv46823", "lv46824", "lv46825", "lv46826"],
        "Valkyrie":   ["lv46894", "lv46895", "lv46896", "lv46897", "lv46898"],
    },
    "items": [("dr_epic_bothe_lantern", "cq_ebony_fellwood_heart", "Bothe's Lantern"),
              ("dr_epic_vidarl_payment", "cq_ebony_fellwood_heart", "Pouch of Coins"),
              ("dr_epic_burl_hammer", "cq_ebony_fellwood_heart", "Burl's Hammer"),
              ("dr_epic_windjammer_draught", "cq_ebony_fellwood_heart", "Draught of Unseelie Dread")],
    "spawns": [
        foe("tomte thug", "The Shadow", (100, 770600, 756050, 4600), 6),
        foe("tomte pillager", "tomte invader", (100, 722200, 758289, 4609), 11),
        foe("tomte pillager", "tomte invader", (100, 722450, 758289, 4544), 11),
        foe("tomte pillager", "tomte invader", (100, 722325, 758500, 4544), 11),
        foe("tomte skirmisher", "Tomte Sergeant", (100, 755810, 792500, 4649), 16),
        friendly("Val", "Viking Windjammer", (100, 736167, 790930, 4767), 45),
        foe("tomte aggressor", "Admiral Maeto", (100, 742270, 784500, 4494), 22),
        foe("tomte aggressor", "potentate guard", (100, 779100, 787618, 4485), 26),
        foe("tomte aggressor", "potentate guard", (100, 779400, 787618, 4356), 26),
        foe("tomte aggressor", "Potentate Matillo", (100, 779256, 787800, 4360), 27),
    ],
    "chapters": [
        ch(0, "Vision of the Visindakona", "services",
           "<Player>, I have seen a shadow stealing along the shore at Vasudheim. Will you offer your [services]?",
           "Bothe sells shields on a porch by the water in Vasudheim. His lantern shows what hides in shadow.",
           [step(INTERACT, m("Bothe"), "Find Bothe on his porch by the water in Vasudheim.",
                 "A thief who melts into shadow? Take my lantern and search the shore behind me.", item="dr_epic_bothe_lantern"),
            step(SEARCH, "", "Search the shore behind Bothe's porch with his lantern (/search).",
                 "The lantern's light catches a small figure: a tomte, the Shadow!"),
            step(KILL, m("The Shadow"), "Kill the Shadow, the tomte thief.", "The Shadow falls. Return Bothe's lantern."),
            step(DELIVER, m("Bothe"), "Return the lantern to Bothe.", "Light beats shadow every time. Tell Magna.", collect="dr_epic_bothe_lantern"),
            step(FINISH, MAGNA, "Report the thief's defeat to Visindakona Magna in Jordheim.")],
           "A tomte. They grow bold. Take this jewel, <Player>.",
           searches=[search(2, "You raise Bothe's lantern over the shore.", (100, 770491, 755867))]),
        ch(1, "Hammering the Tomte", "tomte",
           "The [tomte] are planning something, <Player>, and an informant knows what.",
           "Burl in Vasudheim pays the informant. Get the payment from him and take it to Vidarl by the bridge east of Audliten.",
           [step(INTERACT, m("Burl"), "Find Burl in Vasudheim and collect the informant's payment.",
                 "Here, take this to Vidarl by the bridge east of Audliten. He talks only when paid.", item="dr_epic_vidarl_payment"),
            step(DELIVER, m("Vidarl"), "Give the payment to Vidarl at the bridge east of Audliten.",
                 "The tomte gather at the tall pole west of Audliten. Burl has a hammer for such pests.", collect="dr_epic_vidarl_payment"),
            step(INTERACT, m("Burl"), "Return to Burl in Vasudheim for the hammer.", "Take my hammer and teach them manners.", item="dr_epic_burl_hammer"),
            step(KILL, m("tomte invader"), "Go to the tall pole west of Audliten and drive off the tomte invaders.", "One invader falls."),
            step(KILL, m("tomte invader"), "Drive off the tomte invaders.", "Another invader falls."),
            step(KILL, m("tomte invader"), "Drive off the last tomte invader.", "The last invader flees. Return to Magna."),
            step(FINISH, MAGNA, "Return to Visindakona Magna in Jordheim.")],
           "Hammered indeed. Take this, <Player>."),
        ch(2, "Tomte Dawn", "army",
           "The tomte are gathering an [army], <Player>. Vidarl may know where.",
           "Find Vidarl by the bridge east of Audliten and whisper army to him.",
           [step(WHISPER, m("Vidarl"), "Find Vidarl by the bridge east of Audliten and /whisper army to him.",
                 "Their army camps south, by the water. A sergeant leads them. Kill him and the rest will scatter.", advance="army"),
            step(KILL, m("Tomte Sergeant"), "Kill the Tomte Sergeant at the tomte camp in southern East Svealand.",
                 "The sergeant falls and his soldiers scatter. Tell Magna."),
            step(FINISH, MAGNA, "Report to Visindakona Magna in Jordheim.")],
           "Their dawn is postponed. Wear this, <Player>."),
        ch(3, "Tomte Tide", "tide",
           "Admiral Maeto leads the tomte [tide] up the river, <Player>.",
           "The Viking Windjammer at the south-west tower has a draught to frighten the admiral. Go to him.",
           [step(INTERACT, m("Viking Windjammer"), "Find the Viking Windjammer at the south-west tower of East Svealand.",
                 "Take this draught. Drink it near the admiral and he will see his worst fear.", item="dr_epic_windjammer_draught"),
            step(SEARCH, "", "Go near Admiral Maeto by the river forks and /search to drink the Draught of Unseelie Dread.",
                 "Your form twists into a nightmare. Admiral Maeto shrieks and draws his blade!"),
            step(KILL, m("Admiral Maeto"), "Defeat Admiral Maeto.", "The admiral falls into the river. Report to the Windjammer."),
            step(INTERACT, m("Viking Windjammer"), "Return to the Viking Windjammer.", "The tide turns. Magna will want to know."),
            step(FINISH, MAGNA, "Return to Visindakona Magna in Jordheim.")],
           "The admiral is gone. Take this cloak, <Player>.",
           searches=[search(2, "You uncork the draught.", (100, 742270, 783900))]),
        ch(4, "Tomte Tumult", "potentate",
           "One leader remains, <Player>: the tomte [potentate], Matillo, and his guard.",
           "Matillo waits with two guards on the island beyond the tomte camp. Bring friends and kill all three.",
           [step(KILL, m("potentate guard"), "Kill Potentate Matillo's guards.", "One guard falls."),
            step(KILL, m("potentate guard"), "Kill the second guard.", "The second guard falls. Matillo stands alone."),
            step(KILL, m("Potentate Matillo"), "Kill Potentate Matillo.", "Matillo falls, babbling about a man named Ingmar."),
            step(FINISH, MAGNA, "Bring Matillo's words to Visindakona Magna in Jordheim.")],
           "Ingmar. A name to remember, <Player>. Take this ring."),
    ],
}

# ---------------------------------------------------------------- Sigyn
SIGYN = giver("Visindakona Sigyn")
SIGYN_PATH = {
    "key": "sigyn", "giver": "Visindakona Sigyn", "at": (101, 31943, 34674, 8031),
    "rewards": {
        "Spiritmaster": ["lv46830", "lv46831", "lv46832", "lv46833", "lv46834"],
        "Bonedancer":   ["lv46838", "lv46839", "lv46840", "lv46841", "lv46842"],
        "Warlock":      ["lv46918", "lv46919", "lv46920", "lv46921", "lv46922"],
    },
    "items": [("dr_epic_dark_gem", "cq_ebony_fellwood_heart", "Dark Gem"),
              ("dr_epic_idora_crystal", "cq_ebony_fellwood_heart", "Scrying Crystal"),
              ("dr_epic_nymvayas_journal", "cq_ajniollia_s_scrolls", "Nymvayas's Journal"),
              ("dr_epic_coded_message", "cq_aegan_s_letter", "Coded Message"),
              ("dr_epic_invasion_plans", "cq_ajniollia_s_scrolls", "Svartalf Invasion Plans")],
    "spawns": [
        friendly("Barkeep Kaari", "troll fisherman", (151, 288300, 354800, 3507), 30),
        foe("yellowed skeleton", "restless skeleton", (151, 291775, 357700, 3311), 6),
        foe("svartalf guard", "Nymvayas's guard", (100, 767100, 722600, 4685), 11),
        foe("svartalf guard", "Nymvayas's guard", (100, 767400, 722600, 4685), 11),
        friendly("Olgara", "Mapmaker Salevia", (100, 749950, 814100, 4408), 40),
        foe("svartalf guard", "Nymvayas", (100, 744943, 845000, 4717), 17),
        foe("fallen troll", "Troll Fen Warden", (100, 732400, 861800, 8729), 21),
        foe("fallen troll", "Troll Fen Warden", (100, 732700, 861800, 8729), 21),
        foe("fallen troll", "Troll Fen Warden", (100, 732550, 862000, 8729), 21),
        foe("svartalf outcast", "Svartalf dissident", (100, 755400, 850800, 4513), 26),
        foe("svartalf outcast", "Svartalf dissident", (100, 756300, 850800, 4513), 26),
        foe("svartalf outcast", "Svartalf dissident", (100, 755400, 851700, 4365), 26),
        foe("svartalf outcast", "Svartalf dissident", (100, 754500, 850800, 4513), 26),
    ],
    "chapters": [
        ch(0, "Stone of the Visindakona", "stone",
           "<Player>, a dark [stone] has surfaced in Aegirhamn, and the dead walk near it.",
           "A troll fisherman by the water in Aegirhamn saw where it went. Ask him.",
           [step(INTERACT, "troll fisherman;151", "Find the troll fisherman by the water in Aegirhamn.",
                 "Stone? A skeleton carries it, south of town. It will not rest while it holds the thing."),
            step(KILL, "restless skeleton;151", "Kill the restless skeleton south of Aegirhamn.",
                 "The skeleton crumbles, and a dark gem rolls from its ribs.", item="dr_epic_dark_gem"),
            step(DELIVER, SIGYN, "Bring the dark gem to Visindakona Sigyn in Jordheim.",
                 "A svartalf focus stone. Someone is watching us. Speak with me again.", collect="dr_epic_dark_gem"),
            step(FINISH, SIGYN, "Speak with Visindakona Sigyn again.")],
           "You have done well, <Player>. Take this jewel."),
        ch(1, "Dark Spy Revelation", "spy",
           "A svartalf [spy] walks the Vale of Mularn dressed as a traveling merchant, <Player>.",
           "Find the traveling merchant in the south-west of the Vale of Mularn, then ask Scryer Idora for a crystal to unmask him.",
           [step(INTERACT, m("traveling merchant"), "Find the traveling merchant in the south-west of the Vale of Mularn.",
                 "Buying? No? Then move along, friend."),
            step(INTERACT, m("Scryer Idora"), "Ask Scryer Idora in the tower uphill to the north-east for a scrying crystal.",
                 "Hold this crystal near him and /search; his true face will show.", item="dr_epic_idora_crystal"),
            step(SEARCH, "", "Return to the traveling merchant and /search with the scrying crystal.",
                 "The merchant's face ripples into a svartalf's: Nymvayas! He vanishes, and two guards leap at you."),
            step(KILL, m("Nymvayas's guard"), "Kill Nymvayas's guards.", "One guard falls."),
            step(KILL, m("Nymvayas's guard"), "Kill the second guard.", "Both guards are dead. Nymvayas got away. Tell Sigyn."),
            step(FINISH, SIGYN, "Return to Visindakona Sigyn in Jordheim.")],
           "Nymvayas. Now we know his name, <Player>. Take this belt.",
           searches=[search(3, "You hold up the scrying crystal.", (100, 767265, 722433))]),
        ch(2, "The Hunt for Nymvayas", "hunt",
           "Nymvayas has fled to Gotar, <Player>. Will you join the [hunt]?",
           "Thora in Huginfel knows who maps the svartalf lands. Start with her.",
           [step(INTERACT, m("Thora"), "Find Thora in Huginfel.", "You want Mapmaker Salevia at Fort Atla, behind the stable master's hut."),
            step(INTERACT, m("Mapmaker Salevia"), "Find Mapmaker Salevia at Fort Atla.",
                 "Nymvayas? He hides in the svartalf fort east of here. Mind the guards."),
            step(KILL, m("Nymvayas"), "Kill Nymvayas in the svartalf fort in Gotar and take his journal.",
                 "Nymvayas falls, his journal clutched to his chest.", item="dr_epic_nymvayas_journal"),
            step(DELIVER, SIGYN, "Bring Nymvayas's journal to Visindakona Sigyn.",
                 "He answered to someone called Svaldifari. Speak with me again.", collect="dr_epic_nymvayas_journal"),
            step(FINISH, SIGYN, "Speak with Visindakona Sigyn again.")],
           "The hunt is over, <Player>. Take this bracer."),
        ch(3, "Svartalf Subterfuge", "Svaldifari",
           "[Svaldifari] in Gotar was Nymvayas's master, <Player>. Or so he wants us to believe.",
           "Find Svaldifari on the snowy peak above the lake in Gotar and talk to him.",
           [step(INTERACT, m("Svaldifari"), "Find Svaldifari on the snowy peak above the lake in Gotar.",
                 "Midgard's spy? Prove it. The trolls who guard the fens want me dead. Help me!"),
            step(KILL, m("Troll Fen Warden"), "Defend Svaldifari against the Troll Fen Wardens.", "One warden falls."),
            step(KILL, m("Troll Fen Warden"), "Defend Svaldifari against the Troll Fen Wardens.", "Another warden falls."),
            step(KILL, m("Troll Fen Warden"), "Kill the last Troll Fen Warden.", "The last warden falls. Speak to Svaldifari."),
            step(INTERACT, m("Svaldifari"), "Speak to Svaldifari again.", "You saved me. Take this message to Sigyn.",
                 item="dr_epic_coded_message"),
            step(DELIVER, SIGYN, "Bring the coded message to Visindakona Sigyn.", "Dissidents. Speak with me again.",
                 collect="dr_epic_coded_message"),
            step(FINISH, SIGYN, "Speak with Visindakona Sigyn again.")],
           "A friend among the svartalf, <Player>. Who would have thought? Wear this."),
        ch(4, "Svartalf Suppression", "dissidents",
           "Four svartalf [dissidents] carry plans to invade Midgard, <Player>.",
           "They meet near the outcast camp in Gotar. Kill all four and bring me their plans.",
           [step(KILL, m("Svartalf dissident"), "Kill the svartalf dissidents near the outcast camp in Gotar.", "One dissident falls. Three remain."),
            step(KILL, m("Svartalf dissident"), "Kill the svartalf dissidents.", "Two remain."),
            step(KILL, m("Svartalf dissident"), "Kill the svartalf dissidents.", "One remains."),
            step(KILL, m("Svartalf dissident"), "Kill the last dissident.", "The last dissident falls, and you take the invasion plans.",
                 item="dr_epic_invasion_plans"),
            step(DELIVER, SIGYN, "Bring the invasion plans to Visindakona Sigyn.", "Freyvid's hand is in this. Speak with me again.",
                 collect="dr_epic_invasion_plans"),
            step(FINISH, SIGYN, "Speak with Visindakona Sigyn again.")],
           "The invasion will not come, <Player>. Take this ring."),
    ],
}

# ---------------------------------------------------------------- Guri
GURI = giver("Visindakona Guri")
GURI_PATH = {
    "key": "guri", "giver": "Visindakona Guri", "at": (101, 32033, 34674, 8031),
    "rewards": {
        "Skald":       ["lv46886", "lv46887", "lv46888", "lv46889", "lv46890"],
        "Shadowblade": ["lv46854", "lv46855", "lv46856", "lv46857", "lv46858"],
        "Healer":      ["lv46902", "lv46903", "lv46904", "lv46905", "lv46906"],
        "Shaman":      ["lv46926", "lv46927", "lv46928", "lv46929", "lv46930"],
    },
    "items": [("dr_epic_bone_carving", "cq_ebony_fellwood_heart", "Vendo Bone Carving"),
              ("dr_epic_kelbjorn_journal", "cq_ajniollia_s_scrolls", "Kelbjorn's Journal")],
    "spawns": [
        friendly("Aegan", "Rielder", (100, 804300, 723900, 4680), 40),
        foe("vendo bone-collector", "vendo bone carrier", (100, 796676, 696300, 4999), 6),
        foe("Scout Haurg", "Scout Igbror", (100, 795046, 676917, 5280), 9),
        foe("vendo bone-collector", "Kelbjorn's killer", (100, 797187, 688800, 5186), 16),
        friendly("Sydney", "Hunter Ketilsson", (100, 798200, 676200, 5772), 40),
        foe("vendo warrior", "vendo raider", (100, 797700, 676300, 5772), 26),
        foe("vendo warrior", "vendo raider", (100, 797700, 676600, 5772), 26),
        foe("vendo warrior", "vendo raider", (100, 797450, 676450, 5772), 26),
    ],
    "chapters": [
        ch(0, "Carved in Bone", "orders",
           "<Player>, the vendo are passing messages carved in bone. I have [orders] for you.",
           "Rielder, the dwarf in Mularn's northern tavern, will tell you where the vendo carriers walk.",
           [step(INTERACT, m("Rielder"), "Find Rielder in Mularn.",
                 "Guri's orders, eh? A vendo bone carrier walks north of the Haggerfel tower, near Scout Grogor. Bring me what it carries."),
            step(KILL, m("vendo bone carrier"), "Kill the vendo bone carrier north of the Haggerfel tower.",
                 "The carrier falls, dropping a carved bone.", item="dr_epic_bone_carving"),
            step(DELIVER, m("Rielder"), "Bring the bone carving to Rielder in Mularn.",
                 "It reads: the bear hunter comes. Tell Guri.", collect="dr_epic_bone_carving"),
            step(FINISH, GURI, "Relay the warning to Visindakona Guri in Jordheim.")],
           "A bear hunter. We must learn more, <Player>. Take this jewel."),
        ch(1, "The Bear Hunter", "bear hunter",
           "The vendo speak of a [bear hunter], <Player>. Their scouts will know who.",
           "Rielder in Mularn will set you on the vendo scouts' trail.",
           [step(INTERACT, m("Rielder"), "Find Rielder in Mularn.",
                 "Three vendo scouts: Haurg north of the south-west tower, Grogor north of the Haggerfel tower, Igbror west of Fort Veldon. Kill them all."),
            step(KILL, m("Scout Haurg"), "Kill Scout Haurg north of the south-west tower.", "Scout Haurg falls."),
            step(KILL, m("Scout Grogor"), "Kill Scout Grogor north of the Haggerfel tower.", "Scout Grogor falls."),
            step(KILL, m("Scout Igbror"), "Kill Scout Igbror west of Fort Veldon.", "Scout Igbror falls. Return to Rielder."),
            step(INTERACT, m("Rielder"), "Return to Rielder in Mularn.", "The bear hunter is a vendo herald. Guri must know."),
            step(FINISH, GURI, "Report to Visindakona Guri in Jordheim.")],
           "Their eyes are put out, <Player>. Take this belt."),
        ch(2, "Rise of the Vendo", "rise",
           "Hunter Kelbjorn went looking for the vendo and has not come back, <Player>. Their [rise] may have claimed him.",
           "Ask Rielder in Mularn where Kelbjorn went.",
           [step(INTERACT, m("Rielder"), "Ask Rielder in Mularn about Hunter Kelbjorn.",
                 "Kelbjorn went to the valley north of the Haggerfel tower. Something followed him."),
            step(KILL, m("Kelbjorn's killer"), "Search the valley north of the Haggerfel tower and kill what killed Kelbjorn.",
                 "The vendo falls. Beside it lies Kelbjorn's journal.", item="dr_epic_kelbjorn_journal"),
            step(DELIVER, GURI, "Bring Kelbjorn's journal to Visindakona Guri.", "Poor Kelbjorn. His last pages name Asbjom. Speak with me again.",
                 collect="dr_epic_kelbjorn_journal"),
            step(FINISH, GURI, "Speak with Visindakona Guri again.")],
           "Kelbjorn will be avenged, <Player>. Wear this."),
        ch(3, "Vendo Vendetta", "Asbjom",
           "The vendo herald [Asbjom] stands on the snowy peaks above the Vendo Caverns, <Player>.",
           "Kill Asbjom on the peaks north-east of the Vendo Caverns. Mind his bears.",
           [step(KILL, m("Asbjom"), "Kill Asbjom on the snowy peaks north-east of the Vendo Caverns.", "The albino herald falls. Tell Guri."),
            step(FINISH, GURI, "Return to Visindakona Guri in Jordheim.")],
           "The herald is silenced, <Player>. Take this cloak."),
        ch(4, "Vendo Vengeance", "vengeance",
           "The vendo want [vengeance] for their herald, <Player>. They will strike Fort Veldon.",
           "Go to Fort Veldon and warn Hunter Ketilsson. Bring friends.",
           [step(INTERACT, m("Hunter Ketilsson"), "Find Hunter Ketilsson at Fort Veldon.", "Raiders! Here they come!"),
            step(KILL, m("vendo raider"), "Defend Fort Veldon from the vendo raiders.", "One raider falls."),
            step(KILL, m("vendo raider"), "Defend Fort Veldon from the vendo raiders.", "Another raider falls."),
            step(KILL, m("vendo raider"), "Kill the last vendo raider.", "The last raider falls. Speak to Ketilsson."),
            step(INTERACT, m("Hunter Ketilsson"), "Speak to Hunter Ketilsson.", "One of them screamed a name as he died: Skelder. Tell Guri."),
            step(FINISH, GURI, "Bring Skelder's name to Visindakona Guri in Jordheim.")],
           "Skelder. Their shaman. We will deal with him, <Player>. Take this ring."),
    ],
}

PATHS = [SIV_PATH, MAGNA_PATH, SIGYN_PATH, GURI_PATH]


def edits(path):
    out = [{"recipe": "item", "id": i, "like": like, "name": name} for i, like, name in path["items"]]
    out.append(friendly("Gythja of Eir", path["giver"], path["at"], 60, Guild="Temple of the Aesir"))
    out += path["spawns"]
    prev = ""
    for c in path["chapters"]:
        c = dict(c, after=prev)
        for cls, rewards in path["rewards"].items():
            if c["index"] >= len(rewards):
                continue
            reward = rewards[c["index"]]
            out.append({"table": "DataQuest", "insert": quest_row(c, cls, reward, path["giver"], 101),
                        "unless": {"Name": c["name"], "StartName": path["giver"], "AllowedClasses": [cls]},
                        "why": f"{c['name']} (city epic {c['index'] + 1}, level {c['min']}) for {cls}: reward {reward}"})
        prev = c["name"]
    return out


def main():
    for path in PATHS:
        classes = ", ".join(path["rewards"])
        names = ", ".join(c["name"] for c in path["chapters"])
        doc = {"about": f"Midgard city epics 1-5 from {path['giver']} for {classes}: {names}. {path['giver']} placed in "
                        f"Jordheim's Temple of the Aesir; the missing contacts and foes placed as plain NPCs; quest items "
                        f"added. Chapter 6 needs an instance and is not here. DR-659 / D8.",
               "issue": "DR-659", "edits": edits(path)}
        out = Path(__file__).with_name(f"city-epic-mid-{path['key']}-{DATE}.edits.json")
        out.write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
        print(out.name, len(doc["edits"]), "edits")


if __name__ == "__main__":
    main()
