using UnityEngine;

namespace Cursed
{
    /// <summary>One of the players as the other one sees them: in evening dress, behind a camcorder. Stands at the origin and looks along z.</summary>
    public sealed class Visitor : Rig
    {
        const int Hips = 0, Chest = 1, Neck = 2, Head = 3, Tail = 4, UpperL = 5, ForeL = 6, PalmL = 7, UpperR = PalmL + HandBones, ForeR = UpperR + 1, PalmR = UpperR + 2, Legs = PalmR + HandBones, Cam = Legs + 6;
        const float HipHeight = 0.95f, Upper = 0.29f, Fore = 0.26f, Thigh = 0.445f, Shin = 0.435f;
        static readonly Vector3 Shoulder = new Vector3(0.172f, 0.462f, -0.012f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(float r, float g, float b) => new Color(r, g, b);

        public Visitor(Color coat, int who) : base(Cam + 1)
        {
            var c = Shape;
            Color skin = Hands.Skin, hair = who == 0 ? C(0.10f, 0.065f, 0.045f) : C(0.26f, 0.15f, 0.08f), dark = C(0.07f, 0.07f, 0.085f);
            Rest[Hips] = Rest[Tail] = Pose.Turn(V(0f, HipHeight, 0f), 0f);
            Rest[Chest] = Pose.Turn(V(0f, HipHeight + 0.14f, 0f), 0f);
            Rest[Neck] = Pose.Turn(V(0f, HipHeight + 0.55f, -0.01f), 0f);
            Rest[Head] = Pose.Turn(V(0f, HipHeight + 0.62f, 0f), 0f);

            // The coat: shoulders, a waist, and tails that swing.
            float Y(float y) => HipHeight + y;
            c.Place = Pose.None;
            c.Hang = p => p.y > Y(0.14f) ? new Weight(Hips, Chest, (p.y - Y(0.10f)) / 0.16f) : p.y > Y(0f) ? new Weight(Hips) : new Weight(Hips, Tail, (Y(0f) - p.y) / 0.25f);
            c.Use(Stuff.Cloth, coat, 0f, 0.05f);
            c.Skin(48, 30, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Cos(a), z = Mathf.Sin(a), y = Mathf.Lerp(-0.42f, 0.56f, v);
                float wide = Curve(y, -0.42f, 0.205f, -0.1f, 0.185f, 0.12f, 0.158f, 0.32f, 0.190f, 0.44f, 0.198f, 0.51f, 0.13f, 0.56f, 0.062f);
                float deep = Curve(y, -0.42f, 0.165f, -0.1f, 0.142f, 0.12f, 0.115f, 0.32f, 0.132f, 0.44f, 0.115f, 0.51f, 0.09f, 0.56f, 0.062f);
                // Cut away in front below the waist.
                float front = Mathf.Clamp01(z * 1.4f), rise = y < 0f ? front * front * 0.36f : 0f;
                float fold = y < 0.05f ? 0.012f * Mathf.Sin(a * 7f + 1f) * Mathf.Clamp01((0.05f - y) * 4f) : 0.004f * Mathf.Sin(y * 40f + a * 3f);
                // It's open in front.
                float gap = z > 0f && y < 0.54f ? 0.022f * Mathf.Clamp01(2.4f - Mathf.Abs(x * wide) / 0.042f) : 0f;
                return V(x * (wide + fold), Y(Mathf.Max(y, -0.42f + rise)), z * (deep + fold) - 0.012f - gap);
            }, null, 1f, 1f, both: true);
            // A shirt front, a waistcoat, lapels, buttons and a bow tie.
            c.Hang = p => new Weight(Hips, Chest, (p.y - Y(0.10f)) / 0.16f);
            c.Use(Stuff.Cloth, C(0.80f, 0.78f, 0.73f), 0f, 0.1f);
            c.Skin(10, 14, false, (u, v) => { float y = Mathf.Lerp(0.26f, 0.545f, v), w = Mathf.Lerp(0.012f, 0.062f, Mathf.Sin(Mathf.Min(1f, v * 1.15f) * Mathf.PI * 0.62f)), x = (0.5f - u) * 2f * w; return V(x, Y(y), Front(y) + 0.006f - x * x * 2.2f); });
            c.Use(Stuff.Cloth, dark, 0f, 0f);
            c.Skin(12, 12, false, (u, v) => { float y = Mathf.Lerp(-0.07f, 0.29f, v), w = Mathf.Lerp(0.075f, 0.045f, v), x = (0.5f - u) * 2f * w; return V(x, Y(y - (1f - v) * 0.05f * (1f - Mathf.Abs(u - 0.5f) * 2f)), Front(y) + 0.005f - x * x * 2.2f); });
            for (int k = -1; k <= 1; k += 2)
            {
                c.Use(Stuff.Cloth, C(coat.r * 0.55f, coat.g * 0.55f, coat.b * 0.55f), 0f, 0f);
                c.Skin(5, 14, false, (u, v) =>
                {
                    float y = Mathf.Lerp(0.14f, 0.545f, v), inner = Mathf.Lerp(0.035f, 0.058f, v), w = 0.055f * Mathf.Sin(Mathf.Pow(v, 0.8f) * Mathf.PI * 0.9f) + 0.006f, x = k * (inner + (k > 0 ? 1f - u : u) * w);
                    return V(x, Y(y), Front(y) + 0.012f - x * x * 2.4f);
                }, null, 1f, 1f, both: true);
                c.Use(Stuff.Metal, C(0.75f, 0.58f, 0.30f), 0.65f);
                for (int n = 0; n < 2; n++) c.Ball(V(k * 0.085f, Y(0.09f - n * 0.07f), Front(0.05f) - 0.007f), V(0.008f, 0.008f, 0.005f), 8, 5);
                c.Use(Stuff.Cloth, dark, 0f, 0f);
                c.Skin(8, 6, true, (u, v) => { float a = u * Mathf.PI * 2f, w = Mathf.Lerp(0.006f, 0.02f, v); return V(k * v * 0.045f, Y(0.535f) + Mathf.Cos(a) * w, Front(0.53f) + 0.022f + k * Mathf.Sin(a) * 0.007f); });
            }

            // Neck and head.
            c.Hang = p => new Weight(Neck, Head, (p.y - Y(0.57f)) / 0.07f);
            c.Use(Stuff.Skin, skin, 0.3f);
            c.Lathe(V(0f, Y(0.52f), -0.008f), 16, 0.058f, 0f, 0.052f, 0.04f, 0.050f, 0.09f, 0.056f, 0.13f);
            c.Use(Stuff.Cloth, C(0.80f, 0.78f, 0.73f), 0f, 0.1f);
            c.Hang = _ => new Weight(Neck);
            c.Lathe(V(0f, Y(0.525f), -0.008f), 18, 0.066f, 0f, 0.062f, 0.035f, 0.060f, 0.038f, 0.056f, 0.03f);
            c.Hang = _ => new Weight(Head);
            c.Place = Rest[Head];
            Face(c, skin, hair, who);
            Clear(c);

            for (int side = -1; side <= 1; side += 2)
            {
                // Arms hang, palms inwards.
                int upper = side < 0 ? UpperL : UpperR, fore = upper + 1, palm = upper + 2;
                Rest[upper] = Pose.Along(Rest[Chest].Out(V(Shoulder.x * side, Shoulder.y - 0.14f, Shoulder.z)), Vector3.down, V(side, 0f, 0f));
                Rest[fore] = Rest[upper].On(V(0f, 0f, Upper));
                Rest[palm] = Rest[fore].On(V(0f, 0f, Fore));
                Hand(palm, side, skin);
                Hands.Sleeve(c, Rest[fore], fore, palm, side, coat, Fore);
                c.Place = Rest[upper];
                c.Hang = Chain(Rest[upper], new[] { Upper }, new[] { upper, fore }, 0.05f);
                c.Use(Stuff.Cloth, coat, 0f, 0.05f);
                c.Tube(new[] { V(0f, -0.012f, -0.035f), V(0f, 0f, -0.01f), V(0f, 0f, 0.05f), V(0f, 0f, 0.15f), V(0f, 0f, 0.25f), V(0f, 0f, Upper), V(0f, 0f, Upper + 0.05f), V(0f, 0f, Upper + 0.12f) }, new[] { 0.026f, 0.056f, 0.063f, 0.058f, 0.053f, 0.054f, 0.054f, 0.051f }, 16, 0.95f);

                // Legs.
                int thigh = Legs + (side < 0 ? 0 : 3), shin = thigh + 1, foot = thigh + 2;
                Rest[thigh] = Pose.Along(V(side * 0.088f, HipHeight - 0.02f, 0f), Vector3.down, Vector3.forward);
                Rest[shin] = Rest[thigh].On(V(0f, 0f, Thigh));
                Rest[foot] = Pose.Turn(Rest[shin].Out(V(0f, 0f, Shin)), 0f);
                c.Place = Rest[thigh];
                c.Hang = Chain(Rest[thigh], new[] { Thigh, Thigh + Shin }, new[] { thigh, shin, foot }, 0.05f);
                c.Use(Stuff.Cloth, dark, 0f, 0f);
                c.Tube(new[] { V(0f, 0f, -0.06f), V(0f, 0f, 0.04f), V(0f, 0f, 0.2f), V(0f, 0f, 0.38f), V(0f, 0f, Thigh), V(0f, 0f, Thigh + 0.06f), V(0f, 0f, Thigh + 0.2f), V(0f, 0f, Thigh + 0.36f), V(0f, 0f, Thigh + Shin - 0.015f) }, new[] { 0.09f, 0.094f, 0.083f, 0.068f, 0.064f, 0.061f, 0.062f, 0.056f, 0.058f }, 16);
                c.Place = Rest[foot];
                c.Hang = _ => new Weight(foot);
                c.Use(Stuff.Plain, C(0.035f, 0.03f, 0.03f), 0.8f);
                c.Skin(20, 14, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, z = Mathf.Lerp(-0.075f, 0.185f, v), round = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(v * 2f - 1f), 5f)));
                    float w = Mathf.Lerp(0.034f, 0.047f, Mathf.SmoothStep(0f, 1f, v * 1.4f)) * round, h = Mathf.Lerp(0.085f, 0.030f, Mathf.SmoothStep(0f, 1f, v * 1.25f)) * round;
                    return V(-Mathf.Cos(a) * w, Mathf.Max(-0.065f, -0.045f + Mathf.Sin(a) * h), z);
                });
            }
            c.Place = Pose.None;
            c.Hang = _ => new Weight(Cam);
            Camcorder(c, who);
            c.Hang = null;
        }

        /// <summary>How far forward the chest is at a height.</summary>
        static float Front(float y) => Curve(y, -0.42f, 0.165f, -0.1f, 0.142f, 0.12f, 0.115f, 0.32f, 0.132f, 0.44f, 0.115f, 0.51f, 0.09f, 0.56f, 0.062f) - 0.012f;

        /// <summary>A smooth line through pairs of x and y.</summary>
        internal static float Curve(float x, params float[] line)
        {
            int n = line.Length / 2;
            if (x <= line[0]) return line[1];
            for (int i = 1; i < n; i++)
                if (x < line[i * 2]) return Mathf.SmoothStep(line[i * 2 - 1], line[i * 2 + 1], (x - line[i * 2 - 2]) / (line[i * 2] - line[i * 2 - 2]));
            return line[n * 2 - 1];
        }

        /// <summary>The curse on a face or a neck starts further along than on a hand.</summary>
        static void Clear(Carpenter c)
        {
            for (int i = 0; i < c.Points.Count; i++) { var p = c.Paint[i]; if (Mathf.Abs(p.z - (float)Stuff.Skin) > 0.1f) continue; p.x = 0.75f + p.x * 0.2f; c.Paint[i] = p; }
        }

        /// <summary>A frightened one. The head's bone is where it sits on the neck.</summary>
        static void Face(Carpenter c, Color skin, Color hair, int who)
        {
            const float up = 0.10f; // the middle of the head
            float Bump(float x, float y, float cx, float cy, float w, float h) => Mathf.Exp(-(Mathf.Pow((x - cx) / w, 2f) + Mathf.Pow((y - cy) / h, 2f)));
            c.Use(Stuff.Skin, skin, 0.32f);
            Vector3 At(float u, float v)
            {
                float a = v * Mathf.PI, b = u * Mathf.PI * 2f, x = Mathf.Sin(a) * Mathf.Cos(b), y = -Mathf.Cos(a), z = Mathf.Sin(a) * Mathf.Sin(b);
                float low = Mathf.Clamp01(-y);
                var p = V(x * (0.073f - 0.024f * low * low), y * (y < 0f ? 0.118f : 0.112f), z * (z > 0f ? 0.089f : 0.096f) - 0.004f + 0.012f * low);
                if (z < 0f) return p;
                float ax = Mathf.Abs(p.x), f = Mathf.Clamp01(z * 3f);
                p.z += f * (0.024f * Bump(p.x, p.y, 0f, -0.018f, 0.0105f, 0.015f) + 0.012f * Bump(p.x, p.y, 0f, 0.008f, 0.008f, 0.026f) // nose
                    - 0.013f * Bump(ax, p.y, 0.030f, 0.014f, 0.016f, 0.0125f) + 0.005f * Bump(ax, p.y, 0.028f, 0.036f, 0.022f, 0.008f) + 0.004f * Bump(ax, p.y, 0.040f, -0.018f, 0.016f, 0.016f) // eyes, brows, cheeks
                    - 0.012f * Bump(p.x, p.y, 0f, -0.062f, 0.013f, 0.0085f) + 0.005f * (Bump(p.x, p.y, 0f, -0.049f, 0.018f, 0.005f) + Bump(p.x, p.y, 0f, -0.076f, 0.016f, 0.006f)) + 0.007f * Bump(p.x, p.y, 0f, -0.099f, 0.017f, 0.012f)); // mouth, lips, chin
                return p;
            }
            c.Place = c.Place.On(V(0f, up, 0.012f));
            c.Skin(44, 40, true, At, (u, v) =>
            {
                var p = At(u, v);
                var k = skin;
                if (p.z > 0.02f)
                {
                    float ax = Mathf.Abs(p.x);
                    k = Color.Lerp(k, C(0.62f, 0.33f, 0.28f), 0.7f * Mathf.Max(Bump(p.x, p.y, 0f, -0.049f, 0.019f, 0.005f), Bump(p.x, p.y, 0f, -0.076f, 0.017f, 0.0055f)));
                    k = Color.Lerp(k, C(0.06f, 0.02f, 0.02f), Mathf.Clamp01(2.2f * Bump(p.x, p.y, 0f, -0.0625f, 0.0125f, 0.0075f) - 0.5f));
                    k = Color.Lerp(k, C(0.45f, 0.29f, 0.24f), 0.6f * Bump(ax, p.y, 0.030f, 0.010f, 0.017f, 0.014f));
                    k = Color.Lerp(k, hair, Mathf.Clamp01(2f * Bump(ax, p.y, 0.030f, 0.041f + (0.030f - ax) * 0.35f, 0.015f, 0.0035f) - 0.4f));
                }
                k.a = 0.32f;
                return k;
            });
            for (int s = -1; s <= 1; s += 2)
            {
                c.Use(Stuff.Plain, C(0.86f, 0.84f, 0.80f), 0.9f); c.Ball(V(s * 0.030f, 0.014f, 0.0635f), V(0.0128f, 0.0108f, 0.0115f), 14, 10);
                c.Use(Stuff.Plain, who == 0 ? C(0.10f, 0.16f, 0.2f) : C(0.12f, 0.08f, 0.04f), 0.95f); c.Ball(V(s * 0.0298f, 0.014f, 0.0722f), V(0.0053f, 0.0053f, 0.0033f), 10, 7);
                c.Use(Stuff.Skin, skin, 0.3f); c.Skin(10, 8, true, (u, v) => { float a = -u * Mathf.PI * 2f * s, r = Mathf.Sin(v * Mathf.PI) * 0.6f + 0.4f * Mathf.Sin(Mathf.Min(1f, v * 2f) * Mathf.PI / 2f); return V(s * (0.070f + 0.012f * v), 0.002f + Mathf.Cos(a) * 0.026f * r, -0.006f + Mathf.Sin(a) * 0.014f * r); });
            }
            // Hair: combed back, and standing on end a little.
            c.Use(Stuff.Hair, hair, 0.4f);
            c.Skin(40, 16, true, (u, v) =>
            {
                float b = u * Mathf.PI * 2f, x = Mathf.Cos(b), z = Mathf.Sin(b), start = z > 0.1f ? Mathf.Lerp(0.55f, 0.74f, Mathf.Clamp01((z - 0.1f) * 1.6f)) : Mathf.Lerp(0.55f, 0.24f, Mathf.Clamp01((0.1f - z) * 1.4f));
                float w = Mathf.Lerp(start, 0.999f, v), a = w * Mathf.PI, wave = 1.075f + 0.035f * Mathf.Sin(b * 9f + v * 5f) * (1f - v) + 0.02f * Mathf.Sin(b * 23f + v * 11f);
                wave -= 0.07f * Mathf.Clamp01(1f - v * 9f);
                return V(Mathf.Sin(a) * x * 0.075f * wave, -Mathf.Cos(a) * 0.114f * wave + 0.004f, Mathf.Sin(a) * z * (z > 0f ? 0.091f : 0.099f) * wave - 0.004f);
            }, null, 0.4f, 0.3f);
            for (int i = 0; i < 46; i++)
            {
                float o = Carpenter.Odd(i, who + 1f), b = i * 2.4f, tilt = 0.15f + 0.95f * Carpenter.Odd(i, who + 5f);
                Vector3 n = V(Mathf.Sin(tilt) * Mathf.Cos(b), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Sin(b)), root = V(n.x * 0.075f, n.y * 0.112f, n.z * 0.093f - 0.004f), way = (n + V(0f, 0.2f, -0.9f)).normalized;
                c.Bend(new[] { root, root + (n * 0.5f + way).normalized * 0.022f, root + n * 0.008f + way * (0.034f + 0.022f * o) }, new[] { 0.007f, 0.006f, 0.0006f }, 5, 3, 0.5f, n);
            }
        }

        // ---------------------------------------------------------------- moving

        /// <summary>What moves a visitor. Directions are as they see them: x right, y (or z) ahead.</summary>
        public struct Mood
        {
            /// <summary>Seconds, how far they've walked (in steps), degrees up or down.</summary>
            public float Time, Steps, Pitch;
            /// <summary>Metres a second.</summary>
            public Vector2 Going;
            /// <summary>0 to 1: cursed, their hand raised, lunging, flinching, pushing at a door, and dead.</summary>
            public float Cursed, Held, Lunge, Shock, Push, Dead;
        }

        public void Set(in Mood m)
        {
            float speed = m.Going.magnitude, run = Mathf.Clamp01(speed / 4.8f), t = m.Time, f = m.Steps * Mathf.PI, bounce = Mathf.Abs(Mathf.Sin(f)) * 0.045f * run;
            var way = speed > 0.1f ? m.Going / speed : Vector2.up;
            float lean = 9f * run * way.y + 16f * m.Lunge + 8f * m.Push - 12f * m.Shock, tilt = -5f * run * way.x + 2f * Mathf.Sin(f);
            float down = 0.03f + 0.035f * run - bounce + 0.10f * m.Lunge + 0.06f * m.Shock + 0.55f * m.Dead;
            Now[Hips] = Pose.Turn(V(0f, HipHeight - down, -0.03f * m.Lunge - 0.1f * m.Dead), lean * 0.5f - 25f * m.Dead, 5f * run * Mathf.Sin(f), tilt * 0.5f);
            Now[Chest] = Now[Hips].On(V(0f, 0.14f, 0f), lean * 0.6f + m.Pitch * 0.25f + 1.5f * Mathf.Sin(t * 1.6f), -9f * run * Mathf.Sin(f) + 14f * m.Lunge, tilt * 0.5f);
            Now[Neck] = Now[Chest].On(V(0f, 0.41f, -0.01f), m.Pitch * 0.2f - lean * 0.5f);
            Now[Head] = Now[Neck].On(V(0f, 0.07f, 0.01f), m.Pitch * 0.45f - lean * 0.5f - 18f * m.Shock + 30f * m.Dead, 4f * run * Mathf.Sin(f) + 5f * Mathf.Sin(t * 0.9f) * (1f - run), 3f * Mathf.Sin(t * 0.7f) + 25f * m.Dead);
            Now[Tail] = Now[Hips].On(Vector3.zero, 10f * run * way.y + 5f * run * Mathf.Sin(f * 2f + 1f), 0f, -6f * run * way.x + 5f * run * Mathf.Sin(f));

            for (int side = -1; side <= 1; side += 2)
            {
                int thigh = Legs + (side < 0 ? 0 : 3);
                float p = f + (side < 0 ? 0f : Mathf.PI), swing = Mathf.Cos(p), lift = Mathf.Max(0f, -Mathf.Sin(p));
                Vector2 off = way * (swing * 0.36f * run);
                var at = V(side * 0.095f + off.x, 0.066f + lift * 0.15f * run, off.y - 0.05f * run + 0.02f * side);
                at += V(0f, 0f, side > 0 ? 0.26f : -0.2f) * m.Lunge;
                Pose a, b;
                Vector3 end;
                Bend(Now[Hips].Out(V(side * 0.088f, -0.02f, 0f)), at, Thigh, Shin, V(side * 0.15f, 0f, 1f), Now[Hips].Z, out a, out b, out end);
                Now[thigh] = a; Now[thigh + 1] = b;
                Now[thigh + 2] = Pose.Turn(end, (lift * 48f - Mathf.Max(0f, swing) * 14f) * run, side * 9f);
            }

            // Left: the camera, held up to the eye. Right: swings, unless it wants something.
            Now[Cam] = Now[Head].On(V(-0.030f, -0.015f, 0.215f), 4f * m.Shock);
            Now[Cam].At = Vector3.Lerp(Now[Cam].At, V(-0.24f, 0.55f, 0.24f), m.Dead);
            Now[PalmL] = Grip(Now[Cam].At, V(0.75f, 0f, 1f), Now[Cam].Y);
            Arm(UpperL, -1, Now[PalmL].At, V(-0.7f, -1f, -0.4f), V(-1f, 0.3f, 0f));
            Fingers(PalmL, -1, k => k == 0 ? 44f : 78f + k * 2f);

            float raise = Mathf.Max(m.Cursed * (0.35f + 0.65f * m.Held), Mathf.Max(m.Lunge, m.Push));
            var chest = Now[Chest];
            Vector3 swung = V(0.25f, 0.98f + 0.10f * run, 0.06f + 0.30f * run * Mathf.Sin(f)), wants = V(0.13f, 1.34f, 0.42f + 0.16f * m.Lunge) + chest.Z * 0.05f + V(Mathf.Sin(t * 2.3f), Mathf.Sin(t * 1.7f), 0f) * 0.012f;
            var to = Vector3.Lerp(Vector3.Lerp(swung, wants, raise), V(0.16f, 1.50f, 0.27f), m.Shock);
            Arm(UpperR, 1, to, V(0.6f, -1f, -0.5f), V(1f, 0.4f, 0f));
            Now[PalmR] = Pose.Along(Now[ForeR].Out(V(0f, 0f, Fore)), Vector3.Lerp(Now[ForeR].Z, V(-0.1f, 0.35f, 1f), raise), Vector3.Lerp(Now[ForeR].Y, V(0.2f, 1f, -0.3f), raise));
            Fingers(PalmR, 1, k => Mathf.Lerp(k == 0 ? 22f : 38f, k == 0 ? 6f : 16f, raise), 1f, 1f + raise);
        }

        /// <summary>Where the lamp on their camera is.</summary>
        public Vector3 Lamp => Now[Cam].Out(CamcorderLamp);

        void Arm(int upper, int side, Vector3 to, Vector3 pole, Vector3 back)
        {
            Pose a, b;
            Vector3 end;
            Bend(Now[Chest].Out(V(Shoulder.x * side, Shoulder.y - 0.14f, Shoulder.z)), to, Upper, Fore, pole, back, out a, out b, out end);
            Now[upper] = a; Now[upper + 1] = b;
        }
    }
}
