using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Quiet.Sim
{
    /// <summary>What a player does in one step.</summary>
    public struct Stick
    {
        /// <summary>x to the right, y forwards, as seen by whoever looks Yaw degrees to the right of the front door.</summary>
        public Vector2 Move;
        public float Yaw;
        public bool Throw, Take, Hold, Run, Sneak;
        /// <summary>1, 2 or 3: which pocket. 0: the same as before.</summary>
        public int Pick;

        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1 | 2 | 4 | 8 | 16;

        void Go(ref Press p) { p.Do(ref Throw); p.Do(ref Take); p.Do(ref Hold); p.Do(ref Pick, 2); p.Do(ref Run); p.Do(ref Sneak); p.Do(ref Move, 5); p.Turn(ref Yaw, 14); }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Player p) => new Stick { Yaw = p.Yaw, Sneak = p.Held.Sneak };
    }

    /// <summary>Everything that can be heard. Each of them is a word.</summary>
    public enum Snd
    {
        // Somebody's own
        Tap, Stomp, Creak, Breath, Pant, Gasp, Slip, Stamp,
        // What they have thrown
        Ding, Ring, Clack, Fft, Wind,
        // A book, for its owner alone
        Here,
        // The clock, and her
        Tick, Tock, Jingle, Hmm, Shh,
    }

    public static class Sounds
    {
        static readonly string[] words = { "tap", "stomp", "creak", "hh", "hh", "gasp", "slip", "stamp", "ding", "ring", "clack", "fft", "tick", "here", "tick", "tock", "jingle", "hmm", "shhh" };
        public const int Count = (int)Snd.Shh + 1;
        public static string Word(Snd s) => words[(int)s];
        public static bool Thrown(Snd s) => s >= Snd.Ding && s <= Snd.Wind;
        public static bool Hers(Snd s) => s >= Snd.Jingle;
        public static bool Feet(Snd s) => s == Snd.Tap || s == Snd.Stomp;
        public static bool Lungs(Snd s) => s == Snd.Breath || s == Snd.Pant;
    }

    public enum Ev
    {
        /// <summary>Something can be heard: see What.</summary>
        Noise,
        /// <summary>She has heard something of Who's. N: 1 and she lunges, 2 it was something thrown.</summary>
        Heard,
        /// <summary>Who has taken the book N.</summary>
        Took,
        /// <summary>Who has picked up, or thrown, the thing N. Thrown: at where it will land.</summary>
        Found, Threw,
        /// <summary>She has got Who, and the book N - 1 goes back on a shelf.</summary>
        Shush,
        /// <summary>Who is at the door again.</summary>
        Back,
        /// <summary>Who has won, or -1. N: 1 if it was midnight.</summary>
        Over,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>-1: neither of them.</summary>
        public int Who;
        public int N;
        public Snd What;
        public Vector2 At;
        /// <summary>A noise: how far off she hears it.</summary>
        public float Loud;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who + 1 << 3 | N << 5 | (int)What << 9 | Mathf.RoundToInt(Loud * 10f) << 14;
            t.Do(ref all);
            Kind = (Ev)(all & 7); Who = Mathf.Min(1, (all >> 3 & 3) - 1); N = all >> 5 & 15; What = (Snd)Mathf.Min(all >> 9 & 31, Sounds.Count - 1); Loud = (all >> 14 & 255) * 0.1f;
            t.Do(ref At);
        }
    }

    public enum Doing { Nothing, Taking, Stamping }

    public sealed class Player
    {
        public readonly int Who;
        public Vector2 At;
        /// <summary>Degrees, 0 towards the front door: which way the body is turned, and which way they look.</summary>
        public float Turn, Yaw;
        public float Speed;
        /// <summary>1 is a full chest. Gasping: how long it can't be held.</summary>
        public float Breath = 1f, Gasping;
        public bool Holding;
        /// <summary>How long they are still out after a shush.</summary>
        public float Out;
        public Doing Doing;
        /// <summary>How far they are with it, 0 to 1. Charge: with a throw.</summary>
        public float Busy, Charge;
        /// <summary>Which book they could take now, or -1. AtDesk: they could stamp.</summary>
        public int Book = -1;
        public bool AtDesk;
        public int Stamps, Shushes;
        public readonly Thing[] Bag = new Thing[Rules.Pockets];
        public int Pick;
        /// <summary>Since she could last have heard them.</summary>
        public float Heard = 9f;
        /// <summary>For their legs: how many strides they have taken.</summary>
        public float Stride;
        public Stick Held;
        internal float Step, Puff;
        internal int Board = -1;

        public Player(int who) { Who = who; }

        public int Carries { get { int n = 0; foreach (var t in Bag) if (t != Thing.None) n++; return n; } }
        public Thing Ready => Bag[Pick];
        public bool Aiming => Charge > 0f && Out <= 0f;
        /// <summary>0 sneaking, 1 walking, 2 running.</summary>
        public int Gait => Speed > Rules.Walk + 0.3f ? 2 : Speed > Rules.Sneak + 0.2f ? 1 : 0;

        /// <summary>Where it would land if they let go now.</summary>
        public Vector2 Mark => Hall.Floor(At + Hall.Way(Yaw) * Mathf.Lerp(Rules.Short, Rules.Of(Ready).Far, Charge));

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Turn); t.Do(ref Yaw); t.Do(ref Breath); t.Do(ref Puff); t.Do(ref Step); t.Do(ref Stride); t.Do(ref Heard);
            int bag = (int)Bag[0] | (int)Bag[1] << 3 | (int)Bag[2] << 6 | Pick << 9 | (int)Doing << 11 | Book + 1 << 13 | Stamps << 17 | (AtDesk ? 1 << 20 : 0) | (Holding ? 1 << 21 : 0);
            t.Do(ref bag);
            for (int i = 0; i < 3; i++) Bag[i] = (Thing)Mathf.Min(bag >> i * 3 & 7, (int)Thing.Plane);
            Pick = Mathf.Min(bag >> 9 & 3, Rules.Pockets - 1); Doing = (Doing)Mathf.Min(bag >> 11 & 3, 2); Book = Mathf.Min((bag >> 13 & 15) - 1, Rules.Books * 2 - 1); Stamps = bag >> 17 & 7; AtDesk = (bag >> 20 & 1) != 0; Holding = (bag >> 21 & 1) != 0;
            t.Do(ref Shushes); t.Do(ref Board);
            t.Open();
            t.Rare(ref Speed); t.Rare(ref Gasping); t.Rare(ref Out); t.Rare(ref Busy); t.Rare(ref Charge);
            t.Rare(ref Held.Move); t.Rare(ref Held.Yaw); t.Rare(ref Held.Throw); t.Rare(ref Held.Take); t.Rare(ref Held.Hold); t.Rare(ref Held.Run); t.Rare(ref Held.Sneak);
            float pick = Held.Pick; t.Rare(ref pick); Held.Pick = (int)pick;
            t.Close();
        }
    }

    public enum Mood { Wander, Seek, Lunge, Listen, Shush }

    /// <summary>She can't see. She goes for whatever is loudest from where she stands.</summary>
    public sealed class Librarian
    {
        public Vector2 At = new Vector2(0f, -7.2f), To = new Vector2(0f, -7f);
        public float Turn;
        public Mood Mood;
        /// <summary>How fast she goes, and how far she has gone.</summary>
        public float Pace, Glide;
        /// <summary>For how she holds herself, 0 to 1: reaching out, and with a hand at her ear.</summary>
        public float Reach, Ear;
        internal float Wait, Score, Since = 99f, Stuck, Hum = 2f;

        public bool After => Mood == Mood.Seek || Mood == Mood.Lunge || Mood == Mood.Listen;

        public void Sync(Tape t)
        {
            int mood = (int)Mood;
            t.Do(ref mood); Mood = (Mood)Mathf.Clamp(mood, 0, (int)Mood.Shush);
            t.Do(ref At); t.Do(ref To); t.Do(ref Turn); t.Do(ref Pace); t.Do(ref Glide); t.Do(ref Reach); t.Do(ref Ear);
            t.Do(ref Wait); t.Do(ref Score); t.Do(ref Since); t.Do(ref Stuck); t.Do(ref Hum);
        }
    }

    public struct Book
    {
        /// <summary>Which of Rules.Titles.</summary>
        public int Title;
        /// <summary>Which of Hall.Places it stands at, if it is there at all. Otherwise its owner has it, as their Nth.</summary>
        public int Place, Nth;
        public bool There;
        /// <summary>Until it whispers again.</summary>
        public float Call;

        public void Sync(Tape t)
        {
            int all = Title | Place << 4 | Nth << 11 | (There ? 1 << 15 : 0);
            t.Do(ref all);
            Title = Mathf.Min(all & 15, Rules.Titles.Length - 1); Place = Mathf.Min(all >> 4 & 127, Hall.Places.Length - 1); Nth = all >> 11 & 15; There = (all >> 15 & 1) != 0;
            t.Do(ref Call);
        }
    }

    /// <summary>Something in the air, or making its noise.</summary>
    public struct Flying
    {
        public Thing Thing;
        public int Who;
        public Vector2 From, At;
        /// <summary>Since it was thrown, and how long it takes to get there.</summary>
        public float Age, Time;
        public int Left;
        public float Next;
        /// <summary>Since it last went off.</summary>
        public float Rang;
        public bool Down => Age >= Time;

        public void Sync(Tape t)
        {
            int all = (int)Thing | Who << 3 | Left << 4;
            t.Do(ref all);
            Thing = (Thing)Mathf.Min(all & 7, (int)Thing.Plane); Who = all >> 3 & 1; Left = all >> 4 & 15;
            if (Thing == Thing.None) { if (!t.Writing) this = default; return; }
            t.Do(ref From); t.Do(ref At); t.Do(ref Age); t.Do(ref Time); t.Do(ref Next); t.Do(ref Rang);
        }
    }

    /// <summary>A whole night in the library, in steps of a sixtieth of a second. Nothing here knows about the screen. The same seed and the same two sticks always give the same night.</summary>
    public sealed class Match : ITold<Event>
    {
        const float dt = Rules.Frame;

        public readonly Player[] P = { new Player(0), new Player(1) };
        public readonly Librarian Her = new Librarian();
        /// <summary>The first four are player 1's, the rest player 2's.</summary>
        public readonly Book[] Books = new Book[Rules.Books * 2];
        /// <summary>What lies at each of Hall.Spots, and how long until there is something again.</summary>
        public readonly Thing[] Loose = new Thing[Hall.Spots.Count];
        readonly float[] back = new float[Hall.Spots.Count];
        public readonly Flying[] Thrown = new Flying[8];
        readonly Dice dice;

        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        public float Time => Mathf.Min(tick * dt, Rules.Seconds);
        public float Left => Rules.Seconds - Time;
        public bool Over;
        /// <summary>It struck midnight before anybody got out.</summary>
        public bool Midnight;
        /// <summary>-1: a draw.</summary>
        public int Winner = -1;
        /// <summary>This isn't the host's game, so it doesn't decide when it is over.</summary>
        public bool Led;

        public Match(int seed)
        {
            dice = new Dice(seed);
            for (int i = 0; i < 2; i++)
            {
                var p = P[i];
                p.At = Hall.Doors[i]; p.Turn = p.Yaw = p.Held.Yaw = 180f; p.Puff = 1f + i;
                p.Bag[0] = Thing.Bell; p.Bag[1] = i == 0 ? Thing.Alarm : Thing.Stapler; p.Bag[2] = Thing.Plane;
            }
            var titles = new List<int>();
            for (int i = 0; i < Rules.Titles.Length; i++) titles.Add(i);
            // Four each, and as far from the doors for the one as for the other: what stands on the left for one of them stands on the right for the other
            for (int k = 0; k < Rules.Books; k++)
            {
                int at;
                bool near;
                do
                {
                    at = dice.Next(Hall.Places.Length);
                    near = Hall.Places[at].At.x > 0f;
                    for (int i = 0; i < k; i++) near |= (Hall.Places[Books[i].Place].At - Hall.Places[at].At).magnitude < 3f || (Hall.Places[Books[i].Place].At - Hall.Places[Across(at)].At).magnitude < 3f;
                } while (near);
                bool flip = dice.Next(2) == 0;
                for (int i = 0; i < 2; i++)
                {
                    int t = dice.Next(titles.Count);
                    Books[i * Rules.Books + k] = new Book { Title = titles[t], Place = flip == (i == 0) ? at : Across(at), There = true, Call = 1.5f + k * 1.3f + i * 0.4f };
                    titles.RemoveAt(t);
                }
            }
            for (int i = 0; i < Loose.Length; i++) Loose[i] = Any();
        }

        /// <summary>The same shelf on the other side of the carpet.</summary>
        static int Across(int place)
        {
            var p = Hall.Places[place];
            for (int i = 0; i < Hall.Places.Length; i++) if (Mathf.Abs(Hall.Places[i].At.x + p.At.x) < 0.01f && Mathf.Abs(Hall.Places[i].Stand.y - p.Stand.y) < 0.01f) return i;
            return place;
        }

        public static int Owner(int book) => book / Rules.Books;
        public int Got(int who) { int n = 0; for (int i = 0; i < Rules.Books; i++) if (!Books[who * Rules.Books + i].There) n++; return n; }
        /// <summary>At midnight the most books win, and then whoever was shushed less often.</summary>
        public int Worth(int who) => Got(who) * 1000 - P[who].Shushes;
        public int Ahead => Worth(0) == Worth(1) ? -1 : Worth(0) > Worth(1) ? 0 : 1;

        public void Sync(Tape t)
        {
            t.Do(ref tick);
            int bits = (Over ? 1 : 0) | (Midnight ? 2 : 0) | Winner + 1 << 2;
            t.Do(ref bits);
            Over = (bits & 1) != 0; Midnight = (bits & 2) != 0; Winner = Mathf.Min((bits >> 2 & 3) - 1, 1);
            dice.Sync(t);
            foreach (var p in P) p.Sync(t);
            Her.Sync(t);
            for (int i = 0; i < Books.Length; i++) Books[i].Sync(t);
            int loose = 0;
            for (int i = 0; i < Loose.Length; i++) loose |= (int)Loose[i] << i * 3;
            t.Do(ref loose);
            for (int i = 0; i < Loose.Length; i++) { Loose[i] = (Thing)Mathf.Min(loose >> i * 3 & 7, (int)Thing.Plane); t.Do(ref back[i]); }
            for (int i = 0; i < Thrown.Length; i++) Thrown[i].Sync(t);
            Moments.Sync(t);
        }

        float Luck() => (float)dice.NextDouble();
        Thing Any() => Thing.Bell + dice.Next(4);

        void Tell(in Event e) { Events.Add(e); Moments.Add(e); }
        void Tell(Ev kind, int who, int n = 0, Vector2 at = default) => Tell(new Event { Kind = kind, Who = who, N = n, At = at });

        // ---------------------------------------------------------------- what can be heard

        /// <summary>Something makes a sound. quiet: not one that she cares about.</summary>
        void Noise(Snd what, Vector2 at, float loud, int who, bool quiet = false, int n = 0)
        {
            Tell(new Event { Kind = Ev.Noise, What = what, Who = who, At = at, Loud = loud, N = n });
            if (quiet) return;
            bool thrown = Sounds.Thrown(what);
            if (who >= 0 && !thrown) P[who].Heard = 0f;
            float far = (at - Her.At).magnitude;
            if (far >= loud || Her.Mood == Mood.Shush) return;
            float score = loud / (far + 1.2f) + (thrown ? 0.4f : 0f), before = Her.Score * Mathf.Max(0f, 1f - Her.Since * 0.16f);
            if (score <= before * 0.85f) return; // she's after something louder
            var was = Her.Mood;
            Her.Score = score; Her.Since = 0f; Her.To = at; Her.Wait = 0f; Her.Stuck = 0f;
            Her.Mood = far < Rules.Lunge && score > Rules.LungeAt ? Mood.Lunge : Mood.Seek;
            if (was != Her.Mood || thrown) Tell(Ev.Heard, who, (Her.Mood == Mood.Lunge ? 1 : 0) | (thrown ? 2 : 0), at);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            if (Over) { foreach (var p in P) { p.Speed = 0f; p.Charge = 0f; } Her.Pace = 0f; return; }
            Move(P[0], a);
            if (!Over) Move(P[1], b);
            if (!Over) Things();
            if (!Over) Hunt();
            int second = tick / 60;
            if (tick % 120 == 0) Noise(second % 4 == 0 ? Snd.Tick : Snd.Tock, Hall.Clock, 4f, -1, true);
            for (int i = 0; i < Books.Length; i++)
                if (Books[i].There && (Books[i].Call -= dt) < 0f) { Books[i].Call = Rules.CallEvery; Noise(Snd.Here, Hall.Places[Books[i].Place].Stand, Rules.Call, Owner(i), true, i); }
            if (!Over && !Led && tick * dt >= Rules.Seconds) { Midnight = true; Finish(Ahead); }
        }

        void Finish(int who) { Over = true; Winner = who; Tell(Ev.Over, who, Midnight ? 1 : 0, who < 0 ? Hall.Desk : P[who].At); }

        static float Towards(float degrees, float to, float by) => Mathf.MoveTowardsAngle(degrees, to, by);

        void Move(Player p, Stick s)
        {
            var was = p.Held;
            p.Held = s;
            p.Heard = Mathf.Min(9f, p.Heard + dt);
            p.Speed = 0f;
            if (p.Out > 0f)
            {
                p.Charge = 0f;
                if ((p.Out -= dt) > 0f) return;
                p.Out = 0f; p.At = Hall.Doors[p.Who]; p.Turn = 180f; p.Breath = 1f; p.Gasping = 0f;
                Tell(Ev.Back, p.Who, 0, p.At);
                return;
            }
            p.Yaw = s.Yaw;
            bool runs = s.Run && !s.Sneak && !s.Hold;

            // Breath
            p.Gasping = Mathf.Max(0f, p.Gasping - dt);
            p.Holding = s.Hold && p.Gasping <= 0f && p.Breath > 0f;
            if (p.Holding)
            {
                if ((p.Breath -= dt / Rules.Lungs) <= 0f) { p.Breath = 0f; p.Gasping = Rules.Gasping; p.Holding = false; Noise(Snd.Gasp, p.At, Rules.Gasp, p.Who); }
            }
            else
            {
                p.Breath = Mathf.Min(1f, p.Breath + dt / Rules.Lungs * Rules.Rest);
                bool pants = runs && s.Move.sqrMagnitude > 0.01f;
                if ((p.Puff -= dt) < 0f) { p.Puff = Rules.BreathEvery * (pants ? 0.5f : 1f); Noise(pants ? Snd.Pant : Snd.Breath, p.At, pants ? Rules.Pant : Rules.Breath, p.Who); }
            }

            // What they can do here
            p.Book = -1;
            int got = Got(p.Who);
            for (int i = p.Who * Rules.Books; i < (p.Who + 1) * Rules.Books; i++) if (Books[i].There && (Hall.Places[Books[i].Place].Stand - p.At).magnitude < Rules.Near) p.Book = i;
            p.AtDesk = got == Rules.Books && (p.At - Hall.Desk).magnitude < Rules.Desk;
            var can = p.Book >= 0 ? Doing.Taking : p.AtDesk ? Doing.Stamping : Doing.Nothing;
            bool busy = s.Take && can != Doing.Nothing;
            if (!busy) { p.Doing = Doing.Nothing; p.Busy = 0f; }
            else
            {
                if (p.Doing != can) { p.Doing = can; p.Busy = 0f; }
                p.Busy += dt / (can == Doing.Taking ? Rules.Take : Rules.Check);
                p.Turn = Towards(p.Turn, can == Doing.Taking ? Hall.Places[Books[p.Book].Place].Turn + 180f : 180f, dt * 690f);
                if (p.Busy >= 1f)
                {
                    p.Busy = 0f;
                    if (can == Doing.Taking)
                    {
                        Books[p.Book].There = false; Books[p.Book].Nth = got;
                        Noise(Snd.Slip, p.At, Rules.Slip, p.Who);
                        Tell(Ev.Took, p.Who, p.Book, p.At);
                        p.Book = -1; p.Doing = Doing.Nothing;
                    }
                    else
                    {
                        p.Stamps = Mathf.Min(p.Stamps + 1, Rules.Books);
                        Noise(Snd.Stamp, Hall.Stamp, Rules.Stamp, p.Who);
                        if (p.Stamps >= Rules.Books && !Led) { Finish(p.Who); return; }
                    }
                }
            }

            // Pockets
            if (s.Pick > 0 && s.Pick <= Rules.Pockets) p.Pick = s.Pick - 1;
            if (s.Throw && p.Ready != Thing.None) p.Charge = Mathf.Min(1f, p.Charge + dt / Rules.Charge);
            else
            {
                if (p.Charge > 0f && p.Ready != Thing.None && !s.Throw) Toss(p);
                p.Charge = 0f;
            }
            if (p.Carries < Rules.Pockets)
                for (int i = 0; i < Loose.Length; i++)
                {
                    if (Loose[i] == Thing.None || (Hall.Spots[i] - p.At).magnitude >= Rules.Pick) continue;
                    int slot = p.Bag[p.Pick] == Thing.None ? p.Pick : System.Array.IndexOf(p.Bag, Thing.None);
                    p.Bag[slot] = Loose[i];
                    Tell(Ev.Found, p.Who, (int)Loose[i], p.At);
                    Loose[i] = Thing.None; back[i] = Rules.Restock;
                    break;
                }

            // Feet
            var way = Hall.Way(s.Yaw) * s.Move.y + Hall.Way(s.Yaw + 90f) * s.Move.x;
            bool walks = !busy && way.sqrMagnitude > 0.01f;
            float went = 0f;
            if (walks)
            {
                way = way.normalized;
                float pace = s.Hold || s.Sneak || p.Charge > 0f ? Rules.Sneak : runs ? Rules.Run : Rules.Walk;
                if (p.Holding) pace *= Rules.Held;
                var to = Hall.Keep(p.At + way * (pace * dt), Rules.Wide);
                went = (to - p.At).magnitude;
                p.At = to; p.Speed = pace;
                if (p.Charge <= 0f) p.Turn = Towards(p.Turn, Hall.Turn(way), dt * 630f);
            }
            if (p.Charge > 0f) p.Turn = Towards(p.Turn, s.Yaw, dt * 800f);
            int gait = p.Gait;
            p.Stride = Mathf.Repeat(p.Stride + went / (gait == 2 ? 2.5f : gait == 1 ? 1.5f : 1f), 64f);
            p.Step += went / (gait == 2 ? Rules.StepRun : gait == 1 ? Rules.StepWalk : 1f);
            if (p.Step > 1f) { p.Step -= 1f; if (gait > 0) Noise(gait == 2 ? Snd.Stomp : Snd.Tap, p.At, gait == 2 ? Rules.Stomp : Rules.Tap, p.Who); }
            int board = -1;
            for (int i = 0; i < Hall.Creaks.Count; i++) if ((Hall.Creaks[i] - p.At).magnitude < Hall.CreakWide) board = i;
            if (board >= 0 && board != p.Board) Noise(Snd.Creak, Hall.Creaks[board], gait > 0 ? Rules.Creak : Rules.CreakSneak, p.Who);
            p.Board = board;
        }

        void Toss(Player p)
        {
            var what = p.Ready;
            var to = p.Mark;
            p.Bag[p.Pick] = Thing.None;
            for (int i = 0; i < Rules.Pockets && p.Ready == Thing.None; i++) p.Pick = (p.Pick + 1) % Rules.Pockets; // on to the next one, if there is any
            int slot = 0;
            for (int i = 0; i < Thrown.Length; i++) { if (Thrown[i].Thing == Thing.None) { slot = i; break; } if (Thrown[i].Age > Thrown[slot].Age) slot = i; }
            var r = Rules.Of(what);
            Thrown[slot] = new Flying { Thing = what, Who = p.Who, From = p.At, At = to, Time = 0.35f + (to - p.At).magnitude / r.Fast, Left = r.Times, Next = r.Wait, Rang = 9f };
            Tell(Ev.Threw, p.Who, (int)what, to);
        }

        void Things()
        {
            for (int i = 0; i < Thrown.Length; i++)
            {
                if (Thrown[i].Thing == Thing.None) continue;
                var f = Thrown[i];
                var r = Rules.Of(f.Thing);
                bool flew = !f.Down;
                f.Age += dt; f.Rang = Mathf.Min(9f, f.Rang + dt);
                if (f.Down)
                {
                    if (flew && r.Wait > 0f) Noise(Snd.Wind, f.At, 2f, f.Who);
                    if (f.Left > 0 && (f.Next -= dt) <= 0f) { f.Left--; f.Next = r.Every; f.Rang = 0f; Noise(r.Sound, f.At, r.Loud, f.Who, false, f.Left); }
                    if (f.Left == 0 && f.Age > f.Time + Rules.Lies) f = default;
                }
                Thrown[i] = f;
            }
            for (int i = 0; i < Loose.Length; i++) if (Loose[i] == Thing.None && (back[i] -= dt) <= 0f) { back[i] = 0f; Loose[i] = Any(); }
        }

        // ---------------------------------------------------------------- her

        /// <summary>One step of the way. True if she is there.</summary>
        bool Walk(float pace, float near)
        {
            var h = Her;
            if ((h.To - h.At).magnitude < near) return true;
            var way = Hall.Go(h.At, h.To);
            float to = Hall.Turn(way);
            h.Turn = Towards(h.Turn, to, dt * (h.Mood == Mood.Lunge ? 515f : 206f));
            float v = pace * Mathf.Max(0.15f, Mathf.Cos(Mathf.DeltaAngle(h.Turn, to) * Mathf.Deg2Rad));
            h.At = Hall.Keep(h.At + way * (v * dt), 0.34f);
            h.Pace = v; h.Glide = Mathf.Repeat(h.Glide + v * dt, 1000f);
            return false;
        }

        void Hunt()
        {
            var h = Her;
            float fast = 1f + Rules.HerFaster * Time / Rules.Seconds;
            h.Since = Mathf.Min(99f, h.Since + dt);
            h.Pace = 0f;
            void Hands(float reach, float by, float ear) { h.Reach = Mathf.MoveTowards(h.Reach, reach, by * dt); h.Ear = Mathf.MoveTowards(h.Ear, ear, 3f * dt); }
            switch (h.Mood)
            {
                case Mood.Wander:
                    Hands(0f, 2f, h.Wait > 0f ? 0.6f : 0f);
                    if (h.Wait > 0f) h.Wait -= dt;
                    else if (Walk(Rules.HerWalk * fast, 0.5f))
                    {
                        h.Wait = 0.8f + Luck() * 1.6f;
                        var near = P[dice.Next(2)].At; // she has a feeling where they are
                        for (int n = 0; n < 30; n++)
                        {
                            h.To = new Vector2((Luck() * 2f - 1f) * 11f, (Luck() * 2f - 1f) * 8.4f);
                            if (Luck() < 0.35f) h.To = h.To * 0.4f + near * 0.6f;
                            if (Hall.Free(h.To)) break;
                        }
                    }
                    break;
                case Mood.Seek:
                case Mood.Lunge:
                    bool lunge = h.Mood == Mood.Lunge;
                    Hands(lunge ? 1f : 0f, lunge ? 5f : 2f, lunge ? 0f : 0.8f);
                    if (!Walk((lunge ? Rules.HerLunge : Rules.HerSeek) * fast, lunge ? 0.55f : 0.7f)) { h.Stuck = h.Pace < 0.1f ? h.Stuck + dt : 0f; if (h.Stuck < (lunge ? 0.8f : 1.5f)) break; }
                    h.Mood = Mood.Listen; h.Wait = Rules.Listen * (lunge ? 0.8f : 1f); h.Stuck = 0f;
                    break;
                case Mood.Listen:
                    Hands(0.25f, 2f, 1f);
                    h.Turn += Mathf.Sin(tick * dt * 1.7f) * dt * 29f;
                    if ((h.Wait -= dt) < 0f) { h.Mood = Mood.Wander; h.Score = 0f; h.Wait = 0.3f; h.To = h.At; }
                    break;
                case Mood.Shush:
                    Hands(0f, 4f, 1f);
                    if ((h.Wait -= dt) < 0f) { h.Mood = Mood.Wander; h.Score = 0f; h.Wait = 0f; h.To = new Vector2(0f, -7f); }
                    break;
            }
            if ((h.Hum -= dt) < 0f)
            {
                bool goes = h.Pace > 0.2f;
                h.Hum = h.Mood == Mood.Lunge ? 0.45f : goes ? 1.25f : 2.2f;
                Noise(goes ? Snd.Jingle : Snd.Hmm, h.At, goes ? 3.4f : 2.2f, -1, true);
            }
            if (h.Mood == Mood.Shush) return;
            // Her hands close on whoever she hears
            Player got = null;
            float least = h.Mood == Mood.Lunge ? Rules.Reach * Rules.Arms : Rules.Reach;
            foreach (var p in P)
            {
                float d = (p.At - h.At).magnitude;
                if (p.Out > 0f || p.Heard >= Rules.Fresh || d >= least) continue;
                least = d; got = p;
            }
            if (got != null) Shush(got);
        }

        void Shush(Player p)
        {
            var h = Her;
            p.Out = Rules.Out; p.Shushes++; p.Doing = Doing.Nothing; p.Busy = 0f; p.Stamps = 0; p.Charge = 0f; p.Speed = 0f; p.Holding = false;
            h.Turn = Hall.Turn(p.At - h.At); h.Mood = Mood.Shush; h.Wait = Rules.Out;
            int lost = -1;
            for (int i = p.Who * Rules.Books; i < (p.Who + 1) * Rules.Books; i++) if (!Books[i].There && (lost < 0 || Books[i].Nth > Books[lost].Nth)) lost = i;
            if (lost >= 0)
            {
                int to = 0;
                for (int n = 0; n < 40; n++)
                {
                    to = dice.Next(Hall.Places.Length);
                    bool no = (Hall.Places[to].Stand - p.At).magnitude < Rules.Away;
                    foreach (var b in Books) no |= b.There && b.Place == to;
                    if (!no) break;
                }
                Books[lost].Place = to; Books[lost].There = true; Books[lost].Call = 3f; Books[lost].Nth = 0;
            }
            Noise(Snd.Shh, h.At, 7f, -1, true);
            Tell(Ev.Shush, p.Who, lost + 1, p.At);
        }
    }
}
