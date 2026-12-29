// Runs a race of Apex Rush and writes down what its view shows at some moments, for press.js.
//   dotnet run -c Release -- <circuit 0-4> <folder> <width> <height> <who looks: 0, 1, -1 both> <seconds, or lane:metres> ...
using System;
using System.Collections.Generic;
using System.Linq;
using Racing;
using Racing.Sim;
using UnityEngine;

static class Press
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var track = Track.Of(int.Parse(args[0]));
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        GameManager.Who = int.Parse(args[4]);
        var wanted = args.Skip(5).ToList();
        Paper.Begin(args[1]);

        var clock = System.Diagnostics.Stopwatch.StartNew();
        var race = new Race(track, 1f, 77);
        race.Computer[0] = race.Computer[1] = true;
        var view = new RaceView(new GameObject("Race").transform, track);
        Console.WriteLine($"{track.Layout.name}: built in {clock.ElapsedMilliseconds} ms");
        var trails = GameObject.All.SelectMany(g => g.Parts).OfType<TrailRenderer>().ToList();
        foreach (var camera in Cameras()) camera.rect = GameManager.ViewportFor(camera.GetComponent<PlayerView>().Player) ?? camera.rect;
        var now = new RaceState();
        const float dt = 1f / 60f;
        float t = 0;
        void Frame()
        {
            for (int k = 0; k < 2; k++) race.Step(new CarInput[Race.Players]);
            Time.time = Time.unscaledTime = t;
            now.Take(race, 1, 1);
            view.Update(now, dt);
            foreach (var trail in trails) trail.Follow(t);
            t += dt;
        }
        void Picture(string name)
        {
            CarPose me = race.Cars[Math.Max(0, GameManager.Who)].pose;
            UI.Drawn.Clear();
            view.DrawHud(now);
            foreach (var camera in Cameras())
            {
                int who = camera.GetComponent<PlayerView>().Player;
                if (GameManager.ViewportFor(who).HasValue) Paper.Shoot(camera, name + (GameManager.Who < 0 ? "-" + who : ""), $"t {t:F1} lane {me.lane} s {track.Wrap(me.progress):F0}");
            }
        }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (t < at) Frame();
            Picture(at.ToString());
        }
        // Everyone put down a little before a place, on their way through it.
        foreach (string w in wanted.Where(w => w.Contains(':')))
        {
            int lane = int.Parse(w.Split(':')[0]);
            float s = float.Parse(w.Split(':')[1]);
            for (int i = 0; i < Race.CarCount; i++)
            {
                Car car = race.Cars[i];
                car.pose = car.previous = new CarPose { lane = lane, progress = s - 50 + (i + 1) / 2 * 15 + i % 2 * 5, x = (i % 2 * 2 - 1) * (lane == 0 ? 4f : 2.1f) };
                car.along = 75;
                car.side = car.verticalSpeed = car.stall = car.tumble = 0;
                car.airborne = false;
            }
            foreach (var trail in trails) trail.Clear();
            for (int n = 0; n < 45; n++) Frame();
            Picture(w.Replace(':', '-'));
        }
        Paper.End(track.Layout.name);
    }

    static List<Camera> Cameras() => GameObject.All.SelectMany(g => g.Parts).OfType<Camera>().ToList();
}
