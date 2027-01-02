using Sector.Sim;
using UnityEngine;

namespace Sector
{
    /// <summary>What is written over the picture: who is where on the course, how fast one is, the beat, and how each shot was.</summary>
    public sealed class SectorHud
    {
        static readonly string[] tiers = { "Idle", "Online", "Boosted", "Overclocked", "Meltdown" }, words = { "Miss", "Late", "Good", "Perfect" };
        const float Box = 84f, Gap = 14f;

        readonly int who, eyes;
        string word = "", sub = "";
        Color paint;
        float age = 9f, stays = 0.55f, tierAge = 9f, begun, over;
        int tier = -1;
        bool big;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public SectorHud(int who) { this.who = who; eyes = Mathf.Max(0, who); }

        public void Reset() { age = tierAge = 9f; begun = over = 0f; tier = -1; }

        void Say(string text, Color c, float time = 0.55f, string more = "", bool large = false) { word = text; paint = c; age = 0f; stays = time; sub = more; big = large; }

        public void Happen(in Moment m)
        {
            if (m.Who != eyes || m.Kind == Ev.Win) return;
            Color Of(int quality) => quality == 3 ? SectorLook.Amber : quality == 2 ? SectorLook.Cyan : quality == 1 ? SectorLook.White : SectorLook.Pink;
            switch (m.Kind)
            {
                case Ev.Shot: case Ev.Pull: Say(m.Quality == 1 ? m.Late ? "Late" : "Early" : words[m.Quality], Of(m.Quality)); break;
                case Ev.Dry: Say("Too soon", SectorLook.Pink); break;
                case Ev.Miss: Say("Miss", SectorLook.Pink); break;
                case Ev.Zap: Say("Zapped", SectorLook.Cyan, 0.7f, "", true); break;
                case Ev.Stun: Say("Stunned", SectorLook.White, 1.4f, "", true); break;
                case Ev.Fire: Say(m.Much == 10 ? "Bullseye" : m.Much == 0 ? "Off the board" : "Ring " + m.Much, m.Much >= 9 ? SectorLook.Amber : m.Much > 5 ? SectorLook.Cyan : SectorLook.Pink, 1.5f, m.Much >= 9 ? "Flying start" : m.Much > 5 ? "" : "Slow start", true); break;
                case Ev.Load: Say(m.Quality == 3 ? "Two in" : m.Quality > 0 ? "One in" : "Dropped it", Of(m.Quality)); break;
            }
        }

        public void Update(Match g, bool open, float dt)
        {
            if (open) begun += dt;
            age += dt; tierAge += dt;
            if (g.Over) over += dt;
            int now = g.P[eyes].Down ? 0 : Rules.Tier(g.P[eyes].Speed);
            if (now != tier) { tier = now; tierAge = 0f; }
        }

        static float Beat(float beat) => Mathf.Exp(-Mathf.Repeat(beat, 1f) * 4.2f);

        public void Draw(Match g, SectorView view, bool open)
        {
            float w = UI.W, h = UI.H;
            ref var me = ref g.P[eyes];
            float pulse = me.Down ? 0f : Beat(me.Beat);
            if (me.Phase == Phase.Run && !g.Over && open)
            {
                if (me.Down) UI.Vignette(new Rect(0f, 0f, w, h), UI.Alpha(SectorLook.Cyan, 0.5f + 0.3f * Mathf.Sin(begun * 50f)));
                else if (tier == 0) UI.Vignette(new Rect(0f, 0f, w, h), UI.Alpha(SectorLook.Pink, 0.45f + pulse * 0.4f));
            }
            if (view.Zapped < 0.3f) UI.Vignette(new Rect(0f, 0f, w, h), UI.Alpha(SectorLook.Cyan, 0.9f * (1f - view.Zapped / 0.3f)));
            if (view.Stunned < 0.16f) UI.Fill(new Rect(0f, 0f, w, h), UI.Alpha(SectorLook.White, 0.75f * (1f - view.Stunned / 0.16f)));
            Course(g, view, w);
            if (!g.Over)
            {
                Strip(me, g, w, pulse);
                Speed(me, pulse, open);
                Drum(me, view, w, h);
                if (who >= 0) Keys(me, w, h);
                Count(me, w, pulse, open);
            }
            Word(w, h, me.Phase == Phase.Load || me.Phase == Phase.Shut);
            if (g.Over) Over(g, w, h);
            else if (who >= 0) Hint(me, w, h, open);
        }

        /// <summary>The course from the start to the finish, with both of them on it.</summary>
        void Course(Match g, SectorView view, float w)
        {
            float wide = Mathf.Min(w * 0.5f, 900f), x = (w - wide) * 0.5f, y = 176f, length = g.Course.Length;
            float X(float at) => x + wide * Mathf.Clamp01(at / length);
            UI.Fill(new Rect(x - 6f, y - 8f, wide + 12f, 16f), SectorLook.Ink); UI.Fill(new Rect(x - 2f, y - 4f, wide + 4f, 8f), SectorLook.Edge);
            UI.Fill(new Rect(x - 2f, y - 4f, X(view.At[eyes]) - x + 2f, 8f), SectorLook.Cyan);
            for (int i = 1; i <= Rules.Legs; i++) { var p = new Vector2(X(g.Course.From[i]), y); UI.Circle(p, 17f, SectorLook.Ink); UI.Circle(p, 13f, SectorLook.White); UI.Circle(p, 8f, i == Rules.Legs ? SectorLook.Amber : SectorLook.Pink); UI.Circle(p, 3.5f, SectorLook.White); }
            for (int i = 0; i < 2; i++)
            {
                bool mine = i == 1; int p = mine ? eyes : 1 - eyes; float r = mine ? 17f : 14f; var at = new Vector2(X(view.At[p]), y);
                if (g.P[p].Down) { UI.Circle(at, r + 11f + 4f * Mathf.Sin(begun * 40f), UI.Alpha(SectorLook.White, 0.8f)); }
                UI.Circle(at, r + 5f, SectorLook.Ink); UI.Circle(at, r, SectorLook.Of(mine)); UI.Circle(at, r * 0.42f, SectorLook.White);
            }
            int gap = Mathf.RoundToInt(view.At[eyes] - view.At[1 - eyes]);
            if (!g.Over && view.At[eyes] > 1f) SectorType.Write(new Rect(x + wide + 40f, y - 26f, 260f, 52f), gap == 0 ? "Level" : (gap > 0 ? "+" : "\u2212") + Mathf.Abs(gap) + " m", 38, gap >= 0 ? SectorLook.White : SectorLook.Pink, TextAnchor.MiddleLeft);
        }

        /// <summary>The beat, along the bottom. The rings at the targets say the same.</summary>
        static void Strip(in Runner me, Match g, float w, float pulse)
        {
            const float tall = 76f, y = 1006f, speed = 352f;
            float wide = Mathf.Min(w - 48f, Mathf.Min(w * 0.56f, 1080f)), x = (w - wide) * 0.5f, hit = x + 90f, spb = Match.Spb(me);
            UI.Fill(new Rect(x - 5f, y - tall / 2f - 5f, wide + 10f, tall + 10f), SectorLook.Cyan); UI.Fill(new Rect(x, y - tall / 2f, wide, tall), SectorLook.Night);
            if (!me.Down)
            {
                for (int b = Mathf.FloorToInt(me.Beat); b < me.Beat + 12f; b++)
                {
                    float at = hit + (b - me.Beat) * spb * speed; if (at < x + 2f || at > x + wide - 4f) continue;
                    bool bar = (b % 4 + 4) % 4 == 0; UI.Fill(new Rect(at - 1.5f, y - (bar ? tall / 2f : 11f), 3f, bar ? tall : 22f), new Color(1f, 1f, 1f, 0.26f));
                }
                if (me.Phase != Phase.Shut) for (int n = me.First; n < me.First + 24 && g.Find(me, n, out var note); n++)
                {
                    if (me.Is(n)) continue;
                    float at = hit + Match.Until(me, note) * speed; if (at > x + wide - 26f) break; if (at < x + 26f) continue;
                    if (note.Kind == Kind.Aim) Arrow(new Vector2(at, y), note.Way, 46f, SectorLook.Amber);
                    else if (note.Kind == Kind.Fire) { UI.Circle(new Vector2(at, y), 32f, SectorLook.Pink); UI.Circle(new Vector2(at, y), 24f, SectorLook.Night); UI.Circle(new Vector2(at, y), 13f, SectorLook.Pink); }
                    else if (note.Kind == Kind.Load) { UI.Fill(new Rect(at - 13f, y - 24f, 26f, 48f), SectorLook.Amber); UI.Fill(new Rect(at - 16f, y + 13f, 32f, 10f), SectorLook.Steel); }
                    else UI.Circle(new Vector2(at, y), 21f, SectorLook.Amber);
                }
            }
            float r = 34f + pulse * 5f;
            var c = new Vector2(hit, y);
            for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14f; UI.Circle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 4f, SectorLook.Cyan); }
        }

        static void Arrow(Vector2 at, int way, float size, Color c)
        {
            var was = SectorType.Turn(at, way == 0 ? -90f : way == 1 ? 90f : way == 2 ? 0f : 180f, 1f);
            UI.Triangle(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size * 0.55f), c);
            UI.Fill(new Rect(at.x - size * 0.18f, at.y + size * 0.04f, size * 0.36f, size * 0.42f), c);
            GUI.matrix = was;
        }

        /// <summary>How fast one is, in five bars. A zap leaves its charge where a bar was, and when there is none left the next one stuns.</summary>
        void Speed(in Runner me, float pulse, bool open)
        {
            if (me.Phase != Phase.Run) return;
            const float x = 44f, y = 908f;
            bool last = tier == 0 || me.Down;
            string name = me.Down ? "Stunned" : tiers[Mathf.Max(0, tier)];
            float pop = 1f + Mathf.Exp(-tierAge * 8f) * 0.25f;
            for (int i = 0; i < Rules.Tiers; i++)
            {
                var r = new Rect(x + i * 45f, y - 78f, 38f, 30f);
                bool on = i <= tier && !me.Down, charge = !on && (me.Down || i <= tier + me.Charge);
                UI.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), SectorLook.Ink);
                UI.Fill(r, on ? last ? Color.Lerp(SectorLook.Pink, SectorLook.White, pulse * 0.5f) : SectorLook.Amber : charge ? new Color(0.05f, 0.27f, 0.36f) : new Color(0.24f, 0.21f, 0.4f));
                if (charge) Bolt(r.center, 30f, Mathf.Sin(begun * 31f + i * 2f) > -0.6f ? SectorLook.Cyan : SectorLook.White);
            }
            float wide = SectorType.Wide(name, 44) + 44f;
            var was = SectorType.Turn(new Vector2(x, y), 0f, pop);
            UI.Fill(new Rect(x - 4f, y - 36f, wide + 8f, 72f), SectorLook.Ink); UI.Fill(new Rect(x, y - 32f, wide, 64f), me.Down ? SectorLook.Cyan : last ? SectorLook.Pink : SectorLook.Amber);
            SectorType.Write(new Rect(x, y - 32f, wide, 64f), name, 44, last && !me.Down ? Color.white : SectorLook.Ink, TextAnchor.MiddleCenter, 0f);
            GUI.matrix = was;
            if (last && !me.Down && open) SectorType.Write(new Rect(x, y - 132f, 500f, 40f), "Next zap stuns", 30, Color.Lerp(SectorLook.Pink, SectorLook.White, pulse), TextAnchor.MiddleLeft);
        }

        static void Bolt(Vector2 at, float size, Color c)
        {
            var was = SectorType.Turn(at, 24f, 1f);
            UI.Fill(new Rect(at.x - size * 0.02f, at.y - size * 0.44f, size * 0.2f, size * 0.5f), c); UI.Fill(new Rect(at.x - size * 0.18f, at.y - size * 0.06f, size * 0.36f, size * 0.13f), c); UI.Fill(new Rect(at.x - size * 0.18f, at.y - size * 0.02f, size * 0.2f, size * 0.46f), c);
            GUI.matrix = was;
        }

        /// <summary>How many cells are in, in the middle of the drum.</summary>
        static void Drum(in Runner me, SectorView view, float w, float h)
        {
            if (me.Phase != Phase.Load) return;
            var p = view.Seen(view.Drum); if (p.z <= 0f) return;
            SectorType.Write(new Rect(p.x * w - 60f, (1f - p.y) * h - 40f, 120f, 80f), me.Shells.ToString(), 56, SectorLook.White);
        }

        /// <summary>Four, three, two, one, on the beat: at the start, and once a stun is over.</summary>
        static void Count(in Runner me, float w, float pulse, bool open)
        {
            if (!open || me.Phase != Phase.Run || !me.Held || me.Down) return;
            int n = Mathf.CeilToInt(me.Until - 0.01f) - Mathf.FloorToInt(me.Beat);
            if (n < 1 || n > 4) return;
            var at = new Vector2(w * 0.5f, 400f); var was = SectorType.Turn(at, 0f, 1f + 0.22f * pulse);
            SectorType.Write(new Rect(at.x - 300f, at.y - 160f, 600f, 320f), n.ToString(), 250, SectorLook.White, TextAnchor.MiddleCenter, 8f);
            GUI.matrix = was;
        }

        void Word(float w, float h, bool under)
        {
            if (age > stays) return;
            float a = Mathf.Clamp01((stays - age) * 6f), pop = 1f + 0.5f * Mathf.Exp(-age * 16f);
            var at = new Vector2(w * 0.5f, big ? h * 0.74f : under ? h * 0.76f : 272f - age * 40f); var was = SectorType.Turn(at, -2f, pop);
            SectorType.Write(new Rect(at.x - 600f, at.y - 90f, 1200f, 180f), word, big ? 112 : 70, UI.Alpha(paint, a), TextAnchor.MiddleCenter, big ? 6f : 4f);
            if (sub != "") SectorType.Write(new Rect(at.x - 600f, at.y - 132f, 1200f, 60f), sub, 50, UI.Alpha(SectorLook.White, a));
            GUI.matrix = was;
        }

        /// <summary>At the bottom right: what there is to press just now, and with what.</summary>
        static void Keys(in Runner me, float w, float h)
        {
            string shoot = Controls.Say("Space", "A");
            if (me.Phase == Phase.Aim) { Key(new Rect(w - 48f - Box * 2f - Gap - 40f, h - 158f, Box + 40f, Box), "Pull", Controls.Say("Arrows", "D-pad")); Key(new Rect(w - 48f - Box, h - 158f, Box, Box), "Fire", shoot); }
            else Key(new Rect(w - 48f - Box - 20f, h - 158f, Box + 20f, Box), me.Phase == Phase.Run ? "Shoot" : "Load", shoot);
        }

        static void Key(Rect r, string name, string key)
        {
            UI.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), SectorLook.Cyan); UI.Fill(r, SectorLook.Night);
            SectorType.Write(r, name, 30, SectorLook.White, TextAnchor.MiddleCenter, 0f);
            float wide = Mathf.Max(44f, SectorType.Wide(key, 24) + 18f); var k = new Rect(r.center.x - wide / 2f, r.yMax + 14f, wide, 34f);
            UI.Fill(new Rect(k.x - 2f, k.y - 2f, k.width + 4f, k.height + 4f), SectorLook.Ink); UI.Fill(k, SectorLook.Amber);
            SectorType.Write(k, key, 24, SectorLook.Ink, TextAnchor.MiddleCenter, 0f);
        }

        void Hint(in Runner me, float w, float h, bool open)
        {
            string say = null; float a = 1f;
            if (!open) say = Controls.Say("[Space] when the ring closes on a target", "[A] when the ring closes on a target");
            else if (me.Phase == Phase.Run && me.Leg == 0 && begun < 7f) { say = Controls.Say("[Space] when the ring closes on a target", "[A] when the ring closes on a target"); a = Mathf.Clamp01((7f - begun) * 2f); }
            else if (me.Phase == Phase.Aim && me.Leg == 0 && me.Beat < 3.6f) { say = Controls.Say("[Arrows] on the beat, then [Space] to fire", "[D-pad] on the beat, then [A] to fire"); a = Mathf.Clamp01((3.6f - me.Beat) * 3f); }
            else if (me.Phase == Phase.Load && me.Leg == 0 && me.Beat < 3f) { say = Controls.Say("[Space] as each cell lines up", "[A] as each cell lines up"); a = Mathf.Clamp01((3f - me.Beat) * 3f); }
            if (say != null) SectorType.Write(new Rect(0f, h * 0.82f, w, 56f), say, 40, UI.Alpha(SectorLook.White, a));
        }

        void Over(Match g, float w, float h)
        {
            bool mine = g.Winner == eyes; float u = Mathf.Clamp01(over * 3.4f);
            string text = who < 0 ? Make.PlayerName(g.Winner) + " wins" : mine ? "You win" : "You lose";
            var at = new Vector2(w * 0.5f, 330f); var was = SectorType.Turn(at, -2f, 1f + (1f - u) * 1.2f);
            SectorType.Write(new Rect(at.x - 900f, at.y - 120f, 1800f, 240f), text, 168, UI.Alpha(mine || who < 0 ? SectorLook.Amber : SectorLook.Pink, u), TextAnchor.MiddleCenter, 8f);
            GUI.matrix = was;
            ref var r = ref g.P[eyes];
            if (over > 0.6f) SectorType.Write(new Rect(0f, h * 0.41f, w, 60f), $"{r.Perfects} perfect   {r.Goods} good   {r.Misses} missed   best run {r.Best}", 40, UI.Alpha(SectorLook.White, Mathf.Clamp01((over - 0.6f) * 3f)));
        }
    }
}
