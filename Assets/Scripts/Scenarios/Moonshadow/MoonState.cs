using System;
using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>One ninja as it is seen: what MoonState needs of a Ninja.</summary>
    public sealed class Figure
    {
        public Kit Kit;
        public Vector3 Pos, Vel, Wall, Grip, Spot;
        public float Yaw, Pitch, Face;
        public Mode Mode;
        public Way Way;
        public float ModeFor, Done;
        public Act Act;
        public float ActFor, Strike;
        public int Step, Flow, HeavyFlow, LineOn = -1;
        public Tool Throws;
        public bool Dashing, Sneaking, Wading, Guarding, Aiming, SpotGood, CanKill, Ready, Seen;
        public float Breath = 1f, Health = Rules.Health, Guard = 1f, Stun, Poison, Hobbled, Shadow, Cool, Firm;
        public readonly int[] Left = new int[2];
        public readonly float[] Filling = new float[2];
        public int Wins, AtHand = -1, Shaken;

        public bool Alive => Act != Act.Dead && Act != Act.Killed;
        public bool Held => Act == Act.Stunned || Act == Act.Broken || Act == Act.Downed;
        public bool Attacking => Act == Act.Light || Act == Act.Heavy;
        public bool IsShadow => Shadow > 0f;
        public Blow Blow => Act == Act.Heavy ? Rules.Heavy(Kit.Weapon, HeavyFlow) : Rules.Light(Kit.Weapon, Step);
        public Vector3 Right => Solid.Dir(Yaw + 90f);
        public Vector3 Look => Quaternion.Euler(-Pitch, Yaw, 0f) * Vector3.forward;
        /// <summary>What it looks past, and aims from: see Ninja.Eye.</summary>
        public Vector3 Eye => Pos + Vector3.up * 1.6f + Right * 0.45f;
    }

    public struct Lying { public bool On, Settled; public ThingKind Kind; public int Owner, Id, Extra; public Vector3 Pos, Way; public float Yaw, Age; }

    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of MoonSim; online, the same numbers
    /// go to the joiner.
    /// </summary>
    public sealed class MoonState
    {
        public const int MostThings = 28;

        /// <summary>Which village they are in (Village.Of), and with it how many doors and lamps there are.</summary>
        public int Place { get; private set; }

        public MoonState(int place = 0) { Fit(place); }

        void Fit(int place)
        {
            if (Open != null && place == Place) return;
            var v = Village.Of(place);
            Place = v.Index;
            Open = new float[v.Panels.Count];
            Burst = new bool[v.Panels.Count];
            Lit = new bool[v.Lamps.Count];
        }

        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public Stage Stage;
        public float Clock = Rules.PickTime;
        public int Round = 1, RoundWinner = -1, Winner = -1;
        public bool Marked, Combat;
        public readonly Figure[] Ninjas = { new Figure(), new Figure() };
        public readonly Lying[] Things = new Lying[MostThings];
        /// <summary>See World.</summary>
        public float[] Open { get; private set; }
        public bool[] Burst { get; private set; }
        public bool[] Lit { get; private set; }

        /// <summary>The latest things that happened: number n is at [n % MoonSim.Kept].</summary>
        public readonly Cue[] Cues = new Cue[MoonSim.Kept];
        public int CueCount;

        public void Take(MoonSim s, float pace)
        {
            Fit(s.Place.Index);
            Time = s.Time; Pace = pace; Stage = s.Stage; Clock = s.Clock; Round = s.Round; RoundWinner = s.RoundWinner; Winner = s.Winner; Marked = s.Marked; Combat = s.Combat;
            for (int p = 0; p < 2; p++)
            {
                Ninja n = s.Ninjas[p];
                var f = Ninjas[p];
                f.Kit = n.Kit; f.Pos = n.Pos; f.Vel = n.Vel; f.Wall = n.Wall; f.Grip = n.Grip; f.Spot = n.Spot;
                f.Yaw = n.Yaw; f.Pitch = n.Pitch; f.Face = n.Face; f.Mode = n.Mode; f.Way = n.Way; f.ModeFor = n.ModeFor; f.Done = n.Done;
                f.Act = n.Act; f.ActFor = n.ActFor; f.Strike = Mathf.Atan2(n.Strike.x, n.Strike.z) * Mathf.Rad2Deg;
                f.Step = n.Step; f.Flow = n.Flow; f.HeavyFlow = n.HeavyFlow; f.LineOn = n.LineOn; f.Throws = n.Throws;
                f.Dashing = n.Dashing; f.Sneaking = n.Sneaking; f.Wading = n.Wading; f.Guarding = n.Guarding; f.Aiming = n.Aiming; f.SpotGood = n.SpotGood;
                f.CanKill = n.CanKill; f.Ready = n.Ready; f.Seen = n.Unseen < 0.3f;
                f.Breath = n.Breath; f.Health = n.Health; f.Guard = n.Guard; f.Stun = n.Stun; f.Poison = n.Poison; f.Hobbled = n.Hobbled; f.Shadow = n.Shadow; f.Cool = n.Cool; f.Firm = n.Firm; f.Shaken = n.Shaken;
                for (int i = 0; i < 2; i++) { f.Left[i] = n.Left[i]; f.Filling[i] = n.Filling[i]; }
                f.Wins = n.Wins;
                f.AtHand = s.Stage == Stage.Fight ? s.AtHand(n) : -1;
            }
            for (int i = 0; i < Things.Length; i++)
            {
                var t = s.Things[i];
                Things[i] = new Lying { On = t.On, Settled = t.Settled, Kind = t.Kind, Owner = t.Owner, Id = t.Id, Extra = t.Extra, Pos = t.Pos, Yaw = t.Yaw, Age = t.Age, Way = t.Vel.sqrMagnitude > 0.01f ? t.Vel.normalized : Vector3.forward };
            }
            s.World.Open.CopyTo(Open, 0);
            s.World.Burst.CopyTo(Burst, 0);
            s.World.Lit.CopyTo(Lit, 0);
            s.Latest.CopyTo(Cues, 0);
            CueCount = s.CueCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(MoonState a, MoonState b, float t)
        {
            if (a.Place != b.Place) a = b;
            Fit(b.Place);
            float k = a == b ? 1f : Mathf.Clamp01(t);
            Time = Mathf.Lerp(a.Time, b.Time, k);
            Pace = b.Pace; Stage = b.Stage; Clock = b.Clock; Round = b.Round; RoundWinner = b.RoundWinner; Winner = b.Winner; Marked = b.Marked; Combat = b.Combat;
            for (int p = 0; p < 2; p++) Blend(Ninjas[p], a.Ninjas[p], b.Ninjas[p], k);
            for (int i = 0; i < Things.Length; i++)
            {
                Things[i] = b.Things[i];
                if (!a.Things[i].On || a.Things[i].Id != b.Things[i].Id) continue;
                Things[i].Pos = Vector3.Lerp(a.Things[i].Pos, b.Things[i].Pos, k);
                if (b.Things[i].Age > a.Things[i].Age) Things[i].Age = Mathf.Lerp(a.Things[i].Age, b.Things[i].Age, k);
            }
            for (int i = 0; i < Open.Length; i++) Open[i] = Mathf.Lerp(a.Open[i], b.Open[i], k);
            b.Burst.CopyTo(Burst, 0);
            b.Lit.CopyTo(Lit, 0);
            b.Cues.CopyTo(Cues, 0);
            CueCount = b.CueCount;
        }

        static void Blend(Figure f, Figure a, Figure b, float t)
        {
            f.Kit = b.Kit; f.Mode = b.Mode; f.Way = b.Way; f.Act = b.Act; f.Step = b.Step; f.Flow = b.Flow; f.HeavyFlow = b.HeavyFlow; f.LineOn = b.LineOn; f.Throws = b.Throws;
            f.Dashing = b.Dashing; f.Sneaking = b.Sneaking; f.Wading = b.Wading; f.Guarding = b.Guarding; f.Aiming = b.Aiming; f.SpotGood = b.SpotGood; f.CanKill = b.CanKill; f.Ready = b.Ready; f.Seen = b.Seen;
            f.Wins = b.Wins; f.AtHand = b.AtHand; f.Wall = b.Wall; f.Spot = b.Spot; f.Strike = b.Strike;
            f.Left[0] = b.Left[0]; f.Left[1] = b.Left[1]; f.Filling[0] = b.Filling[0]; f.Filling[1] = b.Filling[1];
            // A blink, or a new round: there is no way from one to the other.
            if ((a.Pos - b.Pos).sqrMagnitude > 2.3f) t = 1f;
            f.Pos = Vector3.Lerp(a.Pos, b.Pos, t); f.Vel = Vector3.Lerp(a.Vel, b.Vel, t);
            f.Grip = (a.Grip - b.Grip).sqrMagnitude > 1f ? b.Grip : Vector3.Lerp(a.Grip, b.Grip, t);
            f.Yaw = Turn(a.Yaw, b.Yaw, t); f.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); f.Face = Turn(a.Face, b.Face, t);
            f.ModeFor = a.Mode == b.Mode && b.ModeFor > a.ModeFor ? Mathf.Lerp(a.ModeFor, b.ModeFor, t) : b.ModeFor;
            f.Done = b.Done > a.Done ? Mathf.Lerp(a.Done, b.Done, t) : b.Done;
            f.ActFor = a.Act == b.Act && a.Step == b.Step && b.ActFor > a.ActFor ? Mathf.Lerp(a.ActFor, b.ActFor, t) : b.ActFor;
            f.Breath = Mathf.Lerp(a.Breath, b.Breath, t); f.Health = b.Health; f.Guard = Mathf.Lerp(a.Guard, b.Guard, t);
            f.Stun = b.Stun; f.Poison = b.Poison; f.Hobbled = b.Hobbled; f.Shadow = b.Shadow; f.Cool = b.Cool; f.Firm = b.Firm; f.Shaken = b.Shaken;
        }

        static float Turn(float a, float b, float t) => a + (Mathf.Repeat(b - a + 180f, 360f) - 180f) * t;

        // ---------------------------------------------------------------- over the wire

        // Read and Write walk the same fields in the same order; a float array is what the network carries. How long it gets
        // depends on how much is lying about.
        float[] data = new float[600];
        int at;
        bool writing;

        public float[] Write(float[] into)
        {
            at = 0; writing = true;
            Walk();
            if (into == null || into.Length != at) into = new float[at];
            Array.Copy(data, into, at);
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < 100) return false;
            if (data.Length < from.Length) data = new float[from.Length];
            Array.Copy(from, data, from.Length);
            at = 0; writing = false;
            Walk();
            return at == from.Length;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock);
            int all = (int)Stage | Round << 3 | RoundWinner + 1 << 7 | Winner + 1 << 9 | (Marked ? 1 << 11 : 0) | (Combat ? 1 << 12 : 0) | Place << 13;
            Pass(ref all);
            if (!writing) Fit(all >> 13 & 7);
            Stage = (Stage)(all & 7); Round = all >> 3 & 15; RoundWinner = (all >> 7 & 3) - 1; Winner = (all >> 9 & 3) - 1; Marked = (all >> 11 & 1) != 0; Combat = (all >> 12 & 1) != 0;
            Pass(Ninjas[0]); Pass(Ninjas[1]);

            // Four doors to a number: how far open in 32 steps, and whether there's anything left of it.
            for (int i = 0; i < Open.Length; i += 4)
            {
                int doors = 0;
                for (int k = 0; k < 4 && i + k < Open.Length; k++) doors |= (Mathf.RoundToInt(Open[i + k] * 31f) | (Burst[i + k] ? 32 : 0)) << k * 6;
                Pass(ref doors);
                if (writing) continue;
                for (int k = 0; k < 4 && i + k < Open.Length; k++) { int d = doors >> k * 6; Open[i + k] = (d & 31) / 31f; Burst[i + k] = (d & 32) != 0; }
            }
            for (int i = 0; i < Lit.Length; i += 20)
            {
                int lamps = 0;
                for (int k = 0; k < 20 && i + k < Lit.Length; k++) if (Lit[i + k]) lamps |= 1 << k;
                Pass(ref lamps);
                for (int k = 0; k < 20 && i + k < Lit.Length; k++) Lit[i + k] = (lamps >> k & 1) != 0;
            }

            // Which of them are there at all, in two numbers; then only those.
            int low = 0, high = 0;
            for (int i = 0; i < Things.Length; i++) if (Things[i].On) { if (i < 14) low |= 1 << i; else high |= 1 << i - 14; }
            Pass(ref low); Pass(ref high);
            for (int i = 0; i < Things.Length; i++)
            {
                Things[i].On = ((i < 14 ? low >> i : high >> i - 14) & 1) != 0;
                if (Things[i].On) Pass(ref Things[i]);
            }

            Pass(ref CueCount);
            for (int i = 0; i < Cues.Length; i++)
            {
                int kind = (int)Cues[i].Kind | Cues[i].Who + 1 << 7 | Cues[i].Index << 9;
                Pass(ref kind);
                Cues[i].Kind = (CueKind)(kind & 127); Cues[i].Who = (kind >> 7 & 3) - 1; Cues[i].Index = kind >> 9;
                Pass(ref Cues[i].At); Pass(ref Cues[i].Dir); Pass(ref Cues[i].Size);
            }
        }

        void Pass(Figure f)
        {
            int all = f.Kit.Pack() | (int)f.Mode << 10 | (int)f.Way << 14 | (int)f.Act << 16 | f.Step << 20;
            Pass(ref all);
            f.Kit = Kit.From(all & 1023); f.Mode = (Mode)(all >> 10 & 15); f.Way = (Way)(all >> 14 & 3); f.Act = (Act)(all >> 16 & 15); f.Step = all >> 20 & 7;
            int more = Bit(f.Dashing, 0) | Bit(f.Sneaking, 1) | Bit(f.Wading, 2) | Bit(f.Guarding, 3) | Bit(f.Aiming, 4) | Bit(f.SpotGood, 5) | Bit(f.CanKill, 6) | Bit(f.Ready, 7) | Bit(f.Seen, 8)
                       | f.Flow << 9 | f.HeavyFlow << 11 | (int)f.Throws << 13 | f.Wins << 16 | f.Left[0] << 18 | f.Left[1] << 21;
            Pass(ref more);
            f.Dashing = Is(more, 0); f.Sneaking = Is(more, 1); f.Wading = Is(more, 2); f.Guarding = Is(more, 3); f.Aiming = Is(more, 4); f.SpotGood = Is(more, 5); f.CanKill = Is(more, 6); f.Ready = Is(more, 7); f.Seen = Is(more, 8);
            f.Flow = more >> 9 & 3; f.HeavyFlow = more >> 11 & 3; f.Throws = (Tool)(more >> 13 & 7); f.Wins = more >> 16 & 3; f.Left[0] = more >> 18 & 7; f.Left[1] = more >> 21 & 7;
            int near = f.LineOn + 1 | f.AtHand + 1 << 8;
            Pass(ref near);
            f.LineOn = (near & 255) - 1; f.AtHand = (near >> 8) - 1;
            Pass(ref f.Pos); Pass(ref f.Vel); Pass(ref f.Yaw); Pass(ref f.Pitch); Pass(ref f.Face); Pass(ref f.ModeFor); Pass(ref f.Done); Pass(ref f.ActFor); Pass(ref f.Strike);
            if (Walls(f.Mode)) { Pass(ref f.Wall); Pass(ref f.Grip); }
            if (f.Aiming) Pass(ref f.Spot);
            Pass(ref f.Breath); Pass(ref f.Health); Pass(ref f.Guard); Pass(ref f.Stun); Pass(ref f.Poison); Pass(ref f.Hobbled); Pass(ref f.Shadow); Pass(ref f.Cool); Pass(ref f.Filling[0]); Pass(ref f.Filling[1]); Pass(ref f.Firm); Pass(ref f.Shaken);
        }

        static bool Walls(Mode m) => m != Mode.Ground && m != Mode.Air && m != Mode.Slide && m != Mode.Roll;
        static int Bit(bool on, int at) => on ? 1 << at : 0;
        static bool Is(int all, int at) => (all >> at & 1) != 0;

        void Pass(ref Lying t)
        {
            int all = (int)t.Kind | t.Owner << 3 | (t.Settled ? 16 : 0) | Mathf.Min(t.Extra, 31) << 5 | (t.Id & 4095) << 10;
            Pass(ref all);
            t.Kind = (ThingKind)(all & 7); t.Owner = all >> 3 & 1; t.Settled = (all & 16) != 0; t.Extra = all >> 5 & 31; t.Id = all >> 10;
            Pass(ref t.Pos); Pass(ref t.Age);
            if (t.Kind == ThingKind.Kunai || t.Kind == ThingKind.Dart) Pass(ref t.Way); else Pass(ref t.Yaw);
        }

        void Pass(ref float v) { if (writing) { if (at == data.Length) Array.Resize(ref data, at * 2); data[at++] = v; } else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); } // a float holds 24 bits exactly
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see MoonView.
    /// </summary>
    public sealed class MoonStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly MoonState[] ring = new MoonState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public MoonStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new MoonState(); }

        MoonState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public MoonState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new match: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(MoonState into, float dt)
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
            MoonState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
