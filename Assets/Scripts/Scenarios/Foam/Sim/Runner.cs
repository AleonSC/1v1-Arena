using Den.Sim;
using Foresight;
using UnityEngine;

namespace Foam.Sim
{
    /// <summary>What two hands ask for in one step. Everything goes by the way this player faces: y is towards the other one, x to their right.</summary>
    public struct Stick
    {
        /// <summary>Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Where they want the blaster to point, in degrees to the right and up.</summary>
        public float Yaw, Pitch;
        /// <summary>Held. Dodge throws them somewhere else, Lean keeps their feet where they are.</summary>
        public bool Fire, Dodge, Duck, Lean;

        public int Buttons => (Fire ? 1 : 0) | (Dodge ? 2 : 0) | (Duck ? 4 : 0) | (Lean ? 8 : 0);
        public static Stick From(Vector2 move, float yaw, float pitch, int buttons) => new Stick { Move = move, Yaw = yaw, Pitch = pitch, Fire = (buttons & 1) != 0, Dodge = (buttons & 2) != 0, Duck = (buttons & 4) != 0, Lean = (buttons & 8) != 0 };

        /// <summary>The buttons in there that count even if they were only pressed for a moment.</summary>
        public const int Taps = 7;

        /// <summary>All of it in one number for the line, or as much as matters. aims: whoever has the blaster points it, and doesn't walk.</summary>
        public int Pack(bool aims) => Buttons | (aims
            ? 1 << 4 | Mathf.RoundToInt(Mathf.Clamp(Yaw / Rules.WidestYaw, -1f, 1f) * 511f) + 511 << 5 | Mathf.RoundToInt(Mathf.Clamp(Pitch / Rules.Lowest, -1f, 1f) * 255f) + 255 << 15
            : Mathf.RoundToInt(Mathf.Clamp(Move.x, -1f, 1f) * 127f) + 127 << 5 | Mathf.RoundToInt(Mathf.Clamp(Move.y, -1f, 1f) * 127f) + 127 << 13);

        public static Stick Unpack(int bits) => (bits >> 4 & 1) != 0
            ? From(Vector2.zero, ((bits >> 5 & 1023) - 511) / 511f * Rules.WidestYaw, ((bits >> 15 & 511) - 255) / 255f * Rules.Lowest, bits)
            : From(new Vector2(((bits >> 5 & 255) - 127) / 127f, ((bits >> 13 & 255) - 127) / 127f), 0f, 0f, bits);

        public void Sync(Tape t)
        {
            int buttons = Buttons;
            t.Do(ref buttons); t.Do(ref Move); t.Do(ref Yaw); t.Do(ref Pitch);
            this = From(Move, Yaw, Pitch, buttons);
        }
    }

    /// <summary>One of the two.</summary>
    public sealed class Runner
    {
        public readonly int Who;
        /// <summary>Which way they face along the yard: player 1 up it, player 2 down.</summary>
        public float Face => Who == 0 ? 1f : -1f;

        /// <summary>On the lawn: across the yard, and along it.</summary>
        public Vector2 Pos, Vel;
        public Dodge Now;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Which way they went, their right being 1.</summary>
        public Vector2 Way;
        /// <summary>How far the body hangs over to the right (x) and, less than 0, backwards (y). It goes there while planted, and comes back up after that.</summary>
        public Vector2 Lean, LeanVel;
        /// <summary>How far down they are, 0 to 1.</summary>
        public float Low;
        /// <summary>The stick has to come back before the next hop.</summary>
        public bool Sprung;
        /// <summary>Seconds a dodge they have asked for is still good for, and which way they pushed.</summary>
        public float Asked;
        public Vector2 AskedWay;
        /// <summary>The last dodge was a slide to one side.</summary>
        public bool Skidded;

        /// <summary>Where the blaster points, which is a little behind the hands.</summary>
        public float Yaw, Pitch;
        /// <summary>How far the last darts have knocked it off that.</summary>
        public Vector2 Shake;
        /// <summary>Counts down from the click to the dart. 0: nobody has clicked.</summary>
        public float Trigger;
        /// <summary>One more click, for as soon as it can.</summary>
        public bool Queued;
        /// <summary>Counts up since each of these.</summary>
        public float SinceShot = 9f, SinceDodge = 9f, SinceHit = 9f;
        /// <summary>From which side the last one came: 1 is their right.</summary>
        public float Side;
        /// <summary>0 to 1: how long the blaster has pointed at the other one.</summary>
        public float Bead;

        /// <summary>How long their mat is still wet, and how many hits a trash can lid will still take for them.</summary>
        public float Wet;
        public int Lids;

        /// <summary>Legs: how far through a stride, and how fast they go, their own way round.</summary>
        public float Stride;
        public Vector2 Flow;
        public Stick Held;

        public Runner(int who) { Who = who; Stride = who * 0.4f; Pos = Home; }

        /// <summary>The middle of their mat.</summary>
        public Vector2 Home => new Vector2(0f, -Rules.Mark * Face);
        /// <summary>Off their feet, or sliding along the ground.</summary>
        public bool Dodging => Now != Dodge.None && Now != Dodge.Plant;
        public bool Leaning => Now == Dodge.Plant && Lean.sqrMagnitude > 0.1f;
        public Vector3 Root => new Vector3(Pos.x, 0f, Pos.y);
        public Quaternion Turn => Who == 0 ? Quaternion.identity : new Quaternion(0f, 1f, 0f, 0f);
        /// <summary>From their own way round to the yard's, and back: it is the same sum.</summary>
        public Vector2 Mine(Vector2 v) => v * Face;

        /// <summary>Whether there is enough of the mat left for a dive to their right (above 0) or left.</summary>
        public bool Room(float side, float most = Rules.DiveRoom) => Rules.HalfWide - Mine(Pos - Home).x * Mathf.Sign(side) >= most;

        /// <summary>How long a dodge takes, and how far it goes.</summary>
        public static float Far(Dodge d) => d == Dodge.Dive ? Rules.DiveFar : d == Dodge.Slide ? Rules.SlideFar : d == Dodge.Flip ? Rules.FlipFar : d == Dodge.Skid ? Rules.SkidFar : 0f;
        public static float Lasts(Dodge d) => d == Dodge.Dive ? Rules.DiveFor : d == Dodge.Slide ? Rules.SlideFor : d == Dodge.Flip ? Rules.FlipFor : d == Dodge.Hop ? Rules.HopFor : d == Dodge.Skid ? Rules.SkidFor : 0f;

        /// <summary>Strides a second at that speed, a run being 1. Standing still it's only the weight that goes from one foot to the other.</summary>
        public static float Strides(float flow) => flow < 0.2f ? Mathf.Lerp(0.28f, 1.6f, flow * 5f) : Mathf.Lerp(1.6f, 1.95f, (flow - 0.2f) * 1.25f);
        /// <summary>How far that takes a foot to the front and to the back, if it is to stay where it is on the ground.</summary>
        public static float Reach(float flow) => flow * Rules.Run / (4f * Strides(flow));

        public void Sync(Tape t)
        {
            int now = (int)Now;
            t.Do(ref Pos); t.Do(ref now); t.Do(ref T); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref SinceShot); t.Do(ref SinceDodge); t.Do(ref SinceHit); t.Do(ref Stride); t.Do(ref Lids);
            Now = (Dodge)Mathf.Clamp(now, 0, (int)Dodge.Skid);
            t.Open();
            t.Rare(ref Vel); t.Rare(ref Way); t.Rare(ref Lean); t.Rare(ref LeanVel); t.Rare(ref Low); t.Rare(ref Shake); t.Rare(ref Trigger); t.Rare(ref Side); t.Rare(ref Bead); t.Rare(ref Flow); t.Rare(ref Wet);
            t.Rare(ref Queued); t.Rare(ref Sprung); t.Rare(ref Skidded);
            t.Close();
            t.Open(); t.Rare(ref Asked); t.Rare(ref AskedWay); t.Close();
            Held.Sync(t);
        }
    }

    /// <summary>A foam dart in the air.</summary>
    public struct Dart
    {
        public bool On;
        public Vector3 Pos, Vel;
        /// <summary>Since it was shot.</summary>
        public float Age;
        /// <summary>The nearest it has come to them, and that has been said.</summary>
        public float Near;
        public bool Told;

        /// <summary>On a machine that isn't the host's: it has got where only the host can say what comes of it, and stays there until then.</summary>
        public bool Waits;

        public void Sync(Tape t)
        {
            if (!On) this = default;
            t.Open();
            t.Rare(ref On); t.Rare(ref Told); t.Rare(ref Pos.x); t.Rare(ref Pos.y); t.Rare(ref Pos.z); t.Rare(ref Vel.x); t.Rare(ref Vel.y); t.Rare(ref Vel.z); t.Rare(ref Age); t.Rare(ref Near);
            t.Close();
            Waits = false;
        }
    }
}
