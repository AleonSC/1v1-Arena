using System;
using System.Collections.Generic;
using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>
    /// What the hall looks like: all that stands still in it, and the pointer. What people can't walk through is in Sim/Hall.cs, in the same
    /// places. Here z is the other way round until all of it is flipped at the end.
    /// </summary>
    public static class HallShape
    {
        const int Glow = Clay.Glow;

        static float Egg(Vector3 p, Vector3 c, Vector3 r) { var d = p - c; return (new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).magnitude - 1f) * Mathf.Min(r.x, Mathf.Min(r.y, r.z)); }
        static float Egg(Vector3 p, float x, float y, float z, float a, float b, float c) => Egg(p, new Vector3(x, y, z), new Vector3(a, b, c));
        static float Rod(Vector3 p, Vector3 a, Vector3 b, float r0, float r1) { Vector3 d = b - a, q = p - a; float t = Mathf.Clamp01(Vector3.Dot(q, d) / d.sqrMagnitude); return (q - d * t).magnitude - (r0 + (r1 - r0) * t); }
        static (float, int) Closest(params (float Far, int Ink)[] all) { var best = all[0]; foreach (var q in all) if (q.Far < best.Far) best = q; return best; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Hypot(float a, float b) => Mathf.Sqrt(a * a + b * b);

        public static Clay Hall()
        {
            var m = new Clay();
            void Flat(float x, float z, float w, float d, float y, int ink) => m.Quad(V(x - w / 2f, y, z - d / 2f), V(x - w / 2f, y, z + d / 2f), V(x + w / 2f, y, z + d / 2f), V(x + w / 2f, y, z - d / 2f), Vector3.up, ink);
            // The floor, and the carpets along the aisles
            Flat(0f, 0f, 200f, 200f, 0f, Hue.Floor);
            Flat(17.5f, 0f, 6f, 180f, 0.02f, Hue.Red); Flat(0f, 15.5f, 180f, 6f, 0.02f, Hue.Red); Flat(-24f, 0f, 5f, 180f, 0.02f, Hue.Red); Flat(0f, -22f, 180f, 5f, 0.02f, Hue.Red);
            Stage(m);
            Duck(m); Robot(m, 25f, -3f); Rounds(m, 27f, 24f); Van(m, 7f, 25f); Saucer(m, -31f, -21f);

            Stall(m, -5f, -29f, false, Hue.Green1, Hue.Violet1); Stall(m, 0f, -29f, false, Hue.Violet1, Hue.Wine); Stall(m, 5f, -29f, false, Hue.Scarlet, Hue.Teal1); Stall(m, 10f, -29f, false, Hue.Teal2, Hue.Rust);
            Stall(m, -31f, -7f, true, Hue.Pink0, Hue.Blue0); Stall(m, -31f, -2f, true, Hue.Orange, Hue.Pine); Stall(m, -31f, 3f, true, Hue.Blue1, Hue.Wine);
            Stall(m, 22f, -16f, false, Hue.Scarlet, Hue.Teal1); Stall(m, 27f, -16f, false, Hue.Green1, Hue.Rust); Stall(m, 32f, -16f, false, Hue.Violet1, Hue.Blue0);

            Drapes(m, -19f, 11f, 5, true); Drapes(m, 12.6f, -20f, 5, false); Drapes(m, 13f, 24f, 6, false); Drapes(m, 29.5f, 10.5f, 7, true); Drapes(m, 3f, 32f, 7, true); Drapes(m, -29f, 25f, 5, false); Drapes(m, -12f, -33f, 6, true);

            // Round tables with a candle and somebody's drink
            foreach (var p in new[] { new Vector2(-18.5f, 27f), new Vector2(-22f, 31f), new Vector2(-17f, 33f), new Vector2(-20.5f, 22.5f), new Vector2(36f, 3f), new Vector2(33f, 6f), new Vector2(37f, -6f) })
            {
                m.Drum(p.x, p.y, 0f, 1.25f, 1.05f, 1.1f, Hue.Silver, 14, Hue.White);
                m.Drum(p.x, p.y, 1.05f, 0.1f, 1.4f, 0.1f, Hue.Scarlet, 5);
                m.Box(p.x + 0.5f, 1.05f, p.y - 0.4f, 0.25f, 0.3f, 0.25f, Hue.Sky);
            }
            // Arcade machines and signs
            var cabinets = new int[] { Hue.Scarlet, Hue.Blue1, Hue.Violet1, Hue.Green0, Hue.Amber, Hue.Dark };
            var screens = new int[] { Hue.Sky, Hue.Lime2, Hue.Pink1, Hue.Yellow, Hue.Ice, Hue.Coral };
            for (int i = 0; i < 6; i++)
            {
                float z = -29f + i * 1.7f;
                m.Box(32f, 0f, z, 1.1f, 2.6f, 1.3f, cabinets[i]); m.Box(32.58f, 1.4f, z, 0.06f, 0.8f, 1f, Glow + screens[i]); m.Box(32.7f, 1f, z, 0.6f, 0.2f, 1.2f, Hue.Dark); m.Box(32.58f, 2.25f, z, 0.08f, 0.3f, 1.2f, Hue.White);
            }
            void Sign(float x, float z, int ink, int lines)
            {
                m.Box(x, 0f, z, 0.12f, 1.4f, 0.12f, Hue.Dark); m.Box(x, 1.3f, z, 0.16f, 2.4f, 1.8f, ink);
                for (int i = 0; i < 4; i++) m.Box(x + 0.09f, 3.2f - i * 0.5f, z + i % 2 * 0.15f, 0.06f, 0.22f, 1.2f - i % 2 * 0.4f, lines);
            }
            Sign(14f, 10.6f, Hue.Violet1, Hue.Lime); Sign(21.4f, 12f, Hue.Teal1, Hue.Ice); Sign(-13f, 19.4f, Hue.Green0, Hue.Sand); Sign(21f, -9f, Hue.Dark, Hue.Amber); Sign(-20.6f, -9f, Hue.Violet1, Hue.Pink2);
            return m.Flipped();
        }

        /// <summary>A stormy sea with a ship and a serpent.</summary>
        static void Stage(Clay m)
        {
            const float x0 = -15f, x1 = 9f, z0 = -13f, z1 = 7f, high = 9f, q = 0.25f;
            m.Box((x0 + x1) / 2f, 0f, (z0 + z1) / 2f, x1 - x0, 0.5f, z1 - z0, Hue.Dark);
            m.Box(x0 - 0.2f, 0f, (z0 + z1) / 2f, 0.4f, high, z1 - z0 + 0.4f, Hue.Violet0); m.Box((x0 + x1) / 2f, 0f, z0 - 0.2f, x1 - x0 + 0.4f, high, 0.4f, Hue.Violet0);
            int Painted(float u, float h, bool far) // u along the wall, h up it
            {
                float wave = h - 2.3f - Mathf.Sin(u * 0.9f) * 0.5f - Mathf.Sin(u * 2.3f + 1f) * 0.22f;
                if (wave < 0f) return wave > -0.28f ? Hue.Ice : wave > -1.1f ? Hue.Teal1 : Hue.Teal0;
                if (!far && Hypot(u - 6.5f, h - 6.1f) < 1.55f) return Hypot(u - 7.1f, h - 6.5f) < 1.35f ? Hue.Butter : Hue.Gold;
                if (h > 6.9f + Mathf.Sin(u) * 0.4f) return Hue.Night;
                float cloud = Mathf.Sin(u * 0.55f + h * 1.4f) + Mathf.Sin(u * 1.3f - h * 2.1f) * 0.5f;
                return cloud > 0.75f ? Hue.Coral : cloud > 0.25f ? Hue.Pink0 : cloud > -0.35f ? Hue.Plum : Hue.Violet0;
            }
            for (float u = 0f; u < z1 - z0; u += q) for (float h = 0.5f; h < high; h += q) { float z = z0 + u, x = x0 + 0.02f; m.Quad(V(x, h, z + q), V(x, h, z), V(x, h + q, z), V(x, h + q, z + q), Vector3.right, Painted(u, h, false)); }
            for (float u = 0f; u < x1 - x0; u += q) for (float h = 0.5f; h < high; h += q) { float x = x0 + u, z = z0 + 0.02f; m.Quad(V(x, h, z), V(x + q, h, z), V(x + q, h + q, z), V(x, h + q, z), Vector3.forward, Painted(-u - 3f, h, true)); }

            // The ship
            m.Sculpt(p =>
            {
                float t = p.z / 6.2f, wide = 2.1f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, t), 2.4f))) * (t < 0f ? 1f - t * t * 0.18f : 1f), top = 2.5f + t * t * 1.5f + (p.z < -3.4f ? 1.1f : 0f), w = wide * Mathf.Min(1f, 0.35f + p.y / 2.4f);
                float d = Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - w, p.y - top), Mathf.Max(Mathf.Abs(p.z) - 6.2f, -p.y));
                if (p.y > 2f && p.z > -3.2f) d = Mathf.Max(d, -Mathf.Max(Mathf.Abs(p.x) - w + 0.3f, 2f - p.y));
                bool port = Mathf.Abs(p.y - 1.6f) < 0.22f && Mathf.Abs((p.z + 20f) % 1.8f - 0.9f) < 0.3f;
                return (d, port ? Hue.Black : p.y > top - 0.3f ? Hue.Gold : Mathf.FloorToInt(p.y / 0.45f) % 2 == 1 ? Hue.Leather : Hue.Rust);
            }, V(-2.4f, 0f, -6.4f), V(2.4f, 5.4f, 6.4f), 0.16f, V(-6.5f, 0.5f, -3f));
            foreach (var mast in new[] { new Vector2(-5.8f, 7.6f), new Vector2(-1.6f, 8.6f) })
            {
                float z = mast.x, h = mast.y;
                m.Box(-6.5f, 2f, z, 0.3f, h, 0.3f, Hue.Umber); m.Box(-6.5f, 0.9f + h, z, 5.2f, 0.2f, 0.2f, Hue.Umber); m.Box(-6.5f, h - 3f, z, 5.4f, 0.2f, 0.2f, Hue.Umber);
                m.Sculpt(p =>
                {
                    float belly = Mathf.Cos(p.x / 2.7f * 1.4f) * Mathf.Sin(Mathf.PI * p.y / 4f) * 1.1f;
                    return (Mathf.Max(Mathf.Abs(p.z - belly) - 0.24f, Mathf.Max(Mathf.Abs(p.x) - 2.5f, Mathf.Abs(p.y - 2f) - 1.95f)), Mathf.FloorToInt((p.x + 10f) / 0.85f) % 2 == 1 ? Hue.White : Hue.Scarlet);
                }, V(-2.7f, 0f, -0.4f), V(2.7f, 4f, 1.5f), 0.14f, V(-6.5f, h - 3f, z + 0.1f));
            }
            m.Box(-6.5f, 10f, -1.6f, 0.1f, 1.3f, 1.6f, Hue.Black); m.Box(-6.5f, 3.9f, 4.3f, 0.2f, 0.2f, 3.4f, Hue.Umber);

            // The serpent, in and out of the floor
            Vector3[] coil = { V(-1.5f, 0f, 3.2f), V(-0.5f, 2.5f, 2.2f), V(1.2f, 3.2f, 0.8f), V(2.7f, 1.8f, -0.4f), V(3.3f, -0.6f, -1f) }, neck = { V(4f, -0.4f, 3.4f), V(3.4f, 2.2f, 3.8f), V(4.1f, 4.4f, 2.6f), V(5.4f, 5.3f, 3.2f), V(6.5f, 4.9f, 4.2f) };
            m.Sculpt(p =>
            {
                (float Far, int Ink) best = (99f, 0);
                void Has(float far, int ink) { if (far < best.Far) best = (far, ink); }
                int scales = Mathf.FloorToInt((p.x + p.z + p.y * 2f + 40f) / 0.7f) % 3 != 0 ? Hue.Green1 : Hue.Green0;
                void Run(Vector3[] pts, float r0, float r1) { for (int i = 0; i + 1 < pts.Length; i++) Has(Rod(p, pts[i], pts[i + 1], r0 + (r1 - r0) * i / pts.Length, r0 + (r1 - r0) * (i + 1) / pts.Length), scales); }
                Run(coil, 1f, 0.75f); Run(neck, 1f, 0.7f);
                Has(Egg(p, 6.6f, 5f, 4.3f, 1.15f, 0.75f, 1.15f), Hue.Green1); Has(Egg(p, 7.4f, 4.55f, 5f, 0.7f, 0.28f, 0.7f), Hue.Scarlet); Has(Egg(p, 6.9f, 5.7f, 3.7f, 0.3f, 0.3f, 0.3f), Hue.Yellow); Has(Egg(p, 6.1f, 5.7f, 4.6f, 0.3f, 0.3f, 0.3f), Hue.Yellow);
                for (int i = 1; i < 4; i++) Has(Rod(p, coil[i], coil[i] + V(0f, i == 3 ? 1.2f : 1.7f, 0f), 0.45f, 0.08f), Hue.Amber);
                for (int i = 2; i < 4; i++) Has(Rod(p, neck[i], neck[i] + V(-0.7f, i == 2 ? 1.7f : 1.6f, -0.5f), 0.4f, 0.06f), Hue.Amber);
                return best;
            }, V(-3f, 0f, -3f), V(8.4f, 7.4f, 6f), 0.15f, V(0f, 0.5f, 0f));

            foreach (var p in new[] { new Vector2(x1 + 0.2f, z1 + 0.2f), new Vector2(x1 + 0.2f, -3f), new Vector2(-3f, z1 + 0.2f), new Vector2(x0, z1 + 0.2f), new Vector2(x1 + 0.2f, z0) })
            {
                m.Drum(p.x, p.y, 0f, 0.7f, 0.3f, 0.6f, Hue.Slate2, 8); m.Drum(p.x, p.y, 0.3f, 0.16f, 1.7f, 0.16f, Hue.Slate3, 6); m.Drum(p.x, p.y, 1.7f, 0.35f, 2.1f, 0.75f, Hue.Steel, 8);
                m.Drum(p.x, p.y, 2.1f, 0.55f, 3f, 0.02f, Glow + Hue.Amber, 6); m.Drum(p.x, p.y, 2.1f, 0.3f, 3.3f, 0.02f, Glow + Hue.Yellow, 5);
            }
        }

        static void Duck(Clay m) => m.Sculpt(p => Closest(
            (Egg(p, 0f, 1.9f, 0f, 3f, 2f, 2.4f), Hue.Yellow), (Egg(p, -2.7f, 3f, 0f, 1f, 0.9f, 1f), Hue.Yellow), (Egg(p, 1.4f, 5f, 0f, 1.75f, 1.7f, 1.65f), Hue.Yellow), (Egg(p, 3.1f, 4.7f, 0f, 1.1f, 0.38f, 0.9f), Hue.Orange),
            (Egg(p, 2.5f, 5.6f, 0.95f, 0.38f, 0.45f, 0.4f), Hue.Dark), (Egg(p, 2.5f, 5.6f, -0.95f, 0.38f, 0.45f, 0.4f), Hue.Dark), (Egg(p, -0.4f, 2.4f, 2.1f, 1.5f, 0.9f, 0.5f), Hue.Amber)),
            V(-3.9f, 0f, -2.6f), V(4.4f, 6.9f, 2.9f), 0.17f, V(-8f, 0f, 24f));

        static void Robot(Clay m, float x, float z)
        {
            void R(float dx, float y, float dz, float w, float h, float d, int ink) => m.Box(x + dx, y, z + dz, w, h, d, ink);
            for (int s = -1; s < 2; s += 2)
            {
                R(0.2f, 0f, 1.1f * s, 2.2f, 0.8f, 1.4f, Hue.Blue0); R(0f, 0.8f, 1.1f * s, 0.8f, 1.2f, 0.8f, Hue.Grey2); R(0f, 1.8f, 1.1f * s, 1.3f, 1.5f, 1.2f, Hue.Blue1); R(0f, 5.2f, 2.5f * s, 1.9f, 1.5f, 1.6f, Hue.Blue2);
                R(0f, 4.2f, 2.6f * s, 0.8f, 1.2f, 0.8f, Hue.Grey2); R(0f, 2.7f, 2.6f * s, 1.3f, 1.7f, 1.2f, Hue.Blue1); R(0f, 2.1f, 2.6f * s, 1f, 0.7f, 0.9f, Hue.Grey1);
            }
            R(0f, 3.2f, 0f, 1.4f, 0.6f, 2f, Hue.Grey1); R(0f, 3.8f, 0f, 2.2f, 2.6f, 3.3f, Hue.Blue1); R(1.12f, 4.7f, 0f, 0.1f, 0.9f, 1.5f, Glow + Hue.Amber);
            R(0.1f, 6.4f, 0f, 1.4f, 1.3f, 1.5f, Hue.Blue2); R(0.82f, 6.8f, 0f, 0.1f, 0.35f, 1.1f, Glow + Hue.Sky); R(-0.2f, 7.7f, 0.5f, 0.1f, 1.1f, 0.1f, Hue.Silver);
        }

        /// <summary>The merry-go-round.</summary>
        static void Rounds(Clay m, float x, float z)
        {
            int[] stripes = { Hue.Scarlet, Hue.White };
            m.Drum(x, z, 0f, 5f, 0.5f, 5f, Hue.Wine, 24, Hue.Sand); m.Drum(x, z, 0.5f, 1.2f, 5f, 1.2f, new int[] { Hue.Gold, Hue.White }, 12);
            m.Drum(x, z, 4.3f, 5.2f, 5f, 5.3f, new int[] { Hue.White, Hue.Scarlet }, 24); m.Drum(x, z, 5f, 5.3f, 8f, 0.3f, stripes, 24); m.Drum(x, z, 8f, 0.4f, 9f, 0.05f, Hue.Yellow, 6);
            var horses = new int[] { Hue.White, Hue.Tan, Hue.Dark, Hue.Silver, Hue.Pink1 };
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f + 0.2f, r = i % 2 == 1 ? 3f : 4.3f, px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r, y = 1.1f + i % 3 * 0.35f, turn = -a - Mathf.PI / 2f, fx = Mathf.Cos(turn), fz = -Mathf.Sin(turn);
                int ink = horses[i % 5];
                m.Box(px, 0.5f, pz, 0.1f, 4f, 0.1f, Hue.Gold); m.Box(px, y, pz, 1.3f, 0.55f, 0.45f, ink, turn);
                m.Box(px + fx * 0.7f, y + 0.35f, pz + fz * 0.7f, 0.35f, 0.8f, 0.3f, ink, turn); m.Box(px + fx * 0.95f, y + 0.85f, pz + fz * 0.95f, 0.6f, 0.3f, 0.3f, ink, turn);
                for (int l = -1; l < 2; l += 2) m.Box(px + fx * 0.45f * l, y - 0.55f, pz + fz * 0.45f * l, 0.16f, 0.6f, 0.3f, ink, turn);
            }
        }

        /// <summary>A counter, goods, and a striped roof. along: they sell towards x, otherwise towards z.</summary>
        static void Stall(Clay m, float x, float z, bool along, int stripe, int front)
        {
            float sx = along ? 1f : 0f, sz = along ? 0f : 1f;
            m.Box(x - sx, 0f, z - sz, along ? 0.2f : 4.4f, 3.2f, along ? 4.4f : 0.2f, Hue.Night); m.Box(x + sx * 0.7f, 0f, z + sz * 0.7f, along ? 0.8f : 4.2f, 1f, along ? 4.2f : 0.8f, front, 0f, Hue.Sand);
            int[] goods = { Hue.Scarlet, Hue.Amber, Hue.Lime, Hue.Pink1, Hue.Sky }, shelf = { Hue.Butter, Hue.Coral, Hue.Ice, Hue.Violet2, Hue.White };
            for (int i = -2; i < 3; i++)
            {
                float t = i * 0.8f;
                m.Box(x + sx * 0.7f + sz * t, 1f, z + sz * 0.7f + sx * t, 0.4f, 0.25f + Mathf.Abs(i) * 7 % 3 * 0.16f, 0.4f, goods[i + 2]);
                m.Box(x - sx * 0.85f + sz * t, 1.5f, z - sz * 0.85f + sx * t, along ? 0.1f : 0.6f, 0.8f, along ? 0.6f : 0.1f, shelf[i + 2]);
            }
            for (int i = 0; i < 8; i++)
            {
                float t = -2.2f + (i + 0.5f) * 0.55f;
                int ink = i % 2 == 1 ? Hue.White : stripe;
                Vector3 At(float out_, float side, float y) => V(x + sx * out_ + sz * (t + side), y, z + sz * out_ + sx * (t + side));
                m.Quad(At(-1.2f, -0.275f, 3.7f), At(-1.2f, 0.275f, 3.7f), At(1.6f, 0.275f, 2.7f), At(1.6f, -0.275f, 2.7f), V(sx * 0.35f, 0.93f, sz * 0.35f), ink);
                m.Quad(At(1.6f, -0.275f, 2.7f), At(1.6f, 0.275f, 2.7f), At(1.6f, 0.275f, 2.35f), At(1.6f, -0.275f, 2.35f), V(sx, 0f, sz), ink);
            }
            for (int s = -1; s < 2; s += 2) m.Box(x + sx * 1.5f + sz * 2.1f * s, 0f, z + sz * 1.5f + sx * 2.1f * s, 0.12f, 2.7f, 0.12f, Hue.Grey1);
        }

        static void Drapes(Clay m, float x, float z, int n, bool along)
        {
            int[] inks = { Hue.Tan, Hue.Red, Hue.Rust, Hue.Slate3 }, hems = { Hue.Gold, Hue.Wine, Hue.Tan, Hue.Silver };
            for (int i = 0; i < n; i++)
            {
                float t = (i - (n - 1) / 2f) * 1.7f, px = x + (along ? t : 0f), pz = z + (along ? 0f : t);
                m.Box(px, 0f, pz, along ? 1.7f : 0.2f, 3f, along ? 0.2f : 1.7f, inks[i % 4]); m.Box(px, 2.5f, pz, along ? 1.7f : 0.24f, 0.5f, along ? 0.24f : 1.7f, hems[i % 4]);
            }
        }

        /// <summary>The ice cream van.</summary>
        static void Van(Clay m, float x, float z)
        {
            m.Box(x, 0.5f, z, 5.4f, 2.4f, 2.3f, Hue.Pink2, 0f, Hue.White); m.Box(x + 2.9f, 0.5f, z, 1f, 1.3f, 2.1f, Hue.Pink2); m.Box(x + 2.75f, 1.8f, z, 0.3f, 0.9f, 1.9f, Hue.Teal0); m.Box(x, 0.5f, z, 5.5f, 0.45f, 2.4f, Hue.Pink0);
            m.Box(x - 0.4f, 1.6f, z + 1.17f, 2.6f, 1f, 0.06f, Hue.Night); m.Box(x - 0.4f, 1.45f, z + 1.4f, 2.8f, 0.12f, 0.5f, Hue.White);
            m.Box(x - 1.7f, 0f, z, 1f, 1f, 2.45f, Hue.Dark); m.Box(x + 1.9f, 0f, z, 1f, 1f, 2.45f, Hue.Dark);
            m.Drum(x - 1f, z, 2.9f, 0.2f, 4.2f, 0.75f, Hue.Tan, 10);
            m.Sculpt(p => (Egg(p, 0f, 0f, 0f, 0.95f, 0.8f, 0.95f), p.y > 0.1f ? Hue.Pink1 : Hue.White), V(-1f, -0.5f, -1f), V(1f, 1f, 1f), 0.15f, V(x - 1f, 4.5f, z));
            m.Drum(x - 1f, z, 5.2f, 0.25f, 5.6f, 0.05f, Hue.Scarlet, 6);
        }

        static void Saucer(Clay m, float x, float z)
        {
            m.Drum(x, z, 3.2f, 1f, 3.8f, 4f, Hue.Slate3, 20); m.Drum(x, z, 3.8f, 4f, 4.5f, 1.8f, Hue.Steel, 20);
            m.Sculpt(p => (Mathf.Max(Egg(p, 0f, 0f, 0f, 1.7f, 1.5f, 1.7f), -p.y), Hue.Ice), V(-1.8f, 0f, -1.8f), V(1.8f, 1.6f, 1.8f), 0.15f, V(x, 4.5f, z));
            int[] lights = { Hue.Yellow, Hue.Lime2, Hue.Coral };
            for (int i = 0; i < 10; i++) { float a = i * 0.6283f; m.Box(x + Mathf.Cos(a) * 3.5f, 3.85f, z + Mathf.Sin(a) * 3.5f, 0.4f, 0.35f, 0.4f, Glow + lights[i % 3]); }
            for (int i = 0; i < 3; i++) { float a = i * 2.094f; m.Box(x + Mathf.Cos(a) * 2.2f, 0f, z + Mathf.Sin(a) * 2.2f, 0.25f, 3.5f, 0.25f, Hue.Grey2); }
        }

        // ---------------------------------------------------------------- the pointer

        /// <summary>The old arrow of a mouse, its tip first. X black, o white.</summary>
        public static readonly string[] Arrow = { "X", "XX", "XoX", "XooX", "XoooX", "XooooX", "XoooooX", "XooooooX", "XoooooooX", "XooooooooX", "XoooooXXXXX", "XooXooX", "XoXXooX", "XX  XooX", "X   XooX", "     XooX", "     XooX", "      XX" };
        public const int ArrowWide = 11, ArrowHigh = 18;
        public static char Dot(int i, int j) => j < 0 || j >= Arrow.Length || i < 0 || i >= Arrow[j].Length ? ' ' : Arrow[j][i];

        /// <summary>It stands on its tip, which is at 0, its face towards z: a cube to every dot of it.</summary>
        public static Clay Pointer()
        {
            var m = new Clay();
            for (int j = 0; j < ArrowHigh; j++)
                for (int i = 0; i < ArrowWide; i++)
                    for (int f = 0; f < 6 && Dot(i, j) != ' '; f++)
                        if (f > 3 || Dot(i + (int)Clay.Faces[f].x, j + (int)Clay.Faces[f].y) == ' ') m.Face(V(i + 0.5f, j + 0.5f, 0f), V(1f, 1f, 2f), f, Clay.Faces[f], Dot(i, j) == 'o' ? Glow + Hue.White : Hue.Black);
            return m;
        }

        /// <summary>What it is after a wrong click.</summary>
        public static Clay Hourglass()
        {
            var m = new Clay();
            m.Box(0f, 0f, 0f, 9f, 1f, 9f, Hue.Black); m.Box(0f, 1f, 0f, 8f, 0.7f, 8f, Glow + Hue.White); m.Box(0f, 15f, 0f, 9f, 1f, 9f, Hue.Black); m.Box(0f, 14.3f, 0f, 8f, 0.7f, 8f, Glow + Hue.White);
            m.Sculpt(p => (Mathf.Max(Hypot(p.x, p.z) - 0.6f - Mathf.Abs(p.y - 8f) * 0.5f, Mathf.Abs(p.y - 8f) - 6.2f), p.y < 4.6f || p.y > 8f && p.y < 11f ? Hue.Amber : Hue.Ice), V(-4.5f, 1.7f, -4.5f), V(4.5f, 14.3f, 4.5f), 0.5f, Vector3.zero);
            for (int s = 0; s < 4; s++) m.Box(s % 2 == 0 ? -3.7f : 3.7f, 1f, s < 2 ? -3.7f : 3.7f, 0.5f, 14f, 0.5f, Hue.Black);
            return m;
        }

        public static Clay Ticket()
        {
            var m = new Clay();
            m.Box(0f, -0.22f, 0f, 0.8f, 0.44f, 0.08f, Glow + Hue.Yellow); m.Box(0f, -0.12f, 0f, 0.5f, 0.24f, 0.1f, Glow + Hue.Butter);
            m.Box(0.4f, -0.08f, 0f, 0.1f, 0.16f, 0.12f, Glow + Hue.Orange); m.Box(-0.4f, -0.08f, 0f, 0.1f, 0.16f, 0.12f, Glow + Hue.Orange);
            return m;
        }
    }
}
