using FloorIsLava.Sim;
using UnityEngine;

namespace FloorIsLava
{
    /// <summary>
    /// What is written over the race: how far each has come, room by room, along the bottom, and in each player's own part of
    /// the screen where the rival is and what they have to know right now.
    /// </summary>
    public sealed class LavaHud
    {
        static readonly Color Hot = new Color(1f, 0.45f, 0.1f), Safe = new Color(0.42f, 1f, 0.62f);
        /// <summary>The rooms, and how far along the course (in metres) each begins.</summary>
        static readonly (string name, int from, Color color)[] Rooms =
        {
            ("BEDROOM", 0, Make.Hex("#4a6fb0")), ("HALL", 1, Make.Hex("#c9ab6a")), ("STAIRS", 4, Make.Hex("#a5683c")), ("KITCHEN", 5, Make.Hex("#4a9a90")), ("LIVING ROOM", 8, Make.Hex("#3f7a54")),
        };

        readonly House plan;
        readonly float[] ouch = new float[2], hung = new float[2], had = new float[2]; // had: how long they've had a cushion
        readonly int[] hangs = new int[2], throws = new int[2];

        public LavaHud(House plan) => this.plan = plan;

        public void React(Moment m)
        {
            if (m.Kind == Happening.Burn) ouch[m.Who] = 1.3f;
            if (m.Kind == Happening.Grab) hangs[m.Who]++;
            if (m.Kind == Happening.Throw) throws[m.Who]++;
        }

        public void Tick(LavaState s, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                ouch[p] = Mathf.Max(0f, ouch[p] - dt);
                hung[p] = s.Kids[p].Doing == Doing.Hang ? hung[p] + dt : 0f;
                had[p] = s.Kids[p].Holds >= 0 ? had[p] + dt : 0f;
            }
        }

        public void Draw(LavaState s, LavaView view)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
                Own(s, view, p, r);
            }
            Way(s, w);
        }

        static float Along(LavaState s, int p) => s.Kids[p].Doing == Doing.Safe ? 1f : Mathf.Clamp01(s.Kids[p].Along / House.Length);

        /// <summary>The way to the couch, with both of them on it.</summary>
        void Way(LavaState s, float w)
        {
            float wide = Mathf.Min(980f, w - 460f), x = w / 2f - wide / 2f, y = UI.H - 50f;
            UI.Panel(new Rect(x - 30f, y - 30f, wide + 96f, 62f), UI.Dark);
            for (int i = 0; i < Rooms.Length; i++)
            {
                float from = House.Mark[Rooms[i].from] / House.Length, to = i + 1 < Rooms.Length ? House.Mark[Rooms[i + 1].from] / House.Length : 1f;
                UI.Fill(new Rect(x + wide * from + 1.5f, y - 4f, wide * (to - from) - 3f, 8f), Rooms[i].color);
                if (wide * (to - from) > 90f) UI.Text(new Rect(x + wide * from, y + 8f, wide * (to - from), 22f), Rooms[i].name, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
            // The couch.
            var c = new Vector2(x + wide + 32f, y);
            UI.Fill(new Rect(c.x - 21f, c.y - 13f, 42f, 15f), Safe);
            UI.Fill(new Rect(c.x - 27f, c.y - 5f, 11f, 18f), Safe);
            UI.Fill(new Rect(c.x + 16f, c.y - 5f, 11f, 18f), Safe);
            UI.Fill(new Rect(c.x - 16f, c.y + 3f, 32f, 10f), UI.Alpha(Color.Lerp(Safe, Color.black, 0.25f), 1f));
            int me = GameManager.LocalPlayer;
            for (int i = 0; i < 2; i++)
            {
                int p = me == 0 ? 1 - i : i; // whoever sits here goes on top
                var at = new Vector2(x + wide * Along(s, p), y);
                UI.Circle(at, 15f, UI.Ink);
                UI.Circle(at, 12f, Make.PlayerColors[p]);
            }
        }

        void Own(LavaState s, LavaView view, int p, Rect r)
        {
            Racer me = s.Kids[p], other = s.Kids[1 - p];
            float x = r.center.x;
            if (ouch[p] > 0f) UI.Vignette(r, UI.Alpha(Hot, 0.75f * Mathf.Clamp01(ouch[p])));
            Rival(view, p, other, r);
            if (s.Outcome != 0) return;

            if (s.Time < 2.4f && s.Pace > 0f)
            {
                float a = Mathf.Clamp01((2.4f - s.Time) * 2.5f), grow = 1f + 0.5f * Mathf.Exp(-s.Time * 9f);
                UI.Text(new Rect(x - 600f, 200f, 1200f, 110f), "THE FLOOR IS LAVA!", (int)(Mathf.Min(78f, r.width / 13f) * grow), UI.Alpha(Color.Lerp(Hot, UI.Accent, UI.Pulse(14f)), a));
            }
            else if (ouch[p] > 0f) UI.Text(new Rect(x - 300f, 210f, 600f, 80f), "OUCH!", 62, UI.Alpha(Hot, Mathf.Clamp01(ouch[p] * 3f)));
            else if (me.Doing == Doing.Hang && hangs[p] <= 3 && hung[p] > 0.35f) Hint(x, "Swing, then jump to let go");
            else if (me.Holds >= 0 && throws[p] < 3 && LavaSim.Aims(me.At, me.Yaw, other.At, other.Ghost <= 0f)) Hint(x, "Throw it at " + UI.Colored(Make.PlayerName(1 - p), Make.PlayerColors[1 - p]) + "!");
            else if (me.Holds >= 0 && throws[p] < 2 && had[p] < 4f) Hint(x, "Throw the cushion: it floats a while");

            // Whether a throw would go for the rival.
            if (me.Holds < 0 || !LavaSim.Aims(me.At, me.Yaw, other.At, other.Ghost <= 0f && other.Doing != Doing.Burn)) return;
            if (On(view.Camera(p), other.At + Vector3.up * 0.75f, r, out Vector2 at)) Brackets(new Rect(at.x - 38f, at.y - 46f, 76f, 92f), UI.Accent);
        }

        /// <summary>The four corners of a frame.</summary>
        static void Brackets(Rect r, Color c)
        {
            const float len = 16f, thick = 4f;
            for (int i = 0; i < 4; i++)
            {
                bool right = (i & 1) != 0, low = (i & 2) != 0;
                UI.Fill(new Rect(right ? r.xMax - len : r.x, low ? r.yMax - thick : r.y, len, thick), c);
                UI.Fill(new Rect(right ? r.xMax - thick : r.x, low ? r.yMax - len : r.y, thick, len), c);
            }
        }

        static void Hint(float x, string text) => UI.Text(new Rect(x - 420f, UI.H - 170f, 840f, 44f), text, 28, Color.white);

        /// <summary>Where the rival is: over their head, or at the edge of the picture.</summary>
        static void Rival(LavaView view, int p, Racer other, Rect r)
        {
            var c = Make.PlayerColors[1 - p];
            var cam = view.Camera(p);
            Vector3 head = view.HeadOf(1 - p) + Vector3.up * 0.42f;
            if (!On(cam, head, r, out Vector2 at)) return;
            float far = (head - cam.transform.position).magnitude, size = Mathf.Lerp(24f, 13f, far / 22f);
            UI.Fang(new Rect(at.x - size / 2f - 3f, at.y - size - 3f, size + 6f, size + 6f), UI.Ink);
            UI.Fang(new Rect(at.x - size / 2f, at.y - size, size, size), c);
        }

        /// <summary>From the house to the screen. False: not in the picture.</summary>
        static bool On(Camera cam, Vector3 p, Rect r, out Vector2 at)
        {
            Vector3 v = cam.WorldToViewportPoint(p);
            at = new Vector2(r.x + v.x * r.width, (1f - v.y) * r.height);
            return v.z > 0.1f && v.x > 0.02f && v.x < 0.98f && v.y > 0.04f && v.y < 0.96f;
        }
    }
}
