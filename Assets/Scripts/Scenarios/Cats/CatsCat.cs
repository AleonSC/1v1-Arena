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

        float gait, speed, low, sit, still, air, high, turnRate, lastYaw, lag, happy, wound, headYaw, headPitch, mew = 9f, shake = 9f, blink = 3f, twitch = 2f, ear, lids, pupil = 0.3f, purr, puff, hold;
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

        /// <summary>over: seconds since the end. won: whether this one did.</summary>
        public void Update(Cat c, CatsState s, bool won, float over, float dt)
        {
            float t = s.Time + over;
            if (!started) { started = true; lastYaw = c.Yaw; high = c.High; headYaw = 0f; }
            mew += dt; shake += dt; puff = Mathf.MoveTowards(puff, 0f, dt * 0.8f);
            if (dt > 0f)
            {
                speed = Follow(speed, c.Going.magnitude, 14f, dt);
                turnRate = Follow(turnRate, Mathf.DeltaAngle(lastYaw, c.Yaw) / dt, 10f, dt);
                lag = Follow(lag, Mathf.Clamp(turnRate, -420f, 420f), 5f, dt);
                // Small steps up and down are walked, not jumped.
                high = c.Grounded && Mathf.Abs(high - c.High) < 0.4f ? Follow(high, c.High, 20f, dt) : c.High;
            }
            lastYaw = c.Yaw;

            bool windy = c.Doing == Doing.Wind, leaps = c.Doing == Doing.Leap, stunned = c.Doing == Doing.Stun, wades = GiftSim.Wading(c);
            still = speed < 0.15f && c.Grounded && !c.Sneaking && c.Doing == Doing.Free && c.Swat < 0f ? still + dt : 0f;
            sit = Mathf.MoveTowards(sit, still > (s.Over ? 0.3f : 3.2f) ? 1f : 0f, dt * (still > 0f ? 2.2f : 7f));
            low = Follow(low, windy ? 0.070f + 0.018f * c.Wind : c.Sneaking ? 0.050f : c.Doing == Doing.Miss ? 0.055f : c.Doing == Doing.Give ? 0.030f : stunned ? 0.06f : 0f, 13f, dt);
            air = Mathf.MoveTowards(air, c.Grounded ? 0f : 1f, dt * (c.Grounded ? 11f : 14f));
            wound = Follow(wound, windy ? c.Wind : 0f, 12f, dt);
            happy = Mathf.MoveTowards(happy, c.Carry >= 0 || c.Zoom > 0f || c.Doing == Doing.Give || s.Over && won ? 1f : 0f, dt * 3f);
            hold = Mathf.MoveTowards(hold, c.Carry >= 0 ? 1f : 0f, dt * 9f);

            float walk = Mathf.Clamp01(speed / 0.4f) * (1f - air), trot = Between(0.9f, 1.9f, speed), run = Between(2.3f, 3.8f, speed) * (c.Sneaking ? 0f : 1f);
            float stride = Mathf.Lerp(Mathf.Lerp(0.27f, 0.44f, trot), 1.30f, run);
            gait = Mathf.Repeat(gait + speed / stride * dt, 1f);
            float beat = gait * 2f * Mathf.PI, flex = Mathf.Sin(beat + 0.5f) * run * (1f - air), sat = Ease(sit), flat = 1f - sat;
            float breath = Mathf.Sin(t * 2.4f + who) * (1f - walk);

            // ---- The trunk. x turns the nose down.
            float nose = c.Grounded ? 0f : -Mathf.Clamp(c.Rise * (leaps ? 8f : 7f), -30f, 34f);
            float tilt = Mathf.Lerp(0f, nose, air) + 6f * Mathf.Cos(beat + 0.5f) * run * (1f - air) + (windy || wound > 0.05f ? 7f * wound : 0f) - 34f * sat;
            float wiggle = wound * Mathf.Sin(t * 25f) * Mathf.Lerp(0.25f, 1f, wound), rock = shake < 0.75f ? Mathf.Sin(shake * 62f) * 26f * Mathf.Sin(Mathf.PI * shake / 0.75f) : 0f;
            float lean = Mathf.Clamp(-turnRate * 0.035f, -13f, 13f) * Mathf.Clamp01(speed / 3f) + rock, over_ = 0f;
            if (stunned) { float k = Mathf.Clamp01(c.Since / 0.45f); over_ = 360f * Ease(k); lean += over_; }
            float bob = -0.010f * Mathf.Abs(Mathf.Sin(beat)) * walk * (1f - run) + 0.022f * Mathf.Sin(beat - 0.9f) * run * (1f - air) + 0.0015f * breath;
            var hips = Rest[0] + new Vector3(0.012f * Mathf.Sin(beat) * walk * (1f - run) + 0.017f * wiggle, bob - low - 0.128f * sat, 0.030f * sat - 0.022f * wound);
            if (stunned) hips.y = Mathf.Lerp(hips.y, 0.10f + 0.06f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(c.Since / 0.45f)), Mathf.Clamp01(4f - Mathf.Abs(c.Since - 0.22f) * 14f));
            var middle = new Vector3(0f, 0.20f, 0f); // it turns round its middle in the air, and round its hind legs on the ground
            var trunk = Quaternion.Euler(tilt, 0f, lean);
            hips = Vector3.Lerp(hips, middle + trunk * (hips - middle), Mathf.Max(air, stunned ? 1f : 0f));
            At[(int)B.Hips] = hips;
            Turn[(int)B.Hips] = trunk * Quaternion.Euler(-10f * flex, 9f * wiggle + 4f * Mathf.Sin(beat) * walk * (1f - run), 0f);
            float bend = Mathf.Clamp(turnRate * 0.05f, -20f, 20f), stretch = leaps ? -7f * air : 0f, arch = 10f * puff;
            Hang((int)B.Spine, Quaternion.Euler(10f * flex + stretch + 5f * sat + arch, bend * 0.6f - 6f * wiggle, 0f));
            Hang((int)B.Chest, Quaternion.Euler(10f * flex + stretch + 9f * sat - 4f * wound + arch + 0.5f * breath, bend * 0.6f - 4f * wiggle - 5f * Mathf.Sin(beat) * walk * (1f - run), 0f));

            // ---- The head looks where the player does, or ahead when it's in a hurry.
            float ahead = Mathf.DeltaAngle(c.Yaw, c.View), glance = Mathf.Clamp(ahead, -72f, 72f) * Mathf.Lerp(1f, 0.35f, run), up = Mathf.Clamp(c.Pitch * 0.55f + 6f, -24f, 26f);
            if (s.Over) { glance = 0f; up = won ? 14f : -20f; }
            if (stunned) { glance = 24f * Mathf.Sin(c.Since * 19f); up = -8f; }
            if (sat > 0.5f && !s.Over) glance += 16f * Mathf.Sin(t * 0.7f + who * 2f) * Mathf.Clamp01(Mathf.Sin(t * 0.31f + who));
            headYaw = Follow(headYaw, glance, 11f, dt); headPitch = Follow(headPitch, windy ? 2f : c.Sneaking ? 4f : up, 9f, dt);
            float cry = mew < 0.75f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(mew / 0.75f)) : 0f, give = c.Doing == Doing.Give ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(c.Since / Rules.GiveTime)) : 0f;
            float pitch = -headPitch - 16f * cry + 34f * give + 10f * hold * (1f - give) * run - 5f * hold + (leaps ? 8f : 0f) * air + 3f * flex;
            var face = Quaternion.Euler(pitch, headYaw, rock * 0.9f + (stunned ? over_ : 0f) + 7f * Mathf.Sin(t * 0.9f + who * 3f) * sat);
            float crane = -44f * Mathf.Clamp01(low / 0.06f) * (1f - air) - 12f * run; // sneaking, the neck goes forward instead of up
            Point((int)B.Neck, Quaternion.Slerp(Turn[(int)B.Chest], face, 0.45f) * Quaternion.Euler(-crane + 30f * give + 8f * sat, 0f, 0f));
            Point((int)B.Head, face);
            Hang((int)B.Jaw, Quaternion.Euler(24f * Mathf.Max(cry, 0.85f * give) + 15f * hold * (1f - give) + (leaps ? 14f : 0f) + (stunned ? 12f : 0f), 0f, 0f));
            twitch -= dt;
            if (twitch < -0.14f) twitch = Random.Range(0.8f, 4f);
            ear = Follow(ear, stunned || puff > 0.4f ? 1f : wound > 0.2f ? -0.45f : c.Wet > 0f ? 0.6f : run * 0.35f, 10f, dt);
            float flick = twitch < 0f ? 20f * Mathf.Sin(-twitch / 0.14f * Mathf.PI) : 0f;
            Hang((int)B.EarL, Quaternion.Euler(-34f * Mathf.Max(ear, 0f) + 6f * Mathf.Min(ear, 0f), -46f * ear - flick, 26f * Mathf.Max(ear, 0f)));
            Hang((int)B.EarR, Quaternion.Euler(-34f * Mathf.Max(ear, 0f) + 6f * Mathf.Min(ear, 0f), 46f * ear, -26f * Mathf.Max(ear, 0f)));

            Tail(t, tilt - 10f * flex, walk, run, sat, c, dt);
            Legs(c, t, walk, trot, run, sat, leaps, stunned, trunk);

            // On its way over it lies on its back, not in the ground.
            var spot = new Vector3(c.At.x, high, c.At.y);
            Place(spot, Quaternion.Euler(0f, c.Yaw, 0f));
            var turn = Quaternion.Euler(0f, c.Yaw, 0f);
            Mouth = spot + turn * (Whole ? On((int)B.Head, mouth) : mouth); MouthTurn = turn * face;
            Crown = spot + turn * (Whole ? On((int)B.Head, crown) : crown);

            Coat(c, s, wades, cry, give, won, flat, dt);
        }

        void Tail(float t, float tilt, float walk, float run, float sat, Cat c, float dt)
        {
            // How far up its root points, and how much each piece bends on from there: hanging in a lazy S, straight up when there's something to be proud of, low when hunting.
            float hunt = Mathf.Max(wound, c.Sneaking ? 0.8f : 0f), proud = Ease(happy) * (1f - air) * (1f - hunt);
            float raise = Mathf.Lerp(Mathf.Lerp(-34f, 6f, run), 74f, proud), curl = Mathf.Lerp(Mathf.Lerp(13f, 3f, run), 5f, proud);
            raise = Mathf.Lerp(raise, -22f, hunt); curl = Mathf.Lerp(curl, 5f, hunt);
            raise = Mathf.Lerp(raise, -8f - 14f * Mathf.Clamp(c.Rise * 0.3f, -1f, 1f), air); curl = Mathf.Lerp(curl, -4f, air);
            raise = Mathf.Lerp(raise, 0f, sat * (1f - proud)); curl = Mathf.Lerp(curl, 1.2f, sat * (1f - proud));
            if (puff > 0f) { raise = Mathf.Lerp(raise, 62f, puff); curl = Mathf.Lerp(curl, 8f, puff); }
            float sway = Mathf.Lerp(9f, 5f, run) + 5f * proud, pace = Mathf.Lerp(1.7f, 7f, Mathf.Max(run, walk * 0.4f)), wrap = 25f * sat * (1f - proud) * (who == 0 ? 1f : -1f);
            for (int i = 0; i < 6; i++)
            {
                float wave = Mathf.Sin(t * pace - i * 0.75f + who * 2f), tip = i / 5f;
                float side = sway * wave * (0.4f + 0.6f * tip) - lag * 0.034f * (1f - 0.3f * tip) + wrap;
                if (wound > 0.05f && i > 2) side += 20f * wound * Mathf.Sin(t * 13f - i); // the tip gives it away
                Hang((int)B.Tail1 + i, i == 0 ? Quaternion.Euler(raise - tilt, side * 0.6f, 0f) : Quaternion.Euler(curl + 3f * Mathf.Sin(t * pace * 0.8f - i * 0.6f), side, 0f));
            }
        }

        // When each foot comes down, as a part of the stride: front left and right, hind left and right.
        static readonly float[] walks = { 0.25f, 0.75f, 0f, 0.5f }, trots = { 0.5f, 1f, 0f, 0.5f }, runs = { 0.44f, 0.56f, 0f, 0.10f };

        void Legs(Cat c, float t, float walk, float trot, float run, float sat, bool leaps, bool stunned, Quaternion trunk)
        {
            float duty = Mathf.Lerp(0.62f, 0.36f, run), reach = Mathf.Lerp(Mathf.Lerp(0.115f, 0.17f, trot), 0.235f, run) * walk, lift = Mathf.Lerp(0.034f, 0.062f, Mathf.Max(run, trot * 0.6f)) * walk;
            float swat = c.Swat >= 0f && c.Swat < Rules.SwatTime ? c.Swat / Rules.SwatTime : -1f, falls = Mathf.Clamp01(-c.Rise / 3f);
            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2;
                float side = k % 2 == 0 ? -1f : 1f, phase = Mathf.Repeat(gait + 1f - Mathf.Lerp(Mathf.Lerp(walks[k], trots[k], trot), runs[k], run), 1f), go, rise = 0f;
                if (phase < duty) go = 0.5f - phase / duty;
                else { float u = (phase - duty) / (1f - duty); go = Ease(u) - 0.5f; rise = Mathf.Sin(Mathf.PI * u) * lift; }
                go *= reach;
                if (front)
                {
                    int a = (int)(k == 0 ? B.UpperArmL : B.UpperArmR), paw = a + 2;
                    var foot = new Vector3(Rest[paw].x * Mathf.Lerp(1f, 0.72f, run), rise, Rest[paw].z + 0.012f + go + 0.055f * run + 0.035f * wound);
                    foot = Vector3.Lerp(foot, new Vector3(side * 0.030f, 0f, 0.128f), sat);
                    if (c.Doing == Doing.Miss) foot += new Vector3(side * 0.02f, 0f, 0.07f * (1f - c.Since / Rules.MissTime));
                    var wrist = foot + new Vector3(0f, 0.036f, -0.022f);
                    float curl = rise / 0.05f * 48f;
                    var shoulder = On((int)B.Chest, Rest[a]);
                    if (air > 0f)
                    {
                        var stretch = leaps ? Vector3.Lerp(new Vector3(side * 0.008f, 0.012f, 0.158f), new Vector3(side * 0.006f, -0.100f, 0.112f), falls) : Vector3.Lerp(new Vector3(0f, -0.095f, 0.070f), new Vector3(0f, -0.150f, 0.045f), falls);
                        wrist = Vector3.Lerp(wrist, shoulder + trunk * stretch, air); curl = Mathf.Lerp(curl, leaps ? -30f : 40f * (1f - falls), air);
                    }
                    if (stunned) wrist = shoulder + trunk * new Vector3(side * 0.02f, -0.105f, 0.05f + 0.03f * Mathf.Sin(t * 21f + k));
                    if (swat >= 0f && k == 1)
                    {
                        // Out to the side, across, and back.
                        float sweep = Mathf.Lerp(68f, -48f, Ease(Mathf.Clamp01((swat - 0.15f) / 0.5f))) , out_ = Mathf.Sin(Mathf.PI * Mathf.Clamp01(swat * 1.05f));
                        var hit = shoulder + Quaternion.Euler(0f, sweep, 0f) * new Vector3(0f, 0.012f, 0.155f);
                        wrist = Vector3.Lerp(wrist, hit, Mathf.Clamp01(out_ * 1.8f)); curl = -25f * out_;
                    }
                    Limb(a, a + 1, paw, wrist, Vector3.back, trunk * Vector3.back);
                    Turn[paw] = (air > 0.5f || stunned ? trunk : Quaternion.identity) * Quaternion.Euler(curl, side * 4f, 0f);
                }
                else
                {
                    int a = (int)(k == 2 ? B.ThighL : B.ThighR), foot_ = a + 2, toe = a + 3;
                    var foot = new Vector3(Rest[toe].x * Mathf.Lerp(1f, 0.85f, run), Rest[toe].y + rise, Rest[toe].z + 0.022f + go + 0.03f * run + 0.045f * wound);
                    foot = Vector3.Lerp(foot, new Vector3(side * 0.062f, 0.014f, 0.022f), sat);
                    float heel = -go * 190f + rise * 420f - 74f * sat - 30f * wound;
                    var hip = On(0, Rest[a]);
                    if (air > 0f)
                    {
                        var stretch = leaps ? Vector3.Lerp(new Vector3(0f, -0.070f, -0.205f), new Vector3(0f, -0.145f, 0.055f), falls * falls) : Vector3.Lerp(new Vector3(0f, -0.150f, -0.115f), new Vector3(0f, -0.150f, 0.03f), falls);
                        foot = Vector3.Lerp(foot, hip + trunk * stretch, air); heel = Mathf.Lerp(heel, leaps ? Mathf.Lerp(78f, 0f, falls) : 40f * (1f - falls), air);
                    }
                    if (stunned) { foot = hip + trunk * new Vector3(side * 0.015f, -0.125f, 0.02f + 0.03f * Mathf.Sin(t * 19f + k * 2f)); heel = 0f; }
                    var way = (air > 0.5f || stunned ? trunk : Quaternion.identity) * Quaternion.Euler(heel, 0f, 0f);
                    var ankle = foot + way * (Rest[foot_] - Rest[toe]);
                    Limb(a, a + 1, foot_, ankle, Vector3.forward, trunk * new Vector3(side * 0.25f * sat, 0f, 1f));
                    foot = At[foot_] + way * (Rest[toe] - Rest[foot_]); // where the leg really gets to
                    Turn[foot_] = way; At[toe] = foot;
                    Turn[toe] = (air > 0.5f || stunned ? trunk : Quaternion.identity) * Quaternion.Euler(Mathf.Clamp(heel, 0f, 50f) * 0.8f, side * 4f, 0f);
                }
            }
        }

        void Coat(Cat c, CatsState s, bool wades, float cry, float give, bool won, float flat, float dt)
        {
            if (fur == null) return;
            blink -= dt;
            if (blink < -0.16f) blink = Random.Range(1.6f, 5.5f);
            bool pleased = s.Over && won || c.Doing == Doing.Give || c.Zoom > Rules.ZoomTime - 0.4f;
            float shut = blink < 0f ? Mathf.Sin(-blink / 0.16f * Mathf.PI) : 0f;
            lids = Follow(lids, Mathf.Max(pleased ? 0.62f : c.Doing == Doing.Stun ? 0.45f : c.Wet > 0f ? 0.35f : flat < 0.5f ? 0.28f : 0.10f, cry * 0.5f), 12f, dt);
            pupil = Follow(pupil, wound > 0.05f ? 0.55f + 0.45f * wound : c.Doing == Doing.Leap || puff > 0.2f ? 1f : c.Sneaking ? 0.62f : 0.30f, 8f, dt);
            float wet = Mathf.Clamp01(c.Wet / 1.5f), blow = Mathf.Clamp01(speed / 6f);
            var against = Quaternion.Euler(0f, c.Yaw, 0f) * new Vector3(0f, 0f, 0.75f * blow);
            drag = Vector3.Lerp(drag, against + Vector3.up * Mathf.Clamp(c.Rise * 0.12f, -0.5f, 0.5f), 1f - Mathf.Exp(-9f * dt));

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
