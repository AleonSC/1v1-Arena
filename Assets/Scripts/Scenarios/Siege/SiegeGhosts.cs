using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>What a hand is about to build, as coloured glass in front of the castle.</summary>
    public sealed class SiegeGhosts
    {
        static readonly Color good = new Color(0.45f, 1f, 0.55f), poor = new Color(1f, 0.78f, 0.25f), bad = new Color(1f, 0.28f, 0.22f), plain = new Color(0.75f, 0.9f, 1f);

        readonly Transform root;
        readonly List<Renderer> panes = new List<Renderer>();
        int used;

        // The online joiner's orders take a moment to come back as walls. Until then their ghosts stay.
        struct Waiting { public Vector2 A, B; public float Until; }
        readonly List<Waiting> waiting = new List<Waiting>();

        public SiegeGhosts(Transform root) { this.root = root; }

        /// <summary>The colour that tells whether a plan is any good.</summary>
        public static Color Verdict(SiegeHand h) =>
            h.Trouble != Trouble.None ? bad : h.Strain > 1f ? bad : h.Strain > 0.8f ? poor : good;

        void Bar(Vector2 a, Vector2 b, float thick, Color c, float z)
        {
            if (used == panes.Count) panes.Add(Make.Glow(PrimitiveType.Cube, root, Vector3.zero, Vector3.one, c, "Ghost").GetComponent<Renderer>());
            var r = panes[used++];
            var d = b - a;
            r.enabled = true;
            r.transform.localPosition = new Vector3((a.x + b.x) / 2f, (a.y + b.y) / 2f, z);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(d.magnitude, thick, 0.02f);
            r.material.color = c;
        }

        public void Expect(Vector2 a, Vector2 b) => waiting.Add(new Waiting { A = a, B = b, Until = Time.unscaledTime + 0.45f });

        public void Update(List<SiegeHand> hands)
        {
            used = 0;
            const float z = -SiegeArt.Deep - 0.25f;
            waiting.RemoveAll(w => Time.unscaledTime > w.Until);
            foreach (var w in waiting) Bar(w.A, w.B, 0.5f, UI.Alpha(plain, 0.4f), z);
            foreach (var h in hands)
            {
                var c = UI.Alpha(Verdict(h), 0.42f + 0.1f * UI.Pulse(5f));
                foreach (var p in h.Plan)
                {
                    Vector2 a = h.Spot(p.C0, p.R0), b = h.Spot(p.C1, p.R1), d = (b - a).normalized * 0.12f;
                    Bar(a + d, b - d, h.Tool.Which == (int)Stuff.Stone ? 0.62f : 0.4f, c, z);
                }
                if (h.Weapon != 0 || h.Dragging || !h.Hovering) continue;
                if (h.Tool.Act == Act.Machine)
                {
                    Vector2 a = h.Spot(h.Cell.x, h.Cell.y), b = h.Spot(h.Cell.x + 1, h.Cell.y);
                    if (a.x > b.x) (a, b) = (b, a);
                    Bar(a + new Vector2(0.25f, 0.08f), b + new Vector2(-0.25f, 0.08f), 0.16f, c, z);
                    Bar(a + new Vector2(0.4f, 1.15f), b + new Vector2(-0.4f, 1.15f), 2f, UI.Alpha(c, c.a * 0.45f), z);
                }
                else if (h.Tool.Act == Act.Mend || h.Tool.Act == Act.Raze)
                {
                    var tint = UI.Alpha(h.Tool.Act == Act.Raze ? bad : good, 0.5f);
                    if ((h.TargetA - h.TargetB).sqrMagnitude > 0.01f) Bar(h.TargetA, h.TargetB, 0.7f, tint, z);
                    else Bar(h.TargetA - Vector2.right * 1.1f, h.TargetA + Vector2.right * 1.1f, 2.1f, tint, z);
                }
            }
            for (int i = used; i < panes.Count; i++) panes[i].enabled = false;
        }
    }
}
