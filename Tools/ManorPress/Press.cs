// Lets two bots play Guest of Horror and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Manor;
using Manor.Sim;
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
        File.Copy(Path.Combine(Resources.Folder, "Fonts/Jersey10-Regular.ttf"), Path.Combine(into, "font.ttf"), true);
        Letters.Load(Path.Combine(into, "font.ttf"));
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        bool house = args[4] == "house";
        int seed = int.Parse(args[5]), first = house ? 1 : 0;
        string held = Environment.GetEnvironmentVariable("MANOR_CARD");
        var world = new GameObject("Game").transform;
        new GameObject("Sun"); // Paper wants one
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Match(seed, first);
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        bool watches = Environment.GetEnvironmentVariable("MANOR_WATCH") != null;
        var view = new ManorView(world, watches ? -1 : 0);
        var huds = new[] { new ManorHud(false, 0), new ManorHud(true, 0) };
        var hands = new Hands(0, huds[1]);
        view.Reset(g); hands.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        var counts = new Dictionary<string, int>();
        var wanted = args.Skip(6).Select(w => { var more = w.Split('+'); var which = more[0].Split(':'); bool late = which[0] == "After" || which[0] == "Over"; return (Name: w.Replace(':', '-'), What: which[0] == "After" ? "End" : which[0], Count: which.Length > 1 && !late ? int.Parse(which[1]) : 1, After: late && which.Length > 1 ? float.Parse(which[1]) : more.Length > 1 ? float.Parse(more[1]) : 0.05f); }).ToList();
        var due = new List<(string Name, float At)>();
        foreach (var w in wanted.ToList()) if (float.TryParse(w.What, out float at)) { due.Add((w.Name, at)); wanted.Remove(w); }
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted.Where(w => w.What == what && w.Count == counts[what]).ToList()) { due.Add((w.Name, now + w.After)); wanted.Remove(w); } }
        if (Environment.GetEnvironmentVariable("MANOR_MENU") != null) { Menu(g, view); return; }
        int Side() => g.IsGuest == 0 ? 0 : 1;

        void Frame()
        {
            for (int i = 0; i < 2; i++)
            {
                view.Before(g);
                if (Environment.GetEnvironmentVariable("MANOR_DARK") != null) for (int r = 0; r < House.Rooms; r++) g.Darks[r] = 5f;
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                now += Rules.Frame;
                foreach (var e in g.Events) { view.Happen(g, e); foreach (var h in huds) h.Happen(g, e); if (e.Kind == Ev.Begin) hands.Reset(g); Hear(e.Kind.ToString()); Hear(e.Kind + "" + e.N); }
                g.Events.Clear();
            }
            Time.deltaTime = 2f * Rules.Frame;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            clock.Restart();
            view.Draw(g, 1f, Time.deltaTime);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            foreach (var h in huds) h.Update(Time.deltaTime);
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            var place = ManorPicture.Place(0, 1);
            huds[0].Map = Environment.GetEnvironmentVariable("MANOR_MAP") != null;
            var ghost = default(Ghost);
            if (Side() == 1)
            {
                // The pointer goes where the card may, or to the middle
                hands.Over(place);
                var s = House.Shots[(int)g.Host.Room][g.Host.Cam];
                int card = held != null ? (int)Enum.Parse<Card>(held) : -1;
                if (card >= 0) { g.Host.Dread = Mathf.Max(g.Host.Dread, Rules.Deck[card].Cost + 0.5f); g.Host.Back[card] = 0f; }
                var best = new Vector2(0.1f, -0.25f);
                if (held == "Lock") { float least = 99f; for (float y = 0.6f; y > -0.5f; y -= 0.05f) for (float x = -0.8f; x < 0.8f; x += 0.05f) { var p = s.Point(g.Host.Room, new Vector2(x, y)); var d = g.DoorNear(g.Host.Room, p); if (d != null && (d.At - p).magnitude < least) { least = (d.At - p).magnitude; best = new Vector2(x, y); } } }
                else if (card >= 0) { float least = 99f; for (float y = 0.2f; y > -0.5f; y -= 0.05f) for (float x = -0.7f; x < 0.7f; x += 0.05f) if (g.Why((Card)card, s.Point(g.Host.Room, new Vector2(x, y))) == null && Mathf.Abs(x) + Mathf.Abs(y + 0.1f) < least) { least = Mathf.Abs(x) + Mathf.Abs(y + 0.1f); best = new Vector2(x, y); } }
                float wide = place.width * UI.W, high = place.height * UI.H;
                Controls.Now = new ManorInput { Card = -1 };
                hands.Reset(g);
                typeof(Hands).GetField("hold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(hands, new Stick { Room = (int)g.Host.Room, Cam = g.Host.Cam });
                Controls.Now = new ManorInput { Card = card, HasMouse = true, Mouse = new Vector2(best.x * wide * 0.5f, best.y * high * 0.5f) / UI.H };
                hands.Read(g, 0.01f);
                ghost = hands.Ghost;
            }
            if (watches)
            {
                // Two films: the guest's is shot first, and then the house's with what becomes of both
                view.Draw(g, 1f, 0f);
                var one = typeof(ManorView).GetMethod("Draw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                one.Invoke(view, new object[] { g, view.Eye(0), ghost });
                Paper.Shoot(view.Eye(0).Camera, name + "-guest", "the guest's film");
                one.Invoke(view, new object[] { g, view.Eye(1), ghost });
                for (int i = 0; i < 2; i++) huds[i].Draw(g, ManorPicture.Place(i, 2), null);
                Paper.Shoot(view.Eye(1).Camera, name, "both sides", view.Picture);
                return;
            }
            view.Draw(g, 1f, 0f, ghost);
            huds[Side()].Draw(g, place, hands);
            Paper.Shoot(view.Eye(0).Camera, name, $"{g.Time:F1} s, visit {g.Visit}, guest in {g.Guest.Room} {g.Guest.At} {g.Guest.Act}, house in {g.Host.Room}, {g.Foes.Count(f => f.Here)} foes, {g.Traps.Count(t => t.Id != 0)} traps", view.Picture);
        }

        while (now < 620f && due.Count + wanted.Count > 0)
        {
            Frame();
            foreach (var d in due.Where(d => d.At <= now).ToList()) { due.Remove(d); Picture(d.Name); }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Guest of Horror", true);
    }

    /// <summary>A guest in the east passage, and the same when the house looks in: three pictures of each, a step apart.</summary>
    static void Menu(Match g, ManorView view)
    {
        var p = g.Guest;
        g.Step(default, default); g.Events.Clear();
        p.Room = Room.East; p.Cam = 0; p.At = new Vector2(24.75f, 8.95f); p.A = House.Angle(new Vector2(1f, 0.05f)); p.Keys = 7;
        for (int i = 0; i < 6; i++)
        {
            bool seen = i > 2;
            p.Stride = i % 3 * 0.22f; p.Speed = Rules.Walk;
            g.Host.Room = seen ? Room.East : Room.Hall; g.Host.Hop = 0f;
            if (seen)
            {
                g.Foes[0] = new Foe { Kind = Card.Cook, Id = 1, Room = Room.East, At = new Vector2(23.55f, 8.55f), A = House.Angle(new Vector2(1f, 0.25f)), Hp = 99f, Mood = Mood.Windup, Left = 0.1f + i % 3 * 0.07f };
                g.Foes[1] = new Foe { Kind = Card.Butler, Id = 2, Room = Room.East, At = new Vector2(21.9f, 8.9f), A = House.Angle(new Vector2(1f, 0f)), Hp = 99f, Mood = Mood.Walk, Speed = 1f, Stride = i % 3 * 0.3f };
            }
            view.Before(g);
            if (i == 0) view.Draw(g, 1f, 0.01f); // it fades in
            view.Draw(g, 1f, i == 0 ? 2f : 0.12f);
            Paper.Shoot(view.Eye(0).Camera, "menu" + i, "for the menu", view.Picture);
        }
        Paper.End("Guest of Horror", false);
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
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path), filterMode = FilterMode.Point };
        t.SetPixels32(px);
        return t;
    }
}
