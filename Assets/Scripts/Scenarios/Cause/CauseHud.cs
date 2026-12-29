using System.Collections.Generic;
using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class CauseHud
    {
        static readonly Color Gold = new Color(1f, 0.76f, 0.10f), Red = new Color(1f, 0.36f, 0.30f), Green = new Color(0.72f, 0.86f, 0.42f), Blue = new Color(0.52f, 0.68f, 1f), Ink = new Color(0.043f, 0.047f, 0.102f, 0.88f), Paper = new Color(1f, 0.94f, 0.81f), Pencil = new Color(0.16f, 0.17f, 0.24f);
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
        sealed class Line { public string What = ""; public Color Color; public float Left; }
        readonly Line driverNews = new Line(), officerNews = new Line();
        /// <summary>What was said last, and by whom.</summary>
        string said = "";
        bool byOfficer;
        float saidLeft, lastTime, missed;

        /// <summary>The names that are held at the edge of the view this time, so that they don't end up on top of each other.</summary>
        readonly List<Vector2> edges = new List<Vector2>();

        public CauseHud(Finder find) { this.find = find; }

        static void Say(Line line, string what, Color c, float time = 3f) { line.What = what; line.Color = c; line.Left = time; }
        void Speak(string what, bool officer, float time) { said = what; byOfficer = officer; saidLeft = time; }

        public void React(CauseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.PulledOver: Say(driverNews, "PULLED OVER  ·  " + (s.Left > 0 ? s.Left + " still in plain sight" : "act normal"), Red, 4f); Say(officerNews, "PULL THEM OVER", Gold, 3f); Speak("Evening. Licence and registration.", true, 3f); break;
                case Happening.Fumbled: Say(driverNews, "FUMBLED IT", Red, 1.5f); break;
                case Happening.Stashed: Say(driverNews, Car.Spots[n].Name.ToUpperInvariant() + "  ·  " + (s.Left == 0 ? "NONE OF IT SHOWS" : s.Left + " still in plain sight"), Green, 2f); break;
                case Happening.Thrown: Say(driverNews, "OUT IT GOES  ·  " + (n >= Rules.Pieces ? "that was the last one" : Rules.Pieces - n + " more"), Green, 2f); break;
                case Happening.Splash: if (n == 1 && s.Outcome == 0) { Say(officerNews, "DID SOMETHING JUST FALL IN THE RIVER?", Gold, 2f); Say(driverNews, "THEY HEARD THE SPLASH", Red, 2f); } break;
                case Happening.Noise: Say(officerNews, "WHAT WAS THAT?", Gold, 2f); Say(driverNews, "THEY HEARD THAT", Red, 2f); break;
                case Happening.Honk: Say(officerNews, "DID THEY JUST HONK AT ME?", Gold, 2.5f); Say(driverNews, "THE HORN!", Red, 2.5f); break;
                case Happening.Asked: Speak(Talk.Topics[s.Topic].Ask, true, 3.2f); break;
                case Happening.Stalled: Speak(Talk.Stalls[n % Talk.Stalls.Length], false, 2f); break;
                case Happening.Right: Answer(s, true); Say(officerNews, "Fine. Write it down.", Color.white, 1.6f); break;
                case Happening.Wrong: Answer(s, false); Say(officerNews, "THAT DOESN'T ADD UP  ·  suspicion up", Gold, 2.5f); Say(driverNews, "THAT WASN'T YOUR STORY", Red, 2.5f); break;
                case Happening.Silent: Speak("...", false, 1.6f); Say(officerNews, "NO ANSWER  ·  suspicion up", Gold, 2.5f); Say(driverNews, "YOU SAID NOTHING", Red, 2.5f); break;
                case Happening.WroteDown:
                    if (s.Step == Step.Papers) { Say(officerNews, "RUN THEIR PAPERS  ·  at your car", Gold, 4f); Say(driverNews, "THEY'RE OFF TO CHECK YOUR PAPERS", Green, 3f); }
                    else if (n == Rules.Questions - 1) { Say(officerNews, "ONE MORE ANSWER, AND YOU KEEP THE CAR", Gold, 3f); Say(driverNews, "ONE MORE ANSWER, AND THEY KEEP THE CAR", Red, 3f); }
                    break;
                case Happening.PapersDone: Say(officerNews, "PAPERS CHECK OUT  ·  sadly", Gold, 3f); Say(driverNews, "THEY'RE COMING BACK", Red, 2.5f); break;
                case Happening.LookThere: Speak(Talk.LookThere[Mathf.Clamp(n, 0, Talk.LookThere.Length - 1)], false, 2.2f); Say(driverNews, "THEY FELL FOR IT  ·  QUICK", Green, 1.7f); officerNews.Left = 0f; break;
                case Happening.Slap: Say(driverNews, "THEY SLAMMED THE ROOF" + (n > 0 ? "  ·  " + n + " seconds less" : ""), Red, 1.5f); if (n > 0) Say(officerNews, n + " SECONDS LESS TO THINK", Green, 1.5f); break;
                case Happening.Pressed: Speak("Try that again. " + Talk.Topics[s.Topic].Ask, true, 2.4f); Say(driverNews, "THE ANSWERS MOVED  ·  and no more stalling", Red, 2.5f); break;
                case Happening.Warning: Say(driverNews, signs[n].Before, Gold, Rules.Warning((Nuisance)n)); break;
                case Happening.Trouble: Say(driverNews, signs[n].Now, Green, 3f); break;
                case Happening.TroubleOver: driverNews.Left = 0f; if (s.Phase == Phase.Stop) Say(driverNews, "THEY'RE BACK", Red, 1.5f); break;
                case Happening.HatHop: Say(officerNews, "OH, COME ON", Gold, 1.5f); break;
                case Happening.Spotted: Say(officerNews, "WHAT HAVE YOU GOT THERE?  ·  keep looking at it", Red, 2f); break;
                case Happening.LookBegins:
                    Speak(n == 1 ? "That's it. Hands on the wheel, I'm having a look." : "That's not true, is it? I'm having a look.", true, 3f);
                    Say(officerNews, "OPEN " + (s.Budget == 1 ? "ONE THING" : "TWO THINGS") + "  ·  lean in at a window", Gold, 4f);
                    if (s.Left == 0) Say(driverNews, "STAY CALM  ·  press on the heartbeat", Gold, 4f); else driverNews.Left = 0f;
                    break;
                case Happening.Empty: Say(officerNews, "NOTHING IN THERE", UI.Muted, 1.6f); Say(driverNews, "NOTHING IN THERE", Green, 1.6f); break;
                case Happening.LookOver: Speak("Fine. Where were we?", true, 2f); Say(driverNews, "THEY'RE DONE  ·  for now", Green, 2f); break;
                case Happening.Sniff:
                    int zone = Mathf.Clamp(n, 0, 3);
                    Say(officerNews, "WOOF  ·  " + zones[zone], zone == 3 ? UI.Muted : Green, 4f);
                    Say(driverNews, zone == 3 ? "THE DOG SMELLS NOTHING" : "THE DOG SMELLS SOMETHING", zone == 3 ? Green : Red, 2.5f);
                    break;
                case Happening.Missed: missed = 0.45f; break;
                case Happening.Flinch: Say(officerNews, "THEY FLINCHED  ·  you're " + (s.Warm > 0.6f ? "very close" : s.Warm > 0.2f ? "getting warm" : "nowhere near"), s.Warm > 0.2f ? Green : Blue, 4f); Say(driverNews, "YOU FLINCHED", Red, 2f); break;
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
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                edges.Clear();
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool cop = p == s.Cop, right = part.Value.x > 0f, mouse = p == 0 || Controls.SoloMachine;
                if (!Ending(s, v, cop))
                {
                    if (s.Phase == Phase.Hide) { if (cop) DrawTools(s, v, mouse); else DrawHide(s, v, p, right, mouse); }
                    else { if (cop) DrawOfficer(s, v, p, right, mouse); else DrawDriver(s, v, p, right, mouse); Speech(s, v); }
                    var news = cop ? officerNews : driverNews;
                    if (news.Left > 0f) UI.Text(new Rect(v.x, 258f, v.width, 46f), news.What, v.width < 1000f ? 26 : 30, UI.Alpha(news.Color, Mathf.Clamp01(news.Left * 2f)), TextAnchor.MiddleCenter, true, 2);
                }
                Role(v, p, right, cop ? "THE OFFICER" : "THE DRIVER", cop ? "Catch them, or finish your questions" : "Hide it, then lose it in the river");
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.043f, 0.047f, 0.102f, 1f));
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
        static void Prompt(Vector2 mid, string key, string what, float low = 62f) => UI.Text(new Rect(mid.x - 460f, mid.y + low, 920f, 40f), UI.Colored(key, Gold) + "  " + what, 26, Color.white, TextAnchor.MiddleCenter, true, 2);
        static void Progress(Vector2 mid, string what, float t, Color c, float low = 112f)
        {
            UI.Bar(new Rect(mid.x - 170f, mid.y + low, 340f, 22f), t, c);
            UI.Text(new Rect(mid.x - 460f, mid.y + low + 26f, 920f, 34f), what, 24, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        static string Into(int spot)
        {
            string name = Car.Spots[spot].Name.ToUpperInvariant();
            return name.StartsWith("UNDER") ? name : (spot == Car.Visor || spot == Car.Mirror ? "BEHIND THE " : spot == Car.Bear ? "INTO " : "INTO THE ") + name;
        }

        /// <summary>A triangle that points up (0), right (1), down (2) or left (3).</summary>
        static void Arrow(Vector2 mid, float size, int way, Color c)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(way * 90f, mid * UI.Scale);
            UI.Triangle(new Rect(mid.x - size * 0.6f, mid.y - size * 0.5f, size * 1.2f, size), c);
            GUI.matrix = was;
        }

        /// <summary>Whoever spoke last, in quotation marks, for both to read.</summary>
        void Speech(CauseState s, Rect v)
        {
            if (saidLeft <= 0f || said == "") return;
            var c = Color.Lerp(Make.PlayerColors[byOfficer ? s.Cop : 1 - s.Cop], Color.white, 0.45f);
            int size = v.width < 1000f ? 30 : 36;
            string text = "“" + said + "”";
            float wide = Mathf.Min(v.width - 40f, UI.Measure(text, size, true) + 48f);
            var r = new Rect(v.center.x - wide / 2f, 196f, wide, 56f);
            UI.Panel(r, new Color(0.043f, 0.047f, 0.102f, 0.80f * Mathf.Clamp01(saidLeft * 3f)));
            UI.Text(r, text, size, UI.Alpha(c, Mathf.Clamp01(saidLeft * 3f)), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>How suspicious the officer is. When it's full they have a look without being lied to.</summary>
        static void Suspicion(CauseState s, Rect v, bool cop)
        {
            float wide = Mathf.Min(420f, v.width - 420f), x = v.center.x - wide / 2f, y = 158f;
            var c = Color.Lerp(Gold, Red, Mathf.InverseLerp(0.5f, 0.95f, s.Suspicion));
            UI.Text(new Rect(x - 200f, y - 32f, wide + 400f, 28f), (cop ? "YOUR" : "THEIR") + " SUSPICION  ·  full means a look", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            UI.Bar(new Rect(x, y, wide, 20f), s.Suspicion, c);
        }

        // ---------------------------------------------------------------- before the stop

        void DrawHide(CauseState s, Rect v, int p, bool right, bool mouse)
        {
            int left = s.Left;
            UI.Text(new Rect(v.x, 140f, v.width, 56f), left > 0 ? "HIDE IT  ·  " + left + " STILL IN PLAIN SIGHT" : "NONE OF IT SHOWS", v.width < 1000f ? 34 : 40, left > 0 ? Gold : Green, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(v.x, 194f, v.width, 34f), "The police are on their way. Remember what you put where.", v.width < 1000f ? 20 : 23, Color.white, TextAnchor.MiddleCenter, false, 1);
            Hands(s, v, p, mouse);
            if (s.DriverReady) UI.Text(new Rect(v.x, UI.H - 116f, v.width, 40f), "READY  ·  waiting for the officer", 26, Green, TextAnchor.MiddleCenter, true, 2);
            else UI.Text(new Rect(v.x, UI.H - 116f, v.width, 40f), UI.Colored(Controls.Say(mouse ? "SPACE" : "R SHIFT"), Gold) + "  ready", 24, Color.white, TextAnchor.MiddleCenter, true, 2);
            Story(s, v, right);
        }

        /// <summary>What the driver's hands do or could do, and where to go next.</summary>
        void Hands(CauseState s, Rect v, int p, bool mouse)
        {
            var d = s.Driver;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string use = Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER");
            void Note(string what, Color c) => UI.Text(new Rect(v.x, mid.y + 62f, v.width, 40f), what, 24, c, TextAnchor.MiddleCenter, true, 2);
            Dot(mid);
            if (d.Startled > 0f) UI.Text(new Rect(v.x, mid.y - 90f, v.width, 60f), "!", 64, Red, TextAnchor.MiddleCenter, true, 3);
            else if (d.Doing == Job.Throw) Progress(mid, "OUT OF THE WINDOW", d.Progress, Green, 78f);
            else if (d.Doing == Job.Stash) Progress(mid, Into(d.Which), d.Progress, Green, 78f);
            else if (d.Doing == Job.Take) Progress(mid, d.Which >= StopSim.LooseAim ? "TAKING IT" : "GETTING IT OUT", d.Progress, Gold, 78f);
            else if (d.Low > 0.5f) Note(d.Holding ? "HOLDING IT DOWN IN YOUR LAP" : "HANDS IN YOUR LAP", UI.Muted);
            else if (d.Aim == StopSim.OutAim) Prompt(mid, use, "throw it out of the window");
            else if (d.Aim >= StopSim.LooseAim) Prompt(mid, use, "take it");
            else if (d.Aim >= 0)
            {
                var spot = Car.Spots[d.Aim];
                string name = spot.Name.ToLowerInvariant(), more = spot.Loud >= 0.25f && s.Phase != Phase.Hide && !s.Interrupted ? "  ·  " + UI.Colored("noisy", Red) : spot.Hard ? "  ·  slow" : "";
                int room = spot.Holds - s.Inside[d.Aim];
                if (!d.Holding) Prompt(mid, use, "get it out: " + name + (s.Inside[d.Aim] > 1 ? " (" + s.Inside[d.Aim] + ")" : "") + more);
                else if (room > 0) Prompt(mid, use, name + (room > 1 ? " (room for " + room + ")" : "") + more);
                else Note(spot.Name + ": that's full", UI.Muted);
            }
            else if (d.Holding && s.Phase == Phase.Stop && !s.WindowsDown) Note("The far window opens with their first question", UI.Muted);

            if (d.Low > 0.5f) return;
            if (d.Holding)
            {
                if (s.CanThrow) { if (d.Aim != StopSim.OutAim) Point(p, v, Car.FarWindow, "OUT OF THE WINDOW", UI.Alpha(Green, 0.95f), true); }
                else if (s.Phase == Phase.Hide) for (int i = 0; i < Car.Spots.Length; i++) if (s.Free(i) && i != d.Aim) Point(p, v, Car.Spots[i].At + Vector3.up * 0.06f, Car.Spots[i].Name, UI.Alpha(Green, 0.75f), false);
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
                if (aim != d.Aim) Point(p, v, at + Vector3.up * 0.09f, open ? "" : Car.Spots[i].Name, UI.Alpha(Gold, 0.9f), false);
            }
            if (next >= 0 && !any) Point(p, v, StopSim.Place(next) + Vector3.up * 0.09f, open ? "MORE OF IT" : Car.Spots[next].Name, UI.Alpha(Gold, 0.9f), true);
        }

        /// <summary>A note with what they have to remember.</summary>
        static void Story(CauseState s, Rect v, bool right)
        {
            // Down the side of a whole screen; in two columns below the middle of half a one.
            const float column = 330f, row = 50f;
            int across = v.width < 1000f ? 2 : 1, down = (Talk.Topics.Length + across - 1) / across;
            float wide = column * across, high = 74f + row * down;
            var r = across == 2 ? new Rect(v.center.x - wide / 2f, UI.H - high - 128f, wide, high) : new Rect(right ? v.x + 26f : v.xMax - wide - 26f, UI.H - high - 150f, wide, high);
            UI.Panel(new Rect(r.x + 5f, r.y + 7f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
            UI.Panel(r, Paper);
            UI.Text(new Rect(r.x, r.y + 12f, r.width, 34f), "YOUR STORY", 24, Pencil, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(r.x, r.y + 40f, r.width, 24f), "Remember it. They will ask.", 16, Color.Lerp(Pencil, Paper, 0.25f), TextAnchor.MiddleCenter, false, 0);
            for (int i = 0; i < Talk.Topics.Length; i++)
            {
                float x = r.x + i / down * column, y = r.y + 68f + i % down * row;
                UI.Fill(new Rect(x + 18f, y + row - 4f, column - 36f, 1.5f), new Color(0.35f, 0.5f, 0.75f, 0.35f));
                UI.Text(new Rect(x + 20f, y, column - 40f, 18f), Talk.Topics[i].Fact, 14, Color.Lerp(Pencil, Paper, 0.35f), TextAnchor.MiddleLeft, false, 0);
                UI.Text(new Rect(x + 20f, y + 15f, column - 40f, 30f), Talk.Topics[i].Answers[s.Story[i]], 23, new Color(0.10f, 0.20f, 0.46f), TextAnchor.MiddleLeft, true, 0);
            }
        }

        /// <summary>The officer's three things to bring.</summary>
        static void DrawTools(CauseState s, Rect v, bool mouse)
        {
            UI.Text(new Rect(v.x, 170f, v.width, 56f), "WHAT ARE YOU BRINGING?", v.width < 1000f ? 36 : 44, Gold, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(v.x, 226f, v.width, 34f), "Up on the bridge, somebody is stuffing things into their car.", v.width < 1000f ? 20 : 24, Color.white, TextAnchor.MiddleCenter, false, 1);
            float gap = 18f, wide = Mathf.Min(330f, (v.width - 60f - gap * 2f) / 3f), x = v.center.x - (wide * 3f + gap * 2f) / 2f, y = 650f;
            for (int i = 0; i < 3; i++)
            {
                bool on = (int)s.Tool == i;
                var r = new Rect(x + i * (wide + gap), on ? y - 14f : y, wide, 200f);
                if (on) UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), s.OfficerReady ? Green : Gold);
                UI.Panel(r, on ? new Color(0.137f, 0.169f, 0.361f, 0.97f) : Ink);
                UI.Text(new Rect(r.x, r.y + 18f, r.width, 44f), tools[i].Name, 30, on ? Gold : Color.white, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x + 18f, r.y + 68f, r.width - 36f, 116f), tools[i].What, v.width < 1000f ? 20 : 23, on ? Color.white : UI.Muted, TextAnchor.UpperCenter, false, 1);
            }
            string keys = Controls.Say(mouse ? "A  D" : "ARROWS"), go = Controls.Say(mouse ? "SPACE" : "R SHIFT");
            UI.Text(new Rect(v.x, 882f, v.width, 40f), s.OfficerReady ? UI.Colored("READY", Green) + "  ·  waiting for the driver" : UI.Colored(keys, Gold) + "  choose     " + UI.Colored(go, Gold) + "  ready", 26, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the driver

        void DrawDriver(CauseState s, Rect v, int p, bool right, bool mouse)
        {
            var d = s.Driver;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            Suspicion(s, v, false);
            if (s.Phase == Phase.Look)
            {
                if (!s.Settling) { DrawNerves(s, v, mid, mouse); return; }
                if (s.Left > 0)
                {
                    UI.Vignette(v, new Color(0.7f, 0f, 0f, 0.45f + 0.2f * UI.Pulse(9f)));
                    UI.Text(new Rect(v.x, 300f, v.width, 60f), "GET RID OF IT!", 46, Color.Lerp(Red, Color.white, 0.3f * UI.Pulse(12f)), TextAnchor.MiddleCenter, true, 3);
                    UI.Bar(new Rect(mid.x - 170f, 364f, 340f, 18f), 1f - s.LookFor / Rules.WindowsDown, Red);
                }
                Hands(s, v, p, mouse);
                Goods(s, v, right);
                return;
            }

            bool free = s.Watching < 0.25f, seen = s.Sure > 0.02f;
            if (seen) UI.Vignette(v, new Color(1f, 0.1f, 0.05f, 0.12f + 0.6f * s.Sure));
            else if (s.Interrupted || s.Blind) UI.Vignette(v, new Color(0.1f, 0.8f, 0.3f, 0.10f));

            // An eye that opens when they look, and fills up while they see something.
            if (s.Since > Rules.GetOut)
            {
                var at = new Vector2(v.center.x, 338f);
                var c = seen ? Color.Lerp(Red, Color.white, 0.3f * UI.Pulse(12f)) : free ? UI.Alpha(Green, 0.9f) : Gold;
                Eye(at, free ? 0.12f : 1f, s.Sure, c);
                UI.Text(new Rect(at.x - 300f, at.y + 32f, 600f, 34f), seen ? "THEY SEE IT  ·  " + Controls.Say(mouse ? "C" : "H") + " covers it" : free ? "THEY'RE NOT LOOKING" : "THEY'RE WATCHING YOU", 22, c, TextAnchor.MiddleCenter, true, 2);
            }

            Hands(s, v, p, mouse);
            Question(s, v, mouse);
            Goods(s, v, right);
            Tools(v, right,
                ("COVER", Controls.Say(mouse ? "C" : "H"), 1f, "", d.Low > 0.5f),
                ("LOOK!", Controls.Say(mouse ? "SPACE" : "R SHIFT"), d.LooksLeft == 0 ? 0f : 1f - d.LookWait / Rules.LookWait, d.LooksLeft == 0 ? "NONE" : "× " + d.LooksLeft, s.Officer.LookAway > 0f));
        }

        static void Eye(Vector2 at, float open, float fill, Color c)
        {
            float w = 46f, h = Mathf.Max(3f, 25f * open);
            UI.Glow(new Rect(at.x - w * 1.6f, at.y - h * 1.8f, w * 3.2f, h * 3.6f), UI.Alpha(c, 0.25f * open));
            UI.Circle(new Rect(at.x - w, at.y - h, w * 2f, h * 2f), new Color(0.043f, 0.047f, 0.102f, 0.9f));
            UI.Circle(new Rect(at.x - w + 3f, at.y - h + 3f, w * 2f - 6f, Mathf.Max(1f, h * 2f - 6f)), UI.Alpha(c, 0.35f));
            if (open < 0.5f) return;
            UI.Circle(at, 9f + 13f * fill, c);
            UI.Circle(at, 6f, new Color(0.043f, 0.047f, 0.102f, 1f));
        }

        /// <summary>The question, and what could be said to it.</summary>
        static void Question(CauseState s, Rect v, bool mouse)
        {
            if (s.Step != Step.Answer) return;
            var topic = Talk.Topics[s.Topic];
            float wide = Mathf.Min(860f, v.width - 50f), high = 212f;
            var r = new Rect(v.center.x - wide / 2f, UI.H - high - 178f, wide, high);
            UI.Panel(r, Ink);
            bool holds = s.Speaking > 0f || s.Interrupted;
            UI.Text(new Rect(r.x + 20f, r.y + 10f, r.width - 40f, 36f), "“" + topic.Ask + "”", 26, Color.Lerp(Make.PlayerColors[s.Cop], Color.white, 0.45f), TextAnchor.MiddleCenter, true, 1);
            UI.Bar(new Rect(r.x + 24f, r.y + 50f, r.width - 48f, 14f), s.AnswerLeft / (Rules.AnswerTime + (s.Stalled ? Rules.StallTime : 0f)), s.Interrupted ? Blue : s.AnswerLeft < 3f ? Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(12f)) : Gold);
            string[] keys = mouse ? new[] { "A", "W", "D", "S" } : new[] { "Left", "Up", "Right", "Down" };
            string Letter(int i) => mouse ? Controls.Say(keys[i]) : Controls.Moved(keys[i]); // an arrow is drawn
            int[] ways = { 3, 0, 1 };
            float each = (r.width - 48f - 24f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 24f + i * (each + 12f), r.y + 76f, each, 76f);
                UI.Panel(b, holds ? new Color(0.137f, 0.169f, 0.361f, 0.9f) : UI.Raised);
                Key(new Vector2(b.x + 28f, b.center.y), Letter(i), ways[i], holds);
                string a = topic.Answers[s.Options[i]];
                UI.Text(new Rect(b.x + 52f, b.y, b.width - 58f, b.height), a, each < 260f ? a.Length > 13 ? 18 : 21 : 25, holds ? UI.Muted : Color.white, TextAnchor.MiddleCenter, true, 1);
            }
            var low = new Rect(r.x + 24f, r.y + 160f, r.width - 48f, 44f);
            if (s.Interrupted) UI.Text(low, "NOBODY IS LISTENING RIGHT NOW", 22, Blue, TextAnchor.MiddleCenter, true, 1);
            else if (s.Stalled) UI.Text(low, "No more stalling", 20, UI.Muted, TextAnchor.MiddleCenter, false, 1);
            else
            {
                Key(new Vector2(low.center.x - 178f, low.center.y), Letter(3), 2, holds);
                UI.Text(new Rect(low.center.x - 150f, low.y, 380f, low.height), "“Sorry, what?”  ·  stall for time, once", 21, holds ? UI.Muted : Color.white, TextAnchor.MiddleLeft, true, 1);
            }
        }

        static void Key(Vector2 mid, string letter, int way, bool dim)
        {
            var r = new Rect(mid.x - 17f, mid.y - 17f, 34f, 34f);
            UI.Panel(r, dim ? UI.Alpha(Gold, 0.35f) : Gold, true);
            if (letter == null) Arrow(mid, 17f, way, UI.Ink); else UI.Text(r, letter, UI.Fits(letter, 31f, 22), UI.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>Every piece: in the river, put away, in hand, or for all to see.</summary>
        static void Goods(CauseState s, Rect v, bool right)
        {
            const float w = 34f, h = 26f, gap = 7f;
            float all = Rules.Pieces * (w + gap) - gap, x = right ? v.xMax - 30f - all : v.x + 30f, y = UI.H - 84f;
            int left = s.Left, hidden = s.Hidden, lie = left - (s.Driver.Holding ? 1 : 0);
            UI.Text(new Rect(x, y - 36f, all, 28f), lie > 0 ? lie + " IN PLAIN SIGHT" : Rules.Pieces - s.Gone + " STILL IN THE CAR", 19, lie > 0 ? Red : Gold, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 1);
            for (int i = 0; i < Rules.Pieces; i++)
            {
                bool gone = i < s.Gone, away = !gone && i < s.Gone + hidden, held = !gone && !away && s.Driver.Holding && i == s.Gone + hidden;
                var r = new Rect(x + i * (w + gap), y, w, h);
                if (!gone && !away) UI.Panel(new Rect(r.x - 3f, r.y - 3f, w + 6f, h + 6f), Color.Lerp(held ? Gold : Red, Color.white, 0.4f * UI.Pulse(8f)), true);
                UI.Panel(r, gone ? new Color(0.09f, 0.19f, 0.49f, 0.75f) : new Color(1f, 0.76f, 0.10f, away ? 0.8f : 1f), true);
                if (gone) { UI.Tick(r.center, 24f, Green); continue; }
                UI.Fill(new Rect(r.x + w * 0.43f, r.y + 2f, w * 0.14f, h - 4f), new Color(1f, 0.90f, 0.63f, 0.85f));
                UI.Fill(new Rect(r.x + 2f, r.y + h * 0.41f, w - 4f, h * 0.18f), new Color(1f, 0.90f, 0.63f, 0.85f));
            }
        }

        /// <summary>A look into their things, for whoever sits and sweats: a ring that closes in on every heartbeat.</summary>
        void DrawNerves(CauseState s, Rect v, Vector2 mid, bool mouse)
        {
            var d = s.Driver;
            float racing = Mathf.InverseLerp(Rules.BeatSlow, Rules.BeatFast, d.BeatLasts), late = Mathf.Repeat(d.Beat + 0.5f, 1f);
            UI.Vignette(v, new Color(0.5f, 0f, 0f, 0.25f + 0.35f * (1f - d.Nerve) + 0.25f * Mathf.Exp(-late * 6f)));
            var at = new Vector2(mid.x, UI.H - 262f);
            float big = 50f + 9f * Mathf.Exp(-late * 7f);
            bool hot = Mathf.Abs(d.Beat - 0.5f) * d.BeatLasts < Rules.BeatWindow;
            var c = d.Flinching > 0f || missed > 0f ? Red : hot ? Color.Lerp(Green, Color.white, 0.3f) : new Color(1f, 0.45f, 0.42f);
            // The ring meets the heart at the beat.
            float to = d.Beat < 0.5f ? (0.5f - d.Beat) * 2f : 0f;
            if (to > 0f) Ring(at, 58f + 120f * to, UI.Alpha(Color.white, 0.75f * (1f - to)));
            Ring(at, 58f, UI.Alpha(c, 0.9f));
            UI.Heart(at, big * 1.35f, c);
            UI.Text(new Rect(v.x, at.y + 72f, v.width, 40f), d.Flinching > 0f ? "YOU FLINCHED  ·  they saw it" : UI.Colored(Controls.Say(mouse ? "CLICK" : "ENTER"), Gold) + "  on the beat, to keep a straight face", 24, d.Flinching > 0f ? Red : Color.white, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(mid.x - 170f, at.y + 114f, 340f, 20f), d.Nerve, Color.Lerp(Red, Green, d.Nerve));
            UI.Text(new Rect(mid.x - 170f, at.y + 134f, 340f, 28f), "YOUR NERVES", 17, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            if (racing > 0.45f) UI.Text(new Rect(v.x, 338f, v.width, 40f), racing > 0.8f ? "RIGHT ON TOP OF IT" : "TOO CLOSE", 28, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(9f)), TextAnchor.MiddleCenter, true, 2);
            Looks(s, v, 398f);
        }

        static void Ring(Vector2 at, float r, Color c)
        {
            const int n = 44;
            for (int i = 0; i < n; i++) { float a = i * 2f * Mathf.PI / n; UI.Circle(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 3.2f, c); }
        }

        /// <summary>How many more things the officer may open, and for how long.</summary>
        static void Looks(CauseState s, Rect v, float y)
        {
            UI.Bar(new Rect(v.center.x - 130f, y - 12f, 260f, 12f), 1f - Mathf.InverseLerp(Rules.WindowsDown, Rules.LookSeconds, s.LookFor), Gold);
            UI.Text(new Rect(v.x, y + 2f, v.width, 28f), s.Budget == 0 ? "THAT'S ALL" : s.Budget == 1 ? "ONE THING LEFT TO OPEN" : "TWO THINGS LEFT TO OPEN", 19, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            for (int i = 0; i < s.Budget; i++) Eye(new Vector2(v.center.x + (i - (s.Budget - 1) / 2f) * 102f, y + 58f), 0.62f, 0f, Gold);
        }

        // ---------------------------------------------------------------- the officer

        void DrawOfficer(CauseState s, Rect v, int p, bool right, bool mouse)
        {
            var o = s.Officer;
            var mid = new Vector2(v.center.x, UI.H / 2f);
            string tap = Controls.Say(mouse ? "CLICK" : "ENTER"), use = Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER");
            Suspicion(s, v, true);
            if (s.Phase == Phase.Look) { DrawLook(s, v, mid, mouse); return; }
            if (s.Since < Rules.GetOut) return;

            float glare = CauseRoad.Glare(s);
            if (glare > 0.05f)
            {
                UI.Fill(v, new Color(1f, 0.94f, 0.81f, 0.92f * glare));
                UI.Text(new Rect(v.x, mid.y - 30f, v.width, 60f), "BLINDED BY HEADLIGHTS", 38, new Color(0.25f, 0.2f, 0.1f, glare), TextAnchor.MiddleCenter, true, 0);
                return;
            }
            if (s.Trouble == Nuisance.Radio) { Call(s, v, mid, mouse); return; }
            if (o.LookAway > 0f) { UI.Text(new Rect(v.x, mid.y - 130f, v.width, 60f), "WHERE?!", 48, Gold, TextAnchor.MiddleCenter, true, 3); return; }

            if (s.Sure > 0.02f)
            {
                var c = Color.Lerp(Red, Color.white, 0.3f * UI.Pulse(12f));
                UI.Bar(new Rect(mid.x - 130f, mid.y - 84f, 260f, 20f), s.Sure, c);
                UI.Text(new Rect(mid.x - 400f, mid.y - 120f, 800f, 34f), "IS THAT WHAT I THINK IT IS?", 24, c, TextAnchor.MiddleCenter, true, 2);
            }
            Dot(mid);

            if (s.Trouble == Nuisance.Hat)
            {
                if (s.Reach == Reach.Hat) Prompt(mid, tap, "pick up your hat");
                Point(p, v, new Vector3(s.HatAt.x, 0.3f, s.HatAt.y), "YOUR HAT", Gold, true);
                Task(v, "YOUR HAT BLEW OFF", "Get it back. You can't do this without it.", Red);
            }
            else if (s.Trouble == Nuisance.Siren)
            {
                if (s.Reach == Reach.Switch) { Prompt(mid, use, "switch it off"); if (o.Progress > 0f) Progress(mid, "SWITCHING IT OFF", o.Progress, Gold); }
                else Point(p, v, new Vector3(Car.CruiserDoor.x + 0.3f, 1.3f, Car.CruiserDoor.y), "SWITCH", Red, true);
                Task(v, "YOUR SIREN IS STUCK", s.Tool == Tool.Headset ? "Your headset can switch it off from here" : "Switch it off at your car", Red);
            }
            else
            {
                string key = "";
                switch (s.Step)
                {
                    case Step.Ask:
                        Task(v, "QUESTION " + (s.Answered + 1) + " OF " + Rules.Questions, s.Reach == Reach.Ask ? "" : "Go up to the driver's window", Gold);
                        if (s.Reach == Reach.Ask) key = "ask: “" + Talk.Topics[s.Topic].Ask + "”"; else Point(p, v, new Vector3(-0.95f, 1.35f, Car.Window.z), "THEIR WINDOW", Gold, true);
                        if (key != "") Prompt(mid, tap, key);
                        break;
                    case Step.Answer:
                        Task(v, "WAIT FOR THE ANSWER", "And keep an eye on their hands", Gold);
                        if (s.Thinking) UI.Bar(new Rect(v.center.x - 170f, UI.H - 246f, 340f, 14f), s.AnswerLeft / (Rules.AnswerTime + (s.Stalled ? Rules.StallTime : 0f)), Gold);
                        break;
                    case Step.Write: Task(v, "WRITING IT DOWN", "", Gold); Progress(mid, "", 1f - s.Writing / Rules.WriteTime, Color.white); break;
                    case Step.Papers:
                        if (s.Reach != Reach.Papers) Task(v, "RUN THEIR PAPERS", "At the computer in your car", Gold);
                        if (s.Reach == Reach.Papers) { Prompt(mid, use, "check their papers"); Progress(mid, s.Papers > 0f ? "CHECKING  ·  what's typed in stays" : "", s.Papers, Gold); }
                        else Point(p, v, new Vector3(Car.CruiserDoor.x + 0.3f, 1.3f, Car.CruiserDoor.y), "YOUR CAR", Gold, true);
                        break;
                }
            }
            bool near = Car.Gap(o.At) < Rules.SlapReach;
            Tools(v, right,
                ("SLAM", Controls.Say(mouse ? "SPACE" : "R SHIFT"), 1f - o.SlapWait / Rules.SlapWait, o.SlapWait > 0f ? "" : !near ? "TOO FAR" : s.Thinking ? "-" + Rules.SlapShaves + " s" : "THE ROOF", o.SlapAgo < 0.4f),
                ("AGAIN!", Controls.Say(mouse ? "R" : "U"), 1f - o.PressWait / Rules.PressWait, o.PressWait > 0f ? "" : s.CanPress ? "PRESS" : "NOT NOW", o.PressAgo < 0.4f),
                ("BEND", Controls.Say(mouse ? "C" : "H"), 1f, "", o.Low > 0.5f));
        }

        static void Task(Rect v, string what, string how, Color c)
        {
            UI.Text(new Rect(v.x, UI.H - 226f, v.width, 46f), what, v.width < 1000f ? 30 : 34, c, TextAnchor.MiddleCenter, true, 2);
            if (how != "") UI.Text(new Rect(v.x, UI.H - 182f, v.width, 36f), how, 23, Color.white, TextAnchor.MiddleCenter, false, 1);
        }

        /// <summary>The radio wants a code back, arrow by arrow.</summary>
        static void Call(CauseState s, Rect v, Vector2 mid, bool mouse)
        {
            UI.Vignette(v, new Color(0.043f, 0.047f, 0.102f, 0.75f));
            float each = Mathf.Min(92f, (v.width - 60f) / Rules.CallLength), from = mid.x - each * (s.CodeLong - 1) / 2f;
            UI.Text(new Rect(v.x, mid.y - 190f, v.width, 56f), "ANSWER YOUR RADIO", 40, Blue, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(v.x, mid.y - 134f, v.width, 36f), "Repeat the code  ·  " + UI.Colored(Controls.Say(mouse ? "W A S D" : "ARROWS"), Gold), 25, Color.white, TextAnchor.MiddleCenter, true, 2);
            for (int i = 0; i < s.CodeLong; i++)
            {
                bool done = i < s.CodeAt, next = i == s.CodeAt;
                var at = new Vector2(from + i * each, mid.y - 30f);
                float size = each * (next ? 0.44f : 0.38f);
                if (next) UI.Panel(new Rect(at.x - size - 4f, at.y - size - 4f, size * 2f + 8f, size * 2f + 8f), Gold);
                UI.Panel(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), done ? new Color(0.10f, 0.32f, 0.17f, 0.95f) : Ink);
                Arrow(at, size, s.Code[i], done ? Green : next ? Color.white : UI.Muted);
            }
            UI.Bar(new Rect(mid.x - 170f, mid.y + 44f, 340f, 16f), 1f - s.TroubleFor / Rules.CallGivesUp, Blue);
        }

        /// <summary>They lied, or it looked like it. One thing to open, and a face to watch.</summary>
        void DrawLook(CauseState s, Rect v, Vector2 mid, bool mouse)
        {
            var o = s.Officer;
            if (s.Settling) { Task(v, "HAVE A LOOK", "The windows are coming down", Gold); return; }
            Dot(mid);
            Looks(s, v, 318f);
            if (o.Aim >= 0)
            {
                var spot = Car.Spots[o.Aim];
                string name = spot.Name.ToUpperInvariant();
                if (CauseState.Has(s.Opened, o.Aim)) UI.Text(new Rect(v.x, mid.y + 46f, v.width, 40f), name + "  ·  nothing in there", 25, UI.Muted, TextAnchor.MiddleCenter, true, 2);
                else
                {
                    UI.Text(new Rect(v.x, mid.y + 40f, v.width, 42f), name, 32, Color.white, TextAnchor.MiddleCenter, true, 2);
                    if (o.Progress > 0f) Progress(mid, spot.Hard ? "TAKING IT APART" : "LOOKING", o.Progress, Gold);
                    else if (s.Budget > 0) Prompt(mid, Controls.Say(mouse ? "HOLD CLICK" : "HOLD ENTER"), spot.Hard ? "take it apart  ·  slow" : "open it", 80f);
                }
            }
            else if (o.Lean.magnitude < 0.2f) Task(v, "LEAN IN AT A WINDOW", "Walk right up to it and look inside", Gold);
            if (s.SniffSaid >= 0) UI.Text(new Rect(v.x, UI.H - 146f, v.width, 36f), "The dog says: " + zones[Mathf.Clamp(s.SniffSaid, 0, 3)].ToLowerInvariant(), 23, s.SniffSaid == 3 ? UI.Muted : Green, TextAnchor.MiddleCenter, true, 2);
            if (s.Driver.Flinching > 0f) UI.Vignette(v, new Color(0.2f, 1f, 0.4f, 0.25f * Mathf.Clamp01(s.Driver.Flinching)));
            else if (o.Aim < 0 && o.Lean.magnitude >= 0.2f) UI.Text(new Rect(v.x, UI.H - 186f, v.width, 36f), "Look for what sits crooked, and watch their face", 22, UI.Alpha(Color.white, 0.8f), TextAnchor.MiddleCenter, false, 1);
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
            if (seen) UI.Fang(new Rect(p.x - 8f, p.y - 6f, 16f, 12f), c);
            else
            {
                bool east = q.x > 0.5f;
                for (int i = 0; i < edges.Count; i++) if ((edges[i].x > v.center.x) == east && Mathf.Abs(edges[i].y - p.y) < 30f) { p.y = edges[i].y + 30f; i = -1; }
                edges.Add(p);
                p.x = east ? v.xMax - 24f : v.x + 24f;
                Arrow(p, 14f, east ? 1 : 3, c);
                UI.Text(new Rect(east ? p.x - 254f : p.x + 14f, p.y - 16f, 240f, 32f), name, 18, UI.Alpha(Color.Lerp(c, Color.white, 0.4f), c.a), east ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
                return;
            }
            if (name != "") UI.Text(new Rect(p.x - 120f, p.y - 36f, 240f, 28f), name, 18, UI.Alpha(Color.Lerp(c, Color.white, 0.4f), c.a), TextAnchor.MiddleCenter, true, 2);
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
                UI.Text(new Rect(r.x, r.y + (t.note == "" ? 30f : 14f), size, 34f), t.name, 18, can || t.on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                if (t.note != "") UI.Text(new Rect(r.x, r.y + 48f, size, 28f), t.note, t.note.Length > 4 ? 14 : 22, t.on ? Green : can ? Gold : Red, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x - 20f, r.yMax + 2f, size + 40f, 24f), t.key, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }
    }
}
