using Foresight;
using UnityEngine;

namespace Standing.Sim
{
    /// <summary>What a player does in one step: fighting, or choosing a kit.</summary>
    public struct Stick
    {
        /// <summary>x to the right, y forwards. It goes over the line as one of 32 directions, at full or (16 of them) half speed.</summary>
        public Vector2 Move;
        /// <summary>Degrees: to the right, and up.</summary>
        public float Yaw, Pitch;
        public bool Fire, Aim, Jump, Crouch, Dive, Sprint, Reload, Melee, A, B;
        /// <summary>1 to 3: this weapon.</summary>
        public int Slot;
        /// <summary>From the joiner's machine: on their screen this shot hits the rival (1), or their head (2). See Duel.Finds.</summary>
        public int Sure;

        /// <summary>Then none of the above counts, but this.</summary>
        public bool Choosing, Ready;
        public Kit Kit;

        public const float Highest = 80f;
        const int Kits = 63;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = (1L << 10) - 1 & ~(1L << 1 | 1L << 5) | 3L << 10;

        void Go(ref Press p)
        {
            p.Do(ref Fire); p.Do(ref Aim); p.Do(ref Jump); p.Do(ref Crouch); p.Do(ref Dive); p.Do(ref Sprint); p.Do(ref Reload); p.Do(ref Melee); p.Do(ref A); p.Do(ref B);
            p.Do(ref Slot, 2); p.Do(ref Sure, 2);
            int way = Way();
            p.Do(ref way, 6);
            Choosing = way == Kits;
            if (Choosing) { p.Do(ref Kit.Main, 2); p.Do(ref Kit.Side, 2); p.Do(ref Kit.A, 3); p.Do(ref Kit.B, 3); p.Do(ref Ready); return; }
            Move = way == 0 ? Vector2.zero : way <= 32 ? Towards((way - 1) / 32f) : Towards((way - 33) / 16f) * 0.5f;
            p.Turn(ref Yaw, 15); p.Do(ref Pitch, -Highest, Highest, 13);
        }

        int Way()
        {
            if (Choosing) return Kits;
            float l = Move.magnitude;
            if (l < 0.2f || float.IsNaN(l)) return 0;
            float turn = Mathf.Repeat(Mathf.Atan2(Move.x, Move.y) / (2f * Mathf.PI), 1f);
            return l > 0.75f ? 1 + Mathf.RoundToInt(turn * 32f) % 32 : 33 + Mathf.RoundToInt(turn * 16f) % 16;
        }

        static Vector2 Towards(float turn) => new Vector2(Mathf.Sin(turn * 2f * Mathf.PI), Mathf.Cos(turn * 2f * Mathf.PI));

        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Soldier p) => new Stick { Yaw = p.Yaw, Pitch = p.Pitch };

        /// <summary>The same, but nothing is pressed.</summary>
        public Stick Rested => new Stick { Yaw = Yaw, Pitch = Pitch };
    }

    /// <summary>What the whole body is busy with.</summary>
    public enum Act { None, Vault, Mantle, Climb, Slide, Dive, Prone, Hook }

    /// <summary>Somewhere that they can be hit: a thick line.</summary>
    public struct Part
    {
        public Vector3 A, B;
        public float Wide;
        public bool Head;
        public Part(Vector3 a, Vector3 b, float wide, bool head = false) { A = a; B = b; Wide = wide; Head = head; }
    }

    public struct Pouch
    {
        public int Kind, Left;
        /// <summary>What a shield still stands, and how long until a hook is ready again.</summary>
        public float Hp, Cool;
        public GadgetId Id => (GadgetId)Kind;
    }

    /// <summary>One of the two, or a clone of them.</summary>
    public sealed class Soldier
    {
        public int Who;
        public Kit Kit;
        public Vector3 At, Speed;
        public float Yaw, Pitch, Tall = Rules.Tall, Hp = Rules.Hp;
        public bool Ground = true, Dead;
        public float DeadFor;

        // ---- what they do with their body
        public Act Act;
        public float ActFor, ActLong;
        /// <summary>Which way that goes, along the ground.</summary>
        public Vector2 Way;
        public float Pace;
        public Vector3 From, To;
        /// <summary>The edge they go over, and whether they come down again behind it.</summary>
        public float Top;
        public bool Over;
        /// <summary>The wall they last ran into: which way it faces, how long ago that was, and whether it is a high one.</summary>
        public Vector2 Wall;
        public float WallAgo = 9f;
        public bool WallTall;
        /// <summary>What is left in their arms to climb with.</summary>
        public float Climb = Rules.Climb;
        /// <summary>How far they have walked, in steps.</summary>
        public float Walked;
        public float SlideCool, DiveCool, Hooked, Air;
        public bool Landed;

        // ---- what they do with their hands
        /// <summary>0 and 1: the guns, 2: fists.</summary>
        public int Slot;
        public readonly int[] Mag = new int[2], Spare = new int[2];
        public readonly Pouch[] Pouch = new Pouch[2];
        public float Cool, Load, Swap, Bloom, Kick, AimFor, Busy, Blind, Mark, Pinned, PinnedAgo = 9f;
        public bool Aim, Fast, Shield;
        /// <summary>The gadget in their hand that is about to be thrown, from 1. 0: none.</summary>
        public int Holding;
        /// <summary>The medkit they are putting on, from 1, and for how long already.</summary>
        public int Healing;
        public float HealFor;
        /// <summary>Which punch it is (0: none), how long it has lasted, and the one of three in a row that comes next.</summary>
        public int Punch, Combo;
        public float PunchFor, ComboFor;
        public bool Landing;
        public int Fired, Hit, Heads;
        /// <summary>What their hands did in the last step.</summary>
        public Stick Held;

        // ---- a clone
        public float Life;
        public bool Stay;
        public float Bang;
        /// <summary>Not a person, but a clone that somebody has sent.</summary>
        public bool Decoy => Life > 0f;

        static readonly GunId[] mains = { GunId.Rifle, GunId.Smg, GunId.Sniper }, sides = { GunId.Pistol, GunId.Shotgun, GunId.Crossbow };
        public GunId InSlot(int slot) => slot == 0 ? mains[Kit.Main] : slot == 1 ? sides[Kit.Side] : GunId.Fists;
        public GunId GunId => InSlot(Slot);
        public Gun Gun => Rules.Guns[(int)InSlot(Slot)];
        public bool Loaded(int slot) => slot > 1 || Mag[slot] + Spare[slot] > 0;

        /// <summary>How fast they still are, from 1 down: the more they have been hurt, the slower.</summary>
        public float Fit => Mathf.Lerp(Rules.Slowest, 1f, Hp / Rules.Hp);

        public Vector3 Eye => At + Vector3.up * Mathf.Max(0.45f, Tall - 0.18f);
        public Vector3 Chest => At + Vector3.up * Mathf.Max(0.35f, Tall * 0.68f);
        public static Vector3 Look(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, c = Mathf.Cos(p);
            return new Vector3(Mathf.Sin(y) * c, Mathf.Sin(p), Mathf.Cos(y) * c);
        }
        public Vector3 Eyes => Look(Yaw, Pitch);
        public Vector2 Front { get { float y = Yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(y), Mathf.Cos(y)); } }
        public Vector2 Flat => new Vector2(Speed.x, Speed.z);
        /// <summary>Looks through a scope.</summary>
        public bool Scoped => Aim && AimFor > 0.17f && Gun.Scope;
        /// <summary>Their hands are free for guns and gadgets.</summary>
        public bool Free => Act == Act.None || Act >= Act.Slide;

        /// <summary>Where the camera looks past them from, at their right shoulder. The middle of the screen is what is in front of that.</summary>
        public Vector3 Shoulder
        {
            get
            {
                if (Scoped) return Eye;
                float y = Yaw * Mathf.Deg2Rad, high = 0.35f + 0.7f * Tall;
                var right = new Vector3(Mathf.Cos(y), 0f, -Mathf.Sin(y));
                var o = At + Vector3.up * high;
                return o + right * Mathf.Clamp(Street.Ray(o, right, 0.8f) - 0.24f, 0f, 0.55f) + Vector3.up * 0.1f;
            }
        }

        /// <summary>Where they can be hit.</summary>
        public int Parts(Part[] all)
        {
            var w = new Vector3(Way.x, 0f, Way.y);
            Vector3 P(float along, float up) => At + w * along + Vector3.up * up;
            if (Act == Act.Dive || Act == Act.Prone)
            {
                all[0] = new Part(P(0.7f, 0.42f), P(0.74f, 0.42f), 0.2f, true); all[1] = new Part(P(-0.7f, 0.3f), P(0.45f, 0.35f), 0.27f);
                return 2;
            }
            if (Act == Act.Slide)
            {
                all[0] = new Part(P(-0.42f, 1f), P(-0.44f, 1.02f), 0.2f, true); all[1] = new Part(P(0.6f, 0.2f), P(0f, 0.3f), 0.25f); all[2] = new Part(P(0f, 0.3f), P(-0.3f, 0.75f), 0.28f);
                return 3;
            }
            all[0] = new Part(P(0f, Tall - 0.19f), P(0f, Tall - 0.15f), 0.19f, true); all[1] = new Part(P(0f, 0.3f), P(0f, Tall - 0.5f), 0.29f);
            return 2;
        }

        public void Sync(Tape t)
        {
            int a = Who | (int)Act << 1 | Slot << 4 | Holding << 6 | Healing << 8 | Kit.Number << 10, b = Mag[0] | Mag[1] << 6 | Spare[0] << 12 | Spare[1] << 18;
            int c = Pouch[0].Kind | Pouch[0].Left << 3 | Pouch[1].Kind << 5 | Pouch[1].Left << 8 | Punch << 10 | Combo << 12;
            t.Do(ref a); t.Do(ref b); t.Do(ref c);
            Who = a & 1; Act = (Act)(a >> 1 & 7); Slot = Mathf.Min(a >> 4 & 3, 2); Holding = Mathf.Min(a >> 6 & 3, 2); Healing = Mathf.Min(a >> 8 & 3, 2); Kit = Kit.Of(a >> 10);
            Mag[0] = b & 63; Mag[1] = b >> 6 & 63; Spare[0] = b >> 12 & 63; Spare[1] = b >> 18 & 63;
            Pouch[0].Kind = Mathf.Min(c & 7, 6); Pouch[0].Left = c >> 3 & 3; Pouch[1].Kind = Mathf.Min(c >> 5 & 7, 6); Pouch[1].Left = c >> 8 & 3; Punch = c >> 10 & 3; Combo = c >> 12 & 3;
            t.Do(ref At); t.Do(ref Speed); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Tall); t.Do(ref Hp); t.Do(ref Walked); t.Do(ref WallAgo); t.Do(ref PinnedAgo); t.Do(ref Climb);
            t.Open();
            t.Rare(ref Ground); t.Rare(ref Dead); t.Rare(ref Over); t.Rare(ref WallTall); t.Rare(ref Landed); t.Rare(ref Aim); t.Rare(ref Fast); t.Rare(ref Shield); t.Rare(ref Landing); t.Rare(ref Stay);
            t.Rare(ref DeadFor); t.Rare(ref ActFor); t.Rare(ref ActLong); t.Rare(ref Way); t.Rare(ref Pace); t.Rare(ref Top); t.Rare(ref Wall); t.Rare(ref SlideCool); t.Rare(ref DiveCool); t.Rare(ref Hooked); t.Rare(ref Air);
            t.Close();
            t.Open();
            t.Rare(ref From); t.Rare(ref To);
            t.Rare(ref Cool); t.Rare(ref Load); t.Rare(ref Swap); t.Rare(ref Bloom); t.Rare(ref Kick); t.Rare(ref AimFor); t.Rare(ref Busy); t.Rare(ref Blind); t.Rare(ref Mark); t.Rare(ref Pinned);
            t.Rare(ref HealFor); t.Rare(ref PunchFor); t.Rare(ref ComboFor); t.Rare(ref Life); t.Rare(ref Bang);
            t.Close();
            t.Open();
            t.Rare(ref Pouch[0].Hp); t.Rare(ref Pouch[0].Cool); t.Rare(ref Pouch[1].Hp); t.Rare(ref Pouch[1].Cool);
            t.Close();
            t.Do(ref Fired); t.Do(ref Hit); t.Do(ref Heads);
            long held = Held.Pack();
            int low = (int)(held & 0xFFFFFF), high = (int)(held >> 24);
            t.Do(ref low); t.Do(ref high);
            if (!t.Writing) Held = Stick.Unpack((long)high << 24 | (uint)low);
        }
    }
}
