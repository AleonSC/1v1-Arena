using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person, split-screen. Zombies swarm both players; you can shoot zombies and each other.
/// Last one standing wins. On time-out: most kills, then most health.
/// </summary>
public class ZombieSurvival : Scenario
{
    public override string Title => "Zombie Survival";
    public override string Instructions => "First person, split screen. Survive the horde — or make sure your rival doesn't. Bullets hit zombies AND players. Last one standing wins; at time-out, most kills wins.";
    public override string ControlsHint => "P1: W/S move, A/D turn, Space shoot      P2: Up/Down move, Left/Right turn, Enter shoot";
    public override float TimeLimit => 75f;

    const float ArenaHalf = 25f;
    readonly FpsPlayer[] players = new FpsPlayer[2];
    readonly List<Zombie> zombies = new List<Zombie>();
    float spawnTimer = 1f;

    public override void BuildWorld()
    {
        Make.Sun(transform);
        RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.4f);

        Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.5f, 0), new Vector3(ArenaHalf * 2, 1, ArenaHalf * 2), new Color(0.25f, 0.3f, 0.22f), "Ground");
        var wallColor = new Color(0.35f, 0.32f, 0.3f);
        for (int i = 0; i < 4; i++)
        {
            bool x = i < 2;
            float s = i % 2 == 0 ? 1 : -1;
            var pos = x ? new Vector3(s * ArenaHalf, 1.5f, 0) : new Vector3(0, 1.5f, s * ArenaHalf);
            var scale = x ? new Vector3(1, 3, ArenaHalf * 2) : new Vector3(ArenaHalf * 2, 3, 1);
            Make.Prim(PrimitiveType.Cube, transform, pos, scale, wallColor, "Wall");
        }
        for (int i = 0; i < 14; i++)
        {
            var pos = new Vector3(Random.Range(-20f, 20f), 0.75f, Random.Range(-20f, 20f));
            if (Mathf.Abs(pos.x) < 8 && Mathf.Abs(pos.z) < 4) continue; // keep spawn clear
            Make.Prim(PrimitiveType.Cube, transform, pos, new Vector3(1.5f, 1.5f, 1.5f), new Color(0.55f, 0.4f, 0.25f), "Crate");
        }

        for (int p = 0; p < 2; p++)
        {
            var go = new GameObject(Make.PlayerName(p));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(p == 0 ? -4 : 4, 1, 0);

            var body = Make.Prim(PrimitiveType.Capsule, go.transform, Vector3.zero, Vector3.one, Make.PlayerColors[p], "Body");
            Make.StripCollider(body);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.4f;

            var cam = Make.Cam(go.transform, "Eyes", new Color(0.45f, 0.5f, 0.55f));
            cam.transform.localPosition = new Vector3(0, 0.7f, 0);
            cam.rect = new Rect(p * 0.5f, 0, 0.5f, 1);
            cam.fieldOfView = 70;

            players[p] = go.AddComponent<FpsPlayer>();
            players[p].Init(this, p, cam);
        }
    }

    protected override void Tick()
    {
        // Spawning gets faster over time.
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = Mathf.Lerp(2.0f, 0.45f, Progress);
            SpawnZombie();
        }

        // Contact damage.
        zombies.RemoveAll(z => z == null);
        foreach (var z in zombies)
            foreach (var p in players)
            {
                if (!p.Alive) continue;
                var d = p.transform.position - z.transform.position; d.y = 0;
                if (d.sqrMagnitude < 1.3f * 1.3f) p.Damage(30f * Time.deltaTime);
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
            float edge = ArenaHalf - 2f;
            var pos = Random.value < 0.5f
                ? new Vector3(Random.Range(-edge, edge), 1, Random.value < 0.5f ? -edge : edge)
                : new Vector3(Random.value < 0.5f ? -edge : edge, 1, Random.Range(-edge, edge));
            bool tooClose = false;
            foreach (var p in players) if ((p.transform.position - pos).sqrMagnitude < 64f) tooClose = true;
            if (tooClose) continue;

            var go = new GameObject("Zombie");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var body = Make.Prim(PrimitiveType.Capsule, go.transform, Vector3.zero, Vector3.one, new Color(0.35f, 0.6f, 0.3f), "Body");
            Make.StripCollider(body);
            var arms = Make.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, 0.4f, 0.5f), new Vector3(0.9f, 0.2f, 0.8f), new Color(0.3f, 0.5f, 0.25f), "Arms");
            Make.StripCollider(arms);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.4f;
            var z = go.AddComponent<Zombie>();
            z.Init(this, Random.Range(2.2f, 3.6f));
            zombies.Add(z);
            return;
        }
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

    // ---------------------------------------------------------------- Bot
    Transform botTarget;
    float botRethink, botAimError;

    public override int BotThink(int p)
    {
        var me = players[p];
        var rival = players[1 - p];
        if (!me.Alive) return 0;

        // Re-pick a target every so often (faster on hard).
        botRethink -= Time.deltaTime;
        if (botRethink <= 0f || botTarget == null)
        {
            botRethink = Bot.BySkill(0.8f, 0.15f);
            botAimError = Random.Range(-1f, 1f) * Bot.BySkill(10f, 1f);
            var zombie = NearestZombie(me.transform.position, out float zd);
            botTarget = zombie != null && (zd < 15f || !rival.Alive) ? zombie.transform
                      : rival.Alive ? rival.transform
                      : zombie != null ? zombie.transform : null;
        }
        if (botTarget == null) return 0;

        var to = botTarget.position - me.transform.position; to.y = 0;
        float angle = Vector3.SignedAngle(me.transform.forward, to, Vector3.up) + botAimError;
        float tolerance = Bot.BySkill(14f, 4f);

        int m = 0;
        if (angle > tolerance * 0.5f) m |= Bot.Bit(Controls.Right);
        else if (angle < -tolerance * 0.5f) m |= Bot.Bit(Controls.Left);
        if (Mathf.Abs(angle) < tolerance && to.magnitude < 35f && Random.value < Bot.BySkill(0.25f, 1f))
            m |= Bot.Bit(Controls.Action);

        // Back away from close zombies; close in on a distant rival.
        NearestZombie(me.transform.position, out float closest);
        if (closest < 5f) m |= Bot.Bit(Controls.Down);
        else if (botTarget == rival.transform && to.magnitude > 12f) m |= Bot.Bit(Controls.Up);
        return m;
    }

    Zombie NearestZombie(Vector3 from, out float distance)
    {
        Zombie best = null; distance = float.MaxValue;
        foreach (var z in zombies)
        {
            if (z == null) continue;
            float d = Vector3.Distance(z.transform.position, from);
            if (d < distance) { distance = d; best = z; }
        }
        return best;
    }

    // ---------------------------------------------------------------- HUD
    // Per player: health, kills, hurt flash, muzzle flash.
    const int HudStride = 4;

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
        }
        return d;
    }

    GUIStyle style;

    public override void DrawHud(float[] d)
    {
        if (d == null || d.Length < HudStride * 2) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        float hw = Screen.width / 2f, h = Screen.height;

        for (int i = 0; i < 2; i++)
        {
            float health = d[i * HudStride], kills = d[i * HudStride + 1], hurt = d[i * HudStride + 2], muzzle = d[i * HudStride + 3];
            float x = i * hw;
            if (hurt > 0) Fill(new Rect(x, 0, hw, h), new Color(1, 0, 0, hurt * 0.6f));
            if (health <= 0)
            {
                Fill(new Rect(x, 0, hw, h), new Color(0, 0, 0, 0.7f));
                GameManager.Shadow(new Rect(x, h / 2 - 30, hw, 60), "ELIMINATED", style);
                continue;
            }
            GameManager.Shadow(new Rect(x + hw / 2 - 20, h / 2 - 20, 40, 40), muzzle > 0 ? "*" : "+", style);
            Fill(new Rect(x + 20, h - 40, 200, 18), new Color(0, 0, 0, 0.6f));
            Fill(new Rect(x + 20, h - 40, 2f * health, 18), Make.PlayerColors[i]);
            GameManager.Shadow(new Rect(x + 230, h - 50, 160, 36), $"Kills {(int)kills}", style);
        }
        Fill(new Rect(hw - 2, 0, 4, h), Color.black);
    }

    static void Fill(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}

public class FpsPlayer : MonoBehaviour
{
    public int Index { get; private set; }
    public float Health { get; private set; } = 100f;
    public int Kills { get; set; }
    public bool Alive => Health > 0f;
    public float HurtFlash { get; private set; }
    public float MuzzleFlash { get; private set; }

    Scenario scenario;
    Camera cam;
    CharacterController cc;
    float cooldown, vy;

    public void Init(Scenario s, int index, Camera camera)
    {
        scenario = s; Index = index; cam = camera;
        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
        HurtFlash = Mathf.Max(0, HurtFlash - Time.deltaTime * 2f);
        MuzzleFlash -= Time.deltaTime;
        if (!scenario.IsPlaying || !Alive) return;

        transform.Rotate(0, Controls.Horizontal(Index) * 130f * Time.deltaTime, 0);
        vy = cc.isGrounded ? -1f : vy - 20f * Time.deltaTime;
        cc.Move((transform.forward * Controls.Vertical(Index) * 6f + Vector3.up * vy) * Time.deltaTime);

        cooldown -= Time.deltaTime;
        if (Controls.ActionHeld(Index) && cooldown <= 0f) { cooldown = 0.22f; Shoot(); }
    }

    void Shoot()
    {
        MuzzleFlash = 0.06f;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 60f)) return;
        var z = hit.collider.GetComponent<Zombie>();
        if (z != null) { z.Hit(this); return; }
        var other = hit.collider.GetComponent<FpsPlayer>();
        if (other != null && other != this) other.Damage(8f);
    }

    public void Damage(float amount)
    {
        if (!Alive) return;
        Health = Mathf.Max(0f, Health - amount);
        HurtFlash = Mathf.Min(1f, HurtFlash + amount / 15f);
        if (!Alive) transform.GetChild(0).localRotation = Quaternion.Euler(90, 0, 0); // fall over
    }
}

public class Zombie : MonoBehaviour
{
    ZombieSurvival owner;
    CharacterController cc;
    float speed;
    int health = 2;

    public void Init(ZombieSurvival o, float s)
    {
        owner = o; speed = s;
        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (!owner.IsPlaying) return;
        var target = owner.NearestLivingPlayer(transform.position);
        if (target == null) return;
        var d = target.transform.position - transform.position; d.y = 0;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        cc.SimpleMove(transform.forward * speed);
    }

    public void Hit(FpsPlayer shooter)
    {
        if (--health > 0) return;
        shooter.Kills++;
        Destroy(gameObject);
    }
}
