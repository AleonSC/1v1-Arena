using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>
    /// Everything it takes to draw the siege at one moment. The host copies it out of the Battle; online, the same numbers
    /// go to the joiner, who draws from them and plans with them too.
    /// </summary>
    public sealed class SiegeState
    {
        public struct Wall
        {
            public int Id, Side, C0, R0, C1, R1;
            public Vector2 A, B;
            public Stuff Stuff;
            /// <summary>Still part of the castle, not falling.</summary>
            public bool Held;
            /// <summary>Strain above 1 means it is about to go. The rest runs from 0 to 1.</summary>
            public float Health, Strain, Fire, Built;

            public Vector2 Middle => (A + B) / 2f;
            public bool Level => R0 == R1;
            public bool Upright => C0 == C1;
        }

        public struct Engine
        {
            public int Id, Side, Column, Row;
            public Kind Kind;
            public Vector2 At;
            /// <summary>Tilt in radians. Reload: 1 just after firing, 0 when it's ready again.</summary>
            public float Tilt, Health, Built, Reload, Aim;
            public bool Falling;

            public Vector2 Middle => At + new Vector2(0f, Kind == Kind.King ? 1.3f : 1f);
            public bool Ready => !Falling && Built >= 1f && Reload <= 0f;
        }

        public struct Man
        {
            public int Id, Side;
            public Troop Kind;
            public Vector2 At, Speed;
            public float Health, Swing;
            public bool Fighting;
        }

        public struct Flyer { public int Id, Side; public Shot Kind; public Vector2 At, Speed; }
        public struct Patch { public int Id; public float X, Left; }

        public const int Kept = 24;

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        /// <summary>Which battlefield. -1 until it is known.</summary>
        public int Map = -1;
        public float Wind;
        public int Winner = -1;
        public readonly float[] Gold = new float[2], Income = new float[2], Wait = new float[6];
        public readonly List<Wall> Walls = new List<Wall>();
        public readonly List<Engine> Engines = new List<Engine>();
        public readonly List<Man> Men = new List<Man>();
        public readonly List<Flyer> Flyers = new List<Flyer>();
        public readonly List<Patch> Patches = new List<Patch>();
        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        public float TimeLeft => Rules.Length - Time;
        public bool AtWar => Time >= Rules.Truce;
        public bool Rushing => TimeLeft < Rules.Rush;

        public float King(int side)
        {
            foreach (var e in Engines) if (e.Side == side && e.Kind == Kind.King) return e.Health;
            return 0f;
        }

        public bool Find(int id, out Engine engine)
        {
            foreach (var e in Engines) if (e.Id == id) { engine = e; return true; }
            engine = default;
            return false;
        }

        /// <summary>One side's castle by its places on the grid, to plan with.</summary>
        public void Fill(Plot plot, int side)
        {
            plot.Clear();
            plot.Gold = Gold[side];
            foreach (var w in Walls)
                if (w.Side == side && w.Held) plot.Put(w.C0, w.R0, w.C1, w.R1, new Plot.Wall { Stuff = w.Stuff, Health = w.Built < 1f ? Mathf.Max(0.7f, w.Health) : w.Health, Id = w.Id });
            foreach (var e in Engines) if (e.Side == side && !e.Falling) plot.Put(e.Kind, e.Column, e.Row);
        }

        public void Take(Battle b, float pace)
        {
            Time = b.Time; Pace = pace; Map = b.Map; Wind = b.Wind; Winner = b.Winner;
            Walls.Clear(); Engines.Clear(); Men.Clear(); Flyers.Clear(); Patches.Clear();
            for (int side = 0; side < 2; side++)
            {
                var c = b.Castles[side];
                Gold[side] = c.Gold;
                Income[side] = c.Earns;
                for (int t = 0; t < 3; t++) Wait[side * 3 + t] = b.Wait[side, t] / Rules.Of((Troop)t).Wait;
                foreach (var w in c.Truss.Beams)
                    Walls.Add(new Wall
                    {
                        Id = w.Id, Side = side, C0 = w.A.Column, R0 = w.A.Row, C1 = w.B.Column, R1 = w.B.Row, A = w.A.At, B = w.B.At, Stuff = w.Stuff, Held = w.Held,
                        Health = Mathf.Clamp01(w.Health / w.Full), Strain = w.Strain, Fire = w.Fire, Built = w.Built,
                    });
                foreach (var m in c.Machines)
                {
                    float reload = Rules.Of(m.Kind).Reload;
                    Engines.Add(new Engine
                    {
                        Id = m.Id, Side = side, Kind = m.Kind, Column = m.Column, Row = m.Row, At = m.At, Tilt = m.Tilt, Aim = m.Aim, Falling = m.Falling,
                        Health = Mathf.Clamp01(m.Health / m.Full), Built = m.Built, Reload = reload > 0f ? Mathf.Clamp01(m.Reload / reload) : 0f,
                    });
                }
            }
            foreach (var s in b.Soldiers)
                Men.Add(new Man { Id = s.Id, Side = s.Side, Kind = s.Kind, At = s.At, Speed = s.Speed, Health = Mathf.Clamp01(s.Health / Rules.Of(s.Kind).Health), Swing = s.Swing, Fighting = s.Fighting });
            foreach (var s in b.Missiles) Flyers.Add(new Flyer { Id = s.Id, Side = s.Side, Kind = s.Kind, At = s.At, Speed = s.Speed });
            foreach (var z in b.Blazes) Patches.Add(new Patch { Id = z.Id, X = z.X, Left = z.Left });
            MomentCount = b.Forgotten + b.Moments.Count;
            for (int n = Mathf.Max(b.Forgotten, MomentCount - Kept); n < MomentCount; n++) Moments[n % Kept] = b.Moments[n - b.Forgotten];
        }

        // ---------------------------------------------------------------- in between two updates

        readonly Dictionary<int, int> before = new Dictionary<int, int>();

        /// <summary>The moment `t` of the way from a to b. What isn't in both comes from b.</summary>
        public void Blend(SiegeState a, SiegeState b, float t)
        {
            Copy(b);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            before.Clear();
            for (int i = 0; i < a.Walls.Count; i++) before[a.Walls[i].Id] = i;
            for (int i = 0; i < Walls.Count; i++)
            {
                var w = Walls[i];
                if (!before.TryGetValue(w.Id, out int k)) continue;
                w.A = Vector2.Lerp(a.Walls[k].A, w.A, t); w.B = Vector2.Lerp(a.Walls[k].B, w.B, t);
                Walls[i] = w;
            }
            before.Clear();
            for (int i = 0; i < a.Engines.Count; i++) before[a.Engines[i].Id] = i;
            for (int i = 0; i < Engines.Count; i++)
            {
                var e = Engines[i];
                if (!before.TryGetValue(e.Id, out int k)) continue;
                var old = a.Engines[k];
                e.At = Vector2.Lerp(old.At, e.At, t); e.Tilt = Mathf.Lerp(old.Tilt, e.Tilt, t); e.Aim = Mathf.Lerp(old.Aim, e.Aim, t);
                if (old.Reload >= e.Reload) e.Reload = Mathf.Lerp(old.Reload, e.Reload, t);
                Engines[i] = e;
            }
            before.Clear();
            for (int i = 0; i < a.Men.Count; i++) before[a.Men[i].Id] = i;
            for (int i = 0; i < Men.Count; i++)
            {
                var m = Men[i];
                if (!before.TryGetValue(m.Id, out int k)) continue;
                m.At = Vector2.Lerp(a.Men[k].At, m.At, t);
                if (a.Men[k].Swing >= m.Swing) m.Swing = Mathf.Lerp(a.Men[k].Swing, m.Swing, t);
                Men[i] = m;
            }
            before.Clear();
            for (int i = 0; i < a.Flyers.Count; i++) before[a.Flyers[i].Id] = i;
            for (int i = 0; i < Flyers.Count; i++)
            {
                var f = Flyers[i];
                if (!before.TryGetValue(f.Id, out int k)) continue;
                f.At = Vector2.Lerp(a.Flyers[k].At, f.At, t); f.Speed = Vector2.Lerp(a.Flyers[k].Speed, f.Speed, t);
                Flyers[i] = f;
            }
        }

        void Copy(SiegeState from)
        {
            Time = from.Time; Pace = from.Pace; Map = from.Map; Wind = from.Wind; Winner = from.Winner; MomentCount = from.MomentCount;
            from.Gold.CopyTo(Gold, 0); from.Income.CopyTo(Income, 0); from.Wait.CopyTo(Wait, 0); from.Moments.CopyTo(Moments, 0);
            Walls.Clear(); Walls.AddRange(from.Walls);
            Engines.Clear(); Engines.AddRange(from.Engines);
            Men.Clear(); Men.AddRange(from.Men);
            Flyers.Clear(); Flyers.AddRange(from.Flyers);
            Patches.Clear(); Patches.AddRange(from.Patches);
        }

        // ---------------------------------------------------------------- as numbers

        // Read and Write walk the same fields in the same order. A float holds whole numbers up to 24 bits exactly, so
        // small ones share: `bits` collects them, lowest first.
        readonly List<float> data = new List<float>();
        float[] source;
        int at, bits, used;
        bool writing;

        public float[] Write(float[] into)
        {
            data.Clear();
            at = 0; writing = true;
            Walk();
            if (into == null || into.Length != data.Count) into = new float[data.Count];
            data.CopyTo(into);
            return into;
        }

        /// <summary>False if the numbers don't add up.</summary>
        public bool Read(float[] from)
        {
            if (from == null || from.Length < 8) return false;
            source = from; at = 0; writing = false;
            Walk();
            return at == from.Length;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Wind);
            Bits(ref Map, 3, 1); Bits(ref Winner, 3, 1); Flush();
            Pass(Gold); Pass(Income); Pass(Wait);
            Pass(ref MomentCount);
            for (int i = 0; i < Kept; i++)
            {
                int what = (int)Moments[i].What;
                Bits(ref what, 6); Bits(ref Moments[i].Side, 1); Flush();
                Moments[i].What = (Happening)what;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Size);
            }
            for (int i = 0, n = Count(Walls); i < n; i++)
            {
                var w = Walls[i];
                int stuff = (int)w.Stuff, held = w.Held ? 1 : 0;
                Bits(ref w.Id, 20); Bits(ref w.Side, 1); Flush();
                Bits(ref w.C0, 4); Bits(ref w.R0, 4); Bits(ref w.C1, 4); Bits(ref w.R1, 4); Bits(ref stuff, 1); Bits(ref held, 1); Bits(ref w.Built, 5); Flush();
                Bits(ref w.Health, 7); Bits(ref w.Strain, 7, 2f); Bits(ref w.Fire, 6); Flush();
                Pass(ref w.A); Pass(ref w.B);
                w.Stuff = (Stuff)stuff; w.Held = held == 1;
                Walls[i] = w;
            }
            for (int i = 0, n = Count(Engines); i < n; i++)
            {
                var e = Engines[i];
                int kind = (int)e.Kind, falling = e.Falling ? 1 : 0;
                Bits(ref e.Id, 20); Bits(ref e.Side, 1); Flush();
                Bits(ref kind, 4); Bits(ref e.Column, 4); Bits(ref e.Row, 4); Bits(ref falling, 1); Bits(ref e.Built, 6); Flush();
                Bits(ref e.Health, 10); Bits(ref e.Reload, 10); Flush();
                Pass(ref e.At); Pass(ref e.Tilt); Pass(ref e.Aim);
                e.Kind = (Kind)kind; e.Falling = falling == 1;
                Engines[i] = e;
            }
            for (int i = 0, n = Count(Men); i < n; i++)
            {
                var m = Men[i];
                int kind = (int)m.Kind, fighting = m.Fighting ? 1 : 0;
                Bits(ref m.Id, 20); Bits(ref m.Side, 1); Bits(ref kind, 2); Flush();
                Bits(ref m.Health, 8); Bits(ref m.Swing, 8); Bits(ref fighting, 1); Flush();
                Pass(ref m.At); Pass(ref m.Speed);
                m.Kind = (Troop)kind; m.Fighting = fighting == 1;
                Men[i] = m;
            }
            for (int i = 0, n = Count(Flyers); i < n; i++)
            {
                var f = Flyers[i];
                int kind = (int)f.Kind;
                Bits(ref f.Id, 20); Bits(ref f.Side, 1); Bits(ref kind, 3); Flush();
                Pass(ref f.At); Pass(ref f.Speed);
                f.Kind = (Shot)kind;
                Flyers[i] = f;
            }
            for (int i = 0, n = Count(Patches); i < n; i++)
            {
                var p = Patches[i];
                Pass(ref p.Id); Pass(ref p.X); Pass(ref p.Left);
                Patches[i] = p;
            }
        }

        /// <summary>The length of a list, which makes room for as many when reading.</summary>
        int Count<T>(List<T> list)
        {
            int n = list.Count;
            Pass(ref n);
            if (writing) return n;
            list.Clear();
            for (int i = 0; i < n && i < 1000; i++) list.Add(default);
            return list.Count;
        }

        void Pass(ref float v)
        {
            if (writing) data.Add(v);
            else v = at < source.Length ? source[at] : 0f;
            at++;
        }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        void Pass(float[] v) { for (int i = 0; i < v.Length; i++) Pass(ref v[i]); }

        /// <summary>A whole number of this many bits. `below`: how far under 0 it can go.</summary>
        void Bits(ref int v, int size, int below = 0)
        {
            if (!writing && used == 0) { float f = 0f; Pass(ref f); bits = Mathf.RoundToInt(f); }
            if (writing) bits |= Mathf.Clamp(v + below, 0, (1 << size) - 1) << used;
            else v = (bits >> used & (1 << size) - 1) - below;
            used += size;
        }
        /// <summary>A number from 0 to `most`, in steps.</summary>
        void Bits(ref float v, int size, float most = 1f)
        {
            int steps = (1 << size) - 1, n = Mathf.RoundToInt(Mathf.Clamp01(v / most) * steps);
            Bits(ref n, size);
            if (!writing) v = n * most / steps;
        }
        void Flush()
        {
            if (writing) { float f = bits; Pass(ref f); }
            bits = used = 0;
        }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// </summary>
    public sealed class SiegeStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly SiegeState[] ring = new SiegeState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public SiegeStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new SiegeState(); }

        SiegeState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new round: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(SiegeState into, float dt)
        {
            if (count == 0) return false;
            var newest = Back(0);
            since += dt;
            float target = newest.Time + (since - Delay) * newest.Pace;
            clock += dt * newest.Pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Time);
            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).Time > clock) older++;
            if (most == 0) { into.Blend(newest, newest, 1f); return true; }
            SiegeState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
