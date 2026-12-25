using System.Collections.Generic;
using Flesh.Sim;
using UnityEngine;

namespace Flesh
{
    /// <summary>
    /// The picture: two paper figures with everything that can be hit drawn inside them. What you see is what the rules see: a body
    /// part, an organ, the blade, the shield and a wound are all drawn exactly where they are and as big as they are.
    /// </summary>
    public sealed class FleshArt
    {
        static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static readonly Color Ink = Hex(0x1d130c), Paper = Hex(0xfffaf0), Blood = Hex(0xb3101c);
        static readonly Color Shade = Hex(0xe6d9bf), Behind = Hex(0xeee3cc), BehindShade = Hex(0xd3c4a4), Bone = Hex(0xcbb88f), Steel = Hex(0xf4f7f8), SteelShade = Hex(0xaebac0),
            Wall = Hex(0xf2b51f), Sun = Hex(0xf7cd58), Panel = Hex(0xe2a013), Floor = Hex(0x8a4218), FloorEdge = Hex(0xa55422), FloorLine = Hex(0x743410), Stain = Hex(0x6d0911),
            Vessel = Hex(0xeda08c), Soft = Hex(0xf6d9c6), Tendon = Hex(0xe8c979), Edge = Hex(0x9b7b4c), HitEdge = Hex(0x5e060d), Open = Hex(0x7d0610), Wood = Hex(0x9a5a2a);
        /// <summary>Headband, sash and shield rim: whose they are.</summary>
        public static readonly Color[] Trim = { Hex(0xe8432f), Hex(0x2a6fe0) };

        // Drawn from behind forwards.
        static readonly int[] Trunk = { 1, 3, 2, 0 }, FrontLeg = { 10, 11, 12 }, RightBack = { 4, 5, 6, 13, 14, 15 }, LeftBack = { 7, 8, 9, 13, 14, 15 }, Right = { 4, 5, 6 }, Left = { 7, 8, 9 };

        struct Drop { public Vector2 At, Going; public float R; }
        struct Spark { public Vector2 At, Going; public float Left; }
        struct Spot { public float X, Deep, R; }
        readonly List<Drop> drops = new List<Drop>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Spot> stains = new List<Spot>();
        readonly Vector2[][] trails = { new Vector2[18], new Vector2[18] };
        readonly int[] trailed = new int[2];
        readonly Vector2[] dropped = new Vector2[2];
        readonly float[] droppedAt = { -1f, -1f };
        readonly System.Random dice = new System.Random(5);

        /// <summary>The middle of the picture, how many metres one unit of the screen is (it's 1080 high), and where its edges are.</summary>
        public float Middle, Unit = 0.003f, Low = -0.5f, High = 2.6f, Half = 2.8f;

        Pen pen;
        float line, time;

        float Dice(float from, float to) => from + (float)dice.NextDouble() * (to - from);

        /// <summary>A new bout: everything clean again.</summary>
        public void Clear()
        {
            drops.Clear(); sparks.Clear(); stains.Clear();
            for (int i = 0; i < 2; i++) { trailed[i] = 0; droppedAt[i] = -1f; }
        }

        // ---------------------------------------------------------------- what flies about

        public void Bleed(Vector2 at, float depth)
        {
            for (int i = 0; i < Mathf.Min(14, 2 + depth * 160); i++) drops.Add(new Drop { At = at, Going = new Vector2(Dice(-1.2f, 1.2f), Dice(0f, 1.8f)), R = Dice(0.006f, 0.015f) });
        }
        public void Scatter(Vector2 at, float speed)
        {
            for (int i = 0; i < Mathf.Min(12, speed); i++) sparks.Add(new Spark { At = at, Going = new Vector2(Dice(-3f, 3f), Dice(0f, 4f)), Left = 0.25f });
        }

        /// <summary>dt: in the fighters' own time. real: in ours.</summary>
        public void Move(FleshState s, float dt, float real)
        {
            foreach (var f in s.Figures)
            {
                for (int i = 0; i < f.ScarCount; i++)
                {
                    var w = f.Scars[i];
                    if (Dice(0f, 1f) < dt * w.Depth * (w.Bad ? 260f : 90f) * (s.Time - w.Born < 12f ? 1f : 0.2f)) drops.Add(new Drop { At = f.At(w), Going = new Vector2(f.V * 0.5f + Dice(-0.2f, 0.2f), 0f), R = Dice(0.006f, 0.013f) });
                }
                // Where the blade was in the last few frames.
                var t = trails[f.Who];
                if (real > 0f)
                {
                    int n = Mathf.Min(trailed[f.Who], 8);
                    for (int i = n * 2 - 1; i >= 0; i--) t[i + 2] = t[i];
                    t[0] = f.Tip(0.4f); t[1] = f.Tip();
                    trailed[f.Who] = n + 1;
                }
                if (!f.ShieldLost) droppedAt[f.Who] = -1f; else if (droppedAt[f.Who] < 0f) { droppedAt[f.Who] = s.Time; dropped[f.Who] = f.Joints[Bones.Wrist(1)]; }
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Going.y -= 9.8f * dt; d.At += d.Going * dt;
                drops[i] = d;
                if (d.At.y > 0f) continue;
                drops.RemoveAt(i);
                if (stains.Count > 260) stains.RemoveAt(0);
                stains.Add(new Spot { X = d.At.x, Deep = Dice(0.01f, 0.1f), R = d.R * Dice(1f, 2.5f) });
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var p = sparks[i];
                p.Left -= dt; p.Going.y -= 9.8f * dt; p.At += p.Going * dt;
                if (p.Left > 0f) sparks[i] = p; else sparks.RemoveAt(i);
            }
            since = real;
        }
        float since;

        // ---------------------------------------------------------------- the picture

        public void Draw(Pen pen, FleshState s, bool[] mine)
        {
            this.pen = pen; time = s.Time;
            line = Mathf.Max(4f * Unit, 0.03f);
            Room(s);
            foreach (var f in s.Figures) Swish(f);
            // Whoever has fallen lies behind the one who still stands.
            var first = s.Figures[1].Down && !s.Figures[0].Down ? 1 : 0;
            Fighter(s.Figures[first]); Fighter(s.Figures[1 - first]);
            foreach (var d in drops) pen.Disc(d.At, d.R, Blood);
            foreach (var p in sparks) pen.Line(p.At, p.At + p.Going * 0.02f, 2.5f * Unit, Paper);
            foreach (var f in s.Figures) Wrench(f, mine[f.Who] && !s.Figures[1 - f.Who].Down);
        }

        void Room(FleshState s)
        {
            float x0 = Middle - Half, x1 = Middle + Half;
            pen.Box(x0 - 1f, Low - 1f, x1 + 1f, High + 1f, Wall);
            pen.Disc(new Vector2(Middle * 0.85f, 1.35f), 1.25f, Sun);
            // The wall is further away, so it moves less.
            const float every = 1.6f;
            float shift = Middle * 0.5f;
            for (int i = Mathf.FloorToInt((x0 - shift) / every); i * every + shift < x1 + 0.1f; i++) pen.Box(i * every + shift, 0f, i * every + shift + 6f * Unit, High + 1f, Panel);
            pen.Box(x0 - 1f, 0.42f - 6f * Unit, x1 + 1f, 0.42f, Panel);
            pen.Box(x0 - 1f, Low - 1f, x1 + 1f, 0.12f, Floor);
            pen.Box(x0 - 1f, 0.12f - 5f * Unit, x1 + 1f, 0.12f, FloorEdge);
            for (int i = 0; i < 5; i++) { float y = -0.03f - i * i * 0.028f - i * 0.07f; pen.Box(x0 - 1f, y - 1.2f * Unit, x1 + 1f, y + 1.2f * Unit, FloorLine); }
            foreach (var f in s.Figures) pen.Oval(new Vector2(f.X, -0.02f), 0.6f, 0.055f, FloorLine);
            foreach (var p in stains) pen.Oval(new Vector2(p.X, -p.Deep), p.R * 1.8f, p.R * 0.6f, Stain);
        }

        static float R(int part) => (float)Part.All[part].Of.R;

        void Group(Figure f, int[] parts, Color fill, Color shade)
        {
            foreach (int n in parts) pen.Pill(f.Parts[n], R(n) + line / 2f, Ink);
            var light = new Vector2(-0.022f, 0.018f);
            foreach (int n in parts)
            {
                var p = f.Parts[n];
                pen.Pill(p, R(n), shade);
                pen.Clip(p, R(n));
                pen.Pill(new Limb { A = p.A + light, B = p.B + light }, R(n), fill);
                pen.Unclip();
            }
            foreach (int n in parts) Insides(f, n);
            for (int i = 0; i < f.ScarCount; i++) if (System.Array.IndexOf(parts, f.Scars[i].Part) >= 0) Wound(f, f.Scars[i]);
        }

        /// <summary>Bones, and everything that can be hit. What's been hit is red.</summary>
        void Insides(Figure f, int n)
        {
            var of = Part.All[n].Of;
            float length = f.Parts[n].Length, r = R(n);
            int gone = f.Gone[n];
            if (of.Bone)
            {
                Vector2 a = f.At(n, of.Kind == Kind.Foot ? 0f : 0.01f, (float)of.BoneO), b = f.At(n, length, (float)of.BoneO);
                if ((gone & Part.BoneBit) != 0) pen.Dashes(a, b, (float)of.BoneR * 2f, Blood, 0.06f, 0.05f); else pen.Line(a, b, (float)of.BoneR * 2f, Bone);
            }
            if (of.Shell)
            {
                float at = r - (float)(of.ShellFrom + of.ShellTo) / 2f, thick = Mathf.Max(1.5f * Unit, (float)(of.ShellTo - of.ShellFrom) * 0.8f);
                if (of.Kind == Kind.Chest) pen.Rim(f.Parts[n], at, thick, Bone, 0.022f, 0.022f); else pen.Rim(f.Parts[n], at, thick, Bone);
            }
            // The big ones first, so that they don't cover the small ones.
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < of.Inside.Length; k++)
                {
                    var o = of.Inside[k];
                    if (o.R > 0.05 != (pass == 0)) continue;
                    bool hit = (gone & 1 << k) != 0;
                    var at = f.At(n, (float)o.T * length, (float)o.O);
                    pen.Disc(at, (float)o.R + 0.6f * Unit, hit ? HitEdge : Edge);
                    pen.Disc(at, (float)o.R - 0.6f * Unit, hit ? Blood : o.Bleed > 0.02 ? Vessel : o.R > 0.03 ? Soft : Tendon);
                }
        }

        /// <summary>A wound where it really is, as deep as it really went, and the stain spreading round it.</summary>
        void Wound(Figure f, Scar w)
        {
            pen.Clip(f.Parts[w.Part], R(w.Part));
            var red = Blood; red.a = 0.5f;
            pen.Disc(f.At(w), (0.012f + 0.16f * Mathf.Sqrt(w.Depth) * Mathf.Min(1f, 0.25f + (time - w.Born) / 5f)) * (w.Thrust ? 0.6f : 0.85f), red);
            pen.Unclip();
            if (w.Thrust) { pen.Line(f.At(w.Part, w.Hole.x, w.Hole.y), f.At(w.Part, w.Hole.x + w.Way.x, w.Hole.y + w.Way.y), Mathf.Max(2.5f * Unit, 0.016f), Open); return; }
            float length = f.Parts[w.Part].Length;
            for (int k = 0; k < w.Marks; k++)
            {
                Vector3 a = w.Trace[k], b = k + 1 < w.Marks ? w.Trace[k + 1] : a;
                int between = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.01f), 1, 12);
                for (int i = 0; i < between; i++)
                {
                    // Straight in, towards the middle of the limb.
                    var m = Vector3.Lerp(a, b, i / (float)between);
                    float q = Mathf.Clamp(m.x, 0f, length), l = Mathf.Max(1e-4f, new Vector2(m.x - q, m.y).magnitude);
                    pen.Line(f.At(w.Part, m.x, m.y), f.At(w.Part, m.x + (q - m.x) / l * m.z, m.y - m.y / l * m.z), Mathf.Max(2.5f * Unit, 0.013f), Open);
                }
            }
        }

        readonly Vector2[] curve = new Vector2[7];

        void Headgear(Figure f)
        {
            float l = f.Parts[0].Length;
            var c = Trim[f.Who];
            Vector2 At(float along, float forward) => f.At(0, along, forward);
            pen.Clip(f.Parts[0], R(0)); // hair, on the back and top
            pen.Disc(At(l + 0.045f, -0.05f), 0.095f, Ink); pen.Disc(At(0.01f, -0.105f), 0.075f, Ink);
            pen.Line(At(l - 0.004f, -0.12f), At(l + 0.012f, 0.12f), 0.028f, c);
            pen.Unclip();
            pen.Disc(At(l + 0.105f, -0.055f), 0.036f, Ink);
            for (int k = 0; k < 2; k++)
            {
                Vector2 a = At(l, -0.092f), b = At(l - 0.04f - 0.05f * k + 0.012f * Mathf.Sin(time * 7f + k), -0.17f - 0.03f * k);
                Pen.Curve(a, (a + b) / 2f + Vector2.up * 0.03f, b, curve);
                pen.Trace(0.02f, c, false, curve);
            }
            float thin = Mathf.Max(2f * Unit, 0.012f);
            if (f.Down) pen.Line(At(l - 0.045f, 0.045f), At(l - 0.045f, 0.07f), thin, Ink); else pen.Disc(At(l - 0.045f, 0.058f), 0.0085f, Ink);
            pen.Line(At(-0.03f, 0.055f), At(-0.028f, 0.08f), thin, Ink);
            if ((f.Gone[0] & 1) != 0) pen.Disc(At(l / 2f, 0f), 0.035f, Blood);
        }

        void Sword(Figure f)
        {
            const float l = (float)Rules.Blade, guard = (float)Rules.GuardAt, wide = (float)Rules.GuardSize;
            Vector2 way = f.Point, side = new Vector2(-way.y, way.x);
            Vector2 At(float s, float o) => f.Hilt + way * s + side * o;
            Vector2 a = At(0.04f, 0.015f), b = At(l - 0.09f, 0.011f), tip = At(l, 0f), c = At(l - 0.09f, -0.011f), d = At(0.04f, -0.015f);
            pen.Trace(Mathf.Max(3f * Unit, 0.02f), Ink, true, a, b, tip, c, d);
            pen.Shape(Steel, a, b, tip, c, d);
            pen.Shape(SteelShade, At(0.04f, 0f), tip, c, d);
            pen.Line(At(-0.12f, 0f), At(0.05f, 0f), 0.036f, Ink);
            pen.Line(At(guard, -wide), At(guard, wide), 0.04f, Ink);
            pen.Line(At(guard, -wide), At(guard, wide), 0.02f, Trim[f.Who]);
        }

        readonly Vector2[] outer = new Vector2[13], inner = new Vector2[13];

        /// <summary>The shield, seen edge on: a curved board with an iron boss. Exactly as long, and just where, it stops a blade.</summary>
        void Board(Limb q, int who)
        {
            Vector2 middle = (q.A + q.B) / 2f, way = (q.B - q.A).normalized, out_ = new Vector2(way.y, -way.x) * (who == 0 ? 1f : -1f);
            pen.Line(middle + out_ * 0.02f, middle + out_ * 0.062f, 0.13f, Ink);
            pen.Line(middle + out_ * 0.02f, middle + out_ * 0.062f, 0.09f, SteelShade);
            Pen.Curve(q.A, middle + out_ * 0.085f, q.B, outer); Pen.Curve(q.A, middle + out_ * 0.02f, q.B, inner);
            float wide = Mathf.Max(5f * Unit, 0.045f);
            pen.Trace(wide, Ink, false, outer); pen.Trace(wide, Ink, false, inner);
            wide = Mathf.Max(2f * Unit, 0.022f);
            pen.Trace(wide, Trim[who], false, outer); pen.Trace(wide, Trim[who], false, inner);
            pen.Band(outer, inner, Wood);
        }

        void Shield(Figure f)
        {
            if (!f.ShieldLost) { Board(f.Board, f.Who); return; }
            // Let go of: it drops where it was.
            float t = Mathf.Max(0f, time - droppedAt[f.Who]), half = (float)Rules.ShieldHalf, a = Mathf.Clamp(t * 5f, 0f, 1.5f) * -f.Face;
            var at = dropped[f.Who];
            at.y = Mathf.Max(0.05f, at.y - 4.9f * t * t);
            var up = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * half;
            Board(new Limb { A = at - up, B = at + up }, f.Who);
        }

        void Fighter(Figure f)
        {
            Group(f, f.LeftHanded ? RightBack : LeftBack, Behind, BehindShade);
            if (f.Raised < 0.5f) Shield(f);
            Group(f, Trunk, Paper, Shade);
            Headgear(f);
            Group(f, FrontLeg, Paper, Shade);
            var c = Trim[f.Who]; // the sash
            pen.Bar(f.At(3, 0.02f, -0.118f), f.At(3, 0.02f, 0.118f), 0.05f, c);
            if (!f.Down) pen.Bar(f.At(3, 0.01f, -0.1f), f.At(3, -0.2f, -0.17f - 0.02f * Mathf.Sin(time * 5f)), 0.03f, c);
            if (f.Raised >= 0.5f) Shield(f);
            Sword(f);
            Group(f, f.LeftHanded ? Left : Right, Paper, Shade);
            for (int n = 0; n < 4; n++)
            {
                if ((f.Broken & 1 << n) == 0) continue;
                var at = f.Joints[Bones.Bends[n].ToA];
                pen.Disc(at, 0.034f + 1f * Unit, Ink); pen.Disc(at, 0.034f - 1f * Unit, Blood);
            }
        }

        /// <summary>The air a quick blade has just been through.</summary>
        void Swish(Figure f)
        {
            var t = trails[f.Who];
            int n = trailed[f.Who];
            for (int i = 1; i < n; i++)
            {
                Vector2 a0 = t[i * 2], a1 = t[i * 2 + 1], b0 = t[i * 2 - 2], b1 = t[i * 2 - 1];
                float fast = (b1 - a1).magnitude / Mathf.Max(since, 0.004f);
                if (fast < 2.5f) continue;
                var c = Paper; c.a = 0.55f * (n - i) / n * Mathf.Clamp01((fast - 2.5f) / 5f);
                pen.Quad(a0, a1, b1, b0, c);
            }
        }

        /// <summary>The force of a wrench on a stuck blade, and where it's stuck.</summary>
        void Wrench(Figure f, bool mine)
        {
            if (!f.Stuck) return;
            float force = f.Burst.magnitude;
            if (force > 60f)
            {
                Vector2 way = f.Burst / force, side = new Vector2(-way.y, way.x), end = f.Hilt + way * (force / 1000f * 0.75f + 14f * Unit);
                pen.Bar(f.Hilt, end, 11f * Unit, Ink); pen.Shape(Ink, end + way * 22f * Unit, end + side * 17f * Unit, end - side * 17f * Unit);
                pen.Bar(f.Hilt, end, 6f * Unit, Blood); pen.Shape(Blood, end + way * 16f * Unit, end + side * 12f * Unit, end - side * 12f * Unit);
            }
            if (!mine) return;
            float r = (17f + 3f * Mathf.Sin(time * 15f)) * Unit;
            pen.Ring(f.StuckAt, r, 7f * Unit, Ink); pen.Ring(f.StuckAt, r, 3.5f * Unit, Paper);
        }

        /// <summary>Where a player points: the tip of the sword tries to get there.</summary>
        public void Cursor(Vector2 at, Color c)
        {
            pen.Ring(at, 11f * Unit, 6f * Unit, Paper); pen.Ring(at, 11f * Unit, 2.5f * Unit, c); pen.Disc(at, 2.6f * Unit, c);
        }

        /// <summary>From a label to its wound.</summary>
        public void Lead(Vector2 wound, Vector2 label)
        {
            pen.Line(wound, label, 2.5f * Unit, Ink); pen.Ring(wound, 8f * Unit, 2.5f * Unit, Ink);
        }

        public void Cover(float much)
        {
            var c = Ink; c.a = much;
            pen.Quad(new Vector2(Middle - Half - 1f, Low - 1f), new Vector2(Middle + Half + 1f, Low - 1f), new Vector2(Middle + Half + 1f, High + 1f), new Vector2(Middle - Half - 1f, High + 1f), c);
        }
    }
}
