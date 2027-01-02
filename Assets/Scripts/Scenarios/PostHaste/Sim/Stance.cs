using UnityEngine;

namespace Posts.Sim
{
    /// <summary>Where every bone of somebody is.</summary>
    public sealed class Pose
    {
        public readonly Vector3[] At = new Vector3[Stance.Bones];
        public readonly Quaternion[] Turn = new Quaternion[Stance.Bones];
        internal readonly Hung Hung = new Hung();

        /// <summary>The tip of the nose, and the middle of the head.</summary>
        public Vector3 Face => At[Stance.Head] + Turn[Stance.Head] * new Vector3(0f, 0.09f, 0.115f);
        public Vector3 Skull => At[Stance.Head] + Turn[Stance.Head] * new Vector3(0f, 0.12f, 0.01f);
        public Vector3 Heart => At[Stance.Chest] + Turn[Stance.Chest] * new Vector3(0f, 0.12f, 0f);
    }

    /// <summary>Everything a pose hangs on, their own way round: x to their right, z towards the other one. Turns are in degrees: over, round, sideways. Of two, the left one is first.</summary>
    public sealed class Hung
    {
        public Vector3 Hips, HipTurn, ChestTurn, HeadTurn;
        /// <summary>From the middle between the shoulders, and where in the world of theirs a hand has to be instead, and how much.</summary>
        public readonly Vector3[] Hand = new Vector3[2], To = new Vector3[2], Elbow = new Vector3[2], Foot = new Vector3[2], Knee = new Vector3[2];
        public readonly float[] On = new float[2], Roll = new float[2], Tip = new float[2], Out = new float[2];
        /// <summary>All of them tipped over: which way, how far, and moved.</summary>
        public Vector2 Over;
        public float Tipped;
        public Vector3 Moved;
    }

    /// <summary>
    /// How somebody stands on their posts, hits, bends, blocks and falls. There are no animations: all of it is worked out from what
    /// they are up to, and nothing else.
    /// </summary>
    public static class Stance
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, CalfL = 12, FootL = 13, ThighR = 14, CalfR = 15, FootR = 16, Bones = 17;
        public static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        /// <summary>The joints of the models as they were made, facing +z. Art/PostHaste/masters.py has the same.</summary>
        public static readonly Vector3[] Rest =
        {
            new Vector3(0f, 0.95f, 0f), new Vector3(0f, 1.07f, 0f), new Vector3(0f, 1.22f, -0.005f),
            new Vector3(0f, 1.49f, -0.015f), new Vector3(0f, 1.57f, -0.005f),
            new Vector3(-0.17f, 1.42f, -0.01f), new Vector3(-0.3715f, 1.2185f, -0.01f), new Vector3(-0.5568f, 1.0332f, -0.01f),
            new Vector3(0.17f, 1.42f, -0.01f), new Vector3(0.3715f, 1.2185f, -0.01f), new Vector3(0.5568f, 1.0332f, -0.01f),
            new Vector3(-0.095f, 0.93f, 0f), new Vector3(-0.0997f, 0.5f, 0.01f), new Vector3(-0.1045f, 0.085f, -0.015f),
            new Vector3(0.095f, 0.93f, 0f), new Vector3(0.0997f, 0.5f, 0.01f), new Vector3(0.1045f, 0.085f, -0.015f),
        };

        /// <summary>The feet, on their posts: the left one in front.</summary>
        public static readonly Vector3 StandL = new Vector3(-0.105f, Ankle, 0.15f), StandR = new Vector3(0.135f, Ankle, -0.17f);
        /// <summary>Where a head is, and a shin, for whoever stands opposite.</summary>
        public static readonly Vector3 Face = new Vector3(0f, 1.60f, 0.92f), Nape = new Vector3(0f, 1.44f, 0.98f);
        public static Vector3 Shin(int hand) => hand == 0 ? new Vector3(-0.13f, 0.285f, Rules.Gap) : new Vector3(0.10f, 0.285f, Rules.Gap - 0.32f);
        /// <summary>The bone a blow lands with.</summary>
        public static int Fist(Blow kind, int hand) => kind == Blow.Kick ? hand == 0 ? FootL : FootR : kind == Blow.Knee ? hand == 0 ? CalfL : CalfR : hand == 0 ? HandL : HandR;
        /// <summary>It is a leg that hits.</summary>
        public static bool Leg(Blow kind) => kind == Blow.Kick || kind == Blow.Knee;

        const float Ankle = 0.085f;
        /// <summary>How high one foot goes.</summary>
        public const float Step = 0.40f;

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        /// <summary>From 0 at a to 1 at b.</summary>
        static float Ramp(float a, float b, float t) => Ease((t - a) / (b - a));
        /// <summary>0 before a, 1 from b to c, 0 again after d.</summary>
        static float Hump(float a, float b, float c, float d, float t) => t < c ? Ramp(a, b, t) : 1f - Ramp(c, d, t);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static void Mix(ref Vector3 a, Vector3 b, float t) => a = Vector3.Lerp(a, b, t);
        static void Mix(ref float a, float b, float t) => a = Mathf.Lerp(a, b, t);

        // ---------------------------------------------------------------- all together

        public static void Set(Fighter f, Pose pose)
        {
            var h = pose.Hung;
            Guard(f, h);
            Cocked(f, h);
            Bent(f, h);
            Lifted(f, h);
            if (f.Act == Act.Hop) Hopping(h, Mathf.Clamp01(f.T / Rules.HopFor), 1f);
            else if (f.Flying) Fly(f, h, f.T, f.Air, 1f);
            else if (f.Knocked > 0f && f.SinceHurt < 0.2f)
            {
                float left = 1f - Ramp(0f, 0.2f, f.SinceHurt);
                if (f.Knocked <= 1f) Hopping(h, f.Knocked, left);
                else Fly(f, h, f.Limbs[f.Hand].T - f.Limbs[f.Hand].Broken, f.Knocked - 1f, left); // out of the air
            }
            if (f.Guard > 0f) Arms(f, h);
            int old = f.Limbs[0].T > f.Limbs[1].T ? 0 : 1; // the newer one goes over the older
            Strike(f, h, old, f.Limbs[2 + old]);
            Strike(f, h, 1 - old, f.Limbs[3 - old]);
            Strike(f, h, old, f.Limbs[old]);
            Strike(f, h, 1 - old, f.Limbs[1 - old]);
            if (f.Cut < 0.1f) Hurt(h, f.Before, f.BeforeHand, f.SinceBefore, 1f - Ramp(0f, 0.1f, f.Cut));
            Hurt(h, f.By, f.ByHand, f.SinceHurt, 1f);
            if (f.Grip > 0f) Gripped(h, f.SinceHurt, Ease(f.Grip));
            if (f.Wobble > 0f) Wave(h, f.SinceReel * 1.25f, Ease(f.Wobble) * (f.By == Blow.Catch ? 1f : 0.55f));
            if (f.Won > 0f) Bow(h, f.Won);
            if (f.Act == Act.Out) Fall(f, h);
            Bones_(f, h, pose);
        }

        /// <summary>Standing ready: left foot and left fist in front.</summary>
        static void Guard(Fighter f, Hung h)
        {
            float a = Mathf.Sin(f.Breath * 6.2832f), b = Mathf.Sin(f.Breath * 12.566f + 1f) * 0.5f + 0.5f;
            h.Hips = V(-0.012f * a, -0.055f - 0.016f * b, 0.01f);
            h.HipTurn = V(4f, 24f, 0f); h.ChestTurn = V(9f + b, 26f, 0f); h.HeadTurn = V(4f, 4f, 0f);
            h.Hand[0] = V(-0.12f, 0.01f + 0.012f * b, 0.37f); h.Hand[1] = V(0.102f, 0.03f + 0.012f * (1f - b), 0.266f);
            h.Elbow[0] = V(-0.55f, -1f, -0.25f); h.Elbow[1] = V(0.55f, -1f, -0.25f);
            h.Foot[0] = StandL; h.Foot[1] = StandR;
            h.Knee[0] = V(-0.18f, 0f, 1f); h.Knee[1] = V(0.5f, 0f, 1f);
            h.To[0] = h.To[1] = Vector3.zero;
            h.On[0] = h.On[1] = 0f;
            h.Roll[0] = -18f; h.Roll[1] = 18f; h.Tip[0] = 0f; h.Tip[1] = 10f; h.Out[0] = -6f; h.Out[1] = 38f;
            h.Over = Vector2.zero; h.Tipped = 0f; h.Moved = Vector3.zero;
        }

        /// <summary>Something bigger is coming, but not from which side.</summary>
        static void Cocked(Fighter f, Hung h)
        {
            float up = Ease(f.Cocked.x), down = Ease(f.Cocked.y);
            if (up > 0f)
            {
                h.Hand[0] += V(-0.07f, 0.09f, -0.10f) * up; h.Hand[1] += V(0.09f, 0.10f, -0.07f) * up;
                h.Elbow[0] = Vector3.Lerp(h.Elbow[0], V(-1f, -0.3f, -0.2f), up); h.Elbow[1] = Vector3.Lerp(h.Elbow[1], V(1f, -0.3f, -0.2f), up);
                h.ChestTurn.x -= 7f * up; h.HeadTurn.x += 9f * up; h.Hips.y += 0.02f * up;
            }
            if (down > 0f)
            {
                h.Hips.y -= 0.075f * down; h.Hips.z -= 0.05f * down;
                h.ChestTurn.x += 11f * down; h.HeadTurn.x += 3f * down;
                h.Hand[0].y -= 0.10f * down; h.Hand[1].y -= 0.07f * down;
                h.Knee[0] = Vector3.Lerp(h.Knee[0], V(-0.5f, 0f, 1f), down);
            }
        }

        /// <summary>The feet stay, and the body goes where the dodge is: over to a side, or right down.</summary>
        static void Bent(Fighter f, Hung h)
        {
            float x = Mathf.Clamp(f.Lean.x, -1.12f, 1.12f), side = Mathf.Abs(x), low = Mathf.Clamp(-f.Lean.y, 0f, 1.08f);
            if (side > 0.001f)
            {
                h.Hips += V(0.15f * x, -0.11f * side, -0.02f * side);
                Mix(ref h.HipTurn, V(6f, 20f, -10f * Mathf.Sign(x)), side); Mix(ref h.ChestTurn, V(16f, 26f - 8f * Mathf.Sign(x), -38f * Mathf.Sign(x)), side); Mix(ref h.HeadTurn, V(10f, 4f, -19f * Mathf.Sign(x)), side);
                int off = x > 0f ? 0 : 1; // the foot that hardly stands there any more
                h.Tip[off] += 18f * side; h.Foot[off].y += 0.018f * side;
            }
            if (low > 0.001f)
            {
                h.Hips += V(0f, -0.38f * low, -0.07f * low);
                h.HipTurn.x = Mathf.Lerp(h.HipTurn.x, 25f, low); h.ChestTurn.x = Mathf.Lerp(h.ChestTurn.x, 42f, low); h.HeadTurn.x = Mathf.Lerp(h.HeadTurn.x, 0f, low);
                Mix(ref h.Tip[1], 34f, low); h.Foot[1].y += 0.04f * low;
                Mix(ref h.Knee[0], V(-0.45f, 0f, 1f), low); Mix(ref h.Knee[1], V(0.6f, 0f, 1f), low);
                h.Hand[0] += V(0f, 0.04f, -0.06f) * low; h.Hand[1].y += 0.04f * low;
            }
        }

        /// <summary>One foot up, with the knee in front, and the weight over the other one.</summary>
        static void Lifted(Fighter f, Hung h)
        {
            float both = Mathf.Min(Ease(f.Feet.x), Ease(f.Feet.y));
            h.Hips.y += 0.2f * both; // from one to the other is a little hop
            for (int i = 0; i < 2; i++)
            {
                float up = Ease(i == 0 ? f.Feet.x : f.Feet.y), s = i == 0 ? -1f : 1f;
                if (up <= 0f) continue;
                h.Foot[i] = new Vector3(Mathf.Lerp(h.Foot[i].x, s * 0.13f, up), h.Foot[i].y + Step * up, Mathf.Lerp(h.Foot[i].z, i == 0 ? 0.10f : 0.02f, up));
                Mix(ref h.Tip[i], 28f, up); Mix(ref h.Out[i], s * 8f, up); Mix(ref h.Knee[i], V(s * 0.25f, 0.2f, 1f), up);
                up -= both;
                h.Hips += V(-s * 0.06f, -0.01f, 0f) * up;
                h.HipTurn.z += 5f * s * up; h.ChestTurn.z += 7f * s * up; h.HeadTurn.z -= 3f * s * up;
                h.Hand[i] += V(s * 0.07f, -0.05f, 0f) * up;
            }
        }

        /// <summary>Straight up, with the knees to the chest.</summary>
        static void Hopping(Hung h, float u, float much)
        {
            float air = Fighter.High(u) * much, tuck = Hump(0.02f, 0.30f, 0.62f, 1f, u) * much;
            h.Hips.y += air * 0.92f - 0.10f * Mathf.Sin(Mathf.Clamp01(u * 8f) * Mathf.PI) * much - 0.09f * Mathf.Sin(Mathf.Clamp01((u - 0.86f) / 0.14f) * Mathf.PI) * much;
            for (int i = 0; i < 2; i++)
            {
                h.Foot[i].y += air + 0.17f * tuck; h.Foot[i].z = Mathf.Lerp(h.Foot[i].z, i == 0 ? 0.16f : 0.02f, tuck);
                Mix(ref h.Tip[i], 34f, tuck);
                h.Hand[i] += V(i == 0 ? -0.16f : 0.18f, -0.12f, -0.02f) * tuck;
                h.Elbow[i] = Vector3.Lerp(h.Elbow[i], V(i == 0 ? -1f : 1f, -0.4f, -0.3f), tuck);
            }
            h.ChestTurn.x += 14f * tuck; h.HeadTurn.x += 6f * tuck;
        }

        /// <summary>Out of a hop into a punch: the knee comes up, and goes back as the fist goes out. Down again just as it lands.</summary>
        static void Fly(Fighter f, Hung h, float t, float air, float much)
        {
            float into = Ramp(0f, 0.10f, t), r = into * much, u = t / Rules.Lands[(int)Blow.Superman], w = r * Mathf.Clamp01(air / 0.12f);
            if (into < 1f) Hopping(h, f.Leap, (1f - into) * much);
            int i = f.Hand;
            float s = i == 0 ? -1f : 1f, up = w * Hump(-0.2f, 0.15f, 0.35f, 0.65f, u), back = w * Ramp(0.35f, 0.80f, u);
            h.Hips.y += air * 0.92f * r;
            h.Foot[0].y += air * r; h.Foot[1].y += air * r;
            Mix(ref h.Foot[i], V(s * 0.12f, Ankle + air + 0.26f, 0.22f), up); Mix(ref h.Tip[i], 30f, up);
            Mix(ref h.Foot[i], V(s * 0.13f, Ankle + air + 0.30f, -0.52f), back); Mix(ref h.Tip[i], 74f, back);
            Mix(ref h.Foot[1 - i], V(-s * 0.09f, Ankle + air + 0.10f, 0.06f), Mathf.Max(up, back) * 0.8f); Mix(ref h.Tip[1 - i], 34f, w * 0.7f);
        }

        /// <summary>Both arms in front of the face; aimed, one of them goes out to meet it, or both go down.</summary>
        static void Arms(Fighter f, Hung h)
        {
            float w = Ease(f.Guard), side = Mathf.Clamp01(Mathf.Abs(f.Aim.x) * 1.25f), low = Mathf.Clamp01(-f.Aim.y * 1.25f), push = w * Hump(-0.02f, 0.03f, 0.06f, 0.30f, f.SinceBlock);
            float both = Mathf.Max(1f, side + low);
            side /= both; low /= both;
            float free = w * (1f - Mathf.Clamp01(Mathf.Max(Mathf.Abs(f.Lean.x), f.Low))); // whoever bends stays bent: only the arms come up
            Mix(ref h.Hand[0], V(-0.075f, 0.12f, 0.27f), w); Mix(ref h.Hand[1], V(0.075f, 0.11f, 0.25f), w);
            Mix(ref h.Elbow[0], V(-0.15f, -1f, 0.1f), w); Mix(ref h.Elbow[1], V(0.15f, -1f, 0.1f), w);
            Mix(ref h.ChestTurn, V(15f, 8f, 0f), free); Mix(ref h.HeadTurn, V(17f, 4f, 0f), free);
            Mix(ref h.Roll[0], 0f, w); Mix(ref h.Roll[1], 0f, w);
            float even = 1f - Mathf.Max(side, low) * 0.6f;
            h.Hips.z -= 0.085f * push * even; h.ChestTurn.x -= 13f * push * even; h.Hand[0].z -= 0.07f * push * even; h.Hand[1].z -= 0.07f * push * even;

            float s = f.Aim.x < 0f ? -1f : 1f, a = w * side, b = w * low;
            if (a > 0f)
            {
                int i = s < 0f ? 0 : 1; // the arm on the side it comes from
                Mix(ref h.Hand[i], V(s * 0.23f, 0.20f, 0.17f), a); Mix(ref h.Elbow[i], V(s, -0.75f, 0.35f), a); Mix(ref h.Hand[1 - i], V(-s * 0.02f, 0.06f, 0.27f), a);
                Mix(ref h.ChestTurn, V(9f, 14f - s * 22f, s * 5f), free * side); Mix(ref h.HeadTurn, V(11f, s * 16f, -s * 5f), free * side); Mix(ref h.Roll[i], -30f * s, a);
                h.Hips.x -= s * 0.03f * push * a; h.ChestTurn.z += s * 5f * push * a; h.Hand[i] += V(s * 0.07f, 0.03f, 0.05f) * (push * a);
            }
            if (b > 0f)
            {
                Mix(ref h.Hand[0], V(-0.10f, -0.36f, 0.34f), b); Mix(ref h.Hand[1], V(0.10f, -0.38f, 0.32f), b);
                Mix(ref h.ChestTurn, V(32f, 16f, 0f), free * low); h.Hips.y -= 0.20f * free * low; h.HeadTurn.x -= 10f * free * low;
                h.Hand[0].y += 0.05f * push * b; h.Hand[1].y += 0.05f * push * b;
            }
        }

        // ---------------------------------------------------------------- blows

        static readonly float[] back = { 0.40f, 0.52f, 0.48f, 0.50f, 0.46f, 0.40f, 0.42f, 0.55f }; // from when it lands until it hangs there again, as it looks

        /// <summary>The same for one that is on its way: a kick that hit nothing takes as long as they can't do anything.</summary>
        static float After(in Limb l) => l.Kind == Blow.Kick && l.Went == Went.Air ? Rules.Free[(int)Blow.Kick] + Rules.Whiff[(int)Blow.Kick] : back[(int)l.Kind];

        const float Gone = 0.12f; // that long it takes to take one back that has been broken off

        /// <summary>How far a limb is out, 0 to 1.</summary>
        public static float Out(in Limb l)
        {
            float t = l.T, land = Rules.Lands[(int)l.Kind], e;
            if (t > land + After(l) || l.Broken < 1f && l.Broken > Gone) return 0f;
            if (l.Kind == Blow.Hook) e = Ramp(0f, 0.42f * land, t) * (1f - Ramp(land + 0.20f, land + back[1], t));
            else if (l.Kind == Blow.Kick && l.Went == Went.Air && t >= land) e = 1f - Ramp(land + 0.40f, land + After(l), t);
            else e = t < land ? Mathf.Pow(Mathf.Clamp01((t / land - 0.55f) / 0.45f), 1.55f) : 1f - Ramp(land + 0.07f, land + back[(int)l.Kind], t);
            return l.Broken < 1f ? e * (1f - Ramp(0f, Gone, l.Broken)) : e;
        }

        /// <summary>A hand goes there, over wherever else it was going.</summary>
        static void Send(Hung h, int k, Vector3 to, float much)
        {
            float all = much + h.On[k] * (1f - much);
            if (all > 0f) h.To[k] = Vector3.Lerp(h.To[k], to, much / all);
            h.On[k] = all;
        }

        static void Strike(Fighter f, Hung h, int i, in Limb l)
        {
            float t = l.T, land = Rules.Lands[(int)l.Kind], u = t / land;
            if (t > land + After(l) || l.Broken < 1f && l.Broken > Gone) return;
            float s = i == 0 ? -1f : 1f, e = Out(l), whole = l.Broken < 1f ? 1f - Ramp(0f, Gone, l.Broken) : 1f;
            // Something stopped it, or it goes on through where they were
            bool deep = l.Went != Went.Air && l.Went != Went.Coming || l.Went == Went.Coming && t <= land;
            switch (l.Kind)
            {
                case Blow.Jab:
                {
                    float wind = Hump(0f, 0.45f, 0.58f, 1f, u) * whole, y = i == 0 ? 52f : -44f;
                    h.Hand[i].z -= 0.10f * wind; h.Hand[i].x += 0.04f * s * wind;
                    Send(h, i, l.Spot + V(0f, -0.01f, Mathf.Lerp(-0.055f, deep ? l.Went == Went.Coming || l.Went == Went.Hit ? -0.055f : -0.16f : 0.10f, (t - land) / 0.05f)), e);
                    Mix(ref h.Elbow[i], V(s * 0.8f, -0.75f, 0f), e); Mix(ref h.Roll[i], 82f * s, e);
                    Mix(ref h.ChestTurn, V(13f, y, -3f * s), e); Mix(ref h.HipTurn, V(6f, y * 0.6f, 0f), e);
                    h.ChestTurn.y += 14f * s * wind; h.Hips.z += 0.11f * e; h.Hips.y -= 0.02f * e; h.HeadTurn.x += 6f * e;
                    if (i == 1) { Mix(ref h.Tip[1], 38f, e); h.Foot[1].y += 0.035f * e; Mix(ref h.Out[1], 10f, e); h.Hips.x -= 0.02f * e; }
                    break;
                }
                case Blow.Hook:
                {
                    // Round in a wide circle, from the side and across
                    float wind = Hump(0f, 0.56f, 0.68f, 1f, u) * whole, a, big = 0.56f;
                    if (u < 0.64f) a = 104f; else if (t < land) a = Mathf.Lerp(104f, 8f, Mathf.Pow((u - 0.64f) / 0.36f, 1.25f));
                    else if (deep) a = Mathf.Lerp(8f, l.Went == Went.Hit ? -16f : 14f, Ramp(land, land + 0.16f, t));
                    else { float w = 1f - Mathf.Clamp01((t - land) / 0.20f); a = Mathf.Lerp(8f, -84f, 1f - w * w); }
                    float d = Mathf.Lerp(1f, 0.82f, (a - 8f) / 90f) * big, r = a * Mathf.Deg2Rad;
                    Send(h, i, V(l.Spot.x + s * Mathf.Sin(r) * d, l.Spot.y + 0.01f - 0.03f * Mathf.Clamp01(a / 104f), l.Spot.z - 0.03f - big * 0.98f + Mathf.Cos(r) * d), e);
                    Mix(ref h.Elbow[i], V(s, 0.18f, -0.35f), e); Mix(ref h.Roll[i], 64f * s, e);
                    float y = Mathf.Lerp(i == 0 ? -26f : 58f, i == 0 ? 66f : -58f, (104f - a) / 112f), go = e * (1f - wind);
                    Mix(ref h.ChestTurn, V(10f, y, -9f * s * (1f - wind) + 7f * s * wind), e); Mix(ref h.HipTurn, V(5f, y * 0.62f, 0f), e); Mix(ref h.HeadTurn, V(6f, -y * 0.12f, 0f), e);
                    h.Hips += V(s * (0.05f * wind * e - 0.03f * go) + (i == 0 ? 0.45f : 0.62f) * l.Spot.x * go, -0.045f * e, (i == 0 ? 0.13f : 0.18f) * go);
                    Mix(ref h.Tip[i], 36f, go); h.Foot[i].y += 0.035f * go; Mix(ref h.Out[i], i == 0 ? 34f : -22f, go);
                    break;
                }
                case Blow.Uppercut:
                {
                    // Down to the hip, and up between the arms. It doesn't stop where the chin was
                    float wind = Hump(0f, 0.34f, 0.50f, 0.95f, u) * whole, y = i == 0 ? 44f : -42f, on = Ramp(0f, 0.12f, t - land), rise = Mathf.Clamp01((u - 0.52f) / 0.48f);
                    h.Hand[i] = Vector3.Lerp(h.Hand[i], V(s * 0.20f, -0.40f, 0.08f), wind); Mix(ref h.Elbow[i], V(s * 0.5f, -0.6f, -1f), wind);
                    var low = V(s * 0.16f, 1.00f, 0.50f);
                    var high = l.Spot + V(0f, -0.10f + 0.20f * on, -0.05f - 0.10f * on);
                    Send(h, i, Vector3.Lerp(low, high, rise * rise), e);
                    Mix(ref h.Elbow[i], V(s * 0.35f, -1f, 0.1f), e); Mix(ref h.Roll[i], -80f * s, e);
                    float aside = l.Spot.x - Mathf.Clamp(l.Spot.x, -0.12f, 0.12f); // somebody down there to a side: the body bends after them, and the feet stay
                    h.Hips += V(s * 0.05f * wind + 0.6f * aside * e, -0.15f * wind + (0.035f - 0.5f * Mathf.Abs(aside)) * e, 0.02f * wind + 0.12f * e);
                    Mix(ref h.ChestTurn, V(24f, -y * 0.75f, 8f * s), wind); Mix(ref h.HipTurn, V(10f, -y * 0.4f, 0f), wind); h.HeadTurn.x -= 6f * wind;
                    Mix(ref h.ChestTurn, V(-4f + 110f * Mathf.Abs(aside), y, -7f * s - 50f * aside), e); Mix(ref h.HipTurn, V(-2f, y * 0.7f, 0f), e); Mix(ref h.HeadTurn, V(-6f, 0f, 0f), e);
                    Mix(ref h.Tip[i], 40f, e); h.Foot[i].y += 0.04f * e;
                    break;
                }
                case Blow.Superman:
                {
                    // The fist by the ear, and then all of them behind it
                    float wind = Hump(0f, 0.30f, 0.50f, 0.95f, u) * whole, y = i == 0 ? 58f : -54f;
                    h.Hand[i] = Vector3.Lerp(h.Hand[i], V(s * 0.30f, 0.12f, -0.10f), wind); Mix(ref h.Elbow[i], V(s, 0.1f, -0.6f), wind);
                    h.Hand[1 - i] += V(0f, -0.04f, 0.08f) * wind; h.Hand[1 - i] += V(-s * 0.08f, -0.16f, -0.14f) * e;
                    Send(h, i, l.Spot + V(0f, 0f, Mathf.Lerp(-0.05f, deep ? -0.05f : 0.12f, (t - land) / 0.05f)), e);
                    Mix(ref h.Elbow[i], V(s, -0.2f, 0f), e); Mix(ref h.Roll[i], 86f * s, e);
                    h.ChestTurn.y += 30f * s * wind; h.ChestTurn.x -= 8f * wind;
                    Mix(ref h.ChestTurn, V(26f, y, -6f * s), e); Mix(ref h.HipTurn, V(16f, y * 0.6f, 0f), e); Mix(ref h.HeadTurn, V(8f, 0f, 0f), e);
                    h.Hips += V(0f, 0.01f, 0.17f) * e;
                    break;
                }
                case Blow.Grab:
                {
                    // Wide open, and shut behind the neck
                    float wind = Hump(0f, 0.40f, 0.62f, 1f, u) * whole;
                    for (int k = 0; k < 2; k++)
                    {
                        float q = k == 0 ? -1f : 1f;
                        h.Hand[k] = Vector3.Lerp(h.Hand[k], V(q * 0.40f, 0.02f, 0.26f), wind); Mix(ref h.Elbow[k], V(q, -0.5f, -0.2f), wind);
                        Send(h, k, l.Spot + V(q * Mathf.Lerp(0.26f, l.Went == Went.Air ? 0.02f : 0.10f, Ramp(0.70f, 1.05f, u)), 0.02f, -0.02f), e);
                    }
                    Close(h, e);
                    break;
                }
                case Blow.Knee:
                {
                    // They hold on all the while; the leg goes back first
                    float hold = whole * (1f - Ramp(land + 0.05f, land + 0.26f, t)), pull = hold * Ramp(0f, 0.18f, t);
                    for (int k = 0; k < 2; k++)
                    {
                        float q = k == 0 ? -1f : 1f;
                        Send(h, k, l.Spot + V(q * 0.10f, 0.02f, -0.02f), hold);
                    }
                    Close(h, hold);
                    float load = Hump(0.10f, 0.55f, 0.68f, 0.92f, u) * whole, up = (t < land ? Mathf.Pow(Mathf.Clamp01((u - 0.68f) / 0.32f), 1.4f) : 1f - Ramp(land + 0.08f, land + back[(int)Blow.Knee], t)) * whole;
                    h.Hips += V(0f, -0.03f * load, -0.03f * pull);
                    Mix(ref h.Foot[i], V(s * 0.15f, Ankle + 0.10f, -0.40f), load); Mix(ref h.Tip[i], 50f, load);
                    Mix(ref h.Foot[i], V(s * 0.05f, Ankle + 0.60f, 0.52f), up); Mix(ref h.Tip[i], 40f, up); Mix(ref h.Knee[i], V(-s * 0.05f, 0.85f, 1f), up);
                    h.Hips += V(-s * 0.05f, 0.05f, 0.10f) * up; Mix(ref h.Tip[1 - i], 24f, up); h.Foot[1 - i].y += 0.03f * up;
                    Mix(ref h.HipTurn, V(-14f, -s * 22f, 0f), up); Mix(ref h.ChestTurn, V(-2f, -s * 8f, 0f), up * 0.7f);
                    break;
                }
                case Blow.Catch:
                {
                    // Down to the foot, and up with it
                    float on = Ramp(0f, land, t) * (1f - Ramp(land + 0.24f, land + 0.46f, t)) * whole, down = on * (1f - Ramp(land, land + 0.24f, t));
                    for (int k = 0; k < 2; k++)
                    {
                        float q = k == 0 ? -1f : 1f;
                        Send(h, k, l.Spot + V(q * 0.07f, 0.03f, -0.04f), on);
                        Mix(ref h.Elbow[k], V(q * 0.7f, -1f, -0.2f), on); Mix(ref h.Roll[k], -60f * q, on);
                    }
                    Mix(ref h.ChestTurn, V(16f, 10f, 0f), on); Mix(ref h.HipTurn, V(6f, 10f, 0f), on); Mix(ref h.HeadTurn, V(12f, 0f, 0f), on);
                    h.ChestTurn.x += 26f * down; h.Hips += V(0f, -0.20f * down - 0.03f * on, 0.06f * on);
                    break;
                }
                case Blow.Kick:
                {
                    // Coiled up, then round from the side with the hip behind it. The other foot turns on its post. If nothing stops it, it takes all of them round with it
                    int o = 1 - i;
                    bool air = l.Went == Went.Air;
                    float load = Hump(0f, 0.44f, 0.56f, 0.96f, u) * whole, w = Mathf.Max(load, e), past = t - land;
                    float on = air ? Mathf.Clamp01(past / 0.24f) : 0f, spin = air ? (1f - (1f - on) * (1f - on)) * (1f - Ramp(0.32f, After(l) - 0.04f, past)) * whole : 0f;
                    // Round a circle: 90 is out to the side, 0 straight ahead
                    float round = past < 0f ? Mathf.Lerp(88f, 6f, e) : air ? Mathf.Lerp(6f, -96f, spin) : 6f - 10f * Ramp(0f, 0.06f, past), big = Mathf.Lerp(0.78f, 0.48f, Mathf.Clamp01(spin * 4f)), r = round * Mathf.Deg2Rad;
                    var foot = Vector3.Lerp(h.Foot[i], V(s * 0.27f, Ankle + 0.25f, -0.27f), load);
                    foot = Vector3.Lerp(foot, V(l.Spot.x + s * Mathf.Sin(r) * big, l.Spot.y + 0.10f * Mathf.Clamp01(round / 88f) + 0.06f * spin, l.Spot.z - 0.78f + Mathf.Cos(r) * big), e);
                    h.Foot[i] = foot;
                    Mix(ref h.Knee[i], V(s, 0.35f, 0.7f), load); Mix(ref h.Knee[i], Around(V(s * 0.55f, 1f, 0.25f), -s * 80f * spin), e);
                    Mix(ref h.Tip[i], 40f, load); Mix(ref h.Tip[i], 34f, e); Mix(ref h.Out[i], -s * (20f + 95f * spin), e);
                    float pivot = -s * (72f + 48f * spin);
                    Mix(ref h.Out[o], pivot, e); Mix(ref h.Knee[o], Around(V(0f, 0f, 1f), pivot * 0.7f), e);
                    Mix(ref h.Tip[o], 20f, e); h.Foot[o].y += 0.03f * e; // up on the ball of it
                    h.Hips += V(-s * 0.07f * w, -0.05f * load + 0.015f * e, 0.15f * e * (1f - 0.7f * spin) - 0.03f * load);
                    float hips = -s * (60f + 62f * spin), chest = -s * (38f + 84f * spin);
                    Mix(ref h.HipTurn, V(8f, 24f + s * 24f, 0f), load); Mix(ref h.ChestTurn, V(15f, 26f + s * 26f, -5f * s), load);
                    Mix(ref h.HipTurn, V(-6f, hips, 9f * s * (1f - spin)), e); Mix(ref h.ChestTurn, V(-3f + 14f * spin, chest, 17f * s * (1f - spin)), e);
                    h.HeadTurn.x += 8f * w; h.HeadTurn.y -= s * 58f * spin * e; h.HeadTurn.z += 7f * s * e * (1f - spin);
                    // The arm on that side swings down and back against it, the other one stays at the chin
                    float turned = -s * 92f * spin;
                    h.Hand[i] += V(s * 0.04f, 0.05f, 0.05f) * load;
                    Mix(ref h.Hand[i], Around(V(s * 0.36f, -0.40f, -0.10f), turned), e); Mix(ref h.Elbow[i], Around(V(s * 0.6f, -0.3f, -1f), turned), e);
                    Mix(ref h.Hand[o], Around(V(-s * Mathf.Lerp(0.09f, 0.34f, spin), Mathf.Lerp(0.07f, -0.10f, spin), 0.25f), turned), e); Mix(ref h.Elbow[o], Around(V(-s * 0.6f, -1f, 0f), turned), e);
                    break;
                }
            }
        }

        static Vector3 Around(Vector3 v, float degrees) => Quaternion.Euler(0f, degrees, 0f) * v;

        /// <summary>Right up to the other one, with the head beside theirs.</summary>
        static void Close(Hung h, float w)
        {
            for (int k = 0; k < 2; k++) { float q = k == 0 ? -1f : 1f; Mix(ref h.Elbow[k], V(q * 0.35f, -1f, 0f), w); Mix(ref h.Roll[k], -30f * q, w); }
            Mix(ref h.ChestTurn, V(20f, 6f, 0f), w); Mix(ref h.HipTurn, V(6f, 8f, 0f), w); Mix(ref h.HeadTurn, V(16f, 0f, 0f), w);
            h.Hips += V(0f, -0.03f, 0.13f) * w;
        }

        /// <summary>Held by the neck and pulled down, with the hands against whoever does it.</summary>
        static void Gripped(Hung h, float t, float w)
        {
            float shake = Mathf.Sin(t * 27f) * Ramp(0.08f, 0.25f, t);
            Mix(ref h.HipTurn, V(24f, 8f, 0f), w); Mix(ref h.ChestTurn, V(66f, 6f + 5f * shake, 4f * shake), w); Mix(ref h.HeadTurn, V(62f, 0f, 5f * shake), w);
            h.Hips = Vector3.Lerp(h.Hips, V(0.015f * shake, -0.13f, -0.13f), w);
            for (int k = 0; k < 2; k++)
            {
                float q = k == 0 ? -1f : 1f;
                h.On[k] *= 1f - w;
                Mix(ref h.Hand[k], V(q * 0.17f, -0.20f + 0.02f * shake * q, 0.36f), w); Mix(ref h.Elbow[k], V(q, -0.6f, -0.2f), w); Mix(ref h.Roll[k], 40f * q, w);
            }
            Mix(ref h.Tip[1], 24f, w);
        }

        // ---------------------------------------------------------------- being hit

        static void Hurt(Hung h, Blow by, int hand, float u, float much)
        {
            float stun = Rules.Stuns[(int)by], from = hand == 0 ? 1f : -1f; // their left comes from this one's right
            if (u > stun + 0.25f) return;
            float w = Hump(-0.004f, 0.045f, 0.35f * stun, stun + 0.14f, u) * much;
            switch (by)
            {
                case Blow.Jab:
                    Mix(ref h.HeadTurn, V(-34f, 4f + from * 12f, from * 7f), w); Mix(ref h.ChestTurn, V(-13f, 20f + from * 10f, 0f), w);
                    h.Hips.z -= 0.10f * w; h.Tip[0] -= 14f * w;
                    h.Hand[0] += V(-0.09f, -0.09f, -0.07f) * w; h.Hand[1] += V(0.11f, -0.10f, -0.04f) * w;
                    break;
                case Blow.Hook:
                    Mix(ref h.HeadTurn, V(2f, -62f * from, 30f * from), w); Mix(ref h.ChestTurn, V(6f, 20f - 34f * from, 15f * from), w);
                    h.Hips += V(-0.085f * from, -0.04f, -0.05f) * w;
                    h.Hand[0] += V(-0.10f - 0.06f * from, -0.15f, -0.06f) * w; h.Hand[1] += V(0.10f - 0.06f * from, -0.13f, 0.03f) * w;
                    break;
                case Blow.Uppercut:
                    // Off the heels, with the chin in the air
                    Mix(ref h.HeadTurn, V(-54f, from * 8f, from * 6f), w); Mix(ref h.ChestTurn, V(-25f, 18f + from * 8f, 0f), w); Mix(ref h.HipTurn, V(-8f, 20f, 0f), w);
                    h.Hips += V(0f, 0.045f, -0.09f) * w; h.Tip[0] += 16f * w; h.Tip[1] += 22f * w;
                    h.Hand[0] += V(-0.14f, -0.20f, -0.10f) * w; h.Hand[1] += V(0.16f, -0.22f, -0.05f) * w;
                    break;
                case Blow.Superman:
                    Mix(ref h.HeadTurn, V(-40f, from * 18f, from * 10f), w); Mix(ref h.ChestTurn, V(-26f, 18f + from * 16f, from * 5f), w); Mix(ref h.HipTurn, V(-10f, 20f, 0f), w);
                    h.Hips += V(0f, -0.03f, -0.15f) * w; h.Tip[0] -= 22f * w; h.Foot[0].y += 0.05f * w;
                    h.Hand[0] += V(-0.20f, -0.04f, 0.04f) * w; h.Hand[1] += V(0.22f, -0.06f, 0.05f) * w;
                    break;
                case Blow.Knee:
                    // Up out of the clinch
                    Mix(ref h.HeadTurn, V(-38f, 6f, from * 8f), w); Mix(ref h.ChestTurn, V(4f, 14f, from * 6f), w);
                    h.Hips += V(0f, -0.05f, -0.11f) * w;
                    h.Hand[0] += V(-0.12f, -0.16f, -0.04f) * w; h.Hand[1] += V(0.13f, -0.17f, 0f) * w;
                    break;
                case Blow.Catch:
                {
                    // hand: which leg it is. It goes up in front of them until it is let go
                    float side = hand == 0 ? -1f : 1f, v = Hump(0f, 0.20f, 0.30f, 0.56f, u) * much;
                    Mix(ref h.Foot[hand], V(side * 0.05f, 0.80f, 0.50f), v); Mix(ref h.Tip[hand], -30f, v); Mix(ref h.Knee[hand], V(side * 0.3f, 0.4f, 1f), v);
                    Mix(ref h.HipTurn, V(-14f, 0f, 0f), v); Mix(ref h.ChestTurn, V(-10f, 4f, 0f), v); Mix(ref h.HeadTurn, V(14f, 0f, 0f), v);
                    h.Hips += V(-side * 0.06f, -0.02f, -0.07f) * v;
                    break;
                }
                case Blow.Kick:
                {
                    // Up goes the leg, down goes the head
                    int i = hand == 0 ? 1 : 0;
                    float side = i == 0 ? -1f : 1f, v = Hump(0f, 0.10f, stun * 0.8f, stun + 0.22f, u) * much, hop = Mathf.Abs(Mathf.Sin(Mathf.Clamp01(u / (stun + 0.16f)) * Mathf.PI * 2f)) * v;
                    Mix(ref h.Foot[i], V(side * 0.09f, Ankle + 0.30f, 0.02f), v); Mix(ref h.Tip[i], 48f, v); Mix(ref h.Knee[i], V(side * 0.3f, 0f, 1f), v);
                    h.Hips += V(-side * 0.06f * v, 0.055f * hop - 0.03f * v, 0f); h.Foot[1 - i].y += 0.06f * hop;
                    Mix(ref h.ChestTurn, V(36f, 10f, side * 9f), v); Mix(ref h.HeadTurn, V(22f, -4f, side * 14f), v);
                    Mix(ref h.Hand[i], V(side * 0.08f, -0.44f, 0.30f), v); h.Hand[1 - i] += V(-side * 0.16f, -0.10f, 0f) * v;
                    break;
                }
            }
        }

        /// <summary>Off balance: both arms go round, and the body goes everywhere.</summary>
        static void Wave(Hung h, float t, float w)
        {
            if (w <= 0f) return;
            float a = t * 13f, sway = Mathf.Sin(t * 7.5f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, q = a + i * Mathf.PI;
                Mix(ref h.Hand[i], V(s * 0.46f, 0.04f + 0.27f * Mathf.Sin(q), 0.04f + 0.27f * Mathf.Cos(q)), w); Mix(ref h.Elbow[i], V(s * 0.1f, -1f, -0.5f), w); Mix(ref h.Roll[i], 0f, w);
                h.On[i] *= 1f - w;
            }
            Mix(ref h.HipTurn, V(-4f, 10f, 7f * sway), w); Mix(ref h.ChestTurn, V(-6f + 12f * Mathf.Sin(t * 9.4f), 8f, 17f * sway), w); Mix(ref h.HeadTurn, V(-2f, 2f, -8f * sway), w);
            h.Hips += V(-0.07f * sway, 0.01f, -0.03f) * w;
            int up = sway > 0f ? 1 : 0;
            h.Foot[up].y += 0.13f * Mathf.Abs(sway) * w; h.Tip[up] += 22f * Mathf.Abs(sway) * w;
        }

        /// <summary>Fist in palm, and a bow, once the other one is in the water.</summary>
        static void Bow(Hung h, float t)
        {
            float w = Ramp(1.25f, 1.75f, t), down = Hump(1.85f, 2.35f, 2.9f, 3.5f, t);
            if (w <= 0f) return;
            h.On[0] *= 1f - w; h.On[1] *= 1f - w;
            Mix(ref h.HipTurn, V(0f, 6f, 0f), w); Mix(ref h.ChestTurn, V(2f, 2f, 0f), w); Mix(ref h.HeadTurn, V(0f, 0f, 0f), w);
            h.Hips = Vector3.Lerp(h.Hips, V(0f, -0.045f, 0f), w);
            Mix(ref h.Hand[0], V(-0.045f, -0.06f, 0.33f), w); Mix(ref h.Hand[1], V(0.045f, -0.06f, 0.31f), w);
            Mix(ref h.Elbow[0], V(-1f, -0.45f, 0f), w); Mix(ref h.Elbow[1], V(1f, -0.45f, 0f), w);
            Mix(ref h.Roll[0], -70f, w); Mix(ref h.Roll[1], 70f, w);
            h.HipTurn.x += 12f * down; h.ChestTurn.x += 34f * down; h.HeadTurn.x += 30f * down; h.Hips.z -= 0.05f * down;
        }

        /// <summary>For a moment they still wave their arms, then over they go.</summary>
        static void Fall(Fighter f, Hung h)
        {
            float t = f.T, gone = Mathf.Max(0f, t - Rules.HangOn), from = f.ByHand == 0 ? 1f : -1f;
            Wave(h, t * 1.15f, Ramp(0.10f, 0.26f, t));
            h.Over = f.By == Blow.Hook ? V(-0.8f * from, -0.6f, 0f) : f.By == Blow.Kick ? V(0.75f * from, -0.65f, 0f) : V(-0.15f * from, -1f, 0f);
            float lean = Mathf.Clamp01(t / Rules.HangOn);
            h.Tipped = 64f * lean * lean * lean + 130f * gone;
            float side = Mathf.Sign(h.Over.x);
            h.Moved = V(h.Over.x * 0.75f, 0f, h.Over.y * 0.75f) * gone + V(0f, 0.10f * Mathf.Sin(Mathf.Clamp01(gone / 0.35f) * Mathf.PI), 0f);
            // Nothing under the feet any more
            float off = Ramp(0f, 0.22f, gone);
            Mix(ref h.Foot[0], V(-0.22f, 0.34f, 0.34f), off); Mix(ref h.Foot[1], V(0.20f, 0.16f, 0.42f), off); Mix(ref h.Tip[0], 24f, off); Mix(ref h.Tip[1], 30f, off);
            h.ChestTurn.x += 22f * off; h.HeadTurn.x += 18f * off;
            h.Foot[side > 0f ? 0 : 1].y += 0.22f * lean * lean * (1f - off);
        }

        // ---------------------------------------------------------------- bones

        static Quaternion Turn(Vector3 v) => Quaternion.Euler(v.x, v.y, v.z);
        /// <summary>Up is y exactly, and forwards as near to z as that leaves.</summary>
        static Quaternion Basis(Vector3 y, Vector3 z) { y = y.normalized; return Quaternion.LookRotation((z - y * Vector3.Dot(z, y)).normalized, y); }
        /// <summary>What undoes the way a limb lies on the model as it was made.</summary>
        static Quaternion Undo(int from) => Quaternion.Inverse(Basis(Rest[from + 1] - Rest[from], Vector3.forward));
        static readonly Quaternion[] undone = { Undo(ArmL), Undo(ArmR), Undo(ThighL), Undo(CalfL), Undo(ThighR), Undo(CalfR) };

        static void Joint(Pose p, int k, Quaternion q) { p.At[k] = p.At[Parent[k]] + p.Turn[Parent[k]] * (Rest[k] - Rest[Parent[k]]); p.Turn[k] = q; }

        /// <summary>Where the elbow or the knee has to be, so that the end gets to a spot, or as near as it can. pole: where it points; and that at a right angle to the limb.</summary>
        static void Reach(Vector3 from, Vector3 to, float a, float b, ref Vector3 pole, out Vector3 mid, out Vector3 end)
        {
            Vector3 way = to - from;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.05f, (a + b) * 0.995f);
            way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down;
            float along = (a * a - b * b + far * far) / (2f * far);
            var side = pole - way * Vector3.Dot(pole, way);
            pole = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(way, Vector3.right).normalized;
            mid = from + way * along + pole * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            end = from + way * far;
        }

        static void Bones_(Fighter f, Hung h, Pose p)
        {
            Quaternion hip = Turn(h.HipTurn), chest = Turn(h.ChestTurn), head = Turn(h.HeadTurn);
            p.At[Hips] = Rest[Hips] + h.Hips; p.Turn[Hips] = hip;
            Joint(p, Spine, Quaternion.Slerp(hip, chest, 0.5f));
            Joint(p, Chest, chest);
            Joint(p, Neck, Quaternion.Slerp(chest, head, 0.55f));
            Joint(p, Head, head);
            Quaternion lean = Turn(V(h.ChestTurn.x - 9f, 0f, h.ChestTurn.z));
            Vector3 middle = p.At[Neck] + V(0f, Rest[ArmL].y - Rest[Neck].y, 0f);
            for (int i = 0; i < 2; i++)
            {
                int arm = i == 0 ? ArmL : ArmR, leg = i == 0 ? ThighL : ThighR;
                Joint(p, arm, Quaternion.identity);
                p.At[arm].y += 0.02f * h.On[i];
                float a = (Rest[arm + 1] - Rest[arm]).magnitude, b = (Rest[arm + 2] - Rest[arm + 1]).magnitude;
                var pole = h.Elbow[i];
                Reach(p.At[arm], Vector3.Lerp(middle + lean * h.Hand[i], h.To[i], h.On[i]), a, b, ref pole, out var mid, out var end);
                var fore = Basis(end - mid, -pole);
                p.Turn[arm] = Basis(mid - p.At[arm], -pole) * undone[i];
                p.At[arm + 1] = mid; p.Turn[arm + 1] = fore * Quaternion.Euler(0f, h.Roll[i] * 0.5f, 0f) * undone[i];
                p.At[arm + 2] = end; p.Turn[arm + 2] = fore * Quaternion.Euler(0f, h.Roll[i], 0f) * undone[i];

                Joint(p, leg, Quaternion.identity);
                a = (Rest[leg + 1] - Rest[leg]).magnitude; b = (Rest[leg + 2] - Rest[leg + 1]).magnitude;
                pole = h.Knee[i];
                Reach(p.At[leg], h.Foot[i], a, b, ref pole, out mid, out end);
                p.Turn[leg] = Basis(mid - p.At[leg], pole) * undone[2 + i * 2];
                p.At[leg + 1] = mid; p.Turn[leg + 1] = Basis(end - mid, pole) * undone[3 + i * 2];
                p.At[leg + 2] = end; p.Turn[leg + 2] = Quaternion.Euler(h.Tip[i], h.Out[i], 0f);
            }

            // From their own way round to the world's; and over, if they are on their way
            Vector3 root = f.Root;
            Quaternion q = f.Turn;
            if (h.Tipped != 0f)
            {
                var over = Quaternion.AngleAxis(h.Tipped, Vector3.Cross(Vector3.up, V(h.Over.x, 0f, h.Over.y)));
                Vector3 foot = V(h.Over.x * 0.1f, 0.03f, h.Over.y * 0.1f);
                // They go over their feet as long as those stand on something, and then round their middle
                for (int k = 0; k < Bones; k++) { p.At[k] = foot + over * (p.At[k] - foot) + h.Moved; p.Turn[k] = over * p.Turn[k]; }
            }
            for (int k = 0; k < Bones; k++) { p.At[k] = root + q * p.At[k]; p.Turn[k] = q * p.Turn[k]; }
        }
    }
}
