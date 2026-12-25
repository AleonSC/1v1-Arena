using UnityEngine;

namespace Den.Sim
{
    public enum Doing : byte { Away, Entering, Greeting, Free, Walking, Sitting, Seated, Unpacking, Linked, Packing, Rising, Dressing, Leaving }

    /// <summary>
    /// One kid in the room. Whoever plays them steps them; other machines only show what they're told. Everything their body
    /// does follows from these few numbers: see Stance.
    /// </summary>
    public sealed class Guest
    {
        public const float Speed = 1.9f, GreetTime = 1.9f, SitTime = 0.75f, SettleTime = 0.3f, UnpackTime = 2.1f, PackTime = 0.5f, RiseTime = 0.55f;

        public Doing Now = Doing.Away;
        /// <summary>Seconds in that state.</summary>
        public float Clock;
        public Vector2 At = Floor.Porch;
        /// <summary>Which way they face, in degrees clockwise from the TV's wall.</summary>
        public float Turn = 180f;
        /// <summary>How fast they walk just now, and how far they've ever walked: that moves the legs.</summary>
        public float Pace, Steps;
        /// <summary>The seat they're in or on their way to, or -1.</summary>
        public int Seat = -1;
        /// <summary>What they do when they get to where they walk.</summary>
        public Use Goal;
        /// <summary>Seconds of cheering (or, below 0, of sulking) left after a match.</summary>
        public float Mood;

        public bool Here => Now != Doing.Away;
        public bool Down => Now >= Doing.Sitting && Now <= Doing.Packing;
        public bool Linked => Now == Doing.Linked;
        /// <summary>Holds the controller where it can be seen.</summary>
        public bool Holding => Now == Doing.Linked || Now == Doing.Unpacking && Clock > 0.55f || Now == Doing.Packing && Clock < 0.35f;
        /// <summary>How far the plug has flown on its way to the console, 0 to 1.</summary>
        public float Plug => Now == Doing.Linked ? 1f : Now == Doing.Unpacking ? Mathf.Clamp01((Clock - 1.15f) / 0.6f) : Now == Doing.Packing ? 1f - Mathf.Clamp01(Clock / 0.3f) : 0f;
        /// <summary>Stands in the doorway, or is about to.</summary>
        public bool WantsDoor => Now == Doing.Entering || Now == Doing.Leaving && (At - Floor.Mat).sqrMagnitude < 5f || Now == Doing.Greeting && Clock < 0.5f;

        public void Set(Doing next) { Now = next; Clock = 0f; }

        public void Arrive()
        {
            At = Floor.Porch; Turn = 180f; Pace = 0f; Seat = -1; Goal = Use.None; Mood = 0f;
            Set(Doing.Entering);
        }

        public void Vanish() { Set(Doing.Away); Seat = -1; Pace = 0f; Mood = 0f; }

        /// <summary>Puts them into a seat with the controller plugged in: they've just come back from a match.</summary>
        public void Resume(int seat)
        {
            Seat = seat; At = Floor.Seats[seat].At; Turn = Floor.Seats[seat].Turn; Pace = 0f;
            Set(Doing.Linked);
        }

        /// <summary>Whatever they could use from where they stand, and which seat if it's one. The nearest wins; a seat has to be free.</summary>
        public Use Near(Party all, out int seat)
        {
            seat = -1;
            if (Now != Doing.Free) return Use.None;
            var best = Use.None;
            float least = 1f;
            for (int i = 0; i < Floor.Seats.Length; i++)
            {
                if (all.Taken(i, this)) continue;
                var s = Floor.Seats[i];
                float d = Mathf.Min((At - s.At).magnitude, (At - s.From).magnitude) / 0.62f;
                if (d < least) { least = d; best = Use.Seat; seat = i; }
            }
            var other = all.Other(this);
            foreach (var s in Floor.Spots)
            {
                if (s.What == Use.Wardrobe && other.Here && (other.Now == Doing.Dressing || other.Now == Doing.Walking && other.Goal == Use.Wardrobe)) continue; // there's one mirror
                float d = Mathf.Min((At - s.At).magnitude, (At - s.From).magnitude) / s.Reach;
                if (d < least) { least = d; best = s.What; seat = -1; }
            }
            return best;
        }

        /// <summary>Off to a seat, the wardrobe or the door.</summary>
        public void Go(Use what, int seat = -1)
        {
            Goal = what;
            Seat = what == Use.Seat ? seat : -1;
            Set(Doing.Walking);
        }

        public void StandUp()
        {
            if (Now == Doing.Linked || Now == Doing.Unpacking && Clock > 0.55f) Set(Doing.Packing);
            else if (Now == Doing.Sitting || Now == Doing.Seated || Now == Doing.Unpacking) Set(Doing.Rising);
        }

        static float Toward(float from, float to, float most)
        {
            float d = Mathf.Repeat(to - from + 180f, 360f) - 180f;
            return Mathf.Repeat(from + Mathf.Clamp(d, -most, most) + 180f, 360f) - 180f;
        }

        public static float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        /// <summary>One step on the way to a place. True once they're there.</summary>
        bool Walk(Vector2 to, float dt, bool outdoors, float speed = Speed)
        {
            Vector2 way = to - At;
            float far = way.magnitude;
            if (far < 0.05f) { Pace = Mathf.MoveTowards(Pace, 0f, dt * 12f); return true; }
            Pace = Mathf.MoveTowards(Pace, Mathf.Min(speed, 0.5f + far * 5f), dt * 9f);
            float step = Mathf.Min(far, Pace * dt);
            Vector2 next = At + way / far * step;
            if (Goal != Use.Seat || far > 0.5f) next = Floor.Clear(next, Floor.Body - 0.04f, outdoors);
            Steps += (next - At).magnitude;
            // Stuck on a corner: slip round it.
            if ((next - At).magnitude < step * 0.3f) next = Floor.Clear(At + new Vector2(way.y, -way.x) / far * (step * (way.x * At.y - way.y * At.x > 0f ? 1f : -1f)), Floor.Body - 0.04f, outdoors);
            At = next;
            Turn = Toward(Turn, Facing(way), 600f * dt);
            return false;
        }

        /// <summary>One frame. stick: where their player wants them to go.</summary>
        public void Step(float dt, Vector2 stick, Party all)
        {
            Clock += dt;
            Mood = Mathf.MoveTowards(Mood, 0f, dt);
            switch (Now)
            {
                case Doing.Entering:
                    // Waits for the door, then walks in onto the mat.
                    if (Clock < 0.75f) { Pace = 0f; break; }
                    Goal = Use.None;
                    if (Walk(Floor.Mat, dt, true, 1.5f)) Set(Doing.Greeting);
                    break;
                case Doing.Greeting:
                    Pace = 0f;
                    var other = all.Other(this);
                    float to = other != null && other.Here ? Facing(other.At - At) : 160f;
                    Turn = Toward(Turn, to, 420f * dt);
                    if (Clock > GreetTime || Clock > 0.7f && stick.sqrMagnitude > 0.1f) Set(Doing.Free);
                    break;
                case Doing.Free:
                    float push = Mathf.Min(1f, stick.magnitude);
                    if (push > 0.15f)
                    {
                        Turn = Toward(Turn, Facing(stick), 720f * dt);
                        Pace = Mathf.MoveTowards(Pace, Speed * push, dt * 11f);
                        Vector2 next = Floor.Clear(At + stick / stick.magnitude * (Pace * dt));
                        next = all.Apart(this, next);
                        Steps += Mathf.Max((next - At).magnitude, Pace * dt * 0.25f);
                        At = next;
                    }
                    else Pace = Mathf.MoveTowards(Pace, 0f, dt * 14f);
                    break;
                case Doing.Walking:
                    if (Clock > 0.3f && stick.sqrMagnitude > 0.25f) { Seat = -1; Set(Doing.Free); } // changed their mind
                    else Going(dt, all);
                    break;
                case Doing.Sitting:
                {
                    Pace = 0f;
                    var s = Floor.Seats[Seat];
                    float k = Mathf.Clamp01(Clock / (SitTime * 0.8f));
                    At = Vector2.Lerp(At, s.At, k * k);
                    Turn = Toward(Turn, s.Turn, 700f * dt);
                    if (Clock > SitTime) { At = s.At; Turn = s.Turn; Set(Doing.Seated); }
                    break;
                }
                case Doing.Seated: if (Clock > SettleTime) Set(Doing.Unpacking); break;
                case Doing.Unpacking: if (Clock > UnpackTime) Set(Doing.Linked); break;
                case Doing.Packing: if (Clock > PackTime) Set(Doing.Rising); break;
                case Doing.Rising:
                {
                    var s = Floor.Seats[Mathf.Clamp(Seat, 0, Floor.Seats.Length - 1)];
                    At = Vector2.Lerp(s.At, s.From, Mathf.SmoothStep(0f, 1f, Clock / RiseTime));
                    if (Clock > RiseTime) { At = s.From; Seat = -1; Set(Doing.Free); }
                    break;
                }
                case Doing.Dressing:
                    Pace = 0f;
                    Turn = Toward(Turn, Floor.Mirrored + Spin, 360f * dt);
                    break;
                case Doing.Leaving:
                    if (Walk(Floor.Porch, dt, true)) Vanish();
                    break;
                default: Pace = 0f; break;
            }
        }

        /// <summary>How far they've been turned round at the wardrobe.</summary>
        public float Spin;

        void Going(float dt, Party all)
        {
            if (Goal == Use.Seat)
            {
                var s = Floor.Seats[Seat];
                if (all.Taken(Seat, this)) { Seat = -1; Set(Doing.Free); return; } // someone was quicker
                // Round the rug's middle rather than through whoever sits there.
                Vector2 to = s.From;
                if (Walk(Way(to), dt, false) && (At - to).magnitude < 0.12f || Clock > 5f) Set(Doing.Sitting);
                return;
            }
            foreach (var p in Floor.Spots)
            {
                if (p.What != Goal) continue;
                if (!(Walk(Way(p.From), dt, false) && (At - p.From).magnitude < 0.12f) && Clock < 5f) return;
                if (Goal == Use.Wardrobe) { Spin = 0f; Set(Doing.Dressing); }
                else if (Goal == Use.Door) Set(Doing.Leaving);
                else Set(Doing.Free);
                return;
            }
            Set(Doing.Free);
        }

        /// <summary>From one side of the room to the other there's one way that nothing ever stands in: along behind the rug or in front of the TV.</summary>
        Vector2 Way(Vector2 to)
        {
            Vector2 straight = to - At;
            float far = straight.magnitude;
            for (float d = 0.15f; d < far - 0.1f; d += 0.15f)
                if (Floor.Blocked(At + straight / far * d, Floor.Body - 0.08f))
                {
                    Vector2 hub = to.y < 0.25f ? new Vector2(-1.35f, -0.4f) : new Vector2(-1.3f, 0.95f);
                    if (At.x > 0.4f && to.x > 0.4f) hub = new Vector2(1.72f, 1.0f);
                    return (At - hub).magnitude > 0.3f ? hub : to;
                }
            return to;
        }
    }

    /// <summary>Everyone in the room: two at most. Player 1 is Guests[0].</summary>
    public sealed class Party
    {
        public readonly Guest[] Guests = { new Guest(), new Guest() };
        /// <summary>How far the front door is open, 0 to 1.</summary>
        public float Door;

        public Guest Other(Guest g) => Guests[0] == g ? Guests[1] : Guests[0];
        public int Count => (Guests[0].Here ? 1 : 0) + (Guests[1].Here ? 1 : 0);

        /// <summary>Everyone who's in the room sits with a controller plugged in.</summary>
        public bool AllLinked
        {
            get
            {
                bool any = false;
                foreach (var g in Guests)
                {
                    if (!g.Here) continue;
                    if (!g.Linked) return false;
                    any = true;
                }
                return any;
            }
        }

        public bool Taken(int seat, Guest forWhom)
        {
            foreach (var g in Guests) if (g != forWhom && g.Here && g.Seat == seat) return true;
            return false;
        }

        /// <summary>The free seat a guest who can't decide takes: one near the other player.</summary>
        public int Pick(Guest forWhom)
        {
            var other = Other(forWhom);
            int best = -1;
            float least = 1e9f;
            for (int i = 0; i < Floor.Seats.Length; i++)
            {
                if (Taken(i, forWhom)) continue;
                float d = other.Seat >= 0 ? (Floor.Seats[other.Seat].At - Floor.Seats[i].At).magnitude : (Floor.Seats[i].At - new Vector2(0.75f, 0.4f)).magnitude;
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>Guests don't walk through each other.</summary>
        public Vector2 Apart(Guest g, Vector2 p)
        {
            var o = Other(g);
            if (!o.Here || o.Now == Doing.Entering || o.Now == Doing.Leaving) return p;
            Vector2 off = p - o.At;
            float far = off.magnitude, need = Floor.Body * 1.9f;
            return far < need && far > 1e-3f ? Floor.Clear(o.At + off / far * need) : p;
        }

        public void StepDoor(float dt)
        {
            bool open = Guests[0].WantsDoor || Guests[1].WantsDoor;
            Door = Mathf.MoveTowards(Door, open ? 1f : 0f, dt / (open ? 0.55f : 0.8f));
        }

        /// <summary>What a computer-controlled guest does by themselves: in, hello, find a seat, plug in.</summary>
        public void Lead(Guest g)
        {
            if (g.Now == Doing.Free && g.Clock > 0.2f)
            {
                int seat = Pick(g);
                if (seat >= 0) g.Go(Use.Seat, seat);
            }
        }
    }
}
