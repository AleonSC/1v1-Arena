using System.Collections.Generic;
using Cats.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cats
{
    /// <summary>One of the two cats on screen: its coat, its eyes, and how it moves. All of that is worked out from what the game says about it.</summary>
    public sealed class CatsCat : CatsBones
    {
        enum B { Hips, Spine, Chest, Neck, Head, Jaw, EarL, EarR, Tail1, Tail2, Tail3, Tail4, Tail5, Tail6, UpperArmL, ForearmL, PawL, UpperArmR, ForearmR, PawR, ThighL, ShinL, FootL, ToeL, ThighR, ShinR, FootR, ToeR }
        static readonly string[] names = System.Enum.GetNames(typeof(B));
        static readonly int[] parents = { -1, 0, 1, 2, 3, 4, 4, 4, 0, 8, 9, 10, 11, 12, 2, 14, 15, 2, 17, 18, 0, 20, 21, 22, 0, 24, 25, 26 };

        /// <summary>How many layers of hair are drawn over the skin.</summary>
        const int Shells = 12;
        static readonly int coatA = Shader.PropertyToID("_CoatA"), coatB = Shader.PropertyToID("_CoatB"), coatC = Shader.PropertyToID("_CoatC"), dragId = Shader.PropertyToID("_Drag"),
            eyeId = Shader.PropertyToID("_Eye"), lookId = Shader.PropertyToID("_Look"), teamId = Shader.PropertyToID("_Team"), tintId = Shader.PropertyToID("_Tint");
        // A ginger one and a grey one: coat, stripes, white, eyes.
        static readonly Color[] coats = { Make.Hex("#D9883F"), Make.Hex("#8F99A6") }, stripes = { Make.Hex("#A9541F"), Make.Hex("#5A6371") }, whites = { Make.Hex("#F6EBDA"), Make.Hex("#EDF0F3") }, irises = { Make.Hex("#9CC24A"), Make.Hex("#F2B632") };
        static readonly Vector3 mouth = new Vector3(0f, 0.297f, 0.288f), crown = new Vector3(0f, 0.375f, 0.215f);

        readonly int who;
        readonly Renderer fur, bits;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        float gait, speed, sit, still, happy, wound, prowl, leap, dizzy, skid, mew = 9f, shake = 9f, blink = 3f, twitch = 2f, ear, lids, pupil = 0.3f, puff, hold, wag, hits, across, give;
        // On springs, each with how fast it changes: which way the body points, how low it is, how far it's off the ground, how much its legs give
        // way after a jump, how hard it speeds up (or brakes, below 0), how much it walks, and the head.
        float yaw, spin, low, lowSpeed, air, airSpeed, dip, dipSpeed, surge, surgeSpeed, walks, walksSpeed, headYaw, headYawSpeed, headPitch, headPitchSpeed;
        readonly float[] tailSide = new float[6], tailSideSpeed = new float[6], tailUp = new float[6], tailUpSpeed = new float[6], beats = new float[4];
        readonly Vector2[] steps = new Vector2[4];
        /// <summary>How fast it goes, sideways and ahead; how fast up; what is left of a step up or down; and how high the ground under it is.</summary>
        Vector2 going, wasAt;
        float rise, step, wasHigh, ground;
        bool onGround = true, tailed;
        Vector3 drag;
        bool started;

        /// <summary>Where its mouth is and which way that points; and the top of its head.</summary>
        public Vector3 Mouth { get; private set; }
        public Quaternion MouthTurn { get; private set; } = Quaternion.identity;
        public Vector3 Crown { get; private set; }

        public CatsCat(int who, Transform parent) : this(who, CatsLook.Body("Cat", parent, out var bones), bones) { }

        CatsCat(int who, Transform root, Dictionary<string, Transform> bones) : base(root, bones, names, parents)
        {
            this.who = who;
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Fur")) fur = r; else bits = r;
            if (fur != null) fur.sharedMaterials = Coat();
        }

        static Material[] coat;
        /// <summary>The skin and then its hair, layer by layer: a renderer with more materials than parts draws the last part again with each.</summary>
        static Material[] Coat()
        {
            if (coat != null && coat[0] != null) return coat;
            coat = new Material[Shells + 1];
            for (int i = 0; i <= Shells; i++)
            {
                coat[i] = new Material(CatsLook.Get("CatsFur")) { name = "Fur " + i, hideFlags = HideFlags.DontUnloadUnusedAsset };
                coat[i].SetFloat("_Shell", i / (float)Shells);
            }
            return coat;
        }

        public void React(Moment m)
        {
            if (m.Kind == Happening.Meow) mew = 0f;
            if (m.Kind == Happening.Shake) shake = 0f;
        }

        /// <summary>Something hit it: every hair on end.</summary>
        public void Puff() => puff = 1f;

        /// <summary>won: whether this one did, once it's over.</summary>
        public void Update(Cat c, CatsState s, bool won, float dt)
        {
            float t = s.Time;
            if (!started) { started = true; yaw = c.Yaw; wasAt = c.At; wasHigh = ground = c.High; }
            mew += dt; shake += dt; puff = Mathf.MoveTowards(puff, 0f, dt * 0.8f);

            // ---- How it really moves, bumps and shoves included. The body follows on springs, so nothing about it starts or stops dead.
            Swing(ref yaw, ref spin, yaw + Mathf.DeltaAngle(yaw, c.Yaw), 26f, 1f, dt);
            yaw = Mathf.Repeat(yaw, 360f);
            float round = spin * Mathf.Deg2Rad;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            if (dt > 0f)
            {
                var went = Vector2.ClampMagnitude((c.At - wasAt) / dt, 9f);
                var here = Quaternion.Inverse(turn) * new Vector3(went.x, 0f, went.y); // as it sees it
                float was = going.y;
                going = Vector2.Lerp(going, new Vector2(here.x, here.z), 1f - Mathf.Exp(-30f * dt));
                Swing(ref surge, ref surgeSpeed, c.Grounded ? Mathf.Clamp((going.y - was) / dt / 30f, -1f, 1f) : 0f, 15f, 0.6f, dt);
                // Small steps up and down are walked, not jumped.
                if (c.Grounded && onGround) step = Mathf.Clamp(step - (c.High - wasHigh), -0.3f, 0.3f);
                step = Follow(step, 0f, 18f, dt);
                if (c.Grounded && !onGround) dipSpeed += Mathf.Clamp(-rise, 0f, 6f) * 0.24f; // it lands on soft legs
                Swing(ref dip, ref dipSpeed, 0f, 17f, 0.55f, dt);
                rise = Follow(rise, c.Grounded ? 0f : c.Rise, c.Grounded ? 9f : 24f, dt);
                ground = c.Grounded ? c.High + step : Follow(ground, Garden.Ground(c.At, c.High, 0.05f), 25f, dt);
            }
            wasAt = c.At; wasHigh = c.High; onGround = c.Grounded;

            bool windy = c.Doing == Doing.Wind, leaps = c.Doing == Doing.Leap, stunned = c.Doing == Doing.Stun, wades = GiftSim.Wading(c);
            speed = Follow(speed, going.magnitude, 14f, dt);
            float pace = Mathf.Max(going.magnitude, Mathf.Abs(round) * 0.15f); // turning on the spot takes steps too
            still = speed < 0.15f && c.Grounded && !c.Sneaking && c.Doing == Doing.Free && c.Swat < 0f ? still + dt : 0f;
            sit = Mathf.MoveTowards(sit, still > (s.Over ? 0.3f : 3.2f) ? 1f : 0f, dt * (still > 0f ? 2.2f : 5f));
            Swing(ref low, ref lowSpeed, windy ? 0.070f + 0.018f * c.Wind : c.Sneaking ? 0.050f : c.Doing == Doing.Miss ? 0.045f : c.Doing == Doing.Give ? 0.030f : stunned ? 0.06f : 0f, 20f, 0.9f, dt);
            Swing(ref air, ref airSpeed, c.Grounded ? 0f : 1f, 36f, 1f, dt);
            leap = Mathf.MoveTowards(leap, leaps ? 1f : 0f, dt * (leaps ? 20f : 5f));
            dizzy = Mathf.MoveTowards(dizzy, stunned ? 1f : 0f, dt * (stunned ? 12f : 5f));
            prowl = Follow(prowl, c.Sneaking ? 1f : 0f, 12f, dt);
            skid = Follow(skid, c.Doing == Doing.Miss ? 1f - c.Since / Rules.MissTime : 0f, 20f, dt);
            wound = Follow(wound, windy ? c.Wind : 0f, 12f, dt);
            happy = Mathf.MoveTowards(happy, c.Carry >= 0 || c.Zoom > 0f || c.Doing == Doing.Give || s.Over && won ? 1f : 0f, dt * 3f);
            hold = Mathf.MoveTowards(hold, c.Carry >= 0 ? 1f : 0f, dt * 9f);
            Swing(ref walks, ref walksSpeed, Mathf.Clamp01(pace / 0.4f), 18f, 1f, dt);

            float fly = Mathf.Clamp01(air), reel = Ease(dizzy), pose = Ease(leap), walk = Mathf.Clamp01(walks) * (1f - fly) * (1f - Mathf.Clamp01(skid * 1.6f)), trot = Between(0.9f, 1.9f, speed) * (1f - 0.9f * prowl), run = Between(2.3f, 3.8f, speed) * (1f - prowl);
            float stride = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.21f, 0.46f, prowl), 0.42f, trot), 1.30f, run);
            // It finishes its last step after it has come to a stop.
            gait = Mathf.Repeat(gait + Mathf.Max(pace / stride, 2.2f * Mathf.Clamp01(walks) * Mathf.Clamp01(1.5f - pace / 0.3f)) * dt, 1f);
            float beat = gait * 2f * Mathf.PI, gallop = run * (1f - fly), amble = walk * (1f - run), sat = Ease(sit), flat = 1f - sat;
            float flex = Mathf.Sin(beat + 2.0f) * gallop; // gathered up, 1, or stretched out, -1
            float breath = Mathf.Sin(t * 2.4f + who) * (1f - walk), sag = Mathf.Clamp(dip, -0.012f, 0.050f) * (1f - 8f * Mathf.Clamp(low, 0f, 0.08f));

            // ---- A swat comes out of the shoulders: out to the side, across, and back.
            float swat = c.Swat / Rules.SwatTime;
            if (swat >= 0f && swat < 1f) { hits = Mathf.Sin(Mathf.PI * Mathf.Clamp01(swat * 1.05f)); across = Ease(Mathf.Clamp01((swat - 0.15f) / 0.5f)); }
            else hits = Mathf.MoveTowards(hits, 0f, dt * 8f);
            float twist = hits * Mathf.Lerp(14f, -20f, across);

            // ---- The trunk. x turns the nose down.
            float nose = -Mathf.Clamp(rise * 7.5f, -30f, 34f);
            float tilt = nose * fly + 5f * Mathf.Cos(beat + 2.4f) * gallop + 7f * wound - 34f * sat - 7f * surge * (1f - fly) + 130f * sag - 4f * hits;
            float wiggle = wound * Mathf.Sin(t * 25f) * Mathf.Lerp(0.25f, 1f, wound), rock = shake < 0.75f ? Mathf.Sin(shake * 62f) * 26f * Mathf.Sin(Mathf.PI * shake / 0.75f) : 0f;
            float over_ = stunned ? 360f * Ease(Mathf.Clamp01(c.Since / 0.45f)) : 0f, lean = Mathf.Clamp(-spin * 0.035f, -13f, 13f) * Mathf.Clamp01(speed / 3f) + 2f * Mathf.Cos(beat) * amble + rock + over_;
            float bob = 0.004f * Mathf.Cos(beat * 2f + 0.6f) * amble + (0.018f * Mathf.Cos(beat + 0.5f) - 0.014f) * gallop + 0.0015f * breath;
            var hips = Rest[0] + new Vector3(0.010f * Mathf.Sin(beat) * amble + 0.017f * wiggle, bob - low - sag - 0.128f * sat, 0.030f * sat - 0.022f * wound - 0.012f * surge * (1f - fly));
            if (stunned) hips.y = Mathf.Lerp(hips.y, 0.10f + 0.06f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(c.Since / 0.45f)), Between(0f, 0.11f, c.Since) * (1f - Between(0.34f, 0.56f, c.Since)));
            var middle = new Vector3(0f, 0.20f, 0f); // it turns round its middle in the air, and round its hind legs on the ground
            var trunk = Quaternion.Euler(tilt, 0f, lean);
            hips = Vector3.Lerp(hips, middle + trunk * (hips - middle), Mathf.Max(fly, reel));
            At[(int)B.Hips] = hips;
            Turn[(int)B.Hips] = trunk * Quaternion.Euler(-10f * flex, 9f * wiggle + 4f * Mathf.Sin(beat) * amble, 0f);
            // Its front goes into a turn first.
            float bend = Mathf.Clamp(Mathf.DeltaAngle(yaw, c.Yaw) * 0.45f + spin * 0.012f, -22f, 22f), stretch = -7f * pose * fly, arch = 10f * puff;
            Hang((int)B.Spine, Quaternion.Euler(11f * flex + stretch + 5f * sat + arch - 40f * sag, bend * 0.6f - 6f * wiggle - 2f * Mathf.Sin(beat) * amble + 0.4f * twist, 0f));
            Hang((int)B.Chest, Quaternion.Euler(11f * flex + stretch + 9f * sat - 4f * wound + arch + 0.5f * breath, bend * 0.6f - 4f * wiggle - 5f * Mathf.Sin(beat) * amble + 0.6f * twist, -1.5f * Mathf.Cos(beat) * amble));

            // ---- The head looks where the player does, or ahead when it's in a hurry, or when that's behind its back: it would go from one shoulder to the other.
            float ahead = Mathf.DeltaAngle(yaw, c.View), glance = Mathf.Clamp(ahead, -72f, 72f) * (1f - Between(105f, 150f, Mathf.Abs(ahead))) * Mathf.Lerp(1f, 0.35f, run), up = Mathf.Clamp(c.Pitch * 0.55f + 6f, -24f, 26f);
            if (s.Over) { glance = 0f; up = won ? 14f : -20f; }
            if (stunned) { glance = 24f * Mathf.Sin(c.Since * 19f); up = -8f; }
            if (!s.Over) glance += 16f * Mathf.Sin(t * 0.7f + who * 2f) * Mathf.Clamp01(Mathf.Sin(t * 0.31f + who)) * sat;
            Swing(ref headYaw, ref headYawSpeed, glance, 18f, 0.9f, dt); Swing(ref headPitch, ref headPitchSpeed, windy ? 2f : c.Sneaking ? 4f : up, 15f, 0.9f, dt);
            float cry = mew < 0.75f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(mew / 0.75f)) : 0f;
            cry *= cry * (3f - 2f * cry); // in and out gently
            give = Follow(give, c.Doing == Doing.Give ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(c.Since / Rules.GiveTime)) : 0f, 22f, dt);
            float pitch = -headPitch - 16f * cry + 34f * give + 10f * hold * (1f - give) * run - 5f * hold + 8f * pose * fly + 3f * flex + 40f * sag;
            var face = Quaternion.Euler(pitch, headYaw, rock * 0.9f + over_ + 7f * Mathf.Sin(t * 0.9f + who * 3f) * sat);
            float crane = -44f * Mathf.Clamp01(low / 0.06f) * (1f - fly) - 12f * run; // sneaking, the neck goes forward instead of up
            Point((int)B.Neck, Quaternion.Slerp(Turn[(int)B.Chest], face, 0.45f) * Quaternion.Euler(-crane + 30f * give + 8f * sat, 0f, 0f));
            Point((int)B.Head, face);
            Hang((int)B.Jaw, Quaternion.Euler(24f * Mathf.Max(cry, 0.85f * give) + 15f * hold * (1f - give) + 14f * pose * fly + 12f * reel, 0f, 0f));
            twitch -= dt;
            if (twitch < -0.14f) twitch = Random.Range(0.8f, 4f);
            ear = Follow(ear, stunned || puff > 0.4f ? 1f : wound > 0.2f ? -0.45f : c.Wet > 0f ? 0.6f : run * 0.35f, 10f, dt);
            float flick = twitch < 0f ? 20f * Mathf.Sin(-twitch / 0.14f * Mathf.PI) : 0f;
            Hang((int)B.EarL, Quaternion.Euler(-34f * Mathf.Max(ear, 0f) + 6f * Mathf.Min(ear, 0f), -46f * ear - flick, 26f * Mathf.Max(ear, 0f)));
            Hang((int)B.EarR, Quaternion.Euler(-34f * Mathf.Max(ear, 0f) + 6f * Mathf.Min(ear, 0f), 46f * ear, -26f * Mathf.Max(ear, 0f)));

            Tail(t, tilt - 10f * flex, walk, run, sat, fly, dt);
            Legs(t, stride, pace, round, ground - c.High - step, walk, trot, run, sat, fly, pose, reel, trunk, dt);

            // On its way over it lies on its back, not in the ground.
            var spot = new Vector3(c.At.x, c.High + step, c.At.y);
            Place(spot, turn);
            Mouth = spot + turn * (Whole ? On((int)B.Head, mouth) : mouth); MouthTurn = turn * face;
            Crown = spot + turn * (Whole ? On((int)B.Head, crown) : crown);

            Coat(c, s, wades, cry, won, flat, dt);
        }

        void Tail(float t, float tilt, float walk, float run, float sat, float fly, float dt)
        {
            // How far up its root points, and how much each piece bends on from there: hanging in a lazy S, straight up when there's something to be proud of, low when hunting.
            float hunt = Mathf.Max(wound, 0.8f * prowl), proud = Ease(happy) * (1f - fly) * (1f - hunt);
            float raise = Mathf.Lerp(Mathf.Lerp(-34f, 6f, run), 74f, proud), curl = Mathf.Lerp(Mathf.Lerp(13f, 3f, run), 5f, proud);
            raise = Mathf.Lerp(raise, -22f, hunt); curl = Mathf.Lerp(curl, 5f, hunt);
            raise = Mathf.Lerp(raise, -8f - 14f * Mathf.Clamp(rise * 0.3f, -1f, 1f), fly); curl = Mathf.Lerp(curl, -4f, fly);
            raise = Mathf.Lerp(raise, 0f, sat * (1f - proud)); curl = Mathf.Lerp(curl, 1.2f, sat * (1f - proud));
            if (puff > 0f) { raise = Mathf.Lerp(raise, 62f, puff); curl = Mathf.Lerp(curl, 8f, puff); }
            float sway = Mathf.Lerp(9f, 5f, run) + 5f * proud, wrap = 25f * sat * (1f - proud) * (who == 0 ? 1f : -1f);
            // How far the wagging has got is counted up: the time times how quick it is would leap whenever that changes.
            wag = Mathf.Repeat(wag + Mathf.Lerp(1.7f, 7f, Mathf.Max(run, walk * 0.4f)) * dt, 20f * Mathf.PI);
            for (int i = 0; i < 6; i++)
            {
                // Each piece is pulled along by the one before it, the tip last.
                float wave = Mathf.Sin(wag - i * 0.75f + who * 2f), tip = i / 5f, quick = Mathf.Lerp(26f, 13f, tip);
                float side = sway * wave * (0.4f + 0.6f * tip) - Mathf.Clamp(spin, -420f, 420f) * 0.034f * (1f - 0.3f * tip) + wrap;
                if (i > 2) side += 26f * wound * Mathf.Sin(t * 13f - i); // the tip gives it away
                if (!tailed) { tailSide[i] = side; tailUp[i] = i == 0 ? raise : curl; }
                Swing(ref tailSide[i], ref tailSideSpeed[i], side, quick, 0.65f, dt);
                Swing(ref tailUp[i], ref tailUpSpeed[i], i == 0 ? raise : curl + 3f * Mathf.Sin(wag * 0.8f - i * 0.6f), quick, 0.65f, dt);
                Hang((int)B.Tail1 + i, i == 0 ? Quaternion.Euler(tailUp[i] - tilt, tailSide[i] * 0.6f, 0f) : Quaternion.Euler(tailUp[i], tailSide[i], 0f));
            }
            tailed = true;
        }

        // When each foot comes down, as a part of the stride: front left and right, hind left and right.
        static readonly float[] ambles = { 0.25f, 0.75f, 0f, 0.5f }, trots = { 0.5f, 1f, 0f, 0.5f }, runs = { 0.44f, 0.56f, 0f, 0.10f };

        void Legs(float t, float stride, float pace, float round, float floor, float walk, float trot, float run, float sat, float fly, float pose, float reel, Quaternion trunk, float dt)
        {
            // A foot that's down stays where it is while the body goes over it. That's why the faster it goes, the shorter they are down.
            float duty = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.62f, 0.56f, prowl), 0.45f, trot), 0.21f, run), lift = Mathf.Lerp(Mathf.Lerp(0.034f, 0.036f, prowl), 0.066f, Mathf.Max(run, trot * 0.6f)) * walk * (1f - 6f * Mathf.Clamp(low + Mathf.Max(dip, 0f), 0f, 0.1f)); // the lower it goes, the less room there is to fold a leg
            float falls = Mathf.Clamp01(-rise / 3f), loose = Mathf.Max(fly, reel);
            var body = Quaternion.Slerp(Quaternion.identity, trunk, loose); // which way the feet are turned: on the ground, or with the rest of it
            // Knees and elbows are hinges across the body: a leg can swing all the way round without them giving way to the other side. Lying low, the elbows go outwards a bit.
            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2;
                float side = k % 2 == 0 ? -1f : 1f, want = Mathf.Lerp(Mathf.Lerp(ambles[k], trots[k], trot), runs[k], run);
                // From one gait to the next each leg falls in with the others over a few steps.
                beats[k] = walk > 0.05f ? Mathf.MoveTowards(beats[k], want, 1.6f * dt) : want;
                float phase = Mathf.Repeat(gait + 2f - beats[k], 1f);
                int bone = (int)(k == 0 ? B.PawL : k == 1 ? B.PawR : k == 2 ? B.ToeL : B.ToeR);
                // How far the ground goes by under this very foot, also when it only turns round.
                var by = new Vector2(going.x + round * Rest[bone].z, going.y - round * Rest[bone].x) * (stride * duty * walk / Mathf.Max(pace, 0.05f));
                var past = steps[k] = Vector2.Lerp(steps[k], new Vector2(Mathf.Clamp(by.x * 0.8f, -0.09f, 0.09f), Mathf.Clamp(by.y, -0.28f, 0.28f)), 1f - Mathf.Exp(-24f * dt));
                float at = Step(phase, duty, out float up), go = at * past.y, high = up * lift, gone = Between(0.15f, 0.55f, -at) * walk;
                if (front)
                {
                    int a = (int)(k == 0 ? B.UpperArmL : B.UpperArmR), paw = bone;
                    var foot = new Vector3(Rest[paw].x * Mathf.Lerp(1f, 0.72f, run) + at * past.x, high * 0.7f, Rest[paw].z + 0.012f + go + 0.03f * run + 0.035f * wound - 0.035f * Mathf.Min(surge, 0f));
                    foot = Vector3.Lerp(foot, new Vector3(side * 0.030f, 0f, 0.128f), sat);
                    foot += new Vector3(side * 0.02f, 0f, 0.07f) * skid;
                    float curl = 52f * up * walk + 22f * gone * (1f - up);
                    // Over its toes: the wrist comes up and goes on while they are still down.
                    var wrist = foot + new Vector3(0f, 0.012f, 0.008f) + Quaternion.Euler(curl, 0f, 0f) * new Vector3(0f, 0.024f, -0.030f);
                    // The shoulder blade slides along with the leg, and stands out while the weight is on it, or when the cat lies low.
                    var blade = trunk * new Vector3(0f, (0.007f * prowl + 0.003f) * walk * (1f - up) + 0.2f * low, Mathf.Clamp(go * 0.3f, -0.026f, 0.026f));
                    var shoulder = On((int)B.Chest, Rest[a]) + blade;
                    var jumps = Vector3.Lerp(new Vector3(0f, -0.095f, 0.070f), new Vector3(0f, -0.150f, 0.045f), falls);
                    var leaps = Vector3.Lerp(new Vector3(side * 0.008f, 0.012f, 0.158f), new Vector3(side * 0.006f, -0.100f, 0.112f), falls);
                    wrist = Vector3.Lerp(wrist, shoulder + trunk * Vector3.Lerp(jumps, leaps, pose), fly); curl = Mathf.Lerp(curl, Mathf.Lerp(40f * (1f - falls), -30f, pose), fly);
                    wrist = Vector3.Lerp(wrist, shoulder + trunk * new Vector3(side * 0.02f, -0.105f, 0.05f + 0.03f * Mathf.Sin(t * 21f + k)), reel);
                    var hinge = Vector3.right;
                    if (k == 1 && hits > 0f)
                    {
                        float much = Ease(Mathf.Clamp01(hits * 1.6f)), sweep = Mathf.Lerp(68f, -48f, across);
                        var hit = shoulder + Quaternion.Euler(0f, sweep, 0f) * new Vector3(0f, 0.012f, 0.155f);
                        hinge = Quaternion.Euler(0f, sweep * much, 0f) * hinge;
                        wrist = Vector3.Lerp(wrist, hit, much); curl = Mathf.Lerp(curl, -25f, much);
                    }
                    wrist.y = Mathf.Max(wrist.y, floor + 0.012f + 0.024f * Mathf.Cos(curl * Mathf.Deg2Rad) + 0.030f * Mathf.Sin(curl * Mathf.Deg2Rad)); // jumping down, they are there first
                    Limb(a, a + 1, paw, wrist, Vector3.back, Vector3.Cross(trunk * hinge, wrist - shoulder) + trunk * new Vector3(side * 0.3f * low, 0f, 0f), blade);
                    Turn[paw] = body * Quaternion.Euler(curl, side * 4f, 0f);
                }
                else
                {
                    int a = (int)(k == 2 ? B.ThighL : B.ThighR), foot_ = a + 2, toe = bone;
                    var foot = new Vector3(Rest[toe].x * Mathf.Lerp(1f, 0.85f, run) + at * past.x, Rest[toe].y + high, Rest[toe].z + 0.022f + go + 0.03f * run + 0.045f * wound);
                    foot = Vector3.Lerp(foot, new Vector3(side * 0.062f, 0.014f, 0.022f), sat);
                    float heel = -go * 190f + 28f * up * walk + 14f * gone * (1f - up) - 74f * sat - 30f * wound;
                    var hip = On(0, Rest[a]);
                    var jumps = Vector3.Lerp(new Vector3(0f, -0.150f, -0.115f), new Vector3(0f, -0.150f, 0.03f), falls);
                    var leaps = Vector3.Lerp(new Vector3(0f, -0.070f, -0.205f), new Vector3(0f, -0.145f, 0.055f), falls * falls);
                    foot = Vector3.Lerp(foot, hip + trunk * Vector3.Lerp(jumps, leaps, pose), fly); heel = Mathf.Lerp(heel, Mathf.Lerp(40f * (1f - falls), Mathf.Lerp(78f, 0f, falls), pose), fly);
                    foot = Vector3.Lerp(foot, hip + trunk * new Vector3(side * 0.015f, -0.125f, 0.02f + 0.03f * Mathf.Sin(t * 19f + k * 2f)), reel); heel = Mathf.Lerp(heel, 0f, reel);
                    var way = body * Quaternion.Euler(heel, 0f, 0f);
                    foot.y = Mathf.Max(foot.y, floor + Rest[toe].y);
                    var ankle = foot + way * (Rest[foot_] - Rest[toe]);
                    Limb(a, a + 1, foot_, ankle, Vector3.forward, Vector3.Cross(trunk * Vector3.left, ankle - hip) + trunk * new Vector3(side * 0.035f * sat, 0f, 0f));
                    Turn[foot_] = way; At[toe] = At[foot_] + way * (Rest[toe] - Rest[foot_]); // where the leg really gets to
                    Turn[toe] = body * Quaternion.Euler(Mathf.Clamp(heel, 0f, 50f) * Mathf.Lerp(0.35f, 0.8f, Mathf.Max(up * walk, loose)), side * 4f, 0f);
                }
            }
        }

        void Coat(Cat c, CatsState s, bool wades, float cry, bool won, float flat, float dt)
        {
            if (fur == null) return;
            blink -= dt;
            if (blink < -0.16f) blink = Random.Range(1.6f, 5.5f);
            bool pleased = s.Over && won || c.Doing == Doing.Give || c.Zoom > Rules.ZoomTime - 0.4f;
            float shut = blink < 0f ? Mathf.Sin(-blink / 0.16f * Mathf.PI) : 0f;
            lids = Follow(lids, Mathf.Max(pleased ? 0.62f : c.Doing == Doing.Stun ? 0.45f : c.Wet > 0f ? 0.35f : flat < 0.5f ? 0.28f : 0.10f, cry * 0.5f), 12f, dt);
            pupil = Follow(pupil, wound > 0.05f ? 0.55f + 0.45f * wound : c.Doing == Doing.Leap || puff > 0.2f ? 1f : c.Sneaking ? 0.62f : 0.30f, 8f, dt);
            float wet = Mathf.Clamp01(c.Wet / 1.5f), blow = Mathf.Clamp01(speed / 6f);
            var against = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.75f * blow);
            drag = Vector3.Lerp(drag, against + Vector3.up * Mathf.Clamp(rise * 0.12f, -0.5f, 0.5f), 1f - Mathf.Exp(-9f * dt));

            block.Clear();
            Color a = coats[who], b = stripes[who], w = whites[who], team = Make.PlayerColors[who], iris = irises[who];
            float safe = c.Safe > 0f && !s.Over ? 0.35f * (0.5f + 0.5f * Mathf.Sin(s.Time * 24f)) : 0f;
            block.SetVector(coatA, new Vector4(a.r, a.g, a.b, wet)); block.SetVector(coatB, new Vector4(b.r, b.g, b.b, Mathf.Max(puff, 0f))); block.SetVector(coatC, new Vector4(w.r, w.g, w.b, safe));
            block.SetVector(dragId, drag);
            fur.SetPropertyBlock(block);
            if (bits == null) return;
            block.Clear();
            block.SetVector(teamId, new Vector4(team.r, team.g, team.b, 0.06f + safe)); block.SetVector(tintId, new Vector4(1f, 1f, 1f, 0f));
            block.SetVector(eyeId, new Vector4(iris.r, iris.g, iris.b, pupil)); block.SetVector(lookId, new Vector4(Mathf.Max(lids, shut), a.r, a.g, a.b));
            bits.SetPropertyBlock(block);
        }
    }
}
