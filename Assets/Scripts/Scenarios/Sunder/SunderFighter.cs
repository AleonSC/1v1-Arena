using System.Collections.Generic;
using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// One of the two as seen: its joints with the parts of the model on them, its paints, and the way from one pose to the next.
    /// Every joint is on a spring, and so is the body as a whole: moves run into each other and take their speed along, the
    /// hips lead, and hands and feet follow.
    /// </summary>
    public sealed class SunderFighter
    {
        /// <summary>Where the joints are, in metres, the same as at the top of Art/Sunder/kiln.py and tarn.py.</summary>
        struct Build { public float Hips, Chest, Neck, ShoulderOut, ShoulderUp, Upper, Hip, Thigh, Shin, Ankle, Fore; }
        static readonly Build[] Builds =
        {
            new Build { Hips = 0.98f, Chest = 0.22f, Neck = 0.47f, ShoulderOut = 0.36f, ShoulderUp = 0.33f, Upper = 0.32f, Fore = 0.33f, Hip = 0.15f, Thigh = 0.44f, Shin = 0.44f, Ankle = 0.10f },
            new Build { Hips = 1.02f, Chest = 0.20f, Neck = 0.43f, ShoulderOut = 0.245f, ShoulderUp = 0.31f, Upper = 0.30f, Fore = 0.29f, Hip = 0.105f, Thigh = 0.47f, Shin = 0.46f, Ankle = 0.09f },
        };

        struct Part { public Renderer Renderer; public string Forms; }

        readonly int who;
        readonly Build b;
        readonly Transform root, hips, chest, head, orbit;
        readonly Transform[] upper = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2]; // 0 right, 1 left
        readonly List<Part> parts = new List<Part>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        readonly float[] was = new float[SunderPose.Count], now = new float[SunderPose.Count], want = new float[SunderPose.Count], drawn = new float[SunderPose.Count], speed = new float[SunderPose.Count];
        Quaternion turnWas = Quaternion.identity, turnNow = Quaternion.identity;
        Vector3 posWas, posNow, turning;
        /// <summary>Where the rules have it, how far off that it is drawn, and how fast it goes: all for each step. drift: how fast it went a moment ago.</summary>
        Vector3 ruled, off, pace, drift;
        float clock, shiver, shiverWas;
        /// <summary>How far it leans into a blow so that the blow gets there, and as of the last step.</summary>
        Vector3 lunge;
        /// <summary>How close the middles of the two have to be for a limb to touch the other one's body: the blows of a combo, a smash, and the one after a chase.</summary>
        static readonly float[][] Touch = { new[] { 0.80f, 0.60f, 0.62f, 0.82f, 0.94f, 0.55f, 0.72f }, new[] { 0.87f, 1.11f, 1.57f, 1.43f, 1.02f, 1.32f, 1.05f } };
        int leaps;
        bool fresh = true;
        int form = -1;
        float paint; // which form's paints it wears, with halves on the way up
        float flash;
        Color flashColor = Color.white;

        public bool Shown { get; private set; } = true;
        /// <summary>Where its energy is, and how strong, 0 to about 1: it is lit by that. Set by SunderView.</summary>
        public Vector3 Energy;
        public float Power;
        /// <summary>Which form's colours it wears, with halves on the way up.</summary>
        public float Paint => paint;
        /// <summary>The middle of the body, and the head, as last drawn.</summary>
        public Vector3 Heart => root.position;
        public Vector3 HeadAt => head.position + head.up * 0.12f;
        public Vector3 ChestAt => chest.TransformPoint(new Vector3(0f, 0.17f, 0.2f));
        public Vector3 Up => chest.up;
        public Vector3 Front => root.forward;
        /// <summary>How fast it is seen to move, in metres a second.</summary>
        public Vector3 Pace => drift * 60f;
        /// <summary>0 right, 1 left.</summary>
        public Vector3 Hand(int side) => fore[side].TransformPoint(new Vector3(0f, -b.Fore, 0f));
        public Vector3 Foot(int side) => foot[side].TransformPoint(new Vector3(0f, -0.04f, 0.08f));

        public SunderFighter(Transform parent, int player)
        {
            who = player;
            b = Builds[who];
            Transform Joint(string name, Transform on, float x, float y)
            {
                var t = new GameObject(name).transform;
                t.SetParent(on, false);
                t.localPosition = new Vector3(x, y, 0f);
                return t;
            }
            root = Joint(who == 0 ? "Kiln" : "Tarn", parent, 0f, 0f);
            hips = Joint("Hips", root, 0f, b.Hips - Rules.Middle);
            chest = Joint("Chest", hips, 0f, b.Chest);
            head = Joint("Head", chest, 0f, b.Neck);
            orbit = Joint("Orbit", chest, 0f, 0.1f);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;
                upper[k] = Joint("Upper", chest, side * b.ShoulderOut, b.ShoulderUp);
                fore[k] = Joint("Fore", upper[k], 0f, -b.Upper);
                thigh[k] = Joint("Thigh", hips, side * b.Hip, 0f);
                shin[k] = Joint("Shin", thigh[k], 0f, -b.Thigh);
                foot[k] = Joint("Foot", shin[k], 0f, -b.Shin);
            }
            Transform At(string part)
            {
                int side = part.EndsWith("L") ? 1 : 0;
                switch (part)
                {
                    case "Hips": return hips;
                    case "Head": return head;
                    case "Orbit": return orbit;
                    case "UpperL": case "UpperR": return upper[side];
                    case "ForeL": case "ForeR": return fore[side];
                    case "ThighL": case "ThighR": return thigh[side];
                    case "ShinL": case "ShinR": return shin[side];
                    case "FootL": case "FootR": return foot[side];
                    default: return chest;
                }
            }
            var holder = SunderLook.Put(who == 0 ? "Kiln" : "Tarn", parent, SunderLook.Body(who), (r, part, forms) => parts.Add(new Part { Renderer = r, Forms = forms }));
            var coats = new[] { SunderLook.Body(who), SunderLook.Line(who) };
            foreach (var p in parts)
            {
                p.Renderer.sharedMaterials = coats; // the same mesh once more, for the line round it
                string name = p.Renderer.name;
                name = name.Substring(0, name.LastIndexOf('_'));
                int dash = name.IndexOf('-');
                SunderLook.Hang(p.Renderer, holder, At(dash > 0 ? name.Substring(0, dash) : name));
            }
            Object.Destroy(holder.gameObject);
        }

        /// <summary>Forget where it was: it has jumped.</summary>
        public void Jump() => fresh = true;

        /// <summary>Light all over it for a moment.</summary>
        public void Flash(Color c, float how) { if (how < flash) return; flash = how; flashColor = c; }

        // ---------------------------------------------------------------- 60 times a second

        public void Tick(Duel d)
        {
            var f = d.P[who];
            System.Array.Copy(now, was, now.Length);
            turnWas = turnNow; posWas = posNow; shiverWas = shiver;
            // Nobody but the one with the stage moves while it is taken. A blow stops both for a moment, but not quite: a picture that stands still looks stuck.
            bool stopped = d.Stop > 0, waits = d.Star >= 0 && d.Star != who, jump = fresh || f.Hidden || f.St == St.Chase && f.F == Rules.ChaseHide || f.Leaps != leaps || (f.Pos - ruled).sqrMagnitude > 9f;
            leaps = f.Leaps;
            if (jump) { lunge = Vector3.zero; ruled = f.Pos; off = pace = drift = Vector3.zero; }
            else if (!waits && !(stopped && f.Pos == ruled)) Follow(f.Pos);
            Lunge(d);
            posNow = ruled + off + lunge;
            if (stopped && f.Helpless) { float shake = 0.045f * Mathf.Min(1f, d.Stop / 6f) * (d.Tick % 2 == 0 ? 1f : -1f); posNow += turnNow * new Vector3(shake, 0f, shake * 0.5f); }

            float step = jump ? 1f : waits ? 0f : stopped ? 0.12f : 1f;
            clock += step * Rules.Frame;
            if (step > 0f)
            {
                var feel = SunderPose.Of(d, who, clock, want, out var turn);
                if (feel.Sway > 0f) SunderPose.Sway(want, Quaternion.Inverse(turn) * (pace - drift) * 60f, feel.Sway);
                if (jump) { System.Array.Copy(want, now, now.Length); System.Array.Clear(speed, 0, speed.Length); turnNow = turn; turning = Vector3.zero; }
                else Reach(feel, turn, step);
                shiver = Mathf.Lerp(shiver, feel.Shiver, 0.3f);
            }
            if (jump) { posWas = posNow; System.Array.Copy(now, was, now.Length); turnWas = turnNow; shiverWas = shiver; }
            fresh = false;
            flash = Mathf.Max(0f, flash - 0.07f);
            // The new paint runs over it as it throws itself open.
            paint = f.Form < paint ? f.Form : Mathf.MoveTowards(paint, f.Form, 0.045f);
        }

        /// <summary>The body after where the rules have it. It keeps up at any speed, but takes a moment to change its own.</summary>
        void Follow(Vector3 to)
        {
            Vector3 way = to - ruled, slip = pace - way;
            new Spring(0.55f, 0.95f, 1f).Step(ref off, ref slip, Vector3.zero);
            ruled = to; pace = way + slip;
            if (ruled.y + off.y < 0f) { off.y = -ruled.y; pace.y = Mathf.Max(0f, pace.y); } // not into the ground
            drift = Vector3.Lerp(drift, pace, 0.13f);
        }

        /// <summary>The rules only ask how far apart they are. For the eye the fist has to land.</summary>
        void Lunge(Duel d)
        {
            Fighter f = d.P[who], o = d.P[1 - who];
            int blow = f.St == St.Strike ? f.Combo : f.St == St.Smash && f.Dur != 0 ? 5 : f.St == St.Chase ? 6 : -1;
            float at = blow < 0 ? 0f : blow < 5 ? Rules.StrikeAt[blow] : blow == 5 ? Rules.SmashAt : Rules.ChaseHit, gap = d.Gap;
            bool lands = blow >= 0 && f.F >= at - 3 && f.F <= at + 1 && !o.Hidden && gap < Rules.SmashReach;
            var to = lands ? (o.Pos - f.Pos) * (Mathf.Clamp(gap - Touch[who][blow], 0f, 1.2f) / Mathf.Max(0.1f, gap)) : Vector3.zero;
            lunge = Vector3.Lerp(lunge, to, lands ? 0.45f : 0.14f);
        }

        /// <summary>The host has put it somewhere else. It stays where it is seen to be, and makes up for that in the next few steps.</summary>
        public void Corrected(Vector3 by) { ruled += by; off -= by; }

        /// <summary>Some of the way to the pose it wants, from the hips outwards.</summary>
        void Reach(SunderPose.Feel feel, Quaternion turn, float step)
        {
            float legs = feel.Legs;
            Spring Part(float quick) => new Spring(feel.Quick * quick, feel.Damp, step);
            Spring body = Part(1f), trunk = Part(0.94f), arm = Part(0.97f), elbow = Part(0.88f), thigh = Part(legs), knee = Part(legs * 0.9f);
            for (int k = 0; k < now.Length; k++)
            {
                var on = k < SunderPose.Chest ? body : k < SunderPose.ArmR ? trunk : k < SunderPose.LegR ? (k - SunderPose.ArmR) % 4 == 3 ? elbow : arm : k < SunderPose.Toe && (k - SunderPose.LegR) % 4 != 3 ? thigh : knee;
                on.Step(ref now[k], ref speed[k], want[k]);
            }
            body.Step(ref turnNow, ref turning, turn);
        }

        // ---------------------------------------------------------------- every picture

        public void Draw(Duel d, float t, float time)
        {
            var f = d.P[who];
            bool shown = !f.Hidden;
            if (shown != Shown) { Shown = shown; root.gameObject.SetActive(shown); }
            if (form != f.Form)
            {
                form = f.Form;
                char c = (char)('0' + form);
                foreach (var p in parts) p.Renderer.enabled = p.Forms == null || p.Forms.IndexOf(c) >= 0;
            }
            for (int k = 0; k < drawn.Length; k++) drawn[k] = Mathf.Lerp(was[k], now[k], t);
            SunderPose.Shiver(drawn, time, Mathf.Lerp(shiverWas, shiver, t));
            Apply(drawn, Vector3.Lerp(posWas, posNow, t), Quaternion.Slerp(turnWas, turnNow, t));
            orbit.localRotation = Quaternion.AngleAxis(time * (who == 0 ? 46f : -34f), Vector3.up) * Quaternion.AngleAxis(7f * Mathf.Sin(time * 0.9f), Vector3.right);
            orbit.localPosition = new Vector3(0f, 0.1f + 0.05f * Mathf.Sin(time * 1.6f), 0f);

            int low = Mathf.Clamp(Mathf.FloorToInt(paint), 0, Rules.Top), high = Mathf.Min(low + 1, Rules.Top);
            var coat = SunderLook.Coat.Mix(SunderLook.Coats[who][low], SunderLook.Coats[who][high], paint - low);
            float heat = 1f;
            if (f.St == St.Gather) heat = 1f + 0.5f * Mathf.Clamp01(f.F / 30f);
            if (f.St == St.Aim || f.St == St.Smash && f.Dur == 0) heat = 1f + 0.9f * f.Charge;
            if (f.St == St.Beam || f.St == St.Clash || f.St == St.Unleash) heat = 1.8f;
            if (f.St == St.Ascend) heat = f.F < Rules.AscendAt ? 1f + 2.6f * f.F / Rules.AscendAt : 1f + 2f * Mathf.Exp(-(f.F - Rules.AscendAt) / 20f);
            if (f.St == St.Ko) heat = Mathf.Max(0.1f, 1f - f.F / 50f);
            var over = flashColor; over.a = Mathf.Clamp01(flash);
            if (flash <= 0.01f && f.Burning > 0) { over = new Color(1f, 0.35f, 0.06f, 0.16f + 0.08f * Mathf.Sin(time * 30f)); }
            if (flash <= 0.01f && f.Safe > 0 && f.St == St.Step) over = new Color(1f, 1f, 1f, 0.28f);
            Vector3 to = Energy - Heart;
            SunderLook.Dress(block, who, coat, SunderLook.Of(who, paint), over, Mathf.Min(heat, 2.4f), new Vector4(to.x, to.y, to.z, 0f) / Mathf.Max(0.05f, to.magnitude) + new Vector4(0f, 0f, 0f, Mathf.Clamp01(Power * 1.3f)), 0.5f + 0.5f * Mathf.Clamp01(Power));
            foreach (var p in parts) p.Renderer.SetPropertyBlock(block);
        }

        void Apply(float[] p, Vector3 pos, Quaternion turn)
        {
            root.position = pos + Vector3.up * (Rules.Middle + p[SunderPose.Lift]);
            root.rotation = turn * Twist(p, SunderPose.Lean);
            chest.localRotation = Twist(p, SunderPose.Chest);
            head.localRotation = Twist(p, SunderPose.Head);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;
                int a = k == 0 ? SunderPose.ArmR : SunderPose.ArmL, l = k == 0 ? SunderPose.LegR : SunderPose.LegL;
                upper[k].localRotation = Limb(p, a, side);
                fore[k].localRotation = Quaternion.AngleAxis(-p[a + 3], Vector3.right);
                thigh[k].localRotation = Limb(p, l, side);
                shin[k].localRotation = Quaternion.AngleAxis(p[l + 3], Vector3.right);
                foot[k].localRotation = Quaternion.AngleAxis(p[SunderPose.Toe], Vector3.right);
            }
        }

        static Quaternion Twist(float[] p, int at) => Quaternion.AngleAxis(p[at + 1], Vector3.up) * Quaternion.AngleAxis(p[at], Vector3.right) * Quaternion.AngleAxis(p[at + 2], Vector3.forward);

        static Quaternion Limb(float[] p, int at, float side) =>
            Quaternion.AngleAxis(-p[at], Vector3.right) * Quaternion.AngleAxis(p[at + 1] * side, Vector3.forward) * Quaternion.AngleAxis(-p[at + 2] * side, Vector3.up);
    }
}
