using Rip.Sim;
using UnityEngine;

namespace Rip
{
    // The blades: held up to be put together, thrown, and what they do to the floor.
    public sealed partial class RipView
    {
        const int Trail = 24;
        const float TrailStep = 0.036f;

        /// <summary>Where a player holds their blade before it flies.</summary>
        static Vector3 Held(int p) => new Vector3(p == 0 ? -1.62f : 1.62f, 4.62f, -5.2f);

        /// <summary>In the hand: being chosen, then with the launcher on it.</summary>
        void Hold(Arena arena, int p, bool live, float dt)
        {
            var s = sides[p];
            ref var seat = ref arena.Seats[p];
            float side = p == 0 ? -1f : 1f;
            bool pull = arena.Phase == Phase.Pull;
            int row = seat.Row;
            if (s.Row != row) { s.Row = row; if (row == 0) s.There = 0f; }
            s.Blade.SetActive(live);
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
            s.There = live ? Mathf.MoveTowards(s.There, row >= 4 ? 0f : 1f, dt * 2.6f) : 0f;
            float big = row == 0 ? 0.52f : 0.34f;
            var spot = s.Held + (row == 0 ? new Vector3(side * 0.10f, 0.62f, 0.45f) : new Vector3(side * 0.62f, 0.62f, 0.55f));
            s.BeastAt = Vector3.Lerp(s.BeastAt == default ? spot : s.BeastAt, spot, Toward(7f, dt));
            s.Facing = Quaternion.Slerp(s.Facing, Quaternion.Euler(0f, 180f - side * 34f + Mathf.Sin(time * 0.6f + p) * 10f, 0f), Toward(5f, dt));
            s.Big = Mathf.Lerp(s.Big, big, Toward(7f, dt));
            s.Beast.Pose(seat.Build.Beast, s.BeastAt + Vector3.up * (Mathf.Sin(time * 1.6f + p) * 0.04f), s.Facing, s.Big, s.There, 1f, 0.8f, 0.8f, dt);
            waves[p] = pools[p] = default;
            owns[p] = RipLook.Seen(own);
        }

        /// <summary>In the air, on the floor, or over the edge.</summary>
        void Fight(Arena arena, int p, bool held, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            var spec = arena.Specs[p];
            var own = RipLook.Of(arena.Of(p));
            float spin = Mathf.Clamp(t.Spin / 100f, 0f, 1.05f);
            if (s.Pulled >= 0f) s.Pulled += dt;
            s.Blade.Dress(arena.Seats[p].Build, true);

            // Where it stands and how it leans.
            var at = Spot(arena, p, blend) + (arena.Phase >= Phase.Fight ? s.Slip.By : Vector3.zero);
            var flat = new Vector2(at.x, at.z);
            float r = flat.magnitude, floor = Floor(flat), slope = ground.Slope(Mathf.Min(r, Ground.Edge));
            Vector2 outward = r > 1e-3f ? flat / r : Vector2.zero;
            var lean = Vector2.ClampMagnitude(t.Lean, MostLean);
            var up = new Vector3(lean.x - outward.x * slope * 0.9f, 1f, lean.y - outward.y * slope * 0.9f).normalized;
            if (t.Out)
            {
                s.Fallen += dt;
                float roll = time * 5f;
                up = Vector3.Slerp(up, new Vector3(Mathf.Cos(roll), 0.6f, Mathf.Sin(roll)).normalized, Mathf.Clamp01(s.Fallen));
                spin *= Mathf.Clamp01(1f - s.Fallen * 0.5f);
                if (!s.Sunk && place == Place.Volcano && at.y < ground.Below + 0.2f)
                {
                    // Into the lava.
                    s.Sunk = true;
                    var in_ = new Vector3(at.x, ground.Below + 0.1f, at.z);
                    puffs.Burst(in_, 12, 3.4f, 0.5f, 1.2f, new Color(1f, 0.62f, 0.25f), 5f);
                    glow.Sparks(in_, Vector3.up, 50, 9f, 0.5f, Lava, 2f, 1f);
                    glow.Mote(in_ + Vector3.up * 0.1f, default, 0.5f, 5f, 0.6f, Hot, RipGlow.Ring, flat: true);
                    shake = Mathf.Max(shake, 0.25f);
                }
            }
            s.Turn = t.Turn - (arena.Hold > 0f ? 0f : spec.Way * Rules.TurnRate * spin * (1f - blend) * Rules.Dt);

            float landed = 1f;
            if (arena.Phase == Phase.Fly)
            {
                // From the launcher in a bow down to the floor, while that lifts off and is gone.
                float k = Mathf.Clamp01(arena.Age / Rules.FlySeconds), e = k * k * (3f - 2f * k) * 0.35f + k * 0.65f;
                var over = Vector3.Lerp(s.Held, at, 0.5f) + Vector3.up * 2.4f;
                at = Vector3.Lerp(Vector3.Lerp(s.Held, over, e), Vector3.Lerp(over, at, e), e);
                up = Vector3.Slerp(s.Pose * Vector3.up, up, e);
                landed = k;
            }
            s.At = at; s.Up = up;
            s.Blade.SetActive(at.y > ground.Below - 0.6f);
            var pose = Quaternion.FromToRotation(Vector3.up, up);
            float gem = t.Awake ? 2.6f + 1.4f * Mathf.Sin(time * 6f) + 3f * s.Bright : 1f;
            var edge = new Color(own.r, own.g, own.b, 0.25f + (t.Awake ? 0.45f + 0.5f * s.Bright : 0f));
            var flash = new Color(1f, 0.96f, 0.9f, Mathf.Min(0.75f, s.Flash));
            s.Blade.Pose(at, pose, Mathf.Lerp(1.12f, BladeSize, landed), s.Turn, spin, spec.Way, gem, flash, edge, dt);
            s.Blade.Launcher(arena.Phase == Phase.Fly ? Mathf.Clamp01(1f - landed * 2.2f) : 0f, 1f, 0.2f + landed * 3f, dt);

            var slant = new Vector3(-outward.x * slope, 1f, -outward.y * slope);
            float lift = 0.05f + Mathf.Max(0f, (Floor(outward * Mathf.Min(r + 1f, Ground.Edge)) + Floor(outward * Mathf.Max(0f, r - 1f))) * 0.5f - floor); // what lies flat on a floor that bends has to lie a little higher
            Trails(s, p, spin, dt);
            if (!t.Out && landed >= 1f)
            {
                // A ring on the floor in the player's own colour: whose is whose, whatever the beasts do.
                glow.Flat(new Vector3(at.x, floor + lift, at.z), slant, spec.Radius * 1.7f, RipLook.Player(p), 1f, RipGlow.Ring, 0f, 0.45f);
                Order(arena, p, held, new Vector3(at.x, floor + lift + 0.01f, at.z), slant, dt);
                Kicked(arena, p, held, floor, dt);
                Carving(arena, p, held, outward, r, dt);
            }
            // Its rim grinds along the floor when it is about to fall over.
            if (!t.Out && !held && t.Spin > 0f && t.Up <= 0f && t.Lean.magnitude > 0.24f && Random.value < dt * 60f * Mathf.InverseLerp(0.22f, 0.4f, t.Lean.magnitude))
            {
                var low = new Vector3(lean.x, 0f, lean.y).normalized;
                glow.Sparks(at + low * (spec.Radius * 0.96f) + Vector3.up * 0.05f, Vector3.Cross(Vector3.up, low) * -spec.Way, 2, 3f, 0.4f, Hot, 0.8f, 0.3f);
            }

            Creature(arena, p, held, own, dt);
            Powers(arena, p, held, own, dt);
            owns[p] = RipLook.Seen(own);
            if (s.Net > 0f)
            {
                s.Net = Mathf.MoveTowards(s.Net, 0f, dt * 1.6f);
                var gap = new Vector3(outward.x, 0f, outward.y);
                glow.Flat(gap * (Ground.Edge + 0.1f) + Vector3.up * (ground.Height(Ground.Edge) + 0.4f), gap, 1.3f, new Color(0.35f, 0.75f, 1f), Mathf.Clamp01(1.8f * s.Net), RipGlow.Shell, veil: true);
            }
        }

        /// <summary>What it does because it has been told to, as far as that shows on the blade itself.</summary>
        void Order(Arena arena, int p, bool held, Vector3 at, Vector3 slant, float dt)
        {
            var s = sides[p];
            var what = arena.Doing(p);
            if (what == Shout.None || arena.Phase != Phase.Fight) return;
            ref var t = ref arena.Tops[p];
            var c = RipLook.Of(what);
            float since = t.Said - Rules.Wind, wide = arena.Specs[p].Radius;
            switch (what)
            {
                case Shout.Attack:
                    if (arena.Revving(p) && !held)
                    {
                        // Draws back, spitting sparks behind it.
                        var from = s.At - (sides[1 - p].At - s.At).normalized * wide;
                        if (Random.value < dt * 70f) glow.Sparks(from + Vector3.up * 0.08f, (from - s.At).normalized + Vector3.up * 0.3f, 3, 5f, 0.5f, Color.Lerp(c, Hot, 0.5f), 1.1f, 0.35f);
                    }
                    glow.Flat(at, slant, wide * 2.1f, c, 1f, RipGlow.Ring, 0f, 0.1f);
                    break;
                case Shout.Counter:
                    // Closes round it until it goes off.
                    if (arena.Waiting(p)) glow.Flat(at, slant, wide * Mathf.Lerp(3.4f, 1.9f, since / Rules.CounterWait), c, 1f, RipGlow.Ring, 0f, 0.15f);
                    glow.Flat(at, slant, wide * 1.95f, c, 1f, RipGlow.Ring, 0f, 0.5f);
                    break;
                case Shout.Defend:
                    float k = Mathf.Clamp01(Mathf.Min(since, Rules.Told - since) * 7f);
                    glow.Dot(s.At + s.Up * 0.35f + (eye - s.At).normalized * 0.9f, wide * (1.75f + 0.25f * k + 0.25f * s.Struck), c, 0.65f * k, RipGlow.Shell, veil: true);
                    break;
                case Shout.Flee:
                    glow.Flat(at, slant, wide * 2.0f, c, 1f, RipGlow.Ring, 0f, 0.6f);
                    break;
            }
        }

        /// <summary>The dust behind a blade that goes fast.</summary>
        void Kicked(Arena arena, int p, bool held, float floor, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            if (held || t.Up > 0.15f || arena.Phase != Phase.Fight) return;
            float speed = t.Vel.magnitude, much = Mathf.InverseLerp(2.2f, 8f, speed);
            if (arena.Revving(p)) much = 1f;
            s.Dust += dt * (much <= 0f ? 0f : 4f + 16f * much);
            for (; s.Dust > 1f; s.Dust -= 1f)
            {
                var way = speed > 0.1f ? new Vector3(t.Vel.x, 0f, t.Vel.y) / speed : Vector3.forward;
                var spot = new Vector3(s.At.x, floor + 0.08f, s.At.z) - way * 0.55f + Vector3.Cross(Vector3.up, way) * Random.Range(-0.28f, 0.28f);
                puffs.Throw(spot, way * (speed * 0.18f) + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.4f, 1.2f), Random.Range(-0.5f, 0.5f)), (0.13f + 0.18f * much) * Random.Range(0.7f, 1.2f), 0.35f + 0.35f * much, dust);
            }
        }

        /// <summary>Up on the bank and fast: its rim cuts into the curve, and sparks run along it.</summary>
        void Carving(Arena arena, int p, bool held, Vector2 outward, float r, float dt)
        {
            ref var t = ref arena.Tops[p];
            float speed = t.Vel.magnitude, much = Mathf.InverseLerp(0.12f, 0.5f, Ground.Up(r)) * Mathf.InverseLerp(4f, 8f, speed);
            if (held || t.Up > 0.1f || arena.Phase != Phase.Fight || much <= 0f || Random.value > dt * 45f * much) return;
            var way = new Vector3(t.Vel.x, 0f, t.Vel.y) / speed;
            glow.Sparks(sides[p].At + new Vector3(outward.x, 0.45f, outward.y) * (arena.Specs[p].Radius * 0.9f), Vector3.up * 0.35f - way * 0.8f, 2 + (int)(3f * much), 2.5f + 3f * much, 0.45f, Color.Lerp(Hot, RipLook.Player(p), 0.35f), 0.9f, 0.35f);
        }

        /// <summary>Where it has been, in its player's colour.</summary>
        void Trails(Side s, int p, float spin, float dt)
        {
            var now = s.At + Vector3.up * 0.10f;
            if (s.Steps == 0) { s.Steps = 1; s.Clock = 0f; for (int i = 0; i < Trail; i++) s.Path[i] = now; }
            // Kept by time, not by frame.
            for (s.Clock += dt; s.Clock >= TrailStep; s.Clock -= TrailStep)
            {
                for (int i = Trail - 1; i > 1; i--) s.Path[i] = s.Path[i - 1];
                s.Path[1] = now;
            }
            s.Path[0] = now;
            float part = s.Clock / TrailStep, full = Mathf.Clamp01(spin * 3f);
            if (full <= 0f) return;
            float Left(int i) => i == 0 ? 1f : Mathf.Clamp01(1f - (i - 1 + part) / (Trail - 2f));
            var c = RipLook.Player(p);
            for (int i = 0; i < Trail - 1; i++)
            {
                Vector3 a = s.Path[i + 1], b = s.Path[i];
                if ((a - b).sqrMagnitude < 1e-6f) continue;
                float la = Left(i + 1), lb = Left(i);
                if (lb <= 0f) break;
                Vector3 before = i + 2 < Trail ? a - s.Path[i + 2] : b - a, after = i > 0 ? s.Path[i - 1] - b : b - a;
                if (before.sqrMagnitude < 1e-6f) before = b - a;
                glow.Strip(a, b, (b - a) + before, (b - a) + after, 0.17f * full * Mathf.Sqrt(la), 0.17f * full * Mathf.Sqrt(lb), la, lb, c);
            }
        }
    }
}
