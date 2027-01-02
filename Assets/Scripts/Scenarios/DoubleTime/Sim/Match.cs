using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Sector.Sim
{
    public enum Phase { Run, Aim, Load, /* the last cell is in */ Shut, Done }
    public enum Kind { Shot, Aim, Fire, Load }

    /// <summary>Something that has to be pressed on a beat of the part somebody is in. Way: for the sights, 0 left, 1 right, 2 up, 3 down.</summary>
    public struct Note
    {
        public float Beat;
        public Kind Kind;
        public int Way;
    }

    /// <summary>One of the two.</summary>
    public struct Runner
    {
        /// <summary>In a leg with 24 of them at most ahead: which notes are done, from First on. Everything before that is.</summary>
        public int First, Mask;

        public Phase Phase;
        public int Leg;
        /// <summary>The beat of the part they are in. It starts four early, to count them in.</summary>
        public float Beat;
        /// <summary>They stand still until this beat, if Held.</summary>
        public bool Held;
        public float Until;
        /// <summary>How fast the song goes for them, and so their legs.</summary>
        public float Speed;
        /// <summary>Metres from the start, metres a second, and steps taken.</summary>
        public float At, Going, Steps;

        /// <summary>Targets that got away and wait for them to come past, first one first: note + 1, six bits each.</summary>
        public int Angry;
        /// <summary>How often they have been zapped, less one for every bar of speed they have won back since.</summary>
        public int Charge;
        /// <summary>One zap too many: for how long so far, and whether it is over and they are only being counted in.</summary>
        public bool Stunned, Up;
        public float StunFor, StunFrom, StunTo;

        /// <summary>In front of the board: where the sights are, in rings from its middle. Which notes go sideways, one bit each, and which way.</summary>
        public Vector2 Sights, Hole;
        public int Sideways;
        public bool FromLeft, FromBelow, Fired;

        public int Shells;
        /// <summary>The beat the gun is shut on.</summary>
        public float Shut;

        public int Score1, Score2, Streak, Best, Perfects, Goods, Lates, Misses;

        /// <summary>Can't move. The song has stopped.</summary>
        public bool Down => Stunned && !Up;
        public int Points => Score1 + Score2;
        public bool Is(int note) => note < First || note - First < 24 && (Mask >> (note - First) & 1) != 0;
        public void Do(int note)
        {
            if (note < First || note - First >= 24) return;
            Mask |= 1 << (note - First);
            while ((Mask & 1) != 0) { Mask >>= 1; First++; }
        }

        public void Sync(Tape t)
        {
            int all = (int)Phase | Leg << 3 | Shells << 5 | (Held ? 1 : 0) << 8 | (Stunned ? 1 : 0) << 9 | (Up ? 1 : 0) << 10 | (FromLeft ? 1 : 0) << 11 | (FromBelow ? 1 : 0) << 12 | (Fired ? 1 : 0) << 13 | Sideways << 14;
            t.Do(ref all);
            Phase = (Phase)Mathf.Min(all & 7, (int)Phase.Done); Leg = Mathf.Min(all >> 3 & 3, Rules.Legs - 1); Shells = all >> 5 & 7; Held = (all >> 8 & 1) != 0; Stunned = (all >> 9 & 1) != 0; Up = (all >> 10 & 1) != 0;
            FromLeft = (all >> 11 & 1) != 0; FromBelow = (all >> 12 & 1) != 0; Fired = (all >> 13 & 1) != 0; Sideways = all >> 14 & 127;
            t.Do(ref First); t.Do(ref Mask); t.Do(ref Angry); t.Do(ref Beat); t.Do(ref Speed); t.Do(ref At); t.Do(ref Going); t.Do(ref Steps);
            t.Open();
            t.Rare(ref Until); t.Rare(ref StunFor); t.Rare(ref StunFrom); t.Rare(ref StunTo); t.Rare(ref Sights); t.Rare(ref Hole); t.Rare(ref Shut);
            t.Close();
            int some = Score1 | Score2 << 4 | Streak << 8, more = Best | Perfects << 8 | Goods << 16, last = Lates | Misses << 8 | Charge << 16;
            t.Do(ref some); t.Do(ref more); t.Do(ref last);
            Score1 = some & 15; Score2 = some >> 4 & 15; Streak = some >> 8 & 255; Best = more & 255; Perfects = more >> 8 & 255; Goods = more >> 16 & 255; Lates = last & 255; Misses = last >> 8 & 255; Charge = last >> 16 & 15;
        }
    }

    public enum Ev
    {
        /// <summary>A target is hit.</summary>
        Shot,
        /// <summary>A shot at nothing.</summary>
        Dry,
        /// <summary>A target got away. It zaps them as they come past, and with no speed left that is a stun. Up: they can move again.</summary>
        Miss, Zap, Stun, Up,
        /// <summary>In front of the board: the sights are pulled, and the shot. Much: the points for it.</summary>
        Pull, Fire,
        /// <summary>A cell goes in, or drops, and the last one is in.</summary>
        Load, Shut,
        /// <summary>Another leg begins.</summary>
        Off,
        /// <summary>Over the line first.</summary>
        Win
    }

    /// <summary>Something that has just happened. Quality: see Rules.Quality.</summary>
    public struct Moment : IMoment
    {
        public Ev Kind;
        public int Who, Leg, Note, Quality, Much;
        public bool Late;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who << 4 | Leg << 5 | Quality << 7 | (Late ? 1 : 0) << 9 | Much << 10 | Note << 14;
            t.Do(ref all);
            Kind = (Ev)Mathf.Min(all & 15, (int)Ev.Win); Who = all >> 4 & 1; Leg = Mathf.Min(all >> 5 & 3, Rules.Legs - 1); Quality = all >> 7 & 3; Late = (all >> 9 & 1) != 0; Much = all >> 10 & 15; Note = all >> 14 & 1023;
        }
    }

    /// <summary>
    /// The whole game. Two of them run the same road, and nothing one does touches the other. A song's beat says where their feet are, so shooting
    /// well makes the song faster and them with it. A target that got away zaps them as they come past. That costs a bar of speed, and with none left
    /// they are stunned, and the song stops too. No scene objects, and dice that go over the line: see Online.cs.
    /// </summary>
    public sealed class Match : ITold<Moment>
    {
        const float Dt = Rules.Dt;
        public const int Kept = 16;
        static readonly float[][] pulls = { new[] { 2f, 3f, 4f, 5f, 6f }, new[] { 2f, 3f, 4f, 4.5f, 5f, 6f }, new[] { 2f, 2.5f, 3f, 4f, 4.5f, 5f, 6f } };

        public readonly Runner[] P = new Runner[2];
        public readonly Course Course;
        public int Tick { get; private set; }
        public float Time => Tick * Dt;
        /// <summary>-1 until somebody is over the line.</summary>
        public int Winner { get; private set; } = -1;
        public bool Over => Winner >= 0;
        /// <summary>Seconds since then.</summary>
        public float Since { get; private set; }
        /// <summary>Whose hands are known here, or -1 for both. This isn't the host's machine then: nobody wins here until the host says so, and the other one misses nothing.</summary>
        public int Mine = -1;

        public readonly List<Moment> Events = new List<Moment>();
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        readonly Dice[] dice = new Dice[2];

        public Match(int seed)
        {
            Course = new Course(seed);
            for (int i = 0; i < 2; i++)
            {
                dice[i] = new Dice(seed); // the same for both: they get the same board
                P[i] = new Runner { Beat = -4f, Held = true, Speed = 1f, Shells = Rules.Shells };
            }
        }

        public void Sync(Tape t)
        {
            int tick = Tick, winner = Winner + 1; float since = Since;
            t.Do(ref tick); t.Do(ref winner); t.Do(ref since);
            Tick = Mathf.Max(0, tick); Winner = Mathf.Clamp(winner - 1, -1, 1); Since = since;
            for (int i = 0; i < 2; i++) { P[i].Sync(t); dice[i].Sync(t); }
            Moments.Sync(t);
        }

        // ---------------------------------------------------------------- what there is to press

        /// <summary>Seconds a beat takes them now.</summary>
        public static float Spb(in Runner r) => 60f / (Rules.Bpm[r.Leg] * r.Speed);

        /// <summary>A note of the part they are in, or none.</summary>
        public bool Find(in Runner r, int note, out Note found)
        {
            found = default;
            switch (r.Phase)
            {
                case Phase.Run:
                    var marks = Course.Marks[r.Leg];
                    if (note >= marks.Length) return false;
                    found = new Note { Beat = marks[note].Beat, Kind = Kind.Shot };
                    return true;
                case Phase.Aim:
                    var at = pulls[Mathf.Min(r.Leg, 2)];
                    if (note > at.Length) return false;
                    if (note == at.Length) found = new Note { Beat = Rules.FireOn, Kind = Kind.Fire };
                    else found = new Note { Beat = at[note], Kind = Kind.Aim, Way = (r.Sideways >> note & 1) != 0 ? r.FromLeft ? 1 : 0 : r.FromBelow ? 2 : 3 };
                    return true;
                case Phase.Load:
                    // One a beat, and after the second board one more in every bar
                    if (r.Leg == 0) found = new Note { Beat = note + 1f, Kind = Kind.Load };
                    else { int k = note % 5; found = new Note { Beat = note / 5 * 4 + (k < 3 ? k + 1f : k == 3 ? 3.5f : 4f), Kind = Kind.Load }; }
                    return true;
                default: return false;
            }
        }

        /// <summary>Seconds until it has to be pressed. Below 0: it should have been.</summary>
        public static float Until(in Runner r, in Note n) => r.Down ? 9f : (n.Beat - r.Beat) * Spb(r);

        // ---------------------------------------------------------------- one step

        public void Step(in Stick a, in Stick b)
        {
            Tick++;
            if (Over) { Since += Dt; for (int i = 0; i < 2; i++) Coast(ref P[i]); return; }
            Move(0, a); Move(1, b);
            if (Mine >= 0) return;
            bool x = P[0].Phase == Phase.Done, y = P[1].Phase == Phase.Done;
            if (!x && !y) return;
            Winner = x && y ? P[0].Beat * Spb(P[0]) >= P[1].Beat * Spb(P[1]) ? 0 : 1 : x ? 0 : 1; // in the same step: who was over it for longer
            Tell(Ev.Win, Winner, P[Winner], 0);
        }

        void Tell(Ev kind, int who, in Runner r, int note, int quality = 0, bool late = false, int much = 0)
        {
            var m = new Moment { Kind = kind, Who = who, Leg = r.Leg, Note = note, Quality = quality, Late = late, Much = much };
            Events.Add(m);
            Moments.Add(m);
        }

        static void Coast(ref Runner r)
        {
            r.Beat += Dt / Spb(r);
            r.Going *= Mathf.Exp(-Dt * 3f);
            r.At += r.Going * Dt;
            if (r.Going > 0.7f) r.Steps += Dt / Spb(r) * 0.5f;
        }

        void Move(int who, in Stick s)
        {
            ref var r = ref P[who];
            if (r.Phase == Phase.Done) { Coast(ref r); return; }

            if (r.Stunned) r.StunFor += Dt;
            if (!r.Down) r.Beat += Dt / Spb(r);
            else if (r.StunFor > Rules.Stun)
            {
                r.Up = true;
                r.Beat = r.StunTo - 2f; r.Held = true; r.Until = r.StunTo; // two beats early, to count them in
                Tell(Ev.Up, who, r, 0);
            }
            if (r.Up && r.StunFor > Rules.Stun + 1.6f * Spb(r)) { r.Stunned = r.Up = false; r.StunFor = r.StunFrom = r.StunTo = 0f; }

            if (s.Any) Press(who, ref r, s);
            if (!r.Down && (Mine < 0 || Mine == who))
                for (int n = r.First; n < r.First + 24 && Find(r, n, out var note); n++)
                {
                    float until = Until(r, note);
                    if (until >= -Rules.Hit) break;
                    if (!r.Is(n)) Judge(who, ref r, n, note, 0, float.PositiveInfinity, true);
                }
            if (r.Angry != 0 && (Mine < 0 || Mine == who)) Pass(who, ref r);
            Turn(who, ref r);

            float place = Place(r), v = Mathf.Max(0f, place - r.At) / Dt;
            r.At = Mathf.Max(r.At, place);
            r.Going += (v - r.Going) * (1f - Mathf.Exp(-Dt / 0.07f));
            if (r.Going > 0.7f && !r.Down) r.Steps += Dt / Spb(r) * 0.5f;
        }

        /// <summary>On to the next part, once this one is over.</summary>
        void Turn(int who, ref Runner r)
        {
            float length = r.Phase == Phase.Run ? Rules.Beats : r.Phase == Phase.Aim ? Rules.Stand : r.Phase == Phase.Shut ? r.Shut : 1e9f;
            if (r.Down || r.Beat < length) return;
            r.Beat -= length;
            r.Held = false; r.Until = 0f; r.First = r.Mask = r.Angry = 0;
            switch (r.Phase)
            {
                case Phase.Run:
                    if (r.Leg == Rules.Legs - 1) r.Phase = Phase.Done; else Stand(who, ref r);
                    break;
                case Phase.Aim:
                    r.Phase = Phase.Load; r.Shells = 0; r.Fired = false; r.Hole = r.Sights = Vector2.zero;
                    break;
                default:
                    r.Phase = Phase.Run; r.Speed = Rules.Start(r.Leg == 0 ? r.Score1 : r.Score2);
                    r.Leg++; r.Shut = 0f;
                    Tell(Ev.Off, who, r, 0);
                    break;
            }
        }

        /// <summary>In front of the board. The sights are off by as many steps as there are notes to pull them with.</summary>
        void Stand(int who, ref Runner r)
        {
            r.Phase = Phase.Aim;
            int n = pulls[r.Leg].Length, across = (n + 1) / 2, bits = 0;
            for (int left = across, i = 0; i < n; i++) if (dice[who].Next(n - i) < left) { bits |= 1 << i; left--; }
            r.Sideways = bits; r.FromLeft = dice[who].Next(2) == 0; r.FromBelow = dice[who].Next(2) == 0;
            float step = StepOf(r.Leg);
            r.Sights = new Vector2((r.FromLeft ? -1f : 1f) * across * step, (r.FromBelow ? -1f : 1f) * (n - across) * step);
        }

        static float StepOf(int leg) { int n = pulls[leg].Length, across = (n + 1) / 2; return Rules.Away / Mathf.Sqrt(across * across + (n - across) * (n - across)); }

        /// <summary>Where the song's beat puts their feet: easing into a run and out of it.</summary>
        float Place(in Runner r)
        {
            const float last = Rules.Beats - 1f;
            float Out(float b) => b > last ? b - (b - last) * (b - last) / 4f : b;
            if (r.Phase != Phase.Run) return Course.Place(r.Leg, r.Phase == Phase.Aim && r.Beat < 1f ? Out(Rules.Beats + r.Beat) : Rules.Beats);
            if (r.Down) { float u = 1f - Mathf.Clamp01(r.StunFor / 0.5f); return Course.Place(r.Leg, Mathf.Lerp(r.StunFrom, r.StunTo, 1f - u * u)); }
            float beat = r.Beat;
            if (r.Leg > 0 && !r.Held && beat < 2f) { float u = beat / 2f; return Course.Place(r.Leg, (4f - 2f * u) * u * u); }
            if (r.Held) beat = beat < r.Until - 1f ? r.Until : beat < r.Until + 1f ? r.Until + (beat - r.Until + 1f) * (beat - r.Until + 1f) / 4f : beat;
            return Course.Place(r.Leg, r.Leg < Rules.Legs - 1 ? Out(beat) : beat);
        }

        // ---------------------------------------------------------------- pressing

        void Press(int who, ref Runner r, in Stick s)
        {
            if (r.Stunned || r.Phase == Phase.Shut) return;
            int best = -1;
            float off = Rules.Reach;
            var note = new Note();
            for (int n = r.First; n < r.First + 24 && Find(r, n, out var one); n++)
            {
                float until = Until(r, one);
                if (until > Rules.Reach) break;
                if (r.Is(n) || Mathf.Abs(until) >= Mathf.Abs(off)) continue;
                best = n; off = until; note = one;
            }
            if (best < 0)
            {
                if (r.Phase != Phase.Run || r.Beat <= 0f) return;
                r.Speed = Mathf.Max(Rules.Slow, r.Speed - Rules.Dry);
                Tell(Ev.Dry, who, r, r.First);
                return;
            }
            float away = Mathf.Abs(off);
            int quality = Rules.Quality(away);
            if (note.Kind == Kind.Aim && !(note.Way == 0 ? s.Left : note.Way == 1 ? s.Right : note.Way == 2 ? s.Up : s.Down)) quality = 0;
            if (note.Kind == Kind.Fire && !s.Fire) return;
            Judge(who, ref r, best, note, quality, away, off < 0f);
        }

        void Judge(int who, ref Runner r, int n, in Note note, int quality, float away, bool late)
        {
            r.Do(n);
            if (quality == 3) r.Perfects++; else if (quality == 2) r.Goods++; else if (quality == 1) r.Lates++; else r.Misses++;
            r.Streak = quality > 1 ? r.Streak + 1 : 0;
            r.Best = Mathf.Max(r.Best, r.Streak);
            switch (note.Kind)
            {
                case Kind.Shot:
                    if (quality == 0) { r.Angry |= (n + 1) << (r.Angry == 0 ? 0 : r.Angry < 64 ? 6 : r.Angry < 4096 ? 12 : 18); Tell(Ev.Miss, who, r, n); return; }
                    int bar = Rules.Tier(r.Speed);
                    r.Speed = Mathf.Clamp(r.Speed + Rules.Gain[quality], Rules.Slow, Rules.Fast);
                    if (Rules.Tier(r.Speed) > bar && r.Charge > 0) r.Charge--;
                    Tell(Ev.Shot, who, r, n, quality, late);
                    break;
                case Kind.Aim:
                    if (quality > 0) r.Sights += Way(note.Way) * (StepOf(r.Leg) * Rules.Pull[quality]);
                    else r.Sights += new Vector2((float)dice[who].NextDouble() - 0.5f, (float)dice[who].NextDouble() - 0.5f) * 2f;
                    Tell(Ev.Pull, who, r, n, quality, late, note.Way);
                    break;
                case Kind.Fire:
                    float a = (float)dice[who].NextDouble() * 2f * Mathf.PI, wide = quality == 3 ? 0f : quality > 0 ? away / Rules.Hit * Rules.Off : Rules.Wild;
                    r.Hole = float.IsInfinity(away) ? r.Sights.normalized * 11f : r.Sights + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * wide; // or they never fired: past the board
                    r.Fired = true;
                    int points = Points(r.Hole.magnitude);
                    if (r.Leg == 0) r.Score1 = points; else r.Score2 = points;
                    Tell(Ev.Fire, who, r, n, quality, late, points);
                    break;
                default:
                    if (quality > 0) r.Shells = Mathf.Min(Rules.Shells, r.Shells + (quality == 3 ? 2 : 1));
                    Tell(Ev.Load, who, r, n, quality, late, r.Shells);
                    if (r.Shells < Rules.Shells) break;
                    r.Phase = Phase.Shut; r.Shut = Mathf.Ceil(r.Beat + 1f);
                    Tell(Ev.Shut, who, r, n);
                    break;
            }
        }

        /// <summary>Ten for the middle ring, none for missing the board.</summary>
        public static int Points(float rings) => Mathf.Clamp(10 - Mathf.FloorToInt(rings), 0, 10);
        /// <summary>Left, right, up, down.</summary>
        public static Vector2 Way(int way) => way == 0 ? Vector2.left : way == 1 ? Vector2.right : way == 2 ? Vector2.up : Vector2.down;

        /// <summary>Past a target that got away: it zaps them. Not in the middle of a jump or a slide, because they might have to stop there.</summary>
        void Pass(int who, ref Runner r)
        {
            int n = (r.Angry & 63) - 1;
            if (r.Phase != Phase.Run || r.Stunned || r.At < Course.Place(r.Leg, Course.Marks[r.Leg][Mathf.Min(n, Course.Marks[r.Leg].Length - 1)].Beat) + Rules.Range - Rules.Arc) return;
            Course.Hop(r.At, out float up, out float low);
            if (up > 0f || low > 0f) return;
            r.Angry >>= 6;
            if (Rules.Tier(r.Speed) > 0)
            {
                r.Speed = Mathf.Max(Rules.Slow, Mathf.Min(r.Speed, Rules.Fast - 0.01f) - Rules.Bar);
                r.Charge = Mathf.Min(r.Charge + 1, Rules.Tiers - 1);
                Tell(Ev.Zap, who, r, n);
                return;
            }
            // Stunned, right here. When they can move again there has to be time to be counted in, and nothing to run into
            float next = Rules.Beats, wall = 1e9f;
            for (int k = r.First; Find(r, k, out var other); k++) if (!r.Is(k) && other.Beat > r.Beat) { next = other.Beat; break; }
            foreach (var b in Course.Blocks) if (b.Leg == r.Leg && b.Beat > r.Beat) { wall = b.Beat; break; }
            r.Stunned = true; r.Up = false; r.StunFor = 0f; r.Angry = r.Charge = 0; r.Streak = 0;
            r.StunFrom = r.Beat; r.StunTo = Mathf.Max(r.Beat, Mathf.Min(r.Beat + 0.4f, next - 0.35f, wall - 0.95f));
            r.Speed = Rules.Again;
            for (int k = r.First; k < r.First + 24 && Find(r, k, out var other) && other.Beat < r.StunTo + 0.2f; k++) r.Do(k);
            Tell(Ev.Stun, who, r, n);
        }

        /// <summary>Time is up: whoever is further along.</summary>
        public int Ahead => Mathf.Abs(P[0].At - P[1].At) < 0.01f ? -1 : P[0].At > P[1].At ? 0 : 1;
    }
}
