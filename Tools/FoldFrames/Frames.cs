using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Fold;
using Fold.Sim;
using UnityEngine;

/// <summary>Plays rounds of Updraft up to a few moments and writes down what its HUD draws over them, for frames.py.</summary>
static class Frames
{
    const float Dt = 1f / 60f;
    static readonly Design Arrow = new Design { Paper = 1, Wings = 5, Nose = 4, Flaps = 3, Tilt = 3, Fins = 1 }, Glider = new Design { Paper = 2, Wings = 7, Nose = 5, Flaps = 2, Tilt = 4, Fins = 2 },
        Dart = new Design { Paper = 0, Wings = 0, Nose = 1, Flaps = 1, Tilt = 1, Fins = 0 }, Odd = new Design { Paper = 2, Wings = 8, Nose = 8, Flaps = 8, Tilt = 6, Fins = 4 };

    sealed class Moment
    {
        public string Name;
        public int Who, Watched = -1, Row = (int)Knob.Flaps;
        public Design One = Arrow, Two = Glider;
        public bool Pad, Quick, Ready, Late, Down;
        /// <summary>How long after the throw, in seconds: less than 0 is before it. Score: after the scores have begun.</summary>
        public float Flown = float.NaN, Score = float.NaN;
        /// <summary>Player 1 blows this often.</summary>
        public int Gusts;
        public Action<FoldHud, Game> Then = (h, g) => { };
    }

    static readonly Moment[] moments =
    {
        new Moment { Name = "fold" }, new Moment { Name = "fold-dart", One = Dart, Row = (int)Knob.Nose, Quick = true, Pad = true }, new Moment { Name = "fold-glider", One = Odd, Row = (int)Knob.Fins },
        new Moment { Name = "fold-blue", Who = 1, Row = (int)Knob.Paper }, new Moment { Name = "fold-ready", Ready = true, Row = (int)Knob.Wings },
        new Moment { Name = "aim", Flown = -0.6f }, new Moment { Name = "aim-shaking", Flown = -0.02f, Late = true, Pad = true },
        new Moment { Name = "fly-start", Flown = 1.4f }, new Moment { Name = "fly", Flown = 11f, Gusts = 2, Then = (h, g) => h.React(g, new Fold.Sim.Moment { Kind = Happening.Loop, Who = 0, What = 1 }) },
        new Moment { Name = "fly-rival", Flown = 14f, Watched = 1, Gusts = 1, Pad = true }, new Moment { Name = "fly-down", Flown = 1f, Down = true },
        new Moment { Name = "scores-early", Score = 2.1f }, new Moment { Name = "scores", Score = 6.4f }, new Moment { Name = "scores-blue", Score = 6.4f, One = Dart, Who = 1 },
    };

    static void Main(string[] args)
    {
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var m in moments)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(m.Name)) continue;
            Controls.OnPad = m.Pad;
            float t = Time.time = Time.unscaledTime = 12.02f;
            var game = new Game(7); var hud = new FoldHud(m.Who); var view = new FoldView { Watched = m.Watched < 0 ? m.Who : m.Watched };
            void Step(Pad one, Pad two)
            {
                for (int i = 0; i < 4; i++) { game.Step(one, two); Follower.Hold(ref one); Follower.Hold(ref two); }
                foreach (var e in game.Moments) hud.React(game, e);
                game.Moments.Clear();
                hud.Update(game, Dt);
                Time.time = Time.unscaledTime = t += Dt; Time.deltaTime = Dt; Time.frameCount++;
            }
            void For(float seconds, Pad pad = default) { for (float n = 0f; n < seconds; n += Dt) { Step(pad, pad); Follower.Hold(ref pad); } }

            game.Seats[0].Design = m.One; game.Seats[1].Design = m.Two;
            game.Seats[0].Row = game.Seats[1].Row = m.Row;
            For(m.Quick ? 0.06f : 2f);
            bool air = !float.IsNaN(m.Flown), score = !float.IsNaN(m.Score);
            if (m.Ready) { Step(new Pad { Act = true }, default); For(0.4f); }
            if (air || score)
            {
                For(1f, new Pad { Act = true });
                For(Rules.ThrowDeaf + 1.2f);
                float held = m.Late ? 2.1f : 0.85f;
                For(held + (air ? Mathf.Min(0f, m.Flown) : 0f), new Pad { Hold = true });
                if (score || m.Flown > 0f)
                {
                    for (int i = 0; i < m.Gusts; i++) { For(1.2f); Step(new Pad { Blow = Vector2.up }, new Pad { Blow = Vector2.right }); }
                    for (float n = m.Gusts * 1.2f; score ? game.Phase != Phase.Tally : m.Down ? game.Planes[0].State != State.Down : n < m.Flown; n += Dt) Step(default, default);
                    if (score) For(m.Score);
                    m.Then(hud, game);
                    if (air) For(0.25f);
                }
            }
            view.Look(game);
            // Twice: what is made the first time is there the second time.
            for (int i = 0; i < 2; i++) { UI.Begin(); GUI.Shown.Clear(); hud.Draw(game, view); }
            File.WriteAllText(Path.Combine(to, m.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
            // The pictures of this one: the next has another plane.
            File.WriteAllText(Path.Combine(to, m.Name + ".pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { w = p.width, h = p.height, px = Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
            Console.WriteLine($"{m.Name}: {game.Phase}, {GUI.Shown.Count} pieces, trial scores {game.Score(0).Total} and {game.Score(1).Total}");
        }
    }
}
