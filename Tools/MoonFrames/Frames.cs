using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Moon;
using Moon.Sim;
using UnityEngine;

/// <summary>Sets up a few moments of Moonshadow by hand and writes down what its HUD draws over them, for frames.py.</summary>
static class Frames
{
    const float Dt = 1f / 60f;

    sealed class Moment
    {
        public string Name;
        public int Who;
        /// <summary>Changes the state, once, before anything is drawn.</summary>
        public Action<MoonState, Figure, Figure> Is = (s, me, foe) => { };
        /// <summary>What happens, and how long before the picture.</summary>
        public Cue[] Then = new Cue[0];
        public float Ago = 0.3f;
        /// <summary>Halfway to the picture: what is different by then.</summary>
        public Action<MoonState, Figure, Figure> Now = (s, me, foe) => { };
        public Action<MoonView> Seen = v => { };
        /// <summary>What is pressed on the cards, one after the other.</summary>
        public int[] Press = new int[0];
        public bool Pad;
    }

    static Cue Of(CueKind k, int who, Vector3 at = default, Vector3 way = default, float size = 0f) => new Cue { Kind = k, Who = who, At = at, Dir = way, Size = size };

    static readonly Moment[] moments =
    {
        new Moment { Name = "pick", Is = (s, me, foe) => { s.Stage = Stage.Pick; s.Clock = 38f; }, Press = new[] { Controls.Down, Controls.Down, Controls.Right, Controls.Right } },
        new Moment { Name = "weapon", Who = 1, Pad = true, Is = (s, me, foe) => { s.Stage = Stage.Pick; s.Clock = 21f; s.Round = 2; foe.Wins = 1; }, Press = new[] { Controls.Right } },
        new Moment { Name = "ready", Is = (s, me, foe) => { s.Stage = Stage.Pick; s.Clock = 30f; }, Press = new[] { Controls.Down, Controls.Down, Controls.Down, Controls.Action } },
        new Moment { Name = "count", Is = (s, me, foe) => { s.Stage = Stage.Count; s.Clock = 1.62f; s.Round = 2; me.Wins = 1; } },
        new Moment
        {
            Name = "sneak", Is = (s, me, foe) => { me.Sneaking = true; me.AtHand = 100; me.Breath = 0.7f; me.Health = 88f; s.Clock = 150f; },
            Then = new[] { Of(CueKind.Heard, 0, new Vector3(-9f, 0f, 5f), default, 0.8f) },
        },
        new Moment
        {
            Name = "fight", Is = (s, me, foe) => { s.Combat = true; me.Seen = foe.Seen = true; s.Clock = 104f; me.Wins = 1; me.Health = 71f; foe.Health = 80f; me.Flow = 2; me.Left[0] = 3; me.Filling[0] = 3f; me.Left[1] = 0; me.Filling[1] = 2.4f; me.Cool = 4.6f; me.Guard = 0.62f; me.Breath = 0.45f; },
            Now = (s, me, foe) => { me.Health = 54f; foe.Health = 47f; foe.Guard = 0.4f; me.Flow = 3; }, Ago = 0.3f, Seen = v => v.Rival = new Vector3(0.35f, 0.62f, 4.6f),
            Then = new[] { Of(CueKind.Hit, 0, default, new Vector3(-1f, 0f, 0.4f)), Of(CueKind.Parry, 0), Of(CueKind.HeavyHit, 1) },
        },
        new Moment { Name = "kill", Is = (s, me, foe) => { me.CanKill = true; foe.Seen = true; me.Sneaking = true; s.Clock = 122f; } },
        new Moment
        {
            Name = "stunned", Pad = true, Is = (s, me, foe) => { s.Combat = true; me.Seen = foe.Seen = true; me.Act = Act.Broken; me.Stun = 1.3f; me.ActFor = 0.4f; me.Shaken = 2; me.Guard = 0f; me.Health = 22f; me.Poison = 3f; foe.Wins = 1; s.Clock = 40f; s.Marked = true; me.Kit = new Kit { Weapon = Weapon.Sai, Ability = Ability.Shadow, First = Tool.Blowpipe, Second = Tool.Double }; me.Left[0] = 3; me.Left[1] = 1; },
            Then = new[] { Of(CueKind.Break, 0) }, Ago = 0.5f,
        },
        new Moment { Name = "won", Is = (s, me, foe) => { s.Stage = Stage.End; s.Clock = 2f; s.RoundWinner = 0; me.Wins = 1; }, Then = new[] { Of(CueKind.Kill, 0) } },
        new Moment { Name = "lost", Is = (s, me, foe) => { s.Stage = Stage.Over; s.Clock = 3f; s.RoundWinner = s.Winner = 1; me.Wins = 1; foe.Wins = 2; } },
        new Moment { Name = "draw", Is = (s, me, foe) => { s.Stage = Stage.End; s.Clock = 3f; s.RoundWinner = -1; } },
    };

    static void Main(string[] args)
    {
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var m in moments)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(m.Name)) continue;
            GameManager.Who = m.Who; Controls.OnPad = m.Pad; Controls.Pressed = -1;
            var hud = new MoonHud(new MoonAudio()); var view = new MoonView();
            var s = new MoonState { Stage = Stage.Fight, Clock = 170f, Pace = 1f };
            foreach (var f in s.Ninjas)
            {
                f.Kit = new Kit { Weapon = Weapon.Katana, Ability = Ability.Blink, First = Tool.Kunai, Second = Tool.Hook };
                for (int i = 0; i < 2; i++) f.Left[i] = Rules.Carried(f.Kit[i]);
            }
            Figure me = s.Ninjas[m.Who], foe = s.Ninjas[1 - m.Who];
            m.Is(s, me, foe); m.Seen(view);
            float t = Time.time = Time.unscaledTime = 12.02f;
            void Step() { UI.Begin(); hud.Tick(s, Dt); GUI.Shown.Clear(); UI.Begin(); hud.Draw(s, view); Time.time = Time.unscaledTime = t += Dt; Time.deltaTime = Dt; Time.frameCount++; }
            for (int i = 0; i < 60; i++) Step();
            foreach (int key in m.Press) { Controls.Pressed = key; Step(); Controls.Pressed = -1; Step(); }
            foreach (var c in m.Then) hud.React(s, c);
            m.Now(s, me, foe);
            for (float n = 0f; n < m.Ago; n += Dt) Step();
            File.WriteAllText(Path.Combine(to, m.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
        }
        File.WriteAllText(Path.Combine(to, "pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { name = p.name, w = p.width, h = p.height, px = p.name != null && p.name.StartsWith("Moonshadow/") ? "" : Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
    }
}
