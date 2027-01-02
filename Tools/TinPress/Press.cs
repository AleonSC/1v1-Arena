// Plays Kick the Can with two bots and writes down what there is to see at certain moments. press.py turns that into pictures.
//     TinPress <SignsList.txt> <out> <seed> <skill> <width / height> <moment> [<moment> ...]
// A moment is a second, or an event and which one of its kind, with how long after it: boot3+0.1
//     TinPress <SignsList.txt> <out> menu: Red has just booted it at the lens, and Blue has it on a string
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Tin;
using Tin.Sim;
using UnityEngine;

namespace Tin
{
    /// <summary>In the game this one draws (Scenarios/KickTheCan/TinStage.cs).</summary>
    public sealed class TinStage
    {
        public TextWriter Out = TextWriter.Null;
        static string S(float v) => v.ToString("G6", CultureInfo.InvariantCulture);
        static string M(in Matrix4x4 m) => string.Join(" ", new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 }.Select(S));
        public void Sky() => Out.WriteLine("sky");
        public void Street() => Out.WriteLine("street");
        public void Thing(string mesh, in Matrix4x4 m, Color own, float glow, bool shade) => Out.WriteLine("thing " + mesh + " " + M(m) + " " + S(own.r) + " " + S(own.g) + " " + S(own.b) + " " + S(glow) + " " + (shade ? 1 : 0));
        public void Kid(string mesh, in Matrix4x4 m, Vector4[] rig, int shown, bool own)
        {
            string at = mesh + " " + M(m) + " " + shown + " ";
            string All() => string.Join(" ", rig.Select(v => S(v.x) + " " + S(v.y) + " " + S(v.z) + " " + S(v.w)));
            Out.WriteLine("shade " + at + All());
            if (own) for (int i = 6; i < 9; i++) rig[i] = Vector4.zero;
            Out.WriteLine("kid " + at + All());
        }
    }
}

public static class Press
{
    public static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        TinSigns.Read(a[0]); a = a.Skip(1).ToArray();
        if (a[1] == "menu") { Menu(a[0]); return; }
        int seed = int.Parse(a[1]); float skill = float.Parse(a[2]), wide = float.Parse(a[3]);
        var game = new Game();
        Brain red = new Brain(skill, seed * 2 + 1), blue = new Brain(skill, seed * 2 + 2);
        var show = new TinShow(game); var stage = new TinStage(); var hud = new TinHud();
        UI.W = 1080f * wide;
        var wanted = new List<(string name, float at)>(); var after = new Dictionary<string, List<(string name, float by)>>(); var seen = new Dictionary<string, int>();
        foreach (string x in a.Skip(4))
        {
            if (float.TryParse(x, out float t)) { wanted.Add((x, t)); continue; }
            var q = x.Split('+'); string key = q[0]; if (!char.IsDigit(key[^1])) key += "1";
            if (!after.ContainsKey(key)) after[key] = new List<(string, float)>();
            after[key].Add((x, q.Length > 1 ? float.Parse(q[1]) : 0f));
        }
        while ((wanted.Count > 0 || after.Count > 0) && game.Tick < 60 * 118)
        {
            foreach (var w in wanted.Where(w => game.Time >= w.at - 0.001f).ToList())
            {
                wanted.Remove(w);
                var s = show.Look(wide);
                using var o = new StreamWriter(Path.Combine(a[0], w.name + ".txt"));
                float t0 = 0f, t1 = 0f, w0 = 0f, w1 = 1f;
                for (int p = 0; p < 2; p++) { float t = show.Thumb(p); if (t <= 0f) continue; if (game.P[p].Side < 0f) { t0 = t; w0 = p; } else { t1 = t; w1 = p; } }
                Vector4 at0 = TinLens.Inset(wide, 0), at1 = TinLens.Inset(wide, 1);
                o.WriteLine(string.Join(" ", Lens(s, TinLens.Half(wide), TinLens.Per(wide)).Concat(new[] { show.Now, show.Wild, show.Jolt, t0, t1, w0, w1, at0.x, at0.y, at0.z, at0.w * show.Small, at1.x, at1.y, at1.z, at1.w * show.Small })));
                stage.Out = o; show.Draw(stage, s);
                for (int p = 0; p < 2; p++)
                {
                    using var small = new StreamWriter(Path.Combine(a[0], w.name + ".held" + p + ".txt"));
                    var h = show.Held(p);
                    small.WriteLine(string.Join(" ", Lens(h, TinLens.Half(h.Wide, TinLens.HeldPer), TinLens.HeldPer).Concat(new[] { show.Now, 0f, 0f, 0f, 0f, 0f, 1f })));
                    stage.Out = small; show.Draw(stage, h, p);
                    small.WriteLine("hud");
                }
                o.WriteLine("hud"); UI.Out = o; hud.Draw(game, show, s, new[] { true, true }, true);
                stage.Out = UI.Out = TextWriter.Null;
            }
            show.Before(); game.Step(red.Think(game, 0), blue.Think(game, 1));
            foreach (var e in game.Events)
            {
                show.Hear(e); hud.Hear(e);
                string k = e.Kind.ToString().ToLowerInvariant(); seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; k += seen[k];
                if (after.TryGetValue(k, out var those)) { foreach (var x in those) wanted.Add((x.name, game.Time + x.by)); after.Remove(k); }
            }
            game.Events.Clear();
            show.Beat += Rules.Frame * 1.5f; show.Advance(Rules.Frame); hud.Tick(Rules.Frame);
            show.Draw(stage, show.Look(wide));
        }
        Console.WriteLine($"{game.Time:0.0} s, {game.P[0].Kicks} : {game.P[1].Kicks}");
    }

    /// <summary>From where, which way, half the height of what it sees one step ahead, how bent that is, and how wide.</summary>
    static float[] Lens(in Seen s, float half, float per)
    {
        Vector3 r = s.Turn * Vector3.right, u = s.Turn * Vector3.up, f = s.Turn * Vector3.forward;
        return new[] { s.Eye.x, s.Eye.y, s.Eye.z, r.x, r.y, r.z, u.x, u.y, u.z, f.x, f.y, f.z, half, per, s.Wide };
    }

    static void Menu(string folder)
    {
        var game = new Game();
        Kid red = game.P[0], blue = game.P[1];
        red.Pos = new Vector2(-0.62f, 0.62f); red.Yaw = 158f; blue.Pos = new Vector2(1.02f, 1.05f); blue.Yaw = -158f;
        game.Can = new Vector3(0.20f, 0.72f, -0.25f);
        var show = new TinShow(game);
        red.Kicking = 0f; red.Force = 1f; blue.String = Rules.StringSeen;
        void Go(float dt) { show.Before(); show.Advance(dt); }
        Go(0.001f);
        show.Hear(new Tin.Sim.Event { Kind = Ev.Boot, Who = 0, At = new Vector3(-0.25f, 0.5f, 0f) }); show.Hear(new Tin.Sim.Event { Kind = Ev.String, Who = 1, At = game.Can });
        for (int i = 0; i < 11; i++) { Go(1f / 60f); red.Kicking = i < 5 ? red.Kicking + 1f / 60f : -1f; }
        var s = new Seen { Eye = new Vector3(0.05f, 0.42f, -1.25f), Turn = Quaternion.Euler(-13f, 2f, -3f), Wide = 1.25f };
        using var o = new StreamWriter(Path.Combine(folder, "menu.txt"));
        o.WriteLine(string.Join(" ", Lens(s, TinLens.Half(s.Wide), TinLens.Per(s.Wide)).Concat(new[] { 4f, 0f, 0f, 0f, 0f, 0f, 1f })));
        show.Draw(new TinStage { Out = o }, s);
        o.WriteLine("hud");
    }
}
