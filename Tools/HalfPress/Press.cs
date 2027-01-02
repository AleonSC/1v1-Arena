// Lets two bots race through Half Light and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using HalfPipe;
using HalfPipe.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/BarlowCondensed-SemiBold.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        var world = new GameObject("Game").transform;
        new GameObject("Sun").transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
        var race = new Race();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (args[6] == "sounds") { Sounds(args[1]); Paper.End("Half Light"); return; }
        Letters.Load(System.IO.Path.Combine(args[1], "font.ttf"));
        var view = new HalfView(world, who);
        var hud = new HalfHud(who);
        if (args[6] == "menu") { for (int i = 0; i < 6; i++) Shot("pipe", race, view, i * 40f / 6f, "Menu" + i); Paper.End("Half Light", true); return; }
        if (args[6].StartsWith("shot:")) { Shot(args[6].Substring(5), race, view); Paper.End("Half Light", true); return; }

        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        view.Draw(race, 1f, 0f);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        clock.Restart();
        string after = null;
        int times = 0, frames = 0;
        void Frame()
        {
            view.Before(race);
            race.Step(brains[0].Think(race, 0), brains[1].Think(race, 1));
            foreach (var m in race.Events) { view.Happen(race, m); hud.Happen(race, m); if (m.Kind.ToString() == after && (who < 0 || m.Who == who)) times++; }
            race.Events.Clear();
            Time.deltaTime = Rules.Dt;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(race, 1f, Time.deltaTime);
            hud.Update(race, view, true, Time.deltaTime);
            frames++;
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(race, view, true);
            Paper.Shoot(view.Eye.World, name, $"{race.Time:F1} s  " + string.Join("  ", race.Riders.Select(b => $"{b.S:F0} units, {b.A:F0} degrees, {b.V:F0} mph")), view.Eye.Picture);
        }

        var wanted = args.Skip(6).ToList();
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!race.Over && race.Time < at) Frame();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            after = w.Split(':')[0]; times = 0;
            while (!race.Over && times < int.Parse(w.Split(':')[1])) Frame();
            for (int i = 0; i < 9; i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (!race.Over) Frame();
            for (int i = 0; i < 60f * float.Parse(w.Split(':')[1]); i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        if (frames > 0) Console.WriteLine($"{clock.ElapsedMilliseconds / (float)frames:F2} ms a frame");
        Paper.End("Half Light", true);
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), HalfSounds.Make((Snd)k)));
    }

    /// <summary>The very moments of the pictures in Art/HalfLight/source (stills.js, SHOTS): the same places, speeds and bends, seen by the game.</summary>
    static void Shot(string which, Race g, HalfView view, float on = 0f, string name = null)
    {
        bool pipe = which == "pipe";
        float s = (pipe ? 11300f : 10050f) + on, a = pipe ? 24f : 62f, v = (330f - 160f) / 0.32f;
        void Put(int p, float at, float round, float sway, float lean)
        {
            var b = g.Riders[p];
            b.Put(at, round, v);
            b.W = lean / 0.14f;
            for (int k = Mathf.FloorToInt(at / Rider.Every), i = 0; i < Rider.Kept; i++, k--) b.SetWay(k, round + sway * (1f - Mathf.Cos((at - k * Rider.Every) / 70f)));
        }
        Put(0, s, a, pipe ? 16f : -26f, pipe ? 16f : -10f);
        Put(1, s + (pipe ? 13f : 12f), pipe ? -20f : 178f, pipe ? -14f : 20f, pipe ? -14f : 10f);
        // The gates of that picture had turned for two seconds
        if (!pipe) for (int i = 0; i < 120; i++) typeof(Race).GetProperty("Tick").SetValue(g, i + 1);
        view.Bare = Environment.GetEnvironmentVariable("HALF_ARROWS") == null;
        // For match.js: the road alone
        if (Environment.GetEnvironmentVariable("HALF_ROAD") != null) foreach (var o in GameObject.All) if (o.name == "Light" || o.name.StartsWith("Bike ")) o.SetActive(false);
        view.Draw(g, 1f, 0f);
        if (!pipe) { view.Eye.Roll = 62f * 0.9f - 40f; view.Draw(g, 1f, 0f); }
        Paper.Shoot(view.Eye.World, name ?? which, "", view.Eye.Picture);
    }
}
