using System.Collections.Generic;
using Split;
using Split.Sim;
using UnityEngine;
using Phase = Split.Sim.Phase;
using Rules = Split.Sim.Rules;

/// <summary>
/// A dungeon crawl in turns, with painted miniatures on a table. Each player picks three of five heroes, and both parties go through the same four
/// rooms full of monsters, chests and each other. Whoever has carried the most loot out at the end wins.
///
/// The rules are in Split/Sim (no scene objects; the numbers in Rules.cs, the rooms in Room.cs). They write down what happens, and SplitView tells it, one
/// thing after the other. That list is also what online play sends, so the joiner tells it too and sends back orders. The models come from
/// Art/Split, and it began as Mockups/SplitTheParty.
/// </summary>
public class SplitTheParty : Scenario
{
    public override string Title => "Split the Party";
    public override Briefing Briefing => new Briefing
    {
        View = "Turn-based RPG",
        Goal = "Carry more loot out of the dungeon than your rival.",
        Clock = Bot.Active ? "" : $"{Rules.Turn:0} seconds a turn",
        Rules = new[]
        {
            ("Turns", "Everybody gets a walk, an action and a bonus action."),
            ("Loot", "Walk over it. What you carry only counts once the room is over."),
            ("Falling", "Whoever falls drops half of theirs, and is back in the next room."),
            ("Rooms", "Four of them, three or four rounds each. What is still there stays there."),
            ("Dice", "The chance stands next to the cursor. High ground helps. So does hitting somebody who's asleep."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Aim", "[Mouse]", "[Left stick]"),
            new Briefing.Binding("Walk, hit, open", "[Click]", "[A]"),
            new Briefing.Binding("Pick an action", "[1] to [6]", "[LB] [RB]"),
            new Briefing.Binding("Never mind", "[Right click]", "[B]"),
            new Briefing.Binding("End the turn", "[Space]", "[Y]"),
            new Briefing.Binding("Hurry the others", "[Space] (Hold)", "[Y] (Hold)"),
            new Briefing.Binding("Move the view", "[W] [A] [S] [D]", "[Right stick]"),
            new Briefing.Binding("Turn the view", "[Q] [E]", ""),
            new Briefing.Binding("Closer, further", "[Wheel]", "[LT] [RT]"),
        },
    };
    public override bool Endless => true; // it ends after its four rooms
    public override bool ShowsClock => false;
    public override bool StartsAtOnce => true; // with picking heroes
    public override bool BuiltByJoiner => true;
    public override bool ShowsScore => false; // the turns are up there
    public override float ShadowDistance => 90f;

    Match match;
    Brain brain; // the bot
    Teller teller; // the host's
    Listener listener; // the joiner's, and of whoever watches
    SplitView view;
    SplitPick pick;
    SplitHand hand;
    SplitHud hud;
    SplitAudio sound;
    int picks;
    float think;
    bool open, won;
    static int favorites; // the heroes of the last time
    static readonly float[] alone = new float[1];

    static int Here => NetSession.Watching ? -1 : GameManager.LocalPlayer;

    public override void BuildWorld()
    {
        int seed = Random.Range(1, 1000000);
        if (NetSession.Mode == NetSession.Role.Client) { match = new Match(); listener = new Listener(); }
        else
        {
            match = new Match(seed, !Bot.Active && !GameManager.Touring);
            if (NetSession.Mode == NetSession.Role.Host) teller = new Teller();
            if (Bot.Active) { brain = new Brain(1.0 - Bot.Skill, seed); match.Fill(1); }
            if (GameManager.Touring) { match.Fill(0); match.Fill(1); }
        }
        view = new SplitView(transform);
        view.Show(false);
        pick = new SplitPick(transform);
        sound = new SplitAudio(gameObject);
        view.Sound = sound.Play;
        hand = new SplitHand(Here, view, Give);
        hud = new SplitHud(Here);
        picks = favorites;
        for (int i = Rules.Heroes - 1; i >= 0; i--) if ((picks & 1 << i) != 0) pick.Shows = i;
        pick.Tick(Here < 0 ? 0 : picks, Mathf.Max(0, Here), 1f);
    }

    public override void StartRound() { base.StartRound(); open = true; if (Here == 0 && picks != 0) Pick(false); }

    // The network carries orders of Castle Siege's kind: a verb and a few numbers.
    static Siege.Sim.Order Wrap(Order o) => new Siege.Sim.Order { What = (Siege.Sim.Command)(byte)o.What, A = (int)o.Act, B = o.To, C = (float)o.At.X, D = (float)o.At.Y, E = o.Turn };
    static Order Unwrap(Siege.Sim.Order o) => new Order { What = (Verb)(byte)o.What, Act = (Act)(byte)Mathf.RoundToInt(o.A), To = Mathf.RoundToInt(o.B), At = new Spot(o.C, o.D), Turn = Mathf.RoundToInt(o.E) };

    /// <summary>The joiner's go to the host, which looks at them once more.</summary>
    bool Give(Order o)
    {
        if (listener == null) return match.Do(0, o);
        NetSession.Send(Wrap(o));
        return true;
    }

    /// <summary>Whom they have picked so far. done: and that's it.</summary>
    void Pick(bool done) => Give(new Order { What = Verb.Pick, Act = done ? Act.Sword : Act.None, To = picks });

    protected override void Update()
    {
        if (view == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f), real = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (listener == null && IsPlaying)
        {
            foreach (var order in NetSession.RemoteOrders) match.Do(1, Unwrap(order));
            var now = match.Game?.Now;
            bool bot = now == null || now.Side == 2 || brain != null && now.Side == 1 || GameManager.Touring;
            match.Step(dt, view.Settled, !bot);
            if (bot && match.Phase == Phase.Play) Think(dt);
        }
        bool inside = match.Phase != Phase.Pick && match.Game != null;
        if (inside && pick != null) { pick.Away(); pick = null; view.Show(true); }
        bool playing = !GameManager.Paused && Time.timeScale > 0f && Here >= 0 && (listener != null || IsPlaying && open);
        hand.Update(match, playing, real);
        if (pick != null) Picking(playing, dt);
        else
        {
            view.Tick(match, dt);
            hud.Update(hand, real);
            if (match.Phase == Phase.Over && view.Settled)
            {
                if (!won) { won = true; view.Zoom = 1.12f; view.Middle = Vector2.zero; sound.Play(Snd.Win, 1f); }
                if (listener == null && IsPlaying && (match.Clock <= 0f || brain != null && hand.Clicked && match.Clock < Rules.Sheet - 2f)) DeclareWinner(match.Game.Winner);
            }
        }
        sound.Update(inside);
        base.Update();
    }

    /// <summary>Whoever isn't a person: one thing at a time, once the last one has been seen.</summary>
    void Think(float dt)
    {
        var g = match.Game;
        if (g.Over || g.Now == null || !view.Settled) { think = 0.05f; return; }
        if ((think -= dt) > 0f) return;
        var u = g.Now;
        int turn = g.Turns;
        think = 0.05f;
        // The monsters play as well as they can: they are on nobody's side
        var mind = u.Side == 1 && brain != null ? brain : monsters;
        if (!mind.Think(g) && g.Turns == turn) g.End();
    }
    readonly Brain monsters = new Brain();

    void Picking(bool playing, float dt)
    {
        bool mine = playing && !match.Ready[Here];
        int plate = Here < 0 ? -1 : SplitHud.OnPlate(hand.Cursor, pick);
        pick.Over = Here < 0 ? -1 : plate >= 0 ? plate : pick.At(hand.Cursor.x / UI.W, 1f - hand.Cursor.y / UI.H);
        if (pick.Over >= 0) pick.Shows = pick.Over;
        if (mine)
        {
            int who = hand.Digit >= 1 && hand.Digit <= Rules.Heroes ? hand.Digit - 1 : hand.Clicked ? pick.Over : -1;
            bool start = hand.Go || hand.Clicked && SplitHud.OnStart(hand.Cursor);
            if (who >= 0)
            {
                pick.Shows = who;
                if ((picks & 1 << who) != 0) picks &= ~(1 << who);
                else if (Match.Count(picks) < Rules.Party) picks |= 1 << who;
                else { sound.Play(Snd.Tok, 0.7f); return; }
                sound.Play(Snd.Tok, 1f);
                Pick(false);
            }
            else if (start && Match.Count(picks) == Rules.Party && (sending -= dt) <= 0f)
            {
                favorites = picks;
                sending = 0.5f;
                sound.Play(Snd.Dice, 1f);
                Pick(true);
            }
        }
        sending -= dt;
        // The clock may have picked the rest
        pick.Tick(Here < 0 ? 0 : match.Ready[Here] && match.Picks[Here] != 0 ? match.Picks[Here] : picks, Mathf.Max(0, Here), dt);
    }
    float sending;

    void OnDestroy() => Resources.UnloadUnusedAssets();

    // ---------------------------------------------------------------- online

    /// <summary>Only somebody online needs to be told.</summary>
    public override float[] HudData() => teller == null ? alone : teller.Write(match, Time.time);
    public override void Mirrored(float[] data) => listener?.Read(data, match);
    public override void DrawHud(float[] data)
    {
        if (view == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        if (pick != null) hud.Draw(match, pick, picks, hand);
        else hud.Draw(match, view, hand);
    }
}
