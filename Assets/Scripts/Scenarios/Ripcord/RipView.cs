using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>
    /// Everything on screen but the writing. It only reads the Arena and what happened in it, so it is the same for the host, the
    /// joiner and two players at one screen, who all look through the same camera: nobody touches anything once the cords are out.
    /// </summary>
    public sealed class RipView
    {
        /// <summary>The floor round the dish, as DECK in Art/Ripcord/stage.py.</summary>
        public const float Deck = -0.75f;
        /// <summary>How far a blade can lean before its rim is on the ground.</summary>
        const float MostLean = 0.35f;

        /// <summary>What the picture remembers of one blade.</summary>
        sealed class Side
        {
            public RipBlade Blade;
            public RipBeast Beast;
            public Vector3 At, Up = Vector3.up, Held, BeastAt;
            public Quaternion Facing = Quaternion.identity, Pose = Quaternion.identity;
            public float Turn, Kick, Flash, There, Power = 9f, Pulled = -1f, Shook, Struck, Fallen, Net, Bright, Grip, Big = 0.62f;
            public int Row = -1;
            public Beast Shown;
            public readonly Vector3[] Path = new Vector3[Trail];
            public int Steps;
        }

        const int Trail = 14;

        public readonly Camera Cam;
        readonly PostFx post;
        readonly Transform root;
        readonly RipGlow glow;
        readonly Side[] sides = new Side[2];
        readonly List<(Renderer Renderer, string Part)> lights = new List<(Renderer, string)>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] blades = new Vector4[2], unders = new Vector4[2], waves = new Vector4[2], pools = new Vector4[2], owns = new Vector4[2];
        readonly float[] stirred = new float[2];

        Vector3 eye, look, struckAt;
        float fov = 36f, time, shake, struck, wild, back, trailClock;
        int woken = -1;
        Color tone = Color.white, struckColor = Color.white;
        bool placed, shooting;
        float waking, ending, tip;
        readonly Shots shots = new Shots();

        public RipView(Transform parent)
        {
            root = new GameObject("Ripcord").transform;
            root.SetParent(parent, false);
            foreach (var name in new[] { "Hall", "Dish", "Crowd" }) RipLook.Put(name, root, (r, part, surface) => { if (surface == "Glow") lights.Add((r, part)); });
            for (int p = 0; p < 2; p++)
            {
                sides[p] = new Side { Blade = new RipBlade(root, Make.PlayerColors[p]), Beast = new RipBeast(root), Shown = (Beast)255 };
                sides[p].Held = Held(p);
            }
            glow = new RipGlow(root);

            Cam = Make.Cam(root, "Camera", new Color(0.010f, 0.013f, 0.024f));
            Cam.nearClipPlane = 0.3f; Cam.farClipPlane = 60f;
            post = Cam.GetComponent<PostFx>();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            post.Set(linear ? 0.5f : 0.38f, linear ? 0.95f : 0.9f, 0.42f, 1.12f, 0.28f);
        }

        public void Destroy() => glow.Destroy();

        /// <summary>Where a player holds their blade before it flies.</summary>
        static Vector3 Held(int p) => new Vector3(p == 0 ? -1.62f : 1.62f, 3.55f, -4.6f);

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        /// <summary>The part of the way to go in this frame: the same however many frames there are.</summary>
        static float Toward(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        // ---------------------------------------------------------------- what happens

        public void React(Arena arena, Moment m)
        {
            Side s = m.Who >= 0 ? sides[m.Who] : null;
            var at = new Vector3(m.At.x, Dish.Height(Mathf.Min(m.At.magnitude, Dish.Wall)), m.At.y);
            switch (m.Kind)
            {
                case Happening.Moved: s.Kick = Mathf.Max(s.Kick, 5f); break;
                case Happening.Locked: s.Kick = 26f; s.Flash = 0.45f; break;
                case Happening.Swing: foreach (var o in sides) { o.Shook = Mathf.Max(o.Shook, 0.4f); o.Blade.Nudge(2f); } break;
                case Happening.Pulled:
                    s.Pulled = 0f; s.Kick = 60f + 60f * m.What; s.Shook = 1f; s.Power = 9f;
                    shake = Mathf.Max(shake, 0.10f + 0.16f * m.What);
                    glow.Sparks(s.At + s.Up * 0.9f, s.Pose * Vector3.forward, 10 + (int)(26 * m.What), 5f, 0.5f, new Color(1f, 0.85f, 0.5f), 1f, 0.45f);
                    break;
                case Happening.Launched: foreach (var o in sides) { o.Steps = 0; o.Fallen = 0f; } break;
                case Happening.Landed:
                    glow.Sparks(at + Vector3.up * 0.06f, Vector3.up * 0.3f, (int)(12 * m.What), 3f, 1.4f, new Color(1f, 0.75f, 0.35f), 0.9f, 0.4f);
                    glow.Puffs(at + Vector3.up * 0.12f, Vector3.up * 0.3f, 0.35f, 1.4f, 0.5f, new Color(0.55f, 0.62f, 0.75f), 0.35f, RipGlow.Puff, true);
                    shake = Mathf.Max(shake, 0.10f * m.What);
                    break;
                case Happening.Hit: Hit(arena, m, at); break;
                case Happening.Wall:
                    var in_ = -new Vector3(at.x, 0f, at.z).normalized;
                    glow.Sparks(at + Vector3.up * 0.3f, in_ * 0.6f, 3 + (int)(m.What * 2f), 3.4f, 0.9f, new Color(1f, 0.8f, 0.45f), 0.8f, 0.35f);
                    shake = Mathf.Max(shake, 0.012f * m.What);
                    break;
                case Happening.Woke:
                    waking = 0f;
                    woken = m.Who; s.There = 0.001f; s.BeastAt = s.At + Vector3.up * 0.7f; wild = 1f;
                    var own = RipLook.Of(arena.Of(m.Who));
                    glow.Puffs(s.At + Vector3.up * 0.25f, default, 0.4f, 6f, 0.7f, own, 2f, RipGlow.Ring, flat: true);
                    for (int i = 0; i < 26; i++)
                    {
                        float a = i / 26f * 6.2832f;
                        glow.Puffs(s.At + new Vector3(Mathf.Cos(a) * 0.7f, 0.1f, Mathf.Sin(a) * 0.7f), new Vector3(Mathf.Cos(a) * 0.4f, Random.Range(1.2f, 3.4f), Mathf.Sin(a) * 0.4f), Random.Range(0.05f, 0.13f), 0f, Random.Range(0.8f, 1.5f), own, 1.5f, RipGlow.Soft, false, 0f, 0.6f);
                    }
                    break;
                case Happening.Power: Use(arena, m.Who, at); break;
                case Happening.Reached: Reached(arena, m.Who, at); break;
                case Happening.Saved:
                    s.Net = 1f; s.Flash = 0.8f; shake = Mathf.Max(shake, 0.2f); wild = 1f;
                    break;
                case Happening.Out: wild = 1f; shake = Mathf.Max(shake, 0.32f); glow.Sparks(at + Vector3.up * 0.3f, new Vector3(at.x, 1f, at.z).normalized, 40, 6f, 0.6f, new Color(1f, 0.7f, 0.3f), 1.2f, 0.7f); break;
                case Happening.Toppled: wild = 1f; break;
                case Happening.Won:
                    var c = Make.PlayerColors[m.Who];
                    for (int i = 0; i < 90; i++) // paper from under the roof
                        glow.Puffs(new Vector3(Random.Range(-6f, 6f), Random.Range(5f, 9.5f), Random.Range(-3.5f, 6f)), new Vector3(Random.Range(-1f, 1f), Random.Range(-1.5f, 0f), Random.Range(-1f, 1f)), Random.Range(0.035f, 0.07f), 0f, Random.Range(2.4f, 4.5f),
                            i % 3 == 0 ? new Color(1f, 0.85f, 0.4f) : Color.Lerp(c, Color.white, Random.value * 0.5f), 1.2f, RipGlow.Soft, true, 1.6f, 1.4f);
                    break;
            }
        }

        void Hit(Arena arena, Moment m, Vector3 at)
        {
            float hard = Mathf.Clamp01(m.What / 11f);
            at.y = (sides[0].At.y + sides[1].At.y) * 0.5f + 0.33f;
            var way = (sides[1].At - sides[0].At).normalized;
            var side = Vector3.Cross(Vector3.up, way) * (arena.Specs[0].Way * (Random.value < 0.5f ? 1f : -1f));
            struckColor = Color.Lerp(new Color(1f, 0.62f, 0.25f), new Color(1f, 0.93f, 0.8f), hard);
            glow.Sparks(at, side, 8 + (int)(46 * hard), 4f + 7f * hard, 0.55f, struckColor, 0.9f + hard, 0.35f + 0.3f * hard);
            glow.Sparks(at, -side, 4 + (int)(20 * hard), 3f + 6f * hard, 0.6f, struckColor, 0.8f + hard, 0.3f + 0.3f * hard);
            glow.Puffs(at, default, 0.22f + 0.5f * hard, 0f, 0.09f + 0.08f * hard, struckColor, 1.2f + 2f * hard, RipGlow.Glint);
            if (hard > 0.3f) glow.Puffs(at, default, 0.15f, 3f + 7f * hard, 0.28f, struckColor, 0.9f * hard, RipGlow.Ring);
            struckAt = at + Vector3.up * 0.25f; struck = Mathf.Max(struck, 0.4f + 0.9f * hard);
            foreach (var s in sides) { s.Flash = Mathf.Max(s.Flash, 0.12f + 0.4f * hard); s.Struck = 1f; }
            shake = Mathf.Max(shake, 0.02f + 0.24f * hard * hard);
            wild = Mathf.Max(wild, hard);
            if (arena.Phase == Phase.Fight) shots.Hit(hard, arena.Eager > 0f);
        }

        void Use(Arena arena, int p, Vector3 at)
        {
            var s = sides[p];
            var beast = arena.Of(p);
            var c = RipLook.Of(beast);
            s.Power = 0f; s.Bright = 1f;
            struckAt = s.At + Vector3.up; struck = Mathf.Max(struck, 0.55f); struckColor = c;
            wild = Mathf.Max(wild, 0.6f);
            switch (beast)
            {
                case Beast.Mammoth:
                    shake = Mathf.Max(shake, 0.30f);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * 6.2832f;
                        var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        glow.Puffs(s.At + out_ * 0.6f + Vector3.up * 0.1f, out_ * 2.6f + Vector3.up * 0.8f, 0.22f, 0.7f, 0.7f, new Color(0.6f, 0.68f, 0.8f), 0.6f, RipGlow.Puff, true, 0f, 2.2f);
                    }
                    break;
                case Beast.Stag:
                    glow.Puffs(s.At + Vector3.up * 0.2f, Vector3.up * 1.4f, 0.8f, 0.7f, 0.8f, c, 1.3f, RipGlow.Ring, flat: true);
                    for (int i = 0; i < 22; i++)
                    {
                        float a = Random.value * 6.2832f, r = Random.Range(0.2f, 0.8f);
                        glow.Puffs(s.At + new Vector3(Mathf.Cos(a) * r, Random.Range(0f, 0.4f), Mathf.Sin(a) * r), new Vector3(-Mathf.Sin(a), Random.Range(0.8f, 2.2f), Mathf.Cos(a)), Random.Range(0.06f, 0.16f), 0f, Random.Range(0.6f, 1.2f), c, 1.5f, i % 4 == 0 ? RipGlow.Glint : RipGlow.Soft);
                    }
                    break;
                case Beast.Tortoise: glow.Puffs(s.At + Vector3.up * 0.3f, default, 0.5f, 3f, 0.4f, c, 1.4f, RipGlow.Ring, flat: true); break;
                case Beast.Wyvern: glow.Puffs(s.At + Vector3.up * 0.3f, default, 0.4f, 4f, 0.3f, c, 1.4f, RipGlow.Ring, flat: true); break;
            }
        }

        void Reached(Arena arena, int p, Vector3 at)
        {
            var s = sides[p];
            var c = RipLook.Of(arena.Of(1 - p));
            s.Flash = Mathf.Max(s.Flash, 0.35f);
            at.y += 0.3f;
            glow.Sparks(at, (sides[p].At - sides[1 - p].At).normalized, 16, 5f, 0.6f, Color.Lerp(c, Color.white, 0.4f), 1f, 0.4f);
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>live: the round is about to begin or has. beat: 0..1 of the music's.</summary>
        public void Update(Arena arena, bool live, float beat, float dt)
        {
            time += dt;
            shake = Mathf.MoveTowards(shake, 0f, dt * (0.35f + shake * 3f));
            struck = Mathf.MoveTowards(struck, 0f, dt * 5f);
            bool fight = arena.Phase >= Phase.Fight, held = fight && arena.Hold > 0f;
            wild = Mathf.MoveTowards(wild, arena.Phase == Phase.Over ? 0.9f : fight ? 0.25f : 0.08f, dt * 0.5f);
            back = Mathf.MoveTowards(back, held ? 0.72f : 0f, dt * (held ? 5f : 2.2f));
            if (held && woken >= 0) tone = Color.Lerp(new Color(0.55f, 0.6f, 0.75f), RipLook.Of(arena.Of(woken)), 0.45f);

            glow.Begin();
            for (int p = 0; p < 2; p++)
            {
                var s = sides[p];
                s.Flash = Mathf.MoveTowards(s.Flash, 0f, dt * 4.5f);
                s.Struck = Mathf.MoveTowards(s.Struck, 0f, dt * 2f);
                s.Bright = Mathf.MoveTowards(s.Bright, 0f, dt * 1.2f);
                s.Power += dt;
                if (arena.Phase < Phase.Fly) Hold(arena, p, live, dt); else Fight(arena, p, held, dt);
            }
            glow.Fly(held ? dt * 0.35f : dt);
            Lamps(arena, fight, beat);
            Frame(arena, held, live, dt);
            glow.End();
        }

        /// <summary>In the hand: being chosen, then with the launcher on it.</summary>
        void Hold(Arena arena, int p, bool live, float dt)
        {
            var s = sides[p];
            ref var seat = ref arena.Seats[p];
            float side = p == 0 ? -1f : 1f;
            bool pull = arena.Phase == Phase.Pull;
            int row = seat.Row;
            if (s.Row != row) { s.Row = row; if (row == 0) s.There = 0f; }
            s.Blade.SetActive(true);
            s.Blade.Dress(seat.Build, row >= 3);
            s.Kick = Mathf.MoveTowards(s.Kick, 0f, dt * (12f + s.Kick * 2f));
            s.Shook = Mathf.MoveTowards(s.Shook, 0f, dt * 2.2f);

            // Shown from above, but its tip from below, and upright once the launcher goes on.
            float tilt = row == 0 ? 40f : row == 1 ? 46f : row == 2 ? -42f : pull ? 14f : 20f;
            float yaw = row >= 3 ? side * (pull ? 26f : 34f) + 180f : side * 8f;
            var to = Quaternion.Euler(-tilt, 0f, side * (pull ? 2f : 5f)) * Quaternion.Euler(0f, yaw, 0f);
            s.Pose = Quaternion.Slerp(s.Pose, to, Toward(8f, dt));
            s.Up = s.Pose * Vector3.up;

            // The cord gets tighter with every swing, until hands shake.
            float strain = 0f;
            if (pull && !seat.Pulled && Arena.Needle(arena.Age, out _, out int swing, out float tight)) strain = Mathf.InverseLerp(0.78f, 1f, tight) * 0.7f + 0.3f;
            s.Grip = Mathf.MoveTowards(s.Grip, row >= 3 ? 1f : 0f, dt * 3.2f);
            float tremble = strain * 0.012f + s.Shook * 0.03f;
            var at = Held(p) + new Vector3(Mathf.Sin(time * 61f + p) * tremble, Mathf.Sin(time * 53f + p * 2f) * tremble + Mathf.Sin(time * 1.3f + p * 1.7f) * 0.03f, 0f);
            at.y += pull ? 0.02f : row == 0 ? -0.36f : row == 2 ? 0.08f : row == 3 ? -0.30f : -0.1f;
            s.Held = Vector3.Lerp(s.Held, at, Toward(pull ? 40f : 9f, dt));
            s.At = s.Held;

            if (s.Pulled >= 0f) s.Pulled += dt;
            float out_ = s.Pulled < 0f ? -0.02f * strain : Mathf.Pow(Mathf.Clamp01(s.Pulled / 0.16f), 1.6f);
            s.Turn += arena.Specs[p].Way * (s.Kick * 0.32f + (row < 3 ? 0.7f : 0f)) * dt;
            float spin = s.Pulled < 0f ? 0f : seat.Power * Mathf.Clamp01(s.Pulled / 0.2f);
            if (s.Pulled >= 0f) s.Turn += arena.Specs[p].Way * Rules.TurnRate * spin * dt;
            var own = RipLook.Of(seat.Build.Beast);
            s.Blade.Pose(s.At, s.Pose, 1.12f, s.Turn, spin, arena.Specs[p].Way, 1.1f + 0.5f * Mathf.Sin(time * 3f + p), new Color(1f, 1f, 1f, s.Flash), new Color(own.r, own.g, own.b, 0.5f), dt);
            s.Blade.Launcher(s.Grip, out_, 0f, dt);

            // The beast looks on: large while it is being chosen, then small above its blade.
            if (s.Shown != seat.Build.Beast) { s.Shown = seat.Build.Beast; s.There = 0.05f; }
            s.There = Mathf.MoveTowards(s.There, row >= 4 ? 0f : 1f, dt * 2.6f);
            float big = row == 0 ? 0.52f : 0.34f;
            var spot = s.Held + (row == 0 ? new Vector3(side * 0.10f, 0.62f, 0.45f) : new Vector3(side * 0.62f, 0.62f, 0.55f));
            s.BeastAt = Vector3.Lerp(s.BeastAt == default ? spot : s.BeastAt, spot, Toward(7f, dt));
            s.Facing = Quaternion.Slerp(s.Facing, Quaternion.Euler(0f, 180f - side * 34f + Mathf.Sin(time * 0.6f + p) * 10f, 0f), Toward(5f, dt));
            s.Big = Mathf.Lerp(s.Big, big, Toward(7f, dt));
            s.Beast.Pose(seat.Build.Beast, s.BeastAt + Vector3.up * (Mathf.Sin(time * 1.6f + p) * 0.04f), s.Facing, s.Big, s.There, 0.92f, 1f, 0.8f, 0.8f, dt);
            blades[p] = default; unders[p] = default; waves[p] = default; pools[p] = default;
        }

        /// <summary>In the air, in the dish, or out of it.</summary>
        void Fight(Arena arena, int p, bool held, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            var spec = arena.Specs[p];
            float side = p == 0 ? -1f : 1f, spin = Mathf.Clamp(t.Spin / 100f, 0f, 1.05f), r = t.At.magnitude;
            s.Blade.SetActive(true);
            s.Blade.Dress(arena.Seats[p].Build, true);
            var own = RipLook.Of(arena.Of(p));

            // Where it stands and how it leans.
            float ground = Dish.Height(Mathf.Min(r, Dish.Wall));
            var at = new Vector3(t.At.x, ground + t.Up, t.At.y);
            Vector2 outward = r > 1e-3f ? t.At / r : Vector2.zero;
            float slope = Dish.Slope(Mathf.Min(r, Dish.Wall));
            var lean = Vector2.ClampMagnitude(t.Lean, MostLean);
            var up = new Vector3(lean.x - outward.x * slope * 0.9f, 1f, lean.y - outward.y * slope * 0.9f).normalized;
            if (t.Out)
            {
                if (r > 9.1f) { at.x *= 9.1f / r; at.z *= 9.1f / r; }
                if (at.y < Deck) { at.y = Deck; s.Fallen += dt; }
                float roll = time * 5f;
                up = Vector3.Slerp(up, new Vector3(Mathf.Cos(roll) * MostLean, 1f, Mathf.Sin(roll) * MostLean).normalized, Mathf.Clamp01(0.4f + s.Fallen));
                spin *= Mathf.Clamp01(1f - s.Fallen * 0.7f);
            }
            s.Turn = t.Turn;

            float landed = 1f;
            if (arena.Phase == Phase.Fly)
            {
                // From the launcher in a bow down into the dish, while that lifts off and is gone.
                float k = Mathf.Clamp01(arena.Age / Rules.FlySeconds), e = k * k * (3f - 2f * k) * 0.35f + k * 0.65f;
                var over = Vector3.Lerp(s.Held, at, 0.5f) + Vector3.up * 2.0f;
                at = Vector3.Lerp(Vector3.Lerp(s.Held, over, e), Vector3.Lerp(over, at, e), e);
                up = Vector3.Slerp(s.Pose * Vector3.up, up, e);
                landed = k;
            }
            s.At = at; s.Up = up;
            var pose = Quaternion.FromToRotation(Vector3.up, up);
            float lift = 1f - landed;
            float glows = Mathf.Max(t.Awake ? 0.55f + 0.9f * s.Bright : 0f, 0f);
            float gem = t.Awake ? 2.6f + 1.4f * Mathf.Sin(time * 6f) + 3f * s.Bright : 1f;
            var edge = new Color(own.r, own.g, own.b, 0.25f + glows);
            var flash = new Color(1f, 0.96f, 0.9f, Mathf.Min(0.75f, s.Flash));
            s.Blade.Pose(at, pose, Mathf.Lerp(1.12f, 1f, landed), s.Turn, spin, spec.Way, gem, flash, edge, dt);
            s.Blade.Launcher(arena.Phase == Phase.Fly ? Mathf.Clamp01(1f - landed * 2.2f) : 0f, 1f, 0.2f + landed * 3f, dt);

            Trails(s, own, spin, t.Awake && !t.Out, dt);
            // A ring on the floor in the player's own colour: whose is whose, whatever the beasts do.
            if (!t.Out && landed >= 1f) glow.Flat(new Vector3(at.x, ground + 0.05f, at.z), new Vector3(-outward.x * slope, 1f, -outward.y * slope), spec.Radius * 1.62f, Make.PlayerColors[p], 1.1f, RipGlow.Ring, 0f, 0.6f);
            // Its rim grinds along the floor when it is about to fall over.
            if (!t.Out && !held && t.Spin > 0f && t.Up <= 0f && t.Lean.magnitude > 0.24f && Random.value < dt * 60f * Mathf.InverseLerp(0.22f, 0.4f, t.Lean.magnitude))
            {
                var low = new Vector3(lean.x, 0f, lean.y).normalized;
                glow.Sparks(at + low * (spec.Radius * 0.96f) + Vector3.up * 0.05f, Vector3.Cross(Vector3.up, low) * -spec.Way, 2, 3f, 0.4f, new Color(1f, 0.75f, 0.35f), 0.8f, 0.3f);
            }

            Creature(arena, p, held, own, dt);
            Powers(arena, p, held, own, dt);

            bool shown = arena.Phase != Phase.Fly || landed > 0.4f;
            blades[p] = shown && !t.Out ? new Vector4(at.x, at.y, at.z, spec.Radius) : default;
            unders[p] = RipLook.Linear(Color.Lerp(Make.PlayerColors[p], own, 0.35f), 0.9f, 0.3f + glows * 1.6f);
            owns[p] = RipLook.Linear(own, 1f);
            if (s.Net > 0f)
            {
                s.Net = Mathf.MoveTowards(s.Net, 0f, dt * 1.6f);
                var gap = new Vector3(outward.x, 0f, outward.y);
                glow.Flat(gap * (Dish.Wall + 0.1f) + Vector3.up * (Dish.Height(Dish.Wall) + 0.35f), gap, 1.1f, new Color(0.35f, 0.75f, 1f), 1.8f * s.Net, RipGlow.Shell);
            }
        }

        /// <summary>A ribbon of light behind it, longer the faster it goes.</summary>
        void Trails(Side s, Color own, float spin, bool awake, float dt)
        {
            var now = s.At + s.Up * 0.33f;
            if (s.Steps == 0) for (int i = 0; i < Trail; i++) s.Path[i] = now;
            s.Steps++;
            // The path is kept by time, not by frame.
            for (int i = Trail - 1; i > 0; i--) s.Path[i] = Vector3.Lerp(s.Path[i], s.Path[i - 1], Toward(55f, dt));
            s.Path[0] = now;
            var c = awake ? own : Color.Lerp(Make.PlayerColors[s == sides[0] ? 0 : 1], Color.white, 0.25f);
            for (int i = 0; i < Trail - 1; i++)
            {
                Vector3 a = s.Path[i + 1], b = s.Path[i];
                if ((a - b).sqrMagnitude < 1e-6f) continue;
                float fa = 1f - (i + 1f) / (Trail - 1f), fb = 1f - i / (Trail - 1f);
                Vector3 before = i + 2 < Trail ? a - s.Path[i + 2] : b - a, after = i > 0 ? s.Path[i - 1] - b : b - a;
                glow.Strip(a, b, (b - a) + before, (b - a) + after, 0.42f * fa, 0.42f * fb, fa, fb, c, (awake ? 0.75f : 0.35f) * Mathf.Clamp01(spin * 3f));
            }
        }

        // ---------------------------------------------------------------- beasts

        void Creature(Arena arena, int p, bool held, Color own, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            if (!t.Awake) { s.There = 0f; s.Beast.Hide(); return; }
            var beast = arena.Of(p);
            var rival = sides[1 - p].At;
            bool lost = arena.Phase == Phase.Over && arena.Winner != p;
            s.There = Mathf.MoveTowards(s.There, lost ? 0f : 1f, dt * (lost ? 1.4f : 0.95f));

            float since = t.SincePower, next = Rules.Every[(int)beast] - since, size = 0.82f, high = 0.95f, pace = 1f, reach = 1f, solid = 0.86f;
            var way = rival - s.At; way.y = 0f;
            if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
            way.Normalize();
            var tilt = Quaternion.identity;
            var off = Vector3.zero;
            bool busy = arena.Phase == Phase.Fight && since >= 0f;
            switch (beast)
            {
                case Beast.Phoenix:
                    high = 0.95f; size = 0.88f;
                    if (busy && since < Rules.GustTime + 0.25f) { float k = Mathf.Sin(Mathf.Clamp01(since / (Rules.GustTime + 0.25f)) * Mathf.PI); pace = 1f + 3.2f * k; reach = 1f + 0.35f * k; tilt = Quaternion.Euler(-28f * k, 0f, 0f); high += 0.35f * k; }
                    break;
                case Beast.Wyvern:
                    high = 0.95f;
                    if (busy && since < Rules.DiveTime) { float k = Mathf.Sin(Mathf.Clamp01(since / Rules.DiveTime) * Mathf.PI); off = way * (0.9f * k); high -= 0.55f * k; tilt = Quaternion.Euler(24f * k, 0f, 0f); pace = 1f + 1.6f * k; }
                    break;
                case Beast.Tortoise:
                    high = 0.72f; size = 0.78f;
                    if (busy && since < Rules.ShellTime) { float k = Mathf.Clamp01(Mathf.Min(since, Rules.ShellTime - since) * 6f); high -= 0.34f * k; size += 0.10f * k; reach = 1f - 0.8f * k; }
                    break;
                case Beast.Stag:
                    high = 0.7f; size = 0.78f;
                    if (busy && since < 0.9f) { float k = Mathf.Sin(since / 0.9f * Mathf.PI); tilt = Quaternion.Euler(-34f * k, 0f, 0f); high += 0.25f * k; }
                    break;
                case Beast.Mammoth:
                    high = 0.66f; size = 0.84f;
                    // Rears up just before, and comes down with the stamp.
                    if (busy && next < 0.5f) { float k = Mathf.Sin(Mathf.Clamp01(1f - next / 0.5f) * Mathf.PI * 0.5f); high += 0.65f * k; tilt = Quaternion.Euler(-22f * k, 0f, 0f); }
                    else if (busy && since < 0.3f) high -= 0.2f * Mathf.Sin(since / 0.3f * Mathf.PI);
                    break;
                default:
                    high = 0.70f; size = 0.88f;
                    if (busy && since < Rules.WhirlTime) { float k = Mathf.Clamp01(Mathf.Min(since, Rules.WhirlTime - since) * 4f); high -= 0.12f * k; pace = 1f + 2.4f * k; reach = 1f + 0.3f * k; tilt = Quaternion.Euler(0f, since * 260f * k, 0f); }
                    break;
            }
            float come = Ease(s.There);
            var spot = s.At + off + Vector3.up * (high * come + 0.06f * Mathf.Sin(time * 2.1f + p * 2f));
            s.BeastAt = held ? spot : Vector3.Lerp(s.BeastAt, spot, Toward(13f, dt));
            if (held && woken == p)
            {
                // It rises with its face to the camera, turned a little to the rival.
                Vector3 us = eye - s.At, them = sides[1 - p].At - s.At;
                us.y = them.y = 0f;
                if (us.sqrMagnitude > 0.01f) way = Quaternion.Euler(0f, Vector3.Cross(us, them).y > 0f ? 38f : -38f, 0f) * us;
            }
            else if (held) solid *= 0.3f; // the other one makes room
            s.Facing = Quaternion.Slerp(s.Facing, Quaternion.LookRotation(way), Toward(held ? 20f : 5f, dt));
            // Three quarters of its light while it waits, all of it when it does something.
            s.Beast.Pose(beast, s.BeastAt, s.Facing * tilt, size * Mathf.Lerp(0.5f, 1f, come), s.There, solid + 0.2f * s.Bright, 0.95f + 0.7f * s.Bright, pace, reach, dt);
            // Bits of it come loose: embers rise, snow falls, bubbles wobble up.
            if (!held && !lost && s.There > 0.9f && Random.value < dt * (9f + 30f * s.Bright))
            {
                var from = s.BeastAt + s.Facing * new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 1.4f), Random.Range(-0.8f, 0.8f)) * size;
                float rise = beast switch { Beast.Phoenix => 0.9f, Beast.Mammoth => -0.45f, Beast.Octopus => 0.45f, _ => 0.2f };
                glow.Puffs(from, new Vector3(Random.Range(-0.25f, 0.25f), rise, Random.Range(-0.25f, 0.25f)), Random.Range(0.025f, 0.06f), 0f, Random.Range(0.7f, 1.4f), Color.Lerp(own, Color.white, Random.value * 0.5f), 1.4f, beast == Beast.Octopus ? RipGlow.Ring : RipGlow.Soft, drag: 0.5f);
            }
            // A thread of light from the stone to the beast.
            if (s.There > 0.05f) glow.Dot(s.At + s.Up * 0.5f, 0.5f, own, 0.5f + 0.7f * s.Bright);
        }

        void Powers(Arena arena, int p, bool held, Color own, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            var rival = sides[1 - p].At;
            var way = rival - s.At; way.y = 0f; way.Normalize();
            waves[p] = pools[p] = default;
            float swirl = 0f;
            if (arena.Blowing(p) && !held)
            {
                // Three fronts, one after the other, and bits of air rushing along with them.
                float since = t.SincePower;
                for (int i = 0; i < 4; i++)
                {
                    float k = (since - i * 0.13f) / 0.5f;
                    if (k <= 0f || k >= 1f) continue;
                    var spot = s.At + way * (0.5f + 5f * k);
                    float r = Mathf.Min(new Vector2(spot.x, spot.z).magnitude, Dish.Wall);
                    spot.y = Mathf.Lerp(s.At.y + 0.7f, Dish.Height(r) + 0.3f, Mathf.Clamp01(k * 2f));
                    glow.Front(spot, way, Vector3.up, 0.8f + 1.5f * k, Color.Lerp(own, Color.white, 0.55f), 1.5f * Mathf.Sin(k * Mathf.PI), i * 0.37f + p);
                }
                if (Random.value < dt * 70f)
                {
                    var side = Vector3.Cross(Vector3.up, way);
                    glow.Puffs(s.At + side * Random.Range(-1f, 1f) + Vector3.up * Random.Range(0.3f, 1.2f), way * Random.Range(6f, 10f), Random.Range(0.03f, 0.08f), 0f, 0.5f, Color.Lerp(own, Color.white, Random.value * 0.6f), 1.8f);
                }
            }
            if (arena.Diving(p) && !held && Random.value < dt * 90f)
                glow.Puffs(s.At + Random.insideUnitSphere * 0.5f + Vector3.up * 0.4f, new Vector3(t.Vel.x, 0f, t.Vel.y) * 0.2f, Random.Range(0.10f, 0.2f), -0.1f, 0.4f, own, 1.2f);
            if (arena.Shelled(p))
            {
                float k = Mathf.Clamp01(Mathf.Min(t.SincePower, Rules.ShellTime - t.SincePower) * 7f);
                glow.Dot(s.At + s.Up * 0.35f + (eye - s.At).normalized * 0.8f, 1.12f * (0.8f + 0.2f * k) + 0.12f * s.Struck, own, k * (0.85f + 1.2f * s.Struck), RipGlow.Shell);
            }
            float q = arena.Quake(p);
            if (q >= 0f) waves[p] = new Vector4(s.At.x, s.At.z, Mathf.Max(0.05f, q), 1.1f * Mathf.Clamp01((Rules.QuakeReach - q) * 0.7f));
            if (arena.Whirling(p)) swirl = Mathf.Clamp01(Mathf.Min(t.SincePower, Rules.WhirlTime - t.SincePower) * 3.5f);
            if (swirl > 0f)
            {
                stirred[p] = Mathf.Repeat(stirred[p] + dt * 9f, 628.318f);
                pools[p] = new Vector4(s.At.x, s.At.z, swirl, stirred[p]);
                // What it drinks.
                if (!held && Random.value < dt * 45f)
                    glow.Puffs(rival + Vector3.up * 0.35f + Random.insideUnitSphere * 0.3f, -way * Random.Range(3f, 5f) + Vector3.up * Random.Range(0.5f, 1.4f), Random.Range(0.06f, 0.13f), 0f, 0.55f, own, 1.7f);
            }
        }

        // ---------------------------------------------------------------- light and camera

        void Lamps(Arena arena, bool fight, float beat)
        {
            for (int p = 0; p < 2; p++)
            {
                var s = sides[p];
                bool awake = arena.Phase >= Phase.Fight && arena.Tops[p].Awake;
                var c = RipLook.Of(arena.Of(p));
                if (arena.Phase < Phase.Fly) RipLook.Light(p, s.BeastAt + new Vector3(0f, 0.4f, -0.5f), 2.6f, c, 0.9f * s.There);
                else RipLook.Light(p, awake ? s.Beast.Heart : s.At + Vector3.up * 0.8f, awake ? 5.5f : 2f, c, awake ? (1.1f + 2.2f * s.Bright) * s.There : 0.25f);
            }
            RipLook.Light(2, struckAt, 4f, struckColor, 2.2f * struck);
            RipLook.Light(3, new Vector3(0f, 3f, 0f), 0.1f, Color.black, 0f);
            Shader.SetGlobalVectorArray(RipLook.Blade, blades); Shader.SetGlobalVectorArray(RipLook.Under, unders); Shader.SetGlobalVectorArray(RipLook.Wave, waves);
            Shader.SetGlobalVectorArray(RipLook.Pool, pools); Shader.SetGlobalVectorArray(RipLook.Own, owns);
            // The house goes down for the fight.
            RipLook.Set(Mathf.Repeat(time, 1000f), beat, 1f, back, tone, wild);

            var gold = new Color(1f, 0.8f, 0.4f);
            foreach (var (r, part) in lights)
            {
                float k = part switch
                {
                    "Beacon" => 0.7f + 1.1f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 5f), 4f), "Banner" => 0.55f + 0.5f * beat, "Rows" => 0.5f + 0.4f * wild, "Lamps" => 2.2f,
                    "One" => Seat(arena, 0), "Two" => Seat(arena, 1), _ => 0.75f + 0.7f * beat,
                };
                var c = part == "One" ? Make.PlayerColors[0] : part == "Two" ? Make.PlayerColors[1] : arena.Phase == Phase.Over && part != "Lamps" ? Color.Lerp(Make.PlayerColors[Mathf.Max(0, arena.Winner)], gold, 0.2f) : Color.white;
                block.Clear();
                block.SetColor(RipLook.Tint, new Color(c.r, c.g, c.b, k));
                r.SetPropertyBlock(block);
            }
        }

        float Seat(Arena arena, int p) => arena.Phase == Phase.Over ? arena.Winner == p ? 1.2f + 0.8f * Mathf.Sin(time * 9f) : 0.25f : 0.9f;

        void Frame(Arena arena, bool held, bool live, float dt)
        {
            Vector3 at, to;
            float wide, rate = 3.2f, roll = 0f;
            float narrow = Mathf.Max(1f, 1.6f / Mathf.Max(0.4f, Cam.aspect)); // a narrow window has to stand further back
            if (arena.Phase < Phase.Fly)
            {
                bool pull = arena.Phase == Phase.Pull;
                float near = pull ? Mathf.Clamp01(arena.Age * 0.35f) * 0.5f : 0f;
                at = new Vector3(Mathf.Sin(time * 0.23f) * 0.12f, 4.35f + Mathf.Sin(time * 0.31f) * 0.05f, -9.9f + near);
                to = new Vector3(0f, pull ? 3.28f : 2.98f, -4.6f);
                at = to + (at - to) * narrow;
                wide = 36f;
                if (!live) { float a = time * 0.11f; at = new Vector3(Mathf.Sin(a) * 9.5f, 6.8f, -Mathf.Cos(a * 0.6f) * 9.5f); to = new Vector3(0f, 0.2f, 0f); wide = 40f; rate = 1.4f; }
            }
            else if (arena.Phase == Phase.Fly)
            {
                // After them, down into the dish.
                at = new Vector3(0f, 3.3f, -6.4f * narrow); to = new Vector3(0f, 0.7f, 0f); wide = 56f; rate = 5.5f;
            }
            else
            {
                Vector3 a = sides[0].At, b = sides[1].At;
                if (arena.Phase == Phase.Over)
                {
                    // The loser going down, then round the winner.
                    ending += dt;
                    int won = Mathf.Max(0, arena.Winner);
                    bool fall = arena.End == Ending.SpunOut && ending < 1f;
                    var w = sides[fall ? 1 - won : won].At;
                    to = w + Vector3.up * (fall ? 0.3f : 0.75f);
                    at = Shots.Over(to, (fall ? 3.6f : 5.6f) * narrow, Mathf.Sin(ending * 0.6f + 0.4f) * 40f, 18f, w, w);
                    wide = 44f; roll = fall ? 7f : 0f; rate = fall ? 6f : 2.6f;
                }
                else if (held && woken >= 0)
                {
                    // From low down, and closer all the time, on whatever is waking up.
                    waking += dt;
                    var s = sides[woken].At;
                    float left = s.x > 0f ? -1f : 1f;
                    to = s + Vector3.up * 1.15f;
                    at = Shots.Over(to, (5.6f - 0.8f * waking) * narrow, left * (30f - 9f * waking), 9f, s, s);
                    wide = 42f; roll = left * 6f; rate = 8f;
                }
                else
                {
                    if (arena.Tops[0].Out) a = b; else if (arena.Tops[1].Out) b = a;
                    if (!shooting) { shooting = true; shots.From(eye, look, fov); if (woken >= 0) shots.Cut(); }
                    shots.Update(a, b, Mathf.Max(sides[0].There, sides[1].There), arena.Eager > 0f, narrow, dt);
                    at = shots.Eye; to = shots.Look; wide = shots.Lens; roll = shots.Roll;
                    eye = at; look = to; fov = wide; tip = roll; // it does its own gliding, and cuts
                }
                if (held || arena.Phase == Phase.Over) shooting = false;
            }
            if (!placed) { placed = true; eye = at; look = to; fov = wide; }
            eye = Vector3.Lerp(eye, at, Toward(rate, dt)); look = Vector3.Lerp(look, to, Toward(rate * 1.3f, dt)); fov = Mathf.Lerp(fov, wide, Toward(rate, dt)); tip = Mathf.Lerp(tip, roll, Toward(rate, dt));
            var t = Cam.transform;
            float x = (Mathf.PerlinNoise(time * 23f, 0.3f) - 0.5f) * 2f, y = (Mathf.PerlinNoise(0.7f, time * 23f) - 0.5f) * 2f;
            t.localPosition = eye;
            t.localRotation = Quaternion.LookRotation(look - eye) * Quaternion.Euler(y * shake * 7f, x * shake * 7f, tip + x * shake * 4f);
            Cam.fieldOfView = fov;
            post.Fringe = Mathf.Clamp01(shake * 2f);
            post.Rush = held ? 0.25f : arena.Phase == Phase.Fly ? 0.45f : 0f;
        }
    }
}
