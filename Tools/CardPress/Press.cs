// Writes down the window of every game: as each of its roles, and with hard mode on. See press.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

public static class WindowPress
{
    public static void Main(string[] args)
    {
        foreach (var pair in JsonSerializer.Deserialize<Dictionary<string, float>>(File.ReadAllText(Path.Combine(args[0], "letters.json")))) UI.Wide[pair.Key[0]] = pair.Value;
        var all = new List<object>();
        foreach (var (type, role) in Games.All)
        {
            var windows = new List<object>();
            var info = ((Scenario)Activator.CreateInstance(type)).Briefing;
            for (int side = 0; side < (role == null ? 1 : 2); side++)
            {
                var game = (Scenario)Activator.CreateInstance(type);
                if (role != null) type.GetField(role, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(game, side);
                string name = "";
                if (role != null) { name = Regex.Match(game.Briefing.Goal, ">(.*?)<").Groups[1].Value; }
                windows.Add(One(game, type.Name == "Handoff", false, name));
                if (info.HardMode != "") windows.Add(One(game, false, true, "Hard mode"));
            }
            var g = (Scenario)Activator.CreateInstance(type);
            all.Add(new { type = type.Name, title = g.Title, windows });
        }
        File.WriteAllText(Path.Combine(args[0], "windows.json"), JsonSerializer.Serialize(all));
    }

    /// <summary>With the tab of the keyboard open, and with that of the controller.</summary>
    static object One(Scenario game, bool wild, bool hard, string name)
    {
        var tabs = new object[2];
        for (int i = 0; i < 2; i++) { Controls.OnPad = i == 1; tabs[i] = Tab(game, wild, hard); }
        return new { name, tabs };
    }

    static object Tab(Scenario game, bool wild, bool hard)
    {
        UI.Shapes.Clear(); UI.Texts.Clear(); UI.Pictures.Clear(); UI.Clicks.Clear();
        new GameManager().Press(game, wild, hard);
        // A headline is drawn many times over, for its edge: only the last of them is there to be read
        var t = UI.Texts;
        for (int i = 0; i + 1 < t.Count; i++) t[i].Ghost = t[i].Block && t[i + 1].Block && t[i].Said == t[i + 1].Said && t[i].Size == t[i + 1].Size;
        var p = GameManager.Picture;
        var texts = t.ConvertAll(x => new { html = x.Html, x = x.X, y = x.Y, w = x.W, h = x.H, size = x.Size, line = x.Line, color = UI.Hex(x.Color), align = x.Align.ToString(), block = x.Block, ghost = x.Ghost });
        return new { clicks = UI.Clicks.ConvertAll(r => new[] { r.x, r.y, r.width, r.height }), shapes = UI.Shapes.ToString(), texts, pictures = UI.Pictures.ConvertAll(q => new { box = new[] { q.Box.x, q.Box.y, q.Box.width, q.Box.height }, q.Name, at = q.Part.x, count = Math.Round(1f / q.Part.width) }), picture = new[] { p.x, p.y, p.width, p.height } };
    }
}
