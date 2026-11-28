using DOL.Database;
using NUnit.Framework;

namespace DOL.GS.Tests;

/// <summary>
/// DR-558: live's Bainshee sight debuffs pulse for 30 s; ours pulsed until the focus was dropped. A pulsing spell with the
/// custom value "PulseLifetime" now stops that many seconds after it was cast.
/// </summary>
[TestFixture]
public sealed class UT_PulseLifetime
{
    private static Spell Pulse(string lifetime = null, int pulse = 1) => new(new DbSpell
    {
        SpellID = 68075, Type = eSpellType.Nearsight.ToString(), Target = "Enemy", Range = 1800, Radius = 200,
        Pulse = pulse, Frequency = 30, Duration = 4, IsFocus = true,
        CustomValues = lifetime == null ? [] : [new DbSpellXCustomValues(68075, EffectService.PulseLifetimeParam, lifetime)],
    }, 30);

    [Test]
    public void SpellWithTheValueIsCappedInSeconds() => Assert.That(EffectService.PulseLifetimeMs(Pulse("30")), Is.EqualTo(30000));

    [Test]
    public void SpellWithoutTheValueIsNotCapped()
    {
        Assert.That(EffectService.PulseLifetimeMs(Pulse()), Is.EqualTo(0));
        Assert.That(EffectService.PulseLifetimeMs(Pulse("0")), Is.EqualTo(0));
        Assert.That(EffectService.PulseLifetimeMs(Pulse("30", pulse: 0)), Is.EqualTo(0), "not a pulsing spell");
        Assert.That(EffectService.PulseLifetimeMs(null), Is.EqualTo(0));
    }

    [TestCase(30000, 1000, 28000, false, TestName = "The 27 s pulse still fires")]
    [TestCase(30000, 1000, 31000, true, TestName = "The 30 s pulse ends the spell")]
    [TestCase(30000, 1000, 40000, true, TestName = "Later ticks end it too")]
    [TestCase(0, 1000, 999999, false, TestName = "No cap never ends a pulse")]
    public void LifetimeOver(int lifetimeMs, long start, long now, bool over) =>
        Assert.That(EffectService.PulseLifetimeOver(lifetimeMs, start, now), Is.EqualTo(over));
}
