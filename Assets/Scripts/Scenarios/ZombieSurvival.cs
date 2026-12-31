using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person, at night in a foggy lot lit by street lamps. Zombies crawl out of
/// the ground and swarm both players. No friendly fire: bullets pass through players.
/// Last one standing wins. On time-out: most kills, then most health.
/// </summary>
public class ZombieSurvival : Scenario
{
    public override string Title => "Zombie Survival";
    public override Briefing Briefing => new Briefing
    {
        View = "Shooter",
        Goal = "Outlive your rival.",
        Rules = new[]
        {
            ("The horde", "It never ends, and keeps getting tougher."),
            ("Head shots", "They do triple damage."),
            ("Glowing barrels", "Shoot one to blow up the zombies near it."),
            ("Medkits", $"Some zombies drop one: +{Medkit.Amount:0} health. Be quick."),
            ("Reload", $"Every {FpsPlayer.Magazine} shots. You never run out."),
        },
        Controls = new[]
        {
            Briefing.Look, Briefing.Move,
            new Briefing.Binding("Shoot", "[Click]", "[RT]"),
            new Briefing.Binding("Reload", "[R]", "[X]"),
            Briefing.Jump,
        },
    };
    public override bool UsesMouse => true;
    public override bool Endless => true;
    const int MaxZombies = 160;

    // Difficulty climbs forever with survival time: faster spawns, bigger groups, faster and
    // harder-biting zombies, more brutes. By ~3 minutes zombies outrun you.
    float SpawnInterval => Mathf.Max(0.12f, 2.0f * Mathf.Exp(-Elapsed / 45f));
    int SpawnGroup => 1 + Mathf.FloorToInt(Elapsed / 35f);
    float SpeedScale => 1f + Elapsed / 90f;
    float BiteScale => 1f + Elapsed / 100f;
    float BruteChance => Elapsed < 20f ? 0f : Mathf.Min(0.5f, 0.1f + Elapsed / 400f);
    float RunnerChance => Elapsed < 35f ? 0f : Mathf.Min(0.35f, 0.12f + Elapsed / 600f);

    const float ArenaHalf = Street.Half;

    readonly FpsPlayer[] players = new FpsPlayer[2];
    readonly List<Zombie> zombies = new List<Zombie>();
    readonly List<Medkit> medkits = new List<Medkit>();
    float spawnTimer = 1f;

    public override void BuildWorld()
    {
        new Street(this);
        BuildPlayers();
    }

    // ---------------------------------------------------------------- the intro

    ZombieFilming.ZombieFilmView film;

    public override float IntroSeconds => ZombieFilming.ZombieFilmView.Seconds;
    public override bool IntroEndsInBlack => true;
    public override void DrawOpening() => film?.Draw(IntroAt);

    /// <summary>After GameManager has said how far the film is. On both machines: each films for itself.</summary>
    void LateUpdate()
    {
        if (IntroAt < 0f) ZombieFilming.ZombieFilmView.Prepare(); // the briefing is still up
        else if (IntroAt < IntroSeconds) (film ??= new ZombieFilming.ZombieFilmView()).Show(IntroAt);
        else if (film != null) { film.Close(); film = null; }
    }

    void OnDestroy() => film?.Close();

    /// <summary>Hurts every zombie nearby (credited to the shooter), sets off other barrels, spares players.</summary>
    public void Explode(Vector3 at, FpsPlayer shooter)
    {
        const float radius = 6f;
        ZombieFx.Explosion(transform, at, radius);
        Sfx.Play(Sound.Explode);
        foreach (var p in players) p.Shake(Mathf.Clamp01(1.1f - Vector3.Distance(p.transform.position, at) / 22f));

        foreach (var z in zombies.ToArray())
        {
            if (z == null || !z.Active) continue;
            var d = z.transform.position - at; d.y = 0;
            if (d.magnitude < radius) z.Hit(shooter, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 12, false, blast: true);
        }
        foreach (var other in GetComponentsInChildren<ToxicBarrel>())
            if ((other.transform.position - at).magnitude < radius) other.Ignite(shooter);
    }

    void BuildPlayers()
    {
        for (int p = 0; p < 2; p++)
        {
            var c = Make.PlayerColors[p];
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(p == 0 ? -3 : 3, 1, 0);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.4f;

            // Body, pivoting at the feet so it can fall over.
            var body = new GameObject("Body").AddComponent<SurvivorBody>();
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0, -1, 0);
            body.Build(c);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.gameObject.layer = Make.PrivateLayer(1 - p); // only the other player sees it

            var cam = Make.Cam(go.transform, "Eyes", Street.Fog);
            cam.transform.localPosition = new Vector3(0, 0.72f, 0);
            cam.gameObject.AddComponent<PlayerView>().Player = p;
            cam.fieldOfView = 72;
            cam.cullingMask &= ~(1 << Make.PrivateLayer(1 - p));
            cam.depthTextureMode |= DepthTextureMode.Depth; // for the soft edges of smoke and mist
            var post = cam.GetComponent<PostFx>();
            post.Set(0.9f, 0.84f, 0.5f, 1.04f, 0.3f);
            post.Grain = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.06f : 0.4f; // the same amount shows up far more in linear colour
            post.Fringe = 0.1f;
            post.Dark = new Color(0.92f, 1f, 1.08f); post.Light = new Color(1.05f, 1f, 0.94f); // cold shadows, warm lights
            Make.Spot(cam.transform, new Vector3(0.2f, -0.1f, 0.5f), new Color(0.9f, 0.95f, 1f), 60f, 66f, 1.25f); // flashlight; the long range keeps near things from washing out
            cam.nearClipPlane = 0.32f; // hides our own head and visor

            // Gun held in view.
            var gun = new GameObject("Gun").transform;
            gun.SetParent(cam.transform, false);
            gun.localPosition = new Vector3(0.25f, -0.23f, 0.72f);
            Model.Add(Shape.Rifle, gun, Vector3.zero, 0, c);
            Model.Add(Shape.Gloves, gun, Vector3.zero, 0, Make.Shade(c, 0.65f));
            var mag = Model.Add(Shape.Magazine, gun, new Vector3(0, -0.15f, 0.1f), 0, c);
            var muzzle = Model.Add(Shape.Burst, gun, new Vector3(0, 0.03f, 0.66f), 0, new Color(1f, 0.85f, 0.6f, 1f));
            muzzle.transform.localScale = Vector3.zero;
            var flash = Make.Lamp(gun, new Vector3(0, 0.03f, 0.6f), new Color(1f, 0.72f, 0.38f), 9f, 0f);

            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.gameObject.layer = Make.HeldLayer; // not washed out by our own flashlight

            players[p] = go.AddComponent<FpsPlayer>();
            players[p].Init(this, p, cam, body, gun, muzzle, mag.transform, flash);
        }
    }

    // ---------------------------------------------------------------- round logic

    protected override void Tick()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = SpawnInterval;
            for (int i = 0; i < SpawnGroup && zombies.Count < MaxZombies; i++) SpawnZombie();
        }

        zombies.RemoveAll(z => z == null);
        foreach (var z in zombies)
        {
            if (!z.Active) continue;
            bool biting = false;
            foreach (var p in players)
            {
                if (!p.Alive) continue;
                var d = p.transform.position - z.transform.position; d.y = 0;
                float reach = p.Raised ? 1.8f : 1.3f; // up to the middle of a car roof, or that would be a safe place
                if (d.sqrMagnitude < reach * reach) { p.Damage(30f * BiteScale * Time.deltaTime, z.transform.position); biting = true; }
            }
            z.Attacking = biting;
        }

        for (int i = medkits.Count - 1; i >= 0; i--)
        {
            var kit = medkits[i];
            if (kit == null) { medkits.RemoveAt(i); continue; }
            // Whoever is closest gets it.
            FpsPlayer taker = null;
            float near = 1.4f * 1.4f;
            foreach (var p in players)
            {
                var d = p.transform.position - kit.transform.position; d.y = 0;
                if (!p.Alive || p.Health >= 100f || d.sqrMagnitude > near) continue;
                near = d.sqrMagnitude;
                taker = p;
            }
            if (taker == null) continue;
            taker.Heal(Medkit.Amount);
            Destroy(kit.gameObject);
            medkits.RemoveAt(i);
        }

        bool a0 = players[0].Alive, a1 = players[1].Alive;
        if (!a0 && !a1) DeclareWinner(-1);
        else if (!a0) DeclareWinner(1);
        else if (!a1) DeclareWinner(0);
    }

    protected override int DecideOnTimeout()
    {
        if (players[0].Kills != players[1].Kills) return players[0].Kills > players[1].Kills ? 0 : 1;
        if (Mathf.Abs(players[0].Health - players[1].Health) > 1f) return players[0].Health > players[1].Health ? 0 : 1;
        return -1;
    }

    void SpawnZombie()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            float edge = ArenaHalf - 2.5f;
            var pos = Random.value < 0.5f
                ? new Vector3(Random.Range(-edge, edge), 1, Random.value < 0.5f ? -edge : edge)
                : new Vector3(Random.value < 0.5f ? -edge : edge, 1, Random.Range(-edge, edge));
            bool tooClose = false;
            foreach (var p in players) if ((p.transform.position - pos).sqrMagnitude < 64f) tooClose = true;
            if (tooClose) continue;

            var go = new GameObject("Zombie");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.AddComponent<CharacterController>();
            var kind = Random.value < BruteChance ? Zombie.Kind.Brute : Random.value < RunnerChance ? Zombie.Kind.Runner : Zombie.Kind.Walker;
            var z = go.AddComponent<Zombie>();
            z.Init(this, kind, (kind == Zombie.Kind.Brute ? 1.9f : kind == Zombie.Kind.Runner ? 4.6f : Random.Range(2.2f, 3.6f)) * SpeedScale);
            zombies.Add(z);
            ZombieFx.Unearth(transform, pos, kind == Zombie.Kind.Brute ? 1.25f : 0.85f);
            Sfx.Play(Sound.Spawn, 0.3f);
            return;
        }
    }

    /// <summary>Called when a zombie dies: sometimes it leaves a medkit.</summary>
    public void DropLoot(Vector3 at, bool brute)
    {
        if (medkits.Count >= 4 || Random.value > (brute ? 0.3f : 0.05f)) return;
        var go = new GameObject("Medkit");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(at.x, 0.55f, at.z);
        medkits.Add(go.AddComponent<Medkit>());
    }

    public FpsPlayer NearestLivingPlayer(Vector3 from)
    {
        FpsPlayer best = null; float bestD = float.MaxValue;
        foreach (var p in players)
        {
            if (!p.Alive) continue;
            float d = (p.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    /// <summary>Keyboard turning is coarse, so bend shots toward a target within a few degrees.</summary>
    public Vector3 AimAssist(FpsPlayer shooter, Vector3 origin, Vector3 forward)
    {
        var best = forward;
        float bestAngle = 1.5f; // gentle: helps gamepads and look keys, barely noticeable with a mouse
        foreach (var z in zombies) if (z != null && z.Active) Consider(origin, forward, z.transform.position + Vector3.up * 0.25f, ref best, ref bestAngle);
        return best;
    }

    static void Consider(Vector3 origin, Vector3 forward, Vector3 target, ref Vector3 best, ref float bestAngle)
    {
        var d = target - origin;
        float dist = d.magnitude;
        if (dist < 0.5f || dist > 50f) return;
        float a = Vector3.Angle(forward, d);
        if (a < bestAngle) { bestAngle = a; best = d / dist; }
    }

    // ---------------------------------------------------------------- Bot

    Transform botTarget;
    float botRethink, botAimError;

    float botStrafe, botStrafeTimer;

    public override FpsInput BotFps(int p)
    {
        var me = players[p];
        var input = new FpsInput();
        if (!me.Alive) return input;

        botRethink -= Time.deltaTime;
        if (botRethink <= 0f || botTarget == null)
        {
            botRethink = Bot.BySkill(0.8f, 0.15f);
            botAimError = Random.Range(-1f, 1f) * Bot.BySkill(8f, 0.8f);
            var zombie = NearestZombie(me.transform.position, out float zd); // no PvP: zombies only
            botTarget = zombie != null ? zombie.transform : null;
        }
        if (botTarget == null) return input;

        // Turn toward the target at a limited speed (like a human with a mouse), then fire when on target.
        var to = botTarget.position + Vector3.up * 0.3f - me.EyePosition;
        var flat = new Vector3(to.x, 0, to.z);
        float yawErr = Vector3.SignedAngle(me.transform.forward, flat, Vector3.up) + botAimError;
        float pitchErr = Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg - me.Pitch;
        float turn = Bot.BySkill(140f, 420f) * Time.deltaTime;
        input.Look = new Vector2(Mathf.Clamp(yawErr, -turn, turn), Mathf.Clamp(pitchErr, -turn, turn));
        float tolerance = Bot.BySkill(9f, 2.5f);
        input.Fire = Mathf.Abs(yawErr) < tolerance && Mathf.Abs(pitchErr) < tolerance * 1.5f && flat.magnitude < 35f
                     && Bot.Chance(Bot.BySkill(0.35f, 1f));

        // Back off from nearby zombies, close in on distant ones, strafe now and then.
        NearestZombie(me.transform.position, out float closest);
        var kit = me.Health < 70f ? NearestMedkit(me.transform.position) : null;
        if (closest < 5f) input.Move.y = -1f;
        else if (flat.magnitude > 18f) input.Move.y = 1f;
        botStrafeTimer -= Time.deltaTime;
        if (botStrafeTimer <= 0f)
        {
            botStrafeTimer = Random.Range(0.6f, 1.6f);
            botStrafe = Random.value < Bot.BySkill(0.2f, 0.7f) ? (Random.value < 0.5f ? -1f : 1f) : 0f;
        }
        input.Move.x = botStrafe;

        // Fetch a medkit when hurt, and don't back into walls: both are world directions.
        var here = me.transform.position;
        var steer = Vector3.zero;
        if (kit != null) steer = (kit.transform.position - here).normalized * Bot.BySkill(0.8f, 1.8f);
        if (Mathf.Abs(here.x) > 20f) steer.x -= Mathf.Sign(here.x) * 1.5f;
        if (Mathf.Abs(here.z) > 20f) steer.z -= Mathf.Sign(here.z) * 1.5f;
        steer = me.transform.InverseTransformDirection(steer);
        input.Move += new Vector2(steer.x, steer.z);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        input.Jump = closest < 2.5f && Bot.Chance(Bot.BySkill(0f, 0.05f));
        return input;
    }

    Medkit NearestMedkit(Vector3 from)
    {
        Medkit best = null; float bestD = 15f;
        foreach (var k in medkits)
        {
            if (k == null) continue;
            float d = Vector3.Distance(k.transform.position, from);
            if (d < bestD) { bestD = d; best = k; }
        }
        return best;
    }

    Zombie NearestZombie(Vector3 from, out float distance)
    {
        Zombie best = null; distance = float.MaxValue;
        foreach (var z in zombies)
        {
            if (z == null || !z.Active) continue;
            float d = Vector3.Distance(z.transform.position, from);
            if (d < distance) { distance = d; best = z; }
        }
        return best;
    }

    // ---------------------------------------------------------------- HUD
    // Per player: health, kills, hurt flash, muzzle flash, hit marker, ammo, reload 0..1 (-1 = no),
    // hit marker kind (0 body, 1 head, 2 kill), direction of the last bite (degrees, 0 = ahead), its strength, heal flash.
    const int HudStride = 11;

    public override float[] HudData()
    {
        var d = new float[HudStride * 2];
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            d[i * HudStride + 0] = p.Health;
            d[i * HudStride + 1] = p.Kills;
            d[i * HudStride + 2] = p.HurtFlash;
            d[i * HudStride + 3] = p.MuzzleFlash;
            d[i * HudStride + 4] = p.HitMark;
            d[i * HudStride + 5] = p.Ammo;
            d[i * HudStride + 6] = p.ReloadProgress;
            d[i * HudStride + 7] = p.HitKind;
            d[i * HudStride + 8] = p.BiteAngle;
            d[i * HudStride + 9] = p.BiteMark;
            d[i * HudStride + 10] = p.HealFlash;
        }
        return d;
    }

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudStride * 2) return;
        float h = UI.H;

        for (int i = 0; i < 2; i++)
        {
            var view = GameManager.ViewportFor(i);
            if (!view.HasValue) continue; // the bot's / remote player's view isn't on this screen
            float health = d[i * HudStride], kills = d[i * HudStride + 1], hurt = d[i * HudStride + 2], muzzle = d[i * HudStride + 3], hit = d[i * HudStride + 4];
            float ammo = d[i * HudStride + 5], reload = d[i * HudStride + 6], hitKind = d[i * HudStride + 7];
            float biteAngle = d[i * HudStride + 8], bite = d[i * HudStride + 9], heal = d[i * HudStride + 10];
            var half = new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, h);
            float hw = half.width;
            var c = Make.PlayerColors[i];
            var danger = UI.Danger;

            UI.Text(new Rect(half.x + 30, 22, 400, 44), Make.PlayerName(i).ToUpper(), 28, c, TextAnchor.MiddleLeft, true, 2);
            if (health <= 0f)
            {
                UI.Fill(half, new Color(0.15f, 0f, 0f, 0.65f));
                UI.Text(new Rect(half.x, h / 2 - 70, hw, 100), "ELIMINATED", 70, danger, TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(half.x, h / 2 + 20, hw, 50), $"{(int)kills} kills", 30, UI.Muted, TextAnchor.MiddleCenter, false, 2);
                continue;
            }
            // Blood on the lens: with every bite, and staying there once badly hurt.
            float blood = Mathf.Max(Mathf.Clamp01(hurt), Mathf.Clamp01((60f - health) / 60f) * 0.8f);
            if (hurt > 0f) UI.Vignette(half, new Color(0.45f, 0f, 0f, Mathf.Clamp01(hurt) * 0.75f));
            if (blood > 0f) UI.Spatter(half, new Color(0.34f, 0.01f, 0.01f, blood * 0.85f));
            if (health < 30f) UI.Vignette(half, new Color(0.6f, 0f, 0f, 0.3f + 0.25f * UI.Pulse(6)));

            if (heal > 0f) UI.Vignette(half, new Color(0.3f, 1f, 0.45f, Mathf.Clamp01(heal) * 0.6f));

            // Crosshair: four ticks that kick out when firing, plus a hit marker (gold = head, red = kill).
            var ctr = new Vector2(half.center.x, h / 2);
            float gap = 9f + (muzzle > 0f ? 9f : 0f), len = 14f;
            var xc = new Color(1, 1, 1, 0.9f);
            UI.Fill(new Rect(ctr.x - gap - len, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x + gap, ctr.y - 1.5f, len, 3), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y - gap - len, 3, len), xc);
            UI.Fill(new Rect(ctr.x - 1.5f, ctr.y + gap, 3, len), xc);
            UI.Circle(ctr, 2.5f, xc);
            UI.HitMarker(ctr, hit, hitKind);
            UI.HurtArc(ctr, biteAngle, bite); // the side the last bite came from

            if (reload >= 0f)
            {
                UI.Bar(new Rect(ctr.x - 70, ctr.y + 46, 140, 14), reload, Color.white);
                UI.Text(new Rect(ctr.x - 100, ctr.y + 62, 200, 30), "RELOADING", 18, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }

            var hp = new Rect(half.x + 30, h - 120, 400, 90);
            UI.Panel(hp, UI.Dark);
            UI.Text(new Rect(hp.x + 22, hp.y + 8, 200, 30), "HEALTH", 18, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(hp.xMax - 130, hp.y + 4, 110, 40), Mathf.CeilToInt(health).ToString(), 30, health < 30f ? danger : Color.white, TextAnchor.MiddleRight, true, 0);
            UI.Bar(new Rect(hp.x + 20, hp.y + 46, hp.width - 40, 28), health / 100f, health < 30f ? danger : c);

            var ap = new Rect(half.xMax - 390, h - 120, 180, 90);
            bool lowAmmo = ammo <= 8f && reload < 0f;
            UI.Panel(ap, UI.Dark);
            UI.Text(new Rect(ap.x, ap.y + 6, ap.width, 26), "AMMO", 18, UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(ap.x, ap.y + 30, ap.width, 56), $"{(int)ammo}<size=24> / {FpsPlayer.Magazine}</size>", 44, lowAmmo ? Color.Lerp(danger, Color.white, UI.Pulse(10) * 0.5f) : Color.white, TextAnchor.MiddleCenter, true, 0);

            var kp = new Rect(half.xMax - 200, h - 120, 170, 90);
            UI.Panel(kp, UI.Dark);
            UI.Text(new Rect(kp.x, kp.y + 6, kp.width, 26), "KILLS", 18, UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(kp.x, kp.y + 30, kp.width, 56), ((int)kills).ToString(), 44, c, TextAnchor.MiddleCenter, true, 0);
        }
    }
}

/// <summary>
/// Standard first-person controller: yaw on the body, pitch on the camera, strafing movement with
/// acceleration, jumping with a little coyote time, automatic fire. Input comes from Controls.Fps
/// (mouse/keyboard, gamepad, bot, or the online joiner).
/// </summary>
public class FpsPlayer : MonoBehaviour
{
    const float WalkSpeed = 6.5f, GroundAccel = 70f, AirAccel = 18f, Gravity = 22f, JumpSpeed = 7.5f, FireInterval = 0.11f, MaxPitch = 85f, ReloadTime = 1.25f;
    public const int Magazine = 30;

    public int Index { get; private set; }
    public float Health { get; private set; } = 100f;
    public int Kills { get; set; }
    public bool Alive => Health > 0f;
    public float HurtFlash { get; private set; }
    public float MuzzleFlash { get; private set; }
    public float HitMark { get; private set; }
    /// <summary>What the hit marker shows: 0 body, 1 head, 2 kill.</summary>
    public int HitKind { get; private set; }
    public int Ammo { get; private set; } = Magazine;
    /// <summary>0..1 while reloading, otherwise -1.</summary>
    public float ReloadProgress => reloadLeft > 0f ? 1f - reloadLeft / ReloadTime : -1f;
    /// <summary>Where the last bite came from: degrees clockwise from straight ahead.</summary>
    public float BiteAngle { get; private set; }
    public float BiteMark { get; private set; }
    public float HealFlash { get; private set; }
    /// <summary>Degrees, positive = looking up.</summary>
    public float Pitch { get; private set; }
    public Vector3 EyePosition => cam.transform.position;
    /// <summary>Standing on something: a car, a crate, a barrier.</summary>
    public bool Raised => wasGrounded && transform.localPosition.y > 1.5f;

    ZombieSurvival scenario;
    Camera cam;
    CharacterController cc;
    SurvivorBody body;
    Transform gun, magazine;
    Model muzzle;
    Light flash;
    Vector3 gunRest, magRest, planar;
    float cooldown, vy, coyote, bobPhase, recoil, kick, deathT, hurtSoundTimer, landTimer, reloadLeft, landDip;
    bool wasGrounded = true;

    public void Init(ZombieSurvival s, int index, Camera camera, SurvivorBody bodyRig, Transform gunT, Model muzzleFlash, Transform magT, Light flashLight)
    {
        scenario = s; Index = index; cam = camera; body = bodyRig; gun = gunT; muzzle = muzzleFlash; magazine = magT; flash = flashLight;
        cc = GetComponent<CharacterController>();
        gunRest = gun.localPosition;
        magRest = magazine.localPosition;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        HurtFlash = Mathf.Max(0, HurtFlash - dt * 2f);
        MuzzleFlash -= dt;
        HitMark -= dt;
        BiteMark = Mathf.Max(0f, BiteMark - dt * 1.5f);
        HealFlash = Mathf.Max(0f, HealFlash - dt * 1.6f);
        landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));
        hurtSoundTimer -= dt;
        recoil = Mathf.Lerp(recoil, 0f, 1f - Mathf.Exp(-14f * dt));
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-10f * dt));
        muzzle.transform.localScale = Vector3.one * (MuzzleFlash > 0f ? Random.Range(0.24f, 0.36f) : 0f);
        flash.intensity = MuzzleFlash > 0f ? 2.2f : 0f;

        if (!Alive)
        {
            // Fall over; the camera drops to the ground and rolls.
            deathT = Mathf.Min(1f, deathT + dt * 2.5f);
            float e = 1f - (1f - deathT) * (1f - deathT);
            body.transform.localRotation = Quaternion.Euler(-90f * e, 0, 0);
            body.transform.localPosition = new Vector3(0, -1f + 0.16f * e, 0);
            cam.transform.localPosition = Vector3.Lerp(new Vector3(0, 0.72f, 0), new Vector3(0, -0.7f, 0), e);
            cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-Pitch, -10f, e), 0, 25f * e);
            gun.localScale = Vector3.zero;
            return;
        }

        var input = scenario.IsPlaying ? Controls.Fps(Index) : default(FpsInput);

        // Look.
        transform.Rotate(0f, input.Look.x, 0f);
        Pitch = Mathf.Clamp(Pitch + input.Look.y, -MaxPitch, MaxPitch);

        // Move: accelerate toward the wished velocity, slower control in the air.
        bool grounded = cc.isGrounded;
        var wish = transform.right * input.Move.x + transform.forward * input.Move.y;
        planar = Vector3.MoveTowards(planar, Vector3.ClampMagnitude(wish, 1f) * WalkSpeed, (grounded ? GroundAccel : AirAccel) * dt);
        coyote = grounded ? 0.12f : coyote - dt;
        if (input.Jump && coyote > 0f)
        {
            vy = JumpSpeed;
            coyote = 0f;
            Sfx.Play(Sound.Jump, 0.35f, 0.7f);
        }
        else if (grounded && vy < 0f) vy = -2f; // stick to the ground
        else vy -= Gravity * dt;
        cc.Move((planar + Vector3.up * vy) * dt);
        if (cc.isGrounded && !wasGrounded && landTimer <= 0f) { Sfx.Play(Sound.Land, 0.4f); landTimer = 0.3f; landDip = 0.12f; }
        wasGrounded = cc.isGrounded;
        landTimer -= dt;
        if ((cc.collisionFlags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

        // Fire.
        cooldown -= dt;
        if (reloadLeft > 0f)
        {
            reloadLeft -= dt;
            if (reloadLeft <= 0f) Ammo = Magazine;
        }
        else if (Ammo == 0 || (input.Reload && Ammo < Magazine))
        {
            reloadLeft = ReloadTime;
            Sfx.Play(Sound.Reload, 0.8f);
        }
        else if (input.Fire && cooldown <= 0f) { cooldown = FireInterval; Shoot(); }

        // Camera: pitch + recoil kick + head bob. Gun: sway + recoil.
        float speed01 = grounded ? Mathf.Clamp01(planar.magnitude / WalkSpeed) : 0f;
        bobPhase += dt * 11f * speed01;
        float bob = Mathf.Sin(bobPhase) * 0.045f * speed01;
        cam.transform.localPosition = new Vector3(0, 0.72f + bob - landDip, 0);
        cam.transform.localRotation = Quaternion.Euler(-(Pitch + kick), 0, -input.Move.x * 0.8f); // lean a touch into strafes
        // Reloading: dip and roll the gun while the magazine drops out and a new one slides in.
        float reloadT = Mathf.Max(0f, ReloadProgress), tuck = Mathf.Sin(reloadT * Mathf.PI);
        gun.localPosition = gunRest + new Vector3(Mathf.Cos(bobPhase * 0.5f) * 0.015f * speed01 - input.Look.x * 0.0015f, bob * 0.4f - input.Look.y * 0.0015f - tuck * 0.07f - landDip * 0.3f, -recoil * 0.09f);
        gun.localRotation = Quaternion.Euler(-recoil * 6f + tuck * 14f, 0, -tuck * 24f);
        magazine.localPosition = magRest + Vector3.down * 0.5f * Mathf.Clamp01(1f - Mathf.Abs(reloadT - 0.4f) * 3.2f);
        body.Walk(transform.InverseTransformDirection(planar), grounded, Pitch);
    }

    void Shoot()
    {
        Ammo--;
        MuzzleFlash = 0.05f;
        muzzle.Seed = Random.value;
        recoil = 1f;
        kick = Mathf.Min(kick + 0.8f, 3f); // visual kick that settles back
        Sfx.Play(Sound.Shoot, 0.55f);

        var origin = cam.transform.position;
        var forward = cam.transform.forward;
        // A little spread while moving or airborne.
        float spread = (planar.magnitude / WalkSpeed) * 1.2f + (cc.isGrounded ? 0f : 2f);
        forward = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0) * forward;
        var dir = scenario.AimAssist(this, origin, forward);
        var end = origin + dir * 60f;
        // No friendly fire: take the first hit that isn't a player.
        var hits = Physics.RaycastAll(origin, dir, 60f);
        int first = -1;
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.GetComponentInParent<FpsPlayer>() == null && (first < 0 || hits[i].distance < hits[first].distance)) first = i;
        if (first >= 0)
        {
            var hit = hits[first];
            end = hit.point;
            var z = hit.collider.GetComponent<Zombie>();
            var barrel = hit.collider.GetComponent<ToxicBarrel>();
            if (z != null && !z.Dead)
            {
                bool head = z.IsHead(hit.point);
                z.Hit(this, dir, head ? 3 : 1, head, hit.point);
                HitMark = z.Dead ? 0.25f : 0.15f;
                HitKind = z.Dead ? 2 : head ? 1 : 0;
            }
            else
            {
                ZombieFx.Impact(scenario.transform, hit.point, hit.normal, hit.collider.name);
                if (barrel != null) barrel.Shot(this);
            }
        }
        ZombieFx.Casing(scenario.transform, gun.TransformPoint(new Vector3(0.05f, 0.03f, 0.04f)), cam.transform.right); // flicks out to the right
        var tip = muzzle.transform.position;
        if (Ammo % 3 == 0) ZombieFx.GunSmoke(scenario.transform, tip, dir);
        Fx.Tracer(scenario.transform, tip, end, new Color(1f, 0.85f, 0.55f, 0.85f), 0.022f, 0.06f);
    }

    public void Shake(float amount) => Fx.Shake(cam, amount);

    public void Heal(float amount)
    {
        Health = Mathf.Min(100f, Health + amount);
        HealFlash = 1f;
        Sfx.Play(Sound.Heal, 0.8f);
        ZombieFx.Heal(scenario.transform, transform.position);
    }

    public void Damage(float amount, Vector3 from)
    {
        if (!Alive) return;
        Health = Mathf.Max(0f, Health - amount);
        HurtFlash = Mathf.Min(1f, HurtFlash + amount / 15f);
        var to = from - transform.position; to.y = 0f;
        if (to.sqrMagnitude > 0.01f) BiteAngle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        BiteMark = 1f;
        Fx.Shake(cam, Mathf.Clamp(amount / 30f, 0.03f, 0.3f));
        if (hurtSoundTimer <= 0f) { hurtSoundTimer = 0.35f; Sfx.Play(Sound.Hurt, 0.7f); }
        if (!Alive)
        {
            Sfx.Play(Sound.PlayerDie);
            ZombieFx.Bleed(scenario.transform, transform.position + Vector3.up * 0.3f, Vector3.up, 4f);
            ZombieFx.Stain(scenario.transform, transform.position - transform.forward * 0.9f, ZombieFx.Blood, 1.1f, 60f, 3f);
        }
    }
}

/// <summary>On a glowing barrel's drum: a few bullets, or a nearby blast, set it off.</summary>
public class ToxicBarrel : MonoBehaviour
{
    public ZombieSurvival Owner;
    int health = 3;
    float fuse = -1f;
    FpsPlayer shooter;

    public void Shot(FpsPlayer by)
    {
        if (--health <= 0) Ignite(by, 0f);
    }

    /// <summary>Chain reactions go off a moment later, so you can see them spread.</summary>
    public void Ignite(FpsPlayer by, float delay = 0.18f)
    {
        if (fuse >= 0f) return;
        fuse = delay;
        shooter = by;
    }

    void Update()
    {
        if (fuse < 0f) return;
        fuse -= Time.deltaTime;
        if (fuse > 0f) return;
        fuse = 1000f; // only once
        var barrel = transform.parent.gameObject;
        barrel.SetActive(false);
        Owner.Explode(transform.position, shooter);
        Destroy(barrel);
    }
}

/// <summary>Heals the player who walks over it. Disappears after a while.</summary>
public class Medkit : MonoBehaviour
{
    public const float Amount = 30f;
    const float Lifetime = 18f;
    Transform box;
    float age;

    void Awake()
    {
        box = Model.Add(Shape.Medkit, transform, Vector3.zero).transform;
        var green = new Color(0.35f, 1f, 0.5f);
        Model.Add(Shape.Halo, transform, Vector3.zero, 0, UI.Alpha(green, 0.3f)).transform.localScale = Vector3.one * 1.9f;
        Model.Add(Shape.Halo, transform, new Vector3(0, 1.1f, 0), 0, UI.Alpha(green, 0.4f)).transform.localScale = new Vector3(0.4f, 4.4f, 1f); // a pillar of light, to find it by
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > Lifetime) { Destroy(gameObject); return; }
        box.localPosition = Vector3.up * Mathf.Sin(age * 3f) * 0.08f;
        box.localRotation = Quaternion.Euler(0, age * 90f, 0);
        box.localScale = Vector3.one * (age > Lifetime - 4f && Mathf.Repeat(age * 4f, 1f) < 0.4f ? 0.6f : 1f); // blink before vanishing
    }
}
