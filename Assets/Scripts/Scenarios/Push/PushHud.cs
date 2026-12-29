using Push.Sim;
using UnityEngine;

namespace Push
{
    /// <summary>
    /// What is written over it. Along the top, where the statue is between the two edges. In each player's own part of the screen:
    /// how many coins they have, what they can do and when, what to do against what is coming, and what has just happened.
    /// </summary>
    public sealed class PushHud
    {
        static readonly Color Back = new Color(0.07f, 0.03f, 0.13f, 0.80f), Edge = new Color(1f, 0.85f, 0.45f, 0.9f);
        static readonly string[] Names = { "SHOOT", "RAM", "GATE", "MAGNET", "TILT", "BIG COIN" };
        readonly Texture2D icons;

        readonly float[] ready = new float[2 * Many]; // since each could be used again
        readonly float[] bump = new float[2];
        readonly int[] had = new int[2];
        float clock, seen;

        public PushHud() { icons = PushLook.Picture("Icons"); }

        public void Reset() { for (int k = 0; k < ready.Length; k++) ready[k] = 9f; for (int p = 0; p < 2; p++) { bump[p] = 0f; had[p] = Rules.InTray; } clock = seen = 0f; }

        public void Tick(Scene s, bool open, float dt)
        {
            clock += dt;
            if (open) seen += dt;
            for (int p = 0; p < 2; p++)
            {
                bump[p] = Mathf.MoveTowards(bump[p], 0f, dt * 5f);
                if (s.Sides[p].Tray > had[p]) bump[p] = 1f;
                had[p] = (int)s.Sides[p].Tray;
                for (int k = 1; k < Many; k++) { ref float r = ref ready[p * Many + k]; r = s.Sides[p][(Act)k] >= 1f ? r + dt : 0f; }
            }
        }

        // ---------------------------------------------------------------- small helpers

        /// <summary>One of the seven icons. part: only so much of it, from the bottom.</summary>
        void Icon(int k, Rect r, Color c, float part = 1f)
        {
            if (icons == null || part <= 0f) return;
            var was = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * part, r.width, r.height * part), icons, new Rect(k / 7f, 0f, 1f / 7f, part));
            GUI.color = was;
        }

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second);

        static string KeyOf(int p, Act a)
        {
            switch (a)
            {
                case Act.Shoot: return Key(p, "Click", "Enter", "RT");
                case Act.Ram: return Key(p, "Space", "R Shift", "A");
                case Act.Gate: return Key(p, "R click", "O", "LT");
                case Act.Magnet: return Key(p, "E", "U", "RB");
                case Act.Tilt: return Key(p, "Q", "H", "LB");
                default: return Key(p, "R", "P", "X");
            }
        }

        /// <summary>Slams in, stays, and is gone.</summary>
        static void Shout(Rect r, float y, string s, Color c, int size, float since, float lasts)
        {
            if (since >= lasts) return;
            float a = Mathf.Clamp01((lasts - since) * 4f), big = 1f + 0.7f * Mathf.Exp(-since * 16f);
            UI.Text(new Rect(r.x, y, r.width, size * 1.5f), s, Mathf.RoundToInt(size * big), UI.Alpha(Color.Lerp(c, Color.white, 0.25f + 0.7f * Mathf.Exp(-since * 7f)), a), TextAnchor.MiddleCenter, true, 4);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Scene s, PushView view, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                Own(s, view, p, new Rect(0f, 0f, r.width, r.height), open);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
            Tug(s, w);
            var all = new Rect(0f, 0f, w, UI.H);
            Shout(all, 214f, "SLIPPERY TABLE!", PushLook.Gold, 70, view.SinceRush, 2.6f);
            if (view.SinceRush < 2.6f) Shout(all, 306f, "Everything slides further and recharges faster", Color.white, 27, view.SinceRush, 2.6f);
        }

        /// <summary>Where the statue is. The end it gets to is where it falls, and that player has lost.</summary>
        void Tug(Scene s, float w)
        {
            const float half = 250f, y = 172f, high = 22f;
            float at = Mathf.Clamp(s.Statue.z / Rules.HalfLong, -1f, 1f), mid = w / 2f;
            UI.Panel(new Rect(mid - half - 10f, y - high / 2f - 7f, half * 2f + 20f, high + 14f), Back);
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f, danger = Mathf.Clamp01(side * at * 1.5f - 0.5f);
                var c = PushLook.Of(p);
                var r = new Rect(p == 0 ? mid - half : mid, y - high / 2f, half, high);
                UI.Fill(r, Color.Lerp(c * 0.55f, Color.white, danger * UI.Pulse(14f) * 0.7f) + new Color(0f, 0f, 0f, 1f));
                // The part by the edge
                UI.Fill(new Rect(p == 0 ? r.x : r.xMax - 34f, r.y, 34f, high), Color.Lerp(c, Color.white, danger * UI.Pulse(14f)));
            }
            UI.Fill(new Rect(mid - 2f, y - high / 2f - 5f, 4f, high + 10f), Color.white);
            var spot = new Vector2(mid + at * (half - 6f), y - 4f);
            float size = 32f + 5f * Mathf.Clamp01(Mathf.Abs(at) * 2f - 1f) * UI.Pulse(14f);
            UI.Glow(spot, size * 1.7f, UI.Alpha(PushLook.Gold, 0.55f));
            Icon(6, new Rect(spot.x - size, spot.y - size, size * 2f, size * 2f), Color.white);
        }

        void Own(Scene s, PushView view, int p, Rect r, bool open)
        {
            var me = s.Sides[p]; var you = s.Sides[1 - p];
            var c = PushLook.Of(p);
            float danger = s.Danger(p);
            if (!s.Over && danger > 0.45f) UI.Vignette(r, UI.Alpha(UI.Danger, Mathf.Clamp01((danger - 0.45f) * 1.4f) * (0.35f + 0.35f * UI.Pulse(9f))));
            if (!open || s.Over) return;
            var answer = Answer(s, p);
            Tools(s, view, p, r, answer);
            Tray(me, view, p, r);

            float y = 236f;
            int big = r.width < 1200f ? 50 : 62;
            float blocked = view.SinceBlocked[p], smashed = view.SinceSmashed[p], clang = view.SinceClang[p], first = Mathf.Min(blocked, Mathf.Min(smashed, clang));
            if (view.SinceRush > 2.4f)
            {
                if (first == blocked) Shout(r, y, "BLOCKED!", c, big, blocked, 1.2f);
                else if (first == smashed) Shout(r, y, "GATE SMASHED!", c, big, smashed, 1.3f);
                else Shout(r, y, "CLANG!", PushLook.Gold, big, clang, 0.9f);
                if (first > 1f && view.SinceEdge < 1.6f && danger > 0.5f) Shout(r, y, "PUSH IT BACK!", UI.Danger, big, view.SinceEdge, 1.6f);
            }
            if (answer != Act.Shoot)
            {
                string what = answer == Act.Gate ? "Ram! Raise the gate" : you.Tilt >= 0f ? "They tilt! Hold on with the magnet" : "Big coin! Pull it over with the magnet";
                float wide = UI.Measure(what, 28, true) + 150f;
                var box = new Rect(r.center.x - wide / 2f, r.yMax - 268f, wide, 52f);
                UI.Panel(box, Color.Lerp(Back, UI.Alpha(UI.Danger, 0.9f), UI.Pulse(16f)));
                UI.Text(new Rect(box.x + 14f, box.y, wide - 130f, box.height), what, 28, Color.white, TextAnchor.MiddleCenter, true, 2);
                Cap(new Rect(box.xMax - 112f, box.y + 8f, 100f, 36f), KeyOf(p, answer), PushLook.Gold);
            }
            else Help(view, p, r);
        }

        /// <summary>What there is against what they are doing right now, if it is ready. Shoot: nothing.</summary>
        static Act Answer(Scene s, int p)
        {
            var me = s.Sides[p]; var you = s.Sides[1 - p];
            float way = Game.Way(p);
            if (you.Out > 0f && you.Out < Rules.Gap + 4.5f && me.Gate >= 1f && s.Danger(p) > -0.45f) return Act.Gate;
            if (me.Pull < 1f) return Act.Shoot;
            if (you.Tilt >= 0f && you.Tilt < 0.8f) return Act.Magnet;
            for (int i = 1; i < s.Count; i++) if (s.What[i] == Scene.Is.Big && s.Speed[i] > 4f && Mathf.Abs((s.Turn[i] * Vector3.up).y) < 0.6f && way * s.At[i].z < 5f && way * s.At[i].z > -7f && s.Sides[1 - p].Big < 0.25f) return Act.Magnet;
            return Act.Shoot;
        }

        static void Cap(Rect r, string key, Color c)
        {
            UI.Panel(r, c, true);
            UI.Text(r, key, 22, PushLook.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        const float Size = 88f;
        const int Many = (int)Act.Count;

        /// <summary>
        /// Where a tool's box goes, the tray being number 0: in a row along the bottom of half a screen. On a whole one that would
        /// cover your own chute, but there is room for a column at the side.
        /// </summary>
        static Rect Place(int k, Rect r, out Rect cap, out Rect name)
        {
            const float gap = 12f;
            if (r.width > 1300f)
            {
                var box = new Rect(r.xMax - 40f - Size - (k == 0 ? 34f : 0f), 330f + k * (Size + 22f), Size + (k == 0 ? 34f : 0f), Size);
                float x = r.xMax - 40f - Size - 34f - 100f;
                if (k > 0) x += 34f;
                cap = new Rect(x, box.y + 16f, 88f, 30f); name = new Rect(x - 30f, box.y + 50f, 148f, 24f);
                return box;
            }
            float left = r.center.x - (Many * Size + (Many - 1) * gap + 42f) / 2f, y = r.yMax - 176f;
            var at = k == 0 ? new Rect(left, y, Size + 34f, Size) : new Rect(left + 42f + k * (Size + gap), y, Size, Size);
            cap = new Rect(at.center.x - 41f, y + Size + 8f, 82f, 28f); name = new Rect(at.center.x - 60f, y + Size + 38f, 120f, 24f);
            return at;
        }

        void Tools(Scene s, PushView view, int p, Rect r, Act answer)
        {
            var c = PushLook.Of(p);
            for (int k = 1; k < Many; k++)
            {
                var a = (Act)k;
                float full = s.Sides[p][a], since = ready[p * Many + k];
                bool poor = a == Act.Big && s.Sides[p].Tray < Rules.BigCost, on = full >= 1f && !poor, now = answer == a;
                float no = view.Refused[p] == k && view.SinceNotYet[p] < 0.35f ? Mathf.Sin(clock * 80f) * 6f * (1f - view.SinceNotYet[p] / 0.35f) : 0f;
                float pop = on ? 1f + 0.22f * Mathf.Exp(-since * 9f) + (now ? 0.10f * UI.Pulse(16f) : 0f) : 1f, half = Size / 2f * pop;
                var place = Place(k, r, out var cap, out var name);
                var mid = new Vector2(place.center.x + no, place.center.y);
                var box = new Rect(mid.x - half, mid.y - half, half * 2f, half * 2f);
                if (on) UI.Glow(mid, Size * (now ? 1.25f : 0.95f), UI.Alpha(now ? PushLook.Gold : c, 0.45f + (now ? 0.4f : 0.5f * Mathf.Exp(-since * 4f))));
                UI.Panel(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), on ? now ? PushLook.Gold : Edge : new Color(1f, 1f, 1f, 0.14f));
                UI.Panel(box, on ? Color.Lerp(Back, c, 0.35f) + new Color(0f, 0f, 0f, 0.2f) : Back);
                var pic = new Rect(box.x + 9f, box.y + 9f, box.width - 18f, box.height - 18f);
                Icon(k, pic, on ? Color.white : new Color(0.6f, 0.6f, 0.7f, 0.35f));
                if (!on && !poor) Icon(k, pic, new Color(0.85f, 0.85f, 0.95f, 0.85f), full);
                if (full < 1f) UI.Text(box, Mathf.CeilToInt((1f - full) * Rules.Charge[k] / (s.Rushed ? Rules.RushCharge : 1f)).ToString(), 34, Color.white, TextAnchor.MiddleCenter, true, 3);
                else if (poor) UI.Text(new Rect(box.x, box.yMax - 32f, box.width, 28f), Rules.BigCost + " coins", 18, Color.white, TextAnchor.MiddleCenter, true, 2);
                Cap(cap, KeyOf(p, a), on ? now ? PushLook.Gold : Color.white : new Color(0.62f, 0.6f, 0.7f, 0.8f));
                UI.Text(name, Names[k], 17, on ? Color.white : new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, true, 2);
            }
        }

        void Tray(Scene.Side me, PushView view, int p, Rect r)
        {
            bool empty = me.Tray < 1f, low = me.Tray < 8f;
            var box = Place(0, r, out var cap, out var name);
            UI.Panel(box, low ? Color.Lerp(Back, UI.Alpha(UI.Danger, 0.85f), empty ? UI.Pulse(14f) : 0.4f) : Back);
            float pop = 1f + 0.16f * bump[p];
            Icon(0, new Rect(box.x + 4f, box.y + 14f, 60f, 60f), Color.white);
            UI.Text(new Rect(box.x + 56f, box.y, 66f, box.height), ((int)me.Tray).ToString(), Mathf.RoundToInt(38f * pop), low ? Color.white : PushLook.Gold, TextAnchor.MiddleCenter, true, 3);
            Cap(cap, KeyOf(p, Act.Shoot), Color.white);
            UI.Text(name, Names[0], 17, Color.white, TextAnchor.MiddleCenter, true, 2);
            if (view.Haul[p] > 0 && view.SinceCaught[p] < 1.1f)
                UI.Text(new Rect(box.x - 40f, box.y - 46f - 14f * view.SinceCaught[p], box.width + 80f, 40f), "+" + view.Haul[p], 32 + Mathf.Min(14, view.Haul[p]), UI.Alpha(PushLook.Gold, Mathf.Clamp01((1.1f - view.SinceCaught[p]) * 3f)), TextAnchor.MiddleCenter, true, 3);
            if (view.SinceEmpty[p] < 0.9f) UI.Text(new Rect(r.x, r.yMax - 262f, r.width, 40f), "No coins left: knock some off your own edge, or wait", 25, Color.white, TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>What to do, until they have done it once.</summary>
        void Help(PushView view, int p, Rect r)
        {
            if (NetSession.Watching || p == 1 && Bot.Active || seen > 50f || view.SinceEmpty[p] < 0.9f) return;
            int used = view.Used[p];
            string says = (used & 1) == 0 ? "Hold " + KeyOf(p, Act.Shoot) + " to shoot coins, " + Key(p, "mouse or A / D", "arrows", "stick") + " to aim"
                        : (used & 2) == 0 ? KeyOf(p, Act.Ram) + ": ram the pile forwards"
                        : (used & 16) == 0 && ready[p * Many + (int)Act.Tilt] > 0f ? KeyOf(p, Act.Tilt) + ": tilt the table, then ram"
                        : null;
            if (says == null) return;
            float wide = UI.Measure(says, 25, true) + 44f;
            var box = new Rect(r.center.x - wide / 2f, r.yMax - 262f, wide, 44f);
            UI.Panel(box, Back);
            UI.Text(box, says, 25, Color.white, TextAnchor.MiddleCenter, true, 0);
        }
    }
}
