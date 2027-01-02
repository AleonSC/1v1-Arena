using System.Collections.Generic;
using UnityEngine;
using Split.Sim;

namespace Split
{
    /// <summary>A ring on the floor.</summary>
    public sealed class Ring
    {
        static readonly int hue = Shader.PropertyToID("_Hue"), mark = Shader.PropertyToID("_Mark");
        static Material look;
        readonly Piece piece;
        public float Dashes, Fill, Alpha = 1f;
        float r;
        Color color;

        public Ring(Transform parent, Color c, float r, float dashes = 0f, float fill = 0f)
        {
            if (look == null) look = SplitLook.Glow(0, 3, -4f);
            piece = new Piece(parent, SplitLook.Kept("ring", Square), look, "Ring") { Shown = false };
            this.r = r; Dashes = dashes; Fill = fill; color = c;
        }
        static Form Square()
        {
            var w = new Color32(255, 255, 255, 255);
            return new Form { At = new[] { new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f) }, Facing = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, Color = new[] { w, w, w, w },
                More = new[] { new Vector4(0, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(1, 1, 0, 0), new Vector4(1, 0, 0, 0) }, Turns = new[] { 0, 1, 2, 0, 2, 3 } };
        }
        public bool Shown { get => piece.Shown; set => piece.Shown = value; }
        public void Set(Vector3 at, float radius = -1f, Color? c = null, float turn = 0f)
        {
            if (radius > 0f) r = radius;
            color = c ?? color;
            piece.Shown = true;
            piece.Put(at, Quaternion.Euler(0f, turn, 0f), r + 0.2f);
            piece.Set(hue, color); piece.Set(mark, new Vector4(r, Dashes, Fill, Alpha));
        }
        public void Away() => piece.Away();
    }

    /// <summary>What is drawn on the floor for whoever's turn it is: how far they get, the way there, and who would mind.</summary>
    public sealed class SplitMarks
    {
        public readonly Ring Active, Range, Area, Land, Aim;
        readonly Ring[] danger = new Ring[6];
        readonly Piece reach, dots;
        readonly Mesh dotted;
        readonly Texture2D field;
        readonly Color32[] px = new Color32[Rules.NX * Rules.NY];
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color32> color = new List<Color32>();
        readonly List<Vector4> corner = new List<Vector4>();
        readonly List<int> turns = new List<int>();
        static readonly int hue = Shader.PropertyToID("_Hue");
        public Game Floor;

        public SplitMarks(Transform parent)
        {
            Active = new Ring(parent, Color.white, 0.62f, 14f); Range = new Ring(parent, SplitLook.Hex(0xefe6d2), 5f, 0f, 0.05f); Area = new Ring(parent, SplitLook.Hex(0xff8a2a), 3f, 0f, 0.35f);
            Land = new Ring(parent, Color.white, 0.42f, 0f, 0.25f); Aim = new Ring(parent, Color.white, 0.6f, 0f, 0.3f);
            for (int i = 0; i < danger.Length; i++) danger[i] = new Ring(parent, SplitLook.Hex(0xff3b2a), 0.62f, 0f, 0.35f);
            field = new Texture2D(Rules.NX, Rules.NY, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var look = SplitLook.Glow(2, 1, -2f);
            look.SetTexture("_Field", field);
            reach = new Piece(parent, new Mesh(), look, "Reach") { Shown = false };
            dotted = new Mesh { name = "Split way" };
            dotted.MarkDynamic();
            dots = new Piece(parent, dotted, SplitLook.Glow(1, 4, -6f), "Way") { Shown = false };
        }

        public void Room(Game floor, int n)
        {
            Floor = floor;
            reach.Mesh = SplitLook.Kept("reach" + n, () =>
            {
                var c = new List<Vector3>(); var uv = new List<Vector4>(); var t = new List<int>();
                for (int y = 0; y < Rules.H; y++) for (int x = 0; x < Rules.W; x++)
                {
                    float h = (float)floor.Height(x + 0.5, y + 0.5);
                    if (floor.Solid(x + 0.5, y + 0.5) || h < -1f) continue;
                    int k = c.Count;
                    for (int i = 0; i < 4; i++) { int a = x + (i == 1 || i == 2 ? 1 : 0), b = y + (i > 1 ? 1 : 0); c.Add(SplitBoard.At(a, b, h + 0.045f)); uv.Add(new Vector4((float)a / Rules.W, (float)b / Rules.H, 0f, 0f)); }
                    t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
                }
                var up = new Vector3[c.Count]; var w = new Color32[c.Count];
                for (int i = 0; i < up.Length; i++) { up[i] = Vector3.up; w[i] = new Color32(255, 255, 255, 255); }
                return new Form { At = c.ToArray(), Facing = up, Color = w, More = uv.ToArray(), Turns = t.ToArray() };
            });
            Hush();
            reach.Shown = false; Active.Shown = false;
        }

        public void Hush()
        {
            Range.Shown = Area.Shown = Land.Shown = Aim.Shown = dots.Shown = false;
            foreach (var d in danger) d.Shown = false;
        }

        /// <summary>Everywhere that is no further than this.</summary>
        public void Reach(Field f, double left, int side)
        {
            if (f == null || left < 0.3) { reach.Shown = false; return; }
            for (int k = 0; k < px.Length; k++)
            {
                double v = f.Grid[k] > 1 || f.Cost[k] >= Field.Never ? -1 : System.Math.Max(-1, System.Math.Min(1, (left - f.Cost[k]) / 2.2));
                byte b = (byte)((v * 0.5 + 0.5) * 255);
                px[k] = new Color32(b, b, b, 255);
            }
            field.SetPixels32(px);
            field.Apply(false);
            reach.Shown = true;
            reach.Set(hue, SplitLook.Tint[side]);
        }
        public void Unreach() => reach.Shown = false;

        /// <summary>Dots along a way, red from where the legs give out.</summary>
        public void Way(Way p, double left, Color c)
        {
            at.Clear(); color.Clear(); corner.Clear(); turns.Clear();
            double run = 0, next = 0.35;
            for (int i = 1; i < p.Spots.Count && at.Count < 640; i++)
            {
                Spot a = p.Spots[i - 1], b = p.Spots[i];
                double l = Spot.Far(a, b), slow = Floor.Length(a, b) / System.Math.Max(l, 0.001);
                for (; next <= run + l && at.Count < 640; next += 0.3)
                {
                    var s = Spot.Between(a, b, (next - run) / l);
                    var q = SplitBoard.At(s.X, s.Y, High(s.X, s.Y) + 0.07f);
                    Color32 hue = next * slow <= left + 0.06 ? c : SplitLook.Hex(0xff3b2a);
                    int k = at.Count;
                    for (int j = 0; j < 4; j++) { float x = j < 2 ? -1f : 1f, z = j == 1 || j == 2 ? 1f : -1f; at.Add(q + new Vector3(x * 0.085f, 0f, z * 0.085f)); corner.Add(new Vector4(x, z, 0f, 0f)); color.Add(hue); }
                    turns.Add(k); turns.Add(k + 1); turns.Add(k + 2); turns.Add(k); turns.Add(k + 2); turns.Add(k + 3);
                }
                run += l;
            }
            dots.Shown = at.Count > 0;
            if (at.Count == 0) return;
            dotted.Clear();
            dotted.SetVertices(at); dotted.SetColors(color); dotted.SetUVs(0, corner); dotted.SetTriangles(turns, 0);
            dotted.RecalculateBounds();
        }
        public void Danger(int i, Vector3 at, float r) { if (i < danger.Length) danger[i].Set(at, r); }

        /// <summary>How high one stands there; a hole counts as the floor.</summary>
        public float High(double x, double y) { double h = Floor.Height(x, y); return h < -1 ? 0f : (float)h; }
    }
}
