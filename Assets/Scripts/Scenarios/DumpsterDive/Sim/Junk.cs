using System;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>Every sort of loose rubbish. The models of the same names are made in Art/DumpsterDive/junk.py.</summary>
    public enum Kind : byte
    {
        Banana, Corn, Peel, BlackBag, WhiteBag, Box, Pizza, Can, Bottle, Jug, Tyre, Bucket, Boot, Teddy, Toaster, Tv, Duck, Milk, Cup, Fish, Cone, Pan, Paper,
        Crate, Toilet, Ball, Keyboard, Cushion,
    }

    /// <summary>
    /// What the rules know about a kind of rubbish: what it weighs, and a few balls that stand for its shape. Everything that
    /// touches in the pit is balls against balls, balls against the ground.
    /// </summary>
    public sealed class Junk
    {
        public const int MostBalls = 10;
        public static readonly int Kinds = Enum.GetValues(typeof(Kind)).Length;

        public string Name;
        public float Mass;
        /// <summary>Middles in xyz and radius in w. They are balanced round (0, 0, 0).</summary>
        public Vector4[] Balls;
        public float Bounce = 0.1f, Rough = 0.65f;
        /// <summary>How soon it stops rolling.</summary>
        public float Settle = 3f;
        /// <summary>How often it turns up. 0: only where the game puts it.</summary>
        public float Often = 1f;
        /// <summary>Carried in front with both arms.</summary>
        public bool TwoHands;
        /// <summary>How it sits in the hand: turned by this many degrees round x, y and z.</summary>
        public Vector3 Held;

        /// <summary>The farthest any of it is from the middle.</summary>
        public float Size { get; private set; }
        /// <summary>The solver's own weights: extremes on top of each other would never lie still.</summary>
        public float Heft { get; private set; }
        public float Inertia { get; private set; }

        public static Junk Of(Kind k) => all[(int)k];
        static readonly Junk[] all = new Junk[Kinds];

        static Vector4 S(float x, float y, float z, float r) => new Vector4(x, y, z, r);

        /// <summary>A box, hx by hy by hz to each side of its middle, with corners r round.</summary>
        static Vector4[] Boxy(float hx, float hy, float hz, float r)
        {
            var b = new Vector4[10];
            for (int i = 0; i < 8; i++) b[i] = S((i & 1) == 0 ? r - hx : hx - r, (i & 2) == 0 ? r - hy : hy - r, (i & 4) == 0 ? r - hz : hz - r, r);
            // Two big ones inside, along the longest side, keep small things from sinking in between the corners.
            float fat = Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.98f;
            var way = hx >= hy && hx >= hz ? new Vector3(hx - fat, 0f, 0f) : hy >= hz ? new Vector3(0f, hy - fat, 0f) : new Vector3(0f, 0f, hz - fat);
            way *= 0.7f;
            b[8] = S(way.x, way.y, way.z, fat);
            b[9] = S(-way.x, -way.y, -way.z, fat);
            return b;
        }

        static Vector4[] Ring(float radius, float r, int n)
        {
            var b = new Vector4[n];
            for (int i = 0; i < n; i++) b[i] = S(Mathf.Cos(i * 2f * Mathf.PI / n) * radius, 0f, Mathf.Sin(i * 2f * Mathf.PI / n) * radius, r);
            return b;
        }

        static void Add(Kind k, Junk j)
        {
            all[(int)k] = j;
            foreach (var b in j.Balls) j.Size = Mathf.Max(j.Size, Mathf.Sqrt(b.x * b.x + b.y * b.y + b.z * b.z) + b.w);
            j.Heft = Mathf.Clamp(j.Mass, 0.5f, 7f);
            j.Inertia = 0.4f * j.Heft * Mathf.Pow(Mathf.Max(0.08f, j.Size * 0.75f), 2f);
        }

        static Junk()
        {
            var curve = new[] { S(-0.155f, 0.045f, 0f, 0.034f), S(-0.085f, -0.012f, 0f, 0.05f), S(0f, -0.03f, 0f, 0.054f), S(0.085f, -0.012f, 0f, 0.05f), S(0.155f, 0.045f, 0f, 0.034f) };
            Add(Kind.Banana, new Junk { Name = "banana", Mass = 0.5f, Balls = curve, Often = 0f, Settle = 6f, Held = new Vector3(-20f, 90f, 0f) });
            // Rotten corn is just the size of a banana, so that nothing gives it away until it's seen.
            Add(Kind.Corn, new Junk { Name = "corn", Mass = 0.5f, Balls = curve, Often = 0f, Settle = 6f, Held = new Vector3(-20f, 90f, 0f) });
            Add(Kind.Peel, new Junk { Name = "peel", Mass = 0.2f, Balls = new[] { S(0.12f, 0f, 0f, 0.03f), S(-0.12f, 0f, 0f, 0.03f), S(0f, 0f, 0.12f, 0.03f), S(0f, 0f, -0.12f, 0.03f), S(0f, 0.02f, 0f, 0.035f) }, Often = 0f, Rough = 0.3f, Settle = 8f });
            Add(Kind.BlackBag, new Junk { Name = "rubbish bag", Mass = 5f, Balls = new[] { S(0f, -0.02f, 0f, 0.25f), S(0.13f, -0.08f, 0.04f, 0.19f), S(-0.13f, -0.08f, -0.03f, 0.19f), S(0.01f, -0.08f, -0.13f, 0.18f), S(-0.02f, -0.09f, 0.13f, 0.18f), S(0f, 0.25f, 0f, 0.08f) }, Often = 3.2f, Settle = 9f, Rough = 0.8f, TwoHands = true });
            Add(Kind.WhiteBag, new Junk { Name = "rubbish bag", Mass = 3f, Balls = new[] { S(0f, -0.015f, 0f, 0.19f), S(0.09f, -0.06f, 0.03f, 0.145f), S(-0.09f, -0.06f, -0.02f, 0.145f), S(0f, -0.06f, 0.09f, 0.14f), S(0f, 0.18f, 0f, 0.07f) }, Often = 2.2f, Settle = 9f, Rough = 0.8f, TwoHands = true });
            Add(Kind.Box, new Junk { Name = "cardboard box", Mass = 2f, Balls = Boxy(0.25f, 0.18f, 0.2f, 0.06f), Often = 2.4f, Settle = 5f, TwoHands = true });
            Add(Kind.Pizza, new Junk { Name = "pizza box", Mass = 0.6f, Balls = new[] { S(0.16f, 0f, 0.16f, 0.036f), S(-0.16f, 0f, 0.16f, 0.036f), S(0.16f, 0f, -0.16f, 0.036f), S(-0.16f, 0f, -0.16f, 0.036f), S(0f, 0f, 0f, 0.036f), S(0.16f, 0f, 0f, 0.036f), S(-0.16f, 0f, 0f, 0.036f) }, Often = 1.6f, Settle = 6f, Held = new Vector3(0f, 0f, 70f) });
            Add(Kind.Can, new Junk { Name = "tin can", Mass = 0.5f, Balls = new[] { S(0f, 0.035f, 0f, 0.05f), S(0f, -0.035f, 0f, 0.05f) }, Often = 2f, Settle = 1.2f, Bounce = 0.3f, Rough = 0.5f });
            Add(Kind.Bottle, new Junk { Name = "bottle", Mass = 0.7f, Balls = new[] { S(0f, -0.10f, 0f, 0.046f), S(0f, -0.02f, 0f, 0.046f), S(0f, 0.07f, 0f, 0.032f), S(0f, 0.145f, 0f, 0.02f) }, Often = 1.6f, Settle = 1.4f, Bounce = 0.25f, Rough = 0.45f });
            Add(Kind.Jug, new Junk { Name = "bleach bottle", Mass = 1f, Balls = new[] { S(0.035f, -0.07f, 0f, 0.075f), S(-0.035f, -0.07f, 0f, 0.075f), S(0.02f, 0.03f, 0f, 0.07f), S(-0.03f, 0.03f, 0f, 0.07f), S(0f, 0.14f, 0f, 0.03f) }, Often = 1.2f });
            Add(Kind.Tyre, new Junk { Name = "tyre", Mass = 9f, Balls = Ring(0.235f, 0.09f, 10), Often = 0.9f, Bounce = 0.45f, Rough = 0.9f, TwoHands = true, Settle = 2f, Held = new Vector3(70f, 0f, 0f) });
            Add(Kind.Bucket, new Junk { Name = "bucket", Mass = 1.4f, Balls = new[] { S(0f, -0.045f, 0f, 0.115f), S(0.075f, 0.09f, 0.075f, 0.055f), S(-0.075f, 0.09f, 0.075f, 0.055f), S(0.075f, 0.09f, -0.075f, 0.055f), S(-0.075f, 0.09f, -0.075f, 0.055f), S(0f, -0.09f, 0f, 0.075f) }, Often = 0.9f, Settle = 2f });
            Add(Kind.Boot, new Junk { Name = "old boot", Mass = 1.3f, Balls = new[] { S(0f, -0.10f, 0.12f, 0.05f), S(0f, -0.095f, 0.03f, 0.055f), S(0f, -0.09f, -0.06f, 0.06f), S(0f, 0.02f, -0.055f, 0.06f), S(0f, 0.12f, -0.05f, 0.062f) }, Often = 1f, Settle = 5f });
            Add(Kind.Teddy, new Junk { Name = "teddy bear", Mass = 0.8f, Balls = new[] { S(0f, -0.05f, 0f, 0.105f), S(0f, 0.12f, 0.01f, 0.09f), S(0.09f, -0.13f, 0.07f, 0.05f), S(-0.09f, -0.13f, 0.07f, 0.05f), S(0.13f, 0f, 0.03f, 0.042f), S(-0.13f, 0f, 0.03f, 0.042f) }, Often = 0.7f, Settle = 8f, Rough = 0.85f });
            Add(Kind.Toaster, new Junk { Name = "toaster", Mass = 3.2f, Balls = Boxy(0.155f, 0.105f, 0.09f, 0.035f), Often = 0.8f });
            Add(Kind.Tv, new Junk { Name = "telly", Mass = 13f, Balls = Boxy(0.25f, 0.2f, 0.2f, 0.06f), Often = 0.7f, Settle = 6f, TwoHands = true });
            Add(Kind.Duck, new Junk { Name = "rubber duck", Mass = 0.5f, Balls = new[] { S(0f, -0.025f, -0.01f, 0.075f), S(0f, 0.065f, 0.045f, 0.05f), S(0f, -0.01f, -0.075f, 0.035f) }, Often = 0.35f, Bounce = 0.5f });
            Add(Kind.Milk, new Junk { Name = "milk carton", Mass = 0.6f, Balls = new[] { S(0f, -0.075f, 0f, 0.05f), S(0f, 0f, 0f, 0.05f), S(0f, 0.09f, 0f, 0.035f) }, Often = 1.5f, Settle = 5f });
            Add(Kind.Cup, new Junk { Name = "paper cup", Mass = 0.5f, Balls = new[] { S(0f, -0.035f, 0f, 0.035f), S(0f, 0.025f, 0f, 0.043f) }, Often = 1.8f, Settle = 2f });
            Add(Kind.Fish, new Junk { Name = "fish bones", Mass = 0.5f, Balls = new[] { S(0.14f, 0f, 0f, 0.04f), S(0.05f, 0f, 0f, 0.035f), S(-0.05f, 0f, 0f, 0.028f), S(-0.15f, 0f, 0f, 0.035f) }, Often = 0.9f, Settle = 6f });
            Add(Kind.Cone, new Junk { Name = "traffic cone", Mass = 2.4f, Balls = new[] { S(0.12f, -0.17f, 0.12f, 0.035f), S(-0.12f, -0.17f, 0.12f, 0.035f), S(0.12f, -0.17f, -0.12f, 0.035f), S(-0.12f, -0.17f, -0.12f, 0.035f), S(0f, -0.10f, 0f, 0.09f), S(0f, 0.04f, 0f, 0.06f), S(0f, 0.18f, 0f, 0.035f) }, Often = 0.6f });
            Add(Kind.Pan, new Junk { Name = "frying pan", Mass = 2f, Balls = new[] { S(0.02f, 0f, 0f, 0.035f), S(0.11f, 0f, 0f, 0.035f), S(-0.07f, 0f, 0f, 0.035f), S(0.02f, 0f, 0.09f, 0.035f), S(0.02f, 0f, -0.09f, 0.035f), S(-0.16f, 0.01f, 0f, 0.02f), S(-0.27f, 0.02f, 0f, 0.02f) }, Often = 0.6f, Bounce = 0.25f, Rough = 0.45f, Held = new Vector3(0f, 90f, 60f) });
            Add(Kind.Paper, new Junk { Name = "newspaper", Mass = 0.6f, Balls = new[] { S(0.09f, 0f, 0f, 0.045f), S(0f, 0f, 0f, 0.045f), S(-0.09f, 0f, 0f, 0.045f) }, Often = 1.4f, Settle = 6f });
            Add(Kind.Crate, new Junk { Name = "crate", Mass = 6f, Balls = Boxy(0.24f, 0.17f, 0.19f, 0.05f), Often = 1f, Settle = 6f, TwoHands = true });
            Add(Kind.Toilet, new Junk { Name = "toilet", Mass = 16f, Balls = new[] { S(0f, -0.20f, 0.02f, 0.10f), S(0f, -0.21f, -0.10f, 0.09f), S(0.06f, 0f, 0.12f, 0.12f), S(-0.06f, 0f, 0.12f, 0.12f), S(0f, 0f, 0.02f, 0.14f), S(0.12f, 0.2f, -0.19f, 0.085f), S(-0.12f, 0.2f, -0.19f, 0.085f), S(0f, 0.12f, -0.19f, 0.09f) }, Often = 0.35f, Settle = 6f, TwoHands = true });
            Add(Kind.Ball, new Junk { Name = "football", Mass = 0.8f, Balls = new[] { S(0f, 0f, 0f, 0.115f) }, Often = 0.6f, Bounce = 0.65f, Settle = 0.7f, Rough = 0.5f });
            Add(Kind.Keyboard, new Junk { Name = "keyboard", Mass = 1f, Balls = new[] { S(0.18f, 0f, 0.045f, 0.022f), S(-0.18f, 0f, 0.045f, 0.022f), S(0.18f, 0f, -0.045f, 0.022f), S(-0.18f, 0f, -0.045f, 0.022f), S(0f, 0f, 0f, 0.022f), S(0.09f, 0f, 0f, 0.022f), S(-0.09f, 0f, 0f, 0.022f) }, Often = 0.8f, Settle = 6f, Held = new Vector3(0f, 90f, 60f) });
            Add(Kind.Cushion, new Junk { Name = "cushion", Mass = 1f, Balls = new[] { S(0f, 0f, 0f, 0.085f), S(0.12f, 0f, 0.12f, 0.045f), S(-0.12f, 0f, 0.12f, 0.045f), S(0.12f, 0f, -0.12f, 0.045f), S(-0.12f, 0f, -0.12f, 0.045f) }, Often = 0.8f, Settle = 9f, Rough = 0.85f });
        }
    }
}
