using System.Collections.Generic;
using Flesh.Sim;
using UnityEngine;

namespace Flesh
{
    /// <summary>What each of them has left, what's wrong with them, and what every wound did.</summary>
    public sealed class FleshHud
    {
        static readonly string[] Names = { "Blood", "Breath", "Sword arm", "Legs" };
        static readonly Color BreathColour = new Color(0.98f, 0.95f, 0.88f);

        readonly FleshView view;
        readonly List<string>[] hurt = { new List<string>(), new List<string>() };
        readonly int[] key = { -1, -1 };

        public FleshHud(FleshView view) => this.view = view;

        static string Short(string say) { int cut = say.IndexOf(','); if (cut >= 0) say = say.Substring(0, cut); return char.ToUpperInvariant(say[0]) + say.Substring(1); }

        /// <summary>The list of what's wrong is only put together again when something is new.</summary>
        public void Update(FleshState s)
        {
            foreach (var f in s.Figures)
            {
                int k = f.Broken | (f.ShieldLost ? 16 : 0) | s.Bout << 5;
                for (int n = 0; n < f.Gone.Length; n++) k = k * 31 + f.Gone[n];
                if (k == key[f.Who]) continue;
                key[f.Who] = k;
                var all = hurt[f.Who];
                all.Clear();
                for (int n = 0; n < f.Gone.Length; n++)
                {
                    var part = Part.All[n];
                    for (int i = 0; i < part.Of.Inside.Length; i++) if ((f.Gone[n] & 1 << i) != 0) all.Add(Short(part.Of.Inside[i].Say));
                    if ((f.Gone[n] & Part.BoneBit) != 0) all.Add(Short(part.Label) + " broken");
                }
                for (int n = 0; n < 4; n++) if ((f.Broken & 1 << n) != 0) all.Add(Short(Bones.Bends[n].Name) + " broken");
                if (f.ShieldLost) all.Add("Shield dropped");
            }
        }

        public void Draw(FleshState s)
        {
            for (int i = 0; i < 2; i++) Side(s, i);
            foreach (var n in view.Notes) if (n.Who >= 0) Label(n, 1f - s.Fade); else Say(n, 1f - s.Fade);
            foreach (var f in s.Figures) if (f.Stuck && view.Mine(f.Who) && !s.Figures[1 - f.Who].Down) Stuck(f);
            if (s.Fade < 1f) Verdict(s);
        }

        void Side(FleshState s, int who)
        {
            var f = s.Figures[who];
            const float w = 330f, tall = 26f;
            float x = who == 0 ? 24f : UI.W - 24f - w, y = 24f;
            bool right = who == 1;
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            UI.Text(new Rect(x, y, w, 34f), Make.PlayerName(who), 28, Make.PlayerColors[who], side);
            // Bouts won.
            for (int i = 0; i < Rules.Falls; i++)
            {
                var at = new Vector2(right ? x + 16f + i * 30f : x + w - 16f - i * 30f, y + 18f);
                UI.Circle(at, 12f, new Color(0f, 0f, 0f, 0.55f));
                if (i < s.Falls[who]) UI.Circle(at, 9f, Make.PlayerColors[who]);
            }
            y += 42f;
            float[] have = { f.Blood, f.Breath, f.SwordArm, f.Legs };
            for (int i = 0; i < 4; i++)
            {
                bool low = have[i] < 0.4f;
                var c = i == 0 ? FleshArt.Blood : low ? UI.Danger : BreathColour;
                UI.Text(new Rect(right ? x + w - 112f : x, y, 112f, tall), Names[i], 20, low ? new Color(1f, 0.62f, 0.55f) : Color.white, side);
                UI.Bar(new Rect(right ? x : x + 116f, y + 5f, w - 116f, tall - 9f), have[i], c);
                y += tall;
            }
            y += 6f;
            var all = hurt[who];
            for (int i = Mathf.Max(0, all.Count - 6); i < all.Count; i++) { UI.Text(new Rect(x, y, w, 25f), all[i], 21, new Color(1f, 0.55f, 0.48f), side); y += 25f; }
        }

        static void Label(Note n, float seen)
        {
            float wide = 0f;
            for (int i = 0; i < n.Lines.Length; i++) wide = Mathf.Max(wide, UI.Measure(n.Lines[i], 20, i != 1));
            n.Wide = wide + 26f;
            var r = n.Box;
            float a = n.Alpha * seen;
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), UI.Alpha(FleshArt.Ink, a));
            UI.Fill(r, UI.Alpha(FleshArt.Paper, a));
            for (int i = 0; i < n.Lines.Length; i++)
                UI.Text(new Rect(r.x + 12f, r.y + 6f + i * 23f, r.width - 12f, 24f), n.Lines[i], 20, UI.Alpha(i > 1 ? FleshArt.Blood : FleshArt.Ink, a), TextAnchor.MiddleLeft, i != 1, 0);
        }

        void Say(Note n, float seen)
        {
            var at = view.Screen(n.At);
            Over(new Vector2(at.x, at.y - 44f), n.Lines[0], n.Bad ? UI.Danger : Color.white, n.Alpha * seen);
        }

        static void Over(Vector2 at, string text, Color c, float a = 1f) =>
            UI.Text(new Rect(Mathf.Clamp(at.x, 230f, UI.W - 230f) - 300f, at.y - 18f, 600f, 36f), text, 25, UI.Alpha(c, a));

        void Stuck(Figure f)
        {
            float force = f.Burst.magnitude;
            var at = view.Screen(force > 60f ? f.Hilt : f.StuckAt);
            if (force > 60f) Over(at + new Vector2(f.Burst.x, -f.Burst.y) / force * (0.3f * force + 78f), Mathf.RoundToInt(force / 10f) * 10 + " N", Color.white);
            else Over(at + new Vector2(0f, 52f), "Stuck: flick hard to wrench it", Color.white);
        }

        /// <summary>Who has fallen, and why.</summary>
        static void Verdict(FleshState s)
        {
            float y = 150f;
            foreach (var f in s.Figures)
            {
                if (!f.Down) continue;
                UI.Text(new Rect(UI.W / 2f - 600f, y, 1200f, 54f), $"{UI.Colored(Make.PlayerName(f.Who), Make.PlayerColors[f.Who])} falls: {Cause(f.Cause)}", 38);
                y += 50f;
            }
            if (s.OnTime) UI.Text(new Rect(UI.W / 2f - 600f, y, 1200f, 54f), s.Called == 3 ? "Time. Nobody has the better of it" : $"Time. {UI.Colored(Make.PlayerName(s.Called - 1), Make.PlayerColors[s.Called - 1])} has lost less blood", 38);
        }

        static string Cause(int organ)
        {
            if (organ == -2) return Duel.NoArms;
            if (organ < 0) return Duel.BledOut;
            var inside = Part.All[Mathf.Min(organ / 8, 15)].Of.Inside;
            return organ % 8 < inside.Length ? inside[organ % 8].Say.Split(',')[0] : Duel.BledOut;
        }
    }
}
