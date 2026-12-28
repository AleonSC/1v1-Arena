using UnityEngine;
using Tape = Hockey.Sim.Tape;

namespace Bmx.Sim
{
    /// <summary>What a player's hands want. All of it is held; the game sees for itself what was pressed or let go.</summary>
    public struct Stick
    {
        public const int Jump = 1, Bars = 2, Whip = 4, Super = 8, Pedal = 16, Hop = 32, All = 63;
        /// <summary>x = right, y = up. Each -1 to 1.</summary>
        public Vector2 Move;
        public int Buttons;
        public bool Has(int b) => (Buttons & b) != 0;
    }

    public enum State { Ride, Air, Grind, Down }
    public enum Trick { None, Bars, Whip, Super }

    /// <summary>What counts as another trick: a combo is worth as many times its points as there are different ones in it.</summary>
    public enum Kind { None, Spin180, Spin360, Spin540, Spin720, Spin900, Backflip, Frontflip, DoubleFlip, Bars, Whip, Super, Grind, Rainbow, Air, Count }

    /// <summary>One player and their bike. Plain numbers, so that all of it can be sent.</summary>
    public struct Rider
    {
        public State State;
        public Vector3 Pos, Vel; // where the wheels are
        public float Yaw, Speed; // which way it rolls, and how fast
        public Stick Held;

        public float Crouch, Pop, PopLeft; // 0 to 1: how far down for a jump, how much of one it became, and how long that waits for a lip
        public float Swing; // for looks: how far round the bike still has to come after it landed backwards

        // In the air
        public float AirTime, AirLong; // so far, and all in all if nothing gets in the way
        public Vector3 FromAhead, FromUp, ToAhead, ToUp; // how the bike stood at the lip, and how the ground wants it
        public bool Wall, Free, Bunny; // off the wall: it comes back down where it went up. Free: up and down were let go since, so they flip. Bunny: that was a bunny hop
        public float Round; // which way it comes round up there
        public float Spin, SpinV, Flip, FlipV;
        public Trick Trick;
        public float TrickAt, Stretch; // how long that has been going on, and how far out a superman is
        public Spot From;
        public int Next; // a trick that was asked for and hasn't begun yet
        public float NextFor; // since when
        public int Whips, Barspins; // done since the last time the wheels touched anything
        public float Supers; // seconds stretched out

        // On a rail
        public int Rail;
        public float RailAt, RailWay, RailTime, NoRail;

        // Points
        public int Score, Best, Times;
        public float Pot, LinkLeft;
        public int Kinds, OldA, OldB; // a bit for each kind in this combo; the last eight tricks, five bits each
        public bool Linking;

        // On the floor
        public float DownFor, Safe;
        public int Falls;

        /// <summary>What the combo would bring now.</summary>
        public int Worth => Mathf.RoundToInt(Pot) * Mathf.Max(1, Times);
        public bool Combo => Pot > 0f;

        /// <summary>How the bike stands: ahead and up, before what the player does to it.</summary>
        public void Stand(out Vector3 ahead, out Vector3 up)
        {
            if (State == State.Air)
            {
                float t = AirLong > 0f ? Mathf.Clamp01(AirTime / AirLong) : 1f, s = Mathf.SmoothStep(0f, 1f, t);
                up = Vector3.Slerp(FromUp, ToUp, s);
                if (Wall)
                {
                    // Round on its own wheels, always facing the wall with them, like a real one
                    ahead = Quaternion.AngleAxis(180f * s * Round, FromUp) * FromAhead;
                    ahead = Vector3.Lerp(ahead, ToAhead, Mathf.Clamp01(t * 3f - 2f));
                }
                else ahead = Vector3.Slerp(FromAhead, ToAhead, s);
                ahead = (ahead - up * Vector3.Dot(ahead, up)).normalized;
                return;
            }
            if (State == State.Grind)
            {
                Park.Rails[Rail].At(RailAt, out ahead);
                ahead *= RailWay;
                up = (Vector3.up - ahead * ahead.y).normalized;
                return;
            }
            up = Park.Normal(Pos.x, Pos.z);
            ahead = Game.Along(Yaw, up);
        }

        /// <summary>The bike as it is seen, flips and all.</summary>
        public Quaternion Turned()
        {
            Stand(out var ahead, out var up);
            var q = Quaternion.LookRotation(ahead, up);
            return State == State.Air ? q * Quaternion.AngleAxis(Spin, Vector3.up) * Quaternion.AngleAxis(-Flip, Vector3.right) : q * Quaternion.AngleAxis(Swing, Vector3.up);
        }

        static void Do(Tape t, ref Vector3 v) { t.Do(ref v.x); t.Do(ref v.y); t.Do(ref v.z); }

        public void Sync(Tape t)
        {
            t.Do(ref State); Do(t, ref Pos); Do(t, ref Vel); t.Do(ref Yaw); t.Do(ref Speed); t.Do(ref Held.Move); t.Do(ref Held.Buttons);
            t.Do(ref Crouch); t.Do(ref Pop); t.Do(ref PopLeft); t.Do(ref Swing);
            t.Do(ref AirTime); t.Do(ref AirLong); Do(t, ref FromAhead); Do(t, ref FromUp); Do(t, ref ToAhead); Do(t, ref ToUp); t.Do(ref Wall); t.Do(ref Free); t.Do(ref Bunny); t.Do(ref Round);
            t.Do(ref Spin); t.Do(ref SpinV); t.Do(ref Flip); t.Do(ref FlipV); t.Do(ref Trick); t.Do(ref TrickAt); t.Do(ref Stretch); t.Do(ref From); t.Do(ref Next); t.Do(ref NextFor); t.Do(ref Whips); t.Do(ref Barspins); t.Do(ref Supers);
            t.Do(ref Rail); t.Do(ref RailAt); t.Do(ref RailWay); t.Do(ref RailTime); t.Do(ref NoRail);
            t.Do(ref Score); t.Do(ref Best); t.Do(ref Times); t.Do(ref Pot); t.Do(ref LinkLeft); t.Do(ref Kinds); t.Do(ref OldA); t.Do(ref OldB); t.Do(ref Linking);
            t.Do(ref DownFor); t.Do(ref Safe); t.Do(ref Falls);
        }
    }

    public enum Happening { Hop, Launch, Land, Sloppy, Trick, Bank, Crash, Grind, Off, Knock, Hot, Bars, Whip, Super, Bounce, Time }

    /// <summary>Something that just happened, for eyes and ears. What: points, or which one. Kind: of a trick.</summary>
    public struct Moment
    {
        public Happening What;
        public int Who, Much, Turns, Flips;
        public Kind Kind;
        public Vector3 At;
        public bool Gold;
    }
}
