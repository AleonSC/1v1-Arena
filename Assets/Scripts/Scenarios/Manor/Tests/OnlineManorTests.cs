using System;
using Foresight;
using Foresight.Tests;
using Manor.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Manor.Tests
{
    /// <summary>The host's house and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineManorTests : OnlineTests<Match, Manor.Sim.Event>
    {
        protected override float Dt => Rules.Frame;
        protected override long Taps => Stick.Taps;
        protected override Match New(int seed) => new Match(seed);
        protected override Follower<Match, Manor.Sim.Event> Follower(bool watching) => new ManorFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.6f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        /// <summary>The guest is somewhere. The house is where it looks, and has so much dread.</summary>
        protected override Vector3 At(Match g, int who) => g.IsGuest == who ? new Vector3(g.Guest.At.x, 0f, g.Guest.At.y) : new Vector3((int)g.Host.Room, g.Host.Cam, g.Host.Dread);
        protected override Vector3 Looks(Match g, int who) => g.IsGuest == who ? new Vector3(Mathf.Sin(g.Guest.A), Mathf.Cos(g.Guest.A), g.Guest.Ammo) : default;
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Manor.Sim.Event e) => (e.Kind.ToString(), 0);
        protected override string[] Counted => new[] { "Play", "Hop", "Open", "Enter", "Take", "Shot", "Hit", "Hurt", "Foot" };
        protected override string Ends => "Over";
        /// <summary>Nav only remembers what it has worked out.</summary>
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name.Contains("Nav");
        protected override float Longest => Rules.Seconds * 2f + Rules.Between + 2f;
        protected override float RivalSpeed => Rules.Run;
    }
}
