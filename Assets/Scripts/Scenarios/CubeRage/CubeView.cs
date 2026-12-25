using Cubes.Sim;
using Den;
using UnityEngine;

namespace Cubes
{
    /// <summary>
    /// Everything on screen but the writing: the classroom and both sides of the table. It only reads the Table and what happened on
    /// it, so it's the same for the host, the joiner, and two players at one screen.
    /// </summary>
    public sealed class CubeView
    {
        public readonly CubeDesk[] Desks = new CubeDesk[2];
        readonly Transform root;
        float time, thumped = 9f;
        readonly float[] hit = { 9f, 9f };

        public CubeView(Transform parent, int seed)
        {
            root = new GameObject("Cube club").transform;
            root.SetParent(parent, false);
            DenLook.Prepare();
            CubeLook.Put("Room", root);
            for (int p = 0; p < 2; p++) Desks[p] = new CubeDesk(root, p, seed + p);
            // From the windows, as WINDOW in Cube.cginc. The light itself is on Light.png: this one is there for its shadows.
            var sun = Make.Sun(root, new Color(1f, 0.96f, 0.90f), 1f, Quaternion.LookRotation(new Vector3(0.18f, -1.05f, 0.62f)).eulerAngles);
            sun.shadowStrength = 0.9f;
            sun.shadowBias = 0.01f;
            sun.shadowNormalBias = 0.2f;
            sun.shadowNearPlane = 0.1f;
        }

        public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }

        public void React(Table table, Moment m)
        {
            var desk = m.Who >= 0 ? Desks[m.Who] : null;
            Vector3 On(float x, float up, float z) => desk.Frame.localPosition + desk.Frame.localRotation * new Vector3(x, Rules.High + up, z);
            switch (m.Kind)
            {
                case Happening.Smashed:
                    foreach (var d in Desks) d.Shake = Mathf.Max(d.Shake, d == desk ? 1f : 0.6f);
                    // Splinters.
                    Fx.Burst(root, On(0f, 0.05f, Rules.CubeZ), new Color(0.10f, 0.10f, 0.12f), 16, 2.6f, 0.010f, 0.7f, 7f);
                    for (int f = 0; f < Puzzle.Faces; f++) Fx.Burst(root, On(0f, 0.05f, Rules.CubeZ), CubeLook.Stickers[f], 4, 2.4f, 0.011f, 0.8f, 7f);
                    Fx.Shockwave(root, On(0f, 0.012f, Rules.CubeZ), new Color(1f, 0.95f, 0.85f, 0.35f), 0.05f, 0.42f, 0.3f);
                    break;
                case Happening.Thump:
                    thumped = 0f;
                    for (int p = 0; p < 2; p++) Desks[p].Shake = Mathf.Max(Desks[p].Shake, p == m.Who ? 0.65f : table.Sides[p].Busy > table.Clock ? 0.95f : 0.6f);
                    Fx.Shockwave(root, On(0.26f, 0.012f, 0.30f), new Color(1f, 0.95f, 0.85f, 0.4f), 0.04f, 0.5f, 0.3f);
                    break;
                case Happening.Shaken: hit[m.Who] = 0f; desk.SadAll(); break;
                case Happening.Fell: desk.Sad(m.What); break;
                case Happening.Fitted:
                    desk.Glad(m.What);
                    Fx.Burst(root, desk.PieceAt(m.What), new Color(1f, 0.85f, 0.45f), 5, 0.7f, 0.007f, 0.35f, 1.5f, true);
                    break;
                case Happening.Loose: { int n = table.Sides[m.Who].In(m.What); if (n >= 0) desk.Sad(n); break; }
                case Happening.Won:
                    for (int n = 0; n < Puzzle.Pieces; n++) desk.Glad(n);
                    for (int f = 0; f < Puzzle.Faces; f++)
                    {
                        Fx.Burst(root, On(-0.45f, 0.35f, 0.35f), CubeLook.Stickers[f], 9, 3.4f, 0.016f, 2.2f, 2.6f, false, new Vector3(0f, 1.2f, 0f));
                        Fx.Burst(root, On(0.45f, 0.35f, 0.35f), CubeLook.Stickers[f], 9, 3.4f, 0.016f, 2.2f, 2.6f, false, new Vector3(0f, 1.2f, 0f));
                    }
                    break;
            }
        }

        public void Update(Table table, float dt)
        {
            time += dt; thumped += dt;
            for (int p = 0; p < 2; p++)
            {
                hit[p] += dt;
                Desks[p].Update(table, time, dt, thumped, hit[p], Desks[1 - p].Kid.Face);
            }
            foreach (var d in Desks) d.Look(table, time, dt);
        }
    }
}
