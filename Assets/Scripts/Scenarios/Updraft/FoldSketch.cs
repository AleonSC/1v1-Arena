using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>
    /// The plane that is being folded, from above and as flat as a drawing: the same shape that flies (Craft.cs), out of the same
    /// paper. It is drawn anew when a setting changes. The part of it that the chosen setting is about is in a picture of its own,
    /// so that it can shine.
    /// </summary>
    public sealed class FoldSketch
    {
        /// <summary>The room it has, in the UI's own measure. The tip of the nose is in the middle at the top.</summary>
        public const float Wide = 440f, High = 372f;
        const float Edge = 6f; // around the plane, for its outline

        readonly Color ink;
        Texture2D paper, part;
        Color32[] onPaper, onPart;
        Design shown;
        int row = -1, w, h;
        float dots;
        Craft craft;
        float beak, scale;

        public FoldSketch(Color ink) => this.ink = ink;

        public void Destroy()
        {
            if (paper != null) Object.Destroy(paper);
            if (part != null) Object.Destroy(part);
            paper = part = null;
            row = -1;
        }

        /// <summary>A spot on the right wing, from the tip of the nose. k: how far out; j: how far from the wing's front edge to its back. Both 0 to 1.</summary>
        public Vector2 On(float k, float j) => new Vector2(craft.Span * 0.5f * k, beak + craft.Sweep * k + Mathf.Lerp(craft.Root, craft.Tip, k) * j) * scale;

        /// <summary>Before anything else is asked of it.</summary>
        public void Set(Craft c, int row)
        {
            float fine = Mathf.Clamp(UI.Scale, 0.6f, 1.5f);
            bool same = paper != null && shown.Same(c.Design) && dots == fine;
            if (same && this.row == row) return;
            craft = c; shown = c.Design; this.row = row;
            // As FoldPlane.cs folds it.
            beak = Mathf.Lerp(0f, 0.036f, c.Design.Wide); // shorter, and wider: from above it would only be a stick
            if (beak < 0.004f) beak = 0f;
            scale = Mathf.Min((Wide - 2f * Edge) / c.Span, (High - 2f * Edge) / (beak + Mathf.Max(c.Root, c.Sweep + c.Tip)));
            if (paper == null || dots != fine)
            {
                Destroy();
                this.row = row;
                dots = fine; w = Mathf.RoundToInt(Wide * dots); h = Mathf.RoundToInt(High * dots);
                Texture2D New() => new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                paper = New(); part = New();
                onPaper = new Color32[w * h]; onPart = new Color32[w * h];
            }
            Paint();
        }

        /// <summary>nose: where the tip of it is. k: how large. lit: how brightly the part shines.</summary>
        public void Draw(Vector2 nose, float k, Color light, float lit)
        {
            if (paper == null) return;
            var r = new Rect(nose.x - Wide * 0.5f * k, nose.y - Edge * k, Wide * k, High * k);
            UI.Image(r, paper);
            UI.Image(r, part, UI.Alpha(light, lit));
        }

        void Paint()
        {
            var d = craft.Design;
            float half = craft.Span * 0.5f, unit = 1f / (dots * scale), nose = d.Heavy, wide = d.Wide;
            // Half of the plane, down the middle of the sheet: beak, front edge, tip, back edge.
            float beakWide = beak > 0f ? Mathf.Lerp(0.010f, 0.044f, wide) : 0f, front = craft.Sweep * beakWide / half;
            Vector2 tipFront = new Vector2(half, beak + craft.Sweep), tipBack = new Vector2(half, beak + craft.Sweep + craft.Tip), back = new Vector2(0f, beak + craft.Root);
            var shape = beak > 0f
                ? new[] { new Vector2(-beakWide * 0.28f, 0f), new Vector2(beakWide * 0.28f, 0f), new Vector2(beakWide, beak + front), tipFront, tipBack, back, new Vector2(-tipBack.x, tipBack.y), new Vector2(-half, tipFront.y), new Vector2(-beakWide, beak + front) }
                : new[] { Vector2.zero, tipFront, tipBack, back, new Vector2(-tipBack.x, tipBack.y), new Vector2(-half, tipFront.y) };

            // What it is made of, and how the parts of it are told apart.
            const float Hinge = 0.80f;
            var sheet = d.Paper == 0 ? new Color(0.95f, 0.88f, 0.90f, 0.80f) : d.Paper == 1 ? new Color(1f, 0.957f, 0.90f) : new Color(0.87f, 0.71f, 0.51f);
            Color fold = Color.Lerp(sheet, ink, 0.40f), deep = Color.Lerp(sheet, ink, 0.62f), line = FoldPens.Plum, ruled = new Color(0.36f, 0.50f, 0.80f);
            fold.a = deep.a = 1f;
            float band = Mathf.Lerp(0.16f, 0.50f, nose), fin = d.Fins == 0 ? 0.05f : 0.08f + 0.035f * d.Fins, bent = d.FlapAngle;
            int folds = 1 + d.Nose / 2;
            float thin = 0.9f * unit * dots; // half of a thin line

            Color32 none = new Color32(255, 255, 255, 0);
            int middle = w / 2;
            for (int y = 0; y < h; y++)
            {
                int line_ = (h - 1 - y) * w;
                float z = ((y + 0.5f) / dots - Edge) / scale;
                for (int x = 0; x <= middle; x++)
                {
                    float at = (x + 0.5f) * unit, out_ = FoldPens.Outside(new Vector2(at, z), shape) / unit;
                    Color32 a = none, b = none;
                    if (out_ < 3f)
                    {
                        float k = Mathf.Clamp01(at / half), behind = z - beak - craft.Sweep * k, chord = Mathf.Lerp(craft.Root, craft.Tip, k), j = behind / chord;
                        var c = sheet;
                        if (d.Paper == 1) c = Color.Lerp(c, ruled, 0.38f * Near(Mathf.Repeat(z, 0.0125f) - 0.00625f, unit * 0.8f, unit));
                        else if (d.Paper == 2) c = Color.Lerp(c, new Color(0.70f, 0.53f, 0.34f), 0.35f * Mathf.PerlinNoise(at * 900f, z * 120f));
                        // The flaps catch the light when they are bent up, and lose it when they are bent down.
                        bool flaps = j > Hinge;
                        if (flaps) c = Color.Lerp(c, bent > 0f ? Color.white : line, Mathf.Clamp01(0.06f * Mathf.Abs(bent)));
                        if (bent != 0f) c = Color.Lerp(c, line, 0.55f * Near(behind - chord * Hinge, thin, unit));
                        // The paper that is folded into the nose: more of it is wider, and in more folds.
                        bool nosed = z < beak + front && at < beakWide;
                        for (int i = 1; i <= folds; i++)
                        {
                            float end = chord * band * (1f - 0.62f * (i - 1f) / folds) * (1f - 0.35f * k);
                            if (behind < end) { c = i % 2 == 1 ? fold : deep; nosed = true; }
                            c = Color.Lerp(c, line, 0.35f * Near(behind - end, thin, unit));
                        }
                        if (beak > 0f && z < beak + front) c = fold;
                        bool finned = k > 1f - fin;
                        if (finned) c = ink;
                        c = Color.Lerp(c, line, 0.45f * Near(at - half * (1f - fin), thin, unit));
                        // Down the middle, and all around.
                        c = Color.Lerp(c, line, Mathf.Clamp01(1.4f - at / unit / dots));
                        float rim = Mathf.Clamp01(out_ / dots + 1.7f);
                        c = Color.Lerp(c, line, rim);
                        c.a *= Mathf.Clamp01(1.5f * dots + 0.5f - out_);
                        a = c;
                        bool lit = (Knob)row switch { Knob.Paper => true, Knob.Wings => true, Knob.Nose => nosed && !finned, Knob.Flaps => flaps && !finned, Knob.Tilt => j < 0.14f, _ => finned };
                        if (lit) b = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - out_) * (1f - rim) * (row <= (int)Knob.Wings ? 0.42f : 1f));
                    }
                    int right = line_ + Mathf.Min(w - 1, middle + x), left = line_ + Mathf.Max(0, w - 1 - middle - x);
                    onPaper[right] = onPaper[left] = a;
                    onPart[right] = onPart[left] = b;
                }
            }
            paper.SetPixels32(onPaper); paper.Apply();
            part.SetPixels32(onPart); part.Apply();
        }

        /// <summary>1 on a line, 0 beside it.</summary>
        static float Near(float off, float half, float unit) => Mathf.Clamp01((half - Mathf.Abs(off)) / unit + 0.5f);
    }
}
