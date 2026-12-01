using DOL.GS;
using NUnit.Framework;

namespace DOL.UnitTests
{
    /// <summary>/bots stance, /bots assist and /bots orders: parsing, the stance a companion acts on, and what /bots why says.</summary>
    [TestFixture]
    public class UT_CompanionOrders
    {
        private static CompanionWhy.Facts Idle(string name = "Ailidh") => new(
            Name: name, Alive: true, Mezzed: false, Stunned: false, Silenced: false,
            Gate: "fsm", GateAgeMs: 100, State: "FOLLOW_THE_LEADER",
            CastingSpell: null, CastingAt: null, Attacking: false,
            TargetName: null, TargetMezzed: false, TargetDistance: -1,
            LeaderTargetName: null, LeaderTargetMezzed: false,
            Resting: false, HealthPercent: 100, ManaPercent: 90, EndurancePercent: 80, Weapon: "Lute");

        [TestCase("aggressive", CompanionStance.Aggressive)]
        [TestCase("AGG", CompanionStance.Aggressive)]
        [TestCase("defensive", CompanionStance.Defensive)]
        [TestCase("def", CompanionStance.Defensive)]
        [TestCase("passive", CompanionStance.Passive)]
        [TestCase(" Pass ", CompanionStance.Passive)]
        public void StanceWordsParse(string word, CompanionStance expected)
        {
            Assert.That(CompanionOrders.TryParseStance(word, out CompanionStance stance), Is.True);
            Assert.That(stance, Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("berserk")]
        public void UnknownStanceWordsAreRefused(string word) =>
            Assert.That(CompanionOrders.TryParseStance(word, out _), Is.False);

        [Test]
        public void AnOwnStanceBeatsTheGroupSetting()
        {
            Assert.That(CompanionOrders.Effective(null, false), Is.EqualTo(CompanionStance.Aggressive));
            Assert.That(CompanionOrders.Effective(null, true), Is.EqualTo(CompanionStance.Defensive));
            Assert.That(CompanionOrders.Effective(CompanionStance.Aggressive, true), Is.EqualTo(CompanionStance.Aggressive));
            Assert.That(CompanionOrders.Effective(CompanionStance.Passive, false), Is.EqualTo(CompanionStance.Passive));
        }

        [Test]
        public void NamesPickByPrefixAndNoNamePicksEveryone()
        {
            string[] bots = ["Ailidh", "Aine", "Gwarp"];
            Assert.That(CompanionOrders.Pick(bots, b => b, null), Is.EqualTo(bots));
            Assert.That(CompanionOrders.Pick(bots, b => b, "ai"), Is.EqualTo(new[] { "Ailidh", "Aine" }));
            Assert.That(CompanionOrders.Pick(bots, b => b, "gw "), Is.EqualTo(new[] { "Gwarp" }));
            Assert.That(CompanionOrders.Pick(bots, b => b, "zed"), Is.Empty);
        }

        [Test]
        public void OrdersSummaryReadsPlainly()
        {
            Assert.That(CompanionOrders.Summary("Gwarp", CompanionStance.Defensive, false, null, false),
                Is.EqualTo("Gwarp: defensive (group setting), assists you, following you"));
            Assert.That(CompanionOrders.Summary("Ailidh", CompanionStance.Passive, true, "Gwarp", true),
                Is.EqualTo("Ailidh: passive, assists Gwarp, staying put"));
        }

        [Test]
        public void WhyNamesAPassiveOrderAsTheReason()
        {
            string line = CompanionWhy.Headline(Idle() with { Stance = CompanionStance.Passive, OwnStance = true, LeaderTargetName = "cambion" });
            Assert.That(line, Does.Contain("passive by your order").And.Contain("/bots stance aggressive Ailidh"));
            Assert.That(CompanionWhy.Headline(Idle() with { Stance = CompanionStance.Passive, CastingSpell = "Heal", CastingAt = "Nate" }),
                Is.EqualTo("is casting Heal on Nate"), "a passive healer still heals, and that is what it is doing");
        }

        [Test]
        public void WhyNamesADefensiveOrderWhenTheLeadersTargetIsLeftAlone()
        {
            Assert.That(CompanionWhy.Headline(Idle() with { Stance = CompanionStance.Defensive, LeaderTargetName = "cambion" }),
                Does.Contain("defensive by your order").And.Contain("cambion"));
            Assert.That(CompanionWhy.Headline(Idle() with { LeaderTargetName = "cambion" }), Does.Contain("/bots attack"),
                "an aggressive companion is still pointed at /bots attack");
        }

        [Test]
        public void WhyListsOrdersOnlyWhenThereAreAny()
        {
            Assert.That(CompanionWhy.Describe(Idle()), Does.Not.Contain("orders"));
            Assert.That(CompanionWhy.Describe(Idle() with { Stance = CompanionStance.Defensive, AssistName = "Gwarp" }),
                Does.Contain("orders: defensive (group setting), assisting Gwarp"));
            Assert.That(CompanionWhy.Describe(Idle() with { Stance = CompanionStance.Passive, OwnStance = true }),
                Does.Contain("orders: passive)"));
        }
    }
}
