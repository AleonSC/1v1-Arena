using Den.Sim;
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

        // ---------------------------------------------------------------- over the network

        public const int Size = 37;

        public void Save(float[] d, int at)
        {
            d[at++] = Pos.x; d[at++] = Pos.y; d[at++] = Vel.x; d[at++] = Vel.y; d[at++] = (int)Now; d[at++] = T; d[at++] = Way.x; d[at++] = Way.y;
            d[at++] = Lean.x; d[at++] = Lean.y; d[at++] = LeanVel.x; d[at++] = LeanVel.y; d[at++] = Low;
            d[at++] = Yaw; d[at++] = Pitch; d[at++] = Shake.x; d[at++] = Shake.y; d[at++] = Trigger; d[at++] = (Queued ? 1 : 0) | (Sprung ? 2 : 0) | (Skidded ? 4 : 0);
            d[at++] = SinceShot; d[at++] = SinceDodge; d[at++] = SinceHit; d[at++] = Side; d[at++] = Bead;
            d[at++] = Stride; d[at++] = Flow.x; d[at++] = Flow.y;
            d[at++] = Held.Move.x; d[at++] = Held.Move.y; d[at++] = Held.Yaw; d[at++] = Held.Pitch; d[at++] = Held.Buttons;
            d[at++] = Asked; d[at++] = AskedWay.x; d[at++] = AskedWay.y; d[at++] = Wet; d[at] = Lids;
        }

        public void Load(float[] d, int at)
        {
            Pos = new Vector2(d[at++], d[at++]); Vel = new Vector2(d[at++], d[at++]); Now = (Dodge)Mathf.Clamp((int)d[at++], 0, (int)Dodge.Skid); T = d[at++]; Way = new Vector2(d[at++], d[at++]);
            Lean = new Vector2(d[at++], d[at++]); LeanVel = new Vector2(d[at++], d[at++]); Low = Mathf.Clamp01(d[at++]);
            Yaw = d[at++]; Pitch = d[at++]; Shake = new Vector2(d[at++], d[at++]); Trigger = d[at++]; int bits = (int)d[at++]; Queued = (bits & 1) != 0; Sprung = (bits & 2) != 0; Skidded = (bits & 4) != 0;
            SinceShot = d[at++]; SinceDodge = d[at++]; SinceHit = d[at++]; Side = d[at++]; Bead = d[at++];
            Stride = d[at++]; Flow = new Vector2(d[at++], d[at++]);
            var move = new Vector2(d[at++], d[at++]); float yaw = d[at++], pitch = d[at++];
            Held = Stick.From(move, yaw, pitch, (int)d[at++]);
            Asked = d[at++]; AskedWay = new Vector2(d[at++], d[at++]);
            Wet = d[at++]; Lids = Mathf.Clamp((int)d[at], 0, Rules.MostLids);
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

        public const int Size = 9;
        public void Save(float[] d, int at) { d[at] = (On ? 1 : 0) | (Told ? 2 : 0); d[at + 1] = Pos.x; d[at + 2] = Pos.y; d[at + 3] = Pos.z; d[at + 4] = Vel.x; d[at + 5] = Vel.y; d[at + 6] = Vel.z; d[at + 7] = Age; d[at + 8] = Near; }
        public void Load(float[] d, int at) { int bits = (int)d[at]; On = (bits & 1) != 0; Told = (bits & 2) != 0; Pos = new Vector3(d[at + 1], d[at + 2], d[at + 3]); Vel = new Vector3(d[at + 4], d[at + 5], d[at + 6]); Age = d[at + 7]; Near = d[at + 8]; }
    }
}
