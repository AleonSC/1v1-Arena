using Moon;
using Moon.Sim;
using UnityEngine;

/// <summary>
/// Two ninja, one village (a different one every time), at night. Before each round both pick a weapon, an ability and two tools; then they hunt each other
/// over the roofs, through paper doors and past lanterns that give away whoever stands behind the paper.
///
/// The game itself is in Sim/ (no scene objects, 60 steps a second); everything on screen is in MoonView. Between them goes a
/// MoonState, which is also what online play sends, so the joiner draws the village itself. The models are made in Blender:
/// see Art/Moonshadow.
/// </summary>
public class Moonshadow : Scenario
{
    public override string Title => "Moonshadow";
    public override Briefing Briefing => new Briefing
    {
        View = "Stealth Game",
        Goal = "Kill the other ninja. First to win two rounds.",
        TimeUp = "Most health wins the round",
        Rules = new[]
        {
            ("Objective", "The round starts in stealth mode and the goal is to get a lethal sneak attack on the enemy. Click on an enemy from any distance to mark them as \"Noticed\" and pivot the gameplay to faster-paced direct combat. Utilize a selected loadout for the mission."),
            ("Interactables", "There are doors and lights that can be interacted with to aid in stealth."),
            ("Parkour", "You can climb and balance on most of the map geometry."),
        },
        SticksLeft = true,
        Controls = new[]
        {
            new Briefing.Binding("Select equipment", "[1] [2] or [Wheel]", ""),
            new Briefing.Binding("Light attack, Heavy attack", "[Click] [Right click]", "[RB] [RT]"),
            new Briefing.Binding("Block (Hold)", "[Q]", "[LT]"),
            new Briefing.Binding("Ability", "[E]", "[LB]"),
            new Briefing.Binding("Use equipment", "[F]", ""),
            new Briefing.Binding("Jump", "[Space]", "[A]"),
            new Briefing.Binding("Dash (Hold)", "[Shift]", ""),
            new Briefing.Binding("Sneak", "[C]", "[B]"),
            new Briefing.Binding("Interact", "[X]", "Press [Right stick]"),
            new Briefing.Binding("Equipment 1, Equipment 2", "", "[X] [Y]"),
            new Briefing.Binding("Dash", "", "Press [Left stick]"),
        },
        Moves = new[]
        {
            new Briefing.Binding("Parry", "[Q] as a hit lands", "[LT] as a hit lands"),
            new Briefing.Binding("Dodge roll", "Hold [Q] + [Shift]", "Hold [LT] + [Left stick]"),
            new Briefing.Binding("Combo", "[Click] x3 then [Right click]", "[RB] x3 then [RT]"),
            new Briefing.Binding("Feint", "[Right click] then [Q]", "[RT] then [LT]"),
            new Briefing.Binding("Double jump", "[Space] [Space]", "[A] [A]"),
            new Briefing.Binding("Wall run", "Hold [Space] at a wall", "Hold [A] at a wall"),
            new Briefing.Binding("Slide", "Hold [Shift] + [C]", "[Left stick] + [B]"),
            new Briefing.Binding("Let go, drop", "[C]", "[B]"),
        },
    };
    /// <summary>Not while there are cards to click.</summary>
    public override bool UsesMouse => now.Stage != Stage.Pick;
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override float ShadowDistance => 48f;

    const float Dt = MoonSim.Dt;

    MoonSim sim; // null for the joiner
    MoonStream stream;
    MoonView view;
    readonly MoonState now = new MoonState();
    readonly MoonState before = new MoonState(), after = new MoonState(); // the last two steps
    readonly Pad[] pads = new Pad[2];
    readonly int[] readyFor = { -1, -1 }; // which round, so that being ready for one doesn't count for the next
    float leftover;
    float[] sent;

    static int last = -1;

    /// <summary>Any of them but the one from last time.</summary>
    static Village Anywhere()
    {
        int n = Random.Range(0, last < 0 ? Village.Count : Village.Count - 1);
        if (last >= 0 && n >= last) n++;
        return Village.Of(last = n);
    }

    public override void BuildWorld()
    {
        // Which village it is comes from the host: see Mirrored.
        if (NetSession.Mode == NetSession.Role.Client) { stream = new MoonStream(); return; }
        sim = new MoonSim(Random.Range(1, 1000000), false, 0f, Bot.Active, Bot.Skill, Anywhere());
        view = new MoonView(transform, sim.Place);
        if (NetSession.Mode == NetSession.Role.Host) sim.Late = 0.2f;
        before.Take(sim, 0f);
        after.Take(sim, 0f);
        now.Take(sim, 0f);
        view.Update(now, 0f);
    }

    void OnDestroy()
    {
        view?.Drop();
        Resources.UnloadUnusedAssets();
    }

    protected override void Update()
    {
        if (view == null) return;
        // Long hitches slow the game down rather than sending people through walls.
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (sim != null)
        {
            bool going = IsPlaying || HasResult;
            if (going) Run(dt);
            after.Take(sim, going ? Time.timeScale : 0f);
            Between();
        }
        else
        {
            Press();
            if (!stream.Sample(now, dt)) return;
            now.Ninjas[1].Kit = now.Stage == Stage.Pick && !NetSession.Watching ? view.Hud.Picks[1].Kit : now.Ninjas[1].Kit; // tried on at once
        }
        view.Update(now, dt, stream?.Newest);
        base.Update();
    }

    /// <summary>What is pressed here. Which tool is picked never leaves this machine: using it is the same as pressing that one.</summary>
    NinjaInput Ninja()
    {
        var i = Controls.LocalNinja();
        if (now.Stage == Stage.Pick) { view.Hud.Picked = 0; return i; }
        int pick = i.First ? 0 : i.Second ? 1 : i.Pick;
        if (pick >= 0) view.Hud.Pick(pick);
        if (i.Tool) { if (view.Hud.Picked == 0) i.First = true; else i.Second = true; }
        return i;
    }

    /// <summary>Whatever was tapped or turned since the last step still counts.</summary>
    static void Add(ref Pad pad, NinjaInput i)
    {
        pad.Move = i.Move;
        pad.Look += i.Look;
        pad.Jump |= i.Jump; pad.Light |= i.Light; pad.Heavy |= i.Heavy; pad.Use |= i.Use; pad.First |= i.First; pad.Second |= i.Second; pad.Duck |= i.Duck; pad.Ability |= i.Ability;
        pad.JumpHeld = i.JumpHeld; pad.Guard = i.Guard; pad.Dash = i.Dash; pad.Sneak = i.Sneak; pad.AbilityHeld = i.AbilityHeld;
    }

    static void Spend(ref Pad pad)
    {
        pad.Look = Vector2.zero;
        pad.Jump = pad.Light = pad.Heavy = pad.Use = pad.First = pad.Second = pad.Duck = pad.Ability = false;
    }

    void Run(float dt)
    {
        bool online = NetSession.Mode == NetSession.Role.Host;
        for (int i = 0; i < 2; i++)
        {
            if (sim.Brains[i] != null) continue;
            if (i == 1 && online) { pads[1].Look += Controls.Fps(1).Look; continue; } // the rest comes through JoinerSent
            Add(ref pads[i], Ninja());
            pads[i].Kit = view.Hud.Picks[i].Kit.Pack();
            readyFor[i] = view.Hud.Picks[i].ReadyFor;
        }
        for (leftover += dt; leftover >= Dt; leftover -= Dt)
        {
            before.Take(sim, 1f);
            for (int i = 0; i < 2; i++)
            {
                if (sim.Brains[i] != null) continue;
                sim.Pads[i] = pads[i];
                sim.Pads[i].Ready = readyFor[i] == sim.Round;
            }
            sim.Step();
            for (int i = 0; i < 2; i++) Spend(ref pads[i]);
            foreach (var c in sim.Cues)
                switch (c.Kind)
                {
                    case CueKind.Hit: SlowMo.Play(0.12f, 0.035f); break; // it lands
                    case CueKind.HeavyHit: SlowMo.Play(0.07f, 0.085f); break;
                    case CueKind.Clash: SlowMo.Play(0.1f, 0.06f + 0.06f * c.Size); break;
                    case CueKind.Parry: case CueKind.Catch: SlowMo.Play(0.2f, 0.16f); break;
                    case CueKind.Break: SlowMo.Play(0.25f, 0.14f); break;
                    case CueKind.Ambush: SlowMo.Play(0.06f, 0.16f); break;
                    case CueKind.Noticed: SlowMo.Play(0.3f, 0.22f); break;
                    case CueKind.Kill: SlowMo.Play(0.55f, 0.7f); break;
                    case CueKind.Die: SlowMo.Play(0.3f, 0.9f); break;
                }
        }
    }

    /// <summary>Screens are often quicker than the rules: shows the moment in between the last two steps. Looking about doesn't wait.</summary>
    void Between()
    {
        now.Blend(before, after, leftover / Dt);
        if (now.Stage != Stage.Fight && now.Stage != Stage.Count) return;
        for (int i = 0; i < 2; i++)
        {
            var f = now.Ninjas[i];
            if (sim.Brains[i] != null || f.Act == Act.Kill || f.Act == Act.Killed) continue;
            f.Yaw = after.Ninjas[i].Yaw + pads[i].Look.x;
            f.Pitch = Mathf.Clamp(after.Ninjas[i].Pitch + pads[i].Look.y, -78f, 78f);
        }
    }

    protected override void Tick()
    {
        if (sim == null) return;
        // The rules decide what happens when it runs out: see MoonSim.
        TimeLeft = sim.Stage == Stage.End || sim.Stage == Stage.Over ? Mathf.Max(0.01f, TimeLeft + Time.deltaTime) : Mathf.Max(0.01f, sim.Clock);
        if (sim.Stage == Stage.Over) DeclareWinner(sim.Winner);
    }

    // ---------------------------------------------------------------- online

    // What the joiner presses, as it's sent: taps are counted, so that none is lost.
    const int Moves = 2, Taps = 8;
    readonly float[] mine = new float[Moves + Taps + 2];
    readonly int[] theirs = { -1, -1, -1, -1, -1, -1, -1, -1 };

    /// <summary>Joiner: takes down what is pressed.</summary>
    void Press()
    {
        var i = Ninja();
        mine[0] = i.Move.x; mine[1] = i.Move.y;
        bool[] taps = { i.Jump, i.Light, i.Heavy, i.Use, i.First, i.Second, i.Duck, i.Ability };
        for (int k = 0; k < Taps; k++) if (taps[k]) mine[Moves + k]++;
        mine[Moves + Taps] = (i.JumpHeld ? 1 : 0) | (i.Guard ? 2 : 0) | (i.Dash ? 4 : 0) | (i.Sneak ? 8 : 0) | (i.AbilityHeld ? 16 : 0);
        var pick = view.Hud.Picks[1];
        mine[Moves + Taps + 1] = pick.Kit.Pack() | (pick.Ready ? 1 << 12 : 0) | (now.Round & 15) << 13; // which round it's for
    }

    public override float[] JoinerData() => stream != null ? mine : null;

    public override void JoinerSent(float[] data)
    {
        if (sim == null || data == null || data.Length != mine.Length) return;
        ref var p = ref pads[1];
        p.Move = Vector2.ClampMagnitude(new Vector2(data[0], data[1]), 1f);
        for (int k = 0; k < Taps; k++)
        {
            if (!More(data[Moves + k], ref theirs[k]) || !IsPlaying) continue;
            if (k == 0) p.Jump = true; else if (k == 1) p.Light = true; else if (k == 2) p.Heavy = true; else if (k == 3) p.Use = true;
            else if (k == 4) p.First = true; else if (k == 5) p.Second = true; else if (k == 6) p.Duck = true; else p.Ability = true;
        }
        int held = Mathf.RoundToInt(data[Moves + Taps]), kit = Mathf.RoundToInt(data[Moves + Taps + 1]);
        p.JumpHeld = (held & 1) != 0; p.Guard = (held & 2) != 0; p.Dash = (held & 4) != 0; p.Sneak = (held & 8) != 0; p.AbilityHeld = (held & 16) != 0;
        p.Kit = kit & 1023;
        readyFor[1] = (kit >> 12 & 1) != 0 && (kit >> 13 & 15) == (sim.Round & 15) ? sim.Round : -1;
    }

    /// <summary>Whether a count went up. A jump, or a step back, is one from the round before: it only says where to go on from.</summary>
    static bool More(float count, ref int last)
    {
        int n = Mathf.RoundToInt(count), was = last;
        last = n;
        return was >= 0 && n > was && n - was < 5;
    }

    public override float[] HudData() => sent = after.Write(sent);
    public override Vector2 Unturned => pads[1].Look;

    public override void Mirrored(float[] data)
    {
        if (stream == null) return;
        stream.Add(data);
        if (view != null || !stream.Sample(now, 0f)) return;
        view = new MoonView(transform, Village.Of(now.Place));
        view.Update(now, 0f);
    }

    public override void DrawHud(float[] data) => view?.DrawHud(now);
}
