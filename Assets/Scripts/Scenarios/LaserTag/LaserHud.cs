using Laser.Sim;
using UnityEngine;

namespace Laser
{
    /// <summary>
    /// What is written over the picture, in the same glowing lines: points, towers, the clock, a small map, power and the crosshair.
    /// It keeps clear of the arena's own score at the top.
    /// </summary>
    public sealed class LaserHud
    {
        const float Round = 2f * Mathf.PI, Edge = 66f;

        readonly LaserPen pen;
        string note;
        Color noteInk;
        float noteAge, noteLong, noteHigh, blip, look, sweep;
        Vector2 seen;
        Vector3 from;
        readonly int[] points = { -1, -1 };
        readonly string[] pointText = new string[2];
        int second = -999;
        string clockText = "";

        public LaserHud(LaserPen pen) { this.pen = pen; }

        public void Reset() { note = null; blip = look = sweep = 0f; second = -999; points[0] = points[1] = -1; }

        void Say(string text, Color c, float lasts = 1.5f, float high = 70f) { note = text; noteInk = c; noteAge = 0f; noteLong = lasts; noteHigh = high; }

        public void Happen(Match g, in Laser.Sim.Event e, int me)
        {
            bool mine = e.Who == me;
            switch (e.Kind)
            {
                case Ev.Shot: if (!mine) { blip = 1.6f; seen = g.P[e.Who].Flat; } break;
                case Ev.Tag: if (mine) Say("TAGGED", LaserPerson.Yellow); else from = g.P[e.Who].At; break;
                case Ev.Blocked: if (mine) Say("NO TAG: THEY CAN'T BE HIT YET", LaserPerson.Orange, 1f, 36f); break;
                case Ev.Chip: if (!mine) Say("YOUR TOWER IS UNDER FIRE", LaserPerson.Orange, 1.4f, 38f); break;
                case Ev.Tower: if (mine) Say("TOWER DOWN  +" + Rules.Prize, LaserPerson.Yellow, 2f, 60f); else Say("YOU LOST YOUR TOWER", LaserPerson.Orange, 2f, 60f); break;
                case Ev.Wasted: if (mine) Say(e.N == 1 ? "THEIR TOWER IS DOWN" : me == 0 ? "TOO FAR: STEP INSIDE THE BLUE RING" : "TOO FAR: STEP INSIDE THE RED RING", LaserPerson.Orange, 1.4f, 36f); break;
                case Ev.Empty: if (mine) Say("NO POWER", LaserPerson.Orange, 1f, 46f); break;
                case Ev.Back: if (mine) Say("BACK ON", LaserPerson.Green, 0.9f, 56f); break;
                case Ev.Last: Say("NEXT POINT WINS", LaserPerson.Yellow, 2.4f, 64f); break;
            }
        }

        void Line(float x, float y, float u, float v, Color c, float much, float wide) => pen.Line(new Vector3(x, y), new Vector3(u, v), c, much, wide);

        /// <param name="yaw">Which way they look.</param>
        public void Draw(Match g, int me, float yaw, float clock, float w, float h, float dt)
        {
            Player p = g.P[me], q = g.P[1 - me];
            bool watching = NetSession.Watching;
            for (int side = 0; side < 2; side++)
            {
                int i = side == 0 ? me : 1 - me;
                float x = side == 0 ? Edge : w - Edge, s = side == 0 ? 1f : -1f;
                var c = LaserPerson.Team[i];
                if (points[i] != g.P[i].Score) pointText[i] = (points[i] = g.P[i].Score).ToString();
                LaserLetters.Write(pen, watching ? i == 0 ? "RED" : "BLUE" : side == 0 ? "YOU" : "RIVAL", x, 56f, 32f, c, side);
                LaserLetters.Write(pen, pointText[i], x, 106f, 82f, c, side, 1.1f, 2.6f);
                if (g.Down[i] > 0f) LaserLetters.Write(pen, "TOWER " + Mathf.CeilToInt(g.Down[i]), x, 214f, 20f, c, side, 0.6f, 1.4f);
                else for (int k = 0; k < Rules.Hits; k++) { float u = x + s * (4f + k * 24f); bool on = k < g.Hits[i]; Line(u, 212f, u, 236f, c, on ? 1f : 0.16f, on ? 3f : 1.4f); }
            }

            // The clock, under the arena's score
            int left = Mathf.Max(0, Mathf.CeilToInt(g.Left));
            bool late = left <= 10 && !g.Last;
            if (left != second) { second = left; clockText = left / 60 + ":" + (left % 60).ToString("00"); }
            LaserLetters.Write(pen, g.Last ? "NEXT POINT" : clockText, w * 0.5f, 104f, g.Last ? 34f : 46f, late ? LaserPerson.Hot : LaserPerson.Green, 0.5f, late ? 1.2f + 0.6f * Mathf.Sin(clock * 12f) : 1f, 2.2f);
            Map(g, p, q, me, yaw, w * 0.5f, 236f, dt);
            Power(p, me, h, clock);

            // The crosshair, green while a tag is to be had
            float cx = w * 0.5f, cy = h * 0.5f, gap = p.Cool > 0f ? 15f : 9f;
            var aim = p.Out > 0f ? new Color(0.4f, 0.4f, 0.4f) : q.Out <= 0f && q.Safe <= 0f && p.Power > 0 ? LaserPerson.Green : new Color(0.6f, 0.7f, 0.8f);
            Line(cx + gap, cy, cx + gap + 16f, cy, aim, 1f, 1.9f); Line(cx - gap, cy, cx - gap - 16f, cy, aim, 1f, 1.9f); Line(cx, cy + gap, cx, cy + gap + 16f, aim, 1f, 1.9f); Line(cx, cy - gap, cx, cy - gap - 16f, aim, 1f, 1.9f);
            Line(cx - 0.1f, cy, cx + 0.1f, cy, Color.white, 0.8f, 1.6f);

            if (g.Over)
            {
                bool won = g.Winner == me;
                LaserLetters.Write(pen, g.Winner < 0 ? "DRAW" : watching ? g.Winner == 0 ? "RED WINS" : "BLUE WINS" : won ? "YOU WIN" : "RIVAL WINS", cx, h * 0.3f, 110f, g.Winner < 0 ? LaserPerson.Yellow : won || watching ? LaserPerson.Green : LaserPerson.Hot, 0.5f, 1.2f, 3.2f);
            }
            else if (p.Out > 0f)
            {
                LaserLetters.Write(pen, watching ? "OUT" : "YOU'RE OUT", cx, h * 0.31f, 64f, LaserPerson.Hot, 0.5f, 1.2f, 2.6f);
                if (!watching) LaserLetters.Write(pen, "RUN FOR COVER  " + Mathf.CeilToInt(p.Out), cx, h * 0.31f + 88f, 34f, Color.white, 0.5f, 1.3f, 1.9f);
                // Where it came from
                float a = Mathf.Atan2(from.x - p.At.x, from.z - p.At.z) - yaw * Mathf.Deg2Rad;
                var tip = new Vector2(cx + Mathf.Sin(a) * 204f, cy - Mathf.Cos(a) * 204f);
                for (int s = -1; s < 2; s += 2) Line(tip.x, tip.y, cx + Mathf.Sin(a + s * 0.16f) * 170f, cy - Mathf.Cos(a + s * 0.16f) * 170f, LaserPerson.Hot, 1.4f, 2.8f);
            }
            else if (note != null && !watching && (noteAge += dt) < noteLong)
            {
                float much = Mathf.Min(1f, (noteLong - noteAge) * 4f), high = noteHigh * (1f + Mathf.Max(0f, 0.12f - noteAge) * 3f);
                high = Mathf.Min(high, high * (w - 160f) / LaserLetters.Wide(note, high));
                LaserLetters.Write(pen, note, cx, h * 0.35f - high * 0.5f, high, noteInk, 0.5f, 1.15f * much, high > 50f ? 2.6f : 1.9f);
            }
        }

        /// <summary>Towers always, the rival only when they shoot, run close by or can be seen from here.</summary>
        void Map(Match g, Player p, Player q, int me, float yaw, float x, float y, float dt)
        {
            const float R = 56f, Scale = R / 26f;
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            Vector2 Put(Vector2 at)
            {
                var d = at - p.Flat;
                var v = Vector2.ClampMagnitude(new Vector2(d.x * cos - d.y * sin, -(d.x * sin + d.y * cos)) * Scale, R - 5f);
                return new Vector2(x + v.x, y + v.y);
            }
            for (int i = 0; i < 24; i++) Line(x + Mathf.Cos(i / 24f * Round) * R, y + Mathf.Sin(i / 24f * Round) * R, x + Mathf.Cos((i + 1) / 24f * Round) * R, y + Mathf.Sin((i + 1) / 24f * Round) * R, LaserPerson.Green, 0.4f, 1.2f);
            Color mine = LaserPerson.Team[me], theirs = LaserPerson.Team[1 - me];
            Line(x, y - 7f, x - 5f, y + 5f, mine, 1f, 1.35f); Line(x, y - 7f, x + 5f, y + 5f, mine, 1f, 1.35f); Line(x - 5f, y + 5f, x + 5f, y + 5f, mine, 1f, 1.35f);
            sweep += dt * 2.4f;
            Line(x, y, x + Mathf.Sin(sweep) * R, y - Mathf.Cos(sweep) * R, LaserPerson.Green, 0.3f, 1.1f);
            for (int i = 0; i < 2; i++)
            {
                var a = Put(Field.Tower(i));
                float much = g.Down[i] > 0f ? 0.2f : 0.8f;
                var c = LaserPerson.Team[i];
                Line(a.x - 5f, a.y - 5f, a.x + 5f, a.y - 5f, c, much, 1.2f); Line(a.x + 5f, a.y - 5f, a.x + 5f, a.y + 5f, c, much, 1.2f); Line(a.x + 5f, a.y + 5f, a.x - 5f, a.y + 5f, c, much, 1.2f); Line(a.x - 5f, a.y + 5f, a.x - 5f, a.y - 5f, c, much, 1.2f);
            }
            if ((look += dt) > 0.15f)
            {
                look = 0f;
                if (q.Loud > 0f && (q.Flat - p.Flat).magnitude < Rules.Heard || Field.Open(p.Eye, q.Chest)) { blip = Mathf.Max(blip, 0.6f); seen = q.Flat; }
            }
            if ((blip -= dt) <= 0f) return;
            var b = Put(seen);
            Line(b.x - 0.1f, b.y, b.x + 0.1f, b.y, theirs, Mathf.Min(1f, blip) * 2.2f, 5f);
        }

        void Power(Player p, int me, float h, float clock)
        {
            float y = h - 136f;
            bool low = p.Power < 3;
            var c = low ? LaserPerson.Orange : LaserPerson.Team[me];
            LaserLetters.Write(pen, low && !p.Home ? "POWER LOW: GO TO YOUR TOWER" : "POWER", Edge, y, 25f, c, 0f, low ? 1f + 0.5f * Mathf.Sin(clock * 9f) : 1f, 1.7f);
            for (int i = 0; i < Rules.Shots; i++)
            {
                float u = Edge + i * 31f, v = y + 42f, much = i < p.Power ? 0.9f : 0.3f;
                Line(u, v, u + 20f, v, c, much, 1.4f); Line(u + 20f, v, u + 20f, v + 30f, c, much, 1.4f); Line(u + 20f, v + 30f, u, v + 30f, c, much, 1.4f); Line(u, v + 30f, u, v, c, much, 1.4f);
                if (i < p.Power) for (int k = 1; k < 4; k++) Line(u + k * 5f, v + 4f, u + k * 5f, v + 26f, c, 0.95f, 1.7f);
            }
        }
    }
}
