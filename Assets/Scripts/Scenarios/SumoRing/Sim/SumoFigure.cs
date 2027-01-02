using UnityEngine;

namespace Sumo.Sim
{
    /// <summary>
    /// How somebody holds themselves, in their own way round: x to their right, y up, z ahead, from the spot between their feet.
    /// Turns are in degrees: over, round, sideways. Of two, the left one is first.
    /// </summary>
    public struct Posture
    {
        public Vector3 Hips, HipTurn, SpineTurn, ChestTurn, HeadTurn;
        public Vector3 HandL, HandR, ElbowL, ElbowR;
        /// <summary>Which way the fingers point, and the back of the hand.</summary>
        public Vector3 FingersL, FingersR, BackL, BackR;
        public Vector3 FootL, FootR;
        /// <summary>How far a foot is tipped (toes down) and turned out.</summary>
        public Vector2 SoleL, SoleR;

        public static Posture Lerp(in Posture a, in Posture b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Posture
            {
                Hips = Vector3.Lerp(a.Hips, b.Hips, t), HipTurn = Vector3.Lerp(a.HipTurn, b.HipTurn, t), SpineTurn = Vector3.Lerp(a.SpineTurn, b.SpineTurn, t),
                ChestTurn = Vector3.Lerp(a.ChestTurn, b.ChestTurn, t), HeadTurn = Vector3.Lerp(a.HeadTurn, b.HeadTurn, t),
                HandL = Vector3.Lerp(a.HandL, b.HandL, t), HandR = Vector3.Lerp(a.HandR, b.HandR, t), ElbowL = Vector3.Lerp(a.ElbowL, b.ElbowL, t), ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, t),
                FingersL = Vector3.Lerp(a.FingersL, b.FingersL, t), FingersR = Vector3.Lerp(a.FingersR, b.FingersR, t), BackL = Vector3.Lerp(a.BackL, b.BackL, t), BackR = Vector3.Lerp(a.BackR, b.BackR, t),
                FootL = Vector3.Lerp(a.FootL, b.FootL, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t), SoleL = Vector2.Lerp(a.SoleL, b.SoleL, t), SoleR = Vector2.Lerp(a.SoleR, b.SoleR, t),
            };
        }

        /// <summary>Both hands at once: for the right one, and the left one is its mirror image.</summary>
        public void Hands(Vector3 at, Vector3 elbow, Vector3 fingers, Vector3 back)
        {
            HandR = at; ElbowR = elbow; FingersR = fingers; BackR = back;
            HandL = Flip(at); ElbowL = Flip(elbow); FingersL = Flip(fingers); BackL = Flip(back);
        }

        public static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }

    /// <summary>
    /// One of the wrestlers as the shader wants them: twenty bones as numbers. There are no animations: every pose is worked out from
    /// what the ball they stand for is up to. A little is remembered from one picture to the next, so that one pose melts into another.
    /// </summary>
    public sealed class SumoFigure
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, CalfL = 12, FootL = 13, ThighR = 14, CalfR = 15, FootR = 16, Strings = 17, Knot = 18, Belly = 19, Bones = 20;
        public const float Ankle = 0.085f, Water = -5.9f;
        /// <summary>So much larger than they were made: when two of them bump into each other, it is their bellies that meet.</summary>
        const float Large = 1.18f;

        /// <summary>The joints of the models as they were made, facing +z. Art/SumoRing/base.py has the same.</summary>
        public static readonly Vector3[] Rest =
        {
            new Vector3(0f, 0.60f, 0f), new Vector3(0f, 0.74f, 0f), new Vector3(0f, 0.95f, -0.005f), new Vector3(0f, 1.21f, -0.015f), new Vector3(0f, 1.27f, -0.005f),
            new Vector3(-0.36f, 1.09f, -0.01f), new Vector3(-0.5438f, 0.9062f, -0.01f), new Vector3(-0.7135f, 0.7365f, -0.01f),
            new Vector3(0.36f, 1.09f, -0.01f), new Vector3(0.5438f, 0.9062f, -0.01f), new Vector3(0.7135f, 0.7365f, -0.01f),
            new Vector3(-0.20f, 0.58f, 0f), new Vector3(-0.21f, 0.33f, 0.01f), new Vector3(-0.22f, 0.085f, -0.015f),
            new Vector3(0.20f, 0.58f, 0f), new Vector3(0.21f, 0.33f, 0.01f), new Vector3(0.22f, 0.085f, -0.015f),
            new Vector3(0f, 0.60f, 0.37f), new Vector3(0f, 1.66f, -0.10f), new Vector3(0f, 0.80f, 0.17f),
        };

        /// <summary>In their own way round, before they are turned, stretched and put in their place.</summary>
        public readonly Vector3[] At = new Vector3[Bones];
        public readonly Quaternion[] Turn = new Quaternion[Bones];
        /// <summary>Three rows for each bone: how they turn, and where to.</summary>
        public readonly Vector4[] Rows = new Vector4[Bones * 3];
        /// <summary>1 while the face is screwed up.</summary>
        public float Strain { get; private set; }
        /// <summary>Where the middle of the head is in the world, and the spot the feet are on.</summary>
        public Vector3 Skull { get; private set; }
        public Vector3 Feet { get; private set; }
        /// <summary>1 when a foot has just come down hard, in a stamp.</summary>
        public bool Stamped { get; private set; }

        readonly int who;
        float stride, run, dash, plant, hold, thrown, brink, air, ready, won, lost, push, yank, bent, clock, falling, floating, hurt, flip;
        Vector3 belly, bellySpeed, strings, stringsWas, knot, knotSpeed, lastAt, lastSpeed;
        bool there, up;

        public SumoFigure(int who) { this.who = who; }

        static float Ease(float from, float to, float speed, float dt) => Mathf.Lerp(from, to, 1f - Mathf.Exp(-speed * dt));
        static float Smooth(float v) { v = Mathf.Clamp01(v); return v * v * (3f - 2f * v); }
        static float Bell(float v, float middle, float half) => Smooth(1f - Mathf.Abs(v - middle) / half);

        /// <summary>If it was them who was hit, they pull a face for a moment.</summary>
        public void Happen(Moment e)
        {
            bool blow = e.Kind == Happening.Hit && e.Hard > 4f || e.Kind == Happening.Beat || e.Kind == Happening.Shove;
            if (blow && (e.Who != who || e.Kind == Happening.Hit && e.Hard > 15f)) hurt = 0.5f;
        }

        public void Set(SumoState s, float dt)
        {
            Ball b = s.Balls[who], other = s.Balls[1 - who];
            clock += dt;
            hurt = Mathf.Max(0f, hurt - dt);
            Vector3 flat = new Vector3(b.Speed.x, 0f, b.Speed.z), ahead = Quaternion.Euler(0f, b.Yaw, 0f) * Vector3.forward;
            float fast = flat.magnitude, ground = -0.12f * b.Grow;
            bool playing = s.Stage == Stage.Playing, off = b.Feet.y < ground, holding = s.Hold.On && playing;

            // What they are up to, and how much of it there is to see yet
            bool dashing = b.Dash > 0f && !holding, flung = !dashing && !holding && !b.Planted && !off && fast > 8.2f && playing;
            float edge = s.Radius - new Vector2(b.At.x, b.At.z).magnitude;
            dash = Ease(dash, dashing ? 1f : 0f, dashing ? 26f : 9f, dt);
            plant = Ease(plant, b.Planted ? 1f : 0f, 20f, dt);
            hold = Ease(hold, holding ? 1f : 0f, holding ? 20f : 12f, dt);
            thrown = Ease(thrown, flung ? 1f : 0f, flung ? 22f : 6f, dt);
            brink = Ease(brink, !off && playing && !b.Planted && !holding && !dashing && edge < 0.75f ? Mathf.InverseLerp(0.75f, 0.15f, edge) : 0f, 8f, dt);
            run = Ease(run, off || b.Planted || holding ? 0f : Mathf.Clamp01(fast / 4.5f), 14f, dt);
            ready = Ease(ready, s.Stage == Stage.Counting && s.Since > 1.15f ? 1f : 0f, 7f, dt);
            bool over = s.Stage == Stage.Over;
            won = Ease(won, over && s.Winner == who && !off && s.Since > 0.35f ? 1f : 0f, 6f, dt);
            lost = Ease(lost, over && s.Winner != who && !off && s.Since > 0.35f ? 1f : 0f, 6f, dt);
            int did = holding && s.Hold.Showing ? s.Hold.Did[who] : -1;
            float lead = who == 0 ? s.Hold.Lead : -s.Hold.Lead;
            push = Ease(push, did == 1 ? 1f : 0f, 12f, dt); yank = Ease(yank, did == 2 ? 1f : 0f, 12f, dt);
            bent = Ease(bent, holding ? s.Hold.Showing && s.Hold.Won == 1 - who ? 1f : Mathf.Clamp01(-lead) * 0.6f : 0f, 10f, dt);
            Strain = hurt > 0f || hold > 0.5f || thrown > 0.4f || off && b.Feet.y > Water ? 1f : 0f;

            falling = off ? falling + dt : 0f;
            air = Ease(air, off ? 1f : 0f, 12f, dt);
            // Flung back, they still face whoever did it
            flip = Mathf.MoveTowards(flip, flung && Vector3.Dot(flat, ahead) > 0f && Vector3.Dot(flat, other.At - b.At) < 0f ? 1f : 0f, dt * (flung ? 14f : 5f));
            stride += fast * dt * 2.9f / Mathf.Max(0.5f, b.Grow);

            Posture p = Stand(clock + who * 1.7f);
            p = Posture.Lerp(p, Run(stride, run), run);
            if (brink > 0.01f) p = Posture.Lerp(p, Teeter(clock), brink * (1f - 0.5f * run));
            if (dash > 0.01f) p = Posture.Lerp(p, Charge(stride), dash);
            if (thrown > 0.01f) p = Posture.Lerp(p, Flung(clock), thrown);
            if (plant > 0.01f) p = Posture.Lerp(p, Squat(clock), plant);
            if (hold > 0.01f) p = Posture.Lerp(p, Lock(clock, push, yank, bent, lead), hold);
            if (s.Stage == Stage.Counting) p = Posture.Lerp(Posture.Lerp(p, Salt(s.Since), Bell(s.Since, 0.6f, 0.75f)), Crouch(clock), ready);
            else if (ready > 0.01f) p = Posture.Lerp(p, Crouch(clock), ready);
            Stamped = false;
            if (won > 0.01f) p = Posture.Lerp(p, Shiko(s.Since - 0.5f, dt), won);
            if (lost > 0.01f) p = Posture.Lerp(p, Beaten(clock), lost);
            if (air > 0.01f) p = Posture.Lerp(p, Tumble(clock), air);
            Build(p, 9f * dash + 9f * hold);

            // Into the world: turned, stretched, and on their feet, or head over heels
            float yaw = Mathf.LerpAngle(b.Yaw + 180f * Smooth(flip), 180f, 0.8f * won); // a winner turns to whoever looks
            float squash = b.Squash + 0.05f * run * Mathf.Sin(stride * 2f), grow = b.Grow * Large;
            var feet = b.Feet;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f), over2 = Quaternion.identity;
            var middle = new Vector3(0f, 0.75f, 0f);
            if (falling > 0f)
            {
                Vector3 way = fast > 0.3f ? flat / fast : ahead, side = Quaternion.Inverse(turn) * Vector3.Cross(Vector3.up, way);
                over2 = Quaternion.AngleAxis(Mathf.Min(falling * falling * 210f + falling * 60f, 230f), side);
                if (b.At.y < Water - 0.4f)
                {
                    // Up again after a moment, to the neck, and not amused
                    floating += dt;
                    over2 = Quaternion.Euler(-8f + 5f * Mathf.Sin(clock * 2.1f), 0f, 5f * Mathf.Sin(clock * 1.6f));
                    feet = new Vector3(lastAt.x, Water - 1.12f * grow - 1.4f * (1f - Smooth((floating - 0.55f) * 2.2f)) + 0.05f * Mathf.Sin(clock * 2.6f), lastAt.z);
                }
                else { floating = 0f; lastAt = b.At; }
            }
            else floating = 0f;
            Feet = feet;
            Wobble(b, turn, dt);
            var stretch = new Vector3(1f + squash, 1f - squash, 1f + squash) * grow;
            Quaternion whole = turn * over2;
            Vector3 X = whole * new Vector3(stretch.x, 0f, 0f), Y = whole * new Vector3(0f, stretch.y, 0f), Z = whole * new Vector3(0f, 0f, stretch.z), o = feet + turn * (middle - over2 * middle) * grow;
            Vector3 Into(Vector3 v) => X * v.x + Y * v.y + Z * v.z;
            for (int k = 0; k < Bones; k++)
            {
                Vector3 x = Into(Turn[k] * Vector3.right), y = Into(Turn[k] * Vector3.up), z = Into(Turn[k] * Vector3.forward), at = o + Into(At[k] - Turn[k] * Rest[k]);
                Rows[k * 3] = new Vector4(x.x, y.x, z.x, at.x);
                Rows[k * 3 + 1] = new Vector4(x.y, y.y, z.y, at.y);
                Rows[k * 3 + 2] = new Vector4(x.z, y.z, z.z, at.z);
            }
            Skull = o + Into(At[Head] + Turn[Head] * new Vector3(0f, 0.20f, 0.03f));
        }

        // ---------------------------------------------------------------- the poses

        static readonly Vector3 openFingers = new Vector3(-0.15f, 0.5f, 0.85f), openBack = new Vector3(0.25f, 0.8f, -0.5f), wide = new Vector3(1f, 0.1f, -0.5f);

        static Posture Stand(float t)
        {
            float breath = Mathf.Sin(t * 2.3f), sway = Mathf.Sin(t * 1.15f);
            var p = new Posture
            {
                Hips = new Vector3(0.025f * sway, -0.075f + 0.008f * breath, -0.05f), HipTurn = new Vector3(12f, 0f, -2f * sway), SpineTurn = new Vector3(4f, 0f, 1.5f * sway), ChestTurn = new Vector3(3f - 2f * breath, 0f, sway), HeadTurn = new Vector3(-14f + breath, 0f, 0f),
                FootL = new Vector3(-0.31f, 0f, 0.05f), FootR = new Vector3(0.31f, 0f, 0.05f), SoleL = new Vector2(0f, 24f), SoleR = new Vector2(0f, 24f),
            };
            p.Hands(new Vector3(0.45f, 0.72f + 0.012f * breath, 0.40f), wide, openFingers, openBack);
            return p;
        }

        static Posture Run(float phase, float much)
        {
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            var p = new Posture
            {
                Hips = new Vector3(0.05f * s, -0.06f + 0.045f * Mathf.Abs(c), -0.02f), HipTurn = new Vector3(15f, 9f * c, -7f * s), SpineTurn = new Vector3(6f, -6f * c, 5f * s), ChestTurn = new Vector3(4f, -8f * c, 4f * s), HeadTurn = new Vector3(-19f, 5f * c, 2f * s),
                FootL = new Vector3(-0.27f, 0.13f * Mathf.Max(0f, s), 0.25f * c), FootR = new Vector3(0.27f, 0.13f * Mathf.Max(0f, -s), -0.25f * c),
                SoleL = new Vector2(20f * Mathf.Max(0f, s) - 8f * Mathf.Max(0f, c), 14f), SoleR = new Vector2(20f * Mathf.Max(0f, -s) - 8f * Mathf.Max(0f, -c), 14f),
            };
            p.Hands(new Vector3(0.44f, 0.80f, 0.42f), wide, openFingers, openBack);
            p.HandL += new Vector3(0f, -0.05f * c, -0.13f * c); p.HandR += new Vector3(0f, 0.05f * c, 0.13f * c);
            return p;
        }

        /// <summary>Head down, both palms out in front.</summary>
        static Posture Charge(float phase)
        {
            float c = Mathf.Cos(phase * 1.6f), s = Mathf.Sin(phase * 1.6f);
            var p = new Posture
            {
                Hips = new Vector3(0f, -0.09f, 0.02f), HipTurn = new Vector3(40f, 0f, 0f), SpineTurn = new Vector3(8f, 0f, 0f), ChestTurn = new Vector3(4f, 0f, 0f), HeadTurn = new Vector3(-34f, 0f, 0f),
                FootL = new Vector3(-0.24f, 0.10f * Mathf.Max(0f, s), -0.16f + 0.26f * c), FootR = new Vector3(0.24f, 0.10f * Mathf.Max(0f, -s), -0.16f - 0.26f * c), SoleL = new Vector2(24f, 8f), SoleR = new Vector2(24f, 8f),
            };
            p.Hands(new Vector3(0.21f, 0.86f, 0.92f), new Vector3(1f, -0.3f, -0.1f), new Vector3(0.12f, 1f, 0.15f), new Vector3(0f, 0.1f, -1f));
            return p;
        }

        /// <summary>Deep down with the arms open: come here.</summary>
        static Posture Squat(float t)
        {
            float breath = Mathf.Sin(t * 5f);
            var p = new Posture
            {
                Hips = new Vector3(0f, -0.185f + 0.006f * breath, -0.06f), HipTurn = new Vector3(15f, 0f, 0f), SpineTurn = new Vector3(2f, 0f, 0f), ChestTurn = new Vector3(2f + breath, 0f, 0f), HeadTurn = new Vector3(-9f, 0f, 0f),
                FootL = new Vector3(-0.46f, 0f, 0.05f), FootR = new Vector3(0.46f, 0f, 0.05f), SoleL = new Vector2(0f, 48f), SoleR = new Vector2(0f, 48f),
            };
            p.Hands(new Vector3(0.62f, 0.66f, 0.42f), new Vector3(1f, 0f, -0.4f), new Vector3(0.1f, 0.35f, 1f), new Vector3(0.95f, 0.3f, -0.1f));
            return p;
        }

        /// <summary>Chest to chest, each with their head on the other's right shoulder and their hands on the other's belt.</summary>
        static Posture Lock(float t, float push, float yank, float bent, float lead)
        {
            float shake = Mathf.Sin(t * 37f) * 1.3f, heave = Mathf.Sin(t * 3.1f), drive = push * Mathf.Sin(t * 17f);
            float over = 19f + 9f * push - 17f * yank - 25f * bent + 6f * Mathf.Max(0f, lead);
            var p = new Posture
            {
                Hips = new Vector3(0.09f, -0.12f - 0.05f * yank + 0.03f * bent, -0.17f + 0.08f * push - 0.08f * yank), HipTurn = new Vector3(over + shake, -6f + 2f * heave, 5f), SpineTurn = new Vector3(3f, -4f, 4f + heave), ChestTurn = new Vector3(2f, -4f, 3f), HeadTurn = new Vector3(-over * 0.55f + 4f, -10f, -13f),
                FootL = new Vector3(-0.32f, 0.05f * Mathf.Max(0f, drive), 0.16f + 0.10f * drive - 0.12f * push), FootR = new Vector3(0.37f, 0.05f * Mathf.Max(0f, -drive), -0.30f - 0.10f * drive - 0.06f * push + 0.10f * bent), SoleL = new Vector2(4f, 22f), SoleR = new Vector2(12f + 10f * push, 34f),
            };
            p.Hands(new Vector3(0.47f, 0.73f + 0.06f * yank, 0.62f - 0.10f * yank), new Vector3(1f, 0.25f, -0.25f), new Vector3(-0.75f, -0.1f, 0.65f), new Vector3(0.65f, 0.2f, 0.7f));
            return p;
        }

        /// <summary>Hit, and sliding away backwards with the arms going round.</summary>
        static Posture Flung(float t)
        {
            float a = t * 17f;
            var p = new Posture
            {
                Hips = new Vector3(0f, -0.07f, 0.10f), HipTurn = new Vector3(-24f, 0f, 5f * Mathf.Sin(a * 0.5f)), SpineTurn = new Vector3(-6f, 0f, 0f), ChestTurn = new Vector3(-6f, 0f, 0f), HeadTurn = new Vector3(20f, 0f, 0f),
                FootL = new Vector3(-0.30f, 0.05f, 0.34f), FootR = new Vector3(0.30f, 0f, 0.20f), SoleL = new Vector2(-34f, 12f), SoleR = new Vector2(-26f, 12f),
            };
            Wave(ref p, a, 0.80f);
            return p;
        }

        /// <summary>Nearly over the edge.</summary>
        static Posture Teeter(float t)
        {
            float rock = Mathf.Sin(t * 5.3f);
            var p = new Posture
            {
                Hips = new Vector3(0f, -0.05f, -0.03f * rock), HipTurn = new Vector3(6f + 15f * rock, 0f, 4f * Mathf.Sin(t * 3.7f)), SpineTurn = new Vector3(4f, 0f, 0f), ChestTurn = new Vector3(2f, 0f, 0f), HeadTurn = new Vector3(-6f - 10f * rock, 0f, 0f),
                FootL = new Vector3(-0.24f, 0f, 0.05f), FootR = new Vector3(0.24f, 0.06f * Mathf.Max(0f, rock), 0.02f), SoleL = new Vector2(10f * rock, 14f), SoleR = new Vector2(10f * rock, 14f),
            };
            Wave(ref p, t * 12f, 0.95f);
            return p;
        }

        static void Wave(ref Posture p, float a, float high)
        {
            p.Hands(new Vector3(0.72f, high, 0.1f), new Vector3(0.4f, -0.2f, -1f), new Vector3(1f, 0.3f, 0f), new Vector3(0f, 0f, -1f));
            p.HandR += new Vector3(-0.08f * Mathf.Cos(a), 0.30f * Mathf.Sin(a), 0.26f * Mathf.Cos(a)); p.HandL += new Vector3(0.08f * Mathf.Sin(a), 0.30f * Mathf.Cos(a), 0.26f * Mathf.Sin(a));
        }

        /// <summary>A pinch of salt, thrown up into the ring before a bout.</summary>
        static Posture Salt(float t)
        {
            float up = Smooth((t - 0.30f) / 0.35f);
            var p = Stand(t);
            p.HipTurn = Vector3.Lerp(new Vector3(14f, 14f, 0f), new Vector3(2f, -12f, 0f), up); p.HeadTurn = Vector3.Lerp(new Vector3(0f, 0f, 0f), new Vector3(-20f, 6f, 0f), up); p.Hips.y = Mathf.Lerp(-0.10f, -0.01f, up);
            p.HandR = Vector3.Lerp(new Vector3(0.52f, 0.52f, -0.10f), new Vector3(0.40f, 1.42f, 0.42f), up); p.ElbowR = new Vector3(1f, 0f, -0.3f); p.FingersR = Vector3.Lerp(new Vector3(0f, -1f, 0.2f), new Vector3(0.1f, 1f, 0.4f), up); p.BackR = Vector3.Lerp(new Vector3(1f, 0f, -0.2f), new Vector3(0.2f, 0.4f, -1f), up);
            return p;
        }

        /// <summary>Fists on the clay, waiting for the word.</summary>
        static Posture Crouch(float t)
        {
            float breath = Mathf.Sin(t * 3f);
            var p = new Posture
            {
                Hips = new Vector3(0f, -0.20f, -0.16f), HipTurn = new Vector3(47f, 0f, 0f), SpineTurn = new Vector3(10f, 0f, 0f), ChestTurn = new Vector3(6f - breath, 0f, 0f), HeadTurn = new Vector3(-40f + breath, 0f, 0f),
                FootL = new Vector3(-0.38f, 0f, -0.06f), FootR = new Vector3(0.38f, 0f, -0.06f), SoleL = new Vector2(14f, 34f), SoleR = new Vector2(14f, 34f),
            };
            p.Hands(new Vector3(0.27f, 0.20f, 0.50f), new Vector3(1f, 0.1f, 0.2f), new Vector3(0f, -1f, 0.15f), new Vector3(0.2f, 0.1f, 1f));
            return p;
        }

        /// <summary>What a winner does: a leg up as high as it goes, and down with it, again and again.</summary>
        Posture Shiko(float t, float dt)
        {
            const float Beat = 1.5f;
            float u = Mathf.Repeat(Mathf.Max(0f, t), Beat * 2f), v = Mathf.Repeat(u, Beat), side = u < Beat ? 1f : -1f; // 1: the right leg
            float lift = t < 0f ? 0f : Smooth(v / 0.55f) * (1f - Smooth((v - 0.78f) / 0.14f)), down = t < 0f ? 0f : Bell(v, 0.98f, 0.18f);
            bool high = v > 0.5f && v < 0.9f;
            if (up && !high && dt > 0f) Stamped = true;
            up = high && t > 0f;
            var p = new Posture
            {
                Hips = new Vector3(-0.20f * lift * side, -0.13f + 0.13f * lift - 0.06f * down, 0f), HipTurn = new Vector3(9f, 0f, 33f * lift * side), SpineTurn = new Vector3(3f, 0f, 3f * lift * side), ChestTurn = new Vector3(0f, 0f, -4f * lift * side), HeadTurn = new Vector3(-8f, 0f, -20f * lift * side),
                FootL = new Vector3(-0.42f, 0f, 0.02f), FootR = new Vector3(0.42f, 0f, 0.02f), SoleL = new Vector2(0f, 40f), SoleR = new Vector2(0f, 40f),
            };
            var raised = new Vector3(0.63f, 0.68f, 0.06f) * lift;
            if (side > 0f) { p.FootR += raised; p.FootL.x += 0.16f * lift; } else { p.FootL += Posture.Flip(raised); p.FootR.x -= 0.16f * lift; }
            p.Hands(new Vector3(0.42f, 0.42f, 0.26f), new Vector3(1f, 0.2f, 0f), new Vector3(-0.2f, -0.6f, 0.7f), new Vector3(0.5f, 0.8f, 0.1f));
            p.HandL += new Vector3(-0.10f * lift, 0.14f * lift, 0f); p.HandR += new Vector3(0.10f * lift, 0.14f * lift, 0f);
            return p;
        }

        static Posture Beaten(float t)
        {
            var p = Stand(t * 0.7f);
            p.HipTurn.x = 26f; p.SpineTurn.x = 14f; p.ChestTurn.x = 10f; p.HeadTurn = new Vector3(16f, 6f * Mathf.Sin(t * 2f), 0f); p.Hips.y = -0.05f;
            p.Hands(new Vector3(0.40f, 0.36f, 0.42f), new Vector3(1f, 0f, -0.2f), new Vector3(0f, -1f, 0.3f), new Vector3(0.7f, 0f, 0.7f));
            return p;
        }

        static Posture Tumble(float t)
        {
            float a = t * 15f;
            var p = new Posture
            {
                Hips = new Vector3(0f, 0f, 0f), HipTurn = new Vector3(-8f, 0f, 0f), SpineTurn = new Vector3(-4f, 0f, 6f * Mathf.Sin(a * 0.6f)), ChestTurn = new Vector3(-4f, 0f, 0f), HeadTurn = new Vector3(8f, 10f * Mathf.Sin(a * 0.4f), 0f),
                FootL = new Vector3(-0.34f, 0.12f + 0.08f * Mathf.Sin(a), 0.22f * Mathf.Cos(a)), FootR = new Vector3(0.34f, 0.12f - 0.08f * Mathf.Sin(a), -0.22f * Mathf.Cos(a)), SoleL = new Vector2(26f, 10f), SoleR = new Vector2(26f, 10f),
            };
            Wave(ref p, a, 1.15f);
            return p;
        }

        // ---------------------------------------------------------------- the bones

        static Vector3 Link(int a, int b) => Rest[b] - Rest[a];

        void Build(in Posture p, float shrug)
        {
            At[Hips] = Rest[Hips] + p.Hips; Turn[Hips] = Quaternion.Euler(p.HipTurn);
            Chain(Hips, Spine, p.SpineTurn); Chain(Spine, Chest, p.ChestTurn); Chain(Chest, Neck, p.HeadTurn * 0.4f); Chain(Neck, Head, p.HeadTurn * 0.6f);
            Arm(ArmL, -1f, p.HandL, p.ElbowL, p.FingersL, p.BackL, shrug); Arm(ArmR, 1f, p.HandR, p.ElbowR, p.FingersR, p.BackR, shrug);
            Leg(ThighL, -1f, p.FootL, p.SoleL); Leg(ThighR, 1f, p.FootR, p.SoleR);
            At[Belly] = At[Spine] + Turn[Spine] * Link(Spine, Belly); Turn[Belly] = Turn[Spine];
            At[Strings] = At[Hips] + Turn[Hips] * Link(Hips, Strings); Turn[Strings] = Turn[Hips];
            At[Knot] = At[Head] + Turn[Head] * Link(Head, Knot); Turn[Knot] = Turn[Head];
        }

        void Chain(int from, int to, Vector3 turn) { At[to] = At[from] + Turn[from] * Link(from, to); Turn[to] = Turn[from] * Quaternion.Euler(turn); }

        /// <summary>Turns something that pointed along a, with its bend towards b, so that it points along a2, with the bend towards b2.</summary>
        static Quaternion Turned(Vector3 a, Vector3 b, Vector3 a2, Vector3 b2) => Quaternion.LookRotation(a2, b2) * Quaternion.Inverse(Quaternion.LookRotation(a, b));

        /// <summary>Two bones from a joint to as near to a spot as they reach. Returns the spot; mid is the joint between them.</summary>
        static Vector3 Reach(Vector3 from, Vector3 to, Vector3 bend, float one, float two, out Vector3 mid)
        {
            var d = to - from;
            float far = Mathf.Clamp(d.magnitude, Mathf.Abs(one - two) + 0.02f, (one + two) * 0.997f);
            d = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            var side = bend - d * Vector3.Dot(bend, d);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(d, Vector3.right).normalized;
            float along = (one * one - two * two + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, one * one - along * along));
            mid = from + d * along + side * off;
            return from + d * far;
        }

        void Arm(int first, float s, Vector3 hand, Vector3 elbow, Vector3 fingers, Vector3 back, float shrug)
        {
            Vector3 joint = At[Chest] + Turn[Chest] * (Link(Chest, first) + new Vector3(0f, 0.004f * shrug, 0.006f * shrug)), rest = Link(first, first + 1), bent = new Vector3(0f, 0f, -1f);
            At[first] = joint;
            var end = Reach(joint, hand, elbow, rest.magnitude, Link(first + 1, first + 2).magnitude, out var mid);
            At[first + 1] = mid; At[first + 2] = end;
            Turn[first] = Turned(rest, bent, mid - joint, Bend(mid - joint, joint, mid, end, elbow));
            Turn[first + 1] = Turned(rest, bent, end - mid, Bend(end - mid, joint, mid, end, elbow));
            Vector3 f = fingers.sqrMagnitude > 1e-4f ? fingers.normalized : Vector3.forward, b = back - f * Vector3.Dot(back, f);
            Turn[first + 2] = Turned(rest, new Vector3(s * 0.7071f, 0.7071f, 0f), f, b.sqrMagnitude > 1e-4f ? b : Vector3.up);
        }

        /// <summary>Which way the joint sticks out, square to a bone.</summary>
        static Vector3 Bend(Vector3 along, Vector3 from, Vector3 mid, Vector3 to, Vector3 otherwise)
        {
            var o = mid - (from + to) * 0.5f;
            if (o.sqrMagnitude < 1e-5f) o = otherwise;
            along = along.normalized;
            o -= along * Vector3.Dot(o, along);
            return o.sqrMagnitude > 1e-8f ? o.normalized : Vector3.Cross(along, Vector3.right);
        }

        void Leg(int first, float s, Vector3 foot, Vector2 sole)
        {
            var joint = At[Hips] + Turn[Hips] * Link(Hips, first);
            Vector3 one = Link(first, first + 1), two = Link(first + 1, first + 2), knee = new Vector3(s * Mathf.Sin(sole.y * 1.15f * Mathf.Deg2Rad), 0f, Mathf.Cos(sole.y * 1.15f * Mathf.Deg2Rad));
            At[first] = joint;
            var end = Reach(joint, foot + Vector3.up * Ankle, knee, one.magnitude, two.magnitude, out var mid);
            At[first + 1] = mid; At[first + 2] = end;
            Turn[first] = Turned(one, Vector3.forward, mid - joint, Bend(mid - joint, joint, mid, end, knee));
            Turn[first + 1] = Turned(two, Vector3.forward, end - mid, Bend(end - mid, joint, mid, end, knee));
            Turn[first + 2] = Quaternion.Euler(sole.x, s * sole.y, 0f);
        }

        /// <summary>What comes along a moment late: the belly, the strings of the belt, the topknot.</summary>
        void Wobble(Ball b, Quaternion turn, float dt)
        {
            var speed = Quaternion.Inverse(turn) * b.Speed;
            if (!there || dt > 0.2f) { belly = bellySpeed = knot = knotSpeed = Vector3.zero; strings = stringsWas = Vector3.zero; lastSpeed = speed; there = true; }
            if (dt > 0f)
            {
                var pull = Vector3.ClampMagnitude((speed - lastSpeed) / dt, 140f);
                lastSpeed = speed;
                pull.y += 9f * Mathf.Sin(stride * 2f) * run - 260f * (b.Squash - squashWas);
                squashWas = b.Squash;
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.008f)
                {
                    float h = Mathf.Min(left, 0.008f);
                    bellySpeed += (belly * -330f - bellySpeed * 9f - pull * 0.16f) * h; belly += bellySpeed * h;
                    knotSpeed += (knot * -420f - knotSpeed * 10f - pull * 0.22f) * h; knot += knotSpeed * h;
                    stringsWas += (strings * -90f - stringsWas * 5f - pull * 1.1f - new Vector3(0f, 0f, speed.z * 5f)) * h; strings += stringsWas * h;
                }
                belly = Vector3.ClampMagnitude(belly, 0.055f); knot = Vector3.ClampMagnitude(knot, 0.06f); strings = Vector3.ClampMagnitude(strings, 0.7f);
            }
            At[Belly] += belly;
            Turn[Knot] = Turn[Head] * Quaternion.Euler(knot.z * 300f, 0f, -knot.x * 300f);
            // They hang straight down whatever the hips do, never into the thighs
            var hang = new Vector3(strings.x, -1f, Mathf.Max(0.10f, strings.z + 0.10f));
            Turn[Strings] = Quaternion.FromToRotation(Vector3.down, hang.normalized);
        }
        float squashWas;
    }
}
