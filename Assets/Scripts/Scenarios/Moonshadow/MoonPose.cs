using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// How a ninja moves: from what it is doing right now to a pose. Legs come from how it's getting about, arms from its weapon
    /// and what it's at; one thing is faded into the next. No recorded movement: it is all worked out here.
    /// </summary>
    public sealed class MoonPose
    {
        public readonly Pose Now = new Pose();
        readonly Pose to = new Pose(), was = new Pose(), other = new Pose();
        int key = -1;
        float fade = 1f, fadeFor = 0.1f;

        /// <summary>How far through its stride it is: a left and a right step from one whole number to the next.</summary>
        public float Stride { get; private set; }
        float speed, lean, bank, drop, climb, clock, flip = 9f, feetL, feetR, fall;
        Vector2 going; // which way it goes, seen from the body: x right, y ahead
        Vector3 before;
        float yawBefore;
        /// <summary>Knocked about: a spring on the chest. x: forwards, y: to its right.</summary>
        Vector2 knock, knockSpeed;
        /// <summary>Which way it went down: 1 on its face, -1 on its back, 0 it hasn't.</summary>
        float falls;
        bool taken;

        static readonly Vector3 up = Vector3.up, fwd = Vector3.forward, right = Vector3.right;
        const float Sole = 0.085f;

        static Quaternion E(float pitch, float yaw = 0f, float roll = 0f) => Quaternion.Euler(pitch, yaw, roll);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>Something held: where it points, and where its edge does.</summary>
        static Quaternion Hold(Vector3 point, Vector3 edge) => Quaternion.LookRotation(point, -edge);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float Part(float t, float from, float upTo) => Mathf.Clamp01((t - from) / Mathf.Max(upTo - from, 1e-4f));

        Village place;

        /// <summary>It got a blow from somewhere. way: seen from the body.</summary>
        public void Knock(Vector3 way, float hard) { knockSpeed += new Vector2(way.z, way.x) * (hard * 9f); }
        /// <summary>The next jump goes head over heels.</summary>
        public void Flip() { flip = 0f; }

        public void Update(Figure f, World world, float dt)
        {
            place = world.Place;
            Follow(f, dt);
            to.Whole = Quaternion.identity; to.Shift = Vector3.zero; to.Both = 0f; to.Stow = 0f; to.Apart = f.Kit.Weapon == Weapon.Bo ? 0.45f : -0.14f;
            to.KneeL = V(-0.22f, 0f, 1f); to.KneeR = V(0.22f, 0f, 1f); to.TurnL = E(0f, -14f); to.TurnR = E(0f, 14f);
            to.ElbowL = V(-0.5f, -0.75f, -0.5f); to.ElbowR = V(0.5f, -0.75f, -0.5f);

            int doing = Legs(f, world, dt);
            doing = doing * 64 + Arms(f);
            Look(f);
            Struck(f, dt);

            if (doing != key)
            {
                was.Set(Now);
                fade = key < 0 ? 1f : 0f;
                key = doing;
                fadeFor = f.Attacking ? 0.05f : f.Act == Act.Stunned || f.Guarding ? 0.07f : f.Act == Act.None ? 0.15f : 0.1f;
            }
            fade = Mathf.Min(1f, fade + dt / fadeFor);
            if (fade < 1f) Now.Mix(was, to, Ease(fade)); else Now.Set(to);
        }

        void Follow(Figure f, float dt)
        {
            clock += dt;
            flip += dt;
            Vector3 v = f.Vel;
            float flat = new Vector2(v.x, v.z).magnitude;
            Vector3 mine = Quaternion.Euler(0f, -f.Face, 0f) * new Vector3(v.x, 0f, v.z);
            float k = 1f - Mathf.Exp(-14f * dt);
            speed = Mathf.Lerp(speed, flat, k);
            if (flat > 0.4f) going = Vector2.Lerp(going, new Vector2(mine.x, mine.z) / flat, k);
            Vector3 gain = dt > 0f ? Quaternion.Euler(0f, -f.Face, 0f) * (v - before) / dt : Vector3.zero;
            before = v;
            lean = Mathf.Lerp(lean, Mathf.Clamp(gain.z * 0.35f, -11f, 11f), 1f - Mathf.Exp(-9f * dt));
            float turn = dt > 0f ? Mathf.DeltaAngle(yawBefore, f.Face) / dt : 0f;
            yawBefore = f.Face;
            bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 0.035f * Mathf.Clamp01(flat / 6f), -20f, 20f), 1f - Mathf.Exp(-9f * dt));
            float step = Mathf.Lerp(0.85f, 1.75f, flat / Rules.Dash) * 2f; // the same as in MoonSim.Steps
            if (f.Mode == Mode.Ground || f.Mode == Mode.WallRun || f.Mode == Mode.Line || f.IsShadow) Stride += flat * dt / step;
            if (f.Mode == Mode.WallUp || f.Mode == Mode.Hang) climb += (Mathf.Abs(v.y) + flat) * dt / 1.15f;
            if (f.Mode == Mode.Ground && fall > 3f) { drop = Mathf.Clamp01(fall / 13f); }
            fall = f.Mode == Mode.Air ? Mathf.Max(0f, -v.y) : 0f;
            drop = Mathf.MoveTowards(drop, 0f, dt * 2.6f);
        }

        // ------------------------------------------------------------------ legs: how it is getting about

        int Legs(Figure f, World world, float dt)
        {
            if (!f.Alive || f.Act == Act.Downed) return Floored(f);
            falls = 0f; taken = false;
            if (f.Act == Act.Kill) { Lunge(0.75f, 0.1f); return 40; }
            switch (f.Mode)
            {
                case Mode.Air: return InAir(f);
                case Mode.Path: return OnPath(f);
                case Mode.WallUp: UpWall(f); return 3;
                case Mode.Hang: Hanging(f); return 4;
                case Mode.WallRun: return AlongWall(f);
                case Mode.WallSlide: DownWall(f); return 6;
                case Mode.Slide: Sliding(f); return 7;
                case Mode.Roll: Rolling(f.ModeFor / Rules.RollFor); return 8;
                case Mode.Line: return Balancing(f);
                case Mode.Hook: OnHook(f); return 11;
            }
            bool still = speed < 0.7f;
            if (f.Act == Act.Stunned || f.Act == Act.Broken) { Stagger(f); Settle(f, world, dt); return 19; }
            if (f.Attacking && speed < Rules.Sneak + 0.6f) { Strike(f); Settle(f, world, dt); return 12; }
            if (f.IsShadow) { Run(f, 7f, false); return 13; }
            if (still) Stand(f); else Run(f, speed, f.Dashing);
            Settle(f, world, dt);
            return f.Sneaking ? still ? 14 : 15 : still ? f.Guarding ? 16 : 17 : 18;
        }

        /// <summary>Feet apart, one ahead, ready for anything.</summary>
        void Stand(Figure f)
        {
            float breath = Mathf.Sin(clock * 1.7f), low = f.Sneaking ? 0.34f : f.Guarding ? 0.14f : 0.07f, wide = f.Sneaking ? 0.06f : 0f;
            to.Hips = V(0f, 0.95f - low - 0.1f * drop + 0.005f * breath, f.Sneaking ? -0.06f : -0.01f);
            to.HipsTurn = E(4f + (f.Sneaking ? 14f : 0f), -18f);
            to.Chest = E(6f + (f.Sneaking ? 24f : 0f) + breath * 1.2f + 18f * drop, -10f);
            to.FootR = V(0.13f + wide, Sole, 0.2f); to.FootL = V(-0.14f - wide, Sole, -0.24f);
            to.TurnR = E(0f, 8f); to.TurnL = E(f.Sneaking ? 28f : 4f, -38f);
            if (f.Sneaking) to.FootL.y += 0.05f;
        }

        /// <summary>Hit: one foot goes back to catch it, the other drags after; then it gathers itself.</summary>
        void Stagger(Figure f)
        {
            float t = f.ActFor, back = Ease(t / 0.11f) * (1f - 0.55f * Ease((t - 0.25f) / 0.5f)), step = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f)), sag = Mathf.Clamp01(f.Stun * 0.8f);
            to.Hips = V(0.02f * Mathf.Sin(t * 5f), 0.88f - 0.1f * back - 0.04f * sag, -0.1f * back);
            to.HipsTurn = E(-8f * back + 6f * (1f - back), -20f); to.Chest = E(4f + 16f * sag * Ease((t - 0.2f) / 0.4f), -12f);
            to.FootR = V(0.14f, Sole, 0.28f + 0.1f * back); to.FootL = V(-0.18f, Sole + 0.12f * step, -0.2f - 0.24f * back);
            to.TurnR = E(-10f * back, 12f); to.TurnL = E(14f + 18f * back, -34f);
        }

        /// <summary>One foot: on the ground it goes back as fast as the ground does; then it is swung forward again.</summary>
        void Foot(float phase, float side, float reach, float duty, float lift, float narrow, out Vector3 at, out Quaternion turn)
        {
            float p = Mathf.Repeat(phase, 1f), along, high = 0f, tip;
            if (p < duty) { along = Mathf.Lerp(0.5f, -0.5f, p / duty); tip = Mathf.Lerp(-14f, 34f, Ease(p / duty * 1.3f - 0.3f)); high = 0.06f * Ease((p / duty - 0.6f) / 0.4f); }
            else
            {
                float u = (p - duty) / (1f - duty), e = Ease(u);
                along = Mathf.Lerp(-0.5f, 0.5f, e) + 0.06f * Mathf.Sin(u * Mathf.PI);
                high = lift * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.72f)) + 0.06f * (1f - e);
                tip = Mathf.Lerp(34f, 62f, Ease(u * 3f)) * (1f - Ease((u - 0.25f) / 0.5f)) - 14f * Ease((u - 0.5f) / 0.5f);
            }
            Vector3 way = new Vector3(going.x, 0f, going.y);
            at = new Vector3(side * narrow, Sole + high, 0f) + way * (along * reach);
            turn = E(tip * Mathf.Clamp(going.y + 0.35f, -0.6f, 1f), side * 6f + going.x * 14f);
        }

        void Run(Figure f, float v, bool dash)
        {
            float k = Mathf.Clamp01(v / Rules.Run), fast = Mathf.InverseLerp(Rules.Run, Rules.Dash, v), crouch = f.Sneaking ? 1f : 0f;
            float cycle = Mathf.Lerp(0.85f, 1.75f, v / Rules.Dash) * 2f, duty = Mathf.Lerp(0.6f, 0.36f, k) - 0.07f * fast;
            float reach = Mathf.Min(cycle * duty, Mathf.Lerp(0.95f, 1.12f, fast)), lift = Mathf.Lerp(0.1f, 0.3f, k) + 0.14f * fast + 0.06f * crouch, narrow = Mathf.Lerp(0.12f, 0.06f, k);
            Foot(Stride, 1f, reach, duty, lift, narrow, out to.FootR, out to.TurnR);
            Foot(Stride + 0.5f, -1f, reach, duty, lift, narrow, out to.FootL, out to.TurnL);
            float swing = Mathf.Cos((Stride - duty * 0.5f + 0.25f) * Mathf.PI * 2f), bob = Mathf.Cos((Stride - duty * 0.5f) * Mathf.PI * 4f);
            float low = Mathf.Lerp(0.05f, 0.1f, k) + 0.07f * fast + 0.27f * crouch + (f.Guarding ? 0.1f : 0f) + 0.08f * drop;
            to.Hips = V(0f, 0.95f - low - bob * Mathf.Lerp(0.012f, 0.042f, k), 0.02f + 0.05f * fast);
            float tilt = Mathf.Lerp(3f, 13f, k) * Mathf.Clamp(going.y, -0.4f, 1f) + 15f * fast + lean + 30f * crouch;
            to.HipsTurn = E(tilt * 0.55f, going.x * 24f * k - swing * 9f * k, bank * 0.6f - going.x * 4f * k);
            to.Chest = E(tilt * 1.15f + 14f * drop, going.x * 9f * k + swing * 8f * k * (1f - 0.6f * fast), bank);
            to.KneeL = V(-0.1f + going.x * 0.3f, 0f, 1f); to.KneeR = V(0.1f + going.x * 0.3f, 0f, 1f);
        }

        /// <summary>The feet go where the ground really is: on steps, slopes and roofs.</summary>
        void Settle(Figure f, World world, float dt)
        {
            float Under(Vector3 foot)
            {
                Vector3 at = f.Pos + Quaternion.Euler(0f, f.Face, 0f) * new Vector3(foot.x, 0f, foot.z + 0.05f);
                float y = world.Top(at.x, at.z, f.Pos.y + 0.55f) - f.Pos.y;
                return y < -0.42f ? 0f : Mathf.Clamp(y, -0.32f, 0.4f);
            }
            float k = 1f - Mathf.Exp(-16f * dt);
            feetL = Mathf.Lerp(feetL, Under(to.FootL), k);
            feetR = Mathf.Lerp(feetR, Under(to.FootR), k);
            to.FootL.y += feetL; to.FootR.y += feetR;
            to.Hips.y += Mathf.Min(feetL, feetR, 0f) * 0.8f;
        }

        void Lunge(float deep, float low)
        {
            to.Hips = V(0f, 0.93f - low - 0.16f * deep, 0.06f + 0.16f * deep);
            to.HipsTurn = E(5f, -14f * deep);
            to.Chest = E(7f, 0f);
            to.FootR = V(0.12f, Sole, 0.2f + 0.36f * deep); to.FootL = V(-0.14f, Sole + 0.05f * deep, -0.26f - 0.24f * deep);
            to.TurnR = E(0f, 6f); to.TurnL = E(8f + 30f * deep, -26f);
        }

        /// <summary>A blow from where it stands: it steps into it.</summary>
        void Strike(Figure f)
        {
            var b = f.Blow;
            float t = f.ActFor, wind = Ease(Part(t, 0f, b.Wind)), hit = Ease(Part(t, b.Wind * 0.6f, b.Wind + b.Live * 0.5f)), over = Ease(Part(t, b.Whole - b.Rest * 0.55f, b.Whole));
            bool heavy = f.Act == Act.Heavy;
            float deep = Mathf.Lerp(-0.15f * wind, heavy ? 0.95f : 0.45f + 0.1f * f.Step, hit) * (1f - over);
            Lunge(deep, 0.05f + (heavy ? 0.06f * wind : 0f));
            // The feet change over from one cut to the next.
            if (heavy || f.Step % 2 == 0) return;
            Vector3 l = to.FootL; to.FootL = V(-to.FootR.x, to.FootR.y, to.FootR.z); to.FootR = V(-l.x, l.y, l.z);
            to.TurnL = E(0f, -6f); to.TurnR = E(8f + 30f * Mathf.Max(0f, deep), 26f);
            to.HipsTurn = E(5f, 14f * deep);
        }

        int InAir(Figure f)
        {
            float rise = Mathf.InverseLerp(7f, -9f, f.Vel.y), v = Mathf.Clamp01(speed / 8f);
            if (flip < 0.62f)
            {
                // Head over heels, tucked in the middle of it
                float u = flip / 0.62f, tuck = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.1f));
                Tuck(tuck);
                to.Whole = E(360f * Ease(u));
                to.Shift = V(0f, 0.1f * tuck, 0f);
                return 20;
            }
            to.Hips = V(0f, 0.95f, 0f);
            to.HipsTurn = E(Mathf.Lerp(12f, 2f, rise) * v, 0f, bank * 0.5f);
            to.Chest = E(Mathf.Lerp(22f, 8f, rise) * v + 4f, 0f, bank * 0.5f);
            // Going up: one knee high, the other leg trailing. Coming down: both reach for the ground.
            to.FootR = Vector3.Lerp(V(0.12f, 0.52f, 0.36f), V(0.14f, 0.2f, 0.24f), rise);
            to.FootL = Vector3.Lerp(V(-0.1f, 0.24f, -0.46f), V(-0.15f, 0.36f, -0.1f), rise);
            to.TurnR = E(Mathf.Lerp(24f, 8f, rise), 4f); to.TurnL = E(Mathf.Lerp(62f, 30f, rise), -4f);
            return 1;
        }

        void Tuck(float t)
        {
            to.Hips = V(0f, 0.95f, -0.04f * t);
            to.HipsTurn = E(6f + 20f * t); to.Chest = E(10f + 52f * t);
            to.FootR = Vector3.Lerp(V(0.12f, 0.22f, 0f), V(0.11f, 0.78f, 0.24f), t); to.FootL = Vector3.Lerp(V(-0.12f, 0.24f, 0f), V(-0.11f, 0.74f, 0.2f), t);
            to.TurnR = to.TurnL = E(30f);
        }

        int OnPath(Figure f)
        {
            float u = f.Done;
            Vector3 grip = Quaternion.Euler(0f, -f.Face, 0f) * (f.Grip - f.Pos);
            if (f.Way == Way.Vault)
            {
                // Over on one hand, legs thrown to the side
                float over = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f));
                to.Hips = V(0f, 0.95f - 0.08f * over, 0f);
                to.HipsTurn = E(8f, 24f * over); to.Chest = E(18f * over + 8f, 8f * over);
                to.Whole = E(6f * over, 0f, 44f * over);
                to.FootR = V(0.16f + 0.1f * over, 0.14f + 0.5f * over, 0.3f * over + Mathf.Lerp(-0.25f, 0.2f, u)); to.FootL = V(-0.04f + 0.12f * over, 0.12f + 0.42f * over, 0.42f * over + Mathf.Lerp(0f, -0.1f, u));
                to.TurnR = E(20f, 10f); to.TurnL = E(24f, 10f);
                return 21;
            }
            // Up over an edge: hang, pull, and a knee over it
            bool eave = f.Way == Way.Eave, down = f.Way == Way.DropToHang;
            float pull = down ? 1f - Ease(u) : Ease(Part(u, 0.1f, 0.62f)), stand = down ? 0f : Ease(Part(u, 0.6f, 1f));
            to.Hips = V(0f, Mathf.Lerp(0.95f, 0.8f, pull * (1f - stand)), Mathf.Lerp(0f, -0.08f, pull * (1f - stand)));
            to.HipsTurn = E(Mathf.Lerp(-6f, 30f, pull) * (1f - stand)); to.Chest = E(Mathf.Lerp(-4f, 44f, pull) * (1f - stand) + 6f);
            if (eave) to.Whole = E(-46f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.4f)));
            to.FootR = Vector3.Lerp(Vector3.Lerp(V(0.12f, 0.2f, 0.16f), V(0.16f, 0.52f, 0.3f), pull), V(0.13f, Sole, 0.2f), stand);
            to.FootL = Vector3.Lerp(Vector3.Lerp(V(-0.12f, 0.1f, 0.12f), V(-0.1f, 0.14f, -0.2f), pull), V(-0.14f, Sole, -0.22f), stand);
            to.TurnR = E(10f * (1f - stand), 8f); to.TurnL = E(50f * (1f - stand), -10f);
            return 22;
        }

        /// <summary>Straight up a wall: the first few steps are run, the rest is climbed.</summary>
        void UpWall(Figure f)
        {
            float a = Mathf.Sin(climb * Mathf.PI * 2f), run = Mathf.InverseLerp(2.2f, 4.5f, f.Vel.y);
            to.Hips = V(0.02f * a, 0.92f, Mathf.Lerp(-0.02f, -0.16f, run));
            to.HipsTurn = E(Mathf.Lerp(4f, -12f, run), a * 6f, a * 5f); to.Chest = E(Mathf.Lerp(-2f, -8f, run), -a * 8f, a * 6f);
            to.FootR = V(0.14f, 0.42f + 0.26f * a, 0.2f); to.FootL = V(-0.14f, 0.42f - 0.26f * a, 0.2f);
            to.TurnR = to.TurnL = E(-48f);
            to.KneeR = V(0.7f, 0f, 1f); to.KneeL = V(-0.7f, 0f, 1f);
        }

        void Hanging(Figure f)
        {
            float a = Mathf.Sin(climb * Mathf.PI * 2f), sway = Mathf.Sin(clock * 1.4f) * 0.012f;
            to.Hips = V(sway, 0.93f, -0.03f);
            to.HipsTurn = E(2f, 0f, sway * 120f); to.Chest = E(-4f);
            to.FootR = V(0.12f, 0.24f + 0.05f * a, 0.2f); to.FootL = V(-0.12f, 0.32f - 0.05f * a, 0.21f);
            to.TurnR = to.TurnL = E(-24f);
            to.KneeR = V(0.5f, 0f, 1f); to.KneeL = V(-0.5f, 0f, 1f);
        }

        int AlongWall(Figure f)
        {
            float side = Mathf.Sign(Vector3.Dot(-f.Wall, Solid.Dir(f.Face + 90f))); // which side the wall is on
            Run(f, Mathf.Max(speed, 7f), true);
            to.Whole = E(0f, 0f, side * 30f);
            to.Shift = V(-side * 0.05f, 0.1f, 0f);
            to.FootL.x += side * 0.3f; to.FootR.x += side * 0.3f;
            to.TurnL = to.TurnL * E(0f, 0f, side * 28f); to.TurnR = to.TurnR * E(0f, 0f, side * 28f);
            to.Chest = to.Chest * E(-12f, 0f, -side * 8f);
            return side > 0f ? 5 : 23;
        }

        void DownWall(Figure f)
        {
            to.Hips = V(0f, 0.86f, -0.1f);
            to.HipsTurn = E(-4f); to.Chest = E(6f);
            to.FootR = V(0.16f, 0.46f, 0.2f); to.FootL = V(-0.15f, 0.16f, 0.21f);
            to.TurnR = E(-40f); to.TurnL = E(-30f);
            to.KneeR = V(0.8f, 0f, 1f); to.KneeL = V(-0.6f, 0f, 1f);
        }

        void Sliding(Figure f)
        {
            float u = Ease(f.ModeFor / 0.16f);
            to.Hips = V(0f, 0.95f, 0f);
            to.HipsTurn = E(-52f * u, 12f * u); to.Chest = E(-26f * u, 4f);
            to.Shift = V(0f, -0.68f * u, 0f);
            to.FootR = V(0.1f, 0.95f - 0.16f * u, 0.8f * u); to.FootL = V(-0.2f, 0.95f - 0.1f * u, 0.42f * u);
            to.TurnR = E(-38f); to.TurnL = E(-10f, -40f);
            to.KneeL = V(-0.9f, 0.7f, 0.4f); to.KneeR = V(0.1f, 1f, 0.3f);
        }

        /// <summary>Over its shoulder and onto its feet again. Whatever is lowest is what it rolls on.</summary>
        void Rolling(float u)
        {
            u = Mathf.Clamp01(u);
            Tuck(Mathf.Min(0.5f + 0.5f * Ease(u / 0.2f), 1f - 0.75f * Ease(Part(u, 0.72f, 1f))));
            to.Whole = E(360f * (0.35f * u + 0.65f * Ease(u)), 0f, 16f * Mathf.Sin(Mathf.PI * u));
            Vector3 middle = V(0f, 0.95f, 0f), chest = to.Hips + to.HipsTurn * V(0f, 0.28f, 0f), head = chest + to.Chest * V(0f, 0.37f, 0.02f);
            float low = 9f;
            void Has(Vector3 at, float size) { low = Mathf.Min(low, (middle + to.Whole * (at - middle)).y - size); }
            Has(to.Hips, 0.15f); Has(chest, 0.16f); Has(head, 0.12f); Has(to.FootL, 0.09f); Has(to.FootR, 0.09f);
            to.Shift = V(0f, -low, 0f);
        }

        int Balancing(Figure f)
        {
            var line = f.LineOn >= 0 && f.LineOn < place.Lines.Count ? place.Lines[f.LineOn] : null;
            float sway = Mathf.Sin(clock * 2.1f) * 0.6f + Mathf.Sin(clock * 3.7f) * 0.4f;
            if (line != null && line.Perch && speed < 0.7f)
            {
                // Down on its heels on top of a post, like an owl
                to.Hips = V(0f, 0.5f, -0.1f);
                to.HipsTurn = E(22f, 0f, sway * 2f); to.Chest = E(34f, 0f, sway * 2f);
                to.FootR = V(0.08f, Sole + 0.02f, 0.02f); to.FootL = V(-0.08f, Sole + 0.02f, -0.02f);
                to.TurnR = E(22f, 24f); to.TurnL = E(22f, -24f);
                to.KneeR = V(0.8f, 0f, 1f); to.KneeL = V(-0.8f, 0f, 1f);
                return 9;
            }
            if (speed > 0.7f)
            {
                Run(f, speed, f.Dashing);
                to.FootR.x *= 0.2f; to.FootL.x *= 0.2f;
                to.HipsTurn = to.HipsTurn * E(0f, 0f, sway * 3f); to.Chest = to.Chest * E(-6f, 0f, -sway * 6f);
                return 10;
            }
            to.Hips = V(0.02f * sway, 0.82f, 0f);
            to.HipsTurn = E(4f, 0f, sway * 4f); to.Chest = E(8f, 0f, -sway * 7f);
            to.FootR = V(0.015f, Sole, 0.17f); to.FootL = V(-0.015f, Sole, -0.17f);
            to.TurnR = E(0f, 10f); to.TurnL = E(6f, -22f);
            to.KneeR = V(0.35f, 0f, 1f); to.KneeL = V(-0.35f, 0f, 1f);
            return 24;
        }

        void OnHook(Figure f)
        {
            Vector3 way = Quaternion.Euler(0f, -f.Face, 0f) * (f.Grip - f.Pos - up * 1.2f).normalized;
            float tilt = Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) * Mathf.Rad2Deg;
            to.Whole = E(Mathf.Clamp(60f - tilt, -10f, 80f) * Ease(f.ModeFor / 0.2f));
            to.Hips = V(0f, 0.95f, 0f);
            to.HipsTurn = E(-6f); to.Chest = E(-8f, 14f);
            to.FootR = V(0.1f, 0.2f, 0.06f); to.FootL = V(-0.1f, 0.42f, -0.2f);
            to.TurnR = E(48f); to.TurnL = E(66f);
        }

        /// <summary>
        /// Knocked down, or dead. Struck from the front it goes over backwards; from behind, down on its knees and on its face.
        /// Only somebody who was knocked down gets up again.
        /// </summary>
        int Floored(Figure f)
        {
            float t = f.ActFor;
            if (f.Act == Act.Killed)
            {
                // Held from behind: it stiffens, and once the blade is out its knees give way.
                float held = Ease(t / 0.16f), stab = Ease(Part(t, 0.3f, 0.4f)), weak = Ease(Part(t, 0.6f, 0.95f));
                to.Hips = V(0f, 0.92f + 0.02f * stab - 0.12f * weak, 0.05f * held + 0.09f * stab); to.HipsTurn = E(-7f * held - 7f * stab + 8f * weak); to.Chest = E(-14f * held - 12f * stab + 20f * weak, 4f * stab);
                to.FootR = V(0.13f, Sole + 0.02f * stab, 0.12f); to.FootL = V(-0.14f, Sole + 0.05f * stab, -0.08f); to.TurnR = E(12f * stab, 8f); to.TurnL = E(12f + 20f * stab, -14f);
                falls = 1f; taken = true;
                return 41;
            }
            if (falls == 0f || t < 0.05f && !taken) falls = knock.x + knockSpeed.x * 0.1f > 0.02f ? 1f : -1f;
            float up = f.Alive ? Ease(Part(t, f.Stun - 0.45f, f.Stun)) : 0f, angle, drop;
            Vector3 footR, footL; // where they are on the ground
            if (falls > 0f)
            {
                // The knees first, and over them
                float kneel = Ease(t / 0.26f) * (1f - up), over = Mathf.Clamp01((t - 0.2f) / 0.42f);
                over *= over * (1f - up);
                angle = 86f * over;
                float knee = Mathf.Lerp(0.5f, 0.13f, kneel), turn = angle * Mathf.Deg2Rad;
                to.Shift = V(0f, knee - 0.95f + 0.45f * Mathf.Cos(turn), 0.45f * Mathf.Sin(turn) + 0.12f * kneel);
                to.HipsTurn = E(4f * kneel); to.Chest = E(26f * kneel * (1f - over) + 3f * over, -14f * over);
                footR = Vector3.Lerp(V(0.13f, Sole, 0.1f), V(0.16f, 0.09f, -0.3f), kneel); footL = Vector3.Lerp(V(-0.14f, Sole, -0.16f), V(-0.2f, 0.09f, -0.24f), kneel);
                drop = kneel;
                to.KneeR = V(0.12f, 0f, 1f); to.KneeL = V(-0.4f, 0f, 1f);
            }
            else
            {
                // Its feet go out from under it; it lands on its seat, then its back, and bounces a little.
                float go = Mathf.Clamp01(t / 0.36f), land = t - 0.36f, bounce = land > 0f ? Mathf.Exp(-9f * land) * Mathf.Abs(Mathf.Sin(land * 15f)) : 0f;
                go = go * (0.55f + 0.45f * go) * (1f - up);
                angle = -86f * go + 7f * bounce;
                to.Shift = V(0f, (-0.8f + 0.05f * bounce) * go - 0.1f * Mathf.Sin(Mathf.PI * go) - 0.18f * Mathf.Sin(Mathf.PI * up), -0.3f * go);
                to.HipsTurn = E(8f * Mathf.Sin(Mathf.PI * go) - 3f * go, 6f * go); to.Chest = E(34f * Mathf.Sin(Mathf.PI * go) + 5f * go + 26f * Mathf.Sin(Mathf.PI * up), -7f * go, 5f * go);
                float kick = Mathf.Sin(Mathf.PI * go);
                footR = Vector3.Lerp(V(0.13f, Sole, 0.16f), V(0.2f, 0.08f, 0.5f), go) + V(0f, 0.3f * kick, 0f); footL = Vector3.Lerp(V(-0.14f, Sole, -0.16f), V(-0.17f, 0.09f, 0.18f), go) + V(0f, 0.16f * kick, 0f);
                drop = go;
                to.KneeR = V(0.35f, 0.1f, 1f); to.KneeL = V(-0.3f, 0.2f, 1f);
            }
            to.Hips = V(0f, 0.95f, 0f);
            to.Whole = E(angle, 0f, falls * 4f * drop);
            Vector3 middle = V(0f, 0.95f, 0f);
            Quaternion back = Quaternion.Inverse(to.Whole);
            to.FootR = middle + back * (footR - middle - to.Shift); to.FootL = middle + back * (footL - middle - to.Shift);
            to.TurnR = back * (falls > 0f ? E(62f * drop, 14f) : E(-30f * drop, 24f * drop)); to.TurnL = back * (falls > 0f ? E(66f * drop, -20f) : E(4f * drop, -26f));
            return (f.Alive ? 43 : 42) + (falls > 0f ? 2 : 0);
        }

        // ------------------------------------------------------------------ arms: what it's at

        int Arms(Figure f)
        {
            var w = f.Kit.Weapon;
            if (!f.Alive || f.Act == Act.Downed) { Limp(f); return 1; }
            switch (f.Act)
            {
                case Act.Light: Cut(f); return 2 + f.Step;
                case Act.Heavy: Heavy(f); return 7;
                case Act.Kill: Kill(f); return 8;
                case Act.Broken: Broken(f); return 9;
                case Act.Stunned: Reel(f); return 10;
            }
            bool walls = f.Mode == Mode.WallUp || f.Mode == Mode.Hang || f.Mode == Mode.WallSlide || f.Mode == Mode.Hook || f.Mode == Mode.Path;
            if (walls) { OnWalls(f); return 11; }
            if (f.IsShadow) { Trail(w, 1f); return 12; }
            if (f.Guarding) { Guard(w); return 13; }
            bool run = speed > 3.6f && f.Mode != Mode.Line || f.Mode == Mode.Roll || f.Mode == Mode.Slide || f.Mode == Mode.WallRun;
            if (f.Mode == Mode.Line && !run) Balance(f, w);
            else if (f.Mode == Mode.Air) Spread(f, w);
            else if (run) { if (f.Dashing || f.Mode == Mode.WallRun) Trail(w, 1f); else Trail(w, 0f); }
            else Ready(w);
            if (f.Mode == Mode.Slide) { to.FistL = V(-0.34f, -0.36f, -0.2f); to.ElbowL = V(-0.6f, 0.2f, -0.8f); }
            if (f.Mode == Mode.Roll) { to.FistL = V(-0.14f, -0.3f, 0.3f); to.FistR = V(0.16f, -0.3f, 0.3f); to.Stow = 1f; }
            if (f.Act == Act.Throw) { Throw(f); return 14 + (int)f.Throws; }
            if (f.Act == Act.Cast) { Cast(f); return 21; }
            if (f.Aiming)
            {
                // Two fingers before its face
                to.Both = 0f;
                to.FistL = V(-0.03f, 0.12f, 0.27f); to.HoldL = Hold(V(0f, 1f, 0.1f), V(0.6f, 0f, 0.8f)); to.ElbowL = V(-0.8f, -0.6f, 0f);
                return 22;
            }
            return f.Mode == Mode.Line ? run ? 23 : 24 : f.Mode == Mode.Air ? 25 : run ? f.Dashing ? 26 : 27 : f.Mode == Mode.Slide ? 28 : f.Mode == Mode.Roll ? 29 : 30;
        }

        /// <summary>On its guard, weapon before it.</summary>
        void Ready(Weapon w)
        {
            float b = Mathf.Sin(clock * 1.7f + 0.6f) * 0.008f;
            switch (w)
            {
                case Weapon.Katana:
                    to.FistR = V(0.07f, -0.17f + b, 0.35f); to.HoldR = Hold(V(-0.12f, 0.6f, 0.79f), V(-0.05f, -0.79f, 0.6f)); to.Both = 1f;
                    to.FistL = V(0f, -0.25f, 0.28f); to.HoldL = to.HoldR;
                    break;
                case Weapon.Bo:
                    to.FistR = V(0.25f, -0.28f + b, 0.03f); to.HoldR = Hold(V(-0.4f, 0.34f, 0.85f), V(0f, -0.93f, 0.37f)); to.Both = 1f;
                    to.FistL = V(-0.02f, -0.1f, 0.4f); to.HoldL = to.HoldR;
                    break;
                default:
                    to.FistR = V(0.17f, -0.05f + b, 0.36f); to.HoldR = Hold(V(-0.2f, 0.72f, 0.66f), V(0f, -0.66f, 0.72f));
                    to.FistL = V(-0.16f, -0.12f - b, 0.29f); to.HoldL = Hold(V(0.2f, 0.72f, 0.66f), V(0f, -0.66f, 0.72f));
                    break;
            }
        }

        /// <summary>Running. dash: arms streaming out behind it.</summary>
        void Trail(Weapon w, float dash)
        {
            float a = Mathf.Cos(Stride * Mathf.PI * 2f) * (1f - dash), flutter = Mathf.Sin(clock * 21f) * 0.012f * dash;
            to.FistL = Vector3.Lerp(V(-0.23f, -0.23f - 0.05f * Mathf.Abs(a), 0.12f + 0.26f * a), V(-0.3f, -0.1f + flutter, -0.44f), dash);
            to.FistR = Vector3.Lerp(V(0.25f, -0.28f, -0.02f - 0.16f * a), V(0.3f, -0.12f - flutter, -0.42f), dash);
            to.HoldL = Hold(Vector3.Lerp(V(0.2f, 0.6f, 0.8f), V(-0.1f, 0.1f, -1f), dash), V(0.3f, -1f, 0.2f));
            to.ElbowL = Vector3.Lerp(V(-0.4f, -0.4f, -0.9f), V(-0.5f, -0.6f, 0.3f), dash); to.ElbowR = Vector3.Lerp(V(0.4f, -0.4f, -0.9f), V(0.5f, -0.6f, 0.3f), dash);
            switch (w)
            {
                case Weapon.Katana: to.HoldR = Hold(Vector3.Lerp(V(0.28f, 0.1f, -0.95f), V(0.22f, 0.16f, -0.96f), dash), V(0.1f, -1f, -0.1f)); break;
                case Weapon.Bo: to.HoldR = Hold(Vector3.Lerp(V(0.12f, 0.24f, 0.96f), V(0.06f, 0.1f, -1f), dash), V(0f, -1f, 0.2f)); break;
                default:
                    to.HoldR = Hold(Vector3.Lerp(V(0.1f, -0.15f, -1f), V(0.12f, 0.1f, -1f), dash), V(0f, -1f, 0.1f));
                    to.HoldL = Hold(Vector3.Lerp(V(-0.1f, -0.15f, -1f), V(-0.12f, 0.1f, -1f), dash), V(0f, -1f, 0.1f));
                    break;
            }
        }

        void Spread(Figure f, Weapon w)
        {
            float rise = Mathf.InverseLerp(7f, -10f, f.Vel.y), tremble = Mathf.Sin(clock * 9f) * 0.02f * rise;
            Trail(w, 1f);
            to.FistL = Vector3.Lerp(V(-0.34f, -0.14f, -0.2f), V(-0.46f, 0.16f + tremble, 0.02f), rise); to.FistR = Vector3.Lerp(V(0.32f, -0.2f, -0.16f), V(0.44f, 0.08f - tremble, -0.04f), rise);
            to.ElbowL = V(-0.3f, -0.6f, -0.7f); to.ElbowR = V(0.3f, -0.6f, -0.7f);
        }

        void Balance(Figure f, Weapon w)
        {
            float sway = Mathf.Sin(clock * 2.1f) * 0.06f + Mathf.Sin(clock * 3.7f) * 0.04f;
            var line = f.LineOn >= 0 && f.LineOn < place.Lines.Count ? place.Lines[f.LineOn] : null;
            if (w == Weapon.Bo && (line == null || !line.Perch))
            {
                // Across it, like a rope walker's pole
                to.FistR = V(0.27f, -0.26f, 0.24f); to.HoldR = Hold(V(-1f, sway * 1.6f, 0f), V(0f, -0.4f, 0.9f)); to.Both = 1f; to.Apart = 0.54f;
                to.FistL = V(-0.27f, -0.26f, 0.24f); to.HoldL = to.HoldR;
                return;
            }
            Trail(w, 1f);
            if (line != null && line.Perch)
            {
                to.FistL = V(-0.06f, -0.42f, 0.3f); to.HoldL = Hold(V(1f, 0f, 0f), V(0f, -1f, 0f)); // down between its feet
                to.FistR = V(0.42f, -0.1f, -0.24f);
                return;
            }
            to.FistL = V(-0.55f, 0.1f - sway, 0.05f); to.FistR = V(0.55f, 0.1f + sway, 0.05f);
            to.ElbowL = V(0f, -1f, -0.3f); to.ElbowR = V(0f, -1f, -0.3f);
            to.HoldL = Hold(V(0f, 0.3f, 1f), V(-0.4f, -1f, 0f));
        }

        void OnWalls(Figure f)
        {
            to.Stow = 1f;
            // What it holds on to, seen from the chest
            Quaternion body = Quaternion.Euler(0f, f.Face, 0f) * to.Whole;
            Vector3 top = to.Hips + to.HipsTurn * V(0f, 0.13f, 0f) + to.Chest * V(0f, 0.16f, 0f), pivot = V(0f, 0.95f, 0f);
            Vector3 Mine(Vector3 world) => Quaternion.Inverse(to.Chest) * (Quaternion.Inverse(body) * (world - f.Pos - Quaternion.Euler(0f, f.Face, 0f) * (pivot + to.Shift)) + pivot - top);
            Vector3 wall = f.Wall == Vector3.zero ? -Solid.Dir(f.Face) : f.Wall, along = Vector3.Cross(up, wall).normalized;
            if (Vector3.Dot(along, Solid.Dir(f.Face + 90f)) < 0f) along = -along;
            float a = Mathf.Sin(climb * Mathf.PI * 2f);
            to.HoldL = Hold(V(1f, 0.1f, 0f), V(0f, 0.6f, 0.8f)); to.HoldR = Hold(V(-1f, 0.1f, 0f), V(0f, 0.6f, 0.8f));
            to.ElbowL = V(-0.8f, -0.8f, -0.2f); to.ElbowR = V(0.8f, -0.8f, -0.2f);
            switch (f.Mode)
            {
                case Mode.Hang:
                    to.FistL = Mine(f.Grip - along * (0.21f + 0.06f * a) + up * 0.02f); to.FistR = Mine(f.Grip + along * (0.21f - 0.06f * a) + up * 0.02f);
                    break;
                case Mode.WallUp:
                    to.FistR = Mine(f.Pos - wall * 0.27f + along * 0.17f + up * (1.62f - 0.26f * a)); to.FistL = Mine(f.Pos - wall * 0.27f - along * 0.17f + up * (1.62f + 0.26f * a));
                    break;
                case Mode.WallSlide:
                    to.FistR = Mine(f.Pos - wall * 0.27f + along * 0.24f + up * 1.72f); to.FistL = Mine(f.Pos - wall * 0.27f - along * 0.2f + up * 1.45f);
                    break;
                case Mode.Hook:
                    to.FistL = Mine(f.Pos + up * 1.2f + (f.Grip - f.Pos - up * 1.2f).normalized * 0.75f); to.HoldL = Hold(Quaternion.Inverse(to.Chest) * Quaternion.Inverse(body) * (f.Grip - f.Pos).normalized, V(0f, -0.5f, 1f));
                    to.FistR = V(0.26f, -0.3f, 0.06f);
                    break;
                default:
                    if (f.Way == Way.Vault)
                    {
                        to.FistL = Mine(f.Grip - along * 0.1f); to.HoldL = Hold(V(1f, 0f, 0f), V(0f, -1f, 0f)); to.ElbowL = V(-0.8f, 0f, -0.6f);
                        to.FistR = V(0.42f, 0.02f, -0.05f); to.Stow = 0f;
                        to.HoldR = Hold(V(0.3f, 0.2f, -0.9f), V(0f, -1f, 0f));
                        if (f.Done > 0.6f) to.FistL = Vector3.Lerp(to.FistL, V(-0.36f, -0.1f, 0f), Ease((f.Done - 0.6f) / 0.3f));
                        break;
                    }
                    float let = Ease(Part(f.Done, 0.66f, 0.95f)) * (f.Way == Way.DropToHang ? 0f : 1f);
                    to.FistL = Vector3.Lerp(Mine(f.Grip - along * 0.2f + up * 0.02f), V(-0.26f, -0.24f, 0.14f), let); to.FistR = Vector3.Lerp(Mine(f.Grip + along * 0.2f + up * 0.02f), V(0.26f, -0.24f, 0.14f), let);
                    break;
            }
        }

        void Guard(Weapon w)
        {
            float t = Mathf.Sin(clock * 13f) * 0.004f;
            switch (w)
            {
                case Weapon.Katana:
                    to.FistR = V(0.23f, 0.03f + t, 0.36f); to.HoldR = Hold(V(-0.86f, 0.46f, 0.2f), V(0.1f, -0.2f, 1f)); to.Both = 1f;
                    to.FistL = V(0.3f, 0f, 0.3f); to.HoldL = to.HoldR;
                    break;
                case Weapon.Bo:
                    to.FistR = V(0.3f, 0.02f + t, 0.38f); to.HoldR = Hold(V(-1f, 0.2f, 0.02f), V(0f, -0.2f, 1f)); to.Both = 1f; to.Apart = 0.6f;
                    to.FistL = V(-0.3f, 0.1f, 0.38f); to.HoldL = to.HoldR;
                    break;
                default:
                    to.FistR = V(-0.04f, 0.04f + t, 0.4f); to.HoldR = Hold(V(-0.5f, 0.84f, 0.18f), V(-0.1f, -0.25f, 1f)); to.ElbowR = V(0.9f, -0.5f, 0f);
                    to.FistL = V(0.05f, 0.01f - t, 0.35f); to.HoldL = Hold(V(0.5f, 0.84f, 0.18f), V(0.1f, -0.25f, 1f)); to.ElbowL = V(-0.9f, -0.5f, 0f);
                    break;
            }
        }

        // ------------------------------------------------------------------ blows

        /// <summary>
        /// A cut: fist and blade go round a point before the chest, in a plane. at: where the fist is on it (degrees, 0 straight
        /// ahead, more is to its right); lag: how far the blade trails; tilt: how much higher the plane is on the right.
        /// </summary>
        void Swing(float at, float lag, float tilt, float reach, Vector3 middle, float way)
        {
            Vector3 side = V(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad), 0f);
            Vector3 Out(float a) => fwd * Mathf.Cos(a * Mathf.Deg2Rad) + side * Mathf.Sin(a * Mathf.Deg2Rad);
            Quaternion back = Quaternion.Inverse(to.Chest);
            to.FistR = back * (middle + Out(at) * reach);
            to.HoldR = back * Hold(Out(at + lag), Out(at + lag + 90f) * way);
        }

        /// <summary>From `from` to `end` with a blow's own timing: drawn back, let go, and carried through.</summary>
        static float Go(Blow b, float t, float from, float end, out float loose)
        {
            float way = Mathf.Sign(end - from), wind = Ease(Part(t, 0f, b.Wind * 0.75f)), hit = Part(t, b.Wind * 0.75f, b.Wind + b.Live), on = 1f - Mathf.Exp(-9f * Mathf.Max(0f, t - b.Wind - b.Live));
            loose = hit;
            return Mathf.Lerp(from + way * 30f * (1f - wind), from, wind) + (end - from) * (1f - (1f - hit) * (1f - hit)) + way * 16f * on;
        }

        void Cut(Figure f)
        {
            var b = f.Blow;
            float t = f.ActFor, back = Ease(Part(t, b.Whole - b.Rest * 0.6f, b.Whole)), at, loose;
            to.Whole = Quaternion.identity;
            if (f.Kit.Weapon == Weapon.Sai) Stab(f, b, t);
            else
            {
                bool bo = f.Kit.Weapon == Weapon.Bo;
                to.Both = 1f;
                float reach = bo ? 0.2f : 0.4f;
                Vector3 middle = bo ? V(0.05f, -0.14f, 0.12f) : V(0.02f, -0.08f, 0.02f);
                switch (f.Step)
                {
                    case 0: // down across, from its right shoulder
                        at = Go(b, t, 112f, -78f, out loose);
                        to.Chest = E(9f + 8f * loose, at * 0.42f, -7f * loose); Swing(at, Mathf.Lerp(58f, -12f, loose), 34f, reach, middle, -1f);
                        break;
                    case 1: // and back, level
                        at = Go(b, t, -108f, 88f, out loose);
                        to.Chest = E(8f, at * 0.42f, 5f * loose); Swing(at, Mathf.Lerp(-54f, 12f, loose), 8f, reach, middle, 1f);
                        break;
                    default: // from over its head
                        at = Go(b, t, 128f, -28f, out loose);
                        to.Chest = E(Mathf.Lerp(-12f, 26f, loose), 8f * (1f - loose)); Swing(at, Mathf.Lerp(52f, 6f, loose), 84f, bo ? 0.26f : 0.42f, middle, -1f);
                        break;
                }
                to.FistL = to.FistR; to.HoldL = to.HoldR;
            }
            if (back <= 0f) return;
            other.Set(to);
            Ready(f.Kit.Weapon);
            to.Chest = E(6f, -10f);
            float both = other.Both;
            other.Mix(other, to, back);
            to.Set(other);
            to.Both = both;
        }

        /// <summary>A hand's way in a stab: from beside the ribs to as far as the arm goes.</summary>
        static Vector3 Jab(float side, float draw, float hit) => Vector3.Lerp(Vector3.Lerp(V(side * 0.17f, -0.08f, 0.32f), V(side * 0.24f, -0.14f, 0.0f), draw), V(side * 0.03f, 0.1f, 0.6f), hit);

        void Stab(Figure f, Blow b, float t)
        {
            float draw = Ease(Part(t, 0f, b.Wind * 0.8f)), hit = Ease(Part(t, b.Wind * 0.7f, b.Wind + b.Live * 0.6f));
            Ready(Weapon.Sai);
            Vector3 point = V(0f, 0.05f, 1f), edge = V(0f, -1f, 0.05f);
            if (f.Step == 3)
            {
                // Both, from above
                to.Chest = E(Mathf.Lerp(-10f * draw, 24f, hit));
                Vector3 high = V(0.2f, 0.42f, 0.06f), end = V(0.09f, -0.06f, 0.56f), p = Vector3.Lerp(Vector3.Lerp(V(0.17f, -0.05f, 0.34f), high, draw), end, hit);
                to.FistR = p; to.FistL = V(-p.x, p.y, p.z);
                to.HoldR = to.HoldL = Hold(Vector3.Lerp(V(0f, 0.7f, -0.6f), V(0f, -0.45f, 0.9f), hit), Vector3.Lerp(V(0f, 0.6f, 0.7f), V(0f, -0.9f, -0.45f), hit));
                return;
            }
            bool left = f.Step == 1;
            float s = left ? -1f : 1f;
            to.Chest = E(10f * hit, s * Mathf.Lerp(24f * draw, -34f, hit));
            Vector3 fist = Jab(s, draw, hit);
            if (f.Step == 2) fist += V(0.16f * Mathf.Sin(Mathf.PI * hit), -0.1f, 0f); // the third comes in from the side
            if (left) { to.FistL = fist; to.HoldL = Hold(point, edge); to.FistR = V(0.2f, 0.02f, 0.2f); }
            else { to.FistR = fist; to.HoldR = Hold(point, edge); to.FistL = V(-0.2f, 0.02f, 0.2f); }
        }

        void Heavy(Figure f)
        {
            var b = f.Blow;
            float t = f.ActFor, wind = Ease(Part(t, 0f, b.Wind * 0.7f)), hit = Ease(Part(t, b.Wind * 0.82f, b.Wind + b.Live * 0.4f)), back = Ease(Part(t, b.Whole - b.Rest * 0.6f, b.Whole));
            Ready(f.Kit.Weapon);
            switch (f.Kit.Weapon)
            {
                case Weapon.Katana: // drawn back level with its eyes, and home
                    to.Chest = E(Mathf.Lerp(4f, 16f, hit), Mathf.Lerp(52f * wind, -26f, hit));
                    Quaternion flat = Quaternion.Inverse(to.Chest);
                    Vector3 drawn = flat * V(0.24f, 0.1f, -0.1f), home = flat * V(0.06f, 0.06f, 0.62f);
                    to.FistR = Vector3.Lerp(Vector3.Lerp(to.FistR, drawn, wind), home, hit);
                    to.HoldR = Quaternion.Slerp(to.HoldR, flat * Hold(V(-0.03f, 0.02f, 1f), V(0.94f, -0.34f, 0f)), Mathf.Max(wind, hit));
                    to.FistL = to.FistR; to.Both = 1f;
                    break;
                case Weapon.Bo: // all the way round, three times, held by its end
                    float round = Part(t, b.Wind * 0.8f, b.Wind + b.Live), turn = 1080f * round;
                    to.Whole = E(0f, -turn);
                    to.Chest = E(12f, Mathf.Lerp(50f * wind, -20f, Ease(round * 4f)));
                    Quaternion level = Quaternion.Inverse(to.Chest);
                    float pitch = Mathf.Lerp(20f, -6f, round);
                    to.FistR = Vector3.Lerp(to.FistR, level * V(0.1f, -0.1f, 0.36f), wind);
                    to.HoldR = Quaternion.Slerp(to.HoldR, level * Hold(E(pitch) * V(-0.12f, 0f, 1f), V(-1f, 0f, 0f)), wind);
                    to.Apart = Mathf.Lerp(0.45f, 0.2f, wind); to.Both = 1f; to.FistL = to.FistR; to.HoldL = to.HoldR;
                    break;
                default: // crossed to catch a blade; then both home
                    float cross = Ease(Part(t, 0f, 0.08f));
                    to.Chest = E(Mathf.Lerp(-4f, 20f, hit));
                    to.FistR = Vector3.Lerp(Vector3.Lerp(to.FistR, V(-0.05f, 0.1f, 0.36f), cross), V(0.1f, 0.04f, 0.6f), hit); to.FistL = Vector3.Lerp(Vector3.Lerp(to.FistL, V(0.05f, 0.08f, 0.32f), cross), V(-0.1f, 0.04f, 0.6f), hit);
                    to.HoldR = Quaternion.Slerp(Hold(V(-0.6f, 0.76f, 0.25f), V(0f, -0.3f, 1f)), Hold(V(-0.05f, 0f, 1f), V(0f, -1f, 0f)), hit); to.HoldL = Quaternion.Slerp(Hold(V(0.6f, 0.76f, 0.25f), V(0f, -0.3f, 1f)), Hold(V(0.05f, 0f, 1f), V(0f, -1f, 0f)), hit);
                    break;
            }
            if (back <= 0f) return;
            other.Set(to);
            Ready(f.Kit.Weapon);
            to.Chest = E(6f, -10f);
            to.Whole = Quaternion.identity;
            if (f.Kit.Weapon == Weapon.Bo) other.Whole = Quaternion.identity;
            to.Apart = f.Kit.Weapon == Weapon.Bo ? 0.45f : -0.14f;
            other.Mix(other, to, back);
            to.Set(other);
        }

        /// <summary>From behind: a hand over the mouth, and the blade.</summary>
        void Kill(Figure f)
        {
            float t = f.ActFor, take = Ease(t / 0.16f), stab = Ease(Part(t, 0.3f, 0.42f)), pull = Ease(Part(t, 0.78f, 0.95f));
            Ready(f.Kit.Weapon);
            to.Both = 0f;
            to.Chest = E(6f + 8f * stab, Mathf.Lerp(38f * take, -4f, stab) + 22f * pull);
            Quaternion flat = Quaternion.Inverse(to.Chest);
            to.FistL = Vector3.Lerp(to.FistL, flat * V(-0.02f, 0.26f, 0.5f), take * (1f - pull)); to.HoldL = Hold(V(1f, 0f, 0f), V(0f, 0f, 1f)); to.ElbowL = V(-1f, 0f, 0f);
            Vector3 drawn = f.Kit.Weapon == Weapon.Bo ? V(0.3f, 0.3f, 0f) : V(0.3f, -0.2f, -0.18f), home = f.Kit.Weapon == Weapon.Bo ? V(0.12f, 0.3f, 0.5f) : V(0.16f, -0.12f, 0.36f);
            to.FistR = Vector3.Lerp(to.FistR, flat * Vector3.Lerp(Vector3.Lerp(drawn, home, stab), drawn, pull * 0.8f), take);
            to.HoldR = Quaternion.Slerp(to.HoldR, flat * Hold(f.Kit.Weapon == Weapon.Bo ? V(-0.9f, 0.3f, 0.3f) : V(-0.08f, 0.12f, 1f), V(0f, -1f, 0.1f)), take);
        }

        void Broken(Figure f)
        {
            // Its guard is gone: arms flung wide, staggering
            float t = f.ActFor, open = Mathf.Exp(-1.3f * t), w = Mathf.Sin(t * 9f) * open;
            Ready(f.Kit.Weapon);
            to.Both = 0f;
            to.Chest = E(-24f * open + 10f * (1f - open), 14f * w, 8f * w);
            to.Hips += V(0.03f * w, -0.08f, -0.06f * open);
            to.FistR = Vector3.Lerp(V(0.3f, -0.34f, 0.12f), V(0.52f, 0.2f, 0.02f), open); to.HoldR = Hold(V(0.6f, 0.5f - 0.7f * (1f - open), 0.4f), V(0.3f, -0.6f, 0.6f));
            to.FistL = Vector3.Lerp(V(-0.28f, -0.36f, 0.1f), V(-0.52f, 0.14f, 0.04f), open); to.HoldL = Hold(V(-0.6f, 0.4f - 0.6f * (1f - open), 0.5f), V(-0.3f, -0.6f, 0.6f));
        }

        /// <summary>Hit. After a parry, which it takes far longer to get over, its weapon is flung out wide, and then hangs.</summary>
        void Reel(Figure f)
        {
            float t = f.ActFor, k = Mathf.Exp(-3.2f * t), wide = Mathf.InverseLerp(0.6f, 1.1f, f.Stun), sag = wide * Ease((t - 0.25f) / 0.35f) * (1f - Ease(Part(t, f.Stun - 0.25f, f.Stun)));
            Ready(f.Kit.Weapon);
            to.Both = 0f;
            Vector3 flung = Vector3.Lerp(V(0.32f, -0.2f + 0.12f * k, 0.2f), V(0.5f, 0.26f, -0.02f), wide), points = Vector3.Lerp(V(0.35f, 0.2f, 0.9f), V(0.8f, 0.7f, -0.3f), wide);
            to.FistR = Vector3.Lerp(flung, V(0.3f, -0.42f, 0.14f), sag); to.FistL = Vector3.Lerp(V(-0.3f, -0.12f + 0.14f * k, 0.24f), V(-0.2f, -0.44f, 0.24f), sag);
            to.HoldR = Hold(Vector3.Lerp(points, V(0.25f, -0.35f, 0.9f), sag), V(0f, -0.95f, 0.2f)); to.HoldL = Hold(V(-0.35f, 0.4f, 0.8f), V(0f, -0.9f, 0.4f));
            to.Chest = to.Chest * E(-14f * wide * k + 20f * sag + 3f * sag * Mathf.Sin(t * 9f), 26f * wide * (1f - sag) * (1f - k * 0.5f));
        }

        /// <summary>Nothing holds the arms up any more. What it had in its hand stays there, flat on the ground.</summary>
        void Limp(Figure f)
        {
            to.Both = 0f;
            float t = f.ActFor;
            if (f.Act == Act.Killed)
            {
                // One hand at what is over its mouth, until there's no strength left in it
                float weak = Ease(Part(t, 0.45f, 0.8f)), held = Ease(t / 0.15f);
                to.FistL = Vector3.Lerp(Vector3.Lerp(V(-0.2f, -0.1f, 0.3f), V(-0.1f, 0.2f, 0.24f), held), V(-0.3f, -0.4f, 0.02f), weak); to.FistR = Vector3.Lerp(V(0.36f, -0.02f, 0.22f), V(0.27f, -0.46f, 0.05f), weak);
                to.HoldL = Hold(V(0.3f, 0.9f, 0.2f), V(0f, -0.2f, 1f)); to.HoldR = Hold(Vector3.Lerp(V(0.7f, 0.4f, 0.5f), V(0.15f, -0.75f, 0.6f), weak), V(0f, -0.5f, 0.8f));
                to.ElbowL = V(-0.9f, -0.5f, 0f); to.ElbowR = V(0.6f, -0.6f, -0.4f);
                to.Head = to.Chest * E(Mathf.Lerp(-16f, 26f, weak), 0f, 8f * weak);
                return;
            }
            bool face = falls > 0f;
            float down = Ease((t - (face ? 0.3f : 0.05f)) / 0.32f) * (f.Alive ? 1f - Ease(Part(t, f.Stun - 0.4f, f.Stun - 0.1f)) : 1f), low = face ? 0.075f : -0.055f; // where the ground is, seen from the chest
            to.FistR = Vector3.Lerp(V(0.36f, 0f, 0.16f), face ? V(0.36f, 0.28f, low) : V(0.5f, 0f, low), down); to.FistL = Vector3.Lerp(V(-0.38f, 0.08f, 0.14f), face ? V(-0.3f, -0.36f, low - 0.02f) : V(-0.42f, 0.26f, low), down);
            to.ElbowR = face ? V(0.8f, -0.2f, 0f) : V(0.4f, -0.8f, -0.2f); to.ElbowL = V(-0.8f, 0.1f, face ? 0f : -0.2f);
            to.HoldR = Hold(Vector3.Lerp(V(0.5f, 0.7f, 0.3f), face ? V(-0.35f, 0.9f, 0f) : V(0.3f, 0.95f, 0f), down), V(0.9f, -0.3f, 0.1f)); to.HoldL = Hold(Vector3.Lerp(V(-0.4f, 0.8f, 0.3f), V(-0.3f, face ? -0.95f : 0.95f, 0f), down), V(-0.9f, -0.3f, 0.1f));
            to.Head = to.Chest * (face ? E(Mathf.Lerp(24f, -8f, down), 34f * down, 6f * down) : E(Mathf.Lerp(26f, 2f, down), -28f * down));
        }

        // ------------------------------------------------------------------ tools, with the left hand

        void Throw(Figure f)
        {
            float t = f.ActFor, wind = Ease(t / (Rules.ThrowAt * 0.8f)), let = Ease(Part(t, Rules.ThrowAt * 0.7f, Rules.ThrowAt + 0.05f)), over = Ease(Part(t, Rules.ThrowTime - 0.12f, Rules.ThrowTime));
            to.Both = 0f;
            Vector3 end = V(0.04f, 0f, 0.56f), back = V(-0.3f, 0.3f, -0.1f);
            float turn = -30f, low = 0f;
            switch (f.Throws)
            {
                case Tool.Blowpipe:
                    to.FistL = V(-0.02f, 0.3f, 0.34f); to.HoldL = Hold(V(0.02f, 0.04f, 1f), V(0f, -1f, 0f)); to.ElbowL = V(-1f, -0.4f, 0f);
                    to.Chest = to.Chest * E(-6f * Mathf.Sin(Mathf.PI * t / Rules.ThrowTime));
                    return;
                case Tool.Caltrops: back = V(-0.36f, -0.24f, -0.2f); end = V(0.1f, -0.2f, 0.5f); low = 14f; break;
                case Tool.Firecrackers: back = V(-0.34f, 0.06f, -0.24f); end = V(0f, 0.2f, 0.54f); break;
                case Tool.Double: back = V(-0.12f, 0.1f, 0.3f); end = V(-0.02f, 0.12f, 0.28f); turn = 0f; break;
            }
            Vector3 aim = V(0f, Mathf.Sin(f.Pitch * Mathf.Deg2Rad) * 0.4f, 0f);
            to.Chest = to.Chest * E(low * let, Mathf.Lerp(turn * wind, -turn * 0.9f, let) * (1f - over));
            to.FistL = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(to.FistL, back, wind), end + aim, let), V(-0.18f, -0.2f, 0.26f), over);
            to.HoldL = Hold(Vector3.Lerp(V(0f, 0.9f, -0.3f), V(0f, 0f, 1f), let), Vector3.Lerp(V(0f, 0.3f, 0.9f), V(0.2f, -1f, 0f), let));
        }

        void Cast(Figure f)
        {
            // Straight down at its feet
            float t = f.ActFor / 0.32f, wind = Ease(t / 0.35f), let = Ease(Part(t, 0.3f, 0.6f));
            to.Both = 0f;
            to.Chest = to.Chest * E(34f * let);
            to.Hips.y -= 0.14f * let;
            to.FistL = Vector3.Lerp(Vector3.Lerp(to.FistL, V(-0.22f, 0.42f, 0.1f), wind), V(-0.14f, -0.42f, 0.34f), let);
            to.HoldL = Hold(V(0f, 0.2f, 1f), V(0f, -1f, 0.2f));
        }

        // ------------------------------------------------------------------ and over all of it

        /// <summary>It looks where its owner does, as far as its neck goes.</summary>
        void Look(Figure f)
        {
            if (!f.Alive || f.Act == Act.Downed) return; // see Limp
            if (flip < 0.62f && f.Mode == Mode.Air || f.Mode == Mode.Roll) { to.Head = to.Chest * E(24f); return; }
            Quaternion world = Quaternion.Inverse(Quaternion.Euler(0f, f.Face, 0f) * to.Whole) * Quaternion.Euler(-f.Pitch * 0.75f, f.Yaw, 0f);
            if (f.Kit.Weapon == Weapon.Bo && f.Act == Act.Heavy) world = Quaternion.identity;
            to.Head = Quaternion.RotateTowards(to.Chest, world, 68f);
        }

        void Struck(Figure f, float dt)
        {
            dt = Mathf.Min(dt, 0.033f);
            knockSpeed += (-knock * 160f - knockSpeed * 15f) * dt;
            knock += knockSpeed * dt;
            if (!f.Alive) return;
            Quaternion q = E(Mathf.Clamp(knock.x, -1f, 1f) * 34f, 0f, -Mathf.Clamp(knock.y, -1f, 1f) * 30f);
            to.Chest = q * to.Chest;
            to.Head = Quaternion.Slerp(Quaternion.identity, q, 0.7f) * to.Head;
        }
    }
}
