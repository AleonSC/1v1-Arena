using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Wizardry;
using Sim = Wizardry.Sim;

/// <summary>Wizard Duel's rules have no Tests/ of their own.</summary>
public class WizardTests
{
    /// <summary>Both this far from the middle, right in each other's sights, each about to finish a spell. -1: none.</summary>
    static Sim Duel(float apart, int first, int second, int sooner = 0)
    {
        var sim = new Sim();
        for (int i = 0; i < 2; i++)
        {
            var m = sim.P[i];
            m.Pos = new Vector2(0f, (i == 0 ? -1f : 1f) * apart / 2f);
            // The camera looks over a shoulder: turn until the crosshair is on them.
            for (int k = 0; k < 30; k++)
            {
                Vector3 eye = Sight.Eye(m.Feet, m.Yaw, m.Pitch), to = new Vector3(0f, 1.15f, -m.Pos.y) - eye;
                m.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                m.Pitch = Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
            }
            m.Casting = i == 0 ? first : second;
            if (m.Casting >= 0) m.F = SpellBook.Of((Spell)m.Casting).Windup - 1 - (i == 1 ? sooner : 0);
        }
        return sim;
    }

    static readonly float[] Distances = { 1.5f, 3f, 6f, 12f };

    /// <summary>Whoever does the same gets the same, on either side of the room.</summary>
    [Test]
    public void SeatsDontMatterWhenTwoSpellsGoOffAtOnce([Values] Spell first, [Values] Spell second, [ValueSource(nameof(Distances))] float apart)
    {
        Sim one = Duel(apart, (int)first, (int)second), two = Duel(apart, (int)second, (int)first);
        for (int t = 0; t < 400; t++)
        {
            one.Step(default, default);
            two.Step(default, default);
            for (int i = 0; i < 2; i++)
            {
                Mage a = one.P[i], b = two.P[1 - i];
                string when = $"tick {t}, whoever cast {(i == 0 ? first : second)}";
                Assert.AreEqual(a.Hp, b.Hp, 0.05f, when);
                Assert.AreEqual((a.Casting, a.Stun, a.Frozen, a.Ghost, a.Lifted > 0), (b.Casting, b.Stun, b.Frozen, b.Ghost, b.Lifted > 0), when);
                Assert.Less((a.Pos + b.Pos).magnitude, 0.3f, when); // turned halfway round; two vortexes that burst at once still push a little differently
            }
            Assert.AreEqual(one.Locked, two.Locked, $"tick {t}");
        }
    }

    [Test]
    public void LightningAgainstLightningLocks()
    {
        var sim = Duel(6f, (int)Spell.Lightning, (int)Spell.Lightning);
        sim.Step(default, default);
        Assert.IsTrue(sim.Locked);
        Assert.AreEqual((Rules.Full, Rules.Full), (sim.P[0].Hp, sim.P[1].Hp));
    }

    [Test]
    public void ASpellCountsWhenItsDoneInTheTickLightningHits([Values(0, 1)] int struck)
    {
        int bolt = (int)Spell.Lightning, fire = (int)Spell.Fireball;
        var sim = struck == 1 ? Duel(6f, bolt, fire) : Duel(6f, fire, bolt);
        sim.Step(default, default);
        Assert.Less(sim.P[struck].Hp, Rules.Full, "the lightning");
        Assert.AreEqual(1, sim.Air.Count(m => m.Kind == Shot.Fire && m.Owner == struck), "the fireball");
    }

    [Test]
    public void LightningStillBreaksOffASpellThatIsntDone([Values(0, 1)] int struck)
    {
        var sim = Duel(6f, (int)Spell.Lightning, (int)Spell.Fireball, 1);
        if (struck == 0) { sim = Duel(6f, (int)Spell.Fireball, (int)Spell.Lightning); sim.P[0].F--; }
        sim.Step(default, default);
        Assert.AreEqual(-1, sim.P[struck].Casting);
        Assert.IsTrue(sim.Air.All(m => m.Kind == Shot.None));
    }

    [Test]
    public void BothCanFallAtOnce()
    {
        var sim = Duel(6f, (int)Spell.Fireball, (int)Spell.Fireball);
        sim.P[0].Hp = sim.P[1].Hp = 1f;
        sim.P[0].Casting = sim.P[1].Casting = (int)Spell.Lightning;
        sim.P[0].F = sim.P[1].F = SpellBook.Of(Spell.Lightning).Windup - 1;
        sim.Step(default, default);
        for (int t = 0; t < Rules.LockLasts + 5 && !sim.Over; t++) sim.Step(default, default);
        Assert.AreEqual(-1, sim.Winner);
    }
}
