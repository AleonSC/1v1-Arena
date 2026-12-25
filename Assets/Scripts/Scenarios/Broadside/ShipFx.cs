using System.Collections.Generic;
using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>
    /// What flies about: smoke, spray, flashes, bits of wreck, shots on their way, and the gulls. Smoke and spray are squares that
    /// face the camera (Arena/Art Puff), all in one mesh.
    /// </summary>
    public sealed class ShipFx
    {
        enum Look { Smoke = 0, Flash = 1, Glow = 2, Flame = 3 }

        struct Puff
        {
            public Vector3 At, Going;
            public Color Color;
            public float Size, Grow, Left, Long, Fall, Drag, Seed, Bright;
            public Look Look;
        }

        sealed class Scrap { public ShipModel Model; public Vector3 At, Going, Spin; public float Left, Size; }
        sealed class Shot { public ShipModel Model; public float Trail; public int Number; }
        sealed class Gull { public Transform Root, Left, Right; public float Out, High, Speed, Turn; }

        const int Most = 900;
        static readonly Color White = new Color(0.93f, 0.96f, 0.97f), Powder = new Color(0.80f, 0.78f, 0.74f), Dust = new Color(0.60f, 0.52f, 0.43f), Stone = new Color(0.55f, 0.53f, 0.49f);

        readonly Puff[] puffs = new Puff[Most];
        readonly Mesh mesh;
        readonly Vector3[] at = new Vector3[Most * 4];
        readonly Vector4[] uv = new Vector4[Most * 4], anim = new Vector4[Most * 4];
        readonly Color[] colors = new Color[Most * 4];
        readonly Scrap[] scraps = new Scrap[34];
        readonly Shot[] shots = new Shot[ShipSim.MostBalls];
        readonly Gull[] gulls = new Gull[6];
        readonly ShipAir air;
        int next, nextScrap;

        public ShipFx(Transform root, ShipAir air)
        {
            this.air = air;
            mesh = new Mesh { name = "Puffs" };
            mesh.MarkDynamic();
            var corners = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                int v = i * 4, k = i * 6;
                corners[k] = v; corners[k + 1] = v + 2; corners[k + 2] = v + 1; corners[k + 3] = v + 1; corners[k + 4] = v + 2; corners[k + 5] = v + 3;
            }
            Fill();
            mesh.triangles = corners;
            mesh.bounds = ShipLook.Everywhere;
            ShipLook.Surface("Puffs", root, mesh, ShipLook.Plain("Puffs", "ArenaPuff"));

            for (int i = 0; i < scraps.Length; i++)
            {
                scraps[i] = new Scrap { Model = ShipLook.Add("Scraps", root) };
                for (int k = 0; k < 4; k++) scraps[i].Model.Show("ABCD"[k].ToString(), k == i % 4);
                scraps[i].Model.Shown = false;
            }
            for (int i = 0; i < shots.Length; i++) { shots[i] = new Shot { Model = ShipLook.Add("Shot", root) }; shots[i].Model.Shown = false; }
            for (int i = 0; i < gulls.Length; i++)
            {
                var m = ShipLook.Add("Gull", root);
                gulls[i] = new Gull { Root = m.Root, Left = m.Joint("WingL"), Right = m.Joint("WingR"), Out = 9f + i * 3.5f, High = 15f + i * 2.7f % 7f, Speed = (i % 2 == 0 ? 1f : -1f) * (0.32f + 0.05f * (i % 3)), Turn = i * 1.9f };
                m.Root.localScale = Vector3.one * 1.3f;
                gulls[i].Left.localPosition = new Vector3(-0.05f, 0.02f, 0f);
                gulls[i].Right.localPosition = new Vector3(0.05f, 0.02f, 0f);
                foreach (Transform w in gulls[i].Left) w.localPosition -= new Vector3(-0.05f, 0.02f, 0f);
                foreach (Transform w in gulls[i].Right) w.localPosition -= new Vector3(0.05f, 0.02f, 0f);
            }
        }

        public void Drop() => Object.Destroy(mesh);

        // ---------------------------------------------------------------- puffs

        void Add(Look look, Vector3 p, Vector3 going, float size, float grow, float life, Color c, float fall = 0f, float drag = 0f, float bright = 1f) =>
            puffs[next++ % Most] = new Puff { Look = look, At = p, Going = going, Size = size, Grow = grow, Left = life, Long = life, Color = c, Fall = fall, Drag = drag, Seed = Random.value, Bright = bright };

        static Vector3 Any => Random.insideUnitSphere;

        /// <summary>Drops of water thrown up from a spot.</summary>
        public void Spray(Vector3 p, Vector3 way, int count, float speed, float spread, float size, float life = 0.9f, float thick = 0.75f)
        {
            for (int i = 0; i < count; i++)
                Add(Look.Smoke, p + Any * (size * 0.6f), way * (speed * Random.Range(0.35f, 1.1f)) + Any * spread, size * Random.Range(0.5f, 1.3f), size * 1.4f, life * Random.Range(0.6f, 1.2f), UI.Alpha(White, thick * Random.Range(0.6f, 1f)), 9.8f, 0.7f);
        }

        public void Muzzle(Vector3 p, Vector3 way)
        {
            Add(Look.Flash, p + way * 0.35f, way * 2f, 0.55f, 1.1f, 0.13f, new Color(1f, 0.72f, 0.34f), 0f, 0f, 2.6f);
            Add(Look.Glow, p + way * 0.7f, Vector3.zero, 1.7f, 0f, 0.2f, new Color(1f, 0.55f, 0.2f), 0f, 0f, 1.5f);
            for (int i = 0; i < 26; i++)
            {
                float k = i / 25f;
                Add(Look.Smoke, p + way * (k * 1.3f), way * Mathf.Lerp(2f, 17f, k * Random.Range(0.6f, 1f)) + Any * Random.Range(0.6f, 1.9f) + Vector3.up * 0.5f, Random.Range(0.3f, 0.55f), Random.Range(0.75f, 1.5f), Random.Range(1.6f, 3.8f), UI.Alpha(Powder, Random.Range(0.35f, 0.6f)), -0.25f, 2.6f);
            }
            for (int i = 0; i < 12; i++) Add(Look.Glow, p, way * Random.Range(6f, 20f) + Any * 3f, 0.05f, 0f, Random.Range(0.2f, 0.5f), new Color(1f, 0.6f, 0.25f), 6f, 1f, 3f);
            air.Flash(p + way * 0.6f, new Vector3(30f, 17f, 7f), 17f, 0.16f);
        }

        public void Splash(Vector3 p, float hard)
        {
            air.Ring(p, Mathf.Min(1f, hard));
            for (int i = 0; i < 22 * hard; i++)
            {
                var out_ = Any; out_.y = 0f;
                Add(Look.Smoke, p + out_ * 0.35f, out_ * (1.5f * hard) + Vector3.up * Random.Range(3.5f, 9.5f) * hard, 0.32f * hard, 0.85f * hard, Random.Range(0.9f, 1.6f), UI.Alpha(White, 0.7f), 9.8f, 0.25f);
            }
            Spray(p, Vector3.up, (int)(16 * hard), 6f * hard, 2.6f * hard, 0.13f, 1.2f);
        }

        public void Crash(Vector3 p, Vector3 out_, float hard, bool stone = false)
        {
            var c = stone ? Stone : Dust;
            for (int i = 0; i < 16 * hard; i++) Add(Look.Smoke, p + Any * 0.2f, out_ * Random.Range(0.8f, 6f) + Any * 1.6f, 0.3f, Random.Range(0.8f, 1.5f), Random.Range(0.6f, 1.5f), UI.Alpha(c, 0.6f), 1.2f, 2.8f);
            if (stone) { for (int i = 0; i < 14; i++) Add(Look.Smoke, p, out_ * Random.Range(2f, 7f) + Any * 3f, 0.08f, 0f, 1.1f, UI.Alpha(Stone * 0.7f, 1f), 9.8f); return; }
            for (int i = 0; i < 7 * hard; i++)
            {
                var s = scraps[nextScrap++ % scraps.Length];
                s.At = p + Any * 0.15f;
                s.Going = (i % 3 == 0 ? -out_ : out_) * Random.Range(1.5f, 6.5f) + Any * 2.4f + Vector3.up * Random.Range(1f, 4.5f);
                s.Spin = Any * 900f;
                s.Size = Random.Range(0.6f, 1.15f);
                s.Left = Random.Range(5f, 9f);
                s.Model.Shown = true;
                s.Model.Root.localRotation = Random.rotationUniform;
            }
        }

        /// <summary>Threads torn out of a sail.</summary>
        public void Threads(Vector3 p)
        {
            for (int i = 0; i < 12; i++) Add(Look.Smoke, p + Any * 0.2f, Any * 2.4f, 0.09f, 0.05f, Random.Range(0.8f, 1.6f), new Color(0.85f, 0.8f, 0.68f, 0.9f), 1.6f, 2f);
        }

        public void Bubbles(Vector3 p, float wide, float much)
        {
            var off = Any * wide; off.y = 0f;
            Add(Look.Smoke, p + off, Vector3.up * Random.Range(0.2f, 1.1f) * much, 0.12f + 0.2f * much, 0.4f * much, Random.Range(0.4f, 0.9f), UI.Alpha(White, 0.4f * Mathf.Min(1f, much)), 2.5f);
        }

        void Fill()
        {
            for (int i = 0; i < Most; i++)
            {
                var p = puffs[i];
                int v = i * 4;
                bool on = p.Left > 0f;
                float age = on ? 1f - p.Left / p.Long : 1f, size = on ? p.Size + p.Grow * (1f - (1f - age) * (1f - age)) : 0f;
                float fade = p.Look == Look.Smoke ? Mathf.Clamp01(age * 14f + 0.35f) * (1f - age) * (1f + 0.6f * (1f - age)) : 1f - age;
                var c = p.Color;
                c.a = Mathf.Clamp01(c.a * fade);
                for (int k = 0; k < 4; k++)
                {
                    at[v + k] = p.At;
                    uv[v + k] = new Vector4((k & 1) * 2f - 1f, (k >> 1) * 2f - 1f, size, size);
                    anim[v + k] = new Vector4(0f, p.Seed, p.Bright * fade, (float)p.Look);
                    colors[v + k] = c;
                }
            }
            mesh.vertices = at;
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, anim);
            mesh.colors = colors;
        }

        // ---------------------------------------------------------------- every frame

        public void Update(ShipState s, float dt)
        {
            for (int i = 0; i < Most; i++)
            {
                if (puffs[i].Left <= 0f) continue;
                puffs[i].Left -= dt;
                puffs[i].Going *= Mathf.Exp(-puffs[i].Drag * dt);
                puffs[i].Going.y -= puffs[i].Fall * dt;
                puffs[i].At += puffs[i].Going * dt;
            }

            for (int i = 0; i < shots.Length; i++)
            {
                var b = s.Balls[i];
                var m = shots[i];
                m.Model.Shown = b.Flying;
                if (!b.Flying) continue;
                m.Model.Root.localPosition = b.At;
                // Seen from far off a ball would be a speck: it is drawn a little larger than it is.
                m.Model.Root.localScale = Vector3.one * 1.7f;
                if (m.Number != b.Number) { m.Number = b.Number; m.Trail = 0f; }
                for (m.Trail += dt; m.Trail > 0.016f; m.Trail -= 0.016f) Add(Look.Smoke, b.At - b.Going * m.Trail, b.Going * 0.03f + Any * 0.15f, 0.09f, 0.22f, 0.55f, UI.Alpha(Powder, 0.4f));
            }

            foreach (var c in scraps)
            {
                if (c.Left <= 0f) continue;
                c.Left -= dt;
                if (c.Left <= 0f) { c.Model.Shown = false; continue; }
                c.Going.y -= 9.8f * dt;
                c.At += c.Going * dt;
                float sea = Sea.Height(Geo.Flat(c.At), s.Time, s.Swell);
                if (c.At.y < sea)
                {
                    // Wood floats.
                    c.At.y = sea;
                    c.Going = new Vector3(c.Going.x * 0.9f, 0f, c.Going.z * 0.9f);
                    c.Spin = Vector3.zero;
                    var flat = Quaternion.Euler(0f, c.Model.Root.localEulerAngles.y, 0f);
                    c.Model.Root.localRotation = Quaternion.Slerp(c.Model.Root.localRotation, flat, 1f - Mathf.Exp(-4f * dt));
                }
                c.Model.Root.localPosition = c.At;
                c.Model.Root.localScale = Vector3.one * (c.Size * Mathf.Clamp01(c.Left));
                c.Model.Root.Rotate(c.Spin * dt, Space.Self);
            }

            for (int i = 0; i < gulls.Length; i++)
            {
                var g = gulls[i];
                float t = s.Time * g.Speed + g.Turn, wide = g.Out + 5f * Mathf.Sin(t * 0.37f + i);
                var p = new Vector3(Mathf.Sin(t) * wide * 1.6f, g.High + 1.6f * Mathf.Sin(t * 0.9f + i * 2f), Sea.LighthouseAt.y + Mathf.Cos(t) * wide);
                var way = new Vector3(Mathf.Cos(t) * 1.6f, 0.12f * Mathf.Cos(t * 0.9f), -Mathf.Sin(t)) * Mathf.Sign(g.Speed);
                g.Root.localPosition = p;
                g.Root.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, -Mathf.Sign(g.Speed) * 24f);
                // A few beats, then a glide.
                float beat = Mathf.Clamp01(Mathf.Sin(s.Time * 0.6f + i * 1.7f) * 2f + 0.6f), wing = 12f + Mathf.Sin(s.Time * 9f + i) * 34f * beat;
                g.Left.localRotation = Quaternion.Euler(0f, 0f, -wing);
                g.Right.localRotation = Quaternion.Euler(0f, 0f, wing);
            }
            Fill();
        }
    }
}
