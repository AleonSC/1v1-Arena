using System;
using Foresight;
using Foresight.Tests;
using NUnit.Framework;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public abstract class OnlineShoulderTests : OnlineTests<Match, Shoulder.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match(seed, About) { Trust = true };
        protected override Follower<Match, Shoulder.Sim.Event> Follower(bool watching) => new ShoulderFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.5f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        /// <summary>On the truck, and the driver with it across the road.</summary>
        protected override Vector3 At(Match g, int who) => g.P[who].Chest + new Vector3(who == g.Driver ? g.X : 0f, 0f, 0f);
        protected override Vector3 Looks(Match g, int who) => new Vector3(g.P[who].Yaw, g.P[who].Pitch, 0f);
        protected override bool Over(Match g) => g.Phase == Phase.Over;
        protected override (string kind, int who) What(in Shoulder.Sim.Event e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Hurt", "Load", "Crash", "Glass", "Stands" };
        protected override string Ends => "End";
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Trust" || f.Name == "Road" || f.Name == "Driver" || f.Name == "Drives";
        protected override float Longest => Rules.Battery + Rules.Stopping + Rules.Stand + 2f;
        protected override float RivalSpeed => 7f;
        /// <summary>A blow throws whoever takes it.</summary>
        protected override float OwnOff => 0.02f;
        protected override float OwnSpeed => 4f;
    }

    public class OnlineShoulderJoinerDrives : OnlineShoulderTests { protected override int About => 1; }
    public class OnlineShoulderJoinerClimbs : OnlineShoulderTests { protected override int About => 0; }
}
