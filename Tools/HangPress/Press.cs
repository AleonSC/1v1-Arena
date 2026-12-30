// Lets two bots chase each other through Hang Time and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Hang;
using Hang.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Resources.Folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        System.IO.File.Copy(System.IO.Path.Combine(Resources.Folder, "Fonts/Limelight-Regular.ttf"), System.IO.Path.Combine(args[1], "font.ttf"), true);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        var world = new GameObject("Game").transform;
        var chase = new Chase(seed);
        var brains = new[] { new Brain(0.7f, seed), new Brain(0.7f, seed + 7) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var view = new HangView(world, chase, who, seed);
        var hud = new HangHud(who);
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        string after = null;
        int times = 0;
        void Frame(bool open = true)
        {
            for (int i = 0; open && i < 2; i++)
            {
                view.Before(chase);
                chase.Step(brains[0].Think(chase, 0), brains[1].Think(chase, 1));
                foreach (var m in chase.Events) { view.Happen(chase, m); if (m.Kind.ToString() == after) times++; }
                chase.Events.Clear();
            }
            Time.deltaTime = 2f * Rules.Dt;
            Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            view.Draw(chase, 1f, open, Time.deltaTime);
            hud.Update(chase, open, Time.deltaTime);
        }
        void Picture(string name, bool open = true)
        {
            UI.Drawn.Clear();
            hud.Draw(chase, view, open);
            Paper.Shoot(view.Camera, name, $"{chase.Time:F1} s  " + string.Join("  ", chase.P.Select(p => $"{p.Doing} {p.At.y:F0} m {p.Speed.magnitude:F0} m/s")), view.Film);
        }

        if (Environment.GetEnvironmentVariable("HANG_MENU") != null)
        {
            // Both of them by themselves on black and on white, and the avenue without them
            while (chase.Time < float.Parse(args[6])) Frame();
            var all = GameObject.All.Where(g => g.transform.parent == world && g.activeSelf && g != view.Camera.gameObject && g.name != "Sun").ToList();
            var theirs = new[] { new[] { "The Magpie", "Cape" }, new[] { "The Gumshoe", "Coat", "Scarf" } };
            var things = theirs.SelectMany(t => t).Concat(new[] { "Line", "Hold", "Star", "Sparks" }).ToList();
            foreach (var g in all) g.SetActive(!things.Contains(g.name));
            Paper.Shoot(view.Camera, "avenue", "", view.Film);
            var rope = new HangThread(world, HangLook.Paint("HangLine"));
            for (int p = 0; p < 2; p++)
            {
                var person = view.People[p];
                person.Reset(); person.Posed = p == 0 ? HangPose.Kick : HangPose.Gumshoe; person.PosedTurn = p == 0 ? -1.3f : 0.7f; person.PosedUp = p == 0 ? new Vector3(0.7f, 1f, 0f) : new Vector3(-0.12f, 1f, 0f);
                person.Draw(new Flyer(), Vector3.zero, Vector3.one, 1f / 60f, 1f);
                foreach (var g in all) g.SetActive(theirs[p].Contains(g.name));
                rope.Hide();
                if (p == 1) rope.Lay(person.Body.Palm(0), person.Body.Palm(0) + new Vector3(1.6f, 9f, -1f), 0.03f, HangLook.Line[1], 0f);
                var t = view.Camera.transform;
                t.localPosition = new Vector3(0f, 0f, 6.2f); t.localRotation = Quaternion.Euler(0f, 180f, 0f); view.Camera.fieldOfView = 34f;
                foreach (var back in new[] { Color.black, Color.white }) { view.Camera.backgroundColor = back; Paper.Shoot(view.Camera, theirs[p][0].Substring(4) + (back.r == 0f ? "-black" : "-white"), "", view.Film); }
            }
            foreach (var g in all) g.SetActive(false);
            rope.Hide();
            foreach (var back in new[] { Color.black, Color.white }) { view.Camera.backgroundColor = back; Paper.Shoot(view.Camera, back.r == 0f ? "none-black" : "none-white", "", view.Film); }
            Paper.End("Hang Time", true);
            return;
        }

        var wanted = args.Skip(6).ToList();
        if (wanted.Remove("ready")) { for (int i = 0; i < 60; i++) Frame(false); Picture("ready", false); }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (!chase.Over && chase.Time < at) Frame();
            Picture(at.ToString());
        }
        foreach (string w in wanted.Where(w => w.Contains(':') && !w.StartsWith("over:")))
        {
            after = w.Split(':')[0]; times = 0;
            while (!chase.Over && times < int.Parse(w.Split(':')[1])) Frame();
            for (int i = 0; i < 4; i++) Frame();
            Picture(w.Replace(':', '-'));
        }
        after = null;
        foreach (string w in wanted.Where(w => w.StartsWith("over:")))
        {
            while (!chase.Over || chase.Since < float.Parse(w.Split(':')[1])) Frame();
            Picture(w.Replace(':', '-'));
        }
        Paper.End("Hang Time", true);
    }
}
