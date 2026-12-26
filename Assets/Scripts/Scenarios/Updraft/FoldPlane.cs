using System.Collections.Generic;
using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>
    /// What a design looks like: the shape that the air pushes on (Craft.cs), folded out of one sheet. What hardly shows on a real
    /// plane is drawn stronger, so that every step of a setting can be seen. In metres on screen, balanced on the origin, nose to +z.
    /// Paper has two sides, so the shader draws both.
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

        /// <summary>How much more than they really are the flaps and the wings are bent, and the fins stand up (and how much at least, in metres).</summary>
        const float FlapMore = 2.6f, TiltMore = 1.25f, FinMore = 1.5f, FinLeast = 0.008f;
        /// <summary>Where the flaps begin, for the length of a wing.</summary>
        const float Hinge = 0.80f;

        // The parts, as FoldPaper.shader knows them: in the alpha of the colours.
        const float KeelPart = 0f, FinPart = 0.25f, NosePart = 0.5f, WingPart = 0.75f, FlapPart = 1f;
        /// <summary>Which of them belong to a setting: from, to.</summary>
        static Vector2 Parts(int knob) => (Knob)knob switch
        {
            Knob.Nose => new Vector2(NosePart, NosePart), Knob.Flaps => new Vector2(FlapPart, FlapPart), Knob.Fins => new Vector2(FinPart, FinPart),
            Knob.Paper => new Vector2(KeelPart, FlapPart), _ => new Vector2(NosePart, FlapPart),
        };

        /// <summary>
        /// The edges of what each setting changes, to draw light along: this design's, and those of the one before it. In the plane's
        /// own space. The level that the tilt is measured from comes last in its list.
        /// </summary>
        public List<Vector3[]>[] Edges { get; private set; } = Lists();
        public List<Vector3[]>[] Before { get; private set; } = Lists();
        static List<Vector3[]>[] Lists() { var all = new List<Vector3[]>[Design.Knobs]; for (int i = 0; i < all.Length; i++) all[i] = new List<Vector3[]>(); return all; }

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

        /// <summary>
        /// bent: how crumpled. sun: how much of it gets here, or -1 to look it up. glow: how strongly it shines in the player's colour.
        /// knob: the setting whose part of the plane is lit, and how strongly.
        /// </summary>
        public void Dress(Craft craft, float bent, float sun, float glow, int knob = 0, float lit = 0f)
        {
            if (!any || !shown.Same(craft.Design)) { any = true; shown = craft.Design; Build(craft); }
            block.SetColor(FoldLook.Tint, ink);
            block.SetVector(FoldLook.Kind, new Vector4(craft.Design.Paper, bent, sun, glow));
            var parts = Parts(knob);
            block.SetVector(FoldLook.Part, new Vector4(parts.x - 0.1f, parts.y + 0.1f, lit, 0f));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>From one design to the next it folds itself over, which is how a change is seen.</summary>
        public void Pop(float k) => body.localScale = Vector3.one * k;

        const float Cm = 100f;

        void Build(Craft c)
        {
            sheet.Clear();
            (Edges, Before) = (Before, Edges);
            foreach (var l in Edges) l.Clear();
            float big = Rules.Big, half = c.Span * 0.5f, tilt = c.Design.WingTilt * TiltMore * Mathf.Deg2Rad, flap = c.Design.FlapAngle * FlapMore * Mathf.Deg2Rad;
            float heavy = c.Design.Heavy, wide = c.Design.Wide, top = c.Keel * 0.35f;
            // A glider's nose sticks out in front of its wings, a dart is all nose.
            float nose = Mathf.Lerp(0f, 0.052f, wide), gap = 0.0022f;

            // Where a spot on the right wing is. k: how far out (0..1), z: how far behind the front of the root.
            Vector3 On(float k, float z, float lift = 0f)
            {
                float y = half * k, hinge = c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k) * Hinge, up = lift;
                // The bent back edge; less of it towards the tips.
                if (z > hinge)
                {
                    float bent = flap * (k < 0.66f ? 1f : Mathf.Lerp(1f, 0.4f, (k - 0.66f) / 0.34f)), past = z - hinge;
                    up += Mathf.Sin(bent) * past; z = hinge + Mathf.Cos(bent) * past;
                }
                // A real sheet sags a little between its folds.
                up -= 0.0035f * Mathf.Sin(k * Mathf.PI) * wide;
                Vector3 p = new Vector3(gap, top, 0f) + new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f) * y + new Vector3(-Mathf.Sin(tilt), Mathf.Cos(tilt), 0f) * up;
                return new Vector3(p.x, p.y, c.Balance - z) * big;
            }

            const int across = 7;
            // Where the rows of corners are, on the way from the front edge to the back: close together at an edge that has to stay sharp.
            float[] wing = { 0f, 0.13f, 0.26f, 0.39f, 0.52f, 0.65f, Hinge - 0.005f, Hinge + 0.005f, 0.90f, 1f }, layer = { 0f, 0.5f, 0.88f, 1f };
            // One more fold in the nose for every two steps.
            int folds = 1 + c.Design.Nose / 2;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Flip(Vector3 p) => new Vector3(p.x * side, p.y, p.z);
                // Along the edge of what a setting changes.
                void Edge(Knob knob, params Vector3[] way) { for (int i = 0; i < way.Length; i++) way[i] = Flip(way[i]); Edges[(int)knob].Add(way); }
                Vector3[] Along(float k0, float k1, System.Func<float, float> z, float lift = 0f)
                {
                    var way = new Vector3[5];
                    for (int i = 0; i < way.Length; i++) { float k = Mathf.Lerp(k0, k1, i / (way.Length - 1f)); way[i] = On(k, z(k), lift); }
                    return way;
                }
                // fold: which one of the folds in the nose, from 1; 0 is the wing itself.
                void Patch(float k1, System.Func<float, float> front, System.Func<float, float> back, float lift, float sheets, float[] rows, int fold)
                {
                    int n = sheet.At.Count, nx = across, nz = rows.Length - 1;
                    for (int i = 0; i <= nx; i++)
                    {
                        float k = k1 * i / nx, zf = front(k), zb = back(k);
                        for (int j = 0; j <= nz; j++)
                        {
                            float z = Mathf.Lerp(zf, zb, rows[j]);
                            sheet.At.Add(Flip(On(k, z, lift)));
                            sheet.Normal.Add(Vector3.zero);
                            float deep = Mathf.Lerp(c.Root, c.Tip, k), hinge = Mathf.Abs((z - c.Sweep * k) / deep - Hinge) * deep * 420f;
                            bool flaps = fold == 0 && rows[j] > Hinge;
                            // The stripes: across the ends of the wings, along the flaps, and every other fold in the nose.
                            float stripe = fold > 0 ? fold % 2 == 1 ? 1f : 0.55f : Mathf.Max(Mathf.InverseLerp(0.70f, 0.74f, k), flaps ? 0.55f : 0f);
                            float crease = Mathf.Max(1f - Mathf.Abs(z - zf) * 260f, 1f - k * half * 300f);
                            // The back edge of a fold is seen as a line, and so is the hinge of a bent flap.
                            if (fold > 0 && j == nz) crease = 1f;
                            if (fold == 0 && flap != 0f) crease = Mathf.Max(crease, 0.8f - hinge);
                            sheet.Color.Add(new Color(sheets / 8f, Mathf.Clamp01(crease), stripe, fold > 0 ? NosePart : flaps ? FlapPart : WingPart));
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
                float Bend(float k) => c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k) * Hinge;
                Patch(1f, Front, Back, 0f, 1f, wing, 0);
                // The paper that is folded into the nose lies on top of the wing's front edge: more of it is wider, and in more folds.
                float band = Mathf.Lerp(0.16f, 0.50f, heavy), thick = 0f;
                for (int i = 1; i <= folds; i++)
                {
                    float wide_ = band * (1f - 0.62f * (i - 1f) / folds), lift = thick = 0.0010f + 0.0017f * (i - 1);
                    float End(float k) => c.Sweep * k + Mathf.Lerp(c.Root, c.Tip, k) * wide_ * (1f - 0.35f * k);
                    Patch(0.97f - 0.05f * (i - 1), k => c.Sweep * k + 0.0006f, End, lift, 2f + i, layer, i);
                    Edge(Knob.Nose, Along(0f, 0.97f - 0.05f * (i - 1), End, lift));
                }
                Edge(Knob.Nose, Along(0f, 0.97f, Front, thick));
                foreach (var knob in new[] { Knob.Paper, Knob.Wings })
                {
                    Edge(knob, Along(0f, 1f, Front)); Edge(knob, On(1f, Front(1f)), On(1f, Bend(1f)), On(1f, Back(1f))); Edge(knob, Along(1f, 0f, Back));
                }
                Edge(Knob.Flaps, Along(0f, 1f, Bend)); Edge(Knob.Flaps, On(1f, Bend(1f)), On(1f, Back(1f))); Edge(Knob.Flaps, Along(1f, 0f, Back)); Edge(Knob.Flaps, On(0f, Back(0f)), On(0f, Bend(0f)));
                Edge(Knob.Tilt, Along(0f, 1f, Front)); Edge(Knob.Tilt, Along(0f, 1f, Back));
                if (nose > 0.004f) // the beak of a glider
                {
                    int n = sheet.At.Count;
                    float w = Mathf.Lerp(0.004f, 0.021f, wide);
                    Vector3 a = On(0f, 0f, thick + 0.001f), tip = On(0f, -nose, thick - 0.003f), b = On(w / half, 0f, thick + 0.001f), d = On(w * 0.35f / half, -nose * 0.93f, thick - 0.002f);
                    a.x = tip.x = 0.0004f * big; // closed in the middle
                    Edge(Knob.Nose, tip, d, b);
                    foreach (var p in new[] { a, tip, d, b })
                    {
                        sheet.At.Add(Flip(p)); sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.9f, 0.1f, 1f, NosePart)); sheet.Uv.Add(new Vector4(p.x / big * Cm * side, -p.z / big * Cm, 0f, 0f));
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
                        for (int i = 0; i < 2; i++) { sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.25f, i == 0 ? 0.7f : 0.25f, 0f, KeelPart)); sheet.Uv.Add(new Vector4((i == 0 ? 0f : c.Keel) * Cm * side, z * Cm, 0f, 0f)); }
                        if (j == steps) break;
                        int a = n + j * 2;
                        if (side > 0) { sheet.Index.Add(a); sheet.Index.Add(a + 2); sheet.Index.Add(a + 1); sheet.Index.Add(a + 1); sheet.Index.Add(a + 2); sheet.Index.Add(a + 3); }
                        else { sheet.Index.Add(a); sheet.Index.Add(a + 1); sheet.Index.Add(a + 2); sheet.Index.Add(a + 1); sheet.Index.Add(a + 3); sheet.Index.Add(a + 2); }
                    }
                }
                float fin = c.Design.FinTall;
                if (fin <= 0f) Edge(Knob.Fins, On(1f, Front(1f)), On(1f, Back(1f))); // where they would be
                else // the tip of the wing, bent up
                {
                    int n = sheet.At.Count;
                    float zf = Front(1f), zb = Back(1f);
                    if (zb - zf < 0.045f) zf = zb - 0.045f;
                    Vector3 up = Vector3.up * ((fin * FinMore + FinLeast) * big);
                    Vector3 a = On(1f, zf), b = On(1f, zb), d = b + up, e = Vector3.Lerp(a, b, 0.45f) + up;
                    Edge(Knob.Fins, a, e, d, b, a);
                    Vector3[] all = { a, b, d, e };
                    for (int i = 0; i < 4; i++) { sheet.At.Add(Flip(all[i])); sheet.Normal.Add(Vector3.zero); sheet.Color.Add(new Color(0.125f, i < 2 ? 0.7f : 0f, 1f, FinPart)); sheet.Uv.Add(new Vector4((half + (i < 2 ? 0f : fin)) * Cm * side, -all[i].z / big * Cm, 0f, 0f)); }
                    if (side > 0) { sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 1); sheet.Index.Add(n); sheet.Index.Add(n + 3); sheet.Index.Add(n + 2); }
                    else { sheet.Index.Add(n); sheet.Index.Add(n + 1); sheet.Index.Add(n + 2); sheet.Index.Add(n); sheet.Index.Add(n + 2); sheet.Index.Add(n + 3); }
                }
            }
            // Level, to see the tilt against.
            float out_ = half * 1.12f * big;
            Edges[(int)Knob.Tilt].Add(new[] { new Vector3(-out_, top * big, (c.Balance - c.Sweep) * big), new Vector3(out_, top * big, (c.Balance - c.Sweep) * big) });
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
