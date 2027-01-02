using Foresight;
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

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 3;

        void Through(ref Press p) { p.Do(ref Shove); p.Do(ref Use); p.Do(ref Move, 10); p.Turn(ref Yaw, 16); }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Through(ref p); return s; }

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
        /// <summary>It has been written. On a machine that isn't the host's there may be gaps.</summary>
        public bool Known;

        public void Sync(Tape t)
        {
            int what = (int)Act | Station + 1 << 3 | Slot << 7 | (Safe ? 1 << 9 : 0) | Mathf.Min((int)Since, 2047) << 10;
            t.Do(ref what); t.Do(ref At); t.Do(ref Yaw);
            Act = (Act)(what & 7); Station = (sbyte)Mathf.Clamp((what >> 3 & 15) - 1, -1, Deck.Stations - 1); Slot = (byte)Mathf.Clamp(what >> 7 & 3, 0, Deck.Slots - 1); Safe = (what >> 9 & 1) != 0; Since = (ushort)(what >> 10 & 2047);
            if (Act == Act.Hold && Station < 0) Act = Act.Run; // nonsense
            Known = true;
        }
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

        /// <summary>What they did in their loop: see Voyage.Log.</summary>
        public Note[] Notes;

        public Self(int who) { Who = who; }

        // An ambush: a push that a past self is about to repeat. Where it starts, which way it goes, and how soon
        public Vector2 AimAt;
        public float AimYaw, Aim = -9f;

        /// <summary>Nothing is about to come.</summary>
        public void Calm() { Aim = -9f; AimAt = Vector2.zero; AimYaw = 0f; }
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

        public Note Written => new Note { At = At, Yaw = Yaw, Act = Act, Station = (sbyte)Station, Slot = (byte)Slot, Safe = Safe > 0f, Since = (ushort)Mathf.Min(Since, 60000), Known = true };

        public void Read(in Note n)
        {
            Speed = (n.At - At) / Rules.Frame;
            At = n.At; Yaw = n.Yaw; Act = n.Act; Station = n.Station; Slot = n.Slot; Since = n.Since; Safe = n.Safe ? 1f : 0f;
        }

        // ---------------------------------------------------------------- over the network

        void What(Tape t, bool safe, out bool isSafe)
        {
            var n = new Note { Act = Act, Station = (sbyte)Station, Slot = (byte)Slot, Safe = safe, Since = (ushort)Mathf.Min(Since, 2047), At = At, Yaw = Yaw };
            n.Sync(t);
            Act = n.Act; Station = n.Station; Slot = n.Slot; Since = n.Since; At = n.At; Yaw = n.Yaw; isSafe = n.Safe;
        }

        /// <summary>As a player.</summary>
        public void Sync(Tape t)
        {
            What(t, false, out _);
            bool one = (Before & 1) != 0, two = (Before & 2) != 0;
            t.Open();
            t.Rare(ref Speed); t.Rare(ref Safe); t.Rare(ref Wait); t.Rare(ref Stick.Move); t.Rare(ref Stick.Yaw); t.Rare(ref Stick.Shove); t.Rare(ref Stick.Use); t.Rare(ref one); t.Rare(ref two);
            t.Close();
            Before = (one ? 1 : 0) | (two ? 2 : 0);
        }

        /// <summary>As a past self.</summary>
        public void SyncPast(Tape t)
        {
            What(t, Safe > 0f, out bool safe);
            Safe = safe ? 1f : 0f;
            bool aims = Aims;
            t.Open();
            t.Rare(ref Speed); t.Rare(ref aims);
            if (aims) { t.Rare(ref Aim); t.Rare(ref AimAt); t.Rare(ref AimYaw); } else Calm();
            t.Close();
        }
    }
}
