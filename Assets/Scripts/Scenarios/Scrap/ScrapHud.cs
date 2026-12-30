using System;
using Scrap.Sim;
using UnityEngine;

namespace Scrap
{
    /// <summary>What is written over the picture: the parts list while building, and in the fight what is left of both robots.</summary>
    public sealed class ScrapHud
    {
        static readonly Color Ink = new Color(0.050f, 0.055f, 0.070f, 0.90f), Row = new Color(0.13f, 0.14f, 0.17f, 0.92f), White = new Color(0.98f, 0.97f, 0.94f), Pale = new Color(0.68f, 0.70f, 0.75f), Amber = new Color(1f, 0.74f, 0.18f), Good = new Color(0.45f, 0.88f, 0.42f), Bad = new Color(1f, 0.30f, 0.22f), Paper = new Color(0.98f, 0.96f, 0.90f);
        static readonly string[] partNames = { "BATTERY", "BRAIN", "LEFT", "RIGHT", "WEAPON" };

        const float Top = 158f, Wide = 500f, High = 45f, Gap = 4f, Pad_ = 16f;

        /// <summary>Who plays here, or less than 0 for whoever watches.</summary>
        readonly int viewer;
        readonly float[] heavy = new float[2], changed = new float[2], hurt = new float[2], frame = { 1f, 1f };
        string shout, under;
        Color shoutColor;
        float shoutLeft, shoutFor, time;
        int count = -1;
        float counted;
        Vector2 mouse;
        bool pointing;

        public ScrapHud(int viewer) { this.viewer = viewer; }

        bool Plays(int p) => viewer == p;
        static float K => Mathf.Min(1f, UI.W / 1700f);
        static int Px(float size, float k) => Mathf.Max(10, Mathf.RoundToInt(size * k));

        // ---------------------------------------------------------------- where the rows are

        Rect Panel(int p)
        {
            float k = K, wide = Wide * k, high = (Build.Rows + 1) * (High + Gap) * k + (High * 1.0f + 154f) * k;
            return new Rect(40f * k, Top * k, wide, high);
        }
        Rect RowAt(int p, int row)
        {
            var r = Panel(p);
            float k = K;
            return new Rect(r.x + Pad_ * k, r.y + (64f + row * (High + Gap)) * k, r.width - 2f * Pad_ * k, High * k);
        }

        /// <summary>Which row the mouse is on, from 1, and which way a click there goes: see Pad.</summary>
        public bool Pick(int p, Vector2 at, out int row, out int way)
        {
            row = way = 0;
            for (int i = 0; i <= Build.Rows; i++)
            {
                var r = Button(p, i);
                if (!r.Contains(at)) continue;
                row = i + 1;
                way = i == Build.Rows ? 3 : at.x < r.x + r.width * 0.60f ? at.x < r.x + r.width * 0.40f ? 3 : 1 : 2;
                return true;
            }
            return false;
        }
        Rect Button(int p, int row) { var r = RowAt(p, row); if (row == Build.Rows) { r.y += 66f * K; r.height *= 1.25f; } return r; }

        /// <summary>The two buttons for their favorite, under the panel's own.</summary>
        Rect Favorite(int p, int which) { var r = Button(p, Build.Rows); float gap = 8f * K, wide = (r.width - gap) / 2f; return new Rect(r.x + which * (wide + gap), r.yMax + 7f * K, wide, 34f * K); }
        public bool Loads(int p, Vector2 at) => Favorite(p, 0).Contains(at);
        public bool Keeps(int p, Vector2 at) => Favorite(p, 1).Contains(at);
        /// <summary>A word about that, instead of the note.</summary>
        public void Say(int p, string what) { said[p] = what; saidLeft[p] = 1.8f; }
        readonly string[] said = new string[2];
        readonly float[] saidLeft = new float[2];

        public void Point(bool on, Vector2 at) { pointing = on; mouse = at; }

        /// <summary>What a hit has cost somebody, where it landed.</summary>
        struct Bill { public Vector3 At; public string Much, Lost; public Color Tint; public float Age, Size, Aside; }
        readonly Bill[] bills = new Bill[6];
        int nextBill;
        /// <summary>The worst thing somebody has just lost, how bad that is, and for how long it is news.</summary>
        readonly string[] lost = new string[2];
        readonly int[] worst = new int[2];
        readonly float[] news = new float[2];
        static readonly string[] faces = { "FRONT", "BACK", "LEFT", "RIGHT", "TOP", "BELLY" }, insides = { "BATTERY DEAD", "BRAIN DEAD", "LEFT MOTOR DEAD", "RIGHT MOTOR DEAD", "WEAPON MOTOR DEAD" };

        void Lose(int p, int bad, string what) { if (news[p] > 0f && worst[p] > bad) return; lost[p] = what; worst[p] = bad; news[p] = 0.15f; }

        void Charge(int p, in Moment e)
        {
            bool blow = e.What == 1;
            int much = Mathf.Max(1, Mathf.RoundToInt(e.Power * 100f));
            bills[nextBill++ % bills.Length] = new Bill
            {
                At = e.At + Vector3.up * 0.35f, Much = "-" + much + "%", Lost = blow && news[p] > 0f ? lost[p] : null, Tint = viewer == p ? Bad : Amber,
                Size = blow ? Mathf.Lerp(62f, 104f, Mathf.InverseLerp(0.05f, 0.2f, e.Power)) : 36f, Age = 0f, Aside = p == 0 ? -130f : 130f, // both can be hit at once
            };
            if (blow) news[p] = 0f;
        }

        void Bills(ScrapView view)
        {
            foreach (var b in bills)
            {
                float lasts = b.Lost != null ? 1.5f : 1.1f;
                if (b.Much == null || b.Age >= lasts) continue;
                Vector3 v = view.Camera.WorldToViewportPoint(b.At);
                if (v.z < 0.2f) continue;
                float k = K, a = Mathf.Clamp01((lasts - b.Age) * 4f), big = 1f + 0.9f * Mathf.Exp(-b.Age * 16f), high = b.Size * 1.3f * k;
                float x = Mathf.Clamp(v.x * UI.W + b.Aside * k, 190f * k, UI.W - 190f * k), y = Mathf.Clamp((1f - v.y) * UI.H - (40f + 70f * (1f - Mathf.Exp(-b.Age * 3f))) * k, 170f * k, UI.H - 330f * k);
                UI.Title(new Rect(x - 250f * k, y - high * 0.5f, 500f * k, high), b.Much, Px(b.Size * big, k), UI.Alpha(Color.Lerp(b.Tint, Color.white, Mathf.Exp(-b.Age * 9f)), a));
                if (b.Lost != null) UI.Text(new Rect(x - 250f * k, y + high * 0.42f, 500f * k, 40f * k), b.Lost, Px(30f, k), UI.Alpha(White, a * Mathf.Clamp01(b.Age * 12f)), TextAnchor.MiddleCenter, true, 3);
            }
        }

        // ---------------------------------------------------------------- what happens

        public void Shout(string s, Color c, float lasts, string more = null) { shout = s; under = more; shoutColor = c; shoutLeft = shoutFor = lasts; }

        public void Happen(Box box, in Moment e)
        {
            int p = Mathf.Clamp(e.Who, 0, 1);
            Color own = Make.PlayerColors[p];
            switch (e.Kind)
            {
                case Happening.Heavy: heavy[p] = 1f; break;
                case Happening.Choice: changed[p] = 1f; break;
                case Happening.Begin: Shout("FIGHT!", Amber, 1.1f); count = -1; break;
                case Happening.Strike: if (e.What != 3) hurt[1 - p] = Mathf.Max(hurt[1 - p], Mathf.Clamp01(e.Power / 6000f)); break;
                case Happening.Toll: Charge(p, e); if (e.What == 1) hurt[p] = 1f; break;
                case Happening.Hole: Lose(p, 0, "PANEL TORN OFF"); break;
                case Happening.Plate: Lose(p, 1, faces[Mathf.Clamp(e.What, 0, 5)] + " PLATE GONE"); break;
                case Happening.Part: Lose(p, 2, insides[Mathf.Clamp(e.What, 0, 4)]); break;
                case Happening.Wheel: Lose(p, 3, box.Robots[p].Build.Drive switch { Drive.Tracks => "TRACK GONE", Drive.Legs => "LEG GONE", Drive.Hover => "FAN GONE", _ => "WHEEL GONE" }); break;
                case Happening.Disarmed: Shout("DISARMED!", own, 1.4f, Make.PlayerName(p).ToUpper() + " LOST THEIR WEAPON"); break;
                case Happening.Fire: Shout("ON FIRE!", new Color(1f, 0.5f, 0.15f), 1.1f); break;
                case Happening.Pit: Shout("THE PIT IS OPEN", Amber, 1.8f, "MIND THE MIDDLE"); break;
                case Happening.Count: count = e.What; counted = 0f; break;
                case Happening.Moving: count = -1; break;
                case Happening.Apart: Shout("BREAK!", White, 0.9f, "STUCK FOR TOO LONG"); break;
                case Happening.Won: count = -1; break;
            }
        }

        public void Update(Box box, float dt)
        {
            time += dt;
            shoutLeft = Mathf.Max(0f, shoutLeft - dt);
            counted += dt;
            for (int i = 0; i < bills.Length; i++) bills[i].Age += dt;
            for (int p = 0; p < 2; p++)
            {
                saidLeft[p] = Mathf.Max(0f, saidLeft[p] - dt); news[p] = Mathf.Max(0f, news[p] - dt);
                heavy[p] = Mathf.MoveTowards(heavy[p], 0f, dt * 1.6f); changed[p] = Mathf.MoveTowards(changed[p], 0f, dt * 4f); hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 2.5f);
                frame[p] = Mathf.MoveTowards(frame[p], box.Robots[p].Frame, dt * 0.35f);
            }
        }

        public void Draw(Box box, ScrapView view, bool open)
        {
            if (box.Phase == Phase.Build)
            {
                for (int p = 0; p < 2; p++) if (Plays(p)) Parts(box, p);
                Rivals(box);
                return;
            }
            if (box.Phase >= Phase.Fight) for (int p = 0; p < 2; p++) Left(box, p);
            if (box.Phase == Phase.Fight) Bills(view);
            if (box.Phase == Phase.Set) Names(box);
            if (box.Phase == Phase.Fight) { Counting(box, view); if (open) Hints(box); }
            if (box.Phase == Phase.Over && box.Age > 0.5f) Over(box);
            if (shoutLeft > 0f)
            {
                float since = shoutFor - shoutLeft, a = Mathf.Clamp01(shoutLeft * 4f), big = 1f + 0.8f * Mathf.Exp(-since * 15f);
                UI.Title(new Rect(0f, 250f, UI.W, 110f), shout, Mathf.RoundToInt(78 * big), UI.Alpha(Color.Lerp(shoutColor, Color.white, Mathf.Exp(-since * 6f)), a));
                if (under != null) UI.Text(new Rect(0f, 345f, UI.W, 40f), under, 26, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 2);
            }
        }

        // ---------------------------------------------------------------- building

        static string Name(in Build b) { int i = b.Known; return i >= 0 ? Build.Presets[i].Name : "One of a kind"; }

        static string Value(in Build b, int row) => row switch
        {
            0 => Name(b), 1 => Rules.Shapes[(int)b.Shape].Name, 2 => Rules.Drives[(int)b.Drive].Name, 3 => Rules.Weapons[(int)b.Weapon].Name, 4 => Rules.Sizes[b.Size], 5 => Rules.Metals[(int)b.Metal].Name, 11 => Rules.Extras[(int)b.Extra].Name,
            _ => b[row] == 0 ? "none" : b.Millimetres(b[row]).ToString("0.0") + " mm",
        };
        static string Note(in Build b, int row) => row switch
        {
            0 => "Ready to go. Change what you like below.", 1 => Rules.Shapes[(int)b.Shape].Note, 2 => Rules.Drives[(int)b.Drive].Note, 3 => Rules.Weapons[(int)b.Weapon].Note, 4 => "Heavier hits harder and takes longer to spin up", 5 => Rules.Metals[(int)b.Metal].Note, 11 => Rules.Extras[(int)b.Extra].Note,
            12 => "Both ready: into the box", _ => "Weighs " + b.PlateMass(row == 6 ? 0 : row == 7 ? 2 : row == 8 ? 1 : row == 9 ? 4 : 5).ToString("0.0") + (row == 7 ? " kg each side" : " kg"),
        };

        void Parts(Box box, int p)
        {
            var r = box.Robots[p];
            var b = r.Build;
            float k = K, pad = Pad_ * k;
            var panel = Panel(p);
            Color own = Make.PlayerColors[p];
            UI.Panel(panel, Ink);
            UI.Fill(new Rect(panel.x + 10f * k, panel.y + 8f * k, panel.width - 20f * k, 4f * k), own);
            UI.Text(new Rect(panel.x + pad, panel.y + 14f * k, panel.width, 44f * k), "BUILD YOUR ROBOT", Px(26f, k), White, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(panel.x, panel.y + 14f * k, panel.width - pad, 44f * k), Mathf.CeilToInt(box.Clock) + " s", Px(26f, k), box.Clock < 10f ? Bad : Amber, TextAnchor.MiddleRight, true, 0);
            for (int i = 0; i < Build.Rows; i++)
            {
                var q = RowAt(p, i);
                bool on = r.Row == i && !r.Done, hot = pointing && !r.Done && q.Contains(mouse);
                Color back = on ? Color.Lerp(Row, own, 0.34f + 0.3f * changed[p]) : hot ? Color.Lerp(Row, White, 0.12f) : Row;
                UI.Panel(q, UI.Alpha(back, r.Done ? 0.5f : 0.95f), true);
                UI.Text(new Rect(q.x + 12f * k, q.y, q.width * 0.4f, q.height), Build.RowNames[i], Px(17f, k), on ? White : Pale, TextAnchor.MiddleLeft, true, 0);
                var v = new Rect(q.x + q.width * 0.40f, q.y, q.width * 0.60f, q.height);
                bool plate = i >= 6 && i <= 10;
                if (!r.Done)
                {
                    Color arrow = on || hot ? White : UI.Alpha(Pale, 0.45f);
                    UI.Text(new Rect(v.x, v.y, 30f * k, v.height), "<", Px(22f, k), arrow, TextAnchor.MiddleCenter, true, 0);
                    UI.Text(new Rect(v.xMax - 30f * k, v.y, 30f * k, v.height), ">", Px(22f, k), arrow, TextAnchor.MiddleCenter, true, 0);
                }
                Color ink = i == 0 ? Amber : White;
                if (!plate) { string s = Value(b, i); UI.Text(new Rect(v.x + 28f * k, v.y, v.width - 56f * k, v.height), s, UI.Fits(s, v.width - 60f * k, Px(20f, k)), ink, TextAnchor.MiddleCenter, true, 0); continue; }
                for (int n = 0; n < Rules.MostPlate; n++)
                    UI.Fill(new Rect(v.x + (36f + n * 17f) * k, v.y + v.height * 0.28f, 13f * k, v.height * 0.44f), n < b[i] ? own : new Color(1f, 1f, 1f, 0.10f));
                UI.Text(new Rect(v.x + 138f * k, v.y, v.width - 170f * k, v.height), Value(b, i), Px(18f, k), White, TextAnchor.MiddleRight, true, 0);
            }
            // What it weighs.
            float mass = b.Mass, limit = b.Limit;
            bool fits = b.Legal;
            var bar = RowAt(p, Build.Rows);
            Color c = fits ? Good : Color.Lerp(Bad, White, heavy[p] * UI.Pulse(24f));
            UI.Text(new Rect(bar.x, bar.y, bar.width, 28f * k), "WEIGHT", Px(17f, k), Pale, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(bar.x, bar.y, bar.width, 28f * k), $"{mass:0.0} of {limit:0} kg" + (fits ? "" : "  TOO HEAVY"), Px(19f, k), c, TextAnchor.MiddleRight, true, 0);
            var line = new Rect(bar.x, bar.y + 30f * k, bar.width, 12f * k);
            UI.Fill(line, new Color(1f, 1f, 1f, 0.12f));
            UI.Fill(new Rect(line.x, line.y, line.width * Mathf.Min(1f, mass / (limit * 1.25f)), line.height), c);
            UI.Fill(new Rect(line.x + line.width / 1.25f - 1f, line.y - 4f * k, 2f, line.height + 8f * k), White);
            string note = saidLeft[p] > 0f ? said[p] : Note(b, r.Row);
            UI.Text(new Rect(bar.x, bar.y + 43f * k, bar.width, 24f * k), note, UI.Fits(note, bar.width, Px(17f, k)), saidLeft[p] > 0f ? Amber : Pale, TextAnchor.MiddleCenter, false, 0);
            // Ready?
            var go = Button(p, Build.Rows);
            bool here = r.Row == Build.Rows || pointing && go.Contains(mouse);
            UI.Panel(go, r.Done ? UI.Alpha(Good, 0.9f) : !fits ? UI.Alpha(Row, 0.9f) : here ? Amber : UI.Alpha(Color.Lerp(Row, Amber, 0.35f), 0.95f), true);
            UI.Text(go, r.Done ? "READY" : fits ? "INTO THE BOX" : "TOO HEAVY", Px(24f, k), r.Done || here && fits ? UI.Ink : White, TextAnchor.MiddleCenter, true, 0);
            for (int i = 0; i < 2; i++)
            {
                var f = Favorite(p, i);
                UI.Panel(f, pointing && f.Contains(mouse) ? Color.Lerp(Row, White, 0.2f) : Row, true);
                string s = (i == 0 ? Controls.Say("[R]", "[X]") : Controls.Say("[Q]", "[Y]")).Replace("[", "").Replace("]", "") + (i == 0 ? "   Load favorite" : "   Save favorite");
                UI.Text(f, s, UI.Fits(s, f.width - 12f * k, Px(18f, k)), UI.Alpha(White, i == 0 && r.Done ? 0.35f : 1f), TextAnchor.MiddleCenter, true, 0);
            }
            // What to press.
            float y = panel.yMax + 10f * k, x = panel.x;
            if (y + 34f * k > UI.H) y = UI.H - 36f * k;
            x = Cap(x, y, Controls.Say("[W] [S]", "[D-pad]"), "Part", k, 1f);
            if (!Controls.OnPad) x = Cap(x, y, Controls.Say("[A] [D]", ""), "Change", k, 1f);
            Cap(x, y, Controls.Say("[Space]", "[A]"), "Ready", k, 1f);
        }

        void Rivals(Box box)
        {
            for (int p = 0; p < 2; p++)
            {
                if (viewer == p) continue;
                string s = Make.PlayerName(p).ToUpper() + (box.Robots[p].Done ? " IS READY" : " IS STILL BUILDING");
                var r = new Rect(UI.W - 40f - 420f * K, (viewer < 0 ? 180f + 60f * p : 180f) * K, 420f * K, 46f * K);
                UI.Panel(r, Ink, true);
                UI.Circle(new Vector2(r.x + 24f * K, r.center.y), 7f * K, box.Robots[p].Done ? Good : UI.Alpha(Amber, 0.4f + 0.6f * UI.Pulse(3f)));
                UI.Text(new Rect(r.x + 42f * K, r.y, r.width - 50f * K, r.height), s, UI.Fits(s, r.width - 56f * K, Px(20f, K)), White, TextAnchor.MiddleLeft, true, 0);
            }
        }

        /// <summary>A key and what it does. Returns where the next one goes.</summary>
        static float Cap(float x, float y, string key, string what, float k, float a)
        {
            key = key.Replace("[", "").Replace("]", "");
            int size = Px(19f, k);
            float wide = Mathf.Max(32f * k, UI.Measure(key, size, true) + 16f * k), high = 32f * k;
            var r = new Rect(x, y, wide, high);
            UI.Panel(new Rect(r.x, r.y + 3f * k, r.width, r.height), new Color(0f, 0f, 0f, 0.5f * a), true);
            UI.Panel(r, UI.Alpha(Paper, a), true);
            UI.Text(r, key, size, UI.Alpha(UI.Ink, a), TextAnchor.MiddleCenter, true, 0);
            float next = UI.Measure(what, size, true);
            UI.Text(new Rect(r.xMax + 7f * k, y, next + 6f, high), what, size, UI.Alpha(White, 0.95f * a), TextAnchor.MiddleLeft, true, 1);
            return r.xMax + 7f * k + next + 18f * k;
        }

        // ---------------------------------------------------------------- the fight

        static Color Health(float v) => v <= 0f ? new Color(0.30f, 0.10f, 0.09f) : v > 0.55f ? Color.Lerp(Amber, Good, (v - 0.55f) / 0.45f) : Color.Lerp(Bad, Amber, v / 0.55f);

        void Left(Box box, int p)
        {
            var r = box.Robots[p];
            float k = K, wide = 470f * k, high = 150f * k, jolt = hurt[p] * Mathf.Sin(time * 70f) * 7f * k;
            bool right = p == 1;
            var q = new Rect((right ? UI.W - wide - 28f * k : 28f * k) + jolt, UI.H - high - 56f * k, wide, high);
            Color own = Make.PlayerColors[p];
            UI.Panel(q, UI.Alpha(Ink, 0.78f));
            float x = q.x + 14f * k, w = q.width - 28f * k;
            var align = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            string name = Make.PlayerName(p).ToUpper() + "  " + UI.Colored(Name(r.Build), Pale);
            UI.Text(new Rect(x, q.y + 6f * k, w, 30f * k), name, Px(22f, k), own, align, true, 0);

            // The frame: once that gives, it's over.
            var bar = new Rect(x, q.y + 40f * k, w, 20f * k);
            UI.Fill(bar, new Color(1f, 1f, 1f, 0.10f));
            void Fill(float v, Color c) { float l = bar.width * Mathf.Clamp01(v); UI.Fill(new Rect(right ? bar.xMax - l : bar.x, bar.y, l, bar.height), c); }
            Fill(frame[p], White); Fill(r.Dead ? 0f : r.Frame, r.Dead ? Bad : Color.Lerp(own, White, hurt[p] * 0.7f));

            // Its plates, laid out flat: nose, sides, back, roof, belly.
            float s = 13f * k, px = right ? q.xMax - 14f * k - 104f * k : x, py = q.y + 68f * k;
            for (int cell = 0; cell < Rules.Cells; cell++)
            {
                int face = Spec.FaceOf(cell), i = cell - Rules.FirstCell(face), cu = i % 4, cv = i / 4;
                if (face == (int)Face.Belly) continue;
                float left = 1f - Mathf.Clamp01(r.Wear[cell]);
                Rect at = (Face)face switch
                {
                    Face.Top => new Rect(px + 26f * k + cu * s, py + 13f * k + (3 - cv) * s, s, s),
                    Face.Front => new Rect(px + 26f * k + (3 - cu) * s, py + (1 - cv) * -5.5f * k + 5.5f * k, s, 5f * k),
                    Face.Back => new Rect(px + 26f * k + cu * s, py + 13f * k + 4f * s + 1.5f * k + (1 - cv) * 5.5f * k, s, 5f * k),
                    Face.Left => new Rect(px + 13f * k + cv * 5.5f * k, py + 13f * k + cu * s, 5f * k, s),
                    _ => new Rect(px + 26f * k + 4f * s + 1.5f * k + (1 - cv) * 5.5f * k, py + 13f * k + (3 - cu) * s, 5f * k, s),
                };
                UI.Fill(new Rect(at.x, at.y, at.width - 1f, at.height - 1f), Health(left));
            }

            // What is inside, and the weapon.
            float cx = right ? x : x + 118f * k, cw = w - 118f * k, bw = (cw - 4f * 5f * k) / 5f;
            for (int i = 0; i < 5; i++)
            {
                var b = new Rect(cx + i * (bw + 5f * k), q.y + 68f * k, bw, 26f * k);
                float v = r.Dead ? 0f : r.Parts[i];
                UI.Panel(b, UI.Alpha(Health(v), v <= 0f ? 0.55f + 0.35f * UI.Pulse(5f) : 0.9f), true);
                UI.Text(b, partNames[i], UI.Fits(partNames[i], bw - 6f, Px(14f, k)), v <= 0f ? new Color(1f, 0.8f, 0.75f) : UI.Ink, TextAnchor.MiddleCenter, true, 0);
            }
            var spec = r.Spec;
            var gauge = new Rect(cx, q.y + 102f * k, cw, 34f * k);
            float now = spec.Weapon.Spins ? Mathf.Clamp01(Mathf.Abs(r.Rate) / spec.Weapon.Rate) : r.Build.Weapon == Weapon.Flipper || r.Build.Weapon == Weapon.Flame ? r.Gas : 1f - Mathf.Clamp01(r.Wait / (r.Build.Weapon == Weapon.Ram ? Rules.RamWait : r.Build.Weapon == Weapon.Crusher ? Rules.JawsWait : r.Build.Weapon == Weapon.Hammer ? Rules.SwingWait : r.Build.Weapon == Weapon.Flipper ? Rules.FlipWait : 1f));
            // Until it bites again after a blow, it doesn't look ready either.
            if (spec.Weapon.Spins && r.Wait > 0f) now = Mathf.Min(now, Rules.BlowAt * Mathf.Clamp01(1f - r.Wait / Rules.BlowWait));
            // Wound up far enough for a blow.
            bool ready = spec.Weapon.Spins && r.WeaponWorks && now > Rules.BlowAt && r.Wait <= 0f;
            string say = !r.Armed ? "NO WEAPON" : !r.WeaponWorks ? "WEAPON DEAD" : spec.Weapon.Spins ? $"{Mathf.Abs(r.Rate) * spec.Radius * 3.6f:0} km/h" + (ready ? now > 0.9f ? "   FULL POWER" : "   HIT READY" : r.On ? "   WINDING UP" : "") : r.Build.Weapon == Weapon.Flipper || r.Build.Weapon == Weapon.Flame ? $"GAS {r.Gas * 100f:0}%" : spec.Weapon.Name.ToUpper();
            UI.Panel(gauge, new Color(1f, 1f, 1f, 0.09f), true);
            if (r.WeaponWorks) { float l = gauge.width * now; UI.Panel(new Rect(right ? gauge.xMax - l : gauge.x, gauge.y, Mathf.Max(8f, l), gauge.height), UI.Alpha(Color.Lerp(new Color(0.40f, 0.42f, 0.48f), Amber, now), 0.85f), true); }
            if (r.WeaponWorks && spec.Weapon.Spins) UI.Fill(new Rect((right ? gauge.xMax - gauge.width * Rules.BlowAt : gauge.x + gauge.width * Rules.BlowAt) - 1f, gauge.y, 2f, gauge.height), UI.Alpha(White, 0.7f));
            UI.Text(gauge, say, UI.Fits(say, gauge.width - 12f * k, Px(18f, k)), r.WeaponWorks ? White : Bad, TextAnchor.MiddleCenter, true, 1);
            if (r.Fire > 0f) UI.Text(new Rect(q.x, q.y - 34f * k, q.width, 30f * k), "BURNING", Px(24f, k), UI.Alpha(new Color(1f, 0.5f, 0.12f), 0.5f + 0.5f * UI.Pulse(12f)), align, true, 2);
            else if (r.Upside && r.Standing == 0 && !r.Dead && Plays(p) && r.Build.Extra == Extra.Righter) Cap(right ? q.xMax - 300f * k : q.x, q.y - 42f * k, Controls.Say("[Right click] / [E]", "[LT]"), "Back on your feet", k, 1f);
        }

        void Names(Box box)
        {
            if (box.Age > 2.3f) { float n = box.Age - 2.3f; UI.Title(new Rect(0f, 380f, UI.W, 130f), "READY", Mathf.RoundToInt(88f * (1f + 0.6f * Mathf.Exp(-n * 14f))), UI.Alpha(White, Mathf.Clamp01((Rules.SetSeconds - box.Age) * 6f))); return; }
            bool first = box.Age < 1.15f;
            int p = viewer == 1 ? (first ? 0 : 1) : first ? 1 : 0;
            float t = first ? box.Age : box.Age - 1.15f, slide = Mathf.Exp(-t * 11f) * 500f;
            var b = box.Robots[p].Build;
            float side = p == 0 ? -1f : 1f;
            var r = new Rect(UI.W * 0.5f - 460f + side * slide, UI.H - 300f, 920f, 100f);
            UI.Title(r, Name(b).ToUpper(), 84, White);
            UI.Text(new Rect(r.x, r.yMax, r.width, 40f), $"{Make.PlayerName(p).ToUpper()}   {b.Mass:0} kg   {Rules.Weapons[(int)b.Weapon].Name}   {Rules.Metals[(int)b.Metal].Name}", 26, Color.Lerp(Make.PlayerColors[p], White, 0.35f), TextAnchor.MiddleCenter, true, 2);
        }

        void Counting(Box box, ScrapView view)
        {
            for (int p = 0; p < 2; p++)
            {
                var r = box.Robots[p];
                if (r.Dead || r.Stuck <= Rules.CountGrace) continue;
                int n = Mathf.CeilToInt(r.Count);
                float big = 1f + 0.5f * Mathf.Exp(-counted * 9f);
                Vector3 v = view.Camera.WorldToViewportPoint(view.At(p) + Vector3.up * 0.5f);
                if (v.z > 0.2f) UI.Title(new Rect(v.x * UI.W - 150f, (1f - v.y) * UI.H - 130f, 300f, 120f), n.ToString(), Mathf.RoundToInt(92 * big), Color.Lerp(Bad, White, Mathf.Exp(-counted * 5f)));
                if (Plays(p)) UI.Text(new Rect(0f, 330f, UI.W, 46f), "GET MOVING!", 38, UI.Alpha(Bad, 0.6f + 0.4f * UI.Pulse(9f)), TextAnchor.MiddleCenter, true, 3);
            }
            float saws = box.Saws(out _);
            if (saws < 0f) UI.Text(new Rect(0f, 200f, UI.W, 40f), "FLOOR SAWS!", 30, UI.Alpha(Amber, 0.4f + 0.6f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>For the first seconds: what to press for the weapon they have.</summary>
        void Hints(Box box)
        {
            float a = Mathf.Clamp01((13f - box.Age) * 0.7f);
            if (a <= 0f) return;
            for (int p = 0; p < 2; p++)
            {
                if (!Plays(p)) continue;
                var b = box.Robots[p].Build;
                float k = K * 0.95f, x = UI.W * 0.5f - 440f * k, y = UI.H - 66f * k;
                if (b.Weapon != Weapon.Ram) x = Cap(x, y, Controls.Say("[Click]", "[RT]"), Rules.Weapons[(int)b.Weapon].Use, k, a);
                if (Rules.Weapons[(int)b.Weapon].Spins) x = Cap(x, y, Controls.Say("[Right click]", "[LT]"), "Other way", k, a);
                if (Rules.Drives[(int)b.Drive].Strafes) x = Cap(x, y, Controls.Say("[Left Shift]", "[A]"), "Hold to slide", k, a);
                Cap(x, y, Controls.Say("[Q]", "[Y]"), "Camera", k, a);
            }
        }

        void Over(Box box)
        {
            float t = box.Age - 0.5f, a = Mathf.Clamp01(t * 5f);
            string how = box.End switch { Ending.Wrecked => "WRECKED", Ending.Unplugged => "UNPLUGGED", Ending.CountedOut => "COUNTED OUT", Ending.Pit => "INTO THE PIT", Ending.TimeUp => "TIME'S UP", _ => "" };
            UI.Title(new Rect(0f, 215f, UI.W, 130f), how, Mathf.RoundToInt(104 * (1f + 0.7f * Mathf.Exp(-t * 14f))), UI.Alpha(Amber, a));
            string who = box.Winner < 0 ? "NOBODY WINS" : box.End == Ending.TimeUp ? Name(box.Robots[box.Winner].Build).ToUpper() + " IS IN BETTER SHAPE" : Name(box.Robots[box.Winner].Build).ToUpper() + " STILL STANDS";
            UI.Text(new Rect(0f, 340f, UI.W, 48f), who, 34, UI.Alpha(box.Winner < 0 ? White : Color.Lerp(Make.PlayerColors[box.Winner], White, 0.3f), a), TextAnchor.MiddleCenter, true, 3);
        }
    }
}
