using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person parkour through a voxel town at midnight, one of five at random, with a net below that throws you back up. Click a block to spray it your colour, which glows and
/// lights up everything near it; a block belongs to whoever painted it last. Paint bombs lie about to be picked up and thrown (SprayBombs). Most blocks when the time runs out wins.
/// The town and what moves in it come from SprayMap, movement from SprayRunner, the view and can from SprayPlayer, the colours from SprayNight.
/// </summary>
public class SprayRush : Scenario
{
    public override string Title => "Spray Rush";
    public override Briefing Briefing => new Briefing
    {
        View = "Platformer",
        Goal = "Spray more blocks in your colour than your rival.",
        TimeUp = "Most blocks wins",
        Rules = new[]
        {
            ("Spray", "Look at a block and spray it. The outline shows which one."),
            ("Steal", "Gold outline? It's your rival's. Spray over it."),
            ("Paint bombs", "Run into one to pick it up. Throw it to paint everything around where it lands."),
            ("Climb", "Jump at a ledge. Hold jump to go higher."),
            ("Wall run", "Jump along a wall, then jump again to kick off."),
            ("Yellow pads", "They launch you into the air."),
            ("The town", "One of five. In most of them something moves: ride it, or get out of its way."),
            ("The net", "Jump off a roof: it throws you back up. Paint the walls on the way."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Spray", "[Click] or hold", "[RT] or hold"),
            new Briefing.Binding("Throw a paint bomb", "[Right click] or [E]", "[LT]"),
            Briefing.Jump,
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => 60f;

    readonly SprayPlayer[] players = new SprayPlayer[2];
    readonly Dictionary<SprayMover, VoxelView> moving = new Dictionary<SprayMover, VoxelView>();
    readonly List<Transform> ropes = new List<Transform>(); // of the cranes, two to each container
    SprayMap map;
    SprayBot bot;
    VoxelView town;
    SprayBombView bombView;
    /// <summary>The paint bombs.</summary>
    public SprayBombs Bombs { get; private set; }
    readonly Queue<(VoxelView View, int Index)> wet = new Queue<(VoxelView, int)>(); // painted by a bomb, and not shown yet
    const int Dry = 10; // how many of them a frame: working out their light takes a while
    Light moon;
    int moved = -1; // the frame everything last went on in
    bool puffed;

    public override void BuildWorld()
    {
        // Only for the players: the town works out its own light (see Resources/SprayRush/Town.shader), all but the moon's shadows.
        map = SprayMap.Build(SprayMap.Drawn(), Random.Range(0, int.MaxValue));
        var look = SprayNight.Of(map.Site);
        Make.Atmosphere(new Color(0.28f, 0.24f, 0.56f), new Color(0.32f, 0.2f, 0.58f), new Color(0.27f, 0.13f, 0.48f), look.Air, 0.007f);
        moon = Make.Sun(transform, new Color(0.62f, 0.68f, 1f), 0.5f, Quaternion.LookRotation(-look.Moon).eulerAngles);

        var view = town = new GameObject("City").AddComponent<VoxelView>();
        view.transform.SetParent(transform, false);
        view.Show(map.Grid, map.Site);
        foreach (var m in map.Movers)
        {
            var piece = moving[m] = new GameObject("Moving").AddComponent<VoxelView>();
            piece.transform.SetParent(transform, false);
            piece.ShowMoving(m.Grid, map.Site);
        }
        if (map.Site == SpraySite.Docks)
            for (int i = 0; i < SprayMap.Ropes.Length * 2; i++) ropes.Add(Make.Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, Make.Hex("#3a4a60"), "Rope", collider: false).transform);
        PlaceMoving();

        Bombs = new SprayBombs(map, Random.Range(0, int.MaxValue));
        Bombs.Painted += (on, index) => wet.Enqueue((on != null ? moving[on] : town, index));
        bombView = new SprayBombView(transform, Bombs);

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            players[p] = go.AddComponent<SprayPlayer>();
            players[p].Init(this, map, view, p);
        }
        bot = new SprayBot(map, players[1].Runner, Bombs, 1, Random.Range(0, int.MaxValue));
    }

    // ---------------------------------------------------------------- the intro

    SprayFilming.SprayFilmView film;

    public override float IntroSeconds => SprayFilming.SprayFilm.Seconds;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => film?.Draw(IntroAt);
    public override float ShadowDistance => film != null && IntroAt >= 0f ? 90f : base.ShadowDistance; // it sees the town from above

    void LateUpdate()
    {
        if (IntroAt < IntroSeconds)
        {
            SprayFilming.SprayFilmView.Prepare();
            film ??= new SprayFilming.SprayFilmView();
            if (IntroAt >= 0f) film.Show(IntroAt); else film.Build();
        }
        else if (film != null) { film.Close(); film = null; }
        if (moon != null) moon.enabled = film == null || IntroAt < 0f; // the film has its own. The joiner has only what we show
    }

    void OnDestroy() => film?.Close();

    // ---------------------------------------------------------------- what moves

    /// <summary>The first who asks in a frame has everything go on, before anyone takes a step.</summary>
    public void Move()
    {
        if (moved == Time.frameCount) return;
        moved = Time.frameCount;
        map.Move(Time.deltaTime);
        PlaceMoving();
        if (IsPlaying) Bombs.Move(Time.deltaTime, players[0].Runner.Feet, players[1].Runner.Feet);
        else Bombs.Stop();
        bombView.Show(Time.deltaTime);
        for (int i = 0; i < Dry && wet.Count > 0; i++) { var (v, index) = wet.Dequeue(); v.Repaint(index); }

        bool puffs = map.Puffing;
        if (puffs && !puffed)
            foreach (var at in map.Vents)
                for (int i = 0; i < 5; i++) Fx.Smoke(transform, at + Vector3.up * (0.2f + i * 0.5f), new Color(0.75f, 1f, 0.7f, 0.16f), 0.7f, 2.2f, 1.3f, Vector3.up * (5f + i * 2.2f));
        puffed = puffs;
        if (map.TrainComing) Sfx.Play(Sound.WarHorn, 0.22f, 1.5f);
    }

    public VoxelView ViewOf(SprayMover m) => moving[m];

    void PlaceMoving()
    {
        foreach (var pair in moving)
        {
            var m = pair.Key;
            var turn = Quaternion.Euler(0f, 0f, m.Turned);
            Vector3 middle = new Vector3(m.Grid.W, m.Grid.H, m.Grid.D) * 0.5f;
            pair.Value.transform.SetPositionAndRotation(m.At + middle - turn * middle, turn); // it turns round its middle
        }
        for (int i = 0; i < ropes.Count; i++)
        {
            SprayMover box = map.Movers[i % 2], trolley = map.Movers[2 + i % 2];
            float x = SprayMap.Ropes[i / 2], top = trolley.At.y, bottom = box.At.y + box.Grid.H;
            if (i % 2 == 1) x = SprayMap.Size - x;
            ropes[i].localPosition = new Vector3(x, (top + bottom) * 0.5f, trolley.At.z + 0.5f);
            ropes[i].localScale = new Vector3(0.12f, (top - bottom) * 0.5f, 0.12f);
        }
    }

    // ---------------------------------------------------------------- round logic

    protected override int DecideOnTimeout()
    {
        int a = map.Painted(0), b = map.Painted(1);
        return a == b ? -1 : a > b ? 0 : 1;
    }

    public override FpsInput BotFps(int p) => bot.Think(players[p].Eye, players[p].Yaw, players[p].Pitch, Time.deltaTime);

    // ---------------------------------------------------------------- HUD
    // Per player: blocks, what the crosshair is on (SprayPlayer.Aim), hit marker, was it stolen, paint bombs.
    // Then: seconds left, round over, where we are.
    const int HudStride = 5, HudSize = HudStride * 2 + 3;
    static readonly string[] sites = { "ROOFTOPS", "TRAIN YARD", "DOCKS", "FUNFAIR", "FACTORY" };

    public override float[] HudData()
    {
        var d = new float[HudSize];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            int o = i * HudStride;
            d[o] = map.Painted(i); d[o + 1] = (float)p.Aiming; d[o + 2] = p.HitMark; d[o + 3] = p.Stole ? 1f : 0f; d[o + 4] = Bombs.Held[i];
        }
        d[HudStride * 2] = IsPlaying ? TimeLeft : TimeLimit;
        d[HudStride * 2 + 1] = HasResult ? 1f : 0f;
        d[HudStride * 2 + 2] = (float)map.Site;
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudSize) return;
        float h = UI.H;
        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue; // the bot's / remote player's view isn't on this screen
            int o = i * HudStride;
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            var ctr = new Vector2(half.center.x, h / 2);
            UI.Text(new Rect(half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, SprayNight.Neon[i], TextAnchor.MiddleLeft, true, 2);
            DrawBombs(new Vector2(half.x + 46f, 88f), (int)d[o + 4], i);

            DrawCrosshair(ctr, (SprayPlayer.Aim)(int)d[o + 1], i);
            UI.HitMarker(ctr, d[o + 2], d[o + 3]); // gold when it was the rival's
        }

        int a = (int)d[0], b = (int)d[HudStride];
        DrawShare(new Vector2(UI.W / 2f, 174f), 330f, a, b);
        float left = d[HudStride * 2];
        if (left < 30f && left > 27.5f) UI.Text(new Rect(0, 210, UI.W, 60), "30 SECONDS LEFT", 40, UI.Alpha(SprayNight.Gold, Mathf.Clamp01((left - 27.5f) * 2f)), TextAnchor.MiddleCenter, true, 3);
        if (left > TimeLimit - 3f) UI.Text(new Rect(0, 210, UI.W, 60), sites[Mathf.Clamp((int)d[HudStride * 2 + 2], 0, sites.Length - 1)], 40, UI.Alpha(SprayNight.Gold, Mathf.Clamp01((left - TimeLimit + 3f) * 2f)), TextAnchor.MiddleCenter, true, 3);
        if (d[HudStride * 2 + 1] > 0f)
            UI.Text(new Rect(0, h / 2 + 130, UI.W, 90), $"{UI.Colored(a.ToString(), SprayNight.Neon[0])}  —  {UI.Colored(b.ToString(), SprayNight.Neon[1])}", 64, Color.white, TextAnchor.MiddleCenter, true, 3);
    }

    /// <summary>A place for each paint bomb we can carry, and how to throw the ones we have.</summary>
    static void DrawBombs(Vector2 at, int held, int player)
    {
        for (int k = 0; k < SprayBombs.Most; k++)
        {
            var c = at + Vector2.right * (k * 40f);
            bool full = k < held;
            if (full) UI.Glow(c, 32f, UI.Alpha(SprayNight.Paint[player], 0.8f));
            UI.Circle(c, 14f, new Color(0.07f, 0.05f, 0.15f, full ? 0.9f : 0.5f));
            UI.Circle(c, full ? 11f : 4f, full ? SprayNight.Neon[player] : UI.Alpha(Color.white, 0.3f));
            if (full) UI.Circle(c + new Vector2(8f, -13f), 4f, Color.white); // the fuse
        }
        if (held > 0) UI.Text(new Rect(at.x + SprayBombs.Most * 40f - 12f, at.y - 20f, 360f, 40f), Controls.Say("[Right click]", "[LT]") + " Throw", 22, Color.white, TextAnchor.MiddleLeft, true, 2);
    }

    /// <summary>A ring over something to paint (gold = the rival's), and just a dot otherwise.</summary>
    static void DrawCrosshair(Vector2 at, SprayPlayer.Aim aim, int player)
    {
        bool live = aim == SprayPlayer.Aim.Bare || aim == SprayPlayer.Aim.Rivals;
        var c = aim == SprayPlayer.Aim.Rivals ? SprayNight.Gold : aim == SprayPlayer.Aim.Mine ? SprayNight.Neon[player] : Color.white;
        if (live) Ring(at, 17f, 4.2f, new Color(0.07f, 0.05f, 0.15f, 0.8f));
        UI.Circle(at, 5f, new Color(0.07f, 0.05f, 0.15f, 0.6f));
        UI.Circle(at, 3f, UI.Alpha(c, live || aim == SprayPlayer.Aim.Mine ? 1f : 0.55f));
        if (live) Ring(at, 17f, 2.2f, c);
    }

    static void Ring(Vector2 at, float radius, float dot, Color c)
    {
        for (int k = 0; k < 28; k++)
        {
            float t = k * Mathf.PI / 14f;
            UI.Circle(at + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius, dot, c);
        }
    }

    /// <summary>Tug-of-war between two neon tubes: each player's share of everything painted so far.</summary>
    static void DrawShare(Vector2 at, float reach, int a, int b)
    {
        float share = a + b == 0 ? 0.5f : Mathf.Clamp((float)a / (a + b), 0.05f, 0.95f), cut = at.x - reach + 2f * reach * share;
        UI.Glow(new Rect(at.x - reach - 190f, at.y - 62f, 2f * reach + 380f, 124f), new Color(0.05f, 0.03f, 0.12f, 0.75f)); // readable on bright paint
        Tube(at.x - reach, cut - 12f, at.y, 0);
        Tube(cut + 12f, at.x + reach, at.y, 1);
        UI.Text(new Rect(at.x - reach - 172f, at.y - 30f, 150f, 60f), a.ToString(), 42, SprayNight.Neon[0], TextAnchor.MiddleRight);
        UI.Text(new Rect(at.x + reach + 22f, at.y - 30f, 150f, 60f), b.ToString(), 42, SprayNight.Neon[1], TextAnchor.MiddleLeft);
    }

    static void Tube(float from, float to, float y, int player)
    {
        Color paint = SprayNight.Paint[player], core = Color.Lerp(SprayNight.Hot[player], Color.white, 0.6f);
        UI.Glow(new Rect(from - 40f, y - 34f, to - from + 80f, 68f), UI.Alpha(paint, 0.6f));
        Bar(from, to, y, 8.5f, paint);
        Bar(from, to, y, 3f, core);
    }

    /// <summary>With round ends.</summary>
    static void Bar(float from, float to, float y, float half, Color c)
    {
        UI.Circle(new Vector2(from, y), half, c);
        UI.Circle(new Vector2(to, y), half, c);
        UI.Fill(new Rect(from, y - half, to - from, half * 2f), c);
    }
}
