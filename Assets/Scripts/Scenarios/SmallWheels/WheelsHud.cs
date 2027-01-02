using System.Collections.Generic;
using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>Both scores, how far they are, the combo that's still open, what has just happened, and which hand does what.</summary>
    public sealed class WheelsHud
    {
        sealed class Shout { public string Text; public Color Color; public float Age = 9f; }

        readonly int who;
        readonly List<string>[] lists = { new List<string>(), new List<string>() };
        readonly Shout shout = new Shout();
        readonly float[] shown = new float[2];
        readonly bool[] stole = new bool[2];
        float over;

        /// <param name="who">Who plays here, or -1.</param>
        public WheelsHud(int who) { this.who = who; }

        public void Reset() { foreach (var l in lists) l.Clear(); shown[0] = shown[1] = over = 0f; stole[0] = stole[1] = false; shout.Age = 9f; }

        static string Points(float v) => Mathf.RoundToInt(v).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        static string Name(int spot) => spot >= 0 ? Park.Spots[spot] : "floor";
        string Name(Kind k)
        {
            switch (k)
            {
                case Kind.Half: return "180";
                case Kind.Full: return "360";
                case Kind.Shove: return "Shove-it";
                case Kind.Tre: return "Tre flip";
                case Kind.Laser: return "Laser flip";
                case Kind.Phones: return "Headphones";
                default: return k.ToString();
            }
        }
        string Player(int p) => who < 0 ? Make.PlayerName(p) : p == who ? "you" : Bot.Active ? "bot" : "rival";

        void Say(WheelsView view, int p, string text, Color c) { if (p != view.Watched) return; shout.Text = text; shout.Color = c; shout.Age = 0f; }

        public void Happen(Game g, WheelsView view, in Moment m)
        {
            var list = lists[m.Who];
            int p = m.Who;
            switch (m.What)
            {
                case What.Trick:
                    if (m.Kind == Kind.Air) break;
                    if (g.R[p].Pot <= m.Much + 1f) list.Clear();
                    list.Add((m.Times > 1 ? m.Times + "x " : "") + Name(m.Kind) + (m.Extra ? " (double)" : ""));
                    break;
                case What.Finish:
                    Say(view, p, (m.Extra ? "Home first! +" : "Home! +") + Points(m.Much), WheelsLook.Lime);
                    if (m.Extra && g.Left > 1f) Say(view, 1 - p, Mathf.RoundToInt(Rules.After) + " seconds left!", WheelsLook.Pink);
                    break;
                case What.Lost: Say(view, p, "Off the course!", WheelsLook.Pink); list.Clear(); break;
                case What.Used: Say(view, p, Name(m.Spot) + ": used up", Color.white); break;
                case What.Crash: Say(view, p, "Slam!", WheelsLook.Pink); list.Clear(); break;
                case What.Bank: if (!stole[p]) Say(view, p, "+" + Points(m.Much), WheelsLook.Lime); stole[p] = false; list.Clear(); break;
                case What.Tag:
                    if (!m.Extra) break;
                    stole[p] = true;
                    Say(view, p, "Took the " + Name(m.Spot), WheelsLook.Yellow); Say(view, 1 - p, "Lost the " + Name(m.Spot), Color.white);
                    break;
                case What.Knock: Say(view, p, m.Much > 0f ? "Stole " + Points(m.Much) : "Shoved!", WheelsLook.Yellow); list.Clear(); break;
                case What.Time: Say(view, view.Watched, "Time!", Color.white); break;
            }
        }

        public void Update(Game g, float dt)
        {
            shout.Age += dt; over = g.Over ? over + dt : 0f;
            for (int p = 0; p < 2; p++) { shown[p] += (g.R[p].Score - shown[p]) * Mathf.Min(1f, dt * 10f); if (Mathf.Abs(g.R[p].Score - shown[p]) < 6f) shown[p] = g.R[p].Score; }
        }

        public void Draw(Game g, WheelsView view, Vector2 stick, bool set, bool open)
        {
            float w = UI.W;
            int me = view.Watched;
            for (int side = 0; side < 2; side++) // yours on the left
            {
                int p = who == 1 ? 1 - side : side, way = side * 2 - 1;
                float x = side == 0 ? 40f : w - 40f, wide = WheelsType.Wide(Player(p), Pen.Tag, 44) + 44f;
                UI.Slab(new Rect(side == 0 ? x : x - wide, 30f, wide, 54f), WheelsLook.Own[p]);
                WheelsType.Write(Player(p), new Vector2(x - way * wide * 0.5f, 58f), Pen.Tag, 44, Color.white);
                WheelsType.Write(Points(shown[p]), new Vector2(x - way * 4f, 122f), Pen.Fat, 54, Color.white, way, 6f);
            }
            Way(g, new Rect(w / 2f - 210f, 146f, 420f, 18f));
            var r = g.R[me];
            if (r.Pot > 0 && !g.Over) Combo(r, lists[me], w / 2f);
            Prey(g, view, 1 - me);
            if (shout.Age < 1.3f && !g.Over)
            {
                float t = shout.Age / 1.3f, k = Mathf.Clamp01(t / 0.12f), a = t > 0.75f ? 1f - (t - 0.75f) * 4f : k;
                WheelsType.Write(shout.Text, new Vector2(w / 2f, 300f), Pen.Fat, 80, UI.Alpha(shout.Color, a), 0, 9f, Mathf.Lerp(-9f, -4f, k), Mathf.Lerp(1.7f, 1f, k));
            }
            if (g.Over) End(g, w / 2f);
            else if (who >= 0)
            {
                if (open && r.State == State.Ride && r.Speed < 2f && !r.Done && g.Tick < 1200) Keys(Controls.Say("[W]", "[Left stick]") + " Push", new Vector2(w / 2f, 420f), 40, 0);
                Moves(stick, set, w);
            }
        }

        /// <summary>How far both of them are.</summary>
        static void Way(Game g, Rect r)
        {
            UI.Panel(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), WheelsLook.Ink, true);
            UI.Panel(r, Color.white, true);
            for (int k = 0; k < 2; k++)
            {
                int p = g.R[0].Far > g.R[1].Far ? 1 - k : k; // whoever is ahead lies on top
                var at = new Vector2(r.x + r.width * (g.R[p].Done ? 1f : Mathf.Clamp01(g.R[p].Far / (Park.Long - 2f))), r.center.y);
                UI.Circle(at, 17f, WheelsLook.Ink); UI.Circle(at, 12f, WheelsLook.Own[p]);
            }
        }

        static void Combo(in Rider r, List<string> list, float x)
        {
            string tricks = "";
            for (int i = Mathf.Max(0, list.Count - 4); i < list.Count; i++) tricks += (tricks == "" ? "" : " + ") + list[i];
            WheelsType.Write(tricks, new Vector2(x, 872f), Pen.Marker, 38, Color.white, 0, 4.5f);
            WheelsType.Write(Points(r.Pot) + " x" + Mathf.Max(1, r.Times), new Vector2(x, 938f), Pen.Fat, 72, WheelsLook.Yellow, 0, 8.5f);
            if (!r.Linking && !r.OnTwo) return;
            float left = Mathf.Clamp01(r.OnTwo ? r.ManualLeft / Rules.Manual : r.LinkLeft / Rules.Link);
            UI.Panel(new Rect(x - 160f, 990f, 320f, 16f), WheelsLook.Ink, true);
            UI.Panel(new Rect(x - 156f, 994f, 312f * left, 8f), WheelsLook.Lime, true);
        }

        /// <summary>What there is to take from the rival, over their head.</summary>
        void Prey(Game g, WheelsView view, int p)
        {
            ref var r = ref g.R[p];
            if (r.Pot <= 0 || r.Done || g.Over) return;
            var at = view.Seen(view.Hands[p].At + new Vector3(0f, 2.9f, 0f));
            if (at.z > 0f) WheelsType.Write(Points(r.Worth), new Vector2(at.x * UI.W, (1f - at.y) * UI.H), Pen.Fat, 32, WheelsLook.Light[p], 0, 4f);
        }

        /// <summary>At the bottom right: the stick that tricks are flicked with, and what the other keys do.</summary>
        static void Moves(Vector2 stick, bool set, float w)
        {
            var middle = new Vector2(w - 116f, 956f);
            UI.Circle(middle, 68f, UI.Alpha(Color.white, 0.95f)); UI.Circle(middle, 62f, UI.Alpha(WheelsLook.Ink, 0.75f));
            var knob = middle + new Vector2(stick.x, -stick.y) * 40f;
            UI.Circle(knob, 26f, WheelsLook.Ink); UI.Circle(knob, 21f, set ? WheelsLook.Lime : Color.white);
            string[] says =
            {
                Controls.Say("Hold [Click]", "[Right stick]") + " Down, then flick",
                Controls.Say("[Q] [E]", "[LB] [RB]") + " Rotate",
                Controls.Say("[Right click]", "[RT]") + " Grab",
                Controls.Say("[Left Shift]", "[B]") + " Manual",
                Controls.Say("[R]", "[Y]") + " Checkpoint",
            };
            Keys(says[0], new Vector2(w - 40f, 862f), 25, 1);
            for (int i = 1; i < says.Length; i++) Keys(says[i], new Vector2(w - 204f, 1040f - (says.Length - 1 - i) * 40f), 25, 1);
        }

        // ---------------------------------------------------------------- "[Q] [E] Rotate"

        static string[] Pieces(string text) => text.Split('[', ']');
        static float Wide(string[] p, int i, int size) => p[i].Trim() == "" && i % 2 == 0 ? 0f : WheelsType.Wide(p[i].Trim(), Pen.Marker, size) + (i % 2 == 1 ? size * 0.7f : 0f);

        static void Keys(string text, Vector2 at, int size, int side)
        {
            var p = Pieces(text);
            float gap = size * 0.35f, wide = -gap;
            for (int i = 0; i < p.Length; i++) { float one = Wide(p, i, size); if (one > 0f) wide += one + gap; }
            float x = at.x - wide * (side + 1) * 0.5f;
            for (int i = 0; i < p.Length; i++)
            {
                float one = Wide(p, i, size);
                if (one <= 0f) continue;
                var middle = new Vector2(x + one * 0.5f, at.y);
                if (i % 2 == 1)
                {
                    UI.Panel(new Rect(x - 3f, at.y - size * 0.72f - 3f, one + 6f, size * 1.44f + 6f), WheelsLook.Ink, true);
                    UI.Panel(new Rect(x, at.y - size * 0.72f, one, size * 1.44f), Color.white, true);
                    WheelsType.Write(p[i].Trim(), middle, Pen.Marker, size, WheelsLook.Ink);
                }
                else WheelsType.Write(p[i].Trim(), middle, Pen.Marker, size, Color.white, 0, size * 0.13f);
                x += one + gap;
            }
        }

        void End(Game g, float x)
        {
            float k = Mathf.Clamp01(over * 5f);
            string says = who < 0 ? Make.PlayerName(g.Winner) + " wins" : g.Winner == who ? "You win!" : Bot.Active ? "Bot wins" : "Rival wins";
            WheelsType.Write(says, new Vector2(x, 330f), Pen.Fat, 110, UI.Alpha(WheelsLook.Light[g.Winner], k), 0, 12f, Mathf.Lerp(-9f, -4f, k), Mathf.Lerp(1.7f, 1f, k));
            ref var a = ref g.R[g.Winner]; ref var b = ref g.R[1 - g.Winner];
            string why = a.Done && !b.Done ? "The only one to get home" : Points(a.Score) + " to " + Points(b.Score);
            WheelsType.Write(why, new Vector2(x, 440f), Pen.Marker, 44, UI.Alpha(Color.white, k), 0, 5f);
        }
    }
}
