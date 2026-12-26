using Spy;
using Spy.Sim;
using UnityEngine;

/// <summary>
/// Eye Spy: a tiny island full of things, printed on paper, that both players turn round and search for the same nine things. First to
/// five wins. The rules are in Spy/Sim (numbers in Rules.cs), how it looks in Spy/SpyView.cs and its shaders, and the island comes from
/// Art/Spy. This fits it into the arena.
///
/// Online each machine draws its own island. The host says who has found what; the joiner says what it has picked.
/// </summary>
public class EyeSpy : Scenario
{
    public override string Title => "Eye Spy";
    public override Briefing Briefing => new Briefing
    {
        View = "A tiny island you can turn round",
        Goal = "Be the first to spot " + Rules.ToWin + " of the " + Rules.List + " things on the list.",
        TimeUp = "Whoever found the most wins. Level: the next find does",
        Rules = new[]
        {
            ("One list", "You both look for the same things. Whoever picks one first keeps it."),
            ("Look around", "Turn the island. Things hide behind houses, under trees and on roofs."),
            ("Wrong pick", "Your view gets a blot and you can't pick for a moment."),
            ("Stuck?", "If nobody finds anything for a while, a ring shows where to look."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Turn the island", "[W] [A] [S] [D]", "[Arrows]", "[Left stick]"),
            new Briefing.Binding("Move the glass", "[Mouse]", "[I] [J] [K] [L]", "[Right stick]"),
            new Briefing.Binding("Pick what's under it", "[Click] or [F]", "[Enter]", "[RT]"),
            new Briefing.Binding("Look closely", "Hold [Right click] or [E]", "Hold [O]", "Hold [LT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's nothing left to count once only the next find matters.</summary>
    public override bool ShowsClock => hunt == null || !hunt.Sudden;

    /// <summary>How long everybody gets to see the last find.</summary>
    const float After = 1.3f;
    const int Joined = 1; // the joiner's player
    const int Header = 4;

    static int rounds;

    Hunt hunt;
    SpyView view;
    SpyHud hud;
    SpyAudio sound;
    Brain brain;
    readonly Lens[] lens = { new Lens(), new Lens() };
    readonly bool[] own = new bool[2], held = new bool[2];
    readonly int[] owners = new int[Rules.List], misses = new int[2];
    bool open, joiner, met;
    int id, picks, picked = Finger.Air, heard = -1, turned;
    float done, scale = 1f;
    readonly float[] mine = new float[3 + Lens.Size];
    float[] packet, last;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        view = new SpyView(transform);
        hud = new SpyHud();
        sound = new SpyAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(new Hunt(SpyLook.Isle, joiner ? 1 : Random.Range(1, 1000000)));
    }

    void Begin(Hunt h)
    {
        hunt = h;
        view.Reset(h);
        hud.Reset();
        for (int i = 0; i < owners.Length; i++) owners[i] = h.Owner[i];
        for (int p = 0; p < 2; p++)
        {
            misses[p] = h.Misses[p];
            lens[p].Reset(h.Seed % 360 + p * 180f); // they start on opposite sides
            own[p] = !NetSession.Watching && (joiner ? p == Joined : p == 0 || brain == null && NetSession.Mode == NetSession.Role.Offline);
        }
        turned = 0;
        done = 0f;
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    /// <summary>The game keeps its own time, and goes on for a moment after the last find.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, hunt.TimeLeft);

    protected override void Update()
    {
        if (view == null) return;
        base.Update();
        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);

        for (int p = 0; p < 2; p++)
        {
            var part = GameManager.ViewportFor(p);
            lens[p].Aspect = part.HasValue ? part.Value.width * Screen.width / Mathf.Max(1f, part.Value.height * Screen.height) : 1.78f;
            if (!open) { if (!joiner || own[p]) lens[p].Yaw = Mathf.Repeat(lens[p].Yaw + dt * 9f, 360f); continue; } // it turns by itself until they may
            if (own[p]) { if (dt > 0f) Act(p, Controls.Fps(p), dt); }
            else if (last != null) lens[p].Follow(last, Header + Hunt.Size + p * Lens.Size, 1f - Mathf.Exp(-dt * 12f));
        }

        if (open)
        {
            hunt.Step(dt);
            if (brain != null)
            {
                int pick = brain.Think(hunt, dt);
                if (pick != Finger.Air) hunt.Try(1, pick);
            }
        }
        Notice();
        view.Tick(lens, dt);
        hud.Tick(hunt, open, dt);
        if (hud.Turned > turned) { turned = hud.Turned; sound.Turn(turned); }
        sound.Tick(hunt, open, dt);

        if (hunt.Over) done += dt;
        if (!joiner && IsPlaying && done > After) DeclareWinner(hunt.Winner);
    }

    /// <summary>One player at this machine.</summary>
    void Act(int p, FpsInput f, float dt)
    {
        bool keys = Controls.OnPad(p) || p == 1 && !Controls.SoloMachine; // no mouse
        lens[p].Read(f.Move, f.Look, f.Aim, keys, dt);
        bool press = f.Fire && !held[p];
        held[p] = f.Fire;
        if (!press || hunt.Over || hunt.Wait[p] > 0f || !view.Ready) return;
        int what = Finger.At(hunt, lens[p]);
        if (what == Finger.Air) return; // only paper there
        hud.Tapped(p);
        sound.Tap(p);
        if (joiner) { picks++; picked = what; } // the host decides
        else hunt.Try(p, what);
    }

    /// <summary>Whatever has changed, here or on the other machine, gets its stamp or its blot.</summary>
    void Notice()
    {
        for (int i = 0; i < owners.Length; i++)
        {
            if (owners[i] == hunt.Owner[i]) continue;
            owners[i] = hunt.Owner[i];
            if (owners[i] < 0) continue;
            view.Found(hunt.List[i]);
            hud.Found(i);
            sound.Found(owners[i], hunt.Count(owners[i]));
        }
        for (int p = 0; p < 2; p++)
        {
            if (hunt.Misses[p] > misses[p]) { hud.Wrong(p, lens[p].Ring); sound.Wrong(p); }
            misses[p] = hunt.Misses[p];
        }
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !own[Joined]) return null;
        mine[0] = id; mine[1] = picks; mine[2] = picked;
        lens[Joined].Save(mine, 3);
        return mine;
    }

    public override void JoinerSent(float[] d)
    {
        if (joiner || hunt == null || brain != null || d == null || d.Length != mine.Length || (int)d[0] != id) return;
        lens[Joined].Follow(d, 3, 1f);
        int n = (int)d[1], what = (int)d[2];
        if (heard >= 0 && n > heard && open && what >= Finger.Island) hunt.Try(Joined, what);
        heard = n;
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || hunt == null) return null;
        if (packet == null) packet = new float[Header + Hunt.Size + 2 * Lens.Size];
        packet[0] = id; packet[1] = open ? 1f : 0f; packet[2] = Time.timeScale; packet[3] = done;
        hunt.Save(packet, Header);
        for (int p = 0; p < 2; p++) lens[p].Save(packet, Header + Hunt.Size + p * Lens.Size);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Hunt.Size + 2 * Lens.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0];
        met = true;
        if (Hunt.SeedOf(d, Header) != hunt.Seed || fresh)
        {
            Begin(new Hunt(SpyLook.Isle, Hunt.SeedOf(d, Header)));
            id = (int)d[0];
            picks = 0; picked = Finger.Air;
            hunt.Load(d, Header);
            for (int i = 0; i < owners.Length; i++) owners[i] = hunt.Owner[i]; // whatever is old news to a spectator who has only just come
            for (int p = 0; p < 2; p++) misses[p] = hunt.Misses[p];
        }
        else hunt.Load(d, Header);
        open = d[1] != 0f;
        scale = Mathf.Clamp(d[2], 0f, 4f);
        if (last == null || last.Length != d.Length) last = new float[d.Length];
        System.Array.Copy(d, last, d.Length);
    }

    // ---------------------------------------------------------------- on screen

    public override void DrawHud(float[] data)
    {
        if (view == null || Event.current.type != EventType.Repaint) return;
        hud.Draw(hunt, lens, open);
    }
}
