// Lets two bots fall down Rabbit Hole and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Rabbit;
using Rabbit.Sim;
using UnityEngine;

static class Pictures
{
    /// <summary>For shapes.js: how much room the game says there is, at a lot of places in everything that can be in the way.</summary>
    static void Shapes(string file)
    {
        var dice = new System.Random(4);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var lines = Enumerable.Range(0, 65536).Select(i =>
        {
            var kind = (Kind)(i % 6); var p = new Vector2(Any(-10f, 10f), Any(-10f, 10f));
            float a = kind == Kind.Fan ? i % 4 < 2 ? 2f : 3f : Any(0.6f, 8.6f), b = Any(-2f, 2f), c = Any(0f, 6.28f), t = Any(0f, 60f);
            return string.Join(",", new[] { (float)kind, p.x, p.y, a, b, c, t, Wall.Shape(kind, p, a, b, c, t) }.Select(v => v.ToString("R")));
        });
        System.IO.File.WriteAllText(file, "[" + string.Join(",", lines) + "]");
    }

    /// <summary>For Art/RabbitHole/menu.py: the hole by itself, and both of them looking up out of it, on black and on white.</summary>
    static void Menu(Transform world, Camera eye)
    {
        var all = GameObject.All.Where(g => g.transform.parent == world && g.activeSelf && g != eye.gameObject).ToList();
        var film = eye.GetComponent<PostFx>();
        film.Rush = 0f;
        void Only(Func<GameObject, bool> which) { foreach (var g in all) g.SetActive(which(g)); }
        Only(g => g.name != "Alice" && g.name != "White Rabbit" && g.name != "Ribbon");
        Paper.Shoot(eye, "hole", "");
        film.Set(0f, 9f, 0f, 1f, 0f);
        film.Grain = film.Fringe = 0f;
        foreach (string name in new[] { "White Rabbit", "Alice" })
        {
            Only(g => g.name == name);
            var body = all.First(g => g.name == name).transform;
            body.localPosition = name == "Alice" ? new Vector3(1.75f, 0.85f, -2.2f) : new Vector3(-1.65f, -1.05f, -2.8f);
            body.localRotation = Quaternion.Euler(name == "Alice" ? 14f : -8f, 180f + (name == "Alice" ? 16f : -20f), name == "Alice" ? -14f : 16f);
            foreach (var back in new[] { Color.black, Color.white }) { eye.backgroundColor = back; Paper.Shoot(eye, name.Replace(" ", "") + (back.r == 0f ? "-black" : "-white"), ""); }
        }
    }

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        if (args[0] == "shapes") { Shapes(args[1]); return; }
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        var world = new GameObject("Game").transform;
        new GameObject("Sun"); // Write.cs asks for one
        var fall = new Tumble(seed, float.Parse(Environment.GetEnvironmentVariable("RABBIT_FROM") ?? "0"));
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new RabbitView(world, who);
        var hud = new RabbitHud(who);
        view.Reset(fall);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        void Frame()
        {
            for (int i = 0; i < 2; i++)
            {
                view.Before(fall);
                fall.Step(brains[0].Think(fall, 0), brains[1].Think(fall, 1));
                foreach (var m in fall.Events) { view.Happen(fall, m); hud.Happen(m); }
                fall.Events.Clear();
            }
            Time.deltaTime = 2f * Rules.Dt;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(fall, 1f, true, Time.deltaTime);
            hud.Update(fall, true, Time.deltaTime);
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(fall, view, null, true);
            var next = Enumerable.Range(0, fall.Count).Select(i => fall.Walls[i]).First(w => w.Depth > fall.Depth);
            Paper.Shoot(view.Camera, name, $"{fall.Time:F1} s  {fall.Depth:F0} m  hearts {fall.P[0].Hearts} {fall.P[1].Hearts}  next {next.Kind} in {next.Depth - fall.Depth:F0} m");
        }

        if (Environment.GetEnvironmentVariable("RABBIT_MENU") != null)
        {
            while (fall.Time < float.Parse(args[6])) Frame();
            Menu(world, view.Camera);
            Paper.End("Rabbit Hole");
            return;
        }
        var wanted = args.Skip(6).ToList();
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!fall.Over && fall.Time < at) Frame();
            Picture(at.ToString());
        }
        var ends = wanted.Where(w => w.StartsWith("over:")).ToList();
        if (ends.Count > 0) while (!fall.Over) Frame();
        foreach (string w in ends)
        {
            while (fall.Since < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        Paper.End("Rabbit Hole");
    }
}
