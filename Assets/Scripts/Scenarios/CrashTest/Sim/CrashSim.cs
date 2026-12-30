using System;
using UnityEngine;

namespace Crash.Sim
{
    /// <summary>
    /// The whole fight, with nothing on screen: two people with a knife and a small shield each, among the dummies.
    /// Step it 60 times a second. CrashState copies out what the picture needs.
    /// </summary>
    public sealed class CrashSim
    {
        public const int Kept = 12;

        public readonly Fighter[] Fighters = { new Fighter(), new Fighter() };
        public readonly Pose[] Poses = { new Pose(), new Pose() };
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>What only the rules need to know about each fighter.</summary>
        sealed class Mind
        {
            public bool Fire, Hold, Aim, Winded;
            /// <summary>A click that is still waiting for the hand to be free, for how much longer, and how late what they clicked on was.</summary>
            public float Asked, Late;
            /// <summary>How short of breath they were when the jab began, 0 to 1.</summary>
            public float Short;
            public float Rest, Slow, Seed, Shove;
            public Vector2 Push;
            // The jab under way.
            public Vector3 Goal, From, FromBlade; // Goal is out in the room; the others as the fighter sees them
            public int OnPart, OnBone;            // what was clicked: a part of the rival, or -1
            public Vector3 OnSpot;
            public bool OnKnife, OnShield, Struck, Parry;
            public Vector3 Bounce;
            /// <summary>Where their eyes and the shoulder of their knife arm are, as they see it.</summary>
            public Vector3 Eye, Shoulder;
            /// <summary>Where they stood when their bones were last worked out.</summary>
            public Vector2 Stood;
            /// <summary>How long they won't stumble again, and the last run of the sled that hit them.</summary>
            public float Steady;
            public int Run = -1;
        }
        readonly Mind[] minds = { new Mind { Seed = 1.3f }, new Mind { Seed = 7.9f } };

        public CrashSim(int seed)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = Fighters[i];
                f.At = Lab.Start(i);
                f.Yaw = f.AimYaw = i == 0 ? 90f : -90f;
                f.Pitch = f.AimPitch = -8f;
                minds[i].Seed += seed % 1000 * 0.37f;
                for (int k = 0; k < 2; k++) { Hands(i, 0f, true); Stand(i); }
            }
        }

        void Tell(Happening kind, int who, Vector3 at, int what = 0, Vector3 way = default, int bone = 0, Vector3 spot = default)
        {
            Moments[MomentCount % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way, Bone = bone, Spot = spot };
            MomentCount++;
        }

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            if (Outcome != 0) { Settle(dt); return; }
            Clock -= dt;
            Drive(0, a, dt);
            Drive(1, b, dt);
            Separate(dt);
            Sled(dt);
            for (int i = 0; i < 2; i++) Hands(i, dt, false); // both see each other as they were
            for (int i = 0; i < 2; i++) Stand(i);
            Remember();
            Strike(dt);
            Judge();
        }

        void Stand(int who)
        {
            Poses[who].Take(Fighters[who], Time);
            minds[who].Eye = Fighters[who].In(Poses[who].Eye);
            minds[who].Shoulder = Fighters[who].In(Poses[who].From[(int)(Fighters[who].KnifeHand > 0 ? Bone.ArmR : Bone.ArmL)]);
            minds[who].Stood = Fighters[who].At;
        }

        // The last half second, for whoever sees things late: see Pad.Saw.
        const int Past = 32;
        readonly Pose[][] past = new Pose[Past][];
        readonly float[] pastTime = new float[Past];
        int steps;

        void Remember()
        {
            int n = steps++ % Past;
            past[n] ??= new[] { new Pose(), new Pose() };
            pastTime[n] = Time;
            for (int i = 0; i < 2; i++) past[n][i].Copy(Poses[i]);
        }

        /// <summary>Where everybody was that long ago, or as far back as is known.</summary>
        Pose[] Before(float late, out float time)
        {
            time = Time;
            if (late <= 0f || steps == 0) return Poses;
            int back = 1;
            while (back < Mathf.Min(steps, Past) && pastTime[(steps - back) % Past] > Time - late) back++;
            time = pastTime[(steps - back) % Past];
            return past[(steps - back) % Past];
        }

        /// <summary>Where a place on one of someone's bones is by now: they may have moved since their bones were worked out.</summary>
        Vector3 Spot(int who, int bone, Vector3 spot) => Poses[who].World(bone, spot) + Moved(who);
        Vector3 Moved(int who) { var d = Fighters[who].At - minds[who].Stood; return new Vector3(d.x, 0f, d.y); }

        /// <summary>It's over: whoever lost goes down.</summary>
        void Settle(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = Fighters[i];
                bool lost = Outcome == 2 - i && (f.Vitals <= 0f || f.Unarmed);
                f.Going = Vector2.zero;
                f.Flinch = Mathf.MoveTowards(f.Flinch, 0f, dt * 3f);
                f.Guard = Mathf.MoveTowards(f.Guard, 0f, dt * 4f);
                f.Stage = Stage.Ready;
                f.Stumble = Mathf.MoveTowards(f.Stumble, 0f, dt);
                if (lost) f.Fall = Mathf.MoveTowards(f.Fall, 1f, dt / 1.1f);
                Hands(i, dt, false);
                Stand(i);
            }
        }

        // ---------------------------------------------------------------- moving and looking

        /// <summary>How much of their speed someone's legs still have.</summary>
        public static float Legs(Fighter f)
        {
            float k = 1f;
            foreach (float hurt in new[] { f.LegR, f.LegL }) k *= hurt >= 1f ? Rules.LostLeg : 1f - Rules.LegSlow * hurt;
            return f.Kneels ? Rules.KneesSpeed / Rules.WalkSpeed : k;
        }

        void Drive(int who, Pad pad, float dt)
        {
            var f = Fighters[who];
            var m = minds[who];

            // The pointer goes where the mouse goes; the view trails it.
            f.AimYaw = Mathf.Repeat(f.AimYaw + pad.Look.x + 180f, 360f) - 180f;
            f.AimPitch = Mathf.Clamp(f.AimPitch + pad.Look.y, -Rules.LookDown, Rules.LookUp);
            float ox = Mathf.DeltaAngle(f.Yaw, f.AimYaw), oy = f.AimPitch - f.Pitch, follow = 1f - Mathf.Exp(-Rules.Follow * dt);
            f.Yaw = Mathf.Repeat(f.Yaw + Trail(ox, Rules.SoftX, Rules.HardX, follow) + 180f, 360f) - 180f;
            f.Pitch += Trail(oy, Rules.SoftY, Rules.HardY, follow);

            // Standing up and ducking.
            f.Low = Mathf.MoveTowards(f.Low, pad.Crouch || f.Kneels ? 1f : 0f, dt / Rules.CrouchTime);
            f.Flinch = Mathf.MoveTowards(f.Flinch, 0f, dt * 3.2f);
            f.Swap = Mathf.Max(0f, f.Swap - dt);
            f.Broken = Mathf.Max(0f, f.Broken - dt);
            m.Slow = Mathf.Max(0f, m.Slow - dt);
            f.Stumble = Mathf.Max(0f, f.Stumble - dt);
            m.Steady = Mathf.Max(0f, m.Steady - dt);

            // Going somewhere.
            var want = Vector2.ClampMagnitude(pad.Move, 1f);
            Vector2 ahead = Geo.Flat(Geo.Heading(f.Yaw)), right = new Vector2(ahead.y, -ahead.x);
            bool able = f.LegR < Rules.SprintHurt && f.LegL < Rules.SprintHurt && f.Low < 0.3f && f.Stumble <= 0f && want.y > 0.3f && !pad.Aim && f.Stage == Stage.Ready && !m.Winded;
            f.Sprinting = pad.Sprint && able && f.Stamina > 0f;
            if (f.Sprinting)
            {
                f.Stamina -= dt / Rules.SprintTime;
                m.Rest = Rules.RestWait;
                if (f.Stamina <= 0f) { f.Stamina = 0f; m.Winded = true; Tell(Happening.Winded, who, Poses[who].Eye); }
            }
            else if ((m.Rest -= dt) <= 0f) f.Stamina = Mathf.Min(1f, f.Stamina + dt / Rules.RestTime * (f.Guard > 0.5f ? 0.35f : 1f));
            if (m.Winded && f.Stamina > 0.35f && !pad.Sprint) m.Winded = false;

            float speed = Rules.WalkSpeed * Legs(f) * Mathf.Lerp(1f, Rules.CrouchFactor, f.Kneels ? 0f : f.Low) * Mathf.Lerp(1f, Rules.GuardFactor, f.Guard);
            if (f.Sprinting) speed *= Rules.SprintFactor;
            if (f.Stage != Stage.Ready) speed *= Rules.JabFactor;
            if (f.Stumble > 0f) speed *= Rules.StumbleSlow; else if (m.Slow > 0f) speed *= 0.6f;
            // A hurt leg won't carry the weight for long: slow on that one, quick on the other.
            float phase = f.Stride, limp = Mathf.Min(1f, f.LegR) * Mathf.Max(0f, Mathf.Cos(phase)) + Mathf.Min(1f, f.LegL) * Mathf.Max(0f, -Mathf.Cos(phase));
            speed *= 1f - 0.5f * limp;
            var go = ahead * want.y * (want.y < 0f ? Rules.BackFactor : 1f) + right * want.x * Rules.SideFactor;
            // A little step into every jab.
            var goal = go * speed + m.Push;
            m.Push = Vector2.MoveTowards(m.Push, Vector2.zero, dt * 9f);
            f.Going = Vector2.MoveTowards(f.Going, goal, dt * (goal.sqrMagnitude > f.Going.sqrMagnitude ? 14f : 18f));
            f.At += f.Going * dt;

            float walked = f.Going.magnitude, before = f.Stride;
            if (walked > 0.15f)
            {
                // The faster, the longer the strides; hurt or crouched, the shorter.
                float reach = 0.3f * Mathf.Clamp(walked / 2.2f, 0.35f, 1.1f);
                f.Stride += Mathf.PI * walked / (2f * reach) * dt * 0.62f;
                int foot = Mathf.FloorToInt(f.Stride / Mathf.PI + 0.5f);
                if (foot != Mathf.FloorToInt(before / Mathf.PI + 0.5f))
                {
                    bool onRight = (foot & 1) == 0;
                    float hurt = onRight ? f.LegR : f.LegL;
                    Tell(f.Kneels || hurt >= 1f ? Happening.Drag : Happening.Footstep, who, new Vector3(f.At.x, 0f, f.At.y), Mathf.RoundToInt(100f * Mathf.Clamp01(walked / 3.3f) * (1f - 0.55f * f.Low)));
                }
                if (f.Stride > Mathf.PI * 200f) f.Stride -= Mathf.PI * 200f;
            }

            Point(who, pad, dt);
        }

        /// <summary>How far the view turns after a pointer that is `off` from its middle.</summary>
        public static float Trail(float off, float soft, float hard, float follow)
        {
            float past = Mathf.Abs(off) - soft;
            if (past <= 0f) return 0f;
            float turn = Mathf.Max(past * follow, Mathf.Abs(off) - hard);
            return off < 0f ? -turn : turn;
        }

        /// <summary>Hurt arms lag behind the pointer and won't hold still. Then: the buttons.</summary>
        void Point(int who, Pad pad, float dt)
        {
            var f = Fighters[who];
            var m = minds[who];
            float knife = Mathf.Min(1f, f.KnifeArmHurt), shield = Mathf.Min(1f, f.ArmL), tired = 1f - f.Stamina, pace = Mathf.Clamp01(f.Going.magnitude / 3f);
            Vector2 Off(Vector2 off, float hurt, float seed, float steady)
            {
                // What the mouse did since is where the hand isn't yet.
                off -= pad.Look;
                float size = 0.3f + Rules.ArmSway * Mathf.Pow(hurt, 1.1f) + 0.35f * tired + 0.5f * pace + (f.KnifeHand < 0 ? 1f : 0f), t = Time * (1f + 0.5f * hurt);
                var sway = new Vector2(Geo.Waver(t, seed), 0.8f * Geo.Waver(t * 1.13f, seed + 40f)) * size * steady;
                return Vector2.Lerp(sway, Vector2.ClampMagnitude(off, 40f), Mathf.Exp(-dt * Mathf.Lerp(45f, 6f, Mathf.Sqrt(hurt))));
            }
            f.KnifeOff = Off(f.KnifeOff, knife, m.Seed, 1f);
            f.ShieldOff = Off(f.ShieldOff, shield, m.Seed + 11f, 1f);

            // The shield. A jab needs it out of the way for a moment.
            bool up = pad.Aim && f.HasShield && f.Broken <= 0f && f.Stumble <= 0f;
            // Raised while the arm is still drawn back, it calls the stab off.
            if (pad.Aim && !m.Aim && f.HasShield && !m.Parry && (f.Stage == Stage.Windup || f.Stage == Stage.Charge))
            {
                m.From = f.Knife; m.FromBlade = f.Blade;
                f.Charge = 0f;
                f.Stamina = Mathf.Min(1f, f.Stamina + Rules.JabBreath * 0.5f);
                Enter(f, Stage.Back, Rules.FeintBack);
                Tell(Happening.Feint, who, Poses[who].Grip);
            }
            m.Aim = pad.Aim;
            float raise = up ? (f.Jabbing ? 0.3f : 1f) : 0f, old = f.Guard;
            f.Guard = Mathf.MoveTowards(f.Guard, raise, dt * Mathf.Lerp(7.5f, 2.6f, shield) * (raise < f.Guard ? 1.2f : 1f));
            if (old < 0.5f && f.Guard >= 0.5f && !f.Jabbing) Tell(Happening.ShieldUp, who, Poses[who].Boss);

            // The knife.
            if (pad.Fire && !m.Fire) { m.Asked = Rules.Patience; m.Late = pad.Saw > 0f ? Mathf.Max(0f, Time - pad.Saw) : 0f; }
            m.Fire = pad.Fire;
            m.Hold = pad.Fire || pad.Hold;
            // A click that comes a little early waits for the hand to be back.
            if (m.Asked > 0f && f.Stage == Stage.Ready && f.Swap <= 0f && f.Stumble <= 0f && f.KnifeArmHurt < 1f) { m.Asked = 0f; Begin(who); }
            m.Asked -= dt;
        }

        // ---------------------------------------------------------------- the knife

        /// <summary>Where the knife is really pointed: the ring on the screen.</summary>
        public static Vector3 KnifeWay(Fighter f) => Geo.Way(f.AimYaw + f.KnifeOff.x, Mathf.Clamp(f.AimPitch + f.KnifeOff.y, -80f, 70f));

        /// <summary>What the ring is on.</summary>
        public struct Sight
        {
            public Vector3 At;
            /// <summary>The rival's part and bone, or a dummy. -1 for none.</summary>
            public int Part, Bone, Dummy;
            public bool Knife, Shield, Reach;
        }

        /// <summary>What someone's ring is on: the rival's knife, shield or a part of them, a dummy, or nothing near.</summary>
        public static Sight Under(Fighter[] fighters, Pose[] poses, float time, int who)
        {
            Fighter f = fighters[who], g = fighters[1 - who];
            Pose me = poses[who], rival = poses[1 - who];
            var see = new Sight { Part = -1, Bone = -1, Dummy = -1 };
            Vector3 eye = me.Eye, way = KnifeWay(f);
            const float far = 2.6f;
            var end = eye + way * far;
            float best = 2f;
            int p = rival.Touch(eye, end, out float t, out int b);
            bool beside = p < 0;
            if (beside) p = rival.Touch(eye, end, out t, out b, -1, Rules.Beside); // right next to them is close enough
            if (p >= 0) { best = t; see.Part = p; see.Bone = b; }
            float s = rival.TouchShield(eye, end);
            if (s < best) { best = s; see.Part = see.Bone = -1; see.Shield = true; }
            for (int i = 0; i < Lab.Dummies.Length; i++)
            {
                float d = Lab.Touch(i, time, eye, end);
                if (d < best) { best = d; see.Dummy = i; see.Part = see.Bone = -1; see.Shield = false; }
            }
            // The knife is thin, so pointing close to it will do. A jab on its way is easier to pick out than one held still.
            float near = Geo.Apart(eye, end, rival.Heel, rival.Tip, out float k);
            if (near < (g.Jabbing ? 0.055f : 0.022f) && k < best + 0.04f && !g.Unarmed) { best = k; see.Knife = true; see.Part = see.Bone = see.Dummy = -1; see.Shield = false; }
            see.At = best > 1f ? eye + way * 1.15f : eye + way * (far * best);
            if (beside && see.Part >= 0) see.At = rival.Skin(see.Bone, see.At);
            // Red means the knife gets there: also when one of them is walking away.
            Vector2 drift = Vector2.zero;
            if (see.Part >= 0 || see.Knife || see.Shield) drift += g.Going;
            drift -= f.Going * (f.Stage == Stage.Ready ? Rules.JabFactor : 1f);
            drift *= (Rules.Windup + Rules.Thrust) * Slowness(f);
            see.Reach = best <= 1f && Far(f, me, see.At + new Vector3(drift.x, 0f, drift.y)) < 1f;
            return see;
        }

        /// <summary>How far a place is for a jab: below 1 the knife gets there.</summary>
        public static float Far(Fighter f, Pose pose, Vector3 at)
        {
            // Where the shoulder will be, with the body and a little step behind it. Measured on some fifteen thousand jabs.
            var shoulder = pose.From[(int)(f.KnifeHand > 0 ? Bone.ArmR : Bone.ArmL)] + Geo.Heading(f.Yaw) * 0.38f - Vector3.up * 0.13f;
            var step = Vector2.ClampMagnitude(Geo.Flat(at - shoulder), 0.14f * Legs(f));
            shoulder += new Vector3(step.x, 0f, step.y);
            float arm = (Pose.UpperArm + Pose.LowerArm) * (1f - 0.1f * Mathf.Min(1f, f.KnifeArmHurt)) + Pose.Palm + Rules.Blade;
            return (at - shoulder).magnitude / arm;
        }

        void Begin(int who)
        {
            var f = Fighters[who];
            var m = minds[who];
            GoFor(who);
            m.Struck = false;
            // Nobody sees a jab coming in time for another jab, so one that is aimed at a knife on its way is quicker.
            m.Parry = m.OnKnife && Fighters[1 - who].Jabbing;
            m.From = f.Knife;
            m.FromBlade = f.Blade;
            f.Charge = 0f;
            float slow = Slowness(f);
            m.Short = Short(f);
            if (!m.Parry) Spend(who, Rules.JabBreath);
            Enter(f, Stage.Windup, (m.Parry ? Rules.ParryWindup : Rules.Windup) * slow);
            Tell(Happening.Jab, who, Poses[who].Grip, 0, (m.Goal - Poses[who].Grip).normalized);
        }

        /// <summary>Settles what a stab is for: whatever the ring is on.</summary>
        void GoFor(int who)
        {
            var m = minds[who];
            // What counts is what was on their screen when they clicked.
            var then = Before(m.Late, out float time);
            var see = Under(Fighters, then, time, who);
            m.Goal = see.At; m.OnPart = see.Part; m.OnBone = see.Bone; m.OnKnife = see.Knife; m.OnShield = see.Shield;
            if (m.OnPart >= 0) { m.OnSpot = then[1 - who].Local(m.OnBone, m.Goal); m.Goal = Spot(1 - who, m.OnBone, m.OnSpot); }
        }

        /// <summary>From here on there's no calling it off.</summary>
        void Release(int who)
        {
            var f = Fighters[who];
            var m = minds[who];
            m.From = f.Knife;
            m.FromBlade = f.Blade;
            var flat = Geo.Flat(m.Goal) - f.At;
            if (flat.magnitude > 0.7f) m.Push = flat.normalized * 1.5f * Legs(f);
            Enter(f, Stage.Thrust, (m.Parry ? Rules.ParryThrust : Rules.Thrust) * Slowness(f));
        }

        void Spend(int who, float breath)
        {
            var f = Fighters[who];
            var m = minds[who];
            m.Rest = Rules.RestWait;
            if (f.Stamina > 0f && f.Stamina <= breath && !m.Winded) { m.Winded = true; Tell(Happening.Winded, who, Poses[who].Eye); }
            f.Stamina = Mathf.Max(0f, f.Stamina - breath);
        }

        static void Enter(Fighter f, Stage stage, float seconds) { f.Stage = stage; f.StageTime = 0f; f.StageLong = Mathf.Max(0.01f, seconds); }

        /// <summary>How much longer everything takes a hurt arm, or someone who is out of breath.</summary>
        static float Slowness(Fighter f) => 1f + Rules.ArmSlow * Mathf.Min(1f, f.KnifeArmHurt) + Rules.BreathSlow * Short(f);
        static float Short(Fighter f) => Mathf.InverseLerp(Rules.ShortBreath, 0f, f.Stamina);

        /// <summary>Keeps the goal of a jab on what was clicked, wherever that goes.</summary>
        void Follow(int who)
        {
            var m = minds[who];
            if (m.OnKnife) m.Goal = Vector3.Lerp(Poses[1 - who].Heel, Poses[1 - who].Tip, 0.6f) + Moved(1 - who);
            else if (m.OnPart >= 0) m.Goal = Spot(1 - who, m.OnBone, m.OnSpot);
        }

        /// <summary>Where the hand has to come from for a jab at a goal: at least `back` behind where it was, and up close far enough that the blade still fits in between.</summary>
        static Vector3 Behind(Mind m, Vector3 hand, Vector3 goal, float back, float room)
        {
            var way = (goal - m.Shoulder).normalized;
            return hand - way * Mathf.Max(back, room - Vector3.Dot(goal - hand, way));
        }

        /// <summary>Where the knife is held when nothing is going on, as its owner sees it.</summary>
        void Rest(Fighter f, Fighter rival, out Vector3 at, out Vector3 blade)
        {
            float h = f.KnifeHand, hurt = Mathf.Min(1f, f.KnifeArmHurt), pitch = Mathf.Clamp(f.Pitch, -55f, 40f);
            float eye = EyeHeight(f);
            // It hangs from the view, so it stays on the screen when they look down.
            Vector3 ahead = Geo.Way(0f, pitch * 0.85f), up = Geo.Way(0f, pitch * 0.85f + 90f);
            float x = Mathf.DeltaAngle(f.Yaw, f.AimYaw) + f.KnifeOff.x, y = f.AimPitch + f.KnifeOff.y - f.Pitch;
            at = new Vector3(h * 0.2f + x * 0.0032f, eye, 0.1f) + ahead * (0.43f - 0.09f * f.Guard) - up * (0.185f + 0.09f * f.Guard + 0.09f * hurt - y * 0.003f);
            if (f.Sprinting) at += new Vector3(h * 0.04f, -0.08f, -0.08f);
            float bob = Mathf.Clamp01(f.Going.magnitude / 2.5f);
            at += new Vector3(Mathf.Sin(f.Stride) * 0.011f, Mathf.Abs(Mathf.Cos(f.Stride)) * 0.013f, 0f) * bob;
            // The point looks at what is being pointed at, tipped up and in.
            blade = (Geo.Way(x - h * 13f, f.Pitch * 0.9f + y + 17f - 26f * hurt)).normalized;
            // With someone right in front of them they hold it back, or it would be inside them without having stabbed.
            var tip = at + blade * Rules.Blade;
            var there = f.In(new Vector3(rival.At.x, 0f, rival.At.y));
            if (there.z > 0f) at.z -= Mathf.Clamp(tip.z - (there.z - 0.17f) - 4f * Mathf.Max(0f, Mathf.Abs(there.x - tip.x) - 0.2f), 0f, 0.28f);
        }
        static float EyeHeight(Fighter f) => f.Kneels ? 1.13f : Mathf.Lerp(1.57f, 1.17f, Geo.Ease(f.Low));

        /// <summary>Where the shield is: down by the side, or out where the pointer is.</summary>
        void RestShield(Fighter f, Vector3 eyes, out Vector3 at, out Vector3 face)
        {
            float hurt = Mathf.Min(1f, f.ArmL), eye = EyeHeight(f), pitch = Mathf.Clamp(f.Pitch, -55f, 40f);
            Vector3 ahead = Geo.Way(0f, pitch * 0.6f), up = Geo.Way(0f, pitch * 0.6f + 90f);
            var low = new Vector3(-0.25f, eye, 0.08f) + ahead * 0.36f - up * (0.345f + 0.16f * hurt);
            low.y += Mathf.Abs(Mathf.Sin(f.Stride)) * 0.012f * Mathf.Clamp01(f.Going.magnitude / 2.5f);
            var lowFace = new Vector3(-0.93f, 0.06f, 0.34f).normalized;
            // Raised, its middle is on the line from the eye through the pointer, an arm's length ahead. Low down it is upright too.
            float turn = Mathf.DeltaAngle(f.Yaw, f.AimYaw) + f.ShieldOff.x, tip = Mathf.Clamp(f.AimPitch + f.ShieldOff.y, -72f, 60f);
            var way = Geo.Way(turn, tip);
            var high = eyes + way * Mathf.Min(0.72f, 0.46f / Mathf.Cos(tip * Mathf.Deg2Rad));
            float g = Geo.Ease(f.Guard);
            var shoulder = new Vector3(-0.17f, eye - 0.2f, 0.06f);
            var reach = high - shoulder;
            if (reach.magnitude > 0.68f) high = shoulder + reach.normalized * 0.68f;
            at = Vector3.Lerp(low, high, g);
            face = Vector3.Lerp(lowFace, Geo.Way(turn, tip * 0.55f), g).normalized;
            if (f.Broken > 0f) { float b = Mathf.Clamp01(f.Broken * 2f); at += new Vector3(-0.16f, -0.05f, -0.08f) * b; face = Vector3.Lerp(face, new Vector3(-0.9f, 0.1f, 0.3f), 0.6f * b).normalized; }
        }

        /// <summary>Moves both hands along with whatever they are doing.</summary>
        void Hands(int who, float dt, bool atOnce)
        {
            var f = Fighters[who];
            var m = minds[who];
            float k = atOnce ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(20f, 7f, Mathf.Min(1f, f.KnifeArmHurt)));

            if (f.HasShield)
            {
                RestShield(f, m.Eye, out var at, out var face);
                float q = atOnce ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(24f, 8f, Mathf.Min(1f, f.ArmL)));
                f.Shield = Vector3.Lerp(f.Shield, at, q);
                f.Face = Vector3.Lerp(f.Face, face, q).normalized;
            }

            Rest(f, Fighters[1 - who], out var rest, out var blade);
            if (f.Swap > 0f)
            {
                // Both hands to the middle, and it changes over.
                rest = Vector3.Lerp(rest, new Vector3(0f, rest.y - 0.1f, rest.z - 0.1f), Mathf.Clamp01(f.Swap / Rules.SwapTime * 1.6f));
                blade = Vector3.Lerp(blade, new Vector3(0f, 0.8f, 0.6f), Mathf.Clamp01(f.Swap / Rules.SwapTime)).normalized;
            }
            f.StageTime += dt;
            float t = Mathf.Clamp01(f.StageTime / f.StageLong);
            float lunge = 0f;
            switch (f.Stage)
            {
                case Stage.Ready:
                    f.Knife = Vector3.Lerp(f.Knife, rest, k);
                    f.Blade = Vector3.Lerp(f.Blade, blade, k).normalized;
                    break;
                case Stage.Windup:
                {
                    // Drawn back along the line it will take.
                    Follow(who);
                    Vector3 goal = f.In(m.Goal), back = Behind(m, m.From, goal, 0.13f, Rules.Blade + 0.08f), way = (goal - back).normalized;
                    f.Knife = Vector3.Lerp(m.From, back + new Vector3(0f, 0.02f, 0f), Geo.Ease(t));
                    f.Blade = Vector3.Lerp(m.FromBlade, way, Geo.Ease(t * 1.3f)).normalized;
                    lunge = -0.25f * Geo.Ease(t);
                    if (f.StageTime < f.StageLong) break;
                    if (!m.Hold || m.Parry) { Release(who); break; }
                    m.From = f.Knife;
                    m.FromBlade = f.Blade;
                    Enter(f, Stage.Charge, Rules.ChargeTime * Slowness(f));
                    break;
                }
                case Stage.Charge:
                {
                    // The whole body turns away with it, for the other to see.
                    Follow(who);
                    f.Charge = t;
                    Vector3 goal = f.In(m.Goal), away = (m.Shoulder - goal).normalized, way = (goal - f.Knife).normalized;
                    f.Knife = Vector3.Lerp(m.From, m.From + away * 0.12f + new Vector3(f.KnifeHand * 0.05f, 0.07f, 0f), Geo.Ease(t));
                    f.Blade = Vector3.Lerp(f.Blade, way, k).normalized;
                    lunge = Mathf.Lerp(-0.25f, -0.75f, Geo.Ease(t));
                    if (m.Hold && t < 1f) break;
                    // It goes for whatever they point at by now.
                    GoFor(who);
                    Spend(who, Rules.HeavyBreath * t);
                    Release(who);
                    break;
                }
                case Stage.Thrust:
                {
                    Follow(who);
                    // As far as the arm goes, with the body behind it.
                    lunge = Mathf.Lerp(-0.25f - 0.5f * f.Charge, 1f, Geo.Ease(t * 1.15f));
                    float e = 1f - (1f - t) * (1f - t) * (1f - 0.35f * t);
                    Vector3 goal = f.In(m.Goal), from = Behind(m, m.From, goal, 0f, Rules.Blade), way = (goal - from).normalized;
                    f.Blade = Vector3.Lerp(m.FromBlade, way, Mathf.Clamp01(t * 2f)).normalized;
                    var last = Reach(who, goal + way * (Rules.Deep - Rules.Blade), way);
                    f.Knife = Vector3.Lerp(from, last, e);
                    if (f.StageTime >= f.StageLong) Enter(f, Stage.Hold, Rules.Hold);
                    break;
                }
                case Stage.Hold:
                    lunge = f.Lunge; // however far it got
                    if (f.StageTime < f.StageLong) break;
                    if (!m.Struck) Tell(Happening.Whiff, who, Poses[who].Tip);
                    m.From = f.Knife; m.FromBlade = f.Blade;
                    Enter(f, Stage.Back, Rules.Recover * Slowness(f));
                    break;
                case Stage.Back:
                case Stage.Recoil:
                {
                    bool thrown = f.Stage == Stage.Recoil;
                    // Thrown back off a shield or a blade, it takes the arm along, out of the way, before it obeys again.
                    float s = thrown ? Geo.Ease(t * 2.5f - 1.5f) : Geo.Ease(t);
                    var kick = thrown ? m.Bounce * (Geo.Ease(f.StageTime / 0.12f) * (1f - s)) : Vector3.zero;
                    f.Knife = Vector3.Lerp(m.From, rest, thrown ? Geo.Ease(f.StageTime / 0.16f) : s) + kick;
                    f.Blade = (Vector3.Lerp(m.FromBlade, blade, s) + kick * 3f).normalized;
                    lunge = f.Lunge;
                    if (dt > 0f) lunge = Mathf.MoveTowards(f.Lunge, 0f, dt * (thrown ? 5f : 4.5f));
                    if (f.StageTime >= f.StageLong) Enter(f, Stage.Ready, 1f);
                    break;
                }
            }
            if (f.Stage == Stage.Ready) lunge = Mathf.MoveTowards(f.Lunge, 0f, dt * 5f);
            f.Lunge = lunge;
        }

        /// <summary>The furthest the grip gets towards a place, with the arm out and the body leaning in.</summary>
        Vector3 Reach(int who, Vector3 grip, Vector3 blade)
        {
            var f = Fighters[who];
            float arm = (Pose.UpperArm + Pose.LowerArm) * (1f - 0.1f * Mathf.Min(1f, f.KnifeArmHurt));
            var shoulder = minds[who].Shoulder;
            // The wrist is what the arm reaches with; the hand and the blade carry on from there.
            Vector3 wrist = grip - blade * Pose.Palm, d = wrist - shoulder;
            return d.magnitude <= arm ? grip : shoulder + d.normalized * arm + blade * Pose.Palm;
        }

        // ---------------------------------------------------------------- what it meets

        struct Contact { public Happening Kind; public int What, Bone; public float T; public Vector3 At; }

        void Strike(float dt)
        {
            // Both are looked at before either counts, so nobody is favoured.
            Contact a = Meets(0), b = Meets(1);
            // A parry comes before whatever that knife was about to do.
            if (a.Kind == Happening.Parry || b.Kind == Happening.Parry)
            {
                int who = a.Kind == Happening.Parry ? 0 : 1;
                Land(who, who == 0 ? a : b);
                return;
            }
            if (a.Kind == Happening.Clash || b.Kind == Happening.Clash)
            {
                Clash(a.Kind == Happening.Clash ? a : b);
                return;
            }
            Land(0, a);
            Land(1, b);
        }

        /// <summary>What someone's knife runs into right now.</summary>
        Contact Meets(int who)
        {
            Fighter f = Fighters[who], g = Fighters[1 - who];
            var m = minds[who];
            var none = new Contact();
            if (f.Stage != Stage.Thrust && f.Stage != Stage.Hold || m.Struck) return none;
            Pose me = Poses[who], them = Poses[1 - who];
            Vector3 from = me.Heel, to = me.Tip;

            // Knife on knife. It has to be one that is jabbing too, or one that was aimed for. If only one of them went for
            // the other's knife that is a parry, and theirs to land.
            bool alive = g.Jabbing && !minds[1 - who].Struck, parried = alive && minds[1 - who].OnKnife && !m.OnKnife;
            if ((alive || m.OnKnife) && !parried && !g.Unarmed && g.Swap <= 0f)
            {
                float gap = Geo.Apart(from, to, them.Heel, them.Tip, out float s);
                if (gap < Rules.BladeSize * (m.OnKnife ? 1.7f : 0.6f))
                    return new Contact { Kind = !alive ? Happening.Beat : m.OnKnife && !minds[1 - who].OnKnife ? Happening.Parry : Happening.Clash, At = Vector3.Lerp(from, to, s), T = s };
            }

            var first = none;
            first.T = 2f;
            // Hanging by the side it's no use, unless it's the very thing that was aimed for.
            float shield = them.TouchShield(from, to, g.Guard > 0.5f ? Rules.ShieldSlack : 0f);
            if (shield <= 1f && (g.Guard > 0.35f || m.OnShield)) first = new Contact { Kind = Happening.Block, T = shield };
            // It's meant for the spot that was clicked: anything else only counts once that was missed.
            int part = them.Touch(from, to, out float t, out int bone, f.Stage == Stage.Hold ? -1 : m.OnBone);
            if (part < 0 && m.OnPart >= 0)
            {
                // Through the very spot that was clicked, but only just: the eyes see an edge the hand comes in along.
                Vector3 spot = them.World(m.OnBone, m.OnSpot), along = to - from;
                float s = Mathf.Clamp01(Vector3.Dot(spot - from, along) / along.sqrMagnitude);
                if ((from + along * s - spot).magnitude < Rules.Graze) { part = m.OnPart; bone = m.OnBone; t = s; }
            }
            if (part >= 0 && t < first.T) first = new Contact { Kind = Happening.Stab, T = t, What = part, Bone = bone };
            for (int i = 0; i < Lab.Dummies.Length; i++)
            {
                float d = Lab.Touch(i, Time, from, to);
                if (d < first.T) first = new Contact { Kind = Happening.Thunk, T = d, What = i };
            }
            if (first.Kind == Happening.None) return none;
            first.At = Vector3.Lerp(from, to, first.T);
            if (first.Kind == Happening.Stab && first.Bone == m.OnBone)
            {
                // The blade comes in from the side of the eyes that saw it, so on a thin arm it goes in a little next to what
                // was clicked. If it went for that spot, that's where the wound is.
                Vector3 spot = them.World(m.OnBone, m.OnSpot), off = spot - from, way = (to - from).normalized;
                if ((off - way * Vector3.Dot(off, way)).magnitude < 0.05f && (spot - first.At).magnitude < 0.16f) first.At = spot;
            }
            return first;
        }

        void Throw(int who, float seconds, Vector3 bounce)
        {
            var f = Fighters[who];
            minds[who].From = f.Knife;
            minds[who].FromBlade = f.Blade;
            minds[who].Bounce = bounce;
            minds[who].Struck = true;
            f.Charge = 0f;
            Enter(f, Stage.Recoil, seconds);
        }

        void Clash(Contact c)
        {
            Tell(Happening.Clash, 0, c.At, 0, (Poses[0].Blade - Poses[1].Blade).normalized);
            for (int i = 0; i < 2; i++) Throw(i, Rules.Recoil * 0.8f, new Vector3(Fighters[i].KnifeHand * 0.16f, 0.13f, -0.05f));
        }

        void Land(int who, Contact c)
        {
            if (c.Kind == Happening.None) return;
            Fighter f = Fighters[who], g = Fighters[1 - who];
            Mind m = minds[who], n = minds[1 - who];
            var way = Poses[who].Blade;
            float heavy = f.Charge;
            m.Struck = true;
            switch (c.Kind)
            {
                case Happening.Parry:
                    // Knife and shield both: that's time enough for a stab back.
                    Tell(Happening.Parry, who, c.At, 0, way);
                    Throw(1 - who, Rules.ParryTime, new Vector3(g.KnifeHand * 0.3f, 0.02f, -0.12f));
                    n.Asked = 0f;
                    g.Broken = Mathf.Max(g.Broken, Rules.ParryTime);
                    m.From = f.Knife; m.FromBlade = f.Blade;
                    Enter(f, Stage.Back, Rules.ParryBack * Slowness(f));
                    break;
                case Happening.Beat:
                    Tell(Happening.Beat, who, c.At, 0, way);
                    Throw(1 - who, Rules.BeatTime, new Vector3(g.KnifeHand * 0.24f, -0.1f, -0.1f));
                    m.From = f.Knife; m.FromBlade = f.Blade;
                    Enter(f, Stage.Back, Rules.Recover * Slowness(f));
                    break;
                case Happening.Block:
                    Throw(who, Rules.Recoil * Slowness(f), new Vector3(f.KnifeHand * 0.3f, 0.02f, -0.12f)); // wide: whoever blocked it gets to see a chest
                    g.Stamina -= Rules.BlockCost * (1f + 0.7f * Mathf.Min(1f, g.ArmL)) * (1f + Rules.HeavyBlock * heavy);
                    f.Stamina = Mathf.Max(0f, f.Stamina - Rules.BlockedCost);
                    n.Rest = Rules.RestWait;
                    n.Push += Geo.Flat(way).normalized * 0.7f * (1f + Rules.HeavyShove * heavy);
                    Tell(Happening.Block, 1 - who, c.At, 0, way);
                    if (g.Stamina <= 0f)
                    {
                        g.Stamina = 0f;
                        g.Broken = Rules.BrokenTime;
                        n.Winded = true;
                        Tell(Happening.ShieldBroken, 1 - who, Poses[1 - who].Boss, 0, way);
                    }
                    break;
                case Happening.Thunk:
                    Tell(Happening.Thunk, who, c.At, c.What, way);
                    Stick(f, c);
                    break;
                case Happening.Stab:
                {
                    float weak = (1f - Rules.ArmWeak * Mathf.Min(1f, f.KnifeArmHurt)) * (1f - Rules.BreathWeak * m.Short) * (1f + Rules.HeavyHurt * heavy);
                    g.Vitals = Mathf.Max(0f, g.Vitals - Rules.Vital[c.What] * weak);
                    g.Flinch = 1f;
                    n.Slow = 0.35f;
                    n.Push += Geo.Flat(way).normalized * 0.9f * (1f + Rules.HeavyShove * heavy);
                    Tell(Happening.Stab, 1 - who, c.At, c.What, way, c.Bone, Poses[1 - who].Local(c.Bone, c.At));
                    if (Rules.IsLeg(c.What) && n.Steady <= 0f && g.Vitals > 0f) Trip(1 - who, Rules.StumbleTime);
                    if (c.What >= (int)Part.ArmR) Injure(1 - who, c.What, (Rules.IsArm(c.What) ? Rules.ArmHurt : Rules.LegHurt) * weak);
                    // A stab in the knife arm spoils a jab that hasn't left yet, and any stab a heavy one.
                    bool knifeArm = c.What == (g.KnifeHand > 0 ? (int)Part.ArmR : (int)Part.ArmL);
                    if (g.Stage == Stage.Charge || knifeArm && g.Stage == Stage.Windup) Throw(1 - who, Rules.Recoil * 0.6f, new Vector3(0f, -0.12f, -0.12f));
                    Stick(f, c);
                    break;
                }
            }
        }

        /// <summary>The blade stops where it is, that far in, and stays a moment.</summary>
        void Stick(Fighter f, Contact c)
        {
            float inside = (1f - c.T) * (Rules.Blade - 0.06f);
            if (inside > Rules.Deep) f.Knife -= f.Blade * (inside - Rules.Deep);
            Enter(f, Stage.Hold, Rules.Hold);
        }

        /// <summary>Off their feet for a moment: whatever they were about to do is off, and the shield is down.</summary>
        void Trip(int who, float seconds)
        {
            var g = Fighters[who];
            g.Stumble = seconds;
            minds[who].Steady = seconds + Rules.StumbleRest;
            minds[who].Asked = 0f;
            if (g.Stage == Stage.Windup || g.Stage == Stage.Charge) Throw(who, seconds, new Vector3(0f, -0.15f, -0.05f));
            Tell(Happening.Stumble, who, Poses[who].Middle((int)Part.Belly));
        }

        void Injure(int who, int part, float by)
        {
            var g = Fighters[who];
            float was = g.Hurt(part), now = Mathf.Min(1f, was + by);
            if (now > 0.93f) now = 1f;
            g.SetHurt(part, now);
            if (was >= 1f || now < 1f) return;
            Tell(Happening.LimbLost, who, Poses[who].Middle(part), part);
            if (!Rules.IsArm(part)) return;
            if (part == (int)Part.ArmR && g.ArmL < 1f && g.KnifeHand > 0)
            {
                // The knife goes to the other hand, and there's none left for the shield.
                if (g.HasShield) Tell(Happening.ShieldDropped, who, Poses[who].Boss, 0, Poses[who].Face);
                g.HasShield = false;
                g.Guard = 0f;
                g.Knife = new Vector3(-0.02f, g.Knife.y - 0.05f, 0.3f);
                g.KnifeHand = -1;
                g.Swap = Rules.SwapTime;
                Enter(g, Stage.Ready, 1f);
                Tell(Happening.KnifeSwapped, who, Poses[who].Grip);
            }
            else if (part == (int)Part.ArmL && g.HasShield)
            {
                Tell(Happening.ShieldDropped, who, Poses[who].Boss, 0, Poses[who].Face);
                g.HasShield = false;
                g.Guard = 0f;
            }
        }

        // ---------------------------------------------------------------- bodies, and the end

        void Separate(float dt)
        {
            Fighter a = Fighters[0], b = Fighters[1];
            for (int turn = 0; turn < 3; turn++)
            {
                var d = b.At - a.At;
                float m = d.magnitude, least = Rules.Radius * 2f;
                if (m < least)
                {
                    d = m > 1e-4f ? d / m : Vector2.right;
                    a.At -= d * (least - m) * 0.5f;
                    b.At += d * (least - m) * 0.5f;
                }
                for (int i = 0; i < 2; i++)
                {
                    var f = Fighters[i];
                    for (int k = 0; k < Lab.Dummies.Length; k++)
                    {
                        Vector2 at = Lab.DummyAt(k, Time), off = f.At - at;
                        float room = Rules.Radius + Lab.DummyRadius, far = off.magnitude;
                        if (far >= room) continue;
                        off = far > 1e-4f ? off / far : Vector2.up;
                        if (turn == 0 && (minds[i].Shove -= dt) <= 0f && Vector2.Dot(f.Going, off) < -0.7f)
                        {
                            minds[i].Shove = 0.7f;
                            Tell(Happening.Bump, i, new Vector3(at.x, 1.2f, at.y), k, new Vector3(-off.x, 0f, -off.y));
                        }
                        f.At = at + off * room;
                    }
                    f.At.x = Mathf.Clamp(f.At.x, -Lab.Wide + Rules.Radius, Lab.Wide - Rules.Radius);
                    f.At.y = Mathf.Clamp(f.At.y, -Lab.Deep + Rules.Radius, Lab.Deep - Rules.Radius);
                }
            }
        }

        /// <summary>The test car. Whoever is on the rails when it comes by is thrown off them, once each time.</summary>
        void Sled(float dt)
        {
            int turn = Lab.SledTurn(Time, out float since);
            float was = since - dt;
            var end = new Vector3(-Lab.SledWay(turn) * Lab.SledPark, 0.5f, 0f);
            if (was <= -Lab.SledWarning && since > -Lab.SledWarning) Tell(Happening.SledAlarm, 0, end);
            if (was <= 0f && since > 0f) Tell(Happening.SledGo, 0, end);
            if (since < 0f) return;
            if (since + dt > Lab.SledRun) Tell(Happening.SledStop, 0, new Vector3(-end.x, 0.5f, 0f));
            float at = Lab.SledAt(Time), before = Lab.SledAt(Time - Mathf.Min(dt, since)), low = Mathf.Min(at, before) - Lab.SledLong - Rules.Radius, high = Mathf.Max(at, before) + Lab.SledLong + Rules.Radius;
            const float clear = Lab.SledWide + Rules.Radius * 0.8f;
            for (int i = 0; i < 2; i++)
            {
                var f = Fighters[i];
                if (f.At.x < low || f.At.x > high || Mathf.Abs(f.At.y) >= clear) continue;
                var m = minds[i];
                float side = Mathf.Abs(f.At.y) > 0.02f ? Mathf.Sign(f.At.y) : i == 0 ? 1f : -1f;
                // Out from under it, quickly.
                f.At.y = side * Mathf.Min(clear, Mathf.Abs(f.At.y) + 9f * dt);
                if (m.Run == turn) continue;
                m.Run = turn;
                f.Vitals = Mathf.Max(0f, f.Vitals - Rules.SledHurt);
                f.Flinch = 1f;
                f.Guard = 0f;
                m.Push = new Vector2(Lab.SledWay(turn) * 2.5f, side * Rules.SledThrow);
                var way = new Vector3(Lab.SledWay(turn), 0f, side * 0.6f).normalized;
                Trip(i, Rules.SledStumble);
                Tell(Happening.SledHit, i, Poses[i].Middle((int)Part.Belly), 0, way);
            }
        }

        /// <summary>How well someone is doing, for when time runs out.</summary>
        public static float Health(Fighter f) => f.Vitals * 4f - (f.ArmR + f.ArmL + f.LegR + f.LegL) * 0.25f;

        void Judge()
        {
            bool a = Fighters[0].Vitals <= 0f || Fighters[0].Unarmed, b = Fighters[1].Vitals <= 0f || Fighters[1].Unarmed;
            if (a || b)
            {
                Outcome = a && b ? 3 : a ? 2 : 1;
                for (int i = 0; i < 2; i++) if (i == 0 ? a : b) Tell(Happening.Down, i, Poses[i].Eye);
            }
            else if (Clock <= 0f)
            {
                Clock = 0f;
                float d = Health(Fighters[0]) - Health(Fighters[1]);
                Outcome = Mathf.Abs(d) < 0.01f ? 3 : d > 0f ? 1 : 2;
                Tell(Happening.TimeUp, Outcome == 2 ? 1 : 0, Vector3.zero);
            }
        }
    }
}
