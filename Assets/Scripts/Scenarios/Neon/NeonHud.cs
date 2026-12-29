using System;
using Neon.Sim;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// What is written over it all. In each player's own part of the screen: where their throw goes and how far it is wound up, what
    /// is coming from where they can't see it, and what has just happened. Along the top, the lights that both suits have left.
    /// </summary>
    public sealed class NeonHud
    {
        static readonly Color Back = new Color(0f, 0.02f, 0.035f, 0.62f), Dim = new Color(0.7f, 0.9f, 1f, 0.16f);
        static Texture2D ring, tick, cell, frame, arrow;

        readonly float[] fresh = { 9f, 9f }; // since each of them lost a light
        readonly int[] had = { Rules.Lights, Rules.Lights };
        readonly bool[] thrown = new bool[2], bent = new bool[2];
        float clock;

        public NeonHud()
        {
            if (ring != null) return;
            float Box(Vector2 p, Vector2 half) { var d = new Vector2(Mathf.Abs(p.x) - half.x, Mathf.Abs(p.y) - half.y); return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f); }
            float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - r; }
            ring = Shape(128, p => Mathf.Abs(p.magnitude - 0.90f) - 0.035f);
            tick = Shape(64, p => Box(p - new Vector2(0f, 0.86f), new Vector2(0.035f, 0.10f)));
            // A cell with one corner cut off, and the same as an outline
            float Cut(Vector2 p) => Mathf.Max(Box(p, new Vector2(0.86f, 0.92f)), (p.x + p.y - 1.30f) * 0.7071f);
            cell = Shape(96, Cut);
            frame = Shape(96, p => Mathf.Abs(Cut(p) + 0.05f) - 0.045f);
            arrow = Shape(96, p => Mathf.Min(Seg(p, new Vector2(-0.62f, -0.34f), new Vector2(0f, 0.36f), 0.15f), Seg(p, new Vector2(0.62f, -0.34f), new Vector2(0f, 0.36f), 0.15f)));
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

        public void Reset() { for (int p = 0; p < 2; p++) { fresh[p] = 9f; had[p] = Rules.Lights; thrown[p] = bent[p] = false; } clock = 0f; }

        public void Tick(Game g, NeonView view, float dt)
        {
            clock += Time.unscaledDeltaTime;
            for (int p = 0; p < 2; p++)
            {
                fresh[p] += Time.unscaledDeltaTime;
                if (g.R[p].Lights < had[p]) fresh[p] = 0f;
                had[p] = g.R[p].Lights;
                if (g.R[p].SinceThrow < 1f) thrown[p] = true;
                if (g.R[p].Leaning) bent[p] = true;
            }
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
        static bool Spot(Camera eye, Vector3 world, float left, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale - left, (Screen.height - p.y) / UI.Scale);
            return p.z > 0.3f;
        }

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second);

        /// <summary>Slams in, stays, and is gone.</summary>
        static bool Shout(Rect r, float y, string s, Color c, int size, float since, float lasts)
        {
            if (since >= lasts) return false;
            float a = Mathf.Clamp01((lasts - since) * 4f), big = 1f + 0.7f * Mathf.Exp(-since * 16f);
            UI.Text(new Rect(r.x, y, r.width, size * 1.5f), s, Mathf.RoundToInt(size * big), UI.Alpha(Color.Lerp(c, Color.white, 0.35f + 0.6f * Mathf.Exp(-since * 7f)), a), TextAnchor.MiddleCenter, true, 3);
            return true;
        }

        static void Bar(Rect r, float full, Color c)
        {
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Back);
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(full), r.height), c);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Game g, NeonView view, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                DrawOwn(g, view, p, new Rect(0f, 0f, r.width, r.height), r.x, open);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
            Lights(g, w);
            if (view.SinceRush < 3f)
            {
                Shout(new Rect(0f, 0f, w, UI.H), 122f, "OVERLOAD", NeonLook.Gold, 72, view.SinceRush, 2.6f);
                Shout(new Rect(0f, 0f, w, UI.H), 218f, "More balls, and they're faster", Color.white, 26, view.SinceRush, 2.6f);
            }
            if (view.SinceSudden < 3f)
            {
                Shout(new Rect(0f, 0f, w, UI.H), 122f, "ONE LIGHT EACH", NeonLook.Gold, 72, view.SinceSudden, 2.6f);
                Shout(new Rect(0f, 0f, w, UI.H), 218f, "The next hit wins", Color.white, 26, view.SinceSudden, 2.6f);
            }
        }

        /// <summary>What both suits have left, on either side of the round. They go out from the far end.</summary>
        void Lights(Game g, float w)
        {
            const float size = 46f, gap = 8f;
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f, near = w / 2f + side * 312f;
                var c = NeonLook.Of(p);
                float shake = fresh[p] < 0.4f ? Mathf.Sin(clock * 90f) * 7f * (1f - fresh[p] / 0.4f) : 0f;
                for (int k = 0; k < Rules.Lights; k++)
                {
                    bool on = k < g.R[p].Lights, last = on && g.R[p].Lights == 1;
                    var at = new Vector2(near + side * (size / 2f + 10f + k * (size + gap)) + shake, 46f);
                    float gone = k == g.R[p].Lights ? Mathf.Clamp01(1f - fresh[p] / 0.8f) : 0f, beat = last ? 0.55f + 0.45f * UI.Pulse(9f) : 1f;
                    var was = GUI.matrix;
                    if (p == 1) GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.identity, new Vector3(-1f, 1f, 1f)) * Matrix4x4.Translate(-at);
                    Put(cell, at, size / 2f, Back);
                    if (on) { UI.Glow(at, size * 1.05f, UI.Alpha(c, 0.42f * beat)); Put(cell, at, size / 2f * 0.80f, Color.Lerp(c, Color.white, 0.12f) * new Color(beat, beat, beat, 1f)); }
                    Put(frame, at, size / 2f, on ? Color.Lerp(c, Color.white, 0.45f) : Dim);
                    if (gone > 0f) { UI.Glow(at, size * (1f + 2f * (1f - gone)), UI.Alpha(Color.white, gone)); Put(cell, at, size / 2f * (1f + 0.6f * (1f - gone)), UI.Alpha(Color.white, gone * gone)); }
                    GUI.matrix = was;
                }
            }
        }

        void DrawOwn(Game g, NeonView view, int p, Rect r, float left, bool open)
        {
            var me = g.R[p];
            var eye = view.Eye(p);
            var c = NeonLook.Of(p);
            float hurt = Mathf.Clamp01(1f - view.SinceHurt[p] / 0.6f), caught = Mathf.Clamp01(1f - view.SinceCaught[p] / 0.6f);
            if (hurt > 0f || caught > 0f) UI.Vignette(r, UI.Alpha(NeonLook.Of(1 - p), 0.34f * Mathf.Max(hurt, caught * 0.7f)));
            if (!open || g.Over) return;
            Threats(g, view, p, eye, r, left);
            if (me.Ball >= 0 && me.Standing) Cross(g, view, p, eye, r, left);
            Pops(g, view, p, r);
            Help(g, p, r);
            if (me.Act == Act.Plant && me.Strain > 0.12f)
            {
                var bar = new Rect(r.center.x - 90f, r.yMax - 172f, 180f, 9f);
                Bar(bar, 1f - me.Strain, me.Wobbly ? UI.Danger : me.Strain > 0.65f ? Color.Lerp(NeonLook.Gold, Color.white, 0.4f * UI.Pulse(16f)) : c);
                UI.Text(new Rect(bar.x, bar.y - 30f, bar.width, 26f), me.Wobbly ? "Off balance" : "Balance", 19, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
        }

        /// <summary>Where the throw first meets something, and how far it is wound up.</summary>
        void Cross(Game g, NeonView view, int p, Camera eye, Rect r, float left)
        {
            var me = g.R[p];
            var c = NeonLook.Of(p);
            if (!Spot(eye, view.Mark[p], left, out var at)) return;
            at = new Vector2(Mathf.Clamp(at.x, r.x + 50f, r.xMax - 50f), Mathf.Clamp(at.y, 130f, r.yMax - 60f));
            float full = me.Winding ? me.Charge : 0f, size = Mathf.Lerp(34f, 27f, full);
            bool hot = me.Hot > 0f;
            Put(ring, at, size * 0.62f, UI.Alpha(Color.white, 0.55f));
            UI.Circle(at, 3f, Color.white);
            const int marks = 24;
            for (int k = 0; k < marks; k++)
            {
                bool on = k < Mathf.RoundToInt(full * marks);
                Put(tick, at, size, on ? Color.Lerp(c, Color.white, full >= 1f ? 0.5f + 0.5f * UI.Pulse(18f) : 0.25f) : UI.Alpha(Color.white, 0.16f), k * 360f / marks, left);
            }
            if (hot) UI.Text(new Rect(at.x - 150f, at.y - 76f, 300f, 28f), "FULL POWER", 21, Color.Lerp(NeonLook.Gold, Color.white, UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 2);
            float stay = Rules.Keep - g.Balls[me.Ball].Stay;
            if (stay < 3f) UI.Text(new Rect(at.x - 150f, at.y + 40f, 300f, 34f), "Throw it! " + Mathf.CeilToInt(Mathf.Max(0.01f, stay)), 26, Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>Lit balls that aren't in sight and may be on their way here.</summary>
        void Threats(Game g, NeonView view, int p, Camera eye, Rect r, float left)
        {
            Vector3 heart = view.Bodies[p].Heart;
            for (int k = 0; k < g.Balls.Length; k++)
            {
                if (g.Balls[k].State != Is.Live || g.Balls[k].Who == p) continue;
                Vector3 ball = view.BallAt(k), to = ball - heart;
                bool ahead = Spot(eye, ball, left, out var at);
                if (ahead && at.x > r.x + 20f && at.x < r.xMax - 20f && at.y > 20f && at.y < r.yMax - 20f) continue;
                // Which way round it is, as the eye sees it from above
                var t = eye.transform;
                Vector3 fwd = t.forward; fwd.y = 0f;
                float turn = Vector3.SignedAngle(fwd, new Vector3(to.x, 0f, to.z), Vector3.up), near = Mathf.InverseLerp(9f, 2f, to.magnitude);
                var mid = new Vector2(r.center.x, r.center.y + 60f);
                float far = 250f;
                var spot = mid + new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), -Mathf.Cos(turn * Mathf.Deg2Rad)) * far;
                var c = NeonLook.Of(1 - p);
                UI.Glow(spot, 60f + 40f * near, UI.Alpha(c, 0.25f + 0.45f * near));
                Put(arrow, spot, 20f + 14f * near, Color.Lerp(c, Color.white, 0.5f * UI.Pulse(20f)), turn, left);
            }
        }

        void Pops(Game g, NeonView view, int p, Rect r)
        {
            var c = NeonLook.Of(p); var rival = NeonLook.Of(1 - p);
            float y = 236f;
            int big = r.width < 1200f ? 50 : 62;
            // The newest is the one that shows
            float hit = view.SinceHit[p], caught = view.SinceCatch[p], bat = view.SinceBat[p], close = view.SinceClose[p], hurt = view.SinceHurt[p], lost = view.SinceCaught[p], first = Mathf.Min(Mathf.Min(Mathf.Min(hit, caught), Mathf.Min(bat, close)), Mathf.Min(hurt, lost));
            if (first == caught) Shout(r, y, "CAUGHT IT!", c, big, caught, 1.5f);
            else if (first == hit) Shout(r, y, view.Banks[p] == 0 ? "HIT!" : view.Banks[p] == 1 ? "OFF THE WALL!" : view.Banks[p] + " WALLS!", c, big, hit, 1.4f);
            else if (first == lost) Shout(r, y, "THEY CAUGHT IT", rival, big, lost, 1.4f);
            else if (first == hurt) Shout(r, y, g.R[p].Lights == 1 ? "LAST LIGHT" : "HIT", rival, big, hurt, 1.3f);
            else if (first == bat) Shout(r, y, "SENT BACK!", c, big, bat, 1.1f);
            else if (first == close) Shout(r, y, "DODGED", Color.white, Mathf.RoundToInt(big * 0.7f), close, 0.9f);
            if (view.SinceEmpty[p] < 0.8f && g.R[p].Ball < 0) UI.Text(new Rect(r.x, r.yMax - 250f, r.width, 34f), "No ball: run to a white one", 25, Color.white, TextAnchor.MiddleCenter, true, 2);
            if (view.SinceLost[p] < 1.6f) UI.Text(new Rect(r.x, r.yMax - 250f, r.width, 34f), "Kept too long: it's theirs now", 25, UI.Danger, TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>What to do, until they have done it once.</summary>
        void Help(Game g, int p, Rect r)
        {
            if (NetSession.Watching || p == 1 && Bot.Active) return;
            var me = g.R[p];
            string says = null;
            string shoot = Key(p, "click", "Enter", "RT"), dodge = Key(p, "Space", "Right Shift", "A");
            if (!thrown[p]) says = me.Ball < 0 ? "Run to a white ball" : me.Winding ? "Let go to throw" : "Hold " + shoot + " to wind up";
            else if (!bent[p] && g.Time < 40f) says = me.Act == Act.Plant ? "Now push a direction" : "Stand still and hold " + dodge + " to bend out of the way";
            if (says == null) return;
            float wide = UI.Measure(says, 25, true) + 44f;
            var box = new Rect(r.center.x - wide / 2f, r.yMax - 118f, wide, 44f);
            UI.Panel(box, Back);
            UI.Text(box, says, 25, Color.white, TextAnchor.MiddleCenter, true, 0);
        }
    }
}
