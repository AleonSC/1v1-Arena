using Foresight;
using UnityEngine;

namespace Mart.Sim
{
    /// <summary>What a player holds down. Steer: 1 = right.</summary>
    public struct Pad
    {
        public float Steer, Gas, Brake;
        public bool Ride, Grab;

        /// <summary>All of it in one number, for the line.</summary>
        public int Pack() =>
            Mathf.RoundToInt(Mathf.Clamp(Steer, -1f, 1f) * 127f) + 127 | Mathf.RoundToInt(Mathf.Clamp01(Gas) * 31f) << 8 | Mathf.RoundToInt(Mathf.Clamp01(Brake) * 31f) << 13
            | (Ride ? 1 << 18 : 0) | (Grab ? Taps : 0);
        /// <summary>The hand in there.</summary>
        public const int Taps = 1 << 19;

        public static Pad Unpack(int bits) => new Pad
        {
            Steer = Mathf.Clamp(((bits & 255) - 127) / 127f, -1f, 1f), Gas = (bits >> 8 & 31) / 31f, Brake = (bits >> 13 & 31) / 31f,
            Ride = (bits >> 18 & 1) != 0, Grab = (bits & Taps) != 0,
        };

        public void Sync(Tape t)
        {
            t.Do(ref Steer); t.Do(ref Gas); t.Do(ref Brake);
            t.Open(); t.Rare(ref Ride); t.Rare(ref Grab); t.Close();
        }
    }

    /// <summary>Somebody and their cart. They move as one: three circles in a row, which turn round the handle.</summary>
    public sealed class Shopper
    {
        /// <summary>Where the handle is, and how fast it goes. x: to the right, y: away from the street.</summary>
        public Vector2 At, Vel;
        /// <summary>Degrees, clockwise from above. 0 looks away from the street.</summary>
        public float Yaw, Spin;
        /// <summary>1: rested.</summary>
        public float Breath = 1f;
        public bool Riding;
        /// <summary>Seconds they still can't do anything, and seconds nothing more falls out of their cart.</summary>
        public float Silly, Safe;
        /// <summary>Metres walked, for the feet.</summary>
        public float Stride;

        public int[] List = new int[Rules.Items];
        public readonly bool[] Has = new bool[Rules.Items];
        /// <summary>What's on its way into the cart: which line of the list, from where, for how long already. -1: nothing.</summary>
        public int Hand = -1;
        public Vector3 HandFrom;
        public float HandFor;

        /// <summary>The line of the list that could be taken right now, or -1. NearLoose: which of the things on the floor it is, or -1 for the shelf.</summary>
        public int Near = -1, NearLoose = -1;

        /// <summary>The lane their cart is in, or -1, and how much of what's in it has been scanned.</summary>
        public int Lane = -1, Scanned;
        public float ScanFor;

        public const int Circles = 3;
        static readonly float[] ahead = { Rules.ShopperAt, Rules.BackAt, Rules.FrontAt }, wide = { Rules.ShopperWide, Rules.BackWide, Rules.FrontWide };
        /// <summary>How hard they are to turn: metres, squared.</summary>
        const float Swing = 0.3f;

        public Vector2 Forward => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public Vector2 Right => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), -Mathf.Sin(Yaw * Mathf.Deg2Rad));
        public Vector2 Circle(int i) => At + Forward * ahead[i];
        public static float WideOf(int i) => wide[i];
        public Vector2 Cart => At + Forward * Rules.CartAt;
        public Vector2 Body => At + Forward * Rules.ShopperAt;
        public float Speed => Vector2.Dot(Vel, Forward);

        public int Count { get { int n = 0; foreach (bool has in Has) if (has) n++; return n; } }
        public bool Full => Count == Has.Length;

        /// <summary>How fast the spot this far ahead of the handle goes.</summary>
        public Vector2 VelAt(float far) => Vel + Right * (Spin * Mathf.Deg2Rad * far);
        public Vector2 VelOf(int circle) => VelAt(ahead[circle]);

        /// <summary>How much a push along n at a circle turns them.</summary>
        float Lever(int circle, Vector2 n) => ahead[circle] * Vector2.Dot(Right, n);
        /// <summary>How easily they give way there.</summary>
        public float Give(int circle, Vector2 n) { float l = Lever(circle, n); return 1f + l * l / Swing; }
        /// <summary>Out of the way, by this much.</summary>
        public void Shift(int circle, Vector2 n, float by) { float l = Lever(circle, n); At += n * by; Yaw += l / Swing * by * Mathf.Rad2Deg; }
        /// <summary>A knock.</summary>
        public void Knock(int circle, Vector2 n, float by) { float l = Lever(circle, n); Vel += n * by; Spin += l / Swing * by * Mathf.Rad2Deg; }

        /// <summary>All but the list: that's the same all along.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Vel); t.Do(ref Yaw); t.Do(ref Spin); t.Do(ref Breath); t.Do(ref Stride);
            t.Open();
            t.Rare(ref Riding); t.Rare(ref Silly); t.Rare(ref Safe); t.Rare(ref HandFor); t.Rare(ref HandFrom.x); t.Rare(ref HandFrom.y); t.Rare(ref HandFrom.z); t.Rare(ref ScanFor);
            t.Close();
            t.Do(Has);
            // Five bits each: -1 is sent as 0.
            int which = Hand + 1 | Near + 1 << 5 | NearLoose + 1 << 10 | Lane + 1 << 15 | Scanned << 18;
            t.Do(ref which);
            Hand = (which & 31) - 1; Near = (which >> 5 & 31) - 1; NearLoose = (which >> 10 & 31) - 1; Lane = (which >> 15 & 7) - 1; Scanned = which >> 18;
        }

        static float Toward(float v, float to, float by) => Mathf.MoveTowards(v, to, by);

        /// <summary>One step of pushing, steering and riding. Nothing is in the way yet: see MartSim.</summary>
        public void Move(in Pad pad, float dt)
        {
            Silly = Mathf.Max(0f, Silly - dt);
            Safe = Mathf.Max(0f, Safe - dt);
            bool can = Silly <= 0f;
            float gas = can ? Mathf.Clamp01(pad.Gas) : 0f, brake = can ? Mathf.Clamp01(pad.Brake) : 0f, steer = can ? Mathf.Clamp(pad.Steer, -1f, 1f) : 0f;
            Vector2 f = Forward, r = Right;
            float along = Vector2.Dot(Vel, f), across = Vector2.Dot(Vel, r);

            bool wants = can && pad.Ride && brake < 0.5f;
            if (Riding) Riding = wants && Breath > 0f && along > 0.6f;
            else Riding = wants && Breath > Rules.Breath && along > Rules.RideFrom;
            Breath = Mathf.Clamp01(Breath + (Riding ? -Rules.Tiring : pad.Ride && can ? 0f : Rules.Resting) * dt); // out of breath: let go first

            if (!can) along = Toward(along, 0f, Rules.Roll * 0.5f * dt);
            else if (Riding) along = Toward(along, Rules.Ride, Rules.RideAccel * dt);
            else
            {
                float want = gas * Rules.Push - brake * (along > 0.3f ? 0f : Rules.Back) * (gas > 0f ? 0f : 1f);
                float rate = brake > 0f && along > 0f ? Rules.Brake : gas > 0f && along < Rules.Push ? Rules.Accel : Rules.Roll;
                along = Toward(along, want, rate * dt);
            }
            across *= Mathf.Exp(-(Riding ? Rules.RideGrip : can ? Rules.Grip : 1.5f) * dt);

            float quick = Mathf.Clamp01(Mathf.Abs(along) / Rules.Push), turn = Riding ? Rules.RideTurn : Mathf.Lerp(Rules.TurnStill, Rules.Turn, quick);
            if (!Riding && along > Rules.Push) turn = Mathf.Lerp(Rules.Turn, Rules.RideTurn, (along - Rules.Push) / (Rules.Ride - Rules.Push));
            Spin = can ? Mathf.Lerp(Spin, steer * turn, 1f - Mathf.Exp(-Rules.TurnQuick * dt)) : Spin * Mathf.Exp(-2.5f * dt);
            Vel = f * along + r * across;
            Yaw = Mathf.Repeat(Yaw + Spin * dt + 180f, 360f) - 180f;
            At += Vel * dt;
            if (!Riding) Stride += along * dt;
        }
    }
}
