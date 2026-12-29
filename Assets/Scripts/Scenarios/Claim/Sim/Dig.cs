using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Claim.Sim
{
    /// <summary>
    /// The whole game: two miners, their ships, the rocks and all the ore. No scene objects, no clock and no dice of its own, so the
    /// same sticks always lead to the same game. That is what lets the joiner of an online game fly on ahead of what they hear from
    /// the host. What can be done with a cutter and a charge is in Dig.Tools.cs.
    /// </summary>
    public sealed partial class Dig : ITold<Event>
    {
        public const int MaxPieces = 40, MaxCharges = Rules.Out * 2;
        const float Dt = Rules.Frame;

        public Field Field { get; private set; }
        public readonly Miner[] M = { new Miner(), new Miner() };
        public readonly Ship[] Ships = { new Ship(0), new Ship(1) };
        public readonly Piece[] Pieces = new Piece[MaxPieces];
        public readonly Charge[] Charges = new Charge[MaxCharges];
        /// <summary>Of every vein: how many pieces are left, plus how far the next one is cut out. Below 0: seconds until it is full again.</summary>
        public float[] Left;
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 18;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        public int Tick { get; set; }
        public int Winner = -1;
        int dice;
        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. How everything flies can be foreseen, and what
        /// this player does and what goes by the clock. Not what comes of it for the other one, nor what the other one's hands do:
        /// that waits for the host's word, and so does the end. -1: this is the host's.
        /// </summary>
        public int Led = -1;
        /// <summary>Only the host can say what becomes of this player, or what they do.</summary>
        bool Waits(int i) => Led >= 0 && Led != i;

        public bool Over => Winner >= 0;
        public float Time => Tick * Dt;
        /// <summary>The big nugget has come.</summary>
        public bool Rushed => Tick >= RushTick;
        const int RushTick = (int)((Rules.Seconds - Rules.RushAt) * 60f);

        public Dig(int seed)
        {
            dice = seed & 0xFFFFF;
            Field = new Field(seed);
            Left = new float[Field.Veins.Count];
            for (int k = 0; k < Left.Length; k++) Left[k] = Rules.Stock[(int)Field.Veins[k].Kind];
            for (int i = 0; i < 2; i++)
            {
                M[i].Pos = Ships[i].Intake + Ships[i].Ahead * 9f + Vector3.up * 2f;
                M[i].Yaw = i == 0 ? 90f : -90f;
                M[i].Held.Yaw = M[i].Yaw;
            }
            for (int k = 0; k < MaxPieces; k++) Pieces[k] = Piece.None;
        }

        // ---------------------------------------------------------------- little helpers

        /// <summary>0 to 1.</summary>
        float Roll() { dice = (dice * 29 + 7919) % 1000003; return dice / 1000003f; }
        Vector3 Any() { var v = new Vector3(Roll() * 2f - 1f, Roll() * 2f - 1f, Roll() * 2f - 1f); return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.up; }

        void Say(Ev kind, int who, Vector3 at, int n = 0)
        {
            var e = new Event { Kind = kind, Who = who, At = at, N = n, When = Tick % Event.Round };
            Events.Add(e);
            Moments.Add(e);
        }

        public static Vector3 Unit(Vector3 v, Vector3 otherwise) { float m = v.magnitude; return m > 1e-5f ? v / m : otherwise; }

        /// <summary>The point of a line from a to b that is nearest to p.</summary>
        public static Vector3 Nearest(Vector3 a, Vector3 b, Vector3 p)
        {
            var d = b - a;
            float l = d.sqrMagnitude;
            return l < 1e-6f ? a : a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / l);
        }

        /// <summary>What a miner has on the line, in worth.</summary>
        public int Haul(int i) { int sum = 0; for (int k = 0; k < M[i].Count; k++) sum += Pieces[M[i].Line[k]].Worth; return sum; }

        /// <summary>Where a line begins: at the belt.</summary>
        public static Vector3 Belt(Miner m) => m.Pos - m.Fwd * 0.35f;

        /// <summary>From where a miner is seen by whoever plays them. The cutter goes by the same eye, so that it hits what is under the cross.</summary>
        public Vector3 Eye(Miner m) => Eye(m.Pos, m.Turn, Time);
        public Vector3 Eye(Vector3 pos, Quaternion turn, float time)
        {
            Vector3 over = pos + turn * new Vector3(0.85f, 1.25f, 0f), back = turn * new Vector3(0.10f, 0.05f, -1f);
            float far = 6.2f;
            // Not into a rock, nor through one
            float room = Mathf.Min(Field.Trace(over, back.normalized, far + 0.7f, time, out _), far + 0.7f);
            for (int s = 0; s < 2; s++)
                for (float t = 0f; t < room; t += 0.5f)
                    if (InShip(Ships[s], over + back * t, 0.5f)) { room = t; break; }
            return over + back * Mathf.Max(0.2f, room - 0.7f);
        }

        static bool InShip(Ship s, Vector3 p, float more) => (Nearest(s.Stern, s.Bow, p) - p).sqrMagnitude < (Ship.Thick + more) * (Ship.Thick + more);

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            M[0].Held = a; M[1].Held = b;
            if (Tick == RushTick) Rush();
            for (int i = 0; i < 2; i++) Fly(i);
            Drift();
            Tow();
            Meet();
            // Both at the same moment: whoever is knocked out in this step still had their hands on the button
            bool a0 = M[0].Awake, b0 = M[1].Awake;
            Point(0); Point(1);
            Work(0, a0); Work(1, b0);
            Smoulder();
            Homes();
            Grow();
            Judge();
        }

        void Fly(int i)
        {
            var m = M[i];
            var s = m.Held;
            m.Peace = Mathf.Max(0f, m.Peace - Dt);
            m.Safe = Mathf.Max(0f, m.Safe - Dt);
            m.NoSnag = Mathf.Max(0f, m.NoSnag - Dt);
            m.BumpIn = Mathf.Max(0f, m.BumpIn - Dt);
            if (m.Peace <= 0f) m.Heat = Mathf.Max(0f, m.Heat - Rules.Cool * Dt);
            if (m.Charges < Rules.Charges && (m.ChargeIn -= Dt) <= 0f) { m.Charges++; m.ChargeIn = Rules.ChargeEvery; Say(Ev.Restock, i, m.Pos); }

            bool awake = m.Awake;
            if (!awake && (m.Dazed -= Dt) <= 0f) { m.Dazed = 0f; m.Safe = Rules.SafeFor; m.Heat = 0f; Say(Ev.Woken, i, m.Pos); }
            // Out cold you still look about, but that is all
            m.Yaw = s.Yaw; m.Pitch = Mathf.Clamp(s.Pitch, -Rules.Steepest, Rules.Steepest);

            var move = Vector2.ClampMagnitude(s.Move, 1f);
            m.Boosting = awake && s.Boost && move.sqrMagnitude > 0.01f && m.Fuel > (m.Boosting ? 0f : 12f);
            m.Fuel = Mathf.Clamp(m.Fuel + (m.Boosting ? -Rules.BoostUse : Rules.FuelBack) * Dt, 0f, 100f);
            var turn = m.Turn;
            if (awake) m.Vel += (turn * new Vector3(move.x, 0f, move.y)) * ((m.Boosting ? Rules.BoostPush : Rules.Push) * Dt);
            m.Vel *= 1f - (awake ? Rules.Drag : 0.5f) * Dt;

            // Too far out
            float far = m.Pos.magnitude;
            if (far > Rules.Edge) m.Vel -= m.Pos / far * (Mathf.Min(far - Rules.Edge, 12f) * 9f * Dt);
        }

        /// <summary>Loose ore, and ore on its way into a ship.</summary>
        void Drift()
        {
            for (int k = 0; k < MaxPieces; k++)
            {
                ref var p = ref Pieces[k];
                if (!p.There) continue;
                if (p.Fuse > 0f && (p.Fuse -= Dt) <= 0f)
                {
                    if (p.On < 0 || !Waits(p.On)) { Shatter(k); continue; }
                    p.Fuse = 0.001f;
                }
                if (p.Into >= 0)
                {
                    // Nothing stops it now
                    var ship = Ships[p.Into];
                    var to = ship.Intake - ship.Ahead * 2.5f - p.Pos;
                    p.Vel = Unit(to, Vector3.up) * Mathf.Max(20f, p.Vel.magnitude);
                    if (to.magnitude < 1.6f) Bank(k);
                    continue;
                }
                p.Vel *= 1f - (p.On >= 0 ? Rules.TowDrag : Rules.FreeDrag) * Dt;
                float far = p.Pos.magnitude;
                if (far > Rules.Edge) p.Vel -= p.Pos / far * (Mathf.Min(far - Rules.Edge, 12f) * 6f * Dt);
                if (p.On >= 0) continue;

                p.Age += Dt;
                if (p.Age > Rules.Litter && p.Kind != Ore.Nugget) { Say(Ev.Litter, 0, p.Pos, (int)p.Kind); Lose(k); continue; }
                // Straight to whoever has just cut it out
                if (p.Home > 0f && p.By >= 0)
                {
                    p.Home -= Dt;
                    var m = M[p.By];
                    if (m.Awake && m.Count < Rules.Most) p.Vel += (Unit(m.Pos - p.Pos, Vector3.up) * 21f - p.Vel) * Mathf.Min(1f, 5f * Dt);
                }
                // To whoever is nearer
                int taker = -1;
                float near = Rules.Snag + p.Radius;
                for (int i = 0; i < 2; i++)
                {
                    var m = M[i];
                    float away = (m.Pos - p.Pos).magnitude;
                    if (m.Awake && m.NoSnag <= 0f && m.Count < Rules.Most && away < near && p.Fuse <= 0f) { taker = i; near = away; }
                }
                if (taker >= 0) { Hook(taker, k); continue; }
                for (int s = 0; s < 2; s++)
                    if (Ships[s].Jam <= 0f && (Ships[s].Intake - p.Pos).magnitude < Rules.Swallow) { p.Into = s; break; }
            }
        }

        void Hook(int i, int k)
        {
            var m = M[i];
            ref var p = ref Pieces[k];
            m.Line[m.Count++] = k;
            p.On = i; p.By = i; p.Home = 0f;
            Say(Ev.Hooked, i, p.Pos, (int)p.Kind);
        }

        void Lose(int k) { Pieces[k] = Piece.None; Unstick(Stuck.Piece, k); }

        int Spawn(Ore kind, Vector3 at, Vector3 vel, int by)
        {
            int slot = -1;
            for (int k = 0; k < MaxPieces; k++) if (!Pieces[k].There) { slot = k; break; }
            if (slot < 0)
            {
                // Full up: the oldest loose piece goes
                for (int k = 0; k < MaxPieces; k++)
                    if (Pieces[k].On < 0 && Pieces[k].Into < 0 && Pieces[k].Kind != Ore.Nugget && (slot < 0 || Pieces[k].Age > Pieces[slot].Age)) slot = k;
                if (slot < 0) return -1;
                Unstick(Stuck.Piece, slot);
            }
            Pieces[slot] = new Piece { There = true, Kind = kind, Pos = at, Vel = vel, On = -1, By = by, Into = -1 };
            return slot;
        }

        /// <summary>One minute left: a nugget as big as a car comes in from above, right in the middle.</summary>
        void Rush()
        {
            Spawn(Ore.Nugget, new Vector3(0f, 74f, 0f), Vector3.down * 14.5f, -1);
            Say(Ev.Rush, 0, new Vector3(0f, 74f, 0f));
        }

        /// <summary>Everything moves, and the lines hold on to what is on them.</summary>
        void Tow()
        {
            for (int i = 0; i < 2; i++)
            {
                var m = M[i];
                Vector3 was = m.Pos;
                m.Pos += m.Vel * Dt;
                for (int k = 0; k < m.Count; k++) Pieces[m.Line[k]].Pos += Pieces[m.Line[k]].Vel * Dt;
                if (m.Count > 0)
                {
                    var before = m.Pos;
                    for (int n = 0; n < 4; n++)
                    {
                        Vector3 a = m.Pos;
                        float wa = 1f / Rules.SuitMass;
                        for (int k = 0; k < m.Count; k++)
                        {
                            ref var p = ref Pieces[m.Line[k]];
                            var d = p.Pos - a;
                            float l = d.magnitude, gap = Rules.Gap + (p.Radius - 0.6f) + (k == 0 ? 0.5f : 0f), wb = 1f / p.Mass;
                            if (l > gap)
                            {
                                var fix = d * ((l - gap) / l / (wa + wb));
                                if (k == 0) m.Pos += fix * wa;
                                else { ref var q = ref Pieces[m.Line[k - 1]]; q.Pos += fix * wa; q.Vel += fix * (wa / Dt); }
                                p.Pos -= fix * wb; p.Vel -= fix * (wb / Dt);
                            }
                            a = p.Pos; wa = wb;
                        }
                    }
                    m.Vel += (m.Pos - before) / Dt;
                }
                if (m.Vel.sqrMagnitude > 60f * 60f) m.Vel = m.Vel.normalized * 60f;
                Knock(i);
            }
            for (int k = 0; k < MaxPieces; k++)
            {
                ref var p = ref Pieces[k];
                if (!p.There) continue;
                if (p.On < 0) p.Pos += p.Vel * Dt;
                if (p.Vel.sqrMagnitude > 70f * 70f) p.Vel = p.Vel.normalized * 70f;
                if (p.Into < 0) Knock(k, ref p);
            }
        }

        /// <summary>A miner against rock and ships.</summary>
        void Knock(int i)
        {
            var m = M[i];
            if (!Solid(m.Pos, Rules.Body, out var at, out var away)) return;
            float into = -Vector3.Dot(m.Vel, away);
            m.Pos = at;
            if (into <= 0f) return;
            m.Vel += away * (into * 1.35f);
            if (into > 9f && m.BumpIn <= 0f) { m.BumpIn = 0.3f; Say(Ev.Bump, i, m.Pos - away * Rules.Body, (int)into); }
        }

        void Knock(int k, ref Piece p)
        {
            if (!Solid(p.Pos, p.Radius * 0.85f, out var at, out var away)) return;
            float into = -Vector3.Dot(p.Vel, away);
            p.Pos = at;
            if (into <= 0f) return;
            p.Vel += away * (into * 1.4f);
            if (p.Kind == Ore.Crystal && into > Rules.Shatter && p.Fuse <= 0f) p.Fuse = 0.02f;
            else if (into > 6f) Say(Ev.Clunk, Mathf.Max(0, p.On), p.Pos, (int)into);
        }

        /// <summary>Whether something this big would be inside rock or a ship there; where it should be instead, and which way that is.</summary>
        bool Solid(Vector3 p, float size, out Vector3 at, out Vector3 away)
        {
            at = p; away = Vector3.up;
            foreach (var r in Field.Rocks)
            {
                float round = r.Size * Rock.Highest + size;
                if ((p - r.Pos).sqrMagnitude > round * round) continue;
                float room = r.Room(p, Time) - size;
                if (room >= 0f) continue;
                away = r.Out(p, Time);
                at = p - away * room;
                return true;
            }
            foreach (var s in Ships)
            {
                var off = p - Nearest(s.Stern, s.Bow, p);
                float far = off.magnitude, room = far - Ship.Thick - size;
                if (room >= 0f) continue;
                away = Unit(off, Vector3.up);
                at = p - away * room;
                return true;
            }
            return false;
        }

        /// <summary>Into each other, and into the rival's ore.</summary>
        void Meet()
        {
            var off = M[1].Pos - M[0].Pos;
            float far = off.magnitude;
            if (far < Rules.Reaches)
            {
                var away = Unit(off, Vector3.up);
                float hard = Vector3.Dot(M[0].Vel - M[1].Vel, away);
                M[0].Pos -= away * ((Rules.Reaches - far) * 0.5f); M[1].Pos += away * ((Rules.Reaches - far) * 0.5f);
                if (hard > 0f) { M[0].Vel -= away * (hard * 0.8f); M[1].Vel += away * (hard * 0.8f); }
                if (hard > 13f && M[0].BumpIn <= 0f && M[1].BumpIn <= 0f)
                {
                    M[0].BumpIn = M[1].BumpIn = 0.5f;
                    // Whoever boosts into the other knocks the ore off their line
                    for (int i = 0; i < 2; i++)
                    {
                        if (!M[1 - i].Boosting || M[i].Safe > 0f || Led >= 0) continue;
                        Say(Ev.Ram, i, (M[0].Pos + M[1].Pos) * 0.5f);
                        Loosen(i, 0, 1 - i, Ev.Cut);
                        Hurt(i, 0.4f);
                    }
                    if (!M[0].Boosting && !M[1].Boosting) Say(Ev.Bump, 0, (M[0].Pos + M[1].Pos) * 0.5f, (int)hard);
                }
            }
            for (int k = 0; k < MaxPieces; k++)
            {
                ref var p = ref Pieces[k];
                if (!p.There || p.Into >= 0 || p.By < 0) continue;
                int i = 1 - p.By;
                var m = M[i];
                if (p.On == i || m.Safe > 0f || m.BumpIn > 0f) continue;
                var to = m.Pos - p.Pos;
                if (to.magnitude > Rules.Body + p.Radius) continue;
                var away = Unit(to, Vector3.up);
                float hard = Vector3.Dot(p.Vel - m.Vel, away);
                if (hard < Rules.Wallop) continue;
                m.BumpIn = 0.5f;
                m.Vel += away * (hard * Mathf.Min(1f, p.Mass / 2f)); p.Vel -= away * (hard * 0.7f);
                Say(Ev.Wallop, i, p.Pos, (int)p.Kind);
                Hurt(i, 0.22f + 0.22f * p.Mass);
                if (p.Kind == Ore.Crystal && p.Fuse <= 0f && !Waits(i)) p.Fuse = 0.02f;
            }
        }

        // ---------------------------------------------------------------- lines and suits

        /// <summary>Everything from the k-th piece on comes off a miner's line.</summary>
        void Loosen(int i, int from, int by, Ev why)
        {
            var m = M[i];
            if (from < 0 || from >= m.Count || Waits(i)) return;
            for (int k = from; k < m.Count; k++)
            {
                ref var p = ref Pieces[m.Line[k]];
                p.On = -1; p.By = by; p.Age = 0f; p.Home = 0f;
                if (why == Ev.Cut) p.Vel += Any() * 2.5f;
            }
            Say(why, i, Pieces[m.Line[from]].Pos, m.Count - from);
            m.Count = from;
            m.NoSnag = Rules.NoSnag;
        }

        /// <summary>Takes one piece out of the middle of whatever line it is on. The others close up.</summary>
        void Unhook(int k)
        {
            int i = Pieces[k].On;
            if (i < 0) return;
            var m = M[i];
            int at = System.Array.IndexOf(m.Line, k, 0, m.Count);
            if (at >= 0) { for (int n = at; n < m.Count - 1; n++) m.Line[n] = m.Line[n + 1]; m.Count--; }
            Pieces[k].On = -1;
        }

        /// <param name="cut">By a cutter: whether that stays on them is up to the other one's hands, or to where they really are.</param>
        void Hurt(int i, float much, bool cut = false)
        {
            var m = M[i];
            if (m.Safe > 0f || !m.Awake || Over) return;
            m.Heat += much; m.Peace = Rules.CoolAfter;
            if (m.Heat < 1f) return;
            if (Waits(i) || cut && Led >= 0) { m.Heat = 0.999f; return; }
            m.Heat = 1f; m.Dazed = Rules.DazedFor;
            Say(Ev.Dazed, i, m.Pos);
            Loosen(i, 0, 1 - i, Ev.Dropped);
        }

        // ---------------------------------------------------------------- ships

        void Homes()
        {
            for (int s = 0; s < 2; s++)
            {
                var ship = Ships[s];
                var m = M[s];
                ship.Alarm = Mathf.Max(0f, ship.Alarm - Dt);
                ship.HatchIn = Mathf.Max(0f, ship.HatchIn - Dt);
                if (ship.Alarm <= 0f) ship.Hatch = Mathf.Max(0f, ship.Hatch - 0.35f * Dt);
                if (ship.Jam > 0f && (ship.Jam -= Dt) <= 0f) { ship.Jam = 0f; Say(Ev.Unjam, s, ship.Intake); }
                ship.BankIn = Mathf.Max(0f, ship.BankIn - Dt);
                if (m.Count == 0 || ship.Jam > 0f || ship.BankIn > 0f || !m.Awake || (m.Pos - ship.Intake).magnitude > Rules.Mouth) continue;
                // One after the other, from the near end of the line
                int k = m.Line[0];
                Unhook(k);
                Pieces[k].Into = s; Pieces[k].By = s; Pieces[k].Fuse = 0f;
                ship.BankIn = Rules.BankEvery;
            }
        }

        void Bank(int k)
        {
            var p = Pieces[k];
            var ship = Ships[p.Into];
            int s = p.Into, worth = p.Worth;
            bool trap = false;
            for (int c = 0; c < MaxCharges; c++) if (Charges[c].State == Stuck.Piece && Charges[c].On == k) trap = true;
            if (trap && Waits(s)) return;
            Lose(k);
            if (trap) { Say(Ev.Booby, s, ship.Intake); Jam(s, true); return; }
            if (Over) return;
            ship.Score += worth;
            Say(Ev.Bank, s, ship.Intake, worth);
        }

        /// <summary>First to the goal. Both in the same moment: whoever has more, or else it goes on until somebody has.</summary>
        void Judge()
        {
            int a = Ships[0].Score, b = Ships[1].Score;
            if (Over || Led >= 0 || Mathf.Max(a, b) < Rules.Goal || a == b) return;
            Winner = a > b ? 0 : 1;
            Say(Ev.Won, Winner, Ships[Winner].Intake);
        }

        /// <summary>A charge has gone off in an intake.</summary>
        void Jam(int s, bool inside)
        {
            if (Waits(s)) return;
            var ship = Ships[s];
            ship.Jam = Rules.JamFor;
            Say(Ev.Jam, s, ship.Intake);
            if (inside) Spill(s, Rules.JamLoss, ship.Intake + ship.Ahead * 4f, ship.Ahead, -1);
        }

        /// <summary>Ore comes out of a silo again.</summary>
        int Spill(int s, int most, Vector3 from, Vector3 way, int by)
        {
            var ship = Ships[s];
            int gone = 0;
            while (gone < most && ship.Score > 0)
            {
                var kind = most - gone >= 3 && ship.Score >= 3 ? Ore.Gold : Ore.Iron;
                int worth = Rules.Worth[(int)kind];
                if (Spawn(kind, from + Any() * 0.8f, (way + Any() * 0.45f) * (7f + 5f * Roll()), by) < 0) break;
                ship.Score -= worth; gone += worth;
            }
            ship.Lost += gone;
            return gone;
        }

        /// <summary>Veins fill up again.</summary>
        void Grow()
        {
            for (int k = 0; k < Left.Length; k++)
                if (Left[k] < 0f && (Left[k] += Dt) >= 0f) Left[k] = Rules.Stock[(int)Field.Veins[k].Kind];
        }

        // ---------------------------------------------------------------- over the network

        readonly bool[] there = new bool[MaxPieces];

        public void Sync(Tape t)
        {
            int tick = Tick;
            t.Do(ref tick); t.Do(ref Winner); t.Do(ref dice);
            Tick = tick; Winner = Mathf.Clamp(Winner, -1, 1);
            for (int i = 0; i < 2; i++) M[i].Sync(t);
            for (int i = 0; i < 2; i++) Ships[i].Sync(t);
            // Most of the time there is much less ore about than there could be
            for (int k = 0; k < MaxPieces; k++) there[k] = Pieces[k].There;
            t.Do(there);
            for (int k = 0; k < MaxPieces; k++) if (there[k]) Pieces[k].Sync(t); else Pieces[k] = Piece.None;
            for (int k = 0; k < MaxCharges; k++) Charges[k].Sync(t);
            // And most veins are full
            for (int k = 0; k < Left.Length; k++)
            {
                if (k % 12 == 0) t.Open();
                float stock = Rules.Stock[(int)Field.Veins[k].Kind], left = Left[k];
                bool full = left == stock;
                if (full) left = 0f;
                t.Rare(ref full); t.Rare(ref left);
                Left[k] = full ? stock : left;
                if (k % 12 == 11 || k == Left.Length - 1) t.Close();
            }
            Moments.Sync(t);
            if (t.Writing) return;
            // Whatever may have become of the word: nothing points at what isn't there
            foreach (var m in M)
            {
                int most = m.Target == Aim.Nothing ? 0 : m.Target == Aim.Rock ? Field.Rocks.Count : m.Target == Aim.Vein ? Left.Length : m.Target == Aim.Loose ? MaxPieces : m.Target == Aim.Line ? Rules.Most : m.Target == Aim.Charge ? MaxCharges : 2;
                m.Which = Mathf.Clamp(m.Which, Mathf.Min(0, most - 1), most - 1);
            }
            for (int k = 0; k < MaxCharges; k++)
            {
                ref var c = ref Charges[k];
                c.On = Mathf.Clamp(c.On, 0, (c.State == Stuck.Rock ? Field.Rocks.Count : c.State == Stuck.Piece ? MaxPieces : 2) - 1);
            }
        }
    }
}
