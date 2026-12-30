using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Siege;
using Siege.Sim;
using UnityEngine;

/// <summary>Plays Castle Siege up to a few moments, and writes down what its HUD draws over them, for frames.py. With "test" it goes through what the bar does instead.</summary>
static class Frames
{
    const float Dt = 1f / 60f;

    /// <summary>A battle of two computers, and somebody's hand in it.</summary>
    sealed class Scene
    {
        public readonly SiegeState State = new SiegeState();
        public readonly SiegeView View = new SiegeView();
        public readonly SiegeHand Hand;
        public readonly List<Order> Sent = new List<Order>();
        public Vector2 Mouse = new Vector2(0f, 0.1f);

        public Scene(float time, int side)
        {
            var b = new Battle(0, 8);
            var both = new[] { new Commander(b, 0, 0.9f, 10), new Commander(b, 1, 0.9f, 9) };
            while (b.Time < time && b.Winner < 0) { foreach (var c in both) c.Think(Battle.Step); b.Tick(); }
            State.Take(b, 1f);
            State.Time = time; // it may have been over before
            Time.time = Time.unscaledTime = time;
            Hand = new SiegeHand(side, o => { Sent.Add(o); return Trouble.None; });
            if (State.AtWar) View.Camera.All(); else View.Camera.Home(side);
            View.Camera.Jump(); View.Camera.Update(0f);
            Do();
        }

        /// <summary>One frame with these keys, the mouse where it was left.</summary>
        public void Do(HandInput input = default)
        {
            input.HasMouse = !Controls.OnPad; input.Mouse = Mouse;
            Controls.Next = input;
            Time.unscaledTime = Time.time += Dt;
            Hand.Update(State, View, Dt, true);
        }
        public void Tab(int tab) { while (Hand.Tab != tab) Do(new HandInput { Step = 1 }); }
        public void Key(int digit) { Do(new HandInput { Digit = digit }); Do(); }
        /// <summary>The mouse to a spot of UI's screen, or of the battlefield.</summary>
        public void To(Vector2 screen) { Mouse = new Vector2((screen.x - UI.W / 2f) / UI.H, 0.5f - screen.y / UI.H); Do(); }
        public void ToField(Vector2 at) => To(View.Camera.ToScreen(at));
        public void Press() => Do(new HandInput { Hold = true });
        public void Click() { Press(); Do(); }
        public Vector2 Card(int tab, int place) { for (float y = 0f; y < UI.H; y += 4f) for (float x = 0f; x < UI.W; x += 8f) if (SiegeHud.ToolAt(tab, new Vector2(x, y)) == Tool.Tabs[tab].Tools[place]) return new Vector2(x + 30f, y + 30f); throw new Exception("no card"); }
        public Vector2 TabSpot(int tab) { for (float y = 0f; y < UI.H; y += 4f) for (float x = 0f; x < UI.W; x += 8f) if (SiegeHud.TabAt(new Vector2(x, y)) == tab) return new Vector2(x + 20f, y + 10f); throw new Exception("no tab"); }
        public int Weapon(Kind kind) => State.Engines.First(e => e.Side == Hand.Side && e.Kind == kind && e.Built >= 1f).Id;
        public Vector2 Where(int weapon) { State.Find(weapon, out var e); return e.Middle; }
    }

    static readonly (string Name, float Time, int Side, bool Pad, Action<Scene> Then)[] moments =
    {
        ("build", 28f, 0, false, s => { s.ToField(Field.Spot(0, 6, 1)); s.Press(); s.Mouse += new Vector2(0.1f, 0f); for (int i = 0; i < 90; i++) s.Press(); }),
        ("build-start", 1f, 0, false, s => s.To(s.Card(0, 1))),
        ("build-weapons", 28f, 0, false, s => { s.Tab(1); s.Key(3); s.To(s.Card(1, 1)); }),
        ("build-workshop", 28f, 0, false, s => { s.Tab(2); s.To(s.TabSpot(1)); }),
        ("build-troops", 28f, 0, false, s => { s.Tab(3); s.To(s.Card(3, 0)); }),
        ("build-last", 36.5f, 0, false, s => { }),
        ("build-repair", 28f, 0, false, s => { s.Key(3); var w = s.State.Walls.First(x => x.Side == 0 && x.Held); s.ToField((w.A + w.B) / 2f); }),
        ("war", 162f, 0, false, s => { s.ToField(s.Where(s.Weapon(Kind.Catapult))); s.Click(); s.Tab(3); s.Mouse += new Vector2(0.2f, 0.1f); s.Do(); }),
        ("war-start", 41f, 0, false, s => { }),
        ("war-blue", 162f, 1, false, s => s.Tab(3)),
        ("war-pad", 162f, 0, true, s => { s.Tab(1); s.Do(new HandInput { Cross = 1 }); }),
        ("war-end", 293f, 0, false, s => s.Tab(2)),
    };

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        if (args[0] == "test") { Test(); return; }
        string to = args[0];
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        foreach (var m in moments)
        {
            if (args.Length > 3 && !args.Skip(3).Contains(m.Name)) continue;
            Controls.OnPad = m.Pad;
            UI.Begin();
            var s = new Scene(m.Time, m.Side);
            m.Then(s);
            Event.current.type = EventType.Repaint;
            for (int i = 0; i < 2; i++) { UI.Begin(); GUI.Shown.Clear(); SiegeHud.Draw(s.State, s.View.Camera, new List<SiegeHand> { s.Hand }); }
            File.WriteAllText(Path.Combine(to, m.Name + ".json"), "[" + string.Join(",\n", GUI.Shown) + "]");
            File.WriteAllText(Path.Combine(to, m.Name + ".pictures.json"), JsonSerializer.Serialize(GUI.Pictures.Select(p => new { name = p.name, w = p.width, h = p.height, px = Convert.ToBase64String(p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray()) })));
        }
    }

    // ---------------------------------------------------------------- what the bar does

    static int wrong;
    static void Is(string what, bool so) { Console.WriteLine((so ? "  ok     " : "  WRONG  ") + what); if (!so) wrong++; }

    static void Test()
    {
        UI.Begin();
        Is("every tool is on one tab", Enumerable.Range(0, Tool.All.Length).All(t => Tool.Tabs.Sum(tab => tab.Tools.Count(x => x == t)) == 1));

        var s = new Scene(28f, 0); var h = s.Hand;
        s.Key(2); Is("2 is stone", h.Tab == 0 && h.Tool.Name == "Stone");
        s.Do(new HandInput { Step = 1 }); Is("E opens the next tab and leaves the tool in hand", h.Tab == 1 && h.Tool.Name == "Stone");
        s.Key(4); Is("4 there is the fire pots", h.Tool.Name == "Fire pots");
        s.Do(new HandInput { Step = -1 }); s.Do(new HandInput { Step = -1 }); Is("Q goes round", h.Tab == 3);
        s.Key(4); Is("4 is nothing among the troops", h.Tool.Name == "Fire pots" && s.Sent.Count == 0);
        s.Key(1); Is("no troops in the truce", h.Said == "Wait for the horn" && s.Sent.Count == 0);
        s.Do(new HandInput { Cancel = true }); Is("cancel goes back to timber and its tab", h.Tab == 0 && h.Picked == 0);
        s.To(s.TabSpot(2)); s.Click(); Is("a click opens a tab", h.Tab == 2 && h.Picked == 0);
        s.To(s.Card(2, 2)); s.Click(); Is("a click picks a tool", h.Tool.Name == "Mint");
        s.Tab(0); s.Key(1);
        var gap = (s.Card(0, 0) + s.Card(0, 1)) / 2f; for (; SiegeHud.ToolAt(0, gap) >= 0; gap.x += 2f) { }
        s.To(gap); s.Press(); Is("between the buttons nothing is built", h.OnBar && !h.Dragging && h.Picked == 0); s.Do();
        s.ToField(Field.Spot(0, 6, 0)); s.Press(); Is("on the field it is", h.Dragging); s.Do(new HandInput { Cancel = true });

        s = new Scene(162f, 0); h = s.Hand; int gun = s.Weapon(Kind.Catapult);
        for (int p = 0; p < 2; p++) for (int t = 0; t < 3; t++) s.State.Wait[p * 3 + t] = 0f;
        s.State.Gold[0] = 500f;
        s.ToField(s.Where(gun)); s.Click(); Is("a click takes a weapon in hand", h.Weapon == gun);
        s.Tab(3); Is("it stays there on another tab", h.Weapon == gun);
        s.Key(1); Is("and when troops go", h.Weapon == gun && s.Sent.Count == 1);
        s.To(s.Card(3, 2)); s.Click(); Is("by a click too", h.Weapon == gun && s.Sent.Count == 2);
        s.To(s.TabSpot(0)); s.Click(); Is("a click on a tab doesn't fire", h.Weapon == gun && h.Tab == 0 && s.Sent.Count == 2);
        s.ToField(new Vector2(0f, 14f)); s.Click(); Is("a click on the field does", s.Sent.Count == 3);
        s.Do(new HandInput { Cross = 1 }); Is("the d-pad starts with a tab's first tool", h.Weapon == 0 && h.Picked == 0);
        s.Do(new HandInput { Cross = -1 }); Is("and goes round", h.Tool.Name == "Tear down");
        s.Tab(3); s.Do(new HandInput { Cross = -1 }); Is("it picks troops without sending them", h.Tool.Name == "Ram" && s.Sent.Count == 3);
        s.ToField(Field.Spot(0, 6, 5)); s.Click(); Is("a press on the field sends them", s.Sent.Count == 4);
        s.ToField(s.Where(gun)); s.Do(new HandInput { Cancel = true }); s.Press(); s.Mouse = new Vector2(0f, -0.45f); s.Press();
        Is("pulled over the bar", h.OnBar && h.Weapon == gun); s.Do(); Is("letting go there fires", s.Sent.Count == 5);

        Console.WriteLine(wrong == 0 ? "All as it should be." : wrong + " wrong.");
        Environment.Exit(wrong == 0 ? 0 : 1);
    }
}
