using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D side-view platformer: a race up a tall, narrow tower with lava rising underneath. Both players climb
/// the same zig-zag of one-way platforms, so they're always within reach of each other. Three parts:
///   Meadow - gentle warm-up inside the stone shaft.
///   Works  - pop-up spikes and swinging maces.
///   Sky    - the walls end: gusts and lightning, small and crumbling ledges, nothing to stop you falling off.
/// Bubble your rival to yank them back, stomp on them, kick off the walls, ride the springs. Hold the crown
/// for a moment to win, or be the last one out of the lava; on time-out, whoever is higher wins.
/// The camera scrolls, and only the scenery near it is switched on (see Band).
/// </summary>
public class CrownClimb : Scenario
{
    public override string Title => "Crown Climb";
    public override Briefing Briefing => new Briefing
    {
        View = "2D platformer",
        Goal = "Climb the tower, grab the crown and hold it for a second.",
        TimeUp = "Highest player wins",
        Rules = new[]
        {
            ("Lava", "It rises the whole time, faster if someone gets far ahead. Touch it and you're out."),
            ("Jumping", "Hold jump to go higher. You can also jump off each wall once before you land."),
            ("Bubble wave", "Drags your rival toward you if it touches them. Ready again after 2 seconds."),
            ("Stomp", "Land on your rival's head to daze them."),
            ("Traps", "Look out for crumbling ledges, spikes and maces, then wind and lightning at the top. They change every round."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Move", "[A] [D]", "[Left] [Right]", "[Left stick]"),
            new Briefing.Binding("Jump", "[Space]", "[Up]", "[A]"),
            new Briefing.Binding("Bubble wave", "[Click]", "[Enter]", "[RT]"),
        },
    };
    public override float TimeLimit => 120f;

    // Draw order (higher = in front).
    public const int OrderSky = -100, OrderFar = -90, OrderCloud = -85, OrderHills = -80, OrderLevel = 0, OrderCrown = 7, OrderPlayer = 10, OrderLava = 24, OrderFx = 30;

    static readonly Color Dirt = new Color(0.55f, 0.37f, 0.23f), DirtDark = new Color(0.4f, 0.26f, 0.16f);
    static readonly Color Grass = new Color(0.42f, 0.78f, 0.32f), GrassDark = new Color(0.3f, 0.6f, 0.24f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.18f);
    public static readonly Color DustColor = new Color(0.86f, 0.78f, 0.62f, 0.9f);

    public const float TowerHalf = 6.5f; // inner half-width of the tower: keeps both players close
    const float RowGap = 3f;
    const int MeadowRows = 6, WorksRows = 12, SkyRows = 14;
    const float WorksY = MeadowRows * RowGap + 1.5f;
    /// <summary>The walls (and wall kicks) end here. Above it: open sky and the storm.</summary>
    public const float WallTop = (MeadowRows + WorksRows) * RowGap + 1.6f;
    const float SummitY = (MeadowRows + WorksRows + SkyRows) * RowGap + 2.5f;
    public const float CrownY = SummitY + 1.1f;
    const float HoldTime = 1.1f, GrabRange = 1.1f;
    const float MinZoom = 10.2f, MaxZoom = 16f, ViewBottom = -1.2f;

    readonly PlatformerPlayer[] players = new PlatformerPlayer[2];
    readonly List<Ledge> platforms = new List<Ledge>();
    readonly List<Hazard> hazards = new List<Hazard>();
    readonly float[] hold = new float[2]; // 0..1 progress toward claiming the crown
    readonly List<Transform> banners = new List<Transform>(), flames = new List<Transform>(), bands = new List<Transform>();
    PhysicsMaterial2D slippery;
    Transform crown, holdBack, far;
    SpriteRenderer holdFill;
    SpriteRenderer crownHalo;
    Camera cam;
    Lava lava;
    Storm storm;
    float sparkleTimer, holdTick, introTime, camY, zoom = MinZoom;

    // ---------------------------------------------------------------- scenery

    /// <summary>
    /// Parent for scenery at height `y`. Each band is switched off while it's out of view, so a tall
    /// tower costs no more to draw (or send to the online joiner) than a short one.
    /// </summary>
    Transform Band(float y)
    {
        int i = Mathf.Max(0, Mathf.FloorToInt((y - BandBase) / BandHeight));
        while (bands.Count <= i)
        {
            var t = new GameObject("Band " + bands.Count).transform;
            t.SetParent(transform, false);
            bands.Add(t);
        }
        return bands[i];
    }
    const float BandHeight = 5f, BandBase = -5f;

    static void Show(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }

    void HideOffscreen()
    {
        float lo = camY - zoom - 1.5f, hi = camY + zoom + 1.5f;
        for (int i = 0; i < bands.Count; i++)
        {
            float y = BandBase + i * BandHeight;
            Show(bands[i].gameObject, y < hi && y + BandHeight > lo);
        }
        foreach (var l in platforms) Show(l.View.gameObject, l.Top > lo && l.Top < hi + 1f);
        foreach (var h in hazards) if (h is Mace) Show(h.gameObject, h.transform.localPosition.y > lo && h.transform.localPosition.y - Mace.Chain < hi);
    }

    static readonly float[] SkyStops = { -2f, 20f, WallTop - 10f, WallTop + 12f, CrownY };
    static readonly Color[] SkyColors =
    {
        new Color(1f, 0.88f, 0.68f), new Color(0.36f, 0.6f, 0.96f), new Color(0.3f, 0.4f, 0.74f), new Color(0.2f, 0.19f, 0.42f), new Color(0.09f, 0.08f, 0.22f),
    };

    /// <summary>Warm horizon, blue noon, then a dark storm at the top.</summary>
    static Color SkyAt(float y)
    {
        for (int i = 1; i < SkyStops.Length; i++)
            if (y < SkyStops[i]) return Color.Lerp(SkyColors[i - 1], SkyColors[i], Mathf.InverseLerp(SkyStops[i - 1], SkyStops[i], y));
        return SkyColors[SkyColors.Length - 1];
    }

    public override void BuildWorld()
    {
        Make.Atmosphere(Color.white, Color.white, Color.white, Color.white, 0f);
        cam = Make.Cam(transform, "Camera", new Color(0.42f, 0.66f, 0.97f));
        cam.orthographic = true;
        cam.GetComponent<PostFx>().Set(0.12f, 0.92f, 0.28f, 1.12f, 0.2f);
        cam.gameObject.AddComponent<CameraShake>().Magnitude = 0.3f;

        BuildBackground();

        // No friction, or players would stick to walls while pushing against them.
        slippery = new PhysicsMaterial2D("Slippery") { friction = 0f, bounciness = 0f };

        // Ground: dirt with a grassy top.
        Solid(new Vector2(0, -0.5f), new Vector2(60, 1));
        Make.Sprite2D(Band(0), new Vector2(0, -1.6f), new Vector2(60, 3.2f), Dirt, OrderLevel);
        Make.Sprite2D(Band(0), new Vector2(0, -0.12f), new Vector2(60, 0.3f), Grass, OrderLevel + 1);
        for (int i = 0; i < 40; i++)
        {
            float x = Random.Range(-24f, 24f), s = Random.Range(0.25f, 0.45f);
            if (Mathf.Abs(Mathf.Abs(x) - TowerHalf) < 0.8f) continue; // not inside the walls
            Make.Sprite2D(Band(0), new Vector2(x, s * 0.5f), new Vector2(s * 0.7f, s), GrassDark, OrderLevel + 2, Make.Triangle, "Tuft");
        }

        BuildTower();

        BuildRows();
        for (int s = -1; s <= 1; s += 2) SpringPad(new Vector2(s * 5.4f, 0f));

        BuildCrown();

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector2(p == 0 ? -1.2f : 1.2f, 0.5f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 0.9f);
            box.sharedMaterial = slippery;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            players[p] = go.AddComponent<PlatformerPlayer>();
            players[p].Init(this, p, cam);
        }

        lava = new GameObject("Lava").AddComponent<Lava>();
        lava.transform.SetParent(transform, false);
        lava.Init();
        storm = new GameObject("Storm").AddComponent<Storm>();
        storm.transform.SetParent(transform, false);
        storm.Init(players, cam);
        for (int p = 0; p < 2; p++) { players[p].Rival = players[1 - p]; players[p].Ledges = platforms; players[p].Weather = storm; }

        MoveCamera();
    }

    enum Trick { None, Slide, Crumble, Spikes, Mace }

    static Trick[] Shuffled(params Trick[] tricks)
    {
        for (int i = tricks.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var t = tricks[i]; tricks[i] = tricks[j]; tricks[j] = t;
        }
        return tricks;
    }

    /// <summary>
    /// Zig-zag: a wide main ledge alternating sides, plus a small crumbling side step on the other side. Every
    /// route goes through the middle, so players keep running into each other. Which ledges are trapped changes
    /// every round. The Works and the Sky have springs on some side steps: shortcuts, if you can land on them.
    /// </summary>
    void BuildRows()
    {
        float flip = Random.value < 0.5f ? 1f : -1f;
        const Trick none = Trick.None, slide = Trick.Slide, weak = Trick.Crumble, spikes = Trick.Spikes, ball = Trick.Mace;
        var tricks = new List<Trick> { none, slide, none, slide, none, slide };
        tricks.AddRange(Shuffled(spikes, spikes, spikes, spikes, ball, ball, ball, ball, slide, slide, slide, none));
        tricks.AddRange(Shuffled(slide, slide, slide, slide, slide, weak, weak, weak, weak, none, none, none, none, none));
        const int rows = MeadowRows + WorksRows + SkyRows;
        var springs = new List<int>(); // two per part, never so high that one throws you past the next part
        foreach (int first in new[] { MeadowRows + 1, MeadowRows + 6, MeadowRows + WorksRows + 1, MeadowRows + WorksRows + 7 }) springs.Add(first + Random.Range(0, 4));
        for (int row = 1; row <= rows; row++)
        {
            bool inSky = row > MeadowRows + WorksRows, inWorks = !inSky && row > MeadowRows;
            var trick = tricks[row - 1];
            float y = row * RowGap, side = (row % 2 == 0 ? 1f : -1f) * flip;
            bool slides = trick == Trick.Slide;
            float width = inSky ? Random.Range(3.3f, 3.9f) : slides ? 4.4f : Random.Range(4.6f, 5.4f);
            float x = side * (inSky ? Random.Range(1.3f, 1.9f) : slides ? 2f : Random.Range(1.4f, 2.4f));
            var look = trick == Trick.Crumble ? Look.Crumbling : inSky ? Look.Marble : inWorks ? Look.Iron : Look.Grass;
            var main = Platform(new Vector2(x, y), width, look);
            if (slides) main.Slide(inSky ? 2.4f : inWorks ? 2f : 1.6f, inSky ? Random.Range(1.1f, 1.4f) : inWorks ? 1.25f : 0.8f + row * 0.1f);
            if (trick == Trick.Spikes) hazards.Add(main.AddSpikes(-side * Random.Range(0.2f, 1f), 2.2f)); // in the way of the short route
            if (trick == Trick.Mace)
            {
                var mace = new GameObject("Mace").AddComponent<Mace>();
                mace.transform.SetParent(transform, false);
                mace.transform.localPosition = new Vector2(x * 0.6f, y + 0.95f + Mace.Chain); // just clears the ledge
                mace.Init();
                hazards.Add(mace);
            }

            if (row == rows) continue;
            bool spring = springs.Contains(row);
            var step = new Vector2(-side * 4.9f, y + Random.Range(-0.4f, 0.4f));
            Platform(step, inSky ? 2f : 2.4f, spring ? (inSky ? Look.Marble : Look.Iron) : Look.Crumbling);
            if (spring) SpringPad(step + Vector2.up * 0.2f);
        }
        Platform(new Vector2(0, SummitY), 5f, Look.Summit);
    }

    /// <summary>Stone shaft: both players climb the same route inside it. Above it, only a slim ruined spire.</summary>
    void BuildTower()
    {
        const float bottom = BandBase + 4f;
        Color meadowStone = new Color(0.5f, 0.5f, 0.57f), worksStone = new Color(0.4f, 0.34f, 0.38f);
        Color StoneAt(float y) => Color.Lerp(meadowStone, worksStone, Mathf.InverseLerp(WorksY - 2f, WorksY + 2f, y));
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (TowerHalf + 0.6f);
            Solid(new Vector2(x, (WallTop - 2f) / 2f), new Vector2(1.2f, WallTop + 2f));
            int course = 0;
            for (float y = bottom; y < WallTop - 0.05f; y += 0.9f, course++)
            {
                var stone = StoneAt(y);
                var mortar = Make.Shade(stone, 0.72f);
                float h = Mathf.Min(0.9f, WallTop - y);
                var band = Band(y);
                Make.Sprite2D(band, new Vector2(x, y + h / 2f), new Vector2(1.2f, h + 0.02f), stone, OrderLevel + 3, null, "Wall");
                Make.Sprite2D(band, new Vector2(x, y), new Vector2(1.2f, 0.07f), mortar, OrderLevel + 5, null, "Mortar");
                Make.Sprite2D(band, new Vector2(x + (course % 2 == 0 ? -0.2f : 0.25f), y + h / 2f), new Vector2(0.07f, h), mortar, OrderLevel + 5, null, "Joint");
                if (Random.value < 0.3f)
                    Make.Sprite2D(band, new Vector2(x + Random.Range(-0.3f, 0.3f), y + h / 2f), new Vector2(0.45f, h * 0.83f), Make.Vary(stone, 0.12f), OrderLevel + 4, null, "Brick");
                Make.Sprite2D(band, new Vector2(x - side * 0.54f, y + h / 2f), new Vector2(0.12f, h + 0.02f), Color.Lerp(stone, Color.white, 0.3f), OrderLevel + 6, null, "Edge");
            }
            for (int i = -1; i <= 1; i++) // battlements, one broken off
                if (i != side) Make.Sprite2D(Band(WallTop), new Vector2(x + i * 0.4f, WallTop + 0.25f), new Vector2(0.34f, 0.5f), worksStone, OrderLevel - 1, null, "Merlon");
            Make.Sprite2D(Band(WallTop), new Vector2(x, WallTop - 0.12f), new Vector2(1.5f, 0.26f), Make.Shade(worksStone, 1.3f), OrderLevel + 6, null, "Parapet");
            for (float y = 1.5f; y < WorksY; y += Random.Range(2.2f, 4f)) // ivy
                for (int leaf = 0; leaf < 5; leaf++)
                    Make.Sprite2D(Band(y), new Vector2(x - side * Random.Range(0.35f, 0.62f), y + leaf * 0.28f), Vector2.one * Random.Range(0.22f, 0.4f), Make.Vary(GrassDark, 0.2f), OrderLevel + 7, Make.Circle, "Ivy");
            for (float y = WorksY + 2f; y < WallTop - 1f; y += 5.5f) Torch(new Vector2(side * (TowerHalf - 0.25f), y));
        }

        // Shaded back wall with arched windows, so the tower reads as one space. Over the walls it narrows to a spire.
        for (float y = BandBase; y < SummitY - 0.3f; y += BandHeight) // one piece per band
        {
            float from = y, to = Mathf.Min(y + BandHeight, SummitY - 0.3f);
            if (from < WallTop) Back(from, Mathf.Min(to, WallTop), TowerHalf * 2f, Color.Lerp(new Color(0.27f, 0.29f, 0.42f, 0.5f), new Color(0.2f, 0.13f, 0.18f, 0.72f), Mathf.InverseLerp(WorksY - 6f, WorksY + 4f, y)));
            if (to > WallTop) Back(Mathf.Max(from, WallTop), to, 3.6f, new Color(0.3f, 0.28f, 0.42f, 0.8f));
        }
        for (int i = 0; i < 150; i++)
        {
            float y = Random.Range(0.4f, SummitY - 1f), half = y < WallTop ? TowerHalf - 0.6f : 1.2f;
            if (y > WallTop && i % 2 == 0) continue;
            Make.Sprite2D(Band(y), new Vector2(Random.Range(-half, half), y), new Vector2(Random.Range(0.7f, 1.1f), 0.42f), new Color(0.12f, 0.12f, 0.2f, 0.25f), OrderHills + 2, null, "BackBrick");
        }
        int n = 0;
        for (float y = 4.6f; y < SummitY - 3f; y += 3.6f, n++)
        {
            if (Mathf.Abs(y - WallTop) < 2f) continue;
            bool lit = y > WorksY; // firelight inside
            var at = new Vector2(y > WallTop ? 0f : (n % 2 == 0 ? -1f : 1f) * 3.4f, y);
            var glass = lit ? new Color(1f, 0.55f, 0.25f, 0.55f) : new Color(1f, 0.9f, 0.66f, 0.6f);
            Make.Sprite2D(Band(y), at, new Vector2(1.2f, 1.5f), glass, OrderHills + 3, null, "Window");
            Make.Sprite2D(Band(y), at + Vector2.up * 0.75f, new Vector2(1.2f, 1.2f), glass, OrderHills + 3, Make.Circle, "WindowArch");
            Make.Sprite2D(Band(y), at + Vector2.up * 0.3f, new Vector2(0.1f, 2f), new Color(0.24f, 0.25f, 0.36f), OrderHills + 4, null, "WindowBar");
        }

        // Player banners flutter from the battlements.
        for (int p = 0; p < 2; p++)
        {
            float x = (p == 0 ? -1f : 1f) * (TowerHalf + 0.6f);
            Make.Sprite2D(Band(WallTop), new Vector2(x, WallTop + 0.9f), new Vector2(0.1f, 1.8f), new Color(0.35f, 0.25f, 0.2f), OrderLevel - 1, null, "Pole");
            for (int i = 0; i < 5; i++)
                banners.Add(Make.Sprite2D(Band(WallTop), new Vector2(x + 0.2f + i * 0.3f, WallTop + 1.4f), new Vector2(0.32f, 0.85f - i * 0.1f), Make.Shade(Make.PlayerColors[p], 1f - i * 0.05f), OrderLevel - 1, null, "Banner").transform);
        }
    }

    void Back(float from, float to, float width, Color color) =>
        Make.Sprite2D(Band(from), new Vector2(0, (from + to) / 2f), new Vector2(width, to - from), color, OrderHills + 1, null, "BackWall");

    void Torch(Vector2 at)
    {
        var band = Band(at.y);
        Make.Sprite2D(band, at + Vector2.up * 0.3f, new Vector2(2.7f, 2.7f), new Color(1f, 0.55f, 0.2f, 0.16f), OrderHills + 5, Make.Circle, "TorchGlow");
        Make.Sprite2D(band, at + Vector2.down * 0.2f, new Vector2(0.16f, 0.6f), DirtDark, OrderLevel + 7, null, "Torch");
        flames.Add(Make.Sprite2D(band, at + Vector2.up * 0.28f, new Vector2(0.36f, 0.6f), new Color(1f, 0.6f, 0.15f), OrderLevel + 8, Make.Triangle, "Flame").transform);
        flames.Add(Make.Sprite2D(band, at + Vector2.up * 0.2f, new Vector2(0.2f, 0.36f), new Color(1f, 0.92f, 0.5f), OrderLevel + 9, Make.Triangle, "Flame").transform);
    }

    void SpringPad(Vector2 pos)
    {
        var go = new GameObject("Spring").transform;
        go.SetParent(transform, false);
        go.localPosition = pos;
        Make.Sprite2D(go, new Vector2(0, 0.1f), new Vector2(1.3f, 0.2f), new Color(0.3f, 0.3f, 0.36f), OrderLevel + 2, null, "Base");
        var pad = go.gameObject.AddComponent<Spring>();
        pad.Coil = Make.Sprite2D(go, new Vector2(0, 0.28f), new Vector2(0.7f, 0.24f), new Color(0.75f, 0.76f, 0.82f), OrderLevel + 2, null, "Coil").transform;
        pad.Plate = Make.Sprite2D(go, new Vector2(0, 0.44f), new Vector2(1.2f, 0.16f), new Color(1f, 0.45f, 0.35f), OrderLevel + 3, null, "Plate").transform;
        pad.Players = players;
        pad.Scenario = this;
    }

    void BuildBackground()
    {
        const float strip = 1.25f;
        for (float y = BandBase + 3f; y < CrownY + MaxZoom * 2f; y += strip)
            Make.Sprite2D(Band(y), new Vector2(0, y + strip / 2f), new Vector2(60, strip + 0.04f), SkyAt(y), OrderSky, null, "Sky");

        // Sun and mountains hang back as the camera climbs (see MoveCamera), so they stay in sight for longer.
        far = new GameObject("Far").transform;
        far.SetParent(transform, false);
        Make.Sprite2D(far, new Vector2(10.5f, 13f), new Vector2(7f, 7f), new Color(1f, 0.95f, 0.7f, 0.25f), OrderSky + 1, Make.Circle, "SunHalo");
        Make.Sprite2D(far, new Vector2(10.5f, 13f), new Vector2(5f, 5f), new Color(1f, 0.95f, 0.7f, 0.35f), OrderSky + 1, Make.Circle, "SunHalo");
        Make.Sprite2D(far, new Vector2(10.5f, 13f), new Vector2(3.6f, 3.6f), new Color(1f, 0.96f, 0.75f), OrderSky + 2, Make.Circle, "Sun");
        for (int i = 0; i < 7; i++)
        {
            float x = -24f + i * 8f + Random.Range(-1.5f, 1.5f), hgt = Random.Range(7f, 11f);
            Make.Sprite2D(far, new Vector2(x, hgt * 0.5f - 1f), new Vector2(hgt * 1.4f, hgt), Make.Vary(new Color(0.56f, 0.66f, 0.84f), 0.05f), OrderFar, Make.Triangle, "Mountain");
            Make.Sprite2D(far, new Vector2(x, hgt - 1f - hgt * 0.14f), new Vector2(hgt * 0.4f, hgt * 0.28f), new Color(0.95f, 0.97f, 1f), OrderFar + 1, Make.Triangle, "Snow");
        }
        var paleHill = new Color(0.6f, 0.78f, 0.62f);
        for (int i = 0; i < 9; i++) // a paler, farther row first
        {
            float s = Random.Range(10f, 15f);
            Make.Sprite2D(far, new Vector2(-25f + i * 6.5f, 0.2f - s * 0.1f), new Vector2(s, s * 0.6f), Make.Vary(paleHill, 0.05f), OrderHills - 1, Make.Circle, "FarHill");
        }
        Make.Sprite2D(far, new Vector2(0, -20.5f), new Vector2(64, 40), paleHill, OrderHills - 2, null, "Plain");

        for (float y = 8f; y < CrownY + 12f; y += 2.8f) // white puffs lower down, thunderheads round the top
        {
            float dark = Mathf.InverseLerp(WallTop - 14f, WallTop + 4f, y);
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(Band(y), false);
            cloud.localPosition = new Vector2(Random.Range(-26f, 26f), y);
            for (int j = 0; j < 4; j++)
            {
                float s = Random.Range(1.4f, 2.4f) * (1f + dark * 0.8f);
                Make.Sprite2D(cloud, new Vector2((j * 0.9f - 1.3f) * (1f + dark * 0.8f), (j % 2) * 0.4f), new Vector2(s, s * 0.8f), Color.Lerp(new Color(1, 1, 1, 0.92f), new Color(0.3f, 0.29f, 0.45f, 0.9f), dark), OrderCloud, Make.Circle, "Puff");
            }
            cloud.gameObject.AddComponent<Drifter>().Speed = Random.Range(0.3f, 0.8f) * (1f + dark * 2f);
        }
        for (int i = 0; i < 150; i++)
        {
            float y = Random.Range(WallTop + 6f, CrownY + 18f), s = Random.Range(0.06f, 0.16f);
            Make.Sprite2D(Band(y), new Vector2(Random.Range(-28f, 28f), y), new Vector2(s, s), new Color(1f, 1f, 0.92f, Random.Range(0.3f, 0.9f)), OrderSky + 1, Make.Circle, "Star");
        }

        for (int i = 0; i < 24; i++) // pine trees on the near hills
        {
            float x = Random.Range(8.5f, 23f) * (i % 2 == 0 ? 1f : -1f), h = Random.Range(1.4f, 2.8f), y = Random.Range(0f, 1.2f);
            var green = Make.Vary(new Color(0.25f, 0.5f, 0.36f), 0.15f);
            Make.Sprite2D(Band(0), new Vector2(x, y), new Vector2(0.16f, 0.6f), DirtDark, OrderHills + 1, null, "Trunk");
            Make.Sprite2D(Band(0), new Vector2(x, y + h * 0.45f), new Vector2(h * 0.6f, h * 0.7f), green, OrderHills + 2, Make.Triangle, "Pine");
            Make.Sprite2D(Band(0), new Vector2(x, y + h * 0.75f), new Vector2(h * 0.45f, h * 0.6f), Color.Lerp(green, Color.white, 0.08f), OrderHills + 3, Make.Triangle, "Pine");
        }
        for (int i = 0; i < 8; i++)
        {
            float s = Random.Range(9f, 14f);
            Make.Sprite2D(Band(0), new Vector2(-24f + i * 7f, -s * 0.22f), new Vector2(s, s * 0.7f), Make.Vary(new Color(0.48f, 0.72f, 0.46f), 0.06f), OrderHills, Make.Circle, "Hill");
        }
    }

    void Solid(Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Collider");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider2D>().size = size;
    }

    enum Look { Grass, Iron, Marble, Crumbling, Summit }

    Ledge Platform(Vector2 pos, float width, Look look)
    {
        // Collision: a thin one-way box whose top is at pos.y + 0.2.
        var go = new GameObject("Platform");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, 0.4f);
        col.usedByEffector = true;
        go.AddComponent<PlatformEffector2D>().useOneWay = true;
        var ledge = go.AddComponent<Ledge>();
        ledge.Init(this, width, look == Look.Crumbling);
        platforms.Add(ledge);

        // Looks: rounded slab with a grass (or gold) top. Crumbling steps are cracked, bare stone.
        bool summit = look == Look.Summit, weak = look == Look.Crumbling;
        Color body = Dirt, under = DirtDark, topColor = Grass;
        if (summit) { body = new Color(0.93f, 0.9f, 0.84f); under = new Color(0.75f, 0.72f, 0.68f); topColor = Gold; }
        else if (weak) { body = new Color(0.72f, 0.62f, 0.5f); under = new Color(0.5f, 0.42f, 0.34f); topColor = new Color(0.88f, 0.8f, 0.66f); }
        else if (look == Look.Iron) { body = new Color(0.36f, 0.35f, 0.42f); under = new Color(0.22f, 0.21f, 0.27f); topColor = new Color(0.78f, 0.5f, 0.28f); }
        else if (look == Look.Marble) { body = new Color(0.68f, 0.7f, 0.84f); under = new Color(0.46f, 0.47f, 0.64f); topColor = new Color(0.9f, 0.95f, 1f); }
        var art = ledge.Art;
        Make.Sprite2D(art, new Vector2(0, -0.6f), new Vector2(width - 0.4f, 0.35f), new Color(0, 0, 0, 0.12f), OrderLevel - 1, null, "Shadow");
        Make.Sprite2D(art, new Vector2(0, -0.08f), new Vector2(width - 0.5f, 0.56f), body, OrderLevel);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(art, new Vector2(s * (width / 2f - 0.28f), -0.08f), new Vector2(0.56f, 0.56f), body, OrderLevel, Make.Circle);
        Make.Sprite2D(art, new Vector2(0, -0.3f), new Vector2(width - 0.6f, 0.1f), under, OrderLevel + 1);
        Make.Sprite2D(art, new Vector2(0, 0.14f), new Vector2(width, 0.16f), topColor, OrderLevel + 2);
        for (int s = -1; s <= 1; s += 2)
            Make.Sprite2D(art, new Vector2(s * (width / 2f), 0.14f), new Vector2(0.16f, 0.16f), topColor, OrderLevel + 2, Make.Circle);

        if (weak)
        {
            for (int i = -1; i <= 1; i++)
                Make.Sprite2D(art, new Vector2(i * 0.65f, -0.05f), new Vector2(0.06f, 0.42f), under, OrderLevel + 1, null, "Crack").transform.localRotation = Quaternion.Euler(0, 0, 25f * (i == 0 ? -1f : 1f));
            return ledge;
        }
        if (look == Look.Iron)
            for (float x = -width / 2f + 0.4f; x < width / 2f - 0.2f; x += (width - 0.8f) / 4f) // rivets
                Make.Sprite2D(art, new Vector2(x, -0.08f), new Vector2(0.13f, 0.13f), topColor, OrderLevel + 1, Make.Circle, "Rivet");
        if (look != Look.Grass) return ledge;
        for (float x = -width / 2f + 0.3f; x < width / 2f - 0.2f; x += Random.Range(0.35f, 0.7f)) // grass blades and hanging roots
        {
            float h = Random.Range(0.14f, 0.3f);
            Make.Sprite2D(art, new Vector2(x, 0.2f + h * 0.5f), new Vector2(h * 0.7f, h), GrassDark, OrderLevel + 1, Make.Triangle, "Blade");
        }
        if (Random.value < 0.7f) // a little flower
        {
            float fx = Random.Range(-width / 2f + 0.5f, width / 2f - 0.5f);
            Make.Sprite2D(art, new Vector2(fx, 0.38f), new Vector2(0.06f, 0.3f), GrassDark, OrderLevel + 1);
            Make.Sprite2D(art, new Vector2(fx, 0.55f), new Vector2(0.24f, 0.24f), Make.Vary(new Color(1f, 0.45f, 0.6f), 0.15f), OrderLevel + 2, Make.Circle);
            Make.Sprite2D(art, new Vector2(fx, 0.55f), new Vector2(0.1f, 0.1f), Gold, OrderLevel + 3, Make.Circle);
        }
        return ledge;
    }

    void BuildCrown()
    {
        crown = new GameObject("Crown").transform;
        crown.SetParent(transform, false);
        crown.localPosition = new Vector2(0, CrownY);
        crownHalo = Make.Sprite2D(crown, Vector2.zero, new Vector2(2.6f, 2.6f), new Color(1f, 0.9f, 0.4f, 0.3f), OrderCrown - 1, Make.Circle, "Halo");
        Make.Sprite2D(crown, new Vector2(0, -0.22f), new Vector2(1.1f, 0.36f), Gold, OrderCrown);
        for (int i = -1; i <= 1; i++)
        {
            Make.Sprite2D(crown, new Vector2(i * 0.38f, 0.12f), new Vector2(0.38f, i == 0 ? 0.62f : 0.5f), Gold, OrderCrown, Make.Triangle);
            Make.Sprite2D(crown, new Vector2(i * 0.38f, i == 0 ? 0.45f : 0.39f), new Vector2(0.14f, 0.14f), i == 0 ? new Color(1f, 0.25f, 0.3f) : new Color(0.3f, 0.6f, 1f), OrderCrown + 1, Make.Circle);
        }
        Make.Sprite2D(crown, new Vector2(0, -0.22f), new Vector2(0.18f, 0.18f), new Color(0.3f, 1f, 0.6f), OrderCrown + 1, Make.Circle, "Gem");

        // Claim bar over the crown, hidden until someone reaches it.
        holdBack = Make.Sprite2D(transform, new Vector2(0, CrownY + 1.25f), new Vector2(2.6f, 0.36f), new Color(0.05f, 0.05f, 0.08f, 0.85f), OrderFx + 1, null, "HoldBack").transform;
        holdFill = Make.Sprite2D(transform, new Vector2(0, CrownY + 1.25f), new Vector2(0f, 0.22f), Color.white, OrderFx + 2, null, "HoldFill");
        holdBack.gameObject.SetActive(false);
    }

    protected override void Update()
    {
        base.Update();
        if (crown == null) return; // HUD-only copy on an online client has no world
        MoveCamera();
        // Crown idles (bob, tilt, pulsing halo) even during the intro.
        crown.localPosition = new Vector2(0, CrownY + Mathf.Sin(Time.time * 2.5f) * 0.15f);
        crown.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.7f) * 8f);
        crownHalo.transform.localScale = Vector3.one * (2.4f + 0.4f * Mathf.Sin(Time.time * 4f) + 1.6f * Mathf.Max(hold[0], hold[1]));
        for (int i = 0; i < banners.Count; i++)
        {
            var b = banners[i].localPosition;
            b.y = WallTop + 1.4f + Mathf.Sin(Time.time * 5f - i % 5 * 0.9f) * 0.05f * (i % 5 + 1);
            banners[i].localPosition = b;
        }
        for (int i = 0; i < flames.Count; i++)
        {
            float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(i * 7.3f, Time.time * 6f);
            flames[i].localScale = i % 2 == 0 ? new Vector3(0.36f, 0.6f * flicker, 1f) : new Vector3(0.2f, 0.36f * flicker, 1f);
        }
        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer <= 0f && crown.gameObject.activeSelf && camY + zoom > CrownY - 2f)
        {
            sparkleTimer = 0.25f;
            Fx.Burst2D(transform, (Vector2)crown.position + Random.insideUnitCircle * 0.8f, new Color(1f, 0.97f, 0.7f), 1, 0.6f, 0.15f, 0.6f, 0f, OrderFx);
        }
    }

    /// <summary>
    /// Keep both players in view, zooming out if they're far apart, with extra room above. During the 3-2-1,
    /// sweep down from the crown to show how far there is to go.
    /// </summary>
    void MoveCamera()
    {
        float y0 = players[0].transform.position.y, y1 = players[1].transform.position.y, lo = Mathf.Min(y0, y1), hi = Mathf.Max(y0, y1);
        float wantZoom = Mathf.Clamp((hi - lo + 6.5f) * 0.5f, MinZoom, MaxZoom), dt = Time.deltaTime;
        bool intro = !IsPlaying && !HasResult;
        zoom = intro ? wantZoom : Mathf.Lerp(zoom, wantZoom, 1f - Mathf.Exp(-3f * dt));
        float want = Mathf.Max(ViewBottom + zoom, Mathf.Min((lo + hi) * 0.5f + 3f, lo - 2.5f + zoom));
        if (HasResult) want = players[0].InPlay && players[1].InPlay ? camY : lava.Level - 2.5f + zoom; // stay on the finish: crown or splash
        if (intro)
        {
            if (CountingDown) introTime += dt; // wait at the crown while they read
            camY = Mathf.Lerp(CrownY - 2f, want, Mathf.SmoothStep(0f, 1f, (introTime - 0.1f) / 2.7f));
        }
        else camY = Mathf.Lerp(camY, want, 1f - Mathf.Exp((want < camY ? -9f : -5f) * dt)); // quicker down, to keep up with a fall

        cam.orthographicSize = zoom;
        cam.transform.localPosition = new Vector3(0, camY, -10); // CameraShake adds its offset after this
        far.localPosition = new Vector2(0, Mathf.Max(0f, camY - ViewBottom - MinZoom) * 0.6f);
        HideOffscreen();
    }

    /// <summary>The bubble waves, once both players have moved. Both are looked at before either is caught, so two that touch at the same moment both count.</summary>
    void LateUpdate()
    {
        if (!IsPlaying) return;
        bool caught1 = players[0].SpreadWave(Time.deltaTime), caught0 = players[1].SpreadWave(Time.deltaTime);
        if (caught0) players[0].Bubble();
        if (caught1) players[1].Bubble();
    }

    protected override void Tick()
    {
        int leader = !players[1].InPlay || (players[0].InPlay && players[0].transform.position.y >= players[1].transform.position.y) ? 0 : 1;
        var top = (Vector2)players[leader].transform.position;
        lava.Rise(Elapsed, Progress, top.y);
        storm.Tick(top);

        foreach (var h in hazards)
            foreach (var p in players)
                if (h.Hits(p.transform.position, out var knock)) p.Hurt(knock);

        // Into the lava: out. If both go at once it's a draw.
        bool burned0 = Burned(0), burned1 = Burned(1);
        if (burned0 || burned1)
        {
            for (int p = 0; p < 2; p++)
            {
                if (p == 0 ? !burned0 : !burned1) continue;
                lava.Splash(players[p].transform.position.x, Make.PlayerColors[p]);
                players[p].KnockOut();
            }
            Fx.Shake(cam, 0.7f);
            Sfx.Play(Sound.Splash);
            Sfx.Play(Sound.PlayerDie);
            DeclareWinner(burned0 && burned1 ? -1 : burned0 ? 1 : 0);
            return;
        }

        // Hold on to the crown to claim it. Nobody gains while both are on it; getting stomped or bubbled drops it.
        bool on0 = Holding(0), on1 = Holding(1);
        for (int p = 0; p < 2; p++)
        {
            bool mine = p == 0 ? on0 : on1, theirs = p == 0 ? on1 : on0;
            if (mine && !theirs) hold[p] += Time.deltaTime / HoldTime;
            else if (!mine) hold[p] = players[p].Helpless ? 0f : Mathf.Max(0f, hold[p] - Time.deltaTime * 2f);
        }

        int lead = hold[0] >= hold[1] ? 0 : 1;
        float best = Mathf.Clamp01(hold[lead]);
        holdBack.gameObject.SetActive(best > 0f);
        holdFill.color = on0 && on1 ? Color.Lerp(Color.white, Gold, Mathf.PingPong(Time.time * 6f, 1f)) : Color.Lerp(Make.PlayerColors[lead], Color.white, 0.15f);
        holdFill.transform.localScale = new Vector3(2.4f * best, 0.22f, 1f);
        holdFill.transform.localPosition = new Vector2(-1.2f * (1f - best), CrownY + 1.25f);

        holdTick -= Time.deltaTime;
        if (best > 0f && on0 != on1 && holdTick <= 0f)
        {
            holdTick = 0.14f;
            Sfx.Play(Sound.Beep, 0.5f, 1f + best);
            Fx.Burst2D(transform, crown.position, Gold, 2, 4f, 0.2f, 0.4f, 0f, OrderFx);
        }

        for (int p = 0; p < 2; p++)
        {
            if (hold[p] < 1f) continue;
            Fx.Burst2D(transform, crown.position, Gold, 40, 11f, 0.4f, 1f, 8f, OrderFx);
            Fx.Burst2D(transform, crown.position, Make.PlayerColors[p], 24, 8f, 0.35f, 0.9f, 8f, OrderFx);
            Fx.Shake(cam, 0.4f);
            Sfx.Play(Sound.Pickup);
            crown.gameObject.SetActive(false);
            holdBack.gameObject.SetActive(false);
            holdFill.gameObject.SetActive(false);
            DeclareWinner(p);
            return;
        }
    }

    bool Burned(int p) => players[p].transform.position.y - 0.2f < lava.Level;

    bool Holding(int p) => !players[p].Helpless && Vector2.Distance(players[p].transform.position, crown.position) < GrabRange;

    protected override int DecideOnTimeout()
    {
        float y0 = players[0].transform.position.y, y1 = players[1].transform.position.y;
        if (Mathf.Abs(y0 - y1) < 0.5f) return -1;
        return y0 > y1 ? 0 : 1;
    }

    // ---------------------------------------------------------------- HUD: height race

    public override float[] HudData() => new[]
    {
        Mathf.Clamp01(players[0].transform.position.y / CrownY),
        Mathf.Clamp01(players[1].transform.position.y / CrownY),
        Mathf.Clamp01(lava.Level / CrownY),
        storm.Gustiness,
    };

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < 4) return;
        var track = new Rect(36, 220, 44, 640);
        UI.Panel(new Rect(track.x - 8, track.y - 60, track.width + 16, track.height + 80), UI.Alpha(UI.Dark, 0.75f));
        UI.Panel(new Rect(track.center.x - 4, track.y, 8, track.height), new Color(1, 1, 1, 0.25f));
        foreach (float zone in new[] { WorksY, WallTop })
            UI.Panel(new Rect(track.x + 6, track.yMax - zone / CrownY * track.height - 2, track.width - 12, 4), new Color(1, 1, 1, 0.3f));
        if (d[2] > 0f) UI.Panel(new Rect(track.x, track.yMax - d[2] * track.height, track.width, d[2] * track.height + 6), new Color(1f, 0.42f, 0.1f, 0.9f));
        UI.Circle(new Vector2(track.center.x, track.y - 28), 16, Gold);
        for (int i = 0; i < 2; i++)
        {
            float y = track.yMax - d[i] * track.height;
            var r = new Rect(track.center.x - 16 + (i == 0 ? -6 : 6), y - 16, 32, 32);
            UI.Panel(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.black);
            UI.Panel(r, Make.PlayerColors[i]);
        }
        if (Mathf.Abs(d[3]) > 0.1f) // gust coming, or blowing
        {
            bool blowing = Mathf.Abs(d[3]) > 0.3f;
            UI.Text(new Rect(UI.W / 2f - 300, 985, 600, 60), d[3] > 0f ? "WIND  >>>" : "<<<  WIND", blowing ? 44 : 32, UI.Alpha(Color.white, blowing ? 0.95f : 0.4f + 0.5f * UI.Pulse(14f)));
        }
    }

    // ---------------------------------------------------------------- Bot

    float botPause, botNextPauseCheck, botLandX;

    public override int BotThink(int p)
    {
        var me = players[p];
        var pos = (Vector2)me.transform.position;
        float feet = pos.y - 0.45f;

        Vector2 foe = players[1 - p].transform.position;
        bool fierce = Bot.Skill > 0.3f;

        if (!me.OnGround)
        {
            if (!me.Rising && fierce && pos.y - foe.y > 0.5f && pos.y - foe.y < 3f && Mathf.Abs(foe.x - pos.x) < 1.6f) return BotSteer(pos.x, foe.x); // stomp!
            if (me.Rising) return Bot.Bit(Controls.Up) | BotSteer(pos.x, botLandX); // keep the jump going, drift over the landing spot
            return BotSteer(pos.x, BotCatch(pos.x, feet)); // falling: get over the nearest ledge below
        }

        // Easy bots hesitate now and then.
        botNextPauseCheck -= Time.deltaTime;
        if (botNextPauseCheck <= 0f)
        {
            botNextPauseCheck = 1f;
            if (Random.value < Bot.BySkill(0.35f, 0f)) botPause = Random.Range(0.3f, 0.8f);
        }
        botPause -= Time.deltaTime;
        if (botPause > 0f) return 0;

        // Both at the crown: hop on their head rather than share it.
        if (fierce && crown.position.y - pos.y < 1.2f && Mathf.Abs(foe.y - pos.y) < 0.6f && Mathf.Abs(foe.x - pos.x) < 3f)
        {
            botLandX = foe.x;
            return Bot.Tap(Controls.Up);
        }

        // Pick the reachable platform above that's closest sideways; one-way platforms let us jump up through it.
        float targetX = crown.position.x, slack = 0.3f;
        bool jump = false;
        if (crown.position.y - pos.y > 1.2f)
        {
            float bestScore = float.MaxValue;
            foreach (var plat in platforms)
            {
                if (!plat.Solid) continue;
                float rise = plat.Top - feet;
                if (rise < 0.3f || rise > 3.45f) continue;
                if (plat.Dangerous && fierce) continue; // wait for the spikes to go down
                float x = plat.X + plat.SpeedX * 0.5f; // where it will be when we land
                float score = Mathf.Abs(x - pos.x) - plat.Width * 0.25f;
                if (score < bestScore) { bestScore = score; targetX = x; slack = plat.Width / 2f - 0.4f; }
            }
            if (bestScore == float.MaxValue) return 0; // nothing safe to reach yet: stay put
            jump = Mathf.Abs(targetX - pos.x) < slack + 1.6f; // a jump easily drifts that far
        }
        botLandX = targetX;

        if (jump) return Bot.Tap(Controls.Up);
        return BotSteer(pos.x, targetX);
    }

    /// <summary>Where to steer while falling: the nearest safe spot on the easiest ledge below.</summary>
    float BotCatch(float x, float feet)
    {
        float best = float.MaxValue, at = 0f;
        foreach (var plat in platforms)
        {
            if (!plat.Solid || plat.Top > feet + 0.05f) continue;
            float inset = Mathf.Max(0f, plat.Width / 2f - 0.5f), spot = Mathf.Clamp(x, plat.X - inset, plat.X + inset);
            float score = Mathf.Abs(spot - x) + (feet - plat.Top) * 0.6f;
            if (score < best) { best = score; at = spot; }
        }
        return at;
    }

    static int BotSteer(float x, float targetX) =>
        Mathf.Abs(targetX - x) > 0.25f ? Bot.Bit(targetX > x ? Controls.Right : Controls.Left) : 0;

    // The bubble reads Controls.Fps(...).Fire, so the bot "clicks" here. Only worth it on a rival who's ahead.
    public override FpsInput BotFps(int p)
    {
        var input = new FpsInput();
        var me = players[p];
        if (me == null) return input;
        input.JumpHeld = true; // bots always take the full jump
        Vector2 d = players[1 - p].transform.position - me.transform.position;
        input.Fire = d.y > 1f && d.magnitude < PlatformerPlayer.PullRange * Bot.BySkill(0.4f, 0.65f) && me.AttackReady && Bot.Chance(Bot.BySkill(0.03f, 0.25f));
        return input;
    }
}

/// <summary>A one-way platform. Can slide side to side (carrying whoever stands on it) or crumble when stood on.</summary>
public class Ledge : MonoBehaviour
{
    const float CrumbleDelay = 0.7f, RegrowTime = 3f;

    public float Width { get; private set; }
    public float X => transform.position.x;
    /// <summary>Height of the walkable surface.</summary>
    public float Top => transform.position.y + 0.2f;
    public bool Solid => box.enabled;
    /// <summary>Sideways speed right now, for carrying riders.</summary>
    public float SpeedX { get; private set; }
    /// <summary>All sprites go under here, so they can shake and drop without moving the collider.</summary>
    public Transform Art { get; private set; }
    /// <summary>Holds Art. Switched off while the ledge is out of view.</summary>
    public Transform View { get; private set; }
    /// <summary>Has spikes that are out, or about to be.</summary>
    public bool Dangerous => spikes != null && spikes.Dangerous;

    Scenario scenario;
    BoxCollider2D box;
    Rigidbody2D rb;
    Spikes spikes;
    bool weak;
    float centre, reach, rate, phase, breaking = -1f, gone;

    public void Init(Scenario s, float width, bool crumbles)
    {
        scenario = s; Width = width; weak = crumbles;
        box = GetComponent<BoxCollider2D>();
        View = new GameObject("View").transform;
        View.SetParent(transform, false);
        Art = new GameObject("Art").transform;
        Art.SetParent(View, false);
    }

    public Spikes AddSpikes(float offsetX, float width)
    {
        spikes = gameObject.AddComponent<Spikes>();
        spikes.Init(this, offsetX, width);
        return spikes;
    }

    public void Slide(float distance, float radiansPerSecond)
    {
        reach = distance; rate = radiansPerSecond;
        centre = transform.localPosition.x;
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    /// <summary>Let someone drop straight through (or stop letting them).</summary>
    public void LetThrough(Collider2D who, bool pass) => Physics2D.IgnoreCollision(box, who, pass);

    /// <summary>Is a player-sized box centred here overlapping the slab?</summary>
    public bool Overlaps(Vector2 p) =>
        Mathf.Abs(p.x - X) < Width / 2f + 0.45f && p.y - 0.45f < Top - 0.05f && p.y + 0.45f > Top - 0.4f;

    /// <summary>Someone is standing here.</summary>
    public void Press()
    {
        if (!weak || breaking >= 0f || !Solid) return;
        breaking = CrumbleDelay;
        Sfx.Play(Sound.Crumble, 0.35f, 1.3f);
    }

    void FixedUpdate()
    {
        if (rb == null || !scenario.IsPlaying) { SpeedX = 0f; return; }
        phase += Time.fixedDeltaTime * rate;
        float x = centre + Mathf.Sin(phase) * reach;
        SpeedX = Mathf.Cos(phase) * reach * rate;
        rb.MovePosition(new Vector2(x, rb.position.y));
    }

    void Update()
    {
        if (!weak) return;
        float dt = Time.deltaTime;
        if (breaking >= 0f)
        {
            breaking -= dt;
            Art.localPosition = Random.insideUnitCircle * 0.05f;
            if (breaking >= 0f) return;
            box.enabled = false;
            gone = RegrowTime;
            Art.gameObject.SetActive(false);
            for (int i = -2; i <= 2; i++)
                Fx.Burst2D(scenario.transform, (Vector2)transform.position + Vector2.right * i * Width * 0.2f, new Color(0.72f, 0.62f, 0.5f), 3, 3f, 0.42f, 0.8f, 18f, CrownClimb.OrderFx);
            Sfx.Play(Sound.Crumble, 0.8f);
        }
        else if (gone > 0f)
        {
            gone -= dt;
            if (gone > 0f) return;
            box.enabled = true;
            Art.gameObject.SetActive(true);
            Art.localPosition = Vector3.zero;
            Art.localScale = Vector3.zero;
        }
        else Art.localScale = Vector3.MoveTowards(Art.localScale, Vector3.one, dt * 8f); // pop back in
    }
}

/// <summary>Launches a player who lands on it.</summary>
public class Spring : MonoBehaviour
{
    const float Launch = 21.5f;
    public PlatformerPlayer[] Players;
    public Scenario Scenario;
    public Transform Coil, Plate;
    float stretch, rest;

    void Update()
    {
        rest -= Time.deltaTime;
        stretch = Mathf.Lerp(stretch, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        Coil.localScale = new Vector3(0.7f, 0.24f + stretch, 1f);
        Coil.localPosition = new Vector2(0, 0.28f + stretch * 0.5f);
        Plate.localPosition = new Vector2(0, 0.44f + stretch);
        if (!Scenario.IsPlaying || rest > 0f) return;
        foreach (var p in Players)
        {
            if (p == null || p.Rising) continue;
            var d = p.transform.position - transform.position;
            if (Mathf.Abs(d.x) > 0.75f || d.y < 0f || d.y > 0.95f) continue;
            p.Launch(Launch);
            stretch = 0.8f;
            rest = 0.25f;
            Fx.Burst2D(Scenario.transform, transform.position + Vector3.up * 0.5f, new Color(1f, 0.8f, 0.5f), 10, 6f, 0.25f, 0.4f, 0f, CrownClimb.OrderFx, Vector2.up);
            Sfx.Play(Sound.Spring);
            return;
        }
    }
}

public class PlatformerPlayer : MonoBehaviour
{
    public int Index { get; private set; }
    public PlatformerPlayer Rival { get; set; }
    public List<Ledge> Ledges { get; set; }
    public Storm Weather { get; set; }
    /// <summary>False once the lava got us.</summary>
    public bool InPlay => gameObject.activeSelf;

    const float MoveSpeed = 8f, Accel = 75f, AirAccel = 50f, JumpSpeed = 15f, JumpCut = 0.45f, MaxFall = 20f;
    const float CoyoteTime = 0.1f, JumpBuffer = 0.12f;
    const float WallSlideSpeed = 3f, WallKickX = 9.5f, WallKickY = 14f, WallKickLock = 0.18f;
    const float StompBounce = 13f, StompStun = 0.5f, TrapStun = 0.55f, TrapImmunity = 1f;
    const float PullSpeed = 13f, PullTime = 0.25f, PullGap = 1.2f, AttackCooldown = 2f, HitImmunity = 0.6f;
    /// <summary>How far the bubble wave reaches, in every direction (about four rows).</summary>
    public const float PullRange = 12f;
    const float WaveGrow = 0.15f, WaveTime = 0.4f; // seconds to reach full size / before it fades

    public bool AttackReady => attackCooldown <= 0f && !Helpless;
    /// <summary>Dazed by a stomp, or being dragged along in a bubble.</summary>
    public bool Helpless => stun > 0f || pull > 0f;
    public bool OnGround => coyote > 0f;
    public bool Rising => rb.Vel().y > 0.5f;

    Scenario scenario;
    Rigidbody2D rb;
    Collider2D col;
    Camera cam;
    Transform visual, stars, bubble;
    SpriteRenderer body, waveLook;
    readonly Transform[] pupils = new Transform[2], scarf = new Transform[5];
    Color color;
    Vector2 squash = Vector2.one;
    static readonly Color BubbleColor = new Color(0.72f, 0.93f, 1f);
    readonly List<Ledge> passing = new List<Ledge>(); // ledges we're being pulled down through
    float stun, pull, wave, noStomp, immune, trapProof, attackCooldown, facing = 1f, dustTimer, airTime, blinkTimer = 2f, starSpin;
    float coyote, buffer, kickLock, lastFall, trail;
    int lastWall;
    bool wasGrounded = true, fireWasHeld, jumping;

    public void Init(Scenario s, int index, Camera camera)
    {
        scenario = s; Index = index; cam = camera;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        color = Make.PlayerColors[index];
        facing = index == 0 ? 1f : -1f;
        BuildLook();
    }

    void BuildLook()
    {
        // Visual pivot sits at the feet so squash & stretch looks grounded.
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        visual.localPosition = new Vector2(0, -0.45f);
        const int o = CrownClimb.OrderPlayer;
        Make.Sprite2D(visual, new Vector2(0, 0.45f), new Vector2(1.04f, 1.04f), new Color(0.1f, 0.08f, 0.14f), o - 1, null, "Outline");
        body = Make.Sprite2D(visual, new Vector2(0, 0.45f), new Vector2(0.9f, 0.9f), color, o, null, "Body");
        Make.Sprite2D(visual, new Vector2(0, 0.08f), new Vector2(0.9f, 0.16f), Make.Shade(color, 0.6f), o + 1, null, "Feet");
        Make.Sprite2D(visual, new Vector2(0, 0.83f), new Vector2(0.9f, 0.14f), Color.Lerp(color, Color.white, 0.35f), o + 1, null, "Shine");
        Make.Sprite2D(visual, new Vector2(0, 0.25f), new Vector2(0.96f, 0.15f), Color.Lerp(color, Color.white, 0.75f), o + 1, null, "Collar");
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.17f : 0.17f;
            Make.Sprite2D(visual, new Vector2(x, 0.56f), new Vector2(0.22f, 0.28f), Color.white, o + 2, null, "Eye");
            pupils[i] = Make.Sprite2D(visual, new Vector2(x, 0.54f), new Vector2(0.11f, 0.16f), new Color(0.08f, 0.08f, 0.12f), o + 3, null, "Pupil").transform;
        }
        // A scarf that trails behind (world-space, so it streams with motion).
        for (int i = 0; i < scarf.Length; i++)
        {
            float s = 0.26f - i * 0.03f;
            scarf[i] = Make.Sprite2D(scenario.transform, transform.position, new Vector2(s, s), Color.Lerp(color, Color.white, 0.75f - i * 0.08f), o - 2, Make.Circle, "Scarf").transform;
        }
        // Dizzy stars shown while stunned.
        stars = new GameObject("Stars").transform;
        stars.SetParent(transform, false);
        stars.localPosition = new Vector2(0, 0.75f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2f / 3f;
            Make.Sprite2D(stars, new Vector2(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.12f), new Vector2(0.22f, 0.22f), new Color(1f, 0.9f, 0.3f), o + 4, Make.Triangle, "Star");
        }
        stars.localScale = Vector3.zero;
        // Bubble wrapped around us while the rival pulls: a rim behind, a tinted film and glints in front.
        bubble = new GameObject("Bubble").transform;
        bubble.SetParent(transform, false);
        Make.Sprite2D(bubble, Vector2.zero, new Vector2(1.95f, 1.95f), UI.Alpha(Color.white, 0.75f), o - 3, Make.Circle, "Rim");
        Make.Sprite2D(bubble, Vector2.zero, new Vector2(1.8f, 1.8f), UI.Alpha(BubbleColor, 0.45f), o + 5, Make.Circle, "Film");
        Make.Sprite2D(bubble, new Vector2(-0.45f, 0.48f), new Vector2(0.34f, 0.26f), UI.Alpha(Color.white, 0.95f), o + 6, Make.Circle, "Glint").transform.localRotation = Quaternion.Euler(0, 0, 40f);
        Make.Sprite2D(bubble, new Vector2(0.5f, -0.45f), new Vector2(0.16f, 0.16f), UI.Alpha(Color.white, 0.8f), o + 6, Make.Circle, "Glint");
        bubble.localScale = Vector3.zero;
        waveLook = Make.Sprite2D(transform, Vector2.zero, Vector2.zero, Color.clear, CrownClimb.OrderLevel - 2, Make.Circle, "Wave");
    }

    /// <summary>Standing on something? `ledge` is the platform underfoot, if it is one.</summary>
    bool Grounded(out Ledge ledge)
    {
        bool any = false;
        ledge = null;
        var feet = (Vector2)transform.position + Vector2.down * 0.48f;
        foreach (var hit in Physics2D.OverlapBoxAll(feet, new Vector2(0.8f, 0.1f), 0f))
        {
            if (hit == col) continue;
            var l = hit.GetComponent<Ledge>();
            if (l != null && transform.position.y - 0.45f < l.Top - 0.12f) continue; // still passing up through it
            any = true;
            if (l != null) ledge = l;
        }
        return any;
    }

    /// <summary>-1 / +1 when touching the tower's left / right wall, else 0.</summary>
    int TouchingWall()
    {
        if (transform.position.y > CrownClimb.WallTop) return 0;
        float x = transform.position.x, edge = CrownClimb.TowerHalf - 0.45f - 0.06f;
        return Mathf.Abs(x) > CrownClimb.TowerHalf ? 0 : x > edge ? 1 : x < -edge ? -1 : 0;
    }

    void Dust(Vector3 offset, int count, float speed, Vector2 bias) =>
        Fx.Burst2D(scenario.transform, transform.position + offset, CrownClimb.DustColor, count, speed, 0.32f, 0.38f, 0f, CrownClimb.OrderFx, bias);

    void Update()
    {
        float dt = Time.deltaTime;
        var v = rb.Vel();
        bool grounded = Grounded(out var ledge) && v.y <= 0.1f;
        coyote = grounded ? CoyoteTime : coyote - dt;
        if (grounded) { lastWall = 0; jumping = false; }
        float carry = ledge != null && grounded ? ledge.SpeedX : 0f;
        float push = Weather.WindAt(transform.position.y) * (grounded ? 0.35f : 1f); // easier to stand firm than to fly straight

        if (scenario.IsPlaying)
        {
            stun -= dt;
            noStomp -= dt;
            trapProof -= dt;
            immune -= dt;
            attackCooldown -= dt;
            buffer -= dt;
            kickLock -= dt;
            if (ledge != null && grounded) ledge.Press();

            var fps = Controls.Fps(Index);
            bool attack = fps.Fire && !fireWasHeld; // click (or Enter / RT), once per press
            fireWasHeld = fps.Fire;
            if (Controls.UpPressed(Index) || fps.Jump) buffer = JumpBuffer; // pressed a touch early still counts
            bool jumpHeld = fps.JumpHeld || Controls.Held(Index, Controls.Up);

            if (pull > 0f)
            {
                v = DragAlong(dt);
                buffer = 0f;
            }
            else if (stun > 0f)
            {
                v.x = Mathf.MoveTowards(v.x, carry + push, 18f * dt); // dazed: skid to a stop
                buffer = 0f;
            }
            else
            {
                float h = Controls.Horizontal(Index);
                if (h != 0f && kickLock <= 0f) facing = Mathf.Sign(h);
                if (kickLock <= 0f) v.x = Mathf.MoveTowards(v.x, h * MoveSpeed + carry + push, (grounded ? Accel : AirAccel) * dt);

                int wall = grounded ? 0 : TouchingWall();
                bool pushing = wall != 0 && h * wall > 0f;
                if (pushing && v.y < -WallSlideSpeed)
                {
                    v.y = -WallSlideSpeed; // slide down the wall
                    if (Random.value < dt * 20f) Dust(new Vector3(wall * 0.45f, 0.2f), 1, 1.5f, Vector2.up);
                }

                if (buffer > 0f && coyote > 0f) Jump(ref v, new Vector2(v.x, JumpSpeed), Vector3.down * 0.45f);
                else if (buffer > 0f && wall != 0 && wall != lastWall) // kick off each wall once before landing
                {
                    lastWall = wall;
                    kickLock = WallKickLock;
                    facing = -wall;
                    Jump(ref v, new Vector2(-wall * WallKickX, WallKickY), new Vector3(wall * 0.45f, 0f));
                    trail = 0.25f;
                }
                if (jumping && !jumpHeld && v.y > JumpSpeed * JumpCut) { v.y = JumpSpeed * JumpCut; jumping = false; } // let go early = short hop

                if (attack && attackCooldown <= 0f) Attack();
            }

            v.y = Mathf.Max(v.y, -MaxFall);
            rb.SetVel(v);
            TryStomp(Mathf.Min(v.y, lastFall));
            if (pull <= 0f) LandOnLedgesAgain();
        }
        lastFall = v.y;

        // Landing: squash + dust.
        if (!grounded) airTime += dt;
        if (grounded && !wasGrounded && airTime > 0.15f)
        {
            float hard = Mathf.Clamp01(airTime);
            squash = new Vector2(1.2f + 0.2f * hard, 0.82f - 0.18f * hard);
            Dust(Vector3.down * 0.45f, 8, 4f, Vector2.up * 0.2f);
            Sfx.Play(Sound.Land, 0.6f);
        }
        if (grounded) airTime = 0f;
        wasGrounded = grounded;

        // Running dust, and after-images when flung through the air.
        dustTimer -= dt;
        if (grounded && Mathf.Abs(v.x - carry) > 5f && dustTimer <= 0f)
        {
            dustTimer = 0.12f;
            Dust(new Vector3(-Mathf.Sign(v.x) * 0.3f, -0.45f), 1, 1f, Vector2.up * 0.3f);
        }
        trail -= dt;
        if (trail > 0f && dustTimer <= 0f)
        {
            dustTimer = 0.03f;
            Fx.Burst2D(scenario.transform, transform.position, UI.Alpha(color, 0.45f), 1, 0.2f, 0.75f, 0.3f, 0f, CrownClimb.OrderPlayer - 3);
        }

        Animate(v, carry, dt);
    }

    void Jump(ref Vector2 v, Vector2 launch, Vector3 dustAt)
    {
        v = launch;
        buffer = coyote = 0f;
        jumping = true;
        squash = new Vector2(0.75f, 1.3f);
        Dust(dustAt, 6, 3f, Vector2.up * 0.3f);
        Sfx.Play(Sound.Jump);
    }

    /// <summary>Thrown upward by a spring.</summary>
    public void Launch(float speed)
    {
        rb.SetVel(new Vector2(rb.Vel().x, speed));
        coyote = 0f;
        jumping = false; // full height no matter what's held
        squash = new Vector2(0.6f, 1.45f);
        trail = 0.45f;
    }

    void Animate(Vector2 v, float carry, float dt)
    {
        // Squash & stretch, lean into motion, look where we're going, blink, flash when stunned.
        squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-12f * dt));
        visual.localScale = new Vector3(squash.x, squash.y, 1f);
        visual.localRotation = Quaternion.Euler(0, 0, -(v.x - carry) * 0.9f);
        blinkTimer -= dt;
        if (blinkTimer < -0.12f) blinkTimer = Random.Range(2f, 4f);
        for (int i = 0; i < 2; i++)
        {
            float x = (i == 0 ? -0.17f : 0.17f) + facing * 0.05f;
            pupils[i].localPosition = new Vector3(x, 0.54f + Mathf.Clamp(v.y * 0.01f, -0.06f, 0.06f), 0);
            pupils[i].localScale = new Vector3(0.11f, blinkTimer < 0f ? 0.03f : 0.16f, 1f);
        }
        body.color = stun > 0f && Mathf.Repeat(Time.time * 20f, 1f) > 0.5f ? Color.white : color;

        // Each scarf bead chases the one before it.
        var lead = transform.position + new Vector3(-facing * 0.42f, -0.18f);
        for (int i = 0; i < scarf.Length; i++)
        {
            var flutter = new Vector3(-facing * 0.16f, Mathf.Sin(Time.time * 9f - i) * 0.03f * i - 0.015f * i);
            var want = lead + (i == 0 ? Vector3.zero : flutter);
            var p = Vector3.Lerp(scarf[i].position, want, 1f - Mathf.Exp(-(34f - i * 2f) * dt));
            if (i > 0) p = lead + Vector3.ClampMagnitude(p - lead, 0.24f); // never tears
            else p = want;
            scarf[i].position = lead = p;
        }

        // The bubble swells around us, wobbling, and is gone the moment it pops.
        float wobble = Mathf.Sin(Time.time * 38f) * 0.07f;
        bubble.localScale = pull > 0f && scenario.IsPlaying ? Vector3.MoveTowards(bubble.localScale, new Vector3(1f + wobble, 1f - wobble, 1f), dt * 20f) : Vector3.zero;

        float radius = wave > 0f ? WaveRadius : 0f;
        waveLook.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        waveLook.color = UI.Alpha(BubbleColor, 0.28f * Mathf.Clamp01(wave / WaveTime));

        starSpin += dt * 540f;
        stars.localScale = Vector3.one * (stun > 0f ? 1f : 0f);
        stars.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(starSpin * Mathf.Deg2Rad) * 12f);
        for (int i = 0; i < stars.childCount; i++)
        {
            float a = starSpin * Mathf.Deg2Rad + i * Mathf.PI * 2f / 3f;
            stars.GetChild(i).localPosition = new Vector2(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.12f);
        }
    }

    /// <summary>Falling onto the rival's head: bounce off and daze them.</summary>
    void TryStomp(float fall)
    {
        if (Rival == null || Helpless || noStomp > 0f || fall > -3f || !Rival.Vulnerable) return;
        var d = transform.position - Rival.transform.position;
        if (Mathf.Abs(d.x) > 0.8f || d.y < 0.55f || d.y > 1.1f) return;
        rb.SetVel(new Vector2(rb.Vel().x, StompBounce));
        jumping = false;
        squash = new Vector2(0.7f, 1.35f);
        Rival.Stun(new Vector2(-Mathf.Sign(d.x) * 2f, -6f), StompStun, new Vector2(1.5f, 0.5f));
        HitFx((Vector2)Rival.transform.position + Vector2.up * 0.5f);
        Sfx.Play(Sound.Stomp);
    }

    void HitFx(Vector2 at)
    {
        Fx.Burst2D(scenario.transform, at, new Color(1f, 0.92f, 0.4f), 12, 7f, 0.3f, 0.35f, 0f, CrownClimb.OrderFx);
        Fx.Burst2D(scenario.transform, at, Color.white, 6, 4f, 0.45f, 0.25f, 0f, CrownClimb.OrderFx);
        Fx.Shake(cam, 0.3f);
        SlowMo.Play(0.08f, 0.06f);
    }

    /// <summary>Send out a bubble wave. If it touches the rival before it fades, it wraps them and yanks them toward us.</summary>
    void Attack()
    {
        wave = WaveTime;
        attackCooldown = AttackCooldown;
        squash = new Vector2(1.25f, 0.85f);
        Sfx.Play(Sound.Shove, 0.6f);
        Sfx.Play(Sound.Dash, 0.5f, 1.4f);
    }

    float WaveRadius => PullRange * Mathf.Clamp01((WaveTime - wave) / WaveGrow);

    /// <summary>Whether it touches the rival, who is then to be told: see CrownClimb.LateUpdate.</summary>
    public bool SpreadWave(float dt)
    {
        if (wave <= 0f) return false;
        bool growing = WaveTime - wave < WaveGrow;
        wave -= dt;
        var d = (Vector2)(Rival.transform.position - transform.position);
        if (!Helpless && Rival.Vulnerable && d.magnitude - 0.45f <= WaveRadius)
        {
            wave = 0f;
            if (d.x != 0f) facing = Mathf.Sign(d.x);
            for (int i = 1; i <= 14; i++) // a string of little bubbles over to them
                Fx.Burst2D(scenario.transform, (Vector2)transform.position + d * (i / 14f), UI.Alpha(BubbleColor, 0.85f), 1, 0.8f, 0.2f + i * 0.02f, 0.4f, 0f, CrownClimb.OrderFx);
            return true;
        }
        if (growing && WaveTime - wave >= WaveGrow) // full size: bubbles all round the rim show how far it got
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI * 2f / 28f;
                Fx.Burst2D(scenario.transform, (Vector2)transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * PullRange, UI.Alpha(BubbleColor, 0.8f), 1, 0.6f, 0.4f, 0.4f, 0f, CrownClimb.OrderFx);
            }
        if (Helpless) wave = 0f; // got hit first
        if (wave <= 0f) attackCooldown = AttackCooldown * 0.5f - WaveTime; // missing costs less
        return false;
    }

    public bool Vulnerable => !Helpless && immune <= 0f;

    /// <summary>Caught by the rival's bubble: dragged toward them for a moment, then free to move again.</summary>
    public void Bubble()
    {
        pull = PullTime;
        immune = PullTime + HitImmunity;
        noStomp = PullTime + 0.4f; // being pulled onto their head isn't a stomp
        jumping = false;
        kickLock = 0f;
        trail = PullTime;
        squash = new Vector2(0.75f, 1.25f);
        bubble.localScale = Vector3.one * 0.4f;

        // Ledges between us and a rival below would block the pull, so drop through those.
        float feet = rb.position.y - 0.45f, rivalFeet = Rival.rb.position.y - 0.45f;
        foreach (var ledge in Ledges)
        {
            if (!ledge.Solid || ledge.Top > feet + 0.2f || ledge.Top < rivalFeet + 0.3f || passing.Contains(ledge)) continue;
            ledge.LetThrough(col, true);
            passing.Add(ledge);
        }
        Fx.Shake(cam, 0.2f);
        Sfx.Play(Sound.Spring, 0.7f, 1.3f);
    }

    /// <summary>Velocity while bubbled. Pops when time's up or we've reached the rival.</summary>
    Vector2 DragAlong(float dt)
    {
        pull -= dt;
        var to = Rival.rb.position - rb.position;
        if (pull > 0f && to.magnitude > PullGap) return to.normalized * PullSpeed;
        pull = 0f;
        Fx.Burst2D(scenario.transform, transform.position, UI.Alpha(BubbleColor, 0.9f), 14, 6f, 0.24f, 0.35f, 0f, CrownClimb.OrderFx);
        Sfx.Play(Sound.Jump, 0.7f, 1.7f);
        return to.normalized * PullSpeed * 0.25f;
    }

    /// <summary>Ledges we were pulled through hold us again once we're clear of them.</summary>
    void LandOnLedgesAgain()
    {
        for (int i = passing.Count - 1; i >= 0; i--)
        {
            if (!passing[i].Solid || passing[i].Overlaps(rb.position)) continue;
            passing[i].LetThrough(col, false);
            passing.RemoveAt(i);
        }
    }

    /// <summary>Brief knock, can't move for `seconds`, then short immunity so it can't chain.</summary>
    public void Stun(Vector2 knock, float seconds, Vector2 squish)
    {
        stun = seconds;
        immune = seconds + HitImmunity;
        jumping = false;
        kickLock = 0f;
        squash = squish;
        rb.SetVel(knock);
    }

    /// <summary>Hit by a trap: flung off and dazed. After that, traps leave us alone long enough to get clear.</summary>
    public void Hurt(Vector2 knock)
    {
        if (stun > 0f || trapProof > 0f) return;
        pull = 0f; // pops the bubble
        Stun(knock, TrapStun, new Vector2(1.35f, 0.7f));
        trapProof = TrapStun + TrapImmunity;
        noStomp = 0.3f;
        trail = 0.3f;
        HitFx(transform.position);
        Sfx.Play(Sound.Clash, 0.6f, 1.4f);
    }

    /// <summary>Gone for the rest of the round.</summary>
    public void KnockOut()
    {
        foreach (var bead in scarf) bead.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }
}

/// <summary>Slides sideways forever, wrapping around (clouds).</summary>
public class Drifter : MonoBehaviour
{
    public float Speed = 0.5f, Min = -30f, Max = 30f;

    void Update()
    {
        var p = transform.localPosition;
        p.x += Speed * Time.deltaTime;
        if (p.x > Max) p.x = Min;
        transform.localPosition = p;
    }
}
