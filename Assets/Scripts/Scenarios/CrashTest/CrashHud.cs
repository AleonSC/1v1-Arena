using Crash.Sim;
using UnityEngine;

namespace Crash
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class CrashHud
    {
        static readonly Color Yellow = new Color(0.98f, 0.75f, 0.08f), Red = new Color(1f, 0.25f, 0.18f), Green = new Color(0.42f, 0.95f, 0.5f), Blue = new Color(0.5f, 0.8f, 1f),
            Ink = new Color(0.05f, 0.055f, 0.065f, 0.78f), Lost = new Color(0.16f, 0.05f, 0.05f, 0.95f);

        sealed class Own { public string News = ""; public Color NewsColor; public bool Rammed; public float NewsLeft, Hit, HitKind, Hurt, HurtAt; public readonly float[] Fresh = new float[7]; }

        readonly CrashView view;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime;

        public CrashHud(CrashView view) => this.view = view;

        void News(int who, string what, Color c, float seconds = 2.2f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        public void React(CrashState s, Moment m)
        {
            Own me = own[m.Who], rival = own[1 - m.Who];
            string part = m.What < Rules.PartNames.Length ? Rules.PartNames[m.What].ToUpperInvariant() : "";
            switch (m.Kind)
            {
                case Happening.Stab:
                    me.Hurt = 1f;
                    me.HurtAt = Mathf.DeltaAngle(s.Fighters[m.Who].Yaw, Geo.YawOf(-m.Way));
                    me.Fresh[m.What] = 1f;
                    me.Rammed = false;
                    rival.Hit = 1f; rival.HitKind = m.What == (int)Part.Head ? 1f : 0f;
                    News(1 - m.Who, part, Red, 1f);
                    break;
                case Happening.LimbLost:
                    rival.HitKind = 1f;
                    News(1 - m.Who, "THEIR " + part + " IS OUT", Yellow);
                    News(m.Who, "YOUR " + part + " IS OUT" + (s.Fighters[m.Who].Kneels ? "  ·  you can only kneel" : m.What == (int)Part.ArmL ? "  ·  no more shield" : ""), Red, 3f);
                    break;
                case Happening.KnifeSwapped: News(m.Who, "RIGHT ARM OUT  ·  knife in your left, no more shield", Red, 3.4f); break;
                case Happening.Block: News(m.Who, "BLOCKED", Blue, 0.9f); News(1 - m.Who, "BLOCKED", UI.Muted, 0.9f); break;
                case Happening.Clash: News(0, "KNIVES CLASH", Blue, 0.9f); News(1, "KNIVES CLASH", Blue, 0.9f); break;
                case Happening.Beat: News(m.Who, "KNIFE KNOCKED ASIDE", Green, 1.1f); News(1 - m.Who, "KNOCKED ASIDE", Red, 1.1f); break;
                case Happening.Parry: News(m.Who, "PARRIED  ·  stab back!", Green, 1.2f); News(1 - m.Who, "PARRIED  ·  you're wide open", Red, 1.2f); break;
                case Happening.Feint: News(m.Who, "FEINT", UI.Muted, 0.7f); break;
                case Happening.Stumble: News(m.Who, "YOU STUMBLE", Red, 1f); News(1 - m.Who, "THEY STUMBLE  ·  strike!", Green, 1.2f); break;
                case Happening.SledHit:
                    me.Hurt = 1f;
                    me.HurtAt = Mathf.DeltaAngle(s.Fighters[m.Who].Yaw, Geo.YawOf(-m.Way));
                    me.Fresh[(int)Part.Chest] = me.Fresh[(int)Part.Belly] = 1f;
                    me.Rammed = true;
                    News(m.Who, "HIT BY THE SLED", Red, 2f); News(1 - m.Who, "THE SLED GOT THEM", Yellow, 2f);
                    break;
                case Happening.ShieldBroken: News(m.Who, "GUARD BROKEN", Red, 1.4f); News(1 - m.Who, "GUARD BROKEN  ·  strike!", Green, 1.4f); break;
                case Happening.Winded: News(m.Who, "OUT OF BREATH", UI.Muted, 1.2f); break;
            }
        }

        public void Draw(CrashState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 2.6f);
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.3f);
                    for (int k = 0; k < o.Fresh.Length; k++) o.Fresh[k] = Mathf.MoveTowards(o.Fresh[k], 0f, dt * 1.4f);
                }
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
        }

        void Draw(CrashState s, Rect v, int p)
        {
            Fighter f = s.Fighters[p], g = s.Fighters[1 - p];
            var o = own[p];
            var mid = new Vector2(v.center.x, UI.H / 2f);
            float weak = Mathf.InverseLerp(0.4f, 0.05f, f.Vitals), beat = Mathf.Pow(UI.Pulse(7f), 3f);
            if (s.Outcome == 0 && weak > 0f) UI.Vignette(v, new Color(0.5f, 0f, 0.01f, weak * (0.3f + 0.35f * beat)));
            if (o.Hurt > 0f)
            {
                UI.Vignette(v, new Color(0.65f, 0f, 0.01f, 0.75f * o.Hurt));
                UI.HurtArc(mid, o.HurtAt, o.Hurt);
            }
            if (s.Outcome != 0) { Ending(s, v, p); return; }

            Aim(s, v, p, o);
            if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 246f, v.width, 50f), o.News, 30, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);

            if (Lab.SledComes(s.Time))
            {
                // On the rails there is nothing more important.
                bool on = Mathf.Abs(f.At.y) < Lab.SledWide + Rules.Radius + 0.05f;
                float blink = 0.55f + 0.45f * UI.Pulse(on ? 16f : 8f);
                UI.Text(new Rect(v.x, 176f, v.width, 60f), on ? "GET OFF THE RAILS" : "SLED COMING", on ? 46 : 28, UI.Alpha(on ? Red : Yellow, blink), TextAnchor.MiddleCenter, true, on ? 3 : 2);
            }

            // Themselves in one corner, and what they've done to the other in the other.
            Body(new Rect(v.x + 34f, UI.H - 286f, 150f, 230f), f, o.Fresh, Make.PlayerColors[p], "YOU");
            Body(new Rect(v.xMax - 34f - 150f, UI.H - 286f, 150f, 230f), g, own[1 - p].Fresh, Make.PlayerColors[1 - p], Make.PlayerName(1 - p).ToUpperInvariant());

            // Breath: for sprinting, and for holding a shield against stabs.
            var bar = new Rect(mid.x - 120f, UI.H - 74f, 240f, 14f);
            bool spent = f.Broken > 0f || f.Stamina < Rules.ShortBreath * 0.5f;
            UI.Bar(bar, f.Stamina, spent ? UI.Alpha(Red, 0.6f + 0.4f * UI.Pulse(12f)) : f.Sprinting ? Yellow : Color.white);
            UI.Text(new Rect(mid.x - 200f, UI.H - 58f, 400f, 26f), f.Broken > 0f ? "NO GUARD" : spent ? "OUT OF BREATH" : "BREATH", 16, spent ? Red : UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>A dot where the mouse points, and a ring where the knife really does: with a good arm they are the same place.</summary>
        void Aim(CrashState s, Rect v, int p, Own o)
        {
            var f = s.Fighters[p];
            var cam = view.Camera(p);
            var see = CrashSim.Under(s.Fighters, s.Poses, s.Time, p);
            bool up = f.Guard > 0.5f;
            Vector2 dot = On(cam, v, s.Poses[p].Eye + Geo.Way(f.AimYaw, f.AimPitch) * 2f), ring = On(cam, v, see.At);
            var c = see.Knife ? Blue : see.Part >= 0 ? (see.Reach ? Red : new Color(1f, 0.72f, 0.62f)) : see.Dummy >= 0 && see.Reach ? Yellow : new Color(1f, 1f, 1f, 0.85f);
            float ready = f.Stage == Stage.Ready && f.Swap <= 0f ? 1f : 0.35f, size = see.Reach ? 15f : 20f, heavy = f.Stage == Stage.Charge ? f.Charge : 0f;
            if (f.Stage == Stage.Charge) ready = 1f;
            for (int k = 0; k < 20; k++)
            {
                float a = k * Mathf.PI / 10f;
                var at = ring + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size;
                UI.Circle(at, 2.9f, new Color(0f, 0f, 0f, 0.3f * ready));
                // A heavy stab fills it up, from the top round.
                bool full = heavy > 0f && (k + 5) % 20 < heavy * 20f;
                UI.Circle(at, full ? 3.2f : 1.9f, full ? Yellow : UI.Alpha(c, c.a * ready));
            }
            UI.Circle(dot, 4.2f, new Color(0f, 0f, 0f, 0.4f));
            UI.Circle(dot, 2.8f, up ? Blue : Color.white);
            if (o.Hit > 0f) UI.HitMarker(ring, o.Hit, o.HitKind);
            string what = see.Knife ? (!see.Reach ? "KNIFE" : s.Fighters[1 - p].Jabbing ? "PARRY" : "KNOCK IT ASIDE") : see.Shield ? "SHIELD" : see.Part >= 0 ? Rules.PartNames[see.Part].ToUpperInvariant() : "";
            if (what != "") UI.Text(new Rect(ring.x - 160f, ring.y + 26f, 320f, 28f), what, 18, UI.Alpha(see.Reach || see.Shield ? Color.white : UI.Muted, 0.9f), TextAnchor.MiddleCenter, true, 1);
        }

        static Vector2 On(Camera cam, Rect v, Vector3 world)
        {
            var at = cam.WorldToViewportPoint(world);
            return new Vector2(v.x + at.x * v.width, (1f - at.y) * UI.H);
        }

        static Color Of(float hurt) => hurt >= 1f ? Lost : hurt < 0.5f ? Color.Lerp(Green, Yellow, hurt * 2f) : Color.Lerp(Yellow, Red, hurt * 2f - 1f);

        /// <summary>A test dummy's chart: how much every limb can still take, and how much of the rest is left.</summary>
        static void Body(Rect r, Fighter f, float[] fresh, Color color, string name)
        {
            UI.Panel(r, Ink);
            float x = r.center.x, y = r.y + 16f;
            Color Lit(Part part, Color c) => Color.Lerp(c, Color.white, fresh[(int)part]);
            var trunk = Of(1f - Mathf.Clamp01(f.Vitals) * 0.999f);
            void Bone(Rect b, Part part)
            {
                float hurt = f.Hurt((int)part);
                UI.Panel(new Rect(b.x - 2f, b.y - 2f, b.width + 4f, b.height + 4f), new Color(0f, 0f, 0f, 0.55f));
                UI.Panel(b, Lit(part, Of(hurt)));
                if (hurt >= 1f) UI.Text(new Rect(b.center.x - 20f, b.center.y - 18f, 40f, 36f), "×", 34, Red, TextAnchor.MiddleCenter, true, 1);
            }
            // Seen from behind, so their right is on the right.
            Bone(new Rect(x - 47f, y + 38f, 16f, 66f), Part.ArmL); Bone(new Rect(x + 31f, y + 38f, 16f, 66f), Part.ArmR);
            Bone(new Rect(x - 24f, y + 98f, 21f, 72f), Part.LegL); Bone(new Rect(x + 3f, y + 98f, 21f, 72f), Part.LegR);
            UI.Circle(new Vector2(x, y + 15f), 16f, new Color(0f, 0f, 0f, 0.55f)); UI.Circle(new Vector2(x, y + 15f), 14f, Lit(Part.Head, trunk));
            UI.Panel(new Rect(x - 28f, y + 34f, 56f, 62f), new Color(0f, 0f, 0f, 0.55f)); UI.Panel(new Rect(x - 26f, y + 36f, 52f, 58f), Lit(Part.Chest, Lit(Part.Belly, trunk)));
            UI.Text(new Rect(x - 40f, y + 46f, 80f, 36f), Mathf.CeilToInt(Mathf.Clamp01(f.Vitals) * 100f).ToString(), 25, UI.Ink, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(r.x, r.yMax - 38f, r.width, 28f), name, 19, color, TextAnchor.MiddleCenter, true, 1);
        }

        void Ending(CrashState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            Fighter f = s.Fighters[p], g = s.Fighters[1 - p];
            UI.Vignette(v, won ? new Color(0.05f, 0.1f, 0.03f, 0.7f) : draw ? new Color(0f, 0f, 0f, 0.6f) : new Color(0.3f, 0f, 0f, 0.9f));
            string why = draw ? "Nobody walks out of here" : won ? (g.Vitals <= 0f ? own[1 - p].Rammed ? "The sled finished them off" : "They're done" : g.Unarmed ? "They have no arms left to fight with" : "You took less damage") : f.Vitals <= 0f ? own[p].Rammed ? "Never stand on the rails" : "That was one too many" : f.Unarmed ? "Both arms are out" : "You took more damage";
            UI.Text(new Rect(v.x, 180f, v.width, 100f), draw ? "INCONCLUSIVE" : won ? "TEST PASSED" : "TEST FAILED", 80, won ? Yellow : draw ? Color.white : Red, TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
