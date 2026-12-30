using System.Collections.Generic;
using TrafficStop.Sim;
using UnityEngine;
using Cut = TrafficStop.CausePrint;

namespace TrafficStop
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class CauseHud
    {
        static readonly string[] zones = { "SOMEWHERE IN THE DASHBOARD", "BY THE FRONT SEATS", "IN THE BACK", "NOTHING IN HERE" };
        static readonly (string Name, string What)[] tools =
        {
            ("DOG", "Whenever you get a look, it tells you which part of the car smells."),
            ("CROWBAR", "Whenever you get a look, you may open two things, not one."),
            ("HEADSET", "Radio calls half as long, and the siren off from anywhere."),
        };

        /// <summary>Where on a player's part of the screen something is: from 0 to 1, y down. False if it's behind them.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);
        readonly Finder find;

        /// <summary>What the driver notices before it happens, and once it does, by Nuisance.</summary>
        static readonly (string Before, string Now)[] signs =
        {
            ("", ""), ("STATIC ON THEIR RADIO", "THEIR RADIO  ·  NOW"), ("LIGHTS UP AHEAD  ·  get ready", "THEY'RE BLINDED  ·  NOW"), ("BIG LIGHTS UP AHEAD  ·  get ready", "THEY'RE BLINDED  ·  NOW"),
            ("THE WIND IS PICKING UP", "THEIR HAT BLEW OFF  ·  NOW"), ("SOMETHING CLICKED IN THEIR CAR", "THEIR SIREN IS STUCK  ·  NOW"),
        };

        /// <summary>A line of news for one of the two.</summary>
        sealed class Line { public string What = ""; public Color Color; public float Left, Whole; }
        readonly Line driverNews = new Line(), officerNews = new Line();
        /// <summary>What was said last, and by whom.</summary>
        string said = "";
        bool byOfficer;
        float saidLeft, lastTime, missed;
        Vector2 watchAt; // where it says whether they look; it glides

        /// <summary>The names that are held at the edge of the view this time, so that they don't end up on top of each other.</summary>
        readonly List<Vector2> edges = new List<Vector2>();

        public CauseHud(Finder find) { this.find = find; }

        static void Say(Line line, string what, Color c, float time = 3f) { line.What = what; line.Color = c; line.Left = line.Whole = time; }
        void Speak(string what, bool officer, float time) { said = what; byOfficer = officer; saidLeft = time; }

        public void React(CauseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.PulledOver: Say(driverNews, "PULLED OVER  ·  " + (s.Left > 0 ? s.Left + " still in plain sight" : "act normal"), Cut.Red, 4f); Say(officerNews, "PULL THEM OVER", Cut.Yellow, 3f); Speak("Evening. Licence and registration.", true, 3f); break;
                case Happening.Fumbled: Say(driverNews, "FUMBLED IT", Cut.Red, 1.5f); break;
                case Happening.Stashed: Say(driverNews, Car.Spots[n].Name.ToUpperInvariant() + (s.Phase == Phase.Hide ? "" : "  ·  ") + (s.Phase == Phase.Hide ? "" : s.Left == 0 ? "NONE OF IT SHOWS" : s.Left + " still in plain sight"), Cut.Cream, 2f); break;
                case Happening.Thrown: Say(driverNews, "OUT IT GOES  ·  " + (n >= Rules.Pieces ? "that was the last one" : Rules.Pieces - n + " more"), Cut.Cream, 2f); break;
                case Happening.Splash: if (n == 1 && s.Outcome == 0) { Say(officerNews, "DID SOMETHING JUST FALL IN THE RIVER?", Cut.Yellow, 2f); Say(driverNews, "THEY HEARD THE SPLASH", Cut.Red, 2f); } break;
                case Happening.Noise: Say(officerNews, "WHAT WAS THAT?", Cut.Yellow, 2f); Say(driverNews, "THEY HEARD THAT", Cut.Red, 2f); break;
                case Happening.Honk: Say(officerNews, "DID THEY JUST HONK AT ME?", Cut.Yellow, 2.5f); Say(driverNews, "THE HORN!", Cut.Red, 2.5f); break;
                case Happening.Asked: Speak(Talk.Topics[s.Topic].Ask, true, 3.2f); break;
                case Happening.Stalled: Speak(Talk.Stalls[n % Talk.Stalls.Length], false, 2f); break;
                case Happening.Right: Answer(s, true); Say(officerNews, "Fine. Write it down.", Cut.Cream, 1.6f); break;
                case Happening.Wrong: Answer(s, false); Say(officerNews, "THAT DOESN'T ADD UP  ·  suspicion up", Cut.Yellow, 2.5f); Say(driverNews, "THAT WASN'T YOUR STORY", Cut.Red, 2.5f); break;
                case Happening.Silent: Speak("...", false, 1.6f); Say(officerNews, "NO ANSWER  ·  suspicion up", Cut.Yellow, 2.5f); Say(driverNews, "YOU SAID NOTHING", Cut.Red, 2.5f); break;
                case Happening.WroteDown:
                    if (s.Step == Step.Papers) { Say(officerNews, "RUN THEIR PAPERS  ·  at your car", Cut.Yellow, 4f); Say(driverNews, "THEY'RE OFF TO CHECK YOUR PAPERS", Cut.Cream, 3f); }
                    else if (n == Rules.Questions - 1) { Say(officerNews, "ONE MORE ANSWER, AND YOU KEEP THE CAR", Cut.Yellow, 3f); Say(driverNews, "ONE MORE ANSWER, AND THEY KEEP THE CAR", Cut.Red, 3f); }
                    break;
                case Happening.PapersDone: Say(officerNews, "PAPERS CHECK OUT  ·  sadly", Cut.Yellow, 3f); Say(driverNews, "THEY'RE COMING BACK", Cut.Red, 2.5f); break;
                case Happening.LookThere: Speak(Talk.LookThere[Mathf.Clamp(n, 0, Talk.LookThere.Length - 1)], false, 2.2f); Say(driverNews, "THEY FELL FOR IT  ·  QUICK", Cut.Cream, 1.7f); officerNews.Left = 0f; break;
                case Happening.Slap: Say(driverNews, "THEY SLAMMED THE ROOF" + (n > 0 ? "  ·  " + n + " seconds less" : ""), Cut.Red, 1.5f); if (n > 0) Say(officerNews, n + " SECONDS LESS TO THINK", Cut.Cream, 1.5f); break;
                case Happening.Pressed: Speak("Try that again. " + Talk.Topics[s.Topic].Ask, true, 2.4f); Say(driverNews, "THE ANSWERS MOVED  ·  and no more stalling", Cut.Red, 2.5f); break;
                case Happening.Warning: Say(driverNews, signs[n].Before, Cut.Yellow, Rules.Warning((Nuisance)n)); break;
                case Happening.Trouble: Say(driverNews, signs[n].Now, Cut.Cream, 3f); break;
                case Happening.TroubleOver: driverNews.Left = 0f; if (s.Phase == Phase.Stop) Say(driverNews, "THEY'RE BACK", Cut.Red, 1.5f); break;
                case Happening.HatHop: Say(officerNews, "OH, COME ON", Cut.Yellow, 1.5f); break;
                case Happening.Spotted: Say(officerNews, "WHAT HAVE YOU GOT THERE?  ·  keep looking at it", Cut.Red, 2f); break;
                case Happening.LookBegins:
                    Speak(n == 1 ? "That's it. Hands on the wheel, I'm having a look." : "That's not true, is it? I'm having a look.", true, 3f);
                    Say(officerNews, "OPEN " + (s.Budget == 1 ? "ONE THING" : "TWO THINGS") + "  ·  lean in at a window", Cut.Yellow, 4f);
                    if (s.Left == 0) Say(driverNews, "STAY CALM  ·  press on the heartbeat", Cut.Yellow, 4f); else driverNews.Left = 0f;
                    break;
                case Happening.Empty: Say(officerNews, "NOTHING IN THERE", Cut.Pale, 1.6f); Say(driverNews, "NOTHING IN THERE", Cut.Cream, 1.6f); break;
                case Happening.LookOver: Speak("Fine. Where were we?", true, 2f); Say(driverNews, "THEY'RE DONE  ·  for now", Cut.Cream, 2f); break;
                case Happening.Sniff:
                    int zone = Mathf.Clamp(n, 0, 3);
                    Say(officerNews, "WOOF  ·  " + zones[zone], zone == 3 ? Cut.Pale : Cut.Cream, 4f);
                    Say(driverNews, zone == 3 ? "THE DOG SMELLS NOTHING" : "THE DOG SMELLS SOMETHING", zone == 3 ? Cut.Cream : Cut.Red, 2.5f);
                    break;
                case Happening.Missed: missed = 0.45f; break;
                case Happening.Flinch: Say(officerNews, "THEY FLINCHED  ·  you're " + (s.Warm > 0.6f ? "very close" : s.Warm > 0.2f ? "getting warm" : "nowhere near"), s.Warm > 0.2f ? Cut.Cream : Cut.BluePale, 4f); Say(driverNews, "YOU FLINCHED", Cut.Red, 2f); break;
            }
        }

        void Answer(CauseState s, bool right)
        {
            var topic = Talk.Topics[s.Topic];
            int pick = s.Said >= 0 && s.Said < 3 ? s.Options[s.Said] : right ? s.Story[s.Topic] : 0;
            Speak(topic.Answers[pick] + ".", false, 2.6f);
        }

        public void Draw(CauseState s, float over)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                driverNews.Left -= dt; officerNews.Left -= dt; saidLeft -= dt; missed -= dt;
            }
            else dt = 0f;
            for (int p = 0; p < 2; p++)
            {
                edges.Clear();
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool cop = p == s.Cop;
                if (!Ending(s, v, cop))
                {
                    if (s.Phase == Phase.Hide) { if (cop) DrawTools(s, v); else DrawHide(s, v, p); }
                    else { if (cop) DrawOfficer(s, v, p); else DrawDriver(s, v, p, dt); Speech(s, v, cop); }
                    News(cop ? officerNews : driverNews, v);
                    Lights(s, v);
                }
                Role(s, v, p, cop);
            }
        }

        // ---------------------------------------------------------------- on top of it all

        /// <summary>In the top left corner; what they're after only until it has got going.</summary>
        static void Role(CauseState s, Rect v, int p, bool cop)
        {
            Cut.Slab(new Rect(v.x - 20f, 28f, 336f, 58f), Cut.Of(p));
            UI.Heavy(new Rect(v.x + 30f, 28f, 270f, 58f), cop ? "THE OFFICER" : "THE DRIVER", 28, Cut.Cream, TextAnchor.MiddleLeft);
            if (s.Phase != Phase.Hide && (s.Since > 6f || s.Outcome != 0) || v.width < 1700f) return; // no room for it next to the lights
            Cut.Slab(new Rect(v.x - 20f, 90f, 500f, 42f), Cut.Ink);
            UI.Note(new Rect(v.x + 30f, 90f, 440f, 42f), cop ? "Catch them, or finish your questions" : "Hide it, then lose it in the river", 24, Cut.Cream);
        }

        /// <summary>
        /// The lights on a police car, with the clock between them. They come on from both ends as the officer gets suspicious, and when
        /// they meet they have a look without being lied to. Before the stop they say how near the cruiser is.
        /// </summary>
        static void Lights(CauseState s, Rect v)
        {
            const float half = 350f, y = 92f, high = 92f;
            float mid = v.center.x;
            Cut.Slab(new Rect(mid - half, y, half + 60f, high), Cut.Ink, -Cut.Lean * 1.5f);
            Cut.Slab(new Rect(mid - 60f, y, half + 60f, high), Cut.Ink, Cut.Lean * 1.5f);
            bool hide = s.Phase == Phase.Hide;
            float full = hide ? 1f - s.Clock / Rules.HideSeconds : s.Suspicion;
            const int n = 6; const float step = 37f, wide = 38f, tall = 42f;
            for (int i = 0; i < n; i++)
            {
                float lit = Mathf.Clamp01(full * n - i);
                for (int side = 0; side < 2; side++)
                {
                    bool left = side == 0;
                    Color on = hide ? (i + side) % 2 == 0 ? Cut.RedPale : Cut.BluePale : i < 4 ? Cut.Yellow : Cut.Red;
                    // Nearly there: they flash by turns.
                    if (!hide && full > 0.8f && (Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f) == left) on = Color.Lerp(on, Cut.Cream, 0.7f);
                    float x = left ? mid - half + 34f + i * step : mid + half - 34f - wide - i * step;
                    Cut.Slab(new Rect(x, y + 16f, wide, tall), lit >= 0.99f ? on : Color.Lerp(Cut.Dusk, on, lit * 0.6f), left ? -Cut.Lean : Cut.Lean);
                }
            }
            int secs = Mathf.Max(0, Mathf.CeilToInt(s.Clock));
            UI.Heavy(new Rect(mid - 90f, y + 6f, 180f, 56f), $"{secs / 60}:{secs % 60:00}", 46, secs <= 10 && UI.Pulse(9f) > 0.5f ? Cut.RedPale : Cut.Cream);
            UI.Heavy(new Rect(mid - 200f, y + 60f, 400f, 28f), hide ? "UNTIL THE STOP" : "SUSPICION", 19, Cut.Pale);
        }

        /// <summary>What has just happened. The first part in its own colour, what comes after the dot next to it.</summary>
        static void News(Line line, Rect v)
        {
            if (line.Left <= 0f || line.What == "") return;
            float a = Mathf.Clamp01(line.Left / 0.12f), come = 1f - Mathf.Clamp01((line.Whole - line.Left) / 0.1f);
            int dot = line.What.IndexOf("  ·  ", System.StringComparison.Ordinal);
            string head = dot < 0 ? line.What : line.What.Substring(0, dot), more = dot < 0 ? "" : line.What.Substring(dot + 5);
            Cut.Row(v.center.x - 70f * come, 262f, 54f, 29, v.width - 80f, (head.ToUpperInvariant(), UI.Alpha(line.Color, a)), (more.ToUpperInvariant(), UI.Alpha(Cut.Ink, a)));
        }

        /// <summary>Whoever spoke last, in quotation marks, for both to read. A question that's waiting is with its answers already.</summary>
        void Speech(CauseState s, Rect v, bool cop)
        {
            if (saidLeft <= 0f || said == "" || !cop && byOfficer && s.Phase == Phase.Stop && s.Step == Step.Answer) return;
            var c = UI.Alpha(Cut.Of(byOfficer ? s.Cop : 1 - s.Cop), Mathf.Clamp01(saidLeft / 0.12f));
            Cut.Row(v.center.x, 200f, 54f, 30, v.width - 80f, ("“" + said + "”", c));
        }

        // ---------------------------------------------------------------- small things

        static void Dot(Vector2 mid) { UI.Circle(mid, 5f, Cut.Ink); UI.Circle(mid, 3f, Cut.Cream); }

        /// <summary>A key and what it does, round the middle of the view. note: a word of warning after it.</summary>
        static void Prompt(Vector2 mid, string key, string what, float low = 62f, string note = "", bool bad = false)
        {
            const float high = 52f; const int size = 25;
            float k = Cut.Wide(key, 23, high), w = Cut.Wide(what, size, high), t = note == "" ? 0f : Cut.Wide(note, size, high) - high * Cut.Lean + 6f;
            float x = mid.x - (k + w + t - high * Cut.Lean + 6f) / 2f, y = mid.y + low;
            x = Cut.Tag(x, y, high, key, 23, Cut.Yellow, Cut.Ink);
            x = Cut.Tag(x, y, high, what, size, Cut.Ink, Cut.Cream);
            if (note != "") Cut.Tag(x, y, high, note, size, bad ? Cut.Red : Cut.Dusk, Cut.Cream);
        }

        static void Progress(Vector2 mid, string what, float t, Color c, float low = 112f)
        {
            float y = mid.y + low;
            if (what != "") { Cut.Row(mid.x, y, 48f, 24, 900f, (what, Cut.Ink)); y += 54f; }
            Cut.Cells(new Rect(mid.x - 170f, y, 340f, 26f), 10, t, c, Cut.Ink);
        }

        static string Into(int spot)
        {
            string name = Car.Spots[spot].Name.ToUpperInvariant();
            return name.StartsWith("UNDER") ? name : (spot == Car.Visor || spot == Car.Mirror ? "BEHIND THE " : spot == Car.Bear ? "INTO " : "INTO THE ") + name;
        }

        // ---------------------------------------------------------------- before the stop

        void DrawHide(CauseState s, Rect v, int p)
        {
            Hands(s, v, p);
            int left = s.Left;
            if (left > 0) Cut.Row(v.center.x, 200f, 62f, 36, v.width - 80f, ("HIDE IT", Cut.Yellow), (left + " IN PLAIN SIGHT", Cut.Red));
            else Cut.Row(v.center.x, 200f, 62f, 36, v.width - 80f, ("NONE OF IT SHOWS", Cut.Cream));
            Goods(s, v);
            Ready(v, s.DriverReady, "WAITING FOR THE OFFICER", UI.H - 150f, 480f);
            Story(s, v);
        }

        static void Ready(Rect v, bool ready, string waiting, float y, float beside = 0f)
        {
            float mid = v.width < 1700f ? v.center.x - beside / 2f : v.center.x; // clear of what's in the corner
            if (ready) Cut.Row(mid, y, 54f, 26, v.width - 80f, ("READY", Cut.Cream), (waiting, Cut.Ink));
            else Cut.Row(mid, y, 54f, 26, v.width - 80f, (Controls.Say("SPACE", "A"), Cut.Yellow), ("READY", Cut.Ink));
        }

        /// <summary>What the driver's hands do or could do, and where to go next.</summary>
        void Hands(CauseState s, Rect v, int p)
        {
            var d = s.Driver;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string use = Controls.Say("HOLD CLICK", "HOLD RT");
            void Note(string what) => Cut.Row(mid.x, mid.y + 62f, 48f, 23, v.width - 80f, (what, Cut.Ink));
            Dot(mid);
            if (d.Startled > 0f) Cut.Row(mid.x, mid.y - 130f, 84f, 60, 400f, ("!", Cut.Red));
            else if (d.Doing == Job.Throw) Progress(mid, "OUT OF THE WINDOW", d.Progress, Cut.Yellow, 62f);
            else if (d.Doing == Job.Stash) Progress(mid, Into(d.Which), d.Progress, Cut.Yellow, 62f);
            else if (d.Doing == Job.Take) Progress(mid, d.Which >= StopSim.LooseAim ? "TAKING IT" : "GETTING IT OUT", d.Progress, Cut.Yellow, 62f);
            else if (d.Low > 0.5f) Note(d.Holding ? "HOLDING IT DOWN IN YOUR LAP" : "HANDS IN YOUR LAP");
            else if (d.Aim == StopSim.OutAim) Prompt(mid, use, "THROW IT OUT");
            else if (d.Aim >= StopSim.LooseAim) Prompt(mid, use, "TAKE IT");
            else if (d.Aim >= 0)
            {
                var spot = Car.Spots[d.Aim];
                string name = spot.Name.ToUpperInvariant();
                bool noisy = spot.Loud >= 0.25f && s.Phase != Phase.Hide && !s.Interrupted;
                string more = noisy ? "NOISY" : spot.Hard ? "SLOW" : "";
                int room = spot.Holds - s.Inside[d.Aim];
                if (!d.Holding) Prompt(mid, use, "GET IT OUT: " + name + (s.Inside[d.Aim] > 1 ? " (" + s.Inside[d.Aim] + ")" : ""), 62f, more, noisy);
                else if (room > 0) Prompt(mid, use, name + (room > 1 ? " (ROOM FOR " + room + ")" : ""), 62f, more, noisy);
                else Note(name + ": FULL");
            }
            else if (d.Holding && s.Phase == Phase.Stop && !s.WindowsDown) Note("THE FAR WINDOW OPENS WITH THEIR FIRST QUESTION");

            if (d.Low > 0.5f) return;
            if (d.Holding)
            {
                if (s.CanThrow) { if (d.Aim != StopSim.OutAim) Point(p, v, Car.FarWindow, "OUT OF THE WINDOW", Cut.Cream, true); }
                else if (s.Phase == Phase.Hide) for (int i = 0; i < Car.Spots.Length; i++) if (s.Free(i) && i != d.Aim) Point(p, v, Car.Spots[i].At + Vector3.up * 0.06f, Car.Spots[i].Name, Cut.Cream, false);
                return;
            }
            // Whatever lies about, and only then what's put away. If there's none of it in view, the way to the nearest.
            var eye = Car.EyeAt(d.Yaw);
            var way = StopSim.Way(d.Yaw, d.Pitch);
            int next = -1; float best = -2f; bool any = false;
            bool open = s.Loose != 0;
            for (int i = 0; i < (open ? Rules.Pieces : Car.Spots.Length); i++)
            {
                if (open ? !CauseState.Has(s.Loose, i) : s.Inside[i] == 0 || s.Phase == Phase.Hide) continue;
                int aim = open ? StopSim.LooseAim + i : i;
                var at = StopSim.Place(aim);
                float ahead = Vector3.Dot(way, (at - eye).normalized);
                if (ahead > best) { best = ahead; next = aim; }
                any |= ahead > 0.85f;
                if (aim != d.Aim) Point(p, v, at + Vector3.up * 0.09f, open ? "" : Car.Spots[i].Name, Cut.Yellow, false);
            }
            if (next >= 0 && !any) Point(p, v, StopSim.Place(next) + Vector3.up * 0.09f, open ? "MORE OF IT" : Car.Spots[next].Name, Cut.Yellow, true);
        }

        /// <summary>What they have to remember: slabs on top of each other, each set in as far as they lean.</summary>
        static void Story(CauseState s, Rect v)
        {
            const float wide = 390f, row = 56f, gap = 5f, head = 50f;
            float high = head + (row + gap) * Talk.Topics.Length, y = UI.H - high - 40f, x = v.xMax - wide - 36f;
            float In(float to) => x - (to - y) * Cut.Lean + high * Cut.Lean * 0.5f - 40f;
            Cut.Slab(new Rect(In(y + head), y, wide, head), Cut.Red);
            UI.Heavy(new Rect(In(y + head), y, wide, head), "YOUR STORY", 26, Cut.Cream);
            for (int i = 0; i < Talk.Topics.Length; i++)
            {
                float top = y + head + gap + i * (row + gap), left = In(top + row);
                Cut.Slab(new Rect(left, top, wide, row), Cut.Cream);
                UI.Note(new Rect(left + 28f, top + 3f, wide - 50f, 20f), Talk.Topics[i].Fact, 17, Cut.BlueDark);
                Cut.Write(new Rect(left + 26f, top + 20f, wide - 56f, 34f), Talk.Topics[i].Answers[s.Story[i]], 23, Cut.Ink, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>The officer's three things to bring.</summary>
        static void DrawTools(CauseState s, Rect v)
        {
            Cut.Row(v.center.x, 210f, 74f, 42, v.width - 80f, ("WHAT ARE YOU BRINGING?", Cut.Yellow));
            const float high = 230f, lean = high * Cut.Lean;
            float each = Mathf.Min(400f, (v.width - 60f - lean) / 3f), x = v.center.x - (each * 3f + lean) / 2f, y = 620f;
            for (int i = 0; i < 3; i++)
            {
                bool on = (int)s.Tool == i;
                var r = new Rect(x + i * each, on ? y - 22f : y, each + lean - 12f, high);
                if (on) Cut.Slab(new Rect(r.x - 10f, r.y + 12f, r.width, r.height), s.OfficerReady ? Cut.Cream : Cut.Red);
                Cut.Slab(r, on ? Cut.Yellow : Cut.Ink);
                Cut.Write(new Rect(r.x + lean, r.y + 24f, r.width - lean - 24f, 56f), tools[i].Name, 38, on ? Cut.Ink : Cut.Cream);
                UI.NoteText(new Rect(r.x + lean * 0.75f + 8f, r.y + 92f, r.width - lean * 1.5f - 16f, 124f), tools[i].What, 25, on ? Cut.Ink : Cut.Pale, TextAnchor.UpperCenter);
            }
            if (s.OfficerReady) { Ready(v, true, "WAITING FOR THE DRIVER", 900f); return; }
            Cut.Row(v.center.x, 900f, 54f, 26, v.width - 80f, (Controls.Say("A  D", "STICK"), Cut.Yellow), ("CHOOSE", Cut.Ink), (Controls.Say("SPACE", "A"), Cut.Yellow), ("READY", Cut.Ink));
        }

        // ---------------------------------------------------------------- the driver

        void DrawDriver(CauseState s, Rect v, int p, float dt)
        {
            var d = s.Driver;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            if (s.Phase == Phase.Look)
            {
                if (!s.Settling) { DrawNerves(s, v, mid); return; }
                if (s.Left > 0)
                {
                    Cut.Wedges(v, UI.Alpha(Cut.RedDark, 0.75f), 0.7f + 0.3f * UI.Pulse(9f));
                    Cut.Row(mid.x, 326f, 82f, 50, v.width - 80f, ("GET RID OF IT!", UI.Pulse(12f) > 0.5f ? Cut.Red : Cut.RedDark));
                    Cut.Cells(new Rect(mid.x - 170f, 416f, 340f, 26f), 10, 1f - s.LookFor / Rules.WindowsDown, Cut.Red, Cut.Ink);
                }
                Hands(s, v, p);
                Goods(s, v);
                return;
            }

            bool free = s.Watching < 0.25f, seen = s.Sure > 0.02f;
            if (seen) Cut.Wedges(v, UI.Alpha(Cut.Red, 0.55f), 0.25f + 0.75f * s.Sure);
            else if (s.Interrupted || s.Blind) Cut.Wedges(v, UI.Alpha(Cut.BluePale, 0.35f), 0.3f);
            if (s.Since > Rules.GetOut) Watching(s, v, p, dt, free, seen);
            Hands(s, v, p);
            Question(s, v);
            Goods(s, v);
            Tools(v,
                ("COVER", Controls.Say("C", "B"), 1f, "HANDS", d.Low > 0.5f),
                ("LOOK!", Controls.Say("SPACE", "A"), d.LooksLeft == 0 ? 0f : 1f - d.LookWait / Rules.LookWait, d.LooksLeft == 0 ? "NONE" : "× " + d.LooksLeft, s.Officer.LookAway > 0f));
        }

        /// <summary>Whether the officer looks, next to their head as long as that's in view and else above the middle. Cells fill up while they see something.</summary>
        void Watching(CauseState s, Rect v, int p, float dt, bool free, bool seen)
        {
            var to = new Vector2(v.center.x - 150f, 342f);
            if (find(p, s.Officer.Eye, out var head) && head.x > 0.02f && head.x < 0.75f && head.y > 0.05f && head.y < 0.9f)
                to = new Vector2(Mathf.Clamp(v.x + head.x * v.width + 150f, v.x + 40f, v.xMax - 420f), Mathf.Clamp(head.y * UI.H - 40f, 326f, 420f));
            watchAt = watchAt == Vector2.zero ? to : Vector2.Lerp(watchAt, to, 1f - Mathf.Exp(-9f * dt));
            const float high = 60f;
            string what = seen ? "THEY SEE IT" : free ? "NOT LOOKING" : "WATCHING";
            Color c = seen ? UI.Pulse(12f) > 0.5f ? Cut.Red : Cut.RedDark : free ? Cut.Ink : Cut.Yellow, ink = seen || free ? Cut.Cream : Cut.Ink;
            float wide = Cut.Wide(what, 27, high) + 66f;
            Cut.Slab(new Rect(watchAt.x, watchAt.y, wide, high), c);
            Cut.Eye(new Vector2(watchAt.x + 52f, watchAt.y + high / 2f), 26f, free ? 0f : 1f, ink, c);
            UI.Heavy(new Rect(watchAt.x + 92f, watchAt.y, wide - 98f, high), what, 27, ink, TextAnchor.MiddleLeft);
            if (!seen) return;
            Cut.Cells(new Rect(watchAt.x - 4f, watchAt.y + high + 6f, wide - 6f, 24f), 8, s.Sure, Cut.Red, Cut.Ink);
            float x = Cut.Tag(watchAt.x - 14f, watchAt.y + high + 36f, 44f, Controls.Say("C", "B"), 23, Cut.Yellow, Cut.Ink);
            Cut.Tag(x, watchAt.y + high + 36f, 44f, "COVER IT", 21, Cut.Ink, Cut.Cream);
        }

        /// <summary>The question, and what could be said to it: from the left edge, clear of what the driver looks at.</summary>
        static void Question(CauseState s, Rect v)
        {
            if (s.Step != Step.Answer) return;
            var topic = Talk.Topics[s.Topic];
            bool holds = s.Speaking > 0f || s.Interrupted;
            float y = 706f, wide = Mathf.Min(Mathf.Max(960f, UI.MeasureHeavy(topic.Ask, 42) + 210f), v.width - 40f);
            var ask = new Rect(v.x - 30f, y, wide + 30f, 78f);
            Cut.Slab(ask, Cut.Of(s.Cop));
            Cut.Write(new Rect(v.x + 36f, y, wide - 190f, 78f), topic.Ask, 42, Cut.Cream, TextAnchor.MiddleLeft);
            UI.Heavy(new Rect(v.x + wide - 140f, y, 110f, 78f), s.Answered + 1 + "/" + Rules.Questions, 30, Cut.Cream, TextAnchor.MiddleRight);
            Cut.Band(new Rect(v.x, y + 80f, wide - 18f, 15f), s.AnswerLeft / (Rules.AnswerTime + (s.Stalled ? Rules.StallTime : 0f)), s.Interrupted ? Cut.BluePale : s.AnswerLeft < 3f && UI.Pulse(12f) > 0.5f ? Cut.RedPale : Cut.Yellow);

            string[] keys = { "A", "W", "D", "S" };
            string Letter(int i) => Controls.OnPad ? null : Controls.Say(keys[i]); // an arrow is drawn for a stick
            int[] ways = { 3, 0, 1 };
            const float high = 82f;
            float each = Mathf.Min(420f, (v.width - 60f) / 3f);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(v.x + 28f + i * each, y + 112f, each + high * Cut.Lean - 10f, high);
                Cut.Slab(b, holds ? Cut.PaleDark : Cut.Cream);
                float k = Cut.Key(b.x + 22f, b.y + 14f, 54f, Letter(i), ways[i], holds);
                Cut.Write(new Rect(b.x + k + 34f, b.y, b.width - k - 62f, high), topic.Answers[s.Options[i]], 31, Cut.Ink, TextAnchor.MiddleLeft);
            }
            float low = y + 208f;
            if (s.Interrupted) Cut.Tag(v.x + 28f, low, 50f, "NOBODY IS LISTENING RIGHT NOW", 23, Cut.BluePale, Cut.Ink);
            else if (s.Stalled) Cut.Tag(v.x + 28f, low, 50f, "NO MORE STALLING", 21, Cut.Ink, Cut.Pale);
            else
            {
                float k = Cut.Key(v.x + 28f, low, 50f, Letter(3), 2, holds), x = v.x + 28f + k - 50f * Cut.Lean + 6f;
                x = Cut.Tag(x, low, 50f, "“Sorry, what?”", 24, Cut.Ink, holds ? Cut.Pale : Cut.Cream);
                Cut.Tag(x, low, 50f, "STALL, ONCE", 21, Cut.Ink, holds ? Cut.Pale : Cut.Yellow);
            }
        }

        /// <summary>Every piece: in the river, put away, in hand, or for all to see.</summary>
        static void Goods(CauseState s, Rect v)
        {
            const float w = 52f, h = 38f, step = 60f;
            float x = v.x + 34f, y = UI.H - 74f;
            int left = s.Left, hidden = s.Hidden, lie = left - (s.Driver.Holding ? 1 : 0);
            for (int i = 0; i < Rules.Pieces; i++)
            {
                bool gone = i < s.Gone, away = !gone && i < s.Gone + hidden, held = !gone && !away && s.Driver.Holding && i == s.Gone + hidden;
                var r = new Rect(x + i * step, y, w, h);
                if (gone) { Cut.Slab(r, Cut.Dusk); UI.Tick(r.center, 30f, Cut.BluePale); continue; }
                if (!away) Cut.Slab(new Rect(r.x - 7f, r.y - 6f, w + 14f, h + 12f), held ? Cut.Cream : UI.Pulse(8f) > 0.5f ? Cut.Red : Cut.RedPale);
                Cut.Package(r);
            }
            string say = lie > 0 ? lie + " IN SIGHT" : s.Gone == Rules.Pieces ? "ALL GONE" : Rules.Pieces - s.Gone + " STILL IN HERE";
            var c = lie > 0 ? Cut.Red : Cut.Ink;
            Cut.Tag(x + Rules.Pieces * step + 8f, y - 8f, h + 16f, say, 27, c, lie > 0 ? Cut.Cream : Cut.Yellow);
        }

        /// <summary>A look into their things, for whoever sits and sweats: a ring that closes in on every heartbeat.</summary>
        void DrawNerves(CauseState s, Rect v, Vector2 mid)
        {
            var d = s.Driver;
            float racing = Mathf.InverseLerp(Rules.BeatSlow, Rules.BeatFast, d.BeatLasts), late = Mathf.Repeat(d.Beat + 0.5f, 1f), kick = Mathf.Exp(-late * 7f);
            UI.Fill(v, UI.Alpha(Cut.RedDark, 0.30f + 0.15f * (1f - d.Nerve)));
            Cut.Wedges(v, UI.Alpha(Cut.RedDark, 0.75f), 0.55f + 0.3f * (1f - d.Nerve) + 0.12f * kick);

            var at = new Vector2(mid.x, 720f);
            bool hot = Mathf.Abs(d.Beat - 0.5f) * d.BeatLasts < Rules.BeatWindow, bad = d.Flinching > 0f || missed > 0f;
            UI.Circle(at, 200f, Cut.RedDark);
            UI.Circle(at, 160f, bad ? Cut.Ink : Cut.Red);
            UI.Circle(at, 110f, hot && !bad ? Cut.Yellow : Cut.Ink);
            Cut.Heart(at + new Vector2(0f, 4f), 168f + 26f * kick, bad ? Cut.Red : hot ? Cut.Ink : Cut.Cream);
            // The ring meets the edge of the red at the beat.
            float to = d.Beat < 0.5f ? (0.5f - d.Beat) * 2f : 0f;
            if (to > 0f) Cut.Ring(at, 167f + 120f * to, UI.Alpha(Cut.Yellow, 1f - to * 0.6f));
            else Cut.Ring(at, 167f, hot ? Cut.Cream : UI.Alpha(Cut.Yellow, 0.5f));

            if (d.Flinching > 0f) Cut.Row(mid.x, 950f, 60f, 30, v.width - 80f, ("YOU FLINCHED", Cut.Red), ("THEY SAW IT", Cut.Ink));
            else Cut.Row(mid.x, 950f, 60f, 30, v.width - 80f, (Controls.Say("CLICK", "RT"), Cut.Yellow), ("ON THE BEAT", Cut.Ink));
            if (racing > 0.45f) Cut.Row(mid.x, 330f, 88f, racing > 0.8f ? 50 : 58, v.width - 80f, (racing > 0.8f ? "RIGHT ON TOP OF IT" : "TOO CLOSE", racing > 0.8f && UI.Pulse(9f) > 0.5f ? Cut.RedDark : Cut.Red));

            float far = Mathf.Min(330f, v.width / 2f - 330f);
            UI.Heavy(new Rect(mid.x + far, 660f, 300f, 40f), "YOUR NERVES", 27, Cut.Cream, TextAnchor.MiddleLeft);
            Cut.Cells(new Rect(mid.x + far - 14f, 704f, 310f, 62f), 8, d.Nerve, d.Nerve < 0.35f ? Cut.RedPale : Cut.Yellow, Cut.Ink);
            Looks(s, new Vector2(mid.x - far - 150f, 660f));
        }

        /// <summary>How many more things the officer may open, and for how long.</summary>
        static void Looks(CauseState s, Vector2 at)
        {
            Cut.Row(at.x, at.y, 48f, 23, 340f, (s.Budget == 0 ? "THAT'S ALL" : s.Budget == 1 ? "1 THING TO OPEN" : s.Budget + " THINGS TO OPEN", Cut.Ink));
            Cut.Cells(new Rect(at.x - 145f, at.y + 56f, 290f, 26f), 10, 1f - Mathf.InverseLerp(Rules.WindowsDown, Rules.LookSeconds, s.LookFor), Cut.Yellow, Cut.Ink);
        }

        // ---------------------------------------------------------------- the officer

        void DrawOfficer(CauseState s, Rect v, int p)
        {
            var o = s.Officer;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string tap = Controls.Say("CLICK", "RT"), use = Controls.Say("HOLD CLICK", "HOLD RT");
            if (s.Phase == Phase.Look) { DrawLook(s, v, mid); return; }
            if (s.Since < Rules.GetOut) return;

            float glare = CauseRoad.Glare(s);
            if (glare > 0.05f)
            {
                UI.Fill(v, UI.Alpha(Cut.Cream, 0.94f * glare));
                Cut.Row(mid.x, mid.y - 44f, 88f, 52, v.width - 80f, ("BLINDED BY HEADLIGHTS", UI.Alpha(Cut.Ink, glare)));
                return;
            }
            if (s.Trouble == Nuisance.Radio) { Call(s, v, mid); return; }
            if (o.LookAway > 0f) { Cut.Row(mid.x, mid.y - 140f, 84f, 56, v.width - 80f, ("WHERE?!", Cut.Yellow)); return; }

            if (s.Sure > 0.02f)
            {
                // The nearer they are to being sure, the tighter it gets.
                float half = Mathf.Lerp(105f, 64f, s.Sure);
                var c = UI.Pulse(12f) > 0.5f ? Cut.Red : Cut.RedPale;
                Cut.Brackets(mid, half, c);
                Cut.Row(mid.x, mid.y - 214f, 54f, 30, v.width - 80f, ("IS THAT…?", Cut.Red));
                Cut.Cells(new Rect(mid.x - 125f, mid.y - 152f, 250f, 26f), 10, s.Sure, Cut.Red, Cut.Ink);
            }
            Dot(mid);

            if (s.Trouble == Nuisance.Hat)
            {
                if (s.Reach == Reach.Hat) Prompt(mid, tap, "PICK UP YOUR HAT");
                Point(p, v, new Vector3(s.HatAt.x, 0.3f, s.HatAt.y), "YOUR HAT", Cut.Yellow, true);
                Task(v, "YOUR HAT BLEW OFF", "Get it back. You can't do this without it.", Cut.Red);
            }
            else if (s.Trouble == Nuisance.Siren)
            {
                if (s.Reach == Reach.Switch) { Prompt(mid, use, "SWITCH IT OFF"); if (o.Progress > 0f) Progress(mid, "", o.Progress, Cut.Yellow, 124f); }
                else Point(p, v, new Vector3(Car.CruiserDoor.x + 0.3f, 1.3f, Car.CruiserDoor.y), "SWITCH", Cut.Red, true);
                Task(v, "YOUR SIREN IS STUCK", s.Tool == Tool.Headset ? "Your headset can switch it off from here" : "Switch it off at your car", Cut.Red);
            }
            else
            {
                switch (s.Step)
                {
                    case Step.Ask:
                        if (s.Reach == Reach.Ask)
                        {
                            Cut.Row(mid.x, mid.y + 130f, 76f, 36, v.width - 80f, (tap, Cut.Yellow), ("“" + Talk.Topics[s.Topic].Ask + "”", Cut.Of(p)));
                            break;
                        }
                        Task(v, "ASK A QUESTION", "Go up to the driver's window", Cut.Yellow);
                        Point(p, v, new Vector3(-0.95f, 1.35f, Car.Window.z), "THEIR WINDOW", Cut.Yellow, true);
                        break;
                    case Step.Answer:
                        Task(v, "WAIT FOR THE ANSWER", "And keep an eye on their hands", Cut.Yellow);
                        if (s.Thinking) Cut.Cells(new Rect(mid.x - 170f, UI.H - 290f, 340f, 24f), 10, s.AnswerLeft / (Rules.AnswerTime + (s.Stalled ? Rules.StallTime : 0f)), Cut.Yellow, Cut.Ink);
                        break;
                    case Step.Write: Progress(mid, "WRITING IT DOWN", 1f - s.Writing / Rules.WriteTime, Cut.Cream); break;
                    case Step.Papers:
                        if (s.Reach == Reach.Papers) { Prompt(mid, use, s.Papers > 0f ? "CHECKING THEIR PAPERS" : "CHECK THEIR PAPERS"); Progress(mid, "", s.Papers, Cut.Yellow, 124f); }
                        else
                        {
                            Task(v, "RUN THEIR PAPERS", "At the computer in your car. What's typed in stays.", Cut.Yellow);
                            Point(p, v, new Vector3(Car.CruiserDoor.x + 0.3f, 1.3f, Car.CruiserDoor.y), "YOUR CAR", Cut.Yellow, true);
                        }
                        break;
                }
            }
            Questions(s, v);
            bool near = Car.Gap(o.At) < Rules.SlapReach;
            Tools(v,
                ("SLAM", Controls.Say("SPACE", "A"), 1f - o.SlapWait / Rules.SlapWait, o.SlapWait > 0f ? Mathf.CeilToInt(o.SlapWait) + " s" : !near ? "TOO FAR" : s.Thinking ? "-" + Rules.SlapShaves + " s" : "THE ROOF", o.SlapAgo < 0.4f),
                ("AGAIN!", Controls.Say("R", "X"), 1f - o.PressWait / Rules.PressWait, o.PressWait > 0f ? Mathf.CeilToInt(o.PressWait) + " s" : s.CanPress ? "PRESS" : "NOT NOW", o.PressAgo < 0.4f),
                ("BEND", Controls.Say("C", "B"), 1f, "LOW", o.Low > 0.5f));
        }

        /// <summary>How far they've got with what they need to keep the car, with the papers where they come in between.</summary>
        static void Questions(CauseState s, Rect v)
        {
            const float w = 76f, h = 50f, step = 70f, papers = 132f;
            float x = v.x + 30f, y = UI.H - 72f;
            Cut.Slab(new Rect(v.x - 30f, y - 46f, Rules.Questions * step + papers + 104f, 150f), Cut.Ink);
            UI.Heavy(new Rect(x + 12f, y - 40f, 300f, 34f), "QUESTIONS", 21, Cut.Pale, TextAnchor.MiddleLeft);
            void One(float wide, string name, bool done, bool next)
            {
                var r = new Rect(x, y, wide, h);
                Cut.Slab(r, done ? Cut.Dusk : next ? Cut.Yellow : Cut.Night);
                if (done) UI.Tick(r.center, 40f, Cut.Yellow); else UI.Heavy(r, name, wide > w ? 20 : 28, next ? Cut.Ink : Cut.Pale);
                x += wide - (w - step);
            }
            for (int i = 0; i < Rules.Questions; i++)
            {
                if (i == Rules.PapersAfter) One(papers, "PAPERS", s.PapersDone, s.Step == Step.Papers);
                One(w, (i + 1).ToString(), i < s.Answered, i == s.Answered && s.Step != Step.Papers);
            }
        }

        static void Task(Rect v, string what, string how, Color c)
        {
            Cut.Row(v.center.x, UI.H - 254f, 60f, 32, v.width - 80f, (what, c));
            if (how == "") return;
            const float high = 44f;
            float wide = UI.MeasureNote(how, 24) + 90f;
            var r = new Rect(v.center.x - wide / 2f - 12f, UI.H - 190f, wide, high);
            Cut.Slab(r, Cut.Ink);
            UI.Note(r, how, 24, Cut.Cream, TextAnchor.MiddleCenter);
        }

        /// <summary>The radio wants a code back, arrow by arrow, right across the view.</summary>
        static void Call(CauseState s, Rect v, Vector2 mid)
        {
            UI.Fill(v, UI.Alpha(Cut.Ink, 0.62f));
            float top = mid.y - 210f, low = mid.y + 190f;
            const float slope = 80f;
            // Higher on the right than on the left, above and below.
            UI.Fill(new Rect(v.x, top, v.width, low - top), Cut.BlueDark);
            Cut.Rise(new Rect(v.x, top - slope - 14f, v.width, slope), Cut.BluePale);
            UI.Fill(new Rect(v.x, top - 14f, v.width, 14f), Cut.BluePale);
            Cut.Rise(new Rect(v.x, top - slope, v.width, slope), Cut.BlueDark);
            UI.Fill(new Rect(v.x, top - 1f, v.width, 16f), Cut.BlueDark);
            Cut.Fall(new Rect(v.x, low, v.width, slope), Cut.BlueDark);

            float each = Mathf.Min(196f, (v.width - 180f) / Mathf.Max(1, s.CodeLong)), wide = each * s.CodeLong, from = mid.x - wide / 2f;
            Cut.Write(new Rect(from, top - 6f, wide, 84f), "ANSWER YOUR RADIO", 62, Cut.Cream, TextAnchor.MiddleLeft);
            for (int i = 0; i < s.CodeLong; i++)
            {
                bool done = i < s.CodeAt, next = i == s.CodeAt;
                var at = new Vector2(from + (i + 0.5f) * each, mid.y - 36f);
                float high = each * (next ? 0.88f : 0.7f), across = each * (next ? 0.98f : 0.82f);
                Cut.Slab(new Rect(at.x - across / 2f, at.y - high / 2f, across, high), done ? Cut.Dusk : next ? Cut.Yellow : Cut.Cream);
                Cut.Arrow(at, each * (next ? 0.58f : 0.44f), s.Code[i], done ? Cut.BluePale : Cut.Ink);
            }
            Cut.Band(new Rect(from, mid.y + 74f, wide, 16f), 1f - s.TroubleFor / Rules.CallGivesUp, Cut.Yellow);
            Cut.Row(mid.x, mid.y + 112f, 54f, 26, v.width - 80f, (Controls.Say("W A S D", "STICK"), Cut.Yellow), ("REPEAT THE CODE", Cut.Ink));
        }

        /// <summary>They lied, or it looked like it. One thing to open, and a face to watch.</summary>
        void DrawLook(CauseState s, Rect v, Vector2 mid)
        {
            var o = s.Officer;
            if (s.Settling) { Task(v, "HAVE A LOOK", "The windows are coming down", Cut.Yellow); return; }
            if (s.Driver.Flinching > 0f) Cut.Wedges(v, UI.Alpha(Cut.Yellow, 0.4f), 0.35f * Mathf.Clamp01(s.Driver.Flinching));
            Dot(mid);
            Looks(s, new Vector2(v.xMax - 210f, UI.H - 130f)); // out of the way of the face they have to watch
            if (o.Aim >= 0)
            {
                var spot = Car.Spots[o.Aim];
                string name = spot.Name.ToUpperInvariant();
                if (CauseState.Has(s.Opened, o.Aim)) Cut.Row(mid.x, mid.y + 50f, 50f, 25, v.width - 80f, (name, Cut.Dusk), ("NOTHING IN THERE", Cut.Ink));
                else
                {
                    Cut.Row(mid.x, mid.y + 44f, 58f, 32, v.width - 80f, (name, Cut.Of(s.Cop)));
                    if (o.Progress > 0f) Progress(mid, spot.Hard ? "TAKING IT APART" : "LOOKING", o.Progress, Cut.Yellow);
                    else if (s.Budget > 0) Prompt(mid, Controls.Say("HOLD CLICK", "HOLD RT"), spot.Hard ? "TAKE IT APART" : "OPEN IT", 110f, spot.Hard ? "SLOW" : "");
                }
            }
            else if (o.Lean.magnitude < 0.2f) Task(v, "LEAN IN AT A WINDOW", "Walk right up to it and look inside", Cut.Yellow);
            else Task(v, "WATCH THEIR FACE", "And look for what sits crooked", Cut.Cream);
            if (s.SniffSaid >= 0) Cut.Row(mid.x, UI.H - 112f, 54f, 25, v.width - 80f, ("WOOF", Cut.Yellow), (zones[Mathf.Clamp(s.SniffSaid, 0, 3)], Cut.Ink));
        }

        // ---------------------------------------------------------------- for both

        /// <summary>A name over a place, held at the edge of the view while it's out of sight if it matters enough.</summary>
        void Point(int player, Rect v, Vector3 at, string name, Color c, bool always)
        {
            bool ahead = find(player, at, out var q);
            bool seen = ahead && q.x > 0.04f && q.x < 0.96f && q.y > 0.1f && q.y < 0.88f;
            if (!seen && !always) return;
            if (!seen)
            {
                if (!ahead) q = new Vector2(1f - q.x, 0.62f);
                q = new Vector2(Mathf.Clamp(ahead ? q.x : q.x < 0.5f ? 0f : 1f, 0.08f, 0.92f), Mathf.Clamp(q.y, 0.40f, 0.62f));
            }
            var p = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            name = name.ToUpperInvariant();
            if (!seen)
            {
                const float high = 46f;
                bool east = q.x > 0.5f;
                for (int i = 0; i < edges.Count; i++) if ((edges[i].x > v.center.x) == east && Mathf.Abs(edges[i].y - p.y) < high + 6f) { p.y = edges[i].y + high + 6f; i = -1; }
                edges.Add(p);
                float wide = Cut.Wide(name, 21, high) + 76f;
                var r = new Rect(east ? v.xMax - wide + 16f : v.x - 16f, p.y - high / 2f, wide, high);
                Cut.Slab(r, c);
                Cut.Arrow(new Vector2(east ? v.xMax - 28f : v.x + 28f, p.y), 30f, east ? 1 : 3, Cut.On(c));
                UI.Heavy(new Rect(east ? r.x : v.x + 56f, r.y, wide - 72f, high), name, 21, Cut.On(c), east ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                return;
            }
            UI.Fang(new Rect(p.x - 13f, p.y - 10f, 26f, 20f), Cut.Ink);
            UI.Fang(new Rect(p.x - 9f, p.y - 8f, 18f, 14f), c);
            if (name == "") return;
            float w = Cut.Wide(name, 16, 28f);
            Cut.Slab(new Rect(p.x - w / 2f, p.y - 40f, w, 28f), Cut.Ink);
            UI.Heavy(new Rect(p.x - w / 2f, p.y - 40f, w, 28f), name, 16, c);
        }

        static bool Ending(CauseState s, Rect v, bool cop)
        {
            if (s.Outcome == 0) return false;
            bool good = cop == (s.Outcome == 1);
            string what, more;
            switch (s.Ending)
            {
                case Sim.Ending.RedHanded: what = cop ? "CAUGHT RED-HANDED" : "THEY SAW YOU"; more = cop ? "That's not a sandwich" : "It's not what it looks like. It is, though"; break;
                case Sim.Ending.PlainSight: what = cop ? "IT WAS RIGHT THERE" : "THEY SAW IT LYING THERE"; more = cop ? "In plain sight. On a bridge. At night" : "In plain sight was not a hiding spot"; break;
                case Sim.Ending.Found: what = cop ? "GOT YOU" : "BUSTED"; more = cop ? "Totally flour, you say?" : "You've never seen that before in your life"; break;
                case Sim.Ending.ShiftOver: what = cop ? "YOUR SHIFT IS OVER" : "SAVED BY THE CLOCK"; more = cop ? "Not your problem any more" : "They have a home to go to"; break;
                case Sim.Ending.Impounded: what = cop ? "THE CAR IS YOURS" : "THEY KEPT THE CAR"; more = cop ? "And everything in it. All of it" : "And everything in it. You're walking"; break;
                default: what = cop ? "NOTHING. NOT A CRUMB" : "ALL OF IT IS FISH FOOD"; more = cop ? "Drive safely, then" : "Have a lovely evening, officer"; break;
            }
            Cut.Wedges(v, UI.Alpha(good ? Cut.BlueDark : Cut.RedDark, 0.85f), 1f);
            Cut.Row(v.center.x, 170f, 124f, 74, v.width - 80f, (what, good ? Cut.Yellow : Cut.Red));
            Cut.Row(v.center.x - 20f, 302f, 58f, 28, v.width - 80f, (more, Cut.Ink));
            return true;
        }

        /// <summary>What they can do, and how long until they can do it again. ready: 0 to 1.</summary>
        static void Tools(Rect v, params (string name, string key, float ready, string note, bool on)[] all)
        {
            const float wide = 196f, high = 78f, step = 188f, key = 46f;
            float x = v.xMax - 24f - wide - (all.Length - 1) * step, y = UI.H - 148f;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var r = new Rect(x + i * step, y, wide, high);
                bool can = t.ready >= 0.999f;
                float up = Mathf.Clamp01(t.ready), lean = high * Cut.Lean;
                Cut.Slab(r, t.on ? Cut.Yellow : can ? Cut.BlueDark : Cut.Ink);
                // It fills from below, inside the slant.
                if (!t.on && !can && up > 0f) Cut.Slab(new Rect(r.x, r.yMax - high * up, wide - lean * (1f - up), high * up), Cut.Dusk);
                var ink = t.on ? Cut.Ink : can ? Cut.Cream : Cut.Pale;
                Cut.Write(new Rect(r.x + 14f, r.y + 5f, wide - 24f, 40f), t.name, 27, ink);
                Cut.Write(new Rect(r.x + 10f, r.y + 42f, wide - 28f, 30f), t.note, 20, t.on ? Cut.Ink : can ? Cut.Yellow : Cut.Pale);
                float k = Mathf.Max(key * 1.15f, Cut.Wide(t.key, t.key.Length > 2 ? 20 : 25, key));
                Cut.Key(r.center.x - k / 2f - 8f, r.yMax + 8f, key, t.key);
            }
        }
    }
}
