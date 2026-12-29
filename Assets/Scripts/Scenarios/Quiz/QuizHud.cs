using System.Globalization;
using Quiz.Sim;
using UnityEngine;

namespace Quiz
{
    /// <summary>
    /// The writing: the question and its answers, what each player can press, and how they're doing. Both look at the same picture, so
    /// what somebody has picked in secret isn't on it. Drawn from the state alone.
    /// </summary>
    public sealed class QuizHud
    {
        static readonly Color Ink = new Color(0.07f, 0.04f, 0.17f, 0.94f), Raised = new Color(0.20f, 0.13f, 0.42f, 0.97f), Edge = new Color(0.52f, 0.38f, 0.92f, 1f), Soft = new Color(0.80f, 0.75f, 0.95f);
        const float Top = 652f, Low = 1056f;

        float splashed = 99f, lastTime;
        Phase phase;
        int round = -1;
        readonly int[] bolts = { Rules.Bolts, Rules.Bolts };
        readonly float[] lost = { 9f, 9f }, won = { 9f, 9f };

        public void Splash() => splashed = 0f;

        static Color Team(int p) => Color.Lerp(Make.PlayerColors[p], Color.white, 0.06f);
        static bool Here(int p) => GameManager.ViewportFor(p).HasValue;
        static string Number(int n) => n.ToString("#,0", CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- shapes

        /// <summary>A panel with a thin edge.</summary>
        static void Box(Rect r, Color fill, Color edge, float thick = 3f)
        {
            UI.Panel(new Rect(r.x - thick, r.y - thick, r.width + thick * 2f, r.height + thick * 2f), edge);
            UI.Panel(r, fill);
        }

        /// <summary>A triangle that points the way of an answer.</summary>
        static void Arrow(Vector2 mid, float size, Way way, Color c)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(way switch { Way.Left => -90f, Way.Right => 90f, Way.Down => 180f, _ => 0f }, mid * UI.Scale);
            UI.Triangle(new Rect(mid.x - size * 0.62f, mid.y - size * 0.5f, size * 1.24f, size), c);
            GUI.matrix = was;
        }

        static void Bolt(Vector2 mid, float r, bool there, float hurt)
        {
            UI.Circle(mid, r + 3f, new Color(0f, 0f, 0f, 0.55f));
            if (!there) { UI.Circle(mid, r, Color.Lerp(new Color(0.16f, 0.10f, 0.26f), QuizLook.Bad, hurt)); return; }
            UI.Circle(mid, r, QuizLook.Gold);
            UI.Circle(mid + new Vector2(0f, r * 0.10f), r * 0.80f, Make.Shade(QuizLook.Gold, 0.80f));
            UI.Circle(mid - new Vector2(0f, r * 0.06f), r * 0.55f, new Color(1f, 0.92f, 0.62f));
        }

        /// <summary>A key to press. Returns how wide it is.</summary>
        static float Key(float x, float y, string name, float high, Color c, bool centre = false)
        {
            int size = Mathf.RoundToInt(high * 0.52f);
            float w = Mathf.Max(high, UI.Measure(name, size, true) + high * 0.6f);
            if (centre) x -= w / 2f;
            UI.Panel(new Rect(x, y + 4f, w, high), new Color(0f, 0f, 0f, 0.45f), true);
            UI.Panel(new Rect(x, y, w, high), c, true);
            UI.Text(new Rect(x, y, w, high), name, size, UI.Ink, TextAnchor.MiddleCenter, true, 0);
            return w;
        }

        static string Buzzer(int p) => Controls.OnPad(p) ? "A" : Controls.Say(p == 0 || Controls.SoloMachine ? "Space" : "Enter");

        /// <summary>What they steer with, as four keys or a stick.</summary>
        static void Steer(Vector2 mid, int p, float size, bool across)
        {
            if (Controls.OnPad(p))
            {
                UI.Circle(mid, size * 1.1f, new Color(0f, 0f, 0f, 0.5f)); UI.Circle(mid, size * 0.75f, Color.white);
                UI.Text(new Rect(mid.x - 60f, mid.y - 20f, 120f, 40f), "L", Mathf.RoundToInt(size * 0.7f), UI.Ink, TextAnchor.MiddleCenter, true, 0);
                return;
            }
            bool letters = p == 0 || Controls.SoloMachine;
            for (int i = 1; i <= 4; i++)
            {
                var way = (Way)i;
                if (across && (way == Way.Up || way == Way.Down)) continue;
                Vector2 at = mid + size * 1.12f * (way switch { Way.Up => new Vector2(0f, -1f), Way.Left => new Vector2(-1f, 0f), Way.Right => new Vector2(1f, 0f), _ => Vector2.zero });
                var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
                UI.Panel(new Rect(r.x, r.y + 3f, r.width, r.height), new Color(0f, 0f, 0f, 0.45f), true);
                UI.Panel(r, Color.white, true);
                string key = letters ? Controls.Say(way switch { Way.Up => "W", Way.Left => "A", Way.Right => "D", _ => "S" }) : Controls.Moved(way.ToString());
                if (key == null) Arrow(at, size * 0.38f, way, UI.Ink);
                else UI.Text(r, key, UI.Fits(key, size - 6f, Mathf.RoundToInt(size * 0.56f)), UI.Ink, TextAnchor.MiddleCenter, true, 0);
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Draw(QuizState s, float time)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                splashed += dt;
                for (int p = 0; p < 2; p++)
                {
                    lost[p] += dt; won[p] += dt;
                    if (s.Bolts[p] < bolts[p]) lost[p] = 0f; else if (s.Bolts[p] > bolts[p]) won[p] = 0f;
                    bolts[p] = s.Bolts[p];
                }
                phase = s.Phase; round = s.Round;
            }
            if (s.Phase == Phase.Ready) return;
            Lens();
            for (int p = 0; p < 2; p++) Plate(s, p);
            if (s.Phase >= Phase.Fall) { Farewell(s); return; }
            if (s.Phase == Phase.Card) { Card(s); return; }

            float middle = UI.W / 2f, wide = Mathf.Min(1340f, UI.W - 560f);
            Question(s, middle, wide);
            if (s.Q.Sort == Sort.Number) Dial(s, middle, wide); else Answers(s, middle, wide);
            for (int p = 0; p < 2; p++) Desk(s, p, middle, wide, time);
            Stamp(s, middle);
        }

        /// <summary>Slime on the camera, which runs down.</summary>
        void Lens()
        {
            if (splashed > 3.5f) return;
            float gone = Mathf.Clamp01((splashed - 1.4f) / 2f), k = Mathf.Clamp01(splashed * 14f);
            var all = new Rect(0f, 0f, UI.W, UI.H);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1f), b = Mathf.Repeat(Mathf.Sin(i * 78.233f + 4f) * 43758.55f, 1f), size = (150f + 260f * Mathf.Repeat(a * 7.7f, 1f)) * (0.5f + 0.5f * k);
                // Round the edges: they still want to see who it was.
                float x = i % 3 == 0 ? a * 0.24f : i % 3 == 1 ? 1f - a * 0.24f : a, y = i % 3 == 2 ? (b > 0.5f ? 0.92f : 0.08f) : b;
                UI.Splat(new Rect(x * UI.W - size / 2f, y * UI.H - size / 2f + (40f + 190f * a) * splashed * splashed * 0.3f, size, size * (1f + 0.25f * splashed)), all, new Color(0.45f, 0.93f, 0.20f, 0.92f * (1f - gone) * k));
            }
        }

        /// <summary>Who they are, and what holds them up.</summary>
        void Plate(QuizState s, int p)
        {
            const float w = 384f, h = 104f;
            float x = p == 0 ? 26f : UI.W - 26f - w, shake = lost[p] < 0.5f ? 9f * Mathf.Sin(lost[p] * 70f) * (1f - lost[p] * 2f) : 0f;
            var r = new Rect(x + shake, 22f, w, h);
            bool turn = s.Turn == p && s.Phase >= Phase.Close && s.Phase <= Phase.Reveal;
            Box(r, Ink, turn ? Color.white : Team(p), turn ? 5f : 3f);
            UI.Fill(new Rect(r.x + 8f, r.y + 42f, w - 16f, 2f), UI.Alpha(Team(p), 0.5f));
            UI.Text(new Rect(r.x + 18f, r.y + 2f, w - 150f, 40f), Make.PlayerName(p), 25, Team(p), TextAnchor.MiddleLeft, true, 0);
            for (int k = 0; k < Rules.Bolts; k++) Bolt(new Vector2(r.x + 40f + 47f * k, r.y + 73f), 17f + (won[p] < 0.6f && k == s.Bolts[p] - 1 ? 10f * (1f - won[p] / 0.6f) : 0f), k < s.Bolts[p], k == s.Bolts[p] ? Mathf.Clamp01(1.4f - lost[p]) : 0f);
            // The dares that are left.
            UI.Text(new Rect(r.x + 222f, r.y + 52f, 90f, 42f), "DARES", 19, Soft, TextAnchor.MiddleLeft, true, 0);
            for (int k = 0; k < Rules.Dares; k++)
            {
                var d = new Rect(r.x + 296f + 25f * k, r.y + 61f, 19f, 24f);
                UI.Panel(d, k < s.Dares[p] ? QuizLook.Pink : new Color(0.20f, 0.14f, 0.32f), true);
            }
        }

        /// <summary>What the next one is about.</summary>
        static void Card(QuizState s)
        {
            float t = s.Time, pop = Mathf.Clamp01(t * 5f), go = Mathf.Clamp01((t - Rules.Card + 0.2f) * 5f), k = Mathf.Sin(pop * Mathf.PI * 0.5f) * (1f + 0.12f * Mathf.Sin(pop * Mathf.PI));
            float w = 760f * k, h = 214f, y = Top + 60f + 500f * go * go;
            var r = new Rect(UI.W / 2f - w / 2f, y, w, h);
            Box(r, Raised, QuizLook.Gold, 6f);
            if (pop < 0.7f) return;
            UI.Text(new Rect(r.x, r.y + 14f, w, 36f), "QUESTION " + s.Round, 25, Soft, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(r.x, r.y + 48f, w, 84f), s.Q.Topic.ToUpperInvariant(), 58, QuizLook.Gold, TextAnchor.MiddleCenter, true, 3);
            string sort = s.Q.Sort == Sort.Number ? "NEAREST NUMBER WINS" : s.Q.Sort == Sort.Truth ? "TRUE OR FALSE?" : s.Q.Quick ? "QUICK ONE" : "FOUR ANSWERS";
            UI.Text(new Rect(r.x, r.y + 138f, w, 40f), sort, 28, Color.white, TextAnchor.MiddleCenter, true, 0);
            for (int i = 0; i < 3; i++) Star(new Vector2(r.center.x + (i - 1) * 34f, r.y + 190f), 13f, i < s.Q.Level ? QuizLook.Pink : new Color(0.34f, 0.25f, 0.58f));
        }

        /// <summary>How hard it is.</summary>
        static void Star(Vector2 at, float size, Color c)
        {
            UI.Triangle(new Rect(at.x - size, at.y - size, size * 2f, size * 1.5f), c);
            UI.Fang(new Rect(at.x - size, at.y - size * 0.5f, size * 2f, size * 1.5f), c);
        }

        static void Question(QuizState s, float middle, float wide)
        {
            var r = new Rect(middle - wide / 2f, Top, wide, 132f);
            Box(r, Ink, Edge);
            // The rest keeps its place, so that nothing jumps while it's read out.
            int shown = QuizSim.Shown(s.Q, s.Clock);
            string all = s.Q.Ask;
            string text = shown >= all.Length ? all : all.Substring(0, shown) + "<color=#00000000>" + all.Substring(shown) + "</color>";
            UI.Text(new Rect(r.x + 30f, r.y + 4f, wide - 60f, r.height - 8f), text, all.Length > 70 ? 37 : all.Length > 58 ? 40 : 43, Color.white, TextAnchor.MiddleCenter, true, 0);
            // How long there is.
            float left = s.Phase == Phase.Ask && s.Q.Sort != Sort.Number ? 1f - Mathf.Clamp01((s.Clock - QuizSim.Turns(s.Q, 3)) / Rules.Nobody) : s.Left;
            if (left < 0f || s.Phase == Phase.Ask && s.Q.Sort == Sort.Number) return;
            bool soon = left < 0.35f && s.Phase != Phase.Ask;
            var bar = new Rect(r.x + 14f, r.yMax - 13f, wide - 28f, 8f);
            UI.Fill(bar, new Color(1f, 1f, 1f, 0.10f));
            UI.Fill(new Rect(bar.center.x - bar.width * left / 2f, bar.y, bar.width * left, bar.height), soon ? Color.Lerp(QuizLook.Bad, Color.white, UI.Pulse(14f) * 0.5f) : QuizLook.Teal);
        }

        static Rect Place(QuizState s, Way way, float middle, float wide)
        {
            const float h = 74f, gap = 12f;
            float w = Mathf.Min(620f, wide / 2f - 34f), y = Top + 150f;
            if (s.Q.Sort == Sort.Truth) return new Rect(way == Way.Left ? middle - wide / 2f : middle + wide / 2f - w, y + 46f, w, 130f);
            return way switch
            {
                Way.Up => new Rect(middle - w / 2f, y, w, h),
                Way.Down => new Rect(middle - w / 2f, y + (h + gap) * 2f, w, h),
                Way.Left => new Rect(middle - wide / 2f, y + h + gap, w, h),
                _ => new Rect(middle + wide / 2f - w, y + h + gap, w, h),
            };
        }

        static void Answers(QuizState s, float middle, float wide)
        {
            bool truth = s.Q.Sort == Sort.Truth, open = s.Phase >= Phase.Reveal;
            for (int i = 1; i <= 4; i++)
            {
                var way = (Way)i;
                if (truth && (way == Way.Up || way == Way.Down)) continue;
                var r = Place(s, way, middle, wide);
                float since = s.Clock - QuizSim.Turns(s.Q, i - 1);
                if (truth) since = s.Clock - QuizSim.Turns(s.Q, 0);
                bool there = since >= 0f, right = open && way == s.Q.Right, picked = s.Open && (s.Picks[0] == way || s.Picks[1] == way), wrong = open && picked && !right;
                Color fill = right ? Color.Lerp(new Color(0.12f, 0.62f, 0.30f, 1f), new Color(0.25f, 0.85f, 0.45f, 1f), UI.Pulse(10f)) : wrong ? new Color(0.62f, 0.11f, 0.16f, 1f) : there ? Raised : new Color(0.10f, 0.07f, 0.22f, 0.85f);
                if (open && !right && !wrong) fill = new Color(0.11f, 0.08f, 0.22f, 0.9f);
                float pop = there ? Mathf.Clamp01(1f - since * 5f) * 5f : 0f;
                r = new Rect(r.x - pop, r.y - pop, r.width + pop * 2f, r.height + pop * 2f);
                Box(r, fill, right ? Color.white : picked ? Team(s.Picks[0] == way ? 0 : 1) : there ? Edge : new Color(0.28f, 0.20f, 0.50f), picked || right ? 5f : 3f);
                float chip = r.height * (truth ? 0.52f : 0.66f);
                var mid = new Vector2(r.x + 14f + chip / 2f, r.center.y);
                UI.Circle(mid, chip / 2f, there ? QuizLook.Gold : new Color(0.32f, 0.24f, 0.52f));
                Arrow(mid, chip * 0.46f, way, new Color(0.10f, 0.06f, 0.24f));
                if (there) UI.Text(new Rect(r.x + chip + 30f, r.y, r.width - chip - 96f, r.height), s.Q.Answer(way), truth ? 52 : 35, open && !right && !wrong ? Soft * 0.7f : Color.white, truth ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true, 0);
                if (!s.Open) continue;
                for (int p = 0, n = 0; p < 2; p++)
                {
                    if (s.Picks[p] != way) continue;
                    var tag = new Vector2(r.xMax - 34f - 46f * n++, r.center.y);
                    UI.Circle(tag, 22f, Color.white); UI.Circle(tag, 19f, Team(p));
                    UI.Text(new Rect(tag.x - 20f, tag.y - 20f, 40f, 40f), (p + 1).ToString(), 24, Color.white, TextAnchor.MiddleCenter, true, 1);
                }
            }
        }

        // ---------------------------------------------------------------- numbers

        static void Dial(QuizState s, float middle, float wide)
        {
            var q = s.Q;
            bool open = s.Phase >= Phase.Reveal, live = s.Phase >= Phase.Dial;
            var r = new Rect(middle - wide / 2f, Top + 150f, wide, 254f);
            Box(r, Ink, Edge);
            float x0 = r.x + 90f, x1 = r.xMax - 90f, y = r.y + 127f;
            float At(float v) => Mathf.Lerp(x0, x1, Mathf.InverseLerp(q.Low, q.High, v));
            UI.Panel(new Rect(x0 - 14f, y - 9f, x1 - x0 + 28f, 18f), new Color(0.30f, 0.21f, 0.58f), true);
            for (int i = 0; i <= 20; i++) { float x = Mathf.Lerp(x0, x1, i / 20f), h = i % 5 == 0 ? 17f : 9f; UI.Fill(new Rect(x - 1.5f, y - h, 3f, h * 2f), new Color(0.62f, 0.50f, 0.95f, 0.9f)); }
            UI.Text(new Rect(x0 - 100f, y + 18f, 200f, 30f), Number(q.Low), 21, Soft, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(x1 - 100f, y + 18f, 200f, 30f), Number(q.High), 21, Soft, TextAnchor.MiddleCenter, true, 0);
            if (!live) return;
            if (open)
            {
                float x = At(q.Exact), pop = Mathf.Clamp01(s.Time * 5f);
                UI.Fill(new Rect(x - 4f, y - 92f, 8f, 184f), QuizLook.Good);
                for (int p = 0; p < 2; p++) UI.Fill(Rect.MinMaxRect(Mathf.Min(x, At(s.Dials[p])), y + (p == 0 ? -32f : 26f), Mathf.Max(x, At(s.Dials[p])), y + (p == 0 ? -26f : 32f)), UI.Alpha(Team(p), 0.8f));
                float w = Mathf.Max(150f, UI.Measure(Number(q.Exact), 46, true) + 50f) * pop;
                var box = new Rect(Mathf.Clamp(x - w / 2f, r.x, r.xMax - w), y - 34f, w, 68f);
                Box(box, new Color(0.12f, 0.62f, 0.30f, 1f), Color.white, 4f);
                if (pop > 0.6f) UI.Text(box, Number(q.Exact), 46, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            for (int p = 0; p < 2; p++)
            {
                float x = At(s.Dials[p]);
                bool above = p == 0;
                string says = Number(QuizSim.Reads(s.Dials[p]));
                float w = Mathf.Max(112f, UI.Measure(says, 40, true) + 36f);
                var box = new Rect(Mathf.Clamp(x - w / 2f, r.x + 6f, r.xMax - w - 6f), above ? y - 106f : y + 50f, w, 56f);
                UI.Panel(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), open && s.Verdict[p] == 1 ? Color.white : new Color(0f, 0f, 0f, 0.6f));
                UI.Panel(box, Team(p));
                UI.Text(box, says, 40, Color.white, TextAnchor.MiddleCenter, true, 2);
                var tip = new Rect(x - 15f, above ? y - 48f : y + 18f, 30f, 30f);
                if (above) UI.Fang(tip, Team(p)); else UI.Triangle(tip, Team(p));
            }
        }

        // ---------------------------------------------------------------- what each of them can do

        void Desk(QuizState s, int p, float middle, float wide, float time)
        {
            float side = (UI.W - wide) / 2f, w = Mathf.Min(side - 40f, 250f), x = p == 0 ? side / 2f - w / 2f : UI.W - side / 2f - w / 2f;
            bool turn = s.Turn == p, theirs = s.Turn == 1 - p, both = s.Phase == Phase.Everyone || s.Phase == Phase.Dial, picked = s.Picks[p] != Way.None, mine = Here(p);
            string head = "", line = "";
            Color c = Soft;
            int show = 0; // 1: the buzzer. 2: the four ways. 3: left and right. 4: and the dare
            bool lit = false;
            switch (s.Phase)
            {
                case Phase.Ask when s.Q.Sort == Sort.Number: head = "GET READY"; line = "Nearest number wins"; break;
                case Phase.Ask: head = "KNOW IT?"; c = Color.white; show = 1; lit = true; break;
                case Phase.Close: case Phase.Answer when theirs: head = "TOO LATE"; line = "Hope they get it wrong"; break;
                case Phase.Answer: head = "YOUR ANSWER"; c = QuizLook.Gold; lit = true; show = s.Dares[p] > 0 ? 4 : 2; break;
                case Phase.Dared when turn: head = "YOU'RE DARED!"; c = QuizLook.Pink; line = "You have to answer"; lit = true; show = 2; break;
                case Phase.Dared: head = "YOU DARED THEM"; line = "If they're right, you lose a bolt"; break;
                case Phase.Everyone when picked: head = "LOCKED IN"; c = QuizLook.Good; line = "Nobody can see it yet"; break;
                case Phase.Everyone: head = "BOTH ANSWER"; c = QuizLook.Gold; line = "In secret"; lit = true; show = 2; break;
                case Phase.Dial: head = "YOUR DIAL"; c = Team(p); line = "Nearest wins"; lit = true; show = 3; break;
                case Phase.Drums: head = turn || s.Turn < 0 ? "IS IT RIGHT?" : "IS IT WRONG?"; c = Color.white; break;
                case Phase.Reveal:
                    if (s.Verdict[p] == 1) { head = s.Q.Sort == Sort.Number && QuizSim.Reads(s.Dials[p]) == s.Q.Exact ? "SPOT ON!" : s.Q.Sort == Sort.Number ? "NEAREST!" : "RIGHT!"; c = QuizLook.Good; }
                    else if (s.Verdict[p] == 2) { head = s.Q.Sort == Sort.Number ? "TOO FAR OFF" : picked ? "WRONG!" : "TOO SLOW!"; c = QuizLook.Bad; }
                    else if (s.Turn < 0) { head = "DEAD HEAT"; c = QuizLook.Teal; }
                    line = lost[p] < Rules.Reveal ? s.Bolts[p] == 0 ? "That was the last bolt" : "That's a bolt gone" : won[p] < Rules.Reveal ? "And a bolt back" : s.Turn < 0 && s.Verdict[p] == 2 ? "The last bolts hold. This once" : "";
                    lit = lost[p] < Rules.Reveal;
                    if (lit) { c = QuizLook.Bad; if (head == "") head = "OUCH!"; }
                    break;
            }
            bool busy = !mine && show > 0;
            if (busy)
            {
                // The rival sits somewhere else: no use telling you their keys.
                show = 0;
                line = "";
                head = s.Phase switch { Phase.Ask => "LISTENING", Phase.Answer => "THEIR ANSWER", Phase.Dared => "DARED!", Phase.Dial => "THEIR DIAL", _ => "THINKING" };
            }
            else if (!mine && s.Phase == Phase.Dared) { head = "THEY DARED YOU"; line = "If you're right, they lose a bolt"; }
            var r = new Rect(x, Top, w, show > 0 ? Low - Top : 132f); // small when there's nothing to press
            Box(r, Ink, lit ? Color.Lerp(c, Color.white, show > 0 ? UI.Pulse(9f) * 0.5f : 0f) : UI.Alpha(Team(p), 0.55f), lit ? 5f : 3f);
            UI.Text(new Rect(r.x, r.y + 14f, w, 44f), head, head.Length > 13 ? 24 : 29, c, TextAnchor.MiddleCenter, true, 0);
            if (line != "") UI.Text(new Rect(r.x + 14f, r.y + 56f, w - 28f, 60f), line, 21, Soft, TextAnchor.UpperCenter, false, 0);
            float mid = r.center.x;
            if (busy) for (int i = 0; i < 3; i++) UI.Circle(new Vector2(mid + (i - 1) * 26f, r.y + 88f), 6f + 4f * Mathf.Clamp01(Mathf.Sin(time * 5f - i * 0.9f)), UI.Alpha(c, 0.85f));
            if (show == 1)
            {
                float push = 6f * UI.Pulse(9f);
                UI.Circle(new Vector2(mid, r.y + 182f), 84f, new Color(0f, 0f, 0f, 0.5f));
                UI.Circle(new Vector2(mid, r.y + 184f), 78f, Make.Shade(Team(p), 0.55f));
                UI.Circle(new Vector2(mid, r.y + 172f + push), 70f, Team(p));
                UI.Text(new Rect(r.x, r.y + 142f + push, w, 60f), "BUZZ", 39, Color.white, TextAnchor.MiddleCenter, true, 2);
                Key(mid, r.y + 290f, Buzzer(p), 50f, Color.white, true);
                UI.Text(new Rect(r.x + 10f, r.y + 350f, w - 20f, 40f), "First one answers", 19, Soft, TextAnchor.MiddleCenter, false, 0);
            }
            else if (show == 2) Steer(new Vector2(mid, r.y + 224f), p, 54f, s.Q.Sort == Sort.Truth);
            else if (show == 3) Steer(new Vector2(mid, r.y + 196f), p, 60f, true);
            else if (show == 4)
            {
                Steer(new Vector2(mid, r.y + 158f), p, 50f, s.Q.Sort == Sort.Truth);
                UI.Text(new Rect(r.x, r.y + 200f, w, 34f), "or", 22, Soft, TextAnchor.MiddleCenter, false, 0);
                var d = new Rect(r.x + 16f, r.y + 240f, w - 32f, 146f);
                UI.Panel(d, QuizLook.Pink);
                UI.Text(new Rect(d.x, d.y + 4f, d.width, 44f), "DARE THEM", 29, Color.white, TextAnchor.MiddleCenter, true, 2);
                Key(mid, d.y + 50f, Buzzer(p), 46f, Color.white, true);
                UI.Text(new Rect(d.x, d.y + 104f, d.width, 34f), s.Dares[p] == 1 ? "Your last one" : s.Dares[p] + " left", 20, Color.white, TextAnchor.MiddleCenter, false, 0);
            }
            if (show == 3) UI.Text(new Rect(r.x + 14f, r.y + 270f, w - 28f, 100f), "Exactly right gives you a bolt back", 21, Soft, TextAnchor.UpperCenter, false, 0);
        }

        /// <summary>The one word that says it all.</summary>
        static void Stamp(QuizState s, float middle)
        {
            string word = null;
            Color c = Color.white;
            float t = s.Time;
            if (s.Phase == Phase.Answer && t < 1.1f && s.Turn >= 0) { word = Make.PlayerName(s.Turn).ToUpperInvariant() + " BUZZED!"; c = Team(s.Turn); }
            else if (s.Phase == Phase.Dared && t < 1.5f) { word = "I DARE YOU!"; c = QuizLook.Pink; }
            else if (s.Phase == Phase.Everyone && t < 1.3f) { word = "NOBODY? THEN BOTH!"; c = QuizLook.Gold; }
            else if (s.Phase == Phase.Reveal)
            {
                if (s.Turn >= 0) { bool right = s.Verdict[s.Turn] == 1; word = right ? "RIGHT!" : s.Picks[s.Turn] == Way.None ? "TOO SLOW!" : "WRONG!"; c = right ? QuizLook.Good : QuizLook.Bad; }
                else if (s.Verdict[0] == s.Verdict[1]) { word = s.Verdict[0] == 1 ? "BOTH RIGHT!" : s.Verdict[0] == 2 ? "BOTH WRONG!" : "DEAD HEAT!"; c = s.Verdict[0] == 1 ? QuizLook.Good : s.Verdict[0] == 2 ? QuizLook.Bad : QuizLook.Teal; }
                else { int p = s.Verdict[0] == 1 ? 0 : 1; word = Make.PlayerName(p).ToUpperInvariant() + (s.Q.Sort == Sort.Number ? " IS NEAREST!" : " HAS IT!"); c = Team(p); }
            }
            if (word == null) return;
            float pop = 1f + 0.7f * Mathf.Exp(-t * 16f), fade = Mathf.Clamp01(t * 12f);
            UI.Text(new Rect(middle - 700f, Top - 116f, 1400f, 100f), word, Mathf.RoundToInt(70f * pop), UI.Alpha(c, fade), TextAnchor.MiddleCenter, true, 5);
        }

        static void Farewell(QuizState s)
        {
            if (s.Winner < 0 || s.Phase == Phase.Done) return;
            float t = s.Time;
            string word = t < 0.75f ? "" : t < QuizView.Splash ? "OH NO" : t < 3.4f ? "SPLAT!" : Make.PlayerName(s.Winner).ToUpperInvariant() + " KNOWS BEST";
            if (word == "") return;
            float since = t < QuizView.Splash ? t - 0.75f : t < 3.4f ? t - QuizView.Splash : t - 3.4f, pop = 1f + 0.8f * Mathf.Exp(-since * 14f);
            UI.Text(new Rect(UI.W / 2f - 800f, t < 3.4f ? 840f : 895f, 1600f, 140f), word, Mathf.RoundToInt(96f * pop), t < 3.4f ? t < QuizView.Splash ? Color.white : QuizLook.Goo : Team(s.Winner), TextAnchor.MiddleCenter, true, 6);
        }
    }
}
