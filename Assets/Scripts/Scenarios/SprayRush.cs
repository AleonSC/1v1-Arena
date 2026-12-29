using UnityEngine;

/// <summary>
/// First-person parkour over voxel rooftops above the mist, at midnight. Click a block to spray it your colour, which glows and
/// lights up everything near it; a block belongs to whoever painted it last. Most blocks when the time runs out wins.
/// The rooftops come from SprayMap, movement from SprayRunner, the view and can from SprayPlayer, the colours from SprayNight.
/// </summary>
public class SprayRush : Scenario
{
    public override string Title => "Spray Rush";
    public override Briefing Briefing => new Briefing
    {
        View = "First person",
        Goal = "Spray more blocks in your colour than your rival.",
        TimeUp = "Most blocks wins",
        Rules = new[]
        {
            ("Spray", "Look at a block and spray it. The outline shows which one."),
            ("Steal", "Gold outline? It's your rival's. Spray over it."),
            ("Climb", "Jump at a ledge. Hold jump to go higher."),
            ("Wall run", "Jump along a wall, then jump again to kick off."),
            ("Yellow pads", "They launch you into the air."),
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

    readonly SprayPlayer[] players = new SprayPlayer[2];
    SprayMap map;
    SprayBot bot;

    public override void BuildWorld()
    {
        // Only for the players: the town works out its own light (see Resources/Spray/Town.shader), all but the moon's shadows.
        Make.Atmosphere(new Color(0.28f, 0.24f, 0.56f), new Color(0.32f, 0.2f, 0.58f), new Color(0.27f, 0.13f, 0.48f), SprayNight.Air, 0.007f);
        Make.Sun(transform, new Color(0.62f, 0.68f, 1f), 0.5f, Quaternion.LookRotation(-SprayNight.Moon).eulerAngles);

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

    // ---------------------------------------------------------------- round logic

    protected override int DecideOnTimeout()
    {
        int a = map.Grid.Painted[0], b = map.Grid.Painted[1];
        return a == b ? -1 : a > b ? 0 : 1;
    }

    public override FpsInput BotFps(int p) => bot.Think(players[p].Eye, players[p].Yaw, players[p].Pitch, Time.deltaTime);

    // ---------------------------------------------------------------- HUD
    // Per player: blocks, what the crosshair is on (SprayPlayer.Aim), hit marker, was it stolen, lost in the mist after a fall.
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
            UI.Text(new Rect(right ? half.xMax - 430 : half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, SprayNight.Neon[i], right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);

            DrawCrosshair(ctr, (SprayPlayer.Aim)(int)d[o + 1], i);
            UI.HitMarker(ctr, d[o + 2], d[o + 3]); // gold when it was the rival's
            if (d[o + 4] > 0f) UI.Fill(half, UI.Alpha(SprayNight.Mist, d[o + 4]));
        }
        if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3, 0, 6, h), new Color(0.02f, 0.02f, 0.03f, 1f));

        int a = (int)d[0], b = (int)d[HudStride];
        DrawShare(new Vector2(UI.W / 2f, 174f), 330f, a, b);
        float left = d[HudStride * 2];
        if (left < 30f && left > 27.5f) UI.Text(new Rect(0, 210, UI.W, 60), "30 SECONDS LEFT", 40, UI.Alpha(SprayNight.Gold, Mathf.Clamp01((left - 27.5f) * 2f)), TextAnchor.MiddleCenter, true, 3);
        if (d[HudStride * 2 + 1] > 0f)
            UI.Text(new Rect(0, h / 2 + 130, UI.W, 90), $"{UI.Colored(a.ToString(), SprayNight.Neon[0])}  —  {UI.Colored(b.ToString(), SprayNight.Neon[1])}", 64, Color.white, TextAnchor.MiddleCenter, true, 3);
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
