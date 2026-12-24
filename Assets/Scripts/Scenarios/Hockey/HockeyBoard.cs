using Hockey.Sim;
using UnityEngine;

namespace Hockey
{
    /// <summary>The scoreboards: 96 x 32 lamps, all three showing the same. Works out which are lit; Hockey.shader makes them round.</summary>
    public sealed class HockeyBoard
    {
        const int W = 96, H = 32;
        static readonly Color32 Off = new Color32(0, 0, 0, 255);
        static readonly Color Amber = new Color(1f, 0.62f, 0.12f), Red = new Color(1f, 0.16f, 0.08f), Blue = new Color(0.16f, 0.5f, 1f), White = new Color(1f, 0.95f, 0.85f);

        // 5 x 7 letters: seven rows from the top, five bits each.
        const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!:-+ ";
        static readonly byte[] Shapes =
        {
            14,17,17,31,17,17,17, 30,17,17,30,17,17,30, 14,17,16,16,16,17,14, 30,17,17,17,17,17,30, 31,16,16,30,16,16,31, 31,16,16,30,16,16,16, 14,17,16,23,17,17,15,
            17,17,17,31,17,17,17, 14,4,4,4,4,4,14, 7,2,2,2,2,18,12, 17,18,20,24,20,18,17, 16,16,16,16,16,16,31, 17,27,21,21,17,17,17, 17,25,21,19,17,17,17,
            14,17,17,17,17,17,14, 30,17,17,30,16,16,16, 14,17,17,17,21,18,13, 30,17,17,30,20,18,17, 15,16,16,14,1,1,30, 31,4,4,4,4,4,4, 17,17,17,17,17,17,14,
            17,17,17,17,17,10,4, 17,17,17,21,21,27,17, 17,17,10,4,10,17,17, 17,17,10,4,4,4,4, 31,1,2,4,8,16,31,
            14,17,19,21,25,17,14, 4,12,4,4,4,4,14, 14,17,1,6,8,16,31, 14,17,1,6,1,17,14, 2,6,10,18,31,2,2, 31,16,30,1,1,17,14, 6,8,16,30,17,17,14, 31,1,2,4,8,8,8,
            14,17,17,14,17,17,14, 14,17,17,15,1,2,12, 4,4,4,4,4,0,4, 0,4,4,0,4,4,0, 0,0,0,14,0,0,0, 0,4,4,31,4,4,0, 0,0,0,0,0,0,0,
        };

        readonly Texture2D picture;
        readonly Color32[] lamps = new Color32[W * H];
        float untilNext;
        string message = "";
        Color messageColor;
        float messageLeft, messageFor;
        int popped = -1;
        float pop;

        public HockeyBoard()
        {
            picture = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Scoreboard", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Shader.SetGlobalTexture("_HockeyBoard", picture);
        }

        public void Destroy() => Object.Destroy(picture);

        public void Say(string what, Color color, float seconds) { message = what; messageColor = color; messageLeft = messageFor = seconds; }
        public void Pop(int player) { popped = player; pop = 1.6f; }

        void Set(int x, int y, Color c) { if (x >= 0 && x < W && y >= 0 && y < H) lamps[(H - 1 - y) * W + x] = c; }

        int Letter(char ch, int x, int y, int size, Color c, int tall = 0)
        {
            int at = Letters.IndexOf(ch);
            if (at < 0) at = Letters.Length - 1;
            tall = tall == 0 ? size : tall;
            for (int r = 0; r < 7; r++)
                for (int k = 0; k < 5; k++)
                    if ((Shapes[at * 7 + r] >> (4 - k) & 1) != 0)
                        for (int a = 0; a < size; a++) for (int b = 0; b < tall; b++) Set(x + k * size + a, y + r * tall + b, c);
            return 6 * size;
        }

        static int Wide(string s, int size) => s.Length * 6 * size - size;
        void Words(string s, int x, int y, int size, Color c, int tall = 0) { foreach (char ch in s) x += Letter(ch, x, y, size, c, tall); }
        void Middle(string s, int y, int size, Color c, int tall = 0) => Words(s, (W - Wide(s, size)) / 2, y, size, c, tall);

        static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        public void Update(Runner run, bool live, float dt)
        {
            messageLeft -= dt; pop -= dt;
            untilNext -= dt;
            if (untilNext > 0f) return;
            untilNext = 1f / 30f;
            for (int i = 0; i < lamps.Length; i++) lamps[i] = Off;
            float now = Time.time;
            var rink = run.Rink;
            if (messageLeft > 0f && message.Length > 0) Message(now);
            else if (!live && rink.Tick == 0) Attract(now);
            else Score(run, now);
            picture.SetPixels32(lamps);
            picture.Apply(false);
        }

        void Message(float now)
        {
            float t = messageFor - messageLeft;
            // Lamps chase round the edge.
            for (int i = 0; i < 2 * (W + H) - 4; i++)
            {
                if ((i + (int)(now * 24f)) % 6 > 2) continue;
                int x = i < W ? i : i < W + H - 1 ? W - 1 : i < 2 * W + H - 2 ? 2 * W + H - 3 - i : 0, y = i < W ? 0 : i < W + H - 1 ? i - W + 1 : i < 2 * W + H - 2 ? H - 1 : 2 * (W + H) - 4 - i;
                Set(x, y, Dim(messageColor, 0.7f));
            }
            bool lit = t > 0.45f || (int)(t * 14f) % 2 == 0;
            if (!lit) return;
            int size = Wide(message, 2) <= W - 8 ? 2 : 1;
            var words = message.Split(' ');
            if (size == 1 && words.Length == 2 && Wide(words[0], 2) <= W - 6 && Wide(words[1], 2) <= W - 6)
            {
                // Two words, one after the other.
                Middle(words[(int)(t / 0.55f) % 2], 9, 2, messageColor);
                return;
            }
            Middle(message, size == 2 ? 9 : 9, size, messageColor, 2);
        }

        void Attract(float now)
        {
            const string words = "AIR HOCKEY - FIRST TO 7 -     ";
            int x = W - (int)(now * 34f) % (Wide(words, 2) + W);
            Words(words, x, 9, 2, Amber);
        }

        void Score(Runner run, float now)
        {
            for (int p = 0; p < 2; p++)
            {
                if (popped == p && pop > 0f && (int)(pop * 8f) % 2 == 0) continue;
                string s = Mathf.Min(99, run.Score(p)).ToString();
                Words(s, (p == 0 ? 15 : 81) - Wide(s, 4) / 2 - (s.Length > 1 ? 0 : 0), 2, s.Length > 1 ? 2 : 4, p == 0 ? Red : Blue, 4);
            }
            var rink = run.Rink;
            if (rink.Golden) { Middle("GOLDEN", 7, 1, Dim(Amber, 0.75f + 0.25f * Mathf.Sin(now * 9f))); Middle("GOAL", 18, 1, Amber); return; }
            int secs = Mathf.CeilToInt(rink.Clock);
            bool low = secs <= 10;
            if (!low || (int)(now * 6f) % 2 == 0) Middle($"{secs / 60}:{secs % 60:00}", 6, 1, low ? Red : Amber, 2);
            if (rink.Now != Twist.None)
            {
                // How much is left of the twist.
                int full = Mathf.RoundToInt(28f * rink.TwistLeft / Rules.TwistTime);
                for (int i = 0; i < full; i++) { Set(34 + i, 25, White); Set(34 + i, 26, White); }
            }
        }
    }
}
