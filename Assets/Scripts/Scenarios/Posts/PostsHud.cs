using Posts.Sim;
using UnityEngine;

namespace Posts
{
    /// <summary>
    /// What is written over it, with the same brush. Along the top what both have left, and how much of a fake out. In each player's own part of the screen what
    /// they have just done, how it is played until they have done it once, and what to do
    /// better, right after it has gone wrong.
    /// </summary>
    public sealed class PostsHud
    {
        // What has been learned at this machine, in whichever round
        static readonly int[] done = new int[2];
        static readonly int[] told = new int[8];
        const int Punch = 1, Dodge = 2, Block = 4, Hook = 8, Kick = 16, Test = 32, Fake = 64, Combo = 128, Upper = 256, Fly = 512, Clinch = 1024, Foot = 2048;
        const int DuckHooks = 0, HopKicks = 1, AimBlocks = 2, Full = 3, LeanUppers = 4, DuckFlying = 5, BreakFree = 6, CatchLegs = 7, Often = 3;
        static readonly string[] lessons = { "Hooks swing wide: duck", "Hop over kicks, or dodge up and away from them", "Block towards the blow", null, "Uppercuts come up under a duck and a high block: lean", "Duck under a superman punch", "Held? Both punches at once break you free", "Blocked a kick? Punch at once on that side: you catch the leg" };

        readonly float[] trick = new float[2], ready = { 99f, 99f };
        readonly float[] shown = new float[2], shakes = new float[2], since = { 99f, 99f }, lessonSince = { 99f, 99f };
        readonly string[] shout = new string[2];
        readonly bool[] good = new bool[2];
        readonly int[] lesson = new int[2];
        float clock, sudden = 99f, over = 99f, open;
        string end;

        /// <summary>Has its pictures drawn now, and not in the middle of the fight.</summary>
        public PostsHud() { _ = PostsLook.Brush; _ = PostsLook.Stamp; }

        public void Reset(Game g)
        {
            for (int p = 0; p < 2; p++) { shown[p] = g.F[p].Health; shakes[p] = trick[p] = 0f; since[p] = lessonSince[p] = ready[p] = 99f; }
            sudden = over = 99f; open = 0f; end = null;
        }

        public void Tick(Game g, bool started, float dt)
        {
            clock += dt; sudden += dt; over += dt;
            if (started) open += dt;
            for (int p = 0; p < 2; p++)
            {
                var f = g.F[p];
                since[p] += dt; lessonSince[p] += dt; ready[p] += dt;
                shakes[p] = Mathf.MoveTowards(shakes[p], 0f, dt * 2.6f);
                if (f.SinceHurt > 0.45f && f.SinceBlock > 0.3f) shown[p] = Mathf.MoveTowards(shown[p], f.Health, dt * 60f);
                shown[p] = Mathf.Max(shown[p], f.Health);
                if (f.Trick >= 1f && trick[p] < 1f) { ready[p] = 0f; if ((done[p] & Fake) == 0) Teach(p, Full); }
                trick[p] = f.Trick < trick[p] ? Mathf.MoveTowards(trick[p], f.Trick, dt * 5f) : f.Trick;
                if (f.Act == Act.Dodge && (f.Lean.magnitude > 0.5f || f.Foot >= 0)) done[p] |= Dodge;
                if (f.Foot >= 0) done[p] |= Foot;
                if (f.Blocking) done[p] |= Block;
                if (f.Jabs > 1) done[p] |= Combo;
            }
        }

        public void Happen(Game g, Sim.Event e)
        {
            int who = e.Who, other = 1 - who;
            var kind = Game.Kind(e.N);
            var f = g.F[who];
            switch (e.Kind)
            {
                case Ev.Throw:
                    done[who] |= e.M == 1 ? Test : kind == Blow.Jab ? Punch : kind == Blow.Hook ? Hook : kind == Blow.Kick ? Kick : kind == Blow.Uppercut ? Upper : kind == Blow.Superman ? Fly : kind == Blow.Grab ? Clinch : 0;
                    if (e.M == 2) { done[who] |= Fake; Shout(who, "FAKE OUT", true); }
                    break;
                case Ev.Hit:
                    shakes[who] = e.M == 1 || kind != Blow.Jab && kind != Blow.Kick ? 1f : 0.6f;
                    if (e.M == 1) Shout(other, "COUNTER", true);
                    else if (e.M == 2) Shout(other, "JAB COMBO", true);
                    else if (kind == Blow.Superman) Shout(other, "SUPERMAN PUNCH", true);
                    else if (kind == Blow.Uppercut) Shout(other, "UPPERCUT", true);
                    if (kind == Blow.Hook && Mathf.Abs(f.Lean.x) > 0.4f) Teach(who, DuckHooks);
                    else if (kind == Blow.Kick && (f.Lean.magnitude > 0.4f || Mathf.Max(f.Feet.x, f.Feet.y) > 0.4f)) Teach(who, HopKicks);
                    else if (kind == Blow.Uppercut && (f.Low > 0.3f || f.Guard > 0.3f)) Teach(who, LeanUppers);
                    else if (kind == Blow.Superman) Teach(who, DuckFlying);
                    else if (kind == Blow.Knee) Teach(who, BreakFree);
                    break;
                case Ev.Block:
                    if (e.M == (int)Went.Aimed) { Shout(who, "PERFECT BLOCK", true); if (kind == Blow.Kick) Teach(who, CatchLegs); }
                    else { shakes[who] = Mathf.Max(shakes[who], 0.3f); if (e.M == (int)Went.Wrong) Teach(who, AimBlocks); }
                    break;
                case Ev.Miss: if (e.M == 1) Shout(who, kind == Blow.Kick ? f.Clear(kind, Game.Hand(e.N)) && f.Act == Act.Dodge ? "FOOT UP" : "OVER IT" : kind == Blow.Jab || kind == Blow.Uppercut ? "SLIPPED" : "DUCKED", true); break;
                case Ev.Grab: Shout(other, "CLINCH", true); break;
                case Ev.Free: if (e.M == 0) Shout(who, "BROKE FREE", true); break;
                case Ev.Catch: Shout(other, "LEG CATCH", true); told[CatchLegs] = Often; break;
                case Ev.Sudden: sudden = 0f; break;
                case Ev.Out: end = e.N < 0 ? "TIME" : "K.O."; break;
                case Ev.Won: over = 0f; if (g.Winner < 0) end = "DRAW"; break;
            }
        }

        void Shout(int p, string what, bool well) { shout[p] = what; good[p] = well; since[p] = 0f; }

        void Teach(int p, int what)
        {
            if (told[what] >= Often || lessonSince[p] < 2.5f || !Mine(p)) return;
            told[what]++;
            lesson[p] = what; lessonSince[p] = 0f;
        }

        /// <summary>Somebody plays them at this machine.</summary>
        static bool Mine(int p) => !NetSession.Watching && GameManager.ViewportFor(p).HasValue;

        static string Key(string keys, string pad) => Controls.Say(keys, pad);
        /// <summary>"Left arrow", unless it has been moved, or they are on a gamepad.</summary>
        static string Arrow(string key, string pad) { string now = Key(key, pad); return now == key ? key + " arrow" : now; }

        // ---------------------------------------------------------------- small helpers

        /// <summary>The first so much of a stroke, from the left, or from the right.</summary>
        public static void Stroke(Rect r, float much, Color c, bool back)
        {
            much = Mathf.Clamp01(much);
            if (much <= 0f) return;
            var old = GUI.color;
            GUI.color = c;
            var at = new Rect(back ? r.xMax - r.width * much : r.x, r.y, r.width * much, r.height);
            GUI.DrawTextureWithTexCoords(at, PostsLook.Brush, back ? new Rect(much, 0f, -much, 1f) : new Rect(0f, 0f, much, 1f));
            GUI.color = old;
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Game g, bool started)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (started && !g.Over) Own(g, p, r.width);
            }
            Health(g, w);
            if (started && open < Fight && !g.Over) Banner(w / 2f, UI.H - 218f, "FIGHT", 84, PostsLook.Seal, open, Fight);
            if (sudden < 2.6f && !g.Over) Banner(w / 2f, 236f, "NEXT BLOW WINS", 58, PostsLook.Seal, sudden, 2.6f);
            if (end != null && over < 9f) End(w);
        }

        /// <summary>For so long it says so.</summary>
        const float Fight = 0.9f;

        /// <summary>Over the film before a round, t seconds into it: ink above and below, closer together for the eyes, and which round it is.</summary>
        public void Film(float t, string round)
        {
            float w = UI.W, h = UI.H, bar = h * Mathf.Lerp(0.19f, 0.10f, Mathf.Clamp01((t - PostsFilm.Around) * 3f));
            UI.Fill(new Rect(0f, 0f, w, bar), PostsLook.Ink);
            UI.Fill(new Rect(0f, h - bar, w, bar), PostsLook.Ink);
            float age = t - PostsFilm.Around - 0.25f;
            if (age > 0f) Banner(w / 2f, h - bar - 110f, round, 64, PostsLook.Seal, age, PostsFilm.Cut - PostsFilm.Around);
        }

        /// <summary>What both have left, on either side of the round: strokes that get shorter from the far end.</summary>
        void Health(Game g, float w)
        {
            const float high = 46f;
            float wide = Mathf.Min(520f, w / 2f - 372f);
            for (int p = 0; p < 2; p++)
            {
                bool left = p == 0;
                float health = g.F[p].Health, shake = Mathf.Sin(clock * 80f) * 7f * shakes[p] * shakes[p];
                var r = new Rect(left ? w / 2f - 306f - wide : w / 2f + 306f, 24f + shake, wide, high);
                Stroke(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), 1f, UI.Alpha(PostsLook.Ink, 0.20f), left);
                Stroke(r, shown[p] / Rules.Health, UI.Alpha(PostsLook.Ink, 0.85f), left);
                var c = PostsLook.Of(p);
                if (health <= 25f && health > 0f) c = Color.Lerp(c, PostsLook.Ink, 0.45f * UI.Pulse(9f));
                Stroke(r, health / Rules.Health, c, left);
                Tricks(p, new Rect(left ? r.xMax - wide * 0.62f : r.x, 76f, wide * 0.62f, 18f), left);
                int left0 = Mathf.CeilToInt(health);
                UI.Title(new Rect(left ? r.xMax - 92f : r.x, r.y, 92f, high), left0.ToString(), 27, PostsLook.Paper);
            }
        }

        /// <summary>Under it, in gold: how much of a fake out they have saved up.</summary>
        void Tricks(int p, Rect r, bool left)
        {
            bool full = trick[p] >= 1f;
            Stroke(r, 1f, UI.Alpha(PostsLook.Ink, 0.22f), left);
            Stroke(r, trick[p], full ? Color.Lerp(PostsLook.Gold, Color.white, 0.8f * Mathf.Exp(-ready[p] * 5f) + 0.22f * UI.Pulse(5f)) : Color.Lerp(PostsLook.Gold, PostsLook.Ink, 0.25f), left);
            if (full) UI.Note(new Rect(left ? r.x - 116f : r.xMax + 8f, r.y - 5f, 108f, 28f), "Fake out", 21, PostsLook.Ink, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
        }

        /// <summary>One player's part of the screen, w wide.</summary>
        void Own(Game g, int p, float w)
        {
            var f = g.F[p];
            bool half = w < 1300f;
            if (since[p] < 1.1f) Banner(half ? w / 2f : w * 0.74f, half ? 800f : 430f, shout[p], half ? 40 : 50, good[p] ? PostsLook.Of(p) : PostsLook.Ink, since[p], 1.1f);
            if (!Mine(p) || p == 1 && Bot.Active) return;
            if (f.Act == Act.Held && f.T <= Rules.Break) { Line("Both punches: break free!", w / 2f, 1f, PostsLook.Seal); return; }
            float stays = lesson[p] == Full ? 4.5f : 2.6f;
            if (lessonSince[p] < stays) Line(lessons[lesson[p]] ?? "Fake out: punch, then hold " + Key("Shift", "RT") + " and press another attack", w / 2f, Mathf.Clamp01((stays - lessonSince[p]) * 3f), lesson[p] == Full ? PostsLook.Ink : PostsLook.Seal);
            else if (Help(f, p) is string says) Line(says, w / 2f, 1f, PostsLook.Ink);
        }

        /// <summary>A line on a strip of paper, at the bottom.</summary>
        static void Line(string says, float x, float there, Color c)
        {
            float wide = UI.Measure(says, 26, true) + 56f;
            var r = new Rect(x - wide / 2f, UI.H - 132f, wide, 50f);
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), UI.Alpha(c, 0.85f * there));
            UI.Fill(r, UI.Alpha(PostsLook.Paper, 0.96f * there));
            UI.Text(r, says, 26, UI.Alpha(c, there), TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>Slams in, stays, and is gone: light letters on a stroke of ink.</summary>
        static void Banner(float x, float y, string says, int size, Color c, float age, float lasts)
        {
            float there = Mathf.Clamp01((lasts - age) * 4f), big = 1f + 0.5f * Mathf.Exp(-age * 18f);
            int letters = Mathf.RoundToInt(size * big);
            float wide = UI.MeasureTitle(says, letters) + size * 2.6f, high = size * 2.1f * big;
            Stroke(new Rect(x - wide / 2f, y - high / 2f, wide, high), Mathf.Clamp01(age * 9f + 0.3f), UI.Alpha(c, there), false);
            UI.Title(new Rect(x - wide / 2f - size * 0.25f, y - high / 2f, wide, high), says, letters, UI.Alpha(PostsLook.Paper, there));
        }

        /// <summary>The seal on the picture, where it hides nobody: beside the two.</summary>
        void End(float w)
        {
            float t = over - 0.35f;
            if (t < 0f) return;
            float big = 1f + 0.8f * Mathf.Exp(-t * 14f), size = 118f * big;
            var at = new Vector2(w * 0.76f, 420f);
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, -7f), Vector3.one) * Matrix4x4.Translate(-at);
            UI.Image(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), PostsLook.Stamp, UI.Alpha(PostsLook.Seal, Mathf.Clamp01(t * 12f)));
            UI.Title(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), end, Mathf.RoundToInt((end.Length > 4 ? 50f : 62f) * big), UI.Alpha(PostsLook.Paper, Mathf.Clamp01(t * 12f)));
            GUI.matrix = was;
        }

        /// <summary>What to try next, until they have done it once.</summary>
        string Help(Fighter f, int p)
        {
            if (open < 1f || open > 45f) return null;
            string x = Arrow("Left", "X"), b = Arrow("Right", "B"), test = Key("Space and Shift", "LT");
            int d = done[p];
            if ((d & Punch) == 0) return x + " and " + b + " punch";
            if ((d & Dodge) == 0) return Key("Hold Space and W A S D", "Push the left stick") + " to dodge";
            if ((d & Block) == 0) return "Block with " + Key("W A S D", "the right stick") + ": push to where it comes from";
            if ((d & Hook) == 0) return f.Loaded == 1 ? "Now " + x + " or " + b : Arrow("Up", "Y") + ", then a punch: a hook";
            if ((d & Kick) == 0) return f.Loaded == 2 ? "Now " + x + " or " + b : Arrow("Down", "A") + ", then a punch: a kick";
            if ((d & Foot) == 0) return Key("Space and W + A, or W + D: lift", "Left stick up and to a side: lift") + " the other foot over a kick";
            if ((d & Combo) == 0) return "When a jab lands, jab twice more: they come faster";
            if ((d & Upper) == 0) return "Duck, then " + x + " or " + b + ": an uppercut";
            if ((d & Fly) == 0) return "Hop, then " + x + " or " + b + ": a superman punch";
            if ((d & Clinch) == 0) return x + " and " + b + " at once" + ": a clinch, that no block stops";
            if ((d & Test) == 0) return "Hold " + test + ", then " + x + " or " + b + ": a test jab";
            return null;
        }
    }
}
