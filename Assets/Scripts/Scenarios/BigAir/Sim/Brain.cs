using UnityEngine;

namespace Bmx.Sim
{
    /// <summary>The bot: picks something to ride at, plans what fits into the flight, and does that. The better it is, the more it plans and the less it gets wrong.</summary>
    public sealed class Brain
    {
        /// <summary>A line through the park: where to come from, and where to go over.</summary>
        readonly struct Line
        {
            public readonly Spot Spot; public readonly Vector3 From, To; public readonly bool Hop;
            public Line(Spot spot, float fx, float fz, float tx, float tz, bool hop = false) { Spot = spot; From = new Vector3(fx, 0f, fz); To = new Vector3(tx, 0f, tz); Hop = hop; }
        }

        static readonly Line[] lines =
        {
            new Line(Spot.North, -4f, 8f, -4f, 22f), new Line(Spot.North, 10f, 8f, 10f, 22f), new Line(Spot.South, 4f, -8f, 4f, -22f), new Line(Spot.South, -12f, -6f, -12f, -22f),
            new Line(Spot.East, 25f, 6f, 32f, 6f), new Line(Spot.East, 25f, -6f, 32f, -6f), new Line(Spot.West, -24f, 6f, -32f, 6f), new Line(Spot.West, -24f, -6f, -32f, -6f),
            new Line(Spot.Box, -11.5f, 0f, 0f, 0f), new Line(Spot.Box, 11f, 0f, 0f, 0f),
            new Line(Spot.Spine, -10.5f, 0f, -17.5f, 0f), new Line(Spot.Spine, -24f, 0f, -17.5f, 0f), new Line(Spot.Volcano, 10.5f, 0f, 17.5f, 0f), new Line(Spot.Volcano, 17.5f, 9f, 17.5f, 0f), new Line(Spot.Volcano, 17.5f, -9f, 17.5f, 0f),
            new Line(Spot.Rolls, -15f, -11.5f, -7.5f, -11.5f), new Line(Spot.Rolls, 15f, 11.5f, 7.5f, 11.5f),
            new Line(Spot.Rails, -19f, 11.5f, -14f, 11.5f, true), new Line(Spot.Rails, 19f, -11.5f, 14f, -11.5f, true), new Line(Spot.Rainbow, -11f, 3.3f, -4.6f, 3.3f), new Line(Spot.Rainbow, 11f, 3.3f, 4.6f, 3.3f),
        };

        readonly float skill;
        readonly System.Random dice;
        int line = -1, last = -1;
        bool there, planned;
        float patience, late;
        int halves, flips, tricks, side;
        bool super, slip;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Roll() => (float)dice.NextDouble();
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Choose(Game game, in Rider me)
        {
            float best = float.MinValue;
            var ahead = Game.Along(me.Yaw, Vector3.up);
            int pick = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                var l = lines[i];
                var to = l.From - Flat(me.Pos);
                float far = to.magnitude;
                float v = -far * 0.09f + Vector3.Dot(to.normalized, ahead) * 1.1f + Vector3.Dot((l.To - l.From).normalized, to.normalized) * 0.8f + Roll() * 1.6f;
                if (i == last) v -= 2.5f;
                if (l.Spot == game.Hot) v += 0.6f + 1.9f * skill;
                if (l.Spot == Spot.North || l.Spot == Spot.South || l.Spot == Spot.East || l.Spot == Spot.West) v += 0.8f;
                if (v > best) { best = v; pick = i; }
            }
            line = pick; last = pick; there = false; patience = 7f;
        }

        public Stick Think(Game game, int p)
        {
            ref var me = ref game.R[p];
            var s = new Stick();
            if (me.State == State.Down) { line = -1; planned = false; return s; }
            if (me.State == State.Air) return InAir(game, me);
            planned = false;
            if (me.State == State.Grind) { line = -1; return s; }

            if (line < 0 || (patience -= Rules.Dt) < 0f) Choose(game, me);
            var l = lines[line];
            var way = (l.To - l.From).normalized;
            var flat = Flat(me.Pos);
            if (!there && (Flat(l.From) - flat).magnitude < 2.2f) there = true;
            float past = Vector3.Dot(flat - l.From, way), wide = Mathf.Abs(Vector3.Dot(flat - l.From, Vector3.Cross(Vector3.up, way)));
            if (!there && past > -1f && past < 5f && wide < 1.2f && Vector3.Dot(Game.Along(me.Yaw, Vector3.up), way) > 0.7f) there = true;
            // Once on the line it follows that, a bit ahead of itself
            var aim = there ? l.From + way * (past + 4.5f) : l.From - way * Mathf.Min(3f, (l.From - flat).magnitude * 0.3f);
            if (there && past > (l.To - l.From).magnitude + 6f) { line = -1; return s; }
            var to = aim - flat;
            float off = Mathf.DeltaAngle(me.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            s.Move.x = Mathf.Clamp(off / 14f, -1f, 1f);
            s.Move.y = Mathf.Abs(off) < 30f ? Mathf.Lerp(0f, 1f, skill * 2f) : Mathf.Abs(off) > 95f && me.Speed > 7f ? -1f : 0f;
            if (Mathf.Abs(off) < 30f && skill > (there ? 0.4f : 0.75f)) s.Buttons |= Stick.Pedal; // the run-up; the best of them all the way there
            if (there)
            {
                if (l.Hop) { float left = (l.To - flat).magnitude; if (left < 3.6f && left > 1.4f && Mathf.Abs(off) < 10f) s.Buttons |= left > 2.4f ? Stick.Jump : 0; }
                else if (skill > 0.25f && Park.Height(me.Pos) > 0.1f) s.Buttons |= Stick.Jump; // crouched all the way up, for a bit more height
            }
            return s;
        }

        void Plan(Game game, in Rider me)
        {
            planned = true;
            line = -1;
            halves = flips = tricks = 0; super = false;
            slip = Roll() < Mathf.Lerp(0.24f, 0.07f, skill); // gets greedy
            late = Mathf.Lerp(0.28f, 0.04f, skill) * (0.5f + Roll());
            side = Roll() < 0.5f ? -1 : 1;
            float time = me.AirLong - late - Mathf.Lerp(0.4f, 0.16f, skill) + (slip ? 0.35f : 0f);
            if (time < 0.45f) return;
            int most = Mathf.Min(1 + Mathf.RoundToInt(4f * skill), Mathf.FloorToInt((time - 0.12f) / 0.45f));
            if (most > 0 && Roll() < 0.8f) halves = 1 + dice.Next(most);
            if (time > 1.12f && Roll() < 0.2f + 0.4f * skill) { flips = Roll() < 0.65f ? 1 : -1; if (time > 2.05f && Roll() < skill * 0.6f) flips *= 2; }
            if (flips != 0 && Roll() > skill) halves = 0;
            if (Roll() < 0.35f + 0.45f * skill)
            {
                if (time > 1.0f && Roll() < 0.35f) super = true;
                else tricks = time > 0.95f && Roll() < 0.6f ? Stick.Whip : Stick.Bars;
            }
            // Whatever it has done least lately
            if (tricks == Stick.Bars && Game.Fresh(me, Kind.Bars) < 0.5f && time > 0.95f) tricks = Stick.Whip;
            else if (tricks == Stick.Whip && Game.Fresh(me, Kind.Whip) < 0.5f) tricks = Stick.Bars;
        }

        Stick InAir(Game game, in Rider me)
        {
            if (!planned) Plan(game, me);
            var s = new Stick();
            if (me.AirTime < late) return s;
            float lead = Rules.Spin * Rules.Lead;
            if (Mathf.Abs(me.Spin) < halves * 180f - lead - 20f) s.Move.x = side;
            if (Mathf.Abs(me.Flip) < Mathf.Abs(flips) * 360f - Rules.Flip * Rules.Lead - 30f) s.Move.y = flips > 0 ? -1f : 1f;
            if (tricks != 0 && me.Trick == Trick.None && me.Whips + me.Barspins == 0) s.Buttons |= tricks;
            if (super && me.AirTime < me.AirLong - (slip ? 0.08f : 0.5f)) s.Buttons |= Stick.Super;
            return s;
        }
    }
}
