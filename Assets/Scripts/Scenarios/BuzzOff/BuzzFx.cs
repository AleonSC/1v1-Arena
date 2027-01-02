using System.Collections.Generic;
using Buzz.Sim;
using Skate;
using UnityEngine;

namespace Buzz
{
    /// <summary>Sparks, crumbs, fluff and needles, flames and steam, and the lights that show the way.</summary>
    public sealed class BuzzFx
    {
        struct Bit { public Vector3 At, Going; public Color Color; public float Size, Grow, Age, Life, Fall, Drag, Kind; }
        readonly Map map;
        readonly BuzzSetting setting;

        struct Flame { public Vector3 At; public float High, Kind; }
        struct Ring { public Vector3 At, Way; public Color Color; public float Age; }

        const int Bits = 700, Lights = 52;
        const float Every = 2.4f; // between two of the lights that show the way
        public const float Hoop = 4f, Fire = 5f; // shapes of BuzzFx.shader, on top of those of Skate.Quads

        readonly Bit[] bits = new Bit[Bits];
        readonly List<Flame> flames = new List<Flame>();
        readonly Ring[] rings = new Ring[8];
        readonly Quads spots, flat, dust;
        int next, nextRing;
        float time, ember, steam;

        public Quads Flat => flat;

        public BuzzFx(Transform root, Map map, BuzzSetting setting)
        {
            this.map = map; this.setting = setting;
            foreach (var w in BuzzLook.Lines("Flames"))
            {
                float high = BuzzLook.Number(w[3]);
                flames.Add(new Flame { At = new Vector3(BuzzLook.Number(w[0]), BuzzLook.Number(w[1]), BuzzLook.Number(w[2])), High = high, Kind = Fire + (high > 2f ? 2f : 0f) + flames.Count % 14 * 0.1f });
            }
            spots = new Quads(root, "Light and dust", Bits + flames.Count * 2 + 2 * Lights + 60, BuzzLook.Fx(1));
            flat = new Quads(root, "Ribbons", 1300, BuzzLook.Fx(0));
            dust = new Quads(root, "Motes", 420, BuzzLook.Fx(2));
            dust.Begin();
            for (int i = 0; i < 420; i++) dust.Dot(new Vector3(Random.value, Random.value, Random.value), Random.Range(0.004f, 0.011f), new Color(0.9f, 0.88f, 0.84f, 0.1f), 0f);
            dust.End();
            for (int i = 0; i < rings.Length; i++) rings[i].Age = 9f;
        }

        public void Destroy() { spots.Destroy(); flat.Destroy(); dust.Destroy(); }

        static Vector3 Any => Random.insideUnitSphere;
        static Color Light(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 0f);
        static Color Solid(Color c, float a) => new Color(c.r * a, c.g * a, c.b * a, a);

        void Add(Vector3 at, Vector3 going, Color c, float size, float life, float fall = 9f, float drag = 0.6f, float grow = 0f, float kind = Quads.Soft)
        {
            bits[next] = new Bit { At = at, Going = going, Color = c, Size = size, Life = life, Fall = fall, Drag = drag, Grow = grow, Kind = kind };
            next = (next + 1) % Bits;
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>Whatever comes off the things round there.</summary>
        public void Crumbs(Vector3 at, Dust dust, float much)
        {
            int n = Mathf.CeilToInt(3 + 9 * much);
            Color c; float size = 0.016f, fall = 9f, drag = 0.8f;
            switch (dust)
            {
                case Dust.Needles: c = new Color(0.10f, 0.26f, 0.12f); size = 0.024f; fall = 3f; drag = 2f; break;
                case Dust.Leaves: c = Color.Lerp(new Color(0.20f, 0.42f, 0.10f), new Color(0.46f, 0.62f, 0.16f), Random.value); size = 0.034f; fall = 1.6f; drag = 2.6f; break;
                case Dust.Fluff: c = new Color(0.45f, 0.42f, 0.38f); fall = 0.6f; drag = 3f; size = 0.03f; break;
                case Dust.Crumbs: c = new Color(0.62f, 0.34f, 0.14f); size = 0.022f; break;
                case Dust.Earth: c = new Color(0.30f, 0.19f, 0.11f); size = 0.022f; break;
                case Dust.Sparks: Sparks(at, new Color(1f, 0.62f, 0.25f), Mathf.CeilToInt(n * 1.4f), 2.6f); return;
                case Dust.Wood: c = new Color(0.66f, 0.52f, 0.36f); break;
                default: c = new Color(0.72f, 0.70f, 0.66f); break;
            }
            for (int i = 0; i < n; i++) Add(at + Any * 0.06f, Any * (1f + 1.6f * much) + Vector3.up * 0.7f, Solid(c, 0.9f), size * Random.Range(0.5f, 1.3f), Random.Range(0.35f, 0.9f), fall, drag, 0f, Quads.Chip);
            for (int i = 0; i < n / 3; i++) Add(at + Any * 0.05f, Any * 0.5f + Vector3.up * 0.2f, Solid(c, 0.14f), 0.06f, Random.Range(0.4f, 0.8f), 0.1f, 2f, 0.25f);
        }

        public void Sparks(Vector3 at, Color c, int n, float speed)
        {
            for (int i = 0; i < n; i++) Add(at + Any * 0.04f, Any * speed + Vector3.up * speed * 0.35f, Light(c, 1.2f), Random.Range(0.010f, 0.024f), Random.Range(0.2f, 0.6f), 6f, 1.2f, 0f, Quads.Glow);
        }

        public void Crash(Vector3 at, Vector3 vel, Color c, Dust dust)
        {
            Sparks(at, new Color(1f, 0.72f, 0.35f), 26, 3.6f); Sparks(at, c, 14, 2.6f);
            Crumbs(at, dust, 1f);
            for (int i = 0; i < 5; i++) Add(at + Any * 0.08f, vel * 0.08f + Any * 0.5f + Vector3.up * 0.5f, Solid(new Color(0.34f, 0.33f, 0.34f), 0.22f), 0.10f, Random.Range(0.6f, 1.1f), -0.5f, 1.6f, 0.4f);
        }

        /// <summary>A hoop's charge comes over.</summary>
        public void Hooped(Vector3 at, Vector3 way, Color c)
        {
            rings[nextRing] = new Ring { At = at, Way = way, Color = c };
            nextRing = (nextRing + 1) % rings.Length;
            Course.Across(way, out var right, out var up);
            for (int i = 0; i < 20; i++) { float a = i * 0.314f; var o = right * Mathf.Cos(a) + up * Mathf.Sin(a); Add(at + o * Rules.HoopSize, way * Random.Range(4f, 8f) - o * 1.4f, Light(Color.Lerp(c, new Color(1f, 0.85f, 0.4f), 0.5f), 1f), Random.Range(0.014f, 0.03f), Random.Range(0.25f, 0.5f), 0f, 1.4f, 0f, Quads.Glow); }
        }

        public void Drops(Vector3 at) { for (int i = 0; i < 16; i++) Add(at + Any * 0.06f, Any * 1.6f + Vector3.up * 0.9f, Solid(setting.WetColor, 0.9f), Random.Range(0.012f, 0.03f), Random.Range(0.3f, 0.7f), 9f, 0.4f); }

        public void Confetti(Vector3 at)
        {
            for (int i = 0; i < 110; i++) Add(at + Any * 0.3f, Any * 3.2f + Vector3.up * Random.Range(1f, 4f), Solid(Color.HSVToRGB(Random.value, 0.75f, 1f), 1f), Random.Range(0.016f, 0.034f), Random.Range(1.2f, 2.6f), 2.2f, 1.7f, 0f, Quads.Chip);
        }

        /// <summary>Glow that is only there for this picture: call between Begin and End.</summary>
        public void Glow(Vector3 at, float size, Color c, float strength) => spots.Dot(at, size, Light(c, strength), Quads.Glow);

        // ---------------------------------------------------------------- every picture

        public void Begin(float dt) { time += dt; spots.Begin(); flat.Begin(); }

        /// <summary>Small lights that hang along the way, as far as somebody needs them.</summary>
        public void Guide(Race race, bool on)
        {
            if (!on) return;
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue || race.D[p].Done) continue;
                float s = race.D[p].S, first = Mathf.Ceil((s + 1.2f) / Every) * Every;
                for (int i = 0; i < 13; i++)
                {
                    float at = first + i * Every, k = Mathf.Clamp01((at - s - 1.2f) * 0.7f) * Mathf.Clamp01((30f - (at - s)) / 12f);
                    // A wave runs along them, the way to fly.
                    float wave = Mathf.Repeat(time * 1.5f - i * 0.13f - first / Every * 0.13f, 1f);
                    if (setting.Day)
                    {
                        float big = 0.045f + 0.03f * Mathf.Exp(-wave * 5f);
                        spots.Dot(map.Course.At(at), big * 1.5f, Solid(Color.white, 0.9f * k), Quads.Soft);
                        spots.Dot(map.Course.At(at), big, Solid(setting.Guide, k), Quads.Soft);
                    }
                    else spots.Dot(map.Course.At(at), 0.058f, Light(setting.Guide, k * (0.30f + 0.85f * Mathf.Exp(-wave * 5f))), Quads.Glow);
                }
            }
        }

        /// <summary>One drop, for this picture only.</summary>
        public void Drop(Vector3 at, float size) => spots.Dot(at, size * 0.9f, Solid(setting.WetColor * 2.2f, 0.95f), Quads.Soft);

        /// <summary>Water on its way from a to b: call for every picture.</summary>
        public void Spray(Vector3 a, Vector3 b, float dt)
        {
            for (int i = 0; i < 14; i++)
            {
                float k = Mathf.Repeat(i / 14f + time * 1.7f, 1f);
                var at = Vector3.Lerp(a, b, k) + new Vector3(Mathf.Sin(i * 7.1f + time * 9f), Mathf.Sin(i * 4.3f + time * 7f), Mathf.Sin(i * 2.7f + time * 8f)) * (0.10f * k);
                spots.Dot(at, 0.05f + 0.10f * k, Solid(new Color(0.86f, 0.94f, 1f), 0.42f * (1f - 0.6f * k)), Quads.Soft);
            }
            if (Random.value < dt * 26f) Add(Vector3.Lerp(a, b, Random.Range(0.4f, 1f)), (b - a).normalized * 1.6f + Any * 0.7f, Solid(new Color(0.9f, 0.96f, 1f), 0.6f), Random.Range(0.012f, 0.026f), 0.5f, 9f, 0.4f);
        }

        /// <summary>The steam engine's puffs.</summary>
        public void Puff(Vector3 chimney, Vector3 going, float dt)
        {
            if ((steam -= dt) > 0f) return;
            steam = 0.21f;
            Add(chimney, going * 0.45f + Vector3.up * 1.1f + Any * 0.1f, Solid(new Color(0.62f, 0.60f, 0.60f), 0.22f), 0.08f, 1.1f, -0.2f, 1.2f, 0.28f);
        }

        public void End(float dt)
        {
            foreach (var f in flames)
            {
                float lick = 0.94f + 0.06f * Mathf.Sin(time * 9f + f.At.x * 7f);
                bool fire = f.High > 2f;
                spots.Dot(f.At + Vector3.up * f.High * 0.5f, f.High * 0.5f, new Color(1f * lick, lick, lick, 0f) * (fire ? 0.9f : 1f), f.Kind);
                spots.Dot(f.At + Vector3.up * f.High * 0.4f, f.High * (fire ? 0.9f : 1.5f), Light(new Color(1f, 0.52f, 0.18f), (fire ? 0.30f : 0.34f) * lick), Quads.Soft);
            }
            if (flames.Count > 0 && flames[0].High > 2f && (ember -= dt) < 0f) // a real fire comes first in the list
            {
                ember = Random.Range(0.05f, 0.3f);
                Add(flames[0].At + new Vector3(Random.Range(0f, 0.8f), 0.4f, Random.Range(-1.4f, 1.4f)), new Vector3(Random.Range(0f, 0.5f), Random.Range(1.6f, 3f), Random.Range(-0.5f, 0.5f)), Light(new Color(1f, 0.5f, 0.15f), 1f), 0.022f, Random.Range(0.7f, 1.6f), -0.3f, 0.3f, 0f, Quads.Glow);
            }

            for (int i = 0; i < Bits; i++)
            {
                ref var b = ref bits[i];
                if (b.Life <= 0f || b.Age >= b.Life) continue;
                b.Age += dt;
                b.Going *= Mathf.Exp(-b.Drag * dt);
                b.Going.y -= b.Fall * dt;
                b.At += b.Going * dt;
                spots.Dot(b.At, b.Size + b.Grow * b.Age, b.Color * Mathf.Clamp01((1f - b.Age / b.Life) * 2f), b.Kind);
            }
            spots.End();

            for (int i = 0; i < rings.Length; i++)
            {
                ref var r = ref rings[i];
                if (r.Age > 0.5f) continue;
                r.Age += dt;
                float k = Mathf.Clamp01(r.Age / 0.5f), wide = Rules.HoopSize * (1f + 0.9f * k), thick = 0.05f * (1f - k), bright = (1f - k) * (1f - k) * 1.2f;
                Course.Across(r.Way, out var right, out var up);
                Vector3 a = default, b = default;
                for (int q = 0; q <= 28; q++)
                {
                    float w = q / 28f * 2f * Mathf.PI;
                    var o = right * Mathf.Cos(w) + up * Mathf.Sin(w);
                    Vector3 c = r.At + r.Way * k * 0.8f + o * (wide - thick), d = r.At + r.Way * k * 0.8f + o * (wide + thick);
                    if (q > 0) flat.Band(a, b, d, c, Light(r.Color, bright), Light(r.Color, bright));
                    a = c; b = d;
                }
            }
            flat.End();
        }
    }
}
