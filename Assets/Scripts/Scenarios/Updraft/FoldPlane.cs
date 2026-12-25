using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>
    /// What a design looks like: the same shape that the air pushes on (Craft.cs), folded out of one sheet. In metres on screen,
    /// balanced on the origin, nose to +z. Paper has two sides, so the shader draws both.
    /// </summary>
    public sealed class FoldPlane
    {
        public readonly Transform Root;
        readonly Transform body;
        readonly Mesh mesh = new Mesh { name = "Paper plane" };
        readonly Renderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Sheet sheet = new Sheet();
        readonly Color ink;
        Design shown;
        bool any;

        public FoldPlane(Transform parent, string name, Color ink)
        {
            this.ink = ink;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            mesh.MarkDynamic();
            renderer = FoldLook.Put("Paper", Root, mesh, FoldLook.Get("Paper"));
            body = renderer.transform;
        }

        public bool Shown { set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }
        public void Destroy() => Object.Destroy(mesh);

        /// <summary>bent: how crumpled. sun: how much of it gets here, or -1 to look it up. glow: how strongly it shines in the player's colour.</summary>
        public void Dress(Craft craft, float bent, float sun, float glow)
        {
            if (!any || !shown.Same(craft.Design)) { any = true; shown = craft.Design; Build(craft); }
            block.SetColor(FoldLook.Tint, ink);
            block.SetVector(FoldLook.Kind, new Vector4(craft.Design.Paper, bent, sun, glow));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>From one design to the next it folds itself over, which is how a change is seen.</summary>
        public void Pop(float k) => body.localScale = Vector3.one * k;

        const float Cm = 100f;

        void Build(Craft c)
        {
            sheet.Clear();
            float big = Rules.Big, half = c.Span * 0.5f, tilt = c.Design.WingTilt * Mathf.Deg2Rad, flap = c.Design.FlapAngle * Mathf.Deg2Rad;
            float heavy = c.Design.Heavy, wide = c.Design.Wide, top = c.Keel * 0.35f;
            Vector3 tiltUp = new Vector3(Mathf.Sin(tilt), Mathf.Cos(tilt), 0f), tiltOut = new Vector3(Mathf.Cos(tilt), -Mathf.Sin(tilt), 0f);
            // A glider's nose sticks out in front of its wings, a dart is all nose.
            float nose = Mathf.Lerp(0f, 0.052f, wide), gap = 0.0022f;

            // Where a spot on the right wing is. k: how far out (0..1), z: how far behind the front of the root.
            Vector3 On(float k, float z, float lift = 0f)
            {
                float y = half * k, hinge = c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k) * 0.86f, up = lift;
                // The bent back edge; less of it towards the tips.
                if (z > hinge) up += Mathf.Tan(flap * (k < 0.66f ? 1f : Mathf.Lerp(1f, 0.4f, (k - 0.66f) / 0.34f)) * 1.25f) * (z - hinge);
                // A real sheet sags a little between its folds.
                up -= 0.0035f * Mathf.Sin(k * Mathf.PI) * wide;
                Vector3 p = new Vector3(gap, top, 0f) + new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f) * y + new Vector3(-Mathf.Sin(tilt), Mathf.Cos(tilt), 0f) * up;
                return new Vector3(p.x, p.y, c.Balance - z) * big;
            }

            const int across = 7, along = 9;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Flip(Vector3 p) => new Vector3(p.x * side, p.y, p.z);
                void Patch(float k0, float k1, System.Func<float, float> front, System.Func<float, float> back, float lift, float sheets, int nx, int nz)
                {
                    int n = sheet.At.Count;
                    for (int i = 0; i <= nx; i++)
                    {
                        float k = Mathf.Lerp(k0, k1, i / (float)nx), zf = front(k), zb = back(k);
                        for (int j = 0; j <= nz; j++)
                        {
                            // Close together where the flap begins, so that the edge stays sharp.
                            float s = j / (float)nz, z = Mathf.Lerp(zf, zb, s < 0.72f ? s / 0.72f * 0.855f : s < 0.80f ? 0.865f : Mathf.Lerp(0.865f, 1f, (s - 0.78f) / 0.22f));
                            sheet.At.Add(Flip(On(k, z, lift)));
                            sheet.Normal.Add(Vector3.zero);
                            // The stripes: a broad one along the front edge, and one across the end of the wing.
                            float edge = z - c.Sweep * k, deep = Mathf.Lerp(c.Root, c.Tip, k), stripe = Mathf.Max(Mathf.InverseLerp(0.70f, 0.74f, k), lift > 0f ? 0.9f : 0f), fold = Mathf.Max(1f - Mathf.Abs(z - zf) * 260f, 1f - k * half * 300f);
                            float hinge = Mathf.Abs(edge / deep - 0.86f) * deep * 420f;
                            sheet.Color.Add(new Color(sheets / 8f, Mathf.Clamp01(Mathf.Max(fold, flap != 0f ? 0.8f - hinge : 0f)), stripe, 1f));
                            sheet.Uv.Add(new Vector4(k * side * half * Cm, z * Cm, 0f, 0f));
                        }
                    }
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            int a = n + i * (nz + 1) + j, b = a + nz + 1;
                            if (side > 0) { sheet.Index.Add(a); sheet.Index.Add(b); sheet.Index.Add(a + 1); sheet.Index.Add(a + 1); sheet.Index.Add(b); sheet.Index.Add(b + 1); }
                            else { sheet.Index.Add(a); sheet.Index.Add(a + 1); sheet.Index.Add(b); sheet.Index.Add(a + 1); sheet.Index.Add(b + 1); sheet.Index.Add(b); }
                        }
                }

                float Front(float k) => c.Sweep * k;
                float Back(float k) => c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k);
                Patch(0f, 1f, Front, Back, 0f, 1f, across, along);
                // The paper that is folded into the nose lies on top of the wing's front edge, thicker the more of it there is.
                float band = Mathf.Lerp(0.16f, 0.46f, heavy);
                Patch(0f, 0.97f, k => c.Sweep * k + 0.0006f, k => c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k) * band * (1f - 0.35f * k), 0.0011f + 0.0016f * heavy, 3f + 4f * heavy, across, 2);
                if (nose > 0.004f) // the beak of a glider
                {
                    int n = sheet.At.Count;
                    float w = Mathf.Lerp(0.004f, 0.021f, wide);
                    Vector3 a = On(0f, 0f, 0.002f), tip = On(0f, -nose, -0.002f), b = On(w / half, 0f, 0.002f), d = On(w * 0.35f / half, -nose * 0.93f, -0.001f);
                    foreach (var p in new[] { a, tip, d, b })
                    {
                        sheet.At.Add(Flip(p)); sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.9f, 0.1f, 1f, 1f)); sheet.Uv.Add(new Vector4(p.x / big * Cm * side, -p.z / big * Cm, 0f, 0f));
                    }
                    if (side < 0) { sheet.Index.Add(n); sheet.Index.Add(n + 1); sheet.Index.Add(n + 2); sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 3); }
                    else { sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 1); sheet.Index.Add(n); sheet.Index.Add(n + 3); sheet.Index.Add(n + 2); }
                }
                // One side of the keel: from the wing down to the fold at the bottom.
                {
                    int n = sheet.At.Count;
                    float low = top - c.Keel, start = Mathf.Lerp(0.02f, -nose, wide);
                    const int steps = 6;
                    for (int j = 0; j <= steps; j++)
                    {
                        float s = j / (float)steps, z = Mathf.Lerp(start, c.Root, s), deep = Mathf.Lerp(top - 0.004f, low, Mathf.Clamp01(s * Mathf.Lerp(1.25f, 2.6f, wide)));
                        sheet.At.Add(Flip(new Vector3(gap, top, c.Balance - z) * big)); sheet.At.Add(Flip(new Vector3(0.0004f, deep, c.Balance - z) * big));
                        for (int i = 0; i < 2; i++) { sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.25f, i == 0 ? 0.7f : 0.25f, 0f, 1f)); sheet.Uv.Add(new Vector4((i == 0 ? 0f : c.Keel) * Cm * side, z * Cm, 0f, 0f)); }
                        if (j == steps) break;
                        int a = n + j * 2;
                        if (side > 0) { sheet.Index.Add(a); sheet.Index.Add(a + 2); sheet.Index.Add(a + 1); sheet.Index.Add(a + 1); sheet.Index.Add(a + 2); sheet.Index.Add(a + 3); }
                        else { sheet.Index.Add(a); sheet.Index.Add(a + 1); sheet.Index.Add(a + 2); sheet.Index.Add(a + 1); sheet.Index.Add(a + 3); sheet.Index.Add(a + 2); }
                    }
                }
                float fin = c.Design.FinTall;
                if (fin > 0f) // the tip of the wing, bent up
                {
                    int n = sheet.At.Count;
                    float zf = Front(1f), zb = Back(1f);
                    if (zb - zf < 0.045f) zf = zb - 0.045f;
                    Vector3 up = Vector3.up * (fin * 1.5f * big);
                    Vector3 a = On(1f, zf), b = On(1f, zb), d = b + up, e = Vector3.Lerp(a, b, 0.45f) + up;
                    Vector3[] all = { a, b, d, e };
                    for (int i = 0; i < 4; i++) { sheet.At.Add(Flip(all[i])); sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.125f, i < 2 ? 0.7f : 0f, 1f, 1f)); sheet.Uv.Add(new Vector4((half + (i < 2 ? 0f : fin)) * Cm * side, -all[i].z / big * Cm, 0f, 0f)); }
                    if (side > 0) { sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 1); sheet.Index.Add(n); sheet.Index.Add(n + 3); sheet.Index.Add(n + 2); }
                    else { sheet.Index.Add(n); sheet.Index.Add(n + 1); sheet.Index.Add(n + 2); sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 3); }
                }
            }
            Smooth();
            sheet.Into(mesh);
        }

        /// <summary>Every corner faces the mean of the faces around it. Each piece has corners of its own, so folds stay sharp.</summary>
        void Smooth()
        {
            for (int i = 0; i < sheet.Index.Count; i += 3)
            {
                int a = sheet.Index[i], b = sheet.Index[i + 1], c = sheet.Index[i + 2];
                Vector3 n = Vector3.Cross(sheet.At[b] - sheet.At[a], sheet.At[c] - sheet.At[a]);
                sheet.Normal[a] += n; sheet.Normal[b] += n; sheet.Normal[c] += n;
            }
            for (int i = 0; i < sheet.Normal.Count; i++) sheet.Normal[i] = sheet.Normal[i].normalized;
        }
    }
}
