// Plays Pop 'Em with two bots and writes down what there is to see at certain moments. press.py turns that into pictures.
//     Press <out> menu
//     Press <out> <hard 0|1> <seed> <skill> <whose: -1, 0, 1> <width / height> <second> [<second> ...]         below 0: during the countdown, which starts at -3
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Fair;
using Fair.Sim;
using UnityEngine;

namespace Fair
{
    /// <summary>In the game this one draws (Scenarios/PopEm/FairStage.cs).</summary>
    public sealed class FairStage
    {
        public TextWriter Out;
        static string S(float v) => v.ToString("G6", CultureInfo.InvariantCulture);
        void Line(string kind, string mesh, in Matrix4x4 m, float tone, int paint, float up, int key, string rest) =>
            Out.WriteLine(string.Join(" ", new[] { kind, mesh }.Concat(new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23, tone, paint, up, ((key % 24) + 24) % 24 }.Select(S))) + rest);
        public void Sky() => Out.WriteLine("sky");
        public void Draw(string mesh, in Matrix4x4 m, float tone = 0.7f, int paint = 0, float up = 0f, int key = 0) => Line("mesh", mesh, m, tone, paint, up, key, "");
        public void Toon(string mesh, in Matrix4x4 m, Vector4[] rig, int shown, float tone = 0.7f, int paint = 0, float up = 0f, int key = 0) =>
            Line("toon", mesh, m, tone, paint, up, key, " " + shown + " " + string.Join(" ", rig.Select(v => S(v.x) + " " + S(v.y) + " " + S(v.z) + " " + S(v.w))));
    }
}

public static class Press
{
    public static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        UI.Folder = a[0];
        if (a[1] == "menu") { Menu.Write(a[0], new FairStage()); return; }
        int seed = int.Parse(a[2]), whose = int.Parse(a[4]); float skill = float.Parse(a[3]), wide = float.Parse(a[5]);
        var game = new Game(seed, a[1] == "1");
        Brain red = new Brain(skill, seed * 2 + 1), blue = new Brain(skill, seed * 2 + 2);
        var show = new FairShow(game);
        var stage = new FairStage();
        var hud = new FairHud();
        var eyes = new[] { new FairEye(), new FairEye(), new FairEye() };
        var eye = eyes[whose < 0 ? 2 : whose];
        eye.On = true; UI.W = UI.H * wide;
        const float count = 3f;
        float before = a.Skip(6).Any(x => float.Parse(x) < 0f) ? -count : 0f;
        if (before < 0f) show.Rehearse();
        foreach (float when in a.Skip(6).Select(float.Parse).OrderBy(x => x))
        {
            Seen seen = default;
            while (before < 0f ? before < when : game.Time < when)
            {
                if (before < 0f) before += Rules.Frame;
                show.Practise(Rules.Frame, before >= 0f);
                show.Before(); if (before < 0f) show.Blend = 0f; else game.Step(red.Think(game, 0), blue.Think(game, 1)); show.Blend = 0f;
                foreach (var e in game.Events) { show.Hear(e); hud.Hear(e); }
                game.Events.Clear();
                show.Beat += Rules.Frame * 1.9f; show.Advance(Rules.Frame); hud.Tick(game, Rules.Frame);
                seen = show.Look(whose, wide, Rules.Frame);
                stage.Out = TextWriter.Null; show.Draw(stage, seen, whose);
            }
            stage.Out = new StreamWriter(Path.Combine(a[0], when.ToString("0.00") + ".txt"));
            Vector3 r = seen.Turn * Vector3.right, u = seen.Turn * Vector3.up, f = seen.Turn * Vector3.forward;
            stage.Out.WriteLine(string.Join(" ", new[] { seen.Eye.x, seen.Eye.y, seen.Eye.z, r.x, r.y, r.z, u.x, u.y, u.z, f.x, f.y, f.z, seen.Fov, show.Now, game.At, game.P[0].Score, game.P[1].Score }));
            Vector2 c0 = show.Cross(0, seen), c1 = show.Cross(1, seen);
            stage.Out.WriteLine($"{c0.x} {c0.y} {c1.x} {c1.y} {game.P[0].Act} {game.P[1].Act}");
            show.Draw(stage, seen, whose);
            stage.Out.WriteLine("hud");
            eye.Seen = seen; UI.Out = stage.Out; UI.Clock = show.Now;
            hud.Draw(game, show, eyes, new[] { true, true }, before >= 0f, -1f);
            stage.Out.Dispose();
        }
    }
}
