using UnityEngine;

namespace Standing.Sim
{
    // On foot: running, sliding, diving, climbing, vaulting and being pulled along by a hook.
    public sealed partial class Duel
    {
        void Fallen(Soldier p, float dt)
        {
            p.DeadFor += dt; p.Act = Act.None; p.Tall = 0.5f; p.Fast = false;
            float k = 1f - 4f * dt;
            p.Speed.x *= k; p.Speed.z *= k; p.Speed.y -= Rules.Gravity * dt;
            Go(p, dt);
        }

        void Do(Soldier p, in Stick c, float dt)
        {
            var was = p.Held;
            p.Yaw = c.Yaw; p.Pitch = c.Pitch;
            float Down(float v, float by = 1f) => Mathf.Max(0f, v - dt * by);
            p.Cool = Down(p.Cool); p.Swap = Down(p.Swap); p.Busy = Down(p.Busy); p.Blind = Down(p.Blind); p.Mark = Down(p.Mark); p.SlideCool = Down(p.SlideCool); p.DiveCool = Down(p.DiveCool);
            p.Kick = Down(p.Kick, 7f); p.Bloom = Down(p.Bloom, 0.05f); p.Hooked = Down(p.Hooked);
            if ((p.PinnedAgo += dt) > 0.45f) p.Pinned = Down(p.Pinned, 0.5f);
            var g = p.Gun;
            Vector2 f = p.Front, want = new Vector2(f.y, -f.x) * c.Move.x + f * c.Move.y;
            float much = want.magnitude;
            if (much > 1f) { want /= much; much = 1f; }
            float speed = p.Flat.magnitude, fit = p.Fit;
            bool jump = c.Jump && !was.Jump, duck = c.Crouch && !was.Crouch;
            p.Aim = c.Aim && p.Free && p.Swap <= 0f && !(p.Load > 0f && g.Scope) && p.Healing == 0;
            p.AimFor = p.Aim ? p.AimFor + dt : 0f;
            p.Fast = c.Sprint && c.Move.y > 0.25f && !p.Aim && !p.Shield && p.Cool <= 0f && p.Holding == 0 && p.Act == Act.None && p.Healing == 0;

            if (p.Act != Act.None) Acting(p, c, ref jump, dt);
            if (p.Act == Act.None)
            {
                float top = (p.Healing > 0 ? Rules.Healing : p.Aim ? Rules.Aiming : p.Fast ? Rules.Sprint : p.Shield ? Rules.Shielded : Rules.Run) * (c.Crouch && p.Ground ? Rules.Crouched : 1f) * g.Speed * (p.Load > 0f && !p.Fast ? Rules.Loading : 1f) * fit;
                float grip = p.Ground ? much > 0.05f ? 58f : 46f : 13f;
                Vector2 d = want * top - p.Flat;
                float l = d.magnitude;
                if ((p.Ground || much > 0.05f) && l > 1e-4f && !(!p.Ground && speed > top && Vector2.Dot(d, p.Flat) > 0f))
                {
                    float q = Mathf.Min(1f, grip * dt / l);
                    p.Speed.x += d.x * q; p.Speed.z += d.y * q;
                }
                Vector2 push = much > 0.3f ? want / much : f;
                bool touch = p.WallAgo < 0.12f && -Vector2.Dot(p.Wall, push) > 0.45f;
                if (p.Ground && (duck || c.Crouch && p.Landed) && speed > 5.4f * fit && p.SlideCool <= 0f)
                {
                    float n = p.Flat.magnitude;
                    Begin(p, Act.Slide, p.Flat / n);
                    p.Pace = Mathf.Max(n, Mathf.Min(n + 3.6f * fit, 12.6f)); p.SlideCool = 1.15f;
                    Say(Ev.Slide, p.Who, p.At);
                }
                else if (c.Dive && !was.Dive && p.DiveCool <= 0f)
                {
                    Begin(p, Act.Dive, much > 0.2f ? want / much : f);
                    p.Speed = new Vector3(p.Way.x * 10.4f * fit, p.Ground ? 4.3f : Mathf.Max(p.Speed.y, 2.6f), p.Way.y * 10.4f * fit);
                    p.Ground = false; p.DiveCool = 1.1f;
                    Say(Ev.Dive, p.Who, p.At);
                }
                else if (jump)
                {
                    if (Leap(p, push)) { }
                    else if (p.Ground) Up(p, 7.2f);
                    else if (p.WallAgo < 0.2f && p.Air > 0.15f)
                    {
                        p.Speed.x = p.Wall.x * 6.6f + want.x * 2f; p.Speed.z = p.Wall.y * 6.6f + want.y * 2f;
                        p.Climb = Mathf.Max(p.Climb, 0.25f); p.WallAgo = 9f;
                        Up(p, 6.8f);
                    }
                }
                else if (touch && p.Fast && p.Ground && Ledge(p, push, 1.4f)) { }
                else if (touch && c.Jump && !Ledge(p, push, 2.35f) && p.Climb > 0.1f && (!p.Ground || p.WallTall) && Headroom(p) && Street.Inside(p.At.x - p.Wall.x * 0.4f, p.At.y + 1f, p.At.z - p.Wall.y * 0.4f, 0.5f) >= 0f) Scale(p);
            }
            p.Landed = false;
            if (p.Act != Act.Vault && p.Act != Act.Mantle && p.Act != Act.Climb)
            {
                float tall = p.Act == Act.Slide ? 0.95f : p.Act == Act.Dive ? 0.75f : p.Act == Act.Prone ? 0.7f : p.Act == Act.Hook ? 1.6f : c.Crouch && p.Ground ? Rules.Low : Rules.Tall;
                if (tall < p.Tall) p.Tall = Mathf.Max(tall, p.Tall - 9f * dt);
                else if (tall > p.Tall) { float n = Mathf.Min(tall, p.Tall + 7f * dt); if (Street.Inside(p.At.x, p.At.y + 0.01f, p.At.z, n) < 0f) p.Tall = n; }
                if (p.Act != Act.Hook || p.ActFor < 0.12f) p.Speed.y -= Rules.Gravity * dt;
                Go(p, dt);
            }
            if (Phase == Phase.Live && !p.Decoy) Arms(p, c, was, dt);
            p.Held = c;
        }

        void Begin(Soldier p, Act act, Vector2 way) { p.Act = act; p.ActFor = 0f; p.Way = way; Stop(p, 0); }

        void Up(Soldier p, float fast) { p.Speed.y = fast; p.Ground = false; Stop(p, 0); Say(Ev.Jump, p.Who, p.At); }

        void Acting(Soldier p, in Stick c, ref bool jump, float dt)
        {
            p.ActFor += dt;
            var w = p.Way;
            switch (p.Act)
            {
                case Act.Vault: case Act.Mantle:
                {
                    bool up = p.Act == Act.Mantle;
                    float u = Mathf.Min(1f, p.ActFor / p.ActLong), q = up ? Mathf.Max(0f, (u - 0.55f) / 0.45f) : u * u * (3f - 2f * u);
                    p.At.x = Mathf.Lerp(p.From.x, p.To.x, q); p.At.z = Mathf.Lerp(p.From.z, p.To.z, q);
                    p.At.y = p.Over ? u < 0.5f ? p.From.y + (p.Top - p.From.y) * Mathf.Sin(u * Mathf.PI) : p.Top + (p.To.y - p.Top) * (2f * u - 1f) * (2f * u - 1f)
                        : p.From.y + (p.Top - p.From.y) * (up ? Mathf.Min(1f, u / 0.6f) : Mathf.Sin(Mathf.Min(1f, u * 1.4f) * Mathf.PI / 2f));
                    p.Tall = 1f;
                    if (u >= 1f) { p.Act = Act.None; p.Speed = new Vector3(w.x * p.Pace, 0f, w.y * p.Pace); p.Ground = !p.Over; p.Climb = Rules.Climb; }
                    break;
                }
                case Act.Climb:
                    p.Speed = new Vector3(0f, 5.8f, 0f); p.Climb -= dt; p.Walked += dt * 5f;
                    if (Ledge(p, w, 2.35f)) { }
                    else if (Street.Inside(p.At.x, p.At.y + 0.06f, p.At.z, 1.75f) >= 0f || p.Climb <= 0f || !c.Jump || Street.Inside(p.At.x + w.x * 0.3f, p.At.y + 1f, p.At.z + w.y * 0.3f, 0.5f) < 0f) { p.Act = Act.None; p.Speed.y = 2f; }
                    else Go(p, dt);
                    break;
                case Act.Slide:
                    p.Pace -= dt * (p.ActFor < 0.25f ? 2f : 11f);
                    p.Speed.x = w.x * p.Pace; p.Speed.z = w.y * p.Pace;
                    if (jump && Leap(p, w)) { }
                    else if (jump && p.Ground) { p.Act = Act.None; Up(p, 7f); }
                    else if (p.Pace < 4f * p.Fit || p.ActFor > 0.95f || p.WallAgo < 0.03f) p.Act = Act.None;
                    break;
                case Act.Dive:
                    if (p.Ground && p.ActFor > 0.12f) { p.Act = Act.Prone; p.ActFor = 0f; p.Pace = p.Flat.magnitude; Say(Ev.Land, p.Who, p.At, f: 12f); }
                    break;
                case Act.Prone:
                    p.Pace = Mathf.Max(0f, p.Pace - 26f * dt);
                    p.Speed.x = w.x * p.Pace; p.Speed.z = w.y * p.Pace;
                    if (p.ActFor > 0.42f) p.Act = Act.None;
                    break;
                case Act.Hook:
                {
                    if (p.ActFor < 0.12f) break; // it is still on its way
                    var d = p.To - (p.At + Vector3.up * 1.3f);
                    float l = Mathf.Max(d.magnitude, 1e-6f), v = Mathf.Min(21f, 9f + (p.ActFor - 0.12f) * 60f);
                    d /= l;
                    p.Speed = d * v; p.Ground = false;
                    bool stuck = p.ActFor > 0.4f && (p.At - p.From).magnitude < v * dt * 0.25f;
                    p.From = p.At;
                    // near the end they take hold of the first edge there is; until then it pulls them on
                    var flat = new Vector2(d.x, d.z);
                    bool held = (l < 1.5f || stuck) && !jump && (Ledge(p, flat / Mathf.Max(flat.magnitude, 1e-6f), 3.3f) || Ledge(p, w / Mathf.Max(w.magnitude, 1e-6f), 3.3f));
                    if (!held && l >= 0.5f && !stuck && !jump && p.ActFor <= 2f) break;
                    p.Climb = Rules.Climb; p.Hooked = 0.5f; jump = false;
                    if (!held) { p.Act = Act.None; p.Speed = new Vector3(p.Speed.x * 0.55f, Mathf.Max(p.Speed.y * 0.4f, 0f) + 4.2f, p.Speed.z * 0.55f); }
                    break;
                }
            }
        }

        /// <summary>A jump at something: over it, on to it, or up the wall.</summary>
        bool Leap(Soldier p, Vector2 way)
        {
            if (Ledge(p, way, p.Ground ? 1.4f : 2.35f)) return true;
            if (p.Climb <= 0.15f) return false;
            Vector2 s = Mathf.Abs(way.x) > Mathf.Abs(way.y) ? new Vector2(Mathf.Sign(way.x), 0f) : new Vector2(0f, Mathf.Sign(way.y));
            if (Street.Inside(p.At.x + s.x * 0.4f, p.At.y + 0.5f, p.At.z + s.y * 0.4f, 1.6f) < 0f || Street.Inside(p.At.x + s.x * 0.4f, p.At.y + 1.5f, p.At.z + s.y * 0.4f, 0.3f) < 0f || !Headroom(p)) return false;
            p.Wall = -s; p.WallAgo = 0f;
            Scale(p);
            return true;
        }

        static bool Headroom(Soldier p) => Street.Inside(p.At.x, p.At.y + 0.3f, p.At.z, 1.9f) < 0f;

        void Scale(Soldier p) { Begin(p, Act.Climb, -p.Wall); p.Walked = 0f; p.Ground = false; Say(Ev.Climb, p.Who, p.At); }

        /// <summary>Is there an edge ahead to get over or on to, at most this far above the feet? Then they start doing it.</summary>
        bool Ledge(Soldier p, Vector2 way, float up)
        {
            bool xFirst = Mathf.Abs(way.x) >= Mathf.Abs(way.y);
            for (int k = 0; k < 2; k++)
            {
                bool x = k == 0 == xFirst;
                float along = x ? way.x : way.y;
                if (Mathf.Abs(along) <= 0.38f) continue;
                float dx = x ? Mathf.Sign(along) : 0f, dz = x ? 0f : Mathf.Sign(along), X = p.At.x + dx * (Rules.Wide + 0.3f), Z = p.At.z + dz * (Rules.Wide + 0.3f);
                if (Street.Inside(X, p.At.y + Rules.Step, Z, 1.2f, 0.3f) < 0f) continue;
                float y = p.At.y + 0.05f;
                bool free = false;
                for (int n = 0; n < 8; n++) { float t = Street.Inside(X, y, Z, 1f, 0.3f, true); if (t < 0f) { free = true; break; } y = t; }
                float d = y - p.At.y;
                if (!free || d <= Rules.Step || d > up || y > 8.5f || Street.Inside(p.At.x, p.At.y + 0.05f, p.At.z, d + 0.95f, 0.3f) >= 0f) continue; // not through what is above them
                bool over = false, on = false;
                Vector3 to = default;
                if (d <= 1.4f)
                    for (int n = 0; n < 4; n++)
                    {
                        float r = 0.95f + 0.35f * n, u = p.At.x + dx * r, v = p.At.z + dz * r;
                        if (Street.Inside(u, y, v, 1f) >= 0f) break;
                        // free all the way down: when there is a floor in between, that is where they want to be, and not under it
                        if (Street.Inside(u, p.At.y + 0.02f, v, d + 0.98f) < 0f) { over = true; to = new Vector3(u, p.At.y, v); break; }
                    }
                for (int n = 0; n < 3 && !over && !on; n++)
                {
                    float r = n == 0 ? 0.78f : n == 1 ? 0.62f : 0.9f;
                    to = new Vector3(p.At.x + dx * r, y, p.At.z + dz * r);
                    on = Street.Inside(to.x, y, to.z, 1f) < 0f;
                }
                if (!over && !on) continue;
                bool tall = d > 1.4f;
                float s = p.Flat.magnitude;
                Begin(p, tall ? Act.Mantle : Act.Vault, new Vector2(dx, dz));
                p.ActLong = tall ? 0.44f * Mathf.Max(1f, d / 2.6f) : over ? 0.3f : 0.26f;
                p.From = p.At; p.To = to; p.Top = y; p.Over = over; p.Pace = tall ? 3f : Mathf.Max(5.2f * p.Fit, s); p.WallAgo = 9f;
                Say(Ev.Vault, p.Who, p.At, n: tall ? 1 : 0);
                return true;
            }
            return false;
        }

        /// <summary>Moves them on, in steps too short to go through anything.</summary>
        void Go(Soldier p, float dt)
        {
            p.WallAgo += dt;
            int n = Mathf.Clamp(Mathf.CeilToInt(p.Speed.magnitude * dt / 0.12f), 1, 5);
            for (int i = 0; i < n; i++) Move(p, dt / n);
            if (!p.Ground) p.Air += dt;
            else if (p.Act == Act.None) { float s = p.Flat.magnitude; p.Walked += s * dt / (1.5f + s * 0.09f); }
        }

        void Move(Soldier p, float dt)
        {
            bool was = p.Ground;
            for (int k = 0; k < 3; k += 2)
            {
                float d = p.Speed[k] * dt;
                if (d == 0f) continue;
                var n = p.At;
                n[k] += d;
                float t = Street.Inside(n.x, p.At.y + 0.001f, n.z, p.Tall);
                if (t < 0f) p.At = n;
                else if (t > p.At.y && t - p.At.y <= (p.Ground ? Rules.Step : 0.3f) && Street.Inside(n.x, t, n.z, p.Tall) < 0f) { n.y = t; p.At = n; } // a step, or an edge that a jump just reaches
                else
                {
                    p.Wall = k == 0 ? new Vector2(-Mathf.Sign(d), 0f) : new Vector2(0f, -Mathf.Sign(d));
                    p.WallAgo = 0f; p.WallTall = t - p.At.y > 1.4f;
                    p.Speed[k] = 0f;
                }
            }
            float y = p.At.y + p.Speed.y * dt - (p.Ground ? 0.002f : 0f); // what they stand on has to be felt
            if (p.Speed.y > 0f)
            {
                if (Street.Inside(p.At.x, y, p.At.z, p.Tall) >= 0f) p.Speed.y = 0f; else p.At.y = y;
                p.Ground = false;
                return;
            }
            float on = -1f, floor = Street.Inside(p.At.x, y, p.At.z, p.Tall);
            if (floor >= 0f && floor <= p.At.y + 0.06f) on = floor;
            else if (y <= 0f) on = 0f;
            else if (was && p.Act != Act.Hook)
            {
                float q = Street.Inside(p.At.x, p.At.y - Rules.Step, p.At.z, Rules.Step - 0.002f); // the highest: a thin floor may lie on top of a wall
                if (q >= 0f && q <= p.At.y) on = q; else if (p.At.y <= Rules.Step) on = 0f;
            }
            if (on >= 0f)
            {
                if (!was) { p.Landed = true; if (p.Speed.y < -3f) Say(Ev.Land, p.Who, p.At, f: -p.Speed.y); }
                p.At.y = on; p.Speed.y = 0f; p.Ground = true; p.Climb = Rules.Climb; p.Air = 0f;
            }
            else if (floor < 0f) { p.At.y = y; p.Ground = false; }
            else p.Speed.y = 0f;
        }
    }
}
