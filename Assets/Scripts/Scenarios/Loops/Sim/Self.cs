using UnityEngine;

namespace Loops.Sim
{
    /// <summary>What somebody is up to. Gone: there is no such self yet.</summary>
    public enum Act : byte { Run, Hold, Shove, Down, Fall, Wait, Gone, Out }

    /// <summary>What a player wants in one step. The numbers are coarse, so that both machines work with the same ones.</summary>
    public struct Stick
    {
        public Vector2 Move;
        public float Yaw;
        public bool Shove, Use;

        public int Buttons => (Shove ? 1 : 0) | (Use ? 2 : 0);

        public static Stick From(Vector2 move, float yaw, int buttons)
        {
            if (float.IsNaN(move.x + move.y + yaw) || float.IsInfinity(yaw)) return default;
            move = Vector2.ClampMagnitude(move, 1f);
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            return new Stick { Move = new Vector2(Mathf.Round(move.x * 100f) / 100f, Mathf.Round(move.y * 100f) / 100f), Yaw = Mathf.Round(yaw * 20f) / 20f, Shove = (buttons & 1) != 0, Use = (buttons & 2) != 0 };
        }

        /// <summary>Where that is in the ship.</summary>
        public Vector2 Way
        {
            get
            {
                float a = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
                return new Vector2(Move.x * c + Move.y * s, Move.y * c - Move.x * s);
            }
        }
    }

    /// <summary>One step of somebody's loop, written down.</summary>
    public struct Note
    {
        public Vector2 At;
        public float Yaw;
        public Act Act;
        public sbyte Station;
        public byte Slot;
        public bool Safe;
        /// <summary>How long they've been at it, in steps.</summary>
        public ushort Since;
    }

    /// <summary>Somebody: a player as they are now, or as they were in an earlier loop.</summary>
    public sealed class Self
    {
        public readonly int Who;
        /// <summary>Which loop they are from, from 1.</summary>
        public int From;
        /// <summary>Still doing it for the first time.</summary>
        public bool Live;

        public Vector2 At, Speed;
        public float Yaw;
        public Act Act;
        /// <summary>How long they've been at it, in steps.</summary>
        public int Since;
        /// <summary>What they have hold of, or -1, and in which of its places.</summary>
        public int Station = -1, Slot;
        /// <summary>Seconds during which nobody can push them, and until they can push again.</summary>
        public float Safe, Wait;
        /// <summary>The last thing the player wanted, and the step before.</summary>
        public Stick Stick;
        public int Before;

        /// <summary>What they did in their loop. Only the one who decides has it.</summary>
        public Note[] Notes;

        public Self(int who) { Who = who; }

        // An ambush: a push that a past self is about to repeat. Where it starts, which way it goes, and how soon
        public Vector2 AimAt;
        public float AimYaw, Aim = -9f;
        /// <summary>How many pushes of theirs have come up in this loop.</summary>
        public int Pushes;

        /// <summary>It is about to come, or on its way: whoever stands there gets hit.</summary>
        public bool Aims => Aim > -Rules.Lunge;
        /// <summary>Would the push that is coming hit somebody who stands there? more: with that much room to spare.</summary>
        public bool Covers(Vector2 at, float more = 0f)
        {
            float a = AimYaw * Mathf.Deg2Rad;
            Vector2 to = at - AimAt, ahead = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            float far = Vector2.Dot(to, ahead);
            return far > -0.15f - more && far < Rules.Lunges + more && Mathf.Abs(to.x * ahead.y - to.y * ahead.x) < Rules.Broad + more;
        }

        /// <summary>There is somebody.</summary>
        public bool On => Act != Act.Gone;
        public float Time => Since * Rules.Frame;
        public bool Holds => Act == Act.Hold && Time >= Rules.GrabTime;
        public bool Shoves => Act == Act.Shove && Since >= Rules.HitsFrom && Since <= Rules.HitsTo;
        public Vector2 Ahead { get { float a = Yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); } }

        public void Do(Act act) { Act = act; Since = 0; if (act != Act.Hold) Station = -1; }

        public Note Written => new Note { At = At, Yaw = Yaw, Act = Act, Station = (sbyte)Station, Slot = (byte)Slot, Safe = Safe > 0f, Since = (ushort)Mathf.Min(Since, 60000) };

        public void Read(in Note n)
        {
            Speed = (n.At - At) / Rules.Frame;
            At = n.At; Yaw = n.Yaw; Act = n.Act; Station = n.Station; Slot = n.Slot; Since = n.Since; Safe = n.Safe ? 1f : 0f;
        }

        public const int Size = 17;

        public void Save(float[] d, int at)
        {
            d[at] = Live ? 1f : 0f; d[at + 1] = From; d[at + 2] = At.x; d[at + 3] = At.y; d[at + 4] = Speed.x; d[at + 5] = Speed.y; d[at + 6] = Yaw;
            d[at + 7] = (int)Act; d[at + 8] = Since; d[at + 9] = Station * 4 + Slot; d[at + 10] = Safe; d[at + 11] = Wait;
            d[at + 12] = Stick.Move.x; d[at + 13] = Stick.Move.y; d[at + 14] = Stick.Yaw; d[at + 15] = Stick.Buttons; d[at + 16] = Before;
        }

        public void Load(float[] d, int at)
        {
            Live = d[at] != 0f; From = (int)d[at + 1]; At = new Vector2(d[at + 2], d[at + 3]); Speed = new Vector2(d[at + 4], d[at + 5]); Yaw = d[at + 6];
            Act = (Act)Mathf.Clamp((int)d[at + 7], 0, (int)Act.Out); Since = (int)d[at + 8];
            int both = (int)d[at + 9]; Station = both < 0 ? -1 : Mathf.Min(both / 4, Deck.Stations - 1); Slot = both < 0 ? 0 : both % 4;
            Safe = d[at + 10]; Wait = d[at + 11];
            Stick = Stick.From(new Vector2(d[at + 12], d[at + 13]), d[at + 14], (int)d[at + 15]); Before = (int)d[at + 16];
        }
    }
}
