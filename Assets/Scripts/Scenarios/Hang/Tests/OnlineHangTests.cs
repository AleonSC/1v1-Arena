using System;
using Foresight;
using Foresight.Tests;
using Hang.Sim;
using UnityEngine;

namespace Hang.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineHangTests : OnlineTests<Chase, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Chase New(int seed) => new Chase(seed);
        protected override Follower<Chase, Moment> Follower(bool watching) => new HangFollower(watching);
        protected override Func<Chase, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Chase g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Chase g, int who) => g.P[who].At;
        protected override Vector3 Looks(Chase g, int who) => Vector3.zero;
        protected override bool Over(Chase g) => g.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Hit", "Yank", "Read" };
        protected override string Ends => "Fall";
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Avenue";
        // They kick each other about at 40 metres a second, and that can't be foreseen
        protected override float OwnOff => 0.5f;
        protected override float OwnSpeed => 45f;
        protected override float RivalSpeed => 12f;
        protected override float Jump => 0.3f;
    }
}
