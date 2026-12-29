using UnityEngine;

namespace Rip.Sim
{
    public enum Place : byte { Canyon, Volcano }

    /// <summary>
    /// Where they fight: a bowl, worn smooth, with nothing in it. Its middle is shallow, and from the Foot on a bank curves up to the
    /// Edge, for the blades to ride round on and to come down from. Behind part of the edge there is a wall, and the rest is open.
    /// Art/Ripcord/places.py reads the numbers out of this very file, so that what is seen is what is there.
    /// </summary>
    public sealed class Ground
    {
        /// <summary>From the middle to the edge, and to where the bank begins.</summary>
        public const float Edge = 8.5f, Foot = 4.4f;
        const float Bowl = 0.012f, Bank = 0.082f;

        /// <summary>A round hill in the middle, so that the floor is a track around it: how high, and how far it reaches. 0: there is none.</summary>
        public readonly float Hill, Wide;
        /// <summary>Where the edge is open: the middle of each opening, in degrees round from +x, and half of how wide it is.</summary>
        public readonly Vector2[] Open;
        /// <summary>Where the second player stands to shout: a ledge on top of the cliff, so far from the middle. The first has the same on the other side.</summary>
        public readonly Vector3 Ledge;
        /// <summary>How high whatever is outside the open edges lies: a sea of lava, or nothing for a long way down.</summary>
        public readonly float Below;

        Ground(float hill, float wide, Vector2[] open, Vector3 ledge, float below) { Hill = hill; Wide = wide; Open = open; Ledge = ledge; Below = below; }

        public Vector3 Stand(int p) => new Vector3(p == 0 ? -Ledge.x : Ledge.x, Ledge.y, Ledge.z);

        static readonly Ground canyon = new Ground(0f, 1f, new[] { new Vector2(94f, 33f), new Vector2(269f, 47f) }, new Vector3(8.41f, 3.45f, 5.05f), -30f);
        static readonly Ground volcano = new Ground(0.42f, 3.4f, new[] { new Vector2(90f, 25f), new Vector2(-32f, 21f), new Vector2(212f, 21f), new Vector2(270f, 17f) }, new Vector3(8.23f, 3.70f, 4.75f), -1.3f);

        public static Ground Of(Place p) => p == Place.Canyon ? canyon : volcano;

        /// <summary>The floor, so far from the middle. No corners anywhere: it is as steep on one side of every spot as on the other.</summary>
        public float Height(float r)
        {
            float up = Mathf.Max(0f, r - Foot), in_ = Mathf.Max(0f, 1f - r * r / (Wide * Wide));
            return Bowl * r * r + Bank * up * up + Hill * in_ * in_;
        }

        public float Slope(float r) => 2f * Bowl * r + 2f * Bank * Mathf.Max(0f, r - Foot) - 4f * Hill * r / (Wide * Wide) * Mathf.Max(0f, 1f - r * r / (Wide * Wide));

        /// <summary>How far up the bank that is: 0 at its foot, 1 at the edge.</summary>
        public static float Up(float r) => Mathf.Clamp01((r - Foot) / (Edge - Foot));

        /// <summary>Whether something half this wide fits over the edge here.</summary>
        public bool Gap(Vector2 at, float half)
        {
            float turn = Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg, less = Mathf.Asin(Mathf.Clamp01(half / Edge)) * Mathf.Rad2Deg;
            foreach (var g in Open) if (Mathf.Abs(Mathf.DeltaAngle(turn, g.x)) < g.y - less) return true;
            return false;
        }
    }
}
