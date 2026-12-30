// Lets two bots rob the house and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.Linq;
using Robbers;
using Robbers.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = int.Parse(args[4]), seed = int.Parse(args[5]);
        float skill = float.Parse(args[6]);
        Resources.Folder = System.IO.Path.Combine(Environment.CurrentDirectory, "Assets/Resources");
        if (args[7] == "sounds") { Sounds(args[1]); Paper.End("Robbers and Robbers"); return; }
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/FontdinerSwanky-Regular.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Letters.Load(System.IO.Path.Combine(args[1], "font.ttf"));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Game(seed);
        var brains = new[] { new Brain(skill, 3), new Brain(skill, 4) };
        var view = new RobbersView(new GameObject("Game").transform);
        var hud = new RobbersHud();
        view.Reset(g); hud.Reset(g);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");

        var wanted = args.Skip(7).Select(w =>
        {
            var more = w.Split('+'); var which = more[0].Split(':');
            return (Name: w.Replace(':', '-'), What: which[0], Count: which.Length > 1 ? int.Parse(which[1]) : 1, After: more.Length > 1 ? float.Parse(more[1]) : 0f, IsTime: float.TryParse(which[0], out float t), Time: t);
        }).ToList();
        var due = wanted.Where(w => w.IsTime).Select(w => (w.Name, At: w.Time)).ToList();
        if (args[7] == "stage") { Stage(g, view, hud); return; }
        var counts = new Dictionary<string, int>();
        bool aimed = false, dials = false;
        float now = 0f;
        var spent = new List<double>();
        void Hear(string what) { counts[what] = counts.TryGetValue(what, out int n) ? n + 1 : 1; foreach (var w in wanted) if (w.What == what && w.Count == counts[what]) due.Add((w.Name, now + w.After)); }
        while (now < Rules.Seconds + 12f && (due.Count > 0 || wanted.Any(w => !w.IsTime && (!counts.TryGetValue(w.What, out int n) || n < w.Count))))
        {
            Stick a = Stick.Unpack(brains[0].Think(g, 0).Pack()), b = Stick.Unpack(brains[1].Think(g, 1).Pack());
            bool ended = g.Over;
            g.Step(ended ? default : a, ended ? default : b);
            view.Tick(g);
            foreach (var e in g.Events) { view.Happen(g, e, me); hud.Happen(g, e, me); Hear(e.Kind.ToString()); if (e.Kind.ToString() == "Shove" && e.Who == me) Hear("MyShove"); }
            if (me >= 0 && g.P[me].Aiming && !aimed) Hear("Aim"); aimed = me >= 0 && g.P[me].Aiming;
            if (me >= 0 && g.P[me].On == Thief.Dial && g.Crack > 0.4f && !dials) { dials = true; Hear("MyDial"); }
            g.Events.Clear();
            if (g.Over && !ended) Hear("over");
            now += Rules.Frame;
            Time.time = Time.unscaledTime = now; Time.deltaTime = Rules.Frame;
            var stick = me == 1 ? b : a;
            clock.Restart();
            view.Draw(g, me, stick.Aim, 1f, true, Rules.Frame);
            spent.Add(clock.Elapsed.TotalMilliseconds);
            hud.Tick(g, me, Rules.Frame);
            foreach (var d in due.Where(d => d.At <= now).ToList())
            {
                due.Remove(d);
                UI.Drawn.Clear(); GUI.matrix = Matrix4x4.identity;
                Letters.Board();
                hud.Draw(g, view, me, now > 3f);
                Paper.Shoot(view.Eye.World, d.Name, $"{now:F1} s  ${g.P[0].Banked} : ${g.P[1].Banked}", GameObject.All.SelectMany(o => o.Parts).OfType<RobbersPage>().First());
            }
        }
        spent.Sort();
        Console.WriteLine($"the view takes {spent[spent.Count / 2]:F2} ms a frame, {spent[spent.Count * 99 / 100]:F2} at worst");
        Paper.End("Robbers and Robbers", true);
    }

    /// <summary>Red shoves blue into the armour, and a guard turns up.</summary>
    static void Stage(Game g, RobbersView view, RobbersHud hud)
    {
        Thief red = g.P[0], blue = g.P[1];
        red.Pos = new Vector2(-6.9f, 0.1f); red.Yaw = -14f; red.Act = Act.Shove; red.T = 0.15f;
        blue.Pos = new Vector2(-5.15f, 0.35f); blue.Yaw = 212f; blue.Act = Act.Stumble; blue.T = 0.24f; blue.Way = new Vector2(1f, 0.1f);
        for (int i = 20; i < 40; i++) if (!House.Pieces[i].Big && House.RoomAt(House.Pieces[i].At) != Room.Gallery) g.Loot[i].By = i % 2;
        var x = g.G[2];
        x.Pos = new Vector2(-9.7f, -1.3f); x.Yaw = 14f; x.Mode = Mode.Chase; x.T = 1f; x.Speed = 0f;
        g.G[1].Pos = new Vector2(8f, 5f); g.G[3].Pos = new Vector2(8f, -5f);
        view.Reset(g);
        view.Happen(g, new Robbers.Sim.Event { Kind = Ev.Shove, Who = 0, At = blue.Pos }, 0);
        for (int n = 0; n < 14; n++) { Time.time = Time.unscaledTime = n / 60f; view.Tick(g); view.Draw(g, 0, null, 1f, true, Rules.Frame); hud.Tick(g, 0, Rules.Frame); }
        UI.Drawn.Clear();
        hud.Draw(g, view, 0, true);
        Paper.Shoot(view.Eye.World, "stage", "", GameObject.All.SelectMany(o => o.Parts).OfType<RobbersPage>().First());
        Paper.End("Robbers and Robbers", true);
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), RobbersSounds.Make((Snd)k)));
        var layers = RobbersMusic.All();
        for (int k = 0; k < layers.Length; k++) Write("Music" + k, layers[k]);
    }
}
