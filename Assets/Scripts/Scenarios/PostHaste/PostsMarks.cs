using System.Collections.Generic;
using Posts.Sim;
using UnityEngine;
using Pose = Posts.Sim.Pose;

namespace Posts
{
    /// <summary>Strokes that fists and feet leave behind, blots where they land, drops, and rings on the lake. In numbers only: PostsMarks.shader draws it.</summary>
    public sealed class PostsMarks
    {
        // As in the shader
        const float Stroke = 0f, Blot = 1f, Drop = 2f, Circle = 3f, Star = 4f, Swing = 5f;

        public static readonly Color Black = new Color(0.06f, 0.065f, 0.08f), Mist = new Color(0.10f, 0.115f, 0.14f);
        /// <summary>The arena's red and blue, as they come out of the ink stone.</summary>
        public static readonly Color[] Players = { new Color(0.80f, 0.11f, 0.07f), new Color(0.08f, 0.24f, 0.56f) };

        /// <summary>Gold leaf: a jab, a kick or a knee that is about to hit, and a fake out. Jade: a duck gets under it. Plum: an uppercut, that doesn't care about a duck.</summary>
        public static readonly Color Gold = new Color(0.96f, 0.64f, 0.05f), Jade = new Color(0.02f, 0.70f, 0.46f), Plum = new Color(0.66f, 0.16f, 0.72f);

        struct Mark { public float Kind, Size, Grows, Life, T, Seed, Soft, Falls, Turn, Much, Behind; public Vector3 At, Speed; public Color C; }
        struct Dab { public Vector3 At; public float T, On, Along; }

        readonly List<Mark> marks = new List<Mark>();
        readonly List<Dab>[] strokes = new List<Dab>[8];
        readonly Vector3[] last = new Vector3[8];
        /// <summary>How brightly each of those lights up now.</summary>
        readonly float[] glints = new float[8];
        /// <summary>What each of those is, and for a hook and an uppercut the side it comes from. Nothing for the others.</summary>
        readonly Blow[] kinds = new Blow[8];
        readonly Vector3[] swings = new Vector3[8];
        /// <summary>On the water: x and z, how far they have got, how strong.</summary>
        public readonly Vector4[] Rings = new Vector4[4];
        int ring;
        System.Random dice = new System.Random(3);

        public readonly List<Vector3> At = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<Vector4> Spot = new List<Vector4>(), More = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();

        public PostsMarks() { for (int i = 0; i < 8; i++) strokes[i] = new List<Dab>(); Reset(); }

        public void Reset()
        {
            marks.Clear();
            foreach (var s in strokes) s.Clear();
            System.Array.Clear(glints, 0, 8);
            for (int i = 0; i < 4; i++) Rings[i] = new Vector4(0f, 0f, 1f, 0f);
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        void Put(Mark m) { m.Seed = Any(0f, 90f); if (m.Much <= 0f) m.Much = 1f; if (marks.Count > 260) marks.RemoveAt(0); marks.Add(m); }

        void Splash(Vector3 at, Vector3 way, Color c, int many, float fast, float size)
        {
            for (int i = 0; i < many; i++)
                Put(new Mark { Kind = Drop, At = at, Speed = new Vector3(Any(-1f, 1f), Any(-0.2f, 1.6f), Any(-1f, 1f)) * (fast * 0.5f) + way * Any(0.3f, 1f) * fast, C = c, Size = Any(0.25f, 1f) * size, Life = Any(0.4f, 0.9f), Falls = 7f, Soft = 0.05f });
        }

        void Ripple(Vector3 at, float strong) { ring = (ring + 1) % 4; Rings[ring] = new Vector4(at.x, at.z, 0f, strong); }

        /// <summary>How big a blot each kind of blow leaves.</summary>
        static readonly float[] blots = { 0.30f, 0.50f, 0.34f, 0.44f, 0.52f, 0.30f, 0.46f, 0.30f };

        public void Happen(Sim.Event e)
        {
            int kind = (int)Game.Kind(e.N);
            var other = Players[1 - e.Who];
            switch (e.Kind)
            {
                case Ev.Hit:
                    float big = blots[kind];
                    if (e.M == 1) big *= 1.3f;
                    // Behind them, so that the face can still be seen
                    Put(new Mark { Kind = Blot, At = e.At + e.Way * 0.12f, C = other, Size = big, Grows = 0.12f, Life = 0.75f, Soft = 0.05f, Behind = 0.26f, Turn = Any(0f, 6f) });
                    Splash(e.At, e.Way, other, e.M == 1 ? 26 : 14, 2.6f, 0.020f);
                    break;
                case Ev.Block:
                    if (e.M == (int)Went.Aimed)
                    {
                        Put(new Mark { Kind = Circle, At = e.At, C = Players[e.Who], Size = 0.30f, Grows = 0.10f, Life = 0.65f, Turn = Any(0f, 6f) });
                        Splash(e.At, -e.Way * 0.6f, Black, 7, 2f, 0.012f);
                    }
                    else
                    {
                        Put(new Mark { Kind = Blot, At = e.At, C = Black, Size = e.M == (int)Went.Wrong ? 0.24f : 0.15f, Life = 0.35f, Turn = Any(0f, 6f), Much = 0.85f });
                        Splash(e.At, -e.Way * 0.4f, Black, e.M == (int)Went.Wrong ? 9 : 5, 1.6f, 0.014f);
                    }
                    break;
                case Ev.Out:
                    Put(new Mark { Kind = Blot, At = e.At + e.Way * 0.25f, C = other, Size = 0.95f, Grows = 0.25f, Life = 1.5f, Soft = 0.08f, Behind = 0.3f, Turn = Any(0f, 6f) });
                    Splash(e.At, e.Way * 0.6f, other, 34, 3.2f, 0.026f);
                    break;
                case Ev.Splash:
                    for (int i = 0; i < 60; i++)
                    {
                        float a = Any(0f, 6.28f), r = Any(0.2f, 1.1f);
                        Put(new Mark { Kind = Drop, At = e.At + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.35f, Speed = new Vector3(Mathf.Cos(a) * r, Any(2.2f, 6.4f), Mathf.Sin(a) * r), C = Mist, Size = Any(0.012f, 0.050f), Life = Any(0.8f, 1.4f), Falls = 9f, Soft = 0.05f });
                    }
                    Put(new Mark { Kind = Blot, At = e.At + Vector3.up * 0.25f, C = Mist, Size = 0.9f, Grows = 0.3f, Life = 0.9f, Much = 0.8f, Turn = Any(0f, 6f) });
                    Ripple(e.At, 1f);
                    break;
                case Ev.Grab: Splash(e.At, -e.Way * 0.3f, Black, 5, 1.2f, 0.012f); break;
                case Ev.Free:
                    Put(new Mark { Kind = Circle, At = e.At, C = Black, Size = 0.34f, Grows = 0.30f, Life = 0.55f, Turn = Any(0f, 6f) });
                    Splash(e.At, Vector3.up * 0.5f, Black, 9, 2f, 0.013f);
                    break;
                case Ev.Catch:
                    Put(new Mark { Kind = Circle, At = e.At, C = other, Size = 0.30f, Grows = 0.12f, Life = 0.7f, Turn = Any(0f, 6f) });
                    Splash(e.At, Vector3.up * 0.6f, other, 9, 2f, 0.014f);
                    break;
                case Ev.Hop: Ripple(new Vector3(0f, 0f, e.Who == 0 ? -0.5f : 0.5f) * Rules.Gap, 0.35f); break;
            }
        }

        /// <summary>The limbs of one of them that light up, for the shader: left and right arm, left and right leg.</summary>
        public static Vector4 Lit(Fighter f) => new Vector4(Glow(f, 0, false, out _), Glow(f, 1, false, out _), Glow(f, 0, true, out _), Glow(f, 1, true, out _));

        /// <summary>The same, but only what isn't gold: once for jade, and twice for plum.</summary>
        public static Vector4 Hooks(Fighter f)
        {
            float Of(int side) { float much = Glow(f, side, false, out var kind); return kind == Blow.Uppercut ? 2f * much : Green(kind) ? much : 0f; }
            return new Vector4(Of(0), Of(1), 0f, 0f);
        }

        /// <summary>How brightly an arm or a leg lights up, and what for. For a clinch both arms do.</summary>
        static float Glow(Fighter f, int side, bool leg, out Blow kind)
        {
            Limb l = f.Limbs[side], o = f.Limbs[1 - side];
            if (!leg && o.Kind == Blow.Grab && o.T < l.T) l = o;
            kind = l.Kind;
            return Stance.Leg(kind) == leg ? l.Glint : 0f;
        }

        /// <summary>A duck gets under it.</summary>
        static bool Green(Blow kind) => kind == Blow.Hook || kind == Blow.Superman || kind == Blow.Grab;

        /// <summary>shown: where the two are in this picture.</summary>
        public void Tick(Game g, Pose[] shown, float dt)
        {
            if (dt <= 0f) return;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var m = marks[i];
                if ((m.T += dt) >= m.Life || m.Kind == Drop && m.At.y < Rules.Water) { marks.RemoveAt(i); continue; }
                m.Speed.y -= m.Falls * dt; m.At += m.Speed * dt; m.Size += m.Grows * dt;
                marks[i] = m;
            }
            for (int i = 0; i < 4; i++) Rings[i].z = Mathf.Min(1f, Rings[i].z + dt * 0.55f);

            for (int i = 0; i < 8; i++)
            {
                // Left and right fist, left and right foot; first of one, then of the other
                int who = i / 4, side = i % 2;
                bool foot = i % 4 > 1;
                var f = g.F[who];
                var l = f.Limbs[side];
                bool swing = l.Kind == Blow.Hook || l.Kind == Blow.Uppercut;
                var at = shown[who].At[Stance.Fist(!foot ? Blow.Jab : l.Kind == Blow.Knee ? Blow.Knee : Blow.Kick, side)];
                float fast = (at - last[i]).magnitude / dt, land = Rules.Lands[(int)l.Kind];
                last[i] = at;
                glints[i] = Glow(f, side, foot, out kinds[i]) * (kinds[i] == Blow.Jab ? 1f : 1.35f);
                swings[i] = swing && kinds[i] == l.Kind ? f.Turn * new Vector3(side == 0 ? -1f : 1f, 0f, 0f) : Vector3.zero;
                float on = Stance.Leg(l.Kind) == foot && l.Kind < Blow.Catch && l.Broken > 1f && l.T > land * (swing ? 0.45f : 0.5f) && l.T < land + (swing ? 0.2f : 0.05f) ? Mathf.InverseLerp(1.2f, 4f, fast) : 0f;
                var s = strokes[i];
                float fade = swing || l.Kind == Blow.Superman ? 0.42f : 0.26f;
                for (int k = s.Count - 1; k >= 0; k--) { var d = s[k]; d.T += dt / fade; if (d.T >= 1f) s.RemoveAt(k); else s[k] = d; }
                if (on > 0f && fast < 40f && (s.Count == 0 || (s[0].At - at).magnitude > 0.012f))
                    s.Insert(0, new Dab { At = at, On = on * (swing || l.Kind == Blow.Superman ? 1f : 0.62f), Along = s.Count > 0 ? s[0].Along + (s[0].At - at).magnitude : Any(0f, 40f) });
            }
        }

        // ---------------------------------------------------------------- for whoever looks

        void Corner(Vector3 at, Color c, float x, float y, float kind, float age, float seed, float soft, float much)
        {
            At.Add(at); Colors.Add(c); Spot.Add(new Vector4(x, y, kind, 0f)); More.Add(new Vector4(age, seed, soft, much));
        }

        /// <summary>All of it as corners and triangles that face an eye.</summary>
        public void Fill(PostsEye eye)
        {
            At.Clear(); Colors.Clear(); Spot.Clear(); More.Clear(); Triangles.Clear();
            for (int i = 0; i < 8; i++)
            {
                var s = strokes[i];
                if (s.Count < 3) continue;
                var c = Color.Lerp(Black, Players[i / 4], 0.55f);
                int o = At.Count;
                for (int k = 0; k < s.Count; k++)
                {
                    var along = s[Mathf.Max(0, k - 1)].At - s[Mathf.Min(s.Count - 1, k + 1)].At;
                    var side = Vector3.Cross(along, eye.At - s[k].At).normalized * (0.085f * s[k].On * Mathf.Clamp01((k + 0.3f) / 2f));
                    Corner(s[k].At + side, c, 1f, s[k].Along, Stroke, s[k].T, i * 7f, 0.12f, 1f);
                    Corner(s[k].At - side, c, -1f, s[k].Along, Stroke, s[k].T, i * 7f, 0.12f, 1f);
                    if (k == 0) continue;
                    int n = o + k * 2;
                    Triangles.Add(n - 2); Triangles.Add(n - 1); Triangles.Add(n); Triangles.Add(n); Triangles.Add(n - 1); Triangles.Add(n + 1);
                }
            }
            foreach (var m in marks) Card(eye, m);
            // Over everything, wherever the limb is: whoever it is for has to see it
            for (int i = 0; i < 8; i++)
            {
                if (glints[i] <= 0f) continue;
                var m = new Mark { Kind = Star, At = last[i], C = Green(kinds[i]) ? Jade : Gold, Size = 0.13f + 0.11f * glints[i], T = 1f - Mathf.Min(1f, glints[i]), Life = 1f, Turn = 0.35f, Much = 1f };
                // A hook bends round the fist, on the side it comes from, and an uppercut comes from below
                if (swings[i] != Vector3.zero) { m.Kind = Swing; m.Turn = 0f; m.Seed = Vector3.Dot(swings[i], eye.Right) < 0f ? 1f : -1f; if (kinds[i] == Blow.Uppercut) { m.C = Plum; m.Turn = 1.5f * m.Seed; } }
                Card(eye, m);
            }
        }

        /// <summary>One mark, square to the eye.</summary>
        void Card(PostsEye eye, in Mark m)
        {
            float a = Mathf.Cos(m.Turn) * m.Size, b = Mathf.Sin(m.Turn) * m.Size;
            Vector3 x = eye.Right * a + eye.Up * b, y = eye.Up * a - eye.Right * b;
            var at = m.At + (m.At - eye.At).normalized * m.Behind;
            int n = At.Count;
            for (int k = 0; k < 4; k++)
            {
                float u = k == 0 || k == 3 ? -1f : 1f, v = k < 2 ? -1f : 1f;
                Corner(at + x * u + y * v, m.C, u, v, m.Kind, m.T / m.Life, m.Seed, m.Soft, m.Much);
            }
            Triangles.Add(n); Triangles.Add(n + 1); Triangles.Add(n + 2); Triangles.Add(n); Triangles.Add(n + 2); Triangles.Add(n + 3);
        }
    }
}
