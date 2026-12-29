using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>The buttons, the kings' health, the wind, and everything written on the battlefield.</summary>
    public static class SiegeHud
    {
        const float Slot = 88f, Tall = 98f, Gap = 6f, Between = 16f;
        static readonly Color gold = new Color(1f, 0.82f, 0.3f), good = new Color(0.5f, 1f, 0.6f), warn = new Color(1f, 0.78f, 0.25f), bad = new Color(1f, 0.42f, 0.35f);

        static bool Shared => GameManager.LocalPlayer < 0;

        // ---------------------------------------------------------------- the bar

        static float Before(int i) => i * (Slot + Gap) + (i > 3 ? Between : 0f) + (i > 9 ? Between : 0f) + (i > 11 ? Between : 0f);
        static float Whole => Before(Tool.All.Length - 1) + Slot;

        /// <summary>The space for a player's buttons, and how big they are. Two players at one screen get half each.</summary>
        static Rect Bar(int side, out float size)
        {
            float room = Shared ? UI.W / 2f - 28f : UI.W - 40f;
            size = Mathf.Min(1f, room / Whole);
            float middle = !Shared ? UI.W / 2f : side == 0 ? UI.W / 4f : UI.W * 3f / 4f, wide = Whole * size;
            return new Rect(middle - wide / 2f, UI.H - 14f - Tall * size, wide, Tall * size);
        }

        static Rect Button(int side, int i)
        {
            var bar = Bar(side, out float size);
            return new Rect(bar.x + Before(i) * size, bar.y, Slot * size, bar.height);
        }

        /// <summary>Which button is at this spot, or -1.</summary>
        public static int ToolAt(SiegeHand hand, Vector2 at)
        {
            for (int i = 0; i < Tool.All.Length; i++) if (Button(hand.Side, i).Contains(at)) return i;
            return -1;
        }

        static void Buttons(SiegeState s, SiegeHand h)
        {
            var bar = Bar(h.Side, out float k);
            UI.Panel(new Rect(bar.x - 10f, bar.y - 8f, bar.width + 20f, bar.height + 16f), UI.Alpha(UI.Dark, 0.82f));
            for (int i = 0; i < Tool.All.Length; i++)
            {
                var t = Tool.All[i];
                var r = Button(h.Side, i);
                bool on = h.Picked == i && h.Weapon == 0, over = h.Over == i;
                int have = 0, most = 0;
                float wait = 0f;
                bool able = t.Price <= s.Gold[h.Side];
                if (t.Act == Act.Machine)
                {
                    most = Rules.Of((Kind)t.Which).Limit;
                    foreach (var e in s.Engines) if (e.Side == h.Side && (int)e.Kind == t.Which && !e.Falling) have++;
                    able &= have < most;
                }
                else if (t.Act == Act.Troop)
                {
                    wait = s.AtWar ? s.Wait[h.Side * 3 + t.Which] : 1f;
                    able &= SiegeHand.CanRecruit(s, h.Side, (Troop)t.Which) == Trouble.None || wait > 0f && s.AtWar;
                }
                var tint = Make.PlayerColors[h.Side];
                UI.Panel(r, on ? Color.Lerp(UI.Raised, tint, 0.45f) : over ? UI.Raised : UI.Mid);
                if (on) UI.Fill(new Rect(r.x + 8f * k, r.y, r.width - 16f * k, 4f * k), tint);
                var icon = new Rect(r.x + 10f * k, r.y + 12f * k, r.width - 20f * k, 58f * k);
                GameArt.SiegeIcon(i, over || on ? UI.Lift(icon, 2f, Color.clear) : icon, able ? 1f : 0.38f);
                if (wait > 0f) UI.Fill(new Rect(r.x + 4f, r.y + 4f + (r.height - 8f) * (1f - wait), r.width - 8f, (r.height - 8f) * wait), new Color(0.03f, 0.04f, 0.06f, 0.6f));
                int small = Mathf.RoundToInt(16f * Mathf.Max(k, 0.8f));
                if (!Shared && !Controls.OnPad(h.Side)) UI.Text(new Rect(r.x + 7f, r.y + 5f, 30f, 20f), Controls.Say(t.Key), 15, on ? Color.white : UI.Muted, TextAnchor.UpperLeft, true, 1);
                if (most > 0 && have > 0) UI.Text(new Rect(r.xMax - 40f, r.y + 5f, 33f, 20f), have + "/" + most, Mathf.RoundToInt(13f * Mathf.Max(k, 0.85f)), have >= most ? bad : UI.Muted, TextAnchor.UpperRight, true, 1);
                if (t.Act == Act.Troop && !s.AtWar) UI.Text(new Rect(r.x, r.yMax - 25f * k, r.width, 20f * k), "at war", small - 2, UI.Muted, TextAnchor.MiddleCenter, false, 1);
                else if (t.Price > 0) UI.Text(new Rect(r.x, r.yMax - 25f * k, r.width, 20f * k), t.Price.ToString(), small + 1, t.Price <= s.Gold[h.Side] ? gold : bad, TextAnchor.MiddleCenter, true, 1);
            }
            // What the button does.
            int shown = h.Over >= 0 ? h.Over : h.Weapon == 0 ? h.Picked : -1;
            var line = new Rect(bar.x, bar.y - 42f, bar.width, 28f);
            int size = Shared ? 17 : 20;
            if (shown >= 0) UI.Text(line, UI.Colored(Tool.All[shown].Name, UI.Accent) + "  " + (Controls.OnPad(h.Side) ? Tool.All[shown].What.Replace("Click ", "Press A on ") : Tool.All[shown].What), size, Color.white, Shared ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, false, 2);
            else if (s.Find(h.Weapon, out var w)) UI.Text(line, UI.Colored(w.Kind == Kind.FirePot ? "Fire pots" : w.Kind.ToString(), UI.Accent) + "  Point it, then " + Controls.Say(h.Side, "click", "Enter", "A") + " to fire. " + Controls.Say(h.Side, "Right click", "Right Shift", "B") + " to put it down", size, Color.white, Shared ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, false, 2);
        }

        // ---------------------------------------------------------------- along the top

        static void King(SiegeState s, int side, bool purse)
        {
            float wide = Mathf.Min(520f, UI.W / 2f - 420f), x = side == 0 ? 36f : UI.W - 36f - wide;
            var c = Make.PlayerColors[side];
            var bar = new Rect(x, 52f, wide, 24f);
            float health = s.King(side), low = health < 0.3f && health > 0f ? 0.6f + 0.4f * UI.Pulse(9f) : 1f;
            var align = side == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            UI.Text(new Rect(x, 18f, wide, 30f), "The " + (side == 0 ? "red" : "blue") + " king", 22, Color.Lerp(c, Color.white, 0.35f), align);
            UI.Text(new Rect(x, 18f, wide, 30f), Mathf.CeilToInt(health * Rules.KingHealth).ToString(), 22, health < 0.3f ? bad : Color.white, side == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UI.Panel(new Rect(bar.x - 4f, bar.y - 4f, bar.width + 8f, bar.height + 8f), UI.Dark);
            float filled = bar.width * Mathf.Clamp01(health);
            UI.Fill(new Rect(side == 0 ? bar.x : bar.xMax - filled, bar.y, filled, bar.height), UI.Alpha(c, low));
            for (int i = 1; i < 7; i++) UI.Fill(new Rect(bar.x + bar.width * i / 7f - 1f, bar.y, 2f, bar.height), new Color(0, 0, 0, 0.35f));
            if (!purse) return;
            var at = new Rect(x, 88f, wide, 34f);
            string text = UI.Colored(((int)s.Gold[side]).ToString(), gold) + UI.Colored(" gold   +" + s.Income[side].ToString("0.#") + " a second", UI.Muted);
            UI.Circle(new Vector2(side == 0 ? at.x + 13f : at.xMax - 13f, at.center.y), 12f, new Color(0.62f, 0.42f, 0.1f));
            UI.Circle(new Vector2(side == 0 ? at.x + 13f : at.xMax - 13f, at.center.y), 9.5f, gold);
            UI.Text(new Rect(at.x + (side == 0 ? 34f : 0f), at.y, at.width - 34f, at.height), text, 24, Color.white, align);
        }

        static void Wind(SiegeState s)
        {
            float mid = UI.W / 2f, y = 178f, k = Mathf.Clamp(s.Wind / 1.6f, -1f, 1f), length = 16f + 62f * Mathf.Abs(k);
            UI.Text(new Rect(mid - 100f, y - 33f, 200f, 22f), "Wind", 16, UI.Muted, TextAnchor.MiddleCenter, false);
            if (Mathf.Abs(k) < 0.08f) { UI.Circle(new Vector2(mid, y), 5f, UI.Alpha(Color.white, 0.8f)); return; }
            float way = Mathf.Sign(k);
            UI.Fill(new Rect(way > 0f ? mid - length / 2f : mid - length / 2f + 10f, y - 2.5f, length - 10f, 5f), UI.Alpha(Color.white, 0.85f));
            var keep = GUI.matrix;
            GUIUtility.RotateAroundPivot(way * 90f, new Vector2(mid + way * (length / 2f - 6f), y) * UI.Scale);
            UI.Triangle(new Rect(mid + way * (length / 2f - 6f) - 9f, y - 9f, 18f, 18f), UI.Alpha(Color.white, 0.9f));
            GUI.matrix = keep;
        }

        static void News(SiegeState s)
        {
            float mid = UI.W / 2f, t = s.Time;
            var big = new Rect(mid - 600f, 208f, 1200f, 60f);
            if (!s.AtWar)
            {
                float left = Rules.Truce - t;
                UI.Text(new Rect(mid - 600f, 204f, 1200f, 40f), left > 6f ? "Truce: build your castle" : "War in " + Mathf.CeilToInt(left), left > 6f ? 28 : 40, left > 6f ? Color.white : Color.Lerp(warn, Color.white, UI.Pulse(8f)));
                if (left > 6f) UI.Bar(new Rect(mid - 160f, 246f, 320f, 10f), left / Rules.Truce, warn);
                return;
            }
            float since = t - Rules.Truce, rush = t - (Rules.Length - Rules.Rush);
            if (since < 2.6f) UI.Title(big, "To war!", 64, UI.Alpha(UI.Accent, Mathf.Clamp01((2.6f - since) * 2f)));
            else if (rush > 0f && rush < 4f) UI.Title(big, "Last stand: twice the gold, faster weapons", 44, UI.Alpha(UI.Accent, Mathf.Clamp01((4f - rush) * 2f)));
        }

        // ---------------------------------------------------------------- on the battlefield

        static void Tag(Vector2 at, string text, Color c, int size = 20) => UI.Text(new Rect(at.x - 260f, at.y - 16f, 520f, 32f), text, size, c);

        /// <summary>A small bar over something, 0 to 1.</summary>
        static void Small(Vector2 at, float wide, float t, Color c)
        {
            UI.Fill(new Rect(at.x - wide / 2f - 2f, at.y - 2f, wide + 4f, 9f), new Color(0.03f, 0.04f, 0.06f, 0.75f));
            UI.Fill(new Rect(at.x - wide / 2f, at.y, wide * Mathf.Clamp01(t), 5f), c);
        }

        static void Machines(SiegeState s, SiegeCamera cam, List<SiegeHand> hands)
        {
            float scale = cam.Scale, wide = Mathf.Clamp(1.7f * scale, 20f, 70f);
            foreach (var e in s.Engines)
            {
                if (e.Falling || e.Kind == Kind.King) continue;
                SiegeHand owner = null;
                foreach (var h in hands) if (h.Side == e.Side) owner = h;
                var top = cam.ToScreen(e.At + new Vector2(0f, 2.75f));
                if (e.Built < 1f) { Small(top, wide, e.Built, UI.Muted); continue; }
                if (e.Health < 0.99f) Small(top, wide, e.Health, e.Health < 0.4f ? bad : good);
                if (owner == null || !Rules.Of(e.Kind).Aimed) continue;
                // Ready weapons have a light on; the others show how long it takes.
                var foot = cam.ToScreen(e.At + new Vector2(0f, -0.22f));
                bool held = owner.Weapon == e.Id, near = owner.Near == e.Id;
                if (e.Reload > 0f) Small(foot, wide, 1f - e.Reload, warn);
                else if (s.AtWar) UI.Circle(foot + new Vector2(0f, 2f), 5f + 1.5f * UI.Pulse(5f), good);
                if (held || near)
                {
                    var middle = cam.ToScreen(e.Middle + new Vector2(0f, 0.3f));
                    float half = 1.55f * scale;
                    UI.Corners(new Rect(middle.x - half, middle.y - half, half * 2f, half * 2f), held ? UI.Accent : Color.white);
                    if (near) Tag(top + new Vector2(0f, -22f), Controls.OnPad(owner.Side) ? s.AtWar ? "Hold A and move to aim, or press it" : "A to aim" : Controls.Say(s.AtWar ? "Hold and drag to aim, or click" : "Click to aim"), Color.white, 18);
                }
            }
            foreach (var m in s.Men)
                if (m.Health < 0.99f) Small(cam.ToScreen(m.At + new Vector2(0f, m.Kind == Troop.Ram ? 2.9f : 2.35f)), Mathf.Clamp((m.Kind == Troop.Ram ? 2f : 0.9f) * scale, 12f, 60f), m.Health, Color.Lerp(Make.PlayerColors[m.Side], Color.white, 0.25f));
        }

        /// <summary>Dots along the way a shot will go. They fade out: the rest is up to the player.</summary>
        static void Way(SiegeCamera cam, List<Vector2> path, float seen, Color c, float radius)
        {
            float far = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                far += (path[i] - path[i - 1]).magnitude;
                float a = Mathf.Clamp01((seen - far) / (seen * 0.45f));
                if (a <= 0f) return;
                UI.Circle(cam.ToScreen(path[i], -0.7f), radius * (0.6f + 0.4f * a), UI.Alpha(c, c.a * a));
            }
        }

        static void Hand(SiegeState s, SiegeCamera cam, SiegeHand h)
        {
            var c = Make.PlayerColors[h.Side];
            float scale = cam.Scale;
            var by = h.OnScreen + new Vector2(0f, -40f);
            if (h.Weapon != 0)
            {
                if (h.LastPath != null) Way(cam, h.LastPath, 1000f, new Color(1f, 1f, 1f, 0.22f), 3f);
                Way(cam, h.Path, 46f, new Color(1f, 0.95f, 0.75f, 0.95f), 5f);
            }
            else if (h.Tool.Act == Act.Wall && h.Over < 0)
            {
                if (h.Hovering || h.Dragging)
                {
                    var from = cam.ToScreen(h.Spot(h.From.x, h.From.y));
                    UI.Circle(from, 0.34f * scale, UI.Alpha(Color.white, 0.9f));
                    UI.Circle(from, 0.24f * scale, UI.Alpha(c, 1f));
                }
                if (h.Dragging)
                {
                    foreach (var p in h.Plan) UI.Circle(cam.ToScreen(h.Spot(p.C1, p.R1)), 0.2f * scale, UI.Alpha(Color.white, 0.85f));
                    Verdict(h, by);
                }
            }
            else if (h.Tool.Act == Act.Machine && h.Hovering)
            {
                var at = cam.ToScreen((h.Spot(h.Cell.x, h.Cell.y) + h.Spot(h.Cell.x + 1, h.Cell.y)) / 2f + new Vector2(0f, 1.15f));
                float half = 0.95f * scale;
                GameArt.SiegeIcon(h.Picked, new Rect(at.x - half, at.y - half, half * 2f, half * 2f), 0.85f);
                Verdict(h, by);
            }
            else if (h.Tool.Act == Act.Mend && h.Hovering) Tag(by, "Repair  " + UI.Colored(h.Price.ToString(), h.Price <= h.Gold ? gold : bad), Color.white);
            else if (h.Tool.Act == Act.Raze && h.Hovering) Tag(by, "Tear down  " + UI.Colored("+" + -h.Price, gold), Color.white);

            float said = (Time.unscaledTime - h.SaidAt) / 1.3f;
            if (said < 1f) Tag(h.OnScreen + new Vector2(0f, -66f - 14f * said), h.Said, UI.Alpha(bad, Mathf.Clamp01((1f - said) * 3f)), 24);

            if (!h.NeedsCursor) return;
            float r = h.Dragging || h.Weapon != 0 ? 11f : 14f;
            UI.Circle(h.OnScreen, r + 3f, new Color(0f, 0f, 0f, 0.6f));
            UI.Circle(h.OnScreen, r, Color.white);
            UI.Circle(h.OnScreen, r - 4f, c);
        }

        /// <summary>The price of a plan, and whether it will hold.</summary>
        static void Verdict(SiegeHand h, Vector2 at)
        {
            if (h.Plan.Count == 0 && h.Tool.Act == Act.Wall && h.Trouble == Trouble.None) return;
            if (h.Trouble != Trouble.None && h.Trouble != Trouble.NoGold) { Tag(at, SiegeHand.Why(h.Trouble), bad); return; }
            string price = UI.Colored(h.Price.ToString(), h.Trouble == Trouble.NoGold ? bad : gold);
            if (h.Strain > 1f) price += UI.Colored("  Will break: needs a support", bad);
            else if (h.Strain > 0.8f) price += UI.Colored("  Shaky", warn);
            Tag(at, price, Color.white, 22);
        }

        // ----------------------------------------------------------------

        public static void Draw(SiegeState s, SiegeCamera cam, List<SiegeHand> hands)
        {
            if (s.Map < 0 || Event.current.type != EventType.Repaint) return;
            Machines(s, cam, hands);
            for (int side = 0; side < 2; side++)
            {
                bool mine = false;
                foreach (var h in hands) mine |= h.Side == side;
                King(s, side, mine);
            }
            Wind(s);
            News(s);
            foreach (var h in hands) Buttons(s, h);
            foreach (var h in hands) Hand(s, cam, h);
        }
    }
}
