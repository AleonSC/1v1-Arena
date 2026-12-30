using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class HushHud
    {
        /// <summary>Where on a player's part of the screen a spot is: see HushView.Seen.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Gold = new Color(1f, 0.8f, 0.3f), Red = new Color(1f, 0.33f, 0.27f), Green = new Color(0.55f, 0.92f, 0.6f), Pale = new Color(1f, 1f, 1f, 0.75f), Law = new Color(0.45f, 0.7f, 1f);
        // Last train at night: blue-black plates with a lamp-amber edge, and flat bars.
        static readonly Color Plate = new Color32(6, 14, 22, 210), Amber = new Color32(255, 195, 107, 255), Frost = new Color32(232, 238, 242, 255), Track = new Color32(38, 53, 63, 255);
        static readonly Color[] Named = { new Color32(255, 122, 102, 255), new Color32(125, 178, 255, 255) }, Full = { new Color32(255, 74, 54, 255), new Color32(63, 140, 255, 255) };

        static void Board(Rect r, Color c)
        {
            UI.Fill(r, c);
            UI.Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), Amber);
        }

        static void Meter(Rect r, float t, Color c)
        {
            UI.Fill(r, Track);
            t = Mathf.Clamp01(t);
            if (t > 0f) UI.Fill(new Rect(r.x, r.y, Mathf.Max(3f, r.width * t), r.height), c);
        }

        sealed class Own
        {
            public string News = ""; public Color NewsColor; public float NewsLeft;
            public float Hurt, Hit, HitKind, Jump, Ping, Held;
            /// <summary>1 while the rival gives themselves away, then down to 0: how clearly they are pointed out.</summary>
            public float Shown;
            public Vector3 PingAt;
        }

        readonly Finder find;
        readonly System.Func<int, Vector3> head;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime;

        public HushHud(Finder find, System.Func<int, Vector3> head) { this.find = find; this.head = head; }

        void News(int who, string what, Color c, float seconds = 1.8f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        public void React(HushState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Shot: own[other].Ping = 1f; own[other].PingAt = m.At; break;
                case Happening.HitRival:
                    if (m.What == 1) { own[who].Hurt = 1f; own[other].Hit = 1f; own[other].HitKind = 1f; News(who, "YOU'RE HIT", Red); News(other, "HIT", Green, 1.2f); }
                    else { own[other].Hit = 0.6f; own[other].HitKind = 0f; News(other, "THE LINING STOPPED IT", UI.Muted, 1.2f); News(who, "THE LINING HELD", UI.Muted, 1.2f); }
                    break;
                case Happening.HitInnocent: own[who].Jump = 1f; News(who, "YOU HIT SOMEBODY ELSE", Red, 2.2f); break;
                case Happening.Noticed: if (m.What == 1) News(who, "SOMEBODY GOT CURIOUS", UI.Muted, 1.3f); else if (m.What == 2) News(who, "THEY'RE SUSPICIOUS  ·  not one more shot here", Gold, 2.2f); break;
                case Happening.Telling:
                    if (m.What == (int)Tell.Fetching) News(who, "SOMEBODY IS FETCHING A GUARD  ·  get away from here", Red, 2.8f);
                    else if (m.What == (int)Tell.Bringing) News(who, "A GUARD IS ON THE WAY", Red, 2f);
                    break;
                case Happening.GivenUp: News(who, "THEY DIDN'T FIND YOU", Green, 1.8f); break;
                case Happening.SneakMiss: News(who, "THEY GOT AWAY", Red, 1.4f); News(other, "THAT WAS A KNIFE", Red, 1.6f); own[0].Shown = own[1].Shown = 1f; break;
                case Happening.Smash: own[who].Jump = 0.5f; break;
                case Happening.Warned: own[who].Jump = 1f; News(who, "THEY'RE GETTING SUSPICIOUS  ·  stroll, and get out of sight", Red, 2.6f); break;
                case Happening.Bandaged: News(who, "THE BLEEDING HAS STOPPED", Green, 1.4f); break;
                case Happening.Bump: own[who].Jump = 0.5f; break;
                case Happening.LastTrain: for (int i = 0; i < 2; i++) News(i, "THE LAST TRAIN  ·  you'll both be on it", Gold, 3f); break;
                case Happening.Cut: own[who].Hurt = s.Riding ? 0.45f : 1f; own[other].Hit = 0.8f; own[other].HitKind = 0f; break;
                case Happening.Blocked: own[who].Held = 1f; break;
                case Happening.Broken: News(who, "GUARD BROKEN", Red, 0.9f); break;
                case Happening.Parried: News(who, "TURNED ASIDE  ·  now!", Gold, 0.9f); break;
                case Happening.LightsOut: break;
            }
        }

        public void Draw(HushState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                for (int i = 0; i < 2; i++)
                {
                    var o = own[i]; var foe = s.Seats[1 - i];
                    // Nothing points at the rival but what they do.
                    o.Shown = foe.SinceShot < 0.3f || foe.SinceHurt < 0.6f || foe.Hurrying ? 1f : Mathf.MoveTowards(o.Shown, 0f, dt / 1.6f);
                    o.NewsLeft -= dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.6f); o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 3f);
                    o.Jump = Mathf.MoveTowards(o.Jump, 0f, dt * 1.6f); o.Ping = Mathf.MoveTowards(o.Ping, 0f, dt * 0.7f); o.Held = Mathf.MoveTowards(o.Held, 0f, dt * 4f);
                }
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
        }

        static string Key(string keys, string pad) => Controls.Say(keys, pad);

        void Draw(HushState s, Rect v, int p)
        {
            Seat me = s.Seats[p], foe = s.Seats[1 - p];
            var o = own[p];
            if (!s.Going) { Ending(s, v, p); return; }
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.6f, 0.02f, 0.02f, 0.65f * o.Hurt));
            else if (me.Health < 40f) UI.Vignette(v, new Color(0.5f, 0.02f, 0.02f, 0.18f + 0.10f * UI.Pulse(5f)));

            if (s.Riding) Fight(s, v, p, me, foe, o);
            else { Watching(s, v, p); Station_(s, v, p, me, foe, o); }

            if (o.NewsLeft > 0f && s.Phase != Phase.Boarding) UI.Text(new Rect(v.x, 236f, v.width, 46f), o.News, 28, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);
            float wide = 300f, tall = s.Riding ? 68f : 110f;
            Card(new Rect(v.x + 26f, UI.H - 32f - tall, wide, tall), s, me, p, "YOU", o, true);
            Card(new Rect(v.xMax - 26f - wide, UI.H - 32f - tall, wide, tall), s, foe, 1 - p, Make.PlayerName(1 - p).ToUpperInvariant(), own[1 - p], false);

            float dark = Fade(s);
            if (dark > 0f) UI.Fill(v, new Color(0f, 0f, 0f, dark));
            if (s.Phase == Phase.Boarding) UI.Text(new Rect(v.x, UI.H * 0.5f - 60f, v.width, 70f), "MIND THE GAP", 56, UI.Alpha(Gold, Bend.Ease(1.2f, 1.8f, Rules.BoardingSeconds - (s.Clock - Rules.TrainSeconds))), TextAnchor.MiddleCenter, true, 3);
        }

        /// <summary>Black while they get on.</summary>
        static float Fade(HushState s) => s.Phase == Phase.Boarding ? Bend.Ease(1.7f, 2.7f, Rules.BoardingSeconds - (s.Clock - Rules.TrainSeconds)) : s.Riding ? 1f - Bend.Ease(0.1f, 0.8f, s.RideT) : 0f;

        // ---------------------------------------------------------------- how the two of them are

        void Card(Rect r, HushState s, Seat d, int who, string name, Own o, bool mine)
        {
            Board(r, Color.Lerp(Plate, new Color(0.45f, 0.06f, 0.05f, 0.85f), o.Hurt * 0.6f));
            UI.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 24f), name, 17, Named[who], TextAnchor.MiddleLeft, true, 1);
            bool low = s.Riding && d.Breath < 0.25f;
            string state = low ? "OUT OF BREATH" : s.Riding ? "" : d.Bleeding ? "BLEEDING" : d.Health < 34f ? "ONE MORE HIT" : "";
            if (state != "") UI.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 24f), state, 14, Color.Lerp(Red, Color.white, UI.Pulse(5f) * 0.4f), TextAnchor.MiddleRight, true, 1);
            Meter(new Rect(r.x + 16f, r.y + 36f, r.width - 32f, 12f), d.Health / 100f, d.Health < 40f ? Color.Lerp(Full[who], Color.white, UI.Pulse(5f) * 0.3f) : Full[who]);
            if (s.Riding)
            {
                // Breath, thin under it. It lights up when it stops a cut.
                Meter(new Rect(r.x + 16f, r.y + 53f, r.width - 32f, 6f), d.Breath, low ? Color.Lerp(Red, Gold, UI.Pulse(9f) * 0.5f) : Color.Lerp(new Color(0.66f, 0.76f, 0.86f), Color.white, o.Held));
                return;
            }
            // Attention: the other way to lose.
            var hot = Color.Lerp(Color.Lerp(Frost, Amber, Mathf.Clamp01(d.Heat * 2f)), Red, Mathf.Clamp01(d.Heat * 2f - 1f));
            string eyes = d.Watchers == 0 ? "UNSEEN" : d.Watchers == 1 ? "1 IS WATCHING" : d.Watchers + " ARE WATCHING";
            Eye(new Vector2(r.x + 29f, r.y + 69f), 13f, d.Watchers > 0 ? hot : UI.Muted, d.Watchers > 0);
            UI.Text(new Rect(r.x + 52f, r.y + 58f, r.width - 68f, 22f), s.Loud ? "NOBODY NOTICES" : mine ? eyes : "ATTENTION", 14, s.Loud ? Green : d.Watchers > 0 && mine ? hot : UI.Muted, TextAnchor.MiddleLeft, true, 1);
            var bar = new Rect(r.x + 16f, r.y + 82f, r.width - 32f, 14f);
            if (o.Jump > 0f) bar = new Rect(bar.x - 3f * o.Jump, bar.y - 3f * o.Jump, bar.width + 6f * o.Jump, bar.height + 6f * o.Jump);
            Meter(bar, d.Heat, d.Heat > Rules.Warn ? Color.Lerp(Red, Color.white, UI.Pulse(10f) * 0.45f) : hot);
        }

        static void Eye(Vector2 at, float size, Color c, bool open)
        {
            UI.Circle(new Rect(at.x - size - 2f, at.y - size * 0.62f - 2f, size * 2f + 4f, size * 1.24f + 4f), new Color(0f, 0f, 0f, 0.55f * c.a));
            UI.Circle(new Rect(at.x - size, at.y - (open ? size * 0.62f : size * 0.16f), size * 2f, open ? size * 1.24f : size * 0.32f), c);
            if (open) UI.Circle(at, size * 0.36f, new Color(0.05f, 0.05f, 0.07f, c.a));
        }

        // ---------------------------------------------------------------- the platform

        /// <summary>An eye over everybody who can see this player right now, and over it what they think of them: ? or, on the way to or with a guard, !</summary>
        void Watching(HushState s, Rect v, int p)
        {
            for (int i = 0; i < s.People.Length; i++)
            {
                var f = s.People[i];
                int level = s.Noticed(i, p); bool sees = (f.Sees >> p & 1) != 0, tells = f.Mood == Mood.Telling && level >= Rules.Enough;
                if (f.Gone || !sees && level == 0 || !find(p, head(i) + Vector3.up * 0.42f, out var q) || q.x < 0.01f || q.x > 0.99f || q.y < 0.02f || q.y > 0.98f) continue;
                bool law = i >= Rules.Sitters && i < Rules.Sitters + Rules.Police;
                float far = (f.At - s.Seats[p].At).magnitude;
                if (level > 0 && (tells || far < 14f))
                {
                    float size = Mathf.Lerp(30f, 19f, far / 14f) * (tells ? 1.45f : level > 1 ? 1.2f : 1f);
                    var c = tells ? Color.Lerp(Red, Color.white, UI.Pulse(8f) * 0.35f) : level > 1 ? new Color(1f, 0.55f, 0.2f) : Gold;
                    UI.Text(new Rect(v.x + q.x * v.width - 30f, q.y * UI.H - size * (sees ? 1.75f : 1f), 60f, size * 1.4f), tells ? "!" : "?", Mathf.RoundToInt(size), c, TextAnchor.MiddleCenter, true, 2);
                }
                if (sees) Eye(new Vector2(v.x + q.x * v.width, q.y * UI.H), Mathf.Lerp(17f, 9f, far / Rules.SeeFar) * (law ? 1.3f : 1f), UI.Alpha(law ? Law : f.Mood == Mood.Curious ? Gold : Color.white, 0.95f), true);
            }
        }

        void Station_(HushState s, Rect v, int p, Seat me, Seat foe, Own o)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);

            // The rival, for a moment after they gave themselves away, unless something solid is in between.
            float far = (foe.At - me.At).magnitude;
            if (o.Shown > 0f && Station.Sight(me.At, foe.At) && far < 16f && find(p, Geo.Up(foe.At, 2.02f), out var q) && q.x > 0.02f && q.x < 0.98f)
            {
                var c = Make.PlayerColors[1 - p]; var at = new Vector2(v.x + q.x * v.width, Mathf.Clamp(q.y * UI.H, 60f, UI.H - 200f));
                UI.Text(new Rect(at.x - 40f, at.y - 24f, 80f, 28f), "v", 25, UI.Alpha(c, Mathf.Lerp(0.95f, 0.6f, far / 16f) * Mathf.Clamp01(o.Shown * 2f)), TextAnchor.MiddleCenter, true, 2);
            }
            // Where a shot came from.
            if (o.Ping > 0f)
            {
                float a = Geo.Wrap(Geo.YawOf(Geo.Flat(o.PingAt) - me.At) - me.Yaw) * Mathf.Deg2Rad;
                var at = mid + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 190f;
                UI.Circle(at, 7f + 5f * o.Ping, UI.Alpha(Make.PlayerColors[1 - p], 0.85f * o.Ping));
                UI.Text(new Rect(at.x - 60f, at.y + 12f, 120f, 20f), "pfft", 15, UI.Alpha(Pale, o.Ping), TextAnchor.MiddleCenter, true, 1);
            }
            if (s.Phase == Phase.Boarding) return;

            // Where shots may go: the ring is as wide as they stray. Closed, they go where the dot is.
            float zoom = Mathf.Lerp(56f, 44f, me.Ready), ring = Mathf.Tan(me.Stray * Mathf.Deg2Rad) / Mathf.Tan(zoom * 0.5f * Mathf.Deg2Rad) * UI.H / 2f + 6f;
            var on = me.On == 1 ? Red : me.On == 2 ? Gold : me.On == 3 ? new Color(0.6f, 0.9f, 1f) : Pale;
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f; UI.Circle(mid + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ring, 1.7f, UI.Alpha(on, 0.65f)); }
            UI.Circle(mid, me.On == 0 ? 2.2f : 3.4f, on);
            if (me.Sneak == 2) UI.Text(new Rect(mid.x - 200f, mid.y + ring + 6f, 400f, 30f), Key("[Click]", "[RT]") + " quiet kill", 24, Color.Lerp(Gold, Color.white, UI.Pulse(7f) * 0.4f), TextAnchor.MiddleCenter, true, 2);
            else if (me.Sneak == 1) UI.Text(new Rect(mid.x - 200f, mid.y + ring + 6f, 400f, 24f), "SOMEBODY IS LOOKING", 16, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            else if (me.On == 2) UI.Text(new Rect(mid.x - 120f, mid.y + ring + 6f, 240f, 22f), "NOT THEM", 15, Gold, TextAnchor.MiddleCenter, true, 1);
            else if (me.On == 3 && !s.Loud) UI.Text(new Rect(mid.x - 160f, mid.y + ring + 6f, 320f, 22f), "TURNS HEADS", 15, on, TextAnchor.MiddleCenter, true, 1);
            if (o.Hit > 0f) UI.HitMarker(mid, o.Hit, o.HitKind);

            // Rounds left.
            float x = mid.x - (Rules.Magazine - 1) * 10f;
            if (me.Reload > 0f) { UI.Bar(new Rect(mid.x - 70f, UI.H - 92f, 140f, 12f), 1f - me.Reload / Rules.ReloadTime, Pale); UI.Text(new Rect(mid.x - 100f, UI.H - 76f, 200f, 22f), "RELOADING", 14, UI.Muted, TextAnchor.MiddleCenter, true, 1); }
            else for (int i = 0; i < Rules.Magazine; i++) UI.Cartridge(new Rect(x + i * 20f - 6f, UI.H - 104f, 12f, 36f), new Color(0.35f, 0.36f, 0.4f), i >= me.Ammo);

            // What to do about it.
            string what = ""; var color = Color.white;
            if (me.Pressed > 0f) { UI.Bar(new Rect(mid.x - 90f, UI.H - 262f, 180f, 14f), me.Pressed, Green); what = "Pressing the wound"; }
            else if (me.Bleeding) { what = "Stand still and hold " + Key("[R]", "[X]") + " to stop the bleeding"; color = Color.Lerp(Red, Color.white, 0.4f); }
            else if (me.Tell != Tell.None)
            {
                float left = Rules.Area - (me.At - me.Spot).magnitude;
                if (left > 0f) { what = "Leave the area  ·  " + Mathf.CeilToInt(left) + " m"; color = Color.Lerp(Red, Color.white, 0.25f + 0.3f * UI.Pulse(6f)); }
                else { what = "They won't find you here"; color = Green; }
            }
            else if (s.Clock > Rules.Seconds - 7f) what = "Find the " + (p == 0 ? "blue" : "red") + " scarf in the crowd. Three hits, or one knife from behind.";
            else if (me.Hurrying && me.Watchers > 1) what = "People stare at whoever runs";
            if (what != "") UI.Text(new Rect(v.x, UI.H - 240f, v.width, 34f), what, 21, color, TextAnchor.MiddleCenter, true, 1);

            // The next train.
            string train = ""; color = Amber;
            if (s.Loud) { train = "NOW!  ·  nobody hears a shot"; color = Color.Lerp(Green, Color.white, UI.Pulse(8f) * 0.4f); }
            else if (s.TrainT > 0f) { train = (s.Last ? "LAST TRAIN  " : "TRAIN  ") + "0:" + Mathf.CeilToInt(s.TrainT).ToString("00"); if (s.TrainT < Rules.Warning) color = Color.Lerp(Gold, Color.white, UI.Pulse(6f) * 0.3f); }
            if (train == "") return;
            float across = s.Loud ? 380f : 220f;
            Board(new Rect(mid.x - across / 2f, 156f, across, 40f), Plate);
            UI.Text(new Rect(v.x, 157f, v.width, 34f), train, 22, color, TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the train

        void Fight(HushState s, Rect v, int p, Seat me, Seat foe, Own o)
        {
            var mid = new Vector2(v.center.x, UI.H / 2f);
            if (o.Hit > 0f) UI.HitMarker(mid, o.Hit, o.HitKind);
            string hit = Key("[Click]", "[RT]"), guard = Key("[Right click]", "[LT]"), slip = Key("[Shift]", "[A]");
            string what = ""; var color = Color.white;
            if (me.Act == Act.Stagger) { what = "OFF BALANCE"; color = Red; }
            else if (foe.Act == Act.Stagger) { what = "THEY'RE OPEN  ·  " + hit; color = Gold; }
            else if (s.RideT < 8f) what = hit + " cut, up to three in a row   ·   " + guard + " block   ·   " + slip + " slip aside";
            else if (s.Clock < 10f) what = "Next stop in " + Mathf.CeilToInt(s.Clock) + "  ·  whoever has more health walks off";
            if (what != "") UI.Text(new Rect(v.x, UI.H - 150f, v.width, 34f), what, 21, color, TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- over

        void Ending(HushState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            UI.Vignette(v, won ? new Color(0.04f, 0.04f, 0.05f, 0.6f) : new Color(0.25f, 0.01f, 0.01f, 0.75f));
            string title = draw ? (s.How == How.NextStop ? "STILL STANDING" : "BOTH OF YOU") : won ? "NOT A SOUND" : s.How == How.Caught ? "CAUGHT" : s.How == How.NextStop ? "NOT YOUR STOP" : "SILENCED";
            string why;
            switch (s.How)
            {
                case How.Shot: why = draw ? "You shot each other" : won ? "Three hits, and nobody looked up" : "The crowd walks on around you"; break;
                case How.Caught: why = draw ? "The guards have you both" : won ? "They were noticed. The guards have them." : "You were noticed. The guards have you."; break;
                case How.Quiet: why = won ? "They never turned round" : "Right behind you, all along"; break;
                case How.Knifed: why = draw ? "Neither of you gets off this train" : won ? "Everybody thinks they dozed off" : "Everybody thinks you dozed off"; break;
                default: why = draw ? "Neither of you had the upper hand" : won ? "Next stop, and you were ahead" : "Next stop, and they were ahead"; break;
            }
            UI.Text(new Rect(v.x, 180f, v.width, 100f), title, 84, won ? Color.white : draw ? Gold : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 274f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
