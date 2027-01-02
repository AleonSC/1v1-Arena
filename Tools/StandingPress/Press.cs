// Lets two bots fight Last Two Standing, as often as it takes, and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.IO;
using System.Linq;
using Standing;
using Standing.Sim;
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
        foreach (var (font, name) in new[] { ("SairaCondensed-SemiBold", "font.ttf"), ("SairaStencilOne-Regular", "font2.ttf") }) File.Copy(Path.Combine(Resources.Folder, "Fonts", font + ".ttf"), Path.Combine(into, name), true);
        StandingType.Plain = new Letters(Path.Combine(into, "font.ttf")); StandingType.Stencil = new Letters(Path.Combine(into, "font2.ttf"));
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        NetSession.Watching = who < 0;
        int me = GameManager.LocalPlayer = Math.Max(who, 0);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Duel(seed);
        var brains = new[] { new Brain(0.75f, seed), new Brain(0.75f, seed + 7) };
        if (Environment.GetEnvironmentVariable("STANDING_MENU") != null) Street.Looks.RemoveAll(l => l.Kind == "fire" && l.Spot.x > 5f); // on the bus, right behind a head
        var view = new StandingView(new GameObject("Game").transform);
        var hud = new StandingHud();
        Controls.OnPad = Environment.GetEnvironmentVariable("STANDING_PAD") != null;
        var hands = who < 0 || Environment.GetEnvironmentVariable("STANDING_MENU") != null ? null : new Hands();
        view.Reset(g); hud.Reset(); hands?.Reset(g.P[me]);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        string after = null;
        bool menu = Environment.GetEnvironmentVariable("STANDING_MENU") != null;
        bool still = Environment.GetEnvironmentVariable("STANDING_STILL") != null;
        int times = 0, fires = -1;
        Stick Still(int i) { var s = Stick.Idle(g.P[i]); s.Aim = menu; s.Fire = fires == i; return s; }
        double slow = 0; int frames = 0;
        Kit? all = Environment.GetEnvironmentVariable("STANDING_KIT") is string kit && kit.Split(',').Select(int.Parse).ToArray() is int[] k ? new Kit { Main = k[0], Side = k[1], A = k[2], B = k[3] } : (Kit?)null;

        void Frame(bool open = true)
        {
            Time.deltaTime = Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            if (open)
            {
                view.Before(g);
                var sticks = new Stick[2];
                for (int i = 0; i < 2; i++)
                {
                    sticks[i] = still && g.Phase != Phase.Kit ? Still(i) : brains[i].Think(g, i);
                    if (g.Phase == Phase.Kit && all is Kit own) sticks[i] = new Stick { Choosing = true, Kit = own, Ready = true };
                }
                if (hands != null && g.Phase != Phase.Kit) { hands.Reset(g.P[me]); hands.Read(new StandInput { Look = new Vector2(Mathf.DeltaAngle(g.P[me].Yaw, sticks[me].Yaw), sticks[me].Pitch - g.P[me].Pitch) }, new Soldier(), 1f, 0f); }
                g.Step(sticks[0], sticks[1]);
                foreach (var e in g.Events) { view.Happen(g, e, hands); hud.Happen(g, e, view); if (e.Kind.ToString() == after) times++; }
                g.Events.Clear();
            }
            clock.Restart();
            view.Draw(g, hands, 1f, true, Time.deltaTime);
            hud.Update(g, view, Time.deltaTime);
            slow += clock.Elapsed.TotalMilliseconds; frames++;
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(g, view, hands, true);
            Paper.Shoot(view.Camera, name, $"{g.Phase} {g.Time:F1} s  " + string.Join("  ", g.P.Select(p => $"{p.Act} hp {p.Hp:F0} {p.At.x:F1},{p.At.y:F1},{p.At.z:F1}")));
        }

        if (menu)
        {
            // Face to face in the middle of the street: nobody shoots, red does, blue does
            still = true; all = new Kit { Main = 0, Side = 0, A = 2, B = 6 };
            while (g.Phase != Phase.Live) Frame();
            Vector3 mid = new Vector3(float.Parse(args[6]), 0f, float.Parse(args[7])), side = Quaternion.Euler(0f, float.Parse(args[8]), 0f) * Vector3.right, back = Vector3.Cross(side, Vector3.up);
            view.Eye = (mid - back * 5.2f + Vector3.up * 0.75f, mid + Vector3.up * 1.28f, 44f);
            for (int shot = 0; shot < 3; shot++)
            {
                for (int i = 0; i < 80; i++)
                {
                    foreach (var p in g.P) { var to = p.Who == 0 ? side : -side; p.At = mid - to * 1.35f; p.Hp = 100f; p.Speed = Vector3.zero; p.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; p.Pitch = 0f; }
                    fires = i == 78 ? shot - 1 : -1;
                    Frame();
                }
                Paper.Shoot(view.Camera, "menu" + shot, "");
            }
            Paper.End("Last Two Standing", true, 2);
            return;
        }

        StandingFilm film = null;
        float shown = 0f;
        foreach (string w in args.Skip(6))
        {
            var part = w.Split(':');
            string name = w.Replace(':', '-');
            if (part[0] == "film")
            {
                if (film == null) { for (int i = 0; i < 180; i++) { Time.deltaTime = Rules.Frame; view.Draw(g, hands, 1f, false, Rules.Frame); } film = new StandingFilm(view, me); film.Draw(0f, 0f); }
                for (float to = float.Parse(part[1]); shown < to - 0.001f; shown += Rules.Frame) { Time.deltaTime = Rules.Frame; Time.time = Time.unscaledTime = Time.time + Rules.Frame; film.Draw(Rules.Frame, shown + Rules.Frame); if (Environment.GetEnvironmentVariable("STANDING_HEAR") != null) foreach (var s in film.Sounds) Console.WriteLine($"{shown:F2} {s.Noise} {s.Loud:F2} x{s.Pitch:F2} {s.At}"); film.Sounds.Clear(); }
                UI.Drawn.Clear();
                film.Over();
                Paper.Shoot(view.Camera, name, $"the intro at {shown:F1} s");
                continue;
            }
            if (film != null) { film.End(); film = null; view.Reset(g, false); }
            if (part[0] == "kit")
            {
                if (hands != null && all is Kit own) hands.Kit = own;
                if (part.Length > 1 && hands != null) { view.Shows = int.Parse(part[1]); if (view.Shows >= 6) hands.Kit = hands.Kit.With(view.Shows - 6).A == view.Shows - 6 || hands.Kit.With(view.Shows - 6).B == view.Shows - 6 ? hands.Kit.With(view.Shows - 6) : hands.Kit; else if (view.Shows >= 3) { var c = hands.Kit; c.Side = view.Shows - 3; hands.Kit = c; } else { var c = hands.Kit; c.Main = view.Shows; hands.Kit = c; } }
                for (int i = 0; i < 90; i++) Frame(false);
            }
            else if (part[0] == "over") { while (g.Phase != Phase.Over) Frame(); for (int i = 0; i < 100; i++) Frame(); }
            else if (char.IsDigit(part[0][0])) while (g.Phase != Phase.Over && (g.Phase != Phase.Live || g.Time < float.Parse(part[0]))) Frame();
            else
            {
                after = part[0]; times = 0;
                for (int i = 0; times < int.Parse(part[1]) && i < 60000; i++)
                {
                    if (g.Phase == Phase.Over) { g = new Duel(++seed); times = 0; brains = new[] { new Brain(0.75f, seed), new Brain(0.75f, seed + 7) }; view.Reset(g); } // it didn't come to that: another fight
                    Frame();
                }
                if (times < int.Parse(part[1])) { Console.WriteLine("no " + w); continue; }
                for (int i = 0; i < (part.Length > 2 ? float.Parse(part[2]) : 0.05f) * 60f; i++) Frame();
            }
            Picture(name);
        }
        Console.WriteLine($"{slow / Math.Max(1, frames):F2} ms a picture for the view");
        Paper.End("Last Two Standing", true, 2);
    }

    /// <summary>A picture from Resources, as Unity would have it: its first row at the bottom.</summary>
    static Texture2D Read(string path)
    {
        string from = new[] { ".jpg", ".png" }.Select(e => Path.Combine(Resources.Folder, path + e)).First(File.Exists), raw = Path.Combine(into, Path.GetFileName(path) + ".raw");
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
