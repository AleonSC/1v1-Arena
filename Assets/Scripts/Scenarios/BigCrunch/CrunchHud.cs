using System;
using System.Globalization;
using Crunch.Sim;
using UnityEngine;

namespace Crunch
{
    /// <summary>What is written over the picture: how full each black hole is (the ring around it, too) and how many planets they have, what came of a throw, the six powers and their keys, and what just happened.</summary>
    public sealed class CrunchHud
    {
        static readonly Color ink = new Color(0.96f, 0.97f, 1f), quiet = new Color(0.96f, 0.97f, 1f, 0.66f), dark = new Color(0.03f, 0.04f, 0.09f, 0.72f), bad = new Color(1f, 0.32f, 0.34f);
        static readonly Color[] team = { new Color(1f, 0.62f, 0.38f), new Color(0.50f, 0.75f, 1f) };
        const float Box = 84f, Gap = 10f, Danger = 72f;
        static readonly string[] keys = { "Q", "E", "R", "F", "C", "V" }, pads = { "X", "Y", "B", "LB", "LT", "RB" };
        static readonly string[] mine = { "Throws bounce off you", "You wind up and throw faster", "Your hole shrinks", "Their hole eats faster", "They can hardly move", "Shakes planets loose" };
        static readonly string[] theirs = { "Your throws bounce off them", "They wind up and throw faster", "Their hole shrinks", "Your hole eats faster", "You can hardly move", "Shakes your planets loose" };

        readonly int who;
        readonly float[] shown = new float[2], full = new float[2], flash = new float[Rules.Powers];
        /// <summary>What becomes of the latest throw of each: how long ago, when it must have arrived, how much heavier it made the rival's hole, and how many planets they caught or threw back.</summary>
        struct Volley { public float Since, Due, Struck; public int Caught, Back; }
        readonly Volley[] volleys = { new Volley { Since = 99f }, new Volley { Since = 99f } };
        string said = "", more = "";
        Color tone;
        float news = 9f, lasts, begun, clock;
        bool first = true;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public CrunchHud(int who) { this.who = who; }

        public void Reset() { news = 9f; begun = 0f; first = true; for (int p = 0; p < 2; p++) volleys[p] = new Volley { Since = 99f }; }

        string Name(int p) => who < 0 ? Make.PlayerName(p) : p == who ? "You" : "Rival";
        void Say(string text, string below, Color c, float seconds) { said = text; more = below; tone = c; news = 0f; lasts = seconds; }

        public void Happen(Heavens h, in Moment m)
        {
            if (h.Over) return;
            if (m.Kind == Ev.Throw)
            {
                ref var v = ref volleys[m.Who];
                if (v.Since > v.Due) v = default; // otherwise the one before is still on its way, and they count together
                v.Since = 0f; v.Due = 0.7f + (h.G[0].At - h.G[1].At).magnitude / 36f;
            }
            else if (m.Kind == Ev.Cast)
            {
                bool own = m.Who == who;
                if (own) flash[m.N] = 1f;
                Say((who < 0 || !own ? Name(m.Who) + ": " : "") + Rules.Name(m.N), who < 0 ? "" : own ? mine[m.N] : theirs[m.N], team[m.Who], 1.8f);
            }
            else if (m.Kind == Ev.Merge && m.Who < 2) Say(who < 0 ? Name(m.Who) + " swallowed a black hole" : m.Who == who ? "You swallowed a black hole" : "Rival swallowed a black hole", "+" + h.G[m.N].Mass.ToString("0", CultureInfo.InvariantCulture) + "%", team[m.Who], 1.6f);
        }

        /// <summary>After every step of the planets.</summary>
        public void Hear(Swarm s)
        {
            for (int p = 0; p < 2; p++)
            {
                ref var v = ref volleys[p];
                if (v.Since > v.Due) continue;
                v.Struck += s.Struck[1 - p]; v.Caught += s.Caught[1 - p]; v.Back += s.Bounced[1 - p];
            }
        }

        public void Update(Heavens h, bool open, float dt)
        {
            news += dt; clock += dt;
            if (open) begun += dt;
            float k = first ? 1f : 1f - Mathf.Exp(-dt * 7f);
            first = false;
            for (int p = 0; p < 2; p++) volleys[p].Since += dt;
            for (int p = 0; p < 2; p++) { shown[p] += (h.G[p].Count - shown[p]) * k; full[p] += (Mathf.Min(100f, h.G[p].Mass) - full[p]) * k; }
            for (int i = 0; i < flash.Length; i++) flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 2f);
        }

        public void Draw(Heavens h, CrunchView view, bool open)
        {
            float w = UI.W;
            if (!h.Over) for (int p = 0; p < 2; p++) { Meter(view.Eye.Picture.Holes[p], p, w); Result(view.Eye.Picture.Holes[1 - p], p, w); }
            for (int p = 0; p < 2; p++) Plate(h, p, w);
            if (h.Over)
            {
                if (h.Since < 0.4f) return;
                int won = 1 - h.Loser;
                bool lost = h.Loser == who;
                string whose = who < 0 ? Name(h.Loser) + "'s" : lost ? "Your" : "The rival's", they = who < 0 ? Name(h.Loser) : lost ? "You" : "The rival";
                Loud(Name(won) + (won == who ? " win" : " wins"), h.Fate == Fate.Crunch ? whose + " black hole got too big and swallowed the universe" : they + " ran out of planets: a rogue black hole", team[won], Mathf.Clamp01((h.Since - 0.4f) * 4f), w);
                return;
            }
            if (who >= 0) Powers(h.G[who], w);
            if (news < lasts) { Loud(said, more, tone, Mathf.Clamp01((lasts - news) * 5f), w); return; }
            if (who < 0 || !open) return;
            var g = h.G[who];
            if (g.Mass > Danger && clock % 1f < 0.72f) Loud("Your black hole is too big!", g.Wait[(int)Power.White] <= 0f ? Controls.Say("[R] White Hole shrinks it", "[B] White Hole shrinks it") : "Dodge their planets", bad, 1f, w);
            else if (g.Count < 1400) Loud("You are running out of planets!", "Brush past a small galaxy to take some", bad, 1f, w);
            else if (begun < 9f)
            {
                float a = Mathf.Clamp01((9f - begun) * 2f);
                bool steal = begun > 4.5f;
                Loud("", steal ? "Brush past a small galaxy to take its planets" : Controls.Say("Hold [Click], aim at their black hole, and let go", "Hold [RT], aim at their black hole, and let go"), ink, a, w);
            }
        }

        static void Loud(string text, string below, Color c, float a, float w)
        {
            const float y = 214f;
            if (text != "") { UI.Sign(new Rect(0f, y + 3f, w, 80f), text, 68, UI.Alpha(Color.black, a * 0.7f)); UI.Sign(new Rect(0f, y, w, 80f), text, 68, UI.Alpha(c, a)); }
            if (below == "") return;
            float wide = UI.MeasureSign(below, 34) + 40f;
            UI.Fill(new Rect((w - wide) * 0.5f, y + 88f, wide, 48f), UI.Alpha(dark, dark.a * a));
            UI.Sign(new Rect(0f, y + 88f, w, 48f), below, 34, UI.Alpha(ink, a));
        }

        static Vector2 Middle(Vector4 hole, float w) => new Vector2(hole.x * w, (1f - hole.y) * UI.H);

        /// <summary>A ring around the black hole that fills up, and in the hole how full it is. When the ring is closed, they have lost.</summary>
        void Meter(Vector4 hole, int p, float w)
        {
            if (hole.z <= 0f) return;
            const int beads = 32;
            var mid = Middle(hole, w);
            float r = hole.z * UI.H, far = r * 1.18f + 13f, size = Mathf.PI * far / beads * 0.92f, part = full[p] / 100f * beads;
            bool heavy = full[p] > Danger;
            float beat = heavy ? Mathf.Abs(Mathf.Sin(clock * 6f)) : 0f;
            for (int i = 0; i < beads; i++)
            {
                float a = (i + 0.5f) * 2f * Mathf.PI / beads, on = Mathf.Clamp01(part - i);
                var at = mid + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * far;
                UI.Circle(at, size + 3f, UI.Alpha(Color.black, 0.8f));
                UI.Circle(at, size * (0.45f + 0.55f * on + 0.25f * beat * on), on <= 0f ? new Color(1f, 1f, 1f, 0.3f) : heavy ? bad : team[p]);
            }
            UI.Sign(new Rect(mid.x - 90f, mid.y - 45f, 180f, 90f), Mathf.RoundToInt(full[p]) + "%", Mathf.RoundToInt(Mathf.Clamp(r * 0.8f, 26f, 60f)), heavy ? Color.Lerp(ink, bad, 0.5f + 0.5f * beat) : ink);
        }

        /// <summary>Next to the hole it was thrown at: what p's latest throw did.</summary>
        void Result(Vector4 hole, int p, float w)
        {
            ref var v = ref volleys[p];
            bool hit = v.Struck >= 0.5f;
            float left = v.Due + 1.5f - v.Since;
            if (hole.z <= 0f || left <= 0f || !hit && (p != who || v.Since < v.Due)) return;
            int at = 1 - p;
            var mid = Middle(hole, w);
            float a = Mathf.Clamp01(left * 3f), ring = hole.z * UI.H * 1.18f + 26f, x = Mathf.Clamp(mid.x, 170f, w - 170f), y = mid.y + ring;
            if (y > UI.H - (x > w - 900f ? 270f : 110f)) y = mid.y - ring - 104f; // no room there: above it
            string text = hit ? "+" + Mathf.Max(1, Mathf.RoundToInt(v.Struck)) + "%" : v.Back > 60 ? "Bounced off" : "Missed";
            UI.Sign(new Rect(x - 250f, y + 3f, 500f, 66f), text, 60, UI.Alpha(Color.black, a * 0.8f));
            UI.Sign(new Rect(x - 250f, y, 500f, 66f), text, 60, UI.Alpha(hit ? bad : ink, a));
            if (v.Caught < 100) return;
            string got = (at == who ? "You got " : Name(at) + " got ") + (v.Caught / 10 * 10).ToString("N0", CultureInfo.InvariantCulture) + " planets";
            float wide = UI.MeasureSign(got, 28) + 24f;
            UI.Fill(new Rect(x - wide * 0.5f, y + 66f, wide, 36f), UI.Alpha(dark, dark.a * a));
            UI.Sign(new Rect(x - wide * 0.5f, y + 66f, wide, 36f), got, 28, UI.Alpha(ink, a));
        }

        /// <summary>One on each side of the score: how full the black hole is, the way to where it is too big, and how many planets there are left to throw.</summary>
        void Plate(Heavens h, int p, float w)
        {
            const float wide = 336f, high = 128f;
            bool right = p == 1;
            var r = new Rect(right ? w * 0.5f + 330f : w * 0.5f - 330f - wide, 18f, wide, high);
            var g = h.G[p];
            bool low = g.Count < 1400 && !h.Over, heavy = full[p] > Danger && !h.Over;
            UI.Fill(r, dark);
            UI.Fill(new Rect(right ? r.xMax - 5f : r.x, r.y, 5f, high), team[p]);
            float x = r.x + 20f, inner = wide - 40f;
            int n = Mathf.RoundToInt(shown[p]);
            TextAnchor near = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, away = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            string count = Mathf.RoundToInt(full[p]) + "%";
            UI.Sign(new Rect(x, r.y + 4f, inner, 54f), count, 52, heavy ? bad : ink, near);
            float after = UI.MeasureSign(count, 52) + 10f;
            UI.Sign(new Rect(right ? x : x + after, r.y + 14f, inner - after, 44f), "full", 28, quiet, near);
            UI.Sign(new Rect(x, r.y + 14f, inner, 44f), Name(p), 28, team[p], away);

            float y = r.y + 77f, bx = x + 6f, bar = inner - 24f;
            UI.Fill(new Rect(bx, y - 1.5f, bar * Danger / 100f, 3f), UI.Alpha(team[p], 0.8f));
            UI.Fill(new Rect(bx + bar * Danger / 100f, y - 1.5f, bar * (1f - Danger / 100f), 3f), bad);
            for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 9f : 5f, a = heavy ? 1f + 0.5f * Mathf.Abs(Mathf.Sin(clock * 7f)) : 1f; Star(new Vector2(bx + bar + 4f, y), i, s * a); }
            var at = new Vector2(bx + bar * full[p] / 100f, y);
            float size = 6f + full[p] * 0.11f;
            UI.Circle(at, size + 2.5f, heavy ? bad : team[p]);
            UI.Circle(at, size, Color.black);

            string on = "";
            for (int k = 0; k < Rules.Powers; k++) if (g.On[k] > 0f && Rules.Lasts[k] > 1f) on += (on == "" ? "" : ", ") + Rules.Name(k);
            UI.Sign(new Rect(x, r.y + 94f, inner, 30f), n.ToString("N0", CultureInfo.InvariantCulture) + " planets to throw", 26, low && clock % 0.6f < 0.3f ? bad : quiet, near);
            if (on == "") return;
            float broad = UI.MeasureSign(on, 26) + 28f;
            var tag = new Rect(right ? r.xMax - broad : r.x, r.yMax + 6f, broad, 34f);
            UI.Fill(tag, dark);
            UI.Sign(tag, on, 26, ink);
        }

        static void Star(Vector2 at, int i, float s) { if (i % 2 == 0) UI.Fill(i == 0 ? new Rect(at.x - s, at.y - 1.5f, s * 2f, 3f) : new Rect(at.x - 1.5f, at.y - s, 3f, s * 2f), bad); else UI.Circle(at, s, bad); }

        /// <summary>At the bottom right: throwing and the six powers, their keys, and how long until they can be used again.</summary>
        void Powers(Galaxy g, float w)
        {
            float x = w - 48f - Rules.Powers * (Box + Gap) + Gap, y = UI.H - 158f;
            float throwing = 128f, tx = x - throwing - 22f;
            UI.Fill(new Rect(tx, y, throwing, Box), dark);
            UI.Fill(new Rect(tx, y + Box - 6f, throwing * g.Wind, 6f), team[who]);
            UI.Sign(new Rect(tx, y - 2f, throwing, Box), "Throw", 34, g.Held.Hold ? team[who] : ink);
            Key(new Rect(tx, y + Box + 6f, throwing, 34f), Controls.Say("Click", "RT"));
            for (int k = 0; k < Rules.Powers; k++)
            {
                var r = new Rect(x + k * (Box + Gap), y, Box, Box);
                bool ready = g.Wait[k] <= 0f, on = Rules.Good(k) && g.On[k] > 0f;
                var c = Rules.Good(k) ? team[who] : bad;
                UI.Fill(r, dark);
                if (!ready) { float left = Mathf.Clamp01(g.Wait[k] / Rules.Waits[k]) * Box; UI.Fill(new Rect(r.x, r.yMax - left, Box, left), new Color(1f, 1f, 1f, 0.12f)); }
                if (on || flash[k] > 0f) UI.Fill(r, UI.Alpha(c, on ? 0.35f : flash[k] * 0.5f));
                UI.Image(new Rect(r.x + 18f, r.y + 4f, 48f, 48f), Icon(k), ready ? c : UI.Alpha(c, 0.4f));
                UI.Sign(new Rect(r.x - 6f, r.y + 52f, Box + 12f, 28f), Rules.Name(k), 21, ready ? ink : quiet);
                Key(new Rect(r.x, r.yMax + 6f, Box, 34f), Controls.Say(keys[k], pads[k]));
            }
        }

        static void Key(Rect r, string key) { UI.Fill(r, new Color(0.96f, 0.97f, 1f, 0.9f)); UI.Sign(r, key, 26, new Color(0.05f, 0.06f, 0.12f)); }

        // ---- What each power looks like, in lines on a square of 24 by 24

        static readonly Texture2D[] icons = new Texture2D[Rules.Powers];
        static Texture2D Icon(int k)
        {
            if (icons[k] != null) return icons[k];
            const int size = 96;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float a = Mathf.Clamp01((1.05f - Far(k, new Vector2((x + 0.5f) / 4f, 24f - (y + 0.5f) / 4f))) * 4f + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            icons[k] = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = Rules.Name(k), filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            icons[k].SetPixels32(px);
            icons[k].Apply(false);
            return icons[k];
        }

        static float Far(int k, Vector2 p)
        {
            float d = 99f;
            void Way(params float[] v) { for (int i = 0; i + 3 < v.Length; i += 2) { Vector2 a = new Vector2(v[i], v[i + 1]), b = new Vector2(v[i + 2], v[i + 3]) - a; d = Mathf.Min(d, (p - a - b * Mathf.Clamp01(Vector2.Dot(p - a, b) / b.sqrMagnitude)).magnitude); } }
            void Round(float x, float y, float r, bool upper = false) { if (!upper || p.y <= y) d = Mathf.Min(d, Mathf.Abs((p - new Vector2(x, y)).magnitude - r)); }
            switch ((Power)k)
            {
                case Power.Halo: Round(12f, 12f, 9f); Round(12f, 12f, 3.2f); break;
                case Power.Swift: Way(3f, 7f, 12f, 7f); Way(2f, 12f, 17f, 12f); Way(3f, 17f, 12f, 17f); Way(15f, 6f, 21f, 12f, 15f, 18f); break;
                case Power.White: Round(12f, 12f, 3.6f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f, x = Mathf.Cos(a), y = Mathf.Sin(a); Way(12f + x * 6.8f, 12f + y * 6.8f, 12f + x * 10.2f, 12f + y * 10.2f); } break;
                case Power.Famine: Round(12f, 11f, 9f, true); Way(3f, 11f, 6f, 15f, 9f, 11f, 12f, 15f, 15f, 11f, 18f, 15f, 21f, 11f); Way(4f, 17f, 7f, 20.5f, 12f, 21.6f, 17f, 20.5f, 20f, 17f); break;
                case Power.Lead: Way(7f, 10f, 17f, 10f, 20.5f, 21f, 3.5f, 21f, 7f, 10f); Round(12f, 6.4f, 3.2f); break;
                default: Way(1.5f, 12f, 6f, 12f, 8.5f, 5f, 12f, 19f, 15f, 8f, 17f, 12f, 22.5f, 12f); break;
            }
            return d;
        }
    }
}
