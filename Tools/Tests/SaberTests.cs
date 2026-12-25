using Fighting;
using NUnit.Framework;
using Sim = Saber.Sim;

/// <summary>Saber Duel's rules have no Tests/ of their own.</summary>
public class SaberTests
{
    /// <summary>The same buttons for somebody who stands on the other side.</summary>
    static int Swap(int buttons)
    {
        int Flip(int way) => way == Pad.L ? Pad.R : way == Pad.R ? Pad.L : way;
        const int sides = Pad.L | Pad.R;
        return buttons & ~sides & ~(sides << Pad.AimBy) | Flip(buttons & sides) | Flip(buttons >> Pad.AimBy & sides) << Pad.AimBy;
    }

    /// <summary>They walk up to each other, and then keep pressing the same thing at the same moment.</summary>
    static Sim Mirror(int buttons, float hp, bool maims)
    {
        var sim = new Sim { Maims = maims };
        sim.P[0].Hp = sim.P[1].Hp = hp;
        for (int t = 0; t < 300 && !sim.Over; t++)
        {
            int press = sim.Gap > 1.7f ? Pad.R : t % 40 < 4 ? buttons : 0;
            sim.Events.Clear();
            sim.Step(press, Swap(press));
            Assert.AreEqual(sim.P[0].Hp, sim.P[1].Hp, 0.01f, $"buttons {buttons}, frame {t}");
        }
        return sim;
    }

    [Test]
    public void WhoeverDoesTheSameIsHurtTheSame([Values] bool maims)
    {
        int hurt = 0;
        for (int buttons = 1; buttons < 512; buttons++) if (Mirror(buttons, 100f, maims).P[0].Hp < 100f) hurt++;
        Assert.Greater(hurt, 0, "nobody ever got hit");
    }

    [Test]
    public void WhoeverFallTogetherDraw([Values] bool maims)
    {
        int draws = 0;
        for (int buttons = 1; buttons < 512; buttons++)
        {
            var sim = Mirror(buttons, 3f, maims);
            if (!sim.Over) continue;
            Assert.AreEqual(Sim.Draw, sim.Winner, $"buttons {buttons}");
            draws++;
        }
        Assert.Greater(draws, 0, "nobody ever fell");
    }
}
