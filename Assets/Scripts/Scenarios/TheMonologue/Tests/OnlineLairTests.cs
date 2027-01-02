using System;
using Foresight;
using Foresight.Tests;
using Lair.Sim;
using NUnit.Framework;
using UnityEngine;

/// <summary>The host's lair and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
public abstract class OnlineLairTests : OnlineTests<LairSim, Moment>
{
    /// <summary>Which player is the hero: the joiner is the second.</summary>
    protected abstract int HeroIs { get; }

    protected override float Dt => LairFollower.Dt;
    protected override long Taps => Pad.Taps;
    protected override bool Wide => false;
    protected override int About => HeroIs;
    protected override LairSim New(int seed) => new LairSim(seed);
    protected override Follower<LairSim, Moment> Follower(bool watching) => new LairFollower(watching);
    protected override Func<LairSim, long> Bot(int who, int seed)
    {
        // A brain keeps to one game, and the joiner's is only there once the host has said something.
        Brain brain = null; LairSim of = null;
        return s =>
        {
            if (s != of) brain = new Brain(of = s, who == HeroIs, 0.6f, seed);
            return brain.Think(Dt).Pack();
        };
    }
    protected override void Step(LairSim s, long a, long b) => s.Step(Pad.Unpack(HeroIs == 0 ? a : b), Pad.Unpack(HeroIs == 0 ? b : a), Dt);
    protected override long Again(long pressed) => Pad.Unpack(pressed).Pack();
    protected override Vector3 At(LairSim s, int who) => who == HeroIs ? new Vector3(s.Hero.X, s.Hero.Floor * Plan.Pitch + s.Hero.Y, 0f) : new Vector3(s.Villain.Hand, s.Villain.Sentence, 0f); // a one-liner makes him start the sentence again, and only the hero knows when
    protected override Vector3 Looks(LairSim s, int who) => who == HeroIs ? new Vector3(s.Hero.Facing, (int)s.Hero.Doing, 0f) : Vector3.zero;
    protected override bool Over(LairSim s) => s.Outcome != 0;
    protected override (string kind, int who) What(in Moment m)
    {
        bool villains = m.Kind == Happening.Pick || m.Kind == Happening.Spring || m.Kind == Happening.Said || m.Kind == Happening.Strike || m.Kind == Happening.Fired;
        return (m.Kind == Happening.Fired ? "Stopped" : m.Kind.ToString(), villains ? 1 - HeroIs : HeroIs);
    }
    // Not Spring: when the hero has just changed floors, the lever first seems to be pulled for the old one
    protected override string[] Counted => new[] { "Jump", "Slide", "Tube", "Caught", "Quip", "Strike", "Said" };
    protected override string Ends => "Stopped";
    protected override float Longest => 125f;
    // Only the host knows in time when a trap is sprung or a one-liner said
    protected override float OwnOff => 0.15f;
    protected override float Jump => 0.15f;
    protected override float RivalSpeed => Rules.Pace;
}

public class JoinerIsTheHeroTests : OnlineLairTests { protected override int HeroIs => 1; }

public class JoinerIsTheVillainTests : OnlineLairTests { protected override int HeroIs => 0; }
