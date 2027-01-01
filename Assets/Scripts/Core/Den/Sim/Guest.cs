using UnityEngine;

namespace Den.Sim
{
    public enum Doing : byte { Away, Entering, Greeting, Free, Walking, Sitting, Seated, Unpacking, Linked, Packing, Rising, Dressing, Arcade, Pool, Snacking, Reading, Closing, Mailing, Wormhole, Fetching, Unboxing, Climbing, Descending, Leaving }

    /// <summary>
    /// One kid in the room. Whoever plays them steps them; other machines only show what they're told. Everything their body
    /// does follows from these few numbers: see Stance.
    /// </summary>
    public sealed class Guest
    {
        public const float Speed = 1.9f, GreetTime = 1.9f, SitTime = 0.85f, SettleTime = 0.3f, UnpackTime = 2.1f, PackTime = 0.72f, RiseTime = 0.55f;
        /// <summary>While they unpack: when the controller comes out from behind them, when the plug leaves their hand and when it's in. While they pack: how long the plug takes to come back, and when the controller is out of sight.</summary>
        public const float Draws = 0.42f, Throws = 1.22f, Lands = 1.76f, Pulls = 0.46f, Stows = 0.54f;
        /// <summary>When the cord begins to sink to the floor, and how long it takes.</summary>
        const float Sinks = 1.5f, SinkTime = 0.75f;
        /// <summary>How long it takes to crouch, and how much slower they are then. And how far a stick has to be pushed before they walk.</summary>
        public const float DuckTime = 0.2f, DuckPace = 0.5f, Pushed = 0.15f;
        /// <summary>How much faster they are at a sprint.</summary>
        public const float SprintPace = 1.6f;
        public const float LeanTime = 0.85f, CloseTime = 0.6f, MailTime = 1.75f, LiftTime = 1.05f, UnboxTime = 3.6f;
        /// <summary>When the envelope is through the slot, when the parcel is off the floor, and when what was in it is on them.</summary>
        public const float MailedAt = 1.2f, LiftedAt = 0.55f, OpenedAt = 1.9f;

        public Doing Now = Doing.Away;
        /// <summary>Seconds in that state.</summary>
        public float Clock;
        public Vector2 At = Floor.Porch;
        /// <summary>Which way they face, in degrees clockwise from the TV's wall.</summary>
        public float Turn = 180f;
        /// <summary>How fast they walk just now, and how far they've ever walked, less what they went backwards: that moves the legs.</summary>
        public float Pace, Steps;
        /// <summary>The seat they're in or on their way to, or -1.</summary>
        public int Seat = -1;
        /// <summary>At the table in the garage: which of the two they are, 0 or 1. See PoolTable.</summary>
        public int Cue;
        /// <summary>How often they've asked for that table to be flipped over, and whether they still hold on to it: see Axle.</summary>
        public int Flips;
        public bool Holds;
        /// <summary>What they do when they get to where they walk.</summary>
        public Use Goal;
        /// <summary>Seconds of cheering (or, below 0, of sulking) left after a match.</summary>
        public float Mood;
        /// <summary>They were the last one to sell somebody out in a handoff. It stays on them until somebody else does.</summary>
        public bool Sold;

        /// <summary>At the table: what their hand is over, and the last move they've made. See GameTable.</summary>
        public int Hover = 3, Put;
        /// <summary>The game they want on the table, and for how many more seconds they say so. See GameTable.Ask.</summary>
        public int Pick;
        public float PickFor;

        /// <summary>What they're getting out of the fridge and eating, and what they've eaten that hasn't been in a match yet. See Kitchen.cs.</summary>
        public Food Snack, Fed;
        /// <summary>They have an envelope with an order in it, and how many parcels are at the door for them. See Savings.</summary>
        public bool Letter;
        public int Parcels;
        /// <summary>That envelope is for the wormhole. Or the parcel in their arms came out of it, rather than off the doorstep. See Wormhole.</summary>
        public bool Worm;

        /// <summary>In the catalogue: the pages it's open at, and what their finger is on: 0 to 5, or 6 for the order form. How long ago they turned a page, and which way: 1 for on, -1 for back. See Point.</summary>
        public int Spread, Finger, Way = 1;
        public float Turned = 99f;
        /// <summary>Where the tip of that finger is: to the right of the fold, above the table, and ahead of their feet.</summary>
        public Vector3 Tip = Spot(0);
        /// <summary>A page is off the paper after this long, and down on the other side after that.</summary>
        public const float Grips = 0.08f, FlipTime = 0.40f;
        const float Held = 0.13f; // how far from the fold they hold it

        /// <summary>What they do with the instant camera, which way they point it (clockwise from the TV's wall, and down), how many pictures they've taken, and how long ago the last one was. See Snap.</summary>
        public Lens Lens;
        public float Yaw, Pitch, Since = 99f;
        public int Shots;

        /// <summary>Their player wants them to crouch, and how far down they are, 0 to 1.</summary>
        public bool Ducks;
        public float Low;
        /// <summary>Their player wants them to sprint: a quicker walk, but not crouched or with the camera in their hand.</summary>
        public bool Sprints;
        /// <summary>The emote they're at, for how many seconds, and how much of it there is to see, 0 to 1: it comes and goes smoothly. See Emotes.</summary>
        public Emote Emote;
        public float Act, Shown;
        Emote next; // once this one is out of the way
        bool ends;

        /// <summary>The match that their machine runs, and against whom: its number, or 0 for none.</summary>
        public int Match, Against = -1;
        /// <summary>Who runs the match they play in or watch: themselves, somebody else, or -1 if they see the room.</summary>
        public int View = -1;
        /// <summary>How that match of theirs stands, and which game it's at.</summary>
        public int Red, Blue, Game = -1;

        public bool Here => Now != Doing.Away;
        /// <summary>On the stairs to the attic, either way, or at the end of them while they wait for the hatch.</summary>
        public bool Climbs => Now == Doing.Climbing || Now == Doing.Descending;
        /// <summary>In the attic, or on their way up there: that's what they get to see.</summary>
        public bool Aloft => Now == Doing.Climbing ? Clock > Ladder.ClimbTime * 0.62f : Now == Doing.Descending ? Clock < Ladder.ClimbTime * 0.38f : Floor.InAttic(At);
        /// <summary>Where they really are: the middle of their feet, on the floor, up in the attic, down in the basement or on the stairs.</summary>
        public Vector3 Feet => Climbs && Clock > 0f ? Ladder.OnStairs(Now == Doing.Climbing ? Clock : Ladder.ClimbTime - Clock) : Floor.InAttic(At) ? Floor.Real(At) : Floor.World(At, Floor.Ground(At.x, At.y, 0.12f));
        public bool Down => Now >= Doing.Sitting && Now <= Doing.Packing;
        public bool Linked => Now == Doing.Linked;
        /// <summary>The TV they sit at, or -1.</summary>
        public int Tv => Down && Seat >= 0 ? Floor.Seats[Seat].Tv : -1;
        /// <summary>Their side of the table with the rack: 0, 1, or -1 if they aren't there.</summary>
        public int Side => Down && Seat >= 0 && Floor.Seats[Seat].Kind == Rest.Stool ? Floor.Seats[Seat].Style : -1;
        /// <summary>On the bench in the nook, to watch whoever plays at the table.</summary>
        public bool Benched => Down && Seat >= 0 && Floor.Seats[Seat].Tv < 0 && Floor.Seats[Seat].Kind != Rest.Stool && !Floor.InGarage(Floor.Seats[Seat].At);
        /// <summary>In the garage, to watch whoever plays pool.</summary>
        public bool Lounges => Down && Seat >= 0 && Floor.InGarage(Floor.Seats[Seat].At);
        /// <summary>Holds the controller where it can be seen.</summary>
        public bool Holding => Now == Doing.Linked || Now == Doing.Unpacking && Clock > Draws || Now == Doing.Packing && Clock < Stows;
        /// <summary>How far the plug has flown on its way to the console, 0 to 1.</summary>
        public float Plug => Now == Doing.Linked ? 1f : Now == Doing.Unpacking ? Mathf.Clamp01((Clock - Throws) / (Lands - Throws)) : Now == Doing.Packing ? Out * (1f - Mathf.Clamp01(Clock / Pulls)) : 0f;
        /// <summary>How far it had got when they began to pack.</summary>
        float Out = 1f;
        /// <summary>How far the cord has sunk to the floor behind it, 0 to 1.</summary>
        public float Slack => Now == Doing.Linked ? Mathf.Clamp01((UnpackTime + Clock - Sinks) / SinkTime) : Now == Doing.Unpacking ? Mathf.Clamp01((Clock - Sinks) / SinkTime) : 0f;
        /// <summary>Has a parcel in their arms, or on the floor in front of them.</summary>
        public bool Boxed => Now == Doing.Fetching && Clock > LiftedAt || Now == Doing.Wormhole && Clock >= Wormhole.Caught || Now == Doing.Unboxing;
        /// <summary>They have a wormhole in the front door, or it's just about to open.</summary>
        public bool Tears => Now == Doing.Wormhole && Clock > 0f && Clock < Wormhole.Shut + 0.2f;
        /// <summary>Stands in the doorway, or is about to.</summary>
        public bool WantsDoor => Now == Doing.Entering || Now == Doing.Leaving || Now == Doing.Greeting && Clock < 0.5f || Now == Doing.Fetching && (Clock < LiftTime || At.y > Floor.Deep - 0.3f);
        /// <summary>Walks about, or can: with a free hand for the envelope.</summary>
        public bool Up => Now == Doing.Greeting || Now == Doing.Free || Now == Doing.Walking;
        /// <summary>How far they've got from standing in front of a seat to sitting in it, 0 to 1.</summary>
        public static float Seated(float clock) => Q.Ease(0.2f, 0.92f, clock / SitTime);

        public void Set(Doing next)
        {
            if (next == Doing.Packing && Now != next) Out = Now == Doing.Unpacking ? Plug : 1f; // it comes back from wherever it is
            Now = next; Clock = 0f; there = false;
            if (next != Doing.Free) Lens = Lens.None; // back on its ledge
        }

        /// <summary>How far onto the stool at the catalogue they are, 0 to 1.</summary>
        public static float Perched(float clock) => Q.Ease(0.08f, 0.95f, clock / LeanTime);

        /// <summary>What they look at in the catalogue. Other pages than before: they turn one, if they have it in front of them.</summary>
        public void Point(int spread, int finger)
        {
            if (spread != Spread && Now == Doing.Reading) { Way = spread > Spread ? 1 : -1; Turned = 0f; }
            Spread = spread; Finger = finger;
        }

        /// <summary>How far a page has gone over that they began to turn that long ago, 0 to 1.</summary>
        public static float Over(float turned) => Q.Ease(Grips, FlipTime, turned);

        /// <summary>Where the finger goes for one of the six things, three down each page, or for the order form: that's next to it, by the pencil.</summary>
        static Vector3 Spot(int finger)
        {
            if (finger >= Catalogue.PerSpread) return new Vector3(0.235f, 0.030f, 0.30f);
            return new Vector3(finger < Catalogue.Rows ? -0.085f : 0.115f, 0.030f, 0.42f - 0.075f * (finger % Catalogue.Rows));
        }

        /// <summary>One frame of their hand in the catalogue, whoever's guest it is.</summary>
        public void Leaf(float dt)
        {
            Turned += dt;
            Vector3 to = Spot(Finger);
            if (Turned < FlipTime)
            {
                float a = Mathf.PI * (Way > 0 ? Over(Turned) : 1f - Over(Turned));
                to = new Vector3(Held * Mathf.Cos(a), 0.030f + Held * Mathf.Sin(a), 0.31f); // along with the page
            }
            Tip = Vector3.Lerp(Tip, to, 1f - Mathf.Exp(-dt * 28f));
        }

        public void Arrive()
        {
            At = Floor.Porch; Turn = 180f; Pace = 0f; Seat = -1; Goal = Use.None; Mood = 0f; Sold = false; Hover = 3; Put = Pick = 0; waited = 0f;
            Still();
            Set(Doing.Entering);
        }

        public void Vanish() { Set(Doing.Away); Seat = -1; Pace = 0f; Mood = 0f; Match = 0; Against = View = -1; Put = Pick = 0; Snack = Fed = Food.None; Still(); }

        /// <summary>Up straight, and no emote.</summary>
        void Still() { Ducks = Sprints = ends = false; Low = Act = Shown = 0f; Emote = next = Emote.None; }

        /// <summary>They stand or walk about with nothing in their hands.</summary>
        public bool Idle => Now == Doing.Free && Lens == Lens.None;

        /// <summary>Does an emote, after the one they're at. Walking off ends it, and so does anything else they do.</summary>
        public void Show(Emote what)
        {
            if (!Idle) return;
            if (Emote == Emote.None) { Emote = what; Act = 0f; ends = false; }
            else { next = what; ends = true; }
        }

        /// <summary>Down or up again, and on with the emote.</summary>
        void Pose(float dt, bool walks)
        {
            if (!Idle) Ducks = false;
            Low = Mathf.MoveTowards(Low, Ducks ? 1f : 0f, dt / DuckTime);
            if (!Idle || walks) next = Emote.None;
            if (Emote == Emote.None) return;
            Act += dt;
            ends |= !Idle || walks || Act > Emotes.Long(Emote) - Emotes.Fade;
            Shown = Mathf.MoveTowards(Shown, ends ? 0f : 1f, dt / Emotes.Fade);
            if (!ends || Shown > 0f) return;
            Emote = next; next = Emote.None; Act = 0f; ends = false;
        }

        /// <summary>Puts them into a seat, with the controller plugged in if it's at a TV: they've just come back from a match.</summary>
        public void Resume(int seat)
        {
            Seat = seat; At = Floor.Seats[seat].At; Turn = Floor.Seats[seat].Turn; Pace = 0f;
            Still();
            Set(Floor.Seats[seat].Plays ? Doing.Linked : Doing.Seated);
        }

        /// <summary>Whatever they could use from where they stand, and which seat if it's one, or which lamp. The nearest wins; a seat has to be free.</summary>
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
            foreach (var s in Floor.Spots)
            {
                if (Floor.Below(s.From) != Floor.Below(At) || Floor.InGarage(s.From) != Floor.InGarage(At) || Floor.InYard(s.From) != Floor.InYard(At) || Floor.InAttic(s.From) != Floor.InAttic(At)) continue; // the walls between those and the house are thin ones
                if (s.What == Use.Attic && s.Nth != (all.Ladder.Open ? 1 : 0) || s.What == Use.Climb && !all.Ladder.Open && Floor.InGarage(At)) continue; // it's either to be opened or to be climbed
                if (s.What == Use.Wardrobe && all.Dressing(this) || s.What == Use.Arcade && all.AtArcade(this) || s.What == Use.Pool && (PoolTable.Free(all, this) < 0 || all.Ladder.Beside(At)) || s.What == Use.Fridge && all.AtFridge(this) || s.What == Use.Catalogue && all.Reading(this) || s.What == Use.Camera && all.Snapping(this)) continue; // there's one mirror, and one player at a time
                float d = s.Far(At) / s.Reach;
                if (d < least) { least = d; best = s.What; seat = s.What == Use.Lights ? (int)s.Lamp : s.What == Use.Trophy ? s.Nth : -1; }
            }
            return best;
        }

        /// <summary>They stand at either end of the stairs to the attic, and those are down: they can be climbed, or folded up from there.</summary>
        public bool Folds(Party all) => all.Ladder.Open && Near(all, out _) == Use.Climb;

        /// <summary>Off to a seat, the wardrobe, the arcade, the pool table, the catalogue or the door.</summary>
        public void Go(Use what, int seat = -1)
        {
            Goal = what;
            waited = 0f;
            patience = Floor.Below(At) || Treehouse.In(At) ? 24f : Floor.InYard(At) || Floor.InAttic(At) || Floor.InGarage(At) || what == Use.Pool || what == Use.Seat && Floor.InGarage(Floor.Seats[seat].At) ? 17f : 9f;
            Seat = what == Use.Seat ? seat : -1;
            if (what == Use.Arcade && !Floor.HasArcade) what = Goal = Use.None;
            Set(what == Use.Mail ? Worm ? Doing.Wormhole : Doing.Mailing : what == Use.Parcel ? Doing.Fetching : Doing.Walking);
        }

        /// <summary>Out of the fridge, through the microwave if it's better hot, and down it goes. Nothing stops them.</summary>
        public void Eat(Food food)
        {
            Goal = Use.None; Seat = -1; Snack = food;
            Set(Doing.Snacking);
        }

        public void StandUp()
        {
            if (Now == Doing.Reading) Set(Doing.Closing);
            else if (Now == Doing.Linked || Now == Doing.Unpacking && Clock > Draws) Set(Doing.Packing);
            else if (Now == Doing.Sitting || Now == Doing.Seated || Now == Doing.Unpacking) Set(Doing.Rising);
        }

        static float Toward(float from, float to, float most)
        {
            float d = Mathf.Repeat(to - from + 180f, 360f) - 180f;
            return Mathf.Repeat(from + Mathf.Clamp(d, -most, most) + 180f, 360f) - 180f;
        }

        public static float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        /// <summary>On to a place that isn't in sight, maybe: round what's in between. True once they're there.</summary>
        bool Head(Vector2 to, float dt, Party all)
        {
            bool aloft = Floor.InAttic(At);
            if (aloft != Floor.InAttic(to)) // the stairs come first
            {
                if (Head(aloft ? Floor.LoftTop : Floor.LoftFoot, dt, all)) Set(aloft ? Doing.Descending : Doing.Climbing);
                return false;
            }
            Vector2 next = Floor.Way(At, to, all.Ladder.Blocks), was = At;
            all.Yard.For(all.Number(this), At, to); all.Cellar.For(all.Number(this), At, to);
            bool there = Walk(next, dt, false, Sprints ? Speed * SprintPace : Speed, next != to) && next == to;
            At = all.Stops(was, At);
            return there;
        }

        /// <summary>One step on the way to a place. on: it's only a corner, and they don't slow down for it. True once they're there.</summary>
        bool Walk(Vector2 to, float dt, bool outdoors, float speed = Speed, bool on = false)
        {
            Vector2 way = Floor.From(At, to) - At;
            float far = way.magnitude;
            if (far < 0.05f) { Pace = Mathf.MoveTowards(Pace, 0f, dt * 12f); return true; }
            Pace = Mathf.MoveTowards(Pace, on ? speed : Mathf.Min(speed, 0.5f + far * 5f), dt * 9f);
            float step = Mathf.Min(far, Pace * dt);
            Vector2 next = Floor.Crossed(At, At + way / far * step);
            if (on || Goal != Use.Seat || far > 0.5f) next = Floor.Clear(next, Floor.Body - 0.04f, outdoors);
            float gone = (Floor.From(At, next) - At).magnitude;
            Steps += gone;
            // Stuck on a corner: slip round it.
            if (gone < step * 0.3f) next = Floor.Clear(At + new Vector2(way.y, -way.x) / far * (step * (way.x * At.y - way.y * At.x > 0f ? 1f : -1f)), Floor.Body - 0.04f, outdoors);
            At = next;
            Turn = Toward(Turn, Facing(way), 600f * dt);
            return false;
        }

        /// <summary>One frame. stick: where their player wants them to go. face: which way that player looks, if it's through their eyes: they walk sideways and backwards then.</summary>
        public void Step(float dt, Vector2 stick, Party all, float? face = null)
        {
            Clock += dt;
            Since += dt;
            Leaf(dt);
            Mood = Mathf.MoveTowards(Mood, 0f, dt);
            Pose(dt, stick.magnitude > Pushed);
            if (Pick != 0 && (PickFor -= dt) <= 0f) Pick = 0;
            switch (Now)
            {
                case Doing.Entering:
                    // Waits for the door, then walks in onto the mat, or next to whoever is still there.
                    if (Clock < 0.75f || At.y > Floor.Deep && all.Door < 0.9f) { Pace = 0f; break; }
                    Goal = Use.None;
                    if (Walk(all.Landing(this), dt, true, 1.5f)) Set(Doing.Greeting);
                    break;
                case Doing.Greeting:
                    Pace = 0f;
                    var other = all.Next(this);
                    float to = other != null ? Facing(other.At - At) : 160f;
                    Turn = Toward(Turn, to, 420f * dt);
                    if (Clock > GreetTime || Clock > 0.7f && stick.sqrMagnitude > 0.1f) Set(Doing.Free);
                    break;
                case Doing.Free:
                    float push = Mathf.Min(1f, stick.magnitude) * (Lens == Lens.None ? Mathf.Lerp(Sprints ? SprintPace : 1f, DuckPace, Low) : Snap.Pace);
                    if (face.HasValue) Turn = Toward(Turn, face.Value, 720f * dt);
                    if (stick.magnitude > Pushed)
                    {
                        if (!face.HasValue) Turn = Toward(Turn, Facing(stick), 720f * dt);
                        bool back = face.HasValue && Mathf.Abs(Mathf.DeltaAngle(face.Value, Facing(stick))) > 100f;
                        Pace = Mathf.MoveTowards(Pace, Speed * push, dt * 11f);
                        Vector2 next = Floor.Clear(Floor.Crossed(At, At + Floor.ToDoor(At, stick / stick.magnitude) * (Pace * dt)));
                        next = all.Stops(At, all.Aside(all.Apart(this, next), dt));
                        Steps += Mathf.Max((Floor.From(At, next) - At).magnitude, Pace * dt * 0.25f) * (back ? -1f : 1f);
                        At = next;
                    }
                    else
                    {
                        Pace = Mathf.MoveTowards(Pace, 0f, dt * 14f);
                        Vector2 next = all.Aside(At, dt);
                        Steps += (next - At).magnitude;
                        At = next;
                    }
                    break;
                case Doing.Walking:
                    if (Clock > 0.3f && stick.sqrMagnitude > 0.25f) { Seat = -1; Goal = Use.None; Set(Doing.Free); } // changed their mind
                    else Going(dt, all);
                    break;
                case Doing.Sitting:
                {
                    Pace = 0f;
                    var s = Floor.Seats[Seat];
                    float k = Seated(Clock);
                    At = k > 0f ? Vector2.Lerp(s.From, s.At, k) : Vector2.Lerp(At, s.From, dt * 14f);
                    Turn = Toward(Turn, s.Turn, 700f * dt);
                    if (Clock > SitTime) { At = s.At; Turn = s.Turn; Set(Doing.Seated); }
                    break;
                }
                case Doing.Seated: if (Clock > SettleTime && all.Port(this) >= 0) Set(Doing.Unpacking); break; // or they watch
                case Doing.Unpacking: if (all.Port(this) < 0) Set(Doing.Seated); else if (Clock > UnpackTime) Set(Doing.Linked); break;
                case Doing.Linked: Pace = 0f; if (all.Port(this) < 0) Set(Doing.Seated); break; // somebody else was quicker
                case Doing.Packing: if (Clock > PackTime) Set(Doing.Rising); break;
                case Doing.Rising:
                {
                    var s = Floor.Seats[Mathf.Clamp(Seat, 0, Floor.Seats.Length - 1)];
                    At = Vector2.Lerp(s.At, s.From, Q.Ease(Clock / RiseTime));
                    if (Clock > RiseTime) { At = s.From; Seat = -1; Set(Doing.Free); }
                    break;
                }
                case Doing.Dressing:
                    Pace = 0f;
                    Turn = Toward(Turn, Floor.Mirrored + Spin, 360f * dt);
                    break;
                case Doing.Arcade:
                    Pace = 0f;
                    At = Vector2.Lerp(At, Floor.ArcadeStand, 1f - Mathf.Exp(-dt * 12f));
                    if (!Floor.HasArcade) { Set(Doing.Free); break; } // it's just been put away
                    Turn = Toward(Turn, Floor.ArcadeFace, 420f * dt);
                    break;
                case Doing.Pool:
                {
                    Vector2 to_ = all.Axle.Stand(all, this, out float turn), off = to_ - At;
                    Steady = off.magnitude < 0.03f && Mathf.Abs(Mathf.DeltaAngle(Turn, turn)) < 12f;
                    if (off.magnitude < 0.30f) // the cue turns, and they go round with it
                    {
                        float most = Mathf.Max(0.5f, off.magnitude * 7f) * dt;
                        Vector2 next = Vector2.MoveTowards(At, to_, most);
                        float far = (next - At).magnitude;
                        Steps += far; Pace = Mathf.MoveTowards(Pace, dt > 0f ? Mathf.Min(Speed, far / dt) : 0f, dt * 9f);
                        At = next;
                        Turn = Toward(Turn, turn, 420f * dt);
                    }
                    else Head(to_, dt, all);
                    break;
                }
                case Doing.Snacking:
                {
                    Vector2 next = Vector2.Lerp(At, Floor.Snacks(Snack, Clock), 1f - Mathf.Exp(-dt * 7f));
                    float far = (next - At).magnitude;
                    Steps += far; Pace = Mathf.MoveTowards(Pace, dt > 0f ? Mathf.Min(Speed, far / dt) : 0f, dt * 9f);
                    At = next;
                    Turn = Toward(Turn, Clock < Kitchen.EatsAt(Snack) ? Floor.CookTurn : Floor.EatTurn, 460f * dt);
                    if (Clock >= Kitchen.EatenAt(Snack)) Fed = Snack;
                    if (Clock > Kitchen.MealTime(Snack)) { Snack = Food.None; Pace = 0f; Set(Doing.Free); }
                    break;
                }
                case Doing.Reading:
                    Pace = 0f;
                    At = Clock < LeanTime ? Vector2.Lerp(At, Floor.OntoStool(Perched(Clock)), Q.Ease(Clock / 0.25f)) : Floor.Reads; // from wherever they stood
                    Turn = Toward(Turn, Floor.ReadTurn, 420f * dt);
                    break;
                case Doing.Closing: // up, and round the stool again
                    Pace = 0f;
                    At = Floor.OntoStool(1f - Q.Ease(Clock / CloseTime));
                    if (Clock > CloseTime) { At = Floor.ReadFrom; Set(Doing.Free); }
                    break;
                case Doing.Mailing: // the clock only runs once they're there
                    if (!there) { ToSlot(stick, dt, all); break; }
                    Pace = 0f;
                    if (Clock > MailTime) Set(Doing.Free);
                    break;
                case Doing.Wormhole: // the same; then back a few steps, and off with what comes out
                    if (!there) { ToSlot(stick, dt, all); break; }
                    if (Clock < Wormhole.Walks)
                    {
                        float back = Mathf.MoveTowards(At.y, Floor.MailStand.y - Wormhole.Back(Clock), 3f * dt) - At.y;
                        At = new Vector2(Mathf.MoveTowards(At.x, Floor.MailStand.x, 0.3f * dt), At.y + back);
                        Steps += back; Pace = dt > 0f ? Mathf.Min(Speed, Mathf.Abs(back) / dt) : 0f;
                        Turn = Toward(Turn, 0f, 420f * dt);
                    }
                    else if (Walk(Floor.UnboxStand, dt, false, 1.5f) || Clock > Wormhole.Walks + 4f) Set(Doing.Unboxing);
                    break;
                case Doing.Fetching: // the same: out onto the doorstep, down for the parcel, and back in with it
                    if (!there)
                    {
                        Clock = 0f;
                        if (At.y < Floor.Deep && Off(stick, dt)) break;
                        if (At.y < Floor.Deep && (all.Door < 0.95f || all.Entering)) { Wait(Floor.LiftStand, all, dt); break; }
                        there = Walk(Floor.LiftStand, dt, true);
                        break;
                    }
                    if (Clock < LiftTime) { Pace = 0f; Turn = Toward(Turn, 0f, 420f * dt); }
                    else if (Walk(Floor.UnboxStand, dt, true, 1.5f) || Clock > 7f) Set(Doing.Unboxing);
                    break;
                case Doing.Unboxing:
                    Pace = 0f;
                    Turn = Toward(Turn, Floor.UnboxTurn, 300f * dt);
                    if (Clock > UnboxTime) Set(Doing.Free);
                    break;
                case Doing.Climbing:
                case Doing.Descending: // the clock only runs once the stairs are down, and nobody else is on them
                {
                    bool up = Now == Doing.Climbing;
                    Pace = 0f;
                    if (Clock <= dt)
                    {
                        Vector2 from = up ? Floor.LoftFoot : Floor.LoftTop;
                        At = Vector2.MoveTowards(At, from, Speed * 0.5f * dt);
                        Turn = Toward(Turn, 270f, 420f * dt);
                        all.Ladder.Push(all.Number(this), true);
                        bool ready = all.Ladder.Ready && !all.OnStairs(this) && (At - from).magnitude < 0.03f && Mathf.Abs(Mathf.DeltaAngle(Turn, 270f)) < 6f;
                        if (!ready) Clock = 0f;
                        if (!ready && Off(stick, dt)) break;
                        if (!ready) break;
                    }
                    waited = 0f;
                    if (Clock >= Ladder.ClimbTime)
                    {
                        At = up ? Floor.LoftTop : Floor.LoftFoot;
                        if (Goal != Use.None) { int seat = Seat; Go(Goal, seat); } else Set(Doing.Free); // on to wherever they were headed
                        break;
                    }
                    Vector3 now = Feet;
                    At = new Vector2(now.x, now.z);
                    Turn = Toward(Turn, up && Clock > Ladder.StepsOff ? 30f : 270f, (up && Clock > Ladder.StepsOff ? 240f : 420f) * dt); // on into the room
                    break;
                }
                case Doing.Leaving:
                    if (At.y < Floor.Deep && (all.Door < 0.95f || all.Entering)) { Pace = 0f; Turn = Toward(Turn, Facing(Floor.Porch - At), 420f * dt); break; } // it opens towards them, and whoever comes in goes first
                    if (Walk(Floor.Porch, dt, true)) Vanish();
                    break;
                default: Pace = 0f; break;
            }
        }

        /// <summary>At the pool table: they've got to where they stand for this shot.</summary>
        public bool Steady;
        /// <summary>How far they've been turned round at the wardrobe.</summary>
        public float Spin;
        float waited;
        /// <summary>They've got to the mail slot, or to the parcel.</summary>
        bool there;

        /// <summary>To the slot in the front door, once that's shut and nobody else has a wormhole in it. The clock stands still until they're there.</summary>
        void ToSlot(Vector2 stick, float dt, Party all)
        {
            Clock = 0f;
            if (Off(stick, dt)) return;
            if (all.Door > 0f || all.Entering || all.Torn) { Wait(Floor.MailStand, all, dt); return; }
            if (!Walk(Floor.MailStand, dt, false)) return;
            Turn = Toward(Turn, 0f, 420f * dt);
            there = Mathf.Abs(Mathf.DeltaAngle(Turn, 0f)) < 4f;
        }

        /// <summary>For the front door, and out of its way.</summary>
        void Wait(Vector2 to, Party all, float dt)
        {
            Vector2 next = all.Aside(At, dt);
            Pace = Mathf.MoveTowards(Pace, next == At ? 0f : 1f, dt * 9f);
            Steps += (next - At).magnitude;
            At = next;
            Turn = Toward(Turn, Facing(to - At), 420f * dt);
        }

        /// <summary>On their way to the mail they can still change their mind.</summary>
        bool Off(Vector2 stick, float dt)
        {
            waited += dt;
            if (waited < 0.3f || stick.sqrMagnitude < 0.25f) return false;
            Goal = Use.None;
            Set(Doing.Free);
            return true;
        }

        /// <summary>The longest way there is takes them five seconds, or ten from the far end of the yard. Whoever is stuck for longer than this just does it.</summary>
        float patience = 9f;

        void Going(float dt, Party all)
        {
            if (Goal == Use.Seat)
            {
                var s = Floor.Seats[Seat];
                if (all.Taken(Seat, this)) { Seat = -1; Set(Doing.Free); return; } // someone was quicker
                if (Head(s.From, dt, all) || Clock > patience) Set(Doing.Sitting);
                return;
            }
            foreach (var p in Floor.Spots)
            {
                if (p.What != Goal || Goal == Use.Climb && Floor.InAttic(p.From) != Floor.InAttic(At)) continue;
                if (Goal == Use.Pool)
                {
                    int side = PoolTable.Free(all, this);
                    if (side < 0) { Set(Doing.Free); return; } // there are two already
                    if (!Head(Floor.PoolSide(At), dt, all) && Clock < patience && new Placed { At = p.At, Half = new Vector2(Floor.PoolHalf, Floor.PoolDeep) }.Off(At) > 0.42f) return;
                    Cue = side; Steady = false;
                    all.Ladder.Push(all.Number(this), false); // it's in the way of the cue
                    Set(Doing.Pool);
                    return;
                }
                if (!Head(p.From, dt, all) && Clock < patience) return;
                if (Goal == Use.Wardrobe) { Spin = 0f; Set(Doing.Dressing); }
                else if (Goal == Use.Arcade) Set(all.AtArcade(this) ? Doing.Free : Doing.Arcade); // or someone was quicker
                else if (Goal == Use.Catalogue) Set(all.Reading(this) ? Doing.Free : Doing.Reading);
                else if (Goal == Use.Door) Set(Doing.Leaving);
                else if (Goal == Use.Climb) { Goal = Use.None; Set(Floor.InAttic(At) ? Doing.Descending : Doing.Climbing); }
                else Set(Doing.Free);
                return;
            }
            Set(Doing.Free);
        }
    }
}
