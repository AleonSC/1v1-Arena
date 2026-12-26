using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>What just happened, for sounds and sparks.</summary>
    public enum Happening : byte
    {
        None, Jump, Land, Flop, Bounce, Bump, Mantle, Grab, LetGo, Rail, Launch, Burn, Back, Toast, Key, Tips, Crash, Safe,
        Shove, Miss, Throw, Hit, Pick, Splash, Burnt, Stomp, Spout, Out,
    }

    public struct Moment
    {
        public Happening Kind;
        public int Who;
        public Vector3 At;
        public float Much;
    }

    /// <summary>A cushion: something to throw, and once it's in the lava, something to stand on.</summary>
    public sealed class Cushion
    {
        public enum Is : byte { Home, Held, Flying, Lying, Afloat, Gone }
        public Is State;
        public float For;
        public Vector3 At, Home, Vel;
        public float Turn;
        /// <summary>Who has it, or threw it.</summary>
        public int By = -1;
        /// <summary>It has hit somebody already.</summary>
        public bool Spent;
        public Solid Raft;
    }

    /// <summary>
    /// The race: two kids, one house, and the floor is lava. First on the couch wins. No scene objects, so it runs just as well in a test.
    /// </summary>
    public sealed class LavaSim
    {
        public const int Kept = 16;
        public const float CushionWide = 0.66f, CushionThick = 0.17f;

        public readonly House House = new House();
        public readonly Kid[] Kids;
        public readonly Cushion[] Cushions;
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;
        readonly bool[] acted = new bool[2];
        readonly bool[] spouting;

        public LavaSim()
        {
            Kids = new[] { new Kid(House, 0), new Kid(House, 1) };
            foreach (var k in Kids) { var kid = k; k.Tell = (kind, at, much) => Tell(kind, kid.Who, at, much); }
            Cushions = new Cushion[House.CushionHomes.Count];
            for (int i = 0; i < Cushions.Length; i++)
            {
                var c = Cushions[i] = new Cushion { Home = House.CushionHomes[i], At = House.CushionHomes[i], Turn = 37f * i };
                c.Raft = new Solid { Name = "Cushion", Way = Way.Cushion, Index = i, Off = true, Soft = true, Rest = CushionThick, Half = new Vector3(CushionWide / 2f, 0.3f, CushionWide / 2f) };
                House.Solids.Add(c.Raft);
            }
            spouting = new bool[House.Geysers.Count];
        }

        void Tell(Happening kind, int who, Vector3 at, float much) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, At = at, Much = much };

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            bool over = Outcome != 0, fell = House.Fallen;
            House.Step(Time, dt, Kids);
            if (House.Fallen && !fell) Fell();
            for (int i = 0; i < spouting.Length; i++)
            {
                bool now = House.Geysers[i].State(Time) >= 1f;
                if (now && !spouting[i]) Tell(Happening.Spout, 0, House.Geysers[i].At, 1f);
                spouting[i] = now;
            }
            for (int p = 0; p < 2; p++)
            {
                float behind = Kids[1 - p].Along - Kids[p].Along;
                Kids[p].Hurry = 1f + Rules.CatchUp * Mathf.Clamp01((behind - Rules.Behind) / 14f);
                var pad = over ? default : p == 0 ? a : b;
                Kids[p].Step(pad, Time, dt);
                if (pad.Act && !over) Act(p);
            }
            Meet();
            for (int i = 0; i < Cushions.Length; i++) Step(Cushions[i], i, dt);
            if (over) return;
            Clock = Mathf.Max(0f, Clock - dt);
            bool one = Kids[0].Doing == Doing.Safe, two = Kids[1].Doing == Doing.Safe;
            if (one || two) { Outcome = one && two ? 3 : one ? 1 : 2; return; }
            if (Clock > 0f) return;
            float ahead = Kids[0].Along - Kids[1].Along;
            Outcome = Mathf.Abs(ahead) < 0.05f ? 3 : ahead > 0f ? 1 : 2;
            Tell(Happening.Out, Outcome == 2 ? 0 : 1, Kids[Outcome == 2 ? 0 : 1].At, 1f);
        }

        /// <summary>The bookcase is down. Whoever was under it isn't any more.</summary>
        void Fell()
        {
            Tell(Happening.Crash, 0, House.Shelf.At, 1f);
            foreach (var k in Kids)
                if (k.Free_ && House.Shelf.Distance(k.At + Vector3.up * 0.5f, out _) < 0.1f && k.At.y < House.Shelf.Top - 0.1f) k.At.y = House.Shelf.Top + 0.02f;
        }

        // ---------------------------------------------------------------- hands

        void Act(int p)
        {
            Kid k = Kids[p], other = Kids[1 - p];
            if (k.Doing == Doing.Burn || k.Doing == Doing.Safe || k.Doing == Doing.Mantle || k.Stunned > 0f) return;
            if (k.Holds >= 0) { Throw(p); return; }
            if (k.Shoved < Rules.ShoveRest) return;
            k.Shoved = 0f;
            Vector3 d = other.At - k.At;
            float up = d.y;
            d.y = 0f;
            float far = d.magnitude;
            bool hit = far < Rules.ShoveReach && Mathf.Abs(up) < 1.1f && other.Ghost <= 0f && other.Doing != Doing.Burn && (far < 0.4f || Vector3.Dot(d / far, Kid.Dir(k.Face)) > 0.3f);
            Tell(hit ? Happening.Shove : Happening.Miss, p, k.At, 1f);
            if (!hit) return;
            Vector3 way = far > 0.05f ? d / far : Kid.Dir(k.Face);
            k.Face = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            other.Knock(way * Rules.ShovePush + Vector3.up * Rules.ShoveLift, Rules.ShoveStun);
        }

        /// <summary>Whether a throw goes for the other one: they're about where this one looks, and near enough.</summary>
        public static bool Aims(Vector3 at, float yaw, Vector3 other, bool fair)
        {
            Vector3 d = other - at;
            if (!fair || Mathf.Abs(d.y) > 4f) return false;
            d.y = 0f;
            float far = d.magnitude;
            return far > 0.3f && far < 15f && Vector3.Dot(d / far, Kid.Dir(yaw)) > (far < 2.5f ? 0.6f : 0.88f);
        }

        const float Falls = 13f;
        /// <summary>How far a cushion flies that isn't meant for anybody: a stepping stone. Look down for a short one, up for a long one.</summary>
        public static float Lob(float pitch) => Mathf.Clamp(3.4f + pitch * 0.09f, 1.6f, 7f);

        void Throw(int p)
        {
            Kid k = Kids[p], other = Kids[1 - p];
            var c = Cushions[k.Holds];
            k.Holds = -1; k.Threw = 0f;
            Vector3 from = k.At + Vector3.up * 1.15f + Kid.Dir(k.Yaw) * 0.3f, to;
            float takes;
            if (Aims(k.At, k.Yaw, other.At, other.Ghost <= 0f && other.Doing != Doing.Burn))
            {
                takes = (other.At - k.At).magnitude / Rules.Throw + 0.03f;
                to = other.At + Vector3.up * 0.75f + new Vector3(other.Vel.x, 0f, other.Vel.z) * takes * 0.85f;
            }
            else
            {
                to = k.At + Kid.Dir(k.Yaw) * Lob(k.Pitch);
                to.y = House.LavaAt(to + Vector3.up * 0.5f);
                takes = 0.62f + 0.03f * Lob(k.Pitch);
            }
            Vector3 v = (to - from) / takes;
            v.y += Falls * takes / 2f;
            c.State = Cushion.Is.Flying; c.For = 0f; c.At = from; c.Vel = v; c.By = p; c.Turn = k.Yaw; c.Spent = false;
            k.Face = k.Yaw;
            Tell(Happening.Throw, p, from, 1f);
        }

        void Step(Cushion c, int i, float dt)
        {
            c.For += dt;
            switch (c.State)
            {
                case Cushion.Is.Held:
                    var by = Kids[c.By];
                    c.At = by.At + Vector3.up * 0.7f;
                    if (by.Doing == Doing.Burn || by.Holds != i) { by.Holds = -1; Go(c, Cushion.Is.Gone); }
                    break;
                case Cushion.Is.Home:
                case Cushion.Is.Lying:
                    foreach (var k in Kids)
                    {
                        if (k.Holds >= 0 || k.Doing != Doing.Ground && k.Doing != Doing.Air || k.Threw < 0.5f || Outcome != 0) continue;
                        Vector3 d = k.At - c.At;
                        if (Mathf.Abs(d.y) > 0.9f || d.x * d.x + d.z * d.z > 0.5f) continue;
                        k.Holds = i; c.By = k.Who;
                        Go(c, Cushion.Is.Held);
                        Tell(Happening.Pick, k.Who, c.At, 1f);
                        break;
                    }
                    if (c.State == Cushion.Is.Lying && c.For > Rules.CushionLasts) Go(c, Cushion.Is.Gone);
                    break;
                case Cushion.Is.Flying: Fly(c, dt); break;
                case Cushion.Is.Afloat:
                    House.Bob(c.Raft, Time, dt, House.Stands(Kids, c.Raft));
                    c.At = c.Raft.At + Vector3.up * c.Raft.Half.y;
                    if (c.For < Rules.CushionLasts) break;
                    c.Raft.Off = true;
                    Tell(Happening.Burnt, c.By, c.At, 1f);
                    Go(c, Cushion.Is.Gone);
                    break;
                case Cushion.Is.Gone:
                    if (c.For < Rules.CushionGone) break;
                    c.At = c.Home; c.By = -1;
                    Go(c, Cushion.Is.Home);
                    break;
            }
        }

        static void Go(Cushion c, Cushion.Is state) { c.State = state; c.For = 0f; }

        void Fly(Cushion c, float dt)
        {
            c.Vel.y -= Falls * dt;
            c.At += c.Vel * dt;
            c.Turn += 260f * dt;
            var other = Kids[1 - c.By];
            Vector3 d = c.At - other.At;
            float up = d.y; d.y = 0f;
            if (!c.Spent && up > -0.15f && up < 1.45f && d.sqrMagnitude < 0.27f && other.Ghost <= 0f && other.Doing != Doing.Burn && other.Doing != Doing.Safe)
            {
                Vector3 way = new Vector3(c.Vel.x, 0f, c.Vel.z).normalized;
                Tell(Happening.Hit, other.Who, c.At, 1f);
                other.Knock(way * Rules.CushionPush + Vector3.up * 2.4f, Rules.CushionStun);
                c.Vel = -way * 1.5f + Vector3.up * 2f;
                c.Spent = true;
                return;
            }
            float lava = House.LavaAt(c.At);
            if (c.At.y < lava + 0.06f)
            {
                var r = c.Raft;
                r.Off = false; r.Sunk = 0f; r.Turn = c.Turn;
                r.Home = r.At = new Vector3(c.At.x, lava + r.Rest - r.Half.y, c.At.z);
                r.Settle();
                Go(c, Cushion.Is.Afloat);
                Tell(Happening.Splash, c.By, c.At, 1f);
                return;
            }
            foreach (var s in House.Solids)
            {
                if (s.Off) continue;
                float far = s.Distance(c.At, out Vector3 n) - 0.1f;
                if (far > 0f) continue;
                c.At -= n * far;
                float into = Vector3.Dot(c.Vel, n);
                if (into < 0f) c.Vel -= n * into * 1.25f;
                if (n.y < 0.6f) continue;
                if (s.Way == Way.Still || s.Way == Way.Keys) { c.At.y -= 0.1f; Go(c, Cushion.Is.Lying); }
                else if (c.For > 1.2f) Go(c, Cushion.Is.Gone);
                return;
            }
            if (c.For > 5f) Go(c, Cushion.Is.Gone);
        }

        // ---------------------------------------------------------------- into each other

        void Meet()
        {
            Kid a = Kids[0], b = Kids[1];
            if (a.Ghost > 0f || b.Ghost > 0f || a.Doing >= Doing.Burn || b.Doing >= Doing.Burn) return;
            Vector3 d = b.At - a.At;
            float up = d.y;
            d.y = 0f;
            float far = d.magnitude;
            const float wide = 0.46f;
            if (far > wide || Mathf.Abs(up) > 1.3f) return;
            Kid top = up > 0f ? b : a, low = up > 0f ? a : b;
            if (Mathf.Abs(up) > 0.8f && top.Doing == Doing.Air && top.Vel.y < low.Vel.y - 1f)
            {
                top.Hop();
                low.Knock(Vector3.down * 2f, 0.3f);
                Tell(Happening.Stomp, top.Who, top.At, 1f);
                return;
            }
            Vector3 way = far > 0.01f ? d / far : Vector3.right;
            float push = (wide - far) / 2f, into = Vector3.Dot(b.Vel - a.Vel, way);
            bool fa = a.Free_, fb = b.Free_;
            if (fa) a.At -= way * push * (fb ? 1f : 2f);
            if (fb) b.At += way * push * (fa ? 1f : 2f);
            if (into >= 0f) return;
            if (fa) a.Vel += way * into * 0.6f;
            if (fb) b.Vel -= way * into * 0.6f;
        }
    }
}
