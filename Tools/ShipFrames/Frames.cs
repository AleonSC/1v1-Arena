using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Ships;
using Ships.Sim;
using UnityEngine;

/// <summary>Sets up a few moments of Broadside by hand and writes down what its HUD draws over them, for frames.js.</summary>
static class Frames
{
    const float Dt = 1f / 60f;

    sealed class Scene
    {
        /// <summary>Behind: which picture of the mock-ups is behind it.</summary>
        public string Name, Behind;
        public int Who;
        public bool Pad, Moved, Watching;
        public Action<ShipState, Ship, Ship> Is = (s, me, foe) => { };
        /// <summary>What has just happened, and how long before the picture.</summary>
        public Moment[] Then = new Moment[0];
        public float Ago = 0.4f;
    }

    static readonly float[][] holes = { new[] { 1f, -0.35f, 1f, 1f }, new[] { -2.6f, 0.55f, 1f, 1f }, new[] { 4.4f, -0.1f, 1f, 1.55f }, new[] { -5.1f, 0.1f, -1f, 1f }, new[] { 0.1f, 0.4f, 1f, 1f }, new[] { -7f, 0.3f, 0f, 1f }, new[] { 2.4f, 0.1f, -1f, 2.1f } };
    static void Holed(Ship s, int many, float flood)
    {
        s.Flood = flood; s.HoleCount = many;
        for (int i = 0; i < many; i++) { var h = holes[i % holes.Length]; s.Holes[i] = new Hole { Z = h[0] - (i / holes.Length) * 0.8f, Y = h[1], Side = h[2], Size = h[3], Flow = h[3] * (h[1] < 0.1f ? 0.7f : 0.2f) }; }
    }
    static void At(Ship s, float x, float z, float yaw) { s.At = new Vector2(x, z); s.Yaw = yaw; }
    static void Loads(Ship s, params float[] l) { for (int i = 0; i < 4; i++) s.Guns[i].Load = l[i]; }

    static void AtGun(ShipState s, Ship me, Ship foe, float up)
    {
        At(foe, 45.7f, 3.5f, 196f); me.Post = Post.StarboardAft; me.LookYaw = 90f; me.LookPitch = up; me.Guns[2].Up = up; me.Speed = 4.1f; me.Spot = new Vector2(0.7f, -0.75f); me.Last = Post.StarboardAft;
        Holed(me, 2, 0.34f); Holed(foe, 3, 0.48f); s.Clock = 96f; Loads(me, 1f, 1f, 1f, 0f);
    }

    static void Bail(ShipState s, Ship me, Ship foe)
    {
        At(foe, 38f, 34f, 120f); me.Post = Post.Deck; me.Last = Post.PortAft; me.Spot = new Vector2(-0.45f, -1.75f); me.LookYaw = 21f; me.LookPitch = -19f; me.Speed = 2.6f; me.Rudder = -0.3f; me.Dip = 0.7f;
        Holed(me, 5, 0.6f); Holed(foe, 7, 0.71f); s.Clock = 27f; Loads(me, 0f, 1f, 0f, 1f);
    }

    static readonly Scene[] scenes =
    {
        new Scene { Name = "wheel", Behind = "wheel", Is = (s, me, foe) => { At(foe, -15f, 37f, 68f); me.LookYaw = -7f; me.LookPitch = -5f; me.Speed = 5.7f; me.Rudder = 0.45f; me.Sail = 0.7f; me.SailWant = 1f; Holed(me, 1, 0.22f); Holed(foe, 2, 0.31f); s.Clock = 134f; Loads(me, 1f, 1f, 1f, 0f); } },
        new Scene { Name = "gun", Behind = "gun", Is = (s, me, foe) => AtGun(s, me, foe, 4f) },
        new Scene { Name = "high", Behind = "gun", Is = (s, me, foe) => { AtGun(s, me, foe, 15f); At(foe, 88f, 3.5f, 196f); } },
        new Scene { Name = "short", Behind = "gun", Is = (s, me, foe) => AtGun(s, me, foe, -3f) },
        new Scene { Name = "load", Behind = "load", Is = (s, me, foe) => { AtGun(s, me, foe, 1f); me.Guns[2].Load = 0.62f; }, Then = new[] { new Moment { Kind = Happening.Holed, Who = 1, What = 2 } } },
        new Scene { Name = "bail", Behind = "bail", Is = Bail, Then = new[] { new Moment { Kind = Happening.Holed, Who = 0, What = 4 } } },
        new Scene { Name = "won", Behind = "end", Is = (s, me, foe) => { Holed(me, 5, 0.68f); Holed(foe, 7, 1f); foe.Sinking = 2f; s.Outcome = 1; }, Ago = 1f },
        // The other seat, a gamepad, and what is worded differently.
        new Scene { Name = "fresh", Behind = "wheel", Is = (s, me, foe) => At(foe, 60f, -40f, 0f) },
        new Scene { Name = "pad", Behind = "wheel", Who = 1, Pad = true, Is = (s, me, foe) => { At(foe, 12f, 60f, 68f); me.LookPitch = -5f; me.Speed = 3f; me.Rudder = -1f; me.Sail = 0.1f; me.SailWant = 0f; Holed(me, 12, 0.52f); Holed(foe, 1, 0.05f); s.Clock = 9f; Loads(me, 0f, 0f, 0.5f, 0.2f); }, Then = new[] { new Moment { Kind = Happening.Ripped, Who = 0 } } },
        new Scene { Name = "moved", Behind = "bail", Moved = true, Is = (s, me, foe) => { Bail(s, me, foe); me.Spot = new Vector2(0.8f, -0.75f); me.Dip = 0f; Loads(me, 0f, 0f, 0f, 0f); s.Clock = 38f; } },
        new Scene { Name = "missed", Behind = "gun", Is = (s, me, foe) => { AtGun(s, me, foe, -8f); me.Guns[2].Load = 0.05f; }, Then = new[] { new Moment { Kind = Happening.Splash, Who = 0 } } },
        new Scene { Name = "lost", Behind = "end", Who = 1, Is = (s, me, foe) => { Holed(me, 5, 1f); Holed(foe, 3, 0.4f); me.Sinking = 2f; s.Outcome = 1; }, Ago = 1f },
        new Scene { Name = "draw", Behind = "end", Is = (s, me, foe) => { Holed(me, 5, 0.6f); Holed(foe, 3, 0.6f); s.Outcome = 3; }, Ago = 1f },
        new Scene { Name = "watch", Behind = "wheel", Watching = true, Is = (s, me, foe) => { At(foe, -15f, 37f, 68f); me.LookYaw = -7f; me.LookPitch = -5f; Holed(foe, 2, 0.31f); } },
    };

    static void Main(string[] args)
    {
        string to = args[0]; Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        var done = new List<object>();
        foreach (var c in scenes)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(c.Name)) continue;
            GameManager.Who = c.Who; Controls.OnPad = c.Pad; NetSession.Watching = c.Watching; Make.Bot = c.Who == 0 && !c.Watching;
            Controls.Moved = !c.Moved ? k => k : k => k.Replace("[E]", "[Right Shift]").Replace("[Click]", "[Right click]").Replace("[Space]", "[Backspace]");
            var s = new ShipState(); var view = new ShipView(); var hud = new ShipHud(view);
            c.Is(s, s.Ships[c.Who], s.Ships[1 - c.Who]);
            s.Settle(); view.Look(s, c.Who);
            float t = Time.unscaledTime = Time.time = 10f;
            void Step() { Time.unscaledTime = Time.time = t += Dt; GUI.Shown.Clear(); UI.Begin(); hud.Draw(s); }
            Step(); Step();
            foreach (var m in c.Then) hud.React(s, m);
            for (float n = 0f; n < c.Ago; n += Dt) Step();
            File.WriteAllText(Path.Combine(to, c.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
            done.Add(new { name = c.Name, behind = c.Behind, calls = GUI.Shown.Count });
        }
        File.WriteAllText(Path.Combine(to, "pictures.json"), JsonSerializer.Serialize(new { scenes = done, pictures = GUI.Pictures.Select(p => new { p.name, w = p.width, h = p.height, px = p.name.Contains("/") ? "" : Convert.ToBase64String(p.Pixels.SelectMany(q => new[] { q.r, q.g, q.b, q.a }).ToArray()) }) }));
    }
}
