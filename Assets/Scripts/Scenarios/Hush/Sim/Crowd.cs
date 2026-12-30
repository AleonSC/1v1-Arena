using System.Collections.Generic;
using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>Somebody on the platform who has nothing to do with it. Everything in here can be seen on screen.</summary>
    public sealed class Person
    {
        public Vector2 At, Vel;
        /// <summary>Which way the body faces, and which way the eyes do.</summary>
        public float Yaw, Gaze;
        public Mood Mood;
        /// <summary>On a bench. They stay there.</summary>
        public bool Sits;
        public bool Police;
        /// <summary>Up in the street. Somebody else comes down before long.</summary>
        public bool Gone;
        /// <summary>On the stairs: 0 = on the platform, 1 = out of sight. End: which stairs, -1 or 1.</summary>
        public float Up;
        public int End = 1;
        /// <summary>Nobody can see, touch or hit them.</summary>
        public bool Away => Gone || Up > 0f;
        /// <summary>Which players they are looking at: 1, 2 or both.</summary>
        public int Sees;

        /// <summary>How many shots by each player they have noticed and not forgotten yet, up to Rules.Enough.</summary>
        public readonly int[] Noticed = new int[2];
        public int Suspicion => Mathf.Max(Noticed[0], Noticed[1]);

        public bool Sighted(int player) => (Sees >> player & 1) != 0;
    }

    /// <summary>
    /// What everybody else does: walk down from the street, wait by the edge, stare at a phone, buy a paper, look round at a
    /// noise, run from a shot. They are cover and witnesses at once. Whoever notices too many shots fetches a guard: see Crowd.Tell.cs.
    /// </summary>
    public sealed partial class Crowd
    {
        public readonly Person[] All = new Person[Rules.People];

        sealed class Mind
        {
            public readonly List<Vector2> Way = new List<Vector2>();
            public float Stay, Speed, Glance, GlanceTo, Face, MoodLeft, Back;
            /// <summary>Seconds until they forget one of the shots.</summary>
            public float Calm;
            public Vector2 Spot;       // what they look at while curious, or run from
            public bool Leaving, Phoner;
            public int Beat;
        }

        readonly Mind[] minds = new Mind[Rules.People];
        readonly System.Random luck;
        readonly HushSim sim;

        public Crowd(HushSim sim, System.Random luck)
        {
            this.sim = sim; this.luck = luck;
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i] = new Person();
                var m = minds[i] = new Mind { Speed = Roll(1.15f, 1.55f), Phoner = luck.NextDouble() < 0.4 };
                if (i < Rules.Sitters)
                {
                    var b = Station.Benches[i % Station.Benches.Length];
                    p.Sits = true;
                    p.At = new Vector2(b.x + b.y * 0.12f, b.z + (i < Station.Benches.Length ? -0.42f : 0.42f));
                    p.Yaw = p.Gaze = m.Face = b.y > 0f ? 90f : -90f;
                    m.Phoner = i % 2 == 0;
                    continue;
                }
                p.Police = i < Rules.Sitters + Rules.Police;
                if (p.Police) { m.Speed = 1.2f; m.Phoner = false; m.Beat = i - Rules.Sitters; }
                for (int tries = 0; tries < 60; tries++)
                {
                    p.At = i % 2 == 0 ? Edge() : new Vector2(Roll(-5.8f, 5.8f), Roll(-18f, 18f));
                    if (!Station.Open(p.At)) continue;
                    bool room = true;
                    for (int j = 0; j < i && room; j++) room = (All[j].At - p.At).sqrMagnitude > 0.8f;
                    foreach (var s in sim.Seats) room &= (s.At - p.At).sqrMagnitude > 4f;
                    if (room) break;
                }
                p.At = Station.Settle(p.At);
                p.Yaw = p.Gaze = m.Face = Roll(0f, 360f);
                if (i % 2 == 0 && !p.Police) { m.Face = p.At.x > 0f ? 90f : -90f; p.Yaw = p.Gaze = m.Face; m.Stay = Roll(3f, 22f); }
                else m.Stay = Roll(0f, 2f);
            }
        }

        float Roll(float a, float b) => a + (b - a) * (float)luck.NextDouble();
        Vector2 Edge() => new Vector2((luck.Next(2) * 2 - 1) * Roll(4.6f, 5.95f), Roll(-20f, 20f));
        static Vector2 Stairs(int end) => new Vector2(0f, end * (Station.StairsOut + 0.35f));

        // ---------------------------------------------------------------- what the players do to them

        /// <summary>A noise: whoever is near and not running turns to look.</summary>
        public void Startle(Vector2 at, float reach, float seconds)
        {
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i];
                if (p.Away || p.Mood >= Mood.Telling || (p.At - at).sqrMagnitude > reach * reach || !Station.Sight(p.At, at)) continue;
                p.Mood = Mood.Curious;
                minds[i].Spot = at; minds[i].MoodLeft = seconds * Roll(0.8f, 1.2f);
            }
        }

        /// <summary>Somebody is hit in the arm: they run for the stairs, and those near them scatter.</summary>
        public void Wound(int who, Vector2 from)
        {
            var hit = All[who];
            hit.Mood = Mood.Hurt;
            minds[who].Leaving = true; minds[who].Stay = 0f; minds[who].MoodLeft = 99f; minds[who].Spot = from;
            if (!hit.Sits) Station.Path(hit.At, Stairs(hit.At.y > 0f ? 1 : -1), minds[who].Way);
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i];
                if (i == who || p.Away || p.Sits || p.Police || (p.At - hit.At).sqrMagnitude > Rules.ScareReach * Rules.ScareReach) continue;
                p.Mood = Mood.Scared;
                var m = minds[i];
                m.Spot = hit.At; m.MoodLeft = Rules.ScareTime * Roll(0.7f, 1.2f); m.Leaving = false;
                var off = p.At - hit.At;
                Station.Path(p.At, p.At + Geo.Heading(Geo.YawOf(off) + Roll(-35f, 35f)) * Roll(5f, 8f), m.Way);
            }
            foreach (var p in All) if (p.Police && !p.Away) Send(p, hit.At);
        }

        /// <summary>Police go and have a look.</summary>
        public void Send(Person p, Vector2 to)
        {
            int i = System.Array.IndexOf(All, p);
            if (p.Mood >= Mood.Telling) return;
            Station.Path(p.At, to + Geo.Heading(Roll(0f, 360f)) * 1.6f, minds[i].Way);
            minds[i].Stay = Roll(2f, 4f); minds[i].Face = Geo.YawOf(to - p.At);
        }

        /// <summary>Nobody else comes down the stairs.</summary>
        public void Close() { foreach (var m in minds) m.Back = 1e9f; }

        // ---------------------------------------------------------------- one step

        public void Step(float dt)
        {
            Report(dt);
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i]; var m = minds[i];
                if (p.Gone) { m.Back -= dt; if (m.Back <= 0f && !sim.LastTrainIn) Arrive(p, m); continue; }
                if (p.Up > 0f)
                {
                    float pace = (p.Mood >= Mood.Scared ? 0.55f : 0.3f) * dt;
                    p.Up += m.Leaving ? pace : -pace;
                    if (p.Up >= 1f) { p.Gone = true; p.Up = 0f; m.Back = Roll(1.5f, 7f); }
                    else if (p.Up <= 0f) { p.Up = 0f; p.At = Stairs(p.End); Plan(p, m); }
                    continue;
                }
                if (p.Suspicion > 0 && p.Mood != Mood.Telling && (m.Calm -= dt) <= 0f) { m.Calm = Rules.CalmTime; for (int k = 0; k < 2; k++) p.Noticed[k] = Mathf.Max(0, p.Noticed[k] - 1); }
                if (p.Mood != Mood.Calm && p.Mood != Mood.Phone && p.Mood != Mood.Telling) { m.MoodLeft -= dt; if (m.MoodLeft <= 0f) p.Mood = Mood.Calm; }
                Move(p, m, dt);
                Look(p, m, dt);
            }
            Shoulder(dt);
        }

        void Arrive(Person p, Mind m)
        {
            p.End = luck.Next(2) * 2 - 1; p.Up = 0.999f;
            p.Gone = p.Sits = false; p.Mood = Mood.Calm; p.Vel = Vector2.zero;
            p.At = Stairs(p.End); p.Yaw = p.Gaze = p.End > 0 ? 0f : 180f;
            p.Noticed[0] = p.Noticed[1] = 0; // somebody else
            m.Leaving = false; m.Phoner = luck.NextDouble() < 0.4;
        }

        void Plan(Person p, Mind m)
        {
            if (p.Police)
            {
                // Two of them for each half of the platform.
                m.Beat += 2;
                int half = m.Beat % 2 == 0 ? 1 : -1;
                Station.Path(p.At, new Vector2(((m.Beat / 2) % 2 == 0 ? 1f : -1f) * Roll(4.4f, 5.2f), half * Roll(2f, 19f)), m.Way);
                m.Stay = Roll(1f, 3.5f); m.Face = Roll(-180f, 180f);
                return;
            }
            float r = (float)luck.NextDouble();
            m.Leaving = false;
            if (r < 0.5f) { var e = Edge(); Station.Path(p.At, e, m.Way); m.Stay = Roll(6f, 26f); m.Face = e.x > 0f ? 90f : -90f; }
            else if (r < 0.72f) { m.Leaving = true; Station.Path(p.At, Stairs(luck.Next(2) * 2 - 1), m.Way); m.Stay = 0f; }
            else if (r < 0.86f)
            {
                // To the news-stand's window, or a drinks machine.
                int s = luck.Next(2) * 2 - 1;
                bool drinks = luck.NextDouble() < 0.4;
                Station.Path(p.At, drinks ? new Vector2(Roll(-0.5f, 0.5f), s * (Station.MachineAt - 1.1f)) : new Vector2(s * (Station.KioskWide + 0.65f), Roll(-0.7f, 0.7f)), m.Way);
                m.Stay = Roll(3f, 7f); m.Face = drinks ? s > 0 ? 0f : 180f : -90f * s;
            }
            else { Station.Path(p.At, new Vector2(Roll(-5.6f, 5.6f), Roll(-20f, 20f)), m.Way); m.Stay = Roll(2f, 9f); m.Face = Roll(-180f, 180f); }
        }

        void Move(Person p, Mind m, float dt)
        {
            if (p.Sits) { p.Vel = Vector2.zero; return; }
            bool fast = p.Mood >= Mood.Scared, busy = p.Mood == Mood.Telling;
            var want = Vector2.zero;
            if (sim.LastTrainIn && !fast && !busy && m.Way.Count == 0 && Mathf.Abs(p.At.x - sim.TrainSide * 5.9f) > 0.7f)
            {
                // It's theirs: to the nearest door.
                float door = Mathf.Round(p.At.y / 5f) * 5f + Roll(-0.8f, 0.8f);
                Station.Path(p.At, new Vector2(sim.TrainSide * 5.9f, Mathf.Clamp(door, -20f, 20f)), m.Way);
                m.Face = sim.TrainSide * 90f; m.Stay = 9f;
            }
            if (m.Way.Count > 0 && (p.Mood != Mood.Curious || p.Police))
            {
                var to = m.Way[0] - p.At;
                float far = to.magnitude;
                if (far < (m.Way.Count == 1 ? 0.25f : 0.4f)) m.Way.RemoveAt(0);
                else
                {
                    want = to / far;
                    // Step round whoever is in the way.
                    foreach (var o in All) if (o != p && !o.Away) Avoid(p, o.At, ref want);
                    foreach (var s in sim.Seats) Avoid(p, s.At, ref want);
                    want = want.normalized * (fast ? 3.4f : busy ? Rules.TellRun : m.Speed);
                }
                if (m.Way.Count == 0 && m.Leaving) { p.Up = 0.001f; p.End = p.At.y > 0f ? 1 : -1; p.Sees = 0; p.Yaw = p.Gaze = p.End > 0 ? 180f : 0f; return; }
            }
            else if (m.Way.Count == 0 && p.Mood != Mood.Curious && !fast && !busy)
            {
                m.Stay -= dt;
                if (m.Stay <= 0f) Plan(p, m);
            }
            else if (fast && m.Way.Count == 0 && p.Mood == Mood.Hurt) { m.Leaving = true; Station.Path(p.At, Stairs(p.At.y > 0f ? 1 : -1), m.Way); }
            p.Vel = Vector2.Lerp(p.Vel, want, 1f - Mathf.Exp(-7f * dt));
            p.At = Station.Settle(p.At + p.Vel * dt);
            float face = p.Vel.sqrMagnitude > 0.09f ? Geo.YawOf(p.Vel) : p.Mood == Mood.Curious || busy ? Geo.YawOf(m.Spot - p.At) : fast ? p.Yaw : m.Face;
            p.Yaw = Geo.Towards(p.Yaw, face, (fast ? 520f : p.Mood == Mood.Curious || busy ? 300f : 220f) * dt);
        }

        static void Avoid(Person p, Vector2 o, ref Vector2 want)
        {
            var off = o - p.At;
            float d = off.sqrMagnitude;
            if (d > 1.2f || d < 1e-6f || Vector2.Dot(off, want) <= 0f) return;
            float side = off.x * want.y - off.y * want.x; // on their right?
            want += new Vector2(-want.y, want.x) * ((side > 0f ? 0.8f : -0.8f) * (1f - d / 1.2f));
        }

        void Look(Person p, Mind m, float dt)
        {
            float to = p.Yaw;
            bool still = p.Vel.sqrMagnitude < 0.09f;
            if (p.Mood == Mood.Calm || p.Mood == Mood.Phone) p.Mood = m.Phoner && still && !sim.Loud && p.Suspicion == 0 ? Mood.Phone : Mood.Calm;
            if (p.Mood == Mood.Curious || p.Mood == Mood.Telling && still) to = Geo.YawOf(m.Spot - p.At);
            else if (sim.Loud && p.Mood == Mood.Calm) to = Geo.YawOf(new Vector2(sim.TrainSide * 9f - p.At.x, 0f)); // everybody looks at a train
            else if (p.Mood == Mood.Calm)
            {
                // Eyes wander, more so when there's nothing to do.
                m.Glance -= dt;
                if (m.Glance <= 0f && p.Suspicion > 0)
                {
                    // Something is going on: they look all over the place, and back to where it was.
                    m.Glance = Roll(0.5f, 1.5f) / p.Suspicion + 0.2f;
                    m.GlanceTo = luck.NextDouble() < 0.45 ? Mathf.Clamp(Geo.Wrap(Geo.YawOf(m.Spot - p.At) - p.Yaw), -85f, 85f) : Roll(-85f, 85f);
                }
                else if (m.Glance <= 0f) { m.Glance = Roll(1.2f, 4.5f); m.GlanceTo = luck.NextDouble() < 0.4 ? 0f : Roll(-75f, 75f) * (still ? 1f : 0.6f); }
                to = p.Yaw + m.GlanceTo;
            }
            float off = Mathf.Clamp(Geo.Wrap(to - p.Yaw), -85f, 85f);
            p.Gaze = Geo.Towards(p.Gaze, p.Yaw + off, 260f * dt);
        }

        /// <summary>Nobody stands inside anybody else. People make way for the players, mostly.</summary>
        void Shoulder(float dt)
        {
            for (int i = 0; i < All.Length; i++)
            {
                var a = All[i];
                if (a.Away) continue;
                for (int j = i + 1; j < All.Length; j++)
                {
                    var b = All[j];
                    if (b.Away || !Touch(a.At, b.At, Rules.Body * 2f, out var push)) continue;
                    if (!a.Sits) a.At = Station.Settle(a.At - push * (b.Sits ? 1f : 0.5f));
                    if (!b.Sits) b.At = Station.Settle(b.At + push * (a.Sits ? 1f : 0.5f));
                }
                for (int s = 0; s < 2; s++)
                {
                    var me = sim.Seats[s];
                    if (!Touch(me.At, a.At, Rules.Body * 2f, out var push)) continue;
                    if (a.Sits) { me.At = Station.Settle(me.At - push); continue; }
                    a.At = Station.Settle(a.At + push * 0.75f); me.At = Station.Settle(me.At - push * 0.25f);
                    if (me.Hurrying && a.Mood < Mood.Curious) { a.Mood = Mood.Curious; minds[i].Spot = me.At; minds[i].MoodLeft = 1.8f; sim.Bumped(s, i); }
                }
            }
        }

        static bool Touch(Vector2 a, Vector2 b, float apart, out Vector2 push)
        {
            var d = b - a;
            float far = d.magnitude;
            push = Vector2.zero;
            if (far >= apart) return false;
            push = (far > 1e-4f ? d / far : new Vector2(1f, 0f)) * (apart - far);
            return true;
        }

        // ---------------------------------------------------------------- who sees whom

        /// <summary>Works out who has their eyes on each player. Pillars and other people get in the way.</summary>
        public void Watch(int tick)
        {
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i];
                if (p.Away || sim.Loud) { p.Sees = 0; continue; }
                if ((i + tick) % 3 != 0) continue; // everybody twenty times a second
                p.Sees = 0;
                float far = p.Mood == Mood.Phone ? Rules.PhoneFar : Rules.SeeFar + Rules.MoreFar * p.Suspicion, wide = Rules.SeeWide + Rules.MoreWide * p.Suspicion;
                for (int s = 0; s < 2; s++)
                {
                    var at = sim.Seats[s].At;
                    var to = at - p.At;
                    float d = to.sqrMagnitude;
                    if (d > far * far || Mathf.Abs(Geo.Wrap(Geo.YawOf(to) - p.Gaze)) > wide || !Station.Sight(p.At, at)) continue;
                    bool hidden = false;
                    foreach (var o in All)
                    {
                        if (o == p || o.Away || o.Sits) continue;
                        if ((o.At - p.At).sqrMagnitude > d || Geo.Off(o.At, p.At, at, out float along) > 0.2f || along < 0.02f || along > 0.98f) continue;
                        hidden = true;
                        break;
                    }
                    if (!hidden) p.Sees |= 1 << s;
                }
            }
        }
    }
}
