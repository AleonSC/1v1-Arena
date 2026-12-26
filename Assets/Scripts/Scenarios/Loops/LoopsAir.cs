using System.Collections.Generic;
using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>Fire, glow, dust, puffs and stars. Everybody who looks gets a set of squares of their own, turned to them.</summary>
    public sealed class LoopsAir
    {
        struct Bit { public Air Kind; public Vector3 At, Speed; public Color C; public float Size, Grow, Age, Life, Turn, Fall, Seed; }

        readonly List<Bit> bits = new List<Bit>();
        readonly AirMesh[] mesh = new AirMesh[3];
        readonly Renderer[] shown = new Renderer[3];
        readonly System.Random luck = new System.Random(11);
        static readonly float[] lampZ = { -2.3f, 1.7f, 8.5f, 15.3f, 19.5f, 25.2f, 37.2f, 43.9f, 47.9f, 52.6f, 57.4f };
        static readonly Color warm = new Color(1f, 0.72f, 0.34f), moon = new Color(0.45f, 0.62f, 1f), white = new Color(1f, 0.96f, 0.86f);

        public LoopsAir(Transform parent)
        {
            for (int i = 0; i < 3; i++)
            {
                mesh[i] = new AirMesh("Air " + i);
                shown[i] = LoopsLook.Body("Air " + i, parent, mesh[i].Mesh, LoopsLook.Get("LoopsAir"));
                if (i < 2) shown[i].gameObject.layer = Make.PrivateLayer(i);
            }
        }

        public void Free() { foreach (var m in mesh) m.Free(); }
        public void Reset() => bits.Clear();

        float R(float a, float b) => a + (b - a) * (float)luck.NextDouble();

        // ---------------------------------------------------------------- things that happen

        public void Bang(Vector3 at, Color c, float size)
        {
            bits.Add(new Bit { Kind = Air.Bang, At = at, C = c, Size = size * 0.55f, Grow = 5f, Life = 0.24f, Turn = R(0f, 360f), Seed = R(0f, 1f) });
            for (int i = 0; i < 7; i++) bits.Add(new Bit { Kind = Air.Stroke, At = at, Speed = new Vector3(R(-1f, 1f), R(-0.4f, 1f), R(-1f, 1f)).normalized * R(3f, 6f), C = white, Size = R(0.10f, 0.2f), Life = R(0.18f, 0.34f), Seed = R(0f, 1f) });
        }

        /// <summary>A puff like in a cartoon.</summary>
        public void Puff(Vector3 at, int many, float size, Color c, float wide = 1f, float up = 0.6f)
        {
            for (int i = 0; i < many; i++) bits.Add(new Bit { Kind = Air.Dot, At = at + new Vector3(R(-0.2f, 0.2f), R(0f, 0.15f), R(-0.2f, 0.2f)) * wide, Speed = new Vector3(R(-1f, 1f) * wide, R(0.1f, 1f) * up, R(-1f, 1f) * wide), C = c, Size = size * R(0.6f, 1.1f), Grow = 0.6f, Life = R(0.35f, 0.7f), Fall = -0.3f, Seed = R(0f, 1f) });
        }

        /// <summary>Crumbs of a rubber, or sparks.</summary>
        public void Crumbs(Vector3 at, int many, Color c, float fast, float size = 0.03f)
        {
            for (int i = 0; i < many; i++) bits.Add(new Bit { Kind = Air.Dot, At = at + new Vector3(R(-0.25f, 0.25f), R(-0.6f, 0.6f), R(-0.25f, 0.25f)), Speed = new Vector3(R(-1f, 1f), R(0f, 1.4f), R(-1f, 1f)) * fast, C = c, Size = size * R(0.6f, 1.4f), Life = R(0.5f, 1.1f), Fall = 6f, Seed = R(0f, 1f) });
        }

        public void Swish(Vector3 at, Vector3 way, Color c)
        {
            for (int i = 0; i < 4; i++) bits.Add(new Bit { Kind = Air.Stroke, At = at + new Vector3(R(-0.35f, 0.35f), R(-0.7f, 0.5f), R(-0.3f, 0.3f)), Speed = way * R(4f, 7f), C = c, Size = R(0.25f, 0.45f), Life = R(0.14f, 0.24f), Seed = R(0f, 1f) });
        }

        public void Tick(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += dt;
                if (b.Age >= b.Life) { bits.RemoveAt(i); continue; }
                b.Speed.y -= b.Fall * dt;
                b.Speed *= Mathf.Exp(-dt * (b.Kind == Air.Dot ? 2.2f : 4f));
                b.At += b.Speed * dt;
                if (b.Fall > 0f && b.At.y < 0.03f && b.At.y > -0.3f && (b.At.z < Deck.GapFrom || b.At.z > Deck.GapTo)) { b.At.y = 0.03f; b.Speed = Vector3.zero; }
                bits[i] = b;
            }
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>For one pair of eyes. which: 0 and 1 for the players, 2 for the end.</summary>
        public void Draw(int which, bool on, Transform eye, LoopsShip ship, LoopsView view, float time, float lamps)
        {
            LoopsLook.Show(shown[which], on);
            if (!on) return;
            var m = mesh[which];
            m.Clear();
            Vector3 right = eye.right, up = eye.rotation * Vector3.up, ahead = eye.forward, from = eye.position;
            void Face(Air kind, Vector3 at, float size, Color c, float seed = 0f, float turn = 0f, float tall = 1f)
            {
                float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a);
                m.Add(kind, at, (right * k + up * s) * size, (up * k - right * s) * size * tall, c, seed);
            }
            float t = ship.Now.T;

            // Shadows first: everything else lies on top of them
            view.Shadows(m);

            // Lamps, the light from the pod, and the moon
            for (int i = 0; i < lampZ.Length; i++) Face(Air.Glow, new Vector3(0f, 3.5f, lampZ[i]), 1.5f, UI.Alpha(i == 6 ? new Color(1f, 0.35f, 0.42f) : i == 4 || i == 5 ? new Color(0.72f, 0.95f, 0.5f) : warm, 0.24f * lamps));
            for (int p = 0; p < 2; p++)
            {
                float o = ship.Now.Open(Deck.Station(Kind.Wheel, p));
                Face(Air.Glow, new Vector3(Deck.Sign(p) * Deck.HatchX, 1.2f, Deck.EndZ - 0.4f), 1.2f + 1.7f * o, UI.Alpha(warm, 0.18f + 0.34f * o));
                float beat = 0.5f + 0.5f * Mathf.Sin(time * 7f);
                Face(Air.Glow, new Vector3(Deck.Sign(p) * 2.86f, 2.72f, 40.4f), 1.1f, new Color(1f, 0.16f, 0.22f, 0.22f + 0.40f * beat));
            }
            Vector3 beam = new Vector3(0.878f, -0.480f, 0f), side = new Vector3(0.480f, 0.878f, 0f);
            for (int i = 0; i < 9; i++) m.Add(Air.Shaft, new Vector3(-1.15f, 1.55f, 3.6f + i * 1.15f), side * 0.74f, beam * 2.7f, UI.Alpha(moon, 0.105f), i * 0.13f);

            // Dust, slowly
            for (int i = 0; i < 70; i++)
            {
                float a = i * 0.618034f % 1f, b = i * 0.7548777f % 1f, z = -4f + 66f * (i / 70f), w = time * (0.05f + 0.05f * a);
                Face(Air.Glow, new Vector3(-2.6f + 5.2f * ((b + w * 0.3f) % 1f), 0.3f + 2.9f * ((a + w) % 1f), z + Mathf.Sin(w * 5f + i)), 0.022f + 0.02f * a, UI.Alpha(z < 16f ? moon : warm, 0.55f));
            }

            // The fires: first a flicker, then all of it
            for (int f = 0; f < 2; f++)
            {
                float at = ship.Trouble.Fire(f, t), z = Trouble.FireZ(f);
                if (at < -Rules.FireWarns || at > Rules.FireFor + 0.25f) continue;
                float high = at < 0f ? 0.16f + 0.16f * (at + Rules.FireWarns) / Rules.FireWarns : 1.25f * Mathf.Clamp01(0.35f + at * 7f) * Mathf.Clamp01((Rules.FireFor + 0.25f - at) * 5f);
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 9 - row; i++)
                    {
                        float own = (i * 0.618f + row * 0.37f) % 1f, x = -2.6f + (i + row * 0.5f) * 0.65f, h = high * (0.75f + 0.5f * own) * (0.9f + 0.1f * Mathf.Sin(time * 23f + i * 2f));
                        m.Add(Air.Flame, new Vector3(x, h - 0.02f, z + (row == 0 ? 0.22f : -0.22f)), right * (0.34f + 0.12f * own + 0.12f * high), Vector3.up * h, Color.white, own);
                    }
                float hot = Mathf.Clamp01(high * 1.4f);
                m.Add(Air.Glow, new Vector3(0f, 0.7f, z), right * 4.2f, Vector3.up * 2.4f, new Color(1f, 0.42f, 0.12f, 0.55f * hot));
                if (at > -0.2f && (int)(time * 30f) % 3 == 0) bits.Add(new Bit { Kind = Air.Dot, At = new Vector3(R(-2.6f, 2.6f), R(0.5f, 1.8f), z), Speed = new Vector3(R(-0.3f, 0.3f), R(1f, 2.4f), R(-0.3f, 0.3f)), C = new Color(1f, 0.75f, 0.2f), Size = 0.03f, Life = 0.6f, Fall = -1f });
            }

            // How far the wheels are
            for (int p = 0; p < 2; p++)
            {
                float c = p == 0 ? ship.Now.C0 : ship.Now.C1;
                if (c > 0f && c < 1f) m.Add(Air.Dial, LoopsShip.Hub(p) + new Vector3(0f, 0f, -0.16f), Vector3.right * 0.86f, Vector3.up * 0.86f, LoopsLook.Gold, c);
            }
            if (which < 2) view.Marks(which, m, right, up);

            for (int i = 0; i < bits.Count; i++)
            {
                var b = bits[i];
                float k = b.Age / b.Life, size = b.Size * (1f + b.Grow * k);
                if (b.Kind == Air.Stroke)
                {
                    Vector3 way = b.Speed.sqrMagnitude > 0.01f ? b.Speed.normalized : up, across = Vector3.Cross(way, b.At - from).normalized;
                    m.Add(Air.Stroke, b.At, way * size, across * 0.035f, UI.Alpha(b.C, b.C.a * (1f - k)), b.Seed);
                }
                else if (b.Kind == Air.Dot) Face(Air.Dot, b.At, b.Size > 0.05f ? size * (1f - k * k) : b.Size, UI.Alpha(b.C, b.C.a), b.Seed);
                else Face(b.Kind, b.At - ahead * 0.35f, size, b.C, b.Seed, b.Turn);
            }
            view.Extra(which, m, right, up);
            m.Done();
        }
    }
}
