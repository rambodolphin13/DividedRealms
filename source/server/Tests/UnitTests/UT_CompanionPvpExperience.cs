using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using DOL.AI.Brain;
using DOL.Database;
using DOL.Events;
using DOL.GS;
using DOL.GS.Keeps;
using DOL.GS.ServerProperties;
using DOL.GS.ServerRules;
using NUnit.Framework;

namespace DOL.UnitTests
{
    [TestFixture, NonParallelizable]
    public class UT_CompanionPvpExperience
    {
        private sealed class RewardServer : GameServer
        {
            protected override IServerRules ServerRulesImpl => new NormalServerRules();
            protected override IObjectDatabase DataBaseImpl =>
                DispatchProxy.Create<IObjectDatabase, UT_UnobservedConcentration.EmptyReads>();

            public void SetKeeps()
            {
                m_keepManager = new DefaultKeepManager();
            }
        }

        private sealed class RewardBot : GameBot
        {
            private RewardBot() : base((OfflineWorldBotRecord)null) { }
            public override byte Level { get; set; }
            public override eRealm Realm { get; set; }
            public override bool IsAlive => true;
            public override IList<IArea> CurrentAreas => Array.Empty<IArea>();
            public override int X => 0;
            public override int Y => 0;
            public override int Z => 0;
            public override int GetModified(eProperty property) => 0;
            public override void Notify(DOLEvent e, object sender, EventArgs args) { }
        }

        private sealed class RewardPlayer : GamePlayer
        {
            private RewardPlayer() : base(null, null) { }
            public override byte Level { get; set; }
            public override eRealm Realm { get; set; }
            public override int X => 0;
            public override int Y => 0;
            public override int Z => 0;
        }

        private GameServer _previous;
        private double _mlRate;
        private double _bpRate;
        private int _cap;

        [SetUp]
        public void SetUp()
        {
            _previous = GameServer.Instance;
            _mlRate = Properties.ML_XP_RATE;
            _bpRate = Properties.BP_RATE;
            _cap = Properties.XP_PVP_CAP_PERCENT;
            var server = (RewardServer)RuntimeHelpers.GetUninitializedObject(typeof(RewardServer));
            server.SetKeeps();
            GameServer.LoadTestDouble(server);
            Properties.ML_XP_RATE = 1;
            Properties.BP_RATE = 1;
            Properties.XP_PVP_CAP_PERCENT = 125;
        }

        [TearDown]
        public void TearDown()
        {
            GameServer.LoadTestDouble(_previous);
            Properties.ML_XP_RATE = _mlRate;
            Properties.BP_RATE = _bpRate;
            Properties.XP_PVP_CAP_PERCENT = _cap;
        }

        private static RewardBot Bot(byte level, bool companion = true)
        {
            var bot = (RewardBot)RuntimeHelpers.GetUninitializedObject(typeof(RewardBot));
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameNPC).GetField("m_brains", hidden)!.SetValue(bot, new ArrayList());
            typeof(GameNPC).GetField("m_ownBrain", hidden)!.SetValue(bot, new BotBrain { Body = bot });
            typeof(GameLiving).GetField("<TempProperties>k__BackingField", hidden)!.SetValue(bot, new PropertyCollection());
            typeof(GameBot).GetProperty(nameof(GameBot.IsAccountCompanion))!.SetValue(bot, companion);
            typeof(GameBot).GetProperty(nameof(GameBot.IsTemporaryGroupHelper))!.SetValue(bot, companion);
            typeof(GameBot).GetProperty(nameof(GameBot.IsAutonomousWorldBot))!.SetValue(bot, !companion);
            bot.Realm = companion ? eRealm.Midgard : eRealm.Albion;
            bot.ObjectState = GameObject.eObjectState.Active;
            bot.Level = level;
            return bot;
        }

        private static void Pay(GameLiving victim, RewardBot companion, double share = 1)
        {
            AutonomousBotRealmPointRewards.PayGamebots(victim, 900, 0,
                new Dictionary<GameLiving, double> { [companion] = share }, 1);
        }

        [Test]
        public void DefenseEventVictimPaysOnceEvenWithImmediateRepeatKill()
        {
            var victim = Bot(50, false);
            typeof(GameBot).GetProperty(nameof(GameBot.IsEpicSpecialForce))!.SetValue(victim, true);
            typeof(GameLiving).GetField("m_xpGainers", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(victim, new Dictionary<GameLiving, double>());
            typeof(GameLiving).GetField(nameof(GameLiving.XpGainersLock))!.SetValue(victim, new System.Threading.Lock());
            var companion = Bot(50);
            var owner = (RewardPlayer)RuntimeHelpers.GetUninitializedObject(typeof(RewardPlayer));
            typeof(GameBot).GetProperty(nameof(GameBot.Owner))!.SetValue(companion, owner);
            // Combat registers damage through GameLiving, which takes a GameLiving and a double.
            ((GameLiving)victim).AddXPGainer(companion, 100);
            Assert.That(victim.XPGainers[companion], Is.EqualTo(100));
            int oldWindow = Properties.RP_WORTH_SECONDS;
            try
            {
                Properties.RP_WORTH_SECONDS = 300;
                AutonomousBotRealmPointRewards.Award(victim, null);
                Assert.That(companion.CompanionMLExperience, Is.EqualTo(167));
                Assert.That(companion.CompanionBountyPoints, Is.EqualTo(31));
                AutonomousBotRealmPointRewards.Award(victim, null);
                Assert.That(companion.CompanionMLExperience, Is.EqualTo(167));
                Assert.That(companion.CompanionBountyPoints, Is.EqualTo(31));
            }
            finally
            {
                Properties.RP_WORTH_SECONDS = oldWindow;
            }
        }

        [TestCase(false, 83L)]
        [TestCase(true, 0L)]
        public void RealPlayerKillCountsTheCompanionAndItsPetOnceAndHonorsTheRepeatWindow(bool repeat, long expected)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var victim = (RewardPlayer)RuntimeHelpers.GetUninitializedObject(typeof(RewardPlayer));
            typeof(GamePlayer).GetField("m_dbCharacter", hidden)!.SetValue(victim,
                new DbCoreCharacter { PlayedTime = 1200, DeathTime = repeat ? 1200 : 0, LastPlayed = DateTime.Now });
            typeof(GameLiving).GetField("m_xpGainers", hidden)!.SetValue(victim, new Dictionary<GameLiving, double>());
            typeof(GameLiving).GetField(nameof(GameLiving.XpGainersLock))!.SetValue(victim, new System.Threading.Lock());
            victim.Level = 50;
            victim.Realm = eRealm.Albion;

            var owner = (RewardPlayer)RuntimeHelpers.GetUninitializedObject(typeof(RewardPlayer));
            owner.Realm = eRealm.Midgard;
            owner.ObjectState = GameObject.eObjectState.Active;
            var companion = Bot(50);
            typeof(GameBot).GetProperty(nameof(GameBot.Owner))!.SetValue(companion, owner);
            GroupTogether(owner, companion);
            var pet = Bot(50, false);
            pet.Realm = companion.Realm;
            typeof(GameNPC).GetField("m_ownBrain", hidden)!.SetValue(pet, new ControlledMobBrain(companion) { Body = pet });
            victim.AddXPGainer(owner, 20);
            victim.AddXPGainer(companion, 30);
            victim.AddXPGainer(pet, 50);
            Assert.That(victim.XPGainers.Count, Is.EqualTo(3));

            int oldWindow = Properties.RP_WORTH_SECONDS;
            try
            {
                Properties.RP_WORTH_SECONDS = 300;
                AutonomousBotRealmPointRewards.PayGamebotsForPlayerKill(victim);
                Assert.That(companion.CompanionMLExperience, Is.EqualTo(expected));
                Assert.That(companion.CompanionBountyPoints, Is.EqualTo(repeat ? 0 : 15));
            }
            finally
            {
                Properties.RP_WORTH_SECONDS = oldWindow;
            }
        }

        private static void GroupTogether(GameLiving leader, GameBot companion)
        {
            var group = new Group(leader);
            var members = (List<GameLiving>)typeof(Group).GetField("_groupMembers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(group);
            members.AddRange(new[] { leader, companion });
            leader.Group = companion.Group = group;
        }

        [TestCase(1.0, 167L)]
        [TestCase(0.25, 41L)]
        [TestCase(0.0, 0L)]
        public void EligibleDefenseKillFeedsTheCompanionsActualMasterLevelBar(double share, long expected)
        {
            var companion = Bot(50);
            Pay(Bot(50, false), companion, share);
            Assert.That(companion.CompanionMLExperience, Is.EqualTo(expected));
            Assert.That(companion.Experience, Is.Zero);
        }

        [Test]
        public void BattlegroundCompanionGetsCappedLevelXpWithoutPveMultipliers()
        {
            var companion = Bot(24);
            Properties.XP_PVP_CAP_PERCENT = 50;
            Pay(Bot(50, false), companion);
            Assert.That(companion.Experience, Is.EqualTo(companion.ExperienceValue * 4 / 2));
            Assert.That(companion.CompanionMLExperience, Is.Zero);
        }

        [Test]
        public void GroupedSupportCompanionSharesCreditOnce()
        {
            var fighter = Bot(50);
            var healer = Bot(50);
            GroupTogether(fighter, healer);
            AutonomousBotRealmPointRewards.PayGamebots(Bot(50, false), 900, 0,
                new Dictionary<GameLiving, double> { [fighter] = 100, [healer] = 0 }, 100);
            Assert.That(fighter.CompanionMLExperience, Is.EqualTo(83));
            Assert.That(healer.CompanionMLExperience, Is.EqualTo(83));
        }

        [TestCase(100, 20, 3)]
        [TestCase(15, 3, 0)]
        public void EightMemberGroupSharesMasterExperienceAndBountiesAtTheirOwnPrecision(int groupDamage, int mlxp, int bp)
        {
            var owner = (RewardPlayer)RuntimeHelpers.GetUninitializedObject(typeof(RewardPlayer));
            owner.Realm = eRealm.Midgard;
            owner.ObjectState = GameObject.eObjectState.Active;
            var group = new Group(owner);
            var members = (List<GameLiving>)typeof(Group).GetField("_groupMembers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(group);
            members.Add(owner);
            owner.Group = group;
            var contributors = new Dictionary<GameLiving, double> { [owner] = groupDamage };
            var companions = new List<RewardBot>();
            for (int i = 0; i < 7; i++)
            {
                var companion = Bot(50);
                companion.Group = group;
                members.Add(companion);
                companions.Add(companion);
                contributors[companion] = 0; // Registered group member, including support.
            }

            AutonomousBotRealmPointRewards.PayGamebots(Bot(50, false), 900, 0, contributors, 100);
            foreach (var companion in companions)
            {
                Assert.That(companion.CompanionMLExperience, Is.EqualTo(mlxp));
                Assert.That(companion.CompanionBountyPoints, Is.EqualTo(bp));
            }
        }

        [Test]
        public void InactiveOrXpDisabledCompanionGetsNoXp()
        {
            var companion = Bot(50);
            companion.ObjectState = GameObject.eObjectState.Inactive;
            Pay(Bot(50, false), companion);
            Assert.That(companion.CompanionMLExperience, Is.Zero);
            companion.ObjectState = GameObject.eObjectState.Active;
            typeof(GameBot).GetProperty(nameof(GameBot.CompanionCharacter))!.SetValue(companion, new DbCoreCharacter { GainXP = false });
            Pay(Bot(50, false), companion);
            Assert.That(companion.CompanionMLExperience, Is.Zero);
        }
    }
}
