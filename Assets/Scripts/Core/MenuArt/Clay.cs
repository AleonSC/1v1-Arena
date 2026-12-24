using System;
using System.Collections.Generic;
using UnityEngine;

namespace MenuArt
{
    /// <summary>What a shape is made of.</summary>
    public sealed class Stuff
    {
        public Color Color;
        /// <summary>0 = chalk, 1 = polished.</summary>
        public float Gloss = 0.35f;
        /// <summary>1 = reflects like metal, in its own colour.</summary>
        public float Metal;
        /// <summary>How brightly it shines by itself.</summary>
        public float Glow;
        /// <summary>1 = a real mirror, like a wet road. Floors only: it is slow.</summary>
        public float Mirror;
        /// <summary>For patterns: the colour at a point, measured from the middle of the shape. Alpha above 1 makes it glow.</summary>
        public Func<Vector3, Color> Paint;

        public Stuff(Color color, float gloss = 0.35f, float metal = 0f, float glow = 0f)
        {
            Color = color; Gloss = gloss; Metal = metal; Glow = glow;
        }

        public Stuff(Func<Vector3, Color> paint, float gloss = 0.2f) { Paint = paint; Gloss = gloss; Color = Color.white; }
    }

    /// <summary>A turn: a 3 x 3 matrix.</summary>
    readonly struct Spin
    {
        public readonly Vector3 X, Y, Z; // where the three axes end up

        public Spin(Vector3 x, Vector3 y, Vector3 z) { X = x; Y = y; Z = z; }

        /// <summary>Degrees, in Unity's order: z first, then x, then y.</summary>
        public static Spin Euler(float x, float y, float z)
        {
            float sx = Mathf.Sin(x * Mathf.Deg2Rad), cx = Mathf.Cos(x * Mathf.Deg2Rad), sy = Mathf.Sin(y * Mathf.Deg2Rad), cy = Mathf.Cos(y * Mathf.Deg2Rad);
            float sz = Mathf.Sin(z * Mathf.Deg2Rad), cz = Mathf.Cos(z * Mathf.Deg2Rad);
            return new Spin(new Vector3(cy * cz + sy * sx * sz, cx * sz, -sy * cz + cy * sx * sz),
                            new Vector3(-cy * sz + sy * sx * cz, cx * cz, sy * sz + cy * sx * cz),
                            new Vector3(sy * cx, -sx, cy * cx));
        }

        public static readonly Spin None = Euler(0, 0, 0);

        public Vector3 Out(Vector3 v) => X * v.x + Y * v.y + Z * v.z;
        public Spin Then(Spin outer) => new Spin(outer.Out(X), outer.Out(Y), outer.Out(Z));
    }

    /// <summary>One simple shape. It knows how far any point is from its surface, which is all the renderer needs.</summary>
    public sealed class Solid
    {
        internal enum Form { Ground, Ball, Egg, Limb, Box, Tube, Ring, Spun, Slab }

        internal Form form;
        internal Stuff stuff;
        internal float cx, cy, cz;          // where it is
        internal float a, b, c, round;      // its sizes
        internal float reach;               // everything lies within this distance of (bx, by, bz)
        internal float bx, by, bz;
        internal float dx, dy, dz, inverse; // limbs: from one end to the other
        internal float[] px, py, ex, ey, ei; // outlines: corners, edges and 1 / their squared length
        internal float blend;
        internal bool cut;
        internal Spin placed;               // how the scene had it turned
        internal Scene scene;
        bool turned;
        float xx, xy, xz, yx, yy, yz, zx, zy, zz;

        internal void Face(Spin s)
        {
            turned = s.X.x < 0.99999f || s.Y.y < 0.99999f;
            xx = s.X.x; xy = s.X.y; xz = s.X.z; yx = s.Y.x; yy = s.Y.y; yz = s.Y.z; zx = s.Z.x; zy = s.Z.y; zz = s.Z.z;
        }

        /// <summary>Turn it around its own middle, in degrees.</summary>
        public Solid Turn(float x, float y, float z)
        {
            Face(Spin.Euler(x, y, z).Then(placed));
            return this;
        }

        /// <summary>Grow together with the shape before it, as soft clay does. blend = how wide the seam is.</summary>
        public Solid Join(float blend = 0.05f) { scene.Merge(this, blend, false); return this; }
        /// <summary>Carve this shape out of the one before it.</summary>
        public Solid Cut(float blend = 0.01f) { scene.Merge(this, blend, true); return this; }

        internal void Local(ref float x, ref float y, ref float z)
        {
            x -= cx; y -= cy; z -= cz;
            if (!turned) return;
            float u = xx * x + xy * y + xz * z, v = yx * x + yy * y + yz * z;
            z = zx * x + zy * y + zz * z;
            x = u; y = v;
        }

        internal float Distance(float x, float y, float z)
        {
            x -= cx; y -= cy; z -= cz;
            if (turned)
            {
                float u = xx * x + xy * y + xz * z, v = yx * x + yy * y + yz * z;
                z = zx * x + zy * y + zz * z;
                x = u; y = v;
            }
            switch (form)
            {
                case Form.Ground: return y;
                case Form.Ball: return (float)Math.Sqrt(x * x + y * y + z * z) - a;
                case Form.Egg:
                {
                    float ex = x / a, ey = y / b, ez = z / c, k0 = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez);
                    if (k0 < 0.001f) return -Mathf.Min(a, Mathf.Min(b, c));
                    ex /= a; ey /= b; ez /= c;
                    return k0 * (k0 - 1f) / (float)Math.Sqrt(ex * ex + ey * ey + ez * ez);
                }
                case Form.Limb:
                {
                    float h = (x * dx + y * dy + z * dz) * inverse;
                    h = h < 0f ? 0f : h > 1f ? 1f : h;
                    x -= dx * h; y -= dy * h; z -= dz * h;
                    return (float)Math.Sqrt(x * x + y * y + z * z) - a - (b - a) * h;
                }
                case Form.Box: return Corner((x < 0f ? -x : x) - a, (y < 0f ? -y : y) - b, (z < 0f ? -z : z) - c) - round;
                case Form.Tube: return Corner((float)Math.Sqrt(x * x + z * z) - a, (y < 0f ? -y : y) - b, -1e6f) - round;
                case Form.Ring:
                {
                    float q = (float)Math.Sqrt(x * x + z * z) - a;
                    return (float)Math.Sqrt(q * q + y * y) - b;
                }
                case Form.Spun: return Outline((float)Math.Sqrt(x * x + z * z), y) - round;
                default: return Corner(Outline(x, y), (z < 0f ? -z : z) - c, -1e6f) - round;
            }
        }

        static float Corner(float x, float y, float z)
        {
            float most = x > y ? x : y;
            if (z > most) most = z;
            if (most <= 0f) return most;
            if (x < 0f) x = 0f;
            if (y < 0f) y = 0f;
            if (z < 0f) z = 0f;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }

        /// <summary>Distance to a closed outline, negative inside.</summary>
        float Outline(float x, float y)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = px.Length - 1; i < px.Length; j = i++)
            {
                float wx = x - px[i], wy = y - py[i], h = (wx * ex[i] + wy * ey[i]) * ei[i];
                h = h < 0f ? 0f : h > 1f ? 1f : h;
                float ox = wx - ex[i] * h, oy = wy - ey[i] * h, d = ox * ox + oy * oy;
                if (d < best) best = d;
                bool above = y >= py[i];
                if (above == y < py[j] && (ex[i] * wy > ey[i] * wx) == above) inside = !inside;
            }
            best = (float)Math.Sqrt(best);
            return inside ? -best : best;
        }

        internal void SetOutline(Vector2[] points)
        {
            int n = points.Length;
            px = new float[n]; py = new float[n]; ex = new float[n]; ey = new float[n]; ei = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 p = points[i], q = points[(i + n - 1) % n];
                px[i] = p.x; py[i] = p.y; ex[i] = q.x - p.x; ey[i] = q.y - p.y;
                ei[i] = 1f / Mathf.Max(1e-9f, ex[i] * ex[i] + ey[i] * ey[i]);
            }
        }
    }

    /// <summary>Shapes that belong together: joined, or carved out of each other.</summary>
    sealed class Piece
    {
        public readonly List<Solid> solids = new List<Solid>();
        public int layer;
        public bool endless;
        public float x, y, z, reach; // everything lies within this ball

        public void Measure()
        {
            endless = solids[0].form == Solid.Form.Ground;
            Vector3 low = Vector3.one * 1e6f, high = -low;
            foreach (var s in solids)
            {
                if (s.cut) continue;
                low = new Vector3(Mathf.Min(low.x, s.bx - s.reach), Mathf.Min(low.y, s.by - s.reach), Mathf.Min(low.z, s.bz - s.reach));
                high = new Vector3(Mathf.Max(high.x, s.bx + s.reach), Mathf.Max(high.y, s.by + s.reach), Mathf.Max(high.z, s.bz + s.reach));
            }
            var mid = (low + high) * 0.5f;
            x = mid.x; y = mid.y; z = mid.z;
            reach = 0f;
            foreach (var s in solids)
                if (!s.cut) reach = Mathf.Max(reach, (new Vector3(s.bx, s.by, s.bz) - mid).magnitude + s.reach + s.blend * 0.25f);
        }

        public float Distance(float px, float py, float pz)
        {
            float d = solids[0].Distance(px, py, pz);
            for (int i = 1; i < solids.Count; i++)
            {
                // Too far away to change anything? Its distance is then not worth working out.
                var s = solids[i];
                float k = s.blend, ox = px - s.bx, oy = py - s.by, oz = pz - s.bz, edge = s.reach + k + (s.cut ? -d : d);
                if (edge <= 0f || ox * ox + oy * oy + oz * oz > edge * edge) continue;
                float e = s.Distance(px, py, pz);
                if (s.cut)
                {
                    e = -e;
                    float h = k - (d > e ? d - e : e - d);
                    if (e > d) d = e;
                    if (h > 0f) d += h * h / (4f * k);
                }
                else
                {
                    float h = k - (d > e ? d - e : e - d);
                    if (e < d) d = e;
                    if (h > 0f) d -= h * h / (4f * k);
                }
            }
            return d;
        }

        /// <summary>The colour and shine at a point on the surface, mixed where shapes flow together.</summary>
        public Look SurfaceAt(float x, float y, float z)
        {
            var look = new Look(solids[0], x, y, z);
            float d = solids[0].Distance(x, y, z);
            for (int i = 1; i < solids.Count; i++)
            {
                var s = solids[i];
                float ox = x - s.bx, oy = y - s.by, oz = z - s.bz, edge = s.reach + s.blend + Mathf.Abs(d) + 0.01f;
                if (ox * ox + oy * oy + oz * oz > edge * edge) continue;
                float e = s.Distance(x, y, z);
                if (s.cut)
                {
                    if (-e > d - 0.004f && s.stuff != null) look = new Look(s, x, y, z);
                    d = Mathf.Max(d, -e);
                    continue;
                }
                float mix = Mathf.Clamp01(0.5f + 0.5f * (d - e) / Mathf.Max(0.004f, s.blend * 0.5f));
                if (mix > 0f) look = Look.Mix(look, new Look(s, x, y, z), mix);
                d = Mathf.Min(d, e);
            }
            return look;
        }
    }

    struct Look
    {
        public float r, g, b, gloss, metal, glow, mirror;

        public Look(Solid s, float x, float y, float z)
        {
            var c = s.stuff.Color;
            if (s.stuff.Paint != null)
            {
                s.Local(ref x, ref y, ref z);
                c = s.stuff.Paint(new Vector3(x, y, z));
            }
            r = c.r * c.r; g = c.g * c.g; b = c.b * c.b; // light adds up properly only without the screen's gamma
            gloss = s.stuff.Gloss; metal = s.stuff.Metal; glow = s.stuff.Glow + Mathf.Max(0f, c.a - 1f); mirror = s.stuff.Mirror;
        }

        public static Look Mix(Look a, Look b, float t)
        {
            a.r += (b.r - a.r) * t; a.g += (b.g - a.g) * t; a.b += (b.b - a.b) * t;
            a.gloss += (b.gloss - a.gloss) * t; a.metal += (b.metal - a.metal) * t; a.glow += (b.glow - a.glow) * t; a.mirror += (b.mirror - a.mirror) * t;
            return a;
        }
    }
}
