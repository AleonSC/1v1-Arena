using System.Collections.Generic;
using UnityEngine;

namespace Ships.Sim
{
    /// <summary>A hole in the side: where along and up the ship, which side (-1 port, 1 starboard, 0 the stern), and how big (1 is one ball).</summary>
    public struct Hole { public float Z, Y, Side, X, Size, Flow; }

    public sealed class Gun
    {
        /// <summary>1: ready to fire. Swing: degrees from straight out, clockwise. Up: degrees over the horizon. Kick: 1 as it fires, then down to 0.</summary>
        public float Load = 1f, Swing, Up = 4f, Kick;
        public bool Ready => Load >= 1f;
    }

    /// <summary>A ship and the one sailor on it.</summary>
    public sealed class Ship
    {
        // ---- the ship
        public Vector2 At, Push;
        public float Yaw, Speed, Spin, Heel;
        /// <summary>The wheel stays where it's left: -1 hard to port, 1 hard to starboard. Sail: how much is set, 0 to 1.</summary>
        public float Rudder, Sail = 0.5f, SailWant = 0.5f;
        /// <summary>1 and it goes down.</summary>
        public float Flood;
        /// <summary>Seconds since it went down. 0: still afloat.</summary>
        public float Sinking;
        public readonly Hole[] Holes = new Hole[Rules.MostHoles];
        public int HoleCount;
        public readonly Vector2[] Rips = new Vector2[Rules.MostRips];
        public int RipCount;
        public readonly Gun[] Guns = { new Gun(), new Gun(), new Gun(), new Gun() };

        // ---- the sailor
        public Post Post = Post.Wheel;
        /// <summary>Bound: where they are running to by themselves, or Deck. Last: what they held last, which is where they go back to from the deck.</summary>
        public Post Bound = Post.Deck, Last = Post.Wheel;
        /// <summary>On deck: x across, y along. Look: yaw from the bow, pitch from the horizon.</summary>
        public Vector2 Spot = Hull.WheelStand, Going;
        public float LookYaw, LookPitch;
        /// <summary>How full the bucket is. Toss: seconds left of throwing it out. Floored: seconds left on their back.</summary>
        public float Dip, Toss, Floored, Stride;

        // ---- for the rules only
        internal float Detent, RamWait;
        /// <summary>Heaved: what they clicked for that the gun hasn't been loaded with yet. Rest: seconds until a click shoots again.</summary>
        internal float Heaved, Rest;
        internal bool FireWas, UseWas, SwapWas, Turning;
        internal readonly List<Vector2> Route = new List<Vector2>();

        /// <summary>Whether the swap button takes them to the guns now, rather than to the wheel.</summary>
        public bool GunsNext
        {
            get
            {
                var now = Bound != Post.Deck ? Bound : Post;
                return now == Post.Deck ? Hull.IsGun(Last) : now == Post.Wheel;
            }
        }

        public Gun Manned => Hull.IsGun(Post) ? Guns[Post - Post.PortAft] : null;
        public Vector2 Ahead => Geo.Heading(Yaw);
        public Vector2 Going2 => Ahead * Speed + Push;
        public bool Afloat => Sinking <= 0f;
        /// <summary>How deep the water is where the sailor stands.</summary>
        public float Wading => Mathf.Max(0f, Flood * Hull.FullDepth - Hull.Floor(Spot));

        /// <summary>How it lies in the waves right now. The rules and the picture both go by this.</summary>
        public Berth Lie(float time, float swell)
        {
            Vector2 a = Ahead, r = new Vector2(a.y, -a.x);
            float bow = Sea.Height(At + a * 5.4f, time, swell), stern = Sea.Height(At - a * 5.4f, time, swell);
            float right = Sea.Height(At + r * 2.4f, time, swell), left = Sea.Height(At - r * 2.4f, time, swell);
            float high = (bow + stern) * 0.3f + (right + left) * 0.2f - Flood * Rules.Sinkage;
            float pitch = Mathf.Atan2(bow - stern, 10.8f) * Mathf.Rad2Deg * 0.75f + Speed * 0.14f;
            float roll = -Mathf.Atan2(right - left, 4.8f) * Mathf.Rad2Deg * 0.45f + Heel + List * 5f * Mathf.Clamp01(Flood * 1.6f);
            // Water runs about in the hold, and a full ship wallows.
            roll += Mathf.Sin(time * 0.9f + At.x * 0.05f) * 2.2f * Flood;
            if (Sinking > 0f)
            {
                float s = Sinking, slow = Mathf.SmoothStep(0f, 1f, s / 3.4f);
                high -= 0.25f * s + 0.16f * s * s;
                pitch += 34f * slow;
                roll += (List >= 0f ? 1f : -1f) * 20f * slow;
            }
            return Berth.Of(new Vector3(At.x, high, At.y), Yaw, pitch, roll);
        }

        /// <summary>Which side most of the water comes in at: -1 to 1.</summary>
        public float List
        {
            get
            {
                float s = 0f, all = 0.6f;
                for (int i = 0; i < HoleCount; i++) { s += Holes[i].Side * Holes[i].Size; all += Holes[i].Size; }
                return s / all;
            }
        }

        public Vector3 Eye => new Vector3(Spot.x, Hull.Floor(Spot) + Rules.Eye, Spot.y);
    }

    public sealed class Ball
    {
        public Vector3 At, Going;
        public int Who;
        public bool Flying;
        /// <summary>Counts shots, so that the picture can tell a new one from the last.</summary>
        public int Number;
    }
}
