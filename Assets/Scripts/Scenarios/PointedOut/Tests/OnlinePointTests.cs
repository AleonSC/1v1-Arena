using System;
using System.Reflection;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Pointed.Sim;
using UnityEngine;

namespace Pointed.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public abstract class OnlinePointTests : OnlineTests<Match, Pointed.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match(seed, About);
        protected override Follower<Match, Pointed.Sim.Event> Follower(bool watching) => new PointFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => who == g.Hides ? g.At : g.Pointer;
        protected override Vector3 Looks(Match g, int who) => who == g.Hides ? new Vector3(g.Yaw, g.Pitch, g.Wear) : new Vector3(g.Stab, g.Glass, 0f);
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Pointed.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Stab", "Miss", "Copy", "Wear", "Ticket" };
        protected override string Ends => "Over";
        protected override float Longest => Rules.Seconds + 2f;
        protected override bool Skip(FieldInfo f) => base.Skip(f) || f.Name == "Crowd";
        protected override float RivalOff => 0.45f;
            }

    public class OnlinePointJoinerHides : OnlinePointTests
    {
        protected override int About => 0;
        protected override float RivalSpeed => 15f; // that's how a hand goes from one place to another
    }
    public class OnlinePointJoinerSeeks : OnlinePointTests { protected override int About => 1; }
}
