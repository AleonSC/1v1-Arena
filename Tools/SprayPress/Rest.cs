// What Spray Rush needs of the rest of the game: see Stand.cs in Tools/ApexPress.
using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Make
{
    public static readonly Material LitBase = new Material(new Shader { name = "" });
    public static Color Hex(string hex) { int v = Convert.ToInt32(hex.Substring(1), 16); return new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
}

public static class Looks
{
    static Texture2D noise;
    public static Texture2D Grain => noise ??= Noise();

    // From Core/Looks.cs.
    static Texture2D Noise()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) pixels[x + y * size] = new Color(Octaves((x + 0.5f) / size, (y + 0.5f) / size, 4, 5, 1), Octaves((x + 0.5f) / size, (y + 0.5f) / size, 22, 3, 9), 0.5f, 0.5f);
        var t = new Texture2D(size, size) { filterMode = FilterMode.Trilinear, name = "NightNoise" };
        t.SetPixels32(pixels);
        return t;
    }

    static float Octaves(float u, float v, int cells, int octaves, int seed)
    {
        float sum = 0f, weight = 0.5f, total = 0f;
        for (int o = 0; o < octaves; o++, cells *= 2, weight *= 0.5f)
        {
            float x = u * cells, y = v * cells;
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float Corner(int dx, int dy) => Hash((ix + dx) % cells, (iy + dy) % cells, seed + o);
            sum += weight * Mathf.Lerp(Mathf.Lerp(Corner(0, 0), Corner(1, 0), fx), Mathf.Lerp(Corner(0, 1), Corner(1, 1), fx), fy);
            total += weight;
        }
        return sum / total;
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ h >> 13) * 1274126177u;
            return ((h ^ h >> 16) & 0xFFFF) / 65535f;
        }
    }
}

public static class UI { public static readonly List<object[]> Drawn = new List<object[]>(); }
public static class Bot { public static float Skill = 0.6f; public static float BySkill(float a, float b) => a + (b - a) * Skill; }
public struct FpsInput { public Vector2 Move, Look; public bool Fire, Jump, JumpHeld, Aim; }
/// <summary>SprayPlayer without its picture.</summary>
public static class SprayPlayer { public const float Range = 6.5f, EyeHeight = 1.55f; }
