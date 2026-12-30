using System;
using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// What is written over it all. In each player's own part of the screen: what the cutter points at, the way home, to the rival
    /// and to the nugget, fuel, suit, charges and what is on the line, and what is wrong right now. Along the top, both silos.
    /// </summary>
    public sealed class ClaimHud
    {
        static readonly Color Back = new Color(0f, 0f, 0f, 0.5f), Sky = new Color(0.62f, 0.9f, 1f), Hot = new Color(1f, 0.55f, 0.2f);
        static Texture2D ring, corner, arrow, diamond, gem, bomb, house;

        readonly float[] shown = new float[2], seen = new float[2], fuel = { 100f, 100f };

        public ClaimHud()
        {
            if (ring != null) return;
            float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - r; }
            float Box(Vector2 p, Vector2 half, float r) { var d = new Vector2(Mathf.Abs(p.x) - half.x + r, Mathf.Abs(p.y) - half.y + r); return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r; }
            ring = Shape(128, p => Mathf.Abs(p.magnitude - 0.88f) - 0.05f);
            corner = Shape(64, p => Mathf.Min(Seg(p, new Vector2(-0.8f, 0.8f), new Vector2(0.4f, 0.8f), 0.13f), Seg(p, new Vector2(-0.8f, 0.8f), new Vector2(-0.8f, -0.4f), 0.13f)));
            arrow = Shape(96, p => Mathf.Min(Seg(p, new Vector2(-0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f), Seg(p, new Vector2(0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f)));
            diamond = Shape(128, p => Mathf.Abs((Mathf.Abs(p.x) + Mathf.Abs(p.y)) * 0.7071f - 0.6f) - 0.06f);
            // A lump with six corners
            gem = Shape(96, p => Mathf.Max(Mathf.Abs(p.x) * 0.9f + Mathf.Abs(p.y) * 0.45f, Mathf.Abs(p.y)) - 0.72f);
            bomb = Shape(96, p => Mathf.Min(Mathf.Min(Box(p - new Vector2(0f, -0.08f), new Vector2(0.52f, 0.36f), 0.12f), (p - new Vector2(0f, 0.42f)).magnitude - 0.18f), Mathf.Min(Seg(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(0.5f, 0.1f), new Vector2(0.82f, -0.2f), 0.07f), Seg(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(0.82f, -0.2f), new Vector2(0.78f, -0.6f), 0.07f))));
            house = Shape(96, p => Mathf.Min(Box(p - new Vector2(0f, -0.3f), new Vector2(0.5f, 0.42f), 0.05f), Mathf.Max(-p.y + 0.02f, (Mathf.Abs(p.x) + p.y * 0.95f - 0.78f) * 0.72f)));
        }

        /// <summary>A white picture of whatever `inside` is below zero for; -1 to 1 both ways, up is up.</summary>
        static Texture2D Shape(int n, Func<Vector2, float> inside)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - inside(new Vector2((x + 0.5f) * 2f / n - 1f, (y + 0.5f) * 2f / n - 1f)) * n * 0.5f)));
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public void Reset() { for (int p = 0; p < 2; p++) { shown[p] = seen[p] = 0f; fuel[p] = 100f; } }

        public void Tick(Dig d, ClaimView view, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                shown[p] = Mathf.MoveTowards(shown[p], d.Ships[p].Score, dt * Mathf.Max(6f, Mathf.Abs(shown[p] - d.Ships[p].Score) * 4f));
                fuel[p] = Mathf.MoveTowards(fuel[p], d.M[p].Fuel, dt * 80f);
                // The other one is marked only as long as they can be seen: behind a rock, nobody knows
                Vector3 a = view.Eye(p).transform.position, b = view.Miners[1 - p].At;
                bool there = (a - b).magnitude < 130f && d.Field.Clear(a, b, d.Time);
                seen[p] = Mathf.MoveTowards(seen[p], there ? 1f : 0f, dt * (there ? 5f : 0.8f));
            }
        }

        // ---------------------------------------------------------------- small helpers

        static void Put(Texture t, Vector2 at, float size, Color c) => UI.Image(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), t, c);

        /// <summary>The same, turned clockwise by so many degrees. `left` is where the group it is drawn in starts: GUI.matrix counts from the edge of the screen.</summary>
        static void Put(Texture t, Vector2 at, float size, Color c, float turn, float left)
        {
            var was = GUI.matrix;
            var pivot = new Vector2(at.x + left, at.y);
            GUI.matrix = was * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, turn), Vector3.one) * Matrix4x4.Translate(-pivot);
            Put(t, at, size, c);
            GUI.matrix = was;
        }

        /// <summary>Where something is on the screen. False if it is behind the eye.</summary>
        static bool Spot(Camera eye, Vector3 world, float left, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale - left, (Screen.height - p.y) / UI.Scale);
            return p.z > 0.5f;
        }

        static string Key(string keys, string pad) => Controls.Say(keys, pad);

        static void Shout(Rect r, float y, string s, Color c, int size, float speed = 20f) => UI.Text(new Rect(r.x, y, r.width, size * 1.4f), s, Mathf.RoundToInt(size * (1f + 0.05f * UI.Pulse(speed))), Color.Lerp(c, Color.white, 0.45f * UI.Pulse(speed)), TextAnchor.MiddleCenter, true, 3);

        static void Bar(Rect r, float full, Color c)
        {
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Back);
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(full), r.height), c);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Dig d, ClaimView view, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                DrawOwn(d, view, p, new Rect(0f, 0f, r.width, r.height), r.x, open);
            }
            DrawSilos(d, view, w);
        }

        /// <summary>How full both silos are, on either side of the scoreboard: it reaches up to 310 from the middle.</summary>
        void DrawSilos(Dig d, ClaimView view, float w)
        {
            float near = 340f, y = 16f, room = w / 2f - near - 16f;
            bool under = room < 250f; // under the score and beside the clock in a narrow window
            if (under) { near = 100f; y = 100f; room = w / 2f - near - 16f; }
            float wide = Mathf.Min(330f, room);
            for (int p = 0; p < 2; p++)
            {
                var r = new Rect(p == 0 ? w / 2f - near - wide : w / 2f + near, y, wide, 66f);
                bool alarm = d.Ships[p].Alarm > 0f, robbed = view.SinceRobbed[p] < 0.9f;
                UI.Panel(r, robbed || alarm ? Color.Lerp(UI.Dark, UI.Danger, 0.5f * UI.Pulse(18f)) : UI.Dark);
                float fresh = Mathf.Clamp01(1f - view.SinceBank[p] / 0.4f);
                var c = ClaimLook.Of(p);
                var count = new Rect(p == 0 ? r.xMax - 84f : r.x + 4f, r.y, 80f, r.height);
                UI.Text(count, d.Ships[p].Score.ToString(), Mathf.RoundToInt(44f * (1f + 0.25f * fresh)), Color.Lerp(Color.white, ClaimLook.Gold, fresh), TextAnchor.MiddleCenter, true, 2);
                // Ten cells, as on the ship; it fills towards the middle
                float each = (wide - 98f) / 10f, cell = each - 1.6f;
                for (int k = 0; k < 10; k++)
                {
                    float full = Mathf.Clamp01(shown[p] / Rules.Goal * 10f - k), x = p == 0 ? r.x + 14f + k * each : r.xMax - 14f - cell - k * each;
                    UI.Fill(new Rect(x, r.y + 15f, cell, 36f), new Color(1f, 1f, 1f, 0.09f));
                    if (full > 0f) UI.Fill(new Rect(p == 0 ? x : x + cell * (1f - full), r.y + 15f, cell * full, 36f), Color.Lerp(c, Color.white, 0.6f * fresh));
                }
            }
            if (view.SinceRush < 4.5f)
            {
                float t = view.SinceRush, a = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((4.5f - t) * 2f), down = under ? 28f : 0f;
                UI.Text(new Rect(0f, 144f + down, w, 84f), "GOLD RUSH!", Mathf.RoundToInt(62f * (1f + 0.5f * Mathf.Exp(-t * 9f))), UI.Alpha(ClaimLook.Gold, a), TextAnchor.MiddleCenter, true, 4);
                UI.Text(new Rect(0f, 218f + down, w, 40f), "A nugget worth 10 is coming down in the middle", 26, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
            }
        }

        void DrawOwn(Dig d, ClaimView view, int p, Rect r, float left, bool open)
        {
            var me = d.M[p];
            var eye = view.Eye(p);
            float hurt = Mathf.Clamp01(1f - view.SinceHurt[p] / 0.4f) * 0.3f, hot = me.Awake && me.Heat > 0.4f ? (me.Heat - 0.4f) * (0.5f + 0.3f * UI.Pulse(12f)) : 0f;
            if (hurt > 0f || hot > 0f) UI.Vignette(r, new Color(0.95f, 0.22f, 0.03f, Mathf.Max(hurt, hot)));
            if (open && !d.Over)
            {
                Marks(d, view, p, eye, r, left);
                if (me.Awake) { Cross(d, view, p, eye, r, left); Warn(d, view, p, r); }
                else
                {
                    UI.Fill(r, new Color(0f, 0f, 0f, 0.28f));
                    UI.Text(new Rect(r.x, 400f, r.width, 90f), "SUIT DOWN", 76, UI.Danger, TextAnchor.MiddleCenter, true, 4);
                    Bar(new Rect(r.center.x - 130f, 500f, 260f, 14f), 1f - me.Dazed / Rules.DazedFor, Sky);
                }
            }
            if (open) { Pops(d, view, p, r); Dials(d, view, p, r); }
        }

        /// <summary>What the cutter points at, and how far it is through.</summary>
        void Cross(Dig d, ClaimView view, int p, Camera eye, Rect r, float left)
        {
            var me = d.M[p];
            var at = r.center;
            string says = null; float through = 0f; var c = Color.white; bool takes = false;
            string cut = Key("click", "RT"), draw = Key("right click", "LT");
            switch (me.Target)
            {
                case Aim.Vein:
                    int kind = (int)d.Field.Veins[me.Which].Kind;
                    c = ClaimLook.Ores[kind]; takes = true;
                    says = ClaimLook.Names[kind] + "  +" + Rules.Worth[kind];
                    through = Mathf.Max(0f, d.Left[me.Which]) % 1f;
                    break;
                case Aim.Loose:
                    var piece = d.Pieces[me.Which];
                    c = ClaimLook.Ores[(int)piece.Kind];
                    bool stable = piece.Kind != Ore.Crystal, near = (piece.Pos - me.Pos).magnitude < Rules.PullReach;
                    if (piece.On == 1 - p) { says = "Blow it up"; takes = true; c = UI.Danger; }
                    else says = ClaimLook.Names[(int)piece.Kind] + "  +" + piece.Worth + (near ? "  (" + draw + " to draw it in)" : "") + (stable ? "" : "\nDon't shoot it!");
                    break;
                case Aim.Line: c = UI.Danger; takes = true; says = "Cut their line"; through = me.LineCut / Rules.LineTime; break;
                case Aim.Rival:
                    takes = d.M[1 - p].Safe <= 0f && d.M[1 - p].Awake; c = takes ? UI.Danger : UI.Muted;
                    says = takes ? "Burn their suit" : d.M[1 - p].Awake ? "Can't be hurt yet" : "Out cold"; through = takes ? d.M[1 - p].Heat : 0f;
                    break;
                case Aim.Hatch: c = Hot; takes = true; says = "Burn their silo open"; through = d.Ships[1 - p].Hatch; break;
                case Aim.Charge: c = ClaimLook.Of(d.Charges[me.Which].Who); takes = true; says = d.Charges[me.Which].Who == p ? "Set it off" : "Blow it up from here"; break;
            }
            if (me.Drawing >= 0) { c = Sky; says = ClaimLook.Names[(int)d.Pieces[me.Drawing].Kind]; }
            float size = takes ? 17f : 22f, open = me.Cutting ? 3f : 0f;
            for (int k = 0; k < 4; k++) Put(corner, at + new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f) * (size + open), 8f, UI.Alpha(c, takes ? 1f : 0.75f), k * 90f, left);
            UI.Circle(at, 2.6f, UI.Alpha(c, 0.95f));
            if (view.SinceHit[p] < 0.12f) UI.HitMarker(at, 0.12f - view.SinceHit[p], 1f);
            if (says != null && (me.Target != Aim.Vein || through <= 0.001f || me.Cutting)) UI.Text(new Rect(at.x - 260f, at.y + 40f, 520f, 62f), says, 21, Color.Lerp(c, Color.white, 0.35f), TextAnchor.UpperCenter, true, 2);
            if (through > 0.002f) Bar(new Rect(at.x - 48f, at.y + 30f, 96f, 7f), through, c);
        }

        /// <summary>Something out there: on it if it can be seen, and an arrow at the edge if it can't.</summary>
        void Mark(Camera eye, Vector3 world, Rect r, float left, Texture sign, float size, Color c, string says, float a, bool always = true)
        {
            bool front = Spot(eye, world, left, out var at);
            const float edge = 58f;
            if (front && at.x > r.x + edge && at.x < r.xMax - edge && at.y > 110f && at.y < r.yMax - 130f)
            {
                Put(sign, at, size + 2f, new Color(0f, 0f, 0f, 0.4f * a));
                Put(sign, at, size, UI.Alpha(c, a));
                if (says != null) UI.Text(new Rect(at.x - 90f, at.y + size + 1f, 180f, 26f), says, 18, UI.Alpha(c, a), TextAnchor.UpperCenter, true, 1);
                return;
            }
            if (!always) return;
            Vector3 own = eye.transform.InverseTransformPoint(world);
            var way = new Vector2(own.x, -own.y);
            if (way.sqrMagnitude < 0.01f) way = Vector2.up;
            way.Normalize();
            var mid = new Vector2(r.center.x, 520f) + new Vector2(way.x * Mathf.Min(r.width * 0.5f - 90f, 520f), way.y * 330f);
            Put(arrow, mid, 21f, new Color(0f, 0f, 0f, 0.45f * a), Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, left);
            Put(arrow, mid, 18f, UI.Alpha(c, a), Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, left);
            var inner = mid - way * 40f;
            Put(sign, inner, 13f, UI.Alpha(c, a));
            if (says != null) UI.Text(new Rect(inner.x - 70f, inner.y + 12f, 140f, 24f), says, 17, UI.Alpha(c, a), TextAnchor.UpperCenter, true, 1);
        }

        void Marks(Dig d, ClaimView view, int p, Camera eye, Rect r, float left)
        {
            var me = d.M[p];
            Vector3 mine = view.Miners[p].At;
            Color own = Color.Lerp(ClaimLook.Of(p), Color.white, 0.25f), theirs = Color.Lerp(ClaimLook.Of(1 - p), Color.white, 0.25f);
            // Home: the more there is on the line, the plainer
            var home = d.Ships[p];
            bool alarm = home.Alarm > 0f;
            float to = (home.Intake - mine).magnitude, load = me.Count > 0 ? 0.55f + 0.45f * me.Count / Rules.Most : 0.4f;
            if (alarm) Mark(eye, home.HatchAt, r, left, house, 17f, Color.Lerp(UI.Danger, Color.white, UI.Pulse(18f)), Mathf.RoundToInt(to) + " m", 1f);
            else if (to > 14f) Mark(eye, home.Intake, r, left, house, 14f, me.Count >= Rules.Most ? Color.Lerp(own, Color.white, 0.6f * UI.Pulse(6f)) : own, Mathf.RoundToInt(to) + " m", load, me.Count > 0);
            // Their back door, while it can be burnt open
            var ship = d.Ships[1 - p];
            float far = (ship.HatchAt - mine).magnitude;
            if (ship.HatchIn <= 0f && ship.Score > 0 && far < 75f && far > 8f && me.Target != Aim.Hatch) Mark(eye, ship.HatchAt, r, left, diamond, 15f, Hot, "Hatch", Mathf.InverseLerp(75f, 60f, far), false);
            for (int k = 0; k < Dig.MaxPieces; k++)
                if (d.Pieces[k].There && d.Pieces[k].Kind == Ore.Nugget && d.Pieces[k].On != p && d.Pieces[k].Into < 0)
                    Mark(eye, view.OreAt(k), r, left, gem, 16f, Color.Lerp(ClaimLook.Gold, Color.white, 0.4f * UI.Pulse(7f)), "+10", 1f);

            // The rival, and what they are towing
            if (seen[p] <= 0.01f) return;
            Vector3 there = view.Miners[1 - p].At;
            float away = (there - mine).magnitude;
            int haul = d.Haul(1 - p);
            bool front = Spot(eye, there, left, out var at), inside = front && at.x > r.x + 40f && at.x < r.xMax - 40f && at.y > 100f && at.y < r.yMax - 110f;
            if (!inside) { Mark(eye, there, r, left, ring, 13f, theirs, haul > 0 ? "+" + haul : null, seen[p]); return; }
            float size = Mathf.Clamp(1.5f / away * 540f / Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * 0.5f), 15f, 130f);
            for (int k = 0; k < 4; k++) Put(corner, at + new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f) * size, 8f, UI.Alpha(theirs, seen[p]), k * 90f, left);
            if (d.M[1 - p].Heat > 0.03f && d.M[1 - p].Awake) Bar(new Rect(at.x - 32f, at.y - size - 18f, 64f, 6f), d.M[1 - p].Heat, UI.Alpha(Hot, seen[p]));
            if (me.Target != Aim.Line && me.Target != Aim.Rival) UI.Text(new Rect(at.x - 90f, at.y + size + 4f, 180f, 26f), Mathf.RoundToInt(away) + " m" + (haul > 0 ? "   +" + haul : ""), 18, UI.Alpha(theirs, seen[p]), TextAnchor.UpperCenter, true, 1);
        }

        /// <summary>What needs doing right now; only the most urgent of it.</summary>
        void Warn(Dig d, ClaimView view, int p, Rect r)
        {
            var me = d.M[p];
            const float line = 716f;
            for (int k = 0; k < Dig.MaxCharges; k++)
            {
                var c = d.Charges[k];
                if (c.State == Stuck.Miner && c.On == p) { Shout(r, line, "CHARGE ON YOUR BACK!  " + Mathf.CeilToInt(c.Left), UI.Danger, 46, 28f); return; }
                if (c.State == Stuck.Ship && c.On == p) { Shout(r, line, "CHARGE ON YOUR SHIP", UI.Danger, 40, 24f); return; }
            }
            if (d.Ships[p].Alarm > 0f) { Shout(r, line, "THEY'RE AT YOUR SILO!", UI.Danger, 46, 24f); return; }
            var other = d.M[1 - p];
            if (other.Cutting && other.Target == Aim.Line && me.Count > 0) { Shout(r, line, "THEY'RE CUTTING YOUR LINE!", UI.Danger, 42, 28f); return; }
            if (me.Heat > 0.45f) { Shout(r, line, "SUIT OVERHEATING", Hot, 40, 24f); return; }
            if (me.Pos.magnitude > Rules.Edge - 4f) { Shout(r, line, "TURN BACK", ClaimLook.Gold, 40); return; }
            var home = d.Ships[p];
            if (home.Jam > 0f && (me.Pos - home.Intake).magnitude < 60f && me.Count > 0) { Shout(r, line, "INTAKE JAMMED  " + Mathf.CeilToInt(home.Jam), Hot, 38, 12f); return; }
            if (view.SinceEmpty[p] < 0.9f) { UI.Text(new Rect(r.x, line, r.width, 44f), "No charge ready", 28, UI.Alpha(Color.white, Mathf.Clamp01((0.9f - view.SinceEmpty[p]) * 3f))); return; }
            if (me.Count >= Rules.Most) UI.Text(new Rect(r.x, line, r.width, 44f), "Line full: take it home", 28, ClaimLook.Gold);
            else if (d.Time < 9f && me.Count == 0) UI.Text(new Rect(r.x, line, r.width, 44f), "Find something that glitters and cut it out", 26, UI.Alpha(Color.white, Mathf.Clamp01((9f - d.Time) * 1.5f)));
        }

        /// <summary>What has just gone well, or wrong.</summary>
        void Pops(Dig d, ClaimView view, int p, Rect r)
        {
            void Pop(float t, float life, string s, Color c, int size, float y) => UI.Text(new Rect(r.x, y, r.width, size * 1.4f), s, Mathf.RoundToInt(size * (1f + 0.5f * Mathf.Exp(-t * 14f))), UI.Alpha(c, Mathf.Clamp01((life - t) * 3f)), TextAnchor.MiddleCenter, true, 3);
            int big = 56;
            if (d.Over) { if (d.Winner == p) UI.Text(new Rect(r.x, 236f, r.width, 110f), "CLAIM STAKED!", 90, ClaimLook.Gold, TextAnchor.MiddleCenter, true, 4); return; }
            if (view.SinceBank[p] < 1.6f) Pop(view.SinceBank[p], 1.6f, "+" + view.Banked[p], ClaimLook.Gold, big + 12, 262f);
            else if (view.SinceBooby[p] < 1.9f) Pop(view.SinceBooby[p], 1.9f, "THEY TOOK THE BAIT!", ClaimLook.Gold, big, 262f);
            else if (view.SinceSpill[p] < 1.9f) Pop(view.SinceSpill[p], 1.9f, "SILO OPEN!  " + view.Spilled[p] + " OUT", ClaimLook.Gold, big, 262f);
            else if (view.SinceDazed[p] < 1.6f) Pop(view.SinceDazed[p], 1.6f, "KNOCKED OUT!", ClaimLook.Gold, big, 262f);
            else if (view.SinceCut[p] < 1.6f) Pop(view.SinceCut[p], 1.6f, "LINE CUT!", ClaimLook.Gold, big, 262f);
            else if (view.SinceRobbed[p] < 1.9f) Pop(view.SinceRobbed[p], 1.9f, "ORE LOST FROM YOUR SILO", UI.Danger, big - 10, 262f);
            else if (view.SinceLost[p] < 1.5f && d.M[p].Awake) Pop(view.SinceLost[p], 1.5f, "YOUR LINE IS CUT", UI.Danger, big - 8, 262f);
        }

        /// <summary>Fuel and suit on the left; charges and the line on the right.</summary>
        void Dials(Dig d, ClaimView view, int p, Rect r)
        {
            var me = d.M[p];
            const float y = 974f, wide = 280f;
            float x = r.x + 30f;
            UI.Panel(new Rect(x - 12f, y - 12f, wide + 24f, 80f), UI.Dark);
            bool plain = fuel[p] > 52f; // dark letters while the bar is behind all of them
            UI.Fill(new Rect(x, y, wide, 20f), Back);
            UI.Fill(new Rect(x, y, wide * fuel[p] / 100f, 20f), me.Fuel < 14f ? UI.Danger : me.Boosting ? Color.white : Sky);
            UI.Text(new Rect(x + 8f, y, wide, 20f), "BOOST  (" + Key("Space", "A") + ")", 14, plain ? new Color(0.03f, 0.08f, 0.12f, 0.9f) : Color.white, TextAnchor.MiddleLeft, true, plain ? 0 : 1);
            UI.Fill(new Rect(x, y + 32f, wide, 20f), Back);
            UI.Fill(new Rect(x, y + 32f, wide * Mathf.Clamp01(me.Awake ? me.Heat : 1f), 20f), !me.Awake || me.Heat > 0.6f ? Color.Lerp(UI.Danger, Color.white, 0.4f * UI.Pulse(14f)) : Hot);
            UI.Text(new Rect(x + 8f, y + 32f, wide, 20f), me.Awake ? me.Safe > 0f ? "SUIT  can't be hurt" : "SUIT HEAT" : "SUIT DOWN", 14, Color.white, TextAnchor.MiddleLeft, true, 1);

            // What hangs on the line, and what it's worth
            const float box = 42f, gap = 16f, bombs = Rules.Charges * 56f;
            float all = Rules.Most * box + 74f + gap + bombs, from = r.xMax - 30f - all;
            UI.Panel(new Rect(from - 12f, y - 12f, all + 24f, 80f), UI.Dark);
            for (int k = 0; k < Rules.Most; k++)
            {
                var at = new Vector2(from + box * (k + 0.5f), y + 28f);
                bool on = k < me.Count;
                int kind = on ? (int)d.Pieces[me.Line[k]].Kind : 0;
                if (k > 0) UI.Fill(new Rect(at.x - box * 0.5f - 5f, at.y - 1.5f, 10f, 3f), on ? ClaimLook.Of(p) : new Color(1f, 1f, 1f, 0.12f));
                Put(gem, at, 15f, on ? ClaimLook.Ores[kind] : new Color(1f, 1f, 1f, 0.12f));
                if (on && kind == (int)Ore.Nugget) Put(ring, at, 20f, ClaimLook.Gold);
            }
            int haul = d.Haul(p);
            UI.Text(new Rect(from + Rules.Most * box, y, 74f, 56f), "+" + haul, 32, haul > 0 ? ClaimLook.Gold : new Color(1f, 1f, 1f, 0.25f), TextAnchor.MiddleCenter, true, 2);
            float start = from + Rules.Most * box + 74f + gap;
            UI.Fill(new Rect(start - gap * 0.5f - 1f, y, 2f, 56f), new Color(1f, 1f, 1f, 0.12f));
            for (int k = 0; k < Rules.Charges; k++)
            {
                var at = new Vector2(start + 56f * (k + 0.5f), y + 28f);
                bool full = k < me.Charges;
                UI.Circle(at, 25f, Back);
                if (k == me.Charges) { float up = 50f * (1f - Mathf.Clamp01(me.ChargeIn / Rules.ChargeEvery)); UI.Fill(new Rect(at.x - 22f, at.y + 25f - up, 44f, up), new Color(1f, 1f, 1f, 0.14f)); }
                Put(bomb, at, 21f, full ? Color.white : new Color(1f, 1f, 1f, 0.2f));
            }
            // What each key does, over what it does it with: all in one size, as big as they fit
            string cut = "CUT (" + Key("Click", "RT") + ")", pull = "PULL (" + Key("R click", "LT") + ")", fling = "FLING (" + Key("Q", "Y") + ")", toss = "THROW (" + Key("R", "X") + ")";
            float room = Rules.Most * box + 74f, apart = 14f;
            int size = Mathf.Min(UI.Fits(cut + pull + fling, room - apart * 2f, 17), UI.Fits(toss, bombs, 17));
            float a = UI.Measure(cut, size, true), b = UI.Measure(pull, size, true), c = UI.Measure(fling, size, true), between = (room - a - b - c) / 2f;
            Named(from, a, cut, me.Awake);
            Named(from + a + between, b, pull, me.Awake);
            Named(from + room - c, c, fling, me.Awake && me.Count > 0);
            Named(start, bombs, toss, me.Awake && me.Charges > 0);
            void Named(float at, float wide, string says, bool can) => UI.Text(new Rect(at - 10f, y - 40f, wide + 20f, 24f), says, size, can ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
