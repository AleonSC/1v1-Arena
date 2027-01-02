using UnityEngine;

namespace Wizardry
{
    /// <summary>What lies over each player's view: crosshair, spells and what they're waiting for, health, and what's going on.</summary>
    public class Hud
    {
        static readonly string[][] keys =
        {
            new[] { "Click", "R-Click", "E", "Q", "R", "F", "C", "Space" },
            new[] { "RT", "LT", "RB", "LB", "X", "Y", "B", "A" },
        };

        readonly View view;
        readonly Texture2D[] icons = new Texture2D[SpellBook.Count];
        readonly Texture2D frame, gem, orb, reticle;   // Art/WizardDuel/hud.py
        static readonly Color Gold = new Color(0.86f, 0.66f, 0.32f), Edge = new Color(0.30f, 0.21f, 0.09f);
        readonly float[] shown = { Rules.Full, Rules.Full }; // health bars drain a moment after the hit
        readonly float[,] ready = new float[2, SpellBook.Count]; // since it could be cast again, for a flash

        public Hud(View view)
        {
            this.view = view;
            for (int s = 0; s < icons.Length; s++) icons[s] = Resources.Load<Texture2D>("WizardDuel/Icon_" + (Spell)s);
            frame = Resources.Load<Texture2D>("WizardDuel/Icon_Frame"); gem = Resources.Load<Texture2D>("WizardDuel/Icon_Gem");
            orb = Resources.Load<Texture2D>("WizardDuel/Icon_Orb"); reticle = Resources.Load<Texture2D>("WizardDuel/Icon_Reticle");
        }

        public void Reset(Sim sim)
        {
            for (int p = 0; p < 2; p++)
            {
                shown[p] = sim.P[p].Hp;
                for (int s = 0; s < SpellBook.Count; s++) ready[p, s] = 9f;
            }
        }

        public void Tick(Sim sim, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                if (m.Hurt > 18 || shown[p] < m.Hp) shown[p] = Mathf.MoveTowards(shown[p], m.Hp, dt * 45f);
                for (int s = 0; s < SpellBook.Count; s++) ready[p, s] = m.Cool[s] > 0 ? 0f : ready[p, s] + dt;
            }
        }

        public void Draw(Sim sim, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (part == null) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, 1080f);
                if (open || sim.Over) Player(sim, p, r, open);
            }
            Health(sim, w);
        }

        void Player(Sim sim, int p, Rect r, bool open)
        {
            var m = sim.P[p];
            var mid = new Vector2(r.center.x, 540f);

            // What's wrong with them, round the edges.
            if (m.Frozen > 0) UI.Vignette(r, new Color(0.65f, 0.88f, 1f, 0.5f));
            if (m.Burning > 0) UI.Vignette(r, new Color(1f, 0.4f, 0.08f, 0.22f + 0.08f * UI.Pulse(23f)));
            if (m.Lifted > 0) UI.Vignette(r, new Color(0.25f, 1f, 0.5f, 0.2f));
            if (view.Hurt[p] < 0.5f) UI.Vignette(r, UI.Alpha(UI.Danger, 0.4f * (1f - view.Hurt[p] / 0.5f)));
            if (m.Hp <= 25f && !m.Down) UI.Vignette(r, UI.Alpha(UI.Danger, 0.25f + 0.15f * UI.Pulse(5f)));

            if (!sim.Over && !m.Down)
            {
                Aim(m, p, mid);
                UI.HitMarker(mid, (view.Mark[p] >= 2f ? 0.5f : 0.22f) - view.Marked[p], view.Mark[p]);
                UI.HurtArc(mid, view.HurtFrom[p], 1f - view.Hurt[p] / 0.9f);
                Bar(sim, p, r);
            }
            if (sim.Locked) { Lock(sim, r); return; }
            if (m.Frozen > 0) Shout(r, "FROZEN", "Hammer any spell to break out!", new Color(0.72f, 0.92f, 1f));
            else if (m.Lifted > 0 && !sim.Over) Shout(r, "LEVITATED", "You can still cast", new Color(0.5f, 1f, 0.7f));
            else if (view.Call[p] != null && view.Called[p] < 1f && !sim.Over)
            {
                float t = view.Called[p], pop = 1f + 0.5f * Mathf.Exp(-t * 20f);
                UI.Text(new Rect(r.x, 300f, r.width, 90f), view.Call[p], Mathf.RoundToInt(46f * pop), UI.Alpha(Color.Lerp(Make.PlayerColors[p], Color.white, 0.5f), Mathf.Clamp01((1f - t) * 3f)), TextAnchor.MiddleCenter, true, 3);
            }
        }

        static void Shout(Rect r, string word, string what, Color c)
        {
            UI.Text(new Rect(r.x, 300f, r.width, 70f), word, 50, c, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(r.x, 364f, r.width, 40f), what, 26, UI.Alpha(Color.white, 0.65f + 0.35f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 2);
        }

        static Rect Round(Vector2 mid, float radius) => new Rect(mid.x - radius, mid.y - radius, radius * 2f, radius * 2f);

        /// <summary>A picture turned round its middle.</summary>
        static void Turned(Texture2D t, Vector2 mid, float radius, float angle, Color c)
        {
            if (t == null) return;
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, mid * UI.Scale); // it wants real pixels
            UI.Image(Round(mid, radius), t, c);
            GUI.matrix = was;
        }

        /// <summary>A dot in a ring of signs. The ring closes, turns and lights up while a spell is on its way out.</summary>
        void Aim(Mage m, int p, Vector2 mid)
        {
            float cast = m.Casting >= 0 ? m.F / (float)SpellBook.Of((Spell)m.Casting).Windup : 0f;
            var c = m.Casting >= 0 ? Color.Lerp(View.ColorOf((Spell)m.Casting, p), Color.white, 0.35f) : Color.Lerp(View.ColorOf(Spell.Spark, p), Color.white, 0.75f);
            if (cast > 0f) UI.Glow(mid, 52f, UI.Alpha(c, 0.25f * cast));
            Turned(reticle, mid, 33f - 9f * cast, Time.unscaledTime * 12f + 150f * cast, UI.Alpha(c, 0.5f + 0.5f * cast));
            UI.Circle(mid, 3.4f, new Color(0f, 0f, 0f, 0.55f));
            UI.Circle(mid, 2.2f, Color.white);
        }

        /// <summary>A stone in a gold frame.</summary>
        void Stone(Vector2 mid, float radius, Color gold)
        {
            if (gem != null) UI.Image(Round(mid, radius), gem, Color.white);
            if (frame != null) UI.Image(Round(mid, radius), frame, gold);
        }

        void Bar(Sim sim, int p, Rect r)
        {
            var m = sim.P[p];
            bool gamepad = Controls.OnPad;
            var names = keys[gamepad ? 1 : 0];
            float size = Mathf.Min(92f, (r.width - 90f) / SpellBook.Count - 6f), step = size + 6f, x0 = r.center.x - step * SpellBook.Count / 2f + 3f, y = 1080f - size - 46f;
            for (int s = 0; s < SpellBook.Count; s++)
            {
                var spell = SpellBook.All[s];
                var c = View.ColorOf((Spell)s, p);
                float left = m.Cool[s] / 60f, wait = Mathf.Clamp01(m.Cool[s] / (float)spell.Cooldown), flash = Mathf.Clamp01(1f - ready[p, s] * 3f), no = Mathf.Clamp01(1f - view.Denied[p, s] * 4f);
                bool on = m.Cool[s] == 0, now = m.Casting == s;
                var box = new Rect(x0 + s * step + no * 5f * Mathf.Sin(Time.unscaledTime * 70f), y - (now ? 8f : 0f), size, size);
                var mid = box.center;
                if (on || now) UI.Glow(mid, size * (now ? 0.95f : 0.74f), UI.Alpha(c, (now ? 0.75f : 0.24f + 0.05f * Mathf.Sin(Time.unscaledTime * 2f + s)) + 0.6f * flash));
                if (now) Turned(reticle, mid, size * 0.68f, Time.unscaledTime * 160f, UI.Alpha(Color.Lerp(c, Color.white, 0.3f), 0.9f));
                Stone(mid, size / 2f, Color.Lerp(on || now ? Color.white : new Color(0.50f, 0.48f, 0.52f), UI.Danger, 0.7f * no));
                // The stone fills up with light again from below while it waits, and swirls once it's full.
                if (orb != null)
                {
                    float inside = size * 0.5f;
                    if (on) Turned(orb, mid, inside, Time.unscaledTime * (now ? 240f : 22f) + s * 40f, UI.Alpha(c, 0.42f + 0.5f * flash + (now ? 0.3f : 0f)));
                    else if (s != 0)
                    {
                        float full = box.y + size * Mathf.Lerp(0.12f, 0.88f, wait);
                        GUI.BeginGroup(new Rect(box.x, full, size, box.yMax - full));
                        UI.Image(new Rect(0f, box.y - full, size, size), orb, UI.Alpha(c, 0.38f));
                        GUI.EndGroup();
                    }
                }
                float pad = size * 0.25f;
                var inner = new Rect(box.x + pad, box.y + pad, size - pad * 2f, size - pad * 2f);
                if (icons[s] != null) UI.Image(inner, icons[s], on || now ? Color.Lerp(c, Color.white, 0.55f + 0.45f * flash) : new Color(1f, 1f, 1f, 0.16f));
                if (left > 0.95f) UI.Text(box, Mathf.CeilToInt(left).ToString(), Mathf.RoundToInt(size * 0.42f), Color.white, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(box.x - 12f, box.yMax, size + 24f, 24f), gamepad ? names[s] : Controls.Say(names[s]), 18, on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 2);
                UI.Text(new Rect(box.x - 12f, box.y - 22f, size + 24f, 22f), spell.Short, 16, UI.Alpha(on ? Color.Lerp(c, Color.white, 0.6f) : UI.Muted, 0.85f), TextAnchor.MiddleCenter, true, 1);
            }
        }

        void Health(Sim sim, float w)
        {
            float wide = Mathf.Min(520f, w / 2f - 420f);
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                var c = Make.PlayerColors[p];
                float x = p == 0 ? w / 2f - 340f - wide : w / 2f + 340f;
                // Both empty towards the middle of the screen.
                Rect Part(float y, float high, float t) { float on = wide * Mathf.Clamp01(t); return new Rect(p == 0 ? x + wide - on : x, y, on, high); }
                var full = m.Frozen > 0 ? new Color(0.6f, 0.88f, 1f) : m.Hp <= 25f ? Color.Lerp(c, Color.white, 0.45f * UI.Pulse(9f)) : c;
                float outer = p == 0 ? x : x + wide, inward = p == 0 ? 1f : -1f, level = wide * Mathf.Clamp01(m.Hp / Rules.Full);
                // A glass tube in gold, with their own sign on a stone at its far end.
                UI.Fill(new Rect(x - 4f, 20f, wide + 8f, 42f), Edge);
                UI.Fill(new Rect(x - 4f, 21f, wide + 8f, 3f), Gold); UI.Fill(new Rect(x - 4f, 58f, wide + 8f, 3f), Gold * new Color(0.75f, 0.72f, 0.7f));
                UI.Fill(Part(26f, 30f, 1f), new Color(0.045f, 0.04f, 0.08f, 1f));
                UI.Fill(Part(26f, 30f, shown[p] / Rules.Full), new Color(1f, 1f, 1f, 0.75f));
                UI.Fill(Part(26f, 30f, m.Hp / Rules.Full), Color.Lerp(full, Color.black, 0.18f));
                UI.Fill(Part(29f, 13f, m.Hp / Rules.Full), UI.Alpha(Color.Lerp(full, Color.white, 0.35f), 0.55f));
                if (level > 60f)
                {
                    // Light drifts through it.
                    GUI.BeginGroup(Part(26f, 30f, m.Hp / Rules.Full));
                    for (int k = 0; k < 3; k++) UI.Glow(new Vector2(Mathf.Repeat(Time.unscaledTime * (26f + 9f * k) + k * 190f, level + 120f) - 60f, 15f + 6f * Mathf.Sin(Time.unscaledTime * 1.3f + k * 2f)), 55f, new Color(1f, 1f, 1f, 0.28f));
                    GUI.EndGroup();
                }
                if (m.Hp > 0f) { float tip = (p == 0 ? x + wide - level : x + level); UI.Glow(new Vector2(tip, 41f), 26f, UI.Alpha(Color.Lerp(full, Color.white, 0.5f), 0.6f)); }
                for (int k = 1; k < 4; k++) UI.Fill(new Rect(x + wide * k / 4f - 1f, 26f, 2f, 30f), new Color(0f, 0f, 0f, 0.35f));
                var seal = new Vector2(outer - inward * 30f, 44f);
                UI.Glow(seal, 62f, UI.Alpha(c, 0.35f));
                Stone(seal, 42f, Color.white);
                Turned(orb, seal, 42f, Time.unscaledTime * 20f * inward, UI.Alpha(c, 0.5f));
                if (icons[p == 0 ? (int)Spell.Fireball : (int)Spell.Freeze] is Texture2D sign) UI.Image(Round(seal, 21f), sign, Color.Lerp(c, Color.white, 0.6f));
                UI.Text(new Rect(x + 12f, 26f, wide - 24f, 30f), Mathf.CeilToInt(m.Hp).ToString(), 22, Color.white, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            }
        }

        void Lock(Sim sim, Rect r)
        {
            float wide = Mathf.Min(620f, r.width - 160f);
            const float high = 26f, y = 800f;
            float mid = r.center.x, at = Mathf.Clamp(sim.LockV, -1f, 1f) * wide / 2f, shake = 3f * Mathf.Sin(Time.unscaledTime * 60f);
            UI.Text(new Rect(r.x, y - 78f, r.width, 64f), "WANDS LOCKED", 50, Color.white, TextAnchor.MiddleCenter, true, 3);
            UI.Fill(new Rect(mid - wide / 2f - 5f, y - 6f, wide + 10f, high + 12f), Edge);
            UI.Fill(new Rect(mid - wide / 2f - 5f, y - 5f, wide + 10f, 3f), Gold); UI.Fill(new Rect(mid - wide / 2f - 5f, y + high + 2f, wide + 10f, 3f), Gold * new Color(0.75f, 0.72f, 0.7f));
            UI.Fill(new Rect(mid - wide / 2f, y, wide / 2f + at, high), Make.PlayerColors[0]);
            UI.Fill(new Rect(mid + at, y, wide / 2f - at, high), Make.PlayerColors[1]);
            UI.Glow(new Vector2(mid + at, y + high / 2f + shake), 46f, new Color(0.85f, 0.85f, 1f, 0.9f));
            Turned(reticle, new Vector2(mid + at, y + high / 2f + shake), 40f, Time.unscaledTime * 200f, new Color(0.9f, 0.88f, 1f, 0.95f));
            UI.Fill(new Rect(mid + at - 3f, y - 10f, 6f, high + 20f), Color.white);
            bool ready = sim.LockT >= Rules.LockReady;
            UI.Text(new Rect(r.x, y + 42f, r.width, 44f), ready ? "Hammer spark!" : "Get ready to hammer spark", 32, ready ? UI.Alpha(UI.Accent, 0.6f + 0.4f * UI.Pulse(16f)) : UI.Muted, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
