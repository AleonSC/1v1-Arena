using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>Turns the state of the game into a doodle: the park, two bikes, an eye for each player, and what flies about.</summary>
    public sealed class BmxView
    {
        readonly Transform root;
        readonly BmxStage stage = new BmxStage();
        readonly BmxPark park;
        readonly BmxTrail[] trails = new BmxTrail[2];
        readonly BmxBike[] bikes = new BmxBike[2];
        readonly BmxCamera[] eyes = new BmxCamera[2];
        readonly Vector3[] from = new Vector3[2], slide = new Vector3[2];
        readonly Quaternion[] turned = { Quaternion.identity, Quaternion.identity };
        // How a bike was drawn last, before and after easing, and how far that still is from how it stands
        readonly Quaternion[] raw = { Quaternion.identity, Quaternion.identity }, seen = { Quaternion.identity, Quaternion.identity }, ease = { Quaternion.identity, Quaternion.identity };
        readonly State[] was = new State[2], drawn = new State[2];
        readonly Vector3[] middle = new Vector3[2]; // where the middle of the bike was last, without the slide
        readonly float[] spark = new float[2];

        public BmxView(Transform parent)
        {
            root = new GameObject("Big Air").transform;
            root.SetParent(parent, false);
            park = new BmxPark(root, stage);
            for (int p = 0; p < 2; p++) { bikes[p] = new BmxBike(root, stage, p); eyes[p] = new BmxCamera(root, stage, p); trails[p] = new BmxTrail(root, stage, p); }
        }

        public Camera Eye(int p) => eyes[p].Camera;
        public void Free() { stage.Free(); foreach (var t in trails) t.Free(); }

        public void Reset(Game g) { Before(g); stage.Clear(); for (int p = 0; p < 2; p++) { slide[p] = Vector3.zero; raw[p] = seen[p] = g.R[p].Turned(); ease[p] = Quaternion.identity; bikes[p].Reset(); eyes[p].Reset(); trails[p].Clear(); drawn[p] = g.R[p].State; g.R[p].Stand(out _, out var up); middle[p] = g.R[p].Pos + up * BmxBike.Half; } }

        /// <summary>Right before every step: where everything is drawn from.</summary>
        public void Before(Game g) { for (int p = 0; p < 2; p++) { from[p] = g.R[p].Pos; turned[p] = g.R[p].Turned(); was[p] = g.R[p].State; } }

        /// <summary>Joiner: the host says it's a bit further over there. It slides over, not jumps.</summary>
        public void Corrected(int p, Vector3 by) { if (by.sqrMagnitude < 16f) { slide[p] -= by; middle[p] += by; } }

        public void Happen(Game g, in Moment m)
        {
            ref var r = ref g.R[Mathf.Clamp(m.Who, 0, 1)];
            switch (m.What)
            {
                case Happening.Land: case Happening.Sloppy:
                    bikes[m.Who].Land(Mathf.Clamp01(m.Much / 160f) + 0.25f);
                    if (m.Much > 60) for (int i = 0; i < 3; i++) stage.Throw(BmxBits.Puff, Ink.Pen, m.At + Vector3.up * 0.15f, new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.3f, 1f), Random.Range(-1.8f, 1.8f)), 0.12f, 0.5f, 0f, 60f, 0.6f);
                    if (m.Much > 120) eyes[m.Who].Shake(0.12f);
                    break;
                case Happening.Crash:
                    eyes[m.Who].Shake(0.35f);
                    park.Cheer(0.25f);
                    eyes[m.Who].Hurt();
                    for (int i = 0; i < 9; i++) stage.Throw(i % 3 == 0 ? BmxBits.Star : BmxBits.Dash, i % 3 == 0 ? Ink.Gold : Ink.Pen, m.At + Vector3.up * 0.7f, Random.onUnitSphere * 3f + Vector3.up * 3.5f, 0.22f, 0.9f);
                    break;
                case Happening.Knock: eyes[m.Who].Shake(0.2f); park.Cheer(0.7f); break;
                case Happening.Bank:
                    park.Cheer(Mathf.Clamp01(m.Much / 3500f));
                    if (m.Much >= 2500)
                        for (int i = 0; i < 34; i++)
                            stage.Throw(i % 3 == 0 ? BmxBits.Star : BmxBits.Scrap(i), Ink.Gold, r.Pos + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.4f, 2.6f), Random.Range(-1.2f, 1.2f)), new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(3f, 6.5f), Random.Range(-2.5f, 2.5f)), Random.Range(0.10f, 0.17f), 1.5f, 8f, 500f);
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
                var at = jump ? r.Pos : Vector3.Lerp(from[p], r.Pos, between);
                r.Stand(out _, out var up);
                // Onto a rail, off a wall, shoulder to shoulder: wherever the game puts it at once, it slides over there instead
                var mid = at + up * BmxBike.Half;
                var skip = mid - middle[p] - r.Vel * dt;
                if (jump) slide[p] = Vector3.zero;
                else if (dt > 0f && skip.magnitude > 0.04f + 1.5f * dt) slide[p] -= skip;
                middle[p] = mid;
                at += slide[p];
                var turn = was[p] == r.State ? Quaternion.Slerp(turned[p], r.Turned(), between) : r.Turned();
                // Off a lip, onto a rail or onto the floor the bike would stand differently at once: it comes round to that instead
                if (jump) ease[p] = Quaternion.identity;
                else if (drawn[p] != r.State || Quaternion.Angle(raw[p], turn) > 1.5f + 800f * dt) ease[p] = seen[p] * Quaternion.Inverse(turn);
                raw[p] = turn; drawn[p] = r.State;
                float left = Quaternion.Angle(ease[p], Quaternion.identity);
                ease[p] = Quaternion.RotateTowards(ease[p], Quaternion.identity, Mathf.Min(left * (1f - Mathf.Exp(-11f * dt)), 700f * dt));
                turn = seen[p] = ease[p] * turn;
                bikes[p].Draw(r, at + up * BmxBike.Half, turn, (between - 1f) * Rules.Dt, dt);
                trails[p].Draw(bikes[p].Hub, r.State == State.Air && r.AirLong > 0.5f || r.State == State.Grind, dt);
                eyes[p].Draw(r, at, stage, g.Over && g.Winner == p, dt);
                if (r.State == State.Grind && Time.timeScale > 0f && (spark[p] -= dt) < 0f)
                {
                    spark[p] = 0.035f;
                    this.stage.Throw(BmxBits.Dash, Ink.Pen, at + Vector3.up * 0.05f, new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), Random.Range(-2f, 2f)) - r.Vel * 0.25f, 0.16f, 0.35f);
                }
            }
            var apart = bikes[0].Middle - bikes[1].Middle;
            bool together = apart.magnitude < 22f; // one map for both, sharp when they're close; far apart it follows the first one that somebody here rides
            this.stage.Middle = together ? (bikes[0].Middle + bikes[1].Middle) * 0.5f : bikes[GameManager.LocalPlayer == 1 ? 1 : 0].Middle;
            this.stage.Around = together ? apart.magnitude * 0.5f + 4f : 6f;
            this.stage.Update(dt);
            park.Draw(g, dt);
        }
    }
}
