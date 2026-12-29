using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>One player's instruments: place, laps, times, rival, speed, boost, power-ups, phase glitch, map, warnings and messages.</summary>
    public sealed class RaceHud
    {
        const float MapSize = 220, SlotSize = 128, SmallSlot = 56, PhaseSize = 84, PopTime = 0.35f, HitTime = 0.5f, SlungTime = 0.3f, WarpTime = 0.32f;
        static readonly string[] Slings = { "", "SLINGSHOT", "SUPER SLINGSHOT", "MEGA SLINGSHOT" };
        static readonly string[] Suffix = { "TH", "ST", "ND", "RD" };
        static readonly Color[] ItemColors =
        {
            Color.white, new Color(1f, 0.55f, 0.15f), new Color(0.25f, 0.9f, 1f), new Color(1f, 0.35f, 0.28f), new Color(1f, 0.25f, 0.55f), new Color(0.62f, 0.55f, 1f), new Color(0.28f, 1f, 0.56f),
        };
        static readonly Color PhaseColor = new Color(0.72f, 0.42f, 1f);
        static Texture2D[] icons; // kept between rounds
        static Texture2D phaseIcon;

        readonly Track track;
        readonly Texture2D map;
        readonly Vector3 mapOrigin;
        readonly float mapScale;

        sealed class Panel
        {
            public string message = "";
            public Color color;
            public float left, length = 1, pop, hit, wasRoulette, wasChosen, danger, slung, warp;
            public bool warpedIn;
            public int sling;
            public Item used;
        }
        readonly Panel[] panels = { new Panel(), new Panel() };

        public RaceHud(Track track)
        {
            this.track = track;
            map = Look.Tex(Pixels.Map(track, 360, out mapOrigin, out mapScale), 360);
            if (icons != null && icons[0] != null) return;
            phaseIcon = Look.Tex(Pixels.PhaseIcon(128), 128);
            icons = new Texture2D[(int)Item.Count];
            for (int i = 0; i < icons.Length; i++) icons[i] = Look.Tex(Pixels.Icon((Item)i, 128), 128);
        }

        /// <summary>How many items have gone past in the slot, with this long left of the draw.</summary>
        public static float Spun(float left) => (1 - left) * 14f - (1 - left) * (1 - left) * 5f;

        public static string Format(float t)
        {
            int ms = Mathf.Max(0, Mathf.RoundToInt(t * 1000));
            return $"{ms / 60000}:{ms / 1000 % 60:00}.{ms % 1000:000}";
        }

        public void Message(int player, string text, float seconds, Color color)
        {
            Panel p = panels[player];
            p.message = text;
            p.color = color;
            p.left = p.length = seconds;
        }

        public void Took(int player) => panels[player].pop = PopTime;
        public void Used(int player, Item item) => panels[player].used = item;
        public void Hit(int player) => panels[player].hit = HitTime;
        /// <summary>Into a wormhole or out of one: blinded for a moment, which also hides the cut.</summary>
        public void Warp(int player, bool into)
        {
            panels[player].warp = WarpTime;
            panels[player].warpedIn = into;
        }
        public void Slung(int player, int size)
        {
            Message(player, Slings[size], 0.6f + 0.15f * size, Look.Charge[size]);
            panels[player].sling = size;
            panels[player].slung = SlungTime;
        }

        public void Reset()
        {
            foreach (var p in panels) p.left = p.pop = p.hit = p.danger = p.wasRoulette = p.wasChosen = p.slung = p.warp = 0;
        }

        public void Update(float dt)
        {
            foreach (var p in panels)
            {
                p.left -= dt;
                p.pop = Mathf.Max(0, p.pop - dt);
                p.hit = Mathf.Max(0, p.hit - dt);
                p.slung = Mathf.Max(0, p.slung - dt);
                p.warp = Mathf.Max(0, p.warp - dt);
            }
        }

        /// <param name="view">This player's part of the screen, in UI units.</param>
        public void Draw(RaceState state, int player, Rect view, float record)
        {
            PlayerState me = state.players[player];
            CarState car = state.cars[player];
            Panel panel = panels[player];

            if (panel.warp > 0)
            {
                float blind = panel.warp / WarpTime;
                UI.Fill(view, UI.Alpha(panel.warpedIn ? new Color(0.72f, 1f, 0.88f) : new Color(0.93f, 0.88f, 1f), 0.95f * blind * blind));
            }
            if (panel.hit > 0) UI.Vignette(view, new Color(1f, 0.35f, 0.12f, 0.9f * panel.hit / HitTime));
            if (car.stall > 0) UI.Vignette(view, new Color(0.25f, 0.45f, 1f, 0.35f * Mathf.Clamp01(car.stall)));
            Standing(state, player, view, record);
            Gauge(car, view);
            Slots(state, player, panel, view);
            Charge(car, panel, view);
            PhaseSlot(me, car, player, view);
            Map(state, player, view);
            Warning(me, panel, view);
            Title(state, view);

            if (panel.left <= 0) return;
            float k = panel.left / panel.length;
            int size = Mathf.RoundToInt((view.width < 1200 ? 72 : 100) * (1 + 0.6f * Mathf.Pow(k, 8)));
            UI.Text(new Rect(view.x, UI.H * 0.27f, view.width, 180), panel.message, size, UI.Alpha(panel.color, Mathf.Clamp01(k * 3)), TextAnchor.MiddleCenter, true, 4);
        }

        /// <summary>Which circuit this is, under the countdown. It is out of the way as soon as the race is on.</summary>
        void Title(RaceState state, Rect view)
        {
            float seen = Mathf.Clamp01((1f - state.time) / 0.5f);
            if (seen <= 0) return;
            Theme theme = Theme.Of(track);
            UI.Glow(new Vector2(view.center.x, UI.H * 0.64f + 60), 420, new Color(0, 0, 0, 0.5f * seen));
            UI.Text(new Rect(view.x, UI.H * 0.64f, view.width, 90), track.Layout.name, view.width < 1200 ? 60 : 84, UI.Alpha(Color.Lerp(theme.left, Color.white, 0.2f), seen), TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(view.x, UI.H * 0.64f + 86, view.width, 40), track.Layout.hour, 28, UI.Alpha(theme.right, seen), TextAnchor.MiddleCenter, true, 2);
        }

        void Standing(RaceState state, int player, Rect view, float record)
        {
            PlayerState me = state.players[player];
            Color mine = Make.PlayerColors[player];
            bool right = view.x > 0; // in split screen, hug the outer edge, clear of the scoreboard
            float x = right ? view.xMax - 430 : view.x + 30;
            var align = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            int place = Mathf.Max(1, (int)me.place), lap = Mathf.Min((int)me.laps + 1, Race.LapCount);
            UI.Glow(new Vector2(right ? view.xMax - 90 : view.x + 90, 100), 330, new Color(0, 0, 0, 0.45f));
            UI.Text(new Rect(x, 14, 400, 104), place + Suffix[place < 4 ? place : 0], 88, mine, align, true, 3);

            // A dash for every lap.
            for (int i = 0; i < Race.LapCount; i++)
            {
                var dash = new Rect(right ? view.xMax - 30 - (Race.LapCount - i) * 58 : x + i * 58, 122, 50, 8);
                UI.Panel(dash, i < me.laps ? mine : i == lap - 1 ? Color.white : new Color(1, 1, 1, 0.25f));
            }
            UI.Text(new Rect(x, 134, 400, 40), $"LAP {lap} / {Race.LapCount}", 28, Color.white, align);
            UI.Text(new Rect(x, 170, 400, 38), Format(me.finish >= 0 ? me.finish : state.time - me.lapStart), 32, Color.white, align);
            string times = (me.laps > 0 ? "LAST " + Format(me.lastLap) : "") + (record > 0 ? (me.laps > 0 ? "   " : "") + "RECORD " + Format(record) : "");
            UI.Text(new Rect(x, 206, 400, 30), times, 20, UI.Muted, align, true, 1);

            int rival = 1 - player;
            float gap = state.cars[rival].pose.progress - state.cars[player].pose.progress;
            string where = Mathf.Abs(gap) < 5 ? "alongside" : $"{Mathf.Abs(gap):0} m {(gap > 0 ? "ahead" : "behind")}";
            UI.Text(new Rect(x, 236, 400, 34), $"{Make.PlayerName(rival)} {where}", 22, Make.PlayerColors[rival], align, true, 1);
        }

        /// <summary>Speed: a ring of lights round the number, with the boost meter underneath.</summary>
        static void Gauge(in CarState car, Rect view)
        {
            var c = new Vector2(view.xMax - 178, UI.H - 210);
            UI.Glow(c, 230, new Color(0, 0, 0, 0.55f));
            const int dots = 34;
            float speed = Mathf.Clamp01(car.Speed / 140f);
            for (int i = 0; i < dots; i++)
            {
                float t = (float)i / (dots - 1), a = Mathf.Lerp(-215f, 35f, t) * Mathf.Deg2Rad;
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 134;
                Color hue = t < 0.55f ? Color.Lerp(Look.Cyan, new Color(0.62f, 0.45f, 1f), t / 0.55f) : Color.Lerp(new Color(0.62f, 0.45f, 1f), Look.Pink, (t - 0.55f) / 0.45f);
                bool lit = t <= speed;
                if (lit) UI.Glow(at, 17, UI.Alpha(hue, 0.55f));
                UI.Circle(at, lit ? 6.5f : 4f, lit ? Color.Lerp(hue, Color.white, 0.35f) : new Color(1, 1, 1, 0.22f));
            }
            int kmh = Mathf.RoundToInt(car.Speed * 3.6f);
            UI.Text(new Rect(c.x - 130, c.y - 66, 260, 110), kmh.ToString(), 92, car.boosting ? Look.Cyan : Color.white, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(c.x - 130, c.y + 34, 260, 30), "KM/H", 20, UI.Muted, TextAnchor.MiddleCenter, true, 1);

            // Boost: cells that fill up.
            const int cells = 10;
            const float wide = 27, high = 24;
            float left = c.x - cells * (wide + 4) * 0.5f + 2, y = c.y + 108;
            Color fill = car.boosting ? Color.white : car.drifting || car.drafting ? Look.Pink : car.meter >= 1 ? Color.Lerp(Look.Gold, Color.white, UI.Pulse(9f) * 0.5f) : Look.Cyan;
            UI.Panel(new Rect(left - 8, y - 8, cells * (wide + 4) + 12, high + 16), new Color(0, 0, 0, 0.5f));
            for (int i = 0; i < cells; i++)
            {
                var cell = new Rect(left + i * (wide + 4), y, wide, high);
                UI.Panel(cell, new Color(1, 1, 1, 0.13f));
                float full = Mathf.Clamp01(car.meter * cells - i);
                if (full > 0) UI.Panel(new Rect(cell.x, cell.y + high * (1 - full), wide, high * full), fill);
            }
            UI.Text(new Rect(c.x - 130, y - 40, 260, 28), car.turbo ? "TURBO" : car.drafting ? "SLIPSTREAM" : car.drifting ? "DRIFT" : "BOOST", 18, car.turbo ? ItemColors[(int)Item.Turbo] : UI.Alpha(Color.white, 0.75f), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>What the drift has saved up: a bar for each size of slingshot. They flash as it is let go.</summary>
        static void Charge(in CarState car, Panel panel, Rect view)
        {
            const float high = 15, apart = 8;
            float wide = view.width < 1200 ? 76 : 104; // clear of the speed in split screen
            float flash = panel.slung / SlungTime;
            if (!car.drifting && flash <= 0) return;
            int level = car.drifting ? Car.LevelOf(car.charge) : panel.sling;
            float left = view.center.x - Car.ChargeLevels * (wide + apart) * 0.5f + apart * 0.5f, y = UI.H - 48 - SlotSize - 78 - 26 * (car.drifting ? 0 : 1 - flash);
            float seen = car.drifting ? 1 : flash;
            if (level > 0) UI.Glow(new Vector2(view.center.x, y + high * 0.5f), 150 + 30 * level, UI.Alpha(Look.Charge[level], 0.22f * seen));
            for (int i = 0; i < Car.ChargeLevels; i++)
            {
                var bar = new Rect(left + i * (wide + apart), y, wide, high);
                UI.Panel(new Rect(bar.x - 3, bar.y - 3, wide + 6, high + 6), new Color(0, 0, 0, 0.55f * seen));
                UI.Panel(bar, new Color(1, 1, 1, 0.14f * seen));
                float full = car.drifting ? Car.Filled(car.charge, i) : i < level ? 1 : 0;
                if (full <= 0) continue;
                // Every bar turns to the colour of the size reached, and the one filling up shows the next.
                Color hue = Look.Charge[i < level ? level : i + 1];
                float lit = car.drifting ? (i < level ? 0.25f * UI.Pulse(8f + 5f * level) : 0) : flash;
                UI.Panel(new Rect(bar.x, bar.y, wide * full, high), UI.Alpha(Color.Lerp(hue, Color.white, lit), (i < level ? 1 : 0.8f) * seen));
            }
        }

        /// <summary>What the player is holding: the chosen item, and beside it the ones that scrolling gets to, the next on top.</summary>
        static void Slots(RaceState state, int player, Panel panel, Rect view)
        {
            int chosen = (int)state.players[player].chosen;
            Slot held = state.SlotOf(player, chosen);
            if (chosen != panel.wasChosen) panel.pop = PopTime * 0.6f;
            else if (held.roulette <= 0 && panel.wasRoulette > 0) panel.pop = PopTime;
            panel.wasChosen = chosen;
            panel.wasRoulette = held.roulette;

            var c = new Vector2(view.center.x, UI.H - 48 - SlotSize * 0.5f);
            bool others = false;
            for (int i = 1; i < Items.Slots; i++)
            {
                Slot slot = state.SlotOf(player, (chosen + i) % Items.Slots);
                others |= slot.item != Item.None;
                float down = i == 1 ? -0.5f : 0.5f; // level with the top of the big one, and with its bottom
                Holder(new Vector2(c.x + (SlotSize + SmallSlot) * 0.5f + 12, c.y + down * (SlotSize - SmallSlot)), SmallSlot, slot, 0, false);
            }
            string key = Controls.Say(player, "Q", "COMMA", "R STICK");
            if (others) UI.Text(new Rect(c.x + (SlotSize + SmallSlot) * 0.5f + 12 - 60, c.y + SlotSize * 0.5f + 4, 120, 30), key, 20, UI.Alpha(Color.white, 0.8f), TextAnchor.MiddleCenter, true, 1);

            float pop = panel.pop / PopTime, size = SlotSize * (1 + 0.28f * pop * pop);
            Holder(c, size, held, pop, true);
            if (!held.Ready) return;
            key = Controls.Say(player, "E", "R CTRL", "X");
            UI.Text(new Rect(c.x - 150, c.y - size * 0.5f - 40, 300, 32), Name(held.item), 24, ItemColors[(int)held.item], TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(c.x - 150, c.y + size * 0.5f + 4, 300, 30), key, 20, UI.Alpha(Color.white, 0.8f), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>One slot and what is in it. While the draw is on, the pictures whirl past.</summary>
        static void Holder(Vector2 c, float size, in Slot slot, float pop, bool chosen)
        {
            bool drawing = slot.roulette > 0, holding = slot.item != Item.None;
            float edge = chosen ? 4 : 2;
            Color tint = slot.Ready ? ItemColors[(int)slot.item] : new Color(0.6f, 0.65f, 0.75f);
            if (chosen && slot.Ready) UI.Glow(c, size * (1.05f + 0.10f * UI.Pulse(6f)), UI.Alpha(tint, 0.5f));
            UI.Panel(new Rect(c.x - size * 0.5f - edge, c.y - size * 0.5f - edge, size + edge * 2, size + edge * 2), UI.Alpha(tint, !holding ? 0.3f : chosen ? 0.95f : 0.6f));
            UI.Panel(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), new Color(0.03f, 0.04f, 0.07f, holding ? 0.92f : 0.45f));
            if (!holding) return;

            if (drawing)
            {
                // Slower and slower, two pictures at a time sliding down.
                float at = Spun(slot.roulette), slide = at - Mathf.Floor(at);
                int now = 1 + (int)at % ((int)Item.Count - 1);
                float inner = size * 0.62f * (1 - 0.35f * Mathf.Abs(slide - 0.5f) * 2);
                UI.Image(new Rect(c.x - inner * 0.5f, c.y - inner * 0.5f + (slide - 0.5f) * size * 0.3f, inner, inner), icons[now], UI.Alpha(ItemColors[now], 1 - Mathf.Abs(slide - 0.5f) * 1.4f));
                return;
            }
            float icon = size * 0.72f;
            UI.Image(new Rect(c.x - icon * 0.5f, c.y - icon * 0.5f, icon, icon), icons[(int)slot.item], Color.Lerp(tint, Color.white, 0.25f + 0.75f * pop));
        }

        /// <summary>The phase glitch, left of the item: running out while it is on, then filling up until it can be used again.</summary>
        static void PhaseSlot(in PlayerState me, in CarState car, int player, Rect view)
        {
            const float size = PhaseSize;
            bool on = car.phase > 0, ready = me.recharge <= 0;
            float full = on ? Mathf.Clamp01(car.phase / Items.PhaseTime) : 1 - Mathf.Clamp01(me.recharge / Items.PhaseWait);
            var box = new Rect(view.center.x - SlotSize * 0.5f - 28 - size, UI.H - 48 - size, size, size);
            Color tint = on ? Color.Lerp(Look.Cyan, Look.Pink, UI.Pulse(14f)) : PhaseColor;
            if (on || ready) UI.Glow(box.center, size * (1.0f + 0.08f * UI.Pulse(5f)), UI.Alpha(tint, on ? 0.7f : 0.4f));
            UI.Panel(new Rect(box.x - 3, box.y - 3, size + 6, size + 6), UI.Alpha(tint, on || ready ? 0.95f : 0.3f));
            UI.Panel(box, new Color(0.03f, 0.04f, 0.07f, 0.9f));
            if (full > 0 && !ready) UI.Panel(new Rect(box.x, box.y + size * (1 - full), size, size * full), UI.Alpha(tint, on ? 0.55f : 0.28f));
            float icon = size * 0.8f;
            UI.Image(new Rect(box.center.x - icon * 0.5f, box.center.y - icon * 0.5f, icon, icon), phaseIcon, on || ready ? Color.Lerp(tint, Color.white, 0.35f) : new Color(1, 1, 1, 0.35f));
            UI.Text(new Rect(box.center.x - 80, box.y - 34, 160, 28), "PHASE", 18, UI.Alpha(on || ready ? tint : Color.white, on || ready ? 1 : 0.5f), TextAnchor.MiddleCenter, true, 1);
            string key = Controls.Say(player, "F", "PERIOD", "Y");
            UI.Text(new Rect(box.center.x - 80, box.yMax + 4, 160, 30), key, 20, UI.Alpha(Color.white, ready ? 0.8f : 0.4f), TextAnchor.MiddleCenter, true, 1);
        }

        static string Name(Item item) => item == Item.Seeker ? "ROCKET" : item.ToString().ToUpperInvariant();

        void Map(RaceState state, int player, Rect view)
        {
            // Traffic first, so the players' dots are on top.
            var area = new Rect(view.x + 30, UI.H - 48 - MapSize, MapSize, MapSize);
            UI.Glow(area.center, MapSize * 0.8f, new Color(0, 0, 0, 0.4f));
            UI.Image(area, map, new Color(0.85f, 0.9f, 1f, 0.6f));
            Vector2 On(int lane, float s)
            {
                Vector3 p = (track.At(lane, s).pos - mapOrigin) * mapScale;
                return new Vector2(area.x + p.x * MapSize, area.yMax - p.z * MapSize);
            }
            foreach (var m in state.mines) if (m.live) UI.Circle(On(m.lane, m.s), 4, ItemColors[(int)Item.Mine]);
            for (int i = Race.CarCount - 1; i >= 0; i--)
            {
                CarPose pose = state.cars[i].pose;
                Vector2 at = On(pose.lane, pose.progress);
                if (i >= Race.Players) { UI.Circle(at, 5, new Color(1, 1, 1, 0.7f)); continue; }
                UI.Glow(at, 20, UI.Alpha(Make.PlayerColors[i], 0.6f));
                UI.Circle(at, i == player ? 11 : 9, Color.black);
                UI.Circle(at, i == player ? 9 : 7, Make.PlayerColors[i]);
            }
            foreach (var r in state.seekers)
                if (r.live)
                {
                    Vector2 at = On(r.lane, r.s);
                    UI.Glow(at, 18, new Color(1f, 0.4f, 0.1f, 0.4f + 0.5f * UI.Pulse(20f)));
                    UI.Circle(at, 5, new Color(1f, 0.75f, 0.4f));
                }
        }

        /// <summary>A rocket on your tail: the closer it is, the faster it flashes.</summary>
        static void Warning(in PlayerState me, Panel panel, Rect view)
        {
            if (me.threat <= 0) { panel.danger = 0; return; }
            panel.danger += Time.deltaTime * (3f + 12f * me.threat);
            float on = Mathf.Repeat(panel.danger, 1) < 0.55f ? 1 : 0.25f;
            var red = new Color(1f, 0.22f, 0.15f);
            UI.Vignette(view, UI.Alpha(red, 0.55f * me.threat * on));
            float y = UI.H - 48 - SlotSize - 142;
            UI.Image(new Rect(view.center.x - 34, y - 34, 68, 68), icons[(int)Item.Seeker], UI.Alpha(red, on));
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                    UI.Triangle(new Rect(view.center.x + side * (64 + i * 34) - 13, y - 11, 26, 24), UI.Alpha(red, on * (0.35f + 0.65f * Mathf.Clamp01(me.threat * 3 - i))));
        }
    }
}
