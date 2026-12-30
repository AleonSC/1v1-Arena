// Lets two bots play a night of Floor Model and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Showroom;
using Showroom.Sim;
using UnityEngine;

static class Pictures
{
    static Texture2D Read(string path)
    {
        // The only picture is the grain: grain.raw, which press.js writes next to it
        var raw = System.IO.File.ReadAllBytes(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../out/grain.raw"));
        var px = new Color32[raw.Length / 4];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        var t = new Texture2D(1024, 1024) { name = path };
        t.SetPixels32(px);
        return t;
    }

    /// <summary>The bot is careful. A guard who gets fired checks whatever is in front of them.</summary>
    static Stick Hasty(Stick s, Match g)
    {
        if (Environment.GetEnvironmentVariable("SHOW_END") == "Fired" && !g.Lights) { s.Torch = false; s.Do = g.Tick % 40 < 5; }
        return s;
    }

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/Limelight-Regular.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = args[4] == "guard" ? 0 : args[4] == "hider" ? 1 : -1, seed = int.Parse(args[5]);
        string kind = Environment.GetEnvironmentVariable("SHOW_KIND");
        while (kind != null && (int)new Store(seed).Is != int.Parse(kind)) seed++;
        string end = Environment.GetEnvironmentVariable("SHOW_END");
        for (; end != null; seed++)
        {
            var t = new Match(seed, 0);
            Brain a = new Brain(0.6f, seed), b = new Brain(0.6f, seed + 7);
            while (!t.Over) { Stick x = Hasty(a.Think(t, 0), t), y = b.Think(t, 1); t.Events.Clear(); t.Step(x, y); }
            if (t.End.ToString() == end) break;
        }
        var world = new GameObject("Game").transform;
        var sun = new GameObject("Sun");
        sun.transform.localRotation = Quaternion.Euler(60f, 30f, 0f);
        var g = new Match(seed, 0);
        var brains = new[] { new Brain(0.6f, seed), new Brain(0.6f, seed + 7) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new ShowView(world);
        var hands = who < 0 ? null : new Hands();
        hands?.Reset(g, who);
        view.Reset(g, who);
        var hud = new ShowHud();
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms, seed {seed}, {g.Store.Is}");
        string after = null;
        int times = 0;
        void Frame(bool open = true)
        {
            view.Before(g);
            if (open)
            {
                Stick a = Hasty(brains[0].Think(g, 0), g), b = brains[1].Think(g, 1);
                g.Events.Clear();
                g.Step(a, b);
                foreach (var e in g.Events) { hud.Happen(g, e, who == 0); if (e.Kind.ToString() == after) times++; }
            }
            Time.deltaTime = Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            if (hands != null && !g.Over)
            {
                // Whoever is furniture looks where they go; the guard's head is the bot's
                float to = who == 0 ? g.Look : g.Yaw, tilt = who == 0 ? g.Pitch : -12f;
                hands.Look(new FpsInput { Look = new Vector2(Mathf.DeltaAngle(hands.Yaw, to) * (who == 0 ? 1f : 0.08f), (tilt - hands.Pitch) * (who == 0 ? 1f : 0.1f)) }, who == 0);
            }
            view.Draw(g, hands, 1f, Time.deltaTime);
            hud.Tick(g, who == 0, open, Time.deltaTime);
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(g, view, who, true);
            Paper.Shoot(view.Camera, name, $"{(g.Lights ? -g.Opening : Rules.Night - g.Left):F1} s  hider {g.At.x:F1},{g.At.y:F1} up {g.Up:F1} {(g.Lit ? "LIT" : "")}  guard {g.Guard.x:F1},{g.Guard.y:F1} {g.Look:F0}  {g.End}", view.Film);
        }

        if (Environment.GetEnvironmentVariable("SHOW_MENU") != null)
        {
            // The armchair on its way to a door, one foot and then the other, and as still as can be with the light on it
            while (g.Lights) Frame();
            view.Reset(g, 1);
            var door = g.Store.Doors[1];
            var from = door.At + door.In * 3.9f + new Vector2(0.15f, 0f);
            for (int k = 0; k < 3; k++)
            {
                bool still = k == 2;
                g.At = from; g.Yaw = still ? 187f : 176f; g.Up = still ? 0f : 1f; g.Speed = still ? 0f : 1.1f; g.Walked = 0.72f * (k == 0 ? 0.80f : 0.30f);
                g.Guard = door.At + door.In * 2.3f + new Vector2(-1.9f, 0f); g.Look = still ? 52f : 300f; g.Pitch = still ? -12f : -4f; g.Paced = 0.4f; g.Pace = 0f; g.Battery = 1f; g.Switch = true; g.Plugged = false;
                view.Before(g);
                for (int i = 0; i < 90; i++) view.Draw(g, hands, 1f, Rules.Frame);
                var c = view.Camera.transform;
                c.localPosition = new Vector3(from.x + 0.35f, 1.8f, from.y + 3.3f);
                c.localRotation = Quaternion.LookRotation(new Vector3(from.x - 0.35f, 1.05f, from.y) - c.localPosition, Vector3.up);
                view.Camera.fieldOfView = 52f; view.Film.Glow = 0f;
                Paper.Shoot(view.Camera, "menu" + k, "", view.Film);
            }
            Paper.End("Floor Model", true);
            return;
        }

        foreach (string w in args.Skip(6))
        {
            var part = w.Split(':');
            string name = w.Replace(':', '-');
            if (part[0] == "opening") { while (g.Lights && Rules.Opening - g.Opening < float.Parse(part[1])) Frame(); }
            else if (part[0] == "over") { while (!g.Over) Frame(); for (int i = 0; i < float.Parse(part[1]) * 60f; i++) Frame(); }
            else if (part[0] == "lit") { int n = 0; while (!g.Over && n < int.Parse(part[1])) { Frame(); if (g.Lit) n++; } }
            else if (part.Length > 1) { after = part[0]; times = 0; while (!g.Over && times < int.Parse(part[1])) Frame(); for (int i = 0; i < 4; i++) Frame(); }
            else while (!g.Over && (g.Lights || Rules.Night - g.Left < float.Parse(w))) Frame();
            Picture(name);
        }
        Paper.End("Floor Model", true);
    }
}
