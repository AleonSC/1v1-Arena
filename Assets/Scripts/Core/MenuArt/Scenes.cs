using System;
using UnityEngine;

namespace MenuArt
{
    /// <summary>The dioramas for the game tiles. See Scene for how to build one.</summary>
    public static partial class Scenes
    {
        static readonly Color Red = new Color(0.93f, 0.2f, 0.17f), Blue = new Color(0.13f, 0.45f, 0.96f);
        static readonly Stuff Gold = new Stuff(new Color(1f, 0.7f, 0.27f), 0.72f, 1f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color Rgb(float r, float g, float b) => new Color(r, g, b);
        static Color Hex(int rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k);
        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, (v - a) / (b - a));

        // ---------------------------------------------------------------- painting backdrops

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ h >> 13) * 1274126177u;
                return ((h ^ h >> 16) & 0xffffff) / 16777216f;
            }
        }

        /// <summary>Soft random bumps, 0..1.</summary>
        static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }

        /// <summary>Noise with finer noise on top: clouds, stone, mist.</summary>
        static float Cloudy(float x, float y) => Noise(x, y) * 0.5f + Noise(x * 2.1f + 7f, y * 2.1f) * 0.27f + Noise(x * 4.3f, y * 4.3f + 3f) * 0.15f + Noise(x * 8.7f, y * 8.7f) * 0.08f;

        static float Far(float x, float y) => Mathf.Sqrt(x * x + y * y);

        /// <summary>Add light.</summary>
        static Color Plus(Color c, Color light, float k) => new Color(c.r + light.r * k, c.g + light.g * k, c.b + light.b * k);

        /// <summary>A disc with a soft edge.</summary>
        static Color Disc(Color c, float distance, float radius, Color color) => Color.Lerp(c, color, Mathf.Clamp01(radius - distance + 0.5f));

        /// <summary>A light's halo.</summary>
        static Color Halo(Color c, float distance, float radius, Color color, float k)
        {
            float g = Mathf.Max(0f, 1f - distance / radius);
            return Plus(c, color, k * g * g * g);
        }

        static Color Stars(Color c, float x, float y, float k)
        {
            const float cell = 17f;
            int ix = Mathf.FloorToInt(x / cell), iy = Mathf.FloorToInt(y / cell);
            float big = Hash(ix * 7 + 3, iy * 5 + 1), dx = x - (ix + 0.2f + 0.6f * Hash(ix, iy)) * cell, dy = y - (iy + 0.2f + 0.6f * Hash(iy + 40, ix)) * cell;
            return Plus(c, new Color(0.9f, 0.95f, 1f), k * Mathf.Clamp01(1.5f * big + 0.35f - Far(dx, dy)) * big);
        }
    }
}
