using UnityEngine;

namespace Fair.Sim
{
    /// <summary>What a player wants, for one step.</summary>
    public struct Stick
    {
        public Vector2 Move;
        public float Yaw, Pitch;
        public bool Fire, Jump, Shove, Reload;

        public int Buttons => (Fire ? 1 : 0) | (Jump ? 2 : 0) | (Shove ? 4 : 0) | (Reload ? 8 : 0);
        public static Stick From(Vector2 move, float yaw, float pitch, int buttons) => new Stick { Move = move, Yaw = yaw, Pitch = pitch, Fire = (buttons & 1) != 0, Jump = (buttons & 2) != 0, Shove = (buttons & 4) != 0, Reload = (buttons & 8) != 0 };
    }

    /// <summary>What somebody is doing.</summary>
    public enum Act
    {
        /// <summary>Behind the counter's edge in normal mode: they only shoot.</summary>
        Booth,
        Foot, Air,
        /// <summary>Down in the canvas of a tent, which is about to throw them back up.</summary>
        Sag,
        /// <summary>The crowd has them, and hands them on.</summary>
        Toss,
        /// <summary>Red stands on a broken sign, Blue sits on a rubber duck.</summary>
        Ride,
        Climb,
        /// <summary>Over the hoop, looking straight down.</summary>
        Perch,
        /// <summary>Off the top.</summary>
        Drop,
    }

    /// <summary>The six things there are to shoot at, in order.</summary>
    public enum Stop { Balloons, Cups, Clowns, Holes, Hoop, Hammer }

    /// <summary>One thing that can be hit. What the numbers mean goes by the stop: see Gallery.</summary>
    public struct Target
    {
        /// <summary>0: not there.</summary>
        public int State;
        /// <summary>Whose colour it has, or who hit it. -1: nobody's.</summary>
        public int Who;
        public int N;
        /// <summary>Seconds since State last changed.</summary>
        public float T;

        public const int Size = 2;
        public void Save(float[] d, int at) { d[at] = State + (Who + 1) * 8 + N * 32; d[at + 1] = T; }
        public void Load(float[] d, int at) { int v = Mathf.Clamp((int)d[at], 0, 1 << 20); State = v & 7; Who = Mathf.Min((v >> 3 & 3) - 1, 1); N = v >> 5; T = d[at + 1]; }
    }

    /// <summary>What's left of a balloon, on its way up. It counts as well.</summary>
    public struct Ghost
    {
        public bool On;
        public float T;
        public Vector3 From;
        public const float Lasts = 2.6f, Safe = 0.3f, Radius = 0.15f;
        public Vector3 At => From + new Vector3(0.12f * Mathf.Sin(T * 4.2f + From.x * 9f), 0.55f * T, -0.12f);

        public const int Size = 4;
        public void Save(float[] d, int at) { d[at] = On ? T : -1f; d[at + 1] = From.x; d[at + 2] = From.y; d[at + 3] = From.z; }
        public void Load(float[] d, int at) { On = d[at] >= 0f; T = Mathf.Max(0f, d[at]); From = new Vector3(d[at + 1], d[at + 2], d[at + 3]); }
    }

    /// <summary>One of the two.</summary>
    public sealed class Toon
    {
        public readonly int Who;
        public Vector3 Pos, Vel;
        /// <summary>Where they were when they were picked up. Where to is in Vel then.</summary>
        public Vector3 From;
        /// <summary>Where they aim; and how far a shove has thrown that off.</summary>
        public float Yaw, Pitch;
        public Vector2 Kick;
        public Act Act;
        /// <summary>Seconds they've been at it.</summary>
        public float T;
        public int Ammo = Rules.Shots, Score, Hits, Fired;
        /// <summary>Until the gun is loaded, until it can fire again, and until they can shove.</summary>
        public float Loading, Cool, Rest;
        /// <summary>Knocked about for so much longer.</summary>
        public float Stun;
        /// <summary>Nothing hurts them for so long; they've been carried along for so long; they lunged so long ago.</summary>
        public float Safe, Boost, Lunged;
        /// <summary>How far they've run, for their legs.</summary>
        public float Stride;
        /// <summary>The last tent they were on.</summary>
        public int Home;
        /// <summary>In the canvas: how fast they came down, how high up it lets go of them, and how fast.</summary>
        public float Fell, Top, Spring;
        /// <summary>How far behind them the eye is; and how far above them, because it doesn't quite keep up from roof to roof.</summary>
        public float Back = 2.5f, Lag;
        public bool Jumped;
        /// <summary>Shot the hammer first, and got the bonus for it.</summary>
        public bool Rang;
        public Stick Held;

        public Toon(int who) { Who = who; }
        public bool Loaded => Loading <= 0f;
        public bool Steady => Stun <= 0f && Act != Act.Toss && Act != Act.Drop;
        public bool Grounded => Act == Act.Foot || Act == Act.Booth || Act == Act.Perch;

        public const int Size = 39;
        public void Save(float[] d, int a)
        {
            d[a++] = Pos.x; d[a++] = Pos.y; d[a++] = Pos.z; d[a++] = Vel.x; d[a++] = Vel.y; d[a++] = Vel.z; d[a++] = From.x; d[a++] = From.y; d[a++] = From.z;
            d[a++] = Yaw; d[a++] = Pitch; d[a++] = Kick.x; d[a++] = Kick.y; d[a++] = (int)Act; d[a++] = T; d[a++] = Ammo; d[a++] = Score; d[a++] = Hits; d[a++] = Fired;
            d[a++] = Loading; d[a++] = Cool; d[a++] = Rest; d[a++] = Stun; d[a++] = Safe; d[a++] = Boost; d[a++] = Lunged; d[a++] = Stride; d[a++] = Home; d[a++] = Back;
            d[a++] = Fell; d[a++] = Top; d[a++] = Spring; d[a++] = Lag;
            d[a++] = (Jumped ? 1 : 0) | (Rang ? 2 : 0); d[a++] = Held.Move.x; d[a++] = Held.Move.y; d[a++] = Held.Yaw; d[a++] = Held.Pitch; d[a] = Held.Buttons;
        }
        public void Load(float[] d, int a)
        {
            Pos = new Vector3(d[a], d[a + 1], d[a + 2]); Vel = new Vector3(d[a + 3], d[a + 4], d[a + 5]); From = new Vector3(d[a + 6], d[a + 7], d[a + 8]); a += 9;
            Yaw = d[a++]; Pitch = d[a++]; Kick.x = d[a++]; Kick.y = d[a++]; Act = (Act)Mathf.Clamp((int)d[a++], 0, (int)Act.Drop); T = d[a++]; Ammo = (int)d[a++]; Score = (int)d[a++]; Hits = (int)d[a++]; Fired = (int)d[a++];
            Loading = d[a++]; Cool = d[a++]; Rest = d[a++]; Stun = d[a++]; Safe = d[a++]; Boost = d[a++]; Lunged = d[a++]; Stride = d[a++]; Home = Mathf.Clamp((int)d[a++], 0, Track.Tents.Length - 1); Back = d[a++];
            Fell = d[a++]; Top = d[a++]; Spring = d[a++]; Lag = d[a++];
            int bits = (int)d[a++]; Jumped = (bits & 1) != 0; Rang = (bits & 2) != 0;
            Held = Stick.From(new Vector2(d[a], d[a + 1]), d[a + 2], d[a + 3], (int)d[a + 4]);
        }
    }

    public enum Ev
    {
        /// <summary>A shot. At: where it ended. N: 1 if it hit something that counts.</summary>
        Shot,
        /// <summary>Something that counts was hit. At: where, N: points, What: which target.</summary>
        Pop, Ghost, Hat, Cup, Clown, Burst, Hole, Swish, Stray, Pad,
        /// <summary>Hit, and it did nothing: a shut mouth or lid, or the rim.</summary>
        Clunk,
        /// <summary>Pressed without a round in it.</summary>
        Click, Reload, Loaded,
        Jump, Vault, Land,
        /// <summary>Into the canvas, and out of it again. What: which tent. N: 1 if it was with a jump.</summary>
        Dip, Bounce,
        /// <summary>Off somebody's head. What: whose.</summary>
        Head,
        /// <summary>Ran into somebody.</summary>
        Bump,
        Shove, Shoved, Caught, Splash, Crash, Ramp, Grab, Knocked, Perched, Off, Flat,
        /// <summary>Somebody has got to the next thing. N: 1 if they're the first.</summary>
        Arrive,
        /// <summary>New ones: the cups are stacked again.</summary>
        Wave,
        /// <summary>That was it here: on to the next. N: which stop was that.</summary>
        Cleared,
        Hurry, Sudden, Ding, Over,
    }

    public struct Event { public Ev Kind; public int Who, N, What; public Vector3 At; }
}
