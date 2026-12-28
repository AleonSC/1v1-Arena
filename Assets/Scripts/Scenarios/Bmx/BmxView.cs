using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>Turns the state of the game into a picture: the park, two bikes, an eye for each player, and what flies about.</summary>
    public sealed class BmxView
    {
        readonly Transform root;
        readonly BmxPark park;
        readonly BmxBike[] bikes = new BmxBike[2];
        readonly BmxCamera[] eyes = new BmxCamera[2];
        readonly Vector3[] from = new Vector3[2], slide = new Vector3[2];
        readonly Quaternion[] turned = { Quaternion.identity, Quaternion.identity };
        // How a bike was drawn last, before and after easing, and how far that still is from how it stands
        readonly Quaternion[] raw = { Quaternion.identity, Quaternion.identity }, seen = { Quaternion.identity, Quaternion.identity }, ease = { Quaternion.identity, Quaternion.identity };
        readonly State[] was = new State[2];
        readonly float[] spark = new float[2];

        public BmxView(Transform parent)
        {
            root = new GameObject("Big Air").transform;
            root.SetParent(parent, false);
            BmxLook.Air(root);
            park = new BmxPark(root);
            for (int p = 0; p < 2; p++) { bikes[p] = new BmxBike(root, p); eyes[p] = new BmxCamera(root, p); }
        }

        public Camera Eye(int p) => eyes[p].Camera;

        public void Reset(Game g) { Before(g); for (int p = 0; p < 2; p++) { slide[p] = Vector3.zero; raw[p] = seen[p] = g.R[p].Turned(); ease[p] = Quaternion.identity; bikes[p].Reset(); eyes[p].Reset(); } }

        /// <summary>Right before every step: where everything is drawn from.</summary>
        public void Before(Game g) { for (int p = 0; p < 2; p++) { from[p] = g.R[p].Pos; turned[p] = g.R[p].Turned(); was[p] = g.R[p].State; } }

        /// <summary>Joiner: the host says it's a bit further over there. It slides over, not jumps.</summary>
        public void Corrected(int p, Vector3 by) { if (by.sqrMagnitude < 16f) slide[p] -= by; }

        public void Happen(Game g, in Moment m)
        {
            ref var r = ref g.R[Mathf.Clamp(m.Who, 0, 1)];
            switch (m.What)
            {
                case Happening.Land: case Happening.Sloppy:
                    bikes[m.Who].Land(Mathf.Clamp01(m.Much / 160f) + 0.25f);
                    if (m.Much > 60) for (int i = 0; i < 6; i++) Fx.Smoke(root, m.At + Vector3.up * 0.1f, new Color(0.85f, 0.76f, 0.64f, 0.35f), 0.25f, 1.1f, 0.55f, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.2f, 0.8f), Random.Range(-1.6f, 1.6f)));
                    if (m.Much > 120) eyes[m.Who].Shake(0.12f);
                    break;
                case Happening.Crash:
                    eyes[m.Who].Shake(0.35f);
                    park.Cheer(0.25f);
                    Fx.Burst(root, m.At + Vector3.up * 0.5f, new Color(0.85f, 0.76f, 0.64f), 14, 4f, 0.09f);
                    break;
                case Happening.Knock: eyes[m.Who].Shake(0.2f); park.Cheer(0.7f); break;
                case Happening.Bank:
                    park.Cheer(Mathf.Clamp01(m.Much / 3500f));
                    if (m.Much >= 2500)
                        for (int i = 0; i < 34; i++)
                            Fx.Mote(root, r.Pos + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.4f, 2.6f), Random.Range(-1.2f, 1.2f)), Color.HSVToRGB(Random.value, 0.75f, 1f), new Vector3(0.09f, 0.13f, 0.02f), new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(3f, 6.5f), Random.Range(-2.5f, 2.5f)), 1.5f, 500f);
                    break;
                case Happening.Trick: if (m.Much >= 600) park.Cheer(0.45f); break;
                case Happening.Bounce: eyes[0].Shake(0.12f); eyes[1].Shake(0.12f); break;
            }
        }

        /// <summary>between: how far from the last step to this one.</summary>
        public void Draw(Game g, float between, int stage, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                ref var r = ref g.R[p];
                slide[p] *= Mathf.Exp(-7f * dt);
                bool jump = (r.Pos - from[p]).sqrMagnitude > 4f; // got up somewhere else
                var at = (jump ? r.Pos : Vector3.Lerp(from[p], r.Pos, between)) + slide[p];
                var turn = was[p] == r.State ? Quaternion.Slerp(turned[p], r.Turned(), between) : r.Turned();
                // Off a lip, onto a rail or onto the floor the bike would stand differently at once: it comes round to that instead
                if (jump) ease[p] = Quaternion.identity;
                else if (Quaternion.Angle(raw[p], turn) > 20f * Mathf.Max(1f, dt * 60f)) ease[p] = seen[p] * Quaternion.Inverse(turn);
                raw[p] = turn;
                ease[p] = Quaternion.Slerp(ease[p], Quaternion.identity, 1f - Mathf.Exp(-11f * dt));
                turn = seen[p] = ease[p] * turn;
                r.Stand(out _, out var up);
                bikes[p].Draw(r, at, turn, up, dt);
                eyes[p].Draw(r, at, stage, g.Over && g.Winner == p, dt);
                if (r.State == State.Grind && Time.timeScale > 0f && (spark[p] -= dt) < 0f)
                {
                    spark[p] = 0.035f;
                    Fx.Sparks(root, at + Vector3.up * 0.05f, new Color(1f, 0.78f, 0.35f), 3, 3.4f, 0.03f, 0.35f);
                }
            }
            park.Draw(g, dt);
        }
    }
}
