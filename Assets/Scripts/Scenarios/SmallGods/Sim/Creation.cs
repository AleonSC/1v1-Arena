using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Gods.Sim
{
    /// <summary>Everything that happens. Who: the god who did it, or whose planet it is about. N: which lot (or sea) of whose planet it says there.</summary>
    public enum Ev : byte
    {
        Throw, Caught, Hit, Splash, // a meteor. Hit and Splash: Who threw it, N on the other planet
        Ice, Bad, Good,             // a miracle has worked. Ice and Bad: N on the other planet
        Spread, Over, Shards,       // on Who's planet: a bad idea is passed on, or forgotten again; the last of the ice breaks
        Settle, Gone, Again,        // on Who's planet: people on a new lot, nobody left on one, and somebody climbs out of the sea
        Age, Pad, Topple,           // Who's planet. N of Age: which
        Ready, Abort, Launch,       // Who's rocket
        Deny,                       // Who can't: not enough faith
        TimeUp,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At;
        public float Power;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who + 1 << 5 | N + 1 << 7;
            t.Do(ref what); t.Do(ref At); t.Do(ref Power);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.TimeUp); Who = Mathf.Clamp((what >> 5 & 3) - 1, -1, 1); N = Mathf.Min((what >> 7 & 63) - 1, Globe.All - 1);
        }
    }

    /// <summary>A lump of sugar on its way to somebody's planet. It has caught fire.</summary>
    public struct Rock
    {
        public int From;
        /// <summary>How long it's been in the air. Below 0: there's none.</summary>
        public float Age;
        /// <summary>Where it's headed, seen from the middle of the planet. That stays put while the planet turns.</summary>
        public Vector3 Way;
        /// <summary>How often it was thrown back.</summary>
        public int Again;

        public static readonly Rock None = new Rock { Age = -1f };
        public bool Free => Age < 0f;
        public float Flight => Mathf.Max(Rules.Quickest, Rules.Flight * Mathf.Pow(Rules.Return, Again));
        public Vector3 End => Table.Planet(1 - From) + Way * Table.Radius;
        public Vector3 At => Along(From, Way, Mathf.Min(1f, Age / Flight));
        public static Vector3 Along(int from, Vector3 way, float t)
        {
            Vector3 a = Table.Spoon(from), b = Table.Planet(1 - from) + way * Table.Radius, top = (a + b) * 0.5f + Vector3.up * 0.62f + Table.Right(from) * 0.12f;
            float u = 1f - t;
            return a * (u * u) + top * (2f * u * t) + b * (t * t);
        }
    }

    /// <summary>
    /// The whole game: two gods at a table, two planets and everybody on them, 60 steps a second. Two machines that start from the
    /// same state and take the same input get the same game.
    /// </summary>
    public sealed class Creation : ITold<Event>
    {
        public const int Rocks = 8;

        public readonly int Seed;
        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);

        public readonly God[] G = { new God(), new God() };
        public readonly Rock[] R = new Rock[Rocks];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. What they do can be foreseen, and so can their
        /// own planet and what comes down on it. What the other one decides to do can't, and they may still catch what is on its way
        /// to them. That waits there for the host's word, and so does the end. -1: this is the host's.
        /// </summary>
        public int Led = -1;
        public bool Sure(int who) => Led < 0 || Led == who;
        /// <summary>A rocket is about to leave, but the host hasn't said so yet.</summary>
        const float Soon = 1e-4f;

        /// <summary>Somebody has flown off, or time is up: nobody does anything any more. Winner is -1 for a draw.</summary>
        public bool Over { get; private set; }
        public bool Launched { get; private set; }
        public int Winner { get; private set; } = -1;
        /// <summary>How long it has been over.</summary>
        public float Since { get; private set; }
        public bool Done => Over && Since >= Rules.Finale;

        /// <summary>Which way a lot goes by itself, on either planet: below 0 it dries out, above it gets soggy.</summary>
        public readonly float[] Climate = new float[Globe.Lots];

        public Creation(int seed)
        {
            Seed = seed;
            var dice = new Dice(seed);
            // One side of the planet is a desert and the other a swamp. Both planets are the same.
            Vector3 swamp = new Vector3(dice.Any(-1f, 1f), dice.Any(-0.35f, 0.35f), dice.Any(-1f, 1f)).normalized;
            for (int i = 0; i < Globe.Lots; i++)
            {
                float d = Vector3.Dot(Globe.At[i], swamp) * 1.15f + dice.Any(-0.15f, 0.15f);
                Climate[i] = Mathf.Sign(d) * Mathf.Clamp(Mathf.Abs(d), 0.3f, 1f);
            }
            int home = 0;
            for (int i = 1; i < Globe.Lots; i++) if (Mathf.Abs(Vector3.Dot(Globe.At[i], swamp)) + (1f - Globe.At[i].y) * 0.15f < Mathf.Abs(Vector3.Dot(Globe.At[home], swamp)) + (1f - Globe.At[home].y) * 0.15f) home = i;
            for (int p = 0; p < 2; p++)
            {
                var g = G[p];
                g.Pitch = -30f;
                for (int i = 0; i < Globe.Lots; i++) g.Lots[i] = new Lot { Wet = Mathf.Clamp(Climate[i] * 1.05f, -1f, 1f) };
                g.Lots[home].Wet = 0f; g.Lots[home].Folk = 2f;
                foreach (int n in Globe.Near[home]) g.Lots[n].Wet = Climate[n] * 0.35f;
                // They start where the god can see them, towards the top
                Vector3 want = (Table.Eye(p) - Table.Planet(p)).normalized;
                g.Turn = God.Unit(Between(Globe.At[home], want));
            }
            for (int k = 0; k < Rocks; k++) R[k] = Rock.None;
            for (int p = 0; p < 2; p++) G[p].On = Sight(p, G[p].Yaw, G[p].Pitch);
        }

        /// <summary>The shortest turn from one direction to another.</summary>
        public static Quaternion Between(Vector3 from, Vector3 to)
        {
            Vector3 round = Vector3.Cross(from, to);
            float sin = round.magnitude, cos = Vector3.Dot(from, to);
            if (sin < 1e-5f) return cos > 0f ? Quaternion.identity : Quaternion.AngleAxis(180f, Mathf.Abs(from.y) < 0.9f ? Vector3.Cross(from, Vector3.up).normalized : Vector3.right);
            return Quaternion.AngleAxis(Mathf.Atan2(sin, cos) * Mathf.Rad2Deg, round / sin);
        }

        /// <summary>Luck for this step and nothing else, so that nothing about it has to be sent. 0 to 1.</summary>
        float Luck(int what)
        {
            uint h = (uint)(Seed * 374761393 + Tick * 668265263 + what * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; h ^= h >> 13;
            return (h >> 8) / 16777216f;
        }

        void Say(Ev kind, int who, int n = -1, Vector3 at = default, float power = 1f)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, Power = power };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- how things stand

        /// <summary>Which way a lot or sea of a planet faces right now, from its middle.</summary>
        public Vector3 Way(int planet, int lot) => G[planet].Turn * Globe.At[lot];
        public Vector3 Place(int planet, int lot) => Table.Planet(planet) + Way(planet, lot) * Table.Radius;

        /// <summary>What a god sees in the middle, looking that way.</summary>
        public Spot Sight(int who, float yaw, float pitch)
        {
            Vector3 eye = Table.Eye(who), look = Table.Facing(who, yaw, pitch) * Vector3.forward;
            for (int k = 0; k < 2; k++)
            {
                int planet = k == 0 ? who : 1 - who; // their own is in front
                Vector3 to = Table.Planet(planet) - eye;
                if (planet != who && G[planet].Pad >= 0)
                {
                    // Their rocket sticks out
                    Vector3 stands = to + Way(planet, G[planet].Pad) * Rules.Stands;
                    if (Vector3.Angle(stands, look) < Rules.RocketWide) return new Spot { Planet = planet, Lot = G[planet].Pad, At = Place(planet, G[planet].Pad) };
                }
                float along = Vector3.Dot(to, look), off = to.sqrMagnitude - along * along, r = Table.Radius * Table.Radius;
                if (along < 0f || off > r) continue;
                Vector3 at = eye + look * (along - Mathf.Sqrt(r - off));
                return new Spot { Planet = planet, At = at, Lot = Globe.Find(Quaternion.Inverse(G[planet].Turn) * (at - Table.Planet(planet)).normalized) };
            }
            return Spot.None;
        }

        /// <summary>The meteor this god would catch if they clicked now, or -1.</summary>
        public int Catchable(int who)
        {
            Vector3 eye = Table.Eye(who), look = Table.Facing(who, G[who].Yaw, G[who].Pitch) * Vector3.forward;
            int best = -1; float least = Rules.Catch;
            for (int k = 0; k < Rocks; k++)
            {
                if (R[k].Free || R[k].From == who || R[k].Age < Rules.CatchFrom * R[k].Flight) continue;
                float off = Vector3.Angle(R[k].At - eye, look);
                if (off < least) { least = off; best = k; }
            }
            return best;
        }

        /// <summary>What it costs to hit the rival with something. An ember makes a meteor free.</summary>
        public float Cost(int who, Act act) => act == Act.Ice ? Rules.IceCosts : act == Act.Bad ? Rules.BadCosts : act == Act.Good ? Rules.GoodCosts : 0f;
        public float MeteorCost(int who) => G[who].Ember > 0 ? 0f : Rules.MeteorCosts;

        // ---------------------------------------------------------------- one step

        public void Step(Gesture a, Gesture b)
        {
            Tick++;
            if (Over)
            {
                Since += Rules.Frame;
                for (int p = 0; p < 2; p++) { var t = p == 0 ? a : b; Look(p, t); G[p].Held.Spin = Vector2.zero; Roll(p); }
                return;
            }
            Look(0, a);
            Look(1, b);
            for (int p = 0; p < 2; p++) Roll(p);
            for (int p = 0; p < 2; p++) G[p].On = Sight(p, G[p].Yaw, G[p].Pitch);
            if (Led >= 0 && ((Tick - 1) * Rules.Frame >= Rules.Seconds || G[0].Count == Soon || G[1].Count == Soon))
            {
                // It should be over by now. Until the host says so, nothing else happens
                for (int k = 0; k < Rocks; k++) if (!R[k].Free) R[k].Age += Rules.Frame;
                return;
            }
            // Neither of them is always first
            for (int k = 0; k < 2; k++) Miracle((Tick + k) & 1);
            for (int k = 0; k < Rocks; k++) Fall(k);
            for (int p = 0; p < 2; p++) Live(p);
            bool first = G[0].Count < 0f, second = G[1].Count < 0f;
            if (first || second)
            {
                Launched = true;
                End(first && second ? -1 : first ? 0 : 1);
            }
            else if (Time >= Rules.Seconds && Led < 0)
            {
                float d = G[0].Work - G[1].Work;
                if (Mathf.Abs(d) < 0.5f) d = G[0].Folk - G[1].Folk;
                Say(Ev.TimeUp, -1);
                End(Mathf.Abs(d) < 0.01f ? -1 : d > 0f ? 0 : 1);
            }
        }

        void End(int winner)
        {
            Over = true; Winner = winner; Since = 0f;
            for (int p = 0; p < 2; p++)
            {
                if (G[p].Count < 0f) Say(Ev.Launch, p, G[p].Pad, Place(p, G[p].Pad));
                G[p].Act = Act.None; G[p].Done = 0f;
            }
            for (int k = 0; k < Rocks; k++) R[k] = Rock.None;
        }

        void Look(int who, Gesture t)
        {
            var g = G[who];
            g.Before = g.Held.Buttons;
            t.Spin = Vector2.ClampMagnitude(t.Spin, 1f);
            g.Yaw = t.Yaw = Mathf.Clamp(t.Yaw, -Rules.Widest, Rules.Widest);
            g.Pitch = t.Pitch = Mathf.Clamp(t.Pitch, -Rules.Down, Rules.Up);
            g.Held = t;
        }

        /// <summary>The planet turns: by hand, a little by itself, and with the rocket on top once that's ready.</summary>
        void Roll(int who)
        {
            var g = G[who];
            const float dt = Rules.Frame;
            if (g.Count != 0f && g.Pad >= 0)
            {
                g.Spin = Vector2.zero;
                Vector3 now = Way(who, g.Pad);
                Vector3 top = Vector3.up * Mathf.Cos(Rules.Lean * Mathf.Deg2Rad) + Table.Ahead(who) * Mathf.Sin(Rules.Lean * Mathf.Deg2Rad);
                float off = Vector3.Angle(now, top);
                if (off > 0.05f)
                {
                    Vector3 round = Vector3.Cross(now, top);
                    if (round.sqrMagnitude < 1e-6f) round = Table.Right(who);
                    g.Turn = God.Unit(Quaternion.AngleAxis(Mathf.Min(off, Mathf.Min(110f, 20f + off * 3f) * dt), round.normalized) * g.Turn);
                }
                g.Turn = God.Unit(Quaternion.AngleAxis(-Rules.Day * 2f * dt, top) * g.Turn);
                return;
            }
            Vector2 want = g.Held.Spin * Rules.Turn;
            g.Spin += (want - g.Spin) * Mathf.Min(1f, Rules.Heavy * dt);
            g.Turn = God.Unit(Quaternion.AngleAxis(-(g.Spin.x + Rules.Day) * dt, Vector3.up) * Quaternion.AngleAxis(g.Spin.y * dt, Table.Right(who)) * g.Turn);
        }

        // ---------------------------------------------------------------- miracles

        void Miracle(int who)
        {
            var g = G[who];
            const float dt = Rules.Frame;
            g.Wait = Mathf.Max(0f, g.Wait - dt);
            int now = g.Held.Buttons, fresh = now & ~g.Before;

            if ((fresh & 1) != 0)
            {
                int k = Catchable(who);
                if (k >= 0)
                {
                    Say(Ev.Caught, who, k, R[k].At);
                    g.Ember = Mathf.Min(99, R[k].Again + 1); R[k] = Rock.None; g.Act = Act.None; g.Done = 0f; g.Wait = Mathf.Max(g.Wait, 0.2f);
                    return;
                }
            }
            if (g.Wait > 0f) { g.Act = Act.None; g.Done = 0f; return; }

            bool mine = g.On.Planet == who, theirs = g.On.Planet == 1 - who;
            if (theirs && (fresh & 1) != 0) { Throw(who); return; }
            Act want = (now & 4) != 0 ? mine ? Act.Good : theirs ? Act.Bad : Act.None : (now & 2) != 0 ? mine ? Act.Rain : theirs ? Act.Ice : Act.None : (now & 1) != 0 && mine ? Act.Sun : Act.None;
            // A new start needs a new click, except for the weather, which follows the eye wherever it goes
            bool slow = want == Act.Ice || want == Act.Good || want == Act.Bad;
            if (want != g.Act)
            {
                g.Done = 0f;
                if (slow)
                {
                    int key = want == Act.Ice ? 2 : 4;
                    if ((fresh & key) == 0) { g.Act = Act.None; return; }
                    if (g.Faith < Cost(who, want)) { Say(Ev.Deny, who, (int)want); g.Act = Act.None; return; }
                }
                g.Act = want;
            }
            if (want == Act.None) return;
            g.Done += dt;
            if (want == Act.Sun || want == Act.Rain) { Weather(who, want == Act.Sun); return; }
            float needs = want == Act.Ice ? Rules.Breath : Rules.Whisper;
            if (g.Done < needs) return;
            if (!Sure(who)) { g.Done = needs; return; } // maybe they've let go just before
            g.Act = Act.None; g.Done = 0f; g.Wait = Rules.Rest;
            if (g.Faith < Cost(who, want)) return;
            g.Faith -= Cost(who, want);
            if (want == Act.Ice) Freeze(who, g.On.Lot); else if (want == Act.Bad) Whisper(who, g.On.Lot); else Inspire(who, g.On.Lot);
        }

        void Weather(int who, bool sun)
        {
            var g = G[who];
            Vector3 way = Quaternion.Inverse(g.Turn) * (g.On.At - Table.Planet(who)).normalized;
            for (int i = 0; i < Globe.Lots; i++)
            {
                float w = Mathf.InverseLerp(Rules.Wide, Rules.Core, Vector3.Angle(Globe.At[i], way));
                if (w <= 0f) continue;
                ref var l = ref g.Lots[i];
                if (l.Ice > 0f)
                {
                    if (!sun) continue; // it only runs off
                    bool was = l.Frozen;
                    l.Ice = Mathf.Max(0f, l.Ice - Rules.Melt * w * Rules.Frame);
                    if (was && !l.Frozen) Melted(who, i);
                    if (l.Frozen) continue;
                }
                l.Wet = Mathf.Clamp(l.Wet + (sun ? -Rules.Sun : Rules.Rain) * w * Rules.Frame, -1f, 1f);
            }
        }

        void Throw(int who)
        {
            var g = G[who];
            int free = -1;
            for (int k = 0; k < Rocks; k++) if (R[k].Free) { free = k; break; }
            if (free < 0 || g.Faith < MeteorCost(who)) { Say(Ev.Deny, who, 0); g.Wait = 0.15f; return; }
            g.Faith -= MeteorCost(who);
            R[free] = new Rock { From = who, Age = 0f, Again = g.Ember, Way = (g.On.At - Table.Planet(1 - who)).normalized };
            g.Ember = 0; g.Wait = Rules.Rest; g.Act = Act.None; g.Done = 0f;
            Say(Ev.Throw, who, free, Table.Spoon(who));
        }

        void Fall(int k)
        {
            if (R[k].Free) return;
            R[k].Age += Rules.Frame;
            if (R[k].Age < R[k].Flight || !Sure(1 - R[k].From)) return;
            int who = R[k].From, on = 1 - who;
            var g = G[on];
            Vector3 at = R[k].End;
            int lot = Globe.Find(Quaternion.Inverse(g.Turn) * R[k].Way);
            R[k] = Rock.None;
            if (lot >= Globe.Lots)
            {
                // Into the sea: the wave wets everything round it
                Say(Ev.Splash, who, lot, at);
                foreach (int n in Globe.Near[lot]) if (!g.Lots[n].Frozen) g.Lots[n].Wet = Mathf.Min(1f, g.Lots[n].Wet + 0.4f);
                return;
            }
            Say(Ev.Hit, who, lot, at, Mathf.Min(1f, g.Lots[lot].Folk / 3f));
            Lose(on, lot, Rules.Smash);
            ref var l = ref g.Lots[lot];
            l.Wet = Mathf.Max(-1f, Mathf.Min(l.Wet, 0f) - Rules.Scorch); l.Ice = 0f; l.Scar = 1f; l.Idea = Mathf.Min(l.Idea, 0f);
            foreach (int n in Globe.Near[lot])
            {
                Lose(on, n, Rules.Shock);
                g.Lots[n].Wet = Mathf.Max(-1f, g.Lots[n].Wet - 0.2f);
            }
            if (lot != g.Pad) return;
            if (g.Count > 0f) { g.Count = 0f; g.Work = Rules.Aborted; Say(Ev.Abort, on, lot, at); }
            else { g.Work = Mathf.Max(Rules.Ages[3], g.Work - Rules.Topple); Say(Ev.Topple, on, lot, at); }
        }

        void Lose(int planet, int lot, float share)
        {
            ref var l = ref G[planet].Lots[lot];
            if (l.Folk <= 0f) return;
            G[planet].Work = Mathf.Max(Rules.Ages[G[planet].Age], G[planet].Work - l.Folk * share * Rules.Loss);
            l.Folk *= 1f - share;
            Dwindle(planet, lot);
        }

        void Dwindle(int planet, int lot)
        {
            ref var l = ref G[planet].Lots[lot];
            if (l.Folk >= 0.3f) return;
            l.Folk = 0f; l.Idea = Mathf.Min(l.Idea, 0f);
            Say(Ev.Gone, planet, lot, Place(planet, lot));
        }

        void Melted(int planet, int lot)
        {
            ref var l = ref G[planet].Lots[lot];
            l.Wet = Mathf.Min(1f, l.Wet + Rules.Flood);
            Say(Ev.Shards, planet, lot, Place(planet, lot));
        }

        /// <summary>That lot and the ones next to it. Or the ones round that sea.</summary>
        void Freeze(int who, int lot)
        {
            var g = G[1 - who];
            Say(Ev.Ice, who, lot, Place(1 - who, lot));
            if (lot < Globe.Lots) g.Lots[lot].Ice = Rules.Ice;
            foreach (int n in Globe.Near[lot]) g.Lots[n].Ice = Mathf.Max(g.Lots[n].Ice, Rules.IceNear);
        }

        void Whisper(int who, int lot)
        {
            var g = G[1 - who];
            // To whoever is nearest: there's nobody in the sea
            int best = -1; float most = -9f;
            Vector3 at = Globe.At[lot];
            for (int i = 0; i < Globe.Lots; i++)
            {
                if (g.Lots[i].Folk <= 0f || g.Lots[i].Idea != 0f) continue;
                float d = Vector3.Dot(Globe.At[i], at);
                if (d > most) { most = d; best = i; }
            }
            if (best < 0 || most < 0.5f) { G[who].Faith += Rules.BadCosts; Say(Ev.Deny, who, (int)Act.Bad); return; } // nobody there listens
            g.Lots[best].Idea = Rules.Bad; g.Lots[best].Which = (int)(Luck(77) * Words.Ideas.Length);
            Say(Ev.Bad, who, best, Place(1 - who, best));
        }

        void Inspire(int who, int lot)
        {
            var g = G[who];
            Say(Ev.Good, who, lot, Place(who, lot));
            void Cure(int i)
            {
                if (g.Lots[i].Silly) Say(Ev.Over, who, i, Place(who, i));
                if (g.Lots[i].Folk > 0f) g.Lots[i].Idea = -Rules.Immune;
            }
            if (lot < Globe.Lots) Cure(lot);
            foreach (int n in Globe.Near[lot]) { Cure(n); if (n < Globe.Lots && lot < Globe.Lots) foreach (int m in Globe.Near[n]) Cure(m); }
            if (!g.Stuck && g.Count == 0f && g.Folk > 0f) g.Work += Rules.Good;
        }

        // ---------------------------------------------------------------- the people

        void Live(int who)
        {
            var g = G[who];
            const float dt = Rules.Frame;
            float room = Rules.Room[g.Age], folk = 0f, busy = 0f;
            for (int i = 0; i < Globe.Lots; i++)
            {
                ref var l = ref g.Lots[i];
                l.Scar = Mathf.Max(0f, l.Scar - dt / Rules.Scar);
                if (l.Ice > 0f)
                {
                    bool was = l.Frozen;
                    l.Ice = Mathf.Max(0f, l.Ice - Rules.Thaw * dt);
                    if (was && !l.Frozen) Melted(who, i);
                }
                if (!l.Frozen) l.Wet = Mathf.Clamp(l.Wet + Climate[i] * Rules.Drift * dt, -1f, 1f);
                if (l.Idea > 0f)
                {
                    l.Idea -= dt;
                    if (l.Idea <= 0f) { l.Idea = -Rules.Immune; Say(Ev.Over, who, i, Place(who, i)); }
                    else if (l.Folk > 0f && Luck(i + who * 100) < dt / Rules.Catching)
                    {
                        int n = Globe.Near[i][(int)(Luck(i + 40 + who * 100) * 2.999f)];
                        if (g.Lots[n].Folk > 0f && g.Lots[n].Idea == 0f && !g.Lots[n].Frozen) { g.Lots[n].Idea = Rules.Bad; g.Lots[n].Which = l.Which; Say(Ev.Spread, who, n, Place(who, n)); }
                    }
                }
                else if (l.Idea < 0f) l.Idea = Mathf.Min(0f, l.Idea + dt);
                if (l.Folk <= 0f) continue;
                if (l.Frozen) { l.Folk -= Rules.Cold * l.Folk * dt; Dwindle(who, i); }
                else if (l.Harsh) { l.Folk -= Rules.Death * l.Folk * dt; Dwindle(who, i); }
                else if (l.Green)
                {
                    if (l.Folk < room) l.Folk = Mathf.Min(room, l.Folk + Rules.Birth * Mathf.Max(l.Folk, 0.6f) * (1.15f - l.Folk / room) * dt);
                    if (!l.Silly && l.Folk > 1.55f && Luck(i + 20 + who * 100) < dt / Rules.Restless)
                    {
                        int n = Globe.Near[i][(int)(Luck(i + 60 + who * 100) * 2.999f)];
                        ref var o = ref g.Lots[n];
                        if (o.Folk <= 0f && o.Green && !o.Frozen && o.Scar < 0.3f) { l.Folk -= Rules.Pioneers; o.Folk = Rules.Pioneers; o.Idea = 0f; Say(Ev.Settle, who, n, Place(who, n)); }
                    }
                }
                folk += l.Folk; busy += l.Busy;
            }
            g.Faith = Mathf.Min(100f, g.Faith + (Rules.Alone + Rules.Pray * folk) * dt);
            g.Empty = folk > 0f ? 0f : g.Empty + dt;
            if (g.Empty > Rules.Again) Begin(who);

            if (g.Count > 0f)
            {
                if (g.Stuck) return;
                g.Count -= dt;
                if (g.Count <= 0f) g.Count = Led < 0 ? -1f : Soon; // off it goes: see Step
                return;
            }
            if (!g.Stuck) g.Work += Rules.Toil * busy * dt;
            while (g.Age < 3 && g.Work >= Rules.Ages[g.Age + 1]) { g.Age++; Say(Ev.Age, who, g.Age); }
            if (g.Age == 3 && g.Pad < 0)
            {
                int best = 0;
                for (int i = 1; i < Globe.Lots; i++) if (g.Lots[i].Folk > g.Lots[best].Folk) best = i;
                g.Pad = best;
                Say(Ev.Pad, who, best, Place(who, best));
            }
            if (g.Work < 100f) return;
            g.Work = 100f; g.Count = Rules.Count;
            G[1 - who].Faith = Mathf.Min(100f, G[1 - who].Faith + Rules.Despair);
            Say(Ev.Ready, who, g.Pad, Place(who, g.Pad));
        }

        /// <summary>All over again, from the sea.</summary>
        void Begin(int who)
        {
            var g = G[who];
            int best = 0; float least = 99f;
            for (int i = 0; i < Globe.Lots; i++) { float d = Mathf.Abs(g.Lots[i].Wet) + g.Lots[i].Ice * 2f + g.Lots[i].Scar; if (d < least) { least = d; best = i; } }
            ref var l = ref g.Lots[best];
            l.Wet *= 0.3f; l.Ice = 0f; l.Folk = 1f; l.Idea = 0f;
            g.Empty = 0f;
            Say(Ev.Again, who, best, Place(who, best));
        }

        // ---------------------------------------------------------------- over the network

        public void Sync(Tape t)
        {
            int tick = Tick, what = (Over ? 1 : 0) | (Launched ? 2 : 0) | Winner + 1 << 2;
            for (int k = 0; k < Rocks; k++) if (!R[k].Free) what |= 16 << k;
            float since = Since;
            t.Do(ref tick); t.Do(ref what); t.Do(ref since);
            Tick = Mathf.Max(0, tick); Over = (what & 1) != 0; Launched = (what & 2) != 0; Winner = Mathf.Clamp((what >> 2 & 3) - 1, -1, 1); Since = since;
            for (int k = 0; k < Rocks; k++)
            {
                ref var r = ref R[k];
                if ((what & 16 << k) == 0) { r = Rock.None; continue; }
                int from = r.From | r.Again << 1;
                t.Do(ref from); t.Do(ref r.Age); t.Do(ref r.Way);
                r.From = from & 1; r.Again = from >> 1 & 127; r.Age = Mathf.Max(0f, r.Age);
            }
            foreach (var g in G) g.Sync(t);
            Moments.Sync(t);
            if (!t.Writing) for (int p = 0; p < 2; p++) G[p].On = Sight(p, G[p].Yaw, G[p].Pitch);
        }
    }
}
