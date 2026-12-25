using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// What is on the operator's monitor: a map of the ship in 320 by 240 dots that can only be more or less bright. It's
    /// drawn dot by dot, a few times a second, and lingers the way phosphor does. DeadAirScreen.shader makes glass of it.
    /// </summary>
    public sealed class CrtPicture
    {
        const int Wide = Scope.Wide, High = Scope.High;
        const float Frame = 1f / 24f;

        /// <summary>How bright each dot is, bottom row first, as a texture wants it.</summary>
        public readonly byte[] Dots = new byte[Wide * High];
        readonly float[] now = new float[Wide * High], glow = new float[Wide * High];
        float wait, denied, clicked;
        string said = "";
        float saidLeft;
        readonly System.Random luck = new System.Random(5);

        // ---------------------------------------------------------------- pens

        void Dot(int x, int y, float v)
        {
            if (x < 0 || y < 0 || x >= Wide || y >= High) return;
            int i = x + (High - 1 - y) * Wide;
            if (now[i] < v) now[i] = v;
        }

        void Box(int x, int y, int w, int h, float v) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Dot(x + i, y + j, v); }
        void Clear(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (i >= 0 && j >= 0 && i < Wide && j < High) now[i + (High - 1 - j) * Wide] = 0f; }
        void Frame_(int x, int y, int w, int h, float v) { Box(x, y, w, 1, v); Box(x, y + h - 1, w, 1, v); Box(x, y, 1, h, v); Box(x + w - 1, y, 1, h, v); }

        void Line(Vector2 a, Vector2 b, float v)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
            for (int i = 0; i <= steps; i++) { var p = Vector2.Lerp(a, b, i / (float)steps); Dot(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), v); }
        }

        void Ring(Vector2 c, float r, float v)
        {
            int n = Mathf.Max(8, Mathf.CeilToInt(r * 6f));
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; Dot(Mathf.RoundToInt(c.x + Mathf.Cos(a) * r), Mathf.RoundToInt(c.y + Mathf.Sin(a) * r), v); }
        }

        void Disc(Vector2 c, float r, float v)
        {
            for (int y = -Mathf.CeilToInt(r); y <= r + 1; y++) for (int x = -Mathf.CeilToInt(r); x <= r + 1; x++) if (x * x + y * y <= r * r + 0.5f) Dot(Mathf.RoundToInt(c.x) + x, Mathf.RoundToInt(c.y) + y, v);
        }

        // Five columns for each sign from ' ' to '_', the lowest bit at the top.
        const string Signs = "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649562050" + "0008070300" + "001C224100" + "0041221C00" + "2A1C7F1C2A" + "08083E0808" + "0080703000" + "0808080808" + "0000606000" + "2010080402"
            + "3E5149453E" + "00427F4000" + "7249494946" + "2141494D33" + "1814127F10" + "2745454539" + "3C4A494931" + "4121110907" + "3649494936" + "464949291E" + "0000140000" + "0040340000" + "0008142241" + "1414141414" + "0041221408" + "0201590906"
            + "3E415D594E" + "7C1211127C" + "7F49494936" + "3E41414122" + "7F4141413E" + "7F49494941" + "7F09090901" + "3E41415173" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F021C027F" + "7F0408107F" + "3E4141413E"
            + "7F09090906" + "3E4151215E" + "7F09192946" + "2649494932" + "03017F0103" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0304780403" + "6159494D43" + "007F414141" + "0204081020" + "004141417F" + "0402010204" + "4040404040";
        static byte[] signs;

        static void Read()
        {
            signs = new byte[Signs.Length / 2];
            for (int i = 0; i < signs.Length; i++) signs[i] = System.Convert.ToByte(Signs.Substring(i * 2, 2), 16);
        }

        /// <summary>Capitals, five dots by seven, one apart. big: how many dots to each of those. turned: light behind, letters dark.</summary>
        void Write(int x, int y, string text, float v, int big = 1, bool turned = false)
        {
            if (signs == null) Read();
            if (turned) Box(x - 2, y - 2, text.Length * 6 * big + 3, 7 * big + 4, v);
            foreach (char raw in text)
            {
                int c = char.ToUpperInvariant(raw) - ' ';
                if (c >= 0 && c * 5 + 5 <= signs.Length)
                    for (int col = 0; col < 5; col++)
                        for (int row = 0; row < 7; row++)
                        {
                            if ((signs[c * 5 + col] >> row & 1) == 0) continue;
                            if (turned) Clear(x + col * big, y + row * big, big, big); else Box(x + col * big, y + row * big, big, big, v);
                        }
                x += 6 * big;
            }
        }

        void Middle(int x, int y, string text, float v, int big = 1, bool turned = false) => Write(x - text.Length * 3 * big, y, text, v, big, turned);

        // ---------------------------------------------------------------- the map

        /// <summary>Room names that fit.</summary>
        static readonly string[] Short = { "ENGINE", "", "", "BRIDGE", "CARGO", "HYDRO", "SHUTTLE", "QTRS", "LIFE", "DISPOSL", "MEDBAY", "EVA" };

        public static string Name(int device)
        {
            if (device < Ship.Gaps) return (Ship.AllGaps[device].Vent ? "VENT " : "DOOR ") + (device + 1).ToString("00");
            var r = Ship.AllRooms[device - Ship.Gaps];
            return (r.Airlock ? "AIRLOCK " : "STEAM ") + r.Name;
        }

        public void React(Moment m)
        {
            if (m.Kind == Happening.Denied) { denied = 0.5f; }
            if (m.Kind == Happening.DoorShut || m.Kind == Happening.DoorOpen || m.Kind == Happening.Steam || m.Kind == Happening.Klaxon) clicked = 0.25f;
            string word = m.Kind == Happening.Forced ? Name((int)m.What) + " FORCED - JAMMED OPEN" : m.Kind == Happening.WrongRoom ? "CONTROL " + ((int)m.What + 1) + " BREACHED" : m.Kind == Happening.Crushed ? "OBSTRUCTION IN " + Name((int)m.What) : m.Kind == Happening.Patched ? "LOCKER OPENED - " + Ship.AllRooms[Ship.RoomAt(m.At)].Name : null;
            if (word != null) { said = word; saidLeft = 3.5f; }
        }

        /// <summary>cursor: where the operator has it, which online is ahead of the state. Returns true when the picture has changed.</summary>
        public bool Draw(DeadAirState s, Vector2 cursor, float dt)
        {
            denied = Mathf.Max(0f, denied - dt); clicked = Mathf.Max(0f, clicked - dt); saidLeft = Mathf.Max(0f, saidLeft - dt);
            if ((wait -= dt) > 0f) return false;
            float past = Frame - wait;
            wait = Mathf.Max(0f, wait + Frame);
            System.Array.Clear(now, 0, now.Length);
            if (s.Blackout > 0f) Restart(s); else { Deck(s); Panel(s, cursor); Contact(s); Cursor(s, cursor); }
            float stay = Mathf.Exp(-past * 7.5f);
            for (int i = 0; i < now.Length; i++)
            {
                glow[i] = Mathf.Max(now[i], glow[i] * stay);
                Dots[i] = (byte)(Mathf.Clamp01(glow[i]) * 255f);
            }
            return true;
        }

        /// <summary>The power is gone, and it takes its time coming back.</summary>
        void Restart(DeadAirState s)
        {
            float t = Rules.BlackoutTime - s.Blackout;
            if (t < 0.5f) { int h = Mathf.Max(1, Mathf.RoundToInt(3f * (1f - t * 2f))); Box(Mathf.RoundToInt(160f * t * 2f), 119, Mathf.RoundToInt(320f * (1f - t * 2f)), h, 1f - t); return; }
            string[] lines = { "KESTREL 2000 SYSTEM ROM V1.3", "(C) 1979 HALDEN HEAVY INDUSTRIES", "", "POWER FAILURE - ALL DOORS RELEASED", "", "MEMORY 64K ........ OK", "REACTOR LINK ...... OK", "DOOR BUS .......... WAIT" };
            for (int i = 0; i < lines.Length && t > 0.7f + i * 0.35f; i++) Write(28, 40 + i * 13, lines[i], i == 3 ? 0.95f : 0.62f);
            Frame_(28, 176, 264, 12, 0.6f);
            Box(31, 179, Mathf.RoundToInt(258f * Mathf.Clamp01(t / Rules.BlackoutTime)), 6, 0.85f);
        }

        static bool Blink(float t, float hz) => t * hz % 1f < 0.5f;

        void Deck(DeadAirState s)
        {
            for (int i = 0; i < Ship.Rooms; i++)
            {
                var r = Ship.AllRooms[i];
                Vector2 a = Scope.Pixel(new Vector2(r.Low.x, r.High.y)), b = Scope.Pixel(new Vector2(r.High.x, r.Low.y));
                int x = Mathf.RoundToInt(a.x), y = Mathf.RoundToInt(a.y), w = Mathf.RoundToInt(b.x) - x + 1, h = Mathf.RoundToInt(b.y) - y + 1;
                // No light: hatched. No air: dots dying out. Steam: waves.
                if (s.Dark[i] > 0f) for (int j = 1; j < h; j++) for (int k = 1; k < w; k++) if ((k + j) % 6 == 0) Dot(x + k, y + j, 0.17f);
                if (s.Air[i] < 0.9f) for (int j = 2; j < h; j += 4) for (int k = 2; k < w; k += 4) if (luck.NextDouble() > s.Air[i]) Dot(x + k + luck.Next(2), y + j + luck.Next(2), 0.42f);
                if (s.Steam[i] > 0f) for (int j = 3; j < h - 1; j += 5) for (int k = 2; k < w - 1; k++) if ((k + (int)(s.Time * 20f)) % 14 < 9) Dot(x + k, y + j + Mathf.RoundToInt(Mathf.Sin(k * 0.55f + s.Time * 7f) * 1.4f), 0.55f);
                Frame_(x, y, w, h, 0.42f);
                if (Short[i].Length > 0 && !(s.Klaxon[i] > 0f && Blink(s.Time, 6f))) Middle(x + w / 2 + 1, y + 5, Short[i], 0.34f);
            }
            // The control rooms, and the one that this is.
            for (int i = 0; i < Ship.Booths; i++)
            {
                var o = Ship.AllBooths[i];
                Vector2 a = Scope.Pixel(new Vector2(o.Low.x, o.High.y)), b = Scope.Pixel(new Vector2(o.High.x, o.Low.y));
                int x = Mathf.RoundToInt(a.x), y = Mathf.RoundToInt(a.y), w = Mathf.RoundToInt(b.x) - x + 1, h = Mathf.RoundToInt(b.y) - y + 1;
                Frame_(x, y, w, h, i == s.Lair ? 0.8f : 0.36f);
                bool worried = s.Cranked[i] > 0f && !DeadAirState.Has(s.Opened, i);
                if (worried && Blink(s.Time, 5f)) Box(x + 2, y + 2, w - 4, h - 4, 0.9f);
                else if (i == s.Lair) Middle(x + w / 2 + 1, y + h / 2 - 3, "YOU", 0.85f);
                else if (DeadAirState.Has(s.Opened, i)) { Line(new Vector2(x + 4, y + 4), new Vector2(x + w - 5, y + h - 5), 0.3f); Line(new Vector2(x + 4, y + h - 5), new Vector2(x + w - 5, y + 4), 0.3f); }
            }
            foreach (var k in Ship.AllLockers) { var p = Scope.Pixel(k.At); int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y); if (!DeadAirState.Has(s.Used, System.Array.IndexOf(Ship.AllLockers, k))) { Box(x - 2, y, 5, 1, 0.5f); Box(x, y - 2, 1, 5, 0.5f); } }
            for (int i = 0; i < Ship.Gaps; i++) Gap(s, i);
            for (int i = 0; i < Ship.Rooms; i++) Trap(s, i);
        }

        void Gap(DeadAirState s, int i)
        {
            var g = Ship.AllGaps[i];
            var p = Scope.Pixel(g.At);
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y), half = Mathf.RoundToInt(g.Half * Scope.PerMetre);
            bool want = DeadAirState.Has(s.Want, i), jammed = s.Jam[i] > 0f, forcing = s.Working == i;
            // The wall stops for it.
            if (g.Across) Clear(x, y - half, 1, half * 2 + 1); else Clear(x - half, y, half * 2 + 1, 1);
            void Bar(int off, int thick, float v) { if (g.Across) Box(x - thick / 2, y + off, thick, 1, v); else Box(x + off, y - thick / 2, 1, thick, v); }
            Bar(-half - 1, 5, 0.8f); Bar(half + 1, 5, 0.8f);
            if (jammed) { if (Blink(s.Time, 2.5f)) { Line(new Vector2(x - 3, y - 3), new Vector2(x + 3, y + 3), 0.75f); Line(new Vector2(x - 3, y + 3), new Vector2(x + 3, y - 3), 0.75f); } return; }
            if (!want) { if (g.Vent) for (int k = -half; k <= half; k += 2) Bar(k, 1, 0.5f); return; }
            if (forcing && Blink(s.Time, 9f)) return;
            for (int k = -half; k <= half; k++) Bar(k, 3, 1f);
        }

        void Trap(DeadAirState s, int i)
        {
            var r = Ship.AllRooms[i];
            var p = Scope.Pixel(r.Trap);
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            bool ready = s.Wait[i] <= 0f;
            float v = ready ? 0.85f : 0.3f;
            if (r.Airlock)
            {
                int way = r.Trap.y > 0f ? -1 : 1, wide = Mathf.RoundToInt(Ship.AirlockHalf * Scope.PerMetre);
                bool open = s.Outer[i] > 0.1f, warn = s.Klaxon[i] > 0f;
                Clear(x - wide, y, wide * 2 + 1, 1);
                Box(x - wide - 1, y - 2, 1, 5, 0.8f); Box(x + wide + 1, y - 2, 1, 5, 0.8f);
                if (!open) Box(x - wide, y - 1, wide * 2 + 1, 3, warn && Blink(s.Time, 8f) ? 0.1f : v);
                if (open) for (int k = -1; k <= 1; k++) for (int n = 0; n < 9; n++) if ((n + (int)(s.Time * 26f)) % 5 < 2) Dot(x + k * 5, y - way * 6 + way * n * 2, 0.95f);
                // An arrow out, or how long until it can be used again.
                if (!open && ready) for (int n = 0; n < 4; n++) Box(x - 3 + n, y + way * (4 + n) , 7 - n * 2, 1, 0.8f);
                if (!ready) Box(x - wide, y + way * 5, Mathf.RoundToInt((wide * 2 + 1) * (1f - s.Wait[i] / Rules.AirlockWait)), 1, 0.7f);
                return;
            }
            Ring(new Vector2(x, y), 5f, v);
            if (ready) for (int k = -1; k <= 1; k++) for (int n = -2; n <= 2; n++) Dot(x + k * 2 + (n & 1), y + n, 0.8f);
            else for (int n = 0; n < 7; n++) if (n < 7f * (1f - s.Wait[i] / Rules.SteamWait)) Box(x - 2, y + 3 - n, 5, 1, 0.45f);
        }

        /// <summary>Where they were when the beam last came by.</summary>
        void Contact(DeadAirState s)
        {
            float done = Mathf.Clamp01(s.SweepAge / Rules.SweepSeconds);
            int bar = 14 + Mathf.RoundToInt(292f * done);
            for (int k = 0; k < 12; k++) Box(bar - k, 24, 1, 184, 0.16f * (1f - k / 12f));
            if (s.Sweeps == 0) return;
            var p = Scope.Pixel(s.DotAt);
            float fresh = Mathf.Exp(-s.SweepAge * 1.1f);
            if (s.SweepAge < 0.55f) Ring(p, 3f + s.SweepAge * 34f, 0.9f * (1f - s.SweepAge / 0.55f));
            // Nothing may be drawn over it: it's all there is to go by.
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            Clear(x - 5, y - 5, 11, 11);
            Disc(p, 3f, 0.72f + 0.28f * fresh);
            if (s.SweepAge > 0.6f) { string age = "-" + s.SweepAge.ToString("0.0"); Clear(x + 7, y - 10, 25, 9); Write(x + 8, y - 9, age, 0.7f); }
        }

        void Panel(DeadAirState s, Vector2 cursor)
        {
            Write(14, 9, "KESTREL DECK A", 0.5f);
            int left = Mathf.Max(0, Mathf.CeilToInt(s.Clock));
            if (left > 30 || Blink(s.Time, 2f)) Write(254, 9, (left / 60) + ":" + (left % 60).ToString("00") + " ETA", left > 30 ? 0.6f : 1f);
            if (saidLeft > 0f) Middle(163, 9 + 13, said, 0.9f, 1, Blink(saidLeft, 3f));

            // Power: everything costs some, and shut doors keep on costing.
            int doors = 0;
            for (int i = 0; i < Ship.Gaps; i++) if (DeadAirState.Has(s.Want, i)) doors++;
            bool low = s.Power < 18f, sinking = doors * Rules.ShutDrain > Rules.PowerGain;
            Write(14, 212, "POWER", low && Blink(s.Time, 4f) ? 0.2f : 0.7f);
            Frame_(48, 211, 130, 9, 0.6f);
            int full = Mathf.RoundToInt(126f * s.Power / 100f);
            for (int k = 0; k < full; k++) if (k % 4 != 3) Box(50 + k, 213, 1, 5, low ? 0.95f : 0.75f);
            Write(184, 212, Mathf.RoundToInt(s.Power).ToString("00") + (sinking ? " FALLING" : ""), sinking && Blink(s.Time, 3f) ? 0.95f : 0.65f);
            Write(254, 212, "SHUT " + doors.ToString("00"), doors > 6 ? 0.95f : 0.5f);

            int device = Scope.Under(cursor), room = Scope.RoomUnder(cursor);
            string what = "", cost = "";
            float price = 0f;
            if (device >= 0 && device < Ship.Gaps)
            {
                bool shut = DeadAirState.Has(s.Want, device);
                what = Name(device) + (s.Jam[device] > 0f ? "  JAMMED" : shut ? "  SHUT" : "  OPEN");
                if (s.Jam[device] <= 0f) { cost = shut ? "TO OPEN: FREE" : "TO SHUT: "; price = shut ? 0f : Rules.DoorCost; }
            }
            else if (device >= 0)
            {
                int r = device - Ship.Gaps;
                bool lockIt = Ship.AllRooms[r].Airlock;
                what = Name(device);
                if (s.Wait[r] > 0f) cost = "READY IN " + Mathf.CeilToInt(s.Wait[r]); else { cost = lockIt ? "TO BLOW: " : "TO FIRE: "; price = lockIt ? Rules.AirlockCost : Rules.SteamCost; }
            }
            else if (room >= 0) { what = Ship.AllRooms[room].Name; cost = s.Dark[room] > 0f ? "DARK " + Mathf.CeilToInt(s.Dark[room]) : "AIR " + Mathf.RoundToInt(s.Air[room] * 100f) + "%"; }
            if (price > 0f) cost += price.ToString("0") + (s.Power < price ? " NO POWER" : " POWER");
            if (what.Length > 0) Write(14, 225, "> " + what, denied > 0f && Blink(denied, 8f) ? 0.2f : 0.95f);
            if (cost.Length > 0) Write(312 - cost.Length * 6, 225, cost, s.Power < price && Blink(s.Time, 4f) ? 0.4f : 0.85f);
        }

        void Cursor(DeadAirState s, Vector2 at)
        {
            int x = Mathf.RoundToInt(at.x), y = Mathf.RoundToInt(at.y);
            foreach (int d in new[] { -6, -5, -4, -3, 3, 4, 5, 6 }) { Dot(x + d, y, 1f); Dot(x, y + d, 1f); }
            int device = Scope.Under(at);
            if (device < 0) return;
            var p = Scope.Pixel(Ship.DeviceAt(device));
            int r = clicked > 0f ? 7 : 10, cx = Mathf.RoundToInt(p.x), cy = Mathf.RoundToInt(p.y);
            float v = denied > 0f && Blink(denied, 8f) ? 0.2f : 1f;
            for (int k = 0; k < 4; k++)
            {
                int sx = k % 2 == 0 ? -1 : 1, sy = k < 2 ? -1 : 1;
                for (int n = 0; n < 4; n++) { Dot(cx + sx * (r - n), cy + sy * r, v); Dot(cx + sx * r, cy + sy * (r - n), v); }
            }
        }

        // ---------------------------------------------------------------- dead terminals

        /// <summary>In the wrong control room there's only the ship's radio, telling how far away the one in use is.</summary>
        public static byte[] Dead(int booth, int metres)
        {
            var p = new CrtPicture();
            p.Frame_(20, 30, 280, 176, 0.4f); p.Frame_(23, 33, 274, 170, 0.25f);
            p.Middle(163, 48, "CONTROL " + (booth + 1) + " - UNMANNED", 0.6f);
            p.Middle(163, 78, "CARRIER SIGNAL", 0.7f, 2);
            p.Middle(166, 108, metres + " M", 1f, 6);
            p.Middle(163, 176, "TO THE TERMINAL IN USE", 0.6f);
            for (int i = 0; i < p.now.Length; i++) p.Dots[i] = (byte)(p.now[i] * 255f);
            return p.Dots;
        }
    }
}
