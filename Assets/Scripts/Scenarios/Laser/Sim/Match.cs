using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Laser.Sim
{
    /// <summary>What a player does in one step.</summary>
    public struct Stick
    {
        /// <summary>x to the right, y forwards.</summary>
        public Vector2 Move;
        /// <summary>Degrees: to the right, and up.</summary>
        public float Yaw, Pitch;
        public bool Fire, Jump, Duck;
        /// <summary>From the joiner's machine: on their screen this one is a hit. See Match.Finds.</summary>
        public bool Sure;

        public const float Highest = 80f;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1 | 2;

        void Go(ref Press p) { p.Do(ref Fire); p.Do(ref Jump); p.Do(ref Duck); p.Do(ref Sure); p.Do(ref Move, 5); p.Turn(ref Yaw, 14); p.Do(ref Pitch, -Highest, Highest, 13); }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Player p) => new Stick { Yaw = p.Yaw, Pitch = p.Pitch };
    }

    public enum Ev
    {
        /// <summary>Who shot, where it ended, and at what: see Match.Shot.</summary>
        Shot,
        /// <summary>Who tagged the other, and where.</summary>
        Tag,
        /// <summary>Hit the other one, who is out already or safe.</summary>
        Blocked,
        /// <summary>Who hit the other's tower, and how many hits it still takes.</summary>
        Chip,
        /// <summary>Who brought it down.</summary>
        Tower,
        /// <summary>Hit it from too far away, or (1) while it was down.</summary>
        Wasted,
        /// <summary>No power.</summary>
        Empty,
        /// <summary>One more shot, beside their tower.</summary>
        Fill,
        /// <summary>No longer out.</summary>
        Back,
        /// <summary>Whose tower works again.</summary>
        Up,
        Hurry, Last, Over, Foot, Jump, Land,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N << 6;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.Land); Who = what >> 5 & 1; N = what >> 6 & 127;
            t.Open(); t.Rare(ref At); t.Close();
        }
    }

    public sealed class Player
    {
        public readonly int Who;
        public Vector3 At, Speed;
        public float Yaw, Pitch, Tall;
        public bool Ground;
        /// <summary>Seconds that they are still out, or safe.</summary>
        public float Out, Safe;
        public int Power;
        /// <summary>Until the next shot, and how long a click that came too early still counts.</summary>
        public float Cool, Wish;
        public float Trickle, Refill;
        /// <summary>How far they have walked.</summary>
        public float Walked;
        /// <summary>How long they still show on the small map, because of a shot or running feet.</summary>
        public float Loud;
        public int Score, Towers, Fired, Landed;
        /// <summary>What their hands did in the last step.</summary>
        public Stick Held;

        public Player(int who) { Who = who; }

        public Vector2 Flat => new Vector2(At.x, At.z);
        public Vector3 Eye => At + Vector3.up * (Tall - 0.14f);
        public Vector3 Chest => At + Vector3.up * (Tall * 0.72f);
        public static Vector3 Way(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, c = Mathf.Cos(p);
            return new Vector3(Mathf.Sin(y) * c, Mathf.Sin(p), Mathf.Cos(y) * c);
        }
        public Vector3 Aim => Way(Yaw, Pitch);
        public bool Home => (Flat - Field.Tower(Who)).magnitude < Rules.Ring;

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Speed); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Tall); t.Do(ref Walked);
            t.Do(ref Power); t.Do(ref Score); t.Do(ref Towers); t.Do(ref Fired); t.Do(ref Landed);
            t.Open();
            t.Rare(ref Ground); t.Rare(ref Out); t.Rare(ref Safe); t.Rare(ref Cool); t.Rare(ref Wish); t.Rare(ref Trickle); t.Rare(ref Refill); t.Rare(ref Loud);
            t.Rare(ref Held.Move); t.Rare(ref Held.Yaw); t.Rare(ref Held.Pitch); t.Rare(ref Held.Fire); t.Rare(ref Held.Jump); t.Rare(ref Held.Duck); t.Rare(ref Held.Sure);
            t.Close();
        }
    }

    /// <summary>Laser tag, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two sticks always give the same game.</summary>
    public sealed class Match : ITold<Event>
    {
        public readonly Player[] P = { new Player(0), new Player(1) };
        /// <summary>How many hits each tower still takes, and how long it is still down.</summary>
        public readonly int[] Hits = { Rules.Hits, Rules.Hits };
        public readonly float[] Down = new float[2];

        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        /// <summary>Seconds left. Below 0 it says how long they have been at it since.</summary>
        public float Left = Rules.Seconds;
        /// <summary>Level when the time was up: the next point wins.</summary>
        public bool Last;
        public bool Over;
        /// <summary>-1: a draw.</summary>
        public int Winner = -1;
        /// <summary>This isn't the host's game, so it doesn't decide when it is over.</summary>
        public bool Led;

        public Match()
        {
            for (int i = 0; i < 2; i++)
            {
                float f = i == 0 ? -1f : 1f;
                var p = P[i];
                p.At = new Vector3(-Rules.StartX * f, 0f, Rules.StartZ * f); p.Yaw = i == 0 ? 0f : 180f;
                p.Tall = Rules.Tall; p.Ground = true; p.Power = Rules.Shots;
                p.Held.Yaw = p.Yaw;
            }
        }

        public void Sync(Tape t)
        {
            t.Do(ref tick); t.Do(ref Left);
            int bits = (Last ? 1 : 0) | (Over ? 2 : 0) | Winner + 1 << 2 | Hits[0] << 4 | Hits[1] << 8;
            t.Do(ref bits);
            Last = (bits & 1) != 0; Over = (bits & 2) != 0; Winner = (bits >> 2 & 3) - 1; Hits[0] = bits >> 4 & 15; Hits[1] = bits >> 8 & 15;
            t.Do(ref Down[0]); t.Do(ref Down[1]);
            foreach (var p in P) p.Sync(t);
            Moments.Sync(t);
        }

        void Tell(Ev kind, int who, int n = 0, Vector3 at = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            const float dt = Rules.Frame;
            if (Over) { for (int i = 0; i < 2; i++) { Turn(P[i], Stick.Idle(P[i])); Move(P[i], dt); } return; }

            float was = Left;
            Left -= dt;
            if (Left > 0f && Left < 10f && Mathf.CeilToInt(Left) != Mathf.CeilToInt(was)) Tell(Ev.Hurry, 0, Mathf.CeilToInt(Left));
            if (Left <= 0f && !Led)
            {
                if (P[0].Score != P[1].Score || Left < -Rules.Overtime) { Finish(); return; }
                if (!Last) { Last = true; Tell(Ev.Last, 0); }
            }
            for (int i = 0; i < 2; i++) if (Down[i] > 0f && (Down[i] -= dt) <= 0f) { Down[i] = 0f; Hits[i] = Rules.Hits; Tell(Ev.Up, i); }

            bool red = false, blue = false;
            for (int i = 0; i < 2; i++)
            {
                var p = P[i];
                var s = i == 0 ? a : b;
                bool click = s.Fire && !p.Held.Fire;
                p.Cool = Mathf.Max(0f, p.Cool - dt); p.Loud = Mathf.Max(0f, p.Loud - dt); p.Wish = click ? 0.18f : Mathf.Max(0f, p.Wish - dt);
                if (p.Out > 0f) { if ((p.Out -= dt) <= 0f) { p.Out = 0f; p.Safe = Rules.Safe; p.Power = Mathf.Max(p.Power, Rules.Fresh); Tell(Ev.Back, i); } }
                else p.Safe = Mathf.Max(0f, p.Safe - dt);
                bool jump = s.Jump && !p.Held.Jump;
                Turn(p, s);
                if (jump && p.Ground) { p.Speed.y = Rules.Jump; p.Ground = false; Tell(Ev.Jump, i); }
                Move(p, dt);
                Charge(p, dt);
                bool can = p.Wish > 0f && p.Cool <= 0f && (p.Out <= 0f || p.Held.Sure && p.Out > Rules.Out - Rules.Both);
                if (i == 0) red = can; else blue = can;
            }
            // Both at once: then both of them count
            if (red) Shoot(P[0]);
            if (blue) Shoot(P[1]);
            if (Last && !Led && P[0].Score != P[1].Score) Finish();
        }

        void Finish()
        {
            Over = true;
            Winner = P[0].Score == P[1].Score ? -1 : P[0].Score > P[1].Score ? 0 : 1;
            Tell(Ev.Over, Mathf.Max(0, Winner), Winner < 0 ? 1 : 0);
        }

        void Charge(Player p, float dt)
        {
            if (p.Power >= Rules.Shots) { p.Trickle = p.Refill = 0f; return; }
            if (p.Home && p.Out <= 0f)
            {
                if ((p.Refill += dt) < Rules.Refill) return;
                p.Refill = 0f; p.Power++;
                Tell(Ev.Fill, p.Who, p.Power);
            }
            else if ((p.Trickle += dt) >= Rules.Trickle) { p.Trickle = 0f; p.Power++; }
        }

        // ---------------------------------------------------------------- walking

        static void Turn(Player p, Stick s) { p.Held = s; p.Yaw = s.Yaw; p.Pitch = Mathf.Clamp(s.Pitch, -Stick.Highest, Stick.Highest); }

        void Move(Player p, float dt)
        {
            var s = p.Held;
            var move = Vector2.ClampMagnitude(s.Move, 1f);
            p.Tall += Mathf.Clamp((s.Duck ? Rules.Low : Rules.Tall) - p.Tall, -6f * dt, 5f * dt);
            float fast = p.Tall < 1.5f ? Rules.Creep : Rules.Run, sin = Mathf.Sin(p.Yaw * Mathf.Deg2Rad), cos = Mathf.Cos(p.Yaw * Mathf.Deg2Rad), grip = Mathf.Min(1f, dt * (p.Ground ? 14f : 4f));
            p.Speed.x += ((move.x * cos + move.y * sin) * fast - p.Speed.x) * grip;
            p.Speed.z += ((move.y * cos - move.x * sin) * fast - p.Speed.z) * grip;
            p.Speed.y -= Rules.Gravity * dt;
            p.At += p.Speed * dt;

            var at = p.Flat;
            for (int round = 0; round < 2; round++)
                foreach (var o in Field.Solids)
                {
                    if (o.Low >= p.At.y + p.Tall || o.High <= p.At.y + 0.01f || (at - o.Middle).sqrMagnitude > (o.Round + Rules.Wide + 0.1f) * (o.Round + Rules.Wide + 0.1f)) continue;
                    bool inside = o.Inside(at);
                    Vector2 near = o.Nearest(at), out_ = at - near;
                    float far = out_.magnitude;
                    if (!inside && far >= Rules.Wide || o.Walk && o.Low <= p.At.y + Rules.Step && o.Top(inside ? at : near) <= p.At.y + Rules.Step) continue;
                    if (far < 1e-5f) { out_ = near - o.Middle; far = Mathf.Max(1e-5f, out_.magnitude); at = near + out_ / far * Rules.Wide; continue; }
                    at = near + out_ / far * (inside ? -Rules.Wide : Rules.Wide);
                }
            var other = P[1 - p.Who];
            var apart = at - other.Flat;
            float gap = apart.magnitude;
            if (gap < Rules.Apart && gap > 1e-4f && Mathf.Abs(p.At.y - other.At.y) < 1.5f) at += apart / gap * (Rules.Apart - gap);
            at.x = Mathf.Clamp(at.x, 0.4f - Rules.HalfWide, Rules.HalfWide - 0.4f); at.y = Mathf.Clamp(at.y, 0.4f - Rules.HalfLong, Rules.HalfLong - 0.4f);
            p.At.x = at.x; p.At.z = at.y;

            float floor = 0f;
            foreach (var o in Field.Solids)
            {
                if (!o.Walk || o.Low > p.At.y + Rules.Step || !o.Inside(at)) continue;
                float y = o.Top(at);
                if (y <= p.At.y + Rules.Step) floor = Mathf.Max(floor, y);
            }
            bool was = p.Ground;
            if (p.At.y <= floor || was && p.Speed.y <= 0f && p.At.y - floor < Rules.Step)
            {
                if (!was && p.Speed.y < -4f) Tell(Ev.Land, p.Who);
                p.At.y = p.At.y < floor && was ? Mathf.Min(floor, p.At.y + dt * 7f) : floor;
                p.Speed.y = 0f; p.Ground = true;
            }
            else p.Ground = false;

            float going = new Vector2(p.Speed.x, p.Speed.z).magnitude;
            if (!p.Ground || going < 0.6f) return;
            float before = p.Walked;
            p.Walked += going * dt;
            if (Mathf.FloorToInt(p.Walked / Rules.Stride) == Mathf.FloorToInt(before / Rules.Stride) || p.Tall < 1.5f) return;
            Tell(Ev.Foot, p.Who);
            p.Loud = Mathf.Max(p.Loud, 0.25f);
        }

        // ---------------------------------------------------------------- shooting

        /// <summary>What a shot met, in its Event.N: a solid by its number, or one of these.</summary>
        public const int Floor = 100, Air = 101, Body = 102;

        /// <summary>Where along a beam it goes through somebody, or -1. They are as wide as the beam's reach, all the way up.</summary>
        static float Through(Player q, Vector3 from, Vector3 way, float reach, float far)
        {
            float low = q.At.y + 0.32f, high = Mathf.Max(0f, q.Tall - 0.54f);
            var w = from - new Vector3(q.At.x, low, q.At.z);
            float along = Vector3.Dot(way, w), k = 1f - way.y * way.y, s = k < 1e-6f ? 0f : Mathf.Clamp((w.y - way.y * along) / k, 0f, high), t = way.y * s - along;
            if (t < 0f || t > far) return -1f;
            return (w + way * t - Vector3.up * s).magnitude < reach ? Mathf.Max(0f, t - 0.25f) : -1f;
        }

        /// <summary>
        /// Would they hit the other one, looking this way? The joiner's machine asks, and says so with the click (Stick.Sure): where the other
        /// one is on their screen is a guess, since what the host presses takes a moment to get there. So if it was a hit there, the host lets
        /// it be one if it was near enough.
        /// </summary>
        public bool Finds(int who, float yaw, float pitch, float reach = Rules.Beam)
        {
            Vector3 from = P[who].Eye, way = Player.Way(yaw, pitch);
            return Through(P[1 - who], from, way, reach, Field.Trace(from, way, out _)) >= 0f;
        }

        void Shoot(Player p)
        {
            p.Wish = 0f;
            if (p.Power < 1) { p.Cool = Rules.Wait; Tell(Ev.Empty, p.Who); return; }
            p.Power--; p.Cool = Rules.Wait; p.Trickle = 0f; p.Loud = 1.6f; p.Fired++;
            var q = P[1 - p.Who];
            Vector3 from = p.Eye, way = p.Aim;
            float far = Field.Trace(from, way, out int met), body = Through(q, from, way, p.Held.Sure ? 1.1f : Rules.Beam, far);
            var at = from + way * (body >= 0f ? body : far);
            Tell(Ev.Shot, p.Who, body >= 0f ? Body : met == -1 ? Floor : met == -2 ? Air : met, at);
            if (body >= 0f)
            {
                if (q.Out > 0f || q.Safe > 0f) { Tell(Ev.Blocked, p.Who, 0, at); return; }
                q.Out = Rules.Out;
                p.Landed++; p.Score += Rules.Tag;
                Tell(Ev.Tag, p.Who, 0, at);
                return;
            }
            int theirs = 1 - p.Who;
            if (met < 0 || Field.Solids[met].Tower != theirs) return;
            p.Landed++;
            if (Down[theirs] > 0f) { Tell(Ev.Wasted, p.Who, 1); return; }
            if ((p.Flat - Field.Tower(theirs)).magnitude > Rules.Reach) { Tell(Ev.Wasted, p.Who); return; }
            if (--Hits[theirs] > 0) { Tell(Ev.Chip, p.Who, Hits[theirs], at); return; }
            Down[theirs] = Rules.Down;
            p.Score += Rules.Prize; p.Towers++;
            Tell(Ev.Tower, p.Who, 0, at);
        }
    }
}
