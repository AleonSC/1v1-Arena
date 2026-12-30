// Plays the start of an Apex Rush race as ApexRush.cs and GameManager do, and writes down what is to be seen and heard: for film.js.
//   ApexIntro <circuit 0-4> <folder> <width> <height> <who looks: 0 or 1> <frames a second> <first frame> <end> <every how many> [skipped at]
//   ApexIntro sound <circuit> <out.wav>
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Racing;
using Racing.Sim;
using UnityEngine;

static class Film
{
    const float Count = 3, After = 1.6f;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        bool sound = args[0] == "sound";
        if (sound) { string[] real = { args[1], "", "1280", "720", "0", "60", "0", "99999", "1" }; Play(real, args[2]); }
        else Play(args, null);
    }

    static void Play(string[] args, string wav)
    {
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        GameManager.Who = int.Parse(args[4]);
        float over = args.Length > 9 ? float.Parse(args[9]) : Intro.Whole, go = over + Count, all = go + After;
        int fps = int.Parse(args[5]), first = int.Parse(args[6]), end = Math.Min(int.Parse(args[7]), Mathf.CeilToInt(all * fps)), every = int.Parse(args[8]);
        if (wav != null) Ears.Listen(all);
        else typeof(SoundBank).GetField("started", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true); // nobody listens
        if (wav == null) Paper.Begin(args[1]);

        var clock = System.Diagnostics.Stopwatch.StartNew();
        Track track = Track.Of(int.Parse(args[0]));
        var race = new Race(track, 1f, 77);
        race.Computer[0] = race.Computer[1] = true;
        long before = clock.ElapsedMilliseconds;
        new Racing.Procedural.IntroMap(track);
        long map = clock.ElapsedMilliseconds;
        var view = new RaceView(new GameObject("Race").transform, track);
        Console.WriteLine($"{track.Layout.name}: built in {clock.ElapsedMilliseconds - map} ms, {map - before} of it the map of the intro, {all * fps:F0} pictures");
        var trails = GameObject.All.SelectMany(g => g.Parts).OfType<TrailRenderer>().ToList();
        Camera camera = GameObject.All.SelectMany(g => g.Parts).OfType<Camera>().First(c => c.GetComponent<PlayerView>().Player == GameManager.Who);
        var state = new RaceState();
        state.Take(race, 1, 0);
        view.Update(state, 0, -1);
        var frames = new System.Collections.Generic.List<object>();
        float dt = 1f / fps, late = 0;
        for (int frame = 0; frame < end; frame++)
        {
            float t = (float)frame / fps;
            Time.time = Time.unscaledTime = t;
            Time.deltaTime = dt;
            if (t >= go) for (late += dt; late >= Race.Dt; late -= Race.Dt) race.Step(new CarInput[Race.Players]);
            state.Take(race, late / Race.Dt, t < go ? 0 : 1);
            view.Update(state, dt, t < over ? t : Intro.Over);
            foreach (var trail in trails) if (trail.gameObject.activeInHierarchy) trail.Follow(t); else trail.Clear();
            if (wav != null) { Ears.Hear(frame, fps); continue; }
            if (frame < first || (frame - first) % every != 0) continue;
            UI.Drawn.Clear();
            if (t >= over) view.DrawHud(state);
            UI.Drawn.RemoveAll(d => (string)d[0] == "circle" && (float)d[3] > 200); // the map, which would only be a blot here
            Paper.Shoot(camera, frame.ToString("D5"), $"t {t:F2}");
            frames.Add(new { t, count = t < over ? 0 : Mathf.Max(0, go - t) });
        }
        if (wav != null)
        {
            for (int i = 0; i <= 3; i++) Ears.Beep(over + i, i == 3);
            Ears.Write(wav);
            return;
        }
        Paper.End(track.Layout.name);
        File.WriteAllText(Path.Combine(args[1], "film.json"), JsonSerializer.Serialize(new { frames, title = "APEX RUSH" }));
    }
}
