using System.Collections.Generic;
using Fair;
using Tin.Sim;
using UnityEngine;
using Pose = Fair.Pose;

namespace Tin
{
    /// <summary>One more kick, over the place where it was. The HUD writes it.</summary>
    public struct Tag { public Vector3 At; public int Who; public float T; public const float Lasts = 0.8f; }

    /// <summary>
    /// Everything there is to see: where it stands and how it moves, from the state of the game and what has happened lately. It only says what to draw
    /// (see TinStage), and never changes the game.
    ///
    /// They're puppets, and somebody moves them by hand: how they stand, how the can lies and where the crumbs are only changes twelve times a second, or right
    /// when something happens. Where the two of them, the can and the lenses are goes on in between: that's what is being steered.
    /// </summary>
    public sealed class TinShow
    {
        readonly Game sim;
        /// <summary>How far between the last step and this one, 0 to 1.</summary>
        public float Blend = 1f;
        public float Now, Beat;
        /// <summary>How badly the picture jumps, 0 to 1, and how much of it is being rewound.</summary>
        public float Jolt, Wild;
        public readonly List<Tag> Tags = new List<Tag>();

        /// <summary>Pictures a second, for whatever is moved by hand. Tin.cginc has the same.</summary>
        const float Shots = 12f;

        struct Body
        {
            public Vector2 Pos, Was, Off; public float Yaw, YawWas, Kick, Force, Down, Reach, Hauls, Run, Aim, Nod, Lift; public bool Hit, Missed, Kicks, Winds;
            /// <summary>How it was put for the last picture, and whether it has to be put again before the next one is due.</summary>
            public Vector4[] Rig; public int Face; public float Hop, Lay, Turn; public bool Again;
            /// <summary>Hop and Lay without the steps, for the lens in its hand.</summary>
            public float Up, Over;
        }
        readonly Body[] kids = new Body[2];
        enum Clay { Crumb, Puff, Star, Pop }
        struct Bit { public Vector3 At, Vel, Seen; public float T, Lasts, Size, Spin, Age; public Color Dye; public Clay Is; }
        readonly List<Bit> bits = new List<Bit>();
        readonly Vector4[] rig = new Vector4[Pose.Rig];
        readonly System.Random dice = new System.Random(5);

        // Between two steps
        Vector3 canWas, eyeWas, canOff, eyeOff; float lookWas, pitchWas, rollWas;
        Vector3 can; Quaternion lies = Quaternion.identity, laid = Quaternion.identity; bool touched, moved; float flown;
        readonly float[] thumb = new float[2];
        float over;
        readonly Vector3[] fists = new Vector3[2];
        readonly Seen[] held = new Seen[2];

        public TinShow(Game game)
        {
            sim = game;
            Before();
            for (int p = 0; p < 2; p++) { kids[p].Kick = 9f; kids[p].Down = 9f; kids[p].Reach = 9f; kids[p].Pos = sim.P[p].Pos; kids[p].Yaw = kids[p].Aim = sim.P[p].Yaw; kids[p].Nod = 24f; kids[p].Rig = new Vector4[Pose.Rig]; }
            can = sim.Can;
            for (int p = 0; p < 2; p++) Put(p);
        }

        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();

        // ---------------------------------------------------------------- what it is told

        /// <summary>Right before a step.</summary>
        public void Before()
        {
            for (int p = 0; p < 2; p++) { kids[p].Was = sim.P[p].Pos; kids[p].YawWas = sim.P[p].Yaw; }
            canWas = sim.Can; eyeWas = sim.Eye; lookWas = sim.Look; pitchWas = sim.Pitch; rollWas = sim.Roll;
        }

        /// <summary>Online the host knew better: what was seen until now goes over into that softly.</summary>
        public void Corrected(Vector2 red, Vector2 blue, Vector3 tin, Vector3 eye)
        {
            void Add(ref Vector2 off, Vector2 by) { off += by; if (off.magnitude > 2f) off = Vector2.zero; }
            Add(ref kids[0].Off, red); Add(ref kids[1].Off, blue);
            canOff += tin; if (canOff.magnitude > 2.5f) canOff = Vector3.zero;
            eyeOff += eye; if (eyeOff.magnitude > 2f) eyeOff = Vector3.zero;
        }

        public void Hear(Sim.Event e)
        {
            switch (e.Kind)
            {
                case Ev.Poke: case Ev.Boot:
                    bool boot = e.Kind == Ev.Boot;
                    kids[e.Who].Hit = kids[e.Who].Again = moved = true;
                    Tags.Add(new Tag { At = e.At + Vector3.up * 0.4f, Who = e.Who });
                    Crumbs(e.At, boot ? 11 : 5, boot ? 3.6f : 1.8f, boot ? 0.036f : 0.024f);
                    Add(new Bit { At = e.At, Lasts = boot ? 0.29f : 0.21f, Size = boot ? 0.40f : 0.20f, Dye = Color.white, Is = Clay.Pop, Spin = Any(0f, 360f) });
                    if (boot) { Stars(e.At, 5, 3.4f); Jolt = Mathf.Max(Jolt, 0.35f); }
                    break;
                case Ev.Whiff: if (e.N > 0.45f) kids[e.Who].Missed = kids[e.Who].Again = true; break;
                case Ev.Clank: moved = true; if (e.N > 0.25f) Crumbs(e.At, 3, 1.2f, 0.022f); break;
                case Ev.Floored:
                    kids[e.Who].Down = 0f; kids[e.Who].Again = true;
                    Stars(e.At + Vector3.up * 0.4f, 7, 2.6f);
                    Add(new Bit { At = e.At + Vector3.up * 0.3f, Lasts = 0.29f, Size = 0.52f, Dye = Color.white, Is = Clay.Pop, Spin = Any(0f, 360f) });
                    Jolt = Mathf.Max(Jolt, 0.5f);
                    break;
                case Ev.String: kids[e.Who].Hauls = 0.6f; kids[e.Who].Again = moved = true; Crumbs(e.At, 4, 1.4f, 0.022f); break;
                case Ev.Bump: Jolt = 1f; kids[e.Who].Reach = 0f; kids[e.Who].Again = true; break;
                case Ev.Thumb: kids[e.Who].Reach = 0f; kids[e.Who].Again = true; break;
            }
        }

        void Add(Bit b) { b.Seen = b.At; bits.Add(b); }
        /// <summary>What comes off the road when somebody kicks into it.</summary>
        void Crumbs(Vector3 at, int n, float hard, float size)
        {
            for (int i = 0; i < n; i++) Add(new Bit { At = new Vector3(at.x, Mathf.Max(0.04f, at.y - 0.1f), at.z), Vel = new Vector3(Any(-1f, 1f), Any(0.4f, 1.6f), Any(-1f, 1f)) * hard * Any(0.4f, 1f), Lasts = Any(0.35f, 0.9f), Size = size * Any(0.6f, 1.3f), Dye = Color.Lerp(new Color(0.44f, 0.41f, 0.38f), new Color(0.72f, 0.66f, 0.58f), Any(0f, 1f)) });
        }
        void Stars(Vector3 at, int n, float hard)
        {
            for (int i = 0; i < n; i++) { float a = (i + Any(0f, 0.6f)) / n * Mathf.PI * 2f; Add(new Bit { At = at, Vel = new Vector3(Mathf.Cos(a), Any(0.3f, 1.1f), Mathf.Sin(a)) * hard * Any(0.6f, 1f), Lasts = Any(0.35f, 0.6f), Size = Any(0.06f, 0.10f), Dye = Color.white, Is = Clay.Star, Spin = Any(-600f, 600f) }); }
        }

        // ---------------------------------------------------------------- time goes by

        public void Advance(float dt)
        {
            bool next = Mathf.Floor(Now * Shots) != Mathf.Floor((Now + dt) * Shots);
            Now += dt;
            float soft = Mathf.Exp(-dt * 11f);
            canOff *= soft; eyeOff *= soft;
            Jolt = Mathf.MoveTowards(Jolt, 0f, dt * 2.2f);
            Wild = Mathf.MoveTowards(Wild, sim.Winding >= 0f ? 1f : 0f, dt * (sim.Winding >= 0f ? 12f : 4f));
            if (sim.Over) over += dt;
            for (int p = 0; p < 2; p++)
            {
                var k = sim.P[p];
                ref var b = ref kids[p];
                b.Off *= soft;
                var pos = Vector2.Lerp(b.Was, k.Pos, Blend) + b.Off;
                float speed = (pos - b.Pos).magnitude / Mathf.Max(dt, 0.001f);
                if (speed < 14f) b.Run = Mathf.Lerp(b.Run, speed, 1f - Mathf.Exp(-dt * 14f));
                b.Pos = pos; b.Yaw = Mathf.LerpAngle(b.YawWas, k.Yaw, Blend);
                b.Kick += dt; b.Down += dt; b.Reach += dt; b.Hauls = Mathf.Max(0f, b.Hauls - dt);
                if (k.Kicking >= 0f && !b.Kicks) { b.Kick = k.Kicking; b.Force = k.Force; b.Hit = b.Missed = false; b.Again = true; }
                if (k.Charge >= 0f && !b.Winds) b.Again = true;
                b.Kicks = k.Kicking >= 0f; b.Winds = k.Charge >= 0f;
                // The hand comes quickly, and is pulled away again
                float want = k.Thumb > 0.25f ? 1f : 0f;
                thumb[p] = Mathf.Lerp(thumb[p], want, 1f - Mathf.Exp(-dt * (want > 0f ? 16f : 11f)));
                if (thumb[p] < 0.01f && want == 0f) thumb[p] = 0f;
            }
            Tumble(dt);
            for (int p = 0; p < 2; p++)
            {
                ref var b = ref kids[p];
                Aim(ref b, kids[1 - p].Pos, dt);
                if (next || b.Again) Put(p);
                float quick = 1f - Mathf.Exp(-dt * 20f);
                b.Up = Mathf.Lerp(b.Up, b.Hop, quick); b.Over = Mathf.Lerp(b.Over, b.Lay, quick);
            }
            if (next || moved) laid = lies;
            moved = false;
            Small = Mathf.MoveTowards(Small, sim.Over ? 0f : 1f, dt * 4f);
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.T += dt;
                if (b.T > b.Lasts) { bits.RemoveAt(i); continue; }
                if (b.Is == Clay.Crumb || b.Is == Clay.Star)
                {
                    b.Vel.y -= 9f * dt; b.At += b.Vel * dt;
                    if (b.At.y < 0.02f) { b.At.y = 0.02f; b.Vel = new Vector3(b.Vel.x * 0.5f, -b.Vel.y * 0.35f, b.Vel.z * 0.5f); }
                }
                if (next) { b.Seen = b.At; b.Age = b.T; }
                bits[i] = b;
            }
            for (int i = Tags.Count - 1; i >= 0; i--) { var t = Tags[i]; t.T += dt; if (t.T > Tag.Lasts) Tags.RemoveAt(i); else Tags[i] = t; }
        }

        /// <summary>The camera in somebody's hand looks where they do, but not as suddenly. It's only ever tipped at the can: what's in the middle is where a kick goes.</summary>
        void Aim(ref Body b, Vector2 other, float dt)
        {
            b.Aim = Mathf.LerpAngle(b.Aim, b.Yaw, 1f - Mathf.Exp(-dt * 10f));
            var way = new Vector2(Mathf.Sin(b.Aim * Mathf.Deg2Rad), Mathf.Cos(b.Aim * Mathf.Deg2Rad));
            // Over the head of whoever stands in the way
            var d = other - b.Pos;
            float near = Mathf.Clamp01((1.9f - d.magnitude) / 0.9f) * Mathf.Clamp01(Vector2.Dot(d.normalized, way) * 2f + 0.5f);
            b.Lift = Mathf.Lerp(b.Lift, near, 1f - Mathf.Exp(-dt * 9f));
            float ahead = Vector2.Dot(new Vector2(can.x, can.z) - b.Pos, way) - Lens.z;
            float want = ahead > 0f ? Mathf.Clamp(Mathf.Atan2(Lens.y + High * b.Lift - can.y, ahead) * Mathf.Rad2Deg * 0.7f, 8f, 40f) : 24f;
            b.Nod = Mathf.Lerp(b.Nod, want, 1f - Mathf.Exp(-dt * 6f));
        }

        /// <summary>A can on its side rolls, and one in the air goes over and over.</summary>
        void Tumble(float dt)
        {
            var was = can;
            can = Vector3.Lerp(canWas, sim.Can, Blend) + canOff;
            var go = can - was; go.y = 0f;
            float far = go.magnitude;
            if (far > 0.001f || sim.Since < 1f) touched = true;
            if (!touched || far > 1.5f) return;
            bool air = can.y > Rules.Can + 0.05f;
            // Balls of clay mark the way it flew
            float quick = (can - was).magnitude;
            if (quick > 5f * dt) { flown += quick; if (flown > 0.42f) { flown = 0f; Add(new Bit { At = was, Lasts = 0.42f, Size = 0.050f, Dye = new Color(0.97f, 0.93f, 0.84f), Is = Clay.Puff }); } }
            else flown = -0.5f; // not in the face of whoever kicked it
            float back = sim.Winding >= 0f ? -1f : 1f;
            if (far > 0.0005f)
            {
                var over_ = Vector3.Cross(Vector3.up, go / far);
                float deg = far / (air ? 0.24f : 0.14f) * Mathf.Rad2Deg * back;
                lies = Quaternion.AngleAxis(Mathf.Clamp(deg, -70f, 70f), (air ? over_ + Vector3.up * 0.25f : over_).normalized) * lies;
                if (!air)
                {
                    // It lies across the way it rolls
                    var axis = lies * Vector3.up;
                    var want = Vector3.Dot(axis, over_) >= 0f ? over_ : -over_;
                    lies = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(axis, want), 1f - Mathf.Exp(-dt * Mathf.Min(14f, far / Mathf.Max(dt, 0.001f) * 4f))) * lies;
                }
            }
            if (!air)
            {
                var axis = lies * Vector3.up;
                var flat = new Vector3(axis.x, 0f, axis.z);
                if (flat.sqrMagnitude > 0.0001f) lies = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(axis, flat.normalized), 1f - Mathf.Exp(-dt * 12f)) * lies;
            }
        }

        // ---------------------------------------------------------------- through the lens

        public Vector3 Can => can;
        public Vector3 Spot(int p) => new Vector3(kids[p].Pos.x, 0f, kids[p].Pos.y);
        /// <summary>How far each one's thumb is over the lens, 0 to 1.</summary>
        public float Thumb(int p) => thumb[p];

        /// <summary>Where they hold their cameras: to the right of the middle, up, and ahead.</summary>
        static readonly Vector3 Lens = new Vector3(-0.08f, 1.26f, 0.50f);
        /// <summary>And how much further up over somebody's head.</summary>
        const float High = 0.62f;
        /// <summary>What the one in somebody's hand sees. As of the last Draw.</summary>
        public Seen Held(int p) => held[p];
        /// <summary>How much there is of the small pictures, 0 to 1: they're switched off for the end.</summary>
        public float Small { get; private set; }

        public Seen Look(float wide)
        {
            // It hangs from a crane, and that sways a little
            float t = Now, x = Mathf.Sin(t * 1.1f) * 0.5f + Mathf.Sin(t * 1.9f + 1f) * 0.3f, y = Mathf.Sin(t * 1.5f + 2f) * 0.5f + Mathf.Sin(t * 0.9f) * 0.4f, j = Jolt * Jolt;
            var eye = Vector3.Lerp(eyeWas, sim.Eye, Blend) + eyeOff;
            eye.y += 0.010f * y;
            var turn = Quaternion.Euler(Mathf.Lerp(pitchWas, sim.Pitch, Blend) + y * 0.4f + j * 7f * Mathf.Sin(t * 47f), Mathf.LerpAngle(lookWas, sim.Look, Blend) + x * 0.5f + j * 5f * Mathf.Sin(t * 39f), 0f)
                * Quaternion.Euler(0f, 0f, -Mathf.Lerp(rollWas, sim.Roll, Blend) + x * 0.5f + j * 4f * Mathf.Sin(t * 53f));
            return new Seen { Eye = eye, Turn = turn, Wide = wide };
        }

        /// <summary>by: who holds the lens it is for, or -1 if that's the cameraman.</summary>
        public void Draw(TinStage stage, in Seen seen, int by = -1)
        {
            stage.Sky();
            stage.Street();
            for (int p = 0; p < 2; p++) Kid(stage, seen, p, by == p);

            // The can, upright until somebody touches it
            int kicks = sim.P[0].Kicks + sim.P[1].Kicks;
            float up = touched ? 0f : 0.015f;
            stage.Thing(kicks < 8 ? "Can" : kicks < 28 ? "Can1" : "Can2", Matrix4x4.TRS(can + Vector3.up * (up - (touched ? 0.02f : 0f)), laid, Vector3.one), Color.white, 0f, true);
            // How would it stay up without a wire?
            float off = Mathf.Clamp01((can.y - Rules.Can - 0.12f) * 5f);
            if (off > 0f) stage.Thing("Rod", Matrix4x4.TRS(can, Quaternion.identity, new Vector3(0.0045f * off, 12f, 0.0045f * off)), new Color(0.62f, 0.62f, 0.64f), 0f, false);
            for (int p = 0; p < 2; p++) if (sim.P[p].String > 0f) Rope(stage, fists[p], can, sim.P[p].String / Rules.StringSeen);

            foreach (var b in bits)
            {
                float left = 1f - b.Age / b.Lasts;
                if (b.Is == Clay.Pop)
                {
                    // Three of them, one after the other: small, large, and going
                    float size = b.Size * (b.Age <= 0f ? 0.62f : left > 0.45f ? 1f : 0.80f) * (by >= 0 ? 0.6f : 1f);
                    stage.Thing("Pop", Matrix4x4.TRS(b.Seen - seen.Turn * Vector3.forward * 0.12f, seen.Turn * Quaternion.Euler(0f, 0f, b.Spin + b.Age * 160f), Vector3.one * size), b.Dye, 0.80f, false);
                }
                else if (b.Is == Clay.Star) stage.Thing("Star", Matrix4x4.TRS(b.Seen, seen.Turn * Quaternion.Euler(0f, 0f, b.Spin * b.Age), Vector3.one * b.Size * Mathf.Min(1f, left * 3f)), b.Dye, 0.25f, false);
                else stage.Thing("Bit", Matrix4x4.TRS(b.Seen, Quaternion.identity, Vector3.one * b.Size * (b.Is == Clay.Puff ? 0.35f + 0.65f * left : Mathf.Min(1f, left * 3f))), b.Dye, 0f, false);
            }
        }

        /// <summary>From a fist to the can. When it's nearly gone it hangs through, and then it has snapped.</summary>
        void Rope(TinStage stage, Vector3 a, Vector3 b, float tight)
        {
            const int n = 7;
            float sag = 0.03f + 0.5f * (1f - tight) * (1f - tight);
            var last = a;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n;
                var at = Vector3.Lerp(a, b, u);
                at.y = Mathf.Max(0.02f, at.y - sag * 4f * u * (1f - u) + 0.016f * Mathf.Sin(Mathf.Floor(Now * Shots) * 2.6f + i * 2f) * tight);
                var d = at - last;
                if (d.sqrMagnitude > 1e-6f) stage.Thing("Rod", Matrix4x4.TRS(last, Quaternion.FromToRotation(Vector3.up, d.normalized), new Vector3(0.013f, d.magnitude + 0.004f, 0.013f)), Color.white, 0f, false);
                last = at;
            }
        }

        // ---------------------------------------------------------------- the two of them

        /// <summary>Somebody reaches in and bends one of them into shape.</summary>
        void Put(int p)
        {
            var k = sim.P[p];
            ref var b = ref kids[p];
            b.Again = false;
            float run = Mathf.Clamp01(b.Run / Rules.Run);
            var pose = Pose.Lerp(TinPose.Stand(Beat + p * 0.5f), TinPose.Run(k.Stride / 0.92f, Mathf.Clamp01(run * 1.1f)), run * 2.4f);
            int face = run > 0.3f ? Looks.Tense : Looks.Glad;
            float lay = 0f, hop = 0f;
            var root = new Vector3(b.Pos.x, 0f, b.Pos.y);

            float swing = b.Kick / Rules.Swing;
            if (k.Charge >= 0f) { float c = Mathf.Clamp01(k.Charge / Rules.Full); pose = Pose.Lerp(pose, TinPose.Wind(pose, c, Now), Mathf.Clamp01(k.Charge * 16f)); face = c > 0.7f ? Looks.Tense : Looks.Mean; }
            else if (b.Kick < 0.62f)
            {
                float u = swing < 1f ? swing : 1f + Mathf.Clamp01((b.Kick - Rules.Swing) / 0.09f), back = Mathf.Clamp01((b.Kick - 0.24f - 0.10f * b.Force) / 0.22f);
                pose = Pose.Lerp(b.Missed ? TinPose.Miss(b.Kick) : TinPose.Swing(u, b.Force), pose, back * back);
                face = b.Missed ? Looks.Shock : Looks.Glad;
                hop = b.Hit ? 0.10f * b.Force * Mathf.Sin(Mathf.Clamp01((b.Kick - 0.08f) / 0.3f) * Mathf.PI) : 0f;
            }
            if (b.Hauls > 0f) { pose = Pose.Lerp(pose, TinPose.Haul(pose, Now), Mathf.Clamp01(b.Hauls * 6f)); face = Looks.Mean; }
            if (b.Reach < 0.55f) { pose = Pose.Lerp(pose, TinPose.Reach(pose), Mathf.Sin(b.Reach / 0.55f * Mathf.PI) * 1.4f); face = Looks.Mean; }
            if (!sim.Over && k.Up) pose = Pose.Lerp(pose, TinPose.Film(pose, b.Lift), 0.85f); // the arm still goes along a little
            if (sim.Over && k.Up) { bool won = sim.Winner == p; pose = Pose.Lerp(pose, won ? TinPose.Win(over) : TinPose.Lose(over), over * 3f); face = won ? Looks.Laugh : sim.Winner < 0 ? Looks.Shock : Looks.Blink; if (won) hop = 0.16f * Mathf.Abs(Mathf.Sin(over * 6.5f)); }
            if (k.Floored > 0f || b.Down < 0.4f)
            {
                // Over backwards, a bounce, and up again
                float t = Rules.Down - k.Floored, rise = Mathf.Clamp01((t - Rules.Down * 0.72f) / (Rules.Down * 0.28f));
                lay = Mathf.Clamp01(t / 0.16f) * (1f - rise * rise * (3f - 2f * rise));
                pose = Pose.Lerp(pose, TinPose.Flat(t), Mathf.Clamp01(t * 14f) * (1f - rise));
                hop = 0.45f * Mathf.Sin(Mathf.Clamp01(t / 0.30f) * Mathf.PI);
                face = Looks.Hurt;
            }
            else if (Mathf.Repeat(Now + p * 1.7f, 3.1f) < 0.10f && face == Looks.Glad) face = Looks.Laugh;

            // Their eyes stay on the can
            if (lay <= 0f)
            {
                var to = can - root;
                float side = Mathf.Clamp(Mathf.DeltaAngle(b.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -60f, 60f);
                pose.Head.y += side * 0.75f; pose.Head.x += Mathf.Clamp(24f - to.magnitude * 5f, 0f, 24f);
            }
            pose.Fill(b.Rig, false, 1f);
            b.Face = face; b.Hop = hop; b.Lay = lay; b.Turn = b.Yaw;
        }

        static Matrix4x4 Stands(Vector3 root, float yaw, float hop, float lay) => Matrix4x4.TRS(root + Vector3.up * (hop + lay * 0.20f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-86f * lay, 0f, 0f), Vector3.one * TinPose.Size);

        void Kid(TinStage stage, in Seen seen, int p, bool own)
        {
            var k = sim.P[p];
            var b = kids[p];
            var root = new Vector3(b.Pos.x, 0f, b.Pos.y);
            float run = Mathf.Clamp01(b.Run / Rules.Run);
            var m = Stands(root, b.Turn, b.Hop, b.Lay);
            fists[p] = m.MultiplyPoint3x4(new Vector3(0f, 0.95f, 0.36f));
            b.Rig.CopyTo(rig, 0);
            stage.Kid(p == 0 ? "Red" : "Blue", m, rig, b.Face, own);

            // The camera is where the left hand is; what it sees is steadier than that, until they fall over with it
            Quaternion Tip(float yaw, float over_) => Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-86f * over_ + 8f, 0f, 0f);
            Vector3 Grip(in Matrix4x4 at, Quaternion by) => at.MultiplyPoint3x4(new Vector3(b.Rig[9].w, b.Rig[10].w, b.Rig[11].w)) + by * new Vector3(0.03f, 0.11f, 0.04f);
            var tip = Tip(b.Turn, b.Lay);
            if (!own) stage.Thing("Camcorder", Matrix4x4.TRS(Grip(m, tip), tip, Vector3.one * 1.15f), Color.white, 0f, true);
            tip = Tip(b.Yaw, b.Over);
            var grip = Grip(Stands(root, b.Yaw, b.Up, b.Over), tip);
            float step = k.Stride / 0.92f * Mathf.PI;
            var aim = Quaternion.Euler(0f, b.Aim, 0f);
            held[p] = new Seen
            {
                Eye = Vector3.Lerp(root + Vector3.up * (b.Up * 0.5f + 0.02f * run * Mathf.Abs(Mathf.Sin(step))) + aim * (Lens + new Vector3(0f, High, 0.10f) * b.Lift), grip + tip * Vector3.forward * 0.22f, b.Over),
                Turn = Quaternion.Slerp(aim * Quaternion.Euler(b.Nod, 0f, 1.2f * run * Mathf.Sin(step)), tip, b.Over),
                Wide = TinLens.HeldWide,
            };

            // And stars round a head that has been hit
            if (k.Floored > 0.2f)
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.Floor(Now * Shots) / Shots * 5f + i * Mathf.PI * 0.5f;
                    var head = m.MultiplyPoint3x4(new Vector3(0f, 1.50f, 0f)) + new Vector3(Mathf.Cos(a) * 0.36f, 0.40f + 0.05f * Mathf.Sin(a * 2f), Mathf.Sin(a) * 0.36f);
                    stage.Thing("Star", Matrix4x4.TRS(head, seen.Turn * Quaternion.Euler(0f, 0f, a * 40f), Vector3.one * 0.075f), Color.white, 0.25f, false);
                }
        }
    }
}
