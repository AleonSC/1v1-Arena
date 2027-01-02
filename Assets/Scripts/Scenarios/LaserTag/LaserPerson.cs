using Laser.Sim;
using UnityEngine;

namespace Laser
{
    /// <summary>What somebody wears.</summary>
    public struct Suit { public Color Cloth, Skin, Hair; }

    /// <summary>Somebody with a vest and a phaser, drawn from how they stand and go. Everything in their own place: right, up, back.</summary>
    public static class LaserPerson
    {
        public static readonly Color[] Team = { new Color(1f, 0.22f, 0.32f), new Color(0.29f, 0.66f, 1f) };
        public static readonly Color Green = new Color(0.18f, 1f, 0.42f), Yellow = new Color(1f, 0.89f, 0.23f), Orange = new Color(1f, 0.54f, 0.12f), Magenta = new Color(1f, 0.24f, 0.94f), Cyan = new Color(0.13f, 0.88f, 1f), Hot = new Color(1f, 0.18f, 0.27f);
        static readonly Color skin = new Color(1f, 0.84f, 0.25f);
        static readonly Suit[] suits = { new Suit { Cloth = new Color(1f, 0.2f, 0.3f), Skin = skin, Hair = Orange }, new Suit { Cloth = new Color(0.25f, 0.6f, 1f), Skin = skin, Hair = Cyan } };

        /// <summary>Where the phaser's beam leaves it, in the phaser's own place.</summary>
        public static readonly Vector3 Muzzle = new Vector3(0f, 0.05f, -0.3f);

        /// <summary>The grip is at the origin, the barrel points forwards. power: 0 to 1.</summary>
        public static void Phaser(LaserPen p, Color c, Color tip, float power, float kick)
        {
            p.Box(new Vector3(0f, 0.045f, 0.03f + kick), new Vector3(0.07f, 0.085f, 0.25f), c);
            p.Box(new Vector3(0f, 0.108f, 0.05f + kick), new Vector3(0.034f, 0.035f, 0.15f), c);
            p.Box(new Vector3(0f, -0.06f, 0.085f + kick), new Vector3(0.042f, 0.13f, 0.055f), c);
            p.Barrel(new Vector3(0f, 0.05f, -0.095f + kick), 0.024f, 0.2f, c, 6);
            for (int i = 0; i < 3; i++) p.Barrel(new Vector3(0f, 0.05f, -0.13f - i * 0.055f + kick), 0.047f - i * 0.004f, 0.012f, tip, 8);
            for (int i = 0; i < 5; i++)
                for (int side = -1; side < 2; side += 2)
                {
                    float z = 0.115f - i * 0.03f + kick;
                    p.Stroke(new Vector3(side * 0.036f, 0.03f, z), new Vector3(side * 0.036f, 0.062f, z), tip, i < power * 5f ? 1f : 0.12f);
                }
        }

        /// <summary>Two bones from a to b; bend says which way the joint goes.</summary>
        static Vector3 Joint(Vector3 a, Vector3 b, float l1, float l2, Vector3 bend)
        {
            var d = b - a;
            float far = Mathf.Min(d.magnitude, l1 + l2 - 0.001f);
            var u = d.normalized;
            float x = (l1 * l1 - l2 * l2 + far * far) / (2f * far), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            return a + u * x + (bend - u * Vector3.Dot(u, bend)).normalized * h;
        }

        static void Octagon(LaserPen p, int from, float x, float y, float z, float w, float d)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i == 0 || i == 7 ? -1f : i == 1 || i == 6 ? -0.55f : i == 2 || i == 5 ? 0.55f : 1f, b = i == 1 || i == 2 ? -1f : i == 0 || i == 3 ? -0.5f : i == 4 || i == 7 ? 0.5f : 1f;
                p.Ring[from + i] = new Vector3(x + a * w, y, z + b * d);
            }
        }

        static void Skull(LaserPen p, int from, float y, float w, float front, float back)
        {
            var r = p.Ring;
            r[from] = new Vector3(-w * 0.55f, y, front); r[from + 1] = new Vector3(w * 0.55f, y, front); r[from + 2] = new Vector3(w, y, front * 0.35f); r[from + 3] = new Vector3(w * 0.85f, y, back * 0.8f);
            r[from + 4] = new Vector3(w * 0.4f, y, back); r[from + 5] = new Vector3(-w * 0.4f, y, back); r[from + 6] = new Vector3(-w * 0.85f, y, back * 0.8f); r[from + 7] = new Vector3(-w, y, front * 0.35f);
        }

        /// <summary>How they are at some moment, between two steps.</summary>
        public struct Pose { public Vector3 At, Speed; public float Yaw, Pitch, Tall, Walked, Kick, Out, Safe, Power; public bool Ground; }

        /// <summary>Draws them. far: how far away they are, for so many lines in so little room would only be a blot. Returns where their beams leave from.</summary>
        public static Vector3 Draw(LaserPen p, in Pose s, int team, float clock, float far)
        {
            var o = suits[team];
            Color white = Color.white;
            bool out_ = s.Out > 0f;
            p.Much = out_ ? 0.32f + 0.12f * Mathf.Sin(clock * 30f) : s.Safe > 0f ? 0.55f + 0.45f * Mathf.Sign(Mathf.Sin(clock * 28f)) : 1f;
            float fine = Mathf.Clamp01(8f / Mathf.Max(0.1f, far));
            p.Much *= Mathf.Lerp(0.30f, 1f, fine); p.Wide = Mathf.Lerp(0.8f, 1.2f, fine);
            var body = p.To = Place.World(s.At, s.Yaw);
            float side = Vector3.Dot(s.Speed, body.X) / 6f, ahead = -Vector3.Dot(s.Speed, body.Z) / 6f, go = new Vector2(s.Speed.x, s.Speed.z).magnitude, k = Mathf.Min(1f, go / 4f);
            float low = 1.75f - s.Tall, phase = s.Walked / Rules.Stride * Mathf.PI, hip = 0.92f - low * 0.72f + Mathf.Abs(Mathf.Sin(phase)) * 0.035f * k, lean = -0.10f - ahead * 0.12f - low * 0.18f;
            float chest = side * 0.05f;
            var neck = new Vector3(side * 0.06f, hip + 0.57f, lean * 1.15f);

            for (int q = -1; q < 2; q += 2)
            {
                float a = phase + (q > 0 ? Mathf.PI : 0f), w = Mathf.Sin(a), l = Mathf.Max(0f, Mathf.Cos(a)), stand = (1f - k) * 0.12f + 0.10f;
                var foot = !s.Ground ? new Vector3(q * 0.17f, 0.28f, q > 0 ? -0.12f : 0.22f)
                    : new Vector3(q * stand + side * w * 0.34f, 0.075f + l * 0.2f * k, -w * 0.36f * ahead * 1.2f + (q > 0 ? -0.16f : 0.2f) * (1f - k * 0.8f));
                var top = new Vector3(q * 0.095f, hip, 0.02f);
                var knee = Joint(top, foot, 0.45f, 0.44f, new Vector3(q * 0.25f, 0f, -1f));
                p.Limb(top, knee, 0.088f, 0.062f, o.Cloth); p.Limb(knee, foot, 0.062f, 0.045f, o.Cloth);
                var r = p.Ring; var f = foot + Vector3.down * 0.075f;
                r[0] = f + new Vector3(-0.045f, 0f, 0.075f); r[1] = f + new Vector3(0.045f, 0f, 0.075f); r[2] = f + new Vector3(0.05f, 0f, -0.15f); r[3] = f + new Vector3(-0.05f, 0f, -0.15f);
                r[4] = f + new Vector3(-0.04f, 0.07f, 0.07f); r[5] = f + new Vector3(0.04f, 0.07f, 0.07f); r[6] = f + new Vector3(0.036f, 0.045f, -0.13f); r[7] = f + new Vector3(-0.036f, 0.045f, -0.13f);
                p.Tube(4, 2, white, 1f);
            }

            Octagon(p, 0, chest * -0.1f, hip - 0.05f, 0.02f, 0.135f, 0.10f); Octagon(p, 8, chest * 0.26f, hip + 0.13f, 0.01f + lean * 0.3f, 0.125f, 0.095f);
            Octagon(p, 16, chest * 0.8f, hip + 0.40f, lean, 0.19f, 0.125f); Octagon(p, 24, chest * 1.04f, hip + 0.52f, lean * 1.1f, 0.13f, 0.08f);
            p.Tube(8, 4, o.Cloth, 0.6f, 0.6f);
            p.Limb(new Vector3(chest, hip + 0.51f, lean * 1.1f), new Vector3(neck.x, neck.y + 0.05f, neck.z - 0.01f), 0.062f, 0.05f, o.Skin);

            // The target on the vest, front and back
            for (int z = -1; z < 2; z += 2)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 On(int n, float r) => new Vector3(chest + Mathf.Cos(n * Mathf.PI / 4f) * r, hip + 0.33f + Mathf.Sin(n * Mathf.PI / 4f) * r, lean * 0.85f + z * 0.13f);
                    p.Stroke(On(i, 0.062f), On(i + 1, 0.062f), white, out_ ? 0.3f : 1.1f, 1.25f * p.Wide);
                    if (!out_) p.Stroke(On(i, 0.025f), On(i + 1, 0.025f), white, 1.3f, 1.25f * p.Wide);
                }

            // The phaser and the arms: both hands on it, or hanging while it is off
            float tilt = out_ ? -0.9f : s.Pitch * Mathf.Deg2Rad;
            var gun = Place.In(new Vector3(0.07f, (out_ ? hip + 0.12f : hip + 0.42f) + Mathf.Sin(tilt) * 0.35f, lean - 0.42f * Mathf.Cos(tilt) + (out_ ? 0.1f : 0f)), 0f, tilt);
            for (int i = 0; i < 2; i++)
            {
                float q = i == 0 ? 1f : -1f;
                Vector3 shoulder = new Vector3(q * 0.2f, hip + 0.47f, lean), hand = gun.Of(i == 0 ? new Vector3(0f, -0.05f, 0.085f) : new Vector3(0f, 0f, -0.1f)), elbow = Joint(shoulder, hand, 0.27f, 0.25f, new Vector3(q * 0.8f, -1f, 0.2f));
                p.Limb(shoulder, elbow, 0.06f, 0.045f, o.Cloth); p.Limb(elbow, hand, 0.043f, 0.03f, o.Skin);
                p.Box(shoulder + new Vector3(q * 0.02f, 0.055f, 0f), new Vector3(0.13f, 0.05f, 0.13f), o.Cloth, 0.6f);
            }
            p.To = body.Of(gun);
            Phaser(p, white, white, out_ ? 0f : s.Power, s.Kick * 0.05f);
            var muzzle = p.To.Of(Muzzle);

            // The head, with a headset
            p.To = body.Of(Place.In(new Vector3(neck.x, neck.y + 0.13f, neck.z - 0.03f), 0f, tilt * 0.5f + (out_ ? -0.1f : 0f)));
            Skull(p, 0, -0.115f, 0.045f, -0.085f, 0.04f); Skull(p, 8, -0.05f, 0.074f, -0.098f, 0.085f); Skull(p, 16, 0.06f, 0.086f, -0.10f, 0.10f);
            p.Tube(8, 3, o.Skin, 0.3f, 0.18f);
            Skull(p, 0, 0.055f, 0.092f, -0.112f, 0.108f); Skull(p, 8, 0.12f, 0.078f, -0.085f, 0.09f); Skull(p, 16, 0.15f, 0.035f, -0.04f, 0.045f);
            p.Tube(8, 3, o.Hair, 0.5f, 0.5f);
            for (int q = -1; q < 2; q += 2)
            {
                p.Stroke(new Vector3(q * 0.012f, 0.035f, -0.108f), new Vector3(q * 0.05f, 0.045f, -0.106f), o.Hair, 1.1f);
                Vector3 a = new Vector3(q * 0.014f, 0.012f, -0.108f), b = new Vector3(q * 0.03f, 0.022f, -0.108f), c = new Vector3(q * 0.046f, 0.012f, -0.106f), d = new Vector3(q * 0.03f, 0.004f, -0.108f);
                p.Stroke(a, b, white); p.Stroke(b, c, white); p.Stroke(c, d, white); p.Stroke(d, a, white);
                for (int i = 0; i < 6; i++)
                    foreach (float x in cups)
                    {
                        Vector3 On(int n) => new Vector3(q * x, Mathf.Sin(n * Mathf.PI / 3f) * 0.036f, Mathf.Cos(n * Mathf.PI / 3f) * 0.036f + 0.01f);
                        p.Stroke(On(i), On(i + 1), o.Cloth, 1.2f);
                    }
            }
            p.Stroke(new Vector3(0f, 0.02f, -0.108f), new Vector3(-0.006f, -0.022f, -0.125f), o.Skin, 0.9f); p.Stroke(new Vector3(-0.006f, -0.022f, -0.125f), new Vector3(0.012f, -0.026f, -0.11f), o.Skin, 0.9f);
            p.Stroke(new Vector3(-0.026f, -0.062f, -0.102f), new Vector3(0.026f, -0.062f, -0.102f), white, 0.9f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 On(int n) => new Vector3(Mathf.Cos(n * Mathf.PI / 8f) * 0.115f, Mathf.Sin(n * Mathf.PI / 8f) * 0.15f, 0.01f);
                p.Stroke(On(i), On(i + 1), o.Cloth, 1.2f);
            }
            p.Much = 1f;
            return muzzle;
        }
        static readonly float[] cups = { 0.1f, 0.125f };
    }
}
