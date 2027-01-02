// Lets two bots play Laser Tag and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Laser;
using Laser.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        if (args[6] == "sounds") { Sounds(args[1]); Paper.End("Laser Tag"); return; }
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int me = GameManager.LocalPlayer = int.Parse(args[4]), seed = int.Parse(args[5]);
        var world = new GameObject("Game").transform;
        new GameObject("Sun"); // Write.cs asks for one
        var view = new LaserView(world);
        var tube = view.Camera.GetComponent<LaserTube>();
        foreach (string what in args.Skip(6))
        {
            if (what == "menu") { Menu(view, tube); continue; }
            var g = new Match();
            var brains = new[] { new Brain(0.6f, seed), new Brain(0.6f, seed + 7) };
            view.Reset(g);
            Laser.Sim.Event? last = null;
            void Frame(bool ready = true)
            {
                view.Before(g);
                last = null;
                g.Step(brains[0].Think(g, 0), brains[1].Think(g, 1));
                foreach (var e in g.Events) { view.Happen(g, e); if (e.Kind != Ev.Foot) last = e; }
                g.Events.Clear();
                Time.deltaTime = Rules.Frame;
                Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
                view.Draw(g, null, 1f, ready, Time.deltaTime);
            }
            bool Seen(Vector3 at) { var v = view.Camera.WorldToViewportPoint(at); return v.z > 0f && v.x > 0.2f && v.x < 0.8f && v.y > 0.1f && v.y < 0.9f && Field.Open(view.Camera.transform.position, at); }
            Player Me() => g.P[me]; Player Other() => g.P[1 - me];
            if (what == "close" || what == "around")
            {
                for (int i = 0; i < 100; i++) Frame(false);
                if (what == "close")
                {
                    Me().At = new Vector3(-13f, 0f, -14f); Other().At = new Vector3(-12.9f, 0f, -11.6f); Me().Yaw = 2f; Me().Pitch = -8f; Other().Yaw = 205f; Other().Pitch = 0f;
                    Me().Speed = Other().Speed = default; view.Before(g);
                    view.Draw(g, null, 1f, true, 0.016f);
                }
            }
            else if (float.TryParse(what, out float at)) while (g.Tick < at * 60f && !g.Over) Frame();
            else
            {
                bool Now() => what switch
                {
                    "tag" => last?.Kind == Ev.Tag && last?.Who == me && Seen(Other().Chest),
                    "shot" => last?.Kind == Ev.Shot && last?.Who == 1 - me && Seen(Other().Chest),
                    "out" => last?.Kind == Ev.Tag && last?.Who != me,
                    "chip" => last?.Kind == Ev.Chip && last?.Who == me,
                    "tower" => last?.Kind == Ev.Tower && last?.Who == me,
                    "low" => Me().Power < 2 && Me().Out <= 0f,
                    "near" => Seen(Other().Chest) && (Me().At - Other().At).magnitude < 5f && Me().Out <= 0f && Other().Out <= 0f,
                    _ => g.Over,
                };
                do Frame(); while (!Now() && !g.Over);
                for (int i = 0; i < (what == "over" ? 40 : what == "out" ? 25 : 2); i++) Frame();
            }
            tube.Forget();
            Paper.Shoot(view.Camera, what, $"{g.Tick / 60f:F1} s, {g.P[0].Score} to {g.P[1].Score}", tube);
        }
        Paper.End("Laser Tag");
    }

    /// <summary>For Art/LaserTag/menu.py: the two of them face to face; then red hits blue; then blue hits red.</summary>
    static void Menu(LaserView view, LaserTube tube)
    {
        var g = new Match();
        Player red = g.P[0], blue = g.P[1];
        // Where nothing is in the way and a bit of everything is behind them
        const float turn = 60f, x = -3f, z = -19f;
        Vector3 into = Player.Way(turn, 0f), right = Player.Way(turn + 90f, 0f), mid = new Vector3(x, 0f, z);
        red.At = mid - right * 1.5f - into * 0.35f; red.Yaw = turn + 80f; red.Pitch = -3f; red.Walked = 0.35f; red.Speed = right * 2.5f;
        blue.At = mid + right * 1.5f + into * 0.35f; blue.Yaw = turn - 100f; blue.Pitch = -1f; blue.Walked = 1.2f; blue.Tall = 1.5f; blue.Speed = into * 2f;
        view.Eye = (mid - into * 5f + Vector3.up * 1.1f, mid + Vector3.up * 1.2f, 46f);
        for (int shot = 0; shot < 3; shot++)
        {
            view.Reset(g);
            view.Draw(g, null, 1f, false, 0.4f);
            if (shot > 0)
            {
                int who = shot - 1;
                var hit = g.P[1 - who].Chest;
                view.Happen(g, new Laser.Sim.Event { Kind = Ev.Shot, Who = who, N = Match.Body, At = hit });
                view.Happen(g, new Laser.Sim.Event { Kind = Ev.Tag, Who = who, At = hit });
                for (int i = 0; i < 4; i++) view.Draw(g, null, 1f, false, 0.016f);
            }
            tube.Forget();
            Paper.Shoot(view.Camera, "menu" + shot, "for the menu", tube);
        }
        view.Eye = null;
    }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(32000); w.Write(64000); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => Write(((Snd)k).ToString(), LaserSounds.Make((Snd)k)));
    }
}
