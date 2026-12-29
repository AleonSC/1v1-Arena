using Foresight;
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
        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Runner r) => new Stick { Yaw = r.Yaw, Pitch = r.Pitch };
        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 3;

        void Through(ref Press p)
        {
            p.Do(ref Throw); p.Do(ref Dodge); p.Do(ref Move, 8);
            p.Do(ref Yaw, -Rules.WidestYaw, Rules.WidestYaw, 13); p.Do(ref Pitch, Rules.Lowest, Rules.Highest, 13);
        }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t) { t.Do(ref Move); t.Do(ref Yaw); t.Do(ref Pitch); t.Open(); t.Rare(ref Throw); t.Rare(ref Dodge); t.Close(); }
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

        public void Sync(Tape t)
        {
            int act = (int)Act;
            t.Do(ref Pos); t.Do(ref act); t.Do(ref T); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Ball); t.Do(ref Lights); t.Do(ref Stride);
            t.Do(ref SincePress); t.Do(ref SinceThrow); t.Do(ref SinceCatch); t.Do(ref SinceDodge); t.Do(ref SinceHit); t.Do(ref closeBall); t.Do(ref closeTick);
            Act = (Act)Mathf.Clamp(act, 0, (int)Act.Out); Ball = Mathf.Clamp(Ball, -1, Rules.MostBalls - 1); Lights = Mathf.Clamp(Lights, 0, Rules.Lights);
            t.Open();
            t.Rare(ref Vel); t.Rare(ref Way); t.Rare(ref Lean); t.Rare(ref LeanVel); t.Rare(ref Flow); t.Rare(ref Strain); t.Rare(ref Charge); t.Rare(ref Arm); t.Rare(ref Swing); t.Rare(ref Hot);
            t.Close();
            t.Open(); t.Rare(ref Rest); t.Rare(ref Safe); t.Rare(ref Grab); t.Rare(ref Winding); t.Rare(ref Ready); t.Rare(ref Wobbly); t.Rare(ref Sprung); t.Close();
            Held.Sync(t);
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
        /// <summary>On a machine that isn't the host's: it has got where only the host can say what comes of it.</summary>
        public bool Waits;
        /// <summary>Since it was thrown.</summary>
        public float Age;
        /// <summary>How hard it was thrown, 0 to 1.</summary>
        public float Power;

        public void Sync(Tape t)
        {
            int what = (int)State | Who + 1 << 2 | Side << 4;
            t.Do(ref what);
            State = (Is)(what & 3); Who = Mathf.Clamp((what >> 2 & 3) - 1, -1, 1); Side = what >> 4 & 1;
            float left = Left, hits = Hits;
            t.Open(); t.Rare(ref Pos); t.Rare(ref Vel); t.Rare(ref left); t.Rare(ref hits); t.Rare(ref Stay); t.Rare(ref Age); t.Rare(ref Power); t.Close();
            Left = (int)left; Hits = (int)hits; Waits = false;
        }
    }
}
