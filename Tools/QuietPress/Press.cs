// Lets two bots spend a night in the library and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Quiet;
using Quiet.Sim;
using UnityEngine;

static class Pictures
{
    static string into;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(into = args[1]);
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        File.Copy(Path.Combine(Resources.Folder, "Fonts/SpecialElite-Regular.ttf"), Path.Combine(into, "font.ttf"), true);
        Letters.Load(Path.Combine(into, "font.ttf"));
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]), me = Math.Max(0, who);
        bool aims = Environment.GetEnvironmentVariable("QUIET_AIM") != null, menu = Environment.GetEnvironmentVariable("QUIET_MENU") != null;
        var world = new GameObject("Game").transform;
        new GameObject("Sun"); // Paper wants one
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Match(seed);
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        var view = new QuietView(world, g, who);
        var hud = new QuietHud(who);
        hud.Reset(g);
        var hands = new Hands();
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        var counts = new Dictionary<string, int>();
        var wanted = args.Skip(6).Where(w => w != "ready").Select(w => { var more = w.Split('+'); var which = more[0].Split(':'); return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 && which[0] != "over" ? int.Parse(which[1]) : 1, After: which[0] == "over" ? float.Parse(which[1]) : more.Length > 1 ? float.Parse(more[1]) : 0.05f); }).ToList();
        var due = new List<(string Name, float At)>();
        foreach (var w in wanted.ToList()) if (float.TryParse(w.What, out float at)) { due.Add((w.Name, at)); wanted.Remove(w); }
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted.Where(w => w.What == what && w.Count == counts[what]).ToList()) { due.Add((w.Name, now + w.After)); wanted.Remove(w); } }
        void Frame(bool open)
        {
            for (int i = 0; open && i < 2; i++)
            {
                view.Before(g);
                var a = brains[0].Think(g, 0); var b = brains[1].Think(g, 1);
                if (aims) { ref var mine = ref me == 0 ? ref a : ref b; mine.Throw = true; }
                g.Step(Stick.Unpack(a.Pack()), Stick.Unpack(b.Pack()));
                now += Rules.Frame;
                foreach (var e in g.Events) { view.Happen(g, e); hud.Happen(g, e); string what = e.Kind == Ev.Noise ? e.What.ToString() : e.Kind == Ev.Over ? "over" : e.Kind.ToString(); Hear(what); if (e.Who == me) Hear("My" + what); }
                g.Events.Clear();
            }
            Time.deltaTime = 2f * Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            hands.Reset(g.P[me]);
            clock.Restart();
            view.Draw(g, aims ? hands : null, 1f, open, Time.deltaTime);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Update(g, open, Time.deltaTime);
        }
        void Picture(string name, bool open = true)
        {
            UI.Drawn.Clear();
            hud.Draw(g, open);
            Paper.Shoot(view.Camera, name, $"{g.Time:F1} s  " + string.Join("  ", g.P.Select(p => $"{p.Doing} {p.At} {p.Speed:F1} m/s")) + $"  she {g.Her.Mood} {g.Her.At}", menu ? null : view.Camera.GetComponent<QuietFilm>());
        }

        if (menu) { Menu.Shoot(world, g, view, args); Paper.End("Quiet Please", true); return; }
        if (args.Contains("ready")) { for (int i = 0; i < 60; i++) Frame(false); Picture("ready", false); }
        while (now < 200f && due.Count + wanted.Count > 0)
        {
            Frame(true);
            foreach (var d in due.Where(d => d.At <= now).ToList()) { due.Remove(d); Picture(d.Name); }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Quiet Please", true);
    }

    static Texture2D Read(string path)
    {
        string from = Path.Combine(Resources.Folder, path + ".png"), raw = Path.Combine(into, Path.GetFileName(path) + ".raw");
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path), filterMode = FilterMode.Trilinear };
        t.SetPixels32(px);
        return t;
    }
}

/// <summary>For the menu: a bell in the middle of the library, her over it, and somebody in front who holds their breath.</summary>
static class Menu
{
    public static void Shoot(Transform world, Match g, QuietView view, string[] args)
    {
        foreach (var b in new[] { 0, 1 }) { g.P[b].Bag[0] = Thing.None; }
        for (int i = 0; i < g.Loose.Length; i++) g.Loose[i] = Thing.None;
        for (int i = 0; i < g.Books.Length; i++) g.Books[i].There = false;
        var bell = new Vector2(0.35f, 1.5f);
        g.P[0].At = new Vector2(-0.95f, 2.15f); g.P[0].Turn = 62f; g.P[0].Holding = true; g.P[0].Held.Sneak = true;
        g.P[1].At = new Vector2(-11f, 8f);
        g.Her.At = new Vector2(1.25f, -0.2f); g.Her.Turn = -32f; g.Her.Reach = 0.75f; g.Her.Ear = 0f; g.Her.Mood = Mood.Listen;
        g.Thrown[0] = new Flying { Thing = Thing.Bell, From = bell, At = bell, Age = 2f, Time = 1f, Rang = 0.1f };
        view.Reset(g);
        view.Draw(g, null, 1f, true, 0.02f);
        view.Happen(g, new Event { Kind = Ev.Noise, What = Snd.Ding, Who = -1, At = bell, Loud = 12f });
        for (int i = 0; i < 8; i++) view.Draw(g, null, 1f, true, 0.05f);
        var eye = view.Camera.transform;
        var from = new Vector3(-0.6f, 1.15f, 5.6f);
        eye.localPosition = from; eye.localRotation = Quaternion.LookRotation(new Vector3(0.35f, 1.62f, 0f) - from); view.Camera.fieldOfView = 56f;
        var all = GameObject.All.Where(o => o.transform.parent == world && o.activeSelf && o.name != "Camera" && o.name != "table" && o.name != "chair").ToList();
        void Only(Func<GameObject, bool> which) { foreach (var o in all) o.SetActive(which(o)); }
        Only(o => true); foreach (var o in GameObject.All.Where(o => o.name == "table" || o.name == "chair")) o.SetActive(false);
        Paper.Shoot(view.Camera, "all", "");
        Only(o => o.name != "Librarian" && !o.name.StartsWith("Player"));
        Paper.Shoot(view.Camera, "hall", "");
        foreach (string who in new[] { "Librarian", "Player 1", "none" })
        {
            Only(o => o.name == who);
            foreach (var back in new[] { Color.black, Color.white }) { view.Camera.backgroundColor = back; Paper.Shoot(view.Camera, who + (back.r == 0f ? "-black" : "-white"), ""); }
        }
    }
}
