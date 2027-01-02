using Cosplay;
using Cosplay.Sim;
using UnityEngine;

/// <summary>
/// Say Cheese: from the balcony of a packed convention centre, both players look for the same five cosplayers and photograph them with
/// their phone. First to three wins. The rules are in SayCheese/Sim (numbers in Rules.cs), how it looks in SayCheese/CosplayView.cs and its
/// shaders, and the hall comes from Art/SayCheese. This fits it into the arena.
///
/// Online each machine draws its own hall, filled from the same seed. The host says who has photographed whom; the joiner says whom it
/// has in its picture when it takes one.
/// </summary>
public class SayCheese : Scenario
{
    public override string Title => "Say Cheese";
    public override Briefing Briefing => new Briefing
    {
        View = "Hidden Object Game",
        Goal = "Be the first to photograph " + Rules.ToWin + " of the " + Rules.List + " cosplayers on the list.",
        TimeUp = "Whoever has the most wins. Level: the next photo does",
        Rules = new[]
        {
            ("One list", "You both look for the same people. The first photo of somebody counts."),
            ("Two in one", "Everybody on the list wears two costumes at once. Half of it isn't enough."),
            ("Zoom in", "They have to be big enough in the picture."),
            ("Wrong person", "You can't take a photo for a moment."),
            ("Stuck?", "After a while the loudspeakers say where somebody was seen."),
        },
        Controls = new[]
        {
            new Briefing.Binding("Aim the phone", "[Mouse]", "[Right stick]"),
            new Briefing.Binding("Zoom", "[Wheel] or [W] [S]", "[Left stick]"),
            new Briefing.Binding("Take a photo", "[Click] or [F]", "[RT]"),
        },
    };
    public override float TimeLimit => Rules.Seconds;
    public override bool BuiltByJoiner => true;
    public override bool UsesMouse => true;
    /// <summary>There's nothing left to count once only the next photo matters.</summary>
    public override bool ShowsClock => shoot == null || !shoot.Sudden;

    /// <summary>How long everybody gets to see the last photo.</summary>
    const float After = 1.6f;
    const int Joined = 1; // the joiner's player
    const int Header = 4;

    static int rounds;

    Shoot shoot;
    CosplayView view;
    CosplayHud hud;
    CosplayAudio sound;
    Brain brain;
    readonly Gaze[] gaze = { new Gaze(), new Gaze() };
    readonly bool[] own = new bool[2];
    readonly int[] owners = new int[Rules.List];
    bool open, joiner, met, held;
    int id, photos, taken = -1, heard = -1, middle = -1;
    float done, scale = 1f, wait, zoomed;
    readonly float[] mine = new float[3 + Gaze.Size];
    float[] packet, last;

    // ---------------------------------------------------------------- flow

    public override void BuildWorld()
    {
        id = ++rounds;
        joiner = NetSession.Mode == NetSession.Role.Client;
        view = new CosplayView(transform);
        hud = new CosplayHud();
        sound = new CosplayAudio(gameObject);
        if (Bot.Active) brain = new Brain(Bot.Skill, Random.Range(1, 1000000));
        Begin(new Shoot(CosplayLook.Venue, joiner ? 1 : Random.Range(1, 1000000)));
    }

    void Begin(Shoot s)
    {
        shoot = s;
        view.Reset(s);
        hud.Reset();
        for (int i = 0; i < owners.Length; i++) owners[i] = s.Owner[i];
        for (int p = 0; p < 2; p++)
        {
            gaze[p].Reset(0f);
            own[p] = !NetSession.Watching && p == (joiner ? Joined : 0);
        }
        wait = done = 0f;
        held = true; // a click from before doesn't count
        middle = -1;
    }

    void OnDestroy() => view?.Destroy();

    public override void StartRound() { base.StartRound(); open = true; }

    /// <summary>The game keeps its own time, and goes on for a moment after the last photo.</summary>
    protected override void Tick() => TimeLeft = Mathf.Max(0.01f, shoot.TimeLeft);

    protected override void Update()
    {
        if (view == null) return;
        base.Update();
        float dt = Mathf.Min(0.1f, Time.deltaTime) * (joiner ? scale : 1f);

        for (int p = 0; p < 2; p++)
        {
            if (!open) { if (!joiner || own[p]) gaze[p].Yaw = 14f * Mathf.Sin(Time.time * 0.12f); continue; } // it looks round by itself until they may
            if (own[p]) { if (dt > 0f) Act(p, dt); }
            else if (last != null) gaze[p].Follow(last, Header + Shoot.Size + p * Gaze.Size, 1f - Mathf.Exp(-dt * 12f));
        }

        if (open)
        {
            shoot.Step(dt);
            wait = Mathf.Max(0f, wait - dt);
            if (brain != null)
            {
                int who = brain.Think(shoot, dt);
                if (who >= 0) shoot.Try(1, who);
            }
        }
        Notice();
        var seen = gaze[GameManager.LocalPlayer];
        view.Tick(seen, open, dt);
        hud.Tick(shoot, seen, open, dt);
        sound.Tick(shoot, open, dt);

        if (shoot.Over) done += dt;
        if (!joiner && IsPlaying && done > After) DeclareWinner(shoot.Winner);
    }

    /// <summary>The player at this machine.</summary>
    void Act(int p, float dt)
    {
        var f = Controls.LocalPhone();
        var g = gaze[p];
        g.Read(f.Look, f.Zoom, f.OnStick, dt);
        if (Mathf.Abs(Mathf.Log(g.Zoom / Mathf.Max(1f, zoomed))) > 0.1f) { zoomed = g.Zoom; sound.Zoomed(g.Zoom); }

        int who = g.At(shoot, out float big);
        bool now = who >= 0 && big >= Rules.Big;
        if (now && who != middle && !shoot.Over && wait <= 0f) sound.Focused();
        middle = now ? who : -1;

        bool press = f.Shoot && !held;
        held = f.Shoot;
        if (!press || shoot.Over || wait > 0f || shoot.Wait[p] > 0f) return;

        int entry = who >= 0 ? shoot.Entry(who) : -1;
        var photo = who < 0 ? Photo.Nobody : !now ? Photo.Small : entry < 0 ? Photo.Wrong : shoot.Owner[entry] >= 0 ? Photo.Nobody : Photo.Found;
        wait = photo == Photo.Wrong ? Rules.Wait : Rules.Shutter;
        if (photo == Photo.Wrong || photo == Photo.Found)
        {
            if (joiner) { photos++; taken = who; } // the host decides
            else shoot.Try(p, who);
        }
        int look = who >= 0 ? shoot.People[who].Look : shoot.Venue.Costumes;
        hud.Snapped(photo, look < shoot.Venue.Costumes ? shoot.Venue.Name(look) : "");
        view.Freeze(photo == Photo.Found ? 1.1f : photo == Photo.Wrong ? 0.8f : 0.3f);
        sound.Snapped(photo);
    }

    /// <summary>Whoever was photographed, here or on the other machine, is ticked off.</summary>
    void Notice()
    {
        for (int i = 0; i < owners.Length; i++)
        {
            if (owners[i] == shoot.Owner[i]) continue;
            owners[i] = shoot.Owner[i];
            if (owners[i] < 0) continue;
            view.Found(i);
            hud.Found(i);
            sound.Found(owners[i] == GameManager.LocalPlayer, shoot.Count(owners[i]));
        }
    }

    // ---------------------------------------------------------------- online

    public override float[] JoinerData()
    {
        if (!joiner || !own[Joined]) return null;
        mine[0] = id; mine[1] = photos; mine[2] = taken;
        gaze[Joined].Save(mine, 3);
        return mine;
    }

    public override void JoinerSent(float[] d)
    {
        if (joiner || shoot == null || brain != null || d == null || d.Length != mine.Length || (int)d[0] != id) return;
        gaze[Joined].Follow(d, 3, 1f);
        int n = (int)d[1], who = (int)d[2];
        if (heard >= 0 && n > heard && open) shoot.Try(Joined, who);
        heard = n;
    }

    public override float[] HudData()
    {
        if (NetSession.Mode != NetSession.Role.Host || shoot == null) return null;
        if (packet == null) packet = new float[Header + Shoot.Size + 2 * Gaze.Size];
        packet[0] = id; packet[1] = open ? 1f : 0f; packet[2] = Time.timeScale; packet[3] = done;
        shoot.Save(packet, Header);
        for (int p = 0; p < 2; p++) gaze[p].Save(packet, Header + Shoot.Size + p * Gaze.Size);
        return packet;
    }

    public override void Mirrored(float[] d)
    {
        if (d == null || d.Length < Header + Shoot.Size + 2 * Gaze.Size || view == null) return;
        joiner = true;
        bool fresh = !met || id != (int)d[0];
        met = true;
        if (Shoot.SeedOf(d, Header) != shoot.Seed || fresh)
        {
            Begin(new Shoot(CosplayLook.Venue, Shoot.SeedOf(d, Header)));
            id = (int)d[0];
            photos = 0; taken = -1;
            shoot.Load(d, Header);
            for (int i = 0; i < owners.Length; i++) owners[i] = shoot.Owner[i]; // whatever is old news to a spectator who has only just come
        }
        else shoot.Load(d, Header);
        open = d[1] != 0f;
        scale = Mathf.Clamp(d[2], 0f, 4f);
        if (last == null || last.Length != d.Length) last = new float[d.Length];
        System.Array.Copy(d, last, d.Length);
    }

    // ---------------------------------------------------------------- on screen

    /// <summary>Who is in the middle of a phone's picture and big enough, or -1.</summary>
    int Framed(Gaze g) { int who = g.At(shoot, out float big); return open && big >= Rules.Big ? who : -1; }

    public override void DrawHud(float[] data)
    {
        if (view == null || Event.current.type != EventType.Repaint) return;
        int me = GameManager.LocalPlayer;
        hud.Draw(shoot, gaze[me], view.Picture, me, open, Framed(gaze[me]), Mathf.Clamp01(Mathf.Max(wait, shoot.Wait[me]) / Rules.Wait));
    }
}
