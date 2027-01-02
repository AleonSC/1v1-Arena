using System;
using System.Collections.Generic;
using UnityEngine;
using Ring = ModelBuilder.Ring;

namespace ZombieFilming
{
    /// <summary>
    /// One of the two players: the game's own body and rifle, but with arms that bend. In the game the upper arms are part of the
    /// chest and the forearms part of the gloves, both fixed to where a gun is that's being aimed.
    /// </summary>
    sealed class Survivor
    {
        const float Hip = 0.95f, Knee = 0.46f, Shin = 0.49f, Upper = 0.32f, Fore = 0.33f;

        public struct Pose
        {
            public Vector3 At; public float Yaw, Phase, Run; // Run: 0 standing, 1 sprinting. Phase: where in a stride
            public float Lean, Twist, Dip;                   // the chest: forward, to the right; the whole of them down
            public float LookYaw, LookPitch, LookRoll;       // the head, against the way they stand. Pitch: down
            public float Ready, Aim;                         // the rifle: 0 0 across the chest, 1 0 held low, 1 1 at the shoulder
            public float AimPitch, AimYaw;
            public float Rack;                               // 0 to 1: how far through cocking it
            public float Jolt;                               // the rifle is shoved back
            public bool Dark;                                // their head torch is off
        }

        readonly Quaternion[] thighs = new Quaternion[2], shins = new Quaternion[2];
        readonly int who;
        readonly Color cloth, bright;
        static int torso = -1, upper, fore, grip, support, fist, rifle, bolt, port;

        public Survivor(int who) { this.who = who; bright = Make.PlayerColors[who]; cloth = Make.Shade(bright, 0.75f); if (torso < 0) Models(); }

        // ---------------------------------------------------------------- models

        static Mesh Without(Mesh m, Func<int, bool> gone)
        {
            var all = m.triangles; var left = new List<int>(all.Length);
            for (int i = 0; i < all.Length; i += 3) if (!(gone(all[i]) && gone(all[i + 1]) && gone(all[i + 2]))) for (int k = 0; k < 3; k++) left.Add(all[i + k]);
            return Stage.Part(m, m.name, left);
        }

        static void Models()
        {
            // The chest without its upper arms, but with the shoulders: SurvivorModels.Torso begins with the jacket (142 corners), and then per side a shoulder (63), an arm (38) and an elbow (56).
            torso = Stage.Keep(() => Without(ModelShop.MeshFor(Shape.SurvivorTorso, 0), i => i >= 205 && i < 299 || i >= 362 && i < 456));
            // The rifle without its bolt, which has to move.
            rifle = Stage.Keep(() => { var gun = ModelShop.MeshFor(Shape.Rifle, 0); var at = gun.vertices; return Without(gun, i => { var p = at[i]; return p.x > 0.0285f && Mathf.Abs(p.y - 0.044f) < 0.0095f && Mathf.Abs(p.z + 0.02f) < 0.0095f || p.x > 0.0285f && p.x < 0.0335f && Mathf.Abs(p.y - 0.025f) < 0.0104f && Mathf.Abs(p.z - 0.03f) < 0.028f; }); });

            var s = new ModelBuilder(5);
            s.Paint(new Color(0.46f, 0.46f, 0.47f), Grit.Metal).Box(new Vector3(0.0315f, 0.025f, 0.03f), new Vector3(0.005f, 0.021f, 0.058f), 0.001f);
            s.Rod(new Vector3(0.03f, 0.044f, -0.02f), new Vector3(0.062f, 0.044f, -0.02f), 0.0062f, 0.0062f, 8).Ball(new Vector3(0.066f, 0.044f, -0.02f), new Vector3(0.011f, 0.0105f, 0.0105f), 10, 7);
            bolt = Stage.Keep(s, "Bolt");
            s = new ModelBuilder(6);
            s.Paint(new Color(0.01f, 0.01f, 0.01f), Grit.Plain).Box(new Vector3(0.0305f, 0.025f, 0.035f), new Vector3(0.003f, 0.024f, 0.075f), 0.0005f);
            s.Paint(new Color(0.85f, 0.6f, 0.22f), Grit.Metal).Rod(new Vector3(0.0318f, 0.024f, 0.012f), new Vector3(0.0318f, 0.024f, 0.045f), 0.0055f, 0.005f, 7).Rod(new Vector3(0.0318f, 0.024f, 0.045f), new Vector3(0.0318f, 0.025f, 0.058f), 0.0038f, 0.0015f, 7);
            port = Stage.Keep(s, "Port");

            var glove = new Color(0.12f, 0.11f, 0.1f);
            // An arm along +Y from the shoulder, and one from the wrist to the elbow. As the sleeves in SurvivorModels.
            s = new ModelBuilder(1);
            s.Paint(Color.white, Grit.Cloth, 0f, 1f);
            var rings = new Ring[9]; for (int i = 0; i < 9; i++) { float k = i / 8f; rings[i] = new Ring(k * Upper, Mathf.Lerp(0.079f, 0.062f, k) + (i % 2 == 0 ? 0.003f : -0.002f)); }
            s.Tube(11, rings).Ball(new Vector3(0, Upper, 0), Vector3.one * 0.064f, 10, 7).Rough(0.006f, 10f);
            s.Paint(new Color(0.085f, 0.085f, 0.09f), Grit.Plain).Ball(new Vector3(0, Upper + 0.005f, -0.03f), new Vector3(0.05f, 0.062f, 0.045f), 9, 6);
            upper = Stage.Keep(s, "Upper arm");
            s = new ModelBuilder(2);
            s.Paint(glove, Grit.Cloth).Tube(10, new[] { new Ring(-0.02f, 0.029f), new Ring(0.05f, 0.036f) });
            s.Paint(Make.Shade(glove, 0.6f), Grit.Plain).Tube(10, new[] { new Ring(0.036f, 0.038f), new Ring(0.052f, 0.039f) });
            s.Paint(Color.white * 0.85f, Grit.Cloth, 0f, 1f);
            rings = new Ring[9]; for (int i = 0; i < 9; i++) { float k = i / 8f; rings[i] = new Ring(Mathf.Lerp(0.05f, Fore, k), Mathf.Lerp(0.042f, 0.06f, k) + (i % 2 == 0 ? 0.0035f : -0.002f)); }
            s.Tube(11, rings);
            fore = Stage.Keep(s, "Forearm");

            // The hands, as SurvivorModels.Gloves has them, one at a time.
            s = new ModelBuilder(3);
            s.Paint(glove, Grit.Cloth).Ball(new Vector3(0.012f, -0.105f, -0.105f), new Vector3(0.037f, 0.05f, 0.04f), 10, 7);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.075f - i * 0.022f, z = -0.068f - i * 0.0065f;
                if (i == 0) { s.Rod(new Vector3(0.032f, y, z - 0.02f), new Vector3(0.03f, y + 0.004f, z + 0.03f), 0.0115f, 0.0105f, 6).Rod(new Vector3(0.03f, y + 0.004f, z + 0.03f), new Vector3(0.008f, y - 0.002f, z + 0.062f), 0.0105f, 0.0085f, 6); continue; }
                s.Rod(new Vector3(0.034f, y, z - 0.03f), new Vector3(0.027f, y, z + 0.016f), 0.0125f, 0.0115f, 6).Rod(new Vector3(0.027f, y, z + 0.016f), new Vector3(-0.022f, y - 0.002f, z + 0.018f), 0.0115f, 0.0095f, 6);
            }
            s.Rod(new Vector3(0.0f, -0.068f, -0.128f), new Vector3(-0.026f, -0.058f, -0.075f), 0.014f, 0.0105f, 6);
            s.Paint(Make.Shade(glove, 1.7f), Grit.Plain).Ball(new Vector3(0.042f, -0.098f, -0.1f), new Vector3(0.01f, 0.03f, 0.022f), 7, 5);
            grip = Stage.Keep(s, "Hand on the grip");
            s = new ModelBuilder(4);
            s.Paint(glove, Grit.Cloth).Ball(new Vector3(-0.014f, -0.03f, 0.275f), new Vector3(0.036f, 0.026f, 0.05f), 10, 7);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.238f + i * 0.0235f;
                s.Rod(new Vector3(0.0f, -0.03f, z), new Vector3(0.038f, -0.012f, z + 0.006f), 0.0125f, 0.0115f, 6).Rod(new Vector3(0.038f, -0.012f, z + 0.006f), new Vector3(0.036f, 0.024f, z + 0.01f), 0.0115f, 0.009f, 6);
            }
            s.Rod(new Vector3(-0.034f, -0.024f, 0.25f), new Vector3(-0.044f, 0.004f, 0.285f), 0.014f, 0.0125f, 6).Rod(new Vector3(-0.044f, 0.004f, 0.285f), new Vector3(-0.037f, 0.026f, 0.32f), 0.0125f, 0.01f, 6);
            s.Paint(Make.Shade(glove, 1.7f), Grit.Plain).Ball(new Vector3(-0.036f, -0.036f, 0.262f), new Vector3(0.016f, 0.016f, 0.032f), 7, 5);
            support = Stage.Keep(s, "Hand under the barrel");
            // The right hand, hooked over the bolt: two fingers in front of it, the thumb below, the back of the hand to the right. Origin: the bolt's knob.
            s = new ModelBuilder(7);
            s.Paint(glove, Grit.Cloth).Ball(new Vector3(0.046f, -0.022f, -0.045f), new Vector3(0.027f, 0.044f, 0.042f), 11, 8);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.016f - i * 0.0215f, near = i < 2 ? 0f : -0.006f;
                Vector3 a = new Vector3(0.056f, y, -0.018f), b = new Vector3(0.05f, y + 0.002f, 0.017f + near), c = new Vector3(0.012f + i * 0.004f, y, 0.019f + near), d = new Vector3(0.008f + i * 0.004f, y, -0.004f + near);
                s.Rod(a, b, 0.0125f, 0.0118f, 7).Ball(b, Vector3.one * 0.012f, 7, 5).Rod(b, c, 0.0116f, 0.0105f, 7).Ball(c, Vector3.one * 0.0106f, 7, 5);
                if (i > 1) s.Rod(c, d, 0.0104f, 0.009f, 7);
            }
            s.Rod(new Vector3(0.04f, -0.03f, -0.055f), new Vector3(0.016f, -0.016f, -0.028f), 0.0145f, 0.0125f, 7).Rod(new Vector3(0.016f, -0.016f, -0.028f), new Vector3(0.004f, 0.0f, -0.015f), 0.0125f, 0.01f, 7);
            s.Paint(Make.Shade(glove, 1.7f), Grit.Plain).Ball(new Vector3(0.07f, -0.016f, -0.034f), new Vector3(0.01f, 0.034f, 0.024f), 8, 6);
            fist = Stage.Keep(s, "Hand on the bolt");
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>Where the head torch is and which way it shines, and the rifle: for lights and cameras.</summary>
        public Matrix4x4 Head, Gun;
        public Vector3 Torch => Head.MultiplyPoint3x4(new Vector3(0, 0.09f, 0.2f));
        public Vector3 Ahead => Head.MultiplyVector(Vector3.forward).normalized;

        static Matrix4x4 On(Matrix4x4 parent, Vector3 pos, Quaternion turn) => parent * Matrix4x4.TRS(pos, turn, Vector3.one);
        static float Ease(float a, float b, float x) => Stage.Step(a, b, x);

        public void Draw(Stage s, Pose p)
        {
            // Legs, as SurvivorBody.Walk has them, but wider when sprinting; standing still they're braced.
            float reach = 0f;
            for (int i = 0; i < 2; i++)
            {
                float a = p.Phase + i * Mathf.PI;
                float thigh = Mathf.Lerp(i == 0 ? -22f - p.Dip * 90f : 12f - p.Dip * 60f, -Mathf.Sin(a) * 44f - 10f, p.Run), knee = Mathf.Lerp(i == 0 ? 20f + p.Dip * 170f : 14f + p.Dip * 170f, 14f + Mathf.Max(0f, Mathf.Cos(a)) * 78f, p.Run);
                thighs[i] = Quaternion.Euler(0, Mathf.Lerp(i == 0 ? -10f : 16f, 0f, p.Run), 0) * Quaternion.Euler(thigh, 0, 0);
                shins[i] = Quaternion.Euler(knee, 0, 0);
                reach = Mathf.Max(reach, Knee * Mathf.Cos(thigh * Mathf.Deg2Rad) + Shin * Mathf.Cos((thigh + knee) * Mathf.Deg2Rad));
            }
            float drop = reach - Knee - Shin + 0.05f * Mathf.Abs(Mathf.Sin(p.Phase)) * p.Run;
            var root = Matrix4x4.TRS(p.At, Quaternion.Euler(0, p.Yaw, 0), Vector3.one);
            for (int i = 0; i < 2; i++)
            {
                var thigh = On(root, new Vector3(i == 0 ? -0.105f : 0.105f, Hip + drop, 0), thighs[i]);
                s.Put(Stage.Of(Shape.SurvivorThigh), thigh);
                s.Put(Stage.Of(Shape.SurvivorShin), On(thigh, new Vector3(0, -Knee, 0), shins[i]));
            }
            float roll = Mathf.Sin(p.Phase) * 5f * p.Run;
            var chest = On(root, new Vector3(0, Hip + drop, 0), Quaternion.Euler(p.Lean + p.Run * 13f, p.Twist + Mathf.Sin(p.Phase) * 13f * p.Run, roll));
            s.Put(torso, chest, cloth);

            // The head looks where it wants, not where the chest leans.
            var neck = chest.MultiplyPoint3x4(new Vector3(0, 0.62f, 0));
            var sight = Quaternion.Euler(0, p.Yaw, 0) * Quaternion.Euler(p.LookPitch + Mathf.Sin(p.Phase * 2f) * 2.2f * p.Run, p.LookYaw, p.LookRoll + roll * 0.4f);
            Head = Matrix4x4.TRS(neck + sight * new Vector3(0, 0.15f, 0.02f), sight, Vector3.one);
            s.Put(Stage.Of(Shape.SurvivorHead), Head, cloth);
            if (!p.Dark) s.Cards.Add(new Stage.Card { Mode = 1, At = Head.MultiplyPoint3x4(new Vector3(0, 0.09f, 0.17f)), Wide = 0.3f, High = 0.3f, Colour = new Color(0.8f, 0.88f, 1f, 0.9f), Soft = 0.05f });

            // Where the rifle is: in the space of the chest when carried, straight at what they aim for when raised.
            var level = Quaternion.Euler(0, p.Yaw + p.AimYaw, 0) * Quaternion.Euler(-p.AimPitch, 0, 0);
            Quaternion body = Quaternion.Euler(0, p.Yaw, 0) * Quaternion.Euler(p.Lean + p.Run * 13f, p.Twist + Mathf.Sin(p.Phase) * 13f * p.Run, roll);
            float shake = p.Run * Mathf.Sin(p.Phase * 2f + 0.6f);
            Vector3 at = chest.MultiplyPoint3x4(new Vector3(0.05f + 0.03f * p.Run * Mathf.Sin(p.Phase), 0.27f + shake * 0.022f, 0.29f));
            Quaternion turn = body * Quaternion.LookRotation(new Vector3(-0.72f, 0.5f + shake * 0.05f, 0.42f), new Vector3(0.25f, 0.8f, 0.5f));
            Vector3 low = chest.MultiplyPoint3x4(new Vector3(0.1f, 0.33f, 0.36f)); var lowTurn = level * Quaternion.Euler(30f, -14f, 0f);
            var shoulder = chest.MultiplyPoint3x4(new Vector3(0.15f, 0.555f, 0.06f)); Vector3 high = shoulder + level * new Vector3(0f, 0f, 0.4f);
            at = Vector3.Lerp(Vector3.Lerp(at, low, p.Ready), high, p.Aim); turn = Quaternion.Slerp(Quaternion.Slerp(turn, lowTurn, p.Ready), level, p.Aim);

            // Cocking it: the hand goes to the bolt, pulls it back, lets go.
            float u = p.Rack, busy = Ease(0.02f, 0.2f, u) * (1f - Ease(0.72f, 0.98f, u)), pull = Ease(0.24f, 0.46f, u), snap = Mathf.Clamp01((u - 0.56f) / 0.035f);
            float open = u < 0.56f ? pull : 1f - snap, kick = pull * (1f - snap) * 0.4f - (u > 0.56f ? Mathf.Exp(-(u - 0.56f) * 26f) * Mathf.Sin((u - 0.56f) * 70f) : 0f);
            turn *= Quaternion.Euler(-4f * kick - p.Jolt * 5f, 2.5f * kick, -22f * busy); at += turn * new Vector3(0f, 0f, -0.018f * kick - p.Jolt * 0.05f);
            Gun = Matrix4x4.TRS(at, turn, Vector3.one);
            s.Put(rifle, Gun, bright); s.Put(Stage.Of(Shape.Magazine), On(Gun, new Vector3(0, -0.15f, 0.1f), Quaternion.identity), bright);
            s.Put(port, Gun); s.Put(bolt, On(Gun, new Vector3(0, 0, -0.085f * open), Quaternion.identity));

            var knob = new Vector3(0.066f, 0.044f, -0.02f); Vector3 rest = new Vector3(0.012f, -0.105f, -0.105f);
            bool off = u > 0.04f && u < 0.95f;
            float go = Ease(0.02f, 0.2f, u), back = Ease(0.7f, 0.97f, u), pulled = u < 0.56f ? pull : 1f + 0.45f * Ease(0.56f, 0.68f, u);
            Vector3 hold = Vector3.Lerp(rest + new Vector3(0.05f, 0.02f, 0.01f), knob, go) + new Vector3(0, 0.02f * Mathf.Sin(go * Mathf.PI), -0.085f * pulled * (go > 0.5f ? 1f : 0f));
            hold = Vector3.Lerp(hold, rest + new Vector3(0.04f, 0.02f, 0f), back);
            Vector3 rightWrist = off ? hold + new Vector3(0.05f, -0.036f, -0.085f) : new Vector3(0.016f, -0.125f, -0.135f), leftWrist = new Vector3(-0.024f, -0.05f, 0.212f);
            if (off) s.Put(fist, On(Gun, hold, Quaternion.Euler(0, 0, 0))); else s.Put(grip, Gun);
            s.Put(support, On(Gun, new Vector3(0, 0, -0.02f), Quaternion.identity));

            void Arm(Vector3 from, Vector3 wrist, Vector3 elbowTo)
            {
                var d = wrist - from; float far = d.magnitude, all = Upper + Fore - 0.004f, stretch = Mathf.Max(1f, far / all), a = Upper * stretch, b = Fore * stretch;
                float along = (a * a - b * b + far * far) / (2f * far), out_ = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
                var way = d / far; var side = (elbowTo - way * Vector3.Dot(elbowTo, way)).normalized;
                var elbow = from + way * along + side * out_;
                Quaternion Along(Vector3 y) => Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(y, -side), y).normalized, y.normalized);
                s.Put(upper, Matrix4x4.TRS(from, Along(elbow - from), new Vector3(1f, stretch, 1f)), cloth);
                s.Put(fore, Matrix4x4.TRS(wrist, Along(elbow - wrist), new Vector3(1f, stretch, 1f)), cloth);
            }
            Arm(chest.MultiplyPoint3x4(new Vector3(0.215f, 0.5f, 0f)), Gun.MultiplyPoint3x4(rightWrist), body * new Vector3(0.75f, -1f, -0.35f));
            Arm(chest.MultiplyPoint3x4(new Vector3(-0.215f, 0.5f, 0f)), Gun.MultiplyPoint3x4(leftWrist), body * new Vector3(-0.55f, -1f, 0.1f));
        }

        /// <summary>The light on their helmet, and what comes back off the ground of it.</summary>
        public void Light(Stage s, float power = 1f, bool shadow = true)
        {
            var way = Ahead;
            s.Lamps.Add(new Stage.Lamp { At = Torch, Way = way, Colour = new Color(0.86f, 0.93f, 1f), Power = 34f * power, Reach = 46f, Wide = 50f, Core = 0.12f, Air = 1f, Shadow = shadow, Near = 0.62f });
            var spill = Torch + new Vector3(way.x, 0f, way.z).normalized * 2.4f; spill.y = 0.35f;
            s.Lamps.Add(new Stage.Lamp { At = spill, Wide = 0f, Colour = new Color(0.8f, 0.88f, 1f), Power = 0.55f * power, Reach = 5f });
        }
    }
}
