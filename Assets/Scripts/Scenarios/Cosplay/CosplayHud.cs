using Cosplay.Sim;
using UnityEngine;
using static Cosplay.CosplayLook;

namespace Cosplay
{
    /// <summary>What is held up in front of the hall: the pass with the list on the left, the phone on the right, and the loudspeakers' words.</summary>
    public sealed class CosplayHud
    {
        /// <summary>The phone's picture, on a screen 1080 high.</summary>
        public const float PictureHigh = 740f;
        const float PictureWide = PictureHigh * Rules.PhoneWide, Lean = -4f;
        const float Row = 84f, PassWide = 326f;

        static readonly Color Yellow = Focus, White = Color.white;

        readonly float[] marked = new float[Rules.List];
        float clock, opened, sudden, called, snapped = 99f, zoomed = 99f, zoom;
        Photo last;
        string name = "";
        int calling = -1;

        public void Reset()
        {
            for (int i = 0; i < marked.Length; i++) marked[i] = 99f;
            opened = sudden = called = 0f; snapped = 99f; calling = -1;
        }

        public void Tick(Shoot shoot, Gaze gaze, bool open, float dt)
        {
            clock += dt; snapped += dt; zoomed += dt;
            if (open) opened += dt;
            sudden = shoot.Sudden ? sudden + dt : 0f;
            for (int i = 0; i < marked.Length; i++) marked[i] += dt;
            called = shoot.Called == calling ? called + dt : 0f;
            calling = shoot.Called;
            if (Mathf.Abs(gaze.Zoom - zoom) > 0.02f) zoomed = 0f;
            zoom = gaze.Zoom;
        }

        /// <summary>The nth on the list was photographed.</summary>
        public void Found(int entry) => marked[entry] = 0f;
        /// <summary>A photo was taken here, and of whom.</summary>
        public void Snapped(Photo what, string who) { last = what; name = who; snapped = 0f; }

        // ---------------------------------------------------------------- all of it

        /// <summary>me: whose phone this is. fits: somebody is in the middle of it, big enough. hold: how much of the wait is left, 0 to 1.</summary>
        public void Draw(Shoot shoot, Gaze gaze, Texture picture, int me, bool open, bool fits, float hold)
        {
            float w = UI.W, h = UI.H;
            if (open) Middle(gaze, w, h, fits);
            Pass(shoot, me);
            float up = Mathf.Clamp01(opened / 0.45f);
            up = 1f - (1f - up) * (1f - up);
            Phone(gaze, picture, w, h + (1f - up) * 900f, fits, hold);
            if (calling >= 0) Words(shoot, w);
            if (open) Keys(w, h);
            if (sudden > 0f) Banner("NEXT PHOTO WINS", w, h, Mathf.Clamp01(sudden * 4f) * (sudden < 3f ? 1f : Mathf.Clamp01((4f - sudden))));
            else if (opened > 0f && opened < 2.2f) Banner("FIRST TO " + Rules.ToWin, w, h, Mathf.Clamp01(opened * 6f) * Mathf.Clamp01((2.2f - opened) * 4f));
        }

        static void Banner(string text, float w, float h, float alpha)
        {
            if (alpha <= 0f) return;
            float wide = UI.MeasureNote(text, 54) + 90f;
            var r = new Rect((w - wide) / 2f, h * 0.30f, wide, 96f);
            Box(r, 48f, UI.Alpha(Glass, Glass.a * alpha));
            UI.Note(r, text, 54, UI.Alpha(White, alpha), TextAnchor.MiddleCenter);
        }

        // ---------------------------------------------------------------- where the phone points

        void Middle(Gaze gaze, float w, float h, bool fits)
        {
            float high = Mathf.Tan(gaze.Tall * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Rules.Tall * 0.5f * Mathf.Deg2Rad) * h, wide = high * Rules.PhoneWide;
            Corners(new Rect((w - wide) / 2f, (h - high) / 2f, wide, high), Mathf.Clamp(high * 0.22f, 14f, 40f), fits ? Yellow : UI.Alpha(White, 0.85f), true);
        }

        /// <summary>The four corners of a frame.</summary>
        static void Corners(Rect r, float size, Color c, bool shade)
        {
            var was = GUI.matrix;
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = new Vector2(i % 2 == 0 ? r.x : r.xMax, i < 2 ? r.y : r.yMax);
                GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.identity, new Vector3(i % 2 == 0 ? 1f : -1f, i < 2 ? 1f : -1f, 1f));
                if (shade) Put(new Rect(1.5f, 1.5f, size, size), Bit.Corner, new Color(0f, 0f, 0f, 0.55f * c.a));
                Put(new Rect(0f, 0f, size, size), Bit.Corner, c);
            }
            GUI.matrix = was;
        }

        static void Turn(Vector2 round, float degrees) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(round, Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.Translate(-round);

        // ---------------------------------------------------------------- the list

        void Pass(Shoot shoot, int me)
        {
            var was = GUI.matrix;
            var r = new Rect(38f, 46f, PassWide, 104f + Row * Rules.List + 14f);
            Turn(new Vector2(r.center.x, 0f), -1.3f + 0.35f * Mathf.Sin(clock * 0.9f));
            UI.Fill(new Rect(r.center.x - 15f, -30f, 30f, 92f), new Color(0.74f, 0.13f, 0.17f));
            UI.Fill(new Rect(r.center.x - 15f, -30f, 6f, 92f), new Color(0f, 0f, 0f, 0.16f));
            Box(new Rect(r.x + 3f, r.y + 8f, r.width, r.height), 22f, new Color(0f, 0f, 0f, 0.35f));
            Box(r, 22f, Paper);
            Box(new Rect(r.center.x - 31f, r.y + 12f, 62f, 13f), 6.5f, Ink);
            UI.Fill(new Rect(r.center.x - 15f, r.y - 10f, 30f, 26f), new Color(0.74f, 0.13f, 0.17f));

            UI.Note(new Rect(r.x + 22f, r.y + 30f, 200f, 34f), "Shot list", 28, Ink);
            for (int p = 0; p < 2; p++)
            {
                // Mine on the left, in green
                int who = p == 0 ? me : 1 - me;
                float x = r.x + 22f + p * 146f;
                string s = Called(who, me);
                int size = 18;
                while (size > 11 && UI.MeasureNote(s, size) > 72f) size--;
                float wide = Mathf.Min(74f, UI.MeasureNote(s, size));
                UI.Note(new Rect(x, r.y + 64f, 76f, 26f), s, size, Soft);
                for (int i = 0; i < Rules.ToWin; i++) Box(new Rect(x + wide + 8f + i * 17f, r.y + 70f, 14f, 14f), 7f, i < shoot.Count(who) ? p == 0 ? Own : Rival : Line);
            }
            for (int i = 0; i < Rules.List; i++) One(shoot, i, me, new Rect(r.x + 10f, r.y + 100f + i * Row, r.width - 20f, Row));
            GUI.matrix = was;
        }

        static string Called(int player, int me) => player == me && !NetSession.Watching ? "You" : Make.PlayerName(player);

        void One(Shoot shoot, int i, int me, Rect r)
        {
            int owner = shoot.Owner[i];
            if (i > 0) UI.Fill(new Rect(r.x + 10f, r.y, r.width - 20f, 1.5f), Line);
            float news = Mathf.Clamp01(1f - (marked[i] - 0.6f) / 0.8f);
            if (owner >= 0 && news > 0f) Box(new Rect(r.x, r.y + 2f, r.width, r.height - 4f), 12f, UI.Alpha(Color.Lerp(owner == me ? Own : Rival, Paper, 0.62f), news));
            else if (calling == i) Box(new Rect(r.x, r.y + 2f, r.width, r.height - 4f), 12f, UI.Alpha(Yellow, 0.35f + 0.25f * Mathf.Sin(clock * 5f)));
            const float high = Row - 10f, wide = high * 0.625f;
            Icon(new Rect(r.x + 8f, r.y + 5f, wide, high), shoot.People[shoot.List[i]].Look, owner < 0 || owner == me ? 1f : 0.45f);

            float left = r.x + 16f + wide, room = r.xMax - left - 6f;
            string s = shoot.Name(i);
            int size = 23;
            while (size > 14 && UI.MeasureNote(s, size) > room) size--;
            UI.Note(new Rect(left, r.y + 13f, room + 10f, 32f), s, size, owner >= 0 && owner != me ? Soft : Ink);
            string how = owner < 0 ? calling == i ? "Just seen!" : "Still out there" : Called(owner, me) + " got it";
            float x = left;
            if (owner >= 0)
            {
                float k = Mathf.Clamp01(marked[i] / 0.16f), big = 20f * Mathf.Lerp(2.4f, 1f, k * k);
                Put(new Rect(left + 9f - big / 2f, r.y + 57f - big / 2f, big, big), owner == me ? Bit.Tick : Bit.Cross, UI.Alpha(owner == me ? Own : Rival, k));
                x += 24f;
            }
            size = 17;
            while (size > 11 && UI.MeasureNote(how, size) > r.xMax - x - 6f) size--;
            UI.Note(new Rect(x, r.y + 44f, 200f, 26f), how, size, owner < 0 ? Soft : owner == me ? Own : Rival);
        }

        // ---------------------------------------------------------------- the phone

        void Phone(Gaze gaze, Texture picture, float w, float h, bool fits, float hold)
        {
            var was = GUI.matrix;
            var r = new Rect(w - PictureWide - 62f, h - PictureHigh - 44f, PictureWide, PictureHigh);
            float kick = Mathf.Clamp01(1f - snapped / 0.18f);
            r.y += 10f * kick;
            Turn(r.center, Lean);
            Box(new Rect(r.x - 10f, r.y - 2f, r.width + 34f, r.height + 34f), 62f, new Color(0f, 0f, 0f, 0.32f));
            if (picture != null) UI.Image(r, picture, White);
            else UI.Fill(r, Color.black);

            // Frames whoever is in the middle
            float size = r.width * 0.62f;
            Corners(new Rect(r.center.x - size / 2f, r.center.y - size * 0.72f, size, size * 1.44f), 52f, fits ? Yellow : UI.Alpha(White, 0.75f), true);
            if (snapped < 0.35f) UI.Fill(r, UI.Alpha(White, 0.95f * (1f - snapped / 0.35f) * (1f - snapped / 0.35f)));

            Said(r);

            // How far it's zoomed in
            float y = r.yMax - 150f;
            string by = gaze.Zoom.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
            float grow = 1f + 0.12f * Mathf.Clamp01(1f - zoomed * 3f);
            var pill = new Rect(r.center.x - 40f * grow, y - 19f * grow, 80f * grow, 38f * grow);
            Box(pill, 19f * grow, Glass);
            UI.Note(pill, by, Mathf.RoundToInt(21f * grow), Yellow, TextAnchor.MiddleCenter);
            float along = Mathf.Log(gaze.Zoom / Rules.ZoomFrom) / Mathf.Log(Rules.ZoomTo / Rules.ZoomFrom);
            Box(new Rect(r.x + 60f, y + 27f, r.width - 120f, 4f), 2f, UI.Alpha(White, 0.35f));
            UI.Circle(new Vector2(r.x + 60f + (r.width - 120f) * along, y + 29f), 6f, Yellow);

            // The button, which fills up again while it has to wait
            float press = 1f - 0.12f * kick;
            var button = new Vector2(r.center.x, r.yMax - 68f);
            float ring = 42f * press;
            Put(new Rect(button.x - ring, button.y - ring, ring * 2f, ring * 2f), Bit.Shutter, hold > 0f ? UI.Alpha(White, 0.45f) : White);
            UI.Circle(button, 30f * press * (1f - hold), White);

            var frame = Picture("Phone");
            const float over = 1.08f; // the picture of the phone has some room round it: see see.html
            float fh = r.height * over, fw = fh * (frame != null ? frame.width / (float)frame.height : 0.56f);
            if (frame != null) UI.Image(new Rect(r.center.x - fw / 2f, r.center.y - fh / 2f, fw, fh), frame, White);
            GUI.matrix = was;
        }

        /// <summary>What it says about the last photo.</summary>
        void Said(Rect r)
        {
            float last_ = last == Photo.Found || last == Photo.Wrong ? 2f : 1.3f;
            float on = Mathf.Clamp01((last_ - snapped) * 4f) * Mathf.Clamp01(snapped * 12f);
            if (on <= 0f) return;
            string s = last == Photo.Found ? name + "!" : last == Photo.Wrong ? name.Length > 0 ? name : "Not on the list" : last == Photo.Small ? "Too far away, zoom in" : "Nobody there";
            Color back = last == Photo.Found ? Yellow : last == Photo.Wrong ? new Color(0.86f, 0.24f, 0.26f) : Glass, ink = last == Photo.Found ? Ink : White;
            int size = 25;
            while (size > 13 && UI.MeasureNote(s, size) > r.width - 90f) size--;
            float wide = UI.MeasureNote(s, size) + 40f;
            var p = new Rect(r.center.x - wide / 2f, r.y + 62f, wide, 46f);
            Box(p, 23f, UI.Alpha(back, back.a * on));
            UI.Note(p, s, size, UI.Alpha(ink, on), TextAnchor.MiddleCenter);
            if (last == Photo.Wrong && name.Length > 0)
            {
                var q = new Rect(r.center.x - 90f, p.yMax + 6f, 180f, 34f);
                Box(q, 17f, UI.Alpha(Glass, Glass.a * on));
                UI.Note(q, "Not on the list", 19, UI.Alpha(White, on), TextAnchor.MiddleCenter);
            }
        }

        // ---------------------------------------------------------------- the loudspeakers, and how to play

        void Words(Shoot shoot, float w)
        {
            string s = "The " + shoot.Name(calling) + " was just seen near " + shoot.Whereabouts(calling);
            int size = 25;
            while (size > 15 && UI.MeasureNote(s, size) > w * 0.42f) size--;
            float on = Mathf.Clamp01(called * 4f), wide = UI.MeasureNote(s, size) + 92f, drop = 1f - on;
            var r = new Rect((w - wide) / 2f, 158f - 30f * drop * drop, wide, 54f);
            Box(r, 27f, UI.Alpha(Glass, Glass.a * on));
            float beat = called < 3f ? 1f + 0.12f * Mathf.Sin(called * 16f) : 1f;
            Put(new Rect(r.x + 36f - 17f * beat, r.center.y - 17f * beat, 34f * beat, 34f * beat), Bit.Speaker, UI.Alpha(Yellow, on));
            UI.Note(new Rect(r.x + 64f, r.y, r.width - 70f, r.height), s, size, UI.Alpha(White, on));
        }

        static void Keys(float w, float h)
        {
            if (NetSession.Watching) return;
            float x = 40f, y = h - 104f;
            void One(string key, string what)
            {
                float wide = UI.MeasureNote(key, 21) + 26f;
                var r = new Rect(x, y, wide, 38f);
                Box(new Rect(r.x, r.y + 3f, r.width, r.height), 9f, new Color(0f, 0f, 0f, 0.5f));
                Box(r, 9f, White);
                UI.Note(r, key, 21, Ink, TextAnchor.MiddleCenter);
                float say = UI.MeasureNote(what, 22);
                UI.Note(new Rect(r.xMax + 11.5f, y + 1.5f, say + 20f, 38f), what, 22, new Color(0f, 0f, 0f, 0.8f));
                UI.Note(new Rect(r.xMax + 10f, y, say + 20f, 38f), what, 22, White);
                x = r.xMax + 10f + say + 26f;
            }
            One(Controls.Say("Mouse", "Right stick"), "Aim");
            One(Controls.Say("Wheel", "Left stick"), "Zoom");
            One(Controls.Say("Click", "RT"), "Take photo");
        }
    }
}
