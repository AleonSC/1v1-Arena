using System;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// What is written over it all: a tape from the summer of 1994, and a commercial that shouts. Along the top the score sheet of
    /// both, a box for each of their turns. In each player's own part of the screen what is theirs to know: darts left, hits.
    /// </summary>
    public sealed class FoamHud
    {
        static readonly Color Shade = new Color(0.05f, 0.03f, 0.08f, 0.62f);
        static readonly string[] Small = { "Darts sold separately.", "Backyard not included.", "Do not aim at little brother.", "Batteries not needed. Aim is.", "Each sold separately. So are friends.", "Void where prohibited by Mom.", "Results not typical.", "Ask your parents before dodging.", "Some assembly required.", "Duck in pool not to scale." };
        static Texture2D burst, cross, dart, play, tile;

        readonly float[] fresh = { 9f, 9f };
        readonly int[] had = new int[2];
        readonly bool[] shot = new bool[2], leant = new bool[2], dove = new bool[2], ducked = new bool[2], slid = new bool[2], took = new bool[2];
        float clock;

        public FoamHud()
        {
            if (burst != null) return;
            float Box(Vector2 p, Vector2 half) { var d = new Vector2(Mathf.Abs(p.x) - half.x, Mathf.Abs(p.y) - half.y); return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f); }
            burst = Shape(256, p => { float a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI) * 16f, 1f) - 0.5f) * 2f; return p.magnitude - (0.74f + 0.22f * a); });
            cross = Shape(128, p => Mathf.Min(Mathf.Abs(p.magnitude - 0.72f) - 0.05f, Mathf.Min(Box(new Vector2(Mathf.Abs(p.x) - 0.74f, p.y), new Vector2(0.20f, 0.04f)), Box(new Vector2(p.x, Mathf.Abs(p.y) - 0.74f), new Vector2(0.04f, 0.20f)))));
            // Seen from the side, pointing up
            dart = Shape(64, p => Mathf.Min(Box(p + new Vector2(0f, 0.22f), new Vector2(0.20f, 0.66f)), Mathf.Max((p - new Vector2(0f, 0.52f)).magnitude - 0.32f, 0.40f - p.y)));
            play = Shape(64, p => Mathf.Max(-p.x - 0.62f, Mathf.Abs(p.y) * 0.80f + p.x * 0.60f - 0.44f));
            tile = Shape(64, p => Box(p, new Vector2(0.68f, 0.68f)) - 0.24f);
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

        public void Reset() { for (int p = 0; p < 2; p++) { fresh[p] = 9f; had[p] = 0; shot[p] = leant[p] = dove[p] = ducked[p] = slid[p] = took[p] = false; } clock = 0f; }

        /// <summary>What the box would say. Its order is that of Prize.</summary>
        static readonly string[] Names = { "", "TRIPLE SHOT", "EXTRA AMMO", "DOUBLE POINTS", "SPRINKLER", "TRASH CAN LID" };
        static readonly string[] Does = { "", "3 darts a shot, for " + Rules.FanShots + " shots", "+" + Rules.MoreDarts + " darts and +" + Rules.MoreTime + " seconds", "Your next hit counts " + Rules.DoubleHit, "They slip on a wet mat", "Blocks the next hit on you" };

        public void Tick(Game g, FoamView view)
        {
            clock += Time.unscaledDeltaTime;
            for (int p = 0; p < 2; p++)
            {
                fresh[p] += Time.unscaledDeltaTime;
                if (g.Hits[p] > had[p]) fresh[p] = 0f;
                had[p] = g.Hits[p];
                var r = g.R[p];
                if (r.SinceShot < 1f) shot[p] = true;
                if (r.Leaning) leant[p] = true;
                if (r.Now == Den.Sim.Dodge.Skid) slid[p] = true;
                else if (r.Dodging) dove[p] = true;
                if (r.Low > 0.8f) ducked[p] = true;
                if (view.SincePrize[p] < 1f) took[p] = true;
            }
        }

        // ---------------------------------------------------------------- small helpers

        static void Put(Texture t, Vector2 at, float size, Color c) => UI.Image(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), t, c);

        /// <summary>Whatever `what` draws, turned clockwise by so many degrees round `at`, and so many times as large.</summary>
        static void Turned(Vector2 at, float turn, float size, Action what)
        {
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, turn), new Vector3(size, size, 1f)) * Matrix4x4.Translate(-at);
            what();
            GUI.matrix = was;
        }

        /// <summary>Where something is on the screen. False if it is behind the eye.</summary>
        static bool Spot(Camera eye, Vector3 world, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale, (Screen.height - p.y) / UI.Scale);
            return p.z > 0.3f;
        }

        static string Key(string keys, string pad) => Controls.Say(keys, pad);

        /// <summary>Fat letters with a dark edge, and a colour that has slipped out behind them.</summary>
        static void Fat(Rect r, string s, int size, Color c, Color behind, TextAnchor where = TextAnchor.MiddleCenter)
        {
            float d = size * 0.075f;
            UI.Title(new Rect(r.x + d, r.y + d, r.width, r.height), s, size, UI.Alpha(behind, c.a), where);
            foreach (var by in edge) UI.Title(new Rect(r.x + by.x * d * 0.55f, r.y + by.y * d * 0.55f, r.width, r.height), s, size, UI.Alpha(FoamLook.Purple * new Color(0.35f, 0.35f, 0.35f, 1f), c.a), where);
            UI.Title(r, s, size, c, where);
        }
        static readonly Vector2[] edge = { new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(-0.7f, -0.7f), new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f) };

        /// <summary>Slams in a little askew, stays, and is gone.</summary>
        static void Shout(Rect r, float y, string s, Color c, Color behind, int size, float since, float lasts, float turn = -3f)
        {
            if (since >= lasts || since < 0f) return;
            float a = Mathf.Clamp01((lasts - since) * 5f), big = 1f + 1.1f * Mathf.Exp(-since * 15f) + 0.05f * Mathf.Sin(since * 26f) * Mathf.Exp(-since * 5f);
            var box = new Rect(r.x, y - size, r.width, size * 2f);
            Turned(box.center, turn, big, () => Fat(box, s, size, UI.Alpha(c, a), behind));
        }

        /// <summary>SOLD SEPARATELY, slammed on top of the yard, a little askew, as on the box. For the film before the first turn.</summary>
        public static void Logo(float w, float h, float since)
        {
            float k = Mathf.Min(1f, since / 0.16f), big = (1.55f - 0.55f * Mathf.Sqrt(k)) * (1f + 0.018f * since), a = Mathf.Min(1f, 0.25f + k);
            var middle = new Vector2(w / 2f, h / 2f);
            // The long word has to fit between the two mats
            int size = Mathf.RoundToInt(123f * Mathf.Min(1f, 800f / Mathf.Max(1f, UI.MeasureHeavy("SEPARATELY", 123))));
            Turned(middle, -5f, big * Mathf.Min(1f, w / 1920f), () => // a narrower screen has the mats closer in
            {
                Word(new Rect(middle.x - 800f, middle.y - size * 0.98f - 200f, 1600f, 400f), "SOLD", Mathf.RoundToInt(size * 1.8f), a);
                Word(new Rect(middle.x - 800f, middle.y + size * 0.6f - 200f, 1600f, 400f), "SEPARATELY", size, a);
            });
        }

        /// <summary>One word of it: yellow, rimmed in orange and then, much wider, in purple, over its own shadow.</summary>
        static void Word(Rect r, string s, int size, float a)
        {
            const float wide = 22f;
            Rim(new Rect(r.x + 13f, r.y + 16f, r.width, r.height), s, size, new Color(0.12f, 0.03f, 0.24f, 0.75f * a), wide);
            Rim(r, s, size, UI.Alpha(FoamLook.Purple, a), wide);
            Rim(r, s, size, UI.Alpha(FoamLook.Orange, a), 6f);
            UI.Heavy(r, s, size, UI.Alpha(FoamLook.Yellow, a));
        }

        /// <summary>The word over and over, all round where it belongs: that much fatter.</summary>
        static void Rim(Rect r, string s, int size, Color c, float by)
        {
            for (int k = 0; k < 36; k++)
            {
                float turn = k * Mathf.PI / 12f, far = k < 24 ? by : by * 0.5f; // and once more half way, or a wide one has holes
                UI.Heavy(new Rect(r.x + Mathf.Cos(turn) * far, r.y + Mathf.Sin(turn) * far, r.width, r.height), s, size, c);
            }
        }

        /// <summary>As a video recorder writes: pixels, with a dark edge.</summary>
        static void Tape(Rect r, string s, int size, float a, TextAnchor where)
        {
            for (int k = 0; k < 4; k++) UI.Pixels(new Rect(r.x + edge[k].x * 2.5f, r.y + edge[k].y * 2.5f, r.width, r.height), s, size, new Color(0f, 0f, 0f, 0.7f * a), where);
            UI.Pixels(r, s, size, new Color(1f, 1f, 1f, a), where);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Game g, FoamView view, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                DrawOwn(g, view, p, r, open); // in no group: GUI.matrix turns things round the corner of the whole screen, not the group's
            }
            if (g.Over && view.SinceOver > 1.6f) return; // the last picture is for whoever won
            Sheets(g, w);
            Middle(g, view, w, open);
            Recorder(g, w);
        }

        /// <summary>What the video recorder has to say. It stays out of the corners when those are needed.</summary>
        void Recorder(Game g, float w)
        {
            if (w < 1500f) return;
            int s = (int)(3 * 60 + 27 + clock);
            Put(play, new Vector2(66f, 996f), 13f, Color.black); Put(play, new Vector2(64f, 994f), 13f, Color.white);
            Tape(new Rect(88f, 970f, 300f, 50f), "PLAY", 44, 0.9f, TextAnchor.MiddleLeft);
            Tape(new Rect(50f, 1010f, 400f, 44f), "SP  0:" + (s / 60).ToString("00") + ":" + (s % 60).ToString("00"), 38, 0.75f, TextAnchor.MiddleLeft);
            Tape(new Rect(w - 450f, 1010f, 400f, 44f), "JUL 16 1994", 38, 0.75f, TextAnchor.MiddleRight);
        }

        /// <summary>Both score sheets, on either side of the arena's own: a box for each turn, and what they come to.</summary>
        void Sheets(Game g, float w)
        {
            int extra = Mathf.Clamp(g.Round - Rules.Turns + 1, 0, Rules.TieTurns), boxes = Rules.Turns + extra;
            float room = w / 2f - 340f - 24f, total = 84f, size = Mathf.Clamp((room - total - 20f) / boxes - 6f, 24f, 50f), gap = 6f;
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f;
                var c = FoamLook.Of(p);
                float near = w / 2f + side * 340f, bump = 1f + 0.35f * Mathf.Exp(-fresh[p] * 9f);
                var sum = new Vector2(near + side * total / 2f, 50f);
                Turned(sum, side * 4f, bump, () =>
                {
                    Put(burst, sum + new Vector2(3f, 4f), 52f, Shade);
                    Put(burst, sum, 52f, c);
                    Fat(new Rect(sum.x - 50f, sum.y - 32f, 100f, 60f), g.Hits[p].ToString(), g.Hits[p] > 9 ? 38 : 44, Color.white, UI.Alpha(FoamLook.Purple, 1f));
                });
                for (int k = 0; k < boxes; k++)
                {
                    // Both are read from left to right
                    float x = p == 0 ? near - total - 14f - (boxes - k) * (size + gap) + gap + size / 2f : near + total + 14f + k * (size + gap) + size / 2f;
                    var at = new Vector2(x, 50f);
                    bool now = !g.Over && k == g.Round && g.Shooter == p, been = k < g.Round || k == g.Round && (now || p == g.First && g.Shooter != p || g.Over);
                    if (now) Put(tile, at, size / 2f + 5f + 2f * UI.Pulse(7f), FoamLook.Yellow);
                    Put(tile, at, size / 2f, k >= Rules.Turns ? new Color(1f, 0.90f, 0.55f) : FoamLook.Cream);
                    if (been) UI.Pixels(new Rect(x - size, 50f - size, size * 2f, size * 2f), g.Got[p, k].ToString(), Mathf.RoundToInt(size * 0.95f), g.Got[p, k] > 0 ? c * new Color(0.85f, 0.85f, 0.85f, 1f) : new Color(0.55f, 0.50f, 0.45f), TextAnchor.MiddleCenter);
                }
            }
        }

        /// <summary>Under the arena's scoreboard: which turn it is, and how long it still lasts.</summary>
        void Middle(Game g, FoamView view, float w, bool open)
        {
            if (!open || g.Over) return;
            var c = FoamLook.Of(g.Shooter);
            bool late = g.Phase == Phase.Fire && g.Left < 4f;
            string says = g.Tied ? "TIEBREAKER" : "TURN " + (g.Round + 1) + " OF " + Rules.Turns;
            var box = new Rect(w / 2f - 124f, 92f, 248f, 46f);
            UI.Slab(box, UI.Alpha(FoamLook.Purple, 0.92f));
            UI.Text(new Rect(box.x + 10f, box.y, 162f, box.height), says, 23, Color.white, TextAnchor.MiddleCenter, true, 0);
            float left = g.Phase == Phase.Fire ? g.Left : g.Phase == Phase.Hand ? Rules.TurnFor : 0f;
            UI.Text(new Rect(box.xMax - 82f, box.y, 74f, box.height), Mathf.CeilToInt(left).ToString(), late ? 31 : 27, late ? Color.Lerp(FoamLook.Danger, Color.white, UI.Pulse(14f)) : FoamLook.Yellow, TextAnchor.MiddleCenter, true, 0);
            // Between two turns the small print goes by, as it does
            if (g.Phase != Phase.Hand && view.SinceDone[1 - g.Shooter] > 4.5f && g.Turn > 0) return;
            if (g.Turn == 0 && view.SinceGo > 3f && g.Phase != Phase.Hand) return;
            UI.Note(new Rect(w / 2f - 400f, 1040f, 800f, 30f), Small[(g.Turn + (g.First * 5)) % Small.Length], 21, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
        }

        // ---------------------------------------------------------------- one player's part

        void DrawOwn(Game g, FoamView view, int p, Rect r, bool open)
        {
            float hurt = Mathf.Clamp01(1f - view.SinceHurt[p] / 0.5f);
            if (hurt > 0f) UI.Vignette(r, UI.Alpha(FoamLook.Of(1 - p), 0.40f * hurt));
            if (!open || g.Over) return;
            bool has = g.Shooter == p;
            if (has) { Label(g, view, p, r); Cross(g, view, p, r); Left(g, view, p, r); }
            Holds(g, p, r, has);
            Pops(g, view, p, r, has);
            Help(g, p, r, has);
        }

        /// <summary>What the toy is that stands there, for whoever can shoot it.</summary>
        void Label(Game g, FoamView view, int p, Rect r)
        {
            if (g.Toy == Prize.None || g.Phase != Phase.Fire || g.ToyT < 0.25f) return;
            if (!Spot(view.Eye(p), g.ToyAt + Vector3.up * 0.30f, out var at)) return;
            string says = Names[(int)g.Toy];
            float wide = UI.Measure(says, 21, true) + 24f;
            var box = new Rect(Mathf.Clamp(at.x - wide / 2f, r.x + 6f, r.xMax - wide - 6f), at.y - 34f, wide, 32f);
            UI.Panel(box, UI.Alpha(FoamLook.Purple, 0.85f));
            UI.Text(box, says, 21, FoamLook.Yellow, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>The power-ups that still work for them, or against them.</summary>
        void Holds(Game g, int p, Rect r, bool has)
        {
            var me = g.R[p];
            string says = "";
            void Add(string what) => says += (says.Length > 0 ? "   " : "") + what;
            if (has && g.Fans > 0) Add("TRIPLE SHOT: " + g.Fans);
            if (has && g.Twice) Add("NEXT HIT x" + Rules.DoubleHit);
            if (!has && me.Wet > 0f) Add("WET MAT: " + Mathf.CeilToInt(me.Wet));
            if (me.Lids > 0) Add("LID" + (me.Lids > 1 ? " x" + me.Lids : ""));
            if (says.Length == 0) return;
            float wide = UI.Measure(says, 24, true) + 36f;
            var box = new Rect(r.center.x - wide / 2f, r.yMax - 262f, wide, 40f);
            UI.Panel(box, UI.Alpha(!has && me.Wet > 0f ? FoamLook.Of(1 - p) : FoamLook.Of(p), 0.9f));
            UI.Text(box, says, 24, Color.white, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>Where the next dart would go past them.</summary>
        void Cross(Game g, FoamView view, int p, Rect r)
        {
            if (g.Phase != Phase.Fire && !(g.Phase == Phase.Hand && g.Wait < 0.35f)) return;
            if (!Spot(view.Eye(p), view.Mark[p], out var at) || !r.Contains(at)) return;
            var me = g.R[p];
            float kick = Mathf.Exp(-me.SinceShot * 11f), size = 25f + 12f * kick;
            bool on = me.Bead > 0.5f;
            var c = g.Drum == 0 ? new Color(1f, 1f, 1f, 0.35f) : on ? FoamLook.Danger : Color.white;
            Put(cross, at + new Vector2(1.5f, 2f), size, new Color(0f, 0f, 0f, 0.55f * c.a));
            Put(cross, at, size, c);
            UI.Circle(at, 3.2f, c);
            float hit = view.SinceHit[p];
            if (hit < 0.35f) UI.HitMarker(at, 1f - hit / 0.35f, 0f);
        }

        /// <summary>The star in the corner: so many darts left. It jumps with each one.</summary>
        void Left(Game g, FoamView view, int p, Rect r)
        {
            if (g.Phase == Phase.Settle && g.T > 0.5f) return;
            float jump = g.Phase == Phase.Fire ? Mathf.Exp(-g.R[p].SinceShot * 12f) : 0f, size = 1f;
            var at = new Vector2(r.xMax - 158f * size, r.yMax - 210f * size);
            bool none = g.Drum == 0 && g.Phase != Phase.Hand;
            Turned(at, 9f + 7f * jump, size * (1f + 0.22f * jump), () =>
            {
                Put(burst, at + new Vector2(6f, 8f), 128f, Shade);
                Put(burst, at, 128f, none ? new Color(0.55f, 0.52f, 0.50f) : FoamLook.Yellow);
                Put(burst, at, 104f, none ? new Color(0.45f, 0.42f, 0.42f) : FoamLook.Orange);
                Fat(new Rect(at.x - 120f, at.y - 84f, 240f, 110f), g.Drum.ToString(), 82, Color.white, FoamLook.Danger);
                UI.Text(new Rect(at.x - 120f, at.y + 24f, 240f, 40f), g.Phase == Phase.Hand ? "LOADING" : g.Drum == 1 ? "DART LEFT" : none ? "EMPTY" : "DARTS LEFT", 25, Color.white, TextAnchor.MiddleCenter, true, 3);
            });
            // And one by one along the bottom
            float wide = 24f * size, from = r.center.x - (g.Full - 1) * wide / 2f, y = r.yMax - 88f;
            for (int k = 0; k < g.Full; k++) Put(dart, new Vector2(from + k * wide, y - (k == g.Drum ? 26f * jump : 0f)), 21f * size, k < g.Drum ? FoamLook.Orange : k == g.Drum && jump > 0.05f ? new Color(1f, 1f, 1f, jump) : Shade);
        }

        void Pops(Game g, FoamView view, int p, Rect r, bool has)
        {
            int other = 1 - p, big = 78;
            var mine = FoamLook.Of(p); var rival = FoamLook.Of(other);
            float y = 228f;
            // How the last turn went, and whose the next one is
            bool level = view.SinceTie < 3.2f;
            int shooter = view.SinceDone[p] < view.SinceDone[other] ? p : other;
            float done = view.SinceDone[shooter];
            if (g.Phase == Phase.Hand && g.Turn > 0)
            {
                if (done < 1.45f) Shout(r, y, view.Scored == 0 ? "ALL MISSED!" : view.Scored == 1 ? "1 POINT!" : view.Scored + " POINTS!", shooter == p ? FoamLook.Yellow : Color.white, FoamLook.Of(shooter), big, done, 1.45f);
                else if (level && done < 2.9f) { Shout(r, y, "TIEBREAKER!", FoamLook.Yellow, FoamLook.Pink, big, done - 1.45f, 1.45f); UI.Text(new Rect(r.x, y + 70f, r.width, 44f), Rules.TieDarts + " darts each", 32, Color.white, TextAnchor.MiddleCenter, true, 3); }
                else Shout(r, y, has ? "YOUR SHOT!" : "GET READY!", Color.white, has ? mine : rival, big, done - 1.45f, 1.5f);
            }
            else if (g.Phase == Phase.Hand) Shout(r, y, has ? "YOU SHOOT FIRST!" : "YOU DODGE FIRST!", Color.white, has ? mine : rival, Mathf.RoundToInt(big * 0.85f), g.T, 1.7f);
            if (view.SinceGo < 0.8f && g.Phase == Phase.Fire) Shout(r, y, has ? "SHOOT!" : "DODGE!", FoamLook.Yellow, has ? mine : rival, Mathf.RoundToInt(big * 1.25f), view.SinceGo, 0.8f, 3f);
            else if (g.Phase == Phase.Fire || g.Phase == Phase.Settle)
            {
                float hit = view.SinceHit[p], hurt = view.SinceHurt[p], close = view.SinceClose[p], slow = view.SinceSlow[p], prize = view.SincePrize[p], block = view.SinceBlock[has ? other : p];
                bool twice = view.SinceDouble[has ? p : other] <= (has ? hit : hurt) + 0.05f;
                if (has)
                {
                    if (prize < 1.4f && prize < hit && prize < block)
                    {
                        Shout(r, y, Names[(int)view.Won[p]] + "!", FoamLook.Yellow, FoamLook.Pink, Mathf.RoundToInt(big * 0.85f), prize, 1.4f, 3f);
                        UI.Text(new Rect(r.x, y + 56f, r.width, 40f), Does[(int)view.Won[p]], 28, UI.Alpha(Color.white, Mathf.Clamp01((1.4f - prize) * 5f)), TextAnchor.MiddleCenter, true, 3);
                    }
                    else if (block < 0.9f && block < hit) Shout(r, y, "BLOCKED!", Color.white, rival, big, block, 0.9f);
                    else if (slow < 1.2f) Shout(r, y, "TOO SLOW!", Color.white, FoamLook.Danger, big, slow, 1.2f);
                    else if (hit < 0.9f) Shout(r, y, twice ? "DOUBLE HIT!" : g.Got[p, g.Round] + (g.Got[p, g.Round] == 1 ? " POINT!" : " POINTS!"), FoamLook.Yellow, mine, big, hit, 0.9f, g.Got[p, g.Round] % 2 == 0 ? 3f : -3f);
                }
                else if (block < 0.9f && block < hurt) Shout(r, y, "BLOCKED!", FoamLook.Yellow, mine, Mathf.RoundToInt(big * 0.85f), block, 0.9f, 3f);
                else if (hurt < close && hurt < 0.6f) Shout(r, y, twice ? "DOUBLE HIT!" : "HIT!", Color.white, rival, Mathf.RoundToInt(big * 0.85f), hurt, 0.6f);
                else if (view.SincePrize[other] < 1.1f && view.Won[other] == Prize.Sprinkler) Shout(r, y, "SLIPPERY!", FoamLook.Aqua, rival, Mathf.RoundToInt(big * 0.85f), view.SincePrize[other], 1.1f, 3f);
                else if (close < 0.9f) Shout(r, y, "SO CLOSE!", FoamLook.Aqua, FoamLook.Purple, Mathf.RoundToInt(big * 0.85f), close, 0.9f, 3f);
            }
        }

        /// <summary>What to do, until they have done it once.</summary>
        void Help(Game g, int p, Rect r, bool has)
        {
            if (NetSession.Watching || p == 1 && Bot.Active || g.Phase == Phase.Settle || g.Phase == Phase.Hand && g.Turn > 0 && g.Wait > 1.4f) return;
            string says = null;
            string dodge = Key("Space", "A"), lean = Key("right click", "LT"), duck = Key("C", "B");
            if (has) { if (!shot[p]) says = Key("Click", "Pull RT") + " over and over to rapid-fire"; else if (!took[p] && g.Toy != Prize.None) says = "Shoot the toy on the pole for a power-up"; }
            else if (!leant[p]) says = g.R[p].Now == Den.Sim.Dodge.Plant ? "Now push a direction to lean out of the way" : "Hold " + lean + " and push a direction to lean";
            else if (!dove[p]) says = "Push a direction and tap " + dodge + " to dive";
            else if (!ducked[p]) says = "Hold " + duck + " to duck";
            else if (!slid[p]) says = "Press " + duck + " on the move to the left or right to slide";
            if (says == null) return;
            float wide = UI.Measure(says, 27, true) + 48f;
            var box = new Rect(r.center.x - wide / 2f, r.yMax - (has ? 176f : 134f), wide, 48f);
            UI.Panel(box, UI.Alpha(FoamLook.Purple, 0.9f));
            UI.Text(box, says, 27, Color.white, TextAnchor.MiddleCenter, true, 0);
        }
    }
}
