using System;
using System.IO;
using System.Linq;
using SkiaSharp;
using UnityEngine;

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
}

/// <summary>For tv.py. Draws the pictures at 240 x 180, one after another, as bare red, green and blue: for each game asked for, and "Dice", at every time asked for.</summary>
public static class Covers
{
    const int W = 240, H = 180;

    // args: Resources folder, output, step in seconds, number of steps, games
    static void Main(string[] args)
    {
        Resources.Folder = args[0];
        float step = float.Parse(args[2]);
        int steps = int.Parse(args[3]);
        using var paper = SKSurface.Create(new SKImageInfo(W, H, SKColorType.Rgb888x));
        GUI.Canvas = paper.Canvas;
        Screen.height = 800; // how sharp the clay is made
        UI.Begin();
        GUI.matrix = Matrix4x4.identity;
        for (int i = 0; i < 40; i++) GameArt.Prepare();
        Time.unscaledTime += 10f; // they have faded in
        using var to = File.Create(args[1]);
        var bytes = new byte[W * H * 4];
        foreach (string name in args.Skip(4))
            for (int k = 0; k < steps; k++)
            {
                paper.Canvas.Clear(SKColors.Black);
                var all = new Rect(0, 0, W, H);
                if (name == "Dice") GameArt.Dice(all, 1, k * step);
                else GameArt.Draw(Type.GetType(name), all, k * step);
                paper.Flush();
                using var shot = paper.PeekPixels();
                System.Runtime.InteropServices.Marshal.Copy(shot.GetPixels(), bytes, 0, bytes.Length);
                to.Write(bytes);
            }
    }
}
