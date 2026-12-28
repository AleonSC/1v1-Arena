using UnityEngine;

namespace Loops.Sim
{
    /// <summary>
    /// What to do next. Hold: nobody opens this one, so do it for your next self. Stay: not long enough yet. Done: long enough. Go: it's
    /// open, or will be on arrival. Soon: somebody will open it in a moment. Far: the last loop, and nobody will.
    /// </summary>
    public enum Task : byte { Hold, Stay, Done, Go, Soon, Far }

    /// <summary>One piece of advice. Gate: 0 door, 1 bridge, 2 shutter, 3 hatch. At: where. Left: seconds, for Stay and Soon.</summary>
    public struct Advice { public Task Task; public int Gate, Side; public Vector2 At; public float Left; }

    /// <summary>
    /// Tells a player what to do next. It only watches, so it works the same on the joiner's machine: whatever was open in the last
    /// loop will be open at the same moment in this one, unless somebody got rubbed out.
    /// </summary>
    public sealed class Guide
    {
        /// <summary>How long to hold something so that the next self gets past it, and for how long it's worth waiting for somebody else to.</summary>
        public const float LongEnough = 4f, WorthIt = 6f;

        bool[][] was = Fresh(), now = Fresh();
        readonly float[] held = new float[2 * 3];
        int loop = 1, last;

        static bool[][] Fresh() { var a = new bool[6][]; for (int i = 0; i < 6; i++) a[i] = new bool[Rules.Ticks]; return a; }

        public void Reset()
        {
            was = Fresh(); now = Fresh(); loop = 1; last = 0;
            System.Array.Clear(held, 0, held.Length);
        }

        /// <summary>Have a look. As often as you like, once a frame will do.</summary>
        public void Watch(Voyage v)
        {
            if (v.Loop != loop)
            {
                (was, now) = (now, was);
                foreach (var a in now) System.Array.Clear(a, 0, a.Length);
                if (v.Loop != loop + 1) foreach (var a in was) System.Array.Clear(a, 0, a.Length); // missed one
                System.Array.Clear(held, 0, held.Length);
                loop = v.Loop; last = 0;
            }
            if (v.Phase != Phase.Run || v.T <= last) return;
            for (int i = 0; i < 6; i++)
            {
                bool open = v.Open[i] >= (i / 2 == 1 ? 0.95f : Rules.Enough);
                for (int t = last; t < v.T; t++) now[i][t] = open;
            }
            for (int p = 0; p < 2; p++)
                for (int g = 0; g < 3; g++)
                    if (Holds(v.Live[p], g, 0) || Holds(v.Live[p], g, 1)) held[p * 3 + g] += (v.T - last) * Rules.Frame;
            last = v.T;
        }

        /// <summary>Held for long enough in this loop: the next self can count on it.</summary>
        public bool Did(int who, int gate) => held[who * 3 + gate] >= LongEnough;

        static bool Holds(Self s, int gate, int side)
        {
            int station = Deck.Station((Kind)gate, side);
            if (!s.On || s.Act == Act.Fall || s.Act == Act.Out) return false;
            return gate == 1 ? (s.At - Deck.At(station, 0)).sqrMagnitude < Rules.Plate * Rules.Plate : s.Holds && s.Station == station;
        }

        /// <summary>Somebody else has hold of it right now.</summary>
        static bool Others(Voyage v, int who, int gate, int side)
        {
            if (Holds(v.Live[1 - who], gate, side)) return true;
            for (int p = 0; p < 2; p++) for (int i = 0; i < v.Loop - 1; i++) if (Holds(v.Past[p][i], gate, side)) return true;
            return false;
        }

        /// <summary>In how many seconds it opens, going by the last loop. A long time if never.</summary>
        float Opens(Voyage v, int gate, int side)
        {
            const int late = 20, through = 40;
            var log = was[gate * 2 + side];
            int t = Mathf.Min(v.T, Rules.Ticks);
            // It should have been open for a while, and isn't: whoever did that is gone
            if (t >= late && t < Rules.Ticks && log[t] && log[t - late]) while (t < Rules.Ticks && log[t]) t++;
            for (; t < Rules.Ticks - through; t++) if (log[t] && log[t + through]) return (t - v.T) * Rules.Frame;
            return 99f;
        }

        public Advice For(Voyage v, int who)
        {
            var me = v.Live[who];
            float z = me.At.y;
            int gate = z < Deck.DoorZ ? 0 : z < Deck.GapTo ? 1 : z < Deck.ShutterZ ? 2 : 3, mine = Deck.Side(me.At.x);
            if (gate == 3)
            {
                for (int k = 0; k < 2; k++)
                {
                    int s = k == 0 ? mine : 1 - mine;
                    if (v.Crank[s] >= 1f) return new Advice { Task = Task.Go, Gate = 3, Side = s, At = new Vector2(Deck.DoorX(2, s), Deck.EndZ) };
                }
                int w = me.Act == Act.Hold && me.Station >= 0 ? Deck.SideOf(me.Station) : v.Crank[1 - who] > v.Crank[who] + 0.25f ? 1 - who : who;
                return new Advice { Task = Task.Hold, Gate = 3, Side = w, At = Deck.At(Deck.Station(Kind.Wheel, w), 0) };
            }

            float wall = gate == 0 ? Deck.DoorZ : gate == 1 ? Deck.GapFrom : Deck.ShutterZ;
            float there = Mathf.Max(0f, wall - z) / Rules.Speed, best = 99f;
            int side = mine;
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? mine : 1 - mine;
                float at = Others(v, who, gate, s) || gate == 1 && z > Deck.GapFrom ? 0f : Opens(v, gate, s);
                if (at < best - 0.25f) { best = at; side = s; }
            }
            var a = new Advice { Gate = gate, Side = side, At = new Vector2(Deck.DoorX(0, side), wall), Left = best };
            bool final = v.Loop >= Rules.Loops;
            if (best <= there + 0.3f) { a.Task = Task.Go; return a; }
            if (best - there <= WorthIt || final && best < 99f) { a.Task = Task.Soon; return a; }
            if (final) { a.Task = Task.Far; return a; }

            bool on = Holds(me, gate, 0) || Holds(me, gate, 1);
            a.Side = on ? mine : who;
            a.At = Deck.At(Deck.Station((Kind)gate, a.Side), 0);
            a.Left = Mathf.Max(0f, LongEnough - held[who * 3 + gate]);
            a.Task = Did(who, gate) ? Task.Done : on ? Task.Stay : Task.Hold;
            return a;
        }
    }
}
