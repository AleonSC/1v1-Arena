using UnityEngine;

namespace Standing.Sim
{
    // What their hands do: guns, fists, gadgets, and everything that flies because of them.
    public sealed partial class Duel
    {
        readonly Part[] parts = new Part[3];

        void Arms(Soldier p, in Stick c, in Stick was, float dt)
        {
            bool Hit(bool now, bool before) => now && !before;
            if (p.ComboFor > 0f && (p.ComboFor -= dt) <= 0f) { p.Combo = 0; p.ComboFor = 0f; }
            if (p.Punch > 0)
            {
                p.PunchFor += dt;
                if (p.PunchFor >= 0.11f && !p.Landing) { p.Landing = true; Land(p); }
                if (p.PunchFor > 0.32f) { p.Punch = 0; p.PunchFor = 0f; p.Landing = false; }
            }
            if (c.Slot > 0) Take(p, c.Slot - 1);
            if (p.Slot < 2 && !p.Loaded(p.Slot) && p.Cool <= 0f)
            {
                int o = 1 - p.Slot;
                Take(p, p.Loaded(o) && !(p.Shield && o == 0) ? o : 2);
                if (p.Slot == 2) Say(Ev.Dry, p.Who);
            }
            var g = p.Gun;
            if (p.Load > 0f)
            {
                if ((p.Load -= dt) <= 0f) { int n = Mathf.Min(g.Mag - p.Mag[p.Slot], p.Spare[p.Slot]); p.Mag[p.Slot] += n; p.Spare[p.Slot] -= n; p.Load = 0f; }
            }
            else if (p.Slot < 2 && p.Spare[p.Slot] > 0 && p.Swap <= 0f && p.Cool <= 0f && p.Healing == 0 && (Hit(c.Reload, was.Reload) && p.Mag[p.Slot] < g.Mag || p.Mag[p.Slot] == 0)) { p.Load = g.Reload; Say(Ev.Load, p.Who, p.At); }

            Bandage(p, c, dt);
            for (int s = 0; s < 2; s++)
            {
                ref var q = ref p.Pouch[s];
                bool now = s == 0 ? c.A : c.B, fresh = Hit(now, s == 0 ? was.A : was.B);
                q.Cool = Mathf.Max(0f, q.Cool - dt);
                if (!p.Free || p.Busy > 0f || p.Healing > 0) continue;
                if (Rules.Gadgets[q.Kind].Lob)
                {
                    if (fresh && q.Left > 0 && p.Holding == 0) p.Holding = s + 1;
                    else if (p.Holding == s + 1 && !now)
                    {
                        p.Holding = 0; q.Left--; p.Busy = 0.34f;
                        if (Lobs.Count < 15) Lobs.Add(Thrown(p, q.Kind));
                        Say(Ev.Throw, p.Who, p.Eye);
                    }
                }
                else if (fresh) Use(p, s);
            }
            if (p.Holding > 0 || p.Busy > 0f || !p.Free || p.Swap > 0f || p.Healing > 0) return;
            bool fire = Hit(c.Fire, was.Fire), punch = Hit(c.Melee, was.Melee);
            if (punch || p.Slot == 2 && c.Fire)
            {
                if (p.Punch > 0 || p.Cool > 0f || p.Slot == 2 && p.Aim && !punch) return;
                p.Combo = p.Combo % 3 + 1; p.ComboFor = 1f; p.Punch = p.Combo; p.PunchFor = 0f; p.Landing = false;
                p.Cool = Rules.Guns[(int)GunId.Fists].Rate; p.Load = 0f;
                if (p.Act == Act.None) { p.Speed.x += p.Front.x * 3.4f; p.Speed.z += p.Front.y * 3.4f; }
                Say(Ev.Swing, p.Who, p.At, n: p.Combo);
                return;
            }
            if (p.Slot == 2 || p.Load > 0f || p.Cool > 0f || p.Punch > 0) return;
            if (p.Mag[p.Slot] > 0 && (g.Auto ? c.Fire : fire)) Shoot(p, g, c);
        }

        void Take(Soldier p, int slot)
        {
            if (slot == p.Slot || p.Shield && slot == 0) return;
            p.Slot = slot; p.Swap = 0.26f; p.Load = 0f;
            Stop(p, 0);
            Say(Ev.Swap, p.Who, p.At);
        }

        // ---------------------------------------------------------------- the medkit

        /// <summary>Hold it for as long as it takes. A hit, letting go, or doing anything else with the body stops it, and it starts over. Only then is it used up.</summary>
        void Bandage(Soldier p, in Stick c, float dt)
        {
            if (p.Healing == 0) return;
            if (!(p.Healing == 1 ? c.A : c.B) || p.Act != Act.None || !p.Ground) { Stop(p, 0); return; }
            if ((p.HealFor += dt) < Rules.HealFor) return;
            p.Pouch[p.Healing - 1].Left--;
            p.Hp = Mathf.Min(Rules.Hp, p.Hp + Rules.Heal);
            p.Healing = 0; p.HealFor = 0f; p.Busy = 0.3f;
            Say(Ev.Healed, p.Who, p.Chest);
        }

        void Stop(Soldier p, int hit)
        {
            if (p.Healing == 0) return;
            p.Healing = 0; p.HealFor = 0f; p.Busy = 0.25f;
            Say(Ev.Stopped, p.Who, p.At, n: hit);
        }

        // ---------------------------------------------------------------- guns

        /// <summary>What is in the middle of their screen.</summary>
        public Vector3 Aimed(Soldier p)
        {
            Vector3 d = p.Eyes, o = p.Shoulder;
            o += d * (Mathf.Max(0f, Vector3.Dot(p.Chest - o, d)) + 0.35f);
            float t = Street.Ray(o, d, 150f);
            for (int i = -1; i < Decoys.Count; i++)
            {
                var q = i < 0 ? Foe(p) : Decoys[i];
                if (q.Dead || i >= 0 && q.Who == p.Who) continue;
                for (int k = 0, n = q.Parts(parts); k < n; k++) { float u = Street.Graze(o, d, t, parts[k].A, parts[k].B, parts[k].Wide); if (u >= 0f && u < t) t = u; }
            }
            return o + d * t;
        }

        /// <summary>How far off their next shot can go, in radians.</summary>
        public static float Spread(Soldier p)
        {
            var g = p.Gun;
            return ((p.Aim ? g.Aim : g.Spread) + (g.Scope ? 0f : p.Bloom) + p.Pinned * 0.011f) * (p.Ground || p.Act != Act.None || p.Aim ? 1f : 1.5f);
        }

        /// <summary>Where one bullet goes. It only depends on whose how manieth shot it is, so both machines agree.</summary>
        public static Vector3 Stray(Vector3 way, float wide, int who, int shot, int pellet)
        {
            uint z = (uint)(shot * 64 + pellet * 2 + who) * 2654435769u + 0x9E3779B9u;
            float Next() { z = (z ^ z >> 16) * 0x85EBCA6Bu; z = (z ^ z >> 13) * 0xC2B2AE35u; z ^= z >> 16; return z / 4294967296f; }
            float r = wide * Mathf.Sqrt(Next()), a = Next() * 2f * Mathf.PI;
            var x = Vector3.Cross(Vector3.up, way);
            x = x.sqrMagnitude < 1e-6f ? Vector3.right : x.normalized;
            return (way + x * (Mathf.Tan(r) * Mathf.Cos(a)) + Vector3.Cross(way, x) * (Mathf.Tan(r) * Mathf.Sin(a))).normalized;
        }

        /// <summary>What N of a shot says: the gun, whether it was only a clone's, whether it hit somebody, and the number of the shot.</summary>
        public static void Shot(int n, out GunId gun, out bool blank, out bool hit, out int shot) { gun = (GunId)Mathf.Min(n & 7, 6); blank = (n & 8) != 0; hit = (n & 16) != 0; shot = n >> 5; }
        static int Shot(GunId gun, bool blank, bool hit, int shot) => (int)gun | (blank ? 8 : 0) | (hit ? 16 : 0) | (shot & 1023) << 5;

        struct Struck { public float Far; public Vector3 At, Normal; public Soldier Who; public bool Head; }

        /// <summary>What a bullet of theirs meets first.</summary>
        Struck Cast(Vector3 o, Vector3 d, int who, float far, float more = 0f, bool rival = true)
        {
            var s = new Struck { Far = Street.Ray(o, d, far, out var n, out _), Normal = n };
            for (int i = -1; i < Decoys.Count; i++)
            {
                var q = i < 0 ? P[1 - who] : Decoys[i];
                if (q.Dead || q.Life < 0f || (i < 0 ? !rival : q.Who == who)) continue;
                for (int k = 0, m = q.Parts(parts); k < m; k++)
                {
                    float t = Street.Graze(o, d, s.Far, parts[k].A, parts[k].B, parts[k].Wide + more);
                    if (t >= 0f && t < s.Far) { s.Far = t; s.Who = q; s.Head = parts[k].Head; }
                }
            }
            s.At = o + d * s.Far;
            return s;
        }

        /// <summary>
        /// Online: would this hit the rival on the joiner's own screen? 1: yes, 2: their head. The host has them a little further on, so
        /// it goes by this instead (see Lean).
        /// </summary>
        public int Finds(int who, in Stick c)
        {
            var p = P[who];
            var g = p.Gun;
            if (!c.Fire || Phase != Phase.Live || p.Dead || p.Slot == 2 || g.Bolt > 0f || p.Mag[p.Slot] == 0 || p.Cool > Rules.Frame) return 0;
            float yaw = p.Yaw, pitch = p.Pitch;
            p.Yaw = c.Yaw; p.Pitch = c.Pitch;
            Vector3 o = p.Eye, d = (Aimed(p) - o).normalized;
            float wide = Spread(p);
            p.Yaw = yaw; p.Pitch = pitch;
            int found = 0;
            for (int n = 0; n < g.Pellets; n++)
            {
                var s = Cast(o, Stray(d, wide, who, p.Fired + 1, n), who, 120f);
                if (s.Who != null && !s.Who.Decoy) found = Mathf.Max(found, s.Head && g.Pellets == 1 ? 2 : 1);
            }
            return found;
        }

        /// <summary>By how much the rival was elsewhere on the joiner's screen, going by what they say they hit. Zero, and false, if that can't be.</summary>
        bool Lean(Soldier q, Vector3 o, Vector3 d, bool head, out Vector3 by)
        {
            q.Parts(parts);
            var part = parts[head ? 0 : 1];
            Street.Pass(o, d, 120f, part.A, part.B, out float near, out var on);
            float t = Mathf.Max(0f, Vector3.Dot(on - o, d)), ok = part.Wide * 0.7f;
            by = near <= ok ? Vector3.zero : (o + d * t - on) * (1f - ok / near);
            return by.magnitude < 1.5f && (Street.Clear(o, on) || Street.Clear(o, parts[0].A) || Street.Clear(o, q.Chest + by));
        }

        void Shoot(Soldier p, Gun g, in Stick c)
        {
            Vector3 o = p.Eye, d = (Aimed(p) - o).normalized;
            float wide = Spread(p);
            p.Mag[p.Slot]--; p.Cool = g.Rate; p.Fired++; p.Kick = 1f;
            p.Bloom = Mathf.Min(0.03f, p.Bloom + (g.Auto ? 0.0022f : 0.004f));
            if (g.Bolt > 0f)
            {
                if (Bolts.Count < 15) Bolts.Add(new Bolt { At = o, Speed = Stray(d, wide, p.Who, p.Fired, 0) * g.Bolt, Who = p.Who });
                Say(Ev.Shot, p.Who, o, o + d, Shot(p.GunId, false, false, p.Fired), wide);
                return;
            }
            var q = Foe(p);
            bool told = Trust && p.Who == 1, any = false, heads = false;
            Vector3 by = default;
            bool sure = told && c.Sure > 0 && !q.Dead && Lean(q, o, g.Pellets > 1 ? d : Stray(d, wide, p.Who, p.Fired, 0), c.Sure > 1, out by);
            var end = o + d * 60f;
            for (int n = 0; n < g.Pellets; n++)
            {
                var way = Stray(d, wide, p.Who, p.Fired, n);
                var s = Cast(o, way, p.Who, 120f, 0f, !told);
                if (sure && (s.Who == null || !s.Who.Decoy))
                    for (int k = 0, m = q.Parts(parts); k < m; k++)
                    {
                        float t = Street.Graze(o, way, 120f, parts[k].A + by, parts[k].B + by, parts[k].Wide);
                        if (t < 0f || s.Who == q && t >= s.Far) continue;
                        s.Far = t; s.At = o + way * t - by; s.Who = q; s.Head = parts[k].Head;
                    }
                Pass(o, way, s.Far, s.Who, p, p.GunId);
                if (n == 0) end = s.At;
                if (s.Who == null) continue;
                float fall = Mathf.Clamp01((s.Far - g.Near) / (g.Far - g.Near)), harm = g.Damage * (1f - (1f - g.Left) * fall) * (s.Head ? g.Head : 1f);
                if (Wound(s.Who, harm, p, o, s.Head, way, s.At, How.Gun)) { any = true; heads |= s.Head; }
            }
            if (any) { p.Hit++; if (heads) p.Heads++; }
            Say(Ev.Shot, p.Who, o, g.Pellets > 1 ? o + d * 30f : end, Shot(p.GunId, false, any, p.Fired), wide);
        }

        /// <summary>A bullet that snaps past, or strikes the cover in front, unsettles whoever it was meant for.</summary>
        void Pass(Vector3 o, Vector3 d, float far, Soldier hit, Soldier by, GunId gun)
        {
            var q = Foe(by);
            if (q.Dead || Phase != Phase.Live) return;
            Vector3 e = q.Eye - Vector3.up * 0.25f;
            float t = Mathf.Clamp(Vector3.Dot(e - o, d), 0f, far);
            if (t < 2f && gun != GunId.Crossbow) return;
            var at = o + d * t;
            float k = hit == q ? 0.6f : Mathf.Clamp01((2.1f - (at - e).magnitude) / 1.4f);
            if (k <= 0f) return;
            q.Pinned = Mathf.Min(1f, q.Pinned + Rules.Guns[(int)gun].Pin * k * (q.Shield ? 0.5f : 1f));
            q.PinnedAgo = 0f;
            if (hit != q && gun != GunId.Shotgun) Say(Ev.Crack, q.Who, by.At, at, (int)gun, k);
        }

        // ---------------------------------------------------------------- fists

        void Land(Soldier p)
        {
            var f = Soldier.Look(p.Yaw, 0f);
            float reach = Trust && p.Who == 1 ? 2.45f : 2.15f; // they see the other one a little further back
            for (int i = -1; i < Decoys.Count; i++)
            {
                var q = i < 0 ? Foe(p) : Decoys[i];
                if (q.Dead || i >= 0 && q.Who == p.Who) continue;
                var d = q.At - p.At;
                float l = Mathf.Max(d.magnitude, 1e-6f);
                if (l > reach || Mathf.Abs(d.y) > 1.3f || Vector3.Dot(d, f) / l < 0.45f || !Street.Clear(p.Chest, q.Chest)) continue;
                bool third = p.Punch == 3;
                if (!q.Decoy && q.Act == Act.None && !(Led && q.Who == 1)) q.Speed += f * (third ? 8f : 2.5f);
                int n = p.Punch;
                Wound(q, third ? 36f : 21f, p, p.At + Vector3.up * 1.3f, false, f, q.Chest, How.Fist);
                Say(Ev.Punch, p.Who, q.Chest, n: n);
                return;
            }
        }

        // ---------------------------------------------------------------- gadgets

        /// <summary>What they would throw now.</summary>
        public static Lob Thrown(Soldier p, int kind)
        {
            Vector3 o = p.Eye, d = Soldier.Look(p.Yaw, Mathf.Clamp(p.Pitch + 9.2f, -80f, 80f));
            return new Lob { At = new Vector3(o.x + d.x * 0.4f, o.y, o.z + d.z * 0.4f), Speed = d * Rules.Lob + new Vector3(p.Speed.x, 0f, p.Speed.z) * 0.3f, Kind = kind, Who = p.Who };
        }

        /// <summary>One step of a grenade. Returns how hard it hit something.</summary>
        public static float Fly(ref Lob g, float dt)
        {
            float hit = 0f;
            g.Speed.y -= Rules.LobGravity * dt;
            for (int half = 0; half < 2; half++)
                for (int k = 0; k < 3; k++)
                {
                    var n = g.At;
                    n[k] += g.Speed[k] * dt * 0.5f;
                    if (n.y >= 0.07f && Street.Inside(n.x, n.y - 0.06f, n.z, 0.12f, 0.07f) < 0f) { g.At = n; continue; }
                    float v = Mathf.Abs(g.Speed[k]), rub = k == 1 ? 0.72f : 0.85f;
                    if (v > 1.5f) hit = Mathf.Max(hit, v);
                    g.Speed = new Vector3(g.Speed.x * (k == 0 ? -0.42f : rub), g.Speed.y * (k == 1 ? -0.42f : rub), g.Speed.z * (k == 2 ? -0.42f : rub));
                }
            return hit;
        }

        void Use(Soldier p, int s)
        {
            ref var q = ref p.Pouch[s];
            if (q.Left <= 0) return;
            switch (q.Id)
            {
                case GadgetId.Medkit:
                    if (p.Hp >= Rules.Hp) { Say(Ev.Healthy, p.Who); return; }
                    if (p.Act != Act.None || !p.Ground) return;
                    p.Healing = s + 1; p.HealFor = 0f; p.Load = 0f; p.Holding = 0;
                    if (p.Shield) { p.Shield = false; Say(Ev.Shield, p.Who, p.At); }
                    Say(Ev.Bandage, p.Who, p.Chest);
                    break;
                case GadgetId.Shield:
                    p.Shield = !p.Shield; p.Busy = 0.2f;
                    if (p.Shield && p.Slot == 0) { p.Slot = p.Loaded(1) ? 1 : 2; p.Load = 0f; p.Swap = 0.2f; }
                    Say(Ev.Shield, p.Who, p.At, n: p.Shield ? 1 : 0);
                    break;
                case GadgetId.Decoy:
                    if (Decoys.Count >= 6) return;
                    q.Left--; p.Busy = 0.2f;
                    var d = new Soldier { Who = p.Who, Kit = p.Kit, At = p.At, Speed = p.Speed, Yaw = p.Yaw, Ground = p.Ground, Slot = p.Slot, Life = Rules.DecoyFor };
                    Pack(d);
                    Decoys.Add(d);
                    Say(Ev.Decoy, p.Who, p.At);
                    break;
                case GadgetId.Hook:
                    if (q.Cool > 0f) return;
                    Vector3 o = p.Eye, way = (Aimed(p) - o).normalized;
                    float t = Street.Ray(o, way, Rules.HookReach, out _, out var what);
                    var at = o + way * t;
                    if (t >= Rules.HookReach || what == null || t < 2.5f || at.y > 9f) { Say(Ev.NoHook, p.Who, n: t >= Rules.HookReach ? 1 : 0); return; }
                    q.Left--; q.Cool = 2f; p.Shield = false;
                    Begin(p, Act.Hook, new Vector2(way.x, way.z));
                    p.To = new Vector3(at.x, Mathf.Min(at.y, 8f), at.z); p.From = default;
                    Say(Ev.Hook, p.Who, o, p.To);
                    break;
            }
        }

        void Fly(float dt)
        {
            for (int i = 0; i < Lobs.Count; i++)
            {
                var g = Lobs[i];
                g.Age += dt;
                if (Fly(ref g, dt) > 2f) Say(Ev.Clink, g.Who, g.At);
                Lobs[i] = g;
                if (g.Age < (g.Id == GadgetId.Frag ? Rules.FragFor : g.Id == GadgetId.Flash ? Rules.FlashFor : Rules.SmokeFor)) continue;
                Lobs.RemoveAt(i--);
                Burst(g);
            }
            for (int i = 0; i < Bolts.Count; i++)
            {
                var b = Bolts[i];
                bool gone = !Fly(ref b, dt);
                if (gone) Bolts.RemoveAt(i--); else Bolts[i] = b;
            }
            for (int i = 0; i < Smokes.Count; i++)
            {
                var s = Smokes[i];
                s.Age += dt;
                if (s.Age >= Rules.Smoke) Smokes.RemoveAt(i--); else Smokes[i] = s;
            }
        }

        /// <summary>False: it is gone.</summary>
        bool Fly(ref Bolt b, float dt)
        {
            var p = P[b.Who];
            b.Age += dt;
            if (b.Stuck)
            {
                if (!p.Dead && p.InSlot(1) == GunId.Crossbow && new Vector2(p.At.x - b.At.x, p.At.z - b.At.z).magnitude < 1.1f && b.At.y > p.At.y - 0.6f && b.At.y < p.At.y + 2.4f) { p.Spare[1]++; Say(Ev.Pick, b.Who, b.At); return false; }
                return b.Age <= 40f;
            }
            b.Speed.y -= 6f * dt;
            float v = b.Speed.magnitude;
            var d = b.Speed / v;
            var s = Cast(b.At, d, b.Who, v * dt, Trust && b.Who == 1 ? 0.12f : 0f);
            var e = Foe(p).Eye;
            if (!b.Near && b.Age > 0.05f && (b.At - e).magnitude < 1.7f) { b.Near = true; Pass(b.At - d * 3f, d, 3f, s.Who, p, GunId.Crossbow); }
            if (s.Who != null)
            {
                if (Wound(s.Who, Rules.Guns[(int)GunId.Crossbow].Damage * (s.Head ? 1.7f : 1f), p, p.At + Vector3.up * 1.5f, s.Head, d, s.At, How.Bolt)) { p.Hit++; if (s.Head) p.Heads++; }
                Say(Ev.Thunk, b.Who, s.At, n: 1);
                return false;
            }
            if (s.Far < v * dt - 1e-5f) { b.At = s.At - d * 0.12f; b.Stuck = true; Say(Ev.Thunk, b.Who, s.At, s.Normal); }
            else b.At = s.At;
            return true;
        }

        void Burst(in Lob g)
        {
            var at = g.At + Vector3.up * 0.15f;
            Say(g.Id == GadgetId.Smoke ? Ev.Smoke : g.Id == GadgetId.Frag ? Ev.Frag : Ev.Flash, g.Who, at);
            if (g.Id == GadgetId.Smoke) { if (Smokes.Count < 15) Smokes.Add(new Smoke { At = g.At + Vector3.up * 1.1f }); return; }
            for (int i = 0; i < 2 + Decoys.Count; i++)
            {
                var q = i < 2 ? P[i] : Decoys[i - 2];
                if (q.Dead || q.Life < 0f) continue;
                Vector3 e = q.Eye, d = q.Chest - at;
                float l = Mathf.Max(d.magnitude, 1e-6f);
                d /= l;
                if (g.Id == GadgetId.Flash)
                {
                    if (q.Decoy || l > 26f || !Street.Clear(at, e) || Fogged(at, e)) continue;
                    float k = Vector3.Dot((at - e).normalized, q.Eyes);
                    q.Blind = Mathf.Max(q.Blind, (k > 0.35f ? 2.8f : k > -0.2f ? 1.3f : 0.5f) * (l < 14f ? 1f : 1f - (l - 14f) / 16f));
                    Say(Ev.Dazed, q.Who, at, f: q.Blind);
                }
                else if (l < Rules.FragReach && (Street.Clear(at, q.Chest) || Street.Clear(at, e)))
                {
                    float k = 1f - l / Rules.FragReach;
                    if (!q.Decoy && !(Led && q.Who == 1)) { q.Speed += new Vector3(d.x * 9f, 4f, d.z * 9f) * k; }
                    Wound(q, Mathf.Min(125f, 150f * k), P[g.Who], at, false, d, q.Chest, How.Frag);
                }
            }
        }

        void Clones(float dt)
        {
            for (int i = 0; i < Decoys.Count; i++)
            {
                var d = Decoys[i];
                if (d.Life < 0f) { Decoys.RemoveAt(i--); continue; }
                if ((d.Life -= dt) <= 0f) { Say(Ev.Pop, d.Who, d.At, n: 1); Decoys.RemoveAt(i--); continue; }
                if (d.Life <= 6.6f || d.Life < 8.2f && d.WallAgo < 0.05f) d.Stay = true;
                var q = P[1 - d.Who];
                var a = q.Chest - d.Eye;
                bool sees = d.Stay && Sees(d, q);
                float yaw = sees ? d.Yaw + Mathf.DeltaAngle(d.Yaw, Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg) * Mathf.Min(1f, 8f * dt) : d.Yaw, pitch = sees ? Mathf.Asin(a.normalized.y) * Mathf.Rad2Deg : 0f;
                Do(d, Stick.Unpack(new Stick { Move = d.Stay ? new Vector2(Mathf.Sin(d.Life * 3f) > 0f ? 1f : -1f, 0f) : Vector2.up, Sprint = !d.Stay, Yaw = yaw, Pitch = pitch }.Pack()), dt);
                if (!sees || d.Slot > 1 || Phase != Phase.Live || (d.Bang -= dt) > 0f) continue;
                d.Bang = d.Gun.Auto ? dice.Next(10) == 0 ? 1f : 0.13f : 0.9f;
                d.Kick = 1f;
                float R() => ((float)dice.NextDouble() - 0.5f);
                var way = Soldier.Look(d.Yaw + R() * 5f, d.Pitch + R() * 3.4f);
                Say(Ev.Shot, d.Who, d.Eye, d.Eye + way * Street.Ray(d.Eye, way, 80f), Shot(d.GunId, true, false, i));
            }
        }

        // ---------------------------------------------------------------- eyes

        /// <summary>There is smoke between these two.</summary>
        public bool Fogged(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float l = d.magnitude;
            foreach (var s in Smokes) if (s.Age > 0.35f && Street.Graze(a, d / l, l, s.At, s.At, Rules.SmokeWide * 0.86f) >= 0f) return true;
            return false;
        }

        public bool Sees(Soldier p, Soldier q)
        {
            Vector3 e = p.Eye, c = q.Chest;
            if (Fogged(e, c)) return false;
            q.Parts(parts);
            return Street.Clear(e, parts[0].A) || Street.Clear(e, c);
        }
    }
}
