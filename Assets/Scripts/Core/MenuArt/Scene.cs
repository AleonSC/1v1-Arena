using System;
using System.Collections.Generic;
using UnityEngine;

namespace MenuArt
{
    /// <summary>One finished layer: its pixels and where they go, in canvas units from the middle (y down).</summary>
    public sealed class Picture
    {
        public int width, height;
        public Color32[] pixels;
        public Rect area;
    }

    /// <summary>
    /// A little diorama made of clay shapes, photographed on the processor so it can be done in the background.
    /// x is right, y is up, z is into the picture. The first layer is a full picture; every layer after it is cut out, so
    /// the menu can move it on its own. Build one, then call Render.
    /// </summary>
    public sealed partial class Scene
    {
        /// <summary>How much of the 300 x 240 canvas (and around it) a picture covers.</summary>
        public const float Size = 330f;

        public Vector3 Eye = new Vector3(0, 1, -8), Target = new Vector3(0, 1, 0);
        public float Fov = 30f;
        /// <summary>The main light: where it comes from and its colour. It casts the shadows.</summary>
        public Vector3 KeyFrom = new Vector3(-0.5f, 0.8f, -0.6f);
        public Color Key = new Color(1f, 0.96f, 0.88f);
        public float KeyPower = 2.1f, ShadowSoft = 9f;
        /// <summary>Light from everywhere: above and below.</summary>
        public Color Above = new Color(0.55f, 0.65f, 0.85f), Below = new Color(0.35f, 0.3f, 0.3f);
        /// <summary>Two lights from behind that draw a bright line around everything.</summary>
        public Vector3 RimFrom = new Vector3(0.8f, 0.5f, 0.6f), Rim2From = new Vector3(-0.8f, 0.4f, 0.6f);
        public Color Rim = new Color(1, 1, 1, 0.6f), Rim2 = new Color(1, 1, 1, 0f);
        /// <summary>What is behind it all: the colour at a spot on the canvas (from the middle, y up).</summary>
        public Func<float, float, Color> Backdrop = (x, y) => Color.gray;
        /// <summary>Far things fade into this.</summary>
        public Color Fog = Color.gray;
        public float FogFrom = 1000f, FogTo = 2000f;
        /// <summary>Shot on old black and white film, which hardly sees red.</summary>
        public bool BlackAndWhite;
        /// <summary>The layers are props for the menu to put anywhere: no shadows of them on the scenery.</summary>
        public bool Loose;

        struct Lamp { public Vector3 at; public Color color; public float range; }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Vector3> marks = new List<Vector3>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<int, Func<float, float, Color>> painted = new Dictionary<int, Func<float, float, Color>>();
        int layers = 1;

        Vector3 origin;
        Spin spin = Spin.None;
        float scale = 1f;

        /// <summary>A small coloured light without shadows.</summary>
        public void Light(Vector3 at, Color color, float range) => lamps.Add(new Lamp { at = origin + spin.Out(at) * scale, color = color, range = range * scale });

        /// <summary>Remembers where a spot ends up on the canvas (y down), for the menu to light it up.</summary>
        public void Mark(Vector3 at) => marks.Add(origin + spin.Out(at) * scale);

        /// <summary>What comes next goes on a new, separately moving layer, in front of the last one.</summary>
        public void Layer() => layers++;

        /// <summary>A layer that is painted instead of built: beams, splashes, haze. Gives the colour at a spot on the canvas; alpha = how solid.</summary>
        public void Layer(Func<float, float, Color> paint) => painted[layers++] = paint;

        /// <summary>What comes next is moved, turned (degrees) and sized like this. No arguments: back to normal.</summary>
        public void Place(Vector3 at = default, float x = 0f, float y = 0f, float z = 0f, float size = 1f)
        {
            origin = at; spin = Spin.Euler(x, y, z); scale = size;
        }

        internal void Place(Spin turn, float size)
        {
            origin = default; spin = turn; scale = size;
        }

        // ---------------------------------------------------------------- shapes

        Solid Add(Solid.Form form, Stuff stuff, Vector3 at, float reach)
        {
            at = origin + spin.Out(at) * scale;
            var s = new Solid { form = form, stuff = stuff, scene = this, placed = spin, cx = at.x, cy = at.y, cz = at.z, bx = at.x, by = at.y, bz = at.z, reach = reach * scale };
            s.Face(spin);
            var piece = new Piece { layer = layers - 1 };
            piece.solids.Add(s);
            pieces.Add(piece);
            return s;
        }

        internal void Merge(Solid s, float blend, bool cut)
        {
            var from = pieces[pieces.Count - 1];
            if (pieces.Count < 2 || from.solids.Count != 1 || from.solids[0] != s) throw new InvalidOperationException("Join or Cut a shape right after making it");
            pieces.RemoveAt(pieces.Count - 1);
            s.blend = Mathf.Max(0.0001f, blend * scale); s.cut = cut;
            pieces[pieces.Count - 1].solids.Add(s);
        }

        /// <summary>A flat floor without an end.</summary>
        public Solid Ground(float y, Stuff stuff) => Add(Solid.Form.Ground, stuff, new Vector3(0, y, 0), 1e6f);

        public Solid Ball(Vector3 at, float radius, Stuff stuff)
        {
            var s = Add(Solid.Form.Ball, stuff, at, radius);
            s.a = radius * scale;
            return s;
        }

        /// <summary>A ball with three different radii.</summary>
        public Solid Egg(Vector3 at, float x, float y, float z, Stuff stuff)
        {
            var s = Add(Solid.Form.Egg, stuff, at, Mathf.Max(x, Mathf.Max(y, z)));
            s.a = x * scale; s.b = y * scale; s.c = z * scale;
            return s;
        }

        /// <summary>A round-ended bar from one point to another, with a radius at each end.</summary>
        public Solid Limb(Vector3 from, Vector3 to, float radius, float endRadius, Stuff stuff)
        {
            var s = Add(Solid.Form.Limb, stuff, from, 0f);
            s.Face(Spin.None);
            var d = spin.Out(to - from) * scale;
            s.dx = d.x; s.dy = d.y; s.dz = d.z;
            s.inverse = 1f / Mathf.Max(1e-9f, d.sqrMagnitude);
            s.a = radius * scale; s.b = endRadius * scale;
            s.bx += d.x / 2f; s.by += d.y / 2f; s.bz += d.z / 2f;
            s.reach = d.magnitude / 2f + Mathf.Max(s.a, s.b);
            return s;
        }

        /// <summary>size = the full width, height and depth; round = how round the edges are.</summary>
        public Solid Box(Vector3 at, Vector3 size, float round, Stuff stuff)
        {
            var s = Add(Solid.Form.Box, stuff, at, size.magnitude / 2f);
            s.round = round * scale;
            s.a = size.x * scale / 2f - s.round; s.b = size.y * scale / 2f - s.round; s.c = size.z * scale / 2f - s.round;
            return s;
        }

        /// <summary>A standing cylinder.</summary>
        public Solid Tube(Vector3 at, float radius, float height, float round, Stuff stuff)
        {
            var s = Add(Solid.Form.Tube, stuff, at, new Vector2(radius, height / 2f).magnitude);
            s.round = round * scale;
            s.a = radius * scale - s.round; s.b = height * scale / 2f - s.round;
            return s;
        }

        /// <summary>A ring lying flat.</summary>
        public Solid Ring(Vector3 at, float radius, float thick, Stuff stuff)
        {
            var s = Add(Solid.Form.Ring, stuff, at, radius + thick);
            s.a = radius * scale; s.b = thick * scale;
            return s;
        }

        /// <summary>Turned on a lathe around y. The outline runs from top to bottom as x, y, x, y...; smooth = rounds it off.</summary>
        public Solid Spun(Vector3 at, Stuff stuff, float round, bool smooth, params float[] outline)
        {
            var line = Points(outline);
            if (smooth) line = Soften(line);
            float top = line[0].y, end = line[line.Count - 1].y;
            line.Insert(0, new Vector2(-0.3f * scale, top));
            line.Add(new Vector2(-0.3f * scale, end));
            return Outlined(Solid.Form.Spun, at, stuff, round, line, 0f);
        }

        /// <summary>A flat shape cut from a slab. The outline goes around once as x, y, x, y...</summary>
        public Solid Slab(Vector3 at, float depth, Stuff stuff, float round, params float[] outline) =>
            Outlined(Solid.Form.Slab, at, stuff, round, Points(outline), depth * scale / 2f - round * scale);

        Solid Outlined(Solid.Form form, Vector3 at, Stuff stuff, float round, List<Vector2> line, float half)
        {
            float reach = 0f;
            foreach (var p in line) reach = Mathf.Max(reach, p.magnitude);
            var s = Add(form, stuff, at, 0f);
            s.round = round * scale;
            s.c = half;
            s.reach = Mathf.Sqrt(reach * reach + half * half) + s.round;
            s.SetOutline(line.ToArray());
            return s;
        }

        List<Vector2> Points(float[] numbers)
        {
            var line = new List<Vector2>();
            for (int i = 0; i + 1 < numbers.Length; i += 2) line.Add(new Vector2(numbers[i], numbers[i + 1]) * scale);
            return line;
        }

        /// <summary>A curve through the points.</summary>
        static List<Vector2> Soften(List<Vector2> p)
        {
            var line = new List<Vector2>();
            for (int i = 0; i + 1 < p.Count; i++)
            {
                Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                for (int k = 0; k < 3; k++)
                {
                    float t = k / 3f;
                    line.Add((b * 2f + (c - a) * t + (a * 2f - b * 5f + c * 4f - d) * (t * t) + (b * 3f - a - c * 3f + d) * (t * t * t)) * 0.5f);
                }
            }
            line.Add(p[p.Count - 1]);
            return line;
        }
    }
}
