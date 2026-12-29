using System;
using System.Collections.Generic;
using UnityEngine;

namespace MenuArt
{
    /// <summary>
    /// How a scene becomes a picture. For every pixel, walk along its line of sight in steps as long as the distance to
    /// the nearest shape, until something is hit; then light that spot.
    /// </summary>
    public sealed partial class Scene
    {
        const int Tile = 16;
        const float Vivid = 1.18f;

        /// <summary>A handful of neighbouring pieces, to be ruled out together.</summary>
        sealed class Bunch
        {
            public Piece[] pieces;
            public int layer;
            public float x, y, z, reach;
        }

        Piece[] all, near, blockers, mirror;
        Bunch[] bunches;
        Piece[] crossed;
        float[] enter, leave;
        int nearCount, shading;
        Vector3 right, up, forward, key, rim, rim2;
        float zoom; // canvas unit → sideways step at distance 1
        float pixel; // width of a pixel at distance 1

        public List<Picture> Render(int size)
        {
            forward = (Target - Eye).normalized;
            right = Vector3.Cross(Vector3.up, forward).normalized;
            up = Vector3.Cross(forward, right);
            key = KeyFrom.normalized; rim = RimFrom.normalized; rim2 = Rim2From.normalized;
            zoom = Mathf.Tan(Fov * Mathf.Deg2Rad / 2f) / (Size / 2f);
            pixel = zoom * Size / size;
            foreach (var p in pieces) p.Measure();
            all = pieces.ToArray();
            near = new Piece[all.Length];
            blockers = new Piece[all.Length];
            mirror = new Piece[all.Length];
            crossed = new Piece[all.Length];
            enter = new float[all.Length];
            leave = new float[all.Length];

            Bundle();
            var made = new List<Picture>();
            for (int i = 0; i < layers; i++) made.Add(painted.TryGetValue(i, out var paint) ? Brush(paint, size) : Shoot(i, size));
            return made;
        }

        /// <summary>Neighbours in the list are mostly neighbours in the scene.</summary>
        void Bundle()
        {
            var list = new List<Bunch>();
            for (int i = 0; i < all.Length;)
            {
                var some = new List<Piece>();
                int layer = all[i].layer;
                for (; i < all.Length && all[i].layer == layer && some.Count < 10; i++) if (!all[i].endless) some.Add(all[i]);
                if (some.Count == 0) continue;
                var mid = Vector3.zero;
                foreach (var p in some) mid += new Vector3(p.x, p.y, p.z) * (1f / some.Count);
                var b = new Bunch { pieces = some.ToArray(), layer = layer, x = mid.x, y = mid.y, z = mid.z };
                foreach (var p in some) b.reach = Mathf.Max(b.reach, (new Vector3(p.x, p.y, p.z) - mid).magnitude + p.reach);
                list.Add(b);
            }
            bunches = list.ToArray();
        }

        /// <summary>A painted layer.</summary>
        Picture Brush(Func<float, float, Color> paint, int size)
        {
            var colors = new Vector3[size * size];
            var cover = new float[size * size];
            float unit = Size / size, half = Size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var c = paint((x + 0.5f) * unit - half, half - (y + 0.5f) * unit);
                    colors[y * size + x] = new Vector3(c.r, c.g, c.b);
                    cover[y * size + x] = Mathf.Clamp01(c.a);
                }
            return Develop(1, size, colors, cover);
        }

        /// <summary>A layer of shapes.</summary>
        Picture Shoot(int layer, int size)
        {
            var colors = new Vector3[size * size]; // as shown on screen, 0..1
            var cover = new float[size * size];
            var seen = new Piece[size * size];
            float unit = Size / size, half = Size / 2f;
            shading = layer;
            for (int ty = 0; ty < size; ty += Tile)
                for (int tx = 0; tx < size; tx += Tile)
                {
                    Gather(layer, (tx + Tile / 2) * unit - half, half - (ty + Tile / 2) * unit, Tile * 0.5f * 1.5f * unit * zoom);
                    if (nearCount == 0 && layer > 0) continue;
                    for (int y = ty; y < Mathf.Min(size, ty + Tile); y++)
                        for (int x = tx; x < Mathf.Min(size, tx + Tile); x++)
                        {
                            int i = y * size + x;
                            float cx = (x + 0.5f) * unit - half, cy = half - (y + 0.5f) * unit;
                            var d = Ray(cx, cy);
                            float t = Walk(Eye, d, 0.5f, near, nearCount, out seen[i]);
                            if (layer == 0 || seen[i] != null) colors[i] = Seen(seen[i], d, t, cx, cy);
                            cover[i] = layer == 0 || seen[i] != null ? 1f : 0f;
                        }
                }

            // Look again, more closely, wherever neighbours differ: 1 = an edge between two shapes, 2 = an edge in a pattern.
            var rough = new byte[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    if (x + 1 < size) Compare(i, i + 1);
                    if (y + 1 < size) Compare(i, i + size);
                }
            void Compare(int i, int j)
            {
                float r = colors[i].x - colors[j].x, g = colors[i].y - colors[j].y, b = colors[i].z - colors[j].z, apart = r * r + g * g + b * b;
                byte kind = (byte)(seen[i] == seen[j] ? apart > 0.04f ? 2 : 0 : apart > 0.004f || layer > 0 ? 1 : 0);
                if (kind > rough[i]) rough[i] = kind;
                if (kind > rough[j]) rough[j] = kind;
            }

            var sharp = (Vector3[])colors.Clone();
            for (int ty = 0; ty < size; ty += Tile)
                for (int tx = 0; tx < size; tx += Tile)
                {
                    bool gathered = false;
                    for (int y = ty; y < Mathf.Min(size, ty + Tile); y++)
                        for (int x = tx; x < Mathf.Min(size, tx + Tile); x++)
                        {
                            int i = y * size + x;
                            if (rough[i] == 0) continue;
                            if (!gathered) Gather(layer, (tx + Tile / 2) * unit - half, half - (ty + Tile / 2) * unit, Tile * 0.5f * 1.5f * unit * zoom);
                            gathered = true;
                            Vector3 sum = Vector3.zero;
                            int hits = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                float cx = (x + (k == 0 ? 0.125f : k == 1 ? 0.625f : k == 2 ? 0.375f : 0.875f)) * unit - half, cy = half - (y + 0.125f + k * 0.25f) * unit;
                                var d = Ray(cx, cy);
                                Piece hit = null;
                                float t = rough[i] > 1 && seen[i] == null ? 0f : Walk(Eye, d, 0.5f, near, nearCount, out hit);
                                if (layer > 0 && hit == null) continue;
                                hits++;
                                // At an edge between shapes, each one's colour is already known from the pixels around.
                                int same = rough[i] > 1 ? -1 : hit == seen[i] ? i : x > 0 && hit == seen[i - 1] ? i - 1 : x + 1 < size && hit == seen[i + 1] ? i + 1
                                         : y > 0 && hit == seen[i - size] ? i - size : y + 1 < size && hit == seen[i + size] ? i + size : -1;
                                sum += same >= 0 ? colors[same] : Seen(hit, d, t, cx, cy);
                            }
                            if (hits > 0) sharp[i] = sum * (1f / hits);
                            cover[i] = hits / 4f;
                        }
                }
            return Develop(layer, size, sharp, cover);
        }

        /// <summary>Trim a layer to what is on it, and turn it into pixels.</summary>
        Picture Develop(int layer, int size, Vector3[] colors, float[] cover)
        {
            int x0 = 0, y0 = 0, x1 = size, y1 = size;
            if (layer > 0)
            {
                x0 = y0 = size; x1 = y1 = 0;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        if (cover[y * size + x] > 0f) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y + 1); }
                if (x1 <= x0) { x0 = y0 = 0; x1 = y1 = 1; }
                x0 = Mathf.Max(0, x0 - 2); y0 = Mathf.Max(0, y0 - 2); x1 = Mathf.Min(size, x1 + 2); y1 = Mathf.Min(size, y1 + 2);
            }
            int w = x1 - x0, h = y1 - y0;
            float unit = Size / size;
            var made = new Picture { width = w, height = h, pixels = new Color32[w * h], area = new Rect(x0 * unit - Size / 2f, y0 * unit - Size / 2f, w * unit, h * unit) };

            // See-through pixels take their neighbours' colour, or edges would pick up black when the picture is scaled.
            if (layer > 0)
                for (int pass = 0; pass < 6; pass++)
                {
                    var next = new List<KeyValuePair<int, Vector3>>();
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            int i = y * size + x, n = 0;
                            if (cover[i] != 0f) continue;
                            var sum = Vector3.zero;
                            if (x > x0 && cover[i - 1] != 0f) { sum += colors[i - 1]; n++; }
                            if (x + 1 < x1 && cover[i + 1] != 0f) { sum += colors[i + 1]; n++; }
                            if (y > y0 && cover[i - size] != 0f) { sum += colors[i - size]; n++; }
                            if (y + 1 < y1 && cover[i + size] != 0f) { sum += colors[i + size]; n++; }
                            if (n > 0) next.Add(new KeyValuePair<int, Vector3>(i, sum * (1f / n)));
                        }
                    foreach (var one in next) { colors[one.Key] = one.Value; cover[one.Key] = -1f; }
                }

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y + y0) * size + x + x0;
                    var c = colors[i];
                    if (BlackAndWhite)
                    {
                        float g = Mathf.Clamp01(c.x * 0.1f + c.y * 0.5f + c.z * 0.4f);
                        g = Mathf.Lerp(g, g * g * (3f - 2f * g), 0.7f);
                        c = new Vector3(g, g * 0.992f, g * 0.968f);
                    }
                    // Textures start at the bottom.
                    made.pixels[(h - 1 - y) * w + x] = new Color32(Level(c.x, x, y), Level(c.y, x, y), Level(c.z, x, y), (byte)(Mathf.Clamp01(cover[i]) * 255f + 0.5f));
                }
            return made;
        }

        /// <summary>0..1 to 0..255, with a fine grain so that smooth skies show no bands.</summary>
        static byte Level(float v, int x, int y)
        {
            float grain = (0.06711056f * x + 0.00583715f * y) % 1f * 52.9829189f % 1f;
            return (byte)(Mathf.Clamp01(v) * 254f + grain);
        }

        // ---------------------------------------------------------------- looking

        /// <summary>Find the pieces that a patch of the picture can see. wide = half its size at distance 1.</summary>
        void Gather(int layer, float x, float y, float wide)
        {
            var d = Ray(x, y);
            nearCount = 0;
            foreach (var p in all)
            {
                if (p.layer != layer) continue;
                if (!p.endless)
                {
                    float ox = p.x - Eye.x, oy = p.y - Eye.y, oz = p.z - Eye.z, along = ox * d.x + oy * d.y + oz * d.z;
                    float off = Mathf.Sqrt(Mathf.Max(0f, ox * ox + oy * oy + oz * oz - along * along));
                    if (along < -p.reach || off > p.reach + (along + p.reach) * wide * 1.1f) continue;
                }
                near[nearCount++] = p;
            }
        }

        /// <summary>The marks, on the canvas. Call after Render.</summary>
        public Vector2[] Marks()
        {
            var spots = new Vector2[marks.Count];
            for (int i = 0; i < spots.Length; i++)
            {
                var to = marks[i] - Eye;
                float k = 1f / (Vector3.Dot(to, forward) * zoom);
                spots[i] = new Vector2(Vector3.Dot(to, right) * k, -Vector3.Dot(to, up) * k);
            }
            return spots;
        }

        Vector3 Ray(float x, float y) => (forward + right * (x * zoom) + up * (y * zoom)).normalized;

        /// <summary>What a line of sight ends at: a shape, or the backdrop.</summary>
        Vector3 Seen(Piece hit, Vector3 d, float t, float cx, float cy)
        {
            if (hit != null) return Foggy(Shade(hit, Eye + d * t, d, t, true), t);
            var back = Backdrop(cx, cy);
            return new Vector3(back.r, back.g, back.b);
        }

        /// <summary>Follow a line until it hits something; returns how far that is.</summary>
        float Walk(Vector3 from, Vector3 d, float t, Piece[] among, int count, out Piece hit)
        {
            const float far = 200f;
            float end = far;
            Piece floor = null;
            hit = null;
            // Where does the line enter and leave each piece's surroundings? Outside of those it needs no attention.
            int met = 0;
            for (int i = 0; i < count; i++)
            {
                var p = among[i];
                if (p.endless) // a floor needs no walking
                {
                    float down = d.y < 0f ? (p.solids[0].cy - from.y) / d.y : far;
                    if (down < end) { end = down; floor = p; }
                    continue;
                }
                float x = p.x - from.x, y = p.y - from.y, z = p.z - from.z, along = x * d.x + y * d.y + z * d.z;
                float half = p.reach * p.reach - (x * x + y * y + z * z - along * along);
                if (half <= 0f) continue;
                half = (float)Math.Sqrt(half);
                if (along + half < t) continue;
                enter[met] = along - half; leave[met] = along + half; crossed[met++] = p;
            }
            for (int step = 0; step < 110 && met > 0; step++)
            {
                float closest = far;
                Piece who = null;
                for (int i = 0; i < met; i++)
                {
                    if (t < enter[i])
                    {
                        if (enter[i] - t + 0.001f < closest) { closest = enter[i] - t + 0.001f; who = null; }
                        continue;
                    }
                    if (t > leave[i]) // done with this one
                    {
                        met--;
                        crossed[i] = crossed[met]; enter[i] = enter[met]; leave[i] = leave[met];
                        i--;
                        continue;
                    }
                    float e = crossed[i].Distance(from.x + d.x * t, from.y + d.y * t, from.z + d.z * t);
                    if (e < closest) { closest = e; who = crossed[i]; }
                }
                if (who != null && closest < pixel * t * 0.35f) { hit = who; return t; }
                t += closest * (who == null ? 1f : 0.92f);
                if (t > end) break;
            }
            hit = floor;
            return end;
        }

        Vector3 Foggy(Vector3 lit, float t)
        {
            float fog = Mathf.Clamp01((t - FogFrom) / (FogTo - FogFrom));
            return fog > 0f ? lit + (new Vector3(Fog.r, Fog.g, Fog.b) - lit) * fog : lit;
        }

        /// <summary>What a mirror at a spot shows in a direction, as light.</summary>
        Vector3 Mirrored(Vector3 at, Vector3 d, float t)
        {
            int count = Along(at, d, 0f, mirror);
            Vector3 seen;
            float further = Walk(at, d, 0.02f, mirror, count, out var hit);
            if (hit != null) seen = Foggy(Shade(hit, at + d * further, d, t + further, false), t + further);
            else
            {
                float ahead = Mathf.Max(0.05f, Vector3.Dot(d, forward)) * zoom;
                var c = Backdrop(Vector3.Dot(d, right) / ahead, Vector3.Dot(d, up) / ahead);
                seen = new Vector3(c.r, c.g, c.b);
            }
            return new Vector3(seen.x * seen.x, seen.y * seen.y, seen.z * seen.z);
        }

        // ---------------------------------------------------------------- light

        Vector3 Shade(Piece piece, Vector3 at, Vector3 view, float t, bool mirrors)
        {
            // Which way the surface faces: away from where the distance shrinks.
            float e = Mathf.Max(0.0015f, pixel * t * 0.6f);
            float n0 = piece.Distance(at.x + e, at.y - e, at.z - e), n1 = piece.Distance(at.x - e, at.y - e, at.z + e);
            float n2 = piece.Distance(at.x - e, at.y + e, at.z - e), n3 = piece.Distance(at.x + e, at.y + e, at.z + e);
            var n = new Vector3(n0 - n1 - n2 + n3, -n0 - n1 + n2 + n3, -n0 + n1 - n2 + n3).normalized;
            var look = piece.SurfaceAt(at.x, at.y, at.z);

            float facing = Mathf.Clamp01(-Vector3.Dot(n, view)), edge = 1f - facing;
            float open = mirrors ? Openness(at, n) : 0.8f; // what is seen in a mirror gets less care, and no shadows

            // The main light, wrapped a little around the edge of its shadow so that round things look soft.
            float toKey = Vector3.Dot(n, key), direct = Mathf.Max(0f, (toKey + 0.12f) / 1.12f);
            if (direct > 0f && mirrors) direct *= Shadow(at + n * (e * 2f), key);

            float sky = n.y * 0.5f + 0.5f, matte = 1f - look.metal, soft = open * 0.62f;
            float r = Key.r * KeyPower * direct + Mix(Below.r, Above.r, sky) * soft;
            float g = Key.g * KeyPower * direct + Mix(Below.g, Above.g, sky) * soft;
            float b = Key.b * KeyPower * direct + Mix(Below.b, Above.b, sky) * soft;

            // Shine: highlights, and a soft mirror image of the surroundings.
            var bounce = view - n * (2f * Vector3.Dot(view, n));
            float power = 6f + 250f * look.gloss * look.gloss * look.gloss, strength = 0.06f + 2.2f * look.gloss * look.gloss;
            float fresnel = edge * edge; fresnel *= fresnel * edge;
            float sr = 0f, sg = 0f, sb = 0f;
            float spark = Mathf.Max(0f, Vector3.Dot(bounce, key));
            spark = spark > 0f ? (float)Math.Pow(spark, power) * strength * direct : 0f;
            sr += Key.r * spark; sg += Key.g * spark; sb += Key.b * spark;
            float shimmer = (0.2f + 0.8f * look.gloss) * open;
            var around = Around(bounce, look.gloss);
            if (look.metal > 0f) // bright and nearly colourless, so that gold stays gold under a blue sky
            {
                float grey = (around.x + around.y + around.z) * 0.45f;
                around += (new Vector3(grey, grey, grey) - around) * (0.75f * look.metal);
            }
            sr += around.x * shimmer; sg += around.y * shimmer; sb += around.z * shimmer;

            foreach (var lamp in lamps)
            {
                var to = lamp.at - at;
                float far = to.magnitude;
                if (far >= lamp.range) continue;
                to = to * (1f / Mathf.Max(0.001f, far));
                float fade = 1f - far / lamp.range;
                fade *= fade * lamp.color.a;
                float hit = Mathf.Max(0f, (Vector3.Dot(n, to) + 0.15f) / 1.15f) * fade * open;
                r += lamp.color.r * hit; g += lamp.color.g * hit; b += lamp.color.b * hit;
                float s = Mathf.Max(0f, Vector3.Dot(bounce, to));
                s = s > 0f ? (float)Math.Pow(s, power) * strength * fade : 0f;
                sr += lamp.color.r * s; sg += lamp.color.g * s; sb += lamp.color.b * s;
            }

            // Plastic mirrors white light, a little; metal mirrors nearly all of it, in its own colour.
            float shine = 0.05f + 0.6f * fresnel * look.gloss;
            r = look.r * r * matte + sr * Mix(shine, look.r + (1f - look.r) * fresnel, look.metal);
            g = look.g * g * matte + sg * Mix(shine, look.g + (1f - look.g) * fresnel, look.metal);
            b = look.b * b * matte + sb * Mix(shine, look.b + (1f - look.b) * fresnel, look.metal);

            if (mirrors && look.mirror > 0f)
            {
                float much = look.mirror * (0.35f + 0.65f * edge * edge);
                var image = Mirrored(at + n * (e * 2f), bounce, t);
                r += (image.x - r) * much; g += (image.y - g) * much; b += (image.z - b) * much;
            }

            float line = piece.endless ? 0f : edge * edge * edge, one = line * Mathf.Max(0f, Vector3.Dot(n, rim)) * Rim.a * open, two = line * Mathf.Max(0f, Vector3.Dot(n, rim2)) * Rim2.a * open;
            r += Rim.r * one + Rim2.r * two + look.r * look.glow;
            g += Rim.g * one + Rim2.g * two + look.g * look.glow;
            b += Rim.b * one + Rim2.b * two + look.b * look.glow;
            // A touch more colour than real light would give.
            float mid = r * 0.3f + g * 0.55f + b * 0.15f;
            return new Vector3(Film(mid + (r - mid) * Vivid), Film(mid + (g - mid) * Vivid), Film(mid + (b - mid) * Vivid));
        }

        static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Light to screen brightness: what is too bright rolls off softly.</summary>
        static float Film(float v)
        {
            v = (float)Math.Sqrt(v > 0f ? v : 0f);
            return v < 0.75f ? v : 0.75f + 0.25f * (1f - (float)Math.Exp(-(v - 0.75f) * 2.6f));
        }

        /// <summary>What a shiny surface mirrors in a direction: the sky, the ground and a big soft window.</summary>
        Vector3 Around(Vector3 d, float gloss)
        {
            float blur = 1.05f - gloss, up01 = Mathf.Clamp01((d.y + 0.1f + blur) / (0.12f + 2f * blur));
            up01 = up01 * up01 * (3f - 2f * up01);
            float window = Mathf.Clamp01((Vector3.Dot(d, key) - 0.55f + blur * 0.3f) / (0.12f + blur)) * (0.4f + gloss);
            return new Vector3(Mix(Below.r * 0.5f, Above.r * 1.3f, up01) + Key.r * window,
                               Mix(Below.g * 0.5f, Above.g * 1.3f, up01) + Key.g * window,
                               Mix(Below.b * 0.5f, Above.b * 1.3f, up01) + Key.b * window);
        }

        /// <summary>1 out in the open, less in creases and under things.</summary>
        float Openness(Vector3 at, Vector3 n)
        {
            float shut = 0f, weight = 1f;
            int count = Reaching(at, 0.62f);
            for (int i = 1; i <= 4; i++)
            {
                float h = i == 1 ? 0.04f : i == 2 ? 0.13f : i == 3 ? 0.3f : 0.55f, d = Closest(at.x + n.x * h, at.y + n.y * h, at.z + n.z * h, count, h);
                shut += (h - d) / h * weight * 0.42f;
                weight *= 0.8f;
            }
            return Mathf.Clamp01(1f - shut);
        }

        /// <summary>The scenery is shaded by everything; what moves only by the scenery and itself, or the shade would move along.</summary>
        bool Shades(int layer) => layer == 0 || layer == shading || (shading == 0 && !Loose);

        int Reaching(Vector3 at, float range)
        {
            int n = 0;
            foreach (var bunch in bunches)
            {
                float bx = bunch.x - at.x, by = bunch.y - at.y, bz = bunch.z - at.z, edge = bunch.reach + range;
                if (bx * bx + by * by + bz * bz > edge * edge || !Shades(bunch.layer)) continue;
                foreach (var p in bunch.pieces)
                {
                    float x = p.x - at.x, y = p.y - at.y, z = p.z - at.z, far = p.reach + range;
                    if (x * x + y * y + z * z < far * far) blockers[n++] = p;
                }
            }
            foreach (var p in all) if (p.endless && at.y - p.solids[0].cy < range && Shades(p.layer)) blockers[n++] = p;
            return n;
        }

        /// <summary>The pieces that a line passes or comes close to, and where. The line gets wider by `widen` per step of 1.</summary>
        int Along(Vector3 at, Vector3 d, float widen, Piece[] found)
        {
            int n = 0;
            foreach (var bunch in bunches)
            {
                float bx = bunch.x - at.x, by = bunch.y - at.y, bz = bunch.z - at.z, on = bx * d.x + by * d.y + bz * d.z;
                if (on < -bunch.reach) continue;
                float room = bunch.reach + (on + bunch.reach) * widen;
                if (bx * bx + by * by + bz * bz - on * on > room * room || !Shades(bunch.layer)) continue;
                foreach (var p in bunch.pieces)
                {
                    float x = p.x - at.x, y = p.y - at.y, z = p.z - at.z, along = x * d.x + y * d.y + z * d.z;
                    if (along < -p.reach) continue;
                    float wide = p.reach + (along + p.reach) * widen;
                    float half = wide * wide - (x * x + y * y + z * z - along * along);
                    if (half <= 0f) continue;
                    half = (float)Math.Sqrt(half);
                    enter[n] = along - half; leave[n] = along + half;
                    found[n++] = p;
                }
            }
            return n;
        }

        float Closest(float x, float y, float z, int count, float most)
        {
            for (int i = 0; i < count; i++)
            {
                var p = blockers[i];
                float ox = x - p.x, oy = y - p.y, oz = z - p.z, edge = most + p.reach;
                if (ox * ox + oy * oy + oz * oz >= edge * edge) continue;
                float d = p.Distance(x, y, z);
                if (d < most) most = d;
            }
            return most;
        }

        /// <summary>1 in the light, 0 in shadow, and in between near a shadow's edge.</summary>
        float Shadow(Vector3 at, Vector3 to)
        {
            int count = Along(at, to, 1f / ShadowSoft, blockers); // the floor shades nothing
            if (count == 0) return 1f;
            float light = 1f, t = 0.02f;
            for (int i = 0; i < 28 && t < 14f; i++)
            {
                float d = 3f, next = 3f; // to the nearest shape; to where another one starts to matter
                bool any = false;
                for (int k = 0; k < count; k++)
                {
                    if (t > leave[k]) continue;
                    any = true;
                    if (t < enter[k]) { next = Mathf.Min(next, enter[k] - t); continue; }
                    float e = blockers[k].Distance(at.x + to.x * t, at.y + to.y * t, at.z + to.z * t);
                    if (e < d) d = e;
                }
                if (!any) break;
                float s = d * ShadowSoft / t;
                if (s < light) light = s;
                if (light < 0.01f) return 0f;
                t += Mathf.Max(0.02f + t * 0.04f, Mathf.Min(d, next));
            }
            return light * light * (3f - 2f * light);
        }
    }
}
