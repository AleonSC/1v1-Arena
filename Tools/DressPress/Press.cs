// Lets two bots fight Dress Code, as often as it takes, and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Robed;
using Robed.Sim;
using UnityEngine;

static class Pictures
{
    static string into;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(into = args[1]);
        Resources.Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources"));
        Resources.Pictures = Read;
        foreach (var (font, name) in new[] { ("SairaCondensed-SemiBold", "font.ttf"), ("Tektur-ExtraBold", "font2.ttf") }) File.Copy(Path.Combine(Resources.Folder, "Fonts", font + ".ttf"), Path.Combine(into, name), true);
        DressType.Plain = new Letters(Path.Combine(into, "font.ttf")); DressType.Big = new Letters(Path.Combine(into, "font2.ttf"));
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        int who = int.Parse(args[4]), seed = int.Parse(args[5]);
        NetSession.Watching = who < 0;
        int me = GameManager.LocalPlayer = Math.Max(who, 0);
        Controls.OnPad = Environment.GetEnvironmentVariable("DRESS_PAD") != null;
        var robes = (Environment.GetEnvironmentVariable("DRESS_ROBES") ?? "0,1").Split(',').Select(int.Parse).ToArray();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Game g = null; Brain[] brains = null;
        void New() { g = new Game(seed); g.P[0].Robe = robes[0]; g.P[1].Robe = robes[1]; brains = new[] { new Brain(0.75f, seed), new Brain(0.75f, seed + 7) }; }
        New();
        var view = new DressView(new GameObject("Game").transform);
        var hud = new DressHud(); var hands = new Reflexes { Robe = robes[me] };
        view.Reset(g); hud.Reset();
        Console.WriteLine($"built in {clock.ElapsedMilliseconds} ms");
        string after = null; int times = 0, frames = 0; double slow = 0;

        void Show()
        {
            Time.deltaTime = Rules.Frame; Time.time = Time.unscaledTime = Time.time + Time.deltaTime;
            clock.Restart();
            view.Draw(g, 1f, true, Time.deltaTime);
            hud.Update(g, view, Time.deltaTime);
            slow += clock.Elapsed.TotalMilliseconds; frames++;
        }
        void Frame(bool ready = true)
        {
            view.Before(g);
            int[] keys = { brains[0].Think(g, 0), brains[1].Think(g, 1) };
            if (g.Phase == Phase.Dress) for (int i = 0; i < 2; i++) keys[i] = new Keys { Robe = robes[i], Ready = ready }.Pack();
            int told = g.Moments.Count;
            g.Step(keys[0], keys[1]);
            for (int i = told; i < g.Moments.Count; i++) { var e = g.Moments[i]; view.Happen(g, e); hud.Happen(g, e, view); if (e.Kind.ToString() == after) times++; }
            Show();
        }
        void Picture(string name)
        {
            UI.Drawn.Clear();
            hud.Draw(g, view, who < 0 ? null : hands, true);
            Paper.Shoot(view.Camera, name, $"{g.Phase} {Rules.Seconds - g.Left:F1} s  " + string.Join("  ", g.P.Select(p => $"{p.Act} {p.Move} hp {p.Hp:F0} {p.X:F1},{p.Z:F1}")), view.Camera.GetComponent<DressFilm>());
        }

        // Both stand face to face, seen from the side
        void Face(float apart)
        {
            New();
            g.Phase = Phase.Fight; g.Since = 9f;
            for (int i = 0; i < 2; i++) { g.P[i].X = i == 0 ? -apart / 2f : apart / 2f; g.P[i].Z = 0f; g.P[i].Act = Act.Idle; }
            view.Reset(g);
            view.Eye = (new Vector3(-0.35f, 1.15f, -4.6f), new Vector3(0f, 0.98f, 0f), 33f);
            for (int i = 0; i < 60; i++) Show();
        }
        void Does(Fighter p, string what)
        {
            p.N++; p.T = 0f;
            if (Enum.TryParse(what, true, out Move m) && m != Move.None) { p.Act = Act.Attack; p.Move = m; return; }
            var a = what.Split('-');
            p.Act = Enum.Parse<Act>(a[0], true);
            if (a.Length > 1 && p.Act == Act.Avoid) p.Way = Enum.Parse<Robed.Sim.Way>(a[1], true);
            else if (a.Length > 1 && p.Act == Act.Hurt) p.Pain = Enum.Parse<Pain>(a[1], true);
            else if (a.Length > 1) p.Which = int.Parse(a[1]);
        }
        void Along(float seconds) { for (int i = 0; i < Math.Round(seconds * 60f); i++) { view.Before(g); foreach (var p in g.P) p.T += Rules.Frame; Show(); } }

        // The first one walks (their right is aside) while the rival waits
        void Walks(Fighter p, float ahead, float aside, float seconds, Action each)
        {
            for (int i = 0; i < Math.Round(seconds * 60f); i++)
            {
                view.Before(g);
                float s = Mathf.Sin(p.Face), c = Mathf.Cos(p.Face), k = 1f - Mathf.Exp(-14f * Rules.Frame);
                p.MX += (s * ahead + c * aside - p.MX) * k; p.MZ += (c * ahead - s * aside - p.MZ) * k;
                p.X += p.MX * Rules.Frame; p.Z += p.MZ * Rules.Frame;
                foreach (var q in g.P) q.T += Rules.Frame;
                Show(); each?.Invoke();
            }
        }
        // How even everything moves: numbers for each move, the worst of the four robes, or of one: four at once are done sooner
        void Smooth(int only)
        {
            Console.WriteLine("move         corner of a hand, foot, head (m/s from one picture to the next)   turns back   foot under the floor   standing foot slides");
            var all = new double[6];
            foreach (var (what, seconds) in Enum.GetValues<Move>().Where(m => m != Move.None).Select(m => (m.ToString(), Rules.Of(m).End)).Concat(new[] { ("avoid-duck", 0.46f), ("avoid-right", 0.46f), ("avoid-left", 0.46f), ("avoid-hop", 0.46f), ("dodge", 0.38f), ("parry", 0.32f), ("hurt-high", 0.42f), ("hurt-mid", 0.7f), ("hurt-low", 0.55f), ("down", 1.75f), ("take-0", 2.5f), ("take-1", 2.1f), ("walk 2.5 0", 1.5f), ("walk -2.5 0", 1.5f), ("walk 0 2.5", 1.5f), ("walk 5.2 0", 1.5f) }))
            {
                var worst = new double[6];
                for (int r = 0; r < 4; r++)
                {
                    if (only >= 0 && r != only) continue;
                    robes[0] = r; Face(3f);
                    var m = view.Men[0]; var p = g.P[0];
                    var was = new List<Vector3[]>(); var turn = new List<float>(); double slide = 0;
                    Vector3[] stood = null;
                    void Note()
                    {
                        var b = m.Bones;
                        was.Add(new[] { b.Hands[0], b.Hands[1], b.Toes[0], b.Toes[1], b.Head });
                        var f = b.Turn[DressLook.Che] * Vector3.forward; turn.Add(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                        foreach (var t in b.Toes) worst[4] = Math.Max(worst[4], 0.03 - t.y);
                        for (int i = 0; i < 2; i++) worst[4] = Math.Max(worst[4], -(b.At[i == 0 ? DressLook.FoL : DressLook.FoR] + b.Turn[i == 0 ? DressLook.FoL : DressLook.FoR] * new Vector3(0f, -0.075f, 0.12f)).y);
                        var now = b.Toes.ToArray();
                        if (stood != null) for (int i = 0; i < 2; i++) if (now[i].y < 0.075f && stood[i].y < 0.075f) slide += new Vector2(now[i].x - stood[i].x, now[i].z - stood[i].z).magnitude;
                        stood = now;
                    }
                    Note();
                    if (what.StartsWith("walk")) { var w = what.Split(' '); Walks(p, float.Parse(w[1]), float.Parse(w[2]), seconds, Note); Walks(p, 0f, 0f, 0.5f, Note); }
                    else
                    {
                        Does(p, what); view.Before(g);
                        for (int i = 0; i < Math.Round((seconds + 0.5f) * 60f); i++) { view.Before(g); p.T += Rules.Frame; if (p.Act != Act.Idle && p.T > seconds) { p.Act = Act.Idle; p.Move = Move.None; p.T = 0f; p.N++; } Show(); Note(); }
                    }
                    for (int i = 2; i < was.Count; i++) for (int k = 0; k < 5; k++) { double c = ((was[i][k] - was[i - 1][k]) - (was[i - 1][k] - was[i - 2][k])).magnitude * 60.0; int to = k < 2 ? 0 : k < 4 ? 1 : 2; worst[to] = Math.Max(worst[to], c); }
                    double sum = 0, furthest = 0, back = 0; for (int i = 1; i < turn.Count; i++) { sum += Mathf.DeltaAngle(turn[i - 1], turn[i]); if (Math.Abs(sum) > Math.Abs(furthest)) furthest = sum; back = Math.Max(back, Math.Abs(furthest - sum)); }
                    worst[3] = Math.Max(worst[3], back); worst[5] = Math.Max(worst[5], slide);
                }
                Console.WriteLine($"{what,-12} {worst[0],6:F1} {worst[1],6:F1} {worst[2],6:F1} {worst[3],8:F0} {worst[4] * 100,8:F1} cm {worst[5] * 100,8:F0} cm");
                for (int i = 0; i < 6; i++) all[i] += worst[i];
            }
            Console.WriteLine($"{"all",-12} {all[0],6:F1} {all[1],6:F1} {all[2],6:F1} {all[3],8:F0} {all[4] * 100,8:F1} cm {all[5] * 100,8:F0} cm");
        }

        if (Environment.GetEnvironmentVariable("DRESS_MENU") != null) // a stance, and one blow of each that the other gets away from
        {
            void Stand(string name, Action does, float until)
            {
                Face(1.24f);
                if (does != null) { does(); foreach (var p in g.P) { p.N++; p.T = p.Act == Act.Avoid ? 0.2f - until : 0f; } for (int i = 0; i < until * 60f; i++) { view.Before(g); foreach (var p in g.P) p.T += Rules.Frame; if (i == (int)(until * 60f) - 6) view.Happen(g, new Event { Kind = Ev.Missed, Who = g.P[0].Act == Act.Attack ? 1 : 0, More = 1, At = new Vector3(0f, 1.3f, 0f) }); Show(); } }
                Picture(name);
            }
            void Hits(int who, Move move, Robed.Sim.Way way) { g.P[who].Act = Act.Attack; g.P[who].Move = move; g.P[1 - who].Act = Act.Avoid; g.P[1 - who].Way = way; }
            Stand("menu0", null, 0f);
            Stand("menu1", () => Hits(0, Move.Cross, Robed.Sim.Way.Duck), 0.2f);
            Stand("menu2", () => Hits(1, Move.Heel, Robed.Sim.Way.Duck), 0.4f);
        }

        foreach (string w in args.Skip(6))
        {
            var part = w.Split(':');
            string name = w.Replace(':', '-');
            if (part[0] == "robes") for (int i = 0; i < 60; i++) Frame(false);
            else if (part[0] == "over") { while (g.Phase != Phase.Over) Frame(); for (int i = 0; i < 170; i++) Frame(); }
            else if (part[0] == "strip") // strip:heel:0.86:8, or strip:heel+hurt-high:0.86:8 for what the other does meanwhile
            {
                Face(1.3f);
                var both = part[1].Split('+');
                float whole = float.Parse(part[2]); int many = int.Parse(part[3]);
                Does(g.P[0], both[0]); if (both.Length > 1) Does(g.P[1], both[1]);
                view.Before(g);
                for (int i = 1; i <= many; i++) { Along(whole / many); Picture($"{name}-{i:00}"); }
                view.Eye = null;
                continue;
            }
            else if (part[0] == "smooth") { Smooth(part.Length > 1 ? int.Parse(part[1]) : -1); continue; }
            else if (part[0] == "walk") // walk:5.2:0:0.8:8 (so fast ahead and aside, for so long, so many pictures)
            {
                Face(8f);
                var p = g.P[0]; float whole = float.Parse(part[3]); int many = int.Parse(part[4]);
                Walks(p, float.Parse(part[1]), float.Parse(part[2]), 0.7f, null);
                for (int i = 1; i <= many; i++)
                {
                    Walks(p, float.Parse(part[1]), float.Parse(part[2]), whole / many, null);
                    view.Eye = (p.At + new Vector3(0f, 1.1f, -4.6f), p.At + new Vector3(0f, 0.95f, 0f), 30f);
                    Show(); Picture($"{name}-{i:00}");
                }
                view.Eye = null;
                continue;
            }
            else if (part[0] == "turn") // turn:30: the first one from that side, close
            {
                Face(6f);
                float a = float.Parse(part[1]) * Mathf.Deg2Rad;
                view.Eye = (g.P[0].At + new Vector3(Mathf.Cos(a) * 4.4f, 1.25f, Mathf.Sin(a) * 4.4f), g.P[0].At + new Vector3(0f, 0.92f, 0f), 27f);
                Show(); Picture(name); view.Eye = null;
                continue;
            }
            else if (part[0] == "pose")
            {
                while (g.Phase != Phase.Fight) Frame();
                float until = float.Parse(part[2]);
                foreach (var p in g.P) { p.N++; p.T = 0f; if (Enum.TryParse(part[1], true, out Move m) && m != Move.None) { p.Act = Act.Attack; p.Move = m; } else { var a = part[1].Split('-'); p.Act = Enum.Parse<Act>(a[0], true); if (a.Length > 1) p.Way = Enum.Parse<Robed.Sim.Way>(a[1], true); } }
                view.Before(g);
                while (g.P[0].T < until) { view.Before(g); foreach (var p in g.P) p.T += Rules.Frame; Show(); }
            }
            else if (char.IsDigit(part[0][0])) while (g.Phase != Phase.Over && (g.Phase != Phase.Fight || Rules.Seconds - g.Left < float.Parse(part[0]))) Frame();
            else
            {
                after = part[0]; times = 0;
                for (int i = 0; times < int.Parse(part[1]) && i < 60000; i++)
                {
                    if (g.Phase == Phase.Over && after != "Won") { seed++; times = 0; New(); view.Reset(g); } // it didn't come to that: another fight
                    Frame();
                }
                if (times < int.Parse(part[1])) { Console.WriteLine("no " + w); continue; }
                for (int i = 0; i < (part.Length > 2 ? float.Parse(part[2]) : 0.05f) * 60f; i++) Frame();
            }
            Picture(name);
        }
        Console.WriteLine($"{slow / Math.Max(1, frames):F2} ms a picture for the view");
        Paper.End("Dress Code", true, 2);
    }

    /// <summary>A picture from Resources, as Unity would have it: its first row at the bottom. Large ones at half their size, for speed.</summary>
    static Texture2D Read(string path)
    {
        string from = new[] { ".jpg", ".png" }.Select(e => Path.Combine(Resources.Folder, path + e)).First(File.Exists), raw = Path.Combine(into, Path.GetFileName(path) + ".raw");
        var start = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
        foreach (string s in new[] { "-c", "import sys; from PIL import Image; p = Image.open(sys.argv[1]).convert('RGBA'); p = p.resize((1024, 1024)) if p.width > 1600 else p; p = p.transpose(Image.FLIP_TOP_BOTTOM); open(sys.argv[2], 'wb').write(p.tobytes()); print(p.width, p.height)", from, raw }) start.ArgumentList.Add(s);
        using var run = System.Diagnostics.Process.Start(start);
        var size = run.StandardOutput.ReadToEnd().Split(' ').Select(int.Parse).ToArray();
        var all = File.ReadAllBytes(raw); File.Delete(raw);
        var px = new Color32[size[0] * size[1]];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(all[i * 4], all[i * 4 + 1], all[i * 4 + 2], all[i * 4 + 3]);
        var t = new Texture2D(size[0], size[1]) { name = Path.GetFileName(path), filterMode = FilterMode.Trilinear };
        t.SetPixels32(px);
        return t;
    }
}
