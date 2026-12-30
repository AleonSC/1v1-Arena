using Foresight;
using UnityEngine;

namespace Shoulder.Sim
{
    /// <summary>What somebody holds. The driver has the first three, the assassin the next two, and both have their fists.</summary>
    public enum Arm { Shotgun, Pistol, Bat, Silenced, Knife, Fists }

    public struct Gun
    {
        /// <summary>For each of the pellets. Head: how much more to the head.</summary>
        public float Harm, Head, Wait, Load, Wide, Kick;
        /// <summary>One: a shell at a time, so it can be stopped.</summary>
        public bool One;
        public int Pellets, Mag, Spare;
    }

    public struct Blow
    {
        /// <summary>Until it lands, until the next one, how far it reaches on foot, and how far it throws somebody.</summary>
        public float Harm, Wind, Wait, Reach, Push;
    }

    /// <summary>Every number of Hard Shoulder. Metres, seconds, and metres a second. On the truck x is to the right, y up and z ahead.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // ---- The drive
        /// <summary>How long the EMP's battery lasts, how long the truck takes to stop then, and how long they may fight after that.</summary>
        public const float Battery = 60f, Stopping = 3.2f, Stand = 75f, Over = 6f;
        public const float Mph = 2.23694f, Top = 70f / Mph, Limit = 30f / Mph, Start = 58f / Mph;
        /// <summary>How fast it gets its speed back. Fuse: this long below the limit, and the EMP goes off.</summary>
        public const float Pull = 1.25f, Fuse = 3f;
        /// <summary>To the side: how fast, and how soon.</summary>
        public const float Side = 5.6f, Turn = 17f, Edge = 7.05f;
        /// <summary>Along a barrier: what it costs in speed a second, and what it does to somebody who hangs there.</summary>
        public const float ScrapeSlow = 3.4f, ScrapeHarm = 16f;
        public const float SideHarm = 12f;

        // ---- Climbing
        /// <summary>Along the side and on the roof, and how much of it is left in the wind at full speed.</summary>
        public const float Climb = 1.95f, Roof = 2.25f, Round = 1.8f, Wind = 0.72f, Flat = 0.62f;
        /// <summary>What a low sign does to somebody who stands on the roof.</summary>
        public const float SignHarm = 30f, SignBack = 2.6f, SignStun = 1.2f, Warn = 2.4f;

        // ---- Bodies
        public const float Health = 100f, Patch = 40f, PatchFor = 2.6f;
        public const int Bandages = 2;
        public const float ShieldHp = 80f, Counter = 0.3f, CounterHarm = 10f, CounterStun = 1.2f;
        /// <summary>How long it takes to lean all the way.</summary>
        public const float LeanFor = 0.17f;
        /// <summary>How far a hand with something in it reaches: in through each window, and from the seat. Leaning away from it is enough.</summary>
        public static readonly float[] Through = { 0.8f, 1.2f, 1.32f, 1.2f };
        public const float BatThrough = 1.6f;

        // ---- Gadgets
        public const float GasFor = 7f, GasHarm = 3f, FuseFor = 2.2f, ChargeHarm = 20f, ChargeNear = 1.1f, Glass = 0.7f, Metal = 0.4f;

        // ---- On foot. Nimble: how much faster the assassin is
        public const float Walk = 3.6f, Run = 5.4f, Sneak = 1.9f, Nimble = 1.12f, Quick = 26f;
        public const float RollFor = 0.34f, RollSafe = 0.26f, RollSpeed = 7.6f, RollWait = 1.0f;
        public const float Leave = 0.3f;

        public static readonly Gun[] Guns =
        {
            new Gun { Harm = 3.6f, Head = 1.3f, Wait = 0.95f, Load = 0.55f, Wide = 4.2f, Kick = 5f, Pellets = 8, Mag = 4, Spare = 4, One = true },
            new Gun { Harm = 8f, Head = 1.6f, Wait = 0.24f, Load = 1.35f, Wide = 0.7f, Kick = 1.7f, Pellets = 1, Mag = 10, Spare = 10 },
            default,
            new Gun { Harm = 10f, Head = 1.6f, Wait = 0.27f, Load = 1.3f, Wide = 0.7f, Kick = 1.4f, Pellets = 1, Mag = 8, Spare = 16 },
        };

        /// <summary>Bat, knife, fists.</summary>
        public static readonly Blow[] Blows =
        {
            new Blow { Harm = 13f, Wind = 0.28f, Wait = 0.95f, Reach = 1.85f, Push = 4.5f },
            new Blow { Harm = 24f, Wind = 0.42f, Wait = 0.95f, Reach = 1.6f, Push = 1.5f },
            new Blow { Harm = 9f, Wind = 0.13f, Wait = 0.42f, Reach = 1.45f, Push = 2.4f },
        };
        public static Blow Of(Arm a) => Blows[a == Arm.Bat ? 0 : a == Arm.Knife ? 1 : 2];
        public static bool Shoots(Arm a) => a == Arm.Shotgun || a == Arm.Pistol || a == Arm.Silenced;
    }

    /// <summary>What somebody presses in one step.</summary>
    public struct Stick
    {
        /// <summary>x to the right, y forwards. It goes over the line as one of 32 directions, at full or (16 of them) half speed.</summary>
        public Vector2 Move;
        /// <summary>Degrees: to the right, and up.</summary>
        public float Yaw, Pitch;
        /// <summary>Held. Guard: the clipboard, or aiming. Dodge: with a direction.</summary>
        public bool Fire, Guard, Dodge, Heal, Gas, Charge, Load, Punch, Low, Run;
        /// <summary>1 to 3: take this out.</summary>
        public int Slot;
        /// <summary>From the joiner's machine: how many pellets of this shot hit on their screen, and 8 more if it was the head. See Match.Finds.</summary>
        public int Sure;

        public const float Highest = 80f;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1L | 1L << 4 | 1L << 5 | 1L << 6 | 1L << 7 | 3L << 10;

        void Go(ref Press p)
        {
            p.Do(ref Fire); p.Do(ref Guard); p.Do(ref Dodge); p.Do(ref Heal); p.Do(ref Gas); p.Do(ref Charge); p.Do(ref Load); p.Do(ref Punch); p.Do(ref Low); p.Do(ref Run);
            p.Do(ref Slot, 2); p.Do(ref Sure, 4);
            int way = Way();
            p.Do(ref way, 6);
            Move = way == 0 ? Vector2.zero : way <= 32 ? Towards((way - 1) / 32f) : way <= 48 ? Towards((way - 33) / 16f) * 0.5f : Vector2.zero;
            p.Turn(ref Yaw, 14); p.Do(ref Pitch, -Highest, Highest, 12);
        }

        int Way()
        {
            float l = Move.magnitude;
            if (l < 0.2f || float.IsNaN(l)) return 0;
            float turn = Mathf.Repeat(Mathf.Atan2(Move.x, Move.y) / (2f * Mathf.PI), 1f);
            return l > 0.75f ? 1 + Mathf.RoundToInt(turn * 32f) % 32 : 33 + Mathf.RoundToInt(turn * 16f) % 16;
        }

        static Vector2 Towards(float turn) => new Vector2(Mathf.Sin(turn * 2f * Mathf.PI), Mathf.Cos(turn * 2f * Mathf.PI));

        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Fighter p) => new Stick { Yaw = p.Yaw, Pitch = p.Pitch };
    }
}
