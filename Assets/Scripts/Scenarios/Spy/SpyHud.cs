using Spy.Sim;
using UnityEngine;
using static Spy.SpyLook;

namespace Spy
{
    /// <summary>
    /// What is printed over it: the list they share along the bottom of the whole screen, and in each player's own part of it their
    /// magnifying glass, the blot after a wrong pick, and the ring that helps.
    /// </summary>
    public sealed class SpyHud
    {
        public const float High = 172f; // the list. Lens.Bottom keeps the glass off it
        const float Side = 236f, SideOnline = 404f, Gap = 8f;

        struct Blot { public Vector2 At; public float Turn, Age; }

        readonly Blot[] blots = { new Blot { Age = 99f }, new Blot { Age = 99f } };
        readonly float[] tapped = { 99f, 99f }, stamped = new float[Rules.List];
        float clock, opened, sudden;

        public void Reset() { for (int i = 0; i < stamped.Length; i++) stamped[i] = 99f; blots[0].Age = blots[1].Age = tapped[0] = tapped[1] = 99f; opened = sudden = 0f; }

        public void Tick(Hunt hunt, bool open, float dt)
        {
            clock += dt;
            if (open) opened += dt;
            sudden = hunt.Sudden ? sudden + dt : 0f;
            for (int i = 0; i < stamped.Length; i++) stamped[i] += dt;
            for (int p = 0; p < 2; p++) { blots[p].Age += dt; tapped[p] += dt; }
        }

        public void Tapped(int player) => tapped[player] = 0f;
        public void Found(int entry) => stamped[entry] = 0f;
        public void Wrong(int player, Vector2 at) => blots[player] = new Blot { At = at, Turn = at.x * 700f + clock * 90f, Age = 0f };

        /// <summary>The cards are turned over one by one. Whether this one has been.</summary>
        float Shown(int entry) => Mathf.Clamp01((opened - 0.15f - entry * 0.09f) / 0.32f);
        public int Turned { get { int n = 0; for (int i = 0; i < Rules.List; i++) if (Shown(i) >= 0.5f) n++; return n; } }

        static string Key(int player, string first, string second, string pad) => "[" + (Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second)) + "]";

        // ---------------------------------------------------------------- all of it

        public void Draw(Hunt hunt, Lens[] lenses, bool open)
        {
            float w = UI.W, h = UI.H;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, h);
                GUI.BeginGroup(new Rect(r.x, 0f, r.width, h - High)); // so that nothing of one player's reaches into the other's half
                if (open) Own(hunt, lenses[p], p, r.width, h, r.x);
                GUI.EndGroup();
            }
            if (shared) { UI.Fill(new Rect(w / 2f - 7f, 0f, 14f, h), Card); UI.Fill(new Rect(w / 2f - 3f, 0f, 6f, h), Ink); }
            Strip(hunt, w, h);
        }

        static Vector2 On(Vector2 at, float w, float h) => new Vector2((at.x + 1f) * 0.5f * w, (1f - at.y) * 0.5f * h);

        /// <summary>One player's part of the screen, w wide.</summary>
        void Own(Hunt hunt, Lens lens, int p, float w, float h, float left)
        {
            // Somewhere in there
            if (hunt.Hinted >= 0)
            {
                hunt.Ring(out var at, out float wide);
                Vector2 mid = On(lens.Spot(at), w, h);
                float r = lens.Seen(wide) * h * 0.5f * (1f + 0.02f * Mathf.Sin(clock * 5f)), flat = Mathf.Max(0.5f, Mathf.Sin(lens.Pitch * Mathf.Deg2Rad));
                float on = Mathf.Clamp01((hunt.Quiet - Rules.Quiet) * 2f);
                void Ring(float more, Color c) => Put(new Rect(mid.x - r * more, mid.y - r * more * flat, r * more * 2f, r * more * flat * 2f), Mark.Dashes, UI.Alpha(c, on));
                float fill = r * 1.25f; // the dot doesn't fill its picture
                Put(new Rect(mid.x - fill, mid.y - fill * flat, fill * 2f, fill * flat * 2f), Mark.Dot, UI.Alpha(Yellow, 0.30f * on));
                Ring(1.03f, Card); Ring(0.97f, Card); Ring(1.012f, Ink); Ring(0.988f, Ink);
            }

            // What has just been found, and by whom
            for (int i = 0; i < stamped.Length; i++)
            {
                if (stamped[i] > 1.7f || hunt.Owner[i] < 0) continue;
                float k = Mathf.Clamp01(stamped[i] / 0.2f), size = 30f;
                Vector2 at = On(lens.Spot(hunt.At(hunt.List[i]) + Vector3.up * hunt.Shape(hunt.List[i]).Height), w, h);
                string name = hunt.Name(i);
                float wide = UI.Measure(name, (int)size, true) + 40f;
                at.x = Mathf.Clamp(at.x, wide / 2f + 10f, w - wide / 2f - 10f); at.y = Mathf.Clamp(at.y - 60f - 26f * k, 190f, h - High - 40f);
                float fade = Mathf.Clamp01((1.7f - stamped[i]) * 4f) * k;
                var r = new Rect(at.x - wide / 2f, at.y - 24f, wide, 48f);
                UI.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), UI.Alpha(Card, fade));
                UI.Fill(r, UI.Alpha(Players[hunt.Owner[i]], fade));
                UI.Text(r, name, (int)size, UI.Alpha(Color.white, fade), TextAnchor.MiddleCenter, true, 0);
            }

            var b = blots[p];
            if (b.Age < Rules.Wait) Put(On(b.At, w, h), 105f * Mathf.Min(1f, 0.6f + b.Age * 7f), Mark.Blot, UI.Alpha(Ink, 0.92f * Mathf.Clamp01((Rules.Wait - b.Age) * 3f)), b.Turn, left);

            // The glass
            Vector2 glass = On(lens.Ring, w, h);
            float big = 44f * (1f + 0.22f * (lens.Zoom - 1f) / (Rules.Near - 1f)) * (1f - 0.18f * Mathf.Clamp01(1f - tapped[p] * 6f));
            float wait = hunt.Wait[p] / Rules.Wait;
            Put(glass, big, Mark.Behind, Card);
            Put(glass, big, Mark.Glass, wait > 0f ? Color.Lerp(Players[p], Ink, 0.75f) : Players[p]);
            if (wait > 0f) Put(glass, big * 0.62f * wait, Mark.Dot, UI.Alpha(Card, 0.9f));
            else UI.Circle(glass, 2.6f, Ink);

            // How, for those who skipped the briefing
            float tip = Mathf.Clamp01((11f - opened) * 2f) * Mathf.Clamp01((opened - 1.2f) * 3f);
            if (tip > 0f && !NetSession.Watching && !(Bot.Active && p == 1))
            {
                string s = Key(p, "A] [D", "Left] [Right", "Left stick") + " turn   " + Key(p, "Right click", "O", "LT") + " look closely   " + Key(p, "Click", "Enter", "RT") + " pick";
                float wide = Mathf.Min(w - 20f, UI.Measure(s, 24, true) + 44f);
                var r = new Rect((w - wide) / 2f, h - High - 62f, wide, 44f);
                UI.Fill(r, UI.Alpha(Ink, 0.88f * tip));
                UI.Text(r, s, 24, UI.Alpha(Card, tip), TextAnchor.MiddleCenter, true, 0);
            }
            if (sudden > 0f) Banner("NEXT FIND WINS", w, 236f, Mathf.Clamp01(sudden * 4f));
            else if (opened > 0f && opened < 2f) Banner("FIRST TO " + Rules.ToWin, w, 236f, Mathf.Clamp01(opened * 6f) * Mathf.Clamp01((2f - opened) * 4f));
        }

        /// <summary>Big letters on a white edge, their colour not quite where it should be.</summary>
        static void Banner(string text, float w, float y, float alpha)
        {
            var r = new Rect(0f, y - 50f, w, 100f);
            for (int i = 0; i < 8; i++) UI.Title(new Rect(r.x + 7f * Mathf.Sin(i * Mathf.PI / 4f), r.y + 7f * Mathf.Cos(i * Mathf.PI / 4f), r.width, r.height), text, 58, UI.Alpha(Card, alpha));
            UI.Title(new Rect(r.x - 4f, r.y + 3f, r.width, r.height), text, 58, UI.Alpha(Pink, alpha));
            UI.Title(new Rect(r.x + 3f, r.y - 2f, r.width, r.height), text, 58, UI.Alpha(Ink, alpha));
        }

        // ---------------------------------------------------------------- the list

        void Strip(Hunt hunt, float w, float h)
        {
            float top = h - High, side = NetSession.Mode != NetSession.Role.Offline ? SideOnline : Side, right = Side;
            UI.Fill(new Rect(0f, top, w, High), Paper);
            UI.Fill(new Rect(0f, top + 7f, w, 3f), Pink);
            UI.Fill(new Rect(0f, top, w, 6f), Ink);
            End(hunt, 0, new Rect(0f, top, side, High));
            End(hunt, 1, new Rect(w - right, top, right, High));

            float room = (w - side - right - 20f) / Rules.List, wide = Mathf.Min(152f, room - Gap);
            float x = side + (w - side - right - (wide + Gap) * Rules.List + Gap) / 2f;
            for (int i = 0; i < Rules.List; i++) One(hunt, i, new Rect(x + i * (wide + Gap), top + 17f, wide, High - 25f));
        }

        /// <summary>Who they are and how many they have. At the very bottom on the left it says ONLINE, so nothing goes there.</summary>
        static void End(Hunt hunt, int p, Rect r)
        {
            UI.Fill(r, Ink);
            UI.Fill(new Rect(p == 0 ? r.xMax : r.x - 6f, r.y, 6f, r.height), Players[p]);
            var bright = Color.Lerp(Players[p], Color.white, 0.45f);
            int n = hunt.Count(p);
            UI.Title(new Rect(r.x, r.y + 16f, r.width, 44f), Make.PlayerName(p).ToUpperInvariant(), 27, bright);
            for (int i = 0; i < Rules.ToWin; i++)
            {
                var at = new Vector2(r.center.x + (i - (Rules.ToWin - 1) / 2f) * 40f, r.y + 88f);
                if (i < n) Put(at, 22f, Mark.Dot, Players[p]);
                Put(at, 22f, Mark.Hole, i < n ? Card : bright);
            }
        }

        void One(Hunt hunt, int i, Rect r)
        {
            float turn = Shown(i), flat = Mathf.Abs(Mathf.Cos(turn * Mathf.PI));
            bool front = turn >= 0.5f;
            int owner = hunt.Owner[i];
            var was = GUI.matrix;
            float lean = hunt.Hinted == i ? 4f * Mathf.Sin(clock * 14f) * Mathf.Clamp01(Mathf.Sin(clock * 2.6f) * 3f) : 0f, up = owner >= 0 ? 1f + 0.10f * Mathf.Clamp01(1f - stamped[i] * 4f) : 1f;
            Vector2 mid = r.center;
            GUI.matrix = was * Matrix4x4.TRS(mid, Quaternion.Euler(0f, 0f, lean), new Vector3(Mathf.Max(0.02f, flat) * up, up, 1f)) * Matrix4x4.Translate(-mid);
            Put(new Rect(r.x - 1f, r.y + 4f, r.width, r.height), Mark.Card, UI.Alpha(front ? hunt.Hinted == i ? Yellow : Blue : Pink, 0.8f)); // a shadow in another ink
            Put(r, Mark.Card, front ? owner >= 0 ? Color.Lerp(Card, Players[owner], 0.22f) : Card : Yellow);
            Put(r, Mark.Frame, Ink);
            if (!front) UI.Title(r, "?", 64, Ink);
            else
            {
                float pic = Mathf.Min(r.width - 14f, r.height - 42f);
                Icon(new Rect(mid.x - pic / 2f, r.y + 8f, pic, pic), hunt.All[hunt.List[i]].What, owner >= 0 ? 0.55f : 1f);
                string name = hunt.Name(i);
                int size = 20;
                while (size > 12 && UI.Measure(name, size, true) > r.width - 14f) size--;
                UI.Text(new Rect(r.x, r.yMax - 37f, r.width, 28f), name, size, UI.Alpha(Ink, owner >= 0 ? 0.6f : 1f), TextAnchor.MiddleCenter, true, 0);
                if (owner >= 0)
                {
                    float k = Mathf.Clamp01(stamped[i] / 0.14f);
                    Put(new Vector2(mid.x, r.y + 8f + pic / 2f), pic * 0.56f * Mathf.Lerp(2.2f, 1f, k * k), Mark.Stamp, UI.Alpha(Players[owner], k), -12f + i * 5 % 9 - 4f, 0f);
                }
            }
            GUI.matrix = was;
        }
    }
}
