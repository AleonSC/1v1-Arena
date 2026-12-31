using System.Collections.Generic;
using UnityEngine;

namespace ZombieFilming
{
    /// <summary>One zombie of the horde. Built and posed as Zombie.cs does it, but from the time alone, so that any moment can be drawn by itself.</summary>
    sealed class Dead
    {
        const float Hip = 0.95f, Thigh = 0.47f, Shin = 0.475f;
        static readonly Color[] Shirts = { new Color(0.4f, 0.34f, 0.5f), new Color(0.52f, 0.24f, 0.2f), new Color(0.27f, 0.4f, 0.3f), new Color(0.6f, 0.56f, 0.46f), new Color(0.24f, 0.32f, 0.45f), new Color(0.3f, 0.29f, 0.29f) };
        static readonly Color[] Trousers = { new Color(0.22f, 0.26f, 0.36f), new Color(0.3f, 0.26f, 0.2f), new Color(0.2f, 0.2f, 0.21f), new Color(0.33f, 0.33f, 0.28f) };

        public readonly int Kind, Id; // 0 walker, 1 runner, 2 brute
        public readonly float Size;
        readonly int look;
        readonly Color flesh, shirt, trousers;
        readonly float seed, wide, phase, limp, lean, tilt, blood;
        readonly float[] armPitch = new float[2], armYaw = new float[2], elbow = new float[2];

        public Dead(int id, int kind)
        {
            Id = id; Kind = kind;
            float R(int k, float a, float b) => Stage.Luck(id, k, a, b);
            int P(int k, int n) => (int)(Stage.Luck(id, k) * n);
            Size = kind == 2 ? 1.35f : kind == 1 ? 0.95f : R(1, 0.96f, 1.06f);
            int skin = P(2, ZombieModels.Skins), outfit = kind == 0 ? P(3, ZombieModels.Outfits) : 0;
            look = ZombieModels.Variant(kind, skin, outfit);
            Color Vary(Color c, float by, int k) => Make.Shade(c, 1f + R(k, -by, by));
            flesh = Vary(ZombieModels.SkinTones[skin], 0.12f, 4); shirt = Vary(Shirts[P(5, Shirts.Length)], 0.2f, 6); trousers = Vary(Trousers[P(7, Trousers.Length)], 0.2f, 8);
            if (outfit == 1) shirt = trousers = Vary(new Color(0.2f, 0.2f, 0.23f), 0.35f, 9);
            if (outfit == 5) shirt = Vary(new Color(0.55f, 0.64f, 0.62f), 0.1f, 9);
            seed = R(10, 0f, 1f); wide = Size * (kind == 0 ? R(11, 0.94f, 1.1f) : 1f); blood = R(12, 0.1f, 0.6f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                armPitch[i] = kind == 1 ? R(13 + i, -34f, -8f) : kind == 2 ? R(13 + i, 6f, 22f) : R(13 + i, -30f, 10f);
                armYaw[i] = side * (kind == 0 ? R(15 + i, -10f, 6f) : R(15 + i, 4f, 16f));
                elbow[i] = kind == 1 ? R(17 + i, -60f, -30f) : R(17 + i, -32f, 4f);
            }
            phase = R(19, 0f, 6.283f);
            limp = kind == 0 ? R(20, 0f, 0.75f) : 0f;
            lean = kind == 1 ? 16f : kind == 2 ? -4f : R(21, -6f, 9f);
            tilt = R(22, -22f, 22f);
        }

        static readonly Quaternion[] thighs = new Quaternion[2], shins = new Quaternion[2], arms = new Quaternion[2], hands = new Quaternion[2]; // of whoever is being drawn
        static float Pace(float speed) => Mathf.Clamp01(speed / 1.2f);
        float Swing(float speed) => Mathf.Lerp(20f, Kind == 1 ? 52f : 42f, Mathf.Clamp01((speed / Size - 1.5f) / 6f)) * Pace(speed);
        /// <summary>How much further through its steps it gets in a second.</summary>
        public float Rate(float speed) => Mathf.Lerp(1.2f, Mathf.Min(speed * Mathf.PI / (2f * (Thigh + Shin) * Size * Mathf.Sin(Mathf.Max(Swing(speed), 12f) * Mathf.Deg2Rad)), 17f), Pace(speed));

        /// <summary>steps: Rate, added up since it set off. reach: 0 arms hang, 1 grasping ahead. claw: slashing at whoever is there. leap: thrown forward, off its feet.</summary>
        public void Draw(Stage s, Vector3 at, float yaw, float t, float steps, float speed, float reach, float claw = 0f, float leap = 0f)
        {
            float pace = Pace(speed), swing = Swing(speed), p0 = phase + steps, sway = Mathf.Sin(p0), down = 0f;
            for (int i = 0; i < 2; i++)
            {
                float p = p0 + i * Mathf.PI, lame = i == 0 ? limp : 0f;
                float thigh = -Mathf.Sin(p) * swing * (1f - lame * 0.5f) - 5f, knee = 9f + Mathf.Max(0f, Mathf.Cos(p)) * (18f + swing * 1.15f) * pace * (1f - lame);
                thigh = Mathf.Lerp(thigh, i == 0 ? 38f : 8f, leap); knee = Mathf.Lerp(knee, 30f, leap);
                thighs[i] = Quaternion.Euler(thigh, (i == 0 ? -1f : 1f) * (6f + lame * 16f), 0);
                shins[i] = Quaternion.Euler(knee, 0, 0);
                down = Mathf.Max(down, Thigh * Mathf.Cos(thigh * Mathf.Deg2Rad) + Shin * Mathf.Cos((thigh + knee) * Mathf.Deg2Rad));

                float idle = Mathf.Sin(p0 * 0.5f + i * 2.4f) * 9f, hang = Kind == 1 ? 34f : 52f;
                float pitch = Mathf.Lerp(hang + Mathf.Sin(p) * swing * 0.5f, armPitch[i] + idle, reach);
                float beat = Mathf.Sin(t * 9f + phase + (Kind == 2 ? 0f : i * Mathf.PI));
                pitch = Mathf.Lerp(pitch, -38f + beat * 48f, claw);
                arms[i] = Quaternion.Euler(pitch, armYaw[i] * (1f - claw) + (i == 0 ? 7f : -7f) * reach, 0);
                hands[i] = Quaternion.Euler(Mathf.Lerp(elbow[i] * (0.35f + 0.65f * reach) - idle, -20f - beat * 24f, claw), 0, 0);
            }

            var root = Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one);
            var rig = root * Matrix4x4.TRS(new Vector3(0, -(Hip - down) * Size * (1f - leap), 0), Quaternion.Euler(leap * 34f, 0, sway * (2f + limp * 5f) * pace), new Vector3(wide, Size, wide));
            Matrix4x4 On(Matrix4x4 parent, Vector3 pos, Quaternion turn, float size = 1f) => parent * Matrix4x4.TRS(pos, turn, Vector3.one * size);
            var torso = On(rig, new Vector3(0, Hip, 0), Quaternion.Euler(18f + lean * pace + Mathf.Sin(p0 * 2f) * 2.5f * pace + claw * (6f + 8f * Mathf.Sin(t * 9f + phase)), -sway * 9f * pace, -sway * 6f));
            var head = On(torso, new Vector3(0, 0.95f, 0.05f), Quaternion.Euler(-16f - lean * 0.8f * pace - leap * 30f, sway * 6f, tilt + Mathf.Sin(p0 * 0.5f) * 7f), Kind == 2 ? 0.95f : 0.88f);
            s.Put(Stage.Of(Shape.ZombieTorso, look), torso, shirt, seed, blood);
            s.Put(Stage.Of(Shape.ZombieHead, look), head, flesh, seed, blood);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, hip = Kind == 2 ? 0.155f : Kind == 1 ? 0.095f : 0.115f, shoulder = Kind == 2 ? 0.4f : Kind == 1 ? 0.18f : 0.215f;
                var thigh = On(rig, new Vector3(side * hip, Hip, 0), thighs[i]);
                s.Put(Stage.Of(Shape.ZombieThigh, look), thigh, trousers, seed, blood);
                s.Put(Stage.Of(Shape.ZombieShin, look), On(thigh, new Vector3(0, -Thigh, 0), shins[i]), trousers, seed, blood);
                var arm = On(torso, new Vector3(side * shoulder, Kind == 2 ? 0.66f : 0.6f, 0), arms[i]);
                s.Put(Stage.Of(Shape.ZombieArm, look), arm, shirt, seed, blood);
                s.Put(Stage.Of(Shape.ZombieHand, look), On(arm, new Vector3(0, 0, 0.31f), hands[i]), shirt, seed, blood);
            }
            // The eyes, so that they are still seen from where they'd be smaller than a pixel. They look ahead: from behind there is nothing.
            var eye = Kind == 1 ? new Color(1f, 0.5f, 0.08f) : Kind == 2 ? new Color(1f, 0.16f, 0.04f) : new Color(1f, 0.07f, 0.03f);
            for (int side = -1; side <= 1; side += 2) Eyes.Add((head.MultiplyPoint3x4(new Vector3(side * 0.068f, 0.02f, 0.19f)), head.MultiplyVector(Vector3.forward).normalized, eye));
        }

        /// <summary>Where every eye is, which way it looks, and its colour.</summary>
        public static readonly List<(Vector3 at, Vector3 way, Color c)> Eyes = new List<(Vector3, Vector3, Color)>();
    }
}
