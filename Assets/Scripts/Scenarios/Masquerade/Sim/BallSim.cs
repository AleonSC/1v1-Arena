using System.Collections.Generic;
using UnityEngine;

namespace Masked.Sim
{
    /// <summary>Anybody at the ball. Everything in here can be seen by everybody; which of them is a player is in Seat.</summary>
    public sealed class Guest
    {
        public Vector2 At, Vel;
        /// <summary>Degrees, clockwise, 0 = away from the camera.</summary>
        public float Yaw;
        /// <summary>Seconds left of a bow, and the station it's at (-1: none).</summary>
        public float Act;
        public int ActAt = -1;
        /// <summary>Seconds since reaching for the pistol, 0 = it's hidden.</summary>
        public float Gun;
        /// <summary>Who the pistol points at, and who would be hit: somebody may stand in between. -1 = nobody.</summary>
        public int Aim = -1, Mark = -1;
        public bool Down, Leaving, Gone;
        public bool Standing => !Down && !Gone;
    }

    /// <summary>One of the two players: who they are, and how far they've got.</summary>
    public sealed class Seat
    {
        public int Guest;
        public readonly bool[] Done = new bool[Rules.Errands];
        public int Count;
        /// <summary>Seconds until the next errand counts.</summary>
        public float LieLow;
        /// <summary>The errand that is about to chime, or -1.</summary>
        public int Pending = -1;
        public float ChimeIn;
        internal float Held, Holster;
        internal bool Used = true; // this press has done its work: let go first (as after the ready button)
    }

    /// <summary>
    /// The game itself, without anything on screen: thirty guests, two of them players. Do the three errands on the list, or
    /// shoot the other player. Shooting anybody else loses. Everybody is moved by the same rules, or the players would stand out.
    /// </summary>
    public sealed class BallSim
    {
        public readonly Guest[] Guests = new Guest[Rules.Guests];
        public readonly Seat[] Seats = { new Seat(), new Seat() };
        /// <summary>Tonight's errands, as stations.</summary>
        public readonly int[] List = new int[Rules.Errands];
        public readonly List<Moment> Moments = new List<Moment>();

        public float Clock = Rules.Seconds;
        /// <summary>Seconds that everybody still runs.</summary>
        public float Fear;
        public int Chimes, LastChime = -1;
        public Ending End;
        /// <summary>0, 1, or -1 for a draw. Only counts once End is set.</summary>
        public int Winner = -1;
        public int Shots;
        public Vector2 ShotFrom, ShotTo;

        readonly System.Random luck;
        readonly Mingler[] crowd = new Mingler[Rules.Guests];
        float leaveIn;

        public Guest Of(int player) => Guests[Seats[player].Guest];

        public BallSim(int seed)
        {
            luck = new System.Random(seed);

            var stations = new List<int>();
            for (int i = 0; i < Ballroom.Stations.Length; i++) stations.Add(i);
            for (int i = 0; i < List.Length; i++)
            {
                int k = luck.Next(stations.Count);
                List[i] = stations[k];
                stations.RemoveAt(k);
            }
            System.Array.Sort(List);

            for (int i = 0; i < Guests.Length; i++)
            {
                var g = Guests[i] = new Guest { Yaw = luck.Next(8) * 45f };
                float apart = 1.3f;
                for (int tries = 0; ; tries++)
                {
                    g.At = new Vector2(Roll(-11f, 11f), Roll(-6f, 6f));
                    if (tries % 40 == 39) apart *= 0.8f;
                    bool free = Ballroom.Open(g.At);
                    for (int j = 0; j < i && free; j++) free = (Guests[j].At - g.At).sqrMagnitude > apart * apart;
                    if (free) break;
                }
            }

            // The players start well apart, and not within reach of an errand.
            float far = 9f;
            for (int tries = 0; ; tries++)
            {
                if (tries % 60 == 59) far *= 0.9f;
                int a = luck.Next(Guests.Length), b = luck.Next(Guests.Length);
                if (a == b || (Guests[a].At - Guests[b].At).magnitude < far) continue;
                if (tries < 400 && (Listed(Ballroom.StationAt(Guests[a].At)) >= 0 || Listed(Ballroom.StationAt(Guests[b].At)) >= 0)) continue;
                Seats[0].Guest = a; Seats[1].Guest = b;
                break;
            }
            for (int i = 0; i < crowd.Length; i++) crowd[i] = new Mingler(this, Guests[i], luck);
            leaveIn = Rules.FirstLeaves;
        }

        float Roll(float a, float b) => a + (b - a) * (float)luck.NextDouble();

        /// <summary>Where a station is on tonight's list, or -1.</summary>
        public int Listed(int station) => station < 0 ? -1 : System.Array.IndexOf(List, station);

        /// <summary>The nearest guest, other than `me`, with a pistol out. -1: nobody.</summary>
        public int NearestGun(Guest me)
        {
            int found = -1;
            float near = float.MaxValue;
            foreach (var s in Seats)
            {
                var g = Guests[s.Guest];
                if (g == me || g.Gun <= 0f || !g.Standing) continue;
                float d = (g.At - me.At).sqrMagnitude;
                if (d < near) { near = d; found = s.Guest; }
            }
            return found;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Pad a, Pad b, float dt)
        {
            if (End != Ending.None) { Coast(dt); return; }
            Clock = Mathf.Max(0f, Clock - dt);

            int hitA = Hands(0, a, dt), hitB = Hands(1, b, dt); // both, before anybody falls
            bool gun = Of(0).Gun > 0f || Of(1).Gun > 0f;
            Fear = gun ? Rules.Afraid : Mathf.Max(0f, Fear - dt);

            for (int i = 0; i < Guests.Length; i++)
            {
                var g = Guests[i];
                if (!g.Standing) continue;
                int player = i == Seats[0].Guest ? 0 : i == Seats[1].Guest ? 1 : -1;
                Vector2 move;
                if (player >= 0) move = player == 0 ? a.Move : b.Move;
                else
                {
                    if (crowd[i].Idle) crowd[i].Wander();
                    move = crowd[i].Think(dt, out bool bow);
                    if (bow) Bow(g);
                }
                Walk(g, move, dt);
                if (g.Leaving && (g.At - Ballroom.NearestDoor(g.At)).sqrMagnitude < 0.5f) g.Gone = true;
            }
            Shoulder(dt);
            GoHome(dt);

            if (hitA != Nobody || hitB != Nobody) { Judge(hitA, hitB); return; }
            Chime(dt);
            if (End == Ending.None && Clock <= 0f)
            {
                int ahead = Seats[0].Count - Seats[1].Count;
                Finish(Ending.Midnight, ahead > 0 ? 0 : ahead < 0 ? 1 : -1);
                Say(Happening.Midnight, Vector2.zero);
            }
        }

        void Say(Happening kind, Vector2 at) => Moments.Add(new Moment { Kind = kind, At = at });

        void Finish(Ending how, int winner) { End = how; Winner = winner; }

        /// <summary>It's over: whoever was walking comes to a stop.</summary>
        void Coast(float dt)
        {
            foreach (var g in Guests)
            {
                if (!g.Standing) continue;
                g.Vel *= Mathf.Exp(-6f * dt);
                g.At = Ballroom.Settle(g.At + g.Vel * dt);
                g.Act = Mathf.Max(0f, g.Act - dt);
            }
        }

        // ---------------------------------------------------------------- what everybody does

        void Walk(Guest g, Vector2 move, float dt)
        {
            if (g.Act > 0f)
            {
                g.Act = Mathf.Max(0f, g.Act - dt);
                move = Vector2.zero;
                if (g.ActAt >= 0) g.Yaw = Ballroom.TurnTowards(g.Yaw, Ballroom.YawOf(Ballroom.Stations[g.ActAt].At - g.At), Rules.TurnSpeed * dt);
                if (g.Act <= 0f) Bowed(g);
            }
            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = g.Gun > 0f ? Rules.Walk * Rules.AimWalk : Fear > 0f ? Rules.Run : Rules.Walk;
            g.Vel = Vector2.Lerp(g.Vel, move * speed, 1f - Mathf.Exp(-Rules.Quickness * dt));
            g.At = Ballroom.Settle(g.At + g.Vel * dt);
            if (g.Gun <= 0f && move.sqrMagnitude > 0.01f) g.Yaw = Ballroom.TurnTowards(g.Yaw, Ballroom.YawOf(move), Rules.TurnSpeed * dt);
        }

        /// <summary>Nobody walks through anybody.</summary>
        void Shoulder(float dt)
        {
            const float least = Rules.Body * 2f;
            for (int i = 0; i < Guests.Length; i++)
                for (int j = i + 1; j < Guests.Length; j++)
                {
                    Guest a = Guests[i], b = Guests[j];
                    if (!a.Standing || !b.Standing) continue;
                    var off = b.At - a.At;
                    float d = off.magnitude;
                    if (d >= least) continue;
                    var push = (d > 0.001f ? off / d : Ballroom.Heading(i * 37f)) * Mathf.Min((least - d) * 0.5f, Rules.Elbows * dt);
                    a.At = Ballroom.Settle(a.At - push);
                    b.At = Ballroom.Settle(b.At + push);
                }
        }

        void Bow(Guest g)
        {
            if (g.Act > 0f || g.Gun > 0f || Fear > 0f) return;
            g.Act = Rules.ActTime;
            g.ActAt = Ballroom.StationAt(g.At);
        }

        /// <summary>Somebody finished a bow. If it was a player's errand, the chime is on its way.</summary>
        void Bowed(Guest g)
        {
            foreach (var s in Seats)
            {
                if (Guests[s.Guest] != g) continue;
                int errand = Listed(g.ActAt);
                if (errand < 0 || s.Done[errand] || s.Pending >= 0 || s.LieLow > 0f) continue;
                s.Pending = errand;
                s.ChimeIn = Roll(Rules.ChimeSoon, Rules.ChimeLate);
            }
        }

        void Chime(float dt)
        {
            bool[] through = { false, false };
            for (int p = 0; p < 2; p++)
            {
                var s = Seats[p];
                s.LieLow = Mathf.Max(0f, s.LieLow - dt);
                if (s.Pending < 0 || (s.ChimeIn -= dt) > 0f) continue;
                s.Done[s.Pending] = true;
                s.Count++;
                s.LieLow = Rules.LieLow;
                LastChime = List[s.Pending];
                Chimes++;
                s.Pending = -1;
                Say(Happening.Chime, Ballroom.Stations[LastChime].At);
                through[p] = s.Count >= Rules.Errands;
            }
            if (through[0] || through[1]) Finish(Ending.Errands, through[0] && through[1] ? -1 : through[0] ? 0 : 1);
        }

        /// <summary>One guest after another remembers what time it is. Never a player.</summary>
        void GoHome(float dt)
        {
            leaveIn -= dt;
            if (leaveIn > 0f) return;
            const int leaving = Rules.Guests - Rules.StayToTheEnd;
            leaveIn += (Rules.Seconds - Rules.FirstLeaves - Rules.LastLeaves) / (leaving - 1);
            int gone = 0;
            foreach (var g in Guests) if (g.Leaving) gone++;
            if (gone >= leaving) return;
            for (int tries = 0; tries < 200; tries++)
            {
                int i = luck.Next(Guests.Length);
                if (Guests[i].Leaving || i == Seats[0].Guest || i == Seats[1].Guest) continue;
                Guests[i].Leaving = true;
                return;
            }
        }

        // ---------------------------------------------------------------- the button

        const int Nobody = -1;

        /// <summary>Tap: bow. Hold: draw, and let go to shoot. Returns who was shot, or Nobody.</summary>
        int Hands(int player, Pad pad, float dt)
        {
            var s = Seats[player];
            var g = Guests[s.Guest];
            s.Holster = Mathf.Max(0f, s.Holster - dt);
            if (pad.Action)
            {
                s.Held += dt;
                if (g.Gun > 0f)
                {
                    g.Gun += dt;
                    Point(g, pad.Move, dt);
                    if (g.Gun >= Rules.DrawTime + Rules.AimTime) PutAway(s, g); // the arm gets tired
                }
                else if (!s.Used && s.Held >= Rules.HoldTime && s.Holster <= 0f && g.Act <= 0f) Draw(g);
                return Nobody;
            }

            int hit = Nobody;
            if (g.Gun > 0f)
            {
                Point(g, pad.Move, dt);
                if (g.Gun >= Rules.DrawTime && g.Mark >= 0)
                {
                    hit = g.Mark;
                    Shots++;
                    ShotFrom = g.At; ShotTo = Guests[hit].At;
                    Say(Happening.Shot, g.At);
                }
                else PutAway(s, g);
            }
            else if (s.Held > 0f && s.Held < Rules.HoldTime && !s.Used) Bow(g);
            s.Held = 0f;
            s.Used = false;
            return hit;
        }

        void Draw(Guest g)
        {
            g.Gun = 1e-4f;
            g.Aim = Pick(g, Ballroom.Heading(g.Yaw), Rules.FirstCone, -1);
            bool startled = Fear <= 0f;
            foreach (var other in Guests) other.Act = 0f; // whatever anybody was up to, they've stopped
            Say(Happening.GunOut, g.At);
            if (startled) Say(Happening.Startle, g.At);
        }

        void PutAway(Seat s, Guest g)
        {
            g.Gun = 0f; g.Aim = g.Mark = -1;
            s.Used = true;
            s.Holster = Rules.HolsterTime;
            Say(Happening.GunAway, g.At);
        }

        /// <summary>The pistol follows whoever it points at. Pressing a direction points it at somebody over there.</summary>
        void Point(Guest g, Vector2 move, float dt)
        {
            if (move.sqrMagnitude > 0.01f) g.Aim = Pick(g, move.normalized, Rules.AimCone, g.Aim);
            if (g.Aim >= 0 && (!Guests[g.Aim].Standing || (Guests[g.Aim].At - g.At).magnitude > Rules.Range)) g.Aim = -1;
            float yaw = g.Aim >= 0 ? Ballroom.YawOf(Guests[g.Aim].At - g.At) : move.sqrMagnitude > 0.01f ? Ballroom.YawOf(move) : g.Yaw;
            g.Yaw = Ballroom.TurnTowards(g.Yaw, yaw, Rules.AimTurn * dt);
            g.Mark = g.Aim < 0 || Mathf.Abs(Ballroom.Turn(g.Yaw, yaw)) > 12f ? -1 : FirstInLine(g, g.Aim);
        }

        int Pick(Guest g, Vector2 dir, float cone, int now)
        {
            int best = -1;
            float least = float.MaxValue, facing = Ballroom.YawOf(dir);
            for (int i = 0; i < Guests.Length; i++)
            {
                var o = Guests[i];
                if (o == g || !o.Standing) continue;
                var off = o.At - g.At;
                float far = off.magnitude, wide = Mathf.Abs(Ballroom.Turn(facing, Ballroom.YawOf(off)));
                if (far > Rules.Range || wide > cone) continue;
                float score = wide / 45f + far / Rules.Range - (i == now ? 0.4f : 0f); // it doesn't jump about
                if (score < least) { least = score; best = i; }
            }
            return best;
        }

        int FirstInLine(Guest g, int target)
        {
            var line = Guests[target].At - g.At;
            float far = line.magnitude, near = far;
            var dir = line / Mathf.Max(far, 0.001f);
            int first = target;
            for (int i = 0; i < Guests.Length; i++)
            {
                var o = Guests[i];
                if (o == g || i == target || !o.Standing) continue;
                var off = o.At - g.At;
                float along = Vector2.Dot(off, dir), aside = Mathf.Abs(off.x * dir.y - off.y * dir.x);
                if (along > 0.1f && along < near && aside < Rules.Body * 0.75f) { near = along; first = i; }
            }
            return first;
        }

        void Judge(int hitA, int hitB)
        {
            bool a = hitA == Seats[1].Guest, b = hitB == Seats[0].Guest;
            if (hitA != Nobody) Guests[hitA].Down = true;
            if (hitB != Nobody) Guests[hitB].Down = true;
            if (a || b) Finish(Ending.Caught, a && b ? -1 : a ? 0 : 1);
            else Finish(Ending.WrongGuest, hitA != Nobody && hitB != Nobody ? -1 : hitA != Nobody ? 1 : 0);
        }
    }
}
