using System.IO;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The table in the garage. This is about the pool on it: eight-ball against whoever steps up to the other side of it, against the bot, or alone for practice. The game is
/// Den/Sim/Pool.cs, who's at the table and what goes over the line Den/Sim/PoolTable.cs, what you see of it Den/DenGarage.cs. This is how it's
/// played, what you hear of it and what's written over it. How the table is flipped over, and the air hockey and the foosball on its other sides, is in
/// GameManager.DenFlip.cs and GameManager.DenFoosball.cs.
///
/// Online the machine of whoever's turn it is runs it, and the room's owner passes on what it says: see GameManager.Lobby.cs.
/// </summary>
public partial class GameManager
{
    const float Charges = 0.75f;   // how far back the cue goes in a second
    const float LeastShot = 0.03f; // less than that is nobody's shot

    readonly PoolBot poolBot = new PoolBot();
    bool drawing;                  // they hold the cue back
    bool drawn;                    // not until they've let go once: that button brought them here, or put the ball down
    bool poolFromAbove;            // that's how they like it
    Vector2 poolMouseWas;
    float poolSaid = 9f;           // how long the words about the last shot have been there
    int poolCount;
    float poolTold;                // how long they've known how it goes

    /// <summary>Our own guest at that table, or -1.</summary>
    int PoolPlayer => party.Guests[Me].Now == Doing.Pool && !homeward[Me] ? Me : -1;

    /// <summary>It's their shot, and they see it.</summary>
    bool PoolTurn => PoolPlayer >= 0 && shot == DenRoom.Shot.Pool && over == Over.None && phase != Phase.Connecting && party.Pool.May(party, Me);

    /// <summary>The mouse turns the cue, so there's no cursor.</summary>
    bool PoolAims => InDen && PoolTurn && !party.Pool.Placing && !poolFromAbove;

    /// <summary>Through the door in the kitchen, and in.</summary>
    void ToGarage(Guest g)
    {
        g.Set(Doing.Free);
        g.Seat = -1;
        clickTo = Floor.Clear(new Vector2(Floor.GarageWall - 1.0f, Floor.GarageWay));
        clickUse = Use.None; clickToy = -1;
        clickFor = 9f;
    }

    /// <summary>Through the one in its near wall, and down the stairs.</summary>
    void ToCellar(Guest g)
    {
        ToGarage(g);
        clickTo = Floor.Clear(new Vector2(-8.20f, -1.45f - Floor.Under));
    }

    /// <summary>In another room, with another table.</summary>
    void NewPool() { party.Pool.Reset(); NewFlips(); drawing = drawn = false; poolSaid = 9f; poolCount = 0; }

    /// <summary>Every frame, online even while we're in a match: somebody may be playing in our room.</summary>
    void StepPool(float dt)
    {
        var table = party.Pool;
        var me = party.Guests[Me];
        if (me.Now == Doing.Pool && PoolTable.At(party, me.Cue) != Me)
        {
            // Two got to the same side at the same moment: the lower number has it.
            int side = PoolTable.Free(party, me);
            if (side < 0) me.Set(Doing.Free); else me.Cue = side;
        }

        StepFlip(dt);
        int who = table.Shooter(party);
        bool runs = !Online || table.Runner(party) == Me;
        if (PoolTurn) CueKeys(table, dt);
        else
        {
            if (drawing) table.Power = 0f;
            drawing = drawn = false;
        }
        table.Step(party, dt, runs);
        if (runs && !Online && who == 1 && rival == Rival.Bot && table.May(party, 1)) poolBot.Step(table, party.Guests[1].Steady, difficulty / 2f, dt);

        poolSaid += dt;
        if (poolCount != table.Count)
        {
            bool settled = !table.Game.Moving && table.Rest < 0.5f;
            poolCount = table.Count;
            if (settled) poolSaid = 0f;
        }
        StepHockey(dt);
        StepFoosball(dt);
        if (InDen) { PoolHeard(table); FlipHeard(); }
        party.Axle.Noises.Clear();
    }

    /// <summary>Whoever shoots at this machine.</summary>
    void CueKeys(PoolTable table, float dt)
    {
        var input = Controls.LocalCue();
        var game = table.Game;
        var pixel = new Vector2(input.Mouse.x * Screen.height + Screen.width * 0.5f, (input.Mouse.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        bool button = input.HasMouse && (AwayButton.Contains(top) || PoolViewButton.Contains(top) || PoolBotButton.Contains(top) || FlipButton.Contains(top));
        bool pointer = input.HasMouse && (input.Mouse - poolMouseWas).sqrMagnitude > 1e-7f;
        if (input.HasMouse && input.Spins && !Controls.OnPad) input.Tip += (input.Mouse - poolMouseWas) * 5f;
        if (input.HasMouse) poolMouseWas = input.Mouse;
        if (button) input.Click = input.Hold = false;

        if (table.Placing)
        {
            // From above, so up on the screen is up on the table: see Pool.On.
            if (input.Move != Vector2.zero)
            {
                Vector2 step = -input.Move * (0.45f * dt);
                if (!game.Place((float)game.At[0].X + step.x, (float)game.At[0].Y + step.y) && !game.Place((float)game.At[0].X + step.x, (float)game.At[0].Y)) game.Place((float)game.At[0].X, (float)game.At[0].Y + step.y);
            }
            else if ((pointer || input.Click) && !button && den.OnTable(pixel, out var at)) game.Place(at.x, at.y);
            bool down = drawn && (input.Press || input.Click);
            if (!input.Draw && !input.Hold) drawn = true;
            if (!down) return;
            table.PutDown();
            drawn = false;
            Sfx.PlayLocal(Sound.Click, 0.4f, 1.5f);
            return;
        }

        if (input.Spins && !drawing)
        {
            table.Spin = Vector2.ClampMagnitude(table.Spin + input.Tip, 1f);
            input.Turn = input.Tilt = 0f;
        }
        if (!drawing)
        {
            table.Way -= input.Turn;
            den.PoolTilt = Mathf.Clamp(den.PoolTilt + input.Tilt, Lookout.Flattest, Lookout.Highest);
            if (poolFromAbove && pointer && !button && !input.Spins && den.OnTable(pixel, out var at))
            {
                Vector2 to = at - new Vector2((float)game.At[0].X, (float)game.At[0].Y);
                if (to.magnitude > Pool.Ball * 1.5f) table.Way = Mathf.Atan2(to.y, to.x);
            }
        }

        bool pulls = input.Draw || input.Hold;
        if (!pulls) drawn = true;
        if (drawing && input.Drop) { drawing = drawn = false; table.Power = 0f; Sfx.PlayLocal(Sound.Click, 0.3f, 0.8f); return; }
        if (pulls && drawn) { drawing = true; table.Power = Mathf.Min(1f, table.Power + Charges * dt); return; }
        if (!drawing) return;
        drawing = false;
        if (table.Power >= LeastShot) table.Shoot(table.Power);
        table.Power = 0f;
    }

    /// <summary>The other keys at the table, for whoever waits as well.</summary>
    void PoolKeys(Guest g)
    {
        if (Controls.LocalAway()) { g.Set(Doing.Free); return; }
        if (Controls.ViewPressed()) SwapPoolView();
        if (MayCallBot && Controls.SwapPressed()) Invite(Rival.Bot);
    }

    void SwapPoolView()
    {
        poolFromAbove = !poolFromAbove;
        Sfx.PlayLocal(Sound.Click, 0.5f, poolFromAbove ? 1.2f : 1f);
    }

    /// <summary>How much of what goes on at the table is heard where we are.</summary>
    float ByTable => PoolPlayer >= 0 || Floor.InGarage(party.Guests[Me].At) ? 1f : Floor.InKitchen(party.Guests[Me].At) || Floor.InAttic(party.Guests[Me].At) ? 0.4f : 0.15f;

    /// <summary>What's to be heard of it: all of it at the table and in the garage, and a little in the rest of the house.</summary>
    void PoolHeard(PoolTable table)
    {
        if (table.Noises.Count == 0) return;
        float near = ByTable;
        int few = 0;
        foreach (var n in table.Noises)
        {
            if (++few > 5) break; // the break
            float loud = Mathf.Clamp01(Mathf.Abs(n.Hard) / 3.2f);
            switch (n.What)
            {
                case Pool.Noise.Ball when n.Hard < 0f: Sfx.PlayLocal(Sound.Mallet, (0.18f + 0.45f * -n.Hard) * near, 2.1f); break; // the cue's tip
                case Pool.Noise.Ball: Sfx.PlayLocal(Sound.Click, (0.12f + 0.75f * loud) * near, 1.75f + 0.3f * loud); break;
                case Pool.Noise.Rail: Sfx.PlayLocal(Sound.Bump, (0.05f + 0.30f * loud) * near, 1.25f); break;
                case Pool.Noise.Pot: Sfx.PlayLocal(Sound.Empty, 0.75f * near, 0.62f); Sfx.PlayLocal(Sound.Mallet, 0.35f * near, 0.8f); break;
            }
        }
    }

    // ------------------------------------------------------------------ on the line

    /// <summary>How long that gets at most.</summary>
    const int PoolSize = 2 + PoolTable.Most + HockeyTable.Size + FoosballTable.Size;

    /// <summary>How all the games go, in front of the arcade: how long pool's part is, then all of it, the air hockey and the foosball.</summary>
    void TellPool(BinaryWriter w)
    {
        poolLine.SetLength(0);
        party.Pool.Write(poolWriter ??= new BinaryWriter(poolLine));
        poolWriter.Flush();
        w.Write((ushort)poolLine.Length);
        w.Write(poolLine.GetBuffer(), 0, (int)poolLine.Length);
        party.Hockey.Write(w);
        party.Foosball.Write(w);
    }

    readonly MemoryStream poolLine = new MemoryStream(PoolTable.Most);
    BinaryWriter poolWriter;

    /// <summary>The same, from `from` on. by: who says so on the owner's machine, or -1: the owner, for everybody. Returns where it ends.</summary>
    int HearPool(byte[] body, int from, int by)
    {
        if (body.Length < from + 2) return body.Length;
        int size = body[from] | body[from + 1] << 8;
        int end = from + 2 + size;
        if (size > PoolTable.Most || body.Length < end + HockeyTable.Size + FoosballTable.Size) return body.Length;
        party.Pool.Read(body, from + 2, size, party, by, Me);
        party.Hockey.Read(body, end, party, by, Me);
        party.Foosball.Read(body, end + HockeyTable.Size, party, by, Me);
        return end + HockeyTable.Size + FoosballTable.Size;
    }

    // ------------------------------------------------------------------ over the picture

    static Rect PoolViewButton => new Rect(UI.W - 266f, 88f, 230f, 50f);
    static Rect PoolBotButton => new Rect(UI.W - 266f, 212f, 230f, 50f);
    static Rect FlipButton => new Rect(UI.W - 266f, 150f, 230f, 50f);

    string PoolName(int p) => p < 0 ? "?" : p == Me ? "You" : rival == Rival.Bot && p == 1 ? "Bot" : $"P{p + 1}";

    void DrawPool(float w, float h)
    {
        DrawMatches(28f);
        if (over != Over.None || PoolPlayer < 0) return;
        var table = party.Pool;
        var game = table.Game;
        bool pad = Controls.OnPad;
        if (!PoolAims) // there's no cursor for them then, but they all have a key
        {
            if (Pixel.Button(AwayButton, "STEP AWAY")) { party.Guests[Me].Set(Doing.Free); return; }
            Pixel.Edge(AwayButton);
            if (Pixel.Button(PoolViewButton, poolFromAbove ? party.Axle.Top == Tabletop.Pool ? "CUE VIEW" : party.Axle.Top == Tabletop.Hockey ? "END VIEW" : "SIDE VIEW" : "TOP VIEW")) SwapPoolView();
            Pixel.Edge(PoolViewButton);
            if (MayCallBot)
            {
                if (Pixel.Button(PoolBotButton, "CALL A BOT")) Invite(Rival.Bot);
                Pixel.Edge(PoolBotButton);
            }
            if (Pixel.Button(FlipButton, "FLIP IT OVER")) AskFlip();
            Pixel.Edge(FlipButton);
        }
        if (DrawFlip(w, h, pad)) return;

        DrawRacks(table);

        int shooter = table.Shooter(party);
        bool mine = shooter == Me && !table.Idle;
        TableWords(w, FlipWords() ?? PoolWords(table, shooter), FlipWords() != null ? Pixel.Gold : game.Winner >= 0 ? Pixel.Gold : game.Foul && poolSaid < 4f ? Pixel.Rose : Color.white);
        if (mine && !game.Moving && game.Winner < 0 && !table.Placing) DrawCue(table, h);
        PoolMoves(w, h, mine && !game.Moving && game.Winner < 0, table.Placing, pad);
    }

    /// <summary>At the top left: who has what, and what's left of it. Whoever's turn it is has the arrow.</summary>
    void DrawRacks(PoolTable table)
    {
        var game = table.Game;
        for (int side = 0; side < 2; side++)
        {
            int p = PoolTable.At(party, side);
            if (p < 0 && !table.Alone) continue;
            if (table.Alone && side == 1 && game.Group[0] < 0) continue;
            float y = 34f + side * 66f;
            var r = new Rect(34f, y, 432f, 56f);
            bool on = game.Turn == side && game.Winner < 0;
            Pixel.Box(r, Pixel.Night, on ? Pixel.Gold : Pixel.Mist);
            string name = table.Alone ? game.Group[side] < 0 ? "Practice" : game.Group[side] == 0 ? "Solids" : "Stripes" : PoolName(p);
            UI.Pixels(new Rect(r.x + 16f, r.y, 140f, r.height), name, 34, p >= 0 && !table.Alone ? Pixel.TeamInk[p] : Color.white, TextAnchor.MiddleLeft);
            if (game.Group[side] < 0) { UI.Pixels(new Rect(r.x + 160f, r.y, 260f, r.height), "Table is open", 28, Pixel.Mist, TextAnchor.MiddleLeft); continue; }
            int first = game.Group[side] == 0 ? 1 : 9;
            for (int i = 0; i < 7; i++) Token(new Vector2(r.x + 174f + i * 31f, r.center.y), first + i, !game.At[first + i].Gone);
            Token(new Vector2(r.x + 174f + 7 * 31f + 8f, r.center.y), Pool.Eight, !game.At[Pool.Eight].Gone);
        }
    }

    /// <summary>The colours that the balls have, from the cue ball on: the same as in Art/Den/pooltable.py.</summary>
    static readonly uint[] BallPaint = { 0xf3efe4, 0xf0b429, 0x2456b0, 0xc8322c, 0x5b2f8f, 0xe0701f, 0x1f7a48, 0x7a2030, 0x17171a };

    static void Token(Vector2 at, int n, bool there)
    {
        var paint = Pixel.Hue(BallPaint[n > 8 ? n - 8 : n]);
        if (!there) { Pixel.Disc(at, 12f, UI.Alpha(paint, 0.18f), 3f); return; }
        if (n == 8) Pixel.Disc(at, 15f, Pixel.Mist, 3f); // black on dark blue
        Pixel.Disc(at, 12f, n > 8 ? Pixel.Hue(BallPaint[0]) : paint, 3f);
        if (n > 8) UI.Fill(new Rect(at.x - 11f, at.y - 5f, 22f, 10f), paint);
        if (n == 8) Pixel.Disc(at, 5f, Color.white, 2f);
    }

    /// <summary>What there's to say: how the last shot went, and then whose turn it is.</summary>
    string PoolWords(PoolTable table, int shooter)
    {
        var game = table.Game;
        string Who(int side) => table.Alone ? "You" : PoolName(PoolTable.At(party, side));
        if (table.Idle || shooter < 0) return null;
        if (game.Winner >= 0)
        {
            int p = PoolTable.At(party, game.Winner);
            string won = table.Alone ? game.Said == Pool.Word.EightDown ? "That's the table" : "The table lost this one" : p == Me ? "You won" : $"{PoolName(p)} won";
            string how = game.Said == Pool.Word.EightDown ? "the eight is down" : game.Said == Pool.Word.EightEarly ? "the eight went down too early" : game.Said == Pool.Word.EightFoul ? "the eight went down on a foul" : null;
            return how != null ? $"{won}: {how}" : won;
        }
        if (game.Moving) return null;
        bool mine = shooter == Me;
        if (game.Opening) return mine ? table.Placing ? "Your break: place the cue ball" : null : $"{PoolName(shooter)} breaks";
        if (poolSaid < 3.6f)
        {
            string next = mine ? "ball in hand" : table.Alone ? "ball in hand" : $"{PoolName(shooter)} has ball in hand";
            switch (game.Said)
            {
                case Pool.Word.CueIn: return $"The cue ball went in: {next}";
                case Pool.Word.NothingHit: return $"No ball was hit: {next}";
                case Pool.Word.WrongBall: return $"The wrong ball first: {next}";
                case Pool.Word.EightBack: return "The eight is back on its spot";
                case Pool.Word.Solids: return Has(game.By, "solids");
                case Pool.Word.Stripes: return Has(game.By, "stripes");
            }
            if (!table.Alone && !game.Again) return mine ? "Your turn" : $"{PoolName(shooter)} is up";
        }
        return mine && table.Placing ? "Place the cue ball" : null;

        string Has(int side, string what) { string who = Who(side); return who == "You" ? $"You have the {what}" : $"{who} has the {what}"; }
    }

    /// <summary>Next to the cue: how hard, and where it meets the ball.</summary>
    void DrawCue(PoolTable table, float h)
    {
        var r = new Rect(34f, h - 250f, 300f, 172f);
        Pixel.Box(r);
        var ball = new Vector2(r.x + 66f, r.y + 74f);
        Pixel.Disc(ball, 46f, Pixel.Hue(BallPaint[0]), 4f);
        Pixel.Disc(ball + new Vector2(table.Spin.x, -table.Spin.y) * 28f, 8f, Pixel.Rose, 2f);
        UI.Pixels(new Rect(r.x + 8f, r.yMax - 46f, 116f, 40f), "SPIN", 28, Pixel.Mist);
        UI.Pixels(new Rect(r.x + 140f, r.y + 22f, 144f, 40f), "POWER", 28, Pixel.Mist, TextAnchor.MiddleLeft);
        Pixel.Bar(new Rect(r.x + 140f, r.y + 64f, 138f, 26f), table.Power, table.Power > 0.8f ? Pixel.Rose : Pixel.Gold);
        UI.Pixels(new Rect(r.x + 140f, r.y + 96f, 144f, 40f), $"{Mathf.RoundToInt(table.Power * 100f)}%", 34, Color.white, TextAnchor.MiddleLeft);
    }

    /// <summary>One of the moves at the bottom right, and up from there.</summary>
    void MoveRow(float w, ref float y, string key, string what)
    {
        const int size = 28;
        float cap = Pixel.KeyWidth(key, size), text = UI.MeasurePixels(what, size), all = cap + text + 36f;
        var r = new Rect(w - 34f - all, y, all, 46f);
        Pixel.Box(r);
        Pixel.Key(new Rect(r.x + 9f, r.y + 6f, cap, 34f), key, size, Pixel.Team[Me], Color.white);
        UI.Pixels(new Rect(r.x + cap + 21f, r.y, text + 10f, r.height), what, size, Color.white, TextAnchor.MiddleLeft);
        y -= 52f;
    }

    /// <summary>What can be done at the table whichever game is up.</summary>
    void TableMoves(float w, ref float y, bool pad)
    {
        MoveRow(w, ref y, pad ? "B" : "ESC", "Step away");
        if (MayCallBot) MoveRow(w, ref y, pad ? "Y" : "Q", "Call a bot over");
        MoveRow(w, ref y, pad ? "X" : "F", "Flip the table, hold to go on");
    }

    /// <summary>What there's to say, at the top of the picture.</summary>
    static void TableWords(float w, string words, Color ink)
    {
        if (words == null) return;
        float wide = UI.MeasurePixels(words, 45) + 70f;
        var r = new Rect(w / 2f - wide / 2f, 118f, wide, 72f);
        Pixel.Box(r);
        UI.Pixels(r, words, 45, ink);
    }

    /// <summary>The moves, at the bottom right.</summary>
    void PoolMoves(float w, float h, bool mine, bool placing, bool pad)
    {
        float y = h - 76f;
        void Row(string key, string what) => MoveRow(w, ref y, key, what);
        TableMoves(w, ref y, pad);
        if (!placing) Row(pad ? "RS" : "V", poolFromAbove ? "Behind the cue" : "From above");
        if (!mine) return;
        if (placing) { Row(pad ? "A" : "CLICK", "Put it down"); Row(pad ? "LS" : "MOUSE", "Move the ball"); return; }
        if (drawing) { Row(pad ? "LT" : "RIGHT CLICK", "Don't shoot"); return; }
        Row(pad ? "LT + LS" : "RIGHT CLICK", "Spin: hold and move");
        if (!pad) Row("SHIFT", "Aim finer");
        Row(pad ? "HOLD A" : "HOLD CLICK", "Draw back, let go to shoot");
        Row(pad ? "LS + RS" : "MOUSE", "Aim and tilt");
    }
}
