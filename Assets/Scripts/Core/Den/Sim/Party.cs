using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Everyone in the room: four at most. Player 1 is Guests[0], whose room it is. There are two consoles with two ports each, so
    /// it's also about who gets to play: the first two who sit down at a TV. Whoever sits there without a controller watches, and at two of the
    /// stools at the bar there never is one.
    /// </summary>
    public sealed class Party
    {
        public const int Most = 4;
        public readonly Guest[] Guests = { new Guest(), new Guest(), new Guest(), new Guest() };
        /// <summary>How far the front door is open, 0 to 1.</summary>
        public float Door;
        /// <summary>The sliding door to the yard.</summary>
        public readonly Slider Yard = new Slider();
        /// <summary>The door to the basement.</summary>
        public readonly CellarDoor Cellar = new CellarDoor();
        /// <summary>The hatch to the attic, with the stairs on it.</summary>
        public readonly Ladder Ladder = new Ladder();
        /// <summary>Who has the first and the second port of the big TV's console, then of the small one's. -1: nobody.</summary>
        public readonly int[] Ports = { -1, -1, -1, -1 };

        /// <summary>The game on the table in the nook, for whoever waits.</summary>
        public readonly GameTable Table;

        /// <summary>seed: how the games on the table are shuffled, for a test. Without one it's different each time.</summary>
        public Party(int? seed = null) { Table = new GameTable(seed); Pool = new PoolTable(seed); Hockey = new HockeyTable(seed); Foosball = new FoosballTable(seed); }

        /// <summary>The pool table in the garage.</summary>
        public readonly PoolTable Pool;
        /// <summary>What's on its other side, and what turns it over.</summary>
        public readonly HockeyTable Hockey;
        public readonly FoosballTable Foosball;
        public readonly Axle Axle = new Axle();

        /// <summary>What's on in the arcade cabinet.</summary>
        public readonly VectorSector Arcade = new VectorSector();

        public int Number(Guest g) => System.Array.IndexOf(Guests, g);
        public int Count { get { int n = 0; foreach (var g in Guests) if (g.Here) n++; return n; } }

        /// <summary>The nearest other guest, or null.</summary>
        public Guest Next(Guest g)
        {
            Guest best = null;
            foreach (var o in Guests) if (o != g && o.Here && (best == null || (o.At - g.At).sqrMagnitude < (best.At - g.At).sqrMagnitude)) best = o;
            return best;
        }

        public bool Taken(int seat, Guest forWhom)
        {
            foreach (var g in Guests) if (g != forWhom && g.Here && g.Seat == seat) return true;
            return false;
        }

        /// <summary>Somebody else is at the wardrobe, or about to be.</summary>
        public bool Dressing(Guest but)
        {
            foreach (var g in Guests) if (g != but && (g.Now == Doing.Dressing || g.Now == Doing.Walking && g.Goal == Use.Wardrobe)) return true;
            return false;
        }

        /// <summary>Somebody else is at the arcade cabinet.</summary>
        public bool AtArcade(Guest but)
        {
            foreach (var g in Guests) if (g != but && g.Now == Doing.Arcade) return true;
            return false;
        }

        /// <summary>Somebody else gets something out of the fridge, or still eats in front of it.</summary>
        public bool AtFridge(Guest but)
        {
            foreach (var g in Guests) if (g != but && g.Now == Doing.Snacking) return true;
            return false;
        }

        /// <summary>Somebody else is reading the catalogue.</summary>
        public bool Reading(Guest but)
        {
            foreach (var g in Guests) if (g != but && (g.Now == Doing.Reading || g.Now == Doing.Closing)) return true;
            return false;
        }

        /// <summary>Whoever has the instant camera, or -1. The lower number has it here too.</summary>
        public int Holder { get { for (int i = 0; i < Most; i++) if (Guests[i].Here && Guests[i].Lens != Lens.None) return i; return -1; } }
        /// <summary>Somebody else has it.</summary>
        public bool Snapping(Guest but)
        {
            foreach (var g in Guests) if (g != but && g.Here && g.Lens != Lens.None) return true;
            return false;
        }

        /// <summary>Whoever plays at the arcade cabinet, or -1. If two got there at the same moment, the lower number has it.</summary>
        public int Player { get { for (int i = 0; i < Most; i++) if (Guests[i].Now == Doing.Arcade) return i; return -1; } }

        /// <summary>The free seat for a guest who can't decide: at this TV, or at the one where somebody else sits, and near them. One to play on if there's any.</summary>
        public int Pick(Guest forWhom, int tv = -1)
        {
            Guest other = null;
            foreach (var g in Guests) if (other == null && g != forWhom && g.Here && g.Seat >= 0 && Floor.Seats[g.Seat].Tv >= 0 && (tv < 0 || Floor.Seats[g.Seat].Tv == tv)) other = g;
            if (tv < 0) tv = other != null ? Floor.Seats[other.Seat].Tv : 0;
            var set = Floor.Tvs[tv];
            Vector3 spot = set.Screen + set.Out * set.Best;
            Vector2 near = other != null ? Floor.Seats[other.Seat].At : new Vector2(spot.x, spot.z);
            int best = -1;
            float least = 1e9f;
            for (int i = 0; i < Floor.Seats.Length; i++)
            {
                if (Floor.Seats[i].Tv != tv || Taken(i, forWhom)) continue;
                float d = (Floor.Seats[i].At - near).magnitude + (Floor.Seats[i].Looks ? 99f : 0f);
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>Guests don't walk through each other.</summary>
        public Vector2 Apart(Guest g, Vector2 p)
        {
            foreach (var o in Guests)
            {
                if (o == g || !o.Here || o.Now == Doing.Entering || o.Now == Doing.Leaving) continue;
                Vector2 there = Floor.From(p, o.At), off = p - there;
                float far = off.magnitude, need = Floor.Body * 1.9f;
                if (far < need && far > 1e-3f) p = Floor.Clear(there + off / far * need);
            }
            return p;
        }

        /// <summary>Somebody else is on the stairs to the attic, or gets there first: only one at a time.</summary>
        public bool OnStairs(Guest but)
        {
            foreach (var g in Guests) if (g == but) { but = null; } else if (g.Here && g.Climbs && (g.Clock > 0f || but != null)) return true;
            return false;
        }

        /// <summary>All the doors: the front one, which opens by itself, the sliding one, the one to the basement, and the hatch.</summary>
        public void StepDoor(float dt)
        {
            Yard.Step(Guests, dt); Cellar.Step(Guests, dt);
            Ladder.Step(Guests, dt);
            bool open = false;
            foreach (var g in Guests) open |= g.WantsDoor;
            open &= !Torn; // there's no opening it now
            float next = Mathf.MoveTowards(Door, open ? 1f : 0f, dt / (open ? 0.55f : 0.8f));
            // It stops for whoever is in its way, both ways, until they've moved.
            foreach (var g in Guests)
            {
                float far = g.Here ? Floor.FromDoor(g.At, next) : 9f;
                if (far < Floor.DoorGap && far < Floor.FromDoor(g.At, Door)) return;
            }
            Door = next;
        }

        /// <summary>Somebody is on their way in.</summary>
        public bool Entering { get { foreach (var g in Guests) if (g.Now == Doing.Entering) return true; return false; } }

        /// <summary>Somebody has a wormhole in the front door: whoever comes in or goes out has to wait.</summary>
        public bool Torn { get { foreach (var g in Guests) if (g.Tears) return true; return false; } }

        /// <summary>Where a step from one place to another ends, if the door to the yard or the one to the basement is shut, or the stairs to the attic are in the way.</summary>
        public Vector2 Stops(Vector2 from, Vector2 to) => Ladder.Stops(from, Cellar.Stops(from, Yard.Stops(from, to)));

        /// <summary>Out of the front door's way for as long as it isn't shut: round its end, a step at a time. The same for the stairs to the attic, on their way down.</summary>
        public Vector2 Aside(Vector2 p, float dt)
        {
            if (Ladder.Blocks && Floor.InGarage(p)) return Ladder.Aside(p, dt);
            bool open = Door > 0f;
            foreach (var g in Guests) open |= g.WantsDoor;
            p = Cellar.Aside(p, dt);
            Vector2 off = p - Floor.Hinge;
            float far = off.magnitude, need = Floor.Leaf + Floor.DoorGap + 0.01f;
            if (!open || far >= need || p.y > Floor.Deep) return p;
            if (far < 0.05f) off = new Vector2(0.6f, -0.8f);
            return Floor.Clear(p + off.normalized * Mathf.Min(need - far, 2.4f * dt));
        }

        /// <summary>Where somebody who comes in stops to say hello: on the mat, unless another one still stands there.</summary>
        public Vector2 Landing(Guest who)
        {
            foreach (var g in Guests)
                if (g != who && g.Here && g.Now != Doing.Entering && g.Now != Doing.Leaving && (g.At - Floor.Mat).magnitude < 0.45f) return Floor.Mat + new Vector2(0.62f, -0.06f);
            return Floor.Mat;
        }

        /// <summary>What a computer-controlled guest does by themselves: in, hello, find a seat, plug in. They go where Player 1 sits, to the table too, and to the pool table. If Player 1 sits down in the garage, they get to see them play.</summary>
        public void Lead(Guest g)
        {
            var host = Guests[0];
            int tv = host.Seat >= 0 ? Floor.Seats[host.Seat].Tv : -1;
            bool pool = host.Now == Doing.Pool || host.Lounges, table = host.Seat >= 0 && tv < 0 && !pool;
            if (pool && g.Now == Doing.Free && g.Clock > 0.2f) { if (PoolTable.Free(this, g) >= 0) g.Go(Use.Pool); return; }
            if (pool && g.Down) { g.StandUp(); return; }
            if (g.Now == Doing.Pool && !pool && host.Clock > 1.5f && !Pool.Game.Moving) { g.Set(Doing.Free); return; }
            if (g.Now == Doing.Free && g.Clock > 0.2f)
            {
                int seat = table ? Across(host.Seat) : Pick(g, tv);
                if (seat >= 0 && !Taken(seat, g)) g.Go(Use.Seat, seat);
            }
            else if (host.Down && (table ? g.Tv >= 0 : tv >= 0 && (g.Side >= 0 || g.Tv >= 0 && g.Tv != tv))) g.StandUp();
        }

        /// <summary>The other seat at the table.</summary>
        static int Across(int seat)
        {
            for (int i = 0; i < Floor.Seats.Length; i++) if (i != seat && Floor.Seats[i].Kind == Rest.Stool) return i;
            return -1;
        }

        // ------------------------------------------------------------------ controllers

        /// <summary>The port a guest has at the TV they sit at: 0 or 1, or -1.</summary>
        public int Port(Guest g)
        {
            int tv = g.Tv, who = Number(g);
            if (tv < 0 || who < 0) return -1;
            return Ports[tv * 2] == who ? 0 : Ports[tv * 2 + 1] == who ? 1 : -1;
        }

        /// <summary>
        /// Hands out the ports, on the machine of whoever's room it is. You keep yours while you sit there. A free one goes to whoever has
        /// waited longest. The lower number has the first port, and is red. While a match runs its two players' places are theirs.
        /// </summary>
        public void Share()
        {
            for (int tv = 0; tv < Floor.Tvs.Length; tv++)
            {
                ref int one = ref Ports[tv * 2], two = ref Ports[tv * 2 + 1];
                if (!Keeps(one, tv)) one = -1;
                if (!Keeps(two, tv)) two = -1;
                if (Runs(one, tv, out int against)) { two = Keeps(against, tv) ? against : -1; continue; }
                if (one < 0) { one = two; two = -1; }
                if (one < 0) one = Waiting(tv, -1);
                if (one >= 0 && two < 0) two = Waiting(tv, one);
                if (two >= 0 && two < one) { int was = one; one = two; two = was; }
            }
        }

        bool Keeps(int who, int tv) => who >= 0 && Guests[who].Here && Guests[who].Tv == tv && Floor.Seats[Guests[who].Seat].Plays && Guests[who].Now >= Doing.Seated && Guests[who].Now < Doing.Packing;

        bool Runs(int who, int tv, out int against)
        {
            against = who >= 0 ? Guests[who].Against : -1;
            return who >= 0 && Guests[who].Match != 0;
        }

        int Waiting(int tv, int but)
        {
            int best = -1;
            for (int i = 0; i < Most; i++)
                if (i != but && Guests[i].Here && Guests[i].Now == Doing.Seated && Guests[i].Tv == tv && Floor.Seats[Guests[i].Seat].Plays && (best < 0 || Guests[i].Clock > Guests[best].Clock)) best = i;
            return best;
        }

        // ------------------------------------------------------------------ matches

        /// <summary>
        /// The match a guest should be in, if they aren't yet: by who runs it. That's whoever has started one against them, or, for
        /// those who only sit there, whoever plays at their TV. left, leftMatch: one they've walked out of.
        /// </summary>
        public int Calls(int who, int left, int leftMatch, out bool plays)
        {
            plays = false;
            for (int i = 0; i < Most; i++)
            {
                var g = Guests[i];
                if (i == who || !g.Here || g.Match == 0 || i == left && g.Match == leftMatch) continue;
                if (g.Against == who) { plays = true; return i; }
            }
            var me = Guests[who];
            if (me.Now != Doing.Seated || me.Clock < Guest.SettleTime || me.Tv < 0) return -1; // or they sit at the table
            for (int i = 0; i < Most; i++)
            {
                var g = Guests[i];
                if (i != who && g.Here && g.Match != 0 && g.Tv == me.Tv && !(i == left && g.Match == leftMatch)) return i;
            }
            return -1;
        }

        /// <summary>Who runs a match at this TV, or -1.</summary>
        public int Playing(int tv)
        {
            for (int i = 0; i < Most; i++) if (Guests[i].Here && Guests[i].Match != 0 && Guests[i].Tv == tv) return i;
            return -1;
        }
    }
}
