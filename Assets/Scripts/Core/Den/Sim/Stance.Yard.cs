using UnityEngine;

namespace Den.Sim
{
    /// <summary>How somebody gets out of the way: feet planted and the body bent, or all of them somewhere else.</summary>
    public enum Dodge { None, Plant, Dive, Slide, Flip, Hop, Skid }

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
        /// <summary>1 when a dodge has just ended, and less and less while the knees come up again after it. Way still says which one it was.</summary>
        public float Landed;
        /// <summary>That was a skid: they are low anyway, and nobody lands with a hand down after it.</summary>
        public bool Skidded;
        /// <summary>How fast the legs go, 1 being a run, how far through a stride, and how far a foot gets in front of the hips in one, in metres: just so far that it stays where it is on the ground.</summary>
        public Vector2 Flow;
        public float Stride, Reach;

        /// <summary>0 to 1: the blaster is up at their shoulder. Below that they only hold it. Holds: they have it at all.</summary>
        public float Aiming, Holds;
        /// <summary>Where it points: degrees to the right and up.</summary>
        public float Yaw, Pitch;
        /// <summary>0 to 1 each. Squeeze: the finger on the trigger, which shows. Kick: a dart has just left. Rock: how far a burst has pushed them back. Fill: the left hand is at the drum. Load: 1 when a dart has just gone in there.</summary>
        public float Squeeze, Kick, Rock, Fill, Load;
        /// <summary>0 to 1: how far they are into the throw, and how far their arms are out for the catch.</summary>
        public float Toss, Catch;
        /// <summary>1 when it has just left their hands, or has just landed in them, and less and less after that.</summary>
        public float Flung, Caught;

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
        /// <summary>Where they hold it while there is nothing to aim at, where it leaves their hands and where it lands in them.</summary>
        public static readonly Vector3 GunCarried = new Vector3(0.105f, 0.660f, 0.150f), GunThrown = new Vector3(0f, 1.06f, 0.29f), GunCaught = new Vector3(0f, 0.93f, 0.27f);
        public static readonly Quaternion CarriedTurn = Q.Euler(-26f, -30f, 0f), ThrownTurn = Q.Euler(-40f, 0f, 0f);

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

        /// <summary>Where one foot (0: the left one) is in its stride, from where it stands: along the way they go, off the ground, and how its toes tip down.</summary>
        static void Step(in Dodger d, int foot, out Vector3 off, out float lift, out float tip)
        {
            float speed = d.Flow.magnitude, fast = Mathf.Clamp01(speed), q = Mathf.Repeat(d.Stride + foot * 0.5f, 1f), along;
            if (q < 0.5f)
            {
                // On the ground, which goes back under them: heel first, and off over the toes
                along = 1f - 4f * q; lift = 0f;
                tip = q < 0.1f ? -14f * (1f - q * 10f) : 28f * Mathf.Max(0f, -along);
            }
            else
            {
                float s = (q - 0.5f) * 2f;
                along = -Mathf.Cos(s * Mathf.PI); lift = Mathf.Sin(s * Mathf.PI) * 0.13f * fast;
                tip = s < 0.25f ? Mathf.Lerp(28f, 46f, s * 4f) : Mathf.Lerp(46f, -14f, Ramp(0.25f, 1f, s));
            }
            tip *= fast;
            off = speed > 0.01f ? V(d.Flow.x, 0f, d.Flow.y) * (d.Reach * along / speed) : Vector3.zero;
        }

        /// <summary>Which way hips and toes point on the run: after where they go, but never with their back to the darts. Backwards the other way round.</summary>
        static float Heading(in Dodger d) => 50f * Mathf.Clamp(d.Flow.x, -1f, 1f) * (2f * Ramp(-0.75f, -0.15f, d.Flow.y) - 1f);

        /// <summary>Both feet, standing or running. Turned after the way they go, one leg passes in front of the other and not through it.</summary>
        static void Legs(in Dodger d, ref Aim a)
        {
            float fast = Mathf.Clamp01(d.Flow.magnitude), heading = Heading(d);
            Quaternion round = Q.Axis(heading, 0f, 1f, 0f);
            float ahead = fast > 0.01f ? Vector3.Dot(round * Vector3.forward, V(d.Flow.x, 0f, d.Flow.y) * (1f / d.Flow.magnitude)) : 0f;
            for (int f = 0; f < 2; f++)
            {
                Step(d, f, out var off, out float lift, out float tip);
                tip *= 0.35f + 0.65f * Mathf.Max(0f, ahead);
                Vector3 at = Vector3.Lerp(f == 0 ? V(-0.125f, 0f, 0.085f) : V(0.135f, 0f, -0.105f), round * V(f == 0 ? -0.085f : 0.085f, 0f, 0f), fast) + off;
                at.y = Frame.Ankle + Mathf.Max(lift, Tipped(tip));
                var turn = Q.Euler(tip, heading * 0.9f + (f == 0 ? -9f : 24f * (1f - fast)), 0f);
                if (f == 0) { a.FootL = at; a.FootTurnL = turn; } else { a.FootR = at; a.FootTurnR = turn; }
            }
            a.KneeL = round * V(-0.22f, 0f, 1f); a.KneeR = round * V(0.28f, 0f, 1f);
        }

        /// <summary>On their toes, hands up, and running whichever way.</summary>
        static Aim Light(in Dodger d)
        {
            Vector2 v = d.Flow;
            float fast = Mathf.Clamp01(v.magnitude), rest = 1f - fast, wait = Mathf.Sin(d.Stride * 6.2832f) * rest, swing = Mathf.Cos(d.Stride * 6.2832f) * fast, heading = Heading(d);
            // Whoever waits for a dart doesn't stand still: from one foot to the other, and up and down on their toes
            float shift = Mathf.Sin(d.T * 1.7f) * rest, bounce = Mathf.Abs(Mathf.Sin(d.T * 4.3f)) * rest;
            var a = Stand(d.T);
            a.HipsTurn = Q.Euler(4f + 8f * v.y, heading + 7f * swing, -5f * v.x - 2f * shift);
            a.ChestTurn = Q.Euler(11f + 13f * v.y + wait * 1.4f - 2f * bounce, 6f * rest + heading * 0.45f - 11f * swing, -12f * v.x + 2.5f * shift);
            a.Hips = V(0.02f * v.x + 0.016f * shift, 0.552f - 0.014f * fast + 0.007f * wait + 0.012f * bounce + 0.020f * Mathf.Cos(d.Stride * 12.566f + 0.6f) * fast, -0.012f);
            Legs(d, ref a);
            a.ElbowL = V(-0.8f, -0.75f, -0.35f); a.ElbowR = V(0.8f, -0.75f, -0.45f);
            a.HandL = V(-0.215f + 0.010f * shift, 0.80f + 0.008f * wait + 0.014f * bounce, 0.205f); a.HandR = V(0.225f + 0.010f * shift, 0.765f - 0.008f * wait + 0.014f * bounce, 0.190f);
            a.HandTurnL = Palm(V(0.25f, 0.85f, 0.45f), V(0.55f, -0.1f, 0.8f), false); a.HandTurnR = Palm(V(-0.25f, 0.85f, 0.45f), V(-0.55f, -0.1f, 0.8f), true);
            if (fast <= 0.01f) return a;
            // Arms bent and pumping against the legs, along the way their chest points
            Quaternion round = Q.Axis(heading * 0.6f, 0f, 1f, 0f);
            float k = fast * 0.85f;
            for (int side = -1; side < 2; side += 2)
            {
                float s = 0.5f + 0.5f * swing * side; // 1: all the way in front
                Vector3 at = round * Vector3.Lerp(V(0.245f * side, 0.665f, -0.055f), V(0.150f * side, 0.815f, 0.235f), s) + V(0.03f * v.x, 0f, 0f), fingers = round * Vector3.Lerp(V(-0.05f * side, -0.55f, 0.85f), V(-0.30f * side, 0.60f, 0.75f), s), elbow = round * V(0.50f * side, -0.35f, -1f);
                var turn = Palm(fingers, round * V(-side, 0f, 0.1f), side > 0);
                if (side < 0) { a.HandL = Vector3.Lerp(a.HandL, at, k); a.HandTurnL = Q.Mix(a.HandTurnL, turn, k); a.ElbowL = Vector3.Lerp(a.ElbowL, elbow, k); }
                else { a.HandR = Vector3.Lerp(a.HandR, at, k); a.HandTurnR = Q.Mix(a.HandTurnR, turn, k); a.ElbowR = Vector3.Lerp(a.ElbowR, elbow, k); }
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
            // The arms keep the balance: the one on the near side goes down, the other flies up; both of them back in the limbo
            Vector3 up = hips + tilt * V(0f, 0.30f, 0f), low = V(up.x + 0.22f * sign, 0.19f, 0.10f), high = up + V(-0.18f * sign, 0.31f, 0.04f);
            Vector3 limboL = up + V(-0.36f, -0.05f, -0.10f), limboR = up + V(0.36f, 0.02f, -0.10f);
            a.HandR = Vector3.Lerp(V(0.25f, 0.72f, 0.19f), x > 0f ? low : high, Mathf.Min(1f, side)); a.HandL = Vector3.Lerp(V(-0.25f, 0.72f, 0.19f), x > 0f ? high : low, Mathf.Min(1f, side));
            float limbo = Mathf.Clamp01(back) * (1f - 0.6f * Mathf.Min(1f, side));
            a.HandR = Vector3.Lerp(a.HandR, limboR, limbo); a.HandL = Vector3.Lerp(a.HandL, limboL, limbo);
            // It isn't easy, standing like that
            float rock = Mathf.Sin(d.T * 7.3f) * 0.022f * Mathf.Min(1f, much), other = Mathf.Sin(d.T * 5.9f + 1f) * 0.022f * Mathf.Min(1f, much);
            a.HandR += V(0.3f * other, rock, other); a.HandL += V(0.3f * rock, -other, -rock);
            a.ChestTurn = Q.Euler(0f, 0f, rock * 60f) * a.ChestTurn;
            a.ElbowL = Vector3.Lerp(V(-1f, -0.4f, -0.3f), V(-0.2f, -1f, -0.5f), limbo); a.ElbowR = Vector3.Lerp(V(1f, -0.4f, -0.3f), V(0.2f, -1f, -0.5f), limbo);
            a.HandTurnL = Q.Euler(0f, 20f, -70f); a.HandTurnR = Q.Euler(0f, -20f, 70f);
            return a;
        }

        /// <summary>Right down on their heels, a hand over the head. Whatever way the body bent before, it still does, only less.</summary>
        static Aim Ducked(in Dodger d, in Aim from)
        {
            float x = Mathf.Clamp(d.Lean.x, -1.15f, 1.15f), back = Mathf.Clamp(-d.Lean.y, 0f, 1.15f), fast = Mathf.Clamp01(d.Flow.magnitude), bob = 0.012f * Mathf.Cos(d.Stride * 12.566f) * fast, breath = Mathf.Sin(d.T * 5.5f);
            bool planted = d.Now == Dodge.Plant;
            var a = from;
            // From side to side with every step, as a duck does
            float waddle = Mathf.Cos(d.Stride * 6.2832f) * Mathf.Min(1f, fast * 2f);
            a.Hips = V(0.17f * x - 0.018f * waddle, 0.262f + bob + 0.02f * Mathf.Abs(x), -0.05f + 0.03f * back);
            a.HipsTurn = Q.Euler(20f - 34f * back, 0f, -18f * x + 6f * waddle);
            a.ChestTurn = Q.Euler(42f - 78f * back + 0.9f * breath, -8f, -44f * x + 4f * waddle);
            a.HeadTurn = Q.Euler(6f - 26f * back, -4f + 5f * Mathf.Sin(d.T * 2.3f), 7f - 32f * x);
            // Knees out, or the elbows wouldn't fit
            float wide = planted ? 0.225f : 0.150f;
            Step(d, 0, out var stepL, out _, out _); Step(d, 1, out var stepR, out _, out _);
            a.FootL = V(-wide, planted ? Frame.Ankle : from.FootL.y, 0.05f) + (planted ? Vector3.zero : stepL); a.FootR = V(wide + 0.02f, planted ? Frame.Ankle : from.FootR.y, 0f) + (planted ? Vector3.zero : stepR);
            a.FootTurnL = Q.Axis(-10f - Heading(d) * 0.5f, 0f, 1f, 0f) * from.FootTurnL; a.FootTurnR = Q.Axis(6f - Heading(d) * 0.5f, 0f, 1f, 0f) * from.FootTurnR;
            a.KneeL = V(-0.55f, 0.5f, 1f); a.KneeR = V(0.6f, 0.5f, 1f);
            Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f), head = waist + a.ChestTurn * V(0f, Frame.Neck, 0f);
            a.HandR = head + a.HeadTurn * V(0.115f, 0.300f, 0.075f); a.HandTurnR = a.HeadTurn * Palm(V(-0.75f, 0.35f, 0.25f), V(-0.35f, -1f, -0.2f), true); a.ElbowR = V(1f, 0.25f, 0.25f);
            a.HandL = V(-0.36f + 0.10f * x, 0.20f + 0.10f * Mathf.Max(0f, x), 0.15f - 0.10f * back); a.HandTurnL = Q.Euler(-20f, 10f, -48f); a.ElbowL = V(-0.8f, 0.15f, -0.4f);
            return a;
        }

        // ---------------------------------------------------------------- off their feet

        /// <summary>arms: how far those have come down from over their head to their knees.</summary>
        static Aim Stretched(float t, float tuck, float arch, float arms)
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
            return Aim.Swing(over, down, arms);
        }

        /// <summary>Head first to one side, over the shoulder and back up.</summary>
        static Aim Dive(float t, float u, float way)
        {
            // Out of the roll they come up low, and the rest of the way only once they are on their feet: see Land
            float turned = 62f * Ramp(0f, 0.16f, u) + 40f * Ramp(0.14f, 0.5f, u) + 258f * Ramp(0.46f, 0.95f, u), tuck = Ramp(0.40f, 0.58f, u) * (1f - Ramp(0.88f, 1f, u));
            float y = Mathf.Lerp(0.80f, 0.92f, Ramp(0f, 0.2f, u)) - 0.50f * Ramp(0.22f, 0.60f, u) + 0.18f * Ramp(0.74f, 1f, u), kick = Mathf.Sin(Mathf.Clamp01(u / 0.5f) * Mathf.PI);
            var a = Stretched(t, tuck, 0.5f * (1f - tuck), tuck);
            // The leg they pushed off with is the last one to come along
            Vector3 late = K(0f, 0.10f, -0.30f) * kick, early = K(0f, 0.16f, 0.16f) * kick;
            a.FootL += way > 0f ? late : early; a.FootR += way > 0f ? early : late;
            a.ChestTurn = a.ChestTurn * Q.Euler(0f, -way * 30f * (1f - tuck), 0f);
            return Whirled(a, Q.Euler(0f, 0f, -way * turned), K(0f, 0.95f, 0f), K(0f, y, 0f));
        }

        /// <summary>On one knee, the other leg in front, further and further back under it all until the heel bites and the weight comes forward again.</summary>
        static Aim Slid(float t, float u)
        {
            float back = Ramp(0f, 0.40f, u), brake = Ramp(0.52f, 0.92f, u), rough = Mathf.Sin(t * 61f) * 0.006f * (1f - u);
            var a = Stand(t);
            a.Hips = K(-0.05f, 0.37f + 0.05f * brake + rough, -0.05f + 0.10f * brake); a.HipsTurn = Q.Euler(-19f - 7f * back + 16f * brake, 16f, 0f); a.ChestTurn = Q.Euler(-32f - 14f * back + 34f * brake, 10f - 12f * brake, 4f); a.HeadTurn = Q.Euler(-14f + 10f * brake, 0f, 0f);
            a.FootL = K(-0.24f, 0.13f, -0.32f); a.FootR = K(0.14f, 0.13f + 0.5f * rough, 0.70f + 0.05f * back - 0.12f * brake); a.FootTurnL = Q.Euler(70f, -20f, 0f); a.FootTurnR = Q.Euler(-28f + 14f * brake, 10f, 0f); a.KneeL = V(-0.5f, -0.35f, 1f); a.KneeR = V(0.35f, 0.9f, 0.3f);
            a.HandL = K(-0.52f, 0.14f + rough, -0.36f - 0.14f * back + 0.18f * brake); a.HandR = Vector3.Lerp(K(0.42f, 0.84f, 0.16f), K(0.50f, 1.06f, -0.10f), back); a.HandR = Vector3.Lerp(a.HandR, K(0.36f, 0.86f, 0.42f), brake);
            a.ElbowL = V(-0.8f, 0.4f, -0.6f); a.ElbowR = V(0.9f, -0.5f, -0.4f);
            a.HandTurnL = Q.Euler(40f, 0f, -30f); a.HandTurnR = Q.Euler(-40f, 0f, 60f);
            return a;
        }

        /// <summary>
        /// Feet first to one side and all but flat on the grass: one leg stretched out ahead, the other one folded under it, and leaning
        /// right back on the arm that trails behind. Their chest stays open to the darts. way: 1 is to their right.
        /// </summary>
        static Aim Skidded(float t, float u, float way)
        {
            float back = Ramp(0f, 0.18f, u), brake = Ramp(0.66f, 1f, u), rough = Mathf.Sin(t * 61f) * 0.004f * (1f - u);
            var a = Stand(t);
            a.Hips = V(0.02f, 0.125f + 0.05f * brake + rough, 0f); a.HipsTurn = Q.Euler(0f, 0f, 52f * back - 26f * brake) * Q.Euler(0f, 42f, 0f);
            a.ChestTurn = Q.Euler(0f, 0f, 75f * back - 42f * brake) * Q.Euler(4f, 38f, 0f); a.HeadTurn = Q.Euler(0f, 0f, 46f * back - 32f * brake) * Q.Euler(4f, 10f, 0f);
            // The one ahead slides on its heel, the other one on its shin
            a.FootR = V(0.54f - 0.16f * brake, 0.075f + 0.5f * rough, 0.03f); a.FootTurnR = Q.Euler(0f, 66f, 0f) * Q.Euler(-40f + 26f * brake, 0f, 0f); a.KneeR = V(0.1f, 1f, 0.4f);
            a.FootL = V(0.13f - 0.20f * brake, 0.06f, -0.07f); a.FootTurnL = Q.Euler(0f, 70f, 0f) * Q.Euler(64f - 30f * brake, 0f, 0f); a.KneeL = V(-0.1f, 0.12f, 1f);
            a.HandL = V(-0.50f + 0.08f * brake, 0.055f, 0.03f); a.HandTurnL = Q.Euler(20f, 0f, -64f); a.ElbowL = V(-0.5f, 0.35f, -0.8f);
            a.HandR = Vector3.Lerp(V(0.24f, 0.33f, 0.17f), V(0.20f, 0.42f, 0.22f), brake); a.HandTurnR = Q.Euler(-20f, 0f, 50f); a.ElbowR = V(0.6f, 0.5f, -0.5f);
            return way < 0f ? Flipped(a) : a;
        }

        /// <summary>The same with left and right the other way round.</summary>
        static Aim Flipped(in Aim a)
        {
            Vector3 P(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            Quaternion T(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);
            var h = a;
            h.Hips = P(a.Hips); h.HandL = P(a.HandR); h.HandR = P(a.HandL); h.FootL = P(a.FootR); h.FootR = P(a.FootL);
            h.ElbowL = P(a.ElbowR); h.ElbowR = P(a.ElbowL); h.KneeL = P(a.KneeR); h.KneeR = P(a.KneeL);
            h.HipsTurn = T(a.HipsTurn); h.ChestTurn = T(a.ChestTurn); h.HeadTurn = T(a.HeadTurn);
            h.HandTurnL = T(a.HandTurnR); h.HandTurnR = T(a.HandTurnL); h.FootTurnL = T(a.FootTurnR); h.FootTurnR = T(a.FootTurnL);
            return h;
        }

        /// <summary>How high they are in a jump, 0 to 1: up a moment after they pushed off, and down again just before it's over.</summary>
        static float Airborne(float u) { float air = Mathf.Clamp01((u - 0.08f) / 0.84f); return 4f * air * (1f - air); }

        /// <summary>All the way round, forwards (1) or backwards (-1).</summary>
        static Aim Round(float t, float u, float way, float high)
        {
            float go = Ramp(0.10f, 0.88f, u), arms = Ramp(0.16f, 0.36f, u) * (way > 0f ? 1f : 0.72f), tuck = arms * (1f - Ramp(0.62f, 0.82f, u)), open = Ramp(0.62f, 0.84f, u);
            var a = Stretched(t, tuck, way > 0f ? 0f : 0.9f * (1f - tuck) * (1f - open), arms);
            // Legs down to where the ground will be, and arms from the knees out to the sides
            a.FootL = Vector3.Lerp(a.FootL, K(-0.19f, 0.14f, 0.16f), open); a.FootR = Vector3.Lerp(a.FootR, K(0.20f, 0.14f, -0.06f), open); a.FootTurnL = a.FootTurnR = Q.Euler(50f - 30f * open, 0f, 0f);
            var wide = a;
            wide.HandL = K(-0.60f, 1.28f, 0.20f); wide.HandR = K(0.60f, 1.28f, 0.20f); wide.HandTurnL = Q.Euler(0f, 20f, -80f); wide.HandTurnR = Q.Euler(0f, -20f, 80f);
            return Whirled(Aim.Swing(a, wide, open), Q.Euler(way * 360f * go, 0f, 0f), K(0f, 1.02f, 0.02f), K(0f, 0.98f, 0f) + V(0f, high * Airborne(u), 0f));
        }

        /// <summary>How much of a dodge there is, next to standing: they go down on the same feet they will stand on.</summary>
        static float Lands(float t, float lasts) => Ramp(0f, 0.07f, t) * (1f - Ramp(lasts - 0.16f, lasts - Touch, t));

        /// <summary>So long before a dodge is over their feet are on the ground, and so long the knees take to come up again after it.</summary>
        const float Touch = 0.05f;
        public const float LandFor = 0.30f;

        /// <summary>0 to 1: how far the knees give when they land. Out of a roll or a slide they are bent already.</summary>
        static float Gives(in Dodger d)
        {
            if (d.Now == Dodge.None || d.Now == Dodge.Plant) return d.Landed <= 0f ? 0f : 1f - Ramp(0.04f, 1f, 1f - d.Landed);
            float over = d.Lasts - d.For;
            return d.Now == Dodge.Flip || d.Now == Dodge.Hop ? 1f - Ramp(0f, Touch, over) : 1f - Ramp(0.05f, 0.19f, over);
        }

        /// <summary>Down on their feet, and it takes them a moment to be all the way up: after a dive the lowest, with a hand on the ground.</summary>
        static void Land(ref Aim a, in Dodger d, float k)
        {
            bool aside = Mathf.Abs(d.Way.x) > 0f && Mathf.Abs(d.Way.x) >= Mathf.Abs(d.Way.y), dive = aside && !d.Skidded, slide = d.Skidded || !aside && d.Way.y > 0f;
            float side = !dive ? 0f : d.Way.x < 0f ? -1f : 1f, deep = dive ? 0.185f : slide ? 0.10f : 0.145f;
            a.Hips += V(-0.045f * side, -deep, dive ? -0.02f : -0.03f) * k;
            a.HipsTurn = Q.Euler(12f * k, 0f, 6f * side * k) * a.HipsTurn;
            a.ChestTurn = Q.Euler((dive ? 24f : 20f) * k, 0f, -9f * side * k) * a.ChestTurn;
            Vector3 left = V(-0.36f, 0.52f, 0.14f), right = V(0.36f, 0.52f, 0.14f);
            if (side < 0f) left = V(-0.33f, 0.10f, 0.17f); else if (side > 0f) right = V(0.33f, 0.10f, 0.17f);
            a.HandL = Vector3.Lerp(a.HandL, left, k); a.HandR = Vector3.Lerp(a.HandR, right, k);
            a.HandTurnL = Q.Mix(a.HandTurnL, side < 0f ? Q.Euler(-50f, 10f, -20f) : Q.Euler(0f, 20f, -60f), k); a.HandTurnR = Q.Mix(a.HandTurnR, side > 0f ? Q.Euler(-50f, -10f, 20f) : Q.Euler(0f, -20f, 60f), k);
            a.ElbowL = Vector3.Lerp(a.ElbowL, V(-1f, 0.1f, -0.5f), k); a.ElbowR = Vector3.Lerp(a.ElbowR, V(1f, 0.1f, -0.5f), k);
            a.KneeL = Vector3.Lerp(a.KneeL, V(-0.5f, 0.1f, 1f), k); a.KneeR = Vector3.Lerp(a.KneeR, V(0.5f, 0.1f, 1f), k);
        }

        /// <summary>All of a pose, that much higher.</summary>
        static Aim Raised(in Aim a, float by)
        {
            var h = a;
            h.Hips.y += by; h.HandL.y += by; h.HandR.y += by; h.FootL.y += by; h.FootR.y += by;
            return h;
        }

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
            a.HipsTurn = a.HipsTurn * Q.Euler(-3f * d.Rock, 0f, 0f);
            a.ChestTurn = half * Q.Euler(11f - 9f * high + 5f * squeeze - 6f * d.Kick - 7f * d.Rock + breath, 26f - 5f * d.Kick, -4f * squeeze);
            a.HeadTurn = round * Q.Euler(3f - up * 0.8f, 3f, -9f - 4f * squeeze);
            a.FootL = V(-0.13f, Frame.Ankle, 0.17f); a.FootR = V(0.16f, Frame.Ankle, -0.17f); a.FootTurnL = Q.Euler(0f, -4f, 0f); a.FootTurnR = Q.Euler(0f, 32f, 0f);
            a.KneeL = V(-0.25f, 0.1f, 1f); a.KneeR = V(0.35f, 0.1f, 1f);
            // Back to the middle of the mat they walk
            float fast = Mathf.Clamp01(d.Flow.magnitude * 4f);
            if (fast > 0.01f)
            {
                var walk = a;
                Legs(d, ref walk);
                a.FootL = Vector3.Lerp(a.FootL, walk.FootL, fast); a.FootR = Vector3.Lerp(a.FootR, walk.FootR, fast); a.FootTurnL = Q.Mix(a.FootTurnL, walk.FootTurnL, fast); a.FootTurnR = Q.Mix(a.FootTurnR, walk.FootTurnR, fast);
            }
            Vector3 middle = V(a.Hips.x, 0f, -0.02f), grip = middle + round * V(0.085f, a.Hips.y + 0.315f + 0.012f * high - 0.006f * squeeze, 0.265f - 0.034f * d.Kick);
            Gun = grip;
            GunTurn = point * Q.Axis(-7f * d.Kick, 1f, 0f, 0f);
            Clasp(ref a, 1f);
            // Down at the hip while there is nothing to aim at
            if (d.Aiming >= 1f) return a;
            var b = a;
            b.Hips = V(0f, 0.574f + 0.003f * breath, 0f); b.HipsTurn = Q.Euler(0f, 6f, 0f); b.ChestTurn = Q.Euler(5f + breath, 8f, 0f); b.HeadTurn = Q.Euler(0f, 0f, 0f);
            Vector3 aimed = Gun; Quaternion turned = GunTurn;
            // Every dart that goes in gets a slap of the left hand, and all of it gives a little
            float gone = 1f - d.Load, give = d.Load > 0f ? Mathf.Sin(Mathf.PI * Mathf.Sqrt(gone)) : 0f, away = Mathf.Sin(Mathf.PI * d.Load);
            Gun = GunCarried + V(0.006f, -0.016f, 0f) * give; GunTurn = CarriedTurn * Q.Euler(3f * give, 0f, -5f * give);
            b.ChestTurn = b.ChestTurn * Q.Euler(1.5f * give + 7f * d.Fill, 0f, 0f); b.HeadTurn = Q.Euler(16f * d.Fill, 10f * d.Fill, 0f);
            float held = 1f;
            if (d.Caught > 0f)
            {
                // It comes with a swing: arms and knees take that, and a foot goes back
                float u = 1f - d.Caught, down = 1f - d.Caught * d.Caught * d.Caught, dip = Mathf.Sin(Mathf.PI * Mathf.Sqrt(u));
                held = Ramp(0.15f, 0.75f, u);
                Gun = Vector3.Lerp(GunCaught, Gun, down) + V(0f, -0.055f, -0.02f) * dip; GunTurn = Q.Mix(ThrownTurn, GunTurn, down) * Q.Euler(13f * dip, 0f, 0f);
                b.Hips += V(0f, -0.075f, -0.035f) * dip; b.HipsTurn = Q.Euler(9f * dip, 0f, 0f) * b.HipsTurn; b.ChestTurn = Q.Euler(11f * dip, 0f, 0f) * b.ChestTurn; b.HeadTurn = Q.Euler(12f * dip, 0f, 0f) * b.HeadTurn;
                Shuffle(ref b, Q.Ease(u));
            }
            Under(ref b);
            Clasp(ref b, held);
            Vector3 drum = Gun + GunTurn * ((V(-0.075f, 0.02f, 0.215f) + V(-0.040f, -0.035f, -0.01f) * away) * GunSize);
            if (d.Fill > 0f) { b.HandL = Vector3.Lerp(b.HandL, drum, d.Fill); b.HandTurnL = Q.Mix(b.HandTurnL, GunTurn * Palm(V(0.2f, 0.5f, 0.85f), V(1f, 0f, 0f), false), d.Fill); }
            float k = Q.Ease(d.Aiming);
            Gun = Vector3.Lerp(Gun, aimed, k); GunTurn = Q.Mix(GunTurn, turned, k);
            a = Aim.Mix(b, a, k);
            Clasp(ref a, Mathf.Min(held, 1f - d.Fill));
            return a;
        }

        /// <summary>From how they stand without the blaster (0) to how they stand with it (1), and back: a little hop, as feet don't slide.</summary>
        static void Shuffle(ref Aim a, float k)
        {
            float hop = Mathf.Sin(k * Mathf.PI) * 0.035f;
            a.FootL = Vector3.Lerp(V(-0.125f, Frame.Ankle, 0.085f), V(-0.13f, Frame.Ankle, 0.17f), k); a.FootR = Vector3.Lerp(V(0.135f, Frame.Ankle, -0.105f), V(0.16f, Frame.Ankle, -0.17f), k);
            a.FootL.y += hop; a.FootR.y += hop;
            a.FootTurnL = Q.Euler(0f, -9f + 5f * k, 0f); a.FootTurnR = Q.Euler(0f, 24f + 8f * k, 0f);
        }

        /// <summary>The left hand under the middle of it, where short arms get to while it's out in front of them.</summary>
        void Under(ref Aim a)
        {
            a.HandL = Gun + GunTurn * V(-0.075f, -0.015f, 0.10f);
            a.HandTurnL = GunTurn * Palm(V(0.15f, 0.55f, 0.80f), V(1f, 0.35f, 0f), false); a.ElbowL = V(-0.7f, -0.8f, -0.2f);
        }

        /// <summary>Low, then up and over it goes. go: 0 to 1, when it leaves their hands. The blaster goes along from wherever it was.</summary>
        Aim Throw(in Aim from, float go)
        {
            var a = from;
            float wind = Ramp(0f, 0.48f, go), swing = Mathf.Pow(Mathf.Clamp01((go - 0.42f) / 0.58f), 1.7f), heel = 34f * swing;
            Gun = Vector3.Lerp(Vector3.Lerp(Gun, V(0.05f, 0.475f, 0.165f), wind), GunThrown, swing); GunTurn = Q.Mix(Q.Mix(GunTurn, Q.Euler(20f, -14f, 0f), wind), ThrownTurn, swing);
            a.Hips = V(0.01f * wind, 0.574f - 0.115f * wind + 0.145f * swing, -0.035f * wind + 0.085f * swing); a.HipsTurn = Q.Euler(13f * wind - 19f * swing, 6f, 0f); a.ChestTurn = Q.Euler(5f + 27f * wind - 43f * swing, 8f + 10f * wind - 18f * swing, 0f); a.HeadTurn = Q.Euler(5f * wind - 15f * swing, 0f, 0f);
            a.FootR.y = Frame.Ankle + Tipped(heel); a.FootTurnR = Q.Euler(heel, 24f, 0f);
            a.KneeL = V(-0.35f, 0.1f, 1f); a.KneeR = V(0.4f, 0.1f, 1f);
            Vector3 fore = a.HandL; Quaternion turn = a.HandTurnL;
            Under(ref a);
            float k = Ramp(0.1f, 0.5f, go);
            a.HandL = Vector3.Lerp(fore, a.HandL, k); a.HandTurnL = Q.Mix(turn, a.HandTurnL, k);
            Clasp(ref a, 0f);
            return a;
        }

        /// <summary>Hands on the blaster, wherever that is. left: how much the left one is on it.</summary>
        void Clasp(ref Aim a, float left)
        {
            Vector3 f = GunTurn * Vector3.forward, up = GunTurn * Vector3.up, right = GunTurn * Vector3.right, way = (f * 0.75f + right * 0.55f + up * 0.25f).normalized;
            a.HandR = Gun + GunTurn * (GunGrip * GunSize) - f * 0.055f + right * 0.026f + up * 0.01f;
            a.HandTurnR = Q.Look(Off(up + f * 0.5f, f * 0.85f - up * 0.5f), -(f * 0.85f - up * 0.5f)); a.ElbowR = V(0.75f, -0.65f, -0.2f);
            a.HandL = Vector3.Lerp(a.HandL, Gun + GunTurn * (GunFore * GunSize) - way * 0.055f - up * 0.038f, left);
            a.HandTurnL = Q.Mix(a.HandTurnL, Q.Look(Off(Vector3.Cross(up, -way), way), -way), left); a.ElbowL = Vector3.Lerp(a.ElbowL, V(-0.45f, -1f, 0.1f), left);
        }

        /// <summary>v, without what of it runs along `along`.</summary>
        static Vector3 Off(Vector3 v, Vector3 along) { along = along.normalized; return v - along * Vector3.Dot(v, along); }

        // ---------------------------------------------------------------- the end

        /// <summary>Whoever won: down, and up as high as they can, both fists in the air and their heels behind them.</summary>
        static Aim Joy(float t)
        {
            float n = t / 0.66f, u = n - Mathf.Floor(n), odd = Mathf.Repeat(Mathf.Floor(n), 2f) * 2f - 1f, air = Mathf.Clamp01((u - 0.30f) / 0.46f), up = 4f * air * (1f - air), down = Ramp(0f, 0.19f, u) * (1f - Ramp(0.19f, 0.34f, u)) + 0.75f * Ramp(0.75f, 0.83f, u) * (1f - Ramp(0.84f, 1f, u));
            float high = 0.19f * up, arms = Ramp(0.20f, 0.42f, u) * (1f - Ramp(0.76f, 1f, u)), past = Mathf.Sin(arms * Mathf.PI), pump = 0.03f * Mathf.Sin(u * 25.13f) * arms;
            var a = Stand(t);
            a.Hips = V(0f, 0.570f - 0.125f * down + high, -0.03f * down); a.HipsTurn = Q.Euler(13f * down - 7f * up, 11f * odd * up, 0f);
            a.ChestTurn = Q.Euler(3f + 23f * down - 13f * up, 17f * odd * up, 5f * odd * up); a.HeadTurn = Q.Euler(9f * down - 15f * up, 0f, 7f * odd * up);
            float tip = 48f * up, left = odd > 0f ? 1f : 0.35f, right = odd > 0f ? 0.35f : 1f;
            a.FootL = V(-0.115f, Frame.Ankle + high + 0.10f * up * left, 0.02f - 0.15f * up * left); a.FootR = V(0.115f, Frame.Ankle + high + 0.10f * up * right, -0.02f - 0.15f * up * right);
            a.FootTurnL = Q.Euler(tip * left, -13f, 0f); a.FootTurnR = Q.Euler(tip * right, 13f, 0f); a.KneeL = V(-0.4f, 0f, 1f); a.KneeR = V(0.4f, 0f, 1f);
            Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f);
            a.HandL = Vector3.Lerp(V(-0.27f, 0.50f, -0.06f), waist + V(-0.235f, 0.545f + pump, 0.03f), arms) + V(-0.05f, 0f, 0.13f) * past; a.HandR = Vector3.Lerp(V(0.27f, 0.50f, -0.06f), waist + V(0.235f, 0.545f - pump, 0.03f), arms) + V(0.05f, 0f, 0.13f) * past;
            a.HandTurnL = Q.Mix(Q.Euler(20f, 0f, -14f), Q.Euler(0f, 0f, -165f), arms); a.HandTurnR = Q.Mix(Q.Euler(20f, 0f, 14f), Q.Euler(0f, 0f, 165f), arms);
            a.ElbowL = V(-1f, -0.5f * arms, -0.7f * (1f - arms)); a.ElbowR = V(1f, -0.5f * arms, -0.7f * (1f - arms));
            return a;
        }

        /// <summary>And whoever didn't: arms hanging, shaking their head, and now and then a kick at the mat.</summary>
        static Aim Sorry(float t)
        {
            float u = Mathf.Repeat(t / 3.1f, 1f), back = Ramp(0.42f, 0.54f, u) * (1f - Ramp(0.56f, 0.63f, u)), kick = Ramp(0.56f, 0.64f, u) * (1f - Ramp(0.68f, 0.84f, u)), sigh = Mathf.Sin(t * 2.03f), shake = Mathf.Sin(t * 4.05f) * (1f - Ramp(0.36f, 0.44f, u) * (1f - Ramp(0.86f, 0.96f, u)));
            float busy = Mathf.Max(back, kick);
            var a = Stand(t);
            a.Hips = V(-0.035f * busy, 0.572f + 0.004f * sigh - 0.012f * busy, -0.015f); a.HipsTurn = Q.Euler(5f + 9f * back - 9f * kick, 0f, 3f * busy);
            a.ChestTurn = Q.Euler(21f - 2.5f * sigh + 5f * back - 8f * kick, 7f * back - 9f * kick, 0f); a.HeadTurn = Q.Euler(31f - 1.5f * sigh, 13f * shake, 3f * shake);
            a.HandL = V(-0.205f, 0.565f + 0.005f * sigh, 0.085f + 0.07f * back - 0.09f * kick); a.HandR = V(0.205f, 0.565f + 0.005f * sigh, 0.085f - 0.07f * back + 0.07f * kick);
            a.FootR = V(0.10f, Frame.Ankle + 0.055f * back + 0.045f * kick, 0.01f - 0.17f * back + 0.21f * kick); a.FootTurnR = Q.Euler(34f * back - 20f * kick, 11f, 0f);
            a.FootR.y = Mathf.Max(a.FootR.y, Frame.Ankle + Tipped(34f * back - 20f * kick));
            return a;
        }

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
                float push = d.Now == Dodge.Dive || d.Now == Dodge.Flip || d.Now == Dodge.Hop ? Mathf.Sin(Mathf.Clamp01(d.For / 0.11f) * Mathf.PI) : 0f;
                switch (d.Now)
                {
                    case Dodge.Plant: a = Aim.Mix(a, Rooted(d), Ramp(0f, 0.09f, d.For)); break;
                    case Dodge.Dive: a = Aim.Mix(a, Dive(t, u, d.Way.x < 0f ? -1f : 1f), Lands(d.For, d.Lasts)); break;
                    case Dodge.Slide: a = Aim.Mix(a, Slid(t, u), Ramp(0f, 0.10f, d.For) * (1f - Ramp(d.Lasts - 0.17f, d.Lasts, d.For))); break;
                    case Dodge.Skid: a = Aim.Mix(a, Skidded(t, u, d.Way.x < 0f ? -1f : 1f), Ramp(0f, 0.10f, d.For) * (1f - Ramp(d.Lasts - 0.17f, d.Lasts, d.For))); break;
                    case Dodge.Flip: a = Aim.Mix(Raised(a, 0.52f * Airborne(u)), Round(t, u, -1f, 0.52f), Lands(d.For, d.Lasts)); break;
                    case Dodge.Hop: a = Aim.Mix(Raised(a, 0.78f * Airborne(u)), Round(t, u, 1f, 0.78f), Lands(d.For, d.Lasts)); break;
                }
                if (push > 0f) { a.Hips.y -= 0.075f * push; a.ChestTurn = Q.Euler(13f * push, 0f, 0f) * a.ChestTurn; } // nobody jumps with straight knees
                float gives = Gives(d);
                if (gives > 0f) Land(ref a, d, gives);
                if (d.Low > 0f) a = Aim.Mix(a, Ducked(d, a), Mathf.Min(1f, d.Low));
            }

            if (d.Toss > 0f) a = Aim.Mix(a, Throw(a, d.Toss), Ramp(0f, 0.3f, d.Toss));
            else if (d.Flung > 0f)
            {
                // Their hands go after it for a bit, and come down again
                Gun = GunThrown; GunTurn = ThrownTurn;
                var b = a;
                Shuffle(ref b, 1f);
                b = Throw(b, 1f);
                float gone = 1f - d.Flung, k = 1f - Ramp(0.15f, 1f, gone);
                b.HandL += V(-0.06f, 0.05f, 0.02f) * Ramp(0f, 0.5f, gone); b.HandR += V(0.06f, 0.07f, 0.02f) * Ramp(0f, 0.5f, gone);
                a = Aim.Mix(a, b, k);
                float step = Mathf.Sin(k * Mathf.PI) * 0.04f;
                a.FootL.y += step * 0.6f; a.FootR.y += step;
            }
            if (d.Catch > 0f)
            {
                // Up on their toes and hands wide, which close where it will be
                var b = a;
                float close = Ramp(0.55f, 1f, d.Catch), heel = 16f * d.Catch;
                Gun = GunCaught; GunTurn = ThrownTurn;
                Under(ref b); Clasp(ref b, 0f);
                b.HandL += V(-0.10f, 0.03f, 0.01f) * (1f - close); b.HandR += V(0.12f, 0.09f, 0.05f) * (1f - close);
                b.Hips += V(0f, 0.016f, 0.015f); b.HipsTurn = Q.Euler(-3f, 0f, 0f); b.ChestTurn = Q.Euler(-5f, 0f, 0f);
                b.FootR.y = Mathf.Max(b.FootR.y, Frame.Ankle + Tipped(heel)); b.FootTurnR = b.FootTurnR * Q.Euler(heel, 0f, 0f);
                a = Aim.Mix(a, b, Q.Ease(d.Catch));
            }

            // Pock. More of a surprise than anything: their arms stay where they are
            if (d.Sting > 0f)
            {
                float jolt = Mathf.Sin(d.Sting * Mathf.PI) * d.Sting;
                a.ChestTurn = Q.Euler(-13f * jolt, 0f, 15f * jolt * d.Side) * a.ChestTurn; a.HeadTurn = Q.Euler(-9f * jolt, 0f, 18f * jolt * d.Side) * a.HeadTurn;
                a.Hips += V(-0.02f * d.Side * jolt, 0f, -0.03f * jolt);
            }
            if (d.Sulk > 0f) a = Aim.Mix(a, Sorry(t), d.Sulk);
            if (d.Cheer > 0f) a = Aim.Mix(a, Joy(t), d.Cheer);

            // Eyes on the other one, as far as the neck lets them, unless they are upside down or behind the sights
            bool free = d.Now == Dodge.None || d.Now == Dodge.Plant || d.Now == Dodge.Slide || d.Now == Dodge.Skid;
            if (free && d.Holds * d.Aiming < 0.5f)
            {
                Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f), to = Quaternion.Inverse(a.HeadTurn) * (d.Eyes - (waist + a.ChestTurn * V(0f, Frame.Neck + 0.17f, 0f)));
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -52f, 52f), pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -36f, 36f);
                float much = 0.8f * (1f - 0.85f * d.Sulk) * (1f - 0.6f * d.Fill);
                a.HeadTurn = a.HeadTurn * Q.Axis(yaw * much, 0f, 1f, 0f) * Q.Axis(pitch * much, 1f, 0f, 0f);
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
