using System;
using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// What is written over the sky. In each player's own part of the screen: where the guns point, where the rival is and where
    /// they will be, the rocket's lock, health, energy and what is wrong right now. Along the top, who has shot down whom.
    /// </summary>
    public sealed class AcesHud
    {
        static readonly Color Back = new Color(0f, 0f, 0f, 0.5f), Sky = new Color(0.62f, 0.9f, 1f), Hot = new Color(1f, 0.55f, 0.2f);
        static Texture2D ring, thin, arrow, diamond, planeShape, rocketShape, flareShape;

        readonly float[] shown = { Rules.Health, Rules.Health };
        readonly float[] kills = new float[2]; // how lately each count went up

        public AcesHud()
        {
            if (ring != null) return;
            float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - r; }
            ring = Shape(128, p => Mathf.Abs(p.magnitude - 0.88f) - 0.055f);
            thin = Shape(256, p => Mathf.Abs(p.magnitude - 0.96f) - 0.014f);
            arrow = Shape(96, p => Mathf.Min(Seg(p, new Vector2(-0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f), Seg(p, new Vector2(0.62f, -0.4f), new Vector2(0f, 0.55f), 0.17f)));
            diamond = Shape(128, p => Mathf.Abs((Mathf.Abs(p.x) + Mathf.Abs(p.y)) * 0.7071f - 0.6f) - 0.06f);
            // Seen from above, nose up
            planeShape = Shape(96, p =>
            {
                p.x = Mathf.Abs(p.x);
                return Mathf.Min(Seg(p, new Vector2(0f, 0.72f), new Vector2(0f, -0.7f), 0.12f), Mathf.Min(Seg(p, new Vector2(0f, 0.22f), new Vector2(0.78f, 0.05f), 0.15f), Seg(p, new Vector2(0f, -0.66f), new Vector2(0.32f, -0.72f), 0.1f)));
            });
            rocketShape = Shape(96, p =>
            {
                p.x = Mathf.Abs(p.x);
                return Mathf.Min(Seg(p, new Vector2(0f, 0.6f), new Vector2(0f, -0.5f), 0.17f + 0.1f * Mathf.Min(0f, 0.3f - p.y)), Seg(p, new Vector2(0f, -0.4f), new Vector2(0.32f, -0.68f), 0.09f));
            });
            // Three of them, fanning out as they fall
            flareShape = Shape(96, p =>
            {
                p.x = Mathf.Abs(p.x);
                Vector2 from = new Vector2(0f, 0.66f), side = new Vector2(0.52f, -0.22f), middle = new Vector2(0f, -0.5f);
                return Mathf.Min(Mathf.Min(Seg(p, from, side, 0.055f), Seg(p, from, middle, 0.055f)), Mathf.Min((p - side).magnitude, (p - middle).magnitude) - 0.2f);
            });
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

        public void Reset() { shown[0] = shown[1] = Rules.Health; kills[0] = kills[1] = 0f; }

        public void Tick(Battle b, float dt)
        {
            for (int p = 0; p < 2; p++) shown[p] = shown[p] < b.P[p].Hp ? b.P[p].Hp : Mathf.MoveTowards(shown[p], b.P[p].Flying ? b.P[p].Hp : 0f, dt * Rules.Health * 0.6f);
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
        static bool Spot(Camera eye, Vector3 world, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale, (Screen.height - p.y) / UI.Scale);
            return p.z > 1f;
        }

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.Say(Controls.SoloMachine || player == 0 ? first : second);

        static void Shout(Rect r, float y, string s, Color c, int size, float speed = 20f) => UI.Text(new Rect(r.x, y, r.width, size * 1.4f), s, Mathf.RoundToInt(size * (1f + 0.06f * UI.Pulse(speed))), Color.Lerp(c, Color.white, 0.45f * UI.Pulse(speed)), TextAnchor.MiddleCenter, true, 3);

        // ---------------------------------------------------------------- all of it

        public void Draw(Battle b, AcesView view, Yoke[] hands, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                // Inside a cloud there is nothing but white
                float mist = view.Mist(p);
                if (mist > 0.01f) UI.Fill(r, new Color(0.88f, 0.92f, 0.97f, 0.78f * mist));
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                DrawOwn(b, view, hands[p], p, new Rect(0f, 0f, r.width, r.height), r.x, open);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
            DrawCount(b, view, w);
        }

        /// <summary>The planes shot down, on either side of the scoreboard: it reaches up to 310 from the middle.</summary>
        void DrawCount(Battle b, AcesView view, float w)
        {
            for (int p = 0; p < 2; p++)
            {
                const float gap = 46f;
                float side = p == 0 ? -1f : 1f, wide = Rules.Goal * gap + 14f, from = w / 2f + side * 340f;
                var r = new Rect(p == 0 ? from - wide : from, 18f, wide, 64f);
                UI.Panel(r, UI.Dark);
                float fresh = Mathf.Clamp01(1f - view.SinceKill[p] / 0.6f);
                for (int k = 0; k < Rules.Goal; k++)
                {
                    var at = new Vector2(p == 0 ? r.xMax - 7f - gap * (k + 0.5f) : r.x + 7f + gap * (k + 0.5f), r.center.y);
                    bool got = k < b.P[p].Kills;
                    // Each one is a plane of the rival's, going down
                    float big = got && k == b.P[p].Kills - 1 ? 1f + fresh * 0.8f : 1f;
                    Put(planeShape, at, 19f * big, got ? AcesLook.Of(1 - p) : new Color(1f, 1f, 1f, 0.16f), got ? 180f : 0f, 0f);
                }
            }
        }

        void DrawOwn(Battle b, AcesView view, Yoke hands, int p, Rect r, float left, bool open)
        {
            Aces.Sim.Plane me = b.P[p], other = b.P[1 - p];
            var eye = view.Eye(p);
            bool narrow = r.width < 1200f;
            float hurt = Mathf.Clamp01(1f - view.SinceHurt[p] / 0.45f), weak = me.Flying && me.Hp < Rules.Health * 0.3f ? 0.22f + 0.14f * UI.Pulse(7f) : 0f;
            if (hurt > 0f || weak > 0f) UI.Vignette(r, new Color(0.85f, 0.08f, 0.04f, Mathf.Max(hurt * 0.3f, weak)));

            if (me.Flying && open)
            {
                Vector3 mine = view.Planes[p].At, theirs = view.Planes[1 - p].At;
                if (!b.Over) Balloons(b, eye, mine, r, left);
                Aim(b, view, hands, p, eye, r, left);
                if (!b.Over && other.Flying) Rival(b, view, p, eye, mine, theirs, r, left);
                if (!b.Over) Warn(b, view, p, eye, r, left);
            }
            else if (!me.Flying && !b.Over)
            {
                UI.Text(new Rect(r.x, 330f, r.width, 100f), "SHOT DOWN", narrow ? 62 : 84, UI.Danger, TextAnchor.MiddleCenter, true, 4);
                UI.Text(new Rect(r.x, 430f, r.width, 50f), "New plane in " + Mathf.CeilToInt(me.Down), 32, Color.white);
            }
            if (view.SinceKill[p] < 1.7f)
            {
                float t = view.SinceKill[p], a = Mathf.Clamp01((1.7f - t) * 3f);
                UI.Text(new Rect(r.x, 236f, r.width, 110f), b.Over && b.Winner == p ? "ACE!" : "SHOT THEM DOWN!", Mathf.RoundToInt((b.Over ? 96f : narrow ? 54f : 72f) * (1f + 0.6f * Mathf.Exp(-t * 14f))), UI.Alpha(AcesLook.Gold, a), TextAnchor.MiddleCenter, true, 4);
            }
            else if (view.SinceGift[p] < 1.6f && me.Flying)
            {
                int gift = (int)view.LastGift[p];
                float t = view.SinceGift[p];
                UI.Text(new Rect(r.x, 262f, r.width, 70f), gift == 0 ? "REPAIRED" : gift == 1 ? "ROCKETS" : "HOT GUNS", Mathf.RoundToInt(48f * (1f + 0.4f * Mathf.Exp(-t * 14f))), UI.Alpha(Color.Lerp(AcesLook.Gifts[gift], Color.white, 0.25f), Mathf.Clamp01((1.6f - t) * 3f)), TextAnchor.MiddleCenter, true, 3);
            }
            Dials(b, view, p, r, left, narrow);
        }

        /// <summary>Where the guns point, how hot they are, and where the mouse has put the stick.</summary>
        void Aim(Battle b, AcesView view, Yoke hands, int p, Camera eye, Rect r, float left)
        {
            var me = b.P[p];
            var plane = view.Planes[p];
            if (!Spot(eye, plane.At + plane.Heading * Vector3.forward * 420f, out var at)) return;
            at.x -= left;
            bool onto = Rules.GunFor * Rules.GunSpeed > (b.P[1 - p].Pos - me.Pos).magnitude && b.P[1 - p].Flying && Battle.Angle(me.Fwd, Battle.Unit(b.LeadOn(p) - me.Pos, me.Fwd)) < Rules.Magnet;
            var c = me.Jammed ? UI.Danger : onto ? AcesLook.Gold : Color.white;
            Put(ring, at, onto ? 21f : 24f, UI.Alpha(c, 0.9f));
            UI.Circle(at, 3.2f, c);
            for (int k = 0; k < 4; k++)
            {
                float x = k == 0 ? -1f : k == 1 ? 1f : 0f, y = k == 2 ? -1f : k == 3 ? 1f : 0f;
                UI.Fill(new Rect(at.x + x * 34f - (x != 0f ? 9f : 1.5f), at.y + y * 34f - (y != 0f ? 9f : 1.5f), x != 0f ? 18f : 3f, y != 0f ? 18f : 3f), UI.Alpha(c, 0.8f));
            }
            if (view.SinceHit[p] < 0.14f) UI.HitMarker(at, 0.14f - view.SinceHit[p], 1f);
            if (me.Heat > 4f || me.Jammed)
            {
                var bar = new Rect(at.x - 46f, at.y + 56f, 92f, 7f);
                UI.Fill(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), Back);
                UI.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(me.Heat / 100f), bar.height), me.Jammed ? Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(24f)) : Color.Lerp(AcesLook.Gold, UI.Danger, Mathf.InverseLerp(45f, 95f, me.Heat)));
                if (me.Jammed) UI.Text(new Rect(at.x - 90f, at.y + 64f, 180f, 30f), "JAMMED", 20, UI.Danger);
            }
            // The stick
            var stick = hands.Mouse;
            if (stick.magnitude > 0.05f)
            {
                var middle = at; // it bends away from where the nose points
                var to = middle + new Vector2(stick.x, -stick.y) * 150f;
                float far = (to - middle).magnitude;
                for (float d = 40f; d < far - 8f; d += 13f) UI.Circle(Vector2.Lerp(middle, to, d / far), 1.8f, new Color(1f, 1f, 1f, 0.35f));
                UI.Circle(to, 7f, new Color(0f, 0f, 0f, 0.35f));
                UI.Circle(to, 5f, new Color(1f, 1f, 1f, 0.85f));
            }
        }

        /// <summary>The rival: a frame round them, or an arrow to them, the lock, and the ring to shoot at.</summary>
        void Rival(Battle b, AcesView view, int p, Camera eye, Vector3 mine, Vector3 theirs, Rect r, float left)
        {
            Aces.Sim.Plane me = b.P[p], other = b.P[1 - p];
            float far = (theirs - mine).magnitude;
            bool hidden = World.Mist(theirs) > 0.6f || World.Mist(mine) > 0.6f, front = Spot(eye, theirs, out var at);
            at.x -= left;
            var c = Color.Lerp(AcesLook.Of(1 - p), Color.white, 0.3f);
            string says = Mathf.RoundToInt(far) + " m";
            const float edge = 54f;
            bool inside = front && at.x > r.x + edge && at.x < r.xMax - edge && at.y > 110f && at.y < r.yMax - 130f;
            if (!inside)
            {
                // Which way to turn: up on the screen is up for the plane
                Vector3 own = eye.transform.InverseTransformPoint(theirs);
                var way = new Vector2(own.x, -own.y);
                if (way.sqrMagnitude < 0.01f) way = Vector2.up;
                way.Normalize();
                float reach = Mathf.Min(r.width * 0.5f - 80f, 330f);
                var mid = new Vector2(r.center.x, 500f) + way * reach;
                Put(arrow, mid, 25f, new Color(0f, 0f, 0f, 0.45f), Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, left);
                Put(arrow, mid, 21f, c, Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, left);
                var text = mid - way * 48f;
                UI.Text(new Rect(text.x - 80f, text.y - 15f, 160f, 30f), says, 22, c, TextAnchor.MiddleCenter, true, 2);
                return;
            }
            float size = Mathf.Clamp(9.5f / far * 540f / Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * 0.5f), 17f, 120f), arm = size * 0.36f;
            if (hidden)
            {
                UI.Text(new Rect(at.x - 100f, at.y - 18f, 200f, 36f), "in cloud", 22, UI.Alpha(Color.white, 0.6f));
                return;
            }
            for (int k = 0; k < 4; k++)
            {
                float sx = k % 2 == 0 ? -1f : 1f, sy = k < 2 ? -1f : 1f, x = at.x + sx * size, y = at.y + sy * size;
                UI.Fill(new Rect(sx < 0f ? x : x - arm, y - 1.5f, arm, 3f), c);
                UI.Fill(new Rect(x - 1.5f, sy < 0f ? y : y - arm, 3f, arm), c);
            }
            var bar = new Rect(at.x - 32f, at.y - size - 15f, 64f, 6f);
            UI.Fill(new Rect(bar.x - 1.5f, bar.y - 1.5f, bar.width + 3f, bar.height + 3f), Back);
            UI.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(other.Hp / Rules.Health), bar.height), other.Safe > 0f ? Color.white : AcesLook.Of(1 - p));

            // The lock closes in on them
            float under = at.y + size + 3f;
            if (me.Lock > 0.03f && me.Rockets > 0)
            {
                bool shut = me.Lock >= 1f;
                float big = Mathf.Lerp(Mathf.Clamp(size * 3f, 80f, 190f), size * 1.5f + 8f, Mathf.SmoothStep(0f, 1f, me.Lock));
                Put(shut ? diamond : thin, at, big, UI.Alpha(shut ? Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(18f)) : Hot, shut ? 1f : 0.35f + 0.6f * me.Lock));
                if (shut)
                {
                    under = at.y + big * 0.85f;
                    UI.Text(new Rect(at.x - 160f, under + 22f, 320f, 34f), "LOCKED  (" + Key(p, "right click", "O", "LT") + ")", 24, Color.Lerp(UI.Danger, Color.white, 0.3f), TextAnchor.MiddleCenter, true, 2);
                }
            }
            UI.Text(new Rect(at.x - 80f, under, 160f, 26f), says, 19, c, TextAnchor.UpperCenter, true, 1);
            // Where to shoot
            if (far < 620f && Spot(eye, view.LeadOn(b, p), out var lead))
            {
                lead.x -= left;
                float a = Mathf.InverseLerp(620f, 480f, far);
                var to = lead - at;
                float gap = to.magnitude;
                for (float d = size * 0.4f; d < gap - 13f; d += 12f) UI.Circle(at + to * (d / gap), 1.7f, UI.Alpha(AcesLook.Gold, 0.5f * a));
                Put(ring, lead, 12f, UI.Alpha(AcesLook.Gold, a));
            }
        }

        void Balloons(Battle b, Camera eye, Vector3 mine, Rect r, float left)
        {
            for (int k = 0; k < Battle.Balloons; k++)
            {
                if (b.Floats[k].Back > 0f) continue;
                Vector3 there = b.Float(k);
                float far = (there - mine).magnitude;
                if (far < 45f || !Spot(eye, there + Vector3.up * 13f, out var at)) continue;
                at.x -= left;
                if (at.x < r.x + 20f || at.x > r.xMax - 20f || at.y < 90f) continue;
                float a = Mathf.Lerp(0.95f, 0.45f, far / 900f);
                int gift = (int)b.Floats[k].Gift;
                var c = AcesLook.Gifts[gift];
                Put(diamond, at, 17f, new Color(0f, 0f, 0f, 0.4f * a));
                Put(diamond, at, 15f, UI.Alpha(c, a));
                if (gift == 0) { UI.Fill(new Rect(at.x - 5f, at.y - 1.7f, 10f, 3.4f), UI.Alpha(Color.white, a)); UI.Fill(new Rect(at.x - 1.7f, at.y - 5f, 3.4f, 10f), UI.Alpha(Color.white, a)); }
                else if (gift == 1) Put(rocketShape, at, 8f, UI.Alpha(Color.white, a));
                else for (int n = -1; n <= 1; n++) UI.Fill(new Rect(at.x + n * 3.6f - 1f, at.y - 4f, 2f, 8f), UI.Alpha(Color.white, a));
            }
        }

        /// <summary>What needs doing right now; only the most urgent of it.</summary>
        void Warn(Battle b, AcesView view, int p, Camera eye, Rect r, float left)
        {
            var me = b.P[p];
            const float line = 690f;
            int which = b.Coming(p, out float far);
            if (which >= 0)
            {
                // Where it is coming from
                Vector3 own = eye.transform.InverseTransformPoint(b.Shots[which].Pos);
                var way = new Vector2(own.x, -own.y).normalized;
                var at = new Vector2(r.center.x, 500f) + way * Mathf.Min(r.width * 0.5f - 60f, 250f);
                Put(rocketShape, at, 22f, Color.Lerp(UI.Danger, Color.white, UI.Pulse(24f)), Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg, left);
                bool flares = me.FlareIn <= 0f;
                if (far < Battle.ShakeRange && me.RollIn <= 0f) { Shout(r, line, "ROLL!  (" + Key(p, "R", "U", "X") + ")", UI.Danger, 58, 28f); return; }
                string drop = "FLARES!  (" + Key(p, "Q", "P", "Y") + ")";
                if (far < Battle.ShakeRange && flares) { Shout(r, line, drop, UI.Danger, 58, 28f); return; }
                Shout(r, line, "ROCKET  " + Mathf.RoundToInt(far) + " m", Hot, 38);
                if (flares) UI.Text(new Rect(r.x, line + 52f, r.width, 34f), drop, 24, Color.white, TextAnchor.MiddleCenter, true, 2);
                return;
            }
            // Rock or water dead ahead
            float ahead = me.Speed * 1.5f;
            var next = me.Pos + me.Fwd * ahead;
            if (next.y < 2f && me.Fwd.y < -0.25f || World.Solid(b.Tick, me.Pos + me.Fwd * ahead * 0.5f, out _) < 1f || World.Solid(b.Tick, next, out _) < 0f) { Shout(r, line, "PULL UP!", UI.Danger, 50, 26f); return; }
            var flat = new Vector2(me.Pos.x, me.Pos.z);
            if (flat.magnitude > Rules.Warn && Vector2.Dot(flat, new Vector2(me.Fwd.x, me.Fwd.z)) > 0f) { Shout(r, line, "TURN BACK", AcesLook.Gold, 42); return; }
            if (me.Pos.y > Rules.CeilingWarn && me.Fwd.y > -0.1f) { Shout(r, line, "TOO HIGH", AcesLook.Gold, 42); return; }
            if (view.SinceEmpty[p] < 0.9f) UI.Text(new Rect(r.x, line, r.width, 44f), "No rocket ready", 30, UI.Alpha(Color.white, Mathf.Clamp01((0.9f - view.SinceEmpty[p]) * 3f)));
            else if (World.Mist(me.Pos) > 0.6f) UI.Text(new Rect(r.x, line, r.width, 44f), "Hidden", 28, UI.Alpha(Color.white, 0.8f));
        }

        /// <summary>Health and energy on the left; rockets, flares and the roll on the right.</summary>
        void Dials(Battle b, AcesView view, int p, Rect r, float left, bool narrow)
        {
            var me = b.P[p];
            float wide = narrow ? 300f : 380f, y = 974f, x = r.x + 30f;
            UI.Panel(new Rect(x - 12f, y - 12f, wide + 24f, 80f), UI.Dark);
            bool low = me.Hp < Rules.Health * 0.3f;
            var c = AcesLook.Of(p);
            float hp = me.Flying ? me.Hp : 0f;
            UI.Fill(new Rect(x, y, wide, 28f), Back);
            UI.Fill(new Rect(x, y, wide * Mathf.Clamp01(shown[p] / Rules.Health), 28f), new Color(1f, 1f, 1f, 0.75f));
            UI.Fill(new Rect(x, y, wide * Mathf.Clamp01(hp / Rules.Health), 28f), low ? Color.Lerp(c, Color.white, 0.5f * UI.Pulse(9f)) : c);
            UI.Fill(new Rect(x, y, wide * Mathf.Clamp01(hp / Rules.Health), 9f), new Color(1f, 1f, 1f, 0.16f));
            UI.Text(new Rect(x + 8f, y, wide, 28f), Mathf.CeilToInt(hp).ToString(), 21, Color.white, TextAnchor.MiddleLeft, true, 1);
            UI.Fill(new Rect(x, y + 36f, wide, 12f), Back);
            UI.Fill(new Rect(x, y + 36f, wide * me.Energy / 100f, 12f), me.Energy < 12f ? UI.Danger : me.Boosting || me.Braking ? Color.white : Sky);
            UI.Text(new Rect(x, y + 48f, wide, 20f), me.Boosting ? "BOOST" : me.Braking ? "BRAKE" : "ENERGY", 14, me.Boosting ? Hot : me.Braking ? Sky : UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(x, y + 48f, wide, 20f), Mathf.RoundToInt((me.Flying ? me.Speed : 0f) * 6f) + " km/h", 14, UI.Muted, TextAnchor.MiddleRight, true, 0);

            const float box = 58f;
            int most = Mathf.Max(Rules.Rockets, me.Rockets);
            float right = r.xMax - 30f, all = most * box + 12f + box * 2f;
            UI.Panel(new Rect(right - all - 12f, y - 12f, all + 24f, 80f), UI.Dark);
            for (int k = 0; k < most; k++)
            {
                var at = new Vector2(right - all + box * (k + 0.5f), y + 28f);
                bool full = k < me.Rockets;
                UI.Circle(at, 25f, Back);
                if (k == me.Rockets) { float up = 50f * Mathf.Clamp01(me.RocketBack / Rules.RocketEvery); UI.Fill(new Rect(at.x - 22f, at.y + 25f - up, 44f, up), new Color(1f, 1f, 1f, 0.14f)); }
                Put(rocketShape, at, 23f, full ? me.Lock >= 1f ? Color.Lerp(UI.Danger, Color.white, 0.5f * UI.Pulse(18f)) : Color.white : new Color(1f, 1f, 1f, 0.2f));
            }
            var flare = new Vector2(right - box * 1.5f, y + 28f);
            bool lit = me.Flying && me.FlareIn <= 0f;
            UI.Circle(flare, 25f, Back);
            if (!lit) { float up = 50f * (1f - Mathf.Clamp01(me.FlareIn / Rules.FlareEvery)); UI.Fill(new Rect(flare.x - 22f, flare.y + 25f - up, 44f, up), new Color(1f, 1f, 1f, 0.14f)); }
            Put(flareShape, flare, 21f, me.Flaring ? Color.Lerp(AcesLook.Gold, Color.white, UI.Pulse(24f)) : lit ? AcesLook.Gold : new Color(1f, 1f, 1f, 0.2f));
            Put(ring, flare, 26f, lit ? UI.Alpha(AcesLook.Gold, 0.9f) : new Color(1f, 1f, 1f, 0.15f));
            if (!lit && me.Flying) UI.Text(new Rect(flare.x - 30f, flare.y - 16f, 60f, 32f), Mathf.CeilToInt(me.FlareIn).ToString(), 22, Color.white, TextAnchor.MiddleCenter, true, 2);
            var roll = new Vector2(right - box * 0.5f, y + 28f);
            bool ready = me.Flying && me.RollIn <= 0f;
            float wait = Mathf.Clamp01(me.RollIn / Rules.RollEvery);
            UI.Circle(roll, 25f, Back);
            Put(planeShape, roll, 22f, ready ? Sky : new Color(1f, 1f, 1f, 0.22f + 0.4f * (1f - wait)), me.Rolling ? Time.unscaledTime * 900f : 0f, left);
            Put(ring, roll, 26f, ready ? UI.Alpha(Sky, 0.9f) : new Color(1f, 1f, 1f, 0.15f));
            if (me.Hot > 0f)
            {
                var hot = new Rect(right - all, y - 38f, all, 14f);
                UI.Fill(new Rect(hot.x - 2f, hot.y - 2f, hot.width + 4f, hot.height + 4f), Back);
                UI.Fill(new Rect(hot.x, hot.y, hot.width * me.Hot / Rules.HotFor, hot.height), AcesLook.Gifts[2]);
                UI.Text(new Rect(hot.x, hot.y - 28f, hot.width, 26f), "HOT GUNS", 18, AcesLook.Gifts[2], TextAnchor.MiddleRight, true, 1);
            }
        }
    }
}
