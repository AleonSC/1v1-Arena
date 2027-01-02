using System;
using Foresight;
using Foresight.Tests;
using Sector.Sim;
using UnityEngine;

namespace Sector.Tests
{
    /// <summary>The host's game and the joiner's, with a line in between. How to run these: README, "Tests".</summary>
    public class OnlineSectorTests : OnlineTests<Match, Moment>
    {
        protected override float Dt => Rules.Dt;
        protected override long Taps => Stick.Taps;
        protected override bool Wide => false;
        protected override Match New(int seed) => new Match(seed);
        protected override Follower<Match, Moment> Follower(bool watching) => new MatchFollower(watching);
        protected override Func<Match, long> Bot(int who, int seed) { var b = new Brain(0.7f, seed); return g => b.Think(g, who).Pack(); }
        protected override void Step(Match g, long a, long b) => g.Step(Stick.Unpack(a), Stick.Unpack(b));
        protected override long Again(long pressed) => Stick.Unpack(pressed).Pack();
        protected override Vector3 At(Match g, int who) => new Vector3(g.P[who].Sights.x, g.P[who].Sights.y, g.P[who].At);
        protected override Vector3 Looks(Match g, int who) => Vector3.zero;
        protected override bool Over(Match g) => g.Over;
        protected override (string kind, int who) What(in Moment e) => (e.Kind.ToString(), e.Who);
        protected override string[] Counted => new[] { "Shot", "Miss", "Pull", "Fire", "Load", "Shut", "Off", "Zap", "Stun", "Up" };
        protected override string Ends => "Win";
        protected override bool Skip(System.Reflection.FieldInfo f) => base.Skip(f) || f.Name == "Course" || f.Name == "Mine";
        // They run at 8 to 11 metres a second, and stop for the board
        protected override float RivalSpeed => 14f;
        protected override float RivalOff => 0.6f;
    }
}
