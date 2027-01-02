using System.Collections.Generic;
using Robed.Sim;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// What is written over the picture: the robes to choose from, and in the fight health, structure, focus, the moves with their buttons,
    /// and how a dodge went. The middle stays free: that is where the two are.
    /// </summary>
    public sealed class DressHud
    {
        static readonly Color ink = new Color(0.94f, 0.96f, 1f), dim = new Color(0.66f, 0.72f, 0.84f), slab = new Color(0.03f, 0.05f, 0.12f, 0.8f), edge = new Color(0.8f, 0.88f, 1f, 0.22f), dark = new Color(0.02f, 0.03f, 0.07f), alarm = new Color(1f, 0.76f, 0.3f), focus = new Color(0.85f, 0.71f, 1f);
        const int Robes = 4, Done = 4;

        readonly List<PointerEvent> clicks = new List<PointerEvent>();
        readonly float[] lag = { 1f, 1f };
        Vector2 mouse;
        int over = -1;
        string says = "", small = "", dodged = "";
        float saysFor, dodgedFor, clock;
        int inRow;

        public void Reset() { saysFor = dodgedFor = 0f; lag[0] = lag[1] = 1f; }

        void Say(string what, string also = "", float time = 1.3f) { says = what; small = also; saysFor = time; }

        // ---------------------------------------------------------------- choosing

        static Rect Spot(int n) => n == Done ? new Rect(64f, 836f, 300f, 72f) : new Rect(64f, 262f + n * 134f, 420f, 118f);

        /// <summary>Once every picture while robes are chosen. Returns 1 if they took another one, 2 if they are ready or not any more.</summary>
        public int Choose(Reflexes hands)
        {
            int robe = hands.Robe;
            bool done = Controls.LocalPressed(Controls.Action);
            int way = (Controls.LocalPressed(Controls.Down) || Controls.LocalPressed(Controls.Right) ? 1 : 0) - (Controls.LocalPressed(Controls.Up) || Controls.LocalPressed(Controls.Left) ? 1 : 0);
            if (way != 0) robe = (robe + way + Robes) % Robes;
            over = -1;
            if (!Controls.OnPad && Controls.LocalPointer(out var at, clicks))
            {
                Vector2 On(Vector2 v) => new Vector2(UI.W * 0.5f + v.x * UI.H, UI.H * 0.5f - v.y * UI.H);
                mouse = On(at);
                for (int n = 0; n <= Done; n++) if (Spot(n).Contains(mouse)) over = n;
                foreach (var c in clicks) if (c.Down) for (int n = 0; n <= Done; n++) if (Spot(n).Contains(On(c.Pos))) { if (n == Done) done = true; else robe = n; }
            }
            if (robe != hands.Robe) { hands.Robe = robe; hands.Ready = false; return 1; }
            if (!done) return 0;
            hands.Ready = !hands.Ready;
            return 2;
        }

        void DrawList(Game g, Reflexes hands, int me)
        {
            for (int i = 0; i < 24; i++) UI.Fill(new Rect(i * 34f, 0f, 34f, 1080f), new Color(dark.r, dark.g, dark.b, 0.86f * (1f - i / 24f)));
            DressType.Write(new Rect(64f, 168f, 600f, 74f), "Choose your robe", 50, ink, TextAnchor.MiddleLeft, true);
            for (int n = 0; n < Robes; n++)
            {
                var r = Spot(n); var robe = DressLook.Robes[n];
                bool on = hands.Robe == n;
                Color glow = robe.Glow;
                Frame(r, on ? glow : over == n ? ink : edge, on ? 3f : 2f);
                UI.Fill(r, on ? Color.Lerp(dark, glow, 0.2f) : slab);
                UI.Fill(new Rect(r.x, r.y, on ? 18f : 10f, r.height), glow);
                DressType.Write(new Rect(r.x + 40f, r.y + 18f, r.width, 46f), robe.Name, 38, ink, TextAnchor.MiddleLeft, true, 0f);
                DressType.Write(new Rect(r.x + 40f, r.y + 66f, r.width, 34f), robe.Say, 26, on ? ink : dim, TextAnchor.MiddleLeft, false, 0f);
            }
            var go = Spot(Done);
            Color own = DressLook.Robes[hands.Robe].Glow;
            Frame(go, over == Done ? ink : own, 3f);
            UI.Fill(go, hands.Ready ? own : slab);
            DressType.Write(go, hands.Ready ? "Ready" : "I'm ready", 34, hands.Ready ? dark : ink, TextAnchor.MiddleCenter, true, 0f);
            bool there = g.P[1 - me].Ready;
            DressType.Write(new Rect(go.xMax + 26f, go.y, 400f, go.height), there ? "Your rival is ready" : "Your rival is still choosing", 27, there ? ink : dim, TextAnchor.MiddleLeft);
            float x = 64f;
            x += Key(new Vector2(x, 932f), Controls.Say("W", "↑"), 25) + 6f; x += Key(new Vector2(x, 932f), Controls.Say("S", "↓"), 25) + 10f;
            x += Note(x, "choose") + 24f;
            x += Key(new Vector2(x, 932f), Controls.Say("Space", "A"), 25) + 10f;
            Note(x, "ready");
            DressType.Write(new Rect(64f, 990f, 700f, 34f), "Robes only change how you look and stand.", 25, dim, TextAnchor.MiddleLeft);
        }

        static float Note(float x, string text) { DressType.Write(new Rect(x, 932f, 300f, 38f), text, 27, ink, TextAnchor.MiddleLeft); return DressType.Wide(text, 27); }

        static void Frame(Rect r, Color c, float wide)
        {
            UI.Fill(new Rect(r.x - wide, r.y - wide, r.width + wide * 2f, wide), c); UI.Fill(new Rect(r.x - wide, r.yMax, r.width + wide * 2f, wide), c);
            UI.Fill(new Rect(r.x - wide, r.y, wide, r.height), c); UI.Fill(new Rect(r.xMax, r.y, wide, r.height), c);
        }

        /// <summary>A key, or a button of a controller. Returns how wide it is.</summary>
        static float Key(Vector2 at, string key, int size, bool lit = false)
        {
            float high = size + 13f, wide = Mathf.Max(high, DressType.Wide(key, size) + 16f);
            var r = new Rect(at.x, at.y, wide, high);
            UI.Fill(r, lit ? dark : ink);
            DressType.Write(r, key, size, lit ? ink : dark, TextAnchor.MiddleCenter, false, 0f);
            return wide;
        }

        // ---------------------------------------------------------------- what happens

        static readonly string[] ways = { "Ducked", "Weaved", "Weaved", "Hopped" };

        public void Happen(Game g, in Sim.Event e, DressView view)
        {
            bool mine = e.Who == view.Me, watching = NetSession.Watching;
            switch (e.Kind)
            {
                case Ev.Intro: Reset(); break;
                case Ev.Fight: Say("Fight", "", 0.9f); break;
                case Ev.Missed:
                    if (!mine || watching) break;
                    inRow = e.N; dodged = e.More == 1 ? "Last moment" : e.More == 2 ? "Dashed clear" : ways[(int)g.P[e.Who].Way]; dodgedFor = 1.3f;
                    break;
                case Ev.Break: if (!watching) Say(mine ? "Your structure broke" : "Structure broken", "", 1f); break;
                case Ev.Rise: if (!watching) Say(mine ? "Back up" : "They get back up", "Hits harder, breaks sooner", 1.5f); break;
            }
        }

        public void Update(Game g, DressView view, float dt)
        {
            clock += dt; saysFor -= dt; dodgedFor -= dt;
            for (int i = 0; i < 2; i++)
            {
                float hp = Mathf.Clamp01(g.P[i].Hp / Rules.Health);
                lag[i] = hp > lag[i] ? hp : lag[i] - Mathf.Min(lag[i] - hp, dt * 0.35f);
            }
        }

        // ---------------------------------------------------------------- the fight

        /// <param name="hands">Of whoever sits here, or null for somebody who only watches.</param>
        public void Draw(Game g, DressView view, Reflexes hands, bool open)
        {
            float w = UI.W;
            const float h = 1080f;
            int me = view.Me;
            if (g.Phase == Phase.Dress)
            {
                if (hands != null) DrawList(g, hands, me);
                else if (open) DressType.Write(new Rect(0f, 880f, w, 80f), "They choose their robes", 46, ink, TextAnchor.MiddleCenter, true);
                return;
            }
            var p = g.P[me]; var foe = g.P[1 - me];
            if (g.Phase == Phase.Over) { Ends(g, me, hands != null, w); return; }

            const float top = 150f, wide = 520f;
            Health(foe, new Rect(w / 2f - wide / 2f, top + 34f, wide, 17f), view.Men[1 - me].Shine, lag[1 - me], hands != null ? "Rival" : Make.PlayerName(1 - me));
            Structure(foe, new Rect(w / 2f - wide / 2f, top + 59f, wide, 10f));
            const float x = 52f;
            Health(p, new Rect(x, h - 104f, 400f, 21f), view.Men[me].Shine, lag[me], hands != null ? "You" : Make.PlayerName(me));
            Structure(p, new Rect(x, h - 74f, 400f, 12f));
            for (int i = 0; i < 2; i++)
            {
                float full = Mathf.Clamp01(p.Focus - i);
                var r = new Rect(x + i * 204f, h - 52f, 196f, 10f);
                UI.Fill(r, slab);
                UI.Fill(new Rect(r.x, r.y, r.width * full, r.height), full >= 1f ? focus : UI.Alpha(focus, 0.5f));
            }
            int left = Mathf.CeilToInt(g.Left);
            if (g.Phase == Phase.Fight && left <= 20) DressType.Write(new Rect(w / 2f - 100f, top + 74f, 200f, 60f), left.ToString(), 46, left <= 5 ? alarm : ink, TextAnchor.MiddleCenter, true);

            if (dodgedFor > 0f)
            {
                float a = Mathf.Clamp01(dodgedFor / 0.25f);
                DressType.Write(new Rect(x, h - 292f, 500f, 60f), dodged, 44, UI.Alpha(dodged == "Last moment" ? view.Men[me].Shine : ink, a), TextAnchor.MiddleLeft, true);
                if (inRow > 1) DressType.Write(new Rect(x, h - 236f, 500f, 40f), inRow + " in a row", 32, UI.Alpha(ink, a), TextAnchor.MiddleLeft);
            }
            if (saysFor > 0f)
            {
                float a = Mathf.Clamp01(saysFor / 0.2f);
                if (says == "Fight") DressType.Write(new Rect(0f, 240f, w, 80f), says, 60, UI.Alpha(ink, a), TextAnchor.MiddleCenter, true);
                else DressType.Write(new Rect(x, h - 460f, 700f, 60f), says, 46, UI.Alpha(ink, a), TextAnchor.MiddleLeft, true); // the middle is theirs
                if (small != "") DressType.Write(new Rect(x, h - 402f, 700f, 40f), small, 32, UI.Alpha(ink, a), TextAnchor.MiddleLeft);
            }
            if (hands == null) return;
            Pins(g, p, foe, view, w);
            Moves(g, p, foe, view.Men[me].Shine, w, h);
        }

        void Ends(Game g, int me, bool plays, float w)
        {
            if (g.Since < 1.7f) return;
            float a = Mathf.Clamp01((g.Since - 1.7f) / 0.25f);
            string what = g.Winner < 0 ? "Nobody wins" : !plays ? Make.PlayerName(g.Winner) + " wins" : g.Winner == me ? "You win" : "You lose";
            DressType.Write(new Rect(0f, 900f, w, 110f), what, 84, UI.Alpha(ink, a), TextAnchor.MiddleCenter, true);
        }

        void Health(Fighter p, Rect r, Color glow, float was, string name)
        {
            float hp = Mathf.Clamp01(p.Hp / Rules.Health), most = p.Max / Rules.Health;
            DressType.Write(new Rect(r.x, r.y - 38f, r.width, 34f), name, 29, ink, TextAnchor.MiddleLeft);
            // How often they can still get up
            for (int i = 0; i < Rules.Falls; i++)
            {
                var box = new Rect(r.xMax - 22f - i * 30f, r.y - 30f, 22f, 16f);
                UI.Fill(box, i < Rules.Falls - p.Falls ? glow : slab);
                if (i >= Rules.Falls - p.Falls) Frame(box, edge, 1f);
            }
            UI.Fill(new Rect(r.x, r.y, r.width * most, r.height), slab);
            Frame(new Rect(r.x, r.y, r.width * most, r.height), edge, 1f);
            UI.Fill(new Rect(r.x, r.y, r.width * was, r.height), UI.Alpha(ink, 0.75f));
            UI.Fill(new Rect(r.x, r.y, r.width * hp, r.height), glow);
        }

        /// <summary>It grows from the middle, and breaks when it is full.</summary>
        void Structure(Fighter p, Rect r)
        {
            float full = p.Act == Act.Broken ? 1f : Mathf.Clamp01(p.Strain / Rules.Strain);
            bool hot = full > 0.68f;
            UI.Fill(new Rect(r.x, r.y + r.height * 0.3f, r.width, r.height * 0.4f), slab);
            Color c = hot ? alarm : ink;
            if (p.Act == Act.Broken) c.a = 0.55f + 0.45f * Mathf.Sin(clock * 20f);
            UI.Fill(new Rect(r.center.x - r.width * full / 2f, r.y, r.width * full, r.height), c);
        }

        /// <summary>What to press, next to where it goes.</summary>
        static void Pins(Game g, Fighter p, Fighter foe, DressView view, float w)
        {
            var bones = view.Men[1 - view.Me].Bones;
            void Pin(Vector3 at, string key, string what)
            {
                var v = view.Camera.WorldToViewportPoint(at + view.Camera.transform.right * 0.3f);
                if (v.z <= 0f) return;
                float x = Mathf.Clamp(v.x * w, 20f, w - 260f), y = Mathf.Clamp((1f - v.y) * 1080f, 250f, 900f);
                float wide = Key(new Vector2(x, y - 20f), key, 27);
                DressType.Write(new Rect(x + wide + 12f, y - 22f, 260f, 44f), what, 32, ink, TextAnchor.MiddleLeft);
            }
            if (g.FocusBy == p.I)
            {
                Pin(bones.Head + Vector3.up * 0.1f, Controls.Say("Click", "X"), "Eye strike");
                Pin(bones.At[DressLook.Che], Controls.Say("Right click", "Y"), "Rising palm");
            }
            else if (foe.Act == Act.Broken && g.Apart < Rules.TakeReach) Pin(bones.At[DressLook.Che], Controls.Say("X", "B"), "Take down");
        }

        /// <summary>At the bottom right: every move with its button. What is being done lights up.</summary>
        static void Moves(Game g, Fighter p, Fighter foe, Color glow, float w, float h)
        {
            const float wide = 146f, high = 84f, gap = 8f;
            float x = w - 48f - wide * 4f - gap * 3f, y = h - 48f - high * 2f - gap;
            void Cell(int i, string name, string key, bool on, bool can = true, bool now = false)
            {
                var r = new Rect(x + (i < 4 ? i : i - 3) * (wide + gap), y + (i < 4 ? 0f : high + gap), wide, high);
                UI.Fill(r, now ? ink : on ? Color.Lerp(dark, glow, 0.5f) : slab);
                Frame(r, on || now ? glow : edge, 1.5f);
                DressType.Write(new Rect(r.x, r.y + 7f, r.width, 30f), name, 25, now ? dark : UI.Alpha(ink, can ? 1f : 0.45f), TextAnchor.MiddleCenter, false, 0f);
                int size = 22;
                while (size > 15 && DressType.Wide(key, size) > wide - 26f) size--;
                float k = Mathf.Max(34f, DressType.Wide(key, size) + 16f);
                var at = new Rect(r.center.x - k / 2f, r.y + 42f, k, 32f);
                UI.Fill(at, now ? dark : UI.Alpha(ink, can ? 0.92f : 0.35f));
                DressType.Write(at, key, size, now ? ink : dark, TextAnchor.MiddleCenter, false, 0f);
            }
            bool hits = p.Act == Act.Attack, heavy = hits && p.Blow.Heavy;
            Cell(0, "Light", Controls.Say("Click", "X"), hits && !heavy);
            Cell(1, "Heavy", Controls.Say("Right click", "Y"), heavy || p.Act == Act.Charge);
            Cell(2, "Parry, guard", Controls.Say("Space", "LB"), p.Act == Act.Guard || p.Act == Act.Parry);
            Cell(3, "Avoid", Controls.Say("Space + S A D W", "LB + stick"), p.Act == Act.Avoid);
            Cell(4, "Dash, run", Controls.Say("Shift", "RT"), p.Act == Act.Dodge || p.Run > 0.1f);
            Cell(5, "Focus", Controls.Say("F", "LT"), g.FocusBy == p.I, p.Focus >= 1f);
            Cell(6, "Take down", Controls.Say("X", "B"), p.Act == Act.Take, foe.Act == Act.Broken, foe.Act == Act.Broken);
        }
    }
}
