using System.Collections.Generic;
using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class GetawayHud
    {
        const int Cop = Rules.Cop, Robber = Rules.Robber;
        static readonly Color Gold = new Color(1f, 0.80f, 0.30f), Red = new Color(1f, 0.30f, 0.22f), Green = new Color(0.38f, 1f, 0.55f), Blue = new Color(0.45f, 0.74f, 1f), Ink = new Color(0.03f, 0.035f, 0.05f, 0.80f);

        struct Tool { public string Icon, Name, What; }
        static readonly Tool[,] tools =
        {
            { new Tool { Icon = "Spikes", Name = "SPIKES", What = "pop their tyres" }, new Tool { Icon = "Roadblock", Name = "ROADBLOCK", What = "shut their street" }, new Tool { Icon = "Helicopter", Name = "HELICOPTER", What = "finds them" } },
            { new Tool { Icon = "Oil", Name = "OIL", What = "spins the cop out" }, new Tool { Icon = "Smoke", Name = "SMOKE", What = "blinds the cop" }, new Tool { Icon = "Taxi", Name = "DISGUISE", What = "you're a taxi" } },
        };

        /// <summary>Where on a player's part of the screen something is: from 0 to 1, y down. False if it's behind them.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);
        readonly Finder find;
        readonly GetawayGuide[] guides;

        /// <summary>A line of news for one of the two.</summary>
        sealed class Line { public string What = ""; public Color Color; public float Left; }
        readonly Line[] news = { new Line(), new Line() }; // by car
        readonly float[] denied = new float[2], hit = new float[2], shownHealth = { 1f, 1f };
        readonly int[] deniedWhich = new int[2];
        readonly bool[,] wasReady = new bool[2, 3];
        readonly float[,] popped = new float[2, 3];
        float lastTime, bagPop;
        /// <summary>Where the messages in the middle end, and where there are names already.</summary>
        readonly float[] low = { 300f, 300f };
        readonly List<Vector2> taken = new List<Vector2>();
        float ceiling;
        static Texture2D map;
        static readonly Texture2D[,] icons = new Texture2D[2, 3];
        static Texture2D bag;

        public GetawayHud(Finder find, GetawayGuide[] guides)
        {
            this.find = find;
            this.guides = guides;
            for (int c = 0; c < 2; c++) for (int g = 0; g < 3; g++) if (icons[c, g] == null) icons[c, g] = Resources.Load<Texture2D>("Getaway/Icon" + tools[c, g].Icon);
            if (bag == null) bag = Resources.Load<Texture2D>("Getaway/IconBag");
            if (map == null) map = Map();
        }

        void Say(int car, string what, Color c, float time = 2.6f) { var line = news[car]; line.What = what; line.Color = c; line.Left = time; }

        public void React(GetawayState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Ram: if (m.What > Rules.RamFrom) { hit[Robber] = 0.4f; if (m.What > 9f) Say(Cop, "GOOD HIT", Green, 1.2f); } break;
                case Happening.Popped:
                    if (m.Who == Robber) { Say(Cop, "TYRES GONE  ·  GET THEM", Green); Say(Robber, "YOUR TYRES ARE GONE", Red); }
                    break;
                case Happening.BlockSet: Say(Cop, "ROADBLOCK UP AHEAD OF THEM", Green); Say(Robber, "ROADBLOCK AHEAD  ·  turn off, or ram the barrier", Red, 3.4f); break;
                case Happening.BlockHit: if (m.Who == Robber) { hit[Robber] = 0.5f; Say(Robber, "THROUGH IT!", Gold); Say(Cop, "THEY BROKE THROUGH", Gold); } break;
                case Happening.HeliOut: Say(Cop, "HELICOPTER ON ITS WAY", Green); Say(Robber, "HELICOPTER  ·  it sees through everything", Red); break;
                case Happening.HeliOver: Say(Robber, "THE HELICOPTER IS GONE", Green, 1.8f); break;
                case Happening.Slipped: if (m.Who == Cop) { Say(Cop, "OIL!", Red, 1.6f); Say(Robber, "THE COP HIT YOUR OIL", Green); } break;
                case Happening.SmokeOut: Say(Cop, "SMOKE", Gold, 1.6f); break;
                case Happening.Disguised: Say(Robber, "YOU'RE A TAXI NOW  ·  no nitro, no bumps", Gold, 3f); Say(Cop, "WHERE DID THEY GO?  ·  one of the taxis", Gold, 3f); break;
                case Happening.Unmasked: Say(Robber, "DISGUISE GONE", Red, 1.6f); break;
                case Happening.Grabbed:
                    bagPop = 0.6f;
                    Say(Cop, "THE " + City.Sites[n].Name + " HAS BEEN HIT", Red, 3f);
                    if (s.Got < Rules.Bags) Say(Robber, "GOT IT  ·  " + (Rules.Bags - s.Got) + " TO GO", Green);
                    break;
                case Happening.ExitsOpen: Say(Robber, "THAT'S ALL OF IT  ·  NOW GET OUT OF THE CITY", Green, 4f); Say(Cop, "THEY'RE LEAVING  ·  GUARD THE WAYS OUT", Red, 4f); break;
                case Happening.Lost: Say(Cop, "YOU'VE LOST THEM", Gold, 2f); Say(Robber, "THE COP HAS LOST YOU", Green, 2f); break;
                case Happening.Spotted: Say(Cop, "THERE THEY ARE", Green, 1.4f); Say(Robber, "YOU'VE BEEN SEEN", Red, 1.4f); break;
                case Happening.TipOff: Say(Cop, "SOMEBODY SAW THEM  ·  new spot on the map", Gold, 2.4f); break;
                case Happening.NearMiss: if (m.Who < 2 && news[m.Who].Left < 0.3f) Say(m.Who, "NEAR MISS  ·  +nitro", Gold, 0.9f); break;
                case Happening.Splash: if (m.Who < 2) Say(m.Who, "SPLASH", Blue, 1.6f); break;
                case Happening.Dead: Say(Cop, "ENGINE DEAD", Red, 2f); Say(Robber, "THE COP'S CAR IS OUT  ·  GO", Green); break;
                case Happening.NotReady: if (m.Who >= 0 && m.Who < 2) { denied[m.Who] = 0.35f; deniedWhich[m.Who] = n; } break;
            }
        }

        public void Draw(GetawayState s, float over)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                bagPop -= dt;
                for (int c = 0; c < 2; c++)
                {
                    news[c].Left -= dt; denied[c] -= dt; hit[c] -= dt;
                    shownHealth[c] = Mathf.MoveTowards(shownHealth[c], s.Rides[c].Health / 100f, dt * 0.35f);
                    for (int g = 0; g < 3; g++)
                    {
                        bool ready = s.Rest[c, g] <= 0f;
                        popped[c, g] = ready && !wasReady[c, g] && s.Time > 0f ? 0.45f : popped[c, g] - dt;
                        wasReady[c, g] = ready;
                    }
                }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool right = part.Value.x > 0f, first = p == 0 || Controls.SoloMachine;
                int car = s.CarOf(p);
                if (Over(s, v, car, over)) continue;
                Edges(s, v, car);
                Marks(s, v, p, car);
                Role(v, p, right, car);
                Job(s, v, car);
                Dials(s, v, right, car, first);
                Gadgets(s, v, right, car, first);
                Chart(s, v, right, p, car);
                Middle(s, v, car);
                var line = news[car];
                if (line.Left > 0f && s.Time > 3.2f) UI.Text(new Rect(v.x, 244f, v.width, 46f), line.What, v.width < 1000f ? 27 : 32, UI.Alpha(line.Color, Mathf.Clamp01(line.Left * 3f)), TextAnchor.MiddleCenter, true, 2);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        // ---------------------------------------------------------------- who they are and what they're after

        /// <summary>In the outer top corner, clear of the scoreboard in split screen.</summary>
        static void Role(Rect v, int p, bool right, int car)
        {
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x = right ? v.xMax - 530f : v.x + 30f;
            UI.Text(new Rect(x, 20f, 500f, 46f), car == Cop ? "THE COP" : "THE ROBBER", 34, Make.PlayerColors[p], side, true, 2);
            UI.Text(new Rect(x, 62f, 500f, 34f), car == Cop ? "Stop the robber's car" : "Grab 4 bags, then get out", 22, UI.Muted, side, false, 1);
        }

        /// <summary>The bags, and the car that must not break: the same for both, since it's what it's all about.</summary>
        void Job(GetawayState s, Rect v, int car)
        {
            float mid = v.center.x;
            const float size = 50f, gap = 10f;
            float x = mid - (Rules.Bags * (size + gap) - gap) / 2f;
            for (int i = 0; i < Rules.Bags; i++)
            {
                bool got = i < s.Got;
                float pop = got && i == s.Got - 1 ? Mathf.Clamp01(bagPop) * 26f : 0f;
                var r = new Rect(x + i * (size + gap) - pop / 2f, 148f - pop / 2f, size + pop, size + pop);
                UI.Panel(r, got ? new Color(0.42f, 0.29f, 0.05f, 0.92f) : Ink);
                if (bag != null) UI.Image(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), bag, got ? Color.white : new Color(0f, 0f, 0f, 0.55f));
            }
            float health = Mathf.Clamp01(s.Rides[Robber].Health / 100f);
            var bar = new Rect(mid - 170f, 206f, 340f, 26f);
            if (hit[Robber] > 0f) bar.x += Mathf.Sin(Time.unscaledTime * 70f) * 7f * hit[Robber];
            var c = health < 0.3f ? Color.Lerp(Red, Color.white, 0.35f * UI.Pulse(9f)) : Color.Lerp(Gold, Green, (health - 0.3f) / 0.5f);
            UI.Panel(bar, Ink);
            if (shownHealth[Robber] > health) UI.Fill(new Rect(bar.x + 3f, bar.y + 3f, (bar.width - 6f) * shownHealth[Robber], bar.height - 6f), new Color(1f, 1f, 1f, 0.75f));
            if (health > 0f) UI.Fill(new Rect(bar.x + 3f, bar.y + 3f, (bar.width - 6f) * health, bar.height - 6f), UI.Alpha(c, 0.9f));
            UI.Text(bar, (car == Robber ? "YOUR CAR  " : "ROBBER'S CAR  ") + Mathf.CeilToInt(health * 100f) + "%", 18, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        void Middle(GetawayState s, Rect v, int car)
        {
            var me = s.Rides[car];
            float mid = v.center.x, y = 306f;
            low[car] = 300f;
            bool half = v.width < 1000f;
            void Big(string what, Color c, int size = 40) { UI.Text(new Rect(v.x, y, v.width, 56f), what, half ? size * 4 / 5 : size, c, TextAnchor.MiddleCenter, true, 3); y += 54f; }
            void Fill(float t, Color c) { UI.Bar(new Rect(mid - 190f, y, 380f, 28f), t, c); y += 38f; }

            // The first few seconds say who you are and what to do, in big letters.
            if (s.Time < 3.4f)
            {
                low[car] = car == Cop && s.Time < Rules.HeadStart ? 430f : 384f;
                float seen = Mathf.Clamp01((3.4f - s.Time) * 2f);
                Color c = car == Cop ? Blue : Gold;
                UI.Text(new Rect(v.x, 250f, v.width, 90f), car == Cop ? "YOU'RE THE COP" : "YOU'RE THE ROBBER", half ? 58 : 76, UI.Alpha(c, seen), TextAnchor.MiddleCenter, true, 4);
                UI.Text(new Rect(v.x, 334f, v.width, 44f), car == Cop ? "Wreck them, pin them down, or keep them here for 3 minutes" : "Stop in 4 gold rings, then get out of the city", half ? 25 : 32, UI.Alpha(Color.white, seen), TextAnchor.MiddleCenter, true, 2);
                if (car == Cop && s.Time > 0f && s.Time < Rules.HeadStart) UI.Text(new Rect(v.x, 384f, v.width, 40f), "They have a head start  ·  " + (Rules.HeadStart - s.Time).ToString("0.0"), 26, Gold, TextAnchor.MiddleCenter, true, 2);
                return;
            }

            if (s.Bust > 0.01f)
            {
                float beat = UI.Pulse(16f);
                Big(car == Cop ? "HOLD THEM THERE" : "YOU'RE BEING ARRESTED  ·  DRIVE!", car == Cop ? Color.Lerp(Green, Color.white, 0.3f * beat) : Color.Lerp(Red, Color.white, 0.4f * beat), 44);
                Fill(s.Bust, car == Cop ? Blue : Red);
            }
            if (me.Dead > 0f) Big("ENGINE DEAD  ·  " + Mathf.CeilToInt(me.Dead), Color.Lerp(Red, Color.white, 0.3f * UI.Pulse(9f)));
            if (car == Robber)
            {
                if (s.Loading >= 0)
                {
                    bool fast = me.Speed > Rules.LoadSlow + 1.5f;
                    Big(fast ? "SLOW DOWN" : "GRABBING THE BAG", fast ? Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(12f)) : Gold);
                    Fill(s.Loaded, Gold);
                }
                if (s.Disguise > 0f) { Big("TAXI  ·  " + Mathf.CeilToInt(s.Disguise), Gold, 34); }
                if (s.Lit) Big("GET OUT OF THE LIGHT", Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(10f)), 34);
            }
            else if (!s.Seen && s.Time > Rules.HeadStart + 1f && news[car].Left <= 0f) UI.Text(new Rect(v.x, 246f, v.width, 40f), "Out of sight  ·  follow the arrows to where they were last seen", half ? 23 : 27, Gold, TextAnchor.MiddleCenter, true, 2);
            if (me.Flat > 0f) Big("FLAT TYRES  ·  " + Mathf.CeilToInt(me.Flat), Red, 34);
            if (y > 306f) low[car] = y;
        }

        /// <summary>The edges of the view: the siren close behind, the helicopter's light, a car about to give up.</summary>
        static void Edges(GetawayState s, Rect v, int car)
        {
            if (car == Robber)
            {
                float near = s.Disguise > 0f || s.Rides[Cop].Dead > 0f ? 0f : Mathf.Clamp01(1.25f - (s.Rides[Cop].At - s.Rides[Robber].At).magnitude / 34f);
                if (near > 0f)
                {
                    var beat = GetawayNight.Beat(Time.unscaledTime);
                    UI.Vignette(v, new Color(1f, 0.08f, 0.06f, 0.34f * near * beat.x));
                    UI.Vignette(v, new Color(0.10f, 0.28f, 1f, 0.38f * near * beat.y));
                }
                if (s.Lit) UI.Vignette(v, new Color(0.85f, 0.93f, 1f, 0.30f));
                if (s.Rides[Robber].Health < 30f) UI.Vignette(v, new Color(0.6f, 0f, 0f, 0.18f + 0.16f * UI.Pulse(5f)));
            }
            if (s.Rides[car].Wet > 0f) UI.Vignette(v, new Color(0.05f, 0.18f, 0.32f, 0.85f));
        }

        // ---------------------------------------------------------------- the dials

        static void Dials(GetawayState s, Rect v, bool right, int car, bool first)
        {
            var me = s.Rides[car];
            // Between the map and the gadgets.
            float mid = v.width < 1000f ? (right ? v.xMax - 412f : v.x + 412f) : v.center.x, y = UI.H - 158f;
            UI.Text(new Rect(mid - 120f, y, 240f, 76f), Mathf.RoundToInt(me.Speed * 3.6f).ToString(), 66, me.Boosting ? Color.Lerp(Blue, Color.white, 0.4f) : Color.white, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(mid - 120f, y + 66f, 240f, 24f), "km/h", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            var bar = new Rect(mid - 118f, y + 96f, 236f, 22f);
            UI.Panel(bar, Ink);
            if (me.Nitro > 0.01f) UI.Fill(new Rect(bar.x + 3f, bar.y + 3f, (bar.width - 6f) * me.Nitro, bar.height - 6f), me.Boosting ? Color.Lerp(Blue, Color.white, 0.5f * UI.Pulse(20f)) : UI.Alpha(Blue, 0.92f));
            UI.Text(new Rect(mid - 160f, y + 119f, 320f, 26f), "NITRO  " + UI.Colored(Controls.Say(first ? "SHIFT" : "R SHIFT"), Gold), 17, Color.white, TextAnchor.MiddleCenter, true, 1);
        }

        void Gadgets(GetawayState s, Rect v, bool right, int car, bool first)
        {
            const float size = 112f, gap = 12f;
            float x = right ? v.x + 26f : v.xMax - 26f - 3f * (size + gap) + gap, y = UI.H - 194f;
            for (int g = 0; g < 3; g++)
            {
                var t = tools[car, g];
                float rest = s.Rest[car, g], whole = car == Cop ? Rules.CopRest[g] : Rules.RobberRest[g], left = 0f;
                if (car == Cop) { if (g == 1 && s.Block >= 0) left = s.BlockLeft; else if (g == 2) left = s.HeliLeft; }
                else if (g == 1) left = s.Smoking; else if (g == 2) left = s.Disguise;
                bool ready = rest <= 0f, on = left > 0f, no = denied[car] > 0f && deniedWhich[car] == g;
                float pop = Mathf.Clamp01(popped[car, g] / 0.45f), shift = no ? Mathf.Sin(Time.unscaledTime * 80f) * 6f : 0f;
                var r = new Rect(x + g * (size + gap) + shift - pop * 5f, y - pop * 5f, size + pop * 10f, size + pop * 10f);
                var edge = on ? Green : no ? Red : ready ? Color.Lerp(Gold, Color.white, pop) : new Color(1f, 1f, 1f, 0.16f);
                UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), edge);
                UI.Panel(r, new Color(0.05f, 0.06f, 0.09f, 1f));
                var inner = new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f);
                if (icons[car, g] != null) UI.Image(inner, icons[car, g], ready || on ? Color.white : new Color(0.62f, 0.62f, 0.68f, 1f));
                if (!ready && !on)
                {
                    float k = Mathf.Clamp01(rest / whole);
                    UI.Fill(new Rect(inner.x, inner.y, inner.width, inner.height * k), new Color(0.01f, 0.012f, 0.02f, 0.72f));
                    UI.Text(inner, Mathf.CeilToInt(rest).ToString(), 46, no ? Red : Color.white, TextAnchor.MiddleCenter, true, 3);
                }
                if (on) UI.Text(inner, Mathf.CeilToInt(left).ToString(), 46, Green, TextAnchor.MiddleCenter, true, 3);
                string key = Controls.Say(first ? g == 0 ? "Q" : g == 1 ? "E" : "F" : g == 0 ? "," : g == 1 ? "R CTRL" : ".");
                float wide = key.Length > 1 ? Mathf.Max(32f, UI.Measure(key, 17, true) + 14f) : 32f;
                var tag = new Rect(r.x - 8f, r.y - 12f, wide, 30f);
                UI.Panel(tag, ready ? Gold : new Color(0.30f, 0.31f, 0.36f, 1f), true);
                UI.Text(tag, key, key.Length > 1 ? 17 : 21, ready ? UI.Ink : Color.white, TextAnchor.MiddleCenter, true, 0);
                UI.Text(new Rect(r.center.x - 90f, y + size + 6f, 180f, 26f), t.Name, 18, ready || on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 2);
                UI.Text(new Rect(r.center.x - 90f, y + size + 29f, 180f, 24f), t.What, 15, UI.Muted, TextAnchor.MiddleCenter, false, 1);
            }
        }

        // ---------------------------------------------------------------- marks in the world

        void Marks(GetawayState s, Rect v, int p, int car)
        {
            var me = s.Rides[car].At;
            var them = s.Rides[1 - car];
            if (s.Time < 0.2f) return;
            taken.Clear();
            ceiling = low[car] + 66f;
            // What's lying in wait.
            for (int i = 0; i < s.Spikes.Length; i++) if (car == Robber && s.Spikes[i].Left > 0f) Warn(p, v, s.Spikes[i].At, "SPIKES", me, 110f);
            foreach (var o in s.Oil) if (car == Cop && o.Left > 0f) Warn(p, v, o.At, "OIL", me, 70f);
            if (s.Block >= 0 && car == Robber) Warn(p, v, Streets.Blocks[s.Block].At, "ROADBLOCK", me, 150f);

            if (car == Cop)
            {
                if (s.Seen) Point(p, v, them.At, them.High + 2.6f, "ROBBER", me, Red, true);
                else Point(p, v, s.LastSeen, 2.2f, "LAST SEEN HERE", me, UI.Alpha(Gold, 0.65f + 0.35f * UI.Pulse(6f)), true);
                if (s.Block >= 0) Point(p, v, Streets.Blocks[s.Block].At, 3.4f, "ROADBLOCK", me, Blue, false);
                if (s.Open) foreach (var e in City.Exits) Point(p, v, e.Gate.Mid, 6f, e.Name, me, Green, false);
                return;
            }
            // First where to go, then who is after them, then wherever else they could go.
            float far = (them.At - me).magnitude;
            for (int round = 0; round < 2; round++)
            {
                bool first = round == 0;
                for (int i = 0; i < (s.Open ? City.Exits.Length : City.Sites.Length); i++)
                {
                    if (i == guides[car].Which != first || !s.Open && s.Has(i)) continue;
                    if (s.Open) Point(p, v, City.Exits[i].Gate.Mid, 6f, City.Exits[i].Name, me, first ? Color.Lerp(Green, Color.white, 0.4f * UI.Pulse(5f)) : UI.Alpha(Green, 0.75f), first);
                    else Point(p, v, City.Sites[i].At, 5f, City.Sites[i].Name, me, first ? Gold : UI.Alpha(Gold, 0.6f), first);
                }
                if (first) Point(p, v, them.At, them.High + 2.6f, "COP", me, Color.Lerp(Red, Blue, Mathf.InverseLerp(20f, 90f, far)), true);
            }
        }

        /// <summary>A name with an arrow under it. always: if it's off the screen, it stays at the edge.</summary>
        void Point(int player, Rect v, Vector2 at, float high, string name, Vector2 from, Color c, bool always)
        {
            float far = (at - from).magnitude;
            bool ahead = find(player, new Vector3(at.x, high, at.y), out var q);
            bool seen = ahead && q.x > 0.05f && q.x < 0.95f && q.y > 0.34f && q.y < 0.76f;
            if (!seen && !always) return;
            int turn = 0;
            if (!seen)
            {
                if (!ahead) q = new Vector2(1f - q.x, 0.74f);
                bool off = !ahead || q.x < 0.05f || q.x > 0.95f;
                turn = !off ? 0 : q.x < 0.5f ? -1 : 1;
                q = new Vector2(off ? (q.x < 0.5f ? 0.12f : 0.88f) : q.x, Mathf.Clamp(q.y, 0.40f, 0.74f));
            }
            var p = new Vector2(v.x + q.x * v.width, Mathf.Max(q.y * UI.H, ceiling));
            // Names in each other's way: what matters most has been written already.
            foreach (var t in taken)
            {
                if (Mathf.Abs(t.x - p.x) > 170f || Mathf.Abs(t.y - p.y) > 72f) continue;
                if (!always) return;
                p.y = t.y - 82f > ceiling && (turn == 0 || t.y > 730f) ? t.y - 82f : t.y + 82f; // not down over the abilities
            }
            taken.Add(p);
            if (turn == 0) UI.Fang(new Rect(p.x - 13f, p.y - 8f, 26f, 18f), c);
            else UI.Text(new Rect(p.x - 40f, p.y - 16f, 80f, 40f), turn < 0 ? "<<" : ">>", 34, c, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(p.x - 150f, p.y - 62f, 300f, 30f), name, 22, UI.Alpha(Color.Lerp(c, Color.white, 0.3f), c.a), TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(p.x - 150f, p.y - 36f, 300f, 26f), Mathf.RoundToInt(far) + " m", 19, UI.Alpha(Color.white, 0.9f * c.a), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>Something not to drive into, if they are anywhere near it.</summary>
        void Warn(int player, Rect v, Vector2 at, string name, Vector2 from, float reach)
        {
            float far = (at - from).magnitude;
            if (far > reach || !find(player, new Vector3(at.x, 1.8f, at.y), out var q) || q.x < 0.02f || q.x > 0.98f || q.y < 0.3f || q.y > 0.8f) return;
            var p = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            float beat = UI.Pulse(12f);
            taken.Add(p);
            UI.Triangle(new Rect(p.x - 21f, p.y - 34f, 42f, 36f), Color.Lerp(Red, Color.white, 0.4f * beat));
            UI.Text(new Rect(p.x - 20f, p.y - 30f, 40f, 34f), "!", 26, UI.Ink, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(p.x - 140f, p.y - 68f, 280f, 32f), name, 22, Color.Lerp(Red, Color.white, 0.3f), TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the map

        const float Half = 250f; // metres from the middle to the edge of it

        void Chart(GetawayState s, Rect v, bool right, int p, int car)
        {
            const float size = 224f;
            var r = new Rect(right ? v.xMax - 26f - size : v.x + 26f, UI.H - 26f - size, size, size);
            UI.Panel(new Rect(r.x - 5f, r.y - 5f, size + 10f, size + 10f), Ink, true);
            UI.Image(r, map, 0.92f);
            Vector2 On(Vector2 at) => new Vector2(r.x + (Mathf.Clamp(at.x / Half, -0.97f, 0.97f) * 0.5f + 0.5f) * size, r.yMax - (Mathf.Clamp(at.y / Half, -0.97f, 0.97f) * 0.5f + 0.5f) * size);

            var path = guides[car].Path;
            var c = car == Cop ? Blue : s.Open ? Green : Gold;
            for (int i = 2; i < path.Count; i += 4) UI.Circle(On(path[i]), 2.4f, UI.Alpha(c, 0.95f));
            for (int i = 0; i < City.Exits.Length; i++) { var q = On(City.Exits[i].Gate.Mid); UI.Circle(q, 7f, UI.Ink); UI.Circle(q, 5f, s.Open ? Color.Lerp(Green, Color.white, 0.5f * UI.Pulse(6f)) : new Color(0.75f, 0.2f, 0.16f)); }
            if (!s.Open) for (int i = 0; i < City.Sites.Length; i++) if (!s.Has(i)) { var q = On(City.Sites[i].At); if (bag != null) UI.Image(new Rect(q.x - 12f, q.y - 13f, 24f, 24f), bag, 1f); else UI.Circle(q, 6f, Gold); }
            if (s.Block >= 0) { var q = On(Streets.Blocks[s.Block].At); UI.Fill(new Rect(q.x - 7f, q.y - 3f, 14f, 6f), Color.Lerp(Red, Color.white, UI.Pulse(10f))); }

            void Dot(int which, Color own)
            {
                var me = s.Rides[which];
                var q = On(me.At);
                Vector2 nose = Car.Nose(me.Yaw);
                UI.Circle(q, 9f, UI.Ink);
                UI.Circle(q + new Vector2(nose.x, -nose.y) * 9f, 4f, own);
                UI.Circle(q, 6.5f, own);
            }
            var mine = Make.PlayerColors[p];
            if (car == Robber) { var beat = GetawayNight.Beat(Time.unscaledTime); Dot(Cop, beat.x > beat.y ? new Color(1f, 0.35f, 0.3f) : new Color(0.45f, 0.65f, 1f)); }
            else if (s.Seen) Dot(Robber, Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(9f)));
            else
            {
                var q = On(s.LastSeen);
                float t = Mathf.Repeat(Time.unscaledTime * 0.8f, 1f);
                UI.Circle(q, 6f + 18f * t, UI.Alpha(Gold, 0.45f * (1f - t)));
                UI.Text(new Rect(q.x - 20f, q.y - 16f, 40f, 32f), "?", 26, Gold, TextAnchor.MiddleCenter, true, 2);
            }
            Dot(car, Color.Lerp(mine, Color.white, 0.25f));
        }

        /// <summary>The city from above, worked out once.</summary>
        static Texture2D Map()
        {
            const int n = 256;
            var all = new Color32[n * n];
            Color32 road = new Color32(120, 126, 146, 255), pavement = new Color32(44, 48, 60, 255), house = new Color32(24, 27, 36, 255), water = new Color32(26, 74, 116, 255), park = new Color32(34, 74, 44, 255), nothing = new Color32(13, 15, 21, 255), bridge = new Color32(150, 126, 84, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f) * Half;
                    bool town = Mathf.Abs(p.x) < City.Rim && Mathf.Abs(p.y) < City.Rim, out_ = false;
                    foreach (var e in City.Exits) out_ |= Vector2.Dot(p - e.At, e.Way) > -40f && Mathf.Abs(Vector2.Dot(p - e.At, new Vector2(e.Way.y, e.Way.x))) < City.Road;
                    Color32 c = !town ? nothing : City.OnRoad(p) ? road : City.OnGrass(p) ? park : pavement;
                    if (town && p.y > City.WaterLow && p.y < City.WaterHigh) c = City.OverWater(p) ? water : City.OnRoad(p) ? road : pavement;
                    foreach (var r in City.Ramps) if (Mathf.Abs(p.x - r.Mid.x) < r.Half.x && Mathf.Abs(p.y - r.Mid.y) < r.Half.y) c = bridge;
                    if (out_) c = road;
                    else if (town && !City.OnRoad(p)) foreach (var b in City.Buildings) if (b.Holds(p)) { c = house; break; }
                    all[y * n + x] = c;
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "City map", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(all);
            t.Apply(false);
            return t;
        }

        // ---------------------------------------------------------------- the end

        static bool Over(GetawayState s, Rect v, int car, float over)
        {
            if (s.Outcome == Ending.None) return false;
            bool cop = car == Cop, good = cop == (s.Outcome != Ending.Escaped);
            string what, more;
            switch (s.Outcome)
            {
                case Ending.Escaped: what = cop ? "THEY GOT AWAY" : "CLEAN GETAWAY"; more = cop ? "Four bags lighter, this city" : "Four bags, and nobody on your tail"; break;
                case Ending.Wrecked: what = cop ? "WRECKED THEM" : "WRECKED"; more = cop ? "That car won't be robbing anybody" : "This was as far as the car went"; break;
                case Ending.Busted: what = "BUSTED"; more = cop ? "Hands where I can see them" : "You have the right to remain silent"; break;
                default: what = cop ? "NOBODY GETS OUT" : "TOO LATE"; more = cop ? "The city is sealed off, and they're in it" : "They've sealed off the city"; break;
            }
            float k = Mathf.SmoothStep(0f, 1f, over * 2.5f);
            UI.Vignette(v, good ? new Color(0f, 0.08f, 0.10f, 0.55f * k) : new Color(0.25f, 0f, 0f, 0.7f * k));
            UI.Text(new Rect(v.x, 190f, v.width, 110f), what, Mathf.RoundToInt((v.width < 1000f ? 64 : 92) * (1.5f - 0.5f * k)), UI.Alpha(good ? Gold : Red, k), TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 296f, v.width, 44f), more, v.width < 1000f ? 27 : 32, UI.Alpha(Color.white, k), TextAnchor.MiddleCenter, true, 2);
            return true;
        }
    }
}
