using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class TakenHud
    {
        static readonly Color Gold = new Color(1f, 0.8f, 0.32f), Red = new Color(1f, 0.28f, 0.2f), Green = new Color(0.4f, 1f, 0.55f), Blue = new Color(0.55f, 0.82f, 1f), Ink = new Color(0.03f, 0.035f, 0.05f, 0.82f);
        static readonly string[] coverNames = { "HAY", "CRATE", "WARDROBE", "BED", "BATHTUB", "FREEZER", "OUTHOUSE", "TRUCK", "KENNEL", "HAYSTACK" };

        /// <summary>Where on a player's part of the screen something is: from 0 to 1, y down. False if it's behind them.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);
        readonly Finder find;

        /// <summary>A line of news for one of the two.</summary>
        sealed class Line { public string What = ""; public Color Color; public float Left; }
        readonly Line farmerNews = new Line(), alienNews = new Line();

        /// <summary>Something the alien heard, or the tracker calling: where, and for how much longer it's shown.</summary>
        struct Mark { public Vector2 At; public float Left, Loud; public bool Sure; }
        readonly Mark[] marks = new Mark[6];
        int nextMark;
        float lastTime, denied, deniedWhich;

        public TakenHud(Finder find) { this.find = find; }

        static void Say(Line line, string what, Color c, float time = 3f) { line.What = what; line.Color = c; line.Left = time; }

        public void React(TakenState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Taken: if (n >= Farm.Roofs.Length + Farm.Hideouts.Length) Say(alienNews, "COW ABOARD  ·  battery +" + Mathf.RoundToInt(Rules.CowGain), Green); break;
                case Happening.Tagged: Say(alienNews, "TRACKER ON  ·  it will call " + Rules.TrackerTimes + " times", Green, 4f); Say(farmerNews, "THEY'VE TAGGED YOU  ·  keep moving", Red, 4f); break;
                case Happening.Spilled: Say(alienNews, "SOMEBODY FELL OUT  ·  tracker on", Green, 4f); Say(farmerNews, "THEY'VE TAGGED YOU  ·  keep moving", Red, 4f); break;
                case Happening.NoRoom: Say(alienNews, "NO ROOM TO LAND HERE", Red, 2f); break;
                case Happening.LowPower: Say(alienNews, "BATTERY LOW  ·  land soon", Red); break;
                case Happening.Landing: Say(farmerNews, "IT'S COMING DOWN", Red); break;
                case Happening.Landed: Say(alienNews, "FIND THEM  ·  drag them back here", Gold, 5f); Say(farmerNews, "IT'S OUT  ·  hide, run, or steal its ship", Gold, 5f); break;
                case Happening.GotGun: Say(farmerNews, "SHOTGUN  ·  " + Rules.Shells + " shells", Gold); break;
                case Happening.Click: Say(farmerNews, s.Gun >= 0 ? "YOU HAVE NO GUN" : "OUT OF SHELLS", Red, 1.5f); break;
                case Happening.NoiseSet: Say(farmerNews, Farm.RacketNames[n] + " ON IN " + Mathf.RoundToInt(Rules.NoiseDelay) + "  ·  get clear", Gold); break;
                case Happening.NoiseOn: Say(alienNews, "THE " + Farm.RacketNames[n] + "  ·  who switched that on?", Gold); Hear(m.At, 1f, true); break;
                case Happening.Free: Say(farmerNews, "LOOSE!  ·  RUN", Green); Say(alienNews, "THEY GOT AWAY", Red); break;
                case Happening.Found: Say(alienNews, "GOT THEM  ·  back to the ship", Green, 4f); farmerNews.Left = 0f; break;
                case Happening.Grabbed: Say(alienNews, "GOT THEM  ·  back to the ship", Green, 4f); farmerNews.Left = 0f; break;
                case Happening.Empty: Say(alienNews, "NOBODY IN THERE", UI.Muted, 1.5f); break;
                case Happening.RayHit: Say(alienNews, "STUNNED THEM", Green, 1.5f); break;
                case Happening.Dazzled: Say(farmerNews, "BLINDED IT", Green, 1.5f); break;
                case Happening.Downed: Say(farmerNews, "IT'S DOWN  ·  GO", Green); break;
                case Happening.Startled: if (n < 0) Say(farmerNews, "SURPRISE", Green, 1.5f); break;
                case Happening.Tracker: Hear(m.At, 1f, true); break;
                case Happening.Heard: Hear(m.At, m.What, false); break;
                case Happening.NotYet: denied = 0.4f; deniedWhich = m.What; break;
            }
        }

        void Hear(Vector2 at, float loud, bool sure) => marks[nextMark++ % marks.Length] = new Mark { At = at, Left = sure ? 3f : 1.4f, Loud = loud, Sure = sure };

        public void Draw(TakenState s, float over)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                farmerNews.Left -= dt; alienNews.Left -= dt; denied -= dt;
                for (int i = 0; i < marks.Length; i++) marks[i].Left -= dt;
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool alien = p == s.Pilot, right = part.Value.x > 0f, mouse = p == 0 || Controls.SoloMachine;
                if (!Ending(s, v, alien))
                {
                    if (!alien) DrawFarmer(s, v, p, right, mouse); else if (s.Flying) DrawPilot(s, v, mouse); else DrawAlien(s, v, p, right, mouse);
                    var news = alien ? alienNews : farmerNews;
                    if (news.Left > 0f) UI.Text(new Rect(v.x, 196f, v.width, 46f), news.What, v.width < 1000f ? 26 : 30, UI.Alpha(news.Color, Mathf.Clamp01(news.Left * 2f)), TextAnchor.MiddleCenter, true, 2);
                }
                Role(v, p, right, alien ? "THE ALIEN" : "THE FARMER", alien ? "Take them to your ship" : "Last until morning, or steal the ship");
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        /// <summary>In the outer top corner, clear of the scoreboard in split screen.</summary>
        static void Role(Rect v, int p, bool right, string what, string job)
        {
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x = right ? v.xMax - 430f : v.x + 30f;
            UI.Text(new Rect(x, 22f, 400f, 44f), what, 30, Make.PlayerColors[p], side, true, 2);
            UI.Text(new Rect(x, 62f, 400f, 34f), job, 22, UI.Muted, side, false, 1);
        }

        static void Dot(Vector2 mid) { UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f)); UI.Circle(mid, 2.6f, new Color(1f, 1f, 1f, 0.75f)); }
        static void Prompt(Vector2 mid, string key, string what) => UI.Text(new Rect(mid.x - 400f, mid.y + 62f, 800f, 40f), UI.Colored(key, Gold) + "  " + what, 26, Color.white, TextAnchor.MiddleCenter, true, 2);
        static void Progress(Vector2 mid, string what, float t, Color c)
        {
            UI.Bar(new Rect(mid.x - 170f, mid.y + 150f, 340f, 24f), t, c);
            UI.Text(new Rect(mid.x - 400f, mid.y + 178f, 800f, 34f), what, 24, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the farmer

        void DrawFarmer(TakenState s, Rect v, int p, bool right, bool mouse)
        {
            var me = s.Farmer;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string use = Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER"), tap = Controls.Say(mouse ? "CLICK" : "ENTER");
            var team = Make.PlayerColors[s.Pilot];
            float near = s.Alien.Out ? Mathf.Clamp01(1.2f - (s.Alien.At - me.At).magnitude / 9f) : 0f;
            if (me.InBeam > 0f) UI.Vignette(v, UI.Alpha(team, 0.7f + 0.25f * UI.Pulse(14f)));
            else if (me.Stun > 0f) UI.Vignette(v, UI.Alpha(team, 0.75f));
            else if (me.Shown > 0f) UI.Vignette(v, new Color(1f, 0.25f, 0.2f, 0.25f * Mathf.Clamp01(me.Shown * 2f)));
            if (near > 0f && !me.Held) UI.Vignette(v, new Color(0.35f, 0f, 0f, 0.4f * near * (0.6f + 0.4f * UI.Pulse(7f))));

            if (me.Held)
            {
                UI.Vignette(v, new Color(0.4f, 0f, 0f, 0.55f));
                float hit = UI.Pulse(20f);
                UI.Text(new Rect(v.x, mid.y - 210f, v.width, 70f), "IT'S GOT YOU", 48, Color.Lerp(Red, Color.white, 0.35f * hit), TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(v.x, mid.y + 84f, v.width, 56f), "HAMMER  " + UI.Colored(tap, Gold), 38 + Mathf.RoundToInt(5f * hit), Color.white, TextAnchor.MiddleCenter, true, 3);
                Progress(mid, me.Grabs > 1 ? "BREAK FREE  ·  its grip is tighter now" : "BREAK FREE", me.Loose, Color.Lerp(Gold, Green, me.Loose));
                float far = (s.Alien.At - s.Ship.At).magnitude;
                UI.Text(new Rect(v.x, 250f, v.width, 40f), "Its ship: " + Mathf.CeilToInt(far) + " m", 26, far < 10f ? Red : Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            else if (me.Hidden >= 0)
            {
                float warm = s.Warm[me.Hidden];
                bool hot = warm >= Rules.WarmShows;
                UI.Text(new Rect(v.x, UI.H - 236f, v.width, 40f), hot ? "TOO WARM  ·  its heat pulse will find you" : "HIDDEN", 28, hot ? Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(6f)) : Green, TextAnchor.MiddleCenter, true, 2);
                UI.Bar(new Rect(mid.x - 170f, UI.H - 192f, 340f, 20f), warm, Color.Lerp(Gold, Red, warm / Rules.WarmShows));
                float mark = mid.x - 170f + 340f * Rules.WarmShows;
                UI.Fill(new Rect(mark - 2f, UI.H - 198f, 4f, 32f), Color.white);
                if (me.In >= 1f) UI.Text(new Rect(v.x, UI.H - 164f, v.width, 36f), UI.Colored(tap, Gold) + "  burst out", 24, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            else
            {
                Dot(mid);
                if (me.InBeam > 0f) UI.Text(new Rect(v.x, mid.y - 200f, v.width, 60f), "GET OUT OF THE LIGHT", 44, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 3);
                else if (s.Flying) UI.Text(new Rect(v.x, 246f, v.width, 36f), Covered(s) ? UI.Colored("UNDER A ROOF", Green) + "  ·  until it takes the roof" : UI.Colored("IN THE OPEN", Red) + "  ·  its heat view shows you, and cows", 22, UI.Alpha(Color.white, 0.85f), TextAnchor.MiddleCenter, true, 2);
                if (me.Doing != Job.None) Progress(mid, me.Doing == Job.Hide ? "HIDING" : me.Doing == Job.Gun ? "TAKING THE SHOTGUN" : me.Doing == Job.Racket ? "SETTING THE " + Farm.RacketNames[me.Which] : "HOT-WIRING  ·  it can hear this", me.Progress, me.Doing == Job.Wire ? Red : Gold);
                else if (s.Reach == Job.Hide) Prompt(mid, use, "hide  ·  " + coverNames[(int)Farm.Hideouts[s.ReachWhich].What].ToLowerInvariant());
                else if (s.Reach == Job.Gun) Prompt(mid, use, "take the shotgun");
                else if (s.Reach == Job.Racket) Prompt(mid, use, "set the " + Farm.RacketNames[s.ReachWhich].ToLowerInvariant() + " to go off");
                else if (s.Reach == Job.Wire) Prompt(mid, use, s.Ship.Wired > 0f ? "go on hot-wiring  ·  " + Mathf.RoundToInt(s.Ship.Wired * 100f) + "%" : "hot-wire the ship  ·  loud");
                if (s.Reach == Job.None && me.Doing == Job.None)
                {
                    if (s.Gun >= 0) Point(p, v, new Vector3(Farm.GunSpots[s.Gun].x, 1.1f, Farm.GunSpots[s.Gun].y), "GUN", me.At, Gold, false);
                    if (!s.Flying) Point(p, v, new Vector3(s.Ship.At.x, 4.4f, s.Ship.At.y), "ITS SHIP", me.At, team, false);
                }
            }

            if (me.Calls > 0) UI.Text(new Rect(v.x, UI.H - 116f, v.width, 34f), "TRACKER ON YOU  ·  " + me.Calls + (me.Calls == 1 ? " call left" : " calls left"), 22, UI.Alpha(Red, 0.65f + 0.35f * UI.Pulse(5f)), TextAnchor.MiddleCenter, true, 2);
            Tools(v, right,
                ("RUN", Controls.Say(mouse ? "SHIFT" : "R SHIFT"), me.Breath, me.Winded ? "WINDED" : "", me.Sprinting),
                ("TORCH", Controls.Say(mouse ? "R CLICK" : "O"), me.Torch, me.Flat ? "FLAT" : "", me.TorchOn),
                ("SHOOT", Controls.Say(mouse ? "R" : "U"), me.Shells > 0 ? 1f : 0f, s.Gun >= 0 ? "NO GUN" : "× " + me.Shells, false),
                ("CROUCH", Controls.Say(mouse ? "C" : "H"), 1f, "", me.Duck > 0.5f && me.Hidden < 0));
        }

        static bool Covered(TakenState s) { int r = Farm.RoofOver(s.Farmer.At); return r >= 0 && !TakenState.Has(s.Ripped, r); }

        // ---------------------------------------------------------------- the pilot

        void DrawPilot(TakenState s, Rect v, bool mouse)
        {
            var it = s.Ship;
            int p = s.Pilot;
            if (it.Heat) UI.Vignette(v, new Color(0.10f, 0f, 0.25f, 0.55f));
            float t = it.Battery / 100f, wide = Mathf.Min(620f, v.width - 80f), y = UI.H - 150f;
            var c = t < 0.2f ? Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(9f)) : t < 0.45f ? Gold : Green;
            if (it.State == ShipPhase.Landing)
            {
                UI.Text(new Rect(v.x, y - 20f, v.width, 50f), "LANDING", 34, Color.white, TextAnchor.MiddleCenter, true, 3);
                return;
            }
            UI.Text(new Rect(v.center.x - wide / 2f, y - 36f, wide, 32f), "BATTERY", 20, UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(v.center.x - wide / 2f, y - 36f, wide, 32f), t <= 0f ? "" : "empty: you have to land", 18, UI.Muted, TextAnchor.MiddleRight, false, 1);
            UI.Bar(new Rect(v.center.x - wide / 2f, y, wide, 26f), t, c);

            // What's under the beam.
            if (find(p, new Vector3(it.At.x, 1.5f, it.At.y), out var at))
            {
                var spot = new Vector2(v.x + at.x * v.width, at.y * UI.H);
                bool onThem = s.Farmer.InBeam > 0f;
                string what = "";
                int g = it.Lifting >= 0 ? it.Lifting : s.Grip;
                if (g >= 0) what = g < Farm.Roofs.Length ? "ROOF" : g < Farm.Roofs.Length + Farm.Hideouts.Length ? coverNames[(int)Farm.Hideouts[g - Farm.Roofs.Length].What] : "COW";
                if (onThem)
                {
                    UI.Text(new Rect(spot.x - 300f, spot.y + 50f, 600f, 44f), s.Farmer.Calls > 0 ? "TAGGED  ·  land and go get them" : "HOLD IT ON THEM", 30, Green, TextAnchor.MiddleCenter, true, 3);
                    if (s.Farmer.Calls == 0) UI.Bar(new Rect(spot.x - 110f, spot.y + 96f, 220f, 18f), s.Farmer.Tag, Green);
                }
                else if (it.Lifting >= 0) { UI.Text(new Rect(spot.x - 200f, spot.y + 52f, 400f, 36f), what, 24, Color.white, TextAnchor.MiddleCenter, true, 2); UI.Bar(new Rect(spot.x - 90f, spot.y + 90f, 180f, 16f), it.Lift, Make.PlayerColors[p]); }
                else if (what != "" && !it.Beam) UI.Text(new Rect(spot.x - 300f, spot.y + 52f, 600f, 36f), UI.Colored(Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER"), Gold) + (what == "ROOF" ? "  tear off the roof" : what == "COW" ? "  take the cow  ·  +battery" : "  take the " + what.ToLowerInvariant()), 24, Color.white, TextAnchor.MiddleCenter, true, 2);
            }

            var keys = new[] { (Controls.Say(mouse ? "CLICK" : "ENTER"), "beam"), (Controls.Say(mouse ? "R CLICK" : "O"), "heat view"), (Controls.Say(mouse ? "SPACE" : "R SHIFT"), "land") };
            float each = Mathf.Min(230f, (v.width - 60f) / keys.Length), from = v.center.x - each * keys.Length / 2f;
            for (int i = 0; i < keys.Length; i++)
                UI.Text(new Rect(from + i * each, UI.H - 62f, each, 40f), UI.Colored(keys[i].Item1, Gold) + "  " + keys[i].Item2, 22, UI.Alpha(Color.white, s.Time < 15f || i == 2 && t < 0.3f ? 1f : 0.6f), TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the alien on foot

        void DrawAlien(TakenState s, Rect v, int p, bool right, bool mouse)
        {
            var it = s.Alien;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            float blind = Mathf.Clamp01(it.Dazzled * 1.5f);
            if (blind > 0f) { UI.Fill(v, new Color(1f, 0.97f, 0.85f, 0.64f * blind)); UI.Text(new Rect(v.x, mid.y + 90f, v.width, 50f), "DAZZLED", 36, new Color(0.25f, 0.2f, 0.1f), TextAnchor.MiddleCenter, true, 0); }
            else if (s.Glare > 0.05f) UI.Vignette(v, new Color(1f, 0.95f, 0.8f, 0.8f * Mathf.Clamp01(s.Glare / Rules.GlareTime)));
            if (it.Down > 0f) { UI.Vignette(v, new Color(0.5f, 0f, 0f, 0.7f)); UI.Text(new Rect(v.x, mid.y + 60f, v.width, 56f), "SHOT  ·  getting up", 38, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(8f)), TextAnchor.MiddleCenter, true, 3); }

            // What it heard: which way, and roughly how far.
            foreach (var m in marks)
            {
                if (m.Left <= 0f) continue;
                float fade = Mathf.Clamp01(m.Left * 1.4f);
                if (m.Sure) { Point(p, v, new Vector3(m.At.x, 1.2f, m.At.y), Mathf.CeilToInt((m.At - it.At).magnitude) + " m", it.At, UI.Alpha(Red, fade), true); continue; }
                var way = m.At - it.At;
                float a = Mathf.DeltaAngle(it.Yaw, TakenSim.Bearing(way)) * Mathf.Deg2Rad, r = 190f;
                var c = UI.Alpha(Blue, fade * (0.35f + 0.6f * m.Loud));
                for (int k = -3; k <= 3; k++) { float b = a + k * 0.055f; UI.Circle(mid + new Vector2(Mathf.Sin(b), -Mathf.Cos(b)) * (r + 7f * Mathf.Cos(k * 0.45f)), (4f - Mathf.Abs(k) * 0.7f) * (0.8f + 0.9f * m.Loud), c); }
            }

            if (it.Carrying)
            {
                float far = Mathf.Max(0f, (s.Ship.At - it.At).magnitude - Rules.ShipReach);
                Point(p, v, new Vector3(s.Ship.At.x, 3f, s.Ship.At.y), "SHIP", it.At, Make.PlayerColors[p], true);
                UI.Text(new Rect(v.x, 246f, v.width, 40f), "Your ship: " + Mathf.CeilToInt(far) + " m", 28, Color.white, TextAnchor.MiddleCenter, true, 2);
                Progress(mid, "THEY'RE WRIGGLING", s.Farmer.Loose, Color.Lerp(Gold, Red, s.Farmer.Loose));
            }
            else if (it.Down <= 0f)
            {
                Dot(mid);
                var to = s.Farmer.At - it.At;
                bool close = s.Farmer.Hidden < 0 && s.Farmer.Safe <= 0f && to.magnitude < Rules.GrabReach && Mathf.Abs(Mathf.DeltaAngle(it.Yaw, TakenSim.Bearing(to))) < 65f;
                if (it.Searching >= 0) Progress(mid, "SEARCHING  ·  " + coverNames[(int)Farm.Hideouts[it.Searching].What], it.Progress, Gold);
                else if (close) Prompt(mid, Controls.Say(mouse ? "CLICK" : "ENTER"), "GRAB THEM");
                else if (s.Searchable >= 0) Prompt(mid, Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER"), "search the " + coverNames[(int)Farm.Hideouts[s.Searchable].What].ToLowerInvariant());
                if (s.Farmer.Doing == Job.Wire || s.Farmer.Doing == Job.None && s.Ship.Wired > 0f && (s.Farmer.At - s.Ship.At).magnitude < Rules.WireReach + 0.5f)
                {
                    UI.Text(new Rect(v.x, 246f, v.width, 46f), "THEY'RE STEALING YOUR SHIP  ·  " + Mathf.RoundToInt(s.Ship.Wired * 100f) + "%", 32, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(12f)), TextAnchor.MiddleCenter, true, 3);
                    Point(p, v, new Vector3(s.Ship.At.x, 3f, s.Ship.At.y), "SHIP", it.At, Red, true);
                }
            }

            bool pulse = denied > 0f && deniedWhich > 0.5f, ray = denied > 0f && !pulse;
            Tools(v, right,
                ("RAY", Controls.Say(mouse ? "CLICK" : "ENTER"), 1f - it.RayWait / Rules.RayWait, ray ? "NOT YET" : "", false),
                ("PULSE", Controls.Say(mouse ? "R CLICK" : "O"), 1f - it.PulseWait / Rules.PulseWait, pulse ? "NOT YET" : "", it.PulseAge * Rules.PulseSpeed < Rules.PulseRange),
                ("LEAP", Controls.Say(mouse ? "SPACE" : "R SHIFT"), 1f - it.LeapWait / Rules.LeapWait, "", it.Leaping > 0f));
            if (s.Farmer.Calls > 0) UI.Text(new Rect(v.x, UI.H - 116f, v.width, 34f), "TRACKER  ·  " + s.Farmer.Calls + (s.Farmer.Calls == 1 ? " call left" : " calls left"), 22, Green, TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- for both

        /// <summary>A name over a place, held at the edge of the view while it's out of sight if it matters enough.</summary>
        void Point(int player, Rect v, Vector3 at, string name, Vector2 from, Color c, bool always)
        {
            bool ahead = find(player, at, out var q);
            float far = (new Vector2(at.x, at.z) - from).magnitude;
            bool seen = ahead && q.x > 0.04f && q.x < 0.96f && q.y > 0.1f && q.y < 0.85f;
            if (!seen && !always) return;
            if (!seen)
            {
                if (!ahead) q = new Vector2(1f - q.x, 0.8f);
                q = new Vector2(Mathf.Clamp(ahead ? q.x : q.x < 0.5f ? 0f : 1f, 0.07f, 0.93f), Mathf.Clamp(q.y, 0.24f, 0.72f));
            }
            var p = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            float a = c.a * (always ? 1f : Mathf.Lerp(0.85f, 0.55f, far / 30f));
            UI.Triangle(new Rect(p.x - 9f, p.y + 9f, 18f, -14f), UI.Alpha(c, a));
            UI.Text(new Rect(p.x - 120f, p.y - 38f, 240f, 30f), always ? name : name + "  " + Mathf.CeilToInt(far) + " m", 20, UI.Alpha(Color.Lerp(c, Color.white, 0.35f), a), TextAnchor.MiddleCenter, true, 2);
        }

        static bool Ending(TakenState s, Rect v, bool alien)
        {
            if (s.Outcome == 0) return false;
            bool good = alien == (s.Outcome == 1);
            string what = s.Outcome == 1 ? (alien ? "SPECIMEN SECURED" : "ABDUCTED") : s.Outcome == 2 ? (alien ? "THAT WAS YOUR SHIP" : "GRAND THEFT SAUCER") : alien ? "DAYLIGHT" : "MORNING";
            string more = s.Outcome == 1 ? (alien ? "Next stop: the lab" : "Nobody will ever believe it") : s.Outcome == 2 ? (alien ? "It's a long walk home" : "It handles like a tractor") : alien ? "Your ship left without you" : "You made it through the night";
            UI.Vignette(v, good ? new Color(0f, 0.10f, 0.08f, 0.55f) : new Color(0.25f, 0f, 0f, 0.7f));
            UI.Text(new Rect(v.x, 180f, v.width, 100f), what, v.width < 1000f ? 54 : 80, good ? Gold : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), more, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            return true;
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1.</summary>
        static void Tools(Rect v, bool right, params (string name, string key, float ready, string note, bool on)[] all)
        {
            const float size = 92f, gap = 12f;
            float x = right ? v.x + 30f : v.xMax - 30f - all.Length * (size + gap) + gap, y = UI.H - 130f;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var r = new Rect(x + i * (size + gap), y, size, size);
                bool can = t.ready >= 0.999f;
                UI.Panel(r, Ink);
                float up = Mathf.Clamp01(t.ready);
                if (up > 0f) UI.Fill(new Rect(r.x + 4f, r.y + 4f + (size - 8f) * (1f - up), size - 8f, (size - 8f) * up), t.on ? new Color(0.35f, 1f, 0.55f, 0.35f) : can ? new Color(1f, 0.8f, 0.32f, 0.22f) : new Color(1f, 1f, 1f, 0.09f));
                UI.Text(new Rect(r.x, r.y + (t.note == "" ? 30f : 14f), size, 34f), t.name, 17, can || t.on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                if (t.note != "") UI.Text(new Rect(r.x, r.y + 48f, size, 28f), t.note, t.note.Length > 4 ? 14 : 24, t.on ? Green : can ? Gold : Red, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x - 20f, r.yMax + 2f, size + 40f, 24f), t.key, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }
    }
}
