using UnityEngine;

namespace Wizardry
{
    /// <summary>What lies over each player's view: crosshair, spells and what they're waiting for, health, and what's going on.</summary>
    public class Hud
    {
        static readonly string[][] keys =
        {
            new[] { "Click", "R-Click", "E", "Q", "R", "F", "C", "Space" },
            new[] { "Enter", "O", "U", "H", "P", "Y", "N", "R-Shift" },
            new[] { "RT", "LT", "RB", "LB", "X", "Y", "B", "A" },
        };

        readonly View view;
        readonly Texture2D[] icons = new Texture2D[SpellBook.Count];
        readonly float[] shown = { Rules.Full, Rules.Full }; // health bars drain a moment after the hit
        readonly float[,] ready = new float[2, SpellBook.Count]; // since it could be cast again, for a flash

        public Hud(View view)
        {
            this.view = view;
            for (int s = 0; s < icons.Length; s++) icons[s] = Resources.Load<Texture2D>("Wizard/Icon_" + (Spell)s);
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

        /// <summary>A dot in a ring. The ring closes while a spell is on its way out.</summary>
        void Aim(Mage m, int p, Vector2 mid)
        {
            float cast = m.Casting >= 0 ? m.F / (float)SpellBook.Of((Spell)m.Casting).Windup : 0f, reach = 19f - 8f * cast;
            var c = m.Casting >= 0 ? Color.Lerp(View.ColorOf((Spell)m.Casting, p), Color.white, 0.3f) : new Color(1f, 1f, 1f, 0.8f);
            UI.Circle(mid, 3.4f, new Color(0f, 0f, 0f, 0.55f));
            UI.Circle(mid, 2.2f, Color.white);
            for (int k = 0; k < 24; k++)
            {
                if (k % 6 == 0 || k % 6 == 5) continue;
                float a = (k + 0.5f) * Mathf.PI / 12f + 0.5f * cast;
                UI.Circle(mid + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * reach, 1.3f + 0.9f * cast, c);
            }
        }

        void Bar(Sim sim, int p, Rect r)
        {
            var m = sim.P[p];
            bool gamepad = Controls.OnPad(p);
            var names = keys[gamepad ? 2 : Controls.SoloMachine ? 0 : p];
            float size = Mathf.Min(84f, (r.width - 90f) / SpellBook.Count - 10f), step = size + 10f, x0 = r.center.x - step * SpellBook.Count / 2f + 5f, y = 1080f - size - 50f;
            for (int s = 0; s < SpellBook.Count; s++)
            {
                var spell = SpellBook.All[s];
                var c = View.ColorOf((Spell)s, p);
                float left = m.Cool[s] / 60f, wait = Mathf.Clamp01(m.Cool[s] / (float)spell.Cooldown), flash = Mathf.Clamp01(1f - ready[p, s] * 3f), no = Mathf.Clamp01(1f - view.Denied[p, s] * 4f);
                bool on = m.Cool[s] == 0, now = m.Casting == s;
                var box = new Rect(x0 + s * step + no * 5f * Mathf.Sin(Time.unscaledTime * 70f), y - (now ? 8f : 0f), size, size);
                if (on || now) UI.Glow(new Rect(box.x - 18f, box.y - 18f, box.width + 36f, box.height + 36f), UI.Alpha(c, (now ? 0.7f : 0.2f) + 0.6f * flash));
                UI.Panel(box, Color.Lerp(UI.Dark, UI.Danger, 0.6f * no));
                float pad = size * 0.16f;
                var inner = new Rect(box.x + pad, box.y + pad, size - pad * 2f, size - pad * 2f);
                if (icons[s] != null)
                {
                    UI.Image(inner, icons[s], on ? Color.Lerp(c, Color.white, 0.25f + 0.75f * flash) : new Color(1f, 1f, 1f, 0.16f));
                    // Fills up from below again while it waits.
                    if (!on && s != 0)
                    {
                        GUI.BeginGroup(new Rect(inner.x, inner.y + inner.height * wait, inner.width, inner.height * (1f - wait)));
                        UI.Image(new Rect(0f, -inner.height * wait, inner.width, inner.height), icons[s], UI.Alpha(c, 0.5f));
                        GUI.EndGroup();
                    }
                }
                if (left > 0.95f) UI.Text(box, Mathf.CeilToInt(left).ToString(), Mathf.RoundToInt(size * 0.42f), Color.white, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(box.x - 12f, box.yMax + 2f, size + 24f, 24f), gamepad ? names[s] : Controls.Say(names[s]), 18, on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 2);
                UI.Text(new Rect(box.x - 12f, box.y - 24f, size + 24f, 22f), spell.Short, 16, UI.Alpha(on ? Color.Lerp(c, Color.white, 0.6f) : UI.Muted, 0.85f), TextAnchor.MiddleCenter, true, 1);
            }
        }

        void Health(Sim sim, float w)
        {
            float wide = Mathf.Min(560f, w / 2f - 370f);
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                var c = Make.PlayerColors[p];
                float x = p == 0 ? w / 2f - 340f - wide : w / 2f + 340f;
                // Both empty towards the middle of the screen.
                Rect Part(float y, float high, float t) { float on = wide * Mathf.Clamp01(t); return new Rect(p == 0 ? x + wide - on : x, y, on, high); }
                UI.Panel(new Rect(x - 6f, 20f, wide + 12f, 42f), UI.Dark);
                UI.Fill(Part(26f, 30f, 1f), new Color(0f, 0f, 0f, 0.55f));
                UI.Fill(Part(26f, 30f, shown[p] / Rules.Full), new Color(1f, 1f, 1f, 0.75f));
                UI.Fill(Part(26f, 30f, m.Hp / Rules.Full), m.Frozen > 0 ? new Color(0.6f, 0.88f, 1f) : m.Hp <= 25f ? Color.Lerp(c, Color.white, 0.45f * UI.Pulse(9f)) : c);
                UI.Fill(Part(26f, 10f, m.Hp / Rules.Full), new Color(1f, 1f, 1f, 0.16f));
                UI.Text(new Rect(x + 12f, 26f, wide - 24f, 30f), Mathf.CeilToInt(m.Hp).ToString(), 22, Color.white, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            }
        }

        static void Lock(Sim sim, Rect r)
        {
            float wide = Mathf.Min(620f, r.width - 160f);
            const float high = 26f, y = 800f;
            float mid = r.center.x, at = Mathf.Clamp(sim.LockV, -1f, 1f) * wide / 2f, shake = 3f * Mathf.Sin(Time.unscaledTime * 60f);
            UI.Text(new Rect(r.x, y - 78f, r.width, 64f), "WANDS LOCKED", 50, Color.white, TextAnchor.MiddleCenter, true, 3);
            UI.Panel(new Rect(mid - wide / 2f - 6f, y - 6f, wide + 12f, high + 12f), UI.Dark);
            UI.Fill(new Rect(mid - wide / 2f, y, wide / 2f + at, high), Make.PlayerColors[0]);
            UI.Fill(new Rect(mid + at, y, wide / 2f - at, high), Make.PlayerColors[1]);
            UI.Glow(new Vector2(mid + at, y + high / 2f + shake), 46f, new Color(0.85f, 0.85f, 1f, 0.9f));
            UI.Fill(new Rect(mid + at - 3f, y - 10f, 6f, high + 20f), Color.white);
            bool ready = sim.LockT >= Rules.LockReady;
            UI.Text(new Rect(r.x, y + 42f, r.width, 44f), ready ? "Hammer spark!" : "Get ready to hammer spark", 32, ready ? UI.Alpha(UI.Accent, 0.6f + 0.4f * UI.Pulse(16f)) : UI.Muted, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
