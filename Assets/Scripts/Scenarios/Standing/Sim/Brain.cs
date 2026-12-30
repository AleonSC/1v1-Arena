using System.Collections.Generic;
using UnityEngine;

namespace Standing.Sim
{
    /// <summary>The computer's soldier. It plays with the same controls as anybody, and only knows what it has seen or heard.</summary>
    public sealed class Brain
    {
        readonly float skill, react, miss, turn, settle, trick, fire;
        readonly System.Random dice;
        readonly List<Paths.Step> path = new List<Paths.Step>();
        readonly Part[] parts = new Part[3];

        Kit kit;
        float wait;
        int round = -1, heard;

        // what it knows
        Soldier sees;
        Vector3 there, moving;
        bool knows;
        float look, seen, ago;
        // what it wants
        float yaw, pitch, plan, side, sideFor, cut, pin, stuck, off, fails, roam;
        Vector2 wrong, taste;
        Vector3 last, spot, cover;
        bool slides, hides;
        // a gadget it is using: hold it, look there, let go
        int job; float jobFor, jobYaw, jobPitch, next;
        // presses that go on for a moment
        float jump, crouch, dive, melee, reload, a, b, shot;
        // a medkit
        int heal; float rest, hidden, brave;

        float R() => (float)dice.NextDouble();
        float R(float low, float high) => Mathf.Lerp(low, high, R());

        /// <param name="skill">0 to 1.</param>
        public Brain(float skill, int seed)
        {
            this.skill = skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            float Of(float easy, float normal, float hard) => skill < 0.5f ? Mathf.Lerp(easy, normal, skill * 2f) : Mathf.Lerp(normal, hard, skill * 2f - 1f);
            react = Of(0.7f, 0.42f, 0.22f); miss = Of(6.4f, 4.6f, 2.2f); turn = Of(240f, 400f, 630f); settle = Of(0.7f, 1.1f, 2.2f); trick = Of(0.35f, 0.65f, 1f); fire = Of(0.4f, 0.62f, 1f);
            Choose();
            wait = R(1.5f, 4f);
        }

        /// <summary>Two guns and two gadgets. A medkit more often than not.</summary>
        void Choose()
        {
            kit = new Kit { Main = dice.Next(3), Side = dice.Next(3) };
            int n = Rules.Gadgets.Length;
            kit.A = R() < 0.6f ? (int)GadgetId.Medkit : dice.Next(n);
            do kit.B = dice.Next(n); while (kit.B == kit.A);
        }

        void Reset(Soldier p)
        {
            path.Clear(); sees = null; knows = false; look = seen = plan = sideFor = cut = pin = stuck = off = fails = roam = 0f; ago = 99f; yaw = p.Yaw; pitch = 0f; side = 1f; slides = hides = false;
            job = 0; next = R(2f, 5f); jump = crouch = dive = melee = reload = a = b = shot = 0f; heal = 0; rest = hidden = brave = 0f; spot = p.At; last = p.At;
            taste = new Vector2(R(0f, 6f), R(0f, 6f));
        }

        void Hear(Vector3 at, float sure = 1f)
        {
            if (sees != null) return;
            there = at + new Vector3(R(-2.5f, 2.5f), 0f, R(-2.5f, 2.5f)) / sure; moving = default; knows = true; ago = 0f; plan = 0f;
        }

        static int Has(Soldier p, GadgetId id) { for (int i = 0; i < 2; i++) if (p.Pouch[i].Id == id && p.Pouch[i].Left > 0 && p.Pouch[i].Cool <= 0f) return i; return -1; }

        void Tap(int pouch, float time = 0.05f) { if (pouch == 0) a = time; else b = time; }

        public Stick Think(Duel g, int who)
        {
            const float dt = Rules.Frame;
            Soldier p = g.P[who], q = g.P[1 - who];
            if (g.Phase == Phase.Kit)
            {
                wait -= dt;
                return Stick.Unpack(new Stick { Choosing = true, Kit = kit, Ready = wait <= 0f }.Pack());
            }
            if (round != 1) { round = 1; Reset(p); heard = g.Moments.Count; }
            var c = new Stick { Yaw = yaw, Pitch = pitch };
            if (g.Phase != Phase.Live || p.Dead || q.Dead) return Stick.Unpack(c.Pack());

            for (heard = Mathf.Max(heard, g.Moments.Count - g.Moments.Kept); heard < g.Moments.Count; heard++)
            {
                var e = g.Moments[heard];
                if (e.Kind == Ev.Shot && e.Who != who) { Duel.Shot(e.N, out var gun, out _, out _, out _); if (Rules.Guns[(int)gun].Loud > 0f) Hear(e.At, Rules.Guns[(int)gun].Loud); }
                else if (e.Kind == Ev.Hurt && e.Who == who) { Hear(e.At, 2f); rest = Mathf.Max(rest, 0.8f); }
            }
            ago += dt; next -= dt; sideFor -= dt; plan -= dt; rest -= dt;

            // ---- eyes
            if ((look -= dt) <= 0f)
            {
                look = 0.07f;
                Soldier best = null; float bd = 1e9f;
                if (p.Blind < 0.7f)
                    for (int i = -1; i < g.Decoys.Count; i++)
                    {
                        var f = i < 0 ? q : g.Decoys[i];
                        if (f.Dead || i >= 0 && f.Who == who) continue;
                        var to = f.At - p.At;
                        float l = to.magnitude, off = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, yaw));
                        if (!(off < 66f || l < 4f || f.Mark > 0f) || !g.Sees(p, f)) continue;
                        if (f == sees) l *= 0.7f;
                        if (l < bd) { bd = l; best = f; }
                    }
                if (best != sees)
                {
                    sees = best;
                    if (best != null && ago > 1.2f) seen = 0f;
                    wrong = new Vector2(R(-2.5f, 2.5f), R(-1.5f, 1.5f)) * miss;
                }
            }
            var T = sees;
            if (T != null && (T.Dead || T.Decoy && !g.Decoys.Contains(T))) T = sees = null;
            if (T != null) { seen += dt; there = T.At; moving = T.Speed; knows = true; ago = 0f; pin = -1f; }
            else
            {
                if (pin < 0f) pin = p.Slot < 2 && p.Gun.Auto && p.Mag[p.Slot] > 9 && seen > 0.25f && R() < trick * 0.6f ? R(0.5f, 1f) : 0f; // keeps their head down for a moment
                pin = Mathf.Max(0f, pin - dt);
                if (ago > 1.5f) seen = 0f;
            }
            if (q.Mark > 0f && T == null && ago > 0.6f) Hear(q.At, 8f);
            Vector3 d = knows ? there - p.At : default;
            float dist = knows ? Mathf.Max(d.magnitude, 0.01f) : 99f, toYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Gun gunNow = p.Gun, main = Rules.Guns[(int)p.InSlot(0)], second = Rules.Guns[(int)p.InSlot(1)], fists = Rules.Guns[(int)GunId.Fists], best_ = p.Loaded(0) ? main : p.Loaded(1) ? second : fists;

            // ---- hurt: get away, then bandage
            int medkit = Has(p, GadgetId.Medkit);
            bool hurt = medkit >= 0 && p.Hp < 66f;
            brave -= dt;
            if (hides && ((hidden += dt) > 9f || T != null && (cover - p.At).magnitude < 1.6f && R() < dt)) { hides = false; brave = 5f; plan = 0f; } // that was no good place
            if (!hurt || g.Time > Rules.Flare + 40f) hides = false;
            else if (brave > 0f) { }
            else if (!hides && T == null && rest <= 0f || !hides && p.Hp < 62f && dist > 5f && R() < dt * 7f * trick) { hides = true; hidden = 0f; plan = 0f; Hide(g, p); }
            if (heal > 0 && (p.Healing == 0 && --heal == 0 || T != null && p.HealFor < Rules.HealFor * 0.6f && dist < 25f)) { heal = 0; if (T != null) rest = 1.5f; }
            if (heal == 0 && hides && T == null && ago > 0.8f && rest <= 0f && p.Ground && p.Act == Act.None && p.Busy <= 0f && ((cover - p.At).magnitude < 1.6f || ago > 2.5f) && job == 0) heal = 8;

            // ---- which gun
            if (!p.Shield && p.Swap <= 0f && p.Cool <= 0f && heal == 0)
            {
                bool near = dist < 9f, shotgun = p.InSlot(1) == GunId.Shotgun;
                if (p.Slot >= 1 && p.Loaded(0) && (p.Slot == 2 || (p.Mag[0] > 0 || p.Mag[1] == 0) && !(near && shotgun && p.Mag[1] > 0) && !(near && main.Scope && p.Mag[1] > 0))) c.Slot = 1;
                else if (p.Slot == 0 && T != null && p.Mag[1] > 0 && (p.Mag[0] == 0 || near && (main.Scope || shotgun && dist < 5.5f))) c.Slot = 2;
            }
            if (T == null && p.Slot < 2 && p.Mag[p.Slot] < gunNow.Mag * 0.45f && p.Spare[p.Slot] > 0 && p.Load <= 0f && ago > 0.7f && heal == 0) reload = 0.05f;

            // ---- aim
            float ty = yaw, tp = 0f;
            if (job > 0)
            {
                ty = jobYaw; tp = jobPitch;
                if ((jobFor -= dt) <= 0f) { Tap(job - 1, 0.1f); job = 0; }
            }
            else if (T != null)
            {
                float bolt = gunNow.Bolt, lead = bolt > 0f ? dist / bolt : 0.02f;
                T.Parts(parts);
                var part = parts[main.Scope && p.Slot == 0 && skill > 0.4f ? 0 : 1];
                Vector3 m = part.A * 0.35f + part.B * 0.65f + new Vector3(T.Speed.x, 0f, T.Speed.z) * lead, from = p.Shoulder, w;
                if (bolt > 0f) m.y += 3f * lead * lead;
                w = m - from;
                float k = Mathf.Exp(-dt * settle);
                wrong.x = wrong.x * k + R(-0.5f, 0.5f) * miss * dt * 14f * (1f + T.Flat.magnitude * 0.13f); wrong.y = wrong.y * k + R(-0.5f, 0.5f) * miss * dt * 7f;
                float worse = (p.Blind > 0f ? 6f : 1f) * (1f + p.Pinned * 2.6f);
                ty = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg + wrong.x * worse; tp = Mathf.Asin(w.normalized.y) * Mathf.Rad2Deg + wrong.y * worse;
            }
            else if (pin > 0f && knows)
            {
                var w = there + Vector3.up * 1.25f - p.Shoulder;
                ty = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg + Mathf.Sin(g.Time * 9f) * 1.2f; tp = Mathf.Asin(w.normalized.y) * Mathf.Rad2Deg;
            }
            else if (heal > 0 && knows) ty = toYaw;
            else if (path.Count > 0)
            {
                var n = path[Mathf.Min(3, path.Count - 1)].At - p.At;
                ty = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
                if (ago < 2.5f && dist < 22f && !hides) ty = toYaw;
            }
            float most = turn * (job > 0 ? 1.6f : 1f) * dt, ease = Mathf.Min(1f, dt * 16f);
            yaw = Mathf.DeltaAngle(0f, yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, ty) * ease, -most, most));
            pitch = Mathf.Clamp(pitch + Mathf.Clamp((tp - pitch) * ease, -most, most), -78f, 78f);
            c.Yaw = yaw; c.Pitch = pitch;

            // ---- shoot
            float astray = T != null ? Mathf.Abs(Mathf.DeltaAngle(ty, yaw)) * Mathf.Deg2Rad * dist : 9f;
            bool calm = T != null && job == 0 && heal == 0 && seen > react && p.Holding == 0;
            if (calm && p.Slot == 2)
            {
                if (dist < 2.1f && p.Cool <= 0f && R() < fire * dt * 14f) shot = 0.04f;
                c.Aim = dist < 3f && Mathf.Sin(g.Time * 2.3f) > 0.55f;
            }
            else if (calm)
            {
                c.Aim = dist > 7f && p.Act != Act.Slide && (gunNow.Scope || seen > 0.3f);
                bool steady = !gunNow.Scope || seen > react + 0.45f + p.Pinned * 0.7f && p.Aim;
                if (astray < (gunNow.Pellets > 1 ? 1f : gunNow.Scope ? 0.3f : 0.55f) && steady && dist < (gunNow.Pellets > 1 ? 12f : 70f))
                {
                    if (gunNow.Auto) c.Fire = Mathf.Sin(g.Time * 5f + who) > -0.3f - fire * 0.6f;
                    else if (p.Cool <= 0f && R() < dt * 9f * fire) shot = 0.04f;
                }
                if (dist < 1.9f && p.Cool <= 0f && R() < dt * 6f * fire) melee = 0.05f;
            }
            else if (pin > 0f && job == 0 && heal == 0 && p.Slot < 2 && gunNow.Auto && p.Holding == 0 && Mathf.Abs(Mathf.DeltaAngle(ty, yaw)) < 3.5f && dist > 5f && Mathf.Sin(g.Time * 5f + who) > -0.2f) c.Fire = true;

            // ---- gadgets
            if (job == 0 && heal == 0 && next <= 0f && p.Act == Act.None && p.Ground && p.Busy <= 0f) Trick(g, p, T, d, dist, toYaw, second);

            // ---- feet
            Vector2 go = default;
            float range = best_ == fists ? 1.3f : best_.Scope ? 26f : p.InSlot(0) == GunId.Smg && best_ == main || p.InSlot(1) == GunId.Shotgun && best_ == second ? 6.5f : 14f;
            bool fights = T != null && dist < range * 1.35f && Mathf.Abs(T.At.y - p.At.y) < 4f && !(hides && dist > 6f);
            if (heal > 0) path.Clear();
            else if (fights && (p.Slot < 2 || dist < 1.5f))
            {
                path.Clear();
                if (sideFor <= 0f)
                {
                    side = R() < 0.5f ? -1f : 1f; sideFor = R(0.45f, 1.35f);
                    float u = R();
                    if (seen > react && u < 0.2f * trick + 0.04f) dive = 0.05f; else if (u < 0.42f * trick + 0.05f) slides = true; else if (u < 0.55f * trick) jump = 0.05f;
                }
                Vector2 f = new Vector2(d.x, d.z).normalized;
                float n = dist < range * 0.55f ? -0.7f : dist > range ? 0.8f : 0f;
                go = new Vector2(f.y, -f.x) * side + f * n;
                if (p.WallAgo < 0.05f && sideFor < 0.4f) { side = -side; sideFor = 0.6f; }
                if (slides) { c.Sprint = true; if (p.Flat.magnitude > 5.4f * p.Fit) { crouch = 0.3f; slides = false; } }
            }
            else
            {
                if (plan <= 0f && p.Ground && p.Act == Act.None)
                {
                    plan = T != null || ago < 4f ? 0.7f : 1.4f;
                    var to = there;
                    if (hides) to = cover;
                    else if (!knows || ago > 5f || T == null && dist < 2.5f)
                    {
                        if ((roam -= 1f) <= 0f || new Vector2(spot.x - p.At.x, spot.z - p.At.z).magnitude < 3f)
                        {
                            roam = 3f;
                            float w = g.Time > 45f ? 6f : 13f;
                            // At first it looks round the middle of the street, from one of the sides. Later on it has an idea.
                            spot = g.Time < 12f && !knows ? new Vector3(R(6f, 22f) * (R() < 0.5f ? -1f : 1f), R() < 0.4f ? 3.2f : 0f, R(-3f, 13f) * (who == 0 ? -1f : 1f))
                                : new Vector3(Mathf.Clamp(q.At.x + R(-w, w), -23f, 23f), q.At.y, Mathf.Clamp(q.At.z + R(-w, w), -29f, 29f));
                        }
                        to = spot;
                    }
                    Paths.One.Find(p.At, to, taste, path);
                }
                while (path.Count > 0)
                {
                    var n = path[0];
                    if (new Vector2(n.At.x - p.At.x, n.At.z - p.At.z).magnitude < (n.Jump ? 0.42f : 0.55f) && Mathf.Abs(n.At.y - p.At.y) < 0.8f) path.RemoveAt(0); else break;
                }
                if (p.Ground && p.Act == Act.None && (cut -= dt) <= 0f) // straight to the furthest it can walk to
                {
                    cut = 0.2f;
                    for (int k = Mathf.Min(6, path.Count - 1); k > 0; k--)
                    {
                        bool flat = true;
                        for (int i = 0; i <= k; i++) flat &= !path[i].Jump;
                        if (!flat || !Paths.Walk(p.At, path[k].At)) continue;
                        path.RemoveRange(0, k);
                        break;
                    }
                }
                if (path.Count > 0)
                {
                    var n = path[0];
                    go = new Vector2(n.At.x - p.At.x, n.At.z - p.At.z);
                    c.Sprint = !(T != null && dist < range * 1.6f) || hides;
                    if (n.Jump && go.magnitude < 1.7f || n.At.y > p.At.y + Rules.Step && go.magnitude < 1.3f) c.Jump = true;
                    if (T == null && c.Sprint && p.Fast && path.Count > 5 && R() < dt * 0.45f) crouch = 0.3f;
                }
            }
            if (go.magnitude > 0.05f && job == 0)
            {
                go.Normalize();
                if (off > 0f) { off -= dt; go = new Vector2(-go.y, go.x) * side; }
                Vector2 f = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
                c.Move = new Vector2(Vector2.Dot(go, new Vector2(f.y, -f.x)), Vector2.Dot(go, f));
                if (p.Act == Act.Climb) c.Jump = true;
                if ((stuck += dt) > 0.7f)
                {
                    stuck = 0f;
                    if ((p.At - last).magnitude < 0.45f * p.Fit && !fights) { jump = 0.5f; plan = 0f; if ((fails += 1f) % 2f == 0f) { off = 0.45f; side = -side; } }
                    else fails = 0f;
                    last = p.At;
                }
            }

            // ---- fingers
            bool Press(ref float t) { bool on = t > 0f; t -= dt; return on; }
            c.Jump |= Press(ref jump); c.Crouch |= Press(ref crouch); c.Dive |= Press(ref dive); c.Melee |= Press(ref melee); c.Reload |= Press(ref reload); c.Fire |= Press(ref shot); c.A |= Press(ref a); c.B |= Press(ref b);
            if (heal > 0) { c = new Stick { Yaw = yaw, Pitch = pitch, A = medkit == 0, B = medkit == 1 }; if (p.Healing == 0 && (medkit == 0 ? p.Held.A : p.Held.B)) c.A = c.B = false; }
            return Stick.Unpack(c.Pack());
        }

        /// <summary>A spot near by that the rival can't see.</summary>
        void Hide(Duel g, Soldier p)
        {
            var all = Paths.One.All;
            Vector3 eye = (knows ? there : g.P[1 - p.Who].At) + Vector3.up * 1.6f;
            float best = -1e9f;
            cover = p.At;
            for (int i = 0; i < 60; i++)
            {
                var at = all[dice.Next(all.Count)];
                float l = (at - p.At).magnitude;
                if (l > 16f || at.y > p.At.y + 1f) continue;
                float w = Mathf.Min(14f, (at - eye).magnitude) * 0.5f - l - (Street.Clear(eye, at + Vector3.up * 1.2f) ? 20f : 0f);
                if (w > best) { best = w; cover = at; }
            }
        }

        void Trick(Duel g, Soldier p, Soldier T, Vector3 d, float dist, float toYaw, Gun second)
        {
            next = 0.5f;
            if (R() >= trick) return;
            bool hot = ago > 0.35f && ago < 3.5f && knows && dist > 5f && dist < 23f;
            int s;
            void Job(int pouch, float time, float y, float up) { job = pouch + 1; jobFor = time; jobYaw = y; jobPitch = up; if (Rules.Gadgets[p.Pouch[pouch].Kind].Lob) Tap(pouch, time); }
            if (hot && ((s = Has(p, GadgetId.Frag)) >= 0 || dist < 18f && (s = Has(p, GadgetId.Flash)) >= 0))
            {
                float v = Rules.Lob * Rules.Lob, G = Rules.LobGravity, y = there.y + 0.3f - (p.At.y + 1.6f), m = v * v - G * (G * dist * dist + 2f * y * v);
                Job(s, 0.34f, toYaw, Mathf.Clamp((m > 0f ? Mathf.Atan((v - Mathf.Sqrt(m)) / (G * dist)) : 0.6f) * Mathf.Rad2Deg - 9.2f, -34f, 46f));
                next = R(5f, 9f);
            }
            else if (p.Hp < 55f && ago < 2f && dist > 6f && (s = Has(p, GadgetId.Smoke)) >= 0) { Job(s, 0.2f, toYaw, -31f); next = 9f; }
            else if ((p.Hp < 70f || dist > 14f) && ago < 3f && (s = Has(p, GadgetId.Decoy)) >= 0) { Tap(s); next = 8f; }
            else if ((s = Has(p, GadgetId.Shield)) >= 0)
            {
                bool want = T != null && dist < 13f && (p.Loaded(1) || dist < 5f) && (p.Hp < 80f || p.Mag[0] == 0);
                if (want != p.Shield) { Tap(s); next = 2.5f; }
            }
            else if (T == null && dist > 13f && (s = Has(p, GadgetId.Hook)) >= 0 && R() < 0.6f)
            {
                var e = p.Eye;
                float best = -1e9f, by = 0f, bp = 0f;
                for (int k = 0; k < 26; k++)
                {
                    float y = (knows ? toYaw : yaw) + R(-43f, 43f), up = R(6f, 24f);
                    var v = Soldier.Look(y, up);
                    float t = Street.Ray(e, v, 26f, out var n, out var what);
                    var h = e + v * t;
                    if (what == null || what.Edge || t < 9f || h.y < 2.2f || n.y != 0f) continue;
                    float w = t - (what.Max.y - h.y) * 2f - (knows ? new Vector2(there.x - h.x, there.z - h.z).magnitude * 0.5f : 0f);
                    if (w > best) { best = w; by = y; bp = up; }
                }
                if (best > -1e8f) { Job(s, 0.26f, by, bp); next = 7f; }
            }
        }
    }
}
