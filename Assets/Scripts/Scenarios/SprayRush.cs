using UnityEngine;

/// <summary>
/// First-person parkour over voxel rooftops in the clouds. Click a block to spray it your colour; a block
/// belongs to whoever painted it last. Most blocks when the time runs out wins.
/// The rooftops come from SprayMap, movement from SprayRunner, the view and can from SprayPlayer.
/// </summary>
public class SprayRush : Scenario
{
    public override string Title => "Spray Rush";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Race over the rooftops and spray more blocks in your colour than your rival.",
        TimeUp = "Most blocks wins",
        Rules = new[]
        {
            ("Spraying", "Look at a block and click. The outline shows which one you'll hit."),
            ("Stealing", "A gold outline means it's your rival's. Spray over it to make it yours."),
            ("Climbing", "Jump at a ledge to pull yourself up. Hold jump to go higher."),
            ("Wall runs", "Jump along a wall to run on it, then jump again to kick off."),
            ("Yellow pads", "They launch you into the air."),
            ("Falling", "It only costs you a second."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Spray", "[Click] or hold", "[Enter] or hold", "[RT] or hold"),
            Briefing.Jump,
        },
    };
    public override bool UsesMouse => true;
    public override float TimeLimit => 60f;

    public static readonly Color Haze = new Color(0.72f, 0.83f, 0.93f);

    readonly SprayPlayer[] players = new SprayPlayer[2];
    SprayMap map;
    SprayBot bot;

    public override void BuildWorld()
    {
        Make.Atmosphere(new Color(0.6f, 0.68f, 0.8f), new Color(0.5f, 0.51f, 0.54f), new Color(0.4f, 0.4f, 0.44f), Haze, 0.0045f);
        Make.Sun(transform, new Color(1f, 0.94f, 0.82f), 0.75f, new Vector3(48f, -35f, 0f));
        BuildSky();

        map = SprayMap.Build(Random.Range(0, int.MaxValue));
        var view = new GameObject("City").AddComponent<VoxelView>();
        view.transform.SetParent(transform, false);
        view.Show(map.Grid);

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            players[p] = go.AddComponent<SprayPlayer>();
            players[p].Init(this, map, view, p);
        }
        bot = new SprayBot(map, players[1].Runner, 1, Random.Range(0, int.MaxValue));
        players[1].Respawned = bot.Lost;
    }

    // ---------------------------------------------------------------- sky

    /// <summary>A blue ceiling and a white sea of cloud that fade together in the haze, with far-off towers poking through.</summary>
    void BuildSky()
    {
        var middle = new Vector3(SprayMap.Size * 0.5f, 0, SprayMap.Size * 0.5f);
        Color sea = new Color(0.68f, 0.72f, 0.78f), puff = new Color(0.78f, 0.81f, 0.86f); // the sun takes both close to white
        Far(PrimitiveType.Cube, middle + Vector3.up * 170f, new Vector3(1700f, 1f, 1700f), new Color(0.32f, 0.62f, 0.98f), "Sky");
        Far(PrimitiveType.Cube, middle + Vector3.down * 0.6f, new Vector3(1700f, 1f, 1700f), sea, "CloudSea");

        for (int i = 0; i < 46; i++) // billows, thinner close in so they don't swallow the buildings
        {
            float a = i * 2.399963f, d = 200f * Mathf.Sqrt((i + 0.5f) / 46f), s = Random.Range(14f, 24f) + d * 0.25f;
            Far(PrimitiveType.Sphere, middle + new Vector3(Mathf.Cos(a) * d, -0.6f, Mathf.Sin(a) * d), new Vector3(s, Random.Range(2f, 3f) + d * 0.05f, s * Random.Range(0.7f, 1f)), puff, "Billow");
        }
        for (int i = 0; i < 30; i++)
        {
            float a = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI / 15f, d = Random.Range(75f, 170f), h = Random.Range(10f, 46f), w = Random.Range(8f, 16f);
            var at = middle + new Vector3(Mathf.Cos(a) * d, h * 0.5f - 1f, Mathf.Sin(a) * d);
            var c = Make.Vary(new Color(0.78f, 0.79f, 0.8f), 0.08f);
            Far(PrimitiveType.Cube, at, new Vector3(w, h, w), c, "Tower");
            if (i % 2 == 0) Far(PrimitiveType.Cube, at + Vector3.up * (h * 0.5f + 2f), new Vector3(w * 0.55f, 4f, w * 0.55f), Make.Shade(c, 0.93f), "TowerTop");
        }
    }

    void Far(PrimitiveType type, Vector3 pos, Vector3 size, Color c, string name) =>
        Make.NoShadow(Make.Look(Make.Prim(type, transform, pos, size, c, name, collider: false), 0f));

    // ---------------------------------------------------------------- round logic

    protected override int DecideOnTimeout()
    {
        int a = map.Grid.Painted[0], b = map.Grid.Painted[1];
        return a == b ? -1 : a > b ? 0 : 1;
    }

    public override FpsInput BotFps(int p) => bot.Think(players[p].Eye, players[p].Yaw, players[p].Pitch, Time.deltaTime);

    // ---------------------------------------------------------------- HUD
    // Per player: blocks, what the crosshair is on (SprayPlayer.Aim), hit marker, was it stolen, white-out after a fall.
    // Then: seconds left, round over.
    const int HudStride = 5;

    public override float[] HudData()
    {
        var d = new float[HudStride * 2 + 2];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            int o = i * HudStride;
            d[o] = map.Grid.Painted[i]; d[o + 1] = (float)p.Aiming; d[o + 2] = p.HitMark; d[o + 3] = p.Stole ? 1f : 0f; d[o + 4] = p.Fallen;
        }
        d[HudStride * 2] = IsPlaying ? TimeLeft : TimeLimit;
        d[HudStride * 2 + 1] = HasResult ? 1f : 0f;
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudStride * 2 + 2) return;
        float h = UI.H;
        int shown = 0;
        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue; // the bot's / remote player's view isn't on this screen
            shown++;
            int o = i * HudStride;
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            var ctr = new Vector2(half.center.x, h / 2);
            bool right = view.Value.x > 0f; // outer top corner, clear of the scoreboard in split screen
            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, Make.PlayerColors[i], right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);

            DrawCrosshair(ctr, (SprayPlayer.Aim)(int)d[o + 1], i);
            UI.HitMarker(ctr, d[o + 2], d[o + 3]); // gold when it was the rival's
            if (d[o + 4] > 0f) UI.Fill(half, new Color(1f, 1f, 1f, d[o + 4]));
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, h), new Color(0.02f, 0.02f, 0.03f, 1f));

        int a = (int)d[0], b = (int)d[HudStride];
        DrawShare(new Rect(UI.W / 2f - 330, 150, 660, 46), a, b);
        float left = d[HudStride * 2];
        if (left < 30f && left > 27.5f) UI.Text(new Rect(0, 210, UI.W, 60), "30 SECONDS LEFT", 40, UI.Alpha(UI.Accent, Mathf.Clamp01((left - 27.5f) * 2f)), TextAnchor.MiddleCenter, true, 3);
        if (d[HudStride * 2 + 1] > 0f)
            UI.Text(new Rect(0, h / 2 + 130, UI.W, 90), $"{UI.Colored(a.ToString(), Make.PlayerColors[0])}  —  {UI.Colored(b.ToString(), Make.PlayerColors[1])}", 64, Color.white, TextAnchor.MiddleCenter, true, 3);
    }

    /// <summary>A ring over something to paint (gold = the rival's), and just a dot otherwise.</summary>
    static void DrawCrosshair(Vector2 at, SprayPlayer.Aim aim, int player)
    {
        bool live = aim == SprayPlayer.Aim.Bare || aim == SprayPlayer.Aim.Rivals;
        var c = aim == SprayPlayer.Aim.Rivals ? UI.Accent : aim == SprayPlayer.Aim.Mine ? Make.PlayerColors[player] : Color.white;
        UI.Circle(at, 5f, new Color(0, 0, 0, 0.35f));
        UI.Circle(at, 3f, UI.Alpha(c, live || aim == SprayPlayer.Aim.Mine ? 1f : 0.55f));
        if (!live) return;
        for (int k = 0; k < 20; k++)
        {
            float t = k * Mathf.PI / 10f;
            UI.Circle(at + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 17f, 2.2f, UI.Alpha(c, 0.9f));
        }
    }

    /// <summary>Tug-of-war bar: each player's share of everything painted so far.</summary>
    static void DrawShare(Rect r, int a, int b)
    {
        UI.Panel(r, UI.Dark);
        float share = a + b == 0 ? 0.5f : Mathf.Clamp((float)a / (a + b), 0.14f, 0.86f); // always room for the numbers
        var inner = new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12);
        float cut = inner.width * share;
        UI.Fill(new Rect(inner.x, inner.y, cut, inner.height), Make.PlayerColors[0]);
        UI.Fill(new Rect(inner.x + cut, inner.y, inner.width - cut, inner.height), Make.PlayerColors[1]);
        UI.Fill(new Rect(inner.x, inner.y, inner.width, inner.height * 0.4f), new Color(1, 1, 1, 0.15f)); // gloss
        UI.Fill(new Rect(inner.x + cut - 2, r.y, 4, r.height), Color.white);
        UI.Text(new Rect(inner.x + 12, r.y, 120, r.height), a.ToString(), 28, Color.white, TextAnchor.MiddleLeft);
        UI.Text(new Rect(inner.xMax - 132, r.y, 120, r.height), b.ToString(), 28, Color.white, TextAnchor.MiddleRight);
    }
}
