using UnityEngine;

namespace Neon.Sim
{
    /// <summary>What somebody is up to.</summary>
    public enum Act { Stand, Plant, Dive, Slide, Flip, Hop, Down, Out }

    /// <summary>What two hands ask for in one step. Everything goes by the way this player faces: y is towards the rival, x to their right.</summary>
    public struct Stick
    {
        /// <summary>Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Where the throw goes, in degrees: 0, 0 is straight ahead, then to the right and up.</summary>
        public float Yaw, Pitch;
        /// <summary>Held.</summary>
        public bool Throw, Dodge;

        public int Buttons => (Throw ? 1 : 0) | (Dodge ? 2 : 0);
        public static Stick From(Vector2 move, float yaw, float pitch, int buttons) => new Stick { Move = move, Yaw = yaw, Pitch = pitch, Throw = (buttons & 1) != 0, Dodge = (buttons & 2) != 0 };
    }

    /// <summary>One of the two.</summary>
    public sealed class Runner
    {
        public readonly int Who;
        /// <summary>Which way they face along the court: player 1 up it, player 2 down.</summary>
        public float Face => Who == 0 ? 1f : -1f;

        /// <summary>On the floor: across the court, and along it.</summary>
        public Vector2 Pos, Vel;
        public Act Act;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Which way they dive (their right is 1), or how a hit threw them.</summary>
        public Vector2 Way;

        /// <summary>Planted: how far the body hangs over to the right (x) and, less than 0, backwards (y).</summary>
        public Vector2 Lean, LeanVel;
        /// <summary>How much of the balance is used up, 0 to 1. Once it is all gone, they have to come up first.</summary>
        public float Strain;
        public bool Wobbly;
        /// <summary>The stick has to come back before the next hop.</summary>
        public bool Sprung;

        public float Yaw, Pitch;
        /// <summary>The ball they hold, or -1.</summary>
        public int Ball = -1;
        /// <summary>How far a throw is wound up, 0 to 1, and how far the arm is back.</summary>
        public float Charge, Arm;
        public bool Winding;
        /// <summary>Counts down while the arm swings, after which the ball is gone. 0: it isn't swinging.</summary>
        public float Swing;
        public float Hot;

        /// <summary>Counts up since each of these.</summary>
        public float SincePress = 9f, SinceThrow = 9f, SinceCatch = 9f, SinceDodge = 9f, SinceHit = 9f;
        /// <summary>This press can still catch something.</summary>
        public bool Ready;
        /// <summary>Until the hands are ready again.</summary>
        public float Rest;
        /// <summary>Where the ball was when they got hold of it.</summary>
        public Vector3 Grab;

        public int Lights = Rules.Lights;
        /// <summary>Can't be hit for so long.</summary>
        public float Safe;

        /// <summary>Legs: how far through a stride, and how fast they go, their own way round.</summary>
        public float Stride;
        public Vector2 Flow;
        public Stick Held;

        int closeBall = -1, closeTick = -999;
        /// <summary>Only once for every time a ball goes past.</summary>
        internal bool SinceClose(int ball, int tick)
        {
            bool fresh = ball != closeBall || tick - closeTick > 30;
            closeBall = ball; closeTick = tick;
            return fresh;
        }

        public Runner(int who) { Who = who; }

        public bool Dodging => Act == Act.Dive || Act == Act.Slide || Act == Act.Flip || Act == Act.Hop;
        public bool Leaning => Act == Act.Plant && Lean.sqrMagnitude > 0.1f;
        public bool Standing => Act != Act.Down && Act != Act.Out;
        public Vector3 Root => new Vector3(Pos.x, 0f, Pos.y);
        public Quaternion Turn => Who == 0 ? Quaternion.identity : new Quaternion(0f, 1f, 0f, 0f);
        /// <summary>From their own way round to the court's, and back: it is the same sum.</summary>
        public Vector2 Mine(Vector2 v) => v * Face;

        /// <summary>How long a dodge takes.</summary>
        public static float Lasts(Act a) => a == Act.Dive ? Rules.DiveFor : a == Act.Slide ? Rules.SlideFor : a == Act.Flip ? Rules.FlipFor : a == Act.Hop ? Rules.HopFor : 0f;

        /// <summary>Which way a throw goes.</summary>
        public Vector3 Aim => Court.Way(Who, Yaw, Pitch);

        // ---------------------------------------------------------------- over the network

        public const int Size = 41;

        public void Save(float[] d, int at)
        {
            d[at++] = Pos.x; d[at++] = Pos.y; d[at++] = Vel.x; d[at++] = Vel.y; d[at++] = (int)Act; d[at++] = T; d[at++] = Way.x; d[at++] = Way.y;
            d[at++] = Lean.x; d[at++] = Lean.y; d[at++] = LeanVel.x; d[at++] = LeanVel.y; d[at++] = Strain; d[at++] = Yaw; d[at++] = Pitch; d[at++] = Ball;
            d[at++] = Charge; d[at++] = Arm; d[at++] = (Winding ? 1 : 0) | (Ready ? 2 : 0) | (Wobbly ? 4 : 0) | (Sprung ? 8 : 0); d[at++] = Swing; d[at++] = Hot;
            d[at++] = SincePress; d[at++] = SinceThrow; d[at++] = SinceCatch; d[at++] = SinceDodge; d[at++] = SinceHit; d[at++] = Rest;
            d[at++] = Grab.x; d[at++] = Grab.y; d[at++] = Grab.z; d[at++] = Lights; d[at++] = Safe; d[at++] = Stride; d[at++] = Flow.x; d[at++] = Flow.y;
            d[at++] = Held.Move.x; d[at++] = Held.Move.y; d[at++] = Held.Yaw; d[at++] = Held.Pitch; d[at++] = Held.Buttons; d[at] = 0f;
        }

        public void Load(float[] d, int at)
        {
            Pos = new Vector2(d[at++], d[at++]); Vel = new Vector2(d[at++], d[at++]); Act = (Act)Mathf.Clamp((int)d[at++], 0, (int)Act.Out); T = d[at++]; Way = new Vector2(d[at++], d[at++]);
            Lean = new Vector2(d[at++], d[at++]); LeanVel = new Vector2(d[at++], d[at++]); Strain = d[at++]; Yaw = d[at++]; Pitch = d[at++]; Ball = Mathf.Clamp((int)d[at++], -1, Rules.MostBalls - 1);
            Charge = d[at++]; Arm = d[at++]; int bits = (int)d[at++]; Winding = (bits & 1) != 0; Ready = (bits & 2) != 0; Wobbly = (bits & 4) != 0; Sprung = (bits & 8) != 0; Swing = d[at++]; Hot = d[at++];
            SincePress = d[at++]; SinceThrow = d[at++]; SinceCatch = d[at++]; SinceDodge = d[at++]; SinceHit = d[at++]; Rest = d[at++];
            Grab = new Vector3(d[at++], d[at++], d[at++]); Lights = Mathf.Clamp((int)d[at++], 0, Rules.Lights); Safe = d[at++]; Stride = d[at++]; Flow = new Vector2(d[at++], d[at++]);
            var move = new Vector2(d[at++], d[at++]); float yaw = d[at++], pitch = d[at++];
            Held = Stick.From(move, yaw, pitch, (int)d[at]);
        }
    }

    /// <summary>What a ball is doing: lying or rolling about, in somebody's hand, flying and dangerous, or nowhere for a moment.</summary>
    public enum Is { Loose, Held, Live, Away }

    public struct Ball
    {
        public Is State;
        public Vector3 Pos, Vel;
        /// <summary>Who holds it, or threw it last. -1: nobody yet.</summary>
        public int Who;
        /// <summary>How many more walls it takes, and how many it has hit.</summary>
        public int Left, Hits;
        /// <summary>How long the same side has had it (or until it's back, if it is away).</summary>
        public float Stay;
        /// <summary>Whose half it is in.</summary>
        public int Side;
        /// <summary>Since it was thrown.</summary>
        public float Age;
        /// <summary>How hard it was thrown, 0 to 1.</summary>
        public float Power;

        public const int Size = 14;
        public void Save(float[] d, int at)
        {
            d[at] = (int)State; d[at + 1] = Pos.x; d[at + 2] = Pos.y; d[at + 3] = Pos.z; d[at + 4] = Vel.x; d[at + 5] = Vel.y; d[at + 6] = Vel.z;
            d[at + 7] = Who; d[at + 8] = Left; d[at + 9] = Hits; d[at + 10] = Stay; d[at + 11] = Side; d[at + 12] = Age; d[at + 13] = Power;
        }
        public void Load(float[] d, int at)
        {
            State = (Is)Mathf.Clamp((int)d[at], 0, 3); Pos = new Vector3(d[at + 1], d[at + 2], d[at + 3]); Vel = new Vector3(d[at + 4], d[at + 5], d[at + 6]);
            Who = Mathf.Clamp((int)d[at + 7], -1, 1); Left = (int)d[at + 8]; Hits = (int)d[at + 9]; Stay = d[at + 10]; Side = Mathf.Clamp((int)d[at + 11], 0, 1); Age = d[at + 12]; Power = d[at + 13];
        }
    }
}
