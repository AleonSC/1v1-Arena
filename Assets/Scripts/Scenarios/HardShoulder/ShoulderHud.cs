using System.Collections.Generic;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>
    /// What is written over the picture: what to do and how long the battery lasts, their body and the speed, what is in their hands and
    /// pockets with its keys, how far it is to each window, and what is said. In the rain the film has subtitles in two languages.
    /// </summary>
    public sealed class ShoulderHud
    {
        static readonly Color blue = new Color(0.29f, 0.64f, 1f), red = new Color(1f, 0.29f, 0.24f), soot = new Color(0.08f, 0.063f, 0.04f);
        static readonly string[] windows = { "Driver's window", "Passenger window", "Windshield", "Roof hatch" };
        static readonly Vector3[] spots = { new Vector3(-1.12f, 2.6f, 0.7f), new Vector3(1.12f, 2.6f, 0.7f), new Vector3(0f, 2.95f, 1.5f), new Vector3(0f, 3.3f, 0.28f) };
        static readonly string[] pictures = { "shotgun", "pistol", "bat", "quiet", "knife", "aid", "gas", "charge", "body" };
        readonly Texture2D[] icons = new Texture2D[pictures.Length];

        struct Ache { public float Way, Left; }

        readonly bool rain;
        readonly Color ink, back, hot, edge, soft;
        readonly List<Ache> aches = new List<Ache>();
        string says = "", said = "", inOther = "";
        float saysFor, saidFor, quiet, hit, hitKind, gap, taught, ended, sign, flash, clock;
        bool warned, near, seen;

        public ShoulderHud(bool rainy)
        {
            rain = rainy;
            ink = rain ? new Color(0.92f, 0.99f, 1f) : Color.white;
            back = rain ? new Color(0.016f, 0.035f, 0.051f, 0.77f) : new Color(0.043f, 0.051f, 0.063f, 0.72f);
            hot = rain ? new Color(1f, 0.184f, 0.373f) : new Color(1f, 0.69f, 0f);
            soft = rain ? new Color(1f, 0.545f, 0.643f) : hot;
            edge = new Color(0.208f, 0.839f, 0.816f, 0.4f);
            for (int i = 0; i < pictures.Length; i++) icons[i] = Resources.Load<Texture2D>("HardShoulder/Icon-" + pictures[i]);
        }

        public void Reset()
        {
            aches.Clear(); saysFor = saidFor = quiet = hit = taught = ended = sign = flash = 0f; warned = near = seen = false;
        }

        // ---------------------------------------------------------------- what happens

        void Say(string what, float time = 1.5f) { says = what; saysFor = time; }

        /// <summary>A line of the film. Only in the rain, and never one on top of another.</summary>
        void Line(string other, string line, bool now = false)
        {
            if (!rain || !now && quiet > 0f) return;
            inOther = other; said = line; saidFor = 2.4f; quiet = 6f;
        }

        /// <param name="me">Who looks, or -1 if somebody only watches.</param>
        public void Happen(Match g, in Shoulder.Sim.Event e, int me)
        {
            bool mine = e.Who == me, drives = me == g.Driver, killer = e.Who != g.Driver;
            switch (e.Kind)
            {
                case Ev.Shot:
                    if (killer && drives && !seen) { seen = true; Line("他在後面!", "He's behind us!", true); }
                    else if (killer && drives) Line("低頭!", "Get down!");
                    break;
                case Ev.Dry: if (mine) { Say("Empty"); Line("沒子彈了!", "Out of bullets!"); } break;
                case Ev.Hurt:
                    if (mine)
                    {
                        flash = 0.35f;
                        var p = g.P[me];
                        var way = e.At - p.Eye;
                        if ((e.N & 7) <= (int)How.Fist && way.sqrMagnitude > 0.01f) aches.Add(new Ache { Way = Mathf.DeltaAngle(p.Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), Left = 1.1f });
                    }
                    else if (me >= 0 && (e.N & 7) != (int)How.Truck) { hit = 0.25f; hitKind = (e.N & 8) != 0 ? 1f : 0f; }
                    break;
                case Ev.Block: if (me >= 0) Say(mine ? "Blocked" : "They blocked it", 0.9f); break;
                case Ev.Counter: if (me >= 0) Say(mine ? "Countered" : "They countered", 1.2f); break;
                case Ev.Broke: if (mine) Say(drives ? "Your clipboard is bent out of use" : "Your guard broke"); break;
                case Ev.Glass: if (drives && e.F < 0.5f) Line("小心!", "Look out!"); break;
                case Ev.Crash: if (drives) Line("抓緊!", "Hold on!"); break;
                case Ev.Sign: sign = Rules.Warn; break;
                case Ev.Swept: if (mine) Say("The sign swept you back"); break;
                case Ev.Slow: if (e.N != 0) Line("快! 車會炸!", "Faster! It'll blow!", true); break;
                case Ev.Gas: if (drives && Seated(g)) { Say("Gas in the cab"); Line("開窗!", "Open a window!", true); } break;
                case Ev.Charge: if (drives) Say("Charge on the roof hatch"); break;
                case Ev.Flat: Line("沒電了。", "The battery's dead.", true); break;
                case Ev.Stands: Line("車停了。", "We've stopped.", true); break;
                case Ev.End:
                    var why = (End)(int)e.F;
                    if (why == End.Driver) Line("他死了。", "He's dead.", true); else if (why == End.Emp) Line("沒電了。", "Lights out.", true);
                    break;
            }
        }

        static bool Seated(Match g) => g.Hero.Place == Place.Seat;

        /// <summary>Once every picture.</summary>
        public void Tick(Match g, int me, float dt)
        {
            clock += dt;
            saysFor -= dt; saidFor -= dt; quiet -= dt; hit -= dt; sign -= dt; flash -= dt;
            ended = g.Phase == Phase.Over ? ended + dt : 0f;
            for (int i = aches.Count - 1; i >= 0; i--) { var a = aches[i]; a.Left -= dt; aches[i] = a; if (a.Left <= 0f) aches.RemoveAt(i); }
            if (me < 0) return;
            var p = g.P[me];
            if (me == g.Driver) { if (p.Place == Place.Seat && g.Killer.Window >= 0 && g.Phase != Phase.Over) taught += dt; }
            else if (!near && p.Place == Place.Truck && p.Z > -3.6f && g.Phase == Phase.Drive) { near = true; Line("快到了。", "Almost there."); }
        }

        // ---------------------------------------------------------------- drawing

        void Box(Rect r, Color c)
        {
            UI.Fill(r, c);
            if (!rain) return;
            UI.Fill(new Rect(r.x, r.y, r.width, 1.5f), edge); UI.Fill(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), edge);
            UI.Fill(new Rect(r.x, r.y, 1.5f, r.height), edge); UI.Fill(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), edge);
        }

        static void Text(float x, float y, float w, float h, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft, int kind = 0, float line = 0f) => ShoulderType.Write(new Rect(x, y, w, h), text, size, c, align, kind, line);

        static string Clock(float left) { int s = Mathf.CeilToInt(Mathf.Max(0f, left)); return $"{s / 60}:{s % 60:00}"; }

        /// <param name="me">Who looks, or -1 if somebody only watches.</param>
        public void Draw(Match g, ShoulderView view, int me, bool open)
        {
            float w = UI.W, h = UI.H, side = rain ? 44f : 52f, low = rain ? 44f : 74f, top = rain ? 44f : 74f;
            var c = new Vector2(w * 0.5f, h * 0.5f);
            if (g.Phase == Phase.Over) { Over(g, w, h); Subtitle(w, h * 0.70f + 70f); return; }
            if (!open) return;
            if (me < 0)
            {
                Goal(side, top, g.Phase == Phase.Drive ? "The EMP is on the move" : "Finish it", $"Driver {Mathf.CeilToInt(g.Hero.Hp)}   Assassin {Mathf.CeilToInt(g.Killer.Hp)}", g.Phase == Phase.Drive ? Clock(g.Battery) : g.Phase == Phase.Stand ? Clock(g.Left) : "");
                Subtitle(w, h);
                return;
            }
            var p = g.P[me];
            bool drives = me == g.Driver, truck = p.Place == Place.Truck;
            var mine = blue;

            if (g.Phase == Phase.Drive) Goal(side, top, drives ? "Get the EMP out of the city" : "Kill the driver", drives ? "Keep driving until its battery is flat" : "Before the EMP's battery is flat", Clock(g.Battery));
            else if (g.Phase == Phase.Stopping) Goal(side, top, "The battery is flat", "The truck is stopping", "");
            else Goal(side, top, "Finish it", drives && p.Place == Place.Seat ? "Get out on either side" : "What you have is what is left", Clock(g.Left));

            if (truck && g.Phase != Phase.Over) Marks(g, view, p, w, h);
            Body(new Rect(side, h - low - 138f, 0f, 138f), g, p, drives, mine);
            Hotbar(g, p, drives, w - side, h - low);

            // Where they aim
            if (p.Healing <= 0f && p.Stun <= 0f && Rules.Shoots(p.Arm) && !(drives && p.Blocks && p.Place == Place.Seat))
            {
                float far = p.Arm == Arm.Shotgun ? 30f : p.Held.Guard ? 9f : 14f;
                gap = Mathf.Lerp(gap, far + p.Cool * 26f, 0.3f);
                var ring = UI.Alpha(ink, 0.9f);
                UI.Circle(c, 3f, UI.Alpha(soot, 0.6f)); UI.Circle(c, 2f, ring);
                for (int i = 0; i < 4; i++)
                {
                    float x = i == 0 ? 1f : i == 1 ? -1f : 0f, y = i == 2 ? 1f : i == 3 ? -1f : 0f;
                    var r = new Rect(c.x + x * (gap + 5f) - (x != 0f ? 5f : 1.25f), c.y + y * (gap + 5f) - (y != 0f ? 5f : 1.25f), x != 0f ? 10f : 2.5f, y != 0f ? 10f : 2.5f);
                    UI.Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), UI.Alpha(soot, 0.45f)); UI.Fill(r, ring);
                }
            }
            else if (p.Healing <= 0f) { UI.Circle(c, 3.5f, UI.Alpha(soot, 0.6f)); UI.Circle(c, 2.5f, UI.Alpha(ink, 0.8f)); }
            UI.HitMarker(c, hit, hitKind);
            foreach (var a in aches) UI.HurtArc(c, a.Way, a.Left);

            // What takes a while
            if (p.Healing > 0f) Wait(c, "Bandaging", 1f - p.Healing / Rules.PatchFor);
            else if (p.Loading > 0f) Wait(c, "Loading", 1f - p.Loading / Rules.Guns[(int)p.Arm > 3 ? 0 : (int)p.Arm].Load);
            else if (p.Leaving > 0f) Wait(c, "Getting out", p.Leaving / Rules.Leave);

            // Warnings, one at a time
            float y0 = rain ? 150f : 170f;
            bool low_ = sign > 0f && truck && p.OnRoof, blink = Mathf.Repeat(clock * 3f, 1f) < 0.7f;
            if (g.Phase == Phase.Drive && g.Speed < Rules.Limit)
            {
                Loud(new Rect(c.x - 400f, y0, 800f, 90f), "Too slow!", blink ? red : ink, 76);
                Text(c.x - 400f, y0 + 88f, 800f, 34f, $"The EMP goes off in {Mathf.CeilToInt(Mathf.Max(0f, Rules.Fuse - g.Slow))}", 30, ink, TextAnchor.MiddleCenter, 0, 2f);
            }
            else if (low_)
            {
                Loud(new Rect(c.x - 400f, y0, 800f, 90f), "Low sign!", blink ? hot : ink, 76);
                if (!p.Flat) Hint(c.x, y0 + 92f, Controls.Say("C", "B"), "Lie flat (Hold)");
            }
            else if (g.Fuse > 0f && drives && p.Place == Place.Seat) { Loud(new Rect(c.x - 400f, y0, 800f, 90f), "Charge on the hatch!", blink ? red : ink, 60); }
            else if (saysFor > 0f) Text(c.x - 500f, h * 0.61f, 1000f, 44f, says, 36, UI.Alpha(ink, saysFor / 0.4f), TextAnchor.MiddleCenter, 0, 2.5f);

            // What they can do right now
            if (drives && p.Place == Place.Seat)
            {
                if (g.Phase == Phase.Stand) Hint(c.x, h * 0.70f, Controls.OnPad ? "Left stick" : Controls.Say("A") + " / " + Controls.Say("D"), "Get out left or right");
                else if (g.Killer.Window >= 0 && taught < 14f) Reactions(p, w * 0.78f, h * 0.43f);
                if (p.Raised > 0f && p.Shield > 0f) Tag(w * 0.24f, h * 0.68f, "Clipboard", $"{Mathf.CeilToInt(p.Shield / Rules.ShieldHp * 100f)}% left");
            }
            else if (truck && g.Phase == Phase.Stand) Hint(c.x, h * 0.70f, Controls.Say("C", "B"), "Jump off");
            Subtitle(w, h);
        }

        void Loud(Rect r, string what, Color c, int size) => ShoulderType.Write(r, what, size, c, TextAnchor.MiddleCenter, 1, 3f);

        void Goal(float x, float y, string what, string more, string left)
        {
            float a = Mathf.Max(ShoulderType.Wide(what, 30), ShoulderType.Wide(more, 23)), b = left == "" ? 0f : 96f;
            Box(new Rect(x, y, a + 36f + b, 78f), back);
            Text(x + 18f, y + 9f, a, 34f, what, 30, ink); Text(x + 18f, y + 42f, a, 28f, more, 23, UI.Alpha(ink, 0.85f));
            if (left != "") Text(x + a + 26f, y, b - 4f, 78f, left, 42, soft, TextAnchor.MiddleCenter);
        }

        void Body(Rect r, Match g, Fighter p, bool drives, Color mine)
        {
            bool foot = p.Place == Place.Foot || g.Phase == Phase.Stand;
            string big = foot ? Mathf.CeilToInt(p.Hp).ToString() : Mathf.RoundToInt(g.Speed * Rules.Mph).ToString();
            string one = foot ? "health" : drives ? "mph" : "mph wind", two = foot ? "" : $"{Mathf.CeilToInt(p.Hp)} health";
            string three = foot || drives ? "" : p.Flat ? "Out of the wind" : g.Wind > 0.6f ? "Climbs slowly" : "Climbs well";
            float number = ShoulderType.Wide(big, 80), wide = Mathf.Max(number + 10f + ShoulderType.Wide(one, 26), Mathf.Max(ShoulderType.Wide(two, 26), ShoulderType.Wide(three, 26)));
            r.width = wide + 130f;
            Box(r, flash > 0f ? Color.Lerp(back, new Color(0.6f, 0.05f, 0.04f, 0.85f), flash / 0.35f) : back);
            var body = new Rect(r.x + 18f, r.y + 15f, 76f, 108f);
            float full = p.Hp / Rules.Health;
            UI.Image(body, icons[8], new Color(1f, 1f, 1f, 0.22f));
            ShoulderType.Filled(body, icons[8], full < 0.3f && Mathf.Repeat(clock * 2f, 1f) < 0.5f ? red : mine, full);
            float x = r.x + 112f;
            if (foot) { Text(x, r.y + 20f, 200f, 68f, big, 80, ink); Text(x, r.y + 92f, 200f, 28f, one, 26, UI.Alpha(ink, 0.9f)); return; }
            Text(x, r.y + 8f, 200f, 68f, big, 80, ink); Text(x + number + 10f, r.y + 36f, 200f, 30f, one, 26, UI.Alpha(ink, 0.9f));
            Text(x, r.y + 76f, 300f, 28f, two, 26, ink);
            if (three != "") Text(x, r.y + 102f, 300f, 28f, three, 24, soft); else Text(x, r.y + 102f, 300f, 28f, $"top speed {Rules.Top * Rules.Mph:0}", 24, UI.Alpha(ink, 0.7f));
        }

        void Hotbar(Match g, Fighter p, bool drives, float right, float bottom)
        {
            const float wide = 124f, gap = 10f;
            int n = drives ? 4 : 5;
            float x = right - n * wide - (n - 1) * gap, y = bottom - 112f;
            // The gamepad goes through what is in their hands with one button: it stands at the next one
            int next = (p.Slot + 1) % (drives ? 3 : 2);
            string Key(int slot) => Controls.OnPad ? slot == next ? "Y" : "" : Controls.Say((slot + 1).ToString());
            if (drives)
            {
                Slot(x, y, Key(0), 0, "Shotgun", p.Mag[0], p.Spare[0], p.Slot == 0); x += wide + gap;
                Slot(x, y, Key(1), 1, "Pistol", p.Mag[1], p.Spare[1], p.Slot == 1); x += wide + gap;
                Slot(x, y, Key(2), 2, "Bat", -1, 0, p.Slot == 2); x += wide + gap;
            }
            else
            {
                Slot(x, y, Key(0), 3, "Pistol", p.Mag[0], p.Spare[0], p.Slot == 0); x += wide + gap;
                Slot(x, y, Key(1), 4, "Knife", -1, 0, p.Slot == 1); x += wide + gap;
                Slot(x, y, Controls.Say("E", "RB"), 6, "Gas", p.Gas, 0, false); x += wide + gap;
                Slot(x, y, Controls.Say("F", "Up"), 7, "Charge", p.Charges, 0, false); x += wide + gap;
            }
            Slot(x, y, Controls.Say("Q", "LB"), 5, "Bandage", p.Bandages, 0, p.Healing > 0f);
        }

        void Slot(float x, float y, string key, int icon, string name, int many, int spare, bool on)
        {
            bool none = many == 0 && spare == 0;
            var c = on ? rain ? Color.white : soot : UI.Alpha(ink, none ? 0.4f : 1f);
            Box(new Rect(x, y, 124f, 112f), on ? hot : none ? UI.Alpha(back, back.a * 0.6f) : back);
            if (key != "")
            {
                float k = Mathf.Max(27f, ShoulderType.Wide(key, 21) + 12f);
                UI.Fill(new Rect(x + 7f, y + 7f, k, 27f), on ? rain ? Color.white : soot : UI.Alpha(ink, none ? 0.4f : 1f));
                Text(x + 7f, y + 7f, k, 27f, key, 21, on ? hot : soot, TextAnchor.MiddleCenter);
            }
            if (many >= 0)
            {
                string more = spare > 0 ? "+" + spare : "";
                float wide = more == "" ? 0f : ShoulderType.Wide(more, 20) + 2f;
                Text(x + 40f, y + 5f, 76f - wide, 30f, many.ToString(), 28, c, TextAnchor.MiddleRight);
                if (more != "") Text(x + 40f, y + 7f, 76f, 30f, more, 20, UI.Alpha(c, c.a * 0.75f), TextAnchor.MiddleRight);
            }
            UI.Image(new Rect(x + 20f, y + 37f, 84f, 40.3f), icons[icon], c);
            Text(x, y + 80f, 124f, 27f, name, 24, c, TextAnchor.MiddleCenter);
        }

        /// <summary>How far it is to each window, for whoever hangs outside.</summary>
        void Marks(Match g, ShoulderView view, Fighter p, float w, float h)
        {
            if (p.Window >= 0 || p.Healing > 0f) return;
            for (int i = 0; i < 4; i++)
            {
                var v = view.Camera.WorldToViewportPoint(view.Rig.TransformPoint(spots[i]));
                bool ahead = v.z > 0.1f;
                float x = v.x * w, y = (1f - v.y) * h;
                if (!ahead) continue;
                if (x < 60f || x > w - 60f || y < 40f || y > h - 60f) continue;
                // As the hand goes: along the truck and round it
                float s = i == 0 ? -1.7f : i == 1 ? 1.7f : 0f, z = i == 2 ? 1.2f : i == 3 ? Truck.HatchZ : 0.6f;
                float far = Mathf.Max(0f, new Vector2(z - p.Z, s - p.S).magnitude);
                UI.Circle(new Vector2(x, y), 9f, UI.Alpha(soot, 0.55f)); UI.Circle(new Vector2(x, y), 6.5f, hot); UI.Circle(new Vector2(x, y), 3f, soot);
                float up = i == 3 ? 78f : i == 2 ? 122f : 34f, across = i == 1 ? 40f : i == 0 ? -40f : 0f;
                Tag(Mathf.Clamp(x + across, 170f, w - 170f), y - up - 20f, windows[i], $"{far:0} m");
            }
        }

        void Tag(float x, float y, string what, string more)
        {
            float a = ShoulderType.Wide(what, 26), b = ShoulderType.Wide(more, 26);
            var r = new Rect(x - (a + b + 34f) * 0.5f, y, a + b + 34f, 40f);
            Box(r, back);
            Text(r.x + 13f, r.y, a, 40f, what, 26, ink); Text(r.x + 21f + a, r.y, b, 40f, more, 26, soft);
        }

        void Hint(float x, float y, string key, string what)
        {
            float k = Mathf.Max(36f, ShoulderType.Wide(key, 24) + 20f), a = ShoulderType.Wide(what, 27), wide = k + a + 34f;
            Row(x - wide * 0.5f, y, key, what);
        }

        void Row(float x, float y, string key, string what)
        {
            float k = Mathf.Max(36f, ShoulderType.Wide(key, 24) + 20f), a = ShoulderType.Wide(what, 27);
            Box(new Rect(x, y, k + a + 34f, 52f), back);
            UI.Fill(new Rect(x + 9f, y + 8f, k, 36f), ink);
            Text(x + 9f, y + 8f, k, 36f, key, 24, soot, TextAnchor.MiddleCenter); Text(x + k + 20f, y, a + 10f, 52f, what, 27, ink);
        }

        /// <summary>What the driver can do about somebody at the window.</summary>
        void Reactions(Fighter p, float x, float y)
        {
            string way = Controls.OnPad ? "Stick " : "";
            Row(x, y, "Hold " + Controls.Say("Space", "A"), "and push");
            Row(x, y + 60f, way + Controls.Say("S", "down"), "Duck");
            Row(x, y + 120f, way + (Controls.OnPad ? "aside" : Controls.Say("A") + " / " + Controls.Say("D")), "Lean away");
            if (p.Shield > 0f) Row(x, y + 180f, "Hold " + Controls.Say("Right click", "LT"), "Clipboard");
        }

        void Wait(Vector2 c, string what, float part)
        {
            var r = new Rect(c.x - 90f, c.y + 92f, 180f, 8f);
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), back); UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(part), r.height), hot);
            Text(c.x - 200f, c.y + 54f, 400f, 32f, what, 28, ink, TextAnchor.MiddleCenter, 0, 2f);
        }

        void Subtitle(float w, float h)
        {
            if (saidFor <= 0f) return;
            float a = Mathf.Clamp01(saidFor / 0.25f);
            Text(0f, h - 196f, w, 56f, inOther, 46, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, 2, 2.5f);
            Text(0f, h - 140f, w, 44f, said, 38, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, 3, 2.5f);
        }

        void Over(Match g, float w, float h)
        {
            float a = Mathf.Clamp01((ended - 0.5f) / 0.3f);
            if (a <= 0f) return;
            bool both = g.Why == End.Driver && g.Winner < 0;
            string what = both ? "Both are dead" : g.Why == End.Driver ? "The driver is dead" : g.Why == End.Assassin ? "The assassin is dead" : g.Why == End.Emp ? "The EMP went off" : "Out of time";
            string more = both ? "Nobody is left to tell it" : g.Why == End.Driver ? "Nobody is at the wheel" : g.Why == End.Assassin ? "The city keeps its lights" : g.Why == End.Emp ? "The truck got too slow" : "Whoever is hurt less wins";
            Text(0f, h * 0.70f, w, 100f, what, 92, UI.Alpha(ink, a), TextAnchor.MiddleCenter, 1, 3.5f);
            Text(0f, h * 0.70f + 104f, w, 42f, more, 36, UI.Alpha(soft, a), TextAnchor.MiddleCenter, 0, 2.5f);
        }
    }
}
