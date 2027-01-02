// Lets two computers play Run It Back and writes down what the view shows at some moments, for press.js, which says how to use it.
using System;
using System.Linq;
using Tapes;
using Tapes.Sim;
using UnityEngine;

static class Pictures
{
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Paper.Begin(args[1]);
        Screen.width = int.Parse(args[2]); Screen.height = int.Parse(args[3]);
        GameManager.LocalPlayer = int.Parse(args[4]);
        if (args[6] == "sounds") { Sounds(args[1]); Paper.End("Run It Back"); return; }
        foreach (string what in args.Skip(6))
        {
            if (what.StartsWith("yard")) Look(what);
            else if (what.StartsWith("poses")) Poses(what, what.EndsWith("2") ? 1 : what.EndsWith("3") ? 2 : 0);
            else if (what.StartsWith("menu")) Menu(what);
            else Play(what, int.Parse(args[5]));
        }
        Paper.End("Run It Back");
    }

    static TapesView view;

    /// <summary>
    /// A match of two computers. what: a turn and the seconds in it, like r2.5 (the one who looks records, 2.5 s in), f3 (they film), c4 (they copy), w4 (they
    /// watch the other copy), v2 (their verdict), V2 (the other's), b3 (they copy, but look back at the camera), x1 (a ruined tape), o2 (the end), demo; and how many tapes come before that, as in c4@2.
    /// </summary>
    static void Play(string what, int seed)
    {
        int me = GameManager.LocalPlayer, before = 0; string at = what;
        if (at.Contains('@')) { before = int.Parse(at.Split('@')[1]); at = at.Split('@')[0]; }
        view ??= new TapesView(new GameObject("Game").transform);
        if (at == "demo") { for (int i = 0; i < 260; i++) { Tick(); view.Draw(new Match(), null, 1f, false, Rules.Frame); } Paper.Shoot(view.Camera, what, "before it begins", view.Camera.GetComponent<TapesDeck>()); return; }
        char c = at[0]; float t = float.Parse(at.Substring(1));
        bool mine = c == 'r' || c == 'w' || c == 'V' || c == 'x';
        var g = new Match(((before & 1) == 0) == mine ? me : 1 - me);
        var brains = new[] { new Brain(0.6f, seed), new Brain(0.6f, seed + 7) };
        g.Turn = before; // as if those had been played
        g.Computer = 1 - g.Recorder; g.Puppet = brains[g.Computer];
        if (before >= 4) { g.Letters[0] = 1; g.Letters[1] = 2; } else if (before >= 2) g.Letters[1] = 1;
        view.Reset(g);
        var phase = c == 'r' || c == 'f' ? Phase.Record : c == 'c' || c == 'w' || c == 'b' ? Phase.Copy : c == 'x' ? Phase.Ruined : c == 'o' ? Phase.Over : Phase.Verdict;
        int back = 0; var hands = new Hands(); hands.Reset();
        for (int i = 0; i < 60 * 60 && !(g.Phase == phase && g.T >= t); i++)
        {
            view.Before(g);
            hands.Read(new FpsInput { Look = new Vector2(c != 'b' || g.Phase != Phase.Copy ? 0f : back++ == 40 ? 165f : 0.02f, 0f) }, g, me, view.Run, view.Man, Rules.Frame);
            Stick a = brains[0].Think(g, 0), b = brains[1].Think(g, 1), mineToo = hands.Take();
            if (me == 0) { a.Yaw = mineToo.Yaw; a.Pitch = mineToo.Pitch; } else { b.Yaw = mineToo.Yaw; b.Pitch = mineToo.Pitch; }
            if (c == 'x' && g.Phase == Phase.Record && g.T > 1.2f) { a = b = default; if (g.T > 1.3f) { a.Jump = b.Jump = true; } if (g.T > 1.7f) a.Flip = b.Flip = true; }
            if (c == 'o' && g.Phase == Phase.Copy) { g.Letters[1 - me] = 2; if (g.Runs != me) a = b = default; }
            g.Step(a, b);
            if (c == 'o' && g.Phase == Phase.Verdict && g.T < 0.1f) { g.Letters[1 - me] = 3; }
            foreach (var e in g.Events) view.Happen(g, e);
            g.Events.Clear(); view.Heard.Clear();
            Tick();
            view.Draw(g, hands, 1f, true, Rules.Frame);
        }
        Paper.Shoot(view.Camera, what, $"{g.Phase} {g.T:F1} s, tape {g.Turn + 1}, {g.Runner.Mode} at {g.Runner.At.x:F1} {g.Runner.At.y:F1} {g.Runner.At.z:F1}", view.Camera.GetComponent<TapesDeck>());
    }
    /// <summary>For Art/RunItBack/menu.py: menu, then which line, how many seconds in, and where the camera is as seen by whoever runs (right, up, ahead), with commas.</summary>
    static void Menu(string what)
    {
        var n = what.Split(':')[1].Split(',').Select(float.Parse).ToArray();
        view ??= new TapesView(new GameObject("Game").transform);
        var g = new Match(1); var reel = Driver.Shoot(Line.All[(int)n[0]]);
        g.Computer = 0; var brain = new Brain(1f, 3); g.Puppet = brain; view.Eye = (Vector3.zero, Vector3.one, 50f); view.Reset(g);
        var driver = new Driver(Line.All[(int)n[0]]);
        while (!(g.Phase == Phase.Copy && g.T >= n[1]))
        {
            view.Before(g);
            var s = g.Phase == Phase.Record && g.Running ? driver.Think(g.Runner) : default; var to = Match.Towards(g.Man, g.Runner.At); var eye = new Stick { Yaw = to.x, Pitch = to.y };
            if (g.Phase == Phase.Record) g.Step(eye, s); else g.Step(default, eye);
            g.Events.Clear(); Tick();
            var f = g.Runner.Frame; var ahead = g.Reel.Play(Mathf.Max(0f, g.Copy.Now + 0.3f)).At; var mid = Vector3.Lerp(f.At, ahead, n.Length > 6 ? n[6] : 0.4f) + Vector3.up * 0.85f; var way = ahead - f.At; way.y = 0f; way = way.sqrMagnitude > 0.1f ? way.normalized : Vector3.forward;
            view.Eye = (mid + new Vector3(way.z, 0f, -way.x) * n[2] + Vector3.up * n[3] + way * n[4], mid, n.Length > 5 ? n[5] : 44f);
            view.Draw(g, null, 1f, true, Rules.Frame);
        }
        Paper.Shoot(view.Camera, what.Split(':')[0], $"{g.Runner.Mode} at {g.Runner.At.x:F1} {g.Runner.At.y:F1} {g.Runner.At.z:F1}", view.Camera.GetComponent<TapesDeck>());
        view.Eye = null;
    }
    static void Tick() { Time.deltaTime = Rules.Frame; Time.time = Time.unscaledTime = Time.time + Time.deltaTime; }

    static void Sounds(string into)
    {
        void Write(string name, float[] v)
        {
            using var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(into, name + ".wav")));
            w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(TapesSounds.Rate); w.Write(TapesSounds.Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
            foreach (float s in v) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000f));
        }
        System.Threading.Tasks.Parallel.For(0, (int)Snd.Count, k => { var v = TapesSounds.Make((Snd)k); Write(((Snd)k).ToString(), v); });
    }

    /// <summary>Both kids doing everything, side by side, as a sheet to look at.</summary>
    static void Poses(string name, int page)
    {
        var world = new GameObject("Poses").transform;
        var sun = new GameObject("Sun").transform; sun.SetParent(world, false); sun.rotation = Quaternion.LookRotation(-TapesLook.Sun);
        var solid = TapesLook.Paint("TapeSolid"); solid.SetTexture(TapesLook.Main, TapesLook.Plain);
        var ground = new Shape().Of(Pix.C(0xA89C8A)); ground.Box(new Vector3(-12f, page == 2 ? -3f : -0.1f, -8f), new Vector3(12f, page == 2 ? -2.9f : 0f, 8f));
        ground.Of(Pix.C(0x8FA0B8)).Box(new Vector3(-12f, 0f, 3f), new Vector3(12f, 6f, 3.2f)); ground.Done(world, "Ground", solid);
        Shape.Hang(world, "Sky", Box(200f), TapesLook.Paint("TapeSky"), false);

        Frame Run(float t) => new Frame { Mode = Mode.Run, Since = t, Stride = Mathf.Repeat(t * 7.2f * 1.9f, 6.283f), Vel = new Vector3(0f, 0f, 7.2f), Side = 1, Flip = -1f };
        Frame Still(float t) => new Frame { Mode = Mode.Run, Since = t, Flip = -1f, Side = 1 };
        Frame At(Mode m, float t, float vy = 0f, float y = 0f, float long_ = 0.4f, float high = 1f) => new Frame { Mode = m, Since = t, Stride = Mathf.Repeat(t * 7.2f * 1.9f, 6.283f), Vel = new Vector3(0f, vy, 6f), At = new Vector3(0f, y, 0f), Side = 1, Flip = -1f, Long = long_, High = high };
        Frame Flip(Kind k, float q) => new Frame { Mode = Mode.Air, Since = q * 0.58f, Vel = new Vector3(0f, 0f, 5f), At = new Vector3(0f, 0.5f, 0f), Side = 1, Flip = q, FlipKind = k };
        Func<float, Frame> Fast(float vy) => t => At(Mode.Air, t, vy);
        var list = page == 2
            ? new (Func<float, Frame> f, float until, Act act)[] { (Still, 1f, Act.None), (Still, 1f, Act.None), (Still, 1.2f, Act.Cheer), (Still, 1.2f, Act.Cheer), (Still, 1.2f, Act.Ready), (Still, 1.2f, Act.Ready), (t => At(Mode.Bail, t), 1.05f, Act.None), (t => At(Mode.Bail, t), 1.05f, Act.None), (Fast(-11f), 0.5f, Act.None), (Fast(-11f), 0.5f, Act.None), (Run, 0.5f, Act.None), (Run, 0.5f, Act.None) }
            : page == 0
            ? new (Func<float, Frame> f, float until, Act act)[]
            {
                (Still, 1f, Act.None), (Still, 1.35f, Act.Ready), (Run, 0.46f, Act.None), (Run, 0.52f, Act.None), (Run, 0.60f, Act.None), (Run, 0.68f, Act.None),
                (t => At(Mode.Air, t, 5f, 0.4f), 0.2f, Act.None), (t => At(Mode.Air, t, -8f, 0.4f), 0.6f, Act.None), (t => At(Mode.Slide, t), 0.4f, Act.None), (t => At(Mode.Vault, t, 0f, 0.6f, 0.4f, 0.9f), 0.2f, Act.None), (t => At(Mode.Vault, t, 0f, 0.6f, 0.4f, 1f), 0.2f, Act.None), (t => At(Mode.Rail, t, 0f, 0.4f), 0.5f, Act.None),
            }
            : new (Func<float, Frame> f, float until, Act act)[]
            {
                (t => At(Mode.Wall, t, 0f, 0.5f), 0.5f, Act.None), (t => At(Mode.Up, t, 0f, 0.5f), 0.4f, Act.None), (t => At(Mode.Mantle, t, 0f, 0.2f, 0.5f, 1f), 0.25f, Act.None), (t => Flip(Kind.FrontFlip, t), 0.4f, Act.None), (t => Flip(Kind.BackFlip, t), 0.25f, Act.None), (t => Flip(Kind.SideFlip, t), 0.4f, Act.None),
                (t => At(Mode.Roll, t), 0.12f, Act.None), (t => At(Mode.Bail, t), 0.45f, Act.None), (t => At(Mode.Bail, t), 0.86f, Act.None), (Still, 1.0f, Act.Film), (Still, 0.9f, Act.Cheer), (Still, 1.5f, Act.Slump),
            };
        for (int i = 0; i < list.Length; i++)
        {
            var kid = new Kid(world, i % 2, false);
            var (f, until, act) = list[i];
            Vector3 at = new Vector3((i % 6 - 2.5f) * 1.75f, 0f, i < 6 ? 1.6f : -1.0f);
            if (page == 2) at = new Vector3((i % 6 - 2.5f) * 0.8f, i < 6 ? 0.9f : -0.75f, 0f);
            for (float t = 0f; t < until; t += 1f / 60f) { var x = f(t); x.At += at; x.Yaw = page == 2 ? 3.1416f + (i % 2 == 0 ? 0.3f : -0.3f) : (i % 3 == 0 ? 3.1416f : i % 3 == 1 ? 2.2f : 1.3f); kid.Move(x, act, 1f / 60f); }
        }
        var cam = Make.Cam(world, "Camera", Color.black); cam.GetComponent<PostFx>().enabled = false;
        cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.transform.position = new Vector3(0f, 4.2f, -11f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.55f, 0.6f) - cam.transform.position);
        if (page == 2) { cam.transform.position = new Vector3(0f, 0.9f, -6.2f); cam.transform.rotation = Quaternion.identity; }
        var deck = cam.gameObject.AddComponent<TapesDeck>(); deck.Dark = 0f; deck.Ready(160f);
        Paper.Shoot(cam, name, "poses", deck);
        world.gameObject.SetActive(false);
    }

    /// <summary>The yard from a few places: yard0 to yard5.</summary>
    static void Look(string name)
    {
        var world = new GameObject("Look").transform;
        var sun = new GameObject("Sun").transform; sun.SetParent(world, false); sun.rotation = Quaternion.LookRotation(-TapesLook.Sun);
        var yard = new YardLook(world);
        var (eye, to) = (name[4] - '0') switch
        {
            0 => (new Vector3(0f, 2.4f, -17.6f), new Vector3(0f, 2f, 0f)), 1 => (new Vector3(-9f, 2.2f, -13f), new Vector3(3f, 1.4f, 4f)), 2 => (new Vector3(8f, 3f, 11f), new Vector3(-6f, 1f, -4f)),
            3 => (new Vector3(2f, 2f, -6f), new Vector3(20f, 1.6f, -6f)), 4 => (new Vector3(-10f, 3f, 8f), new Vector3(-20f, 1.5f, -4f)), _ => (new Vector3(-20f, 13f, -17f), new Vector3(0f, 0f, 2f)),
        };
        for (int i = 0; i < 2; i++) { var kid = new Kid(world, i, false); for (int k = 0; k < 40; k++) kid.Move(new Frame { At = Vector3.Lerp(eye, to, 0.24f + 0.08f * i) * 1f + new Vector3(i * 0.9f, -100f, 0f), Mode = Mode.Run, Flip = -1f, Side = 1, Yaw = 3f }, Act.None, 0.016f); }
        var cam = Make.Cam(world, "Camera", Color.black); cam.GetComponent<PostFx>().enabled = false;
        cam.fieldOfView = 58f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(to - eye);
        var deck = cam.gameObject.AddComponent<TapesDeck>(); deck.Ready(YardLook.Haze);
        Paper.Shoot(cam, name, "the yard", deck);
        world.gameObject.SetActive(false);
    }

    static Mesh Box(float r) { var s = new Shape(); s.Box(-Vector3.one * r, Vector3.one * r); return s.Mesh("Box"); }
}
