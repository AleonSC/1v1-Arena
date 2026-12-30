using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Robbery;
using Robbery.Sim;
using UnityEngine;

/// <summary>Sets up a few moments of Heist by hand and writes down what its HUD draws over them, for frames.py.</summary>
static class Frames
{
    const float Dt = 1f / 60f;
    const int Shown = 1 << (int)Loot.Vase | 1 << (int)Loot.Painting | 1 << (int)Loot.Star | 1 << (int)Loot.Crown | 1 << (int)Loot.Astrolabe | 1 << (int)Loot.Helmet;

    sealed class Shot
    {
        public string Name;
        /// <summary>The picture behind it, which says where whoever looks is standing: see Stand.</summary>
        public string On;
        public bool Pad;
        public Action<HeistState> Is = s => { };
        /// <summary>What has just happened, 0.5 seconds before the picture.</summary>
        public (Happening Kind, Vector2 At, float What)[] Then = new (Happening, Vector2, float)[0];
    }

    static int Bits(params Loot[] all) => all.Sum(l => 1 << (int)l);
    static void Take(HeistState s, params Loot[] all) { s.Gone = s.Carried = Bits(all); }

    /// <summary>Where the two are in each of the pictures (Mockups/HeistHud/scene.py), and what they've done by then.</summary>
    static void Stand(HeistState s, string on, HeistView view)
    {
        s.Pace = 1f; s.OnShow = Shown; s.Usable = 15; s.Lockdown = -1f; s.SeenBy = s.Fallen = s.Cutting = s.Forcing = s.Reach = -1; s.Lasers = true;
        s.Smokes = 2; s.Flashbangs = 2; s.Blackout = true; s.Clock = 123.4f; s.Time = 60f;
        for (int i = 0; i < Museum.Watchers.Length; i++) s.WatcherYaw[i] = Museum.Watchers[i].Turn;
        Take(s, Loot.Star);
        switch (on)
        {
            case "cut": s.At = new Vector2(12.4f, 0.9f); s.Yaw = 129f; s.Pitch = 11f; s.GuardAt = new Vector2(-10f, 9f); break;
            case "run": s.At = new Vector2(3f, -9.4f); s.Yaw = 204f; s.Pitch = 1f; s.GuardAt = new Vector2(1.5f, -4f); s.GuardGoing = new Vector2(0f, -5f); Locked(s); s.Shut[0] = 1f; s.Smokes = 1; s.Blackout = false; s.SlideWait = 1.8f; s.Flashbangs = 1; break;
            case "hunt": s.GuardAt = new Vector2(-3.2f, 7.4f); s.GuardYaw = 68f; s.GuardPitch = 3f; s.At = new Vector2(1.7f, 8.55f); s.Clock = 96.2f; Take(s, Loot.Star, Loot.Astrolabe); break;
            case "screens": s.GuardAt = new Vector2(-0.5f, -8.2f); s.OnScreens = true; s.Screen = 3; s.WatcherYaw[3] = 312f; s.At = new Vector2(15.6f, -1f); s.Duck = 1f; s.InView = 1 << 3; s.Clock = 71.7f; Take(s, Loot.Star, Loot.Astrolabe); break;
        }
        HeistView.Look(view.Thief, HeistSim.Up(s.At, 1.6f), s.Yaw, s.Pitch, on == "run" ? 80f : 64f);
        if (s.OnScreens) HeistView.Look(view.Guard, new Vector3(20.3f, 3.4f, -5.35f), 312f, 24f, 62f); else HeistView.Look(view.Guard, HeistSim.Up(s.GuardAt, 1.7f), s.GuardYaw, s.GuardPitch, 74f);
    }
    static void Locked(HeistState s) { s.Lockdown = 14f; s.Clock = 30.6f; Take(s, Loot.Star, Loot.Crown, Loot.Vase); s.Lasers = false; }

    static readonly Vector2 Hall = new Vector2(3.8f, 13.6f), Jewels = new Vector2(12.4f, 0.9f);
    static readonly Shot[] shots =
    {
        new Shot { Name = "thief", On = "cut", Is = s => { s.Reach = 4; s.Carried = s.Gone = 0; s.Clock = 179.5f; } },
        new Shot { Name = "thief-pad", On = "cut", Pad = true, Is = s => { s.Reach = 4; s.Duck = 1f; s.Smokes = 0; s.SlideWait = 3.4f; } },
        new Shot { Name = "thief-cut", On = "cut", Is = s => { s.Cutting = s.Reach = 4; s.Cut[4] = 0.62f; s.Seen = 0.62f; } },
        new Shot { Name = "thief-seen", On = "cut", Is = s => { s.Seen = 1f; s.SeenBy = 3; }, Then = new[] { (Happening.Spotted, Jewels, 3f) } },
        new Shot { Name = "thief-took", On = "cut", Is = s => Take(s, Loot.Star, Loot.Crown), Then = new[] { (Happening.Taken, Jewels, 4f) } },
        new Shot { Name = "thief-dark", On = "cut", Is = s => { s.Dark = 5f; s.Blackout = false; }, Then = new[] { (Happening.Blackout, Jewels, 0f) } },
        new Shot { Name = "thief-slip", On = "cut", Is = s => { s.Rush = 2.4f; s.Flashbangs = 0; s.Carried = 0; s.Fallen = 3; s.FallenAt = new Vector2(10f, 1.5f); s.GuardAt = new Vector2(11f, 3f); s.GuardGoing = Vector2.up; s.Dazed = 2f; }, Then = new[] { (Happening.Dropped, Jewels, 3f) } },
        new Shot { Name = "thief-news", On = "run", Is = s => s.Lockdown = 1.2f, Then = new[] { (Happening.Taken, Jewels, 4f) } },
        new Shot { Name = "thief-run", On = "run" },
        new Shot { Name = "thief-force", On = "run", Is = s => { s.At = new Vector2(0.2f, -14.8f); s.Yaw = 180f; s.Forcing = 0; s.Forced[0] = 0.4f; s.Clock = 6.3f; Take(s, Loot.Star, Loot.Crown, Loot.Vase, Loot.Helmet); }, Then = new[] { (Happening.GrilleDrop, Hall, 1f) } },
        new Shot { Name = "guard", On = "hunt", Is = s => { s.At = Jewels; s.Carried = s.Gone = 0; s.DartWait = 3f; } },
        new Shot { Name = "guard-alarm", On = "hunt", Is = s => { s.Alert = 3.5f; s.AlertAt = Hall; s.LockWait = 14f; }, Then = new[] { (Happening.CaseAlarm, Hall, 6f) } },
        new Shot { Name = "guard-grab", On = "hunt", Pad = true, Is = s => { s.At = new Vector2(-2.2f, 7.8f); } },
        new Shot { Name = "guard-dark", On = "hunt", Is = s => { s.Dark = 5f; s.LungeWait = 2f; }, Then = new[] { (Happening.Blackout, Jewels, 0f) } },
        new Shot { Name = "guard-dazed", On = "hunt", Is = s => { s.Dazed = 1.2f; s.Fallen = 3; s.FallenAt = new Vector2(2f, 9f); }, Then = new[] { (Happening.Dropped, Hall, 3f) } },
        new Shot { Name = "guard-run", On = "hunt", Is = s => { Locked(s); s.Forced[2] = 0.5f; s.Alert = 3f; s.AlertAt = Museum.Exits[2].At; }, Then = new[] { (Happening.ExitForced, Museum.Exits[2].At, 2f) } },
        new Shot { Name = "screens", On = "screens" },
        new Shot { Name = "screens-news", On = "screens", Is = s => { Locked(s); s.Lockdown = 0.8f; s.SeenBy = 3; s.Alert = 3.8f; s.AlertAt = s.At; for (int i = 0; i < 4; i++) s.Shut[i * 3 % 12] = 1f; }, Then = new[] { (Happening.GrilleDrop, Jewels, 5f) } },
        new Shot { Name = "won", On = "run", Is = s => { s.Outcome = 1; } },
        new Shot { Name = "lost", On = "hunt", Is = s => { s.Outcome = 3; s.Clock = 0f; } },
    };

    static void Main(string[] args)
    {
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var shot in shots)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(shot.Name)) continue;
            var s = new HeistState();
            var view = new HeistView();
            Stand(s, shot.On, view);
            shot.Is(s);
            GameManager.Who = shot.On is "cut" or "run" ? s.Thief : 1 - s.Thief; Controls.OnPad = shot.Pad;
            var hud = new HeistHud(view);
            float t = Time.time = Time.unscaledTime = 12.02f;
            void Step() { GUI.Shown.Clear(); UI.Begin(); hud.Draw(s); Time.time = Time.unscaledTime = t += Dt; Time.deltaTime = Dt; Time.frameCount++; }
            for (int i = 0; i < 30; i++) Step();
            foreach (var (kind, at, what) in shot.Then) hud.React(s, new Moment { Kind = kind, At = at, What = what });
            for (int i = 0; i < 30; i++) Step();
            File.WriteAllText(Path.Combine(to, shot.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
            Console.WriteLine($"{shot.Name}: over {shot.On}, {GUI.Shown.Count} pieces");
        }
        File.WriteAllText(Path.Combine(to, "pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { w = p.width, h = p.height, px = Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
    }
}
