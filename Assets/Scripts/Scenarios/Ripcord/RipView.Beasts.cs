using Rip.Sim;
using UnityEngine;

namespace Rip
{
    // The beasts: how they stand over their blades, act out what is shouted, and use their powers.
    public sealed partial class RipView
    {
        void Wake(Arena arena, int p)
        {
            var s = sides[p];
            waking = 0f; woken = p; s.There = 0.001f; s.BeastAt = s.At + Vector3.up * 0.7f; flash = 0.35f;
            var own = RipLook.Of(arena.Of(p));
            tone = Color.Lerp(new Color(0.55f, 0.6f, 0.75f), own, 0.45f);
            glow.Mote(s.At + Vector3.up * 0.25f, default, 0.4f, 7f, 0.7f, own, RipGlow.Ring, flat: true);
            glow.Mote(s.At + Vector3.up * 0.4f, default, 0.4f, 5f, 0.5f, Color.white, RipGlow.Ring, flat: true);
            puffs.Burst(s.At + Vector3.up * 0.1f, 12, 3.6f, 0.36f, 1.2f, dust, 0.6f);
            for (int i = 0; i < 30; i++)
            {
                float a = i / 30f * 6.2832f;
                glow.Mote(s.At + new Vector3(Mathf.Cos(a) * 0.7f, 0.1f, Mathf.Sin(a) * 0.7f), new Vector3(Mathf.Cos(a) * 0.6f, Random.Range(1.4f, 4.4f), Mathf.Sin(a) * 0.6f), Random.Range(0.03f, 0.07f), 0f, Random.Range(0.8f, 1.5f), own, RipGlow.Speck, 0f, 0.6f);
            }
        }

        void Use(Arena arena, int p)
        {
            var s = sides[p];
            var beast = arena.Of(p);
            var c = RipLook.Of(beast);
            s.Power = 0f; s.Bright = 1f; flash = Mathf.Max(flash, 0.25f);
            struckAt = s.At + Vector3.up; struck = Mathf.Max(struck, 0.8f); struckColor = c;
            var foot = s.At + Vector3.up * 0.2f;
            glow.Mote(foot, default, 0.5f, 6f, 0.45f, c, RipGlow.Ring, flat: true);
            switch (beast)
            {
                case Beast.Mammoth: shake = Mathf.Max(shake, 0.36f); puffs.Burst(foot, 16, 6f, 0.5f, 1f, dust, 1.4f); break;
                case Beast.Stag:
                    glow.Mote(foot, Vector3.up * 1.6f, 0.9f, 0.8f, 0.9f, c, RipGlow.Ring, flat: true);
                    for (int i = 0; i < 26; i++)
                    {
                        float a = Random.value * 6.2832f, r = Random.Range(0.2f, 0.9f);
                        glow.Mote(s.At + new Vector3(Mathf.Cos(a) * r, Random.Range(0f, 0.4f), Mathf.Sin(a) * r), new Vector3(-Mathf.Sin(a), Random.Range(0.8f, 2.6f), Mathf.Cos(a)), i % 3 == 0 ? Random.Range(0.14f, 0.28f) : Random.Range(0.03f, 0.07f), 0f, Random.Range(0.6f, 1.2f), c, i % 3 == 0 ? RipGlow.Glint : RipGlow.Speck);
                    }
                    break;
                case Beast.Phoenix: case Beast.Wyvern: puffs.Burst(foot, 9, 4.5f, 0.32f, 0.7f, dust); break;
            }
        }

        void Reached(Arena arena, int p, Vector3 at)
        {
            var s = sides[p];
            var c = RipLook.Of(arena.Of(1 - p));
            s.Flash = Mathf.Max(s.Flash, 0.35f);
            at.y += 0.3f;
            glow.Sparks(at, (sides[p].At - sides[1 - p].At).normalized, 20, 6f, 0.6f, Color.Lerp(c, Color.white, 0.3f), 1.3f, 0.45f);
            glow.Mote(at + (eye - at).normalized * 0.7f, default, 0.9f, 0.5f, 0.16f, c, RipGlow.Star);
        }

        void Creature(Arena arena, int p, bool held, Color own, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            if (!t.Awake) { s.There = 0f; s.Beast.Hide(); return; }
            var beast = arena.Of(p);
            var rival = sides[1 - p].At;
            bool lost = arena.Phase == Phase.Over && arena.Winner != p;
            s.There = Mathf.MoveTowards(s.There, lost ? 0f : 1f, dt * (lost ? 1.4f : 0.95f));

            float since = t.SincePower, size = 0.82f, high = 0.95f, pace = 1f, reach = 1f;
            var way = rival - s.At; way.y = 0f;
            if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
            way.Normalize();
            var tilt = Quaternion.identity;
            var off = Vector3.zero;
            bool fights = arena.Phase == Phase.Fight, busy = fights && since >= 0f;
            float called = arena.Called(p) ? 1f - Mathf.Clamp01(arena.Hold / Rules.CallHold) : 0f; // rears up while its name is shouted

            // What its player shouts, it acts out.
            var told = arena.Doing(p);
            var go = way;
            if (told == Shout.Attack) { bool rev = arena.Revving(p); tilt = Quaternion.Euler(rev ? -16f : 20f, 0f, rev ? 0f : -8f); off = way * (rev ? -0.45f : 0.35f); high += rev ? 0.12f : 0.2f; pace = rev ? 1.4f : 2.2f; reach = 1.25f; }
            else if (told == Shout.Counter) { bool wait = arena.Waiting(p); tilt = Quaternion.Euler(wait ? 9f : 16f, 0f, 0f); high -= wait ? 0.12f : 0f; off = way * (wait ? -0.3f : 0.3f); pace = wait ? 0.45f : 2f; }
            else if (told == Shout.Defend) { tilt = Quaternion.Euler(-13f, 0f, 0f); high -= 0.14f; off = way * -0.45f; pace = 0.7f; reach = 0.8f; }
            else if (told == Shout.Flee)
            {
                if (t.Vel.sqrMagnitude > 0.5f) go = Vector3.Slerp(way, new Vector3(t.Vel.x, 0f, t.Vel.y).normalized, 0.85f);
                tilt = Quaternion.Euler(14f, 0f, 10f); pace = 2f; reach = 1.15f;
            }

            switch (beast)
            {
                case Beast.Phoenix:
                    size = 0.88f;
                    if (busy && since < Rules.GustTime + 0.25f) { float k = Mathf.Sin(Mathf.Clamp01(since / (Rules.GustTime + 0.25f)) * Mathf.PI); pace = 1f + 3.2f * k; reach = 1f + 0.35f * k; tilt = Quaternion.Euler(-28f * k, 0f, 0f); high += 0.45f * k; }
                    break;
                case Beast.Wyvern:
                    if (busy && since < Rules.DiveTime) { float k = Mathf.Sin(Mathf.Clamp01(since / Rules.DiveTime) * Mathf.PI); off = way * (1.2f * k); high -= 0.45f * k; tilt = Quaternion.Euler(24f * k, 0f, 0f); pace = 1f + 1.6f * k; }
                    break;
                case Beast.Tortoise:
                    high -= 0.23f; size = 0.78f;
                    if (busy && since < Rules.ShellTime) { float k = Mathf.Clamp01(Mathf.Min(since, Rules.ShellTime - since) * 6f); high -= 0.30f * k; size += 0.10f * k; reach = 1f - 0.8f * k; off *= 1f - k; }
                    break;
                case Beast.Stag:
                    high -= 0.25f; size = 0.78f;
                    if (busy && since < 0.9f) { float k = Mathf.Sin(since / 0.9f * Mathf.PI); tilt = Quaternion.Euler(-34f * k, 0f, 0f); high += 0.3f * k; }
                    break;
                case Beast.Mammoth:
                    high -= 0.29f; size = 0.84f;
                    // Has reared up, and comes down with the stamp.
                    if (busy && since < 0.3f) high -= 0.2f * Mathf.Sin(since / 0.3f * Mathf.PI);
                    break;
                default:
                    high -= 0.25f; size = 0.88f;
                    if (busy && since < Rules.WhirlTime) { float k = Mathf.Clamp01(Mathf.Min(since, Rules.WhirlTime - since) * 4f); high -= 0.12f * k; pace = 1f + 2.4f * k; reach = 1f + 0.3f * k; tilt = Quaternion.Euler(0f, since * 260f * k, 0f); off = Vector3.zero; }
                    break;
            }
            if (called > 0f) { float k = Ease(called * 2.2f); high += (beast == Beast.Mammoth ? 0.65f : 0.4f) * k; tilt = Quaternion.Euler(-24f * k, 0f, 0f); reach = 1.3f; pace = 2.4f; off = Vector3.zero; }
            if (arena.Phase == Phase.Over && !lost) { pace = 1.6f; high += 0.15f; tilt = Quaternion.Euler(-10f, 0f, 0f); }

            float come = Ease(s.There);
            var spot = s.At + off + Vector3.up * (high * BladeSize * come + 0.06f * Mathf.Sin(time * 2.1f + p * 2f));
            s.BeastAt = held && woken == p ? spot : Vector3.Lerp(s.BeastAt, spot, Toward(12f, dt));
            if (held && woken == p)
            {
                // It rises with its face to the camera, turned a little to the rival.
                Vector3 us = eye - s.At, them = rival - s.At;
                us.y = them.y = 0f;
                if (us.sqrMagnitude > 0.01f) go = Quaternion.Euler(0f, Vector3.Cross(us, them).y > 0f ? 38f : -38f, 0f) * us;
            }
            s.Facing = Quaternion.Slerp(s.Facing, Quaternion.LookRotation(go), Toward(held ? 20f : 5f, dt));
            s.Pose = Quaternion.Slerp(s.Pose, tilt, Toward(9f, dt));
            s.Beast.Pose(beast, s.BeastAt, s.Facing * s.Pose, BeastSize * size * Mathf.Lerp(0.5f, 1f, come), s.There, 1f + 0.7f * s.Bright, pace, reach, dt);
            // Bits of it come loose: embers rise, snow falls, bubbles wobble up.
            if (!held && !lost && s.There > 0.9f && Random.value < dt * (8f + 30f * s.Bright))
            {
                var from = s.BeastAt + s.Facing * new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 1.4f), Random.Range(-0.8f, 0.8f)) * (size * BeastSize);
                float rise = beast switch { Beast.Phoenix => 0.9f, Beast.Mammoth => -0.45f, Beast.Octopus => 0.45f, _ => 0.2f };
                bool bubble = beast == Beast.Octopus;
                glow.Mote(from, new Vector3(Random.Range(-0.25f, 0.25f), rise, Random.Range(-0.25f, 0.25f)), bubble ? Random.Range(0.04f, 0.09f) : Random.Range(0.02f, 0.045f), 0f, Random.Range(0.7f, 1.4f), Color.Lerp(own, Color.white, Random.value * 0.3f), bubble ? RipGlow.Ring : RipGlow.Speck, drag: 0.5f);
            }
        }

        void Powers(Arena arena, int p, bool held, Color own, float dt)
        {
            var s = sides[p];
            ref var t = ref arena.Tops[p];
            var rival = sides[1 - p].At;
            var way = rival - s.At; way.y = 0f; way.Normalize();
            waves[p] = pools[p] = default;
            var pale = Color.Lerp(own, Color.white, 0.4f);
            if (arena.Blowing(p) && !held)
            {
                // Fronts, one after the other, and bits of air rushing along with them.
                float since = t.SincePower;
                for (int i = 0; i < 4; i++)
                {
                    float k = (since - i * 0.13f) / 0.55f;
                    if (k <= 0f || k >= 1f) continue;
                    var spot = s.At + way * (0.6f + 8f * k);
                    spot.y = Mathf.Lerp(s.At.y + 0.9f, Floor(new Vector2(spot.x, spot.z)) + 0.5f, Mathf.Clamp01(k * 2f));
                    glow.Front(spot, way, Vector3.up, 1.2f + 2.2f * k, i % 2 == 0 ? Color.white : pale, Mathf.Clamp01(1.6f * Mathf.Sin(k * Mathf.PI)), i * 0.37f + p);
                }
                if (Random.value < dt * 80f)
                {
                    var side = Vector3.Cross(Vector3.up, way);
                    var from = s.At + side * Random.Range(-1.3f, 1.3f) + Vector3.up * Random.Range(0.3f, 1.6f);
                    glow.Sparks(from, way, 1, 16f, 0.05f, pale, 1f, 0.6f);
                    puffs.Throw(new Vector3(from.x, s.At.y + 0.1f, from.z), way * 7f + Vector3.up * 0.5f, Random.Range(0.14f, 0.26f), 0.6f, dust);
                }
            }
            if (arena.Diving(p) && !held && Random.value < dt * 90f)
                glow.Mote(s.At + Random.insideUnitSphere * 0.5f + Vector3.up * 0.4f, new Vector3(t.Vel.x, 0f, t.Vel.y) * 0.2f, Random.Range(0.05f, 0.11f), -0.05f, 0.4f, own);
            if (arena.Shelled(p))
            {
                float k = Mathf.Clamp01(Mathf.Min(t.SincePower, Rules.ShellTime - t.SincePower) * 7f);
                glow.Dot(s.At + s.Up * 0.35f + (eye - s.At).normalized * 0.9f, 1.35f * (0.8f + 0.2f * k) + 0.14f * s.Struck, own, k * Mathf.Clamp01(0.75f + s.Struck), RipGlow.Shell, veil: true);
            }
            float q = arena.Quake(p);
            if (q >= 0f) waves[p] = new Vector4(s.At.x, s.At.z, Mathf.Max(0.05f, q), 1.1f * Mathf.Clamp01((Rules.QuakeReach - q) * 0.7f));
            float swirl = arena.Whirling(p) ? Mathf.Clamp01(Mathf.Min(t.SincePower, Rules.WhirlTime - t.SincePower) * 3.5f) : 0f;
            if (swirl > 0f)
            {
                stirred[p] = Mathf.Repeat(stirred[p] + dt * 9f, 628.318f);
                pools[p] = new Vector4(s.At.x, s.At.z, swirl, stirred[p]);
                // What it drinks.
                if (!held && Random.value < dt * 45f)
                    glow.Mote(rival + Vector3.up * 0.35f + Random.insideUnitSphere * 0.3f, -way * Random.Range(3f, 5f) + Vector3.up * Random.Range(0.5f, 1.4f), Random.Range(0.03f, 0.07f), 0f, 0.7f, own);
            }
        }
    }
}
