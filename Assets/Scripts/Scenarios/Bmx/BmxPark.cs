using System.Collections.Generic;
using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>The park as it is seen, made from the numbers in Sim/Park.cs, with a crowd of stick
    /// figures on the deck and a town around it.</summary>
    public sealed class BmxPark
    {
        static readonly Color Wood = new Color(0.80f, 0.60f, 0.38f), Pale = new Color(0.90f, 0.76f, 0.55f), Grey = new Color(0.62f, 0.60f, 0.58f), Pipe = new Color(0.78f, 0.80f, 0.84f), Dark = new Color(0.17f, 0.17f, 0.21f);
        static Mesh ground, town, sky;
        static Mesh[] crowds;

        const int Groups = 5;
        readonly Transform[] crowd = new Transform[Groups];
        readonly Transform star;
        readonly BmxStage stage;
        float cheer, time;

        public BmxPark(Transform parent, BmxStage stage)
        {
            if (ground == null) ground = Ground();
            if (town == null) town = Town();
            if (sky == null) sky = Sky();
            if (crowds == null) { crowds = new Mesh[Groups]; for (int i = 0; i < Groups; i++) crowds[i] = Crowd(i); }
            this.stage = stage;
            stage.Put(parent, ground, Ink.Park, "Park");
            stage.Put(parent, town, Ink.Town, "Town", false, false);
            stage.Put(parent, sky, Ink.Pen, "Sky", false, false);
            for (int i = 0; i < Groups; i++) crowd[i] = stage.Put(parent, crowds[i], Ink.Pen, "Crowd", false, false);
            star = stage.Put(parent, Star(), Ink.Gold, "Star", false, false);
            star.gameObject.SetActive(false);
        }

        public void Cheer(float much) => cheer = Mathf.Max(cheer, much);

        public void Draw(Game game, float dt)
        {
            time += dt;
            cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.55f);
            for (int i = 0; i < Groups; i++)
            {
                float hop = Mathf.Abs(Mathf.Sin(time * (5.2f + i * 0.43f) + i * 1.7f));
                crowd[i].localPosition = new Vector3(0f, hop * (0.03f + 0.34f * Mathf.Clamp01(cheer * (1.2f - 0.1f * i))), 0f);
            }
            bool on = game.Hot > Spot.None && game.Hot < Spot.Count;
            if (star.gameObject.activeSelf != on) star.gameObject.SetActive(on);
            float blink = game.HotLeft < 3f ? 0.5f + 0.5f * Mathf.Sin(time * 14f) : 1f;
            stage.Gold = on ? new Vector2((float)game.Hot, blink) : new Vector2(-1f, 0f);
            if (!on) return;
            star.localPosition = Park.Middle(game.Hot) + Vector3.up * (4.2f + 0.25f * Mathf.Sin(time * 2.4f));
            star.localRotation = Quaternion.Euler(0f, time * 110f, 0f);
            star.localScale = Vector3.one * 1.5f;
        }

        // ---------------------------------------------------------------- the ramps

        static List<float> Lines(float from, float to, float step, params float[] also)
        {
            var l = new List<float>();
            int n = Mathf.CeilToInt((to - from) / step);
            for (int i = 0; i <= n; i++) l.Add(Mathf.Lerp(from, to, i / (float)n));
            foreach (float v in also) if (v > from && v < to) l.Add(v);
            l.Sort();
            for (int i = l.Count - 1; i > 0; i--) if (l[i] - l[i - 1] < 0.004f) l.RemoveAt(i);
            return l;
        }

        /// <summary>A patch of the ground, wherever it's higher than the floor.</summary>
        static void Patch(Sculpt s, List<float> xs, List<float> zs, System.Func<Vector3, Vector3, Color> tint)
        {
            for (int i = 1; i < xs.Count; i++)
                for (int k = 1; k < zs.Count; k++)
                {
                    Vector3 At(int a, int b) { float x = xs[a], z = zs[b]; return new Vector3(x, Park.Height(x, z), z); }
                    Vector3 p = At(i - 1, k - 1), q = At(i, k - 1), r = At(i, k), t = At(i - 1, k);
                    if (p.y + q.y + r.y + t.y < 0.004f) continue;
                    var n = Vector3.Cross(r - p, t - q).normalized;
                    if (n.y < 0f) n = -n;
                    s.Face(p, q, r, t, n, tint((p + q + r + t) / 4f, n));
                }
        }

        static void Pole(Sculpt s, Vector3 a, Vector3 b, float r, Color c, int sides = 6) => s.Tube(new[] { a, b }, new[] { r, r }, c, sides);

        /// <summary>A point on the rim: `along` counts from 0 to 1 round it. out: how far beyond the lip.</summary>
        static Vector3 Round(float along, float outward, out Vector3 inward)
        {
            float w = Park.HalfX - Park.Corner, d = Park.HalfZ - Park.Corner, arc = Mathf.PI * 0.5f * Park.Corner, all = 4f * (w + d + arc), s = Mathf.Repeat(along, 1f) * all;
            // From the middle of the north side, clockwise as seen from above
            var turns = new[] { w, arc, 2f * d, arc, 2f * w, arc, 2f * d, arc, w };
            int k = 0;
            while (k < 8 && s > turns[k]) { s -= turns[k]; k++; }
            float r = Park.Corner, a;
            Vector3 middle;
            switch (k)
            {
                case 0: inward = Vector3.back; return new Vector3(s, 0f, Park.HalfZ + outward);
                case 1: middle = new Vector3(w, 0f, d); a = s / r; break;
                case 2: inward = Vector3.left; return new Vector3(Park.HalfX + outward, 0f, d - s);
                case 3: middle = new Vector3(w, 0f, -d); a = Mathf.PI * 0.5f + s / r; break;
                case 4: inward = Vector3.forward; return new Vector3(w - s, 0f, -Park.HalfZ - outward);
                case 5: middle = new Vector3(-w, 0f, -d); a = Mathf.PI + s / r; break;
                case 6: inward = Vector3.right; return new Vector3(-Park.HalfX - outward, 0f, -d + s);
                case 7: middle = new Vector3(-w, 0f, d); a = Mathf.PI * 1.5f + s / r; break;
                default: inward = Vector3.back; return new Vector3(-w + s, 0f, Park.HalfZ + outward);
            }
            var way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            inward = -way;
            return middle + way * (r + outward);
        }

        static Mesh Ground()
        {
            var s = new Sculpt(11);
            float rim = Park.Rim;
            var floor = BmxLook.Concrete(new Color(0.66f, 0.63f, 0.61f));
            for (int i = 0; i < 8; i++) for (int k = 0; k < 6; k++)
            {
                float x = -30f + i * 7.5f, z = -20f + k * 20f / 3f, w = 7.5f, d = 20f / 3f;
                s.Face(new Vector3(x, 0f, z), new Vector3(x + w, 0f, z), new Vector3(x + w, 0f, z + d), new Vector3(x, 0f, z + d), Vector3.up, floor);
            }
            // A stripe round the middle and one across, like an old sports floor
            for (int i = 0; i < 120; i++)
            {
                Vector3 a = Round(i / 120f, -6.1f, out _), b = Round((i + 1) / 120f, -6.1f, out _), c = Round((i + 1) / 120f, -6.32f, out _), d = Round(i / 120f, -6.32f, out _);
                var up = Vector3.up * 0.012f;
                s.Face(a + up, b + up, c + up, d + up, Vector3.up, new Color(0.96f, 0.93f, 0.86f, 0.6f));
            }

            // The wall, all the way round, and the deck behind it
            const int round = 176, high = 11;
            var curve = Park.Wall;
            float steep = Mathf.Asin(curve.Long / curve.Round);
            for (int i = 0; i < round; i++)
            {
                float u = i / (float)round, v = (i + 1f) / round;
                Round(u + 0.5f / round, 0f, out var inward);
                int side = Mathf.Abs(inward.x) > Mathf.Abs(inward.z) ? inward.x < 0f ? 2 : 3 : inward.z < 0f ? 0 : 1;
                var paint = BmxLook.Walls[side];
                for (int k = 0; k < high; k++)
                {
                    float a = steep * k / high, b = steep * (k + 1f) / high;
                    float sa = curve.Long - curve.Round * Mathf.Sin(a), sb = curve.Long - curve.Round * Mathf.Sin(b), ha = curve.Round * (1f - Mathf.Cos(a)), hb = curve.Round * (1f - Mathf.Cos(b));
                    Vector3 p = Round(u, -sa, out _), q = Round(v, -sa, out _), r = Round(v, -sb, out _), t = Round(u, -sb, out _);
                    p.y = q.y = ha; r.y = t.y = hb;
                    var c = k >= 8 ? paint : k == 7 ? new Color(0.97f, 0.94f, 0.88f) : i / 4 % 11 == 5 && k > 1 ? Color.Lerp(paint, Wood, 0.35f) : i / 4 % 2 == 0 ? Wood : Pale;
                    s.Face(p, q, r, t, inward + Vector3.up, BmxLook.Ply(c));
                }
                Vector3 lip = Round(u, 0f, out _), next = Round(v, 0f, out _), far = Round(u, Park.Deck, out _), after = Round(v, Park.Deck, out _);
                var lift = Vector3.up * rim;
                s.Face(lip + lift, next + lift, after + lift, far + lift, Vector3.up, BmxLook.Ply(Pale));
                s.Face(far + lift, after + lift, after, far, -inward, BmxLook.Ply(i % 8 < 4 ? new Color(0.30f, 0.28f, 0.32f) : new Color(0.36f, 0.33f, 0.36f)));
                // Coping, and the railing behind everybody
                Pole(s, lip + lift + Vector3.up * 0.02f, next + lift + Vector3.up * 0.02f, 0.045f, BmxLook.Steel(Pipe));
                Pole(s, far + lift + Vector3.up * 1.15f, after + lift + Vector3.up * 1.15f, 0.035f, BmxLook.Steel(Dark), 5);
                if (i % 4 == 0) Pole(s, far + lift, far + lift + Vector3.up * 1.15f, 0.035f, BmxLook.Steel(Dark), 5);
                // Banners on it
                if (i % 16 < 7) s.Face(far + lift + Vector3.up * 0.2f + inward * 0.05f, after + lift + Vector3.up * 0.2f + inward * 0.05f, after + lift + Vector3.up * 1.05f + inward * 0.05f, far + lift + Vector3.up * 1.05f + inward * 0.05f, inward, i % 16 == 0 || i % 16 == 6 ? new Color(0.97f, 0.94f, 0.88f) : i / 16 % 2 == 0 ? paint : new Color(0.12f, 0.13f, 0.18f));
            }

            // The box: orange ramps with a white band, a blue-grey top
            var ramp = Park.BoxRamp;
            float foot = Park.BoxHalf + ramp.Long, bank = Park.BoxWide + ramp.High;
            Patch(s, Lines(-foot, foot, 0.32f, -Park.BoxHalf, Park.BoxHalf), Lines(-bank, bank, 0.32f, -Park.BoxWide, Park.BoxWide), (p, n) =>
                BmxLook.Ply(n.y > 0.99f && p.y > 1.7f ? new Color(0.36f, 0.45f, 0.56f) : p.y > 1.15f ? new Color(0.96f, 0.52f, 0.18f) : p.y > 0.95f ? new Color(0.97f, 0.94f, 0.88f) : Wood));
            foreach (float x in new[] { -Park.BoxHalf, Park.BoxHalf }) Pole(s, new Vector3(x, ramp.High + 0.01f, -Park.BoxWide), new Vector3(x, ramp.High + 0.01f, Park.BoxWide), 0.035f, BmxLook.Steel(Pipe));

            // The spine: teal
            ramp = Park.SpineRamp;
            foot = Park.SpineHalf + ramp.Long; bank = Park.SpineLong + ramp.High * 1.2f;
            Patch(s, Lines(Park.SpineX - foot, Park.SpineX + foot, 0.26f, Park.SpineX - Park.SpineHalf, Park.SpineX + Park.SpineHalf), Lines(-bank, bank, 0.3f, -Park.SpineLong, Park.SpineLong), (p, n) =>
                BmxLook.Ply(p.y > 1.5f ? new Color(0.12f, 0.62f, 0.62f) : p.y > 1.25f ? new Color(0.97f, 0.94f, 0.88f) : Pale));
            foreach (float x in new[] { -Park.SpineHalf, Park.SpineHalf }) Pole(s, new Vector3(Park.SpineX + x, ramp.High + 0.01f, -Park.SpineLong), new Vector3(Park.SpineX + x, ramp.High + 0.01f, Park.SpineLong), 0.04f, BmxLook.Steel(Pipe));

            // The volcano, with something hot inside
            ramp = Park.VolcanoRamp;
            const int sides = 40, rows = 12;
            for (int i = 0; i < sides; i++)
                for (int k = 0; k < rows; k++)
                {
                    float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides, r0 = Park.VolcanoTop + ramp.Long * (1f - k / (float)rows), r1 = Park.VolcanoTop + ramp.Long * (1f - (k + 1f) / rows);
                    Vector3 At(float turn, float r) => new Vector3(Park.Volcano.x + Mathf.Cos(turn) * r, ramp.At(Park.VolcanoTop + ramp.Long - r), Park.Volcano.y + Mathf.Sin(turn) * r);
                    bool drip = k > 11 - (i * 7 % 5) * 1.4f - (i % 4 < 2 ? 3f : 0f);
                    s.Face(At(a, r0), At(b, r0), At(b, r1), At(a, r1), Vector3.up, drip ? BmxLook.Ply(new Color(0.93f, 0.26f, 0.10f)) : BmxLook.Concrete(new Color(0.42f, 0.37f, 0.40f)));
                }
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides, r = Park.VolcanoTop;
                Vector3 mid = new Vector3(Park.Volcano.x, ramp.High + 0.005f, Park.Volcano.y), p = mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, q = mid + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r;
                s.Fan(mid, p, q, BmxLook.Lit(new Color(1f, 0.75f, 0.25f)), BmxLook.Lit(new Color(1f, 0.42f, 0.10f)), BmxLook.Lit(new Color(1f, 0.42f, 0.10f)), Vector3.up);
                Pole(s, p, q, 0.04f, BmxLook.Steel(Pipe));
            }

            // Two rolls: violet
            ramp = Park.RollRamp;
            foreach (var at in Park.Rolls)
            {
                foot = Park.RollHalf + ramp.Long; bank = Park.RollWide + ramp.High;
                Patch(s, Lines(at.x - foot, at.x + foot, 0.24f, at.x - Park.RollHalf, at.x + Park.RollHalf), Lines(at.y - bank, at.y + bank, 0.3f, at.y - Park.RollWide, at.y + Park.RollWide), (p, n) =>
                    BmxLook.Ply(p.y > 0.66f ? new Color(0.52f, 0.38f, 0.82f) : Wood));
            }

            // Rails on their legs; the rainbow has seven colours
            foreach (var rail in Park.Rails)
            {
                bool rainbow = rail.Spot == Spot.Rainbow;
                for (int i = 1; i < rail.P.Length; i++) Pole(s, rail.P[i - 1], rail.P[i], rainbow ? 0.06f : 0.05f, rainbow ? Color.HSVToRGB((i - 1f) / rail.P.Length, 0.78f, 1f) : BmxLook.Steel(new Color(1f, 0.82f, 0.25f)), 8);
                for (float t = 0.4f; t < rail.Long; t += rainbow ? 3.1f : 2.6f)
                {
                    var p = rail.At(t, out _);
                    Pole(s, p, new Vector3(p.x, Park.Height(p), p.z), 0.035f, BmxLook.Steel(Dark), 6);
                }
            }
            return s.Build("Bmx park");
        }

        // ---------------------------------------------------------------- round it

        static Mesh Star()
        {
            var s = new Sculpt(3);
            var outline = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI * i / 5f, r = i % 2 == 0 ? 0.85f : 0.38f; outline[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
            return s.Plate(Vector3.zero, Quaternion.identity, outline, 0.22f, BmxLook.Lit(BmxLook.Gold)).Build("Bmx star");
        }

        /// <summary>One stroke of the pen.</summary>
        static void Stroke(Sculpt s, float thick, params Vector3[] at)
        {
            var r = new float[at.Length];
            for (int i = 0; i < r.Length; i++) r[i] = thick;
            s.Tube(at, r, BmxLook.Pen, 4);
        }

        static Mesh Crowd(int group)
        {
            var s = new Sculpt(100 + group);
            for (int i = group; i < 150; i += Groups)
            {
                if (i % 13 == 4) continue; // gaps
                var at = Round((i + s.Range(-0.3f, 0.3f)) / 150f, s.Range(1.3f, 3.1f), out var inward);
                at.y = Park.Rim;
                float tall = s.Range(0.82f, 1.12f), lean = s.Range(-0.08f, 0.08f);
                const float thick = 0.026f;
                var side = Vector3.Cross(Vector3.up, inward);
                Vector3 P(float x, float y) => at + (side * (x + lean * y) + Vector3.up * y) * tall;
                Stroke(s, thick, P(-0.17f, 0f), P(0f, 0.75f), P(0.17f, 0f));
                Stroke(s, thick, P(0f, 0.75f), P(0f, 1.38f));
                for (int k = -1; k <= 1; k += 2)
                {
                    if (s.Chance(0.6f)) Stroke(s, thick, P(0f, 1.24f), P(k * 0.26f, 1.45f), P(k * s.Range(0.22f, 0.46f), 1.95f));
                    else Stroke(s, thick, P(0f, 1.24f), P(k * 0.30f, 1.02f), P(k * 0.14f, 0.86f));
                }
                var head = new Vector3[11];
                for (int k = 0; k < 11; k++) { float a = Mathf.PI * 2f * k / 10f; head[k] = P(Mathf.Sin(a) * 0.17f, 1.55f - Mathf.Cos(a) * 0.17f); }
                Stroke(s, thick, head);
                int hair = (int)s.Range(0f, 5.99f);
                if (hair == 0) for (int k = -2; k <= 2; k++) Stroke(s, thick, P(k * 0.07f, 1.70f), P(k * 0.11f, 1.88f)); // standing on end
                else if (hair == 1) Stroke(s, thick, P(-0.18f, 1.66f), P(0.18f, 1.66f), P(0.34f, 1.63f)); // a cap
                else if (hair == 2) for (int k = -1; k <= 1; k += 2) Stroke(s, thick, P(k * 0.16f, 1.62f), P(k * 0.27f, 1.50f), P(k * 0.23f, 1.32f)); // plaits
                if (i % 11 == 7)
                {
                    // Somebody has made a sign
                    Stroke(s, thick, P(0.4f, 1.6f), P(0.4f, 2.2f));
                    Stroke(s, thick, P(0.05f, 2.2f), P(0.75f, 2.2f), P(0.75f, 2.65f), P(0.05f, 2.65f), P(0.05f, 2.2f));
                    Stroke(s, thick, P(0.18f, 2.52f), P(0.32f, 2.34f), P(0.62f, 2.54f)); // a tick
                }
            }
            return s.Build("Bmx crowd " + group);
        }

        /// <summary>What else came to mind in that lesson, up where the sky would be.</summary>
        static Mesh Sky()
        {
            var s = new Sculpt(77);
            const float Far = 330f, Thick = 0.75f;
            // A sheet of paper to draw on, up there: which way, and how high
            System.Func<float, float, Vector3> On(float turn, float high)
            {
                var d = Quaternion.Euler(-high, turn, 0f) * Vector3.forward;
                Vector3 x = Vector3.Cross(Vector3.up, d).normalized, y = Vector3.Cross(d, x);
                return (a, b) => (d * Far) + x * a + y * b;
            }
            void Curve(System.Func<float, float, Vector3> on, System.Func<float, Vector2> f, int n = 24)
            {
                var p = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { var v = f(i / (float)n); p[i] = on(v.x, v.y); }
                Stroke(s, Thick, p);
            }
            static Vector2 Ring(float t, float r, float x = 0f, float y = 0f, float squash = 1f) => new Vector2(x + Mathf.Sin(t * Mathf.PI * 2f) * r, y + Mathf.Cos(t * Mathf.PI * 2f) * r * squash);

            // The sun, in sunglasses
            float sunTurn = Mathf.Atan2(BmxLook.Sun.x, BmxLook.Sun.z) * Mathf.Rad2Deg;
            var sun = On(sunTurn, 27f);
            Curve(sun, t => Ring(t, 24f));
            for (int i = 0; i < 14; i++) { float a = i / 14f, l = i % 2 == 0 ? 45f : 38f; Stroke(s, Thick, sun(Ring(a, 30f).x, Ring(a, 30f).y), sun(Ring(a, l).x, Ring(a, l).y)); }
            for (int k = -1; k <= 1; k += 2) for (int f = 0; f < 5; f++) { float y = 9f - f * 2.2f, w = 8f - f * 0.9f; Stroke(s, Thick * 1.4f, sun(k * 9f - w, y), sun(k * 9f + w, y)); }
            Stroke(s, Thick, sun(-22f, 9f), sun(22f, 9f));
            Curve(sun, t => new Vector2(Mathf.Lerp(-11f, 11f, t), -9f - 6f * Mathf.Sin(t * Mathf.PI)), 10);

            // Clouds
            for (int i = 0; i < 9; i++)
            {
                var c = On(i * 40f + s.Range(-9f, 9f) + 12f, s.Range(17f, 34f));
                float w = s.Range(22f, 40f);
                int humps = 3 + i % 2;
                Curve(c, t => { float a = t * humps, k = a - Mathf.Floor(Mathf.Min(a, humps - 0.001f)); return new Vector2((t - 0.5f) * 2f * w, Mathf.Sin(k * Mathf.PI) * (8f + 5f * Mathf.Sin(t * Mathf.PI)) + 5f * Mathf.Sin(t * Mathf.PI)); }, humps * 9);
                Curve(c, t => new Vector2((t - 0.5f) * 2f * w, -1.5f * Mathf.Sin(t * Mathf.PI)), 6);
            }

            // A paper plane, and where it has been
            var plane = On(18f, 21f);
            Stroke(s, Thick, plane(-14f, -5f), plane(20f, 9f), plane(-10f, 11f), plane(-4f, 1f), plane(20f, 9f), plane(-6f, -9f), plane(-4f, 1f));
            for (int i = 0; i < 15; i++)
            {
                Vector2 At(float t) { float a = t * 7.2f; return new Vector2(-20f - 78f * t + 15f * Mathf.Sin(a), -6f + 12f * Mathf.Cos(a) - 8f * t); }
                Vector2 p = At(i / 15f), q = At((i + 0.55f) / 15f);
                Stroke(s, Thick, plane(p.x, p.y), plane(q.x, q.y));
            }

            // Somebody up there has come to watch
            var ship = On(151f, 26f);
            Curve(ship, t => Ring(t, 26f, 0f, 0f, 0.28f));
            Curve(ship, t => new Vector2(Mathf.Lerp(-13f, 13f, t), 5f + 13f * Mathf.Sin(t * Mathf.PI)), 12);
            Curve(ship, t => Ring(t, 4.5f, 0f, 10f, 1.2f), 10);
            for (int k = -1; k <= 1; k += 2) { Stroke(s, Thick * 1.5f, ship(k * 1.6f, 11.5f), ship(k * 2.2f, 9.5f)); Stroke(s, Thick, ship(k * 9f, -8f), ship(k * 17f, -40f)); }
            for (int k = -2; k <= 2; k++) Curve(ship, t => Ring(t, 1.6f, k * 9f, -1f), 6);

            // Birds, and a rocket
            for (int i = 0; i < 7; i++) { var b = On(262f + i * 4.5f, 24f + 4f * Mathf.Sin(i * 2.1f)); Stroke(s, Thick, b(-6f, 3f), b(-3f, 5f), b(0f, 0f), b(3f, 5f), b(6f, 3f)); }
            var rocket = On(236f, 30f);
            Vector3 R(float x, float y) => rocket(x * 0.86f + y * 0.5f, y * 0.86f - x * 0.5f);
            Stroke(s, Thick, R(-6f, -16f), R(-7f, 8f), R(0f, 24f), R(7f, 8f), R(6f, -16f), R(-6f, -16f));
            Curve((a, b) => R(a, b), t => Ring(t, 3.2f, 0f, 5f), 10);
            for (int k = -1; k <= 1; k += 2) Stroke(s, Thick, R(k * 6.5f, -6f), R(k * 13f, -20f), R(k * 6f, -15f));
            Stroke(s, Thick, R(-5f, -18f), R(-3f, -30f), R(0f, -22f), R(3f, -34f), R(5f, -18f));
            return s.Build("Bmx sky");
        }

        static Mesh Town()
        {
            var s = new Sculpt(5);
            // Asphalt all round, a ring wide enough for the haze to end it
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n, b = Mathf.PI * 2f * (i + 1) / n;
                Vector3 At(float t, float r) => new Vector3(Mathf.Sin(t) * r, -0.03f, Mathf.Cos(t) * r);
                s.Face(At(a, 24f), At(b, 24f), At(b, 420f), At(a, 420f), Vector3.up, new Color(0.42f, 0.41f, 0.40f));
            }
            // Houses, further away the taller
            for (int i = 0; i < 90; i++)
            {
                float a = Mathf.PI * 2f * (i + s.Range(-0.4f, 0.4f)) / 90f, ring = i % 3, far = 72f + ring * 32f + s.Range(-6f, 6f), high = (9f + ring * 12f) * s.Range(0.6f, 1.5f), wide = s.Range(9f, 17f);
                var at = new Vector3(Mathf.Sin(a) * far * 1.15f, high * 0.5f - 0.1f, Mathf.Cos(a) * far);
                var turn = Quaternion.Euler(0f, Mathf.Round(a * Mathf.Rad2Deg / 15f) * 15f, 0f);
                var brick = s.Chance(0.5f) ? new Color(0.70f, 0.46f, 0.36f) : s.Chance(0.5f) ? new Color(0.80f, 0.70f, 0.58f) : new Color(0.52f, 0.55f, 0.62f);
                brick = s.Vary(brick, 0.14f);
                s.Box(at, new Vector3(wide, high, wide * 0.8f), brick, turn);
                s.Box(at + Vector3.up * (high * 0.5f + 0.25f), new Vector3(wide * 1.04f, 0.5f, wide * 0.84f), Make.Shade(brick, 0.7f), turn);
                int floors = Mathf.FloorToInt(high / 3.2f), across = Mathf.FloorToInt(wide / 2.6f);
                for (int f = 0; f < floors; f++) for (int k = 0; k < across; k++)
                {
                    var local = new Vector3((k + 0.5f - across * 0.5f) * 2.5f, -high * 0.5f + 1.9f + f * 3.2f, -wide * 0.4f - 0.03f);
                    var pane = s.Chance(0.24f) ? BmxLook.Lit(new Color(0.80f, 0.60f, 0.34f)) : new Color(0.28f, 0.34f, 0.42f);
                    Vector3 P(float x, float y) => at + turn * (local + new Vector3(x, y, 0f));
                    s.Face(P(-0.6f, -0.8f), P(0.6f, -0.8f), P(0.6f, 0.8f), P(-0.6f, 0.8f), turn * Vector3.back, pane);
                }
                if (s.Chance(0.3f)) s.Tube(new[] { at + Vector3.up * high * 0.5f, at + Vector3.up * (high * 0.5f + 3.4f) }, new[] { 1.3f, 1.3f }, new Color(0.45f, 0.33f, 0.26f), 9); // a water tank
            }
            // Trees
            for (int i = 0; i < 46; i++)
            {
                float a = Mathf.PI * 2f * (i + s.Range(-0.3f, 0.3f)) / 46f, far = s.Range(46f, 58f), size = s.Range(2.2f, 3.6f);
                var at = new Vector3(Mathf.Sin(a) * far * 1.18f, 0f, Mathf.Cos(a) * far);
                s.Tube(new[] { at, at + Vector3.up * size * 1.4f }, new[] { 0.28f, 0.18f }, new Color(0.38f, 0.28f, 0.22f), 6);
                var leaf = s.Vary(new Color(0.42f, 0.52f, 0.24f), 0.2f);
                for (int k = 0; k < 4; k++) s.Blob(at + new Vector3(s.Range(-0.8f, 0.8f), size * (1.5f + k * 0.22f), s.Range(-0.8f, 0.8f)), Vector3.one * size * s.Range(0.5f, 0.72f), s.Vary(leaf, 0.1f), null, 8, 6);
            }
            // Four masts with lamps
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3((i & 1) == 0 ? -34f : 34f, 0f, i < 2 ? -24f : 24f);
                var to = -at.normalized;
                s.Tube(new[] { at, at + Vector3.up * 15f }, new[] { 0.26f, 0.16f }, BmxLook.Steel(new Color(0.55f, 0.57f, 0.62f)), 8);
                var turn = Quaternion.LookRotation(to + Vector3.down * 0.5f);
                s.Box(at + Vector3.up * 15.3f, new Vector3(3.2f, 1.7f, 0.25f), new Color(0.2f, 0.21f, 0.25f), turn);
                for (int k = 0; k < 8; k++) s.Box(at + Vector3.up * 15.3f + turn * new Vector3((k % 4 - 1.5f) * 0.74f, (k / 4 - 0.5f) * 0.76f, 0.16f), new Vector3(0.56f, 0.56f, 0.08f), BmxLook.Lit(new Color(1f, 0.96f, 0.84f)), turn);
            }
            return s.Build("Bmx town");
        }
    }
}
