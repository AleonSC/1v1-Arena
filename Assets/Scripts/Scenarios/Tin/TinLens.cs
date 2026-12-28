using UnityEngine;

namespace Tin
{
    /// <summary>What the camcorder sees: from where, which way, and how wide / high its picture is.</summary>
    public struct Seen { public Vector3 Eye; public Quaternion Turn; public float Wide; }

    /// <summary>
    /// The sums of a lens that sees too much. Unity's camera draws an ordinary picture with a far too large field of view, and TinPage.shader bends that:
    /// a spot so many degrees from the middle ends up so many steps from it, whichever way. This is the same the other way round, for the HUD.
    /// </summary>
    public static class TinLens
    {
        /// <summary>Radians to half a height of the picture, on a normal screen.</summary>
        const float Normal = 0.607f;

        /// <summary>A very wide screen sees no more in its corners than this, or there'd be nothing left of them.</summary>
        public static float Per(float wide) => Mathf.Min(Normal, 1.26f / Mathf.Sqrt(1f + wide * wide));
        /// <summary>Half the height of the picture that takes, one step in front of the camera.</summary>
        public static float Half(float wide) => Half(wide, Per(wide));
        public static float Half(float wide, float per) { float corner = Mathf.Sqrt(1f + wide * wide); return Mathf.Tan(per * corner) / corner; }

        /// <summary>The same for the small ones that the two of them hold: those see a bit more, up and down.</summary>
        public const float HeldPer = 0.70f, HeldWide = 4f / 3f;

        /// <summary>Where that is in the picture, 0 to 1 from the lower left; beyond that if it isn't in it. False if it's behind.</summary>
        public static bool Place(in Seen s, Vector3 world, out Vector2 at)
        {
            var p = Quaternion.Inverse(s.Turn) * (world - s.Eye);
            var flat = new Vector2(p.x, p.y);
            float off = flat.magnitude, angle = Mathf.Atan2(off, p.z), r = angle / Per(s.Wide);
            var q = off > 1e-5f ? flat / off * r : Vector2.zero;
            at = new Vector2(q.x / s.Wide * 0.5f + 0.5f, q.y * 0.5f + 0.5f);
            return angle < 1.5f;
        }

        /// <summary>Where on the screen somebody's small picture is, under their kicks: its middle, from that of the screen, and half its size, all in half heights.</summary>
        public static Vector4 Inset(float wide, int who)
        {
            float half = 180f / 540f * Mathf.Min(1f, wide / 1.6f), high = half / HeldWide;
            return new Vector4((who == 0 ? -1f : 1f) * (wide - TinHud.Side / 540f - half), 1f - 222f / 540f - high, half, high);
        }
    }
}
