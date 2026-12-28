using UnityEngine;

namespace Den.Sim
{
    /// <summary>How somebody gets out of the way: feet planted and the body bent, or all of them somewhere else.</summary>
    public enum Dodge { None, Plant, Dive, Slide, Flip, Hop }

    /// <summary>
    /// What somebody is up to in the backyard (see Foam/Sim/Runner.cs, which fills this in): out of the way of foam darts, or behind the
    /// blaster. They stand at the origin and face +z, to where the other one is.
    /// </summary>
    public struct Dodger
    {
        /// <summary>Any clock, a little different for each.</summary>
        public float T;
        public Dodge Now;
        /// <summary>How long they have been at it, and how long it takes.</summary>
        public float For, Lasts;
        /// <summary>Which way they went, their right being 1.</summary>
        public Vector2 Way;
        /// <summary>Planted: how far the body hangs over to the right (x) and, below 0, backwards (y).</summary>
        public Vector2 Lean;
        /// <summary>0 to 1: how far down they have ducked.</summary>
        public float Low;
        /// <summary>How fast the legs go, 1 being a run, and how far through a stride.</summary>
        public Vector2 Flow;
        public float Stride;

        /// <summary>0 to 1: the blaster is up at their shoulder. Below that they only hold it. Holds: they have it at all.</summary>
        public float Aiming, Holds;
        /// <summary>Where it points: degrees to the right and up.</summary>
        public float Yaw, Pitch;
        /// <summary>0 to 1 each. Squeeze: the finger on the trigger, which shows. Kick: a dart has just left. Load: the drum gets a slap.</summary>
        public float Squeeze, Kick, Load;
        /// <summary>0 to 1 and back: arms swing for the throw, and go out for the catch.</summary>
        public float Toss, Catch;

        /// <summary>1 when a dart has just hit them, and from which side it came.</summary>
        public float Sting, Side;
        public float Cheer, Sulk;
        /// <summary>What they look at, their own way round.</summary>
        public Vector3 Eyes;
    }

    /// <summary>
    /// Somebody in the backyard. The dodges are Ricochet's (Neon/Sim/Stance.cs), for a body two thirds as large; ducking goes together
    /// with all that is done standing or planted.
    /// </summary>
    public sealed partial class Stance
    {
        /// <summary>The blaster's grip and how it is turned, while they have it: see Art/Foam/toys.py. Its barrel runs along z.</summary>
        public Vector3 Gun;
        public Quaternion GunTurn = Quaternion.identity;

        /// <summary>How much larger it is than it was drawn, and where on it things are: the muzzle, the grip in the right hand and what the left one holds.</summary>
        public const float GunSize = 1.24f;
        public static readonly Vector3 GunMuzzle = new Vector3(0f, 0.088f, 0.47f), GunGrip = new Vector3(0f, -0.045f, -0.02f), GunFore = new Vector3(0f, 0.012f, 0.315f);

        /// <summary>From grown-ups' metres to a kid's.</summary>
        const float Kid = 0.66f;

        static float Ramp(float from, float to, float t) => Q.Ease(from, to, t);
        static Vector3 K(float x, float y, float z) => new Vector3(x * Kid, y * Kid, z * Kid);

        /// <summary>All of a pose turned round a spot, which then goes to another.</summary>
        static Aim Whirled(in Aim a, Quaternion q, Vector3 round, Vector3 to)
        {
            var h = a;
            Vector3 Go(Vector3 p) => to + q * (p - round);
            h.Hips = Go(a.Hips); h.HandL = Go(a.HandL); h.HandR = Go(a.HandR); h.FootL = Go(a.FootL); h.FootR = Go(a.FootR); h.Pad = Go(a.Pad);
            h.ElbowL = q * a.ElbowL; h.ElbowR = q * a.ElbowR; h.KneeL = q * a.KneeL; h.KneeR = q * a.KneeR;
            h.HipsTurn = q * a.HipsTurn; h.ChestTurn = q * a.ChestTurn; h.HeadTurn = q * a.HeadTurn; h.PadTurn = q * a.PadTurn;
            h.HandTurnL = q * a.HandTurnL; h.HandTurnR = q * a.HandTurnR; h.FootTurnL = q * a.FootTurnL; h.FootTurnR = q * a.FootTurnR;
            return h;
        }

        // ---------------------------------------------------------------- on their feet

        /// <summary>On their toes, hands up, and running whichever way.</summary>
        static Aim Light(in Dodger d)
        {
            Vector2 v = d.Flow;
            float fast = Mathf.Clamp01(v.magnitude), wait = Mathf.Sin(d.Stride * 6.2832f) * (1f - fast), swing = Mathf.Cos(d.Stride * 6.2832f) * fast;
            var a = Stand(d.T);
            a.HipsTurn = Q.Euler(4f + 8f * v.y, 14f * v.x * (v.y < -0.3f ? -1f : 1f), -5f * v.x);
            a.ChestTurn = Q.Euler(11f + 13f * v.y + wait * 1.4f, 6f, -12f * v.x) * Q.Euler(0f, 11f * swing * v.y, 0f);
            a.Hips = V(0.02f * v.x, 0.558f - 0.02f * fast + 0.007f * wait + 0.018f * Mathf.Cos(d.Stride * 12.566f + 0.6f) * fast, -0.012f);
            a.KneeL = V(-0.22f, 0f, 1f); a.KneeR = V(0.28f, 0f, 1f);
            a.ElbowL = V(-0.8f, -0.75f, -0.35f); a.ElbowR = V(0.8f, -0.75f, -0.45f);
            a.HandL = V(-0.215f - 0.02f * fast, 0.80f - 0.04f * fast + 0.008f * wait, 0.205f - 0.15f * swing * Mathf.Abs(v.y));
            a.HandR = V(0.225f + 0.02f * fast, 0.765f - 0.04f * fast - 0.008f * wait, 0.190f + 0.15f * swing * Mathf.Abs(v.y));
            a.HandTurnL = Palm(V(0.25f, 0.85f, 0.45f), V(0.55f, -0.1f, 0.8f), false); a.HandTurnR = Palm(V(-0.25f, 0.85f, 0.45f), V(-0.55f, -0.1f, 0.8f), true);
            Vector3 left = Vector3.Lerp(V(-0.125f, 0f, 0.085f), V(-0.08f, 0f, 0f), fast), right = Vector3.Lerp(V(0.135f, 0f, -0.105f), V(0.08f, 0f, 0f), fast), way = fast > 0.01f ? V(v.x, 0f, v.y) * (1f / v.magnitude) : Vector3.zero;
            for (int f = 0; f < 2; f++)
            {
                float q = Mathf.Repeat(d.Stride + f * 0.5f, 1f), along, lift = 0f, tip;
                if (q < 0.5f) { along = 1f - 4f * q; tip = Mathf.Max(0f, -along) * 28f; } // on the grass, which goes back under them
                else { float s = (q - 0.5f) * 2f; along = -Mathf.Cos(s * Mathf.PI); lift = Mathf.Sin(s * Mathf.PI) * 0.13f * fast; tip = Mathf.Lerp(44f, -16f, s); }
                tip *= fast * (0.35f + 0.65f * Mathf.Max(0f, v.y));
                Vector3 at = (f == 0 ? left : right) + way * (0.27f * fast * along);
                at.y = Frame.Ankle + Mathf.Max(lift, Tipped(tip));
                var turn = Q.Euler(tip, f == 0 ? -9f : 24f * (1f - fast), 0f);
                if (f == 0) { a.FootL = at; a.FootTurnL = turn; } else { a.FootR = at; a.FootTurnR = turn; }
            }
            return a;
        }

        /// <summary>Feet nailed to the ground, and the body wherever they push: bent over sideways, or flat back under it all.</summary>
        static Aim Rooted(in Dodger d)
        {
            float x = Mathf.Clamp(d.Lean.x, -1.15f, 1.15f), back = Mathf.Clamp(-d.Lean.y, -0.2f, 1.15f), side = Mathf.Abs(x), much = Mathf.Min(1.15f, Mathf.Sqrt(x * x + back * back)), sign = x < 0f ? -1f : 1f;
            Vector3 way = V(x, 0f, -back), round = Vector3.Cross(Vector3.up, much > 0.01f ? way * (1f / much) : Vector3.right);
            Quaternion Over(float degrees) => Q.Axis(degrees * much, round.x, round.y, round.z);
            Quaternion tilt = Over(74f), most = Over(50f);
            var a = Stand(d.T);
            Vector3 hips = V(0.16f * x, 0.530f - 0.15f * side - 0.135f * back * back, 0.012f + 0.11f * back);
            a.Hips = hips;
            a.HipsTurn = Over(36f) * Q.Euler(4f * (1f - Mathf.Min(1f, much)), 0f, 0f);
            a.ChestTurn = tilt * Q.Euler(14f * (1f - Mathf.Min(1f, much)), -14f * x, 0f);
            a.HeadTurn = most * Q.Euler(4f, 0f, 0f);
            a.FootL = V(-0.215f, Frame.Ankle, 0.04f); a.FootR = V(0.215f, Frame.Ankle, -0.04f); a.FootTurnL = Q.Euler(0f, -22f, 0f); a.FootTurnR = Q.Euler(0f, 26f, 0f);
            a.KneeL = V(-0.55f - 0.25f * Mathf.Max(0f, -x), 0.1f, 1f); a.KneeR = V(0.55f + 0.25f * Mathf.Max(0f, x), 0.1f, 1f);
            a.ElbowL = V(-1f, -0.4f, -0.3f); a.ElbowR = V(1f, -0.4f, -0.3f);
            // The arms keep the balance: the one on the near side goes down, the other flies up; both of them back in the limbo
            Vector3 up = hips + tilt * V(0f, 0.30f, 0f), low = V(up.x + 0.22f * sign, 0.19f, 0.10f), high = up + V(-0.18f * sign, 0.31f, 0.04f);
            Vector3 limboL = up + V(-0.36f, -0.05f, -0.10f), limboR = up + V(0.36f, 0.02f, -0.10f);
            a.HandR = Vector3.Lerp(V(0.25f, 0.72f, 0.19f), x > 0f ? low : high, Mathf.Min(1f, side)); a.HandL = Vector3.Lerp(V(-0.25f, 0.72f, 0.19f), x > 0f ? high : low, Mathf.Min(1f, side));
            float limbo = Mathf.Clamp01(back) * (1f - 0.6f * Mathf.Min(1f, side));
            a.HandR = Vector3.Lerp(a.HandR, limboR, limbo); a.HandL = Vector3.Lerp(a.HandL, limboL, limbo);
            a.HandTurnL = Q.Euler(0f, 20f, -70f); a.HandTurnR = Q.Euler(0f, -20f, 70f);
            return a;
        }

        /// <summary>Right down on their heels, a hand over the head. Whatever way the body bent before, it still does, only less.</summary>
        static Aim Ducked(in Dodger d, in Aim from)
        {
            float x = Mathf.Clamp(d.Lean.x, -1.15f, 1.15f), back = Mathf.Clamp(-d.Lean.y, 0f, 1.15f), fast = Mathf.Clamp01(d.Flow.magnitude), bob = 0.012f * Mathf.Cos(d.Stride * 12.566f) * fast;
            bool planted = d.Now == Dodge.Plant;
            var a = from;
            a.Hips = V(0.17f * x, 0.262f + bob + 0.02f * Mathf.Abs(x), -0.05f + 0.03f * back);
            a.HipsTurn = Q.Euler(20f - 34f * back, 0f, -18f * x);
            a.ChestTurn = Q.Euler(42f - 78f * back, -8f, -44f * x);
            a.HeadTurn = Q.Euler(6f - 26f * back, -4f, 7f - 32f * x);
            // Knees out, or the elbows wouldn't fit
            float wide = planted ? 0.225f : 0.150f;
            a.FootL = V(-wide, planted ? Frame.Ankle : from.FootL.y, planted ? 0.05f : 0.05f + from.FootL.z * 0.55f); a.FootR = V(wide + 0.02f, planted ? Frame.Ankle : from.FootR.y, planted ? 0f : from.FootR.z * 0.55f);
            a.FootTurnL = from.FootTurnL * Q.Euler(0f, -10f, 0f); a.FootTurnR = from.FootTurnR * Q.Euler(0f, 6f, 0f);
            a.KneeL = V(-0.55f, 0.5f, 1f); a.KneeR = V(0.6f, 0.5f, 1f);
            Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f), head = waist + a.ChestTurn * V(0f, Frame.Neck, 0f);
            a.HandR = head + a.HeadTurn * V(0.115f, 0.300f, 0.075f); a.HandTurnR = a.HeadTurn * Palm(V(-0.75f, 0.35f, 0.25f), V(-0.35f, -1f, -0.2f), true); a.ElbowR = V(1f, 0.25f, 0.25f);
            a.HandL = V(-0.36f + 0.10f * x, 0.20f + 0.10f * Mathf.Max(0f, x), 0.15f - 0.10f * back); a.HandTurnL = Q.Euler(-20f, 10f, -48f); a.ElbowL = V(-0.8f, 0.15f, -0.4f);
            return a;
        }

        // ---------------------------------------------------------------- off their feet

        static Aim Stretched(float t, float tuck, float arch)
        {
            var a = Stand(t);
            a.Hips = K(0f, 0.95f, 0f);
            a.HipsTurn = Q.Euler(-12f * arch + 30f * tuck, 0f, 0f); a.ChestTurn = Q.Euler(-26f * arch + 48f * tuck, 0f, 0f); a.HeadTurn = Q.Euler(-20f * arch + 40f * tuck, 0f, 0f);
            a.FootL = Vector3.Lerp(K(-0.13f, 0.12f, -0.18f * arch), K(-0.14f, 0.70f, 0.24f), tuck); a.FootR = Vector3.Lerp(K(0.13f, 0.20f, -0.30f * arch), K(0.14f, 0.66f, 0.26f), tuck);
            a.KneeL = V(-0.3f, 0.2f * tuck, 1f); a.KneeR = V(0.3f, 0.2f * tuck, 1f); a.FootTurnL = a.FootTurnR = Q.Euler(50f, 0f, 0f);
            a.ElbowL = V(-1f, 0f, -0.2f); a.ElbowR = V(1f, 0f, -0.2f);
            Aim over = a, down = a;
            over.HandL = K(-0.30f, 1.98f, 0.10f); over.HandR = K(0.30f, 1.98f, 0.10f); over.HandTurnL = Q.Euler(0f, 0f, -170f); over.HandTurnR = Q.Euler(0f, 0f, 170f);
            down.HandL = K(-0.26f, 0.88f, 0.46f); down.HandR = K(0.26f, 0.88f, 0.46f); down.HandTurnL = Q.Euler(-60f, 20f, 0f); down.HandTurnR = Q.Euler(-60f, -20f, 0f);
            return Aim.Swing(over, down, tuck);
        }

        /// <summary>Head first to one side, over the shoulder and back up.</summary>
        static Aim Dive(float t, float u, float way)
        {
            float turned = 62f * Ramp(0f, 0.16f, u) + 40f * Ramp(0.14f, 0.5f, u) + 258f * Ramp(0.46f, 0.95f, u), tuck = Ramp(0.40f, 0.58f, u) * (1f - Ramp(0.88f, 1f, u));
            float y = Mathf.Lerp(0.80f, 0.92f, Ramp(0f, 0.2f, u)) - 0.50f * Ramp(0.22f, 0.60f, u) + 0.40f * Ramp(0.74f, 1f, u);
            var a = Stretched(t, tuck, 0.5f * (1f - tuck));
            a.ChestTurn = a.ChestTurn * Q.Euler(0f, -way * 30f * (1f - tuck), 0f);
            return Whirled(a, Q.Euler(0f, 0f, -way * turned), K(0f, 0.95f, 0f), K(0f, y, 0f));
        }

        /// <summary>On one knee, the other leg in front, leaning back under it all.</summary>
        static Aim Slid(float t)
        {
            var a = Stand(t);
            a.Hips = K(-0.05f, 0.37f, -0.05f); a.HipsTurn = Q.Euler(-24f, 16f, 0f); a.ChestTurn = Q.Euler(-42f, 10f, 4f); a.HeadTurn = Q.Euler(-14f, 0f, 0f);
            a.FootL = K(-0.24f, 0.13f, -0.32f); a.FootR = K(0.14f, 0.13f, 0.72f); a.FootTurnL = Q.Euler(70f, -20f, 0f); a.FootTurnR = Q.Euler(-28f, 10f, 0f); a.KneeL = V(-0.5f, -0.35f, 1f); a.KneeR = V(0.35f, 0.9f, 0.3f);
            a.HandL = K(-0.52f, 0.16f, -0.44f); a.HandR = K(0.40f, 0.86f, 0.10f); a.ElbowL = V(-0.8f, 0.4f, -0.6f); a.ElbowR = V(0.9f, -0.5f, -0.4f);
            a.HandTurnL = Q.Euler(40f, 0f, -30f); a.HandTurnR = Q.Euler(-40f, 0f, 60f);
            return a;
        }

        /// <summary>All the way round, forwards (1) or backwards (-1).</summary>
        static Aim Round(float t, float u, float way, float high)
        {
            float go = Ramp(0.10f, 0.90f, u), tuck = Ramp(0.16f, 0.36f, u) * (1f - Ramp(0.66f, 0.86f, u)) * (way > 0f ? 1f : 0.72f), air = Mathf.Clamp01((u - 0.08f) / 0.84f);
            var a = Stretched(t, tuck, way > 0f ? 0f : 0.9f * (1f - tuck));
            return Whirled(a, Q.Euler(way * 360f * go, 0f, 0f), K(0f, 1.02f, 0.02f), K(0f, 0.98f, 0f) + V(0f, high * 4f * air * (1f - air), 0f));
        }

        static float Lands(float t, float lasts) => Ramp(0f, 0.07f, t) * (1f - Ramp(lasts - 0.10f, lasts, t));

        // ---------------------------------------------------------------- with the blaster

        /// <summary>
        /// Both hands on it and an eye behind it. It points exactly where the dart will go, and all of them tells so well before: they
        /// turn after it, stand up tall for a high one and go down for a low one.
        /// </summary>
        Aim Armed(in Dodger d)
        {
            float up = Mathf.Clamp(d.Pitch, -14f, 14f), high = Mathf.Clamp(d.Pitch / 7f, -1f, 1f), yaw = d.Yaw, squeeze = d.Squeeze, breath = Mathf.Sin(d.T * 1.9f);
            var a = Stand(d.T);
            Quaternion round = Q.Axis(yaw, 0f, 1f, 0f), half = Q.Axis(yaw * 1.4f, 0f, 1f, 0f), point = round * Q.Axis(-up, 1f, 0f, 0f);
            a.Hips = V(0.012f * Mathf.Clamp(yaw / 8f, -1f, 1f), 0.548f + 0.030f * high - 0.05f * Mathf.Max(0f, -high) - 0.018f * squeeze + 0.003f * breath, -0.02f - 0.028f * d.Kick);
            a.HipsTurn = half * Q.Euler(4f - 4f * high, 14f, 0f);
            a.ChestTurn = half * Q.Euler(11f - 9f * high + 5f * squeeze - 6f * d.Kick + breath, 26f, -4f * squeeze);
            a.HeadTurn = round * Q.Euler(3f - up * 0.8f, 3f, -9f - 4f * squeeze);
            a.FootL = V(-0.13f, Frame.Ankle, 0.17f); a.FootR = V(0.16f, Frame.Ankle, -0.17f); a.FootTurnL = Q.Euler(0f, -4f, 0f); a.FootTurnR = Q.Euler(0f, 32f, 0f);
            a.KneeL = V(-0.25f, 0.1f, 1f); a.KneeR = V(0.35f, 0.1f, 1f);
            Vector3 middle = V(a.Hips.x, 0f, -0.02f), grip = middle + round * V(0.085f, a.Hips.y + 0.315f + 0.012f * high - 0.006f * squeeze, 0.265f - 0.034f * d.Kick);
            Gun = grip;
            GunTurn = point * Q.Axis(-7f * d.Kick, 1f, 0f, 0f);
            Clasp(ref a, 1f);
            // Down at the hip while there is nothing to aim at
            if (d.Aiming >= 1f) return a;
            var b = a;
            b.Hips = V(0f, 0.574f + 0.003f * breath, 0f); b.HipsTurn = Q.Euler(0f, 6f, 0f); b.ChestTurn = Q.Euler(5f + breath, 8f, 0f); b.HeadTurn = Q.Euler(0f, 0f, 0f);
            Vector3 aimed = Gun; Quaternion turned = GunTurn;
            Gun = V(0.105f, 0.660f - 0.030f * d.Load, 0.150f); GunTurn = Q.Euler(-26f + 7f * d.Load, -30f, 0f) * Q.Euler(0f, 0f, -8f * d.Load);
            Clasp(ref b, 1f);
            // Every dart that goes in gets a slap of the left hand
            Vector3 drum = Gun + GunTurn * (V(-0.075f, 0.02f - 0.05f * (1f - d.Load), 0.215f) * GunSize);
            if (d.Load > 0f) { b.HandL = Vector3.Lerp(b.HandL, drum, Mathf.Min(1f, d.Load * 3f)); b.HandTurnL = Q.Mix(b.HandTurnL, GunTurn * Palm(V(0.2f, 0.5f, 0.85f), V(1f, 0f, 0f), false), Mathf.Min(1f, d.Load * 3f)); }
            float k = Q.Ease(d.Aiming);
            Gun = Vector3.Lerp(Gun, aimed, k); GunTurn = Q.Mix(GunTurn, turned, k);
            a = Aim.Mix(b, a, k);
            Clasp(ref a, 1f - Mathf.Min(1f, d.Load * 3f));
            return a;
        }

        /// <summary>Hands on the blaster, wherever that is. left: how much the left one is on it.</summary>
        void Clasp(ref Aim a, float left)
        {
            Vector3 f = GunTurn * Vector3.forward, up = GunTurn * Vector3.up, right = GunTurn * Vector3.right, way = (f * 0.75f + right * 0.55f + up * 0.25f).normalized;
            a.HandR = Gun + GunTurn * (GunGrip * GunSize) - f * 0.055f + right * 0.026f + up * 0.01f;
            a.HandTurnR = Q.Look(Off(up + f * 0.5f, f * 0.85f - up * 0.5f), -(f * 0.85f - up * 0.5f)); a.ElbowR = V(0.75f, -0.65f, -0.2f);
            a.HandL = Vector3.Lerp(a.HandL, Gun + GunTurn * (GunFore * GunSize) - way * 0.055f - up * 0.038f, left);
            a.HandTurnL = Q.Mix(a.HandTurnL, Q.Look(Off(Vector3.Cross(up, -way), way), -way), left); a.ElbowL = V(-0.45f, -1f, 0.1f);
        }

        /// <summary>v, without what of it runs along `along`.</summary>
        static Vector3 Off(Vector3 v, Vector3 along) { along = along.normalized; return v - along * Vector3.Dot(v, along); }

        // ---------------------------------------------------------------- all together

        public void Take(in Dodger d)
        {
            PadShown = false;
            Angry = false;
            LongL = LongR = 1f;
            Laden = false;
            float t = d.T;
            Aim a;
            if (d.Holds > 0f) a = Armed(d);
            else
            {
                a = Light(d);
                // Whatever is left of a lean, once they have let go of it
                if (d.Now != Dodge.Plant && d.Lean.sqrMagnitude > 1e-6f) a = Aim.Mix(a, Rooted(d), Ramp(0f, 0.35f, d.Lean.magnitude));
                float u = d.Lasts > 0f ? d.For / d.Lasts : 0f;
                switch (d.Now)
                {
                    case Dodge.Plant: a = Aim.Mix(a, Rooted(d), Ramp(0f, 0.09f, d.For)); break;
                    case Dodge.Dive: a = Aim.Mix(a, Dive(t, u, d.Way.x < 0f ? -1f : 1f), Lands(d.For, d.Lasts)); break;
                    case Dodge.Slide: a = Aim.Mix(a, Slid(t), Ramp(0f, 0.10f, d.For) * (1f - Ramp(d.Lasts - 0.16f, d.Lasts, d.For))); break;
                    case Dodge.Flip: a = Aim.Mix(a, Round(t, u, -1f, 0.52f), Lands(d.For, d.Lasts)); break;
                    case Dodge.Hop: a = Aim.Mix(a, Round(t, u, 1f, 0.78f), Lands(d.For, d.Lasts)); break;
                }
                if (d.Low > 0f) a = Aim.Mix(a, Ducked(d, a), Mathf.Min(1f, d.Low));
            }

            if (d.Toss > 0f)
            {
                // Both hands low, then up and over it goes
                var b = a;
                float go = Q.Ease(d.Toss);
                b.Hips = V(0f, 0.50f + 0.09f * go, 0.03f * go); b.HipsTurn = Q.Euler(6f - 8f * go, 0f, 0f); b.ChestTurn = Q.Euler(26f - 36f * go, 0f, 0f); b.HeadTurn = Q.Euler(6f - 12f * go, 0f, 0f);
                Gun = Vector3.Lerp(V(0f, 0.52f, 0.20f), V(0f, 1.06f, 0.29f), go); GunTurn = Q.Euler(20f - 60f * go, 0f, 0f);
                b.HandL = Gun + V(-0.10f, -0.03f, 0.05f); b.HandR = Gun + V(0.10f, -0.03f, -0.02f); b.HandTurnL = Palm(V(0.1f, 0.35f + 0.5f * go, 0.9f), V(0.3f, 1f, 0f), false); b.HandTurnR = Palm(V(-0.1f, 0.35f + 0.5f * go, 0.9f), V(-0.3f, 1f, 0f), true);
                b.ElbowL = V(-0.8f, -0.7f, -0.3f); b.ElbowR = V(0.8f, -0.7f, -0.3f);
                a = Aim.Mix(a, b, Mathf.Min(1f, d.Toss * 5f));
            }
            if (d.Catch > 0f)
            {
                var b = a;
                Vector3 where = V(0f, 0.93f, 0.27f);
                b.HandL = where + V(-0.13f, 0f, 0f); b.HandR = where + V(0.13f, 0f, 0f);
                b.HandTurnL = Palm(V(0.3f, 0.7f, 0.6f), V(0.8f, 0.1f, 0.5f), false); b.HandTurnR = Palm(V(-0.3f, 0.7f, 0.6f), V(-0.8f, 0.1f, 0.5f), true);
                b.ElbowL = V(-0.9f, -0.6f, -0.2f); b.ElbowR = V(0.9f, -0.6f, -0.2f);
                b.ChestTurn = Q.Euler(2f, 0f, 0f);
                a = Aim.Mix(a, b, Mathf.Min(1f, d.Catch));
            }

            // Pock. More of a surprise than anything
            if (d.Sting > 0f)
            {
                float jolt = Mathf.Sin(d.Sting * Mathf.PI) * d.Sting;
                a.ChestTurn = Q.Euler(-13f * jolt, 0f, 15f * jolt * d.Side) * a.ChestTurn; a.HeadTurn = Q.Euler(-9f * jolt, 0f, 18f * jolt * d.Side) * a.HeadTurn;
                a.Hips += V(-0.02f * d.Side * jolt, 0f, -0.03f * jolt);
            }
            if (d.Sulk > 0f) a = Sulk(a, t, d.Sulk);
            if (d.Cheer > 0f)
            {
                a = Cheer(a, t, d.Cheer);
                float hop = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.10f * d.Cheer;
                a.Hips.y += hop; a.HandL.y += hop; a.HandR.y += hop; a.FootL.y += hop; a.FootR.y += hop;
            }

            // Eyes on the other one, as far as the neck lets them, unless they are upside down or behind the sights
            bool free = d.Now == Dodge.None || d.Now == Dodge.Plant || d.Now == Dodge.Slide;
            if (free && d.Holds * d.Aiming < 0.5f)
            {
                Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f), to = Quaternion.Inverse(a.HeadTurn) * (d.Eyes - (waist + a.ChestTurn * V(0f, Frame.Neck + 0.17f, 0f)));
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -52f, 52f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -36f, 36f);
                a.HeadTurn = a.HeadTurn * Q.Axis(yaw * 0.8f, 0f, 1f, 0f) * Q.Axis(pitch * 0.8f, 1f, 0f, 0f);
            }

            // Nobody goes through the lawn
            a.FootL.y = Mathf.Max(a.FootL.y, 0.05f); a.FootR.y = Mathf.Max(a.FootR.y, 0.05f); a.HandL.y = Mathf.Max(a.HandL.y, 0.05f); a.HandR.y = Mathf.Max(a.HandR.y, 0.05f);
            Solve(a);
            float under = 0f;
            void Above(Limb l, float x, float y, float z, float size) => under = Mathf.Min(under, (At[(int)l] + Turn[(int)l] * V(x, y, z)).y - size);
            Above(Limb.Head, 0f, 0.18f, 0f, 0.17f); Above(Limb.Chest, 0f, 0.20f, 0f, 0.115f); Above(Limb.Hips, 0f, 0f, 0f, 0.115f);
            Above(Limb.ShinL, 0f, 0f, 0f, 0.05f); Above(Limb.ShinR, 0f, 0f, 0f, 0.05f); Above(Limb.FootL, 0f, 0f, 0f, 0.05f); Above(Limb.FootR, 0f, 0f, 0f, 0.05f); Above(Limb.ForeL, 0f, 0f, 0f, 0.04f); Above(Limb.ForeR, 0f, 0f, 0f, 0.04f);
            if (under < 0f) for (int k = 0; k < Frame.Limbs; k++) At[k].y -= under;

            // One eye shut behind the sights while they squeeze; wide open with darts about
            float blink = Mathf.Repeat(t * 0.31f, 1f) * 3.2f;
            Eyes = d.Holds > 0f && d.Aiming > 0.5f ? 1f - 0.62f * d.Squeeze : d.Sting > 0.25f ? 0.15f : blink < 0.13f && d.Now == Dodge.None ? 0.12f + 0.88f * Mathf.Abs(blink / 0.065f - 1f) : d.Now != Dodge.None || d.Low > 0.3f ? 1.12f : 1f;
            Angry = d.Holds > 0f && d.Aiming > 0.5f && d.Cheer <= 0f;
            Mouth = d.Cheer > 0.3f ? Mouth.Grin : d.Sulk > 0.3f ? Mouth.Grit : d.Sting > 0f ? Mouth.Oh : d.Holds > 0f ? d.Squeeze > 0.2f ? Mouth.Grit : Mouth.Grin : d.Now != Dodge.None ? Mouth.Oh : d.Low > 0.3f ? Mouth.Grit : Mouth.Smile;
        }
    }
}
