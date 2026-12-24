using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared by Speed Chess and Speed Checkers: the board, each player's view from their own side, picking up and
/// dropping pieces with mouse or keys, moving the pieces about, the HUD and the bot's hands.
/// The rules live in BoardRules, the bot's brain in BoardBot.
/// </summary>
public abstract class SpeedBoard : Scenario
{
    /// <summary>With a mouse each you click. Sharing a keyboard, you each steer a cursor.</summary>
    protected static Briefing.Binding[] PieceControls => Controls.SoloMachine
        ? new[]
        {
            new Briefing.Binding("Pick up a piece", "[Click]", "[Click]", "[A]"),
            new Briefing.Binding("Drop it", "[Click] or drag", "[Click] or drag", "[A]"),
            new Briefing.Binding("Move cursor", "", "", "[Left stick]"),
        }
        : new[]
        {
            new Briefing.Binding("Move cursor", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Pick up and drop", "[Space]", "[Enter]", "[A]"),
        };

    protected BoardRules Rules { get; private set; }

    protected abstract BoardRules CreateRules();
    protected abstract void BuildScenery();
    /// <summary>Build a piece's look under `root`, standing at its origin and facing +Z.</summary>
    protected abstract void BuildPiece(PieceKind kind, Transform root, Color color);
    protected abstract Color LightSquare { get; }
    protected abstract Color DarkSquare { get; }
    protected abstract Color Frame { get; }
    /// <summary>The piece a player must not lose, if there is one.</summary>
    protected virtual BoardPiece Royal(int player) => null;
    /// <summary>Where Player 1's cursor starts. Player 2's is the same square from the other side.</summary>
    protected virtual int StartSquare => BoardRules.At(4, 1);
    /// <summary>How tall a piece is, for clicking on pieces rather than the squares behind them.</summary>
    protected virtual float PieceHeight(PieceKind kind) => 0.3f;

    sealed class Body
    {
        public Transform Root;
        public float Lift, Squash;
    }

    readonly Dictionary<BoardPiece, Body> bodies = new Dictionary<BoardPiece, Body>();
    readonly Camera[] cams = new Camera[2];
    readonly BoardPiece[] selected = new BoardPiece[2];
    readonly int[] cursor = new int[2];
    readonly bool[] dragging = new bool[2], pickedAgain = new bool[2], inDanger = new bool[2];
    readonly float[] keyRepeat = new float[2], dodgeShown = new float[2];
    readonly Vector2[] lastPointer = { Vector2.one * 99f, Vector2.one * 99f };
    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    readonly List<BoardMove> moves = new List<BoardMove>(32);
    float startArmy;

    static readonly Color Gold = new Color(1f, 0.8f, 0.36f), Alarm = new Color(1f, 0.16f, 0.12f);

    public static Vector3 World(int square) => new Vector3(BoardRules.File(square) - 3.5f, 0f, BoardRules.Rank(square) - 3.5f);

    // ---------------------------------------------------------------- world

    public override void BuildWorld()
    {
        Rules = CreateRules();
        startArmy = Rules.Army(0);
        cursor[0] = StartSquare;
        cursor[1] = Rules.Cells.Length - 1 - StartSquare;
        Rules.Launched += OnLaunched;
        Rules.Landed += OnLanded;
        Rules.Taken += OnTaken;
        Rules.Promoted += OnPromoted;
        Rules.Dodged += OnDodged;
        Rules.QueueDropped += p => Sfx.Play(Sound.Empty, 0.5f);

        for (int p = 0; p < 2; p++)
        {
            cams[p] = Make.Cam(transform, "View " + (p + 1), Color.black);
            cams[p].gameObject.AddComponent<PlayerView>().Player = p;
            cams[p].cullingMask = ~(1 << Make.PrivateLayer(1 - p));
            var side = Quaternion.Euler(0, p * 180f, 0);
            cams[p].transform.localPosition = side * new Vector3(0, 13f, -7.3f);
            cams[p].transform.localRotation = side * Quaternion.Euler(62f, 0, 0);
        }
        FitCameras();
        BuildScenery();
        BuildBoard();
        BuildMarkers();
        foreach (var piece in Rules.Pieces) AddBody(piece);
    }

    /// <summary>Widen the view on narrow screens (local split screen) so the whole board always fits.</summary>
    void FitCameras()
    {
        foreach (var cam in cams) cam.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Max(0.36f, 0.385f / Mathf.Max(0.1f, cam.aspect)));
    }

    void BuildBoard()
    {
        for (int s = 0; s < BoardRules.Size * BoardRules.Size; s++)
            Make.Look(Make.Prim(PrimitiveType.Cube, transform, World(s) + Vector3.down * 0.1f, new Vector3(1f, 0.2f, 1f),
                Make.Vary(CheckersRules.Dark(s) ? DarkSquare : LightSquare, 0.05f), "Square", collider: false), 0.45f);
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.22f, 0), new Vector3(9.1f, 0.36f, 9.1f), Frame, "Frame", collider: false), 0.6f);
        for (int side = 0; side < 4; side++)
        {
            var turn = Quaternion.Euler(0, side * 90f, 0);
            // Each player's edge glows in their colour.
            var color = side == 0 ? Make.PlayerColors[1] : side == 2 ? Make.PlayerColors[0] : Make.Shade(Gold, 0.8f);
            Make.Glow(PrimitiveType.Cube, transform, turn * new Vector3(0, -0.03f, 4.1f), new Vector3(8.2f, 0.06f, 0.09f), color, "Trim").transform.localRotation = turn;
        }
    }

    void AddBody(BoardPiece piece)
    {
        var root = new GameObject(Make.PlayerName(piece.Owner) + " " + piece.Kind).transform;
        root.SetParent(transform, false);
        root.localPosition = World(piece.Square);
        root.localRotation = Facing(piece.Owner);
        BuildPiece(piece.Kind, root, Make.PlayerColors[piece.Owner]);
        bodies[piece] = new Body { Root = root };
    }

    static Quaternion Facing(int owner) => Quaternion.Euler(0, owner * 180f, 0);

    // ---------------------------------------------------------------- markers

    // Seen by both players: what's picked up, where a move will land, a king in danger.
    readonly Transform[] held = new Transform[2], landing = new Transform[2], danger = new Transform[2];
    // Seen only by their owner: the cursor, the lined-up move, and where the held piece can go.
    readonly Transform[] cursorMark = new Transform[2], queueMark = new Transform[2];
    readonly List<Transform>[] dots = { new List<Transform>(), new List<Transform>() };

    void BuildMarkers()
    {
        for (int p = 0; p < 2; p++)
        {
            var c = Make.PlayerColors[p];
            danger[p] = Disc(new Vector3(1.25f, 0.002f, 1.25f), UI.Alpha(Alarm, 0.6f), "Danger");
            held[p] = Disc(new Vector3(0.95f, 0.002f, 0.95f), UI.Alpha(c, 0.55f), "Held");
            landing[p] = Disc(new Vector3(0.95f, 0.002f, 0.95f), UI.Alpha(c, 0.6f), "Landing");
            queueMark[p] = Disc(new Vector3(0.7f, 0.002f, 0.7f), UI.Alpha(Color.white, 0.5f), "Queued", p);

            cursorMark[p] = new GameObject("Cursor").transform;
            cursorMark[p].SetParent(transform, false);
            for (int side = 0; side < 4; side++)
            {
                var turn = Quaternion.Euler(0, side * 90f, 0);
                var bar = Make.Glow(PrimitiveType.Cube, cursorMark[p], turn * new Vector3(0, 0.02f, 0.46f), new Vector3(1f, 0.03f, 0.08f), Color.Lerp(c, Color.white, 0.55f), "Edge");
                bar.transform.localRotation = turn;
                bar.layer = Make.PrivateLayer(p);
            }
        }
    }

    Transform Disc(Vector3 scale, Color color, string label, int onlyFor = -1)
    {
        var go = Make.Glow(PrimitiveType.Cylinder, transform, Vector3.zero, scale, color, label);
        if (onlyFor >= 0) go.layer = Make.PrivateLayer(onlyFor);
        go.SetActive(false);
        return go.transform;
    }

    /// <summary>Show a marker on a square, or hide it (-1).</summary>
    static void Mark(Transform marker, int square, float height)
    {
        bool on = square >= 0;
        var at = on ? World(square) + Vector3.up * height : marker.localPosition;
        bool jumped = on && marker.localPosition != at;
        if (jumped) { marker.localPosition = at; Mirror.Renew(marker.gameObject); } // online: appear there, don't glide over
        if (marker.gameObject.activeSelf != on) marker.gameObject.SetActive(on);
    }

    void ShowMarkers()
    {
        for (int p = 0; p < 2; p++)
        {
            var piece = selected[p];
            var flight = Rules.Flights[p];
            Mark(held[p], piece != null && !piece.Flying ? piece.Square : -1, 0.012f);
            Mark(landing[p], flight != null ? flight.Move.To : -1, 0.016f);
            Mark(queueMark[p], Rules.Queued(p), 0.02f);
            Mark(danger[p], inDanger[p] ? Royal(p).Square : -1, 0.008f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 14f);
            danger[p].localScale = new Vector3(1.3f * pulse, 0.002f, 1.3f * pulse);
            landing[p].localScale = new Vector3(0.95f * pulse, 0.002f, 0.95f * pulse);
            cursorMark[p].localPosition = World(cursor[p]);

            moves.Clear();
            if (piece != null && IsPlaying) Rules.Preview(piece, moves);
            for (int i = 0; i < Mathf.Max(moves.Count, dots[p].Count); i++)
            {
                if (i == dots[p].Count) dots[p].Add(Disc(Vector3.one, Color.white, "Move", p));
                var dot = dots[p][i];
                Mark(dot, i < moves.Count ? moves[i].To : -1, 0.024f);
                if (i >= moves.Count) continue;
                float size = moves[i].Capture ? 0.86f : 0.32f;
                dot.localScale = new Vector3(size, 0.002f, size);
                dot.GetComponent<Renderer>().sharedMaterial.color = moves[i].Capture ? UI.Alpha(Gold, 0.7f) : new Color(1f, 1f, 1f, 0.6f);
            }
        }
    }

    // ---------------------------------------------------------------- round

    protected override void Tick()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // paused while Player 2 reconnects
        for (int p = 0; p < 2; p++) { ReadPointer(p); ReadKeys(p, dt); }
        Rules.Step(dt);

        for (int p = 0; p < 2; p++)
        {
            if (selected[p] != null && selected[p].Dead) Drop(p);
            bool before = inDanger[p];
            inDanger[p] = Rules.Threatened(Royal(p));
            if (inDanger[p] && !before) Sfx.Play(Sound.Beep, 0.8f, 1.5f);
        }
        if (Rules.Winner >= 0) DeclareWinner(Rules.Winner);
    }

    protected override int DecideOnTimeout()
    {
        float a = Rules.Army(0), b = Rules.Army(1);
        return a > b ? 0 : b > a ? 1 : -1;
    }

    protected override void Update()
    {
        base.Update();
        if (Rules == null) return; // the joiner's HUD-only copy
        FitCameras();
        if (!IsPlaying) for (int p = 0; p < 2; p++) { Drop(p); inDanger[p] = false; }
        Animate(Time.deltaTime);
        ShowMarkers();
    }

    void Animate(float dt)
    {
        foreach (var pair in bodies)
        {
            var piece = pair.Key;
            var body = pair.Value;
            bool isHeld = selected[piece.Owner] == piece;
            body.Lift = Mathf.Lerp(body.Lift, isHeld ? 0.35f : 0f, 1f - Mathf.Exp(-22f * dt));
            body.Squash = Mathf.Lerp(body.Squash, 0f, 1f - Mathf.Exp(-12f * dt));

            var at = World(piece.Square);
            var turn = Facing(piece.Owner);
            var f = piece.Flying ? Rules.Flights[piece.Owner] : null;
            if (f != null)
            {
                float t = f.Along, arc = Mathf.Sin(Mathf.PI * t);
                var from = World(piece == f.Rook ? f.Move.RookFrom : f.From);
                var way = at - from;
                at = Vector3.Lerp(from, at, t) + Vector3.up * arc * (f.Move.Hop && piece != f.Rook ? 1.1f : 0.22f);
                turn = Quaternion.AngleAxis(16f * arc, Vector3.Cross(Vector3.up, way.normalized)) * turn;
            }
            body.Root.localPosition = at + Vector3.up * body.Lift;
            body.Root.localRotation = turn;
            body.Root.localScale = new Vector3(1f + body.Squash * 0.6f, 1f - body.Squash, 1f + body.Squash * 0.6f);
        }
    }

    // ---------------------------------------------------------------- what just happened

    void OnLaunched(Flight f) => Sfx.Play(f.Move.Hop ? Sound.Jump : Sound.Dash, 0.3f, f.Move.Hop ? 0.9f : 1.5f);

    void OnLanded(Flight f, bool took)
    {
        bodies[f.Piece].Squash = took ? 0.35f : 0.2f;
        if (!took) Sfx.Play(Sound.Land, 0.8f, 1.2f);
    }

    void OnTaken(BoardPiece piece)
    {
        var at = World(piece.Square);
        var color = Make.PlayerColors[piece.Owner];
        float worth = Rules.Value(piece.Kind);
        Destroy(bodies[piece].Root.gameObject);
        bodies.Remove(piece);

        bool royal = piece == Royal(piece.Owner);
        Fx.Burst(transform, at + Vector3.up * 0.3f, color, royal ? 50 : 10 + (int)worth * 2, royal ? 9f : 5f, royal ? 0.22f : 0.15f, royal ? 1.2f : 0.6f);
        Fx.Shockwave(transform, at + Vector3.up * 0.05f, UI.Alpha(color, 0.6f), 0.3f, royal ? 4f : 1.1f + worth * 0.08f, royal ? 0.7f : 0.35f);
        if (royal)
        {
            Fx.Fireball(transform, at + Vector3.up * 0.5f, new Color(1f, 0.8f, 0.4f, 0.8f), 0.4f, 2.2f, 0.45f);
            Fx.Flash(transform, at + Vector3.up * 1.5f, new Color(1f, 0.85f, 0.6f), 12f, 5f, 0.6f);
        }
        foreach (var cam in cams) Fx.Shake(cam, royal ? 0.8f : 0.2f + worth * 0.03f);
        Sfx.Play(royal ? Sound.Explode : Sound.Stomp, royal ? 1f : 0.7f, royal ? 1f : 1.3f - worth * 0.05f);
    }

    void OnPromoted(BoardPiece piece)
    {
        Destroy(bodies[piece].Root.gameObject);
        AddBody(piece);
        var at = World(piece.Square);
        Fx.Burst(transform, at + Vector3.up * 0.6f, Gold, 20, 5f, 0.1f, 0.7f, 6f, glow: true);
        Fx.Shockwave(transform, at + Vector3.up * 0.05f, UI.Alpha(Gold, 0.6f), 0.3f, 1.8f, 0.5f);
        Sfx.Play(Sound.Power, 0.8f, 1.2f);
    }

    void OnDodged(int player)
    {
        dodgeShown[player] = Time.time + 1.2f;
        Sfx.Play(Sound.Spring, 0.6f, 1.4f);
    }

    // ---------------------------------------------------------------- picking up and dropping

    void ReadPointer(int p)
    {
        if (!Controls.Pointer(p, out var at, clicks)) return;
        if (GameManager.Paused) { dragging[p] = false; return; } // the button may be let go unseen; the piece stays picked up
        if (at != lastPointer[p])
        {
            lastPointer[p] = at;
            int over = SquareUnder(p, at);
            if (over >= 0) cursor[p] = over;
        }
        foreach (var click in clicks)
        {
            int square = SquareUnder(p, click.Pos);
            if (click.Down) Press(p, square, true);
            else Release(p, square);
        }
    }

    void ReadKeys(int p, float dt)
    {
        int dx = 0, dy = 0;
        if (Controls.Pressed(p, Controls.Right)) dx++;
        if (Controls.Pressed(p, Controls.Left)) dx--;
        if (Controls.Pressed(p, Controls.Up)) dy++;
        if (Controls.Pressed(p, Controls.Down)) dy--;
        if (dx != 0 || dy != 0) keyRepeat[p] = 0.2f;
        else
        {
            dx = (int)Controls.Horizontal(p);
            dy = (int)Controls.Vertical(p);
            if (dx == 0 && dy == 0) keyRepeat[p] = 0.2f;
            else if ((keyRepeat[p] -= dt) > 0f) dx = dy = 0;
            else keyRepeat[p] = 0.07f;
        }
        int facing = BoardRules.Forward(p); // "up" is always away from you
        cursor[p] = BoardRules.At(Mathf.Clamp(BoardRules.File(cursor[p]) + dx * facing, 0, 7), Mathf.Clamp(BoardRules.Rank(cursor[p]) + dy * facing, 0, 7));
        if (Controls.ActionPressed(p)) Press(p, cursor[p], false);
    }

    void Press(int p, int square, bool mouse)
    {
        dragging[p] = pickedAgain[p] = false;
        var own = Rules.Own(p, square);
        if (own != null && own == selected[p])
        {
            if (mouse) dragging[p] = pickedAgain[p] = true; // might be the start of a drag
            else Drop(p);
        }
        else if (own != null)
        {
            selected[p] = own;
            dragging[p] = mouse;
            Sfx.Play(Sound.Click, 0.5f, 1.2f);
        }
        else if (square >= 0 && selected[p] != null) Go(p, square);
        else Drop(p);
    }

    void Release(int p, int square)
    {
        if (!dragging[p]) return;
        dragging[p] = false;
        if (selected[p] == null) return;
        if (square == selected[p].Square) { if (pickedAgain[p]) Drop(p); }
        else if (square >= 0 && Rules.Own(p, square) == null) Go(p, square);
    }

    void Drop(int p) { selected[p] = null; dragging[p] = false; }

    void Go(int p, int square)
    {
        var piece = selected[p];
        var result = Rules.Order(piece, square);
        if (result == MoveResult.Illegal) { Sfx.Play(Sound.Empty, 0.5f); return; } // still in hand: try another square
        Drop(p);

        // Another jump waiting? Keep hold of the piece, ready to carry on.
        if (result != MoveResult.Started || Rules.Flights[p].Move.Over < 0) return;
        moves.Clear();
        Rules.Preview(piece, moves);
        if (moves.Exists(m => m.Over >= 0)) selected[p] = piece;
    }

    /// <summary>What the player is pointing at: a piece's body if there's one in the way, else the square behind it. -1 = off the board.</summary>
    int SquareUnder(int p, Vector2 pointer)
    {
        var cam = cams[p].transform;
        float scale = 2f * Mathf.Tan(cams[p].fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 from = cam.position, dir = cam.TransformDirection(new Vector3(pointer.x * scale, pointer.y * scale, 1f));
        if (dir.y > -0.01f) return -1;
        for (float y = 1.3f; y > 0f; y -= 0.1f)
        {
            var at = from + dir * ((y - from.y) / dir.y);
            int s = SquareAt(at);
            if (s < 0) continue;
            var piece = Rules.Cells[s] ?? Rules.Own(p, s);
            if (piece == null || PieceHeight(piece.Kind) < y) continue;
            var centre = World(s);
            if (new Vector2(at.x - centre.x, at.z - centre.z).sqrMagnitude < 0.28f * 0.28f) return s;
        }
        return SquareAt(from - dir * (from.y / dir.y));
    }

    static int SquareAt(Vector3 at)
    {
        int file = Mathf.FloorToInt(at.x + 4f), rank = Mathf.FloorToInt(at.z + 4f);
        return BoardRules.Inside(file, rank) ? BoardRules.At(file, rank) : -1;
    }

    // ---------------------------------------------------------------- HUD

    const int PerPlayer = 5;

    // Per player: army left, army at the start, moves made, king in danger (0/1), just dodged (0/1).
    public override float[] HudData()
    {
        var d = new float[PerPlayer * 2];
        for (int p = 0; p < 2; p++)
        {
            int i = p * PerPlayer;
            d[i] = Rules.Army(p);
            d[i + 1] = startArmy;
            d[i + 2] = Rules.MoveCount[p];
            d[i + 3] = inDanger[p] ? 1f : 0f;
            d[i + 4] = Time.time < dodgeShown[p] ? 1f : 0f;
        }
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < PerPlayer * 2) return;
        for (int p = 0; p < 2; p++)
        {
            int i = p * PerPlayer;
            var c = Make.PlayerColors[p];
            var r = new Rect(p == 0 ? 40 : UI.W - 360, UI.H - 110, 320, 70);
            UI.Panel(r, UI.Dark);
            UI.Text(new Rect(r.x + 18, r.y + 6, 180, 30), "ARMY " + d[i], 22, c, TextAnchor.MiddleLeft);
            UI.Text(new Rect(r.xMax - 158, r.y + 6, 140, 30), d[i + 2] + (d[i + 2] == 1f ? " move" : " moves"), 18, UI.Muted, TextAnchor.MiddleRight, false, 1);
            UI.Bar(new Rect(r.x + 16, r.y + 40, r.width - 32, 18), d[i] / Mathf.Max(1f, d[i + 1]), c);

            bool scared = d[i + 3] > 0.5f, dodged = d[i + 4] > 0.5f;
            if (!scared && !dodged) continue;
            var tag = new Rect(r.x, r.y - 62, r.width, 52);
            UI.Panel(tag, scared ? Color.Lerp(UI.Dark, new Color(0.75f, 0.1f, 0.1f, 0.95f), 0.4f + 0.6f * UI.Pulse(14)) : UI.Dark);
            UI.Text(tag, scared ? "KING IN DANGER!" : "DODGED!", 26, scared ? Color.white : UI.Accent);
        }
    }

    // ---------------------------------------------------------------- Bot: plays with the same cursor you do

    BoardBot brain;
    BoardPiece planPiece;
    int planTo;
    float thinkLeft = 1f, stepLeft, noticeLeft = -1f;
    Flight noticed;

    public override int BotThink(int p)
    {
        if (brain == null) brain = new BoardBot(Rules, p, Random.Range(0, int.MaxValue));
        float dt = Time.deltaTime;
        thinkLeft -= dt;
        stepLeft -= dt;

        // Something's coming for one of its pieces: drop everything and react, after a human-ish delay.
        var incoming = Rules.Flights[1 - p];
        if (incoming != noticed)
        {
            noticed = incoming;
            noticeLeft = incoming != null && incoming.Move.Capture ? Random.Range(0.8f, 1.2f) * Bot.BySkill(0.6f, 0.14f) : -1f;
        }
        if (noticeLeft > 0f && (noticeLeft -= dt) <= 0f) { planPiece = null; thinkLeft = 0f; }

        if (planPiece == null)
        {
            if (thinkLeft > 0f || Rules.Flights[p] != null) return 0;
            if (!brain.Choose(Bot.Skill, out planPiece, out planTo)) { thinkLeft = 0.3f; return 0; }
        }

        moves.Clear();
        if (!planPiece.Dead) Rules.Preview(planPiece, moves);
        if (!moves.Exists(m => m.To == planTo)) { planPiece = null; thinkLeft = Mathf.Max(thinkLeft, 0.1f); return 0; }
        if (stepLeft > 0f) return 0;

        bool holding = selected[p] == planPiece;
        int goal = holding ? planTo : planPiece.Square, press;
        if (cursor[p] != goal)
        {
            int facing = BoardRules.Forward(p), dx = (BoardRules.File(goal) - BoardRules.File(cursor[p])) * facing, dy = (BoardRules.Rank(goal) - BoardRules.Rank(cursor[p])) * facing;
            press = (dx > 0 ? Bot.Tap(Controls.Right) : dx < 0 ? Bot.Tap(Controls.Left) : 0) | (dy > 0 ? Bot.Tap(Controls.Up) : dy < 0 ? Bot.Tap(Controls.Down) : 0);
            if (press != 0) stepLeft = Bot.BySkill(0.12f, 0.035f);
            return press;
        }
        press = Bot.Tap(Controls.Action);
        if (press == 0) return 0;
        stepLeft = Bot.BySkill(0.2f, 0.06f);
        if (holding) { planPiece = null; thinkLeft = Random.Range(0.7f, 1.3f) * Bot.BySkill(1.5f, 0.3f); }
        return press;
    }
}
