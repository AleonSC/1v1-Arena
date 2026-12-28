using UnityEngine;

namespace Tin.Sim
{
    /// <summary>The ways to be unfair. The number is where it is in Rules.Wait.</summary>
    public enum Trick { String, Bump, Thumb, Rewind }

    /// <summary>What a player wants, for one step. Up is away from the lens, whichever way that looks.</summary>
    public struct Stick
    {
        public Vector2 Move;
        public bool Kick, String, Bump, Thumb, Rewind;

        public int Buttons => (Kick ? 1 : 0) | (String ? 2 : 0) | (Bump ? 4 : 0) | (Thumb ? 8 : 0) | (Rewind ? 16 : 0);
        public bool Does(Trick t) => (Buttons & 2 << (int)t) != 0;
        public static Stick From(Vector2 move, int b) => new Stick { Move = move, Kick = (b & 1) != 0, String = (b & 2) != 0, Bump = (b & 4) != 0, Thumb = (b & 8) != 0, Rewind = (b & 16) != 0 };
    }

    /// <summary>Boing, clang: something to see or hear.</summary>
    public enum Ev { Poke, Boot, Whiff, Clank, Floored, String, Snap, Bump, Thumb, Rewind, Ready, Hurry, Sudden, Over }

    public struct Event
    {
        public Ev Kind;
        /// <summary>Who did it, or whom it happened to (Floored).</summary>
        public int Who;
        public float N;
        public Vector3 At;
    }

    /// <summary>One of the two.</summary>
    public sealed class Kid
    {
        public readonly int Who;
        public Vector2 Pos, Vel;
        /// <summary>Which way they face: degrees from z to x.</summary>
        public float Yaw;
        public int Kicks;
        /// <summary>Seconds the button has been held; below 0: it isn't.</summary>
        public float Charge = -1f;
        /// <summary>Seconds since the foot went forward, or below 0; how hard; and whether it has met the can.</summary>
        public float Kicking = -1f, Force; public bool Hit;
        /// <summary>Seconds until they can do something again.</summary>
        public float Rest;
        /// <summary>Seconds still on the ground, and seconds nothing can put them there.</summary>
        public float Floored, Safe;
        public readonly float[] Wait = new float[4];
        /// <summary>How far they've run.</summary>
        public float Stride;
        /// <summary>How long the string can still be seen, how long there is a thumb on the lens, and on which side that is.</summary>
        public float String, Thumb, Side;
        public Stick Held;

        public Kid(int who) { Who = who; }
        public Vector2 Way => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public bool Up => Floored <= 0f;

        public const int Size = 21;
        public void Save(float[] d, int a)
        {
            d[a] = Pos.x; d[a + 1] = Pos.y; d[a + 2] = Vel.x; d[a + 3] = Vel.y; d[a + 4] = Yaw; d[a + 5] = Kicks; d[a + 6] = Charge; d[a + 7] = Kicking; d[a + 8] = Force; d[a + 9] = Hit ? 1f : 0f;
            d[a + 10] = Rest; d[a + 11] = Floored; d[a + 12] = Safe; d[a + 13] = Stride; d[a + 14] = String; d[a + 15] = Thumb; d[a + 16] = Side;
            for (int i = 0; i < 4; i++) d[a + 17 + i] = Wait[i];
        }
        public void Load(float[] d, int a)
        {
            Pos = new Vector2(d[a], d[a + 1]); Vel = new Vector2(d[a + 2], d[a + 3]); Yaw = d[a + 4]; Kicks = (int)d[a + 5]; Charge = d[a + 6]; Kicking = d[a + 7]; Force = d[a + 8]; Hit = d[a + 9] != 0f;
            Rest = d[a + 10]; Floored = d[a + 11]; Safe = d[a + 12]; Stride = d[a + 13]; String = d[a + 14]; Thumb = d[a + 15]; Side = d[a + 16];
            for (int i = 0; i < 4; i++) Wait[i] = d[a + 17 + i];
        }
    }
}
