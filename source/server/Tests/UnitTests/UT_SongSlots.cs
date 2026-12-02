using System.Collections.Generic;
using DOL.GS;
using NUnit.Framework;

namespace DOL.UnitTests
{
    /// <summary>DR-606: a hybrid line's spells and songs keep their skill slot (the hotbar points at slots) across upgrades.</summary>
    [TestFixture]
    public class UT_SongSlots
    {
        private const int Instruments = 7;

        [Test]
        public void AnUpgradeTakesTheSlotOfTheVersionItReplaces()
        {
            // Motivational Chant (1101) and Motivational Song (1102) share spell group 1101.
            Assert.That(GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1101, true),
                Is.EqualTo(GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1102, true)));
        }

        [Test]
        public void ANewSongGoesToTheEndInsteadOfTakingAnotherSongsSlot()
        {
            var slots = new Dictionary<(int Line, int Group, bool Song), int>
            {
                [GamePlayerUtils.SpellSlotKey(Instruments, 1111, 1111, true)] = 0,   // Song of Renewal
                [GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1101, true)] = 1,   // speed song
            };
            bool[] visited = new bool[2];
            // Song of Power (group 1121) is learned at level 10 and sorts before the speed song in the line.
            Assert.That(GamePlayerUtils.TakeSlot(slots, visited, GamePlayerUtils.SpellSlotKey(Instruments, 1121, 1121, true)), Is.EqualTo(-1));
            Assert.That(GamePlayerUtils.TakeSlot(slots, visited, GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1102, true)), Is.EqualTo(1),
                "the speed song keeps slot 1");
        }

        [Test]
        public void ATakenSlotIsNotHandedOutTwiceAndSpellsWithoutAGroupKeepTheirOwn()
        {
            var key = GamePlayerUtils.SpellSlotKey(Instruments, 0, 500, false);
            var slots = new Dictionary<(int Line, int Group, bool Song), int> { [key] = 0 };
            bool[] visited = { true };
            Assert.That(GamePlayerUtils.TakeSlot(slots, visited, key), Is.EqualTo(-1));
            Assert.That(GamePlayerUtils.SpellSlotKey(Instruments, 0, 500, false), Is.Not.EqualTo(GamePlayerUtils.SpellSlotKey(Instruments, 0, 501, false)));
            Assert.That(GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1101, true), Is.Not.EqualTo(GamePlayerUtils.SpellSlotKey(Instruments, 1101, 1101, false)),
                "songs and spells are kept apart");
        }
    }
}
