// Plays Split the Party with a mouse that isn't there, against the game's own bot, and writes down what it shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Split;
using Split.Sim;
using UnityEngine;

/// <summary>The scenario as it is in the game, and somebody in front of it.</summary>
sealed class Seat
{
    public readonly NetSession.Role Role;
    public readonly SplitTheParty Game;
    readonly bool watches;
    public Vector2 At = new Vector2(960f, 500f);
    public bool Click, End, Hurry;
    public int Digit = -1;
    readonly System.Random luck;
    readonly Brain brain = new Brain();
    float wait;
    bool lift;
    /// <summary>Clicks that did something, and some that didn't.</summary>
    public int Did, Missed;

    public Seat(NetSession.Role role, bool watches, int seed)
    {
        Role = role; this.watches = watches; luck = new System.Random(seed);
        Sit();
        Game = new GameObject("Game").AddComponent<SplitTheParty>();
        Game.BuildWorld();
        if (role != NetSession.Role.Client) Game.StartRound();
    }
    void Sit() { NetSession.Mode = Role; NetSession.Watching = watches; }
    T Get<T>(string name) => (T)typeof(SplitTheParty).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Game);
    public Match Match => Get<Match>("match");
    public SplitView View => Get<SplitView>("view");
    public SplitPick Pick => Get<SplitPick>("pick");
    public SplitHand Hand => Get<SplitHand>("hand");
    public Camera Eye => Pick != null ? Pick.Eye : View.Eye;

    public void Frame()
    {
        Sit();
        Controls.Now = new HandInput { HasMouse = !Controls.OnPad, Mouse = new Vector2(At.x / UI.H - UI.W / UI.H / 2f, 0.5f - At.y / UI.H), Nudge = Controls.OnPad ? new Vector2(At.x - Hand.Cursor.x, Hand.Cursor.y - At.y) / 30f : Vector2.zero, Hold = Click, View = End, Digit = Digit };
        Controls.Hurries = Hurry;
        GameObject.Say(Game, "Update");
        Click = End = false; Digit = -1;
    }
    public void Draw() { Sit(); UI.Drawn.Clear(); Game.DrawHud(null); }
    public float[] Tell() { Sit(); return Game.HudData().ToArray(); }
    public void Hear(float[] data) { Sit(); Game.Mirrored(data); }

    public Vector2 On(Spot s) => View.OnHud(SplitBoard.At(s.X, s.Y, View.High(s.X, s.Y) + 0.2f));
    public Vector2 On(Thing t) => t is Unit u && View.Find(u.Id) is Figure f ? View.OnHud(f.At + Vector3.up * (f.Hp > 0 ? f.Tall * 0.5f : 0.3f)) : On(t.At);

    /// <summary>Picks the heroes it is told to, one click each.</summary>
    public bool Picks(int party)
    {
        if (Pick == null || Match.Ready[Role == NetSession.Role.Client ? 1 : 0]) return true;
        int now = Get<int>("picks");
        for (int i = 0; i < Rules.Heroes; i++) if (((now ^ party) & 1 << i) != 0) { At = Pick.Foot(i) + new Vector2(0f, 30f); Click = lift = !lift; return false; }
        At = new Vector2(1600f, 975f);
        Click = lift = !lift;
        return false;
    }

    /// <summary>Plays like the bot, but everything through the mouse. wild: clicks on anything instead.</summary>
    public void Play(float dt, bool wild, Func<Order?> better)
    {
        if (!Hand.Mine) { wait = 0.25f; return; }
        if ((wait -= dt) > 0f) return;
        wait = 0.12f;
        var g = Match.Game;
        var u = g.Now;
        if (!wild) { var o = better(); if (o != null) { Game.GetType().GetMethod("Give", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Game, new object[] { o.Value }); return; } }
        int log = g.Log.Count;
        double what = luck.NextDouble();
        if (Did + Missed > 0 && what < 0.03) { End = true; return; }
        if (what < 0.25) { Digit = 1 + luck.Next(6); return; }
        var things = g.Units.Where(t => !t.Out).Cast<Thing>().Concat(g.Loot).Concat(g.Loot).Concat(g.Chests).Concat(g.Barrels).ToList();
        At = what < 0.8 && things.Count > 0 ? On(things[luck.Next(things.Count)]) : On(new Spot(luck.NextDouble() * Rules.W, luck.NextDouble() * Rules.H));
        Click = true;
        Did++;
    }
}

static class Pictures
{
    static string Env(string name, string other) => Environment.GetEnvironmentVariable(name) ?? other;
    static int Party(string s) => s.Split(',').Sum(n => 1 << (int)Enum.Parse<Kind>(n, true));
    static float now;
    const float Dt = 1f / 60f;
    static void Later() { now += Dt; Time.time = Time.unscaledTime = now; Time.deltaTime = Dt; }

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        Resources.Pictures = path => Read(path, args[1]);
        string[] fonts = { "Grenze-Medium", "Grenze-Bold", "GrenzeGotisch-Bold" }, names = { "font.ttf", "font2.ttf", "font3.ttf" };
        for (int i = 0; i < 3; i++) { string to = Path.Combine(args[1], names[i]); File.Copy(Path.Combine(Resources.Folder, "Fonts/" + fonts[i] + ".ttf"), to, true); Letters.All.Add(new Letters(to)); }
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        if (args.Length > 6 && args[6] == "sounds") { Sounds(args[1]); Paper.End("Split the Party"); return; }
        if (args.Length > 6 && args[6] == "online") { Online(seed, args.Length > 7 ? float.Parse(args[7]) : 0.2f); Paper.End("Split the Party"); return; }
        for (int i = 0; i < seed; i++) _ = UnityEngine.Random.value;
        bool wild = Env("WILD", "") != "";
        Bot.Active = me == 0 && Env("RIVAL", "") == "";
        var seat = new Seat(me == 0 ? NetSession.Role.None : NetSession.Role.Host, me < 0, seed);
        int party = Party(Env("PARTY", "fighter,rogue,wizard")), skip = int.Parse(Env("ROOM", "0"));
        var wanted = args.Skip(6).Select(w => { var p = w.Split('+'); var q = p[0].Split(':'); return (Name: w.Replace(':', '-'), What: q[0], Count: q.Length > 1 && int.TryParse(q[1], out int n) ? n : 1, After: p.Length > 1 ? float.Parse(p[1]) : 0f, Hover: q.Length > 2 ? q[2] : ""); }).ToList();
        var due = new List<(string Name, float At, string Hover)>();
        var counts = new Dictionary<string, int>();
        var spent = new List<double>();
        var clock = new System.Diagnostics.Stopwatch();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After, w.Hover)); }
        foreach (var w in wanted) if (float.TryParse(w.What, out float t)) due.Add((w.Name, t + w.After, w.Hover));
        int heard = 0;
        bool mine = false, over = false, picked = false;
        var brain = new Brain();
        var plan = new Queue<Order>();
        while (now < 1500f && (due.Count > 0 || !seat.Game.HasResult && wanted.Any(w => !counts.TryGetValue(w.What, out int n) || n < w.Count)))
        {
            Later();
            var m = seat.Match;
            if (m.Phase == Phase.Pick && now > 2f && me >= 0) { if (seat.Picks(party) && !picked) { picked = true; Hear("picked"); } if (Bot.Active == false) m.Fill(1); }
            else if (me < 0 && now > 2f && m.Phase == Phase.Pick) { m.Do(0, new Order { What = Verb.Pick, To = party }); m.Do(1, new Order { What = Verb.Pick, To = 28 }); if (now > 5f) { m.Fill(0); m.Fill(1); } }
            if (m.Game != null && skip > 0)
            {
                while (m.Game.N < skip) if (!brain.Think(m.Game)) m.Game.End();
                m.Game.Log.RemoveRange(0, m.Game.Log.FindLastIndex(e => e.What == Ev.Room));
                seat.View.Start(m.Game);
                skip = 0; heard = 0;
            }
            bool still = due.Any(d => d.At > now || d.Hover != ""); // somebody is looking at something
            if (m.Phase == Phase.Play && !still)
            {
                if (me >= 0 && !Bot.Active && seat.View.Settled && m.Game.Now is Unit r && r.Side == 1) { if (!brain.Think(m.Game)) m.Game.End(); }
                else if (me < 0 && seat.View.Settled) { var u = m.Game.Now; if (!brain.Think(m.Game) && m.Game.Now == u) m.Game.End(); }
                else if (me >= 0) seat.Play(Dt, wild, () => { int turn = m.Game.Turns; if (!brain.Think(m.Game) && m.Game.Turns == turn) m.Game.End(); return new Order { Turn = -1 }; });
            }
            clock.Restart();
            seat.Frame();
            spent.Add(clock.Elapsed.TotalMilliseconds);
            if (m.Game != null) for (int k = seat.View.Told; heard < k; heard++) Hear(m.Game.Log[heard].What.ToString());
            if (seat.Hand.Mine && !mine) { Hear("mine"); Hear("mine" + m.Game.Now.Kind); }
            mine = seat.Hand.Mine;
            if (m.Phase == Phase.Over && seat.View.Settled && !over) { over = true; Hear("over"); }
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                if (d.Hover != "") { Hover(seat, d.Hover); for (int i = 0; i < 3; i++) { Later(); seat.Frame(); } }
                seat.Draw();
                Paper.Shoot(seat.Eye, d.Name, $"{now:F1} s");
            }
        }
        spent.Sort();
        if (spent.Count > 0) Console.WriteLine($"{now:F0} s played. A frame takes {spent[spent.Count / 2]:F2} ms, {spent[spent.Count * 99 / 100]:F2} at worst, {spent[spent.Count - 1]:F0} once. {(seat.Match.Game != null ? string.Join(" to ", seat.Match.Game.Bank) : "")} {seat.Did} clicks");
        Paper.End("Split the Party", true, 3);
    }

    /// <summary>foe, friend, loot, chest, barrel, far, b3 (the third button), and a digit in front picks an action first: 2foe.</summary>
    static void Hover(Seat s, string what)
    {
        var g = s.Match.Game;
        if (what[0] == 'b') { s.At = new Vector2(UI.W / 2f - 466f + 283f + 84f * (what[1] - '1') + 40f, 1000f); return; }
        if (char.IsDigit(what[0])) { s.Digit = what[0] - '0'; what = what.Substring(1); s.Frame(); Later(); s.Frame(); }
        var u = g.Now;
        Thing Near(IEnumerable<Thing> all) => all.OrderBy(t => Spot.Far(t.At, u.At)).FirstOrDefault();
        var to = Near(what == "foe" ? g.Units.Where(t => t.Side != u.Side && t.Up) : what == "friend" ? g.Units.Where(t => t.Side == u.Side && t != u) : what == "loot" ? g.Loot.Cast<Thing>() : what == "chest" ? g.Chests.Where(c => !c.Open) : g.Barrels.Cast<Thing>());
        s.At = what == "far" || to == null ? s.On(new Spot(11, 10)) : s.On(to);
    }

    /// <summary>Two machines and somebody who watches, with a line between them that loses some of what is sent, and from 0.3 on all of it for 3 seconds now and then. Everybody clicks on anything, and in the end everybody has to know the same.</summary>
    static void Online(int seed, float lost)
    {
        Bot.Active = false;
        for (int i = 0; i < seed; i++) _ = UnityEngine.Random.value;
        var luck = new System.Random(seed);
        Seat host = new Seat(NetSession.Role.Host, false, seed), joiner = new Seat(NetSession.Role.Client, false, seed + 1), third = new Seat(NetSession.Role.Client, true, seed + 2);
        var line = new Queue<(float When, float[] What, Seat Who)>(); var back = new Queue<(float When, List<Siege.Sim.Order> What)>();
        float next = 0f;
        int orders = 0;
        while (now < 3000f && !host.Game.HasResult)
        {
            Later();
            NetSession.RemoteOrders.Clear();
            while (back.Count > 0 && back.Peek().When <= now) NetSession.RemoteOrders.AddRange(back.Dequeue().What);
            if (now > 1f) { host.Picks(7); joiner.Picks(28); }
            host.Play(Dt, true, null); joiner.Play(Dt, true, null);
            host.Hurry = joiner.Hurry = third.Hurry = true;
            host.Frame(); host.Draw();
            NetSession.RemoteOrders.Clear();
            if (now >= next)
            {
                next = now + 1f / 30f;
                var data = host.Tell();
                foreach (var who in new[] { joiner, third }) if (luck.NextDouble() >= lost && (lost < 0.3f || now % 40f > 3f)) line.Enqueue((now + 0.08f, data, who));
            }
            while (line.Count > 0 && line.Peek().When <= now) { var l = line.Dequeue(); l.Who.Hear(l.What); }
            NetSession.Sent.Clear();
            joiner.Frame(); joiner.Draw();
            if (NetSession.Sent.Count > 0) { back.Enqueue((now + 0.08f, NetSession.Sent.ToList())); orders += NetSession.Sent.Count; }
            third.Frame(); third.Draw();
        }
        string Of(Seat s) => $"{s.Match.Phase} {string.Join(" to ", s.Match.Game.Bank)}, seen {string.Join(" to ", s.View.Bank)}, {s.Match.Gaps} gaps";
        Console.WriteLine($"{now:F0} s, {orders} orders from the joiner, {lost:P0} lost\n  host   {Of(host)}\n  joiner {Of(joiner)}\n  third  {Of(third)}");
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new BinaryWriter(File.Create(Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SplitSounds.Rate); w.Write(SplitSounds.Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => { var v = SplitSounds.Make((Snd)k); Write(((Snd)k).ToString(), v); Console.WriteLine($"{(Snd)k,-8} {(float)v.Length / SplitSounds.Rate:F2} s, loudest {v.Max(Math.Abs):F2}, mean {Math.Sqrt(v.Average(x => x * x)):F3}, odd {v.Count(float.IsNaN)}"); });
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
