using System.Collections.Generic;
using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>What each of the two sees over their own view: a comic's captions, and its noises in large letters. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class TakenHud
    {
        /// <summary>What captions are printed on: news, good and bad, and what's only said.</summary>
        static readonly Color Gold = new Color(1f, 0.93f, 0.25f), Red = new Color(1f, 0.34f, 0.26f), Green = new Color(0.55f, 0.93f, 0.42f), Blue = new Color(0.62f, 0.86f, 1f), White = new Color(1f, 0.985f, 0.94f), Grey = new Color(0.80f, 0.79f, 0.76f), Ink = new Color(0.09f, 0.078f, 0.11f);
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
        float lastTime, denied, deniedWhich, hum;

        /// <summary>A noise as a comic has it, where it was made: in letters that grow. Reach: how near somebody has to be to see it.</summary>
        sealed class Noise { public string What; public Vector3 At; public Color Color; public float Age, Life, Reach, Turn, Size; public int Only = -1; }
        readonly List<Noise> noises = new List<Noise>();
        readonly List<Rect> lettered = new List<Rect>(); // where there are some already, in this view

        public TakenHud(Finder find) { this.find = find; }

        static void Say(Line line, string what, Color c, float time = 3f) { line.What = what; line.Color = c; line.Left = time; }

        /// <summary>only: whose eyes it's for, or -1.</summary>
        void Loud(string what, Vector2 at, float high, Color c, float size, float reach, int only = -1, float life = 0.9f)
        {
            if (noises.Count > 7) noises.RemoveAt(0);
            noises.Add(new Noise { What = what, At = new Vector3(at.x, high, at.y), Color = c, Size = size, Reach = reach, Only = only, Life = life, Turn = (noises.Count % 2 == 0 ? -1f : 1f) * (5f + 4f * Mathf.Repeat(at.x * 3.7f + at.y, 1f)) });
        }

        void Sound(TakenState s, Moment m, int n)
        {
            int alien = s.Pilot, farmer = 1 - alien;
            var own = TakenLook.Hue(Make.PlayerColors[alien]);
            switch (m.Kind)
            {
                case Happening.Ripped: Loud("KRRRAKK!", m.At, 5.5f, Gold, 120f, 60f, -1, 1.2f); break;
                case Happening.Taken: if (n >= Farm.Roofs.Length + Farm.Hideouts.Length) Loud("MOOOOO!", m.At, 5f, White, 96f, 50f, -1, 1.2f); else Loud("SHHLOOP!", m.At, 4f, Blue, 92f, 50f); break;
                case Happening.Tagged: Loud("BLIP!", m.At, 2.6f, Red, 80f, 40f); break;
                case Happening.Landed: Loud("WHUMMMP!", m.At, 3.5f, Gold, 130f, 60f, -1, 1.2f); break;
                case Happening.Shot: { float a = s.Farmer.Yaw * Mathf.Deg2Rad; Loud("BLAMM!", m.At + 2.6f * new Vector2(Mathf.Sin(a), Mathf.Cos(a)), 3.3f, Red, 150f, 45f); } break;
                case Happening.Click: Loud("click", m.At, 1.5f, White, 44f, 4f, farmer, 0.5f); break;
                case Happening.NoiseOn: Loud(noiseWords[n], m.At, 2.6f, Gold, 96f, 60f, -1, 1.6f); break;
                case Happening.Wiring: Loud("BZZZT!", m.At, 3.4f, Gold, 84f, 30f, -1, 0.6f); break;
                case Happening.Free: Loud("POW!", m.At, 2f, Gold, 130f, 20f); break;
                case Happening.Leap: Loud("FWOOSH!", m.At, 2.4f, White, 80f, 16f, farmer, 0.6f); break;
                case Happening.Stumble: Loud("THUD!", m.At, 1.4f, White, 80f, 18f); break;
                case Happening.Ray: Loud("ZZZAAP!", m.At, 2.4f, own, 110f, 40f, -1, 0.7f); break;
                case Happening.RayHit: Loud("KRAKKK!", m.At, 2.2f, Gold, 120f, 40f); break;
                case Happening.Pulse: Loud("WOOMMMM!", m.At, 1.2f, own, 90f, 30f, farmer); break;
                case Happening.Searching: Loud("RUSTLE!", m.At, 1.9f, White, 64f, 6f, -1, 0.6f); break;
                case Happening.Downed: Loud("WHAMM!", m.At, 2.2f, Red, 140f, 40f); break;
                case Happening.Startled: if (n < 0) Loud("YAAAH!", m.At, 2.2f, Gold, 130f, 16f); break;
                case Happening.Tracker: Loud("BEEP! BEEP!", m.At, 2.4f, Red, 60f, 12f, farmer); break;
            }
        }
        static readonly string[] noiseWords = { "LA-LA-LAAA!", "CHUGGA-CHUGGA!", "KRRSSHHH!" };

        public void React(TakenState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            Sound(s, m, n);
            switch (m.Kind)
            {
                case Happening.Taken: if (n >= Farm.Roofs.Length + Farm.Hideouts.Length) Say(alienNews, "COW ABOARD: battery +" + Mathf.RoundToInt(Rules.CowGain), Green); break;
                case Happening.Tagged: Say(alienNews, "TRACKER ON: it will call " + Rules.TrackerTimes + " times", Green, 4f); Say(farmerNews, "THEY'VE TAGGED YOU: keep moving", Red, 4f); break;
                case Happening.Spilled: Say(alienNews, "SOMEBODY FELL OUT: tracker on", Green, 4f); Say(farmerNews, "THEY'VE TAGGED YOU: keep moving", Red, 4f); break;
                case Happening.NoRoom: Say(alienNews, "NO ROOM TO LAND HERE", Red, 2f); break;
                case Happening.LowPower: Say(alienNews, "BATTERY LOW: land soon", Red); break;
                case Happening.Landing: Say(farmerNews, "It's coming down!", Red); break;
                case Happening.Landed: Say(alienNews, "FIND THEM: drag them back here", Gold, 5f); Say(farmerNews, "IT'S OUT: hide, run, or steal its ship", Gold, 5f); break;
                case Happening.GotGun: Say(farmerNews, "SHOTGUN: " + Rules.Shells + " shells", Gold); break;
                case Happening.Click: Say(farmerNews, s.Gun >= 0 ? "You have no gun" : "Out of shells!", Red, 1.5f); break;
                case Happening.NoiseSet: Say(farmerNews, Farm.RacketNames[n] + " ON IN " + Mathf.RoundToInt(Rules.NoiseDelay) + ": get clear", Gold); break;
                case Happening.NoiseOn: Say(alienNews, "THE " + Farm.RacketNames[n] + ": who switched that on?", Gold); Hear(m.At, 1f, true); break;
                case Happening.Free: Say(farmerNews, "LOOSE! RUN!", Green); Say(alienNews, "They got away!", Red); break;
                case Happening.Found: Say(alienNews, "GOT THEM: back to the ship", Green, 4f); farmerNews.Left = 0f; break;
                case Happening.Grabbed: Say(alienNews, "GOT THEM: back to the ship", Green, 4f); farmerNews.Left = 0f; break;
                case Happening.Empty: Say(alienNews, "NOBODY IN THERE", UI.Muted, 1.5f); break;
                case Happening.RayHit: Say(alienNews, "Stunned them!", Green, 1.5f); break;
                case Happening.Dazzled: Say(farmerNews, "Blinded it!", Green, 1.5f); break;
                case Happening.Downed: Say(farmerNews, "IT'S DOWN! GO!", Green); break;
                case Happening.Startled: if (n < 0) Say(farmerNews, "Surprise!", Green, 1.5f); break;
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
                for (int i = noises.Count - 1; i >= 0; i--) if ((noises[i].Age += dt) > noises[i].Life) noises.RemoveAt(i);
                // The beam hums for as long as it's on.
                if (s.Ship.Beam && s.Flying && s.Outcome == 0 || s.Outcome == 1 && over < 1.4f)
                {
                    if ((hum -= dt) <= 0f) { hum = 2.6f; Loud("VRRRMMMM", s.Ship.At + new Vector2(0f, 1.5f), 0.55f * s.Ship.High + 1f, Blue, 104f, 60f, -1, 1.9f); }
                }
                else hum = 0f;
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool alien = p == s.Pilot, right = part.Value.x > 0f;
                Noises(s, v, p, alien);
                if (!Ending(s, v, alien))
                {
                    if (!alien) DrawFarmer(s, v, p, right); else if (s.Flying) DrawPilot(s, v, p); else DrawAlien(s, v, p, right);
                    var news = alien ? alienNews : farmerNews;
                    if (news.Left > 0f) Caption(new Vector2(v.center.x, 208f), news.What, v.width < 1000f ? 26 : 30, news.Color);
                }
                Role(v, p, right, alien ? "THE ALIEN" : "THE FARMER", alien ? "Take them to your ship" : "Last until morning, or steal the ship");
            }
        }

        /// <summary>In the outer top corner, clear of the scoreboard in split screen.</summary>
        static void Role(Rect v, int p, bool right, string what, string job)
        {
            float wide = UI.MeasureComic(what, 38) + 32f, under = UI.MeasureCaption(job.ToUpperInvariant(), 20) + 26f, edge = right ? v.xMax - 34f : v.x + 34f;
            Caption(new Vector2(right ? edge - under / 2f - 8f : edge + under / 2f + 8f, 101f), job, 20, White);
            var box = new Rect(right ? edge - wide : edge, 30f, wide, 48f);
            Box(box, TakenLook.Hue(Make.PlayerColors[p]));
            UI.Comic(box, what, 38, Color.white, TextAnchor.MiddleCenter, 2.5f);
        }

        /// <summary>Paper with a line round it, and its shadow on the page.</summary>
        static void Box(Rect r, Color paper, float line = 3f, float drop = 5f)
        {
            if (drop > 0f) UI.Fill(new Rect(r.x - line + drop, r.y - line + drop, r.width + 2f * line, r.height + 2f * line), UI.Alpha(Ink, paper.a));
            UI.Fill(new Rect(r.x - line, r.y - line, r.width + 2f * line, r.height + 2f * line), UI.Alpha(Ink, paper.a));
            UI.Fill(r, paper);
        }

        /// <summary>A box as wide as its words. Returns it, for what goes under it.</summary>
        static Rect Caption(Vector2 mid, string text, int size, Color paper, Color? ink = null)
        {
            text = text.ToUpperInvariant();
            var r = new Rect(0f, 0f, UI.MeasureCaption(text, size) + size * 1.1f, size * 1.5f);
            r.x = Mathf.Round(mid.x - r.width / 2f); r.y = Mathf.Round(mid.y - r.height / 2f);
            Box(r, paper);
            UI.Caption(r, text, size, ink ?? Ink);
            return r;
        }

        /// <summary>A key on black, and what it does on paper next to it.</summary>
        static void Hint(Vector2 mid, string key, string what, int size, Color paper)
        {
            what = what.ToUpperInvariant();
            float a = UI.MeasureCaption(key, size) + size, b = UI.MeasureCaption(what, size) + size, high = size * 1.5f;
            var r = new Rect(Mathf.Round(mid.x - (a + b) / 2f), Mathf.Round(mid.y - high / 2f), a + b, high);
            Box(r, paper);
            UI.Fill(new Rect(r.x, r.y, a, high), Ink);
            UI.Caption(new Rect(r.x, r.y, a, high), key, size, Gold);
            UI.Caption(new Rect(r.x + a, r.y, b, high), what, size, Ink);
        }

        /// <summary>How far along something is, in cells of ink. mark: where a line across it goes, or nothing.</summary>
        static void Meter(Rect r, float t, Color c, int cells = 14, float mark = -1f)
        {
            Box(r, White, 3f, 5f);
            float each = r.width / cells;
            for (int i = 0; i < cells; i++)
            {
                float much = Mathf.Clamp01(t * cells - i);
                if (much > 0.02f) UI.Fill(new Rect(r.x + i * each + 2f, r.y + 2f, (each - 4f) * much, r.height - 4f), c);
                if (i > 0) UI.Fill(new Rect(r.x + i * each - 1f, r.y, 2f, r.height), Ink);
            }
            if (mark >= 0f) UI.Fill(new Rect(r.x + r.width * mark - 3f, r.y - 9f, 6f, r.height + 18f), Ink);
        }

        static void Dot(Vector2 mid) { UI.Circle(mid, 5.5f, Ink); UI.Circle(mid, 3f, White); }
        static void Prompt(Vector2 mid, string key, string what) => Hint(new Vector2(mid.x, mid.y + 82f), key, what, 25, Gold);
        static void Progress(Vector2 mid, string what, float t, Color c)
        {
            Meter(new Rect(mid.x - 170f, mid.y + 146f, 340f, 24f), t, c, 12);
            Caption(new Vector2(mid.x, mid.y + 204f), what, 23, White);
        }

        /// <summary>A line in large letters, for what matters most.</summary>
        static void Shout(Vector2 mid, string what, int size, Color c) { UI.Comic(new Rect(mid.x - 900f + size * 0.06f, mid.y - 100f + size * 0.09f, 1800f, 200f), what, size, Ink, TextAnchor.MiddleCenter, size * 0.07f); UI.Comic(new Rect(mid.x - 900f, mid.y - 100f, 1800f, 200f), what, size, c, TextAnchor.MiddleCenter, size * 0.07f); }

        void Noises(TakenState s, Rect v, int p, bool alien)
        {
            var me = !alien ? s.Farmer.At : s.Flying || s.Outcome != 0 ? s.Ship.At : s.Alien.At;
            lettered.Clear();
            foreach (var n in noises)
            {
                if (n.Only >= 0 && n.Only != p || !find(p, n.At, out var q)) continue;
                float far = (new Vector2(n.At.x, n.At.z) - me).magnitude;
                if (far > n.Reach || q.x < -0.05f || q.x > 1.05f || q.y < -0.1f || q.y > 1.1f) continue;
                float size = n.Size * Mathf.Lerp(1.15f, 0.5f, far / 34f) * (v.width < 1000f ? 0.8f : 1f);
                // Drawn at one of a few sizes, or there'd be a new set of letters every frame.
                int drawn = Mathf.Max(24, Mathf.RoundToInt(n.Size / 8f) * 8);
                float pop = n.Age < 0.10f ? Mathf.Lerp(0.5f, 1.18f, n.Age / 0.10f) : Mathf.Lerp(1.18f, 1f, (n.Age - 0.10f) / 0.08f), leave = Mathf.Clamp01((n.Life - n.Age) / 0.12f);
                float wide = 0f;
                for (int i = 0; i < n.What.Length; i++) wide += Letter(n.What, i, drawn);
                float k = size / drawn * pop * (0.6f + 0.4f * leave), half = wide * k / 2f;
                var at = new Vector2(Mathf.Clamp(v.x + q.x * v.width, v.x + half + 24f, v.xMax - half - 24f), Mathf.Clamp(q.y * UI.H, 250f, UI.H - 250f));
                float high = size * 1.05f;
                foreach (var o in lettered) if (Mathf.Abs(at.x - o.center.x) < half + o.width / 2f && Mathf.Abs(at.y - o.center.y) < (high + o.height) / 2f) at.y = o.center.y + (high + o.height) / 2f * (at.y >= o.center.y || o.center.y < 400f ? 1f : -1f);
                lettered.Add(new Rect(at.x - half, at.y - high / 2f, half * 2f, high));
                var before = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(k, k), at * UI.Scale); GUIUtility.RotateAroundPivot(n.Turn, at * UI.Scale);
                for (int coat = 0; coat < 2; coat++)
                {
                    float x = at.x - wide / 2f;
                    for (int i = 0; i < n.What.Length; i++)
                    {
                        float w = Letter(n.What, i, drawn), jump = drawn * 0.07f * (i % 2 == 0 ? 1f : -1f);
                        var r = new Rect(x - drawn + w / 2f, at.y - drawn + jump, drawn * 2f, drawn * 2f);
                        if (coat == 0) UI.Comic(new Rect(r.x + drawn * 0.06f, r.y + drawn * 0.09f, r.width, r.height), n.What.Substring(i, 1), LetterSize(n.What, i, drawn), UI.Alpha(Ink, leave), TextAnchor.MiddleCenter, drawn * 0.07f);
                        else UI.Comic(r, n.What.Substring(i, 1), LetterSize(n.What, i, drawn), UI.Alpha(n.Color, leave), TextAnchor.MiddleCenter, drawn * 0.065f);
                        x += w;
                    }
                }
                GUI.matrix = before;
            }
        }
        /// <summary>The first letters are the smallest.</summary>
        static int LetterSize(string what, int i, int size) => Mathf.RoundToInt(size * (0.80f + 0.32f * i / Mathf.Max(1, what.Length - 1)) / 4f) * 4;
        static float Letter(string what, int i, int size) => what[i] == ' ' ? size * 0.25f : UI.MeasureComic(what.Substring(i, 1), LetterSize(what, i, size)) * 0.98f;

        // ---------------------------------------------------------------- the farmer

        void DrawFarmer(TakenState s, Rect v, int p, bool right)
        {
            var me = s.Farmer;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            float low = UI.H - (v.width < 1000f ? 120f : 0f); // on half a screen, the tools reach under what's in the middle
            string use = Controls.Say(p, "HOLD CLICK", "HOLD ENTER", "HOLD RT"), tap = Controls.Say(p, "CLICK", "ENTER", "RT");
            var team = Color.Lerp(TakenLook.Hue(Make.PlayerColors[s.Pilot]), Color.white, 0.45f);
            if (me.Held)
            {
                float hit = UI.Pulse(20f);
                Shout(new Vector2(mid.x, mid.y - 190f), "IT'S GOT YOU!", 84, Color.Lerp(Red, Gold, hit));
                Hint(new Vector2(mid.x, mid.y + 92f), tap, "hammer it!", 34, hit > 0.5f ? Gold : White);
                Progress(mid, me.Grabs > 1 ? "Its grip is tighter now" : "Break free", me.Loose, Color.Lerp(Gold, Green, me.Loose));
                float far = (s.Alien.At - s.Ship.At).magnitude;
                Caption(new Vector2(mid.x, 262f), "Its ship: " + Mathf.CeilToInt(far) + " m", 25, far < 10f ? Red : White);
            }
            else if (me.Hidden >= 0)
            {
                float warm = s.Warm[me.Hidden];
                bool hot = warm >= Rules.WarmShows;
                Caption(new Vector2(mid.x, low - 226f), hot ? "Too warm: its heat pulse will find you" : "Hidden", 27, hot ? Color.Lerp(Red, White, 0.5f * UI.Pulse(6f)) : Green);
                Meter(new Rect(mid.x - 170f, low - 190f, 340f, 22f), warm, hot ? Red : Gold, 12, Rules.WarmShows);
                if (me.In >= 1f) Hint(new Vector2(mid.x, low - 136f), tap, "burst out", 23, White);
            }
            else
            {
                Dot(mid);
                if (me.InBeam > 0f) Shout(new Vector2(mid.x, mid.y - 180f), "GET OUT OF THE LIGHT!", v.width < 1000f ? 60 : 76, Color.Lerp(Red, Gold, UI.Pulse(14f)));
                else if (s.Flying && farmerNews.Left <= 0f) Caption(new Vector2(mid.x, 208f), Covered(s) ? "Under a roof... until it takes the roof" : "In the open! Its heat view shows you, and cows", 22, Covered(s) ? Green : White);
                if (me.Doing != Job.None) Progress(mid, me.Doing == Job.Hide ? "Hiding" : me.Doing == Job.Gun ? "Taking the shotgun" : me.Doing == Job.Racket ? "Setting the " + Farm.RacketNames[me.Which] : "Hot-wiring: it can hear this", me.Progress, me.Doing == Job.Wire ? Red : Gold);
                else if (s.Reach == Job.Hide) Prompt(mid, use, "hide: " + coverNames[(int)Farm.Hideouts[s.ReachWhich].What].ToLowerInvariant());
                else if (s.Reach == Job.Gun) Prompt(mid, use, "take the shotgun");
                else if (s.Reach == Job.Racket) Prompt(mid, use, "set the " + Farm.RacketNames[s.ReachWhich].ToLowerInvariant() + " to go off");
                else if (s.Reach == Job.Wire) Prompt(mid, use, s.Ship.Wired > 0f ? "go on hot-wiring: " + Mathf.RoundToInt(s.Ship.Wired * 100f) + "%" : "hot-wire the ship (loud!)");
                if (s.Reach == Job.None && me.Doing == Job.None)
                {
                    if (s.Gun >= 0) Point(p, v, new Vector3(Farm.GunSpots[s.Gun].x, 1.1f, Farm.GunSpots[s.Gun].y), "GUN", me.At, Gold, false);
                    if (!s.Flying) Point(p, v, new Vector3(s.Ship.At.x, 4.4f, s.Ship.At.y), "ITS SHIP", me.At, team, false);
                }
            }

            if (me.Calls > 0) Caption(new Vector2(mid.x, low - 76f), "Tracker on you: " + me.Calls + (me.Calls == 1 ? " call left" : " calls left"), 22, Color.Lerp(Red, White, 0.5f * UI.Pulse(5f)));
            Tools(v, right,
                ("RUN", Controls.Say(p, "SHIFT", "R SHIFT", "A"), me.Breath, me.Winded ? "WINDED" : "", me.Sprinting),
                ("TORCH", Controls.Say(p, "R CLICK", "O", "LT"), me.Torch, me.Flat ? "FLAT" : "", me.TorchOn),
                ("SHOOT", Controls.Say(p, "R", "U", "X"), me.Shells > 0 ? 1f : 0f, s.Gun >= 0 ? "NO GUN" : "× " + me.Shells, false),
                ("CROUCH", Controls.Say(p, "C", "H", "B"), 1f, "", me.Duck > 0.5f && me.Hidden < 0));
        }

        static bool Covered(TakenState s) { int r = Farm.RoofOver(s.Farmer.At); return r >= 0 && !TakenState.Has(s.Ripped, r); }

        // ---------------------------------------------------------------- the pilot

        void DrawPilot(TakenState s, Rect v, int p)
        {
            var it = s.Ship;
            float t = it.Battery / 100f, wide = Mathf.Min(620f, v.width - 120f), y = UI.H - 148f;
            var c = t < 0.2f ? Color.Lerp(Red, White, 0.5f * UI.Pulse(9f)) : t < 0.45f ? Gold : Green;
            if (it.State == ShipPhase.Landing)
            {
                Shout(new Vector2(v.center.x, y), "GOING DOWN!", 70, Gold);
                return;
            }
            Meter(new Rect(v.center.x - wide / 2f, y, wide, 30f), t, c, 16);
            Caption(new Vector2(v.center.x - wide / 2f + 66f, y - 26f), "Battery", 20, Gold);
            Caption(new Vector2(v.center.x + wide / 2f - 142f, y - 26f), t < 0.2f ? "Land now, or drop" : "Empty: it has to land", 18, t < 0.2f ? c : White);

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
                    Caption(new Vector2(spot.x, spot.y + 74f), s.Farmer.Calls > 0 ? "Tagged! Land and go get them" : "Hold it on them!", 28, Green);
                    if (s.Farmer.Calls == 0) Meter(new Rect(spot.x - 110f, spot.y + 112f, 220f, 20f), s.Farmer.Tag, Green, 8);
                }
                else if (it.Lifting >= 0) { Caption(new Vector2(spot.x, spot.y + 70f), what, 24, White); Meter(new Rect(spot.x - 90f, spot.y + 100f, 180f, 18f), it.Lift, TakenLook.Hue(Make.PlayerColors[p]), 8); }
                else if (what != "" && !it.Beam) Hint(new Vector2(spot.x, spot.y + 72f), Controls.Say(p, "HOLD CLICK", "HOLD ENTER", "HOLD RT"), what == "ROOF" ? "tear off the roof" : what == "COW" ? "take the cow (+battery)" : "take the " + what, 24, Gold);
            }

            var keys = new[] { (Controls.Say(p, "CLICK", "ENTER", "RT"), "beam"), (Controls.Say(p, "R CLICK", "O", "LT"), "heat view"), (Controls.Say(p, "SPACE", "R SHIFT", "A"), "land") };
            float each = Mathf.Min(260f, (v.width - 60f) / keys.Length), from = v.center.x - each * keys.Length / 2f;
            for (int i = 0; i < keys.Length; i++)
                Hint(new Vector2(from + (i + 0.5f) * each, UI.H - 62f), keys[i].Item1, keys[i].Item2, 20, i == 2 && t < 0.3f ? Color.Lerp(Gold, White, UI.Pulse(8f)) : White);
        }

        // ---------------------------------------------------------------- the alien on foot

        void DrawAlien(TakenState s, Rect v, int p, bool right)
        {
            var it = s.Alien;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            float blind = Mathf.Clamp01(it.Dazzled * 1.5f);
            if (blind > 0f) Shout(new Vector2(mid.x, mid.y + 90f), "DAZZLED!", 84, White);
            if (it.Down > 0f) { Shout(new Vector2(mid.x, mid.y - 60f), "SHOT!", 110, Color.Lerp(Red, Gold, UI.Pulse(8f))); Caption(new Vector2(mid.x, mid.y + 40f), "Getting up", 26, White); }

            // What it heard: which way, and roughly how far.
            foreach (var m in marks)
            {
                if (m.Left <= 0f) continue;
                float fade = Mathf.Clamp01(m.Left * 1.4f);
                if (m.Sure) { Point(p, v, new Vector3(m.At.x, 1.2f, m.At.y), Mathf.CeilToInt((m.At - it.At).magnitude) + " m", it.At, UI.Alpha(Red, fade), true); continue; }
                var way = m.At - it.At;
                float a = Mathf.DeltaAngle(it.Yaw, TakenSim.Bearing(way)) * Mathf.Deg2Rad, r = 190f;
                var c = UI.Alpha(Color.Lerp(White, Blue, m.Loud), fade);
                for (int coat = 0; coat < 2; coat++) for (int k = -3; k <= 3; k++) { float b = a + k * 0.055f; UI.Circle(mid + new Vector2(Mathf.Sin(b), -Mathf.Cos(b)) * (r + 7f * Mathf.Cos(k * 0.45f)), (4.5f - Mathf.Abs(k) * 0.7f) * (0.8f + 0.9f * m.Loud) + (coat == 0 ? 2.5f : 0f), coat == 0 ? UI.Alpha(Ink, fade) : c); }
            }

            if (it.Carrying)
            {
                float far = Mathf.Max(0f, (s.Ship.At - it.At).magnitude - Rules.ShipReach);
                Point(p, v, new Vector3(s.Ship.At.x, 3f, s.Ship.At.y), "SHIP", it.At, Color.Lerp(TakenLook.Hue(Make.PlayerColors[p]), Color.white, 0.45f), true);
                Caption(new Vector2(mid.x, 262f), "Your ship: " + Mathf.CeilToInt(far) + " m", 26, White);
                Progress(mid, "They're wriggling", s.Farmer.Loose, Color.Lerp(Gold, Red, s.Farmer.Loose));
            }
            else if (it.Down <= 0f)
            {
                Dot(mid);
                var to = s.Farmer.At - it.At;
                bool close = s.Farmer.Hidden < 0 && s.Farmer.Safe <= 0f && to.magnitude < Rules.GrabReach && Mathf.Abs(Mathf.DeltaAngle(it.Yaw, TakenSim.Bearing(to))) < 65f;
                if (it.Searching >= 0) Progress(mid, "Searching: " + coverNames[(int)Farm.Hideouts[it.Searching].What], it.Progress, Gold);
                else if (close) Prompt(mid, Controls.Say(p, "CLICK", "ENTER", "RT"), "grab them!");
                else if (s.Searchable >= 0) Prompt(mid, Controls.Say(p, "HOLD CLICK", "HOLD ENTER", "HOLD RT"), "search the " + coverNames[(int)Farm.Hideouts[s.Searchable].What].ToLowerInvariant());
                if (s.Farmer.Doing == Job.Wire || s.Farmer.Doing == Job.None && s.Ship.Wired > 0f && (s.Farmer.At - s.Ship.At).magnitude < Rules.WireReach + 0.5f)
                {
                    Caption(new Vector2(mid.x, 266f), "They're stealing your ship! " + Mathf.RoundToInt(s.Ship.Wired * 100f) + "%", 30, Color.Lerp(Red, Gold, UI.Pulse(12f)));
                    Point(p, v, new Vector3(s.Ship.At.x, 3f, s.Ship.At.y), "SHIP", it.At, Red, true);
                }
            }

            bool pulse = denied > 0f && deniedWhich > 0.5f, ray = denied > 0f && !pulse;
            Tools(v, right,
                ("RAY", Controls.Say(p, "CLICK", "ENTER", "RT"), 1f - it.RayWait / Rules.RayWait, ray ? "NOT YET" : "", false),
                ("PULSE", Controls.Say(p, "R CLICK", "O", "LT"), 1f - it.PulseWait / Rules.PulseWait, pulse ? "NOT YET" : "", it.PulseAge * Rules.PulseSpeed < Rules.PulseRange),
                ("LEAP", Controls.Say(p, "SPACE", "R SHIFT", "A"), 1f - it.LeapWait / Rules.LeapWait, "", it.Leaping > 0f));
            if (s.Farmer.Calls > 0) Caption(new Vector2(mid.x, UI.H - 76f), "Tracker: " + s.Farmer.Calls + (s.Farmer.Calls == 1 ? " call left" : " calls left"), 22, Green);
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
            c.a *= always ? 1f : Mathf.Lerp(0.95f, 0.7f, far / 30f);
            UI.Triangle(new Rect(p.x - 13f, p.y + 13f, 26f, -21f), UI.Alpha(Ink, c.a));
            UI.Triangle(new Rect(p.x - 8f, p.y + 6f, 16f, -12f), c);
            Caption(new Vector2(p.x, p.y - 24f), always ? name : name + " " + Mathf.CeilToInt(far) + " m", 18, c);
        }

        static bool Ending(TakenState s, Rect v, bool alien)
        {
            if (s.Outcome == 0) return false;
            bool good = alien == (s.Outcome == 1);
            string what = s.Outcome == 1 ? (alien ? "SPECIMEN SECURED" : "ABDUCTED") : s.Outcome == 2 ? (alien ? "THAT WAS YOUR SHIP" : "GRAND THEFT SAUCER") : alien ? "DAYLIGHT" : "MORNING";
            string more = s.Outcome == 1 ? (alien ? "Next stop: the lab" : "Nobody will ever believe it") : s.Outcome == 2 ? (alien ? "It's a long walk home" : "It handles like a tractor") : alien ? "Your ship left without you" : "You made it through the night";
            Shout(new Vector2(v.center.x, 236f), what + "!", v.width < 1000f ? 84 : 128, good ? Gold : Red);
            Caption(new Vector2(v.center.x, 336f), more, 28, White);
            return true;
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1.</summary>
        static void Tools(Rect v, bool right, params (string name, string key, float ready, string note, bool on)[] all)
        {
            const float size = 92f, gap = 16f;
            float x = right ? v.x + 36f : v.xMax - 40f - all.Length * (size + gap) + gap, y = UI.H - 142f;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var r = new Rect(x + i * (size + gap), y, size, size);
                bool can = t.ready >= 0.999f;
                Box(r, can || t.on ? White : Grey);
                float up = Mathf.Clamp01(t.ready);
                if (up > 0f) UI.Fill(new Rect(r.x, r.y + size * (1f - up), size, size * up), t.on ? Green : can ? Gold : new Color(1f, 0.97f, 0.7f));
                UI.Comic(new Rect(r.x, r.y + (t.note == "" ? 22f : 8f), size, 40f), t.name, 27, Ink, TextAnchor.MiddleCenter);
                if (t.note != "") UI.Caption(new Rect(r.x, r.y + 50f, size, 28f), t.note, t.note.Length > 4 ? 15 : 23, can || t.on ? Ink : new Color(0.75f, 0.05f, 0.05f));
                float key = UI.MeasureCaption(t.key, 17) + 16f;
                UI.Fill(new Rect(r.center.x - key / 2f, r.yMax - 8f, key, 26f), Ink);
                UI.Caption(new Rect(r.center.x - key / 2f, r.yMax - 8f, key, 26f), t.key, 17, White);
            }
        }
    }
}
