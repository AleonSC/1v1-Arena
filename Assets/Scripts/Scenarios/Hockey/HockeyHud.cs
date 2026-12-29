using Hockey.Sim;
using UnityEngine;

namespace Hockey
{
    /// <summary>What's written over the picture: goals, what each player holds, and what the table is about to do.</summary>
    public sealed class HockeyHud
    {
        static readonly Color Ink = new Color(0.03f, 0.03f, 0.06f, 0.84f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.74f, 0.2f);
        readonly int viewer;
        readonly float[] pop = new float[2], got = new float[2];
        readonly string[] said = new string[2];
        readonly Color[] saidColor = new Color[2];
        readonly float[] saidLeft = new float[2];
        string title = "", note = "";
        Color titleColor;
        float titleLeft, titleFor, goal;
        int scorer;

        public HockeyHud(int viewer) => this.viewer = viewer;

        static string Does(Twist t) => t switch
        {
            Twist.Bumpers => "They throw the puck right back", Twist.Portals => "In at one, out at the other", Twist.Hole => "What falls in shoots out anywhere",
            Twist.Slide => "Keep an eye on your own", Twist.Mill => "It bats the puck about", Twist.Wide => "Twice the hole to guard", _ => "",
        };

        static string Does(Power p) => p switch
        {
            Power.Fire => "Next hit is a fireball", Power.Ghost => "The puck all but vanishes", Power.Shield => "Blocks one goal", Power.Giant => "A mallet twice as big",
            Power.Freeze => "Your rival can't move", Power.Split => "One puck becomes three", _ => "",
        };

        void Title(string what, string more, Color c, float seconds) { title = what; note = more; titleColor = c; titleLeft = titleFor = seconds; }

        public void React(Moment e)
        {
            switch (e.Kind)
            {
                case Happening.Goal: goal = 1.15f; scorer = e.Who; pop[e.Who] = 1f; titleLeft = 0f; break;
                case Happening.Warn: Title(Rules.Name((Twist)(int)e.What), Does((Twist)(int)e.What), HockeyLook.Of((Twist)(int)e.What), Rules.WarnTime + 0.4f); break;
                case Happening.Golden: Title("GOLDEN GOAL", "The next one wins, and the goals keep growing", Gold, 3f); break;
                case Happening.Taken: got[e.Who] = 1f; break;
                case Happening.Used: Say(e.Who, Rules.Name((Power)(int)e.What) + "!", HockeyLook.Of((Power)(int)e.What)); break;
                case Happening.Blocked: Say(e.Who, "BLOCKED!", HockeyLook.Of(Power.Shield)); break;
            }
        }

        void Say(int who, string what, Color c) { said[who] = what; saidColor[who] = c; saidLeft[who] = 1.3f; }

        public void Update(float dt)
        {
            titleLeft -= dt; goal -= dt;
            for (int p = 0; p < 2; p++) { pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 1.6f); got[p] = Mathf.MoveTowards(got[p], 0f, dt * 2f); saidLeft[p] -= dt; }
        }

        public void Draw(Runner run)
        {
            float w = UI.W;
            var rink = run.Rink;
            for (int p = 0; p < 2; p++)
            {
                // The goals, either side of the match's own score.
                float side = p == 0 ? -1f : 1f, big = pop[p] * pop[p];
                var c = Make.PlayerColors[p];
                var at = new Vector2(w / 2f + side * 372f, 60f);
                if (big > 0f) UI.Glow(at, 70f + 120f * big, UI.Alpha(c, 0.55f * big));
                UI.Panel(new Rect(at.x - 50f, at.y - 44f, 100f, 88f), Ink);
                UI.Fill(new Rect(at.x - 34f, at.y + 34f, 68f, 5f), c);
                UI.Text(new Rect(at.x - 80f, at.y - 50f, 160f, 92f), run.Score(p).ToString(), Mathf.RoundToInt(64f + 34f * big), White, TextAnchor.MiddleCenter, true, 3);
                if (viewer < 0 || p == viewer) Held(run, p); else Rival(run, p);
                Said(p);
            }
            Banner();
            if (goal > 0f)
            {
                float t = 1.15f - goal, size = Mathf.Lerp(1.7f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 3f)), a = Mathf.Clamp01(goal / 0.3f);
                var c = Make.PlayerColors[scorer];
                UI.Glow(new Rect(w / 2f - 620f, UI.H * 0.36f - 210f, 1240f, 420f), UI.Alpha(c, 0.38f * a));
                UI.Text(new Rect(0f, UI.H * 0.36f - 150f, w, 300f), "GOAL!", Mathf.RoundToInt(190f * size), UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 7);
            }
        }

        void Banner()
        {
            if (titleLeft <= 0f || goal > 0f) return;
            float t = titleFor - titleLeft, a = Mathf.Clamp01(titleLeft / 0.35f) * Mathf.Clamp01(t / 0.12f), slide = 60f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.25f), 2f);
            float w = UI.W, y = 176f, wide = 620f;
            bool blink = t < 0.6f && Mathf.Repeat(t, 0.2f) > 0.12f;
            UI.Glow(new Rect(w / 2f - wide * 0.8f, y - 50f, wide * 1.6f, 200f), UI.Alpha(titleColor, 0.22f * a));
            UI.Panel(new Rect(w / 2f - wide / 2f - slide, y, wide + slide * 2f, 104f), UI.Alpha(Ink, 0.84f * a));
            UI.Fill(new Rect(w / 2f - wide / 2f + 24f, y + 98f, (wide - 48f) * Mathf.Clamp01(titleLeft / titleFor), 4f), UI.Alpha(titleColor, a));
            UI.Text(new Rect(0f, y + 4f, w, 62f), title, 50, UI.Alpha(blink ? White : titleColor, a), TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(0f, y + 60f, w, 34f), note, 24, UI.Alpha(White, 0.85f * a), TextAnchor.MiddleCenter, false, 2);
        }

        string Key(int p) => Controls.Say(viewer < 0 ? p == 0 ? "SPACE" : "ENTER" : "CLICK");

        /// <summary>What you hold and how to let it loose; or what's running.</summary>
        void Held(Runner run, int p)
        {
            ref var m = ref run.Rink.Mallet[p];
            float x = viewer < 0 && p == 1 ? UI.W - 40f - 430f : 40f, y = UI.H - 60f - 104f;
            if (m.Hold != Power.None)
            {
                var c = HockeyLook.Of(m.Hold);
                float up = got[p] * got[p];
                UI.Glow(new Rect(x - 60f, y - 60f, 550f, 224f), UI.Alpha(c, 0.18f + 0.1f * UI.Pulse(7f) + 0.5f * up));
                UI.Panel(new Rect(x, y, 430f, 104f), Ink);
                UI.Panel(new Rect(x, y, 12f, 104f), c);
                UI.Text(new Rect(x + 30f, y + 10f, 280f, 48f), Rules.Name(m.Hold), 34, c, TextAnchor.MiddleLeft, true, 2);
                UI.Text(new Rect(x + 30f, y + 56f, 290f, 34f), Does(m.Hold), 21, White, TextAnchor.MiddleLeft, false, 1);
                var key = new Rect(x + 322f, y + 30f, 92f, 44f);
                UI.Panel(new Rect(key.x, key.y + 4f, key.width, key.height), new Color(0f, 0f, 0f, 0.6f));
                UI.Panel(key, Color.Lerp(new Color(0.86f, 0.88f, 0.94f), White, UI.Pulse(7f)));
                UI.Text(key, Key(p), 22, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true, 0);
                y -= 72f;
            }
            Running(ref y, x, "FIREBALL READY", Power.Fire, m.Fire, Rules.FireReady);
            Running(ref y, x, "GIANT", Power.Giant, m.Giant, Rules.GiantTime);
            Running(ref y, x, "SHIELD UP", Power.Shield, m.Shield, Rules.ShieldTime);
            Running(ref y, x, "FROZEN", Power.Freeze, m.Frozen, Rules.FreezeTime);
        }

        static void Running(ref float y, float x, string name, Power of, float left, float full)
        {
            if (left <= 0f) return;
            var c = HockeyLook.Of(of);
            UI.Panel(new Rect(x, y + 44f, 280f, 60f), Ink);
            UI.Text(new Rect(x + 20f, y + 46f, 250f, 36f), name, 24, c, TextAnchor.MiddleLeft, true, 1);
            UI.Bar(new Rect(x + 16f, y + 82f, 248f, 14f), left / full, c);
            y -= 68f;
        }

        /// <summary>What the other one is up to, small, in the corner nearer to them.</summary>
        void Rival(Runner run, int p)
        {
            ref var m = ref run.Rink.Mallet[p];
            if (m.Hold == Power.None) return;
            var c = HockeyLook.Of(m.Hold);
            var r = new Rect(UI.W - 40f - 270f, 26f, 270f, 72f);
            UI.Panel(r, Ink);
            UI.Panel(new Rect(r.xMax - 10f, r.y, 10f, r.height), c);
            UI.Text(new Rect(r.x + 18f, r.y + 6f, 240f, 26f), "THEY HOLD", 17, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(r.x + 18f, r.y + 28f, 240f, 38f), Rules.Name(m.Hold), 28, c, TextAnchor.MiddleLeft, true, 1);
        }

        void Said(int p)
        {
            if (saidLeft[p] <= 0f) return;
            float t = 1.3f - saidLeft[p], a = Mathf.Clamp01(saidLeft[p] / 0.35f), rise = 26f * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 2f));
            // Over their half of the table.
            float x = viewer < 0 ? UI.W * (p == 0 ? 0.27f : 0.73f) : UI.W * 0.5f, y = viewer < 0 ? 330f : p == viewer ? 760f : 330f;
            UI.Text(new Rect(x - 400f, y - rise, 800f, 80f), said[p], 54, UI.Alpha(Color.Lerp(saidColor[p], White, Mathf.Clamp01(1f - t * 4f)), a), TextAnchor.MiddleCenter, true, 4);
        }
    }
}
