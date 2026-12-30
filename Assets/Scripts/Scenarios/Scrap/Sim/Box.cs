using Foresight;
using UnityEngine;

namespace Scrap.Sim
{
    public enum Phase { Build, Set, Fight, Over }
    public enum Ending { None, Wrecked, Unplugged, CountedOut, Pit, TimeUp }

    public enum Happening : byte
    {
        /// <summary>Building: another row, another choice, ready, no longer ready, and too heavy for that.</summary>
        Row, Choice, Ready, Unready, Heavy,
        Set, Begin,
        /// <summary>A weapon hit. Who: whose. What: 0 plate, 1 wheel, 2 weapon on weapon, 3 floor or wall.</summary>
        Strike,
        /// <summary>Two hulls, or one and the wall (What 1) or the floor (2).</summary>
        Bump,
        /// <summary>A saw or a flame is at work, now and then for as long as it is. What: 0 saw, 1 flame, 2 jaws.</summary>
        Cut,
        /// <summary>Who has lost this: a square of a plate (What: which), a whole plate, a wheel, the weapon, something inside.</summary>
        Hole, Plate, Wheel, Disarmed, Part,
        Flip, Swing, Bite, Loose, Righted, Fire, Doused,
        /// <summary>A pair of floor saws is about to come up. One of them hit somebody. The pit opens.</summary>
        SawsSoon, FloorSaw, Pit,
        /// <summary>Another second for who can't move (What: how many are left), and they can again.</summary>
        Count, Moving, Out, Won,
        /// <summary>They have been hanging in each other for too long: pushed apart.</summary>
        Apart,
        /// <summary>What it has cost somebody's frame (Power: of 1). What: 1 for a blow, 0 for whatever has added up since the last time.</summary>
        Toll,
    }

    public struct Moment : IMoment
    {
        public Happening Kind;
        public int Who, What;
        public Vector3 At, Way;
        /// <summary>Joules, or how hard (0 to 1).</summary>
        public float Power;

        public void Sync(Tape t)
        {
            int all = (int)Kind | (Who + 1) << 6 | What << 8;
            t.Do(ref all);
            Kind = (Happening)(all & 63); Who = (all >> 6 & 3) - 1; What = all >> 8;
            t.Do(ref At); t.Do(ref Way); t.Do(ref Power);
        }
    }

    /// <summary>
    /// The whole game: two robots being built, then fighting in a steel box. No scene objects and no luck that isn't thrown with
    /// Dice, so two machines get the same fight. What moves what is in Box.Physics.cs, what weapons do in Box.Weapons.cs, and what
    /// that does to a robot in Box.Damage.cs. All numbers are in Rules.cs.
    /// </summary>
    public sealed partial class Box : ITold<Moment>
    {
        public int Tick { get; private set; }
        public Moments<Moment> Moments { get; } = new Moments<Moment>(16);
        public const int Kept = 16;
        public Phase Phase;
        /// <summary>Seconds since this phase began.</summary>
        public float Age;
        public readonly Robot[] Robots = { new Robot(), new Robot() };
        public Ending End;
        /// <summary>0, 1, or -1 for a draw. Only once it's Over.</summary>
        public int Winner = -1;
        /// <summary>This isn't the first round: there's less time to build, and it begins with what they had.</summary>
        public bool Again;
        /// <summary>This is the joiner's copy: who is out, and that it's over, is for the host to say.</summary>
        public bool Led;

        Dice dice;
        float bumped, tangled, touched;
        readonly Pad[] drove = new Pad[2];
        /// <summary>How somebody was driving in the last step: only what they hold.</summary>
        public Pad Drove(int p) => drove[p];

        public Box(int seed)
        {
            dice = new Dice(seed);
            int a = dice.Next(Build.Presets.Length), b = (a + 1 + dice.Next(Build.Presets.Length - 1)) % Build.Presets.Length;
            Robots[0].Build = Build.Presets[a].Build; Robots[1].Build = Build.Presets[b].Build;
            for (int p = 0; p < 2; p++) Line(p);
        }

        /// <summary>The next round: the robots of the last one, mended, and less time to change them.</summary>
        public void Rebuild(Box last)
        {
            Again = true;
            for (int p = 0; p < 2; p++) { Robots[p].Build = last.Robots[p].Build; Robots[p].Row = Build.Rows; Line(p); }
        }

        public float Clock => Phase switch
        {
            Phase.Build => Mathf.Max(0f, (Again ? Rules.RebuildSeconds : Rules.BuildSeconds) - Age), Phase.Set => Rules.FightSeconds, Phase.Fight => Mathf.Max(0f, Rules.FightSeconds - Age), _ => Mathf.Max(0f, Rules.OverSeconds - Age),
        };

        /// <summary>How far the pit is open, 0 to 1. It stays as it was once somebody has won.</summary>
        public float Pit => Phase < Phase.Fight ? 0f : Mathf.Clamp01((FightAge - (Rules.FightSeconds - Rules.PitLeft)) / Rules.PitOpening);
        public bool PitOpen => Pit > 0.6f;
        /// <summary>Seconds of the fight.</summary>
        public float FightAge => Phase == Phase.Fight ? Age : Phase == Phase.Over ? fought : 0f;
        float fought;

        /// <summary>The floor saws: which pair (0 or 1), and how far they are up, 0 to 1. Less than 0: about to.</summary>
        public float Saws(out int pair)
        {
            float t = FightAge - 6f;
            pair = Mathf.Max(0, (int)(t / Rules.SawEvery)) & 1;
            if (t < 0f || Phase != Phase.Fight) return 0f;
            float into = t - Mathf.Floor(t / Rules.SawEvery) * Rules.SawEvery;
            if (into < Rules.SawWarn) return -into / Rules.SawWarn;
            into -= Rules.SawWarn;
            return into > Rules.SawUp ? 0f : Mathf.Clamp01(Mathf.Min(into, Rules.SawUp - into) / 0.15f);
        }
        public static Vector3 SawAt(int pair, int which) => new Vector3(Rules.SawAt.x * (which == 0 ? 1f : -1f), 0f, Rules.SawAt.y * (which == 0 ? 1f : -1f) * (pair == 0 ? 1f : -1f));

        void Tell(Happening kind, int who, int what = 0, Vector3 at = default, Vector3 way = default, float power = 0f)
            => Moments.Add(new Moment { Kind = kind, Who = who, What = what, At = at, Way = way, Power = power });

        void Line(int p)
        {
            var r = Robots[p];
            var s = r.Spec;
            r.Repair();
            r.Turn = Quaternion.AngleAxis(p == 0 ? 90f : -90f, Vector3.up);
            // The wheels on the floor.
            r.At = new Vector3(p == 0 ? -4.3f : 4.3f, 0f, 0f) - r.Turn * s.Middle;
            r.At.y = s.Half(1) + Spec.Clearance - s.Middle.y;
            r.Prepare();
        }

        public void Step(in Pad one, in Pad two)
        {
            Tick++;
            Age += Rules.Frame;
            drove[0] = Held(one); drove[1] = Held(two);
            switch (Phase)
            {
                case Phase.Build:
                    Choose(0, one); Choose(1, two);
                    bool late = Clock <= 0f;
                    if (late) for (int p = 0; p < 2; p++) { Robots[p].Build.Slim(); Robots[p].Done = true; }
                    if (!Robots[0].Done || !Robots[1].Done) break;
                    for (int p = 0; p < 2; p++) Line(p);
                    Go(Phase.Set);
                    Tell(Happening.Set, -1);
                    break;
                case Phase.Set:
                    if (Age < Rules.SetSeconds) break;
                    Go(Phase.Fight);
                    Tell(Happening.Begin, -1);
                    break;
                case Phase.Fight:
                    Fight(one, two);
                    break;
                default:
                    Fight(default, default);
                    break;
            }
        }

        static Pad Held(in Pad p) => new Pad { Go = p.Go, Turn = p.Turn, Side = p.Side, Fire = p.Fire, Alt = p.Alt };

        void Go(Phase phase) { Phase = phase; Age = 0f; }

        // ---------------------------------------------------------------- building

        void Choose(int p, in Pad pad)
        {
            var r = Robots[p];
            if (r.Done)
            {
                if (!pad.Act && !pad.Left && !pad.Right && pad.Way == 0) return;
                if (Again || Robots[1 - p].Done) return;
                r.Done = false;
                Tell(Happening.Unready, p);
                return;
            }
            int way = (pad.Right ? 1 : 0) - (pad.Left ? 1 : 0);
            if (pad.Up || pad.Down)
            {
                r.Row = (r.Row + (pad.Down ? 1 : Build.Rows)) % (Build.Rows + 1);
                Tell(Happening.Row, p, r.Row);
            }
            if (pad.Way > 0 && pad.Row > 0 && pad.Row <= Build.Rows + 1)
            {
                if (r.Row != pad.Row - 1) { r.Row = pad.Row - 1; Tell(Happening.Row, p, r.Row); }
                way = pad.Way == 1 ? -1 : pad.Way == 2 ? 1 : 0;
            }
            if (r.Row < Build.Rows)
            {
                if (pad.Act) { r.Row = Build.Rows; Tell(Happening.Row, p, r.Row); }
                if (way == 0) return;
                int n = Build.Choices(r.Row);
                if (r.Row == Build.Preset) r.Build = Build.Presets[(r.Build.Known + n + (r.Build.Known < 0 && way < 0 ? 0 : way)) % n].Build;
                else if (r.Row == 4 || r.Row >= 6 && r.Row <= 10) r.Build[r.Row] += way; // more or less of it: that ends somewhere
                else r.Build[r.Row] = (r.Build[r.Row] + n + way) % n;
                r.Repair(); r.Prepare();
                Tell(Happening.Choice, p, r.Row);
                return;
            }
            if (!pad.Act && pad.Way != 3) return;
            if (!r.Build.Legal) { Tell(Happening.Heavy, p); return; }
            r.Done = true;
            Tell(Happening.Ready, p);
        }

        // ---------------------------------------------------------------- the fight

        void Fight(in Pad one, in Pad two)
        {
            bool on = Phase == Phase.Fight;
            for (int p = 0; p < 2; p++)
            {
                var r = Robots[p];
                r.Prepare();
                Pad pad = p == 0 ? one : two;
                if (r.Dead) pad = default;
                Use(p, pad);
                pads[p] = pad;
            }
            bumped = Mathf.Max(0f, bumped - Rules.Frame);
            if (on)
            {
                float was = Saws(out int before);
                if (was < 0f && was > -Rules.Frame / Rules.SawWarn * 1.01f) Tell(Happening.SawsSoon, -1, before);
                if (Clock <= Rules.PitLeft && Clock > Rules.PitLeft - Rules.Frame) Tell(Happening.Pit, -1);
            }
            for (int k = 0; k < Rules.Sub; k++) Physics(Rules.Frame / Rules.Sub);
            for (int p = 0; p < 2; p++) { Tidy(Robots[p]); Burn(p); Tally(p); Robots[p].Snap(); Robots[p].Prepare(); }
            if (on) Judge();
        }

        static void Tidy(Robot r)
        {
            // Nothing in the box goes faster than this, whatever happened to it.
            r.Vel = Vector3.ClampMagnitude(r.Vel, 18f); r.Spin = Vector3.ClampMagnitude(r.Spin, 26f);
        }

        /// <summary>Who lies on the other one, or is held, isn't counted out. But not for ever: then the box's own magnets throw them apart.</summary>
        void Untangle()
        {
            touched = Mathf.Max(0f, touched - Rules.Frame);
            Robot a = Robots[0], b = Robots[1];
            bool hang = touched > 0f && !a.Biting && !b.Biting && !a.Dead && !b.Dead && (a.Standing == 0 || b.Standing == 0);
            tangled = hang ? tangled + Rules.Frame : Mathf.Max(0f, tangled - Rules.Frame * 3f);
            if (tangled < Rules.PinSeconds) return;
            tangled = 0f;
            Vector3 way = a.At - b.At; way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.right;
            Vector3 middle = -(a.At + b.At) * 0.5f; middle.y = 0f; // and away from the wall
            Vector3 off = Vector3.ClampMagnitude(middle, 2f) * 0.5f + Vector3.up * 1.6f;
            a.Vel = way * 2.6f + off + (a.At.y > b.At.y ? Vector3.up : Vector3.zero); b.Vel = way * -2.6f + off + (a.At.y > b.At.y ? Vector3.zero : Vector3.up);
            Tell(Happening.Apart, -1, 0, (a.At + b.At) * 0.5f);
        }

        void Judge()
        {
            Untangle();
            for (int p = 0; p < 2; p++)
            {
                var r = Robots[p];
                if (r.Dead) continue;
                if (r.At.y < -0.55f) { Kill(p, Ending.Pit); continue; }
                bool able = Able(r);
                r.Stuck = able ? Mathf.Max(0f, r.Stuck - Rules.Frame * 4f) : r.Stuck + Rules.Frame;
                if (r.Stuck > Rules.CountGrace)
                {
                    r.Stuck = Mathf.Min(r.Stuck, Rules.CountGrace + 1f);
                    int last = Mathf.CeilToInt(r.Count);
                    r.Count -= Rules.Frame;
                    int now = Mathf.CeilToInt(r.Count);
                    if (now != last || r.Count + Rules.Frame >= Rules.CountSeconds) Tell(Happening.Count, p, now, r.At);
                    if (r.Count <= 0f) Kill(p, Ending.CountedOut);
                }
                else if (r.Count < Rules.CountSeconds && r.Stuck <= 0f) { r.Count = Rules.CountSeconds; Tell(Happening.Moving, p, 0, r.At); }
            }
            bool a = Robots[0].Dead, b = Robots[1].Dead;
            if (Led || !a && !b && Clock > 0f) return;
            if (!a && !b)
            {
                End = Ending.TimeUp;
                float d = Robots[0].Condition - Robots[1].Condition;
                if (Mathf.Abs(d) < 0.004f) d = (Robots[1].Taken - Robots[0].Taken) * 1e-6f;
                Winner = d == 0f ? -1 : d > 0f ? 0 : 1;
            }
            else Winner = a && b ? -1 : a ? 1 : 0;
            fought = Age;
            Go(Phase.Over);
            Tell(Happening.Won, Winner);
        }

        /// <summary>Can it still drive where it lies?</summary>
        public bool Able(Robot r)
        {
            if (!r.Powered) return false;
            if (r.Side(0) <= 0f && r.Side(1) <= 0f) return false;
            return r.Standing > 0 || touched > 0f;
        }

        void Kill(int p, Ending how)
        {
            var r = Robots[p];
            if (r.Dead || Led) return;
            r.Dead = true;
            r.On = r.Held = r.Biting = false;
            if (Robots[1 - p].Biting) { Robots[1 - p].Biting = false; Robots[1 - p].Wait = 2f; }
            if (End == Ending.None) End = how;
            Tell(Happening.Out, p, (int)how, r.At);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, phase = (int)Phase, end = (int)End, winner = Winner + 1;
            t.Do(ref tick); t.Do(ref phase); t.Do(ref end); t.Do(ref winner); t.Do(ref Again); t.Do(ref Age); t.Do(ref fought); t.Do(ref bumped); t.Do(ref tangled); t.Do(ref touched);
            Tick = tick; Phase = (Phase)phase; End = (Ending)end; Winner = winner - 1;
            dice.Sync(t);
            for (int p = 0; p < 2; p++)
            {
                ref var d = ref drove[p];
                t.Do(ref d.Go); t.Do(ref d.Turn); t.Do(ref d.Side); t.Do(ref d.Fire); t.Do(ref d.Alt);
            }
            foreach (var r in Robots) { r.Sync(t, Phase >= Phase.Fight); if (!t.Writing) { if (Phase < Phase.Fight) r.Repair(); r.Prepare(); } }
            Moments.Sync(t);
        }
    }
}
