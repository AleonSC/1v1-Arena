using System;
using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// What is written over it all. In each player's own part of the screen: what their hand would take, how far along they are, what
    /// they hold, and what goes wrong right now. Never whether a job is right: Mission Control says that at the end, on the whole screen.
    /// </summary>
    public sealed class EndsHud
    {
        static readonly Color Back = new Color(0f, 0f, 0f, 0.5f), Good = new Color(0.32f, 0.92f, 0.50f), Amber = new Color(1f, 0.62f, 0.18f), Ink = new Color(0.10f, 0.12f, 0.15f);
        static readonly string[] rooms = { "GALLEY", "NODE", "LAB", "CARGO", "CUPOLA" }, stops = { "CARGO", "GALLEY", "LAB", "NODE CABLES", "LAB CABLES" };
        static readonly Color[] tones = { Make.Hex("#f08a24"), Color.white, Make.Hex("#2fae6b"), Make.Hex("#8a63d2"), Color.white };
        static Texture2D corner, arrow, cross;

        readonly float[] shown = new float[2];
        float told;

        public EndsHud()
        {
            if (corner != null) return;
            float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - r; }
            corner = Shape(64, p => Mathf.Min(Seg(p, new Vector2(-0.8f, 0.8f), new Vector2(0.4f, 0.8f), 0.13f), Seg(p, new Vector2(-0.8f, 0.8f), new Vector2(-0.8f, -0.4f), 0.13f)));
            arrow = Shape(96, p => Mathf.Min(Seg(p, new Vector2(-0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f), Seg(p, new Vector2(0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f)));
            cross = Shape(96, p => Mathf.Min(Seg(p, new Vector2(-0.6f, -0.6f), new Vector2(0.6f, 0.6f), 0.17f), Seg(p, new Vector2(-0.6f, 0.6f), new Vector2(0.6f, -0.6f), 0.17f)));
        }

        /// <summary>A white picture of whatever `inside` is below zero for; -1 to 1 both ways, up is up.</summary>
        static Texture2D Shape(int n, Func<Vector2, float> inside)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - inside(new Vector2((x + 0.5f) * 2f / n - 1f, (y + 0.5f) * 2f / n - 1f)) * n * 0.5f)));
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public void Reset() { shown[0] = shown[1] = 0f; told = 0f; }

        public void Tick(Cleanup c, bool open, float dt)
        {
            for (int p = 0; p < 2; p++) shown[p] = Mathf.MoveTowards(shown[p], c.Over ? c.Report.Score(p, c.Since) : 0f, dt * 8f);
            if (open) told += dt;
        }

        // ---------------------------------------------------------------- small helpers

        static void Put(Texture t, Vector2 at, float size, Color c) => UI.Image(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), t, c);

        /// <summary>The same, turned clockwise by so many degrees. `left` is where the group it is drawn in starts: GUI.matrix counts from the edge of the screen.</summary>
        static void Put(Texture t, Vector2 at, float size, Color c, float turn, float left)
        {
            var was = GUI.matrix;
            var pivot = new Vector2(at.x + left, at.y);
            GUI.matrix = was * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, turn), Vector3.one) * Matrix4x4.Translate(-pivot);
            Put(t, at, size, c);
            GUI.matrix = was;
        }

        /// <summary>Where something is on the screen. False if it is behind the eye.</summary>
        static bool Spot(Camera eye, Vector3 world, float left, out Vector2 at, out float far)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale - left, (Screen.height - p.y) / UI.Scale);
            far = p.z;
            return p.z > 0.1f;
        }

        static string Key(int player, string first, string second, string pad) => "[" + (Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second)) + "]";
        static string Use(int p) => Key(p, "Click", "Enter", "RT");
        static string Hold(int p) => Key(p, "Space", "R Shift", "A");
        static string Toss(int p) => Key(p, "Right click", "O", "LT");

        static void Bar(Rect r, float full, Color c)
        {
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Back);
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(full), r.height), c);
        }

        static void Label(Rect r, int label, float alpha = 1f)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(r, EndsLook.Labels, EndsLook.Label(label));
            GUI.color = old;
        }

        /// <summary>Text that stays easy to read on white walls.</summary>
        static void Say(Rect r, string text, int size, Color c, float back = 0.55f)
        {
            float wide = UI.Measure(UI.StripTags(text), size, true) + 28f;
            UI.Panel(new Rect(r.center.x - wide / 2f, r.y, wide, r.height), new Color(0.04f, 0.05f, 0.08f, back * c.a), true);
            UI.Text(r, text, size, c, TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>Which way to go for something, as seen: 0 is ahead or up, clockwise.</summary>
        static float Bearing(Camera eye, Vector3 to)
        {
            Vector3 own = eye.transform.InverseTransformDirection(to);
            return Mathf.Atan2(own.x, own.z * 0.6f + own.y) * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Cleanup c, EndsView view, bool open)
        {
            float w = UI.W;
            if (c.Over && view.Tour.enabled) { Inspection(c, w); return; }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                if (open) Own(c, view, p, new Rect(0f, 0f, r.width, r.height), r.x);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
        }

        void Own(Cleanup c, EndsView view, int p, Rect r, float left)
        {
            if (c.Over)
            {
                float t = c.Since;
                UI.Text(new Rect(r.x, 380f, r.width, 110f), "TIME'S UP!", Mathf.RoundToInt((r.width < 1200f ? 74f : 96f) * (1f + 0.6f * Mathf.Exp(-t * 10f))), Color.white, TextAnchor.MiddleCenter, true, 4);
                UI.Text(new Rect(r.x, 486f, r.width, 50f), "Mission Control is coming to inspect", 30, Amber, TextAnchor.MiddleCenter, true, 2);
                return;
            }
            var me = c.C[p];
            float hurt = Mathf.Clamp01(1f - view.SinceDazed[p] / 0.7f) * 0.45f;
            if (hurt > 0f) UI.Vignette(r, new Color(0.85f, 0.10f, 0.05f, hurt));
            Marks(c, view, p, r, left);
            if (me.Awake) Aim(c, view, p, r, left); else UI.Text(new Rect(r.x, r.center.y + 40f, r.width, 50f), "OOF!", 40, UI.Danger, TextAnchor.MiddleCenter, true, 3);
            Jobs(c, p, r);
            Hand(c, view, p, r, left);
            Warn(c, view, p, r, left);
            if (told < 16f) Hints(p, r, Mathf.Clamp01(16f - told));
        }

        /// <summary>What the hand would take hold of, and how far along it is.</summary>
        void Aim(Cleanup c, EndsView view, int p, Rect r, float left)
        {
            var me = c.C[p];
            var eye = view.Eye(p);
            Vector2 mid = r.center;
            var tone = Color.white;
            string says = null;
            float size = 0f;
            Vector2 at = mid;
            int slot = me.Busy ? me.At : me.Look.Slot;
            Vector3 on = Vector3.zero; float wide = 0f;
            if (me.Look.Thing >= 0 && !me.Busy) { on = view.ThingAt(me.Look.Thing); wide = Rules.Bulk[(int)c.T[me.Look.Thing].Kind] * 1.15f + 0.06f; }
            else if (slot >= 0) { var s = Station.All[slot]; on = s.Pos + s.Out * 0.05f; wide = s.Kind == Kind.Bag ? 0.46f : s.Kind == Kind.Plug ? 0.15f : 0.25f; }
            if (wide > 0f && Spot(eye, on, left, out var there, out float far)) { at = there; size = Mathf.Clamp(wide / far * 540f / Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * 0.5f), 14f, 330f); }
            // What it says goes under that, but never too far down
            float low = Mathf.Min(Mathf.Max(mid.y + 118f, at.y + size + 24f), r.yMax - 330f);

            if (me.Busy)
            {
                float done = me.Done / c.Needs(me);
                int k = c.In[slot];
                bool theirs = k >= 0 && c.T[k].Owner != p;
                tone = me.Work == Work.Undo ? Amber : Make.PlayerColors[p];
                says = me.Work == Work.Strap ? theirs ? "Making it yours" : "Strapping it down" : theirs ? "Undoing their straps" : "Undoing your strap";
                Bar(new Rect(mid.x - 110f, low, 220f, 14f), done, Color.Lerp(tone, Color.white, 0.25f));
                Say(new Rect(r.x, low + 22f, r.width, 34f), says, 23, Color.white);
            }
            else if (me.Look.Any)
            {
                if (me.Look.Thing >= 0) says = Use(p) + "  Take it";
                else if (me.Hand >= 0)
                {
                    int k = c.In[slot];
                    if (k < 0) says = Use(p) + (c.T[me.Hand].Kind == Kind.Plug ? "  Plug it in, hold to clamp" : "  Put it here, hold to strap");
                    else if (c.T[k].Strapped) { says = "Strapped. Your hands are full"; tone = UI.Danger; }
                    else says = Use(p) + "  Swap";
                }
                else
                {
                    ref var t = ref c.T[c.In[slot]];
                    if (t.Strapped) { bool theirs = t.Owner != p; says = "Hold " + Use(p) + (theirs ? "  Undo " + (t.Straps == 1 ? "their strap" : "their " + t.Straps + " straps") : "  Undo your strap"); tone = theirs ? Make.PlayerColors[1 - p] : tone; }
                    else says = Use(p) + "  Take out        Hold  " + (t.Owner == p ? "Strap down" : "Strap it as yours");
                }
                Say(new Rect(r.x, low + 22f, r.width, 34f), says, 23, tone == Color.white ? tone : Color.Lerp(tone, Color.white, 0.45f));
            }
            if (size > 0f)
                for (int k = 0; k < 4; k++)
                {
                    Vector2 off = new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f) * size;
                    Put(corner, at + off + new Vector2(1.5f, 1.5f), 11f, new Color(0f, 0f, 0f, 0.5f), k * 90f, left);
                    Put(corner, at + off, 11f, tone, k * 90f, left);
                }
            UI.Circle(mid, 5f, new Color(0f, 0f, 0f, 0.45f));
            UI.Circle(mid, 3f, Color.white);
        }

        /// <summary>The other one, behind walls too, but only for as long as they're at your straps.</summary>
        void Marks(Cleanup c, EndsView view, int p, Rect r, float left)
        {
            if (view.SinceAlarm[p] > 4f) return;
            var o = c.C[1 - p];
            if (!o.Busy || o.At != view.AlarmAt[p]) return;
            var eye = view.Eye(p);
            Vector3 there = Station.All[view.AlarmAt[p]].Pos;
            var tone = Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(14f));
            if (Spot(eye, there, left, out var at, out _) && at.x > 60f && at.x < r.width - 60f && at.y > 240f && at.y < r.height - 220f) { Put(cross, at, 20f, tone); return; }
            float turn = Bearing(eye, there - c.C[p].Pos);
            Vector2 way = Quaternion.Euler(0f, 0f, turn) * Vector2.down;
            Put(arrow, r.center + new Vector2(way.x * Mathf.Min(r.width * 0.36f, 420f), way.y * 270f), 26f, tone, turn, left);
        }

        void Jobs(Cleanup c, int p, Rect r)
        {
            var box = new Rect(r.x + 24f, 150f, 236f, 92f);
            UI.Panel(box, UI.Dark);
            UI.Fill(new Rect(box.x, box.y, 7f, box.height), Make.PlayerColors[p]);
            int jobs = c.Jobs(p), tight = c.Tight(p);
            UI.Text(new Rect(box.x + 22f, box.y + 6f, 60f, 54f), jobs.ToString(), 46, Color.white, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(box.x + 86f, box.y + 8f, 140f, 28f), jobs == 1 ? "job is yours" : "jobs are yours", 20, Color.white, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(box.x + 86f, box.y + 34f, 140f, 26f), tight + " strapped", 19, jobs == 0 ? UI.Muted : tight < jobs ? Amber : Good, TextAnchor.MiddleLeft, true, 0);
            int burn = c.Next;
            float to = burn >= 0 ? Rules.Burns[burn] - c.Time : 0f;
            UI.Text(new Rect(box.x + 22f, box.y + 62f, 210f, 24f), burn < 0 ? "No more engine burns" : to > 0f ? "Engines in " + Mathf.CeilToInt(to) + " s" : "ENGINES FIRING", 18, to > 0f && to < 12f ? Amber : UI.Muted, TextAnchor.MiddleLeft, true, 0);
        }

        /// <summary>What's in hand, and which way its room is.</summary>
        void Hand(Cleanup c, EndsView view, int p, Rect r, float left)
        {
            var me = c.C[p];
            if (me.Hand < 0) return;
            var t = c.T[me.Hand];
            bool narrow = r.width < 1200f;
            float wide = narrow ? 208f : 236f, high = wide * 200f / 408f;
            var card = new Rect(r.xMax - wide - 34f, r.yMax - high - 92f, wide, high);
            UI.Panel(new Rect(card.x - 10f, card.y - 10f, wide + 20f, high + 58f), UI.Dark);
            Label(card, t.Label);
            var room = t.Kind == Kind.Bag ? Room.Cargo : t.Kind == Kind.Plug ? me.Hand - Station.FirstPlug < 3 ? Room.Node : Room.Lab : t.Label < Labels.FirstLab ? Room.Galley : Room.Lab;
            bool here = Station.In(me.Pos) == room;
            var line = new Rect(card.x, card.yMax + 6f, wide, 34f);
            if (here) { UI.Text(line, t.Kind == Kind.Plug ? "Find its port" : "Find its place", 21, Color.white, TextAnchor.MiddleCenter, true, 0); return; }
            UI.Text(new Rect(line.x + 34f, line.y, wide - 34f, 34f), "To the " + rooms[(int)room].ToLower(), 21, Color.Lerp(tones[(int)room], Color.white, 0.35f), TextAnchor.MiddleCenter, true, 0);
            Put(arrow, new Vector2(line.x + 20f, line.center.y), 14f, Color.white, Bearing(view.Eye(p), Station.Next(me.Pos, Station.Middle(room)) - me.Pos), left);
        }

        /// <summary>What needs doing right now; only the most urgent of it.</summary>
        void Warn(Cleanup c, EndsView view, int p, Rect r, float left)
        {
            bool narrow = r.width < 1200f;
            float y = 258f, warn = c.Warning;
            if (warn > 0f || c.Burning)
            {
                bool lab = c.Falls(c.Next).z > 0f;
                bool blink = UI.Pulse(9f) > 0.35f;
                UI.Panel(new Rect(r.center.x - 300f, y, 600f, 122f), new Color(0.42f, 0.13f, 0.02f, 0.90f));
                UI.Text(new Rect(r.center.x - 300f, y + 8f, 600f, 62f), warn > 0f ? "ENGINES IN " + Mathf.CeilToInt(warn) : "HOLD ON!", 50, blink ? Color.white : Amber, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(r.center.x - 240f, y + 72f, 480f, 38f), "Everything loose flies to the " + (lab ? "lab" : "galley"), narrow ? 24 : 26, Color.white, TextAnchor.MiddleCenter, true, 1);
                float turn = Bearing(view.Eye(p), c.Falls(c.Next));
                Put(arrow, new Vector2(r.center.x - 262f, y + 60f), 26f, Color.white, turn, left); Put(arrow, new Vector2(r.center.x + 262f, y + 60f), 26f, Color.white, turn, left);
                y += 134f;
            }
            void Line(string text, float since, float life, Color tone)
            {
                float a = Mathf.Clamp01((life - since) * 2f);
                Say(new Rect(r.x, y, r.width, 46f), text, Mathf.RoundToInt(30f * (1f + 0.3f * Mathf.Exp(-since * 12f))), UI.Alpha(tone, a), 0.75f);
                y += 54f;
            }
            var o = c.C[1 - p];
            if (view.SinceStolen[p] < 3f) Line("THEY'RE TAKING OVER YOUR JOB IN THE " + rooms[(int)Station.All[view.StolenAt[p]].Room], view.SinceStolen[p], 3f, UI.Danger);
            else if (view.SinceAlarm[p] < 20f && o.Busy && o.Work == Work.Undo && o.At == view.AlarmAt[p]) Line("THEY'RE AT YOUR STRAPS IN THE " + rooms[(int)Station.All[view.AlarmAt[p]].Room] + "!", view.SinceAlarm[p], 20f, Color.Lerp(UI.Danger, Color.white, 0.4f * UI.Pulse(10f)));
            if (view.SinceBurn > Rules.BurnFor && view.SinceBurn < Rules.BurnFor + 3f && view.Lost[p] > 0) Line(view.Lost[p] == 1 ? "One of your jobs came loose" : view.Lost[p] + " of your jobs came loose", view.SinceBurn - Rules.BurnFor, 3f, Amber);
        }

        static void Hints(int p, Rect r, float a)
        {
            var box = new Rect(r.x + 24f, r.yMax - 172f, 330f, 132f);
            UI.Panel(box, UI.Alpha(UI.Dark, UI.Dark.a * a));
            void Line(int n, string key, string what)
            {
                UI.Text(new Rect(box.x + 16f, box.y + 10f + 28f * n, 130f, 28f), key, 19, UI.Alpha(UI.Accent, a), TextAnchor.MiddleLeft, true, 0);
                UI.Text(new Rect(box.x + 142f, box.y + 10f + 28f * n, 180f, 28f), what, 19, UI.Alpha(Color.white, a), TextAnchor.MiddleLeft, true, 0);
            }
            Line(0, Use(p), "take, put back"); Line(1, "Hold " + Use(p), "strap down"); Line(2, Hold(p), "push off a wall"); Line(3, Toss(p), "throw, shove");
        }

        // ---------------------------------------------------------------- the inspection

        void Inspection(Cleanup c, float w)
        {
            var report = c.Report;
            float t = c.Since;
            int n = report.Shown(t);
            bool verdict = t >= report.Verdict;
            float fresh = n > 0 ? t - report.When(n - 1) : 9f;

            // Both scores along the top, on either side of whose word counts
            const float wide = 260f, y = 118f;
            var plate = new Rect(w / 2f - 190f, y, 380f, 96f);
            UI.Panel(plate, UI.Dark);
            UI.Text(new Rect(plate.x, plate.y + 8f, plate.width, 40f), "MISSION CONTROL", 32, Color.white, TextAnchor.MiddleCenter, true, 1);
            var where = report.Where(t);
            UI.Text(new Rect(plate.x, plate.y + 48f, plate.width, 38f), verdict ? "The verdict" : where.stop >= 0 ? stops[where.stop] : "", 27, Amber, TextAnchor.MiddleCenter, true, 1);
            for (int p = 0; p < 2; p++)
            {
                var r = new Rect(p == 0 ? plate.x - wide - 14f : plate.xMax + 14f, y, wide, 96f);
                bool his = n > 0 && fresh < 0.45f && report.All[n - 1].Owner == p, right = his && report.All[n - 1].Right;
                UI.Panel(r, his ? Color.Lerp(right ? new Color(0.05f, 0.42f, 0.18f, 0.95f) : new Color(0.55f, 0.07f, 0.05f, 0.95f), UI.Dark, fresh / 0.45f) : UI.Dark);
                UI.Fill(new Rect(p == 0 ? r.x : r.xMax - 7f, r.y, 7f, r.height), Make.PlayerColors[p]);
                UI.Text(new Rect(r.x + 18f, r.y + 4f, r.width - 36f, 30f), Make.PlayerName(p), 21, Color.Lerp(Make.PlayerColors[p], Color.white, 0.25f), p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 1);
                UI.Text(new Rect(r.x + 18f, r.y + 28f, r.width - 36f, 66f), Mathf.RoundToInt(shown[p]).ToString(), Mathf.RoundToInt(58f * (1f + (his ? 0.3f * Mathf.Exp(-fresh * 10f) : 0f))), Color.white, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 2);
            }

            if (verdict)
            {
                float k = t - report.Verdict;
                string who = report.Winner < 0 ? "NOTHING BETWEEN THEM" : Make.PlayerName(report.Winner).ToUpper() + " CLEANED UP!";
                UI.Text(new Rect(0f, 850f, w, 110f), who, Mathf.RoundToInt(80f * (1f + 0.6f * Mathf.Exp(-k * 9f))), report.Winner < 0 ? Color.white : Color.Lerp(Make.PlayerColors[report.Winner], Color.white, 0.25f), TextAnchor.MiddleCenter, true, 4);
                string both = "";
                for (int p = 0; p < 2; p++) both += (p > 0 ? "          " : "") + UI.Colored(Make.PlayerName(p), Color.Lerp(Make.PlayerColors[p], Color.white, 0.3f)) + "  " + report.Rights[p] + " right, " + report.Wrongs[p] + " wrong";
                Say(new Rect(0f, 962f, w, 44f), both, 26, Color.white, 0.7f);
                return;
            }
            if (report.All.Count == 0) { Say(new Rect(0f, 900f, w, 60f), "Nobody has put anything back. Nothing!", 34, Color.white, 0.8f); return; }
            if (n == 0 || fresh > 1.5f) return;

            // The job that was just looked at: what it is, and where it was put
            var f = report.All[n - 1];
            float a = Mathf.Clamp01((1.5f - fresh) * 3f), pop = 1f + 0.10f * Mathf.Exp(-fresh * 14f);
            var card = new Rect(w / 2f - 330f, 872f, 660f, 132f);
            UI.Panel(card, UI.Alpha(UI.Dark, 0.94f * a));
            UI.Fill(new Rect(card.x, card.y, 9f, card.height), UI.Alpha(Make.PlayerColors[f.Owner], a));
            Label(new Rect(card.x + 28f, card.y + 18f, 196f, 96f), c.T[f.Thing].Label, a);
            UI.Text(new Rect(card.x + 226f, card.y + 18f, 56f, 96f), "in", 26, UI.Alpha(UI.Muted, a), TextAnchor.MiddleCenter, true, 0);
            Label(new Rect(card.x + 284f, card.y + 18f, 196f, 96f), c.Signs[f.Slot], a);
            var c_ = f.Right ? Good : UI.Danger;
            if (f.Right) UI.Tick(new Vector2(card.x + 530f, card.center.y), 62f * pop, UI.Alpha(c_, a)); else Put(cross, new Vector2(card.x + 530f, card.center.y), 27f * pop, UI.Alpha(c_, a));
            UI.Text(new Rect(card.x + 562f, card.y + 18f, 92f, 96f), f.Right ? "+1" : "-1", Mathf.RoundToInt(50f * pop), UI.Alpha(c_, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
