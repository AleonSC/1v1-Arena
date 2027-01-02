// Plays No Picnic with a mouse that isn't there, and writes down what it shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Picnic;
using Picnic.Sim;
using UnityEngine;

/// <summary>The scenario as it is in the game, and somebody in front of it.</summary>
sealed class Seat
{
    public readonly NetSession.Role Role;
    public readonly NoPicnic Scenario;
    readonly bool watches;
    public PicnicInput Input = new PicnicInput { Build = -1, Bug = -1 };
    public Vector2 At = new Vector2(200f, 500f);

    public Seat(NetSession.Role role, bool watches)
    {
        Role = role; this.watches = watches;
        Sit();
        Scenario = new GameObject("Game").AddComponent<NoPicnic>();
        Scenario.BuildWorld();
        if (role != NetSession.Role.Client) Scenario.StartRound();
    }
    void Sit() { NetSession.Mode = Role; NetSession.Watching = watches; }
    T Get<T>(string name) => (T)typeof(NoPicnic).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Scenario);
    public Game Game => Get<Game>("game");
    public PicnicView View => Get<PicnicView>("view");
    public PicnicHand Hand => Get<PicnicHand>("hand");
    public int Side => Role == NetSession.Role.Client ? 1 : 0;

    public void Frame()
    {
        Sit();
        Input.HasMouse = !Controls.OnPad;
        Input.Mouse = new Vector2(At.x / UI.H - UI.W / UI.H / 2f, 0.5f - At.y / UI.H);
        if (Controls.OnPad && Hand != null) Input.Nudge = Vector2.ClampMagnitude(new Vector2(At.x - Hand.Cursor.x, Hand.Cursor.y - At.y) / 30f, 1f);
        Controls.Now = Input;
        GameObject.Say(Scenario, "Update");
        Input = new PicnicInput { Build = -1, Bug = -1 };
    }
    public void Draw() { Sit(); UI.Drawn.Clear(); Scenario.DrawHud(null); }
    public float[] Tell() { Sit(); return Scenario.HudData().ToArray(); }
    public void Hear(float[] data) { Sit(); Scenario.Mirrored(data); }
    public Vector2 On(float u, float v) => View.OnScreen(PicnicView.World(Side, new Vector2(u, v), 0.05f));
}

static class Pictures
{
    static string Env(string name, string other) => Environment.GetEnvironmentVariable(name) ?? other;
    static float now;
    const float Dt = 1f / 60f;
    static void Later() { now += Dt; Time.time = Time.unscaledTime = now; Time.deltaTime = Dt; }

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        Resources.Pictures = path => Read(path, args[1]);
        string[] fonts = { "Chango-Regular", "Outfit-SemiBold" }, names = { "font.ttf", "font2.ttf" };
        for (int i = 0; i < 2; i++) { string to = Path.Combine(args[1], names[i]); File.Copy(Path.Combine(Resources.Folder, "Fonts/" + fonts[i] + ".ttf"), to, true); Letters.All.Add(new Letters(to)); }
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        for (int i = 0; i < seed; i++) _ = UnityEngine.Random.value;
        if (args.Length > 6 && args[6] == "sounds") { Sounds(args[1]); Paper.End("No Picnic"); return; }
        if (args.Length > 6 && args[6] == "menu") { Menu(); Paper.End("No Picnic"); return; }
        if (args.Length > 6 && args[6] == "online") { Online(seed, args.Length > 7 ? float.Parse(args[7]) : 0.2f); Paper.End("No Picnic"); return; }

        Bot.Active = true;
        Bot.Skill = float.Parse(Env("SKILL", "0.8"));
        var seat = new Seat(NetSession.Role.None, me < 0);
        // Whoever plays has a bot of their own, which goes past the mouse: that is only for what one points at.
        var brain = new Brain(seat.Game, 0, 0.8f, seed);
        var due = args.Skip(6).Select(w => { var p = w.Split(':'); return (Name: w.Replace(':', '-'), At: float.Parse(p[0]), What: p.Length > 1 ? p[1] : ""); }).OrderBy(d => d.At).ToList();
        var spent = new List<double>();
        var clock = new System.Diagnostics.Stopwatch();
        float left = 0f;
        foreach (var d in due)
        {
            bool fast = true;
            while (seat.Game.Time < d.At && !(seat.Game.Over && seat.Scenario.HasResult))
            {
                Later();
                fast = seat.Game.Time < d.At - 4f;
                for (left += Dt; left >= Picnic.Sim.Rules.Step; left -= Picnic.Sim.Rules.Step) brain.Think(Picnic.Sim.Rules.Step);
                clock.Restart();
                seat.Frame();
                spent.Add(clock.Elapsed.TotalMilliseconds);
            }
            if (d.What != "") Point(seat, d.What);
            seat.Draw();
            Paper.Shoot(seat.View.Camera, d.Name, $"{seat.Game.Time:F1} s, {seat.Game.Sides[0].Left} to {seat.Game.Sides[1].Left}", seat.View.Camera.GetComponent<PicnicFilm>());
            _ = fast;
        }
        spent.Sort();
        if (spent.Count > 0) Console.WriteLine($"A frame takes {spent[spent.Count / 2]:F2} ms, {spent[spent.Count * 99 / 100]:F2} at worst, {spent[spent.Count - 1]:F0} once. {seat.Game.Sides[0].Left} to {seat.Game.Sides[1].Left}");
        Paper.End("No Picnic", true, 2);
    }

    /// <summary>For the menu: a raccoon makes off with lunch, in eight pictures that go round.</summary>
    static void Menu()
    {
        var seat = new Seat(NetSession.Role.None, true);
        var side = seat.Game.Sides[0];
        int id = 9000;
        void Runs(Pest what, float u, float v, float way, params Snack[] has)
        {
            var b = new Bug { Id = id++, What = what, From = 1, Health = 1f, Most = 1f, At = new Vector2(u, v), Way = new Vector2(-Mathf.Cos(way), Mathf.Sin(way)), GoesHome = true };
            side.Bugs.Add(b);
            foreach (var s in has) { var f = side.Food.First(x => x.What == s); f.At = Lies.Carried; f.By = b.Id; b.Has.Add(f); }
        }
        Runs(Pest.Raccoon, 5.3f, 5.9f, 0.5f, Snack.Hotdog, Snack.Donut, Snack.Cupcake);
        Runs(Pest.Ant, 6.9f, 5.5f, 0.15f, Snack.Melon);
        Runs(Pest.Ant, 7.9f, 5.25f, 0.2f, Snack.Cheese);
        Runs(Pest.Ant, 4.9f, 7.5f, 0.3f);
        Runs(Pest.Wasp, 6.6f, 3.4f, 0.1f, Snack.Cookie);
        void Stands(Tool what, int c, int r, float down = 0f) { side.Towers.Add(new Tower { Id = id++, What = what, C = c, R = r, Down = down }); side.Full[Picnic.Sim.Rules.Cell(c, r)] = true; }
        Stands(Tool.Juice, 4, 0); Stands(Tool.Juice, 4, 1); Stands(Tool.Ketchup, 4, 2); Stands(Tool.Juice, 4, 3); Stands(Tool.Salt, 4, 4, 3f);
        side.Plan();
        var all = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var time = typeof(PicnicView).GetField("t", all);
        var crawlers = (System.Collections.IDictionary)typeof(PicnicView).GetField("crawlers", all).GetValue(seat.View);
        seat.View.Before(seat.Game);
        seat.View.Happen(seat.Game, new Picnic.Sim.Event { Kind = Ev.Taken, N = 1, At = new Vector2(-50f, 0f) }); // that is why one of them isn't happy
        for (int i = 0; i < 40; i++) seat.View.Draw(seat.Game, 1f, 0.03f, default);
        seat.View.Marks.Clear();
        for (int i = 0; i < 8; i++)
        {
            time.SetValue(seat.View, 20f + i / 8f * 2f * Mathf.PI / 3f); // nothing that swings notices that it starts again
            foreach (var b in side.Bugs)
            {
                var c = crawlers[b.Id];
                if (c != null) c.GetType().GetField("Walked", all).SetValue(c, i / 8f * 2f * 2f * Mathf.PI / 9f / (b.What == Pest.Ant ? 1.1f : 0.5f) + b.Id * 0.3f);
            }
            seat.View.Draw(seat.Game, 1f, 0f, default);
            Paper.Shoot(seat.View.Camera, i.ToString(), "", seat.View.Camera.GetComponent<PicnicFilm>());
        }
    }

    /// <summary>held: clicks a tower. build2: about to build the third thing. card9: the cursor on that card.</summary>
    static void Point(Seat s, string what)
    {
        void Few(int n) { for (int i = 0; i < n; i++) { Later(); s.Frame(); } }
        var side = s.Game.Sides[0];
        if (what == "held") { var t = side.Towers.Where(w => w.What != Tool.Juice).OrderByDescending(w => w.Level).First(); s.At = s.On(t.At.x, t.At.y); Few(1); s.Input.Click = true; Few(2); }
        else if (what.StartsWith("build"))
        {
            s.Input.Build = what[5] - '0'; side.Sugar = Math.Max(side.Sugar, 90); Few(1);
            for (int i = 3 * Picnic.Sim.Rules.Rows; i < 72; i++) if (s.Game.CanBuild(0, (Tool)(what[5] - '0'), i / 9, i % 9) == Answer.Done) { s.At = s.On(i / 9 + 0.5f, i % 9 + 0.5f); break; }
            Few(2);
        }
        else if (what.StartsWith("card")) { int i = int.Parse(what.Substring(4)); float all = 2f * 622f + 174f; s.At = new Vector2(UI.W * 0.5f - all * 0.5f + 61f + i % 6 * 100f + (i < 6 ? 0f : 796f), 1000f); Few(2); }
    }

    /// <summary>Two machines and somebody who watches, with a line between them that loses some of what is sent. Both are played by bots that send orders like a hand would. In the end everybody has to know the same.</summary>
    static void Online(int seed, float lost)
    {
        Bot.Active = false;
        var luck = new System.Random(seed);
        Seat host = new Seat(NetSession.Role.Host, false), joiner = new Seat(NetSession.Role.Client, false), third = new Seat(NetSession.Role.Client, true);
        var line = new Queue<(float When, float[] What, Seat Who)>(); var back = new Queue<(float When, List<Siege.Sim.Order> What)>();
        float next = 0f;
        int orders = 0, most = 0, far = 0;
        void Play(Seat s)
        {
            s.At = s.On((float)luck.NextDouble() * 8f, (float)luck.NextDouble() * 9f);
            double what = luck.NextDouble();
            if (what < 0.05) s.Input.Build = luck.Next(6); else if (what < 0.07) s.Input.Bug = luck.Next(6); else if (what < 0.09) s.Input.Cancel = true; else if (what < 0.11) s.Input.Stronger = true; else if (what < 0.113) s.Input.Remove = true; else if (what < 0.4) s.Input.Click = true;
        }
        while (now < 400f && !host.Scenario.HasResult)
        {
            Later();
            NetSession.RemoteOrders.Clear();
            while (back.Count > 0 && back.Peek().When <= now) NetSession.RemoteOrders.AddRange(back.Dequeue().What);
            Play(host); Play(joiner);
            host.Frame(); host.Draw();
            if (now >= next)
            {
                next = now + 1f / 30f;
                var data = host.Tell();
                most = Math.Max(most, data.Length);
                foreach (var who in new[] { joiner, third }) if (luck.NextDouble() >= lost && (lost < 0.3f || now % 40f > 3f)) line.Enqueue((now + 0.08f, data, who));
            }
            while (line.Count > 0 && line.Peek().When <= now) { var l = line.Dequeue(); l.Who.Hear(l.What); }
            NetSession.Sent.Clear();
            joiner.Frame(); joiner.Draw();
            if (NetSession.Sent.Count > 0) { back.Enqueue((now + 0.08f, NetSession.Sent.ToList())); orders += NetSession.Sent.Count; }
            third.Frame(); third.Draw();
            if (Math.Abs(host.Game.Time - joiner.Game.Time) > 0.5f) far++;
        }
        for (int i = 0; i < 60; i++) { Later(); var data = host.Tell(); joiner.Hear(data); third.Hear(data); joiner.Frame(); third.Frame(); }
        string Of(Seat s) => $"{s.Game.Time:F1} s, over: {s.Game.Over}, winner {s.Game.Winner}, {string.Join(" and ", s.Game.Sides.Select(x => $"{x.Left} left, {x.Sugar} sugar, {x.Towers.Count} towers, {x.Squashed} squashed"))}";
        Console.WriteLine($"{orders} orders from the joiner, {lost:P0} lost, at most {most} numbers, {far} frames more than half a second behind\n  host   {Of(host)}\n  joiner {Of(joiner)}\n  third  {Of(third)}");
    }

    static void Sounds(string into)
    {
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k =>
        {
            var v = PicnicSynth.Make((Snd)k).data;
            const int rate = Racing.Procedural.Synth.Rate;
            using (var w = new BinaryWriter(File.Create(Path.Combine(into, (Snd)k + ".wav"))))
            {
                w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
                foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
            }
            Console.WriteLine($"{(Snd)k,-8} {(float)v.Length / rate:F2} s, loudest {v.Max(Math.Abs):F2}, mean {Math.Sqrt(v.Average(x => x * x)):F3}, odd {v.Count(float.IsNaN)}");
        });
    }

    static Texture2D Read(string path, string into)
    {
        string raw = Path.Combine(into, Path.GetFileName(path) + ".raw"), from = Path.Combine(Resources.Folder, path + ".png");
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path) };
        t.SetPixels32(px);
        return t;
    }
}
