using Foresight;
using UnityEngine;

namespace Robed.Sim
{
    /// <summary>What a player presses, in one number.</summary>
    public struct Keys
    {
        public const int Light = 1, Heavy = 2, Guard = 4, Dodge = 8, Focus = 16, Take = 32;
        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 63;

        public int Buttons;
        /// <summary>x to their right, y towards the rival. Length up to 1.</summary>
        public Vector2 Way;
        /// <summary>Before the first round: the robe they want, and whether that is settled.</summary>
        public int Robe;
        public bool Ready;

        public bool Has(int button) => (Buttons & button) != 0;

        const float Fine = 15f;
        static int Step(float v) => Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * Fine) + (int)Fine;

        public int Pack() => Buttons & 63 | Step(Way.x) << 6 | Step(Way.y) << 11 | (Robe & 3) << 16 | (Ready ? 1 << 18 : 0);
        public static Keys Unpack(long all)
        {
            int x = Mathf.Min(30, (int)(all >> 6 & 31)), y = Mathf.Min(30, (int)(all >> 11 & 31));
            return new Keys { Buttons = (int)(all & 63), Way = new Vector2(x - Fine, y - Fine) / Fine, Robe = (int)(all >> 16 & 3), Ready = (all >> 18 & 1) != 0 };
        }
        /// <summary>Nothing pressed, the same robe.</summary>
        public static int Idle(Fighter p) => new Keys { Robe = p.Robe, Ready = p.Ready }.Pack();
    }

    public enum Phase { Dress, Intro, Fight, Over }
    public enum Act { Idle, Guard, Shaken, Parry, Avoid, Dodge, Charge, Attack, Hurt, Parried, Down, Broken, Take, Taken, Dead, Rise, Win }
    /// <summary>The ways out of a blow's way. Only a hop clears a low one, and only that.</summary>
    public enum Way { Duck, Right, Left, Hop }

    /// <summary>What has just happened.</summary>
    public enum Ev
    {
        /// <summary>A robe is settled, and they begin.</summary>
        Ready, Intro, Fight,
        /// <summary>A blow is on its way. N is the Move.</summary>
        Swing,
        /// <summary>It landed. Who was hit; N is the Move, More how hard: 0, 1, and 2 for the last blow of a takedown.</summary>
        Hit,
        /// <summary>On their guard; through it; or turned aside just in time.</summary>
        Block, Crush, Parry,
        /// <summary>Somebody ducks, weaves or hops, whether anything comes or not. N is the Way.</summary>
        Avoid,
        /// <summary>And it did come. N: how many in a row. More: 1 at the last moment, 2 with a dash.</summary>
        Missed,
        Dash,
        /// <summary>Their structure has given way.</summary>
        Break,
        /// <summary>Thrown against the edge of the stage.</summary>
        Edge,
        Take, Fall, Rise, Wave, Focus,
        /// <summary>Who won, or -1.</summary>
        Won,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N, More;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who + 1 << 5 | N << 7 | More << 13;
            t.Do(ref what);
            t.Do(ref At);
            Kind = (Ev)(what & 31); Who = (what >> 5 & 3) - 1; N = what >> 7 & 63; More = what >> 13;
        }
    }

    public sealed class Fighter
    {
        public readonly int I;
        public float X, Z;
        /// <summary>Which way they face, in radians: 0 is along z, and it grows towards x.</summary>
        public float Face;
        /// <summary>How they are being thrown, and how they walk.</summary>
        public float VX, VZ, MX, MZ;
        public Act Act;
        /// <summary>Seconds since that began, how long it lasts if that varies, and how many there have been.</summary>
        public float T, For;
        public int N;
        public float Hp = Rules.Health, Max = Rules.Health, Strain, Focus = Rules.FirstFocus;
        public int Falls, Robe;
        public bool Ready;

        /// <summary>The blow under way; whether it has landed; how far it steps in, and has so far.</summary>
        public Move Move;
        public bool Landed;
        public float Go, Gone;
        /// <summary>What they have pressed in this string: see Rules.String.</summary>
        public int Presses;
        /// <summary>A button that is still waiting for its turn, and how long. Back and then forward came before it.</summary>
        public int Next;
        public float NextFor;
        public bool Lunge;

        /// <summary>Seconds left: to parry, before a guard raised again is a good one, before the strain eases, and of back, and back and forward.</summary>
        public float Parry, Spam, Tired, BackFor, LungeFor;
        /// <summary>How they dodge, and whether something has missed them because of it.</summary>
        public Way Way;
        public bool Clean, Late, Other;
        /// <summary>The stick has been used for a dodge already; and has moved since that began.</summary>
        public bool Spent, Fresh;
        /// <summary>Blows that have missed them in a row.</summary>
        public int Flow;
        /// <summary>Which way a dash goes; how long they have run; how far a charge is, 0 to 1.</summary>
        public float Dash, Run, Charge;
        /// <summary>Hurt: how. Side: which way the head goes, or the parrying hand. Take: which one, and how many blows of it have landed.</summary>
        public Pain Pain;
        public int Side, Which, Blows;
        public bool Waved;
        public int Held;

        internal Vector2 Stick => Vector2.ClampMagnitude(Keys.Unpack(Held).Way, 1f);
        internal bool GuardHeld => (Held & Keys.Guard) != 0;
        internal bool HeavyHeld => (Held & Keys.Heavy) != 0;
        internal bool DodgeHeld => (Held & Keys.Dodge) != 0;
        internal bool FocusHeld => (Held & Keys.Focus) != 0;

        public Fighter(int i) { I = i; Robe = i; }

        public bool Free => Act == Act.Idle || Act == Act.Guard || Act == Act.Shaken;
        public Blow Blow => Rules.Of(Move);
        public Vector3 At => new Vector3(X, 0f, Z);

        public void Sync(Tape t)
        {
            t.Do(ref X); t.Do(ref Z); t.Do(ref Face); t.Do(ref T); t.Do(ref Hp); t.Do(ref Focus); t.Do(ref Held);
            int what = (int)Act | (int)Move << 5 | Falls << 9 | Robe << 11 | (int)Way << 13 | (int)Pain << 15 | Side + 1 << 18 | Which << 20 | Blows << 21;
            t.Do(ref what);
            Act = (Act)(what & 31); Move = (Move)(what >> 5 & 15); Falls = what >> 9 & 3; Robe = what >> 11 & 3; Way = (Way)(what >> 13 & 3); Pain = (Pain)(what >> 15 & 7);
            Side = (what >> 18 & 3) - 1; Which = what >> 20 & 1; Blows = what >> 21 & 3;
            t.Do(ref N);
            float less = Rules.Health - Max;
            t.Open();
            t.Rare(ref VX); t.Rare(ref VZ); t.Rare(ref MX); t.Rare(ref MZ); t.Rare(ref For); t.Rare(ref Strain); t.Rare(ref less); t.Rare(ref Go); t.Rare(ref Gone);
            Rare(t, ref Presses); Rare(t, ref Next); t.Rare(ref NextFor); t.Rare(ref Lunge);
            t.Rare(ref Parry); t.Rare(ref Spam); t.Rare(ref Tired); t.Rare(ref BackFor); t.Rare(ref LungeFor);
            t.Close();
            Max = Rules.Health - less;
            t.Open();
            t.Rare(ref Dash); t.Rare(ref Run); t.Rare(ref Charge); Rare(t, ref Flow);
            t.Rare(ref Ready); t.Rare(ref Landed); t.Rare(ref Clean); t.Rare(ref Late); t.Rare(ref Other); t.Rare(ref Spent); t.Rare(ref Fresh); t.Rare(ref Waved);
            t.Close();
        }

        static void Rare(Tape t, ref int v) { float f = v; t.Rare(ref f); v = (int)f; }
    }

    /// <summary>
    /// The whole fight. The same buttons always give the same fight, and Sync has all of it: that is what makes it playable over a line
    /// (see Online.cs). Both can do exactly the same; only their robes differ.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public const int Kept = 14;

        public int Tick { get; private set; }
        public readonly Fighter[] P = { new Fighter(0) { X = -Rules.Start, Face = Mathf.PI / 2f }, new Fighter(1) { X = Rules.Start, Face = -Mathf.PI / 2f } };
        public Phase Phase;
        /// <summary>Seconds since this phase began.</summary>
        public float Since;
        /// <summary>Seconds on the clock.</summary>
        public float Left = Rules.Seconds;
        /// <summary>Seconds left: of standing still after a blow, and of slow motion.</summary>
        public float Stop, Slow;
        /// <summary>Who has slowed time down to pick a spot, or -1, and for how long.</summary>
        public int FocusBy = -1;
        public float FocusT;
        public int Winner = -1;
        /// <summary>This is the joiner's copy: who has won is not for it to say.</summary>
        public bool Led;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        readonly Dice dice;
        bool flip;

        public Game(int seed) { dice = new Dice(seed); }

        /// <summary>The next round: the same robes, and straight on.</summary>
        public void Again(Game before)
        {
            for (int i = 0; i < 2; i++) P[i].Robe = before.P[i].Robe;
            Enter(Phase.Intro);
        }

        public void Sync(Tape t)
        {
            int tick = Tick, what = (int)Phase | FocusBy + 1 << 2 | Winner + 1 << 4 | (flip ? 64 : 0);
            t.Do(ref tick); Tick = tick;
            t.Do(ref what);
            Phase = (Phase)(what & 3); FocusBy = (what >> 2 & 3) - 1; Winner = (what >> 4 & 3) - 1; flip = (what & 64) != 0;
            t.Do(ref Since); t.Do(ref Left); t.Do(ref Stop); t.Do(ref Slow); t.Do(ref FocusT);
            dice.Sync(t);
            P[0].Sync(t); P[1].Sync(t);
            Moments.Sync(t);
        }

        void Say(Ev kind, int who, Vector3 at, int n = 0, int more = 0) => Moments.Add(new Event { Kind = kind, Who = who, N = n, More = more, At = at });
        void Say(Ev kind, Fighter p, int n = 0, int more = 0) => Say(kind, p.I, new Vector3(p.X, 1.1f, p.Z), n, more);

        void Enter(Phase phase)
        {
            Phase = phase; Since = 0f;
            if (phase == Phase.Intro) Say(Ev.Intro, P[0]);
            if (phase == Phase.Fight) Say(Ev.Fight, P[0]);
        }

        public static float Near(float turn) => Mathf.Repeat(turn + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
        public float Apart => new Vector2(P[0].X - P[1].X, P[0].Z - P[1].Z).magnitude;
        /// <summary>The way from this one to the other.</summary>
        public float To(Fighter p) { var o = P[1 - p.I]; return Mathf.Atan2(o.X - p.X, o.Z - p.Z); }

        /// <summary>Where their stick points, in the world.</summary>
        Vector2 World(Fighter p)
        {
            var w = p.Stick; float to = To(p);
            return new Vector2(Mathf.Sin(to) * w.y + Mathf.Cos(to) * w.x, Mathf.Cos(to) * w.y - Mathf.Sin(to) * w.x);
        }

        /// <summary>How fast the fight goes just now: not at all right after a blow, slowly for a beat after a narrow escape, and slower still in focus.</summary>
        public float Pace => Stop > 0f ? 0f : FocusBy >= 0 ? Rules.FocusPace : Slow > 0f ? Rules.SlowPace : 1f;

        // ---------------------------------------------------------------- a step

        public void Step(long a, long b)
        {
            const float dt = Rules.Frame;
            Tick++;
            Since += dt;
            float pace = Pace;
            Stop = Mathf.Max(0f, Stop - dt); Slow = Mathf.Max(0f, Slow - dt);
            Press(P[0], Keys.Unpack(a), dt); Press(P[1], Keys.Unpack(b), dt);
            int focus = (int)(a & ~P[0].Held & Keys.Focus) | (int)(b & ~P[1].Held & Keys.Focus) << 1; // who has just pressed it
            P[0].Held = (int)a & 0xFFFFFF; P[1].Held = (int)b & 0xFFFFFF;

            switch (Phase)
            {
                case Phase.Dress: Dress(); return;
                case Phase.Intro: if (Since >= Rules.IntroFor) Enter(Phase.Fight); break;
                case Phase.Fight:
                    Left = Mathf.Max(0f, Left - dt);
                    if (Left <= 0f && !Led && P[0].Act != Act.Take && P[1].Act != Act.Take) { Judge(); break; }
                    Focusing(dt, focus);
                    break;
            }
            if (pace <= 0f) return;

            float s = dt * pace;
            flip = !flip; // neither is always first
            Fighter p = P[flip ? 1 : 0], q = P[flip ? 0 : 1];
            Do(p, q, s); Do(q, p, s);
            Thrown(p, s); Thrown(q, s);
            Part();
            Hold(P[0]); Hold(P[1]);
        }

        void Dress()
        {
            foreach (var p in P)
            {
                var k = Keys.Unpack(p.Held);
                if (!p.Ready) p.Robe = k.Robe;
                if (k.Ready && !p.Ready) Say(Ev.Ready, p);
                p.Ready = k.Ready;
            }
            if ((P[0].Ready && P[1].Ready || Since >= Rules.DressFor) && !Led) Enter(Phase.Intro);
        }

        void Press(Fighter p, Keys k, float dt)
        {
            int down = k.Buttons & ~p.Held;
            if ((p.NextFor -= dt) <= 0f) { p.NextFor = 0f; p.Next = 0; p.Lunge = false; }
            p.Parry = Mathf.Max(0f, p.Parry - dt); p.Spam = Mathf.Max(0f, p.Spam - dt); p.LungeFor = Mathf.Max(0f, p.LungeFor - dt);
            bool back = p.BackFor > 0f;
            p.BackFor = Mathf.Max(0f, p.BackFor - dt);
            float before = Keys.Unpack(p.Held).Way.y;
            var w = Vector2.ClampMagnitude(k.Way, 1f);
            if (w.y < -0.5f) p.BackFor = 0.32f;
            if (w.y > 0.5f && before <= 0.5f && back) p.LungeFor = 0.4f;
            if (Phase != Phase.Fight) { p.Next = 0; p.NextFor = 0f; p.Lunge = false; return; }

            foreach (int b in new[] { Keys.Light, Keys.Heavy, Keys.Dodge, Keys.Take })
                if ((down & b) != 0) { p.Next = b; p.NextFor = 0.24f; p.Lunge = p.LungeFor > 0f && b <= Keys.Heavy; }
            if ((down & Keys.Guard) == 0) return;
            p.Parry = p.Spam > 0f ? Rules.ParrySpam : Rules.Parry;
            p.Spam = 0.36f;
            if (p.Free || p.Act == Act.Attack && p.T > p.Blow.At + 0.12f) Set(p, Act.Guard);
        }

        void Used(Fighter p) { p.Next = 0; p.NextFor = 0f; p.Lunge = false; }

        void Focusing(float dt, int pressed)
        {
            if (FocusBy >= 0)
            {
                Fighter p = P[FocusBy], o = P[1 - FocusBy];
                FocusT += dt;
                p.Focus = Mathf.Max(0f, p.Focus - dt * 0.12f);
                var m = p.Next == Keys.Light ? Move.Eyes : p.Next == Keys.Heavy ? Move.Chin : Move.None;
                if (m != Move.None)
                {
                    p.Focus = Mathf.Max(0f, p.Focus - Rules.FocusCost);
                    Used(p); FocusBy = -1;
                    p.Face = To(p);
                    Strike(p, m);
                }
                else if (!p.FocusHeld || FocusT > Rules.FocusFor || o.Act == Act.Down || !p.Free) FocusBy = -1;
                return;
            }
            foreach (var p in P)
            {
                if ((pressed & Keys.Focus << p.I) == 0 || p.Focus < 1f || !p.Free || Lying(P[1 - p.I]) || Apart >= 3.2f) continue;
                FocusBy = p.I; FocusT = 0f;
                Used(p);
                Say(Ev.Focus, p);
                return;
            }
        }

        static bool Lying(Fighter p) => p.Act == Act.Down || p.Act == Act.Taken || p.Act == Act.Dead || p.Act == Act.Rise;

        void Set(Fighter p, Act act, float length = 0f)
        {
            p.Act = act; p.T = 0f; p.For = length; p.N = (p.N + 1) % 100000; p.Move = Move.None; p.Charge = 0f; p.Go = p.Gone = 0f; p.Landed = false;
        }

        void Strike(Fighter p, Move m)
        {
            var b = Rules.Of(m);
            Set(p, Act.Attack);
            p.Move = m;
            p.Go = Mathf.Clamp(Apart - b.Gap, -0.15f, b.Step);
            Say(Ev.Swing, p, (int)m);
        }

        /// <summary>What a press turns into, given what they were doing.</summary>
        bool Begin(Fighter p)
        {
            var o = P[1 - p.I];
            int b = p.Next;
            if (b == 0) return false;
            if (b == Keys.Take)
            {
                if (o.Act != Act.Broken || Apart >= Rules.TakeReach) return false;
                Used(p); Finish(p, o);
                return true;
            }
            if (b == Keys.Dodge)
            {
                Used(p);
                var w = World(p);
                float a = w.magnitude > 0.3f ? Mathf.Atan2(w.x, w.y) : p.Face + Mathf.PI;
                Set(p, Act.Dodge);
                p.Dash = a; p.Presses = 0;
                Say(Ev.Dash, p);
                return true;
            }
            bool light = b == Keys.Light;
            if (p.Lunge) { Used(p); p.LungeFor = 0f; p.Presses = 0; Strike(p, light ? Move.Palm : Move.Sweep); return true; }
            if (p.Run > 0.35f) { Used(p); p.Presses = 0; Strike(p, Move.Fly); return true; }
            if (!light && p.Presses == 0 && p.HeavyHeld) { Used(p); Set(p, Act.Charge); return true; }
            int one = light ? 1 : 2, all = p.Presses * 3 + one;
            if (Rules.String(all) == Move.None) all = one;
            Used(p);
            Strike(p, Rules.String(all));
            p.Presses = all;
            return true;
        }

        static Way Wanted(Fighter p) => Mathf.Abs(p.Stick.y) >= Mathf.Abs(p.Stick.x) ? p.Stick.y > 0f ? Way.Hop : Way.Duck : p.Stick.x > 0f ? Way.Right : Way.Left;

        void Avoid(Fighter p)
        {
            p.Spent = true; p.Fresh = false;
            Set(p, Act.Avoid);
            p.Way = Wanted(p); p.Clean = p.Late = false; p.Other = !p.Other;
            Say(Ev.Avoid, p, (int)p.Way);
        }

        void Do(Fighter p, Fighter o, float dt)
        {
            p.T += dt;
            p.Tired = Mathf.Max(0f, p.Tired - dt);
            float t = p.T, push = p.Stick.magnitude;
            if (p.Tired <= 0f && p.Act != Act.Broken) p.Strain = Mathf.Max(0f, p.Strain - (p.Act == Act.Guard ? 7f : 15f) * (0.45f + 0.55f * p.Hp / p.Max) * dt);
            bool walks = false;
            Act rest = p.GuardHeld && Phase != Phase.Over ? Act.Guard : Act.Idle;

            switch (p.Act)
            {
                case Act.Idle:
                    p.Presses = 0; p.Spent = false;
                    if (Begin(p)) break;
                    if (p.GuardHeld && Phase == Phase.Fight) Set(p, Act.Guard); else walks = true;
                    break;
                case Act.Guard:
                    if (Begin(p)) break;
                    if (push > 0.5f && !p.Spent) { Avoid(p); break; }
                    if (push < 0.3f) p.Spent = false;
                    if (!p.GuardHeld && t > 0.12f) Set(p, Act.Idle);
                    break;
                case Act.Shaken:
                    if (t > 0.13f && Begin(p)) break;
                    if (t > 0.26f) Set(p, rest);
                    break;
                case Act.Parry:
                    if (t > 0.1f && Begin(p)) break;
                    if (t > 0.32f) Set(p, rest);
                    break;
                case Act.Avoid:
                    if (push < 0.3f || p.Way != Wanted(p)) p.Fresh = true;
                    if (p.Clean && t > 0.16f && Begin(p)) break;
                    if (t > (p.Clean ? 0.14f : 0.32f) && p.GuardHeld && push > 0.5f && p.Fresh) { Avoid(p); break; }
                    if (t > Rules.AvoidEnd) { if (push < 0.3f) p.Spent = false; Set(p, rest); }
                    break;
                case Act.Dodge:
                    float v = t < 0.24f ? 6.4f : 1.2f;
                    p.X += Mathf.Sin(p.Dash) * v * dt; p.Z += Mathf.Cos(p.Dash) * v * dt;
                    if (t > 0.24f)
                    {
                        if (p.DodgeHeld && push > 0.3f) { Set(p, Act.Idle); p.Run = 0.3f; break; }
                        if (Begin(p)) break;
                    }
                    if (t > Rules.DodgeEnd) Set(p, Act.Idle);
                    break;
                case Act.Charge:
                    p.Charge = Mathf.Min(1f, t / 0.55f);
                    if (p.Next == Keys.Dodge) { Begin(p); break; }
                    if (p.HeavyHeld && t <= 1.4f) break;
                    if (p.Charge >= 1f) { Strike(p, Move.Back); p.Presses = 0; } else { Strike(p, Move.Round); p.Presses = 2; }
                    break;
                case Act.Attack: Attack(p, o, dt); break;
                case Act.Hurt: case Act.Parried: if (t >= p.For) Set(p, rest); break;
                case Act.Down: if (t >= 1.75f) Set(p, Act.Idle); break;
                case Act.Broken:
                    if (t < p.For || Phase == Phase.Over) break;
                    if (p.Hp <= 0f) { if (!Led) Fall(p, o); break; }
                    p.Strain = 45f;
                    Set(p, Act.Idle);
                    break;
                case Act.Take: Finishing(p, o); break;
                case Act.Dead:
                    if (Phase == Phase.Over || t <= 1.1f) break;
                    p.Max = p.Hp = Rules.SecondHealth; p.Strain = 0f; p.Focus = Mathf.Max(1f, p.Focus);
                    Set(p, Act.Rise);
                    Say(Ev.Rise, p);
                    break;
                case Act.Rise:
                    if (t > 1.15f && !p.Waved)
                    {
                        p.Waved = true;
                        Say(Ev.Wave, p);
                        if (Apart < 2.6f) { float a = To(p); o.VX += Mathf.Sin(a) * 7f; o.VZ += Mathf.Cos(a) * 7f; }
                    }
                    if (t > 1.9f) { p.Waved = false; Set(p, Act.Idle); }
                    break;
            }

            var go = Vector2.zero;
            if (walks && Phase == Phase.Fight && push > 0.15f)
            {
                p.Run = p.DodgeHeld ? p.Run + dt : 0f;
                go = World(p) * (p.DodgeHeld ? Rules.Run : Rules.Walk);
            }
            else if (!walks || push < 0.15f) p.Run = Mathf.Max(0f, p.Run - dt * 4f);
            float k = 1f - Mathf.Exp(-12f * dt);
            p.MX = Tiny(p.MX + (go.x - p.MX) * k); p.MZ = Tiny(p.MZ + (go.y - p.MZ) * k);
            p.X += p.MX * dt; p.Z += p.MZ * dt;
            switch (p.Act)
            {
                case Act.Idle: case Act.Guard: case Act.Avoid: case Act.Shaken: case Act.Parry: case Act.Charge: case Act.Win: case Act.Hurt:
                    p.Face = Near(p.Face + Near((p.Run > 0.2f ? Mathf.Atan2(p.MX, p.MZ) : To(p)) - p.Face) * (1f - Mathf.Exp(-(p.Act == Act.Hurt ? 3f : 14f) * dt)));
                    break;
            }
        }

        static float Tiny(float v) => Mathf.Abs(v) < 0.001f ? 0f : v;

        void Attack(Fighter p, Fighter o, float dt)
        {
            var m = p.Blow;
            float t = p.T, k = Mathf.Clamp01(t / m.At), d = p.Go * k * k * (3f - 2f * k) - p.Gone;
            p.Gone += d;
            p.X += Mathf.Sin(p.Face) * d; p.Z += Mathf.Cos(p.Face) * d;
            if (t < m.At * 0.7f) p.Face = Near(p.Face + Near(To(p) - p.Face) * Mathf.Min(1f, dt * 14f));
            if (!p.Landed && t >= m.At) { p.Landed = true; Land(p, o, m); if (p.Act != Act.Attack) return; }
            if (t > m.Next && p.Next != 0 && p.Next != Keys.Take) { if (Begin(p)) return; }
            else if (p.Landed && t > m.At + 0.14f && p.Next == Keys.Dodge) { Begin(p); return; }
            if (p.Landed && t > m.At + 0.1f && p.Next == Keys.Take && Begin(p)) return;
            if (t >= m.End) Set(p, Act.Idle);
        }

        /// <summary>Where a blow meets the other one.</summary>
        void Land(Fighter p, Fighter o, Blow m)
        {
            float d = Apart, sin = Mathf.Sin(p.Face), cos = Mathf.Cos(p.Face);
            var at = new Vector3(p.X + sin * (d - 0.16f), m.Height == Height.Mid ? 1.18f : m.Height == Height.Low ? 0.3f : 1.53f, p.Z + cos * (d - 0.16f));
            if (d > m.Gap + 0.42f || Mathf.Abs(Near(To(p) - p.Face)) > 1f || Lying(o) || o.Act == Act.Take || Phase != Phase.Fight) return;

            if (o.Act == Act.Dodge && o.T < Rules.DodgeSafe)
            {
                o.Flow++;
                o.Focus = Mathf.Min(Rules.Focus, o.Focus + 0.12f);
                Say(Ev.Missed, o.I, at, Mathf.Min(63, o.Flow), 2);
                return;
            }
            if (o.Act == Act.Avoid && o.T < Rules.AvoidFor && m.Height != Height.Focus && m.Height == Height.Low == (o.Way == Way.Hop))
            {
                bool late = o.T < Rules.LastMoment;
                o.Clean = true; o.Late = late; o.Flow++;
                o.Strain = Mathf.Max(0f, o.Strain - (late ? 22f : 14f));
                o.Focus = Mathf.Min(Rules.Focus, o.Focus + (late ? 0.42f : 0.28f));
                Slow = late ? 0.3f : 0.1f;
                Say(Ev.Missed, o.I, at, Mathf.Min(63, o.Flow), late ? 1 : 0);
                return;
            }

            bool meets = Mathf.Abs(Near(To(o) - o.Face)) < 1.2f && m.Height != Height.Focus && (o.Free || o.Act == Act.Parry || o.Act == Act.Avoid && o.T < 0.12f);
            if (meets && o.Parry > 0f)
            {
                o.Focus = Mathf.Min(Rules.Focus, o.Focus + 0.26f);
                o.Parry = o.Spam = 0f;
                Set(o, Act.Parry);
                o.Side = m.Side != 0 ? m.Side : dice.Next(2) * 2 - 1;
                o.Strain = Mathf.Max(0f, o.Strain - 5f);
                Set(p, Act.Parried, 0.62f);
                p.Presses = 0; p.VX -= sin * 1.6f; p.VZ -= cos * 1.6f;
                Stop = 0.09f;
                Say(Ev.Parry, o.I, at);
                Load(p, m.Strains * 0.9f + 9f);
                return;
            }
            if (meets && o.Act != Act.Idle && o.GuardHeld)
            {
                o.VX += sin * m.Push * 0.45f; o.VZ += cos * m.Push * 0.45f;
                Stop = m.Heavy ? 0.07f : 0.045f;
                o.Tired = 1.1f;
                if (m.Crushes)
                {
                    Say(Ev.Crush, o.I, at);
                    Load(o, m.Strains * 1.5f);
                    if (o.Act != Act.Broken) Set(o, Act.Parried, 0.8f);
                }
                else
                {
                    Set(o, Act.Shaken);
                    Say(Ev.Block, o.I, at, (int)p.Move, m.Heavy ? 1 : 0);
                    Load(o, m.Strains * 1.05f);
                }
                return;
            }

            bool broken = o.Act == Act.Broken;
            o.Flow = 0;
            o.Hp -= m.Hurts * (p.Falls > 0 ? Rules.SecondBuild : 1f) * (broken ? 0.6f : 1f);
            o.Tired = 1.1f;
            p.Focus = Mathf.Min(Rules.Focus, p.Focus + 0.05f);
            o.VX += sin * m.Push; o.VZ += cos * m.Push;
            Stop = m.Heavy ? 0.11f : 0.06f;
            Say(Ev.Hit, o.I, at, (int)p.Move, m.Heavy ? 1 : 0);
            if (o.Hp <= 0f)
            {
                o.Hp = 0f;
                if (!broken || o.For - o.T < 1f) { Say(Ev.Break, o); Set(o, Act.Broken, 2.6f); }
                Slow = 0.35f;
                return;
            }
            if (broken) return;
            o.Strain = Mathf.Min(Rules.Strain, o.Strain + m.Strains * 0.75f);
            if (o.Strain >= Rules.Strain) { Break(o); return; }
            o.Presses = 0;
            if (m.Pain == Pain.Down) Set(o, Act.Down);
            else { Set(o, Act.Hurt, m.Stun); o.Pain = m.Pain; o.Side = m.Side; }
        }

        void Load(Fighter p, float strain)
        {
            p.Strain = Mathf.Min(Rules.Strain, p.Strain + strain);
            p.Tired = 1.1f;
            if (p.Strain >= Rules.Strain) Break(p);
        }

        void Break(Fighter p)
        {
            p.Strain = Rules.Strain;
            Set(p, Act.Broken, 2.3f);
            Slow = 0.45f;
            Say(Ev.Break, p);
        }

        // ---------------------------------------------------------------- the end of somebody

        void Finish(Fighter p, Fighter o)
        {
            int which = dice.Next(2);
            p.Face = To(p);
            Set(p, Act.Take); p.Which = which; p.Blows = 0; p.Presses = 0;
            Set(o, Act.Taken); o.Which = which;
            o.VX = o.VZ = p.VX = p.VZ = 0f;
            Say(Ev.Take, p);
        }

        void Finishing(Fighter p, Fighter o)
        {
            var (hits, end, gap) = Rules.Takes[p.Which];
            float t = p.T, k = Mathf.Min(1f, t / 0.18f);
            if (p.Which == 1) gap += 0.75f * Mathf.Clamp01((t - 1.05f) / 0.4f);
            o.X += (p.X + Mathf.Sin(p.Face) * gap - o.X) * k; o.Z += (p.Z + Mathf.Cos(p.Face) * gap - o.Z) * k;
            o.Face = Near(p.Face + Mathf.PI);
            if (p.Blows < hits.Length && t >= hits[p.Blows])
            {
                bool last = ++p.Blows == hits.Length;
                Stop = last ? 0.16f : 0.1f;
                if (last) Slow = 0.5f;
                float high = p.Which == 1 ? p.Blows == 1 ? 1.5f : 1.6f : p.Blows == 1 ? 1f : p.Blows == 2 ? 1.15f : 0.5f;
                Say(Ev.Hit, o.I, new Vector3(o.X, high, o.Z), 0, last ? 2 : 1);
            }
            if (t < end) return;
            if (Led && o.Falls + 1 >= Rules.Falls) return; // the host says so in a moment
            Set(p, Act.Idle);
            p.Hp = Mathf.Min(p.Max, p.Hp + Rules.TakeHeals);
            Fall(o, p);
        }

        void Fall(Fighter o, Fighter p)
        {
            Set(o, Act.Dead);
            o.Strain = 0f; o.Flow = 0; o.Waved = false;
            o.Falls++;
            Say(Ev.Fall, o);
            if (o.Falls >= Rules.Falls) Won(p.I);
        }

        void Won(int who)
        {
            Winner = who; FocusBy = -1;
            Enter(Phase.Over);
            if (who >= 0) Set(P[who], Act.Win);
            Say(Ev.Won, who, who < 0 ? Vector3.zero : P[who].At);
        }

        /// <summary>The time is up: whoever has got up fewer times, or else has more health.</summary>
        void Judge()
        {
            Fighter a = P[0], b = P[1];
            int who = a.Falls != b.Falls ? a.Falls < b.Falls ? 0 : 1 : a.Hp == b.Hp ? -1 : a.Hp > b.Hp ? 0 : 1;
            if (who >= 0 && !Lying(P[1 - who])) Set(P[1 - who], Act.Broken, 99f);
            Won(who);
        }

        // ---------------------------------------------------------------- where they are

        static void Thrown(Fighter p, float dt)
        {
            p.X += p.VX * dt; p.Z += p.VZ * dt;
            float k = Mathf.Exp(-5.5f * dt);
            p.VX = Tiny(p.VX * k); p.VZ = Tiny(p.VZ * k);
        }

        void Part()
        {
            Fighter a = P[0], b = P[1];
            foreach (var p in P) if (p.Act == Act.Take || p.Act == Act.Taken || p.Act == Act.Dead || p.Act == Act.Down) return;
            float d = Mathf.Max(0.0001f, Apart);
            if (d >= Rules.Body) return;
            float k = (Rules.Body - d) / 2f / d, x = (b.X - a.X) * k, z = (b.Z - a.Z) * k;
            a.X -= x; a.Z -= z; b.X += x; b.Z += z;
        }

        /// <summary>Nobody falls off the stage, but to be thrown against its edge costs structure.</summary>
        void Hold(Fighter p)
        {
            float x = Mathf.Clamp(p.X, -Rules.Wide, Rules.Wide), z = Mathf.Clamp(p.Z, -Rules.Deep, Rules.Deep);
            if ((x != p.X || z != p.Z) && new Vector2(p.VX, p.VZ).sqrMagnitude > 2.4f * 2.4f && (p.Act == Act.Hurt || p.Act == Act.Shaken || p.Act == Act.Down))
            {
                Say(Ev.Edge, p.I, new Vector3(x, 1.1f, z));
                p.VX *= -0.25f; p.VZ *= -0.25f;
                if (Phase == Phase.Fight) Load(p, 12f);
            }
            p.X = x; p.Z = z;
        }
    }
}
