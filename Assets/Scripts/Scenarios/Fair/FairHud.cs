using System;
using Fair.Sim;
using UnityEngine;
using Event = Fair.Sim.Event;

namespace Fair
{
    /// <summary>
    /// What is written over the picture: where they aim and what's left in the gun, points where they're made, and cards like a silent
    /// film's. The booth has its scores on plates of its own; in hard mode they hang along the top, with the way across the fair under them.
    /// </summary>
    public sealed class FairHud
    {
        static readonly Color Ink = new Color(0.055f, 0.05f, 0.045f), Paper = new Color(0.97f, 0.92f, 0.81f), Spent = new Color(0.30f, 0.28f, 0.25f);
        static Color Of(int p) => p == 0 ? new Color(0.92f, 0.16f, 0.12f) : new Color(0.16f, 0.38f, 0.93f);
        static Texture2D ring, edge, bold;

        enum Card { None, Cups, Clowns, Holes, Hoop, Hammer, Double, Tie }
        Card card;
        float carded = 99f;
        readonly float[] fired = { 9f, 9f }, scored = { 9f, 9f }, late = new float[2];
        readonly int[] ammo = { Rules.Shots, Rules.Shots }, had = new int[2];
        readonly bool[] shoved = new bool[2];

        public FairHud()
        {
            if (ring != null) return;
            ring = Shape(128, p => Mathf.Abs(p.magnitude - 0.80f) - 0.060f);
            edge = Shape(128, p => Mathf.Abs(p.magnitude - 0.80f) - 0.115f);
            bold = Shape(128, p => Mathf.Abs(p.magnitude - 0.80f) - 0.17f);
        }

        /// <summary>A white picture of whatever `inside` is below zero for; -1 to 1 both ways.</summary>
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

        // ---------------------------------------------------------------- what has happened

        public void Hear(Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1);
            switch (e.Kind)
            {
                case Ev.Shot: fired[who] = 0f; break;
                case Ev.Shove: shoved[who] = true; break;
                case Ev.Hurry: Say(Card.Double); break;
                case Ev.Sudden: Say(Card.Tie); break;
                case Ev.Cleared: if (e.N < 5) Say((Card)(e.N + 1)); break;
            }
        }
        void Say(Card what) { card = what; carded = 0f; }

        public void Tick(Game g, float dt)
        {
            carded += dt;
            for (int p = 0; p < 2; p++)
            {
                fired[p] += dt; scored[p] += dt;
                if (g.P[p].Score != had[p]) { scored[p] = 0f; had[p] = g.P[p].Score; }
                // Ahead of the host a shot may be taken back for a moment: that isn't shown
                int now = g.P[p].Ammo;
                late[p] = now > ammo[p] ? late[p] + dt : 0f;
                if (now <= ammo[p] || late[p] > 0.3f || !g.P[p].Loaded) ammo[p] = now;
            }
        }

        // ---------------------------------------------------------------- all of it

        /// <summary>eyes: red's, blue's and the one they share. own: whose hands are on this machine. ending: seconds since it was over, or below 0.</summary>
        public void Draw(Game g, FairShow show, FairEye[] eyes, bool[] own, bool open, float ending)
        {
            float w = UI.W;
            for (int k = 0; k < eyes.Length; k++)
            {
                if (!eyes[k].On) continue;
                var part = eyes[k].Part;
                var r = new Rect(part.x * w, 0f, part.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                Own(g, show, eyes[k].Seen, k < 2 ? k : -1, r.width, r.height, own, open, ending);
                GUI.EndGroup();
                if (part.x > 0f) UI.Fill(new Rect(r.x - 3f, 0f, 6f, UI.H), Ink);
            }
            if (g.Hard && ending < 0.6f) { Plates(g, w); if (g.Struck < 0f) Way(g, show, w); }
            if (ending > 1.0f) UI.Comic(new Rect(0f, UI.H * 0.80f, w, 110f), "THE END", 92, UI.Alpha(Paper, Mathf.Clamp01((ending - 1f) * 4f)));
        }

        static bool In(in Seen from, Vector3 spot, float w, float h, out Vector2 at)
        {
            bool ahead = FairShow.Place(from, spot, out var u);
            at = new Vector2(u.x * w, (1f - u.y) * h);
            return ahead;
        }

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second);

        void Own(Game g, FairShow show, in Seen from, int whose, float w, float h, bool[] own, bool open, float ending)
        {
            foreach (var t in show.Tags)
            {
                if (!In(from, t.At, w, h, out var at)) continue;
                float u = t.T / Tag.Lasts, big = Mathf.Lerp(1.7f, 1f, Mathf.Clamp01(t.T / 0.12f)) * (whose >= 0 && whose != t.Who ? 0.7f : 1f);
                at.y -= 34f + 26f * u;
                UI.Comic(new Rect(at.x - 100f, at.y - 40f, 200f, 80f), "+" + t.Points, Mathf.RoundToInt((t.Points >= 50 ? 62f : 46f) * big), UI.Alpha(Color.Lerp(Of(t.Who), Color.white, 0.10f), Mathf.Clamp01((1f - u) * 4f)), TextAnchor.MiddleCenter, 3.5f);
            }
            if (open && ending < 0f && g.Struck < 0f)
            {
                for (int p = 0; p < 2; p++)
                {
                    if (whose >= 0 && p != whose) continue;
                    var c = show.Cross(p, from);
                    Cross(g, p, new Vector2(c.x * w, (1f - c.y) * h));
                }
                if (whose >= 0) Told(g, whose, w, h, own[whose]);
            }
            for (int p = 0; p < 2; p++) if ((whose < 0 || p == whose) && own[p] && open && ending < 0f) Hint(g, show, from, p, w, h);
            Cards(whose, w, h);
        }

        static void Put(Texture t, Vector2 at, float size, Color c) => UI.Image(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), t, c);

        /// <summary>A ring where the shot goes, and round it the six that are in the gun.</summary>
        void Cross(Game g, int who, Vector2 at)
        {
            var p = g.P[who];
            bool able = g.Armed(p) && !p.Rang;
            float a = able ? 1f : 0.4f, r = 25f + 13f * Mathf.Exp(-fired[who] * 15f);
            Put(bold, at, r, UI.Alpha(Ink, 0.9f * a));
            Put(edge, at, r, UI.Alpha(Paper, a)); // or red's would be lost on a red balloon
            Put(ring, at, r, UI.Alpha(Of(who), a));
            UI.Circle(at, 5f, UI.Alpha(Ink, a)); UI.Circle(at, 3.1f, UI.Alpha(Paper, a));
            int full = p.Loaded ? ammo[who] : Mathf.FloorToInt(Rules.Shots * (1f - p.Loading / Rules.Reload));
            for (int i = 0; i < Rules.Shots; i++)
            {
                float turn = (i * 60f - 60f) * Mathf.Deg2Rad;
                var dot = at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (r + 11f);
                UI.Circle(dot, 6.4f, UI.Alpha(Ink, a)); UI.Circle(dot, 4.4f, UI.Alpha(i < full ? Paper : Spent, a));
            }
        }

        /// <summary>Things only this one needs to know.</summary>
        void Told(Game g, int who, float w, float h, bool own)
        {
            if (g.Bell >= 0f && !g.There[who] && g.There[1 - who]) UI.Comic(new Rect(0f, 236f, w, 60f), (Make.PlayerName(1 - who) + " is shooting already!").ToUpper(), 38, UI.Alpha(Paper, 0.6f + 0.4f * UI.Pulse(9f)), TextAnchor.MiddleCenter, 3.5f);
        }

        void Hint(Game g, FairShow show, in Seen from, int who, float w, float h)
        {
            var p = g.P[who];
            if (shoved[who] || p.Rest > 0f || !p.Steady) return;
            bool near = p.Act == Act.Booth ? g.Time > 6f && g.Time < 14f : (g.P[1 - who].Pos - p.Pos).magnitude < Rules.Reach && g.Time > 3f;
            if (!near) return;
            var c = show.Cross(who, from);
            UI.Comic(new Rect(c.x * w - 200f, (1f - c.y) * h + 50f, 400f, 40f), Key(who, "[E] SHOVE", "[O] SHOVE", "[LT] SHOVE"), 26, Paper, TextAnchor.MiddleCenter, 2.5f);
        }

        // ---------------------------------------------------------------- cards

        void Cards(int whose, float w, float h)
        {
            const float lasts = 3.4f;
            if (card == Card.None || carded > lasts) return;
            string title, more;
            switch (card)
            {
                case Card.Cups: title = "NOW THE CUPS"; more = "Everybody runs. Jump on their heads!"; break;
                case Card.Clowns: title = "NOW THE WATER GUNS"; more = "Roof to roof. Hold " + (whose < 0 ? "jump" : Key(whose, "[Space]", "[Right Shift]", "[A]")) + " to bounce higher"; break;
                case Card.Holes: title = "NOW SKI BALL"; more = "Burst pipes! Steer, and take the ramps"; break;
                case Card.Hoop: title = "NOW THE HOOP"; more = "Climb up. Then shoot straight down"; break;
                case Card.Hammer: title = "AND NOW, THE HAMMER"; more = "First to shoot it gets " + Rules.Bonus; break;
                case Card.Double: title = "DOUBLE POINTS"; more = "The last " + (int)Rules.Hurry + " seconds"; break;
                default: title = "A TIE!"; more = "One balloon is left. Pop it and win"; break;
            }
            // Held up from below, or let down from above at the booth, where there's only sky and sign
            bool booth = whose < 0;
            float show = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(carded / 0.22f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((lasts - carded) / 0.25f));
            float wide = Mathf.Max(UI.MeasureComic(title, 58), UI.MeasureComic(more.ToUpper(), 28)) + 110f, high = 142f;
            var r = new Rect(w / 2f - wide / 2f, booth ? Mathf.Lerp(-high - 20f, 156f, show) : Mathf.Lerp(h + 20f, h - high - 64f, show), wide, high);
            UI.Fill(new Rect(r.x + 7f, r.y + 8f, r.width, r.height), new Color(0f, 0f, 0f, 0.35f));
            UI.Fill(r, Ink);
            Frame(r, 9f, 4f); Frame(r, 17f, 2f);
            foreach (var c in new[] { new Vector2(r.x + 14f, r.y + 14f), new Vector2(r.xMax - 14f, r.y + 14f), new Vector2(r.x + 14f, r.yMax - 14f), new Vector2(r.xMax - 14f, r.yMax - 14f) }) { UI.Circle(c, 10f, Ink); UI.Circle(c, 6.5f, Paper); }
            UI.Comic(new Rect(r.x, r.y + 20f, r.width, 66f), title, 58, Paper);
            UI.Comic(new Rect(r.x, r.y + 86f, r.width, 34f), more.ToUpper(), 28, UI.Alpha(Paper, 0.85f));
        }

        static void Frame(Rect r, float inside, float thick)
        {
            r = new Rect(r.x + inside, r.y + inside, r.width - 2f * inside, r.height - 2f * inside);
            UI.Fill(new Rect(r.x, r.y, r.width, thick), Paper); UI.Fill(new Rect(r.x, r.yMax - thick, r.width, thick), Paper);
            UI.Fill(new Rect(r.x, r.y, thick, r.height), Paper); UI.Fill(new Rect(r.xMax - thick, r.y, thick, r.height), Paper);
        }

        // ---------------------------------------------------------------- hard mode's own

        /// <summary>The scores, on plates like those over the booth.</summary>
        void Plates(Game g, float w)
        {
            float since = g.Struck - FairShow.Rise - 1.2f;
            bool told = since >= 0f && since < 1.7f;
            for (int p = 0; p < 2; p++)
            {
                bool max = told && g.P[p].Rang; // only whoever got the bonus
                float side = p == 0 ? -1f : 1f, hop = max ? Mathf.Exp(-since * 9f) : Mathf.Exp(-scored[p] * 9f) * (scored[p] < 5f ? 0.6f : 0f), wins = !told && since > 0f && g.Leader == p ? UI.Pulse(9f) * 0.10f : 0f;
                float big = 1f + 0.35f * hop + wins;
                var at = new Vector2(w / 2f + side * Mathf.Min(420f, w / 2f - 118f), 60f);
                var was = GUI.matrix;
                GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, side * 2.5f), Vector3.one * big) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
                var r = new Rect(at.x - 100f, at.y - 44f, 200f, 88f);
                UI.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Ink);
                UI.Fill(r, Of(p));
                UI.Fill(new Rect(r.x + 9f, r.y + 9f, r.width - 18f, r.height - 18f), Ink);
                UI.Fill(new Rect(r.x + 12f, r.y + 12f, r.width - 24f, r.height - 24f), Paper);
                UI.Comic(r, max ? "MAX!" : g.P[p].Score.ToString(), 54, Ink);
                GUI.matrix = was;
            }
        }

        /// <summary>How far across the fair somebody is, 0 to 1 with a stop every fifth.</summary>
        static float Far(Game g, int who)
        {
            var p = g.P[who].Pos;
            float[] z = { 0f, 42f, 87f, 201f };
            if (g.At >= 5) return g.There[who] ? 1f : 0.8f + 0.2f * Mathf.InverseLerp(213f, 223f, p.z);
            if (g.At == 4) return g.P[who].Act == Act.Perch ? 0.8f : 0.6f + 0.2f * (0.25f * Mathf.InverseLerp(201f, 210f, p.z) + 0.75f * Mathf.Clamp01(p.y / Track.ShelfHigh));
            for (int i = 1; i < z.Length; i++) if (p.z < z[i]) return (i - 1 + Mathf.Clamp01((p.z - z[i - 1]) / (z[i] - z[i - 1]))) * 0.2f;
            return 0.6f;
        }

        /// <summary>The way across, with both of their heads on it, and how long there still is to shoot here.</summary>
        void Way(Game g, FairShow show, float w)
        {
            const float long_ = 440f, y = 118f;
            float x = w / 2f - long_ / 2f;
            UI.Fill(new Rect(x - 5f, y - 5f, long_ + 10f, 10f), Ink); UI.Fill(new Rect(x - 2f, y - 2f, long_ + 4f, 4f), Paper);
            for (int i = 0; i < Track.Stops; i++)
            {
                var at = new Vector2(x + long_ * i / 5f, y);
                float r = i == g.At ? 12f + 2f * UI.Pulse(6f) : 9f;
                UI.Circle(at, r + 3.5f, Ink); UI.Circle(at, r, i < g.At ? Spent : Paper);
            }
            for (int k = 0; k < 2; k++)
            {
                // The one who is ahead is in front
                int p = Far(g, 0) > Far(g, 1) ? 1 - k : k;
                var at = new Vector2(x + long_ * Far(g, p), y + (p == 0 ? -7f : 7f));
                UI.Circle(at, 14f, Ink); UI.Circle(at, 10.5f, Of(p));
            }
            if (g.Bell < 0f) return;
            int left = Mathf.CeilToInt(g.Bell);
            bool low = left <= 5;
            float beat = low ? 1f + 0.22f * Mathf.Pow(1f - (left - g.Bell), 3f) : 1f;
            var c = new Vector2(w / 2f, y + 62f);
            UI.Circle(c, 39f * beat, Ink); UI.Circle(c, 34f * beat, low ? Ink : Paper); if (low) { UI.Circle(c, 35f * beat, Paper); UI.Circle(c, 31f * beat, Ink); }
            UI.Comic(new Rect(c.x - 60f, c.y - 40f, 120f, 80f), left.ToString(), Mathf.RoundToInt(44f * beat), low ? Paper : Ink);
        }
    }
}
