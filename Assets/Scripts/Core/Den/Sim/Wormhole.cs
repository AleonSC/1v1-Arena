using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Wormhole shipping: at the front door the mail slot tears open, takes the envelope, and gives the parcel straight back. When what happens, how large
    /// and how bright it is by then, and how the mail flies. All times are seconds on the clock of whoever stands at it (Doing.Wormhole).
    /// </summary>
    public static class Wormhole
    {
        /// <summary>It starts to open, the envelope leaves their hand, and is gone.</summary>
        public const float Opens = 0.85f, LetGo = 1.30f, Swallowed = LetGo + 0.75f;
        /// <summary>They back off, wonder where it went, and see it coming.</summary>
        public const float Backs = 1.50f, Safe = 2.15f, Wonders = 2.40f, Ready = 3.50f;
        /// <summary>The parcel can be seen far down, is out of the mouth, and in their arms.</summary>
        public const float Caught = 4.35f, Comes = Caught - 0.95f, Arrives = Caught - 0.42f;
        /// <summary>It begins to shut, and has: from then on it's a door again. Then they walk off with the parcel.</summary>
        public const float Shuts = 4.60f, Shut = Shuts + 0.42f, Walks = 5.30f;

        /// <summary>Its middle, right on the door, and how far it goes from there when it's all open.</summary>
        public static readonly Vector3 Middle = new Vector3(Floor.DoorX, 1.00f, Floor.Deep - 0.025f);
        public const float Wide = 0.415f;

        static float Bump(float at, float wide, float t) { float k = (t - at) / wide; return Mathf.Exp(-k * k); }

        /// <summary>How far it's open, about 0 to 1.</summary>
        public static float Size(float t)
        {
            float up = Mathf.Clamp01((t - Opens) / 0.75f), down = Q.Ease(Shuts, Shut, t);
            up = up < 1f ? 1f - Mathf.Exp(-5.5f * up) * Mathf.Cos(7.5f * up) : 1f;
            return Mathf.Max(0f, up * (1f - Mathf.Pow(down, 1.6f))) * (1f + 0.018f * Mathf.Sin(t * 9f) + 0.10f * Bump(Arrives, 0.12f, t) - 0.10f * Bump(Swallowed, 0.12f, t));
        }

        /// <summary>How bright it is, about 0 to 1.</summary>
        public static float Power(float t) =>
            Mathf.Pow(Size(t), 1.5f) * (1f + 0.10f * Mathf.Sin(t * 13f) + 0.07f * Mathf.Sin(t * 31f + 1f) + 0.35f * Bump(Swallowed + 0.03f, 0.14f, t) + 0.45f * Bump(Arrives, 0.16f, t)) + 0.35f * Bump(Shut, 0.07f, t);

        /// <summary>What gets out through the slot for as long as somebody has an envelope for it in their hand, on any clock.</summary>
        public static float Leak(float t) => 0.05f * (0.7f + 0.3f * Mathf.Sin(t * 23f));

        /// <summary>How far it has turned, in radians. It goes one way while it takes, and the other way while it gives.</summary>
        public static float Turned(float t) => 1.6f * t - 1.76f * Mathf.Log(1f + Mathf.Exp((t - 2.95f) * 2f));

        /// <summary>How far what's in there has flown by then: in while it takes, and back out while it gives.</summary>
        public static float Flown(float t)
        {
            float k = Mathf.Clamp01((t - 2.55f) / 0.9f), back = 0.9f * (k * k * k - 0.5f * k * k * k * k) + Mathf.Max(0f, t - 3.45f); // Q.Ease, summed up
            return t - 2f * back;
        }

        /// <summary>From taking, 0, to giving, 1: blue and violet first, then sea blue and amber.</summary>
        public static float Gives(float t) => Q.Ease(2.65f, 3.65f, t);

        /// <summary>The colours of what swirls: at its edge and in its middle, in linear light.</summary>
        public static Vector3 Inner(float t) => Vector3.Lerp(new Vector3(0.20f, 0.30f, 1.55f), new Vector3(0.03f, 0.42f, 0.72f), Gives(t));
        public static Vector3 Outer(float t) => Vector3.Lerp(new Vector3(0.62f, 0.22f, 1.35f), new Vector3(0.88f, 0.42f, 0.10f), Gives(t));

        /// <summary>A flash in its middle as something goes through.</summary>
        public static float Hot(float t) => 0.8f * Bump(Arrives, 0.16f, t) + 0.4f * Bump(Swallowed + 0.03f, 0.12f, t);

        /// <summary>How much whoever looks at it is shaken, in metres.</summary>
        public static float Shake(float t) => 0.010f * (Bump(Swallowed + 0.05f, 0.16f, t) + 1.6f * Bump(Arrives, 0.16f, t) + 1.2f * Bump(Shut + 0.03f, 0.08f, t));

        /// <summary>The way its throat goes, for somebody who looks at it from there: mostly away from them.</summary>
        public static Vector3 Down(Vector3 eye)
        {
            Vector3 way = (Middle - eye).normalized * 0.86f + new Vector3(0f, 0f, 0.14f);
            return way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        }

        /// <summary>How far back from the slot they've gone.</summary>
        public static float Back(float t) => 0.62f * Q.Ease(Backs, Safe, t) + 0.12f * Q.Ease(Caught - 0.02f, Caught + 0.28f, t);

        /// <summary>The envelope between their hand and nowhere. at, turn: where it was in their hand. deep: how many metres down it is. size: they seem to shrink in there.</summary>
        public static void Taken(float t, Vector3 down, ref Vector3 at, ref Quaternion turn, out float size, out float deep)
        {
            float k = Mathf.Clamp01((t - LetGo) / (Swallowed - LetGo)), far = Mathf.Max(0f, k - 0.22f) / 0.78f, a = 9f * k * k, wide = 0.17f * Mathf.Sin(Mathf.Min(1f, k * 1.5f) * Mathf.PI) + 0.05f * k;
            deep = 5f * far * far;
            at = Vector3.Lerp(at, Middle + down * deep + wide * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), Q.Ease(0f, 0.4f, k));
            turn = Q.Euler(500f * k * k, 160f * k, 700f * k * k) * turn;
            size = Mathf.Lerp(1f, 0.55f, k);
        }

        /// <summary>The parcel, from a dot far down to the size of the hole, and into their arms. at, turn: where it will be there (the middle of its bottom).</summary>
        public static void Given(float t, Vector3 down, ref Vector3 at, ref Quaternion turn, out float size, out float deep)
        {
            Vector3 up = new Vector3(0f, Stance.Parcel.y / 2f, 0f), mid;
            float left = 1f - Mathf.Clamp01((t - Comes) / (Caught - Comes));
            deep = 0f; size = 1f;
            if (t < Arrives)
            {
                float k = Mathf.Clamp01((t - Comes) / (Arrives - Comes));
                deep = 6.5f * Mathf.Pow(1f - k, 1.7f);
                mid = Middle + down * deep + 0.10f * (1f - k) * new Vector3(Mathf.Cos(9f * k), Mathf.Sin(9f * k), 0f);
                size = 0.55f + 0.45f * k;
            }
            else
            {
                float k = Mathf.Clamp01((t - Arrives) / (Caught - Arrives));
                mid = Vector3.Lerp(Middle, at + turn * up, k) + new Vector3(0f, 0.30f * k * (1f - k), 0f);
            }
            turn = turn * Q.Euler(620f * Mathf.Pow(left, 1.2f), 260f * left, 330f * left);
            at = mid - turn * up * size;
        }

        /// <summary>How much of its light is on something that's so many metres down.</summary>
        public static Vector3 Glow(float t, float deep) => (Inner(t) + Outer(t)) * (0.5f * (1f - Mathf.Exp(-0.55f * deep)));
    }
}
