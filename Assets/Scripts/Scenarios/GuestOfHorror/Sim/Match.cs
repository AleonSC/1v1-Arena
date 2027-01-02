using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Manor.Sim
{
    /// <summary>What a player does in one step: as the guest with their feet, as the house with its cards. One of them is always nothing.</summary>
    public struct Stick
    {
        /// <summary>The guest. Steer: x turns them to the right, y goes forwards. Otherwise across the floor, x to the east and y to the south.</summary>
        public Vector2 Move;
        public bool Steer, Run, Aim;
        public bool Use, Fire, Drink, About;
        /// <summary>The house: which room it looks into, and by which camera.</summary>
        public int Room, Cam;
        /// <summary>It plays Card at At as soon as Order is another one. So an order that comes late still counts.</summary>
        public int Order, Card;
        /// <summary>From one corner of the room to the other, 0 to 1.</summary>
        public Vector2 At;

        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1 | 2 | 4 | 8;
        public const int Orders = 4;

        void Go(ref Press p)
        {
            p.Do(ref Use); p.Do(ref Fire); p.Do(ref Drink); p.Do(ref About);
            p.Do(ref Steer); p.Do(ref Run); p.Do(ref Aim); p.Do(ref Move, 5);
            p.Do(ref Room, 4); p.Do(ref Cam, 2); p.Do(ref Order, 2); p.Do(ref Card, 3);
            p.Do(ref At.x, 0f, 1f, 9); p.Do(ref At.y, 0f, 1f, 9);
        }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        /// <summary>Hands off: the house keeps looking where it did.</summary>
        public static Stick Idle(in Stick held) => new Stick { Room = held.Room, Cam = held.Cam, Order = held.Order, Card = held.Card, At = held.At };

        /// <summary>Another order than the last: this card, there.</summary>
        public void Play(Card card, Room room, Vector2 at)
        {
            var q = House.Of(room);
            Order = (Order + 1) % Orders; Card = (int)card;
            At = new Vector2(Mathf.Clamp01((at.x - q.At.x) / q.Size.x), Mathf.Clamp01((at.y - q.At.y) / q.Size.y));
        }
        public Vector2 Place { get { var q = House.Chambers[Mathf.Min(Room, House.Rooms - 1)]; return q.At + new Vector2(At.x * q.Size.x, At.y * q.Size.y); } }
    }

    public enum Ev
    {
        /// <summary>A visit begins: N is which.</summary>
        Begin,
        // The guest. At is always where.
        Foot, Tug, Search, Take, Bite, Drink, Hurt, Shove, Shot, Pop, Hit, Fall, Click, Snap, Rattle, Shut, Unlock, Open, Enter,
        // The house
        Hop, Play, Wake, Windup, Strike, Follow, Candle,
        /// <summary>A clock has told them where a key is. Room: where.</summary>
        Chime,
        /// <summary>A visit is over. N: How.</summary>
        End,
        /// <summary>All of it. N: who has won, and 1 more: 0 is a draw.</summary>
        Over,
    }

    /// <summary>How a visit ended. Settled: whatever the second guest does now, it is decided.</summary>
    public enum How { None, Out, Dead, Midnight, Settled }

    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>What was taken, which card, which monster, which door, how many keys are missing... it depends. Less than 32.</summary>
        public int N;
        /// <summary>A second number, if there is one. Less than 16.</summary>
        public int Of;
        public Room Room;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int all = (int)Kind | N << 5 | Of << 10 | (int)Room << 14;
            t.Do(ref all);
            Kind = (Ev)Mathf.Min(all & 31, (int)Ev.Over); N = all >> 5 & 31; Of = all >> 10 & 15; Room = (Room)Mathf.Min(all >> 14 & 15, House.Rooms - 1);
            t.Do(ref At);
        }
    }

    public enum Loot { Gone, Dust, Ammo, Tonic, Key0, Key1, Key2 }

    public enum Act { None, Search, Disarm, Unlock, Drink, Hurt, Dead }

    /// <summary>What the use button would do.</summary>
    public enum Use { None, Item, Gift, Snare, Exit, Door }

    public sealed class Guest
    {
        public Vector2 At;
        public float A;
        public Room Room;
        /// <summary>Which camera sees them.</summary>
        public int Cam;
        public float Hp;
        public int Ammo, Tonics;
        /// <summary>A bit for each of House.KeyNames.</summary>
        public int Keys;
        /// <summary>Which door they are going through, or -1, and how long it still takes.</summary>
        public int Door = -1;
        public float Gone;
        /// <summary>How far the pistol is up, 0 to 1, until the next shot, since they were hurt, and how long a snare still has them.</summary>
        public float Aim, Wait, Hurt, Held;
        public Act Act;
        public float Acting;
        /// <summary>With what: a spot, or a trap if it is a gift or a snare.</summary>
        public int On;
        public bool Gift;
        /// <summary>How fast they go, and for their legs.</summary>
        public float Speed, Stride;
        /// <summary>How long the house's camera is theirs, and which.</summary>
        public float Forced;
        public int Angle;

        public bool Away => Door >= 0;
        public int Count => (Keys & 1) + (Keys >> 1 & 1) + (Keys >> 2 & 1);
        /// <summary>Where they will be in a moment, if they are on the way.</summary>
        public Room To => Away ? House.Doors[Door].Other(Room) : Room;

        internal void Reset()
        {
            At = new Vector2(14f, 19.2f); A = Mathf.PI; Room = Room.Hall; Cam = 0; Hp = Rules.Hp; Ammo = Rules.Ammo; Tonics = Keys = 0; Door = -1;
            Gone = Aim = Wait = Hurt = Held = Acting = Speed = Stride = Forced = 0f; Act = Act.None; On = Angle = 0; Gift = false;
        }

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref A); t.Do(ref Hp); t.Do(ref Stride);
            int a = (int)Room | Cam << 4 | Keys << 6 | Door + 1 << 9 | (int)Act << 13 | Angle << 16 | (Gift ? 1 << 18 : 0), b = Ammo | Tonics << 8 | On << 12;
            t.Do(ref a); t.Do(ref b);
            Room = (Room)Mathf.Min(a & 15, House.Rooms - 1); Keys = a >> 6 & 7; Door = Mathf.Min((a >> 9 & 15) - 1, House.Doors.Length - 1); Act = (Act)Mathf.Min(a >> 13 & 7, (int)Act.Dead); Gift = (a >> 18 & 1) != 0;
            int cams = House.Shots[(int)Room].Length; Cam = Mathf.Min(a >> 4 & 3, cams - 1); Angle = Mathf.Min(a >> 16 & 3, cams - 1);
            Ammo = b & 255; Tonics = b >> 8 & 15; On = b >> 12 & 31;
            t.Open();
            t.Rare(ref Gone); t.Rare(ref Aim); t.Rare(ref Wait); t.Rare(ref Hurt); t.Rare(ref Held); t.Rare(ref Acting); t.Rare(ref Speed); t.Rare(ref Forced);
            t.Close();
        }
    }

    public sealed class Host
    {
        public Room Room;
        public int Cam;
        /// <summary>Until it has got there.</summary>
        public float Hop;
        public float Dread;
        /// <summary>Until each card is back.</summary>
        public readonly float[] Back = new float[Rules.Deck.Length];
        /// <summary>The bell of which room rang last, and since when. Where the guest was last heard, and since when.</summary>
        public Room Bell;
        public float Rang, Since;
        public Vector2 Heard;

        internal void Reset()
        {
            Room = Bell = Room.Hall; Cam = 0; Hop = Rang = Since = 0f; Dread = Rules.Dread; Heard = new Vector2(14f, 19.2f);
            for (int i = 0; i < Back.Length; i++) Back[i] = 0f;
        }

        public void Sync(Tape t)
        {
            int all = (int)Room | Cam << 4 | (int)Bell << 6;
            t.Do(ref all);
            Room = (Room)Mathf.Min(all & 15, House.Rooms - 1); Cam = Mathf.Min(all >> 4 & 3, House.Shots[(int)Room].Length - 1); Bell = (Room)Mathf.Min(all >> 6 & 15, House.Rooms - 1);
            t.Do(ref Dread); t.Do(ref Rang); t.Do(ref Since); t.Do(ref Heard);
            t.Open();
            t.Rare(ref Hop);
            for (int i = 0; i < Back.Length; i++) t.Rare(ref Back[i]);
            t.Close();
        }
    }

    public enum Mood { None, Rise, Wait, Walk, Windup, Rest, Through, Dead }

    public struct Foe
    {
        /// <summary>Card.Butler, Hound or Cook. None of it counts while Mood is None.</summary>
        public Card Kind;
        /// <summary>Another number for every one.</summary>
        public int Id;
        public Room Room;
        public Vector2 At;
        public float A, Hp;
        public Mood Mood;
        /// <summary>How long it is still at that.</summary>
        public float Left;
        public float Hurt, Speed, Stride;
        /// <summary>Which door it goes through.</summary>
        public int Door;

        public bool Here => Mood != Mood.None;
        public bool Alive => Mood != Mood.None && Mood != Mood.Dead;
        public Breed Breed => Rules.Breeds[(int)Kind];

        public void Sync(Tape t)
        {
            int all = (int)Mood | (int)Kind << 3 | (int)Room << 5 | Door << 9 | (Id & 1023) << 13;
            t.Do(ref all);
            Mood = (Mood)(all & 7);
            if (Mood == Mood.None) { if (!t.Writing) this = default; return; }
            Kind = (Card)Mathf.Min(all >> 3 & 3, 2); Room = (Room)Mathf.Min(all >> 5 & 15, House.Rooms - 1); Door = Mathf.Min(all >> 9 & 15, House.Doors.Length - 1); Id = all >> 13;
            t.Do(ref At); t.Do(ref A); t.Do(ref Hp); t.Do(ref Left); t.Do(ref Stride); t.Do(ref Hurt); t.Do(ref Speed);
        }
    }

    public struct Trap
    {
        /// <summary>0: there is none here. Another number for every one.</summary>
        public int Id;
        public bool Gift;
        /// <summary>For a bot: it falls for it.</summary>
        public bool Fools;
        public Room Room;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int all = (Id & 1023) | (Gift ? 1 << 10 : 0) | (Fools ? 1 << 11 : 0) | (int)Room << 12;
            t.Do(ref all);
            Id = all & 1023;
            if (Id == 0) { if (!t.Writing) this = default; return; }
            Gift = (all >> 10 & 1) != 0; Fools = (all >> 11 & 1) != 0; Room = (Room)Mathf.Min(all >> 12 & 15, House.Rooms - 1);
            t.Do(ref At);
        }
    }

    /// <summary>How far a guest has got. Out beats everything, then the keys count, and then the time: the sooner out the better, and the longer alive.</summary>
    public struct Score
    {
        public How How;
        public int Keys;
        public float Time;

        /// <summary>More than 0: this one is better.</summary>
        public int Against(in Score o)
        {
            bool a = How == How.Out, b = o.How == How.Out;
            if (a != b) return a ? 1 : -1;
            if (!a && Keys != o.Keys) return Keys > o.Keys ? 1 : -1;
            if (Mathf.Abs(Time - o.Time) < 0.001f) return 0;
            return (Time < o.Time) == a ? 1 : -1;
        }

        public void Sync(Tape t)
        {
            int all = (int)How | Keys << 3;
            t.Do(ref all); How = (How)Mathf.Min(all & 7, (int)How.Settled); Keys = all >> 3 & 3;
            t.Do(ref Time);
        }
    }

    public enum Phase { Visit, Between, Over }

    /// <summary>
    /// Two visits, in steps of a sixtieth of a second: each of them is the guest once, while the other one is the house. Nothing here knows about the
    /// screen. The same seed and the same two sticks always give the same two visits.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        const float dt = Rules.Frame;

        readonly Dice dice;
        public readonly Nav Nav = new Nav();
        /// <summary>What each of the two holds.</summary>
        public readonly Stick[] Held = new Stick[2];
        /// <summary>Who is the guest first, and which visit this is, 0 or 1.</summary>
        public int First, Visit;
        public Phase Phase;
        /// <summary>How long it is still looked at what came of a visit.</summary>
        public float Pause;
        /// <summary>By visit.</summary>
        public readonly Score[] Scores = new Score[2];
        /// <summary>Since the guest came in.</summary>
        public float Time;

        public readonly Guest Guest = new Guest();
        public readonly Host Host = new Host();
        /// <summary>By House.Spots: every one of them glints the same, and most are dust.</summary>
        public readonly Loot[] Loot = new Loot[House.Spots.Length];
        public readonly Foe[] Foes = new Foe[Rules.Foes];
        public readonly Trap[] Traps = new Trap[Rules.Traps];
        /// <summary>By door: how long it is bolted. By room: how long it is dark.</summary>
        public readonly float[] Locks = new float[House.Doors.Length], Darks = new float[House.Rooms];
        public float Candle;
        /// <summary>A bit for each room the guest has been in.</summary>
        public int Seen;
        /// <summary>The room that a clock has told them of, as long as its key is there, or -1. Both of them know it.</summary>
        public int Lead = -1;
        /// <summary>How long until it strikes, while there is no such room.</summary>
        public float Chime;
        int ids;

        public const int Kept = 28;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        /// <summary>This isn't the host's game, so it doesn't decide when a visit is over.</summary>
        public bool Led;
        /// <summary>-1: a draw.</summary>
        public int Winner = -1;
        public bool Over => Phase == Phase.Over;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);

        /// <param name="first">Who is the guest first. -1: chance decides.</param>
        public Match(int seed, int first = -1)
        {
            dice = new Dice(seed);
            First = first < 0 ? dice.Next(2) : first;
            Begin();
        }

        /// <summary>Who is the guest now, and who is the house.</summary>
        public int IsGuest => First ^ Visit;
        public int IsHouse => 1 - IsGuest;
        /// <summary>How the guest of now is doing.</summary>
        public Score Now => new Score { How = How.None, Keys = Guest.Count, Time = Time };

        float Luck() => (float)dice.NextDouble();

        void Begin()
        {
            Phase = Phase.Visit; Pause = 0f; Time = 0f; Candle = Rules.Candle; Seen = 1; ids = 1; Lead = -1; Chime = Rules.Chime;
            Guest.Reset(); Host.Reset();
            for (int i = 0; i < Foes.Length; i++) Foes[i] = default;
            for (int i = 0; i < Traps.Length; i++) Traps[i] = default;
            for (int i = 0; i < Locks.Length; i++) Locks[i] = 0f;
            for (int i = 0; i < Darks.Length; i++) Darks[i] = 0f;
            for (int i = 0; i < Loot.Length; i++) Loot[i] = Sim.Loot.Dust;
            var rooms = new List<Room>(House.KeyRooms);
            for (int i = 0; i < Rules.Keys; i++) { int k = dice.Next(rooms.Count); Hide(Sim.Loot.Key0 + i, (int)rooms[k]); rooms.RemoveAt(k); }
            for (int i = 0; i < Rules.Boxes; i++) Hide(Sim.Loot.Ammo, -1);
            for (int i = 0; i < Rules.Tonics; i++) Hide(Sim.Loot.Tonic, -1);
        }

        /// <summary>In one of the spots that are still dust: in this room, or anywhere but in the hall.</summary>
        void Hide(Loot what, int room)
        {
            int n = 0;
            for (int pass = 0, take = -1; pass < 2; pass++)
            {
                for (int i = 0; i < Loot.Length; i++)
                {
                    if (Loot[i] != Sim.Loot.Dust || (room < 0 ? House.Spots[i].Room == Room.Hall : (int)House.Spots[i].Room != room)) continue;
                    if (pass == 0) n++; else if (take-- == 0) { Loot[i] = what; return; }
                }
                if (pass == 0) take = dice.Next(n);
            }
        }

        public void Sync(Tape t)
        {
            t.Do(ref tick);
            int bits = First | Visit << 1 | (int)Phase << 2 | Winner + 1 << 4 | ids << 6 | Lead + 1 << 16;
            t.Do(ref bits);
            First = bits & 1; Visit = bits >> 1 & 1; Phase = (Phase)Mathf.Min(bits >> 2 & 3, 2); Winner = Mathf.Min((bits >> 4 & 3) - 1, 1); ids = bits >> 6 & 1023; Lead = Mathf.Min((bits >> 16 & 15) - 1, House.Rooms - 1);
            dice.Sync(t);
            for (int i = 0; i < 2; i++)
            {
                long all = Held[i].Pack();
                int low = (int)(all & 0xFFFFFF), high = (int)(all >> 24);
                t.Do(ref low); t.Do(ref high);
                if (!t.Writing) Held[i] = Stick.Unpack((long)high << 24 | (uint)low);
                Scores[i].Sync(t);
            }
            t.Do(ref Pause); t.Do(ref Time); t.Do(ref Candle); t.Do(ref Seen); t.Do(ref Chime);
            Guest.Sync(t); Host.Sync(t);
            for (int k = 0; k < Loot.Length; k += 7)
            {
                int all = 0;
                for (int i = k; i < k + 7 && i < Loot.Length; i++) all |= (int)Loot[i] << (i - k) * 3;
                t.Do(ref all);
                for (int i = k; i < k + 7 && i < Loot.Length; i++) Loot[i] = (Loot)Mathf.Min(all >> (i - k) * 3 & 7, (int)Sim.Loot.Key2);
            }
            for (int i = 0; i < Foes.Length; i++) Foes[i].Sync(t);
            for (int i = 0; i < Traps.Length; i++) Traps[i].Sync(t);
            t.Open();
            for (int i = 0; i < Locks.Length; i++) t.Rare(ref Locks[i]);
            for (int i = 0; i < Darks.Length; i++) t.Rare(ref Darks[i]);
            t.Close();
            Moments.Sync(t);
        }

        void Tell(Ev kind, Vector2 at, int n = 0, int of = 0, int room = -1)
        {
            var e = new Event { Kind = kind, At = at, N = n, Of = of, Room = room < 0 ? Guest.Room : (Room)room };
            Events.Add(e); Moments.Add(e);
        }
        void Tell(Ev kind, int n = 0, int of = 0) => Tell(kind, Guest.At, n, of);

        // ---------------------------------------------------------------- the house

        /// <summary>Does the house look at them right now? Then the candles burn green.</summary>
        public bool Watched => !Guest.Away && Host.Room == Guest.Room && Host.Hop <= 0f;
        public bool Lit(Room r) => Darks[(int)r] <= 0f;
        /// <summary>Dread a second.</summary>
        public float Rate => (1f + Rules.PerKey * Guest.Count) / Rules.Every;
        bool Warded(Room r) => House.Of(r).Safe && Candle > 0f;

        void Look(int room, int cam)
        {
            if (room >= House.Rooms) return;
            var h = Host;
            if (room != (int)h.Room) { h.Room = (Room)room; h.Hop = Rules.Hop; Tell(Ev.Hop, default, 0, 0, room); }
            h.Cam = cam % House.Shots[room].Length;
        }

        public Door DoorNear(Room r, Vector2 p)
        {
            Door best = null;
            float least = 1.3f;
            foreach (var d in House.DoorsOf[(int)r]) { float l = (d.At - p).magnitude; if (l < least) { least = l; best = d; } }
            return best;
        }

        /// <summary>Why the house can't play that there, or null if it can. at: null if it points at nothing.</summary>
        public string Why(Card card, Vector2? at)
        {
            var c = Rules.Deck[(int)card];
            var r = Host.Room;
            bool here = Guest.Room == r && !Guest.Away;
            if (Phase != Phase.Visit) return "Not now";
            if (Host.Hop > 0f) return "On the way";
            if (Host.Back[(int)card] > 0f) return "Not back yet";
            if (Host.Dread < c.Cost) return "Not enough dread";
            if (Warded(r)) return "The candle still burns";
            if (card == Card.Dark) return Lit(r) ? null : "Already dark";
            if (card == Card.Angle) return !here ? "They aren't in here" : House.Shots[(int)r].Length < 2 ? "Only one angle here" : Guest.Cam == Host.Cam ? "They see this one already" : null;
            if (at == null) return "Point at the floor";
            var p = at.Value;
            if (card == Card.Lock) { var d = DoorNear(r, p); return d == null ? "Point at a door" : Locks[d.Id] > 0f ? "Already bolted" : null; }
            bool trap = c.Aim == Aim.Trap;
            if (!House.Free(r, p, trap ? 0.2f : House.Wide)) return "No room there";
            if (here && House.Shots[(int)r][Guest.Cam].Shows(p, trap ? 0.05f : 0.9f)) return "They'd see it";
            if (here && (Guest.At - p).magnitude < 1.6f) return "Too close to them";
            if (!trap)
            {
                int inside = 0, all = 0;
                bool cook = false;
                foreach (var f in Foes) { if (!f.Here) continue; all++; cook |= f.Kind == Card.Cook; if (f.Room == r) inside++; }
                if (inside >= Rules.PerRoom || all >= Foes.Length) return "Full house";
                return card == Card.Cook && cook ? "There's only one" : null;
            }
            bool full = true;
            foreach (var t in Traps) { full &= t.Id != 0; if (t.Id != 0 && t.Room == r && (t.At - p).magnitude < 0.9f) return "Too tight"; }
            foreach (var d in House.DoorsOf[(int)r]) if ((House.At(d, r) - p).magnitude < 0.7f) return "Too tight";
            return full ? "Full house" : null;
        }

        bool Play(Card card, Vector2 at)
        {
            if (Why(card, at) != null) return false;
            var r = Host.Room;
            var c = Rules.Deck[(int)card];
            Host.Dread -= c.Cost; Host.Back[(int)card] = c.Back;
            if (c.Aim == Aim.Foe)
            {
                int i = 0;
                while (Foes[i].Here) i++;
                Foes[i] = new Foe { Kind = card, Id = Id(), Room = r, At = at, A = Luck() * 6.28f, Mood = Mood.Rise, Hp = Rules.Breeds[(int)card].Hp, Left = Rules.Breeds[(int)card].Rise };
            }
            else if (c.Aim == Aim.Trap)
            {
                int i = 0;
                while (Traps[i].Id != 0) i++;
                Traps[i] = new Trap { Id = Id(), Gift = card == Card.Gift, Room = r, At = at, Fools = Luck() < 0.55f };
            }
            else if (card == Card.Lock) { var d = DoorNear(r, at); Locks[d.Id] = Rules.Lock; at = d.At; }
            else if (card == Card.Dark) Darks[(int)r] = Rules.Dark;
            else { Guest.Angle = Guest.Cam = Host.Cam; Guest.Forced = Rules.Angle; }
            Tell(Ev.Play, at, (int)card, 0, (int)r);
            return true;
        }

        int Id() { ids = ids % 1000 + 1; return ids; }

        // ---------------------------------------------------------------- the guest

        /// <summary>What the use button would do, and with what: a spot, a trap or a door.</summary>
        public Use Near(out int on)
        {
            var g = Guest;
            on = -1;
            if (g.Away || g.Act != Act.None || Phase != Phase.Visit) return Use.None;
            float least = 1.05f;
            for (int i = 0; i < Loot.Length; i++)
            {
                float l = (House.Spots[i].At - g.At).magnitude;
                if (Loot[i] != Sim.Loot.Gone && House.Spots[i].Room == g.Room && l < least) { least = l; on = i; }
            }
            if (on >= 0) return Use.Item;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Traps.Length; i++)
                    if (Traps[i].Id != 0 && Traps[i].Gift == (pass == 0) && Traps[i].Room == g.Room && (Traps[i].At - g.At).magnitude < (pass == 0 ? 1.05f : 1.3f)) { on = i; return pass == 0 ? Use.Gift : Use.Snare; }
            if (g.Room == House.ExitRoom && (g.At - House.Exit).magnitude < 1.15f) return Use.Exit;
            foreach (var d in House.DoorsOf[(int)g.Room]) if ((g.At - House.At(d, g.Room, 0.3f)).magnitude < 0.85f) { on = d.Id; return Use.Door; }
            return Use.None;
        }

        void Do(Act act, float time, int on = 0, bool gift = false) { Guest.Act = act; Guest.Acting = time; Guest.On = on; Guest.Gift = gift; }

        void Press()
        {
            var g = Guest;
            if (g.Held > 0f) { g.Held = Mathf.Max(0f, g.Held - Rules.Tug); Tell(Ev.Tug); return; }
            var use = Near(out int on);
            if (use == Use.None || g.Wait > 0.4f) return;
            switch (use)
            {
                case Use.Item: case Use.Gift:
                    Do(Act.Search, use == Use.Gift ? 0.5f : Rules.Search, on, use == Use.Gift);
                    g.A = House.Angle((use == Use.Gift ? Traps[on].At : House.Spots[on].At) - g.At);
                    Tell(Ev.Search);
                    break;
                case Use.Snare: Do(Act.Disarm, Rules.Disarm, on); break;
                case Use.Door:
                    if (Locks[on] > 0f) { Tell(Ev.Rattle, on); g.Wait = 0.45f; }
                    else { Tell(Ev.Open, on); g.Door = on; g.Gone = Rules.Door; g.Speed = 0f; g.Aim = 0f; }
                    break;
                case Use.Exit:
                    if (g.Count < Rules.Keys) { Tell(Ev.Shut, Rules.Keys - g.Count); g.Wait = 0.45f; }
                    else { Do(Act.Unlock, Rules.Exit); Tell(Ev.Unlock); }
                    break;
            }
        }

        void Found()
        {
            var g = Guest;
            int i = g.On;
            if (g.Gift)
            {
                if (i >= Traps.Length) return;
                var at = Traps[i].At;
                Traps[i] = default;
                Tell(Ev.Bite, at);
                Harm(Rules.GiftHurts, at);
                return;
            }
            if (i >= Loot.Length) return;
            var what = Loot[i];
            Loot[i] = Sim.Loot.Gone;
            if (what >= Sim.Loot.Key0) g.Keys |= 1 << what - Sim.Loot.Key0;
            if (what == Sim.Loot.Ammo) g.Ammo += Rules.Box;
            if (what == Sim.Loot.Tonic) g.Tonics++;
            Tell(Ev.Take, House.Spots[i].At, (int)what);
        }

        void Harm(float n, Vector2 from)
        {
            var g = Guest;
            if (g.Hurt > 0f) return;
            g.Hp -= n; g.Hurt = 1.3f; g.Aim = 0f;
            Do(Act.Hurt, 0.5f);
            var d = g.At - from;
            if (d.sqrMagnitude > 1e-8f) g.At += d.normalized * 0.35f;
            House.Push(g.Room, ref g.At);
            Tell(Ev.Hurt, Mathf.RoundToInt(Mathf.Min(n, 31f)));
            if (g.Hp > 0f) return;
            g.Hp = 0f;
            Do(Act.Dead, 99f);
            Finish(How.Dead);
        }

        bool InSight(Room r, Vector2 at, float wide, float far)
        {
            var d = at - Guest.At;
            float l = d.magnitude;
            return r == Guest.Room && l < far && (l < 0.7f || Mathf.Abs(House.Off(House.Angle(d), Guest.A)) < wide);
        }

        void Fire()
        {
            var g = Guest;
            if (g.Aim < 0.9f || g.Wait > 0f || g.Act != Act.None) return;
            if (g.Ammo == 0)
            {
                g.Wait = 0.8f;
                Tell(Ev.Shove);
                for (int i = 0; i < Foes.Length; i++) if (Foes[i].Alive && InSight(Foes[i].Room, Foes[i].At, 0.9f, 1.35f)) Strike(ref Foes[i], 0.5f, 1f);
                return;
            }
            g.Ammo--; g.Wait = Rules.Shot;
            Heard();
            Tell(Ev.Shot, g.At + House.Way(g.A) * 0.7f);
            int foe = -1, trap = -1;
            float least = 11f;
            for (int i = 0; i < Foes.Length; i++)
            {
                float l = (Foes[i].At - g.At).magnitude;
                if (Foes[i].Alive && Foes[i].Mood != Mood.Rise && Foes[i].Mood != Mood.Through && l < least && InSight(Foes[i].Room, Foes[i].At, 0.2f + 0.3f / Mathf.Max(0.6f, l), 11f) && House.Clear(g.Room, g.At, Foes[i].At, 0f, 1.1f)) { least = l; foe = i; }
            }
            for (int i = 0; i < Traps.Length; i++)
            {
                float l = (Traps[i].At - g.At).magnitude;
                if (Traps[i].Id != 0 && Traps[i].Gift && l < least && InSight(Traps[i].Room, Traps[i].At, 0.2f + 0.3f / Mathf.Max(0.6f, l), 11f) && House.Clear(g.Room, g.At, Traps[i].At, 0f, 1.1f)) { least = l; trap = i; }
            }
            if (trap >= 0) { Tell(Ev.Pop, Traps[trap].At); Traps[trap] = default; }
            else if (foe >= 0) Strike(ref Foes[foe], 1f, 0.35f);
        }

        void Strike(ref Foe f, float n, float back)
        {
            f.Hp -= n; f.Hurt = 0.3f;
            bool cook = f.Kind == Card.Cook;
            if (cook) back *= 0.3f;
            var d = f.At - Guest.At;
            if (d.sqrMagnitude > 1e-8f) f.At += d.normalized * back;
            House.Push(f.Room, ref f.At);
            if (!cook || back > 0.2f) { f.Mood = Mood.Rest; f.Left = back > 0.2f ? 1f : 0.35f; }
            Tell(Ev.Hit, f.At, (int)f.Kind);
            if (f.Hp > 0f) return;
            f.Mood = Mood.Dead; f.Left = 2.2f; f.Speed = 0f;
            Tell(Ev.Fall, f.At, (int)f.Kind);
        }

        void Heard() { Host.Heard = Guest.At; Host.Since = 0f; }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            if (tick == 1) Tell(Ev.Begin, Visit);
            Stick guest = IsGuest == 0 ? a : b, house = IsHouse == 0 ? a : b;
            int order = Held[IsHouse].Order;
            Held[0] = a; Held[1] = b;
            if (Phase != Phase.Visit)
            {
                for (int i = 0; i < Foes.Length; i++) Foes[i].Speed = 0f;
                Guest.Speed = 0f;
                if (Phase != Phase.Between || (Pause -= dt) > 0f || Led) return;
                Visit = 1;
                Begin();
                Tell(Ev.Begin, Visit);
                return;
            }

            Time += dt;
            if (Time >= Rules.Seconds) { Time = Rules.Seconds; if (!Led) { Do(Act.Dead, 99f); Finish(How.Midnight); } return; }
            if (Visit == 1 && !Led && Settled()) { Finish(How.Settled); return; }

            var h = Host;
            h.Dread = Mathf.Min(Rules.Most, h.Dread + dt * Rate);
            h.Hop = Mathf.Max(0f, h.Hop - dt); h.Rang = Mathf.Min(999f, h.Rang + dt); h.Since = Mathf.Min(999f, h.Since + dt);
            for (int i = 0; i < h.Back.Length; i++) h.Back[i] = Mathf.Max(0f, h.Back[i] - dt);
            for (int i = 0; i < Locks.Length; i++) Locks[i] = Mathf.Max(0f, Locks[i] - dt);
            for (int i = 0; i < Darks.Length; i++) Darks[i] = Mathf.Max(0f, Darks[i] - dt);
            if (house.Room != (int)h.Room || house.Cam != h.Cam) Look(house.Room, house.Cam);
            if (house.Order != order) Play((Card)house.Card, house.Place);

            Move(guest);
            Strike();
            for (int i = 0; i < Foes.Length && Phase == Phase.Visit; i++)
            {
                if (!Foes[i].Here) continue;
                Foe(ref Foes[i], i);
                if (Foes[i].Mood == Mood.Dead && Foes[i].Left <= 0f) Foes[i] = default;
            }
        }

        /// <summary>Is there a key in that room?</summary>
        public bool HasKey(int room) { for (int i = 0; i < Loot.Length; i++) if (Loot[i] >= Sim.Loot.Key0 && (int)House.Spots[i].Room == room) return true; return false; }

        /// <summary>A clock somewhere in the house: there is always one key whose room they know. Which present it is in, and what waits there, it doesn't say.</summary>
        void Strike()
        {
            if (Phase != Phase.Visit || Guest.Count == Rules.Keys) { Lead = -1; return; }
            if (Lead >= 0) { if (HasKey(Lead)) return; Lead = -1; Chime = Rules.Chime; }
            if ((Chime -= dt) > 0f) return;
            int n = dice.Next(Rules.Keys - Guest.Count);
            for (int r = 0; r < House.Rooms; r++) if (HasKey(r) && n-- == 0) { Lead = r; break; }
            Chime = Rules.Chime;
            if (Lead >= 0) Tell(Ev.Chime, Guest.At, 0, 0, Lead);
        }

        /// <summary>The second guest can't catch up any more, or the first one can't be caught up with.</summary>
        bool Settled()
        {
            var first = Scores[0];
            if (first.How == How.Out) return Time > first.Time;
            return Guest.Count > first.Keys || Guest.Count == first.Keys && Time > first.Time;
        }

        void Finish(How how)
        {
            if (Led) return;
            Scores[Visit] = new Score { How = how, Keys = Guest.Count, Time = Time };
            Tell(Ev.End, (int)how);
            if (Visit == 0) { Phase = Phase.Between; Pause = Rules.Between; return; }
            Phase = Phase.Over;
            int by = Scores[1].Against(Scores[0]);
            Winner = by == 0 ? -1 : by > 0 ? First ^ 1 : First;
            Tell(Ev.Over, Winner + 1);
        }

        void Move(in Stick s)
        {
            var g = Guest;
            g.Wait = Mathf.Max(0f, g.Wait - dt); g.Hurt = Mathf.Max(0f, g.Hurt - dt); g.Held = Mathf.Max(0f, g.Held - dt); g.Forced = Mathf.Max(0f, g.Forced - dt);
            if (g.Away)
            {
                if ((g.Gone -= dt) > 0f) return;
                var d = House.Doors[g.Door];
                g.Room = d.Other(g.Room); g.At = House.At(d, g.Room, out g.A); g.Door = -1; g.Gone = 0f; g.Forced = 0f; g.Hurt = Mathf.Max(g.Hurt, 0.5f);
                g.Cam = House.ShotFor(g.Room, g.At);
                Seen |= 1 << (int)g.Room; Host.Bell = g.Room; Host.Rang = 0f;
                Tell(Ev.Enter, (int)g.Room);
            }
            else if (g.Act != Act.None)
            {
                g.Speed = 0f;
                if ((g.Acting -= dt) <= 0f)
                {
                    var was = g.Act;
                    g.Act = Act.None; g.Acting = 0f;
                    if (was == Act.Disarm && g.On < Traps.Length) { Tell(Ev.Click, Traps[g.On].At); Traps[g.On] = default; }
                    if (was == Act.Search) Found();
                    if (was == Act.Unlock) { if (Led) Do(Act.Unlock, dt); else Finish(How.Out); }
                }
            }
            else Walk(s);
            if (g.Away || Phase != Phase.Visit) return;
            g.Cam = g.Forced > 0f ? g.Angle : House.ShotFor(g.Room, g.At, g.Cam);
            if (!Warded(g.Room)) return;
            Candle -= dt;
            if (g.Hp < Rules.HealsTo) g.Hp = Mathf.Min(Rules.HealsTo, g.Hp + dt * Rules.Heals);
            if (Candle <= 0f) { Candle = 0f; Tell(Ev.Candle); }
        }

        /// <summary>Whom the pistol turns to by itself, or -1.</summary>
        int Target()
        {
            int best = -1;
            float least = 9f;
            for (int i = 0; i < Foes.Length; i++)
            {
                float l = (Foes[i].At - Guest.At).magnitude;
                if (Foes[i].Alive && Foes[i].Room == Guest.Room && l < least && House.Clear(Guest.Room, Guest.At, Foes[i].At, 0f, 1.1f)) { least = l; best = i; }
            }
            return best;
        }

        void Walk(in Stick s)
        {
            var g = Guest;
            bool aims = s.Aim && g.Held <= 0f;
            g.Aim = aims ? Mathf.Min(1f, g.Aim + dt * 5f) : Mathf.Max(0f, g.Aim - dt * 6f);
            float v = 0f, turn = s.Steer && Mathf.Abs(s.Move.x) > 0.15f ? -s.Move.x : 0f;
            if (s.Aim)
            {
                if (turn != 0f) g.A += turn * dt * 2.6f;
                else { int f = Target(); if (f >= 0) g.A = House.Turned(g.A, House.Angle(Foes[f].At - g.At), dt * 7f); }
            }
            else if (g.Held <= 0f)
            {
                float fast = s.Run ? Rules.Run : Rules.Walk;
                if (s.Steer) { g.A += turn * dt * (s.Run ? 3f : 2.7f); v = s.Move.y > 0.3f ? fast : s.Move.y < -0.3f ? -Rules.Back : 0f; }
                else if (s.Move.magnitude > 0.2f) { float to = House.Angle(s.Move); g.A = House.Turned(g.A, to, dt * 11f); v = fast * Mathf.Max(0f, Mathf.Cos(House.Off(to, g.A))); }
                g.At += House.Way(g.A) * (v * dt);
                House.Push(g.Room, ref g.At);
                if (v > 2.5f) Heard();
            }
            g.Speed = v;
            int foot = (int)g.Stride;
            g.Stride = (g.Stride + Mathf.Abs(v) * dt * (v > 2.5f ? 1.05f : 1.35f)) % 1000f;
            if (foot != (int)g.Stride) Tell(Ev.Foot, v > 2.5f ? 1 : 0);
            g.A = House.Off(0f, g.A + (s.About ? Mathf.PI : 0f));
            if (s.Fire) Fire();
            if (s.Use) Press();
            if (s.Drink && g.Tonics > 0 && g.Hp < Rules.Hp && g.Act == Act.None && !g.Away) { g.Tonics--; g.Hp = Mathf.Min(Rules.Hp, g.Hp + Rules.Tonic); Do(Act.Drink, Rules.Drink); Tell(Ev.Drink); }
            if (g.Held > 0f) return;
            for (int i = 0; i < Traps.Length; i++)
            {
                if (Traps[i].Id == 0 || Traps[i].Gift || Traps[i].Room != g.Room || (Traps[i].At - g.At).magnitude >= 0.36f) continue;
                Tell(Ev.Snap, Traps[i].At);
                Traps[i] = default;
                g.Held = Rules.Snare; g.Hurt = 0f;
                Harm(Rules.SnareHurts, g.At);
                g.Hurt = 0.3f;
                break;
            }
        }

        // ---------------------------------------------------------------- the monsters

        void Foe(ref Foe f, int me)
        {
            var b = f.Breed;
            var g = Guest;
            f.Hurt = Mathf.Max(0f, f.Hurt - dt); f.Left = Mathf.Max(-1f, f.Left - dt); f.Speed = 0f;
            bool done = f.Left <= 0f, here = f.Room == g.Room && !g.Away;
            var to = Vector2.zero;
            switch (f.Mood)
            {
                case Mood.Dead: return;
                case Mood.Rise: if (done) { f.Mood = Mood.Wait; f.Left = 0.4f; } return;
                case Mood.Through:
                    if (!done) return;
                    var through = House.Doors[f.Door];
                    f.Room = through.Other(f.Room); f.At = House.At(through, f.Room, out f.A); f.Mood = Mood.Walk; f.Left = 0f;
                    Tell(Ev.Follow, f.At, f.Door, 0, (int)f.Room);
                    return;
                case Mood.Rest: if (!done) return; f.Mood = Mood.Walk; break;
                case Mood.Windup:
                    if (here) f.A = House.Turned(f.A, House.Angle(g.At - f.At), dt * 2f);
                    if (f.Kind == Card.Hound && f.Left < 0.2f && (!here || (g.At - f.At).magnitude > 0.6f)) { f.Speed = 6f; f.At += House.Way(f.A) * (6f * dt); House.Push(f.Room, ref f.At); }
                    if (!done) return;
                    if (here && (g.At - f.At).magnitude < b.Reach + 0.12f && Mathf.Abs(House.Off(House.Angle(g.At - f.At), f.A)) < 1f) { Tell(Ev.Strike, f.At, (int)f.Kind); Harm(b.Hurts, f.At); }
                    f.Mood = Mood.Rest; f.Left = b.Rest;
                    return;
            }
            if (here)
            {
                if (f.Mood == Mood.Wait) { if (!done) return; f.Mood = Mood.Walk; f.Left = f.Kind == Card.Cook ? 0f : 0.6f; Tell(Ev.Wake, f.At, (int)f.Kind); }
                if (f.Left > 0f) { f.A = House.Turned(f.A, House.Angle(g.At - f.At), dt * 5f); return; }
                to = g.At;
            }
            else
            {
                if (f.Kind != Card.Cook) return;
                int shut = 0;
                for (int i = 0; i < House.Rooms; i++) if (Warded((Room)i)) shut |= 1 << i;
                var d = Nav.Route(f.Room, g.To, shut, null, out _);
                if (d == null) return;
                to = House.At(d, f.Room, 0.4f);
                if ((f.At - to).magnitude < 0.35f) { f.Mood = Mood.Through; f.Left = 1.5f; f.Door = d.Id; return; }
            }
            if (here && (g.At - f.At).magnitude < b.Reach * (f.Kind == Card.Hound ? 1.35f : 0.95f) && House.Clear(f.Room, f.At, g.At, 0f, 0.9f)) { f.Mood = Mood.Windup; f.Left = b.Windup; Tell(Ev.Windup, f.At, (int)f.Kind); return; }
            float way = House.Angle(Nav.Way(f.Room, f.At, to) - f.At);
            f.A = House.Turned(f.A, way, dt * (f.Kind == Card.Hound ? 7f : 4f));
            float v = b.Speed * (1f - f.Hurt * 2f) * Mathf.Max(0.15f, Mathf.Cos(Mathf.Min(1.5f, Mathf.Abs(House.Off(way, f.A)))));
            f.Speed = v; f.Stride = (f.Stride + v * dt * 1.3f) % 1000f;
            f.At += House.Way(f.A) * (v * dt);
            for (int i = 0; i < Foes.Length; i++)
            {
                if (i == me || !Foes[i].Alive || Foes[i].Room != f.Room) continue;
                var apart = f.At - Foes[i].At;
                float l = apart.magnitude;
                if (l < 0.6f && l > 1e-4f) f.At += apart / l * dt;
            }
            House.Push(f.Room, ref f.At);
        }
    }
}
