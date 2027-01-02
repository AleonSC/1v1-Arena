using UnityEngine;

namespace Fair.Sim
{
    /// <summary>Somebody to play against. skill: 0 to 1.</summary>
    public sealed class Brain
    {
        readonly float skill;
        uint dice;
        float yaw, pitch, wait, wobble, seen, itch;
        Vector2 off, speed;
        int aimed = -1, last = -1;
        bool jumped, pulled;
        /// <summary>How long until it draws at the hammer.</summary>
        float? draw;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = (uint)seed * 2654435761u + 7u; itch = 6f; }
        float Roll() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 16777216f; }
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var p = g.P[who];
            var s = new Stick();
            itch -= dt; wobble -= dt; wait -= dt;
            bool shooting = g.Faces(p) && p.Steady;
            if (last != (int)p.Act * 10 + g.At) { last = (int)p.Act * 10 + g.At; aimed = -1; yaw = p.Yaw; pitch = p.Pitch; speed = Vector2.zero; }
            if (shooting) Shoot(g, p, ref s, dt);
            else { Look(0f, p.Act == Act.Climb ? 14f : 0f, 90f, dt); Pass(g, p, ref s); }
            switch (p.Act)
            {
                case Act.Foot: case Act.Air: case Act.Sag: Walk(g, p, ref s); break;
                case Act.Ride: Sail(g, p, ref s); break;
                case Act.Climb: Rise(g, p, ref s); break;
            }
            // A good shove now and then
            var d = g.Other(p).Pos - p.Pos;
            if (itch < 0f && p.Rest <= 0f && (p.Act == Act.Booth || p.Act == Act.Perch && g.Other(p).Act == Act.Perch || new Vector2(d.x, d.z).magnitude < 1.5f && Mathf.Abs(d.y) < 1f)) { s.Shove = true; itch = By(14f, 6f) * (0.7f + 0.8f * Roll()); }
            s.Yaw = yaw; s.Pitch = pitch;
            if (jumped) s.Jump = s.Jump && (p.Act == Act.Air || p.Act == Act.Sag) && g.Stop == Stop.Clowns; // let go in between
            jumped = s.Jump;
            return s;
        }

        void Look(float toYaw, float toPitch, float fast, float dt)
        {
            // Quickly there, and then not quite still
            Vector2 at = new Vector2(yaw, pitch), to = new Vector2(toYaw, toPitch), d = to - at;
            var want = Vector2.ClampMagnitude(d * 9f, fast);
            speed = Vector2.MoveTowards(speed, want, fast * 10f * dt);
            at += speed * dt;
            yaw = at.x; pitch = at.y;
        }

        // ---------------------------------------------------------------- shooting

        void Shoot(Game g, Toon p, ref Stick s, float dt)
        {
            if (g.Stop == Stop.Hammer)
            {
                draw = (draw ?? By(1.1f, 0.25f) * (0.7f + 0.6f * Roll())) - dt;
                g.Angles(p, Track.Pad, out float y, out float up);
                Look(y, up, By(60f, 170f), dt);
                bool there = new Vector2(yaw + p.Kick.x - y, pitch + p.Kick.y - up).magnitude < 3f;
                s.Fire = pulled = there && draw < 0f && !pulled && p.Loaded && p.Cool <= 0f;
                return;
            }
            bool good = aimed >= 0 && Where(g, aimed, out _, out _);
            if (!good || aimed < 200 && seen > 3f) Pick(g, p);
            seen += dt;
            if (aimed < 0 || !Where(g, aimed, out var at, out float size)) { Look(0f, p.Act == Act.Perch ? 0f : 4f, 40f, dt); pulled = false; return; }
            g.Angles(p, at, out float toYaw, out float toPitch);
            if (wobble < 0f) { wobble = 0.25f + 0.3f * Roll(); off = new Vector2(Roll() - 0.5f, Roll() - 0.5f) * By(6.4f, 1.3f); }
            Look(toYaw + off.x, toPitch + off.y, By(36f, 170f), dt);
            float round = size / Mathf.Max(1f, (at - g.Eye(p)).magnitude) * Mathf.Rad2Deg;
            bool on = new Vector2(yaw + p.Kick.x - toYaw, pitch + p.Kick.y - toPitch).magnitude < round * By(2.1f, 0.9f);
            bool fire = on && wait < 0f && p.Loaded && p.Cool <= 0f && !pulled;
            if (fire) wait = By(1.05f, 0.08f) * (0.7f + 0.6f * Roll());
            s.Fire = fire; pulled = fire;
            // No use going on with one in it
            s.Reload = p.Ammo <= 1 && aimed < 0;
        }

        /// <summary>0: the main ones, 100: ghosts, 200: the hat.</summary>
        static bool Where(Game g, int n, out Vector3 at, out float size)
        {
            at = Vector3.zero; size = 0f;
            if (n >= 200) { at = g.HatAt + Vector3.up * 0.13f; size = 0.25f; return g.Peek.State == 2; }
            if (n >= 100) { var h = g.Ghosts[n - 100]; at = h.At; size = Ghost.Radius; return h.On && h.T > Ghost.Safe; }
            if (!g.Spot(n, out at, out size)) return false;
            if (g.Stop == Stop.Hoop) size = Track.Circles[1];
            return g.Open(n);
        }

        void Pick(Game g, Toon p)
        {
            float best = float.MinValue; aimed = -1; seen = 0f;
            void Try(int n, float worth)
            {
                if (!Where(g, n, out var at, out float size)) return;
                g.Angles(p, at, out float y, out float up);
                if (p.Act == Act.Perch && new Vector2(y, up).magnitude > 12f) return; // the ring is in the way
                float score = worth - new Vector2(y - yaw, up - pitch).magnitude * By(1.6f, 0.9f) + Roll() * By(26f, 10f);
                if (score > best) { best = score; aimed = n; }
            }
            for (int i = 0; i < Game.Most; i++)
            {
                float worth = 10f;
                if (g.Stop == Stop.Balloons) worth = g.Main[i].Who == p.Who ? 30f : g.Main[i].Who >= 0 ? By(10f, 18f) : 10f;
                if (g.Stop == Stop.Cups) { Game.Cup(i, out _, out int row, out int place, out int wide); worth = 34f - 10f * row - (place == 0 || place == wide - 1 ? 6f : 0f); }
                if (g.Stop == Stop.Clowns) worth = 10f + 6f * g.Main[i].N;
                if (g.Stop == Stop.Holes) worth = Rules.Holes[i % Track.Each] * By(0.4f, 0.8f);
                Try(i, worth);
            }
            if (g.Stop == Stop.Balloons) { for (int i = 0; i < Game.Souls; i++) Try(100 + i, By(-6f, 14f)); if (Roll() < By(0.3f, 0.9f)) Try(200, 60f); }
        }

        /// <summary>On the way: whatever flies past, if it's easy.</summary>
        void Pass(Game g, Toon p, ref Stick s)
        {
            pulled = false;
            if (!p.Steady || !p.Loaded || p.Act == Act.Climb) return;
            int near = -1; float best = 15f;
            for (int i = 0; i < Track.Strays; i++)
            {
                if (g.Strays[i].State != 1) continue;
                var at = Track.Stray(g.At, i, g.Since);
                float far = (at - p.Pos).magnitude;
                if (at.z < p.Pos.z + 2.5f || far > best) continue;
                best = far; near = i;
            }
            if (near < 0 || skill < 0.15f) return;
            var to = Track.Stray(g.At, near, g.Since);
            g.Angles(p, to, out float y, out float up);
            if (Mathf.Abs(y) > 24f) return;
            Look(y + off.x * 0.7f, up + off.y * 0.7f, By(60f, 170f), Rules.Frame);
            if (wait < 0f && new Vector2(yaw - y, pitch - up).magnitude < Track.StraySize(g.At) / best * Mathf.Rad2Deg * 1.2f) { s.Fire = true; wait = By(1.1f, 0.35f); }
        }

        // ---------------------------------------------------------------- getting about

        /// <summary>To walk that way, whichever way they look.</summary>
        void Head(Toon p, ref Stick s, Vector3 to)
        {
            to.y = 0f;
            var v = Quaternion.Euler(0f, -p.Yaw, 0f) * (to.sqrMagnitude > 1f ? to.normalized : to);
            s.Move = new Vector2(v.x, v.z);
        }

        void Walk(Game g, Toon p, ref Stick s)
        {
            if (g.There[p.Who])
            {
                // Room to shoot, each on their own side
                float gate = g.Stop == Stop.Hoop ? p.Pos.z : Track.Gate[g.At], mine = p.Who == 0 ? -1.15f : 1.15f;
                var to = new Vector3(mine - p.Pos.x, 0f, gate - 0.5f - p.Pos.z);
                if (to.magnitude > 0.35f) Head(p, ref s, to * 1.5f);
                return;
            }
            float slow = By(0.8f, 1f);
            switch (g.Stop)
            {
                case Stop.Cups:
                {
                    if (p.Pos.z < 2f) { Head(p, ref s, new Vector3(-p.Pos.x * 0.2f, 0f, 1f)); s.Jump = p.Pos.z < -0.7f && p.Pos.z > -1.6f && skill > 0.35f; return; }
                    // Round whoever comes, or over them
                    float x = 0f;
                    for (int i = 0; i < Track.People; i++)
                    {
                        var at = Track.Person(i, g.Since + 0.25f, out _);
                        float ahead = at.z - p.Pos.z, side = at.x - p.Pos.x;
                        if (ahead < -0.4f || ahead > 4.5f || Mathf.Abs(side) > 1.3f) continue;
                        x -= (side >= 0f ? 1f : -1f) * (1.3f - Mathf.Abs(side)) * (1.4f - ahead / 4.5f);
                        if (p.Act == Act.Foot && ahead > 2.3f && ahead < 3.3f && Mathf.Abs(side) < 0.45f && Roll() < By(0.02f, 0.35f)) s.Jump = true;
                    }
                    if (p.Act == Act.Air) { x = 0f; float near = 9f; for (int i = 0; i < Track.People; i++) { var at = Track.Person(i, g.Since, out _); float d = Mathf.Abs(at.x - p.Pos.x) + Mathf.Abs(at.z - p.Pos.z - 0.6f); if (d < near) { near = d; x = at.x - p.Pos.x; } } }
                    Head(p, ref s, new Vector3(Mathf.Clamp(x - p.Pos.x * 0.08f, -0.8f, 0.8f), 0f, 1f) * slow);
                    return;
                }
                case Stop.Clowns:
                {
                    if (p.Pos.z < 47.8f && p.Pos.y < 1f) { Head(p, ref s, new Vector3(-p.Pos.x * 0.3f, 0f, 1f)); s.Jump = p.Act == Act.Foot && p.Pos.z > 42.2f && p.Pos.z < 43f; return; }
                    // The next roof, or this one until there's enough height
                    int next = -1; float far = 99f;
                    for (int i = 0; i < Track.Tents.Length; i++)
                    {
                        var t = Track.Tents[i];
                        if (t.Z < Track.Tents[p.Home].Z + 3f) continue;
                        float d = new Vector2(t.X - p.Pos.x, (t.Z - p.Pos.z) * 1.0f).magnitude + (p.Who == 0 ? t.X : -t.X) * 0.12f;
                        if (d < far) { far = d; next = i; }
                    }
                    var home = Track.Tents[p.Home];
                    Vector3 to = next < 0 ? new Vector3(p.Who == 0 ? -1.2f : 1.2f, 0f, Track.StageFrom + 1.2f) : new Vector3(Track.Tents[next].X, 0f, Track.Tents[next].Z);
                    bool go = p.Act == Act.Sag || p.Vel.y > 7.5f || p.Vel.y < 9.9f && Flat(p.Pos - new Vector3(home.X, 0f, home.Z)) > home.R * 0.55f || p.Jumped && p.T > 0.05f && lofty;
                    if (p.Vel.y > 9f) lofty = true; else if (p.Vel.y < -8.5f || p.Act == Act.Foot) lofty = false;
                    var way = go ? to - p.Pos : new Vector3(home.X, 0f, home.Z) - p.Pos;
                    // Brake over the middle of it
                    way -= new Vector3(p.Vel.x, 0f, p.Vel.z) * 0.22f;
                    Head(p, ref s, way * 1.6f);
                    s.Jump = true;
                    return;
                }
                case Stop.Hoop: Head(p, ref s, new Vector3((p.Who == 0 ? -1f : 1f) - p.Pos.x, 0f, 5f)); return;
                default: Head(p, ref s, new Vector3(((p.Who == 0 ? -1.3f : 1.3f) - p.Pos.x) * 0.3f, 0f, 1f) * slow); return;
            }
        }
        bool lofty;
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void Sail(Game g, Toon p, ref Stick s)
        {
            float x = -p.Pos.x * 0.05f, sees = By(5f, 9.5f);
            foreach (var t in Track.Things)
            {
                float ahead = t.Z - p.Pos.z, side = t.X - p.Pos.x;
                if (ahead < -0.6f || ahead > sees) continue;
                if (t.Kind == Track.Junk.Ramp) { if (Mathf.Abs(side) < 2.4f) x += side * 0.8f; continue; }
                float room = t.W + 0.95f - Mathf.Abs(side);
                if (room < 0f) continue;
                if (t.Kind == Track.Junk.Log) { if (ahead < 2.7f && ahead > 1.4f && Roll() < By(0.12f, 0.8f)) s.Jump = true; continue; }
                float away = side >= 0f ? -1f : 1f;
                if (Mathf.Abs(p.Pos.x + away * room) > 4.6f) away = -away;
                x += away * (0.5f + room) * (1.5f - ahead / sees);
            }
            var v = new Vector2(Mathf.Clamp(x, -1f, 1f), By(0.2f, 1f));
            s.Move = v;
        }

        void Rise(Game g, Toon p, ref Stick s)
        {
            float x = 0f;
            for (int i = 0; i < Track.Prizes; i++)
            {
                if (!Track.Prize(i, g.Since, out var at)) continue;
                float above = at.y - p.Pos.y - 0.9f, side = at.x - p.Pos.x;
                if (above < -0.3f || above > By(2.5f, 5f) || Mathf.Abs(side) > 0.9f) continue;
                float away = side >= 0f ? -1f : 1f;
                if (Mathf.Abs(p.Pos.x + away) > 2.6f) away = -away;
                x += away;
            }
            s.Move = new Vector2(Mathf.Clamp(x, -1f, 1f), By(0.75f, 1f));
            s.Jump = p.Lunged > Rules.LungeRest + By(1.2f, 0.05f) && Mathf.Abs(x) < 0.1f;
        }
    }
}
