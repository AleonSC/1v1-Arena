using Foresight;
using UnityEngine;

namespace Splash.Sim
{
    /// <summary>What a player holds, as bits.</summary>
    public static class Keys
    {
        public const int Left = 1, Right = 2, Up = 4, Down = 8, Hail = 16, Crescent = 32, Riser = 64, Vanish = 128, Splash = 256, Dash = 512;
        public const int Moves = Hail | Crescent | Riser | Vanish | Splash;
        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = Moves | Dash | Up | Down;
    }

    public enum Act { Free, Dash, Back, Jump, Guard, Attack, Hurt, Air, Down, Rise, Broken, Recover }
    public enum Move { None, Hail, Crescent, Riser, Vanish, Splash, Drop }

    /// <summary>What has just happened.</summary>
    public enum Ev
    {
        /// <summary>A blow is on its way, whether it lands or not. N is the Move, More which one of a flurry (HailMost: the last).</summary>
        Swing,
        /// <summary>It landed. Who was hit, N and More as in Swing.</summary>
        Hit,
        /// <summary>On their guard, just in time for it to cost nothing, or once too often.</summary>
        Block, Sharp, Break,
        Dash, Jump, Land,
        /// <summary>Flat on their back.</summary>
        Fall,
        /// <summary>Gone, and there again.</summary>
        Gone, Back,
        /// <summary>The panels, and what comes after them.</summary>
        Cut, Beam,
        /// <summary>Not enough meter for that. N is the Move.</summary>
        Short,
        /// <summary>That was the last blow. Who won, or -1.</summary>
        Won,
        /// <summary>Thrown into the air, and caught themselves there.</summary>
        Recover,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N, More;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who + 1 << 5 | N << 8 | More << 12;
            t.Do(ref what);
            t.Do(ref At);
            Kind = (Ev)(what & 31); Who = (what >> 5 & 7) - 1; N = what >> 8 & 15; More = what >> 12;
        }
    }

    public sealed class Fighter
    {
        public float X, Y, VX, VY;
        /// <summary>1: looks to the right.</summary>
        public int Face = 1;
        public Act Act;
        /// <summary>Steps since that began.</summary>
        public int F;
        public Move Move;
        /// <summary>Hail: 0 the flurry, 1 it peters out, 2 the last one.</summary>
        public int Part;
        /// <summary>What this move has touched so far: 0 nothing, 1 their guard, 2 them.</summary>
        public int Touch;
        /// <summary>The moves of this string, as bits: each only once.</summary>
        public int Used;
        /// <summary>Steps of a run up to them, and how far with each.</summary>
        public int RunFor;
        public float RunBy;
        /// <summary>Hurt or guarding: how long for. In the air: how long until they can catch themselves.</summary>
        public int Stun;
        public float Hp = Rules.Health, Guard = Rules.Guard, Meter = Rules.Bar * Rules.FirstBars;
        /// <summary>Steps until the guard starts to mend, and until the next dash.</summary>
        public int Mend, Rest;
        /// <summary>How often they have been hit without getting away, and how much that was.</summary>
        public int Combo;
        public float ComboHurt;
        public int Held;
        /// <summary>A button that is still waiting for its turn, and how long it does.</summary>
        public int Next, NextFor;
        /// <summary>Hail goes on that much longer.</summary>
        public int Keep;

        public bool Ground => Y >= 0f;
        public bool Gone => Act == Act.Attack && Move == Move.Vanish && F >= Rules.VanishGone && F < Rules.VanishBack;
        /// <summary>Nothing touches them.</summary>
        public bool Safe
        {
            get
            {
                switch (Act)
                {
                    case Act.Down: case Act.Rise: return true;
                    case Act.Back: return F <= Rules.BackSafe;
                    case Act.Recover: return F <= Rules.RecoverSafe;
                    case Act.Attack:
                        return Move == Move.Riser && Part == 0 && F <= Rules.RiserSafe || Move == Move.Splash && F <= Rules.SplashAt + Rules.SplashFor
                            || Move == Move.Vanish && F >= Rules.VanishGone && F < Rules.VanishAt;
                    default: return false;
                }
            }
        }
        /// <summary>Any button catches them now.</summary>
        public bool Catches => Act == Act.Air && Stun <= 0 && Hp > 0f;
        public bool Helpless => Act == Act.Hurt || Act == Act.Air || Act == Act.Broken;
        public bool Has(int key) => (Held & key) != 0;

        public void Sync(Tape t)
        {
            t.Do(ref X); t.Do(ref Hp); t.Do(ref Meter); t.Do(ref Held);
            int what = (Face > 0 ? 1 : 0) | (int)Act << 1 | (int)Move << 5 | Part << 8 | Touch << 10 | Used << 12;
            t.Do(ref what);
            Face = (what & 1) != 0 ? 1 : -1; Act = (Act)(what >> 1 & 15); Move = (Move)(what >> 5 & 7); Part = what >> 8 & 3; Touch = what >> 10 & 3; Used = what >> 12;
            t.Do(ref F);
            float guard = Rules.Guard - Guard;
            t.Open();
            t.Rare(ref Y); t.Rare(ref VX); t.Rare(ref VY); t.Rare(ref RunBy); t.Rare(ref guard); t.Rare(ref ComboHurt);
            Rare(t, ref RunFor); Rare(t, ref Stun); Rare(t, ref Mend); Rare(t, ref Rest); Rare(t, ref Combo); Rare(t, ref Next); Rare(t, ref NextFor); Rare(t, ref Keep);
            t.Close();
            Guard = Rules.Guard - guard;
        }

        static void Rare(Tape t, ref int v) { float f = v; t.Rare(ref f); v = (int)f; }
    }

    /// <summary>
    /// The whole fight. The same buttons always give the same fight, and Sync has all of it: that is what makes it playable over a line
    /// (see Online.cs). Both fighters can do exactly the same; only their looks differ.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public const int Kept = 16;

        public int Tick { get; private set; }
        public readonly Fighter[] P = { new Fighter { X = -Rules.Start }, new Fighter { X = Rules.Start, Face = -1 } };
        /// <summary>Steps on the clock.</summary>
        public int Left = Rules.Seconds * 60;
        /// <summary>Everything holds still: after a blow, and while the panels are up (Cut, by CutBy).</summary>
        public int Stop, Cut, CutBy;
        public bool Over;
        /// <summary>This is the joiner's copy: that it's over is not for it to say.</summary>
        public bool Led;
        public int Winner = -1;
        /// <summary>Steps since it was over.</summary>
        public int Since;
        const float SplashThrough = 0.3f; // how much of it gets past a guard
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public void Sync(Tape t)
        {
            int tick = Tick;
            t.Do(ref tick); Tick = tick;
            t.Do(ref Left); t.Do(ref Stop); t.Do(ref Cut); t.Do(ref CutBy); t.Do(ref Over); t.Do(ref Winner); t.Do(ref Since);
            P[0].Sync(t); P[1].Sync(t);
            Moments.Sync(t);
        }

        void Say(Ev kind, int who, float x, float y, int n = 0, int more = 0) => Moments.Add(new Event { Kind = kind, Who = who, N = n, More = more, At = new Vector2(x, y) });

        // ---------------------------------------------------------------- a step

        public void Step(int a, int b)
        {
            Tick++;
            Press(P[0], Over ? 0 : a);
            Press(P[1], Over ? 0 : b);
            if (Cut > 0) { Cut--; return; }
            if (Stop > 0) { Stop--; return; }
            foreach (var each in P)
            {
                if (each.NextFor > 0) each.NextFor--; else each.Next = 0;
                if (each.Keep > 0) each.Keep--;
            }
            if (Over) Since++;
            else if (--Left <= 0) { Left = 0; Finish(P[0].Hp == P[1].Hp ? -1 : P[0].Hp > P[1].Hp ? 0 : 1); }

            for (int i = 0; i < 2; i++) Do(i);
            for (int i = 0; i < 2; i++) Go(P[i]);
            Part();
            // Both at once, so that nobody is better off for being first
            Fighter p = P[0], q = P[1];
            int first = Lands(p, q), second = Lands(q, p), f = q.F;
            Move move = q.Move;
            if (first > 0) Land(0, first - 1, p.Move, p.F);
            if (second > 0) Land(1, second - 1, move, f);
            if (!Over && (p.Hp <= 0f || q.Hp <= 0f)) Finish(p.Hp <= 0f && q.Hp <= 0f ? -1 : p.Hp <= 0f ? 1 : 0);
        }

        void Finish(int winner)
        {
            if (Led) return;
            Over = true;
            Winner = winner;
            Say(Ev.Won, winner, (P[0].X + P[1].X) / 2f, -240f);
        }

        static void Press(Fighter p, int keys)
        {
            int pressed = keys & ~p.Held;
            p.Held = keys;
            if ((keys & Keys.Hail) != 0) p.Keep = 14;
            // The strongest of them counts, should several go down at once
            for (int k = Keys.Splash; k >= Keys.Hail; k >>= 1) if ((pressed & k) != 0) { p.Next = k; p.NextFor = Rules.Early; return; }
            if ((pressed & Keys.Dash) != 0) { p.Next = Keys.Dash; p.NextFor = Rules.Early; }
            else if ((pressed & Keys.Down) != 0 && p.Act == Act.Guard) p.F = 0; // raised anew
        }

        static Move Of(int key) => key == Keys.Hail ? Move.Hail : key == Keys.Crescent ? Move.Crescent : key == Keys.Riser ? Move.Riser : key == Keys.Vanish ? Move.Vanish : key == Keys.Splash ? Move.Splash : Move.None;

        static void Be(Fighter p, Act act) { p.Act = act; p.F = 0; p.Move = Move.None; p.Part = p.Touch = p.RunFor = 0; if (act != Act.Attack) p.Used = 0; }

        void Do(int i)
        {
            Fighter p = P[i], o = P[1 - i];
            p.F++;
            if (p.Rest > 0) p.Rest--;
            if (p.Mend > 0) p.Mend--; else if (p.Act != Act.Broken) p.Guard = Mathf.Min(Rules.Guard, p.Guard + Rules.GuardBack);
            int to = o.X > p.X ? 1 : o.X < p.X ? -1 : p.Face;
            switch (p.Act)
            {
                case Act.Free: case Act.Guard:
                    if (p.Stun > 0) { p.Stun--; p.VX *= 0.84f; return; }
                    p.Combo = 0; p.ComboHurt = 0f;
                    p.Face = to;
                    if (Start(i, to)) return;
                    if (p.Has(Keys.Down)) { if (p.Act != Act.Guard) Be(p, Act.Guard); p.VX *= 0.6f; return; }
                    if (p.Act == Act.Guard) Be(p, Act.Free);
                    int way = (p.Has(Keys.Right) ? 1 : 0) - (p.Has(Keys.Left) ? 1 : 0);
                    p.VX = Mathf.MoveTowards(p.VX, way * (way == p.Face ? Rules.Walk : Rules.WalkBack), 2.4f);
                    if (p.Has(Keys.Up)) { Be(p, Act.Jump); p.VY = -Rules.JumpUp; p.VX = way * Rules.JumpAlong; p.Y = -0.01f; Say(Ev.Jump, i, p.X, 0f); }
                    return;

                case Act.Dash:
                    p.VX = p.Face * Rules.DashBy / Rules.DashFor;
                    if (p.F >= Rules.DashInto && Start(i, to)) return;
                    if (p.F >= Rules.DashFor) { Be(p, Act.Free); p.Rest = Rules.DashRest; p.VX = p.Face * Rules.Walk; }
                    return;
                case Act.Back:
                    p.VX = -p.Face * Rules.BackBy / Rules.BackFor * (p.F < 9 ? 1.6f : 0.33f);
                    if (p.F >= Rules.BackFor) { Be(p, Act.Free); p.Rest = Rules.DashRest; p.VX = 0f; }
                    return;

                case Act.Jump:
                    if (p.F > 3 && p.NextFor > 0 && (p.Next & (Keys.Hail | Keys.Crescent)) != 0) { p.Face = to; Begin(i, Move.Drop); return; }
                    if (p.F > 3 && p.NextFor > 0 && (p.Next & (Keys.Vanish | Keys.Splash)) != 0) { p.Face = to; if (Pay(i, Of(p.Next))) return; }
                    return;

                case Act.Hurt:
                    p.VX *= 0.86f;
                    if (--p.Stun <= 0) Be(p, Act.Free);
                    return;
                case Act.Air:
                    if (p.Stun > 0) p.Stun--;
                    if (p.Catches && p.NextFor > 0 && !Over) Recover(i, to);
                    return;
                case Act.Recover:
                    if (p.F >= Rules.RecoverFor) Be(p, Act.Jump);
                    return;
                case Act.Broken:
                    p.VX *= 0.86f;
                    if (p.F >= Rules.BrokenFor) { Be(p, Act.Free); p.Guard = Rules.Guard * 0.6f; }
                    return;
                case Act.Down:
                    p.VX *= 0.86f;
                    if (p.F >= Rules.DownFor && !(Over && p.Hp <= 0f)) Be(p, Act.Rise);
                    return;
                case Act.Rise:
                    p.VX = 0f;
                    if (p.F >= Rules.RiseFor) { Be(p, Act.Free); p.Face = to; }
                    return;
                case Act.Attack: Attack(i, p, o, to); return;
            }
        }

        /// <summary>Thrown about no longer: over once in the air, towards where they push, and from there on it's a jump.</summary>
        void Recover(int i, int to)
        {
            var p = P[i];
            int way = (p.Has(Keys.Right) ? 1 : 0) - (p.Has(Keys.Left) ? 1 : 0);
            Be(p, Act.Recover);
            p.Face = to; p.NextFor = 0;
            p.Combo = 0; p.ComboHurt = 0f;
            p.VX = way * Rules.RecoverAlong;
            p.VY = -Rules.RecoverUp;
            Say(Ev.Recover, i, p.X, p.Y);
        }

        // ---------------------------------------------------------------- moves

        /// <summary>From standing: whatever button is waiting.</summary>
        bool Start(int i, int to)
        {
            var p = P[i];
            if (p.NextFor <= 0) return false;
            if (p.Next == Keys.Dash)
            {
                if (p.Rest > 0 || p.Act == Act.Dash) return false;
                int way = (p.Has(Keys.Right) ? 1 : 0) - (p.Has(Keys.Left) ? 1 : 0);
                p.Face = to;
                p.NextFor = 0;
                Be(p, way == -to ? Act.Back : Act.Dash);
                Say(Ev.Dash, i, p.X, 0f, p.Act == Act.Back ? 1 : 0);
                return true;
            }
            p.Face = to;
            p.Used = 0;
            return Pay(i, Of(p.Next));
        }

        /// <summary>Begins that, if there is enough on the meter.</summary>
        bool Pay(int i, Move move)
        {
            var p = P[i];
            float cost = move == Move.Vanish ? Rules.VanishCost : move == Move.Splash ? Rules.SplashCost : 0f;
            if (p.Meter < cost) { p.NextFor = 0; Say(Ev.Short, i, p.X, p.Y, (int)move); return false; }
            p.Meter -= cost;
            Begin(i, move);
            return true;
        }

        void Begin(int i, Move move)
        {
            Fighter p = P[i], o = P[1 - i];
            int used = p.Act == Act.Attack ? p.Used : 0;
            bool chasing = p.Act == Act.Attack && p.Touch == 2;
            Be(p, Act.Attack);
            p.Move = move; p.Used = used | 1 << (int)move; p.NextFor = 0; p.F = 1;
            float gap = Mathf.Abs(o.X - p.X);
            void Run(float near, float most, int steps)
            {
                if (!p.Ground) return;
                p.RunFor = steps;
                // Not after somebody who is far away: that would only look silly. Then it's a step forward.
                p.RunBy = Mathf.Clamp(gap - near, 0f, gap - near > most * 2f && !chasing ? 40f : chasing ? most * 1.9f : most) / steps;
            }
            p.VX = p.Ground ? 0f : p.VX;
            switch (move)
            {
                case Move.Hail: Run(Rules.HailNear, Rules.HailRun, 6); p.Keep = 14; break;
                case Move.Crescent: Run(Rules.CrescentNear, Rules.CrescentRun, 11); break;
                case Move.Riser: Run(Rules.RiserNear, Rules.RiserRun, 9); break;
                case Move.Vanish:
                    p.VX = 0f; p.VY = 0f;
                    if (chasing && o.Act == Act.Hurt) o.Stun = Mathf.Max(o.Stun, Rules.VanishAt + 3); // they are still looking for them
                    break;
                case Move.Splash: p.VX = 0f; p.VY = 0f; break;
            }
        }

        void Attack(int i, Fighter p, Fighter o, int to)
        {
            // Once it has touched them, the next one can take over
            if (p.Touch > 0 && p.NextFor > 0 && (p.Next & Keys.Moves) != 0 && !Over)
            {
                Move next = Of(p.Next);
                if (!p.Ground && (next == Move.Hail || next == Move.Crescent)) next = Move.Drop;
                bool can = (p.Used & 1 << (int)next) == 0 && (p.Ground || next != Move.Riser) && p.Move != Move.Splash && !(p.Move == Move.Vanish && !p.Ground && next != Move.Splash);
                if (can && (p.Move != Move.Hail || p.Part != 1 || p.F < 6))
                {
                    if (p.Ground) p.Face = to;
                    if (Pay(i, next)) return;
                }
            }
            if (p.RunFor > 0) { p.RunFor--; p.VX = p.Face * p.RunBy; }
            else if (p.Ground) p.VX *= 0.7f;

            switch (p.Move)
            {
                case Move.Hail:
                    if (p.Part == 0)
                    {
                        int n = (p.F - Rules.HailFirst) / Rules.HailEvery, at = p.F - Rules.HailFirst - n * Rules.HailEvery;
                        if (p.F < Rules.HailFirst) return;
                        if (at == 0) Say(Ev.Swing, i, p.X, p.Y, (int)Move.Hail, n);
                        if (at != Rules.HailEvery - 1) return;
                        n++;
                        bool on = p.Touch > 0 && p.Keep > 0;
                        if (n >= Rules.HailMost && on) { p.Part = 2; p.F = 0; }
                        else if (n >= Rules.HailMost || n >= Rules.HailLeast && !on) { p.Part = 1; p.F = 0; }
                    }
                    else if (p.Part == 1) { if (p.F >= Rules.HailRest) Be(p, Act.Free); }
                    else
                    {
                        if (p.F == Rules.HailLast) { Say(Ev.Swing, i, p.X, p.Y, (int)Move.Hail, Rules.HailMost); p.RunFor = 2; p.RunBy = 24f; }
                        if (p.F >= Rules.HailEnd) Be(p, Act.Free);
                    }
                    return;

                case Move.Crescent:
                    if (p.F == Rules.CrescentAt) Say(Ev.Swing, i, p.X, p.Y, (int)Move.Crescent);
                    if (p.F >= Rules.CrescentEnd) Be(p, Act.Free);
                    return;

                case Move.Riser:
                    if (p.Part == 1) { if (p.F >= Rules.RiserRest) Be(p, Act.Free); return; } // back on the ground
                    if (p.F == Rules.RiserAt) { Say(Ev.Swing, i, p.X, p.Y, (int)Move.Riser); p.Y = -20f; p.VY = -Rules.RiserUp; p.VX = p.Face * 1.6f; }
                    return;

                case Move.Vanish:
                    if (p.Part == 1) { if (p.F >= Rules.VanishRest) Be(p, Act.Free); return; }
                    if (p.F < Rules.VanishAt) { p.VX = 0f; p.VY = 0f; }
                    if (p.F == Rules.VanishGone) Say(Ev.Gone, i, p.X, p.Y);
                    if (p.F == Rules.VanishBack)
                    {
                        int side = o.X >= p.X ? 1 : -1;
                        float x = o.X + side * 150f;
                        if (Mathf.Abs(x) > Rules.Wall) { side = -side; x = o.X + side * 150f; }
                        p.X = x; p.Y = Mathf.Min(o.Y - 90f, -140f); p.Face = -side;
                        Say(Ev.Back, i, p.X, p.Y);
                    }
                    if (p.F == Rules.VanishAt) { Say(Ev.Swing, i, p.X, p.Y, (int)Move.Vanish); p.VY = 7f; }
                    return;

                case Move.Splash:
                    if (p.F < Rules.SplashAt) { p.VX = 0f; p.VY = 0f; }
                    if (p.F == Rules.SplashCut) { Cut = Rules.SplashHolds; CutBy = i; Say(Ev.Cut, i, p.X, p.Y); }
                    if (p.F == Rules.SplashAt) { p.Face = to; Say(Ev.Beam, i, p.X, p.Y); }
                    if (p.F >= Rules.SplashEnd) Be(p, p.Ground ? Act.Free : Act.Jump);
                    return;

                case Move.Drop:
                    if (p.Part == 1) { if (p.F >= (p.Touch > 0 ? 4 : Rules.DropRest)) Be(p, Act.Free); return; }
                    if (p.F == Rules.DropAt) { Say(Ev.Swing, i, p.X, p.Y, (int)Move.Drop); p.VY = Mathf.Max(p.VY, 6f); }
                    return;
            }
        }

        // ---------------------------------------------------------------- where they are

        void Go(Fighter p)
        {
            bool held = p.Act == Act.Attack && (p.Move == Move.Vanish && p.Part == 0 && p.F < Rules.VanishAt || p.Move == Move.Splash && p.F < Rules.SplashAt + 24);
            p.X += p.VX;
            if (!p.Ground && !held)
            {
                p.Y += p.VY;
                p.VY += p.Act == Act.Attack && p.Move == Move.Riser ? Rules.RiserFall : p.Act == Act.Air ? 0.82f : Rules.Fall;
                if (p.Y >= 0f)
                {
                    p.Y = 0f; p.VY = 0f;
                    int who = p == P[0] ? 0 : 1;
                    if (p.Act == Act.Air) { p.VX *= 0.5f; Be(p, Act.Down); Say(Ev.Fall, who, p.X, 0f); }
                    else
                    {
                        Say(Ev.Land, who, p.X, 0f);
                        if (p.Act == Act.Jump || p.Act == Act.Recover) { Be(p, Act.Free); p.VX *= 0.3f; }
                        else if (p.Act == Act.Attack && p.Move != Move.Splash) { p.Part = 1; p.F = 0; p.VX = 0f; }
                    }
                }
            }
            p.X = Mathf.Clamp(p.X, -Rules.Wall, Rules.Wall);
        }

        /// <summary>They can't stand in each other, nor leave each other behind.</summary>
        void Part()
        {
            Fighter a = P[0], b = P[1];
            float gap = b.X - a.X, far = Mathf.Abs(gap);
            if (far > Rules.Apart)
            {
                float by = (far - Rules.Apart) / 2f * Mathf.Sign(gap);
                a.X += by; b.X -= by;
            }
            bool Solid(Fighter p) => !p.Gone && p.Act != Act.Down && p.Y > -Rules.Tall * 0.55f;
            if (far >= Rules.Body || !Solid(a) || !Solid(b)) return;
            float push = Mathf.Min((Rules.Body - far) / 2f, 14f), side = gap > 0f || gap == 0f && a.Face > 0 ? 1f : -1f;
            a.X = Mathf.Clamp(a.X - side * push, -Rules.Wall, Rules.Wall);
            b.X = Mathf.Clamp(b.X + side * push, -Rules.Wall, Rules.Wall);
        }

        // ---------------------------------------------------------------- blows

        /// <summary>Does what they are doing touch the other one in this very step? 0 if not, else 1 and which blow of the move it is.</summary>
        static int Lands(Fighter p, Fighter o)
        {
            if (p.Act != Act.Attack || o.Safe || o.Gone) return 0;
            bool Box(float reach, float top, float bottom)
            {
                float along = (o.X - p.X) * p.Face;
                return along > -70f && along < reach && p.Y + bottom > o.Y - Rules.Tall && p.Y + top < o.Y;
            }
            switch (p.Move)
            {
                case Move.Hail:
                    if (p.Part == 0 && p.F >= Rules.HailFirst && (p.F - Rules.HailFirst) % Rules.HailEvery == 0) return Box(Rules.HailReach, -330f, -180f) ? 1 : 0;
                    return p.Part == 2 && p.F == Rules.HailLast + 1 && Box(Rules.HailReach + 50f, -330f, -180f) ? 2 : 0;
                case Move.Crescent: return p.Touch == 0 && p.F >= Rules.CrescentAt && p.F < Rules.CrescentAt + Rules.CrescentFor && Box(Rules.CrescentReach, -360f, -120f) ? 1 : 0;
                case Move.Riser: return p.Touch == 0 && p.Part == 0 && p.F >= Rules.RiserAt && p.F < Rules.RiserAt + Rules.RiserFor && Box(Rules.RiserReach, -520f, -150f) ? 1 : 0;
                case Move.Vanish: return p.Touch == 0 && p.Part == 0 && p.F >= Rules.VanishAt && p.F < Rules.VanishAt + Rules.VanishFor && Box(Rules.VanishReach, -330f, 20f) ? 1 : 0;
                case Move.Splash:
                    if (p.Touch != 0 || p.F < Rules.SplashAt || p.F >= Rules.SplashAt + Rules.SplashFor) return 0;
                    return Box(Rules.SplashReach, o.Helpless ? -900f : -390f, o.Helpless ? 900f : -90f) ? 1 : 0; // whoever is in the air already doesn't get out of it
                case Move.Drop: return p.Touch == 0 && p.Part == 0 && p.F >= Rules.DropAt && Box(Rules.DropReach, -190f, 40f) ? 1 : 0;
                default: return 0;
            }
        }

        /// <summary>i's blow has touched the other one: number n of this move, that long after it began. They may have been hit themselves by now.</summary>
        void Land(int i, int n, Move move, int f)
        {
            Fighter p = P[i], o = P[1 - i];
            bool still = p.Act == Act.Attack;
            float hurt, push, up = 0f, wears;
            int stun, stop;
            switch (move)
            {
                case Move.Hail when n == 0: hurt = Rules.HailHurts; push = 3f; stun = 17; stop = 1; wears = 4f; break;
                case Move.Hail: hurt = Rules.HailLastHurts; push = 21f; stun = 27; stop = 10; wears = 16f; break;
                case Move.Crescent: hurt = Rules.CrescentHurts; push = 20f; stun = 28; stop = 12; wears = 42f; break;
                case Move.Riser: hurt = Rules.RiserHurts; push = 3.4f; up = 22f; stun = 0; stop = 11; wears = 18f; break;
                case Move.Vanish: hurt = Rules.VanishHurts; push = 4f; up = -16f; stun = 0; stop = 13; wears = 34f; break;
                case Move.Splash: hurt = Rules.SplashHurts; push = 19f; up = 13f; stun = 0; stop = 18; wears = 60f; break;
                default: hurt = Rules.DropHurts; push = 9f; stun = 22; stop = 9; wears = 20f; break;
            }
            int which = move == Move.Hail ? n > 0 ? Rules.HailMost : (f - Rules.HailFirst) / Rules.HailEvery : 0;
            float way = o.X > p.X ? 1f : o.X < p.X ? -1f : p.Face, x = Mathf.Lerp(p.X, o.X, 0.86f), y = Mathf.Clamp(p.Y - 245f, o.Y - 330f, o.Y - 90f);

            // Whoever stood there with their guard up when the other one vanished looks the wrong way
            bool guards = o.Act == Act.Guard && !(move == Move.Vanish && o.F >= f - Rules.VanishGone);
            if (move == Move.Splash && o.Hp <= hurt * SplashThrough) guards = false; // the last of it goes through any guard
            if (guards)
            {
                bool sharp = o.F <= Rules.Sharp && o.Stun <= 0;
                if (still) p.Touch = Mathf.Max(p.Touch, 1);
                if (sharp && still)
                {
                    o.Meter = Mathf.Min(Rules.Bar * Rules.Bars, o.Meter + Rules.Bar * 0.25f);
                    o.Stun = 0; o.F = 1;
                    Stop = 9;
                    p.Touch = 1; p.NextFor = 0; p.Used = (1 << 7) - 1; // that's it for them
                    if (move == Move.Hail) { p.Part = 1; p.F = -9; }
                    else if (move == Move.Crescent) p.F -= 12;
                    p.VX = -way * 9f;
                    Say(Ev.Sharp, 1 - i, x, y, (int)move, which);
                    return;
                }
                float chip = hurt * (move == Move.Splash ? SplashThrough : 0.08f);
                o.Hp = Mathf.Max(1f, o.Hp - chip); // nobody goes down behind their guard, but for that
                o.Guard -= wears; o.Mend = Rules.GuardWait;
                o.Meter = Mathf.Min(Rules.Bar * Rules.Bars, o.Meter + chip * Rules.GainHurt);
                p.Meter = Mathf.Min(Rules.Bar * Rules.Bars, p.Meter + (move == Move.Splash || move == Move.Vanish ? 0f : hurt * Rules.Gain * 0.4f));
                Stop = Mathf.Max(Stop, Mathf.Min(stop, 6));
                if (o.Guard <= 0f)
                {
                    o.Guard = 0f;
                    Be(o, Act.Broken);
                    o.Stun = 0; o.VX = way * 12f;
                    Stop = 14;
                    Say(Ev.Break, 1 - i, x, y, (int)move, which);
                    return;
                }
                o.Stun = move == Move.Hail && n == 0 ? 9 : move == Move.Splash ? 30 : 15;
                o.VX = way * Mathf.Min(push, 14f) * 0.8f;
                Say(Ev.Block, 1 - i, x, y, (int)move, which);
                return;
            }

            if (still) p.Touch = 2;
            hurt *= Mathf.Max(Rules.Weakest, Mathf.Pow(Rules.Weaker, o.Combo));
            o.Hp = Mathf.Max(0f, o.Hp - hurt);
            o.Combo++; o.ComboHurt += hurt;
            if (move != Move.Splash && move != Move.Vanish) p.Meter = Mathf.Min(Rules.Bar * Rules.Bars, p.Meter + hurt * Rules.Gain);
            o.Meter = Mathf.Min(Rules.Bar * Rules.Bars, o.Meter + hurt * Rules.GainHurt);
            o.Mend = Rules.GuardWait;
            bool last = o.Hp <= 0f, flying = !o.Ground || up != 0f || last;
            Be(o, flying ? Act.Air : Act.Hurt);
            o.NextFor = 0;
            o.Stun = stun;
            o.Face = -(int)way;
            o.VX = way * push;
            if (flying)
            {
                if (up == 0f) { up = move == Move.Hail && n == 0 ? 6f : 12f; o.VX = way * Mathf.Min(push, 7f); }
                if (last) { up = Mathf.Max(up, 15f); o.VX = way * Mathf.Max(push * 0.7f, 9f); }
                if (o.Y >= 0f) { o.Y = -0.01f; if (up < 0f) up = 8f; } // knocked down from standing: they bounce
                o.VY = -up;
                if (move == Move.Riser && !last) o.VX = way * 2.4f;
                o.Stun = move == Move.Riser ? Rules.AfterRiser : move == Move.Vanish ? Rules.AfterSlam : Rules.AfterBlow;
            }
            else if (move == Move.Hail && n == 0 && still) p.VX = way * 3f;
            Stop = Mathf.Max(Stop, last ? 26 : stop);
            Say(Ev.Hit, 1 - i, x, y, (int)move, which);
        }
    }
}
