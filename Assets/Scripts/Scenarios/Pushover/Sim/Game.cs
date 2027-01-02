using System.Collections.Generic;
using UnityEngine;

namespace Push.Sim
{
    public enum Act { Shoot, Ram, Gate, Magnet, Tilt, Big, Count }

    /// <summary>What there is to see and hear of.</summary>
    public enum Ev { Shot, Ram, Thud, Clang, Gate, Smash, Magnet, Tilt, Big, Flat, Empty, NotYet, Rush, Edge, Won }

    public struct Event { public Ev Kind; public int Who, N; public Vector3 At; }

    /// <summary>What one player's hands do: where the chute should go (-1 to 1, to their own right), and a bit for each Act that is held.</summary>
    public struct Stick
    {
        public float X;
        public int Held;
        public bool this[Act a] => (Held & (1 << (int)a)) != 0;
    }

    /// <summary>One end of the table.</summary>
    public sealed class End
    {
        /// <summary>Where the chute is, as the table sees it.</summary>
        public float X, RamX;
        public int Tray;
        /// <summary>How long until each can be used again.</summary>
        public readonly float[] Wait = new float[(int)Act.Count];
        /// <summary>How long each has been going, or less than 0.</summary>
        public float Ram = -1f, Gate = -1f, Magnet = -1f, Tilt = -1f;
        /// <summary>How far the ram is out, from its place.</summary>
        public float Out;
        /// <summary>For how long it has been pushing the statue itself.</summary>
        public float Met;
        public float GateZ, GateUp;
        public bool Hitting;
        public int Held;
        public float Shot, Alms;
        /// <summary>Coins that have fallen into the tray, all in all.</summary>
        public int Caught;
        /// <summary>0: not ready. 1: ready.</summary>
        public float Ready(Act a) => 1f - Mathf.Clamp01(Wait[(int)a] / Mathf.Max(0.01f, Rules.Charge[(int)a]));
    }

    /// <summary>
    /// Pushover: two players, a long table covered in coins, and a statue in the middle that must not go over your own edge.
    /// Everything here works without a scene. Player 0 sits at -z, player 1 at +z.
    /// </summary>
    public sealed class Game
    {
        public readonly Pile Pile = new Pile();
        public readonly End[] Ends = { new End(), new End() };
        public readonly List<Event> Events = new List<Event>();
        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left => Rules.Seconds - Time;
        public bool Rushed => Left <= Rules.RushLeft;
        public bool Over { get; private set; }
        public int Winner { get; private set; } = -1;
        /// <summary>How far the table leans, -1 (towards player 0) to 1.</summary>
        public float Lean { get; private set; }
        public float Shake { get; private set; }

        readonly System.Random dice;
        bool rushed, edged;
        readonly bool[] rolling = new bool[Rules.MostBodies];

        public Vector3 Statue => Pile.D[Pile.Statue].At;
        /// <summary>Which way a player pushes.</summary>
        public static float Way(int who) => who == 0 ? 1f : -1f;
        /// <summary>How far the statue is towards a player's edge: 0 in the middle, 1 on the edge.</summary>
        public float Danger(int who) => -Way(who) * Statue.z / Rules.HalfLong;

        public Game(int seed, bool bare = false)
        {
            dice = new System.Random(seed);
            Pile.Put(Pile.Statue, new Vector3(0f, Rules.StatueH, 0f), Quaternion.identity, Rules.StatueR, Rules.StatueH, Rules.StatueMass, 1.15f, 0.7f);
            foreach (var e in Ends) { e.Tray = Rules.InTray; e.Wait[(int)Act.Tilt] = 4f; e.Wait[(int)Act.Big] = 3f; }
            if (!bare) Fill();
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        /// <summary>Coins all over, thicker towards both ends, the same on either side. Dropped, and left to settle.</summary>
        void Fill()
        {
            int half = Rules.OnTable / 2;
            var at = new List<Vector3>();
            for (int k = 0; k < half; k++)
            {
                Vector3 best = Vector3.zero; float most = -1f;
                for (int n = 0; n < 12; n++)
                {
                    float far = Mathf.Lerp(0.3f, Rules.HalfLong - 0.5f, Mathf.Pow((float)dice.NextDouble(), 0.85f));
                    var p = new Vector3(Any(-1f, 1f) * (Rules.HalfWide - Rules.CoinR), 0f, -far);
                    if (p.x * p.x + p.z * p.z < 2.6f) continue;
                    float room = 99f;
                    for (int q = Mathf.Max(0, at.Count - 60); q < at.Count; q++) room = Mathf.Min(room, new Vector2(p.x - at[q].x, p.z - at[q].z).sqrMagnitude);
                    if (room > most) { most = room; best = p; }
                }
                if (most < 0f) continue;
                best.y = 0.12f + 0.012f * at.Count;
                at.Add(best);
            }
            // The other half is this one turned round, so that nobody begins with more
            foreach (var p in at)
            {
                var turn = Quaternion.Euler(Any(-6f, 6f), Any(0f, 360f), Any(-6f, 6f)) * (dice.Next(2) == 0 ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f));
                Pile.Add(p, turn, Rules.CoinR, Rules.CoinH, Rules.CoinMass);
                Pile.Add(new Vector3(-p.x, p.y, -p.z), Quaternion.Euler(0f, 180f, 0f) * turn, Rules.CoinR, Rules.CoinH, Rules.CoinMass);
            }
            for (int n = 0; n < 240; n++) { Hold(); Pile.Step(Rules.Frame); }
            Hold();
            for (int i = 1; i < Pile.Count; i++) if (Pile.D[i].On && (Pile.D[i].At.y < -0.2f || Mathf.Abs(Pile.D[i].At.z) > Rules.HalfLong)) Pile.Take(i);
        }

        /// <summary>The statue waits in the middle until everything lies still.</summary>
        void Hold()
        {
            ref var s = ref Pile.D[Pile.Statue];
            s.At = new Vector3(0f, Rules.StatueH, 0f); s.Going = s.Spin = Vector3.zero; s.Turn = Quaternion.identity; s.Axis = Vector3.up;
        }

        public int CoinsOnTable { get { int n = 0; for (int i = 1; i < Pile.Count; i++) if (Pile.D[i].On) n++; return n; } }

        void Say(Ev kind, int who, Vector3 at, int n = 0) => Events.Add(new Event { Kind = kind, Who = who, At = at, N = n });

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            Tick++;
            if (!rushed && Rushed && !Over) { rushed = true; Say(Ev.Rush, 0, Statue); }
            for (int p = 0; p < 2; p++) Hands(p, p == 0 ? a : b, dt);
            Table(dt);
            Pile.Step(dt);
            Fallen();
            Watch();
        }

        void Hands(int p, Stick s, float dt)
        {
            var e = Ends[p];
            float way = Way(p), pace = rushed ? Rules.RushCharge : 1f;
            e.X = Mathf.MoveTowards(e.X, Mathf.Clamp(s.X, -1f, 1f) * way * Rules.ChuteReach, dt * Rules.ChuteRun * 1.6f);
            for (int k = 0; k < e.Wait.Length; k++) e.Wait[k] = Mathf.Max(0f, e.Wait[k] - dt * pace);
            int fresh = s.Held & ~e.Held;
            e.Held = s.Held;
            if (Over) s.Held = fresh = 0;

            // One coin after the other, for as long as it is held
            e.Shot -= dt;
            if (s[Act.Shoot] && e.Shot <= 0f)
            {
                if (e.Tray > 0 && Shoot(p)) { e.Tray--; e.Shot = Rules.ShotEvery; }
                else if ((fresh & 1) != 0) { Say(Ev.Empty, p, new Vector3(e.X, 1f, -way * Rules.HalfLong)); e.Shot = 0.2f; }
            }
            if (e.Tray < Rules.Poor) { if ((e.Alms += dt) > Rules.Alms) { e.Alms = 0f; e.Tray++; } }
            else e.Alms = 0f;

            for (int k = 1; k < (int)Act.Count; k++)
                if ((fresh & (1 << k)) != 0 && !Use(p, (Act)k)) Say(Ev.NotYet, p, new Vector3(e.X, 1f, -way * Rules.HalfLong), k);

            Ram(p, dt);
            Gate(p, dt);
            if (e.Magnet >= 0f && (e.Magnet += dt) > Rules.MagnetStay) e.Magnet = -1f;
            if (e.Tilt >= 0f && (e.Tilt += dt) > Rules.TiltStay) e.Tilt = -1f;
        }

        bool Shoot(int p)
        {
            float way = Way(p);
            var e = Ends[p];
            var turn = Quaternion.Euler(Any(-8f, 8f), Any(0f, 360f), Any(-8f, 8f));
            if (dice.Next(2) == 0) turn = turn * Quaternion.Euler(180f, 0f, 0f);
            var at = new Vector3(e.X + Any(-0.12f, 0.12f), Rules.ChuteHigh, -way * (Rules.HalfLong + 0.2f));
            int k = Pile.Add(at, turn, Rules.CoinR, Rules.CoinH, Rules.CoinMass);
            if (k < 0) return false;
            Pile.D[k].Going = new Vector3(Any(-0.35f, 0.35f), Rules.ShotUp + Any(-0.3f, 0.3f), way * (Rules.ShotSpeed + Any(-0.8f, 0.8f)));
            Pile.D[k].Spin = Pile.D[k].Axis * Any(-14f, 14f);
            Say(Ev.Shot, p, at);
            for (int n = CoinsOnTable; n > Rules.Full; n -= Rules.FullStep) Spill(p);
            return true;
        }

        /// <summary>The table is full: the coin that lies loosest at a player's own edge slides off it.</summary>
        void Spill(int p)
        {
            float way = Way(p), most = 0f;
            int k = -1;
            for (int i = 1; i < Pile.Count; i++)
            {
                ref var d = ref Pile.D[i];
                float far = -way * d.At.z, going = way * d.Going.z;
                // Not those on their way out already, nor those just shot in
                if (!d.On || d.R > 1f || d.At.y < 0f || far > Rules.HalfLong || going < -1f || going > 3f) continue;
                // On top of others it gets away more easily
                float loose = far + d.At.y;
                if (loose > most) { most = loose; k = i; }
            }
            if (k < 0) return;
            Pile.D[k].Going = new Vector3(0f, 1f, -way * Rules.SpillSpeed);
            Pile.Wake(k);
        }

        /// <summary>False if it isn't ready.</summary>
        bool Use(int p, Act what)
        {
            var e = Ends[p];
            float way = Way(p);
            if (e.Wait[(int)what] > 0f) return false;
            var here = new Vector3(e.X, 0.5f, -way * Rules.HalfLong);
            switch (what)
            {
                case Act.Ram: e.Ram = 0f; e.RamX = e.X; e.Out = e.Met = 0f; e.Hitting = false; Say(Ev.Ram, p, here); break;
                case Act.Gate:
                    // Right behind the statue, seen from the one who shoves it, but never past your own edge
                    e.Gate = 0f;
                    e.GateZ = -way * Mathf.Clamp(-way * Statue.z + Rules.StatueR + Rules.GateThick * 0.5f + 0.12f, 0.4f, Rules.HalfLong - Rules.GateThick * 0.5f - 0.05f);
                    Say(Ev.Gate, p, new Vector3(0f, 0.4f, e.GateZ));
                    break;
                case Act.Magnet: e.Magnet = 0f; Say(Ev.Magnet, p, new Vector3(0f, 0f, -way * Rules.HalfLong * 0.5f)); break;
                case Act.Tilt: e.Tilt = 0f; Pile.WakeAll(); Say(Ev.Tilt, p, Vector3.zero); break;
                case Act.Big:
                    int big = 0;
                    for (int i = 1; i < Pile.Count; i++) if (Pile.D[i].On && Pile.D[i].R > 1f) big++;
                    if (e.Tray < Rules.BigCost || big >= Rules.MostBig) return false;
                    var at = new Vector3(Mathf.Clamp(e.X, -3.5f, 3.5f), Rules.BigR + 0.75f, -way * (Rules.HalfLong + 0.2f));
                    int k = Pile.Add(at, Quaternion.Euler(0f, 0f, 90f), Rules.BigR, Rules.BigH, Rules.BigMass);
                    if (k < 0) return false;
                    e.Tray -= Rules.BigCost;
                    Pile.D[k].Going = new Vector3(0f, 0.5f, way * Rules.BigSpeed);
                    Pile.D[k].Spin = new Vector3(way * Rules.BigSpeed / Rules.BigR, 0f, 0f);
                    rolling[k] = true;
                    Say(Ev.Big, p, at, k);
                    break;
            }
            e.Wait[(int)what] = Rules.Charge[(int)what];
            return true;
        }

        void Ram(int p, float dt)
        {
            var e = Ends[p];
            float way = Way(p), going = 0f;
            const float far = Rules.Gap + Rules.RamReach;
            ref var b = ref Pile.Blocks[p];
            if (e.Ram >= 0f)
            {
                e.Ram += dt;
                if (e.Ram < Rules.RamWind) going = -1.2f;
                else if (!e.Hitting)
                {
                    // Out. The more there is in its way, the slower
                    going = Rules.RamOut / (1f + Mathf.Max(0f, Pile.Load[p] - Rules.RamLoad) / Rules.RamLoad);
                    // Against the statue itself it only gets in one good shove
                    float gap = way * Statue.z - Rules.StatueR + Rules.HalfLong + Rules.Gap - e.Out;
                    if (gap > -2f * Rules.StatueR && Mathf.Abs(Statue.x - e.RamX) < Rules.RamHalf + Rules.StatueR * 0.8f) going = Mathf.Min(going, Rules.RamGentle + Mathf.Max(0f, gap) * 11f);
                    if ((Pile.Met[Pile.Statue] & (1 << p)) != 0) { if (e.Met == 0f) Say(Ev.Clang, p, new Vector3(Statue.x, 0.4f, Statue.z - way * Rules.StatueR)); e.Met += dt; }
                    if (e.Out + going * dt >= far || e.Ram > 1.6f || e.Met > Rules.RamShove) { e.Hitting = true; e.Ram = 10f; Say(Ev.Thud, p, new Vector3(e.RamX, 0.3f, -way * (Rules.HalfLong + Rules.Gap - e.Out))); going = Mathf.Min(going, Mathf.Max(0f, far - e.Out) / dt); }
                }
                else if (e.Ram > 10f + Rules.RamStay)
                {
                    going = -Rules.RamBack;
                    if (e.Out + going * dt <= 0f) { going = -e.Out / dt; e.Ram = -1f; }
                }
            }
            float front = -way * (Rules.HalfLong + Rules.Gap) + way * e.Out, back = -way * (Rules.HalfLong + Rules.Gap + 4f);
            b.On = true;
            b.Going = new Vector3(0f, 0f, way * going);
            b.Low = new Vector3(e.RamX - Rules.RamHalf, 0.02f, Mathf.Min(front, back)); b.High = new Vector3(e.RamX + Rules.RamHalf, Rules.RamHigh, Mathf.Max(front, back));
            e.Out += going * dt;
            if (e.Ram < 0f) { e.Out = 0f; e.RamX = e.X; }
        }

        void Gate(int p, float dt)
        {
            var e = Ends[p];
            ref var b = ref Pile.Blocks[2 + p];
            float was = e.GateUp;
            if (e.Gate >= 0f)
            {
                e.Gate += dt;
                bool down = e.Gate > Rules.GateRise + Rules.GateStay;
                e.GateUp = down ? Mathf.MoveTowards(e.GateUp, 0f, dt / Rules.GateFall) : Mathf.MoveTowards(e.GateUp, 1f, dt / Rules.GateRise);
                if (down && e.GateUp <= 0f) e.Gate = -1f;
            }
            else e.GateUp = 0f;
            b.On = e.Gate >= 0f && was > 0.01f;
            float top = was * Rules.GateHigh;
            b.Low = new Vector3(-Rules.HalfWide, -1f, e.GateZ - Rules.GateThick * 0.5f); b.High = new Vector3(Rules.HalfWide, top, e.GateZ + Rules.GateThick * 0.5f);
            b.Going = new Vector3(0f, Mathf.Max(0f, (e.GateUp - was) * Rules.GateHigh / dt), 0f);
        }

        void Table(float dt)
        {
            float lean = 0f, shake = 0f;
            for (int p = 0; p < 2; p++)
            {
                float t = Ends[p].Tilt;
                Pile.Magnet[p] = Ends[p].Magnet >= 0f ? Rules.MagnetPull : 0f;
                if (t < 0f) continue;
                float bow = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((Rules.TiltStay - t) / 0.3f);
                lean += Way(p) * bow; shake = Mathf.Max(shake, bow);
            }
            Lean = lean; Shake = shake;
            Pile.Gravity = new Vector3(0f, -Rules.Gravity, lean * Rules.TiltPull);
            Pile.Rough = Mathf.Lerp(1f, Rules.TiltRough, shake) * (rushed ? Rules.RushRough : 1f);
        }

        /// <summary>What has gone over an edge ends up in that tray, and a big coin breaks gates and falls over in the end.</summary>
        void Fallen()
        {
            for (int i = 1; i < Pile.Count; i++)
            {
                ref var d = ref Pile.D[i];
                if (!d.On) continue;
                bool big = d.R > 1f;
                float z = Mathf.Abs(d.At.z);
                if (d.At.y < -1.7f || z > Rules.HalfLong + Rules.Gap + 0.25f && d.At.y < 1.2f || z > Rules.HalfLong + 6f)
                {
                    int whose = d.At.z < 0f ? 0 : 1;
                    if (!Over) { Ends[whose].Tray += big ? Rules.BigCost : 1; Ends[whose].Caught += big ? Rules.BigCost : 1; }
                    Pile.Take(i);
                    rolling[i] = false;
                    continue;
                }
                if (!big || !d.Awake) continue;
                for (int p = 0; p < 2; p++)
                {
                    if ((Pile.Met[i] & (4 << p)) != 0 && Ends[p].Gate >= 0f && Ends[p].Gate < 80f && Ends[p].GateUp > 0.3f && rolling[i])
                    {
                        Ends[p].Gate = 90f; // down it goes
                        Say(Ev.Smash, 1 - p, new Vector3(d.At.x, 0.5f, Ends[p].GateZ));
                    }
                }
                // A magnet pulls it over
                int half = d.At.z < 0f ? 0 : 1;
                if (rolling[i] && Ends[half].Magnet >= 0f && Mathf.Abs(d.Axis.y) < 0.9f)
                {
                    var over = Vector3.Cross(d.Axis, Vector3.up * (d.Axis.y >= 0f ? 1f : -1f));
                    d.Spin = d.Spin * 0.9f + over.normalized * 1.1f;
                    d.Going *= 0.95f;
                }
                if (rolling[i] && Mathf.Abs(d.Axis.y) > 0.93f) { rolling[i] = false; Say(Ev.Flat, 0, d.At, i); }
            }
        }

        void Watch()
        {
            if (Over) return;
            var s = Statue;
            float far = Mathf.Abs(s.z);
            bool edge = far > Rules.HalfLong - Rules.StatueR * 1.6f;
            if (edge && !edged) Say(Ev.Edge, s.z < 0f ? 0 : 1, s);
            edged = edge;
            if (far > Rules.HalfLong - 0.3f && s.y < -0.55f) Win(s.z > 0f ? 0 : 1);
            else if (Left <= 0f) Win(s.z > 0f ? 0 : 1);
        }

        void Win(int who) { Over = true; Winner = who; Say(Ev.Won, who, Statue); }
    }
}
