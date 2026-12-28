using System.Collections.Generic;
using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>The park as it is seen, made from the numbers in Sim/Park.cs, with a crowd on the deck and a town around it.</summary>
    public sealed class BmxPark
    {
        static readonly Color Wood = new Color(0.80f, 0.60f, 0.38f), Pale = new Color(0.90f, 0.76f, 0.55f), Grey = new Color(0.62f, 0.60f, 0.58f), Pipe = new Color(0.78f, 0.80f, 0.84f), Dark = new Color(0.17f, 0.17f, 0.21f);
        static Mesh ground, town;
        static Mesh[] crowds;

        const int Groups = 5;
        readonly Transform[] crowd = new Transform[Groups];
        readonly Transform light, star;
        readonly GameObject gold;
        float cheer, time;

        public BmxPark(Transform parent)
        {
            if (ground == null) ground = Ground();
            if (town == null) town = Town();
            if (crowds == null) { crowds = new Mesh[Groups]; for (int i = 0; i < Groups; i++) crowds[i] = Crowd(i); }
            BmxLook.Put(parent, ground, BmxLook.World, "Park");
            BmxLook.Put(parent, town, BmxLook.Still, "Town", false);
            for (int i = 0; i < Groups; i++) crowd[i] = BmxLook.Put(parent, crowds[i], BmxLook.Still, "Crowd").transform;

            gold = new GameObject("Gold spot");
            gold.transform.SetParent(parent, false);
            light = Make.Glow(PrimitiveType.Cylinder, gold.transform, new Vector3(0f, 7f, 0f), new Vector3(3.4f, 7f, 3.4f), UI.Alpha(BmxLook.Gold, 0.13f), "Gold light").transform;
            Make.Glow(PrimitiveType.Cylinder, gold.transform, new Vector3(0f, 7f, 0f), new Vector3(1.7f, 7f, 1.7f), UI.Alpha(BmxLook.Gold, 0.16f), "Gold core");
            star = BmxLook.Put(gold.transform, Star(), BmxLook.Still, "Star", false).transform;
            gold.SetActive(false);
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
            if (gold.activeSelf != on) gold.SetActive(on);
            if (!on) return;
            gold.transform.localPosition = Park.Middle(game.Hot);
            float fade = Mathf.Clamp01(game.HotLeft / 3f), blink = fade < 1f ? 0.55f + 0.45f * Mathf.Sin(time * 14f) : 1f;
            light.localScale = new Vector3(3.4f * blink, 7f, 3.4f * blink);
            star.localPosition = new Vector3(0f, 6.4f + 0.25f * Mathf.Sin(time * 2.4f), 0f);
            star.localRotation = Quaternion.Euler(0f, time * 110f, 0f);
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

        static Mesh Crowd(int group)
        {
            var s = new Sculpt(100 + group);
            var skins = new[] { new Color(0.95f, 0.78f, 0.64f), new Color(0.80f, 0.58f, 0.42f), new Color(0.55f, 0.37f, 0.26f), new Color(0.36f, 0.24f, 0.18f) };
            for (int i = group; i < 150; i += Groups)
            {
                if (i % 13 == 4) continue; // gaps
                var at = Round((i + s.Range(-0.3f, 0.3f)) / 150f, s.Range(1.3f, 3.1f), out var inward);
                at.y = Park.Rim;
                float tall = s.Range(0.86f, 1.06f);
                var shirt = Color.HSVToRGB(s.Range(0f, 1f), s.Range(0.35f, 0.8f), s.Range(0.55f, 0.98f));
                Color skin = skins[(int)s.Range(0f, 3.99f)], hair = Make.Shade(new Color(0.42f, 0.28f, 0.18f), s.Range(0.3f, 1.7f)), legs = s.Chance(0.6f) ? new Color(0.20f, 0.26f, 0.42f) : new Color(0.20f, 0.20f, 0.22f);
                var side = Vector3.Cross(Vector3.up, inward);
                Vector3 P(float x, float y, float z) => at + (side * x + Vector3.up * y + inward * z) * tall;
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Tube(new[] { P(k * 0.10f, 0f, 0f), P(k * 0.09f, 0.82f, 0f) }, new[] { 0.07f, 0.09f }, legs, 5);
                    bool up = s.Chance(0.5f);
                    var hand = up ? P(k * s.Range(0.2f, 0.4f), 1.95f, 0.1f) : P(k * 0.16f, 1.08f, 0.24f);
                    var elbow = up ? P(k * 0.33f, 1.60f, 0.06f) : P(k * 0.30f, 1.10f, 0.02f);
                    s.Tube(new[] { P(k * 0.20f, 1.38f, 0f), elbow, hand }, new[] { 0.055f, 0.05f, 0.04f }, shirt, 5, 1f, default, skin);
                    s.Blob(hand, Vector3.one * 0.055f, skin, null, 6, 4);
                }
                s.Tube(new[] { P(0f, 0.78f, 0f), P(0f, 1.15f, 0f), P(0f, 1.44f, 0f) }, new[] { 0.15f, 0.17f, 0.15f }, shirt, 8, 0.65f, inward);
                s.Blob(P(0f, 1.63f, 0.01f), new Vector3(0.11f, 0.135f, 0.12f), skin, null, 8, 6);
                s.Blob(P(0f, 1.68f, -0.025f), new Vector3(0.12f, 0.12f, 0.12f), hair, null, 8, 5);
            }
            return s.Build("Bmx crowd " + group);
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
