using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody does who runs and climbs, for Stance: any game can fill this in.</summary>
    public struct Moves
    {
        public enum Is { Run, Air, Climb, Hang, Surf, Burn, Win }
        public Is Now;
        /// <summary>Seconds they have done that. Any clock, a little different for each. Rounds of the legs, two steps each.</summary>
        public float For, Clock, Rounds;
        /// <summary>Metres a second over the ground, and upwards.</summary>
        public float Speed, Rise;
        /// <summary>Surf: how steep it goes down, in degrees.</summary>
        public float Slope;
        /// <summary>Seconds since they last threw or shoved something, and how long they still reel from a knock.</summary>
        public float Threw, Shoved, Stunned;
        /// <summary>Something under the left arm. What they stand on gives way.</summary>
        public bool Carries, Panics;
        /// <summary>1: they've won. -1: they've lost.</summary>
        public float Mood;
        /// <summary>Where the head looks, from the way the body faces, in degrees.</summary>
        public float LookYaw, LookPitch;
    }

    /// <summary>What a body does on the run: see Moves.</summary>
    public sealed partial class Stance
    {
        const float Fast = 5.5f;

        /// <summary>One foot of a run. phase 0: it comes down in front.</summary>
        static void Stride(float phase, float k, out Vector3 at, out float pitch)
        {
            const float down = 0.4f, reach = 0.30f, off = 46f;
            phase -= Mathf.Floor(phase);
            if (phase < down)
            {
                float t = phase / down;
                pitch = Roll(t, off) * k;
                at = new Vector3(0f, Mathf.Max(0.05f * Q.Ease(0.75f, 1f, t) * k, Tipped(pitch)), Mathf.Lerp(reach, -reach, t) * k);
                return;
            }
            float s = (phase - down) / (1f - down);
            pitch = (Mathf.Lerp(off, -12f, Q.Ease(s)) + 40f * Mathf.Sin(Mathf.Sqrt(s) * Mathf.PI) * (1f - s)) * k;
            at = new Vector3(0f, Mathf.Max((0.05f * (1f - s) + 0.27f * Mathf.Sin(Mathf.Pow(s, 0.75f) * Mathf.PI)) * k, Tipped(pitch)), Mathf.Lerp(-reach, reach, Q.Ease(s)) * k);
        }

        static Aim Running(in Moves m)
        {
            var a = Stand(m.Clock);
            float k = Mathf.Clamp01(m.Speed / Fast), p = m.Rounds, swing = Mathf.Cos(p * 2f * Mathf.PI), on = Q.Ease(0f, 0.12f, k);
            if (k <= 0.01f) return a;
            var r = a;
            k = 0.35f + 0.65f * k;
            Stride(p, k, out Vector3 left, out float pl);
            Stride(p + 0.5f, k, out Vector3 right, out float pr);
            r.FootL = new Vector3(-0.065f, Frame.Ankle, 0.02f) + left; r.FootR = new Vector3(0.065f, Frame.Ankle, 0.02f) + right;
            r.FootTurnL = Q.Euler(pl, -3f, 0f); r.FootTurnR = Q.Euler(pr, 3f, 0f);
            r.KneeL = new Vector3(-0.1f, 0f, 1f); r.KneeR = new Vector3(0.1f, 0f, 1f);
            r.Hips = new Vector3(0f, 0.558f + 0.032f * k * Mathf.Cos((p - 0.45f) * 4f * Mathf.PI), 0.02f * k);
            r.HipsTurn = Q.Euler(10f * k, 11f * k * swing, 3f * k * swing);
            r.ChestTurn = Q.Euler(17f * k, -15f * k * swing, 3f * k * swing);
            r.HeadTurn = Q.Euler(4f * k, 0f, -2f * k * swing);
            // Elbows bent, hands from behind the hips to the chin.
            Pump(ref r, false, 0.5f + 0.5f * swing, k);
            Pump(ref r, true, 0.5f - 0.5f * swing, k);
            return Aim.Swing(a, r, on);
        }

        /// <summary>back: 0 the hand is in front, 1 behind.</summary>
        static void Pump(ref Aim a, bool right, float back, float k)
        {
            float side = right ? 1f : -1f;
            Aim front = a, behind = a;
            void Put(ref Aim to, Vector3 hand, Quaternion turn)
            {
                var elbow = new Vector3(side * 0.55f, -0.35f, -1f);
                if (right) { to.HandR = hand; to.HandTurnR = turn; to.ElbowR = elbow; } else { to.HandL = hand; to.HandTurnL = turn; to.ElbowL = elbow; }
            }
            Put(ref front, new Vector3(side * 0.115f, 0.70f + 0.17f * k, 0.12f + 0.17f * k), Q.Euler(-150f * k - 30f, -side * 18f, 0f));
            Put(ref behind, new Vector3(side * 0.255f, 0.665f, -0.02f - 0.11f * k), Q.Euler(-52f, -side * 10f, 0f));
            Aim.Arm(front, behind, back, right, ref a);
        }

        static Aim Leaping(in Moves m)
        {
            var a = Stand(m.Clock);
            float up = Q.Ease(-3f, 4f, m.Rise), t = m.Clock, wheel = t * 15f, far = Q.Ease(1f, 5f, m.Speed);
            // On the way up: one knee high, one arm too.
            var rise = a;
            rise.Hips = new Vector3(0f, 0.60f, 0f); rise.HipsTurn = Q.Euler(9f * far, 8f, 0f); rise.ChestTurn = Q.Euler(10f * far - 4f, -12f, 0f); rise.HeadTurn = Q.Euler(-8f, 0f, 0f);
            rise.FootL = new Vector3(-0.075f, 0.135f, -0.25f - 0.05f * far); rise.FootTurnL = Q.Euler(62f, 0f, 0f);
            rise.FootR = new Vector3(0.085f, 0.325f, 0.17f + 0.08f * far); rise.FootTurnR = Q.Euler(8f, 4f, 0f);
            rise.HandL = new Vector3(-0.235f, 1.13f, 0.185f); rise.HandTurnL = Q.Euler(-158f, 12f, 0f); rise.ElbowL = new Vector3(-1f, -0.3f, 0.1f);
            rise.HandR = new Vector3(0.335f, 0.80f, -0.10f); rise.HandTurnR = Q.Euler(20f, -8f, 48f); rise.ElbowR = new Vector3(0.6f, 0.1f, -1f);
            // And down: arms going round, feet looking for something to stand on.
            var fall = a;
            float sin = Mathf.Sin(wheel), cos = Mathf.Cos(wheel);
            fall.Hips = new Vector3(0f, 0.60f, -0.02f); fall.HipsTurn = Q.Euler(-6f, 0f, 0f); fall.ChestTurn = Q.Euler(9f, 5f * sin, 3f * cos); fall.HeadTurn = Q.Euler(16f, 0f, 0f);
            fall.FootL = new Vector3(-0.12f, 0.15f + 0.035f * sin, 0.13f + 0.06f * cos); fall.FootR = new Vector3(0.12f, 0.17f - 0.035f * sin, 0.02f - 0.06f * cos);
            fall.FootTurnL = Q.Euler(-10f + 14f * sin, -10f, 0f); fall.FootTurnR = Q.Euler(6f - 14f * sin, 10f, 0f);
            fall.HandL = new Vector3(-0.36f, 1.04f + 0.10f * sin, 0.03f + 0.10f * cos); fall.HandR = new Vector3(0.36f, 1.04f - 0.10f * sin, 0.03f - 0.10f * cos);
            fall.HandTurnL = Q.Euler(0f, 0f, -122f - 24f * sin); fall.HandTurnR = Q.Euler(0f, 0f, 122f - 24f * sin); fall.ElbowL = new Vector3(-0.3f, -1f, -0.3f); fall.ElbowR = new Vector3(0.3f, -1f, -0.3f);
            return Aim.Swing(fall, rise, up);
        }

        /// <summary>Up on to a ledge: both hands on it, a push, and a knee over it.</summary>
        static Aim Climbing(in Moves m)
        {
            var a = Stand(m.Clock);
            float push = Q.Ease(0.02f, 0.24f, m.For);
            a.Hips = new Vector3(0f, 0.60f, -0.06f + 0.05f * push); a.HipsTurn = Q.Euler(Mathf.Lerp(-8f, 26f, push), 0f, 0f); a.ChestTurn = Q.Euler(Mathf.Lerp(-6f, 34f, push), 0f, 0f); a.HeadTurn = Q.Euler(Mathf.Lerp(-24f, 4f, push), 0f, 0f);
            a.HandL = Vector3.Lerp(new Vector3(-0.17f, 1.17f, 0.24f), new Vector3(-0.21f, 0.52f, 0.24f), push); a.HandR = Vector3.Lerp(new Vector3(0.17f, 1.17f, 0.24f), new Vector3(0.21f, 0.52f, 0.24f), push);
            a.HandTurnL = Q.Euler(-96f, 10f, 0f); a.HandTurnR = Q.Euler(-96f, -10f, 0f); a.ElbowL = new Vector3(-1f, 0.2f, -0.6f); a.ElbowR = new Vector3(1f, 0.2f, -0.6f);
            a.FootL = Vector3.Lerp(new Vector3(-0.09f, 0.12f, -0.10f), new Vector3(-0.09f, 0.10f, -0.24f), push); a.FootTurnL = Q.Euler(40f, 0f, 0f);
            a.FootR = Vector3.Lerp(new Vector3(0.09f, 0.16f, -0.04f), new Vector3(0.12f, 0.33f, 0.16f), push); a.FootTurnR = Q.Euler(10f, 12f, 0f);
            return a;
        }

        /// <summary>How high the hands are over where the soles would be: whoever hangs is drawn a little higher than they stand.</summary>
        public const float Hands = 1.5f;
        /// <summary>How much longer arms are that go up past the head.</summary>
        const float Overhead = 1.3f;

        static Aim Hanging(in Moves m)
        {
            var a = Stand(m.Clock);
            float t = m.Clock, kick = Mathf.Sin(t * 5.2f), give = Mathf.Exp(-m.For * 5f);
            a.Hips = new Vector3(0f, 0.735f - 0.04f * give, -0.02f); a.HipsTurn = Q.Euler(-5f, 0f, 0f); a.ChestTurn = Q.Euler(-3f, 0f, 0f); a.HeadTurn = Q.Euler(-12f, 0f, 0f);
            a.HandL = new Vector3(-0.075f, Hands - 0.005f, 0.0f); a.HandR = new Vector3(0.075f, Hands - 0.035f, 0.0f);
            a.HandTurnL = Q.Euler(0f, 60f, 176f); a.HandTurnR = Q.Euler(0f, -60f, -176f); a.ElbowL = new Vector3(-1f, 0f, 0.3f); a.ElbowR = new Vector3(1f, 0f, 0.3f);
            a.FootL = new Vector3(-0.085f, 0.315f, -0.05f + 0.10f * kick); a.FootR = new Vector3(0.085f, 0.335f, -0.05f - 0.10f * kick);
            a.FootTurnL = Q.Euler(28f - 12f * kick, -6f, 0f); a.FootTurnR = Q.Euler(28f + 12f * kick, 6f, 0f);
            return a;
        }

        /// <summary>Their own head just fits between their arms, right under what they hang from. For anything bigger they go lower, and their hands further apart.</summary>
        static void Under(ref Aim a, float lower, float wide)
        {
            a.Hips.y -= lower; a.FootL.y -= lower; a.FootR.y -= lower;
            a.HandL.x = Mathf.Min(a.HandL.x, -wide); a.HandR.x = Mathf.Max(a.HandR.x, wide);
        }

        /// <summary>Sideways on something that goes by itself: the banister, or a chair on wheels.</summary>
        static Aim Surfing(in Moves m)
        {
            var a = Stand(m.Clock);
            float t = m.Clock, wave = Mathf.Sin(t * 6.1f) * 0.6f + Mathf.Sin(t * 9.7f) * 0.4f, slope = Mathf.Tan(m.Slope * Mathf.Deg2Rad);
            a.Hips = new Vector3(0.02f * wave, 0.475f, -0.02f); a.HipsTurn = Q.Euler(6f, 62f, 0f); a.ChestTurn = Q.Euler(13f, 46f, 6f * wave); a.HeadTurn = Q.Euler(6f, 6f, -4f * wave);
            a.FootL = new Vector3(0f, Frame.Ankle - 0.19f * slope, 0.19f); a.FootR = new Vector3(0f, Frame.Ankle + 0.19f * slope, -0.19f);
            a.FootTurnL = Q.Euler(0f, 62f, 0f); a.FootTurnR = Q.Euler(0f, 84f, 0f); a.KneeL = new Vector3(0.8f, 0f, 0.8f); a.KneeR = new Vector3(1f, 0f, -0.1f);
            a.HandL = new Vector3(-0.06f, 0.90f + 0.07f * wave, 0.38f); a.HandR = new Vector3(0.05f, 0.92f - 0.07f * wave, -0.38f);
            a.HandTurnL = Q.Euler(-104f - 14f * wave, 0f, 0f); a.HandTurnR = Q.Euler(104f - 14f * wave, 0f, 0f); a.ElbowL = new Vector3(-0.2f, -1f, 0f); a.ElbowR = new Vector3(-0.2f, -1f, 0f);
            return a;
        }

        /// <summary>Their pants are on fire: both hands behind, and running on nothing.</summary>
        static Aim Burning(in Moves m)
        {
            var a = Stand(m.Clock);
            float p = m.For * 5.5f, sin = Mathf.Sin(p * 2f * Mathf.PI), pat = Mathf.Sin(m.For * 38f) * 0.035f;
            a.Hips = new Vector3(0f, 0.60f, 0f); a.HipsTurn = Q.Euler(20f, 6f * sin, 0f); a.ChestTurn = Q.Euler(-6f, -8f * sin, 0f); a.HeadTurn = Q.Euler(-20f, 0f, 7f * sin);
            a.HandL = new Vector3(-0.115f, 0.60f + pat, -0.185f - Mathf.Abs(pat)); a.HandR = new Vector3(0.115f, 0.60f - pat, -0.185f - Mathf.Abs(pat));
            a.HandTurnL = Q.Euler(30f, 24f, 0f); a.HandTurnR = Q.Euler(30f, -24f, 0f); a.ElbowL = new Vector3(-1f, 0.3f, -0.5f); a.ElbowR = new Vector3(1f, 0.3f, -0.5f);
            Stride(p, 0.9f, out Vector3 l, out float pl); Stride(p + 0.5f, 0.9f, out Vector3 r, out float pr);
            a.FootL = new Vector3(-0.085f, 0.13f, 0.05f) + l; a.FootR = new Vector3(0.085f, 0.13f, 0.05f) + r; a.FootTurnL = Q.Euler(pl, 0f, 0f); a.FootTurnR = Q.Euler(pr, 0f, 0f);
            return a;
        }

        /// <summary>A shove takes both hands, a throw the right one. from: the pose without it.</summary>
        static Aim Shoving(in Aim from, float t)
        {
            if (t > 0.34f) return from;
            float out_ = Q.Ease(0f, 0.07f, t) * (1f - Q.Ease(0.16f, 0.34f, t));
            var a = from;
            a.ChestTurn = Q.Euler(24f, 0f, 0f);
            a.HandL = new Vector3(-0.10f, from.Hips.y + 0.31f, 0.44f); a.HandR = new Vector3(0.10f, from.Hips.y + 0.31f, 0.44f);
            a.HandTurnL = Q.Euler(-172f, 10f, 0f); a.HandTurnR = Q.Euler(-172f, -10f, 0f); a.ElbowL = new Vector3(-1f, -0.5f, 0f); a.ElbowR = new Vector3(1f, -0.5f, 0f);
            return Aim.Swing(from, a, out_);
        }

        static Aim Throwing(in Aim from, float t)
        {
            if (t > 0.45f) return from;
            float over = Q.Ease(0f, 0.16f, t);
            var a = from;
            a.ChestTurn = Q.Euler(Mathf.Lerp(-10f, 28f, over), Mathf.Lerp(28f, -24f, over), 0f);
            a.HandR = from.Hips + Vector3.Lerp(new Vector3(0.26f, 0.60f, -0.10f), new Vector3(0.02f, 0.22f, 0.40f), over); a.HandTurnR = Q.Euler(Mathf.Lerp(-200f, -80f, over), 0f, 0f); a.ElbowR = new Vector3(1f, 0.2f, 0f);
            return Aim.Swing(from, a, Q.Ease(0f, 0.08f, t) * (1f - Q.Ease(0.2f, 0.45f, t)));
        }

        static Aim Reeling(in Aim from, float t, float k)
        {
            var a = from;
            float w = Mathf.Sin(t * 21f);
            a.ChestTurn = Q.Euler(-24f, 6f * w, 5f * w); a.HeadTurn = Q.Euler(14f, 0f, 9f * w);
            a.HandL = from.Hips + new Vector3(-0.31f, 0.42f + 0.07f * w, 0.21f); a.HandR = from.Hips + new Vector3(0.31f, 0.42f - 0.07f * w, 0.21f);
            a.HandTurnL = Q.Euler(-130f, 0f, -20f); a.HandTurnR = Q.Euler(-130f, 0f, 20f); a.ElbowL = new Vector3(-0.6f, -1f, 0f); a.ElbowR = new Vector3(0.6f, -1f, 0f);
            return Aim.Swing(from, a, k);
        }

        Aim shown, from;
        Moves.Is doing;
        float changed, longer;
        const float Turnover = 0.14f;
        bool started;

        /// <summary>One moment of it. From one thing to the next it takes a moment.</summary>
        public void Take(in Moves m)
        {
            Aim a;
            float taller = Mask == null ? 0f : Mathf.Max(0f, Mask.Top - Mask.High + 0.01f); // than their own head
            if (started && m.Now != doing) { from = shown; changed = m.Clock; longer = LongL; }
            doing = m.Now;
            PadShown = Angry = false;
            Mouth = Mouth.Smile;
            switch (m.Now)
            {
                case Moves.Is.Air: a = Leaping(m); if (m.Rise < -4f) Mouth = Mouth.Oh; break;
                case Moves.Is.Climb: a = Climbing(m); Mouth = Mouth.Grit; break;
                case Moves.Is.Hang: a = Hanging(m); if (Mask != null) Under(ref a, taller, Mask.Side + 0.045f); Mouth = m.Speed > 2.5f ? Mouth.Grin : Mouth.Grit; break;
                case Moves.Is.Surf: a = Surfing(m); Mouth = Mouth.Grin; break;
                case Moves.Is.Burn: a = Burning(m); Mouth = Mouth.Oh; break;
                case Moves.Is.Win: a = Cheer(Stand(m.Clock), m.Clock, 1f); Mouth = Mouth.Grin; break;
                default: a = Running(m); break;
            }
            bool free = m.Now == Moves.Is.Run || m.Now == Moves.Is.Air;
            if (m.Panics && free)
            {
                a = Reeling(a, m.Clock * 0.8f, 0.55f);
                Mouth = Mouth.Oh;
            }
            if (m.Carries && m.Now != Moves.Is.Hang && m.Now != Moves.Is.Burn && m.Now != Moves.Is.Climb)
            {
                a.HandL = a.Hips + new Vector3(-0.27f, 0.10f, 0.12f); a.HandTurnL = Q.Euler(-62f, 40f, 0f); a.ElbowL = new Vector3(-1f, -0.2f, -0.7f);
            }
            if (free || m.Now == Moves.Is.Surf)
            {
                a = Throwing(Shoving(a, m.Shoved), m.Threw);
                if (m.Shoved < 0.3f || m.Threw < 0.3f) { Angry = true; Mouth = Mouth.Grit; }
                if (m.Stunned > 0f) { a = Reeling(a, m.Clock, Q.Ease(0f, 0.12f, m.Stunned)); Mouth = Mouth.Oh; }
            }
            if (m.Mood < 0f && m.Now == Moves.Is.Run) { a = Sulk(a, m.Clock, Q.Ease(-m.Mood)); Mouth = Mouth.Oh; }
            float yaw = Mathf.Clamp(m.LookYaw, -65f, 65f), pitch = Mathf.Clamp(m.LookPitch, -25f, 30f);
            a.ChestTurn = Q.Axis(yaw * 0.2f, 0f, 1f, 0f) * a.ChestTurn;
            a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch, 1f, 0f, 0f) * a.HeadTurn;
            float blink = Mathf.Repeat(m.Clock * 0.31f, 1f) * 3.2f;
            Eyes = blink < 0.13f ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : m.Now == Moves.Is.Burn ? 1.12f : 1f;
            if (started && m.Clock >= changed) a = Aim.Swing(from, a, Q.Ease(0f, Turnover, m.Clock - changed));
            else { started = true; changed = m.Clock - 1f; }
            LongL = LongR = Mathf.Lerp(longer, m.Now == Moves.Is.Hang ? Overhead + taller / (Frame.Arm + Frame.Fore) : 1f, Q.Ease(0f, Turnover, m.Clock - changed));
            shown = a;
            Solve(a);
        }
    }
}
