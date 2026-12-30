using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TrafficStop;
using TrafficStop.Sim;
using UnityEngine;

/// <summary>Sets up a few moments of Probable Cause by hand and writes down what its HUD draws over them, for frames.py.</summary>
static class Frames
{
    const float Dt = 1f / 60f;
    const int All = (1 << Rules.Pieces) - 1;

    sealed class Shot
    {
        public string Name;
        public bool Cop, Pad;
        /// <summary>Changes the state, once, before anything is drawn.</summary>
        public Action<CauseState, Driver, Officer> Is = (s, d, o) => { };
        /// <summary>What has just happened, 0.4 seconds before the picture.</summary>
        public (Happening Kind, float What)[] Then = new (Happening, float)[0];
    }

    /// <summary>In the middle of a question, with a few gone and a few put away.</summary>
    static void Talking(CauseState s)
    {
        s.Phase = Phase.Stop; s.Since = 40f; s.Clock = 108f; s.WindowsDown = true; s.Suspicion = 0.42f;
        s.Gone = 3; s.Loose = 0; s.Inside[Car.Glovebox] = 2; s.Inside[Car.Armrest] = 1; s.Inside[Car.Soda] = 1; s.Driver.Holding = true;
        s.Step = Step.Answer; s.Topic = 3; s.Answered = 1; s.AnswerLeft = 5.2f; s.Options[0] = 1; s.Options[1] = 2; s.Options[2] = 4;
    }

    static readonly Shot[] shots =
    {
        new Shot { Name = "hide", Is = (s, d, o) => { s.Loose = All & ~7; s.Inside[Car.Glovebox] = 2; d.Holding = true; d.Aim = Car.Glovebox; d.Yaw = 38f; d.Pitch = -18f; s.Clock = 27f; }, Then = new[] { (Happening.Stashed, (float)Car.Glovebox) } },
        new Shot { Name = "hide-ready", Is = (s, d, o) => { s.Inside[Car.Glovebox] = 3; s.Inside[Car.Armrest] = 3; s.Inside[Car.CoolBox] = 2; s.DriverReady = true; s.Clock = 9f; } },
        new Shot { Name = "pick", Cop = true, Is = (s, d, o) => { s.Loose = All; s.Clock = 38f; s.Tool = Tool.Crowbar; } },
        new Shot { Name = "pick-ready", Cop = true, Pad = true, Is = (s, d, o) => { s.Loose = All; s.Clock = 20f; s.Tool = Tool.Dog; s.OfficerReady = true; } },
        new Shot { Name = "driver", Is = (s, d, o) => { Talking(s); s.Watching = 0.8f; d.Yaw = -15f; } },
        new Shot { Name = "driver-pad", Pad = true, Is = (s, d, o) => { Talking(s); s.Watching = 0.8f; s.Stalled = true; d.LooksLeft = 1; d.LookWait = 6f; d.Low = 1f; } },
        new Shot { Name = "driver-seen", Is = (s, d, o) => { Talking(s); s.Watching = 1f; s.Sure = 0.6f; d.Yaw = -70f; s.Loose = 1 << 3; s.Inside[Car.Soda] = 0; } },
        new Shot { Name = "driver-free", Is = (s, d, o) => { Talking(s); s.Interrupted = true; s.Trouble = Nuisance.Radio; d.Yaw = 78f; d.Aim = StopSim.OutAim; }, Then = new[] { (Happening.Trouble, (float)Nuisance.Radio) } },
        new Shot { Name = "driver-out", Is = (s, d, o) => { Talking(s); s.Step = Step.Papers; d.Holding = false; s.Inside[Car.Soda] = 2; d.Aim = Car.Soda; d.Yaw = 30f; d.Pitch = -35f; o.At = new Vector2(-1.5f, -6f); } },
        new Shot { Name = "settle", Is = (s, d, o) => { Talking(s); s.Phase = Phase.Look; s.LookFor = 0.6f; }, Then = new[] { (Happening.LookBegins, 0f) } },
        new Shot { Name = "nerves", Is = (s, d, o) => { Talking(s); d.Holding = false; s.Phase = Phase.Look; s.LookFor = 5f; s.Budget = 1; d.Beat = 0.28f; d.BeatLasts = 0.8f; d.Nerve = 0.6f; } },
        new Shot { Name = "flinch", Is = (s, d, o) => { Talking(s); d.Holding = false; s.Phase = Phase.Look; s.LookFor = 8f; s.Budget = 0; d.Beat = 0.5f; d.BeatLasts = 0.63f; d.Nerve = 0.2f; d.Flinching = 1.2f; } },
        new Shot { Name = "ask", Cop = true, Is = (s, d, o) => { Talking(s); s.Step = Step.Ask; s.Reach = Reach.Ask; o.At = new Vector2(-1.4f, 0.1f); } },
        new Shot { Name = "ask-far", Cop = true, Is = (s, d, o) => { Talking(s); s.Since = 4f; s.Step = Step.Ask; s.Answered = 0; o.At = new Vector2(-1.8f, -4f); o.Yaw = 180f; o.PressWait = 9f; o.SlapWait = 5f; }, Then = new[] { (Happening.PulledOver, 0f) } },
        new Shot { Name = "spotted", Cop = true, Is = (s, d, o) => { Talking(s); s.Thinking = true; s.CanPress = true; s.Sure = 0.6f; s.Suspicion = 0.86f; o.At = new Vector2(-1.3f, 0.1f); }, Then = new[] { (Happening.Spotted, 0f) } },
        new Shot { Name = "radio", Cop = true, Is = (s, d, o) => { Talking(s); s.Trouble = Nuisance.Radio; s.TroubleFor = 3f; s.CodeLong = 6; s.CodeAt = 2; for (int i = 0; i < 6; i++) s.Code[i] = (i * 3 + 1) % 4; } },
        new Shot { Name = "radio-pad", Cop = true, Pad = true, Is = (s, d, o) => { Talking(s); s.Trouble = Nuisance.Radio; s.TroubleFor = 6f; s.CodeLong = 4; s.CodeAt = 0; for (int i = 0; i < 4; i++) s.Code[i] = i; } },
        new Shot { Name = "hat", Cop = true, Is = (s, d, o) => { Talking(s); s.Trouble = Nuisance.Hat; o.HatOff = true; s.HatAt = new Vector2(-2.4f, 3f); o.At = new Vector2(-1.8f, 0f); } },
        new Shot { Name = "siren", Cop = true, Is = (s, d, o) => { Talking(s); s.Trouble = Nuisance.Siren; s.Reach = Reach.Switch; o.Progress = 0.5f; } },
        new Shot { Name = "papers", Cop = true, Is = (s, d, o) => { Talking(s); s.Step = Step.Papers; s.Answered = 2; o.At = new Vector2(-1.6f, -1f); }, Then = new[] { (Happening.Right, 0f) } },
        new Shot { Name = "glare", Cop = true, Is = (s, d, o) => { Talking(s); s.Trouble = Nuisance.Truck; s.TroubleFor = 1f; } },
        new Shot { Name = "away", Cop = true, Is = (s, d, o) => { Talking(s); o.LookAway = 1f; }, Then = new[] { (Happening.LookThere, 0f) } },
        new Shot { Name = "look", Cop = true, Is = (s, d, o) => { Talking(s); s.Phase = Phase.Look; s.LookFor = 5f; s.Budget = 1; s.SniffSaid = 1; o.Aim = Car.Radio; o.Progress = 0.4f; o.Lean = new Vector2(0.5f, 0f); s.Warm = 0.8f; }, Then = new[] { (Happening.Flinch, 0f) } },
        new Shot { Name = "look-open", Cop = true, Pad = true, Is = (s, d, o) => { Talking(s); s.Phase = Phase.Look; s.LookFor = 3f; s.Budget = 2; s.SniffSaid = -1; o.Aim = Car.UnderTheirs; o.Lean = new Vector2(0.5f, 0f); } },
        new Shot { Name = "won", Is = (s, d, o) => { Talking(s); s.Outcome = 2; s.Ending = Ending.AllGone; } },
        new Shot { Name = "lost", Is = (s, d, o) => { Talking(s); s.Outcome = 1; s.Ending = Ending.PlainSight; } },
        new Shot { Name = "caught", Cop = true, Is = (s, d, o) => { Talking(s); s.Outcome = 1; s.Ending = Ending.RedHanded; } },
    };

    static void Main(string[] args)
    {
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var shot in shots)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(shot.Name)) continue;
            GameManager.Who = shot.Cop ? 1 : 0; Controls.OnPad = shot.Pad;
            var s = new CauseState { Cop = 1, Pace = 1f };
            for (int i = 0; i < s.Story.Length; i++) s.Story[i] = (i * 2 + 1) % Talk.Topics[i].Answers.Length;
            s.Officer.At = new Vector2(-1.4f, 0.3f); s.Officer.Yaw = 80f; s.Officer.Pitch = -12f;
            shot.Is(s, s.Driver, s.Officer);
            var hud = new CauseHud((int player, Vector3 at, out Vector2 where) =>
            {
                bool cop = player == s.Cop;
                var eye = cop ? s.Officer.Eye : Car.EyeAt(s.Driver.Yaw);
                Vector3 way = cop ? StopSim.Way(s.Officer.Yaw, s.Officer.Pitch) : StopSim.Way(s.Driver.Yaw, s.Driver.Pitch);
                var right = Vector3.Cross(Vector3.up, way).normalized; var up = Vector3.Cross(way, right); var off = at - eye;
                float z = Vector3.Dot(off, way), half = Mathf.Tan(32f * Mathf.Deg2Rad), k = 0.5f / (z * half);
                where = new Vector2(0.5f + Vector3.Dot(off, right) * k * Screen.height / Screen.width, 0.5f - Vector3.Dot(off, up) * k);
                return z > 0f;
            });
            float t = Time.time = Time.unscaledTime = 12.02f;
            void Step() { GUI.Shown.Clear(); UI.Begin(); hud.Draw(s, s.Outcome == 0 ? 0f : 2f); Time.time = Time.unscaledTime = t += Dt; Time.deltaTime = Dt; Time.frameCount++; }
            for (int i = 0; i < 60; i++) Step();
            foreach (var (kind, what) in shot.Then) hud.React(s, new Moment { Kind = kind, What = what });
            for (int i = 0; i < 24; i++) Step();
            File.WriteAllText(Path.Combine(to, shot.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
        }
        File.WriteAllText(Path.Combine(to, "pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { w = p.width, h = p.height, px = Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
    }
}
