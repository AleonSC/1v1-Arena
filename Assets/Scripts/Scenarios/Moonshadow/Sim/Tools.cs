using UnityEngine;

namespace Moon.Sim
{
    public enum ThingKind { Kunai, Dart, Spikes, Cracker, Smoke, Double }

    /// <summary>Something thrown, dropped or left standing.</summary>
    public sealed class Thing
    {
        public bool On;
        public ThingKind Kind;
        public int Owner;
        public Vector3 Pos, Vel;
        public float Yaw, Age;
        /// <summary>Lies, sticks or stands; still in the air until then.</summary>
        public bool Settled;
        /// <summary>A number of its own, to tell one from the next.</summary>
        public int Id;
        /// <summary>For a double: the weapon it holds. For a cracker: how many times it has gone off.</summary>
        public int Extra;
    }

    public sealed partial class Ninja
    {
        int throwing = -1;
        bool thrown, abilityWas;

        /// <summary>The thing it is just throwing, for its arm.</summary>
        public Tool Throws => Kit[Mathf.Clamp(throwing, 0, 1)];

        /// <summary>Abilities, tools, and whatever is at hand.</summary>
        public void Tools(in Pad pad, float dt)
        {
            if (Cool > 0f && !IsShadow) Cool = Mathf.Max(0f, Cool - dt);
            for (int i = 0; i < 2; i++)
            {
                float refill = Rules.Refill(Kit[i]);
                if (refill <= 0f || Left[i] >= Rules.Carried(Kit[i])) { Filling[i] = 0f; continue; }
                Filling[i] += dt / refill;
                if (Filling[i] >= 1f) { Filling[i] = 0f; Left[i]++; }
            }
            bool pressed = pad.AbilityHeld && !abilityWas, let = !pad.AbilityHeld && abilityWas;
            abilityWas = pad.AbilityHeld;
            if (IsShadow)
            {
                Shadow -= dt;
                // It won't come out inside a wall.
                bool room = World.Free(Pos, Rules.Low);
                if (Shadow <= 0f && !room) Shadow = 0.05f;
                if ((pad.Ability || pressed) && room && Shadow < Rules.ShadowFor - 0.25f) Shadow = 0f;
                if (Shadow <= 0f) { Shadow = 0f; sim.Cue(CueKind.ShadowOut, Who, Pos); }
                return;
            }
            if (!Alive || !Free) { Aiming = false; return; }

            if ((pad.Ability || pressed) && Cool <= 0f && !Attacking) Use();
            if (Aiming)
            {
                sim.FindSpot(this);
                if (pad.Heavy || pad.Duck) { Aiming = false; calledOff = pad.Duck; }
                else if (let || !pad.AbilityHeld)
                {
                    Aiming = false;
                    if (SpotGood) Blink();
                }
                return;
            }
            if (Act != Act.None || Guarding) return;
            if (pad.Use) sim.Use(this);
            if (pad.First || pad.Second)
            {
                int slot = pad.First ? 0 : 1;
                if (Left[slot] <= 0) { sim.Cue(CueKind.Empty, Who, Chest); return; }
                if (Mode != Mode.Ground && Mode != Mode.Air && Mode != Mode.Line && Mode != Mode.Slide) return;
                if (Kit[slot] == Tool.Double && Mode != Mode.Ground) return;
                throwing = slot;
                thrown = false;
                strike = Forward;
                Do(Act.Throw);
            }
        }

        void Use()
        {
            switch (Kit.Ability)
            {
                case Ability.Blink:
                    Aiming = true;
                    break;
                case Ability.Smoke:
                    sim.Drop(ThingKind.Smoke, Who, Pos);
                    Cool = Rules.Recharge(Ability.Smoke);
                    Do(Act.Cast);
                    sim.Cue(CueKind.Smoke, Who, Pos);
                    break;
                default:
                    Shadow = Rules.ShadowFor;
                    Cool = Rules.Recharge(Ability.Shadow);
                    Guarding = false;
                    sim.Cue(CueKind.ShadowIn, Who, Pos);
                    break;
            }
        }

        void Blink()
        {
            sim.Cue(CueKind.Blink, Who, Pos);
            Pos = Spot;
            Vel = Vector3.zero;
            carry = 0f;
            Cool = Rules.Recharge(Ability.Blink);
            Go(Mode.Ground);
            Unseen = Mathf.Max(Unseen, 0.4f);
            sim.Cue(CueKind.BlinkIn, Who, Pos);
        }

        void Throwing()
        {
            if (!thrown && ActFor >= Rules.ThrowAt)
            {
                thrown = true;
                strike = Forward;
                if (sim.Throw(this, Kit[throwing])) Left[throwing]--;
                else sim.Cue(CueKind.Empty, Who, Chest);
            }
            if (ActFor >= Rules.ThrowTime) Do(Act.None);
        }
    }

    public sealed partial class MoonSim
    {
        public readonly Thing[] Things = new Thing[28];
        int ids;

        internal Thing Drop(ThingKind kind, int owner, Vector3 at, Vector3 vel = default, float yaw = 0f)
        {
            Thing t = null;
            foreach (var x in Things) if (!x.On) { t = x; break; }
            // None left: the oldest one goes.
            if (t == null) foreach (var x in Things) if (t == null || x.Age > t.Age) t = x;
            t.On = true;
            t.Kind = kind;
            t.Owner = owner;
            t.Pos = at;
            t.Vel = vel;
            t.Yaw = yaw;
            t.Age = 0f;
            t.Settled = vel == Vector3.zero;
            t.Id = ++ids;
            t.Extra = 0;
            return t;
        }

        // ------------------------------------------------------------------ aiming

        /// <summary>What a ninja has in its sights: the first thing along its look, or as far as it goes.</summary>
        internal Vector3 AimAt(Ninja n, float reach)
        {
            Vector3 a = n.Eye, b = a + n.Look * reach;
            return World.Ray(a, b, Through.Paper, out var h) ? h.At : b;
        }

        /// <summary>Where a blink would end.</summary>
        internal void FindSpot(Ninja n)
        {
            Vector3 a = n.Eye, look = n.Look;
            n.SpotGood = false;
            float reach = Rules.BlinkReach;
            bool hit = World.Ray(a, a + look * reach, Through.Lattice, out var h);
            Vector3 p = hit ? h.At : a + look * reach;
            if (hit && Mathf.Abs(h.Out.y) < 0.5f && h.Solid != null)
            {
                // At a wall: on top of it if that's near, else at its foot.
                Vector3 inside = p - World.Flat(h.Out) * 0.45f;
                float y = World.Top(inside.x, inside.z, p.y + 1.7f);
                if (y > p.y - 0.1f && World.Free(new Vector3(inside.x, y, inside.z), Rules.Tall) && Above(h, inside, y, out _)) { n.Spot = new Vector3(inside.x, y, inside.z); n.SpotGood = true; return; }
            }
            if (hit) p += h.Out * (Mathf.Abs(h.Out.y) < 0.5f ? 0.45f : 0.05f);
            // Down to the floor from there; and nearer, if there's no room.
            for (int i = 0; i < 14; i++)
            {
                float y = World.Top(p.x, p.z, p.y + 0.3f);
                var at = new Vector3(p.x, y, p.z);
                if (y > -3f && p.y - y < 9f && Inside(at) && World.Free(at, Rules.Tall) && World.Clear(p, at + Vector3.up * 0.1f, Through.Lattice)) { n.Spot = at; n.SpotGood = true; return; }
                p -= look * 0.45f;
                if ((p - a).sqrMagnitude < 1.5f || Vector3.Dot(p - a, look) < 0f) break;
            }
            n.Spot = p;
        }

        /// <summary>
        /// The top of a wall (at height y) can be got to from in front of it, if need be round the edge of a roof, but not through
        /// a ceiling. edge: where one gets over it, on the wall itself or on the edge of that roof.
        /// </summary>
        bool Above(in Hit wall, Vector3 top, float y, out Vector3 edge)
        {
            edge = new Vector3(wall.At.x, y, wall.At.z);
            Vector3 o = World.Flat(wall.Out), foot = wall.At + o * 0.1f;
            top.y = y + 0.9f;
            for (float d = 0.3f; d < 1.9f; d += 0.3f)
            {
                Vector3 front = wall.At + o * d, over = new Vector3(front.x, top.y, front.z);
                if (!World.Clear(foot, front, Through.Lattice)) return false;
                if (!World.Clear(front, over, Through.Lattice) || !World.Clear(over, top, Through.Lattice)) continue;
                for (float e = d; e > 0.3f; e -= 0.05f)
                {
                    Vector3 p = wall.At + o * e;
                    float high = World.Top(p.x, p.z, top.y);
                    if (high < wall.At.y) continue;
                    edge = new Vector3(p.x, high, p.z);
                    break;
                }
                return true;
            }
            return false;
        }

        static bool Inside(Vector3 p) => Mathf.Abs(p.x) < Village.X - 0.2f && Mathf.Abs(p.z) < Village.Z - 0.2f;

        // ------------------------------------------------------------------ throwing

        internal bool Throw(Ninja n, Tool tool)
        {
            Vector3 hand = n.Chest + n.Right * 0.25f + n.Forward * 0.3f + Vector3.up * 0.15f;
            if (!World.Clear(n.Chest, hand, Through.Paper)) hand = n.Chest;
            Vector3 at = AimAt(n, 40f), way = (at - hand).normalized;
            if (Vector3.Dot(way, n.Look) < 0.3f) way = n.Look;
            switch (tool)
            {
                case Tool.Kunai:
                    // Raised a little, to make up for the drop.
                    Drop(ThingKind.Kunai, n.Who, hand, way * Rules.KunaiSpeed + Vector3.up * (0.5f * Rules.KunaiDrop * (at - hand).magnitude / Rules.KunaiSpeed));
                    Cue(CueKind.Throw, n.Who, hand);
                    return true;
                case Tool.Blowpipe:
                    Drop(ThingKind.Dart, n.Who, n.Head + way * 0.4f, way * Rules.DartSpeed + Vector3.up * (0.5f * Rules.DartDrop * (at - hand).magnitude / Rules.DartSpeed));
                    Cue(CueKind.Dart, n.Who, hand);
                    return true;
                case Tool.Caltrops:
                    Drop(ThingKind.Spikes, n.Who, hand, n.Forward * (4.5f + Mathf.Max(0f, n.Pitch) * 0.12f) + Vector3.up * 2f + new Vector3(n.Vel.x, 0f, n.Vel.z) * 0.5f);
                    Cue(CueKind.Spikes, n.Who, hand);
                    return true;
                case Tool.Firecrackers:
                    Drop(ThingKind.Cracker, n.Who, hand, n.Look * 14f + Vector3.up * 3f);
                    Cue(CueKind.Fuse, n.Who, hand);
                    return true;
                case Tool.Double:
                    Drop(ThingKind.Double, n.Who, n.Pos, default, n.Face).Extra = (int)n.Kit.Weapon;
                    Cue(CueKind.Double, n.Who, n.Pos);
                    return true;
                default:
                    return ThrowHook(n, hand);
            }
        }

        static readonly Vector2[] around = { Vector2.zero, new Vector2(0f, 2.5f), new Vector2(0f, -2.5f), new Vector2(2.5f, 0f), new Vector2(-2.5f, 0f), new Vector2(0f, 5f) };

        bool ThrowHook(Ninja n, Vector3 hand)
        {
            var o = Ninjas[1 - n.Who];
            Vector3 a = n.Eye;
            foreach (var turn in around)
            {
                Vector3 look = Quaternion.Euler(-n.Pitch - turn.y, n.Yaw + turn.x, 0f) * Vector3.forward;
                bool hit = World.Ray(a, a + look * Rules.HookReach, Through.Lattice, out var h);
                float far = hit ? h.Far * Rules.HookReach : Rules.HookReach;
                // Somebody: it brings them in.
                if (o.Alive && !o.IsShadow && !o.Safe && Along(a, look, o.Chest, 0.6f, out float t) && t < far)
                {
                    Vector3 way = World.Flat(n.Pos - o.Pos);
                    Engage(n.Who);
                    Cue(CueKind.HookOut, n.Who, hand, 1f, o.Chest);
                    if (o.Covers(n.Pos)) { Cue(CueKind.Block, o.Who, o.Chest, 0.5f, way); o.Drain(0.2f); return true; }
                    Cue(CueKind.Hit, o.Who, o.Chest, 4f, way);
                    float gap = (o.Pos - n.Pos).magnitude;
                    o.Hurt(4f, 0.6f, Vector3.zero);
                    if (o.Alive) o.Yanked(way * Mathf.Clamp(gap * 1.7f, 4f, 14f) + Vector3.up * 3.2f);
                    return true;
                }
                if (!hit || h.Solid == null || h.Solid.Stuff == Stuff.Water || h.Solid.Stuff == Stuff.Earth || h.Solid.Stuff == Stuff.Snow || far < 2f) continue;
                // A wall with a top close above, or the top itself
                Vector3 to = h.At;
                bool ledge = false;
                if (Mathf.Abs(h.Out.y) < 0.6f)
                {
                    Vector3 inside = h.At - World.Flat(h.Out) * 0.2f;
                    float y = World.Top(inside.x, inside.z, h.At.y + 2.6f);
                    if (y > h.At.y - 0.1f && Above(h, inside, y, out var edge)) { to = edge + Vector3.up * 0.15f; ledge = true; }
                }
                else if (h.Out.y > 0f) { to = h.At + Vector3.up * 1f; ledge = true; }
                n.Reel(to, ledge, World.Flat(-h.Out));
                Cue(CueKind.HookOut, n.Who, hand, 0f, to);
                Noise(n.Who, to, Rules.HearRun);
                return true;
            }
            return false;
        }

        /// <summary>A line from a along way passes within r of p, t along it.</summary>
        static bool Along(Vector3 a, Vector3 way, Vector3 p, float r, out float t)
        {
            t = Vector3.Dot(p - a, way);
            return t > 0f && (a + way * t - p).sqrMagnitude < r * r;
        }

        // ------------------------------------------------------------------ what's lying and flying about

        void StepThings(float dt)
        {
            foreach (var t in Things)
            {
                if (!t.On) continue;
                t.Age += dt;
                var o = Ninjas[1 - t.Owner];
                switch (t.Kind)
                {
                    case ThingKind.Kunai:
                    case ThingKind.Dart:
                        if (t.Settled) { if (t.Age > 14f) t.On = false; }
                        else Fly(t, dt);
                        break;
                    case ThingKind.Spikes:
                    case ThingKind.Cracker:
                        if (!t.Settled) { Tumble(t, dt); break; }
                        if (t.Kind == ThingKind.Spikes)
                        {
                            if (t.Age > Rules.SpikesLast) { t.On = false; break; }
                            // Whoever goes carefully comes through unhurt.
                            if (o.Alive && !o.IsShadow && o.Mode != Mode.Air && !o.Sneaking && Mathf.Abs(o.Pos.y - t.Pos.y) < 0.35f && Flat(o.Pos - t.Pos) < Rules.SpikeSize && o.Hobbled <= 0f && Flat(o.Vel) > 0.5f)
                            {
                                o.Hobbled = Rules.SpikeFor;
                                Cue(CueKind.SpikeStep, o.Who, o.Pos);
                                Noise(o.Who, o.Pos, Rules.HearLand);
                                o.Hurt(Rules.SpikeDamage, 0.3f, Vector3.zero);
                                t.On = false;
                            }
                        }
                        break;
                    case ThingKind.Smoke:
                        if (t.Age > Rules.SmokeFor) t.On = false;
                        break;
                    case ThingKind.Double:
                        if (t.Age > Rules.DoubleLasts) Pop(t, null);
                        break;
                }
                if (t.On && t.Kind == ThingKind.Cracker && t.Age > Rules.FuseTime)
                {
                    float into = t.Age - Rules.FuseTime;
                    int due = (int)(into / 0.13f) + 1;
                    if (due > t.Extra)
                    {
                        t.Extra = due;
                        Cue(CueKind.Bang, t.Owner, t.Pos, due);
                        if (due % 4 == 1)
                        {
                            Noise(t.Owner, t.Pos, Rules.HearLoud);
                            foreach (var n in Ninjas)
                                if (n.Alive && !n.IsShadow && (n.Pos - t.Pos).magnitude < Rules.BangReach && World.Clear(t.Pos + Vector3.up * 0.3f, n.Chest, Through.Paper))
                                    n.Hurt(Rules.BangDamage, due == 1 ? 0.4f : 0f, World.Flat(n.Pos - t.Pos) * 2f);
                        }
                    }
                    if (into > Rules.BangFor) t.On = false;
                }
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void Tumble(Thing t, float dt)
        {
            t.Vel += Vector3.down * (14f * dt);
            Vector3 a = t.Pos, b = a + t.Vel * dt;
            if (World.Ray(a, b, Through.Nothing, out var h))
            {
                if (h.Out.y > 0.5f)
                {
                    if (t.Kind == ThingKind.Cracker && t.Vel.y < -4f) { t.Pos = h.At + h.Out * 0.02f; t.Vel = Vector3.Reflect(t.Vel, h.Out) * 0.35f; return; }
                    t.Pos = h.At + Vector3.up * 0.02f;
                    t.Settled = true;
                    if (t.Kind == ThingKind.Spikes) Cue(CueKind.SpikesDown, t.Owner, t.Pos);
                    return;
                }
                t.Pos = h.At + h.Out * 0.03f;
                t.Vel = Vector3.Reflect(t.Vel, h.Out) * 0.3f;
                return;
            }
            t.Pos = b;
            if (b.y < -20f) t.On = false;
        }

        void Fly(Thing t, float dt)
        {
            bool dart = t.Kind == ThingKind.Dart;
            t.Vel += Vector3.down * ((dart ? Rules.DartDrop : Rules.KunaiDrop) * dt);
            Vector3 a = t.Pos, b = a + t.Vel * dt, way = t.Vel.normalized;
            bool stop = World.Ray(a, b, Through.Paper, out var h);
            Vector3 end = stop ? h.At : b;
            float far = (end - a).magnitude;

            // Lamps in its way go out.
            for (int i = 0; i < World.Lit.Length; i++)
                if (World.Lit[i] && Near(a, way, far, Place.Lamps[i].At, 0.42f)) Light(i, false, t.Owner);
            int c = World.Leaves(a, end, leaves);
            for (int i = 0; i < c; i++) Tear(leaves[i], a, end, 0, dart ? 0.1f : 0.3f, t.Owner);

            foreach (var x in Things)
                if (x.On && x.Kind == ThingKind.Double && x.Owner != t.Owner && Near(a, way, far, x.Pos + Vector3.up * 1f, 0.55f)) { t.On = false; Pop(x, null); return; }

            var o = Ninjas[1 - t.Owner];
            if (o.Alive && !o.IsShadow && !o.Safe && Body(a, way, far, o, out Vector3 at))
            {
                Calmless(o);
                if (!dart) Engage(t.Owner); // a dart gives nobody away
                if (o.Covers(a) && !dart)
                {
                    if (o.Parries)
                    {
                        // Back where it came from
                        Vector3 back = (Ninjas[t.Owner].Chest - at).normalized;
                        t.Owner = o.Who;
                        t.Pos = at + back * 0.3f;
                        t.Vel = back * (Rules.KunaiSpeed * 0.9f) + Vector3.up * 0.6f;
                        Cue(CueKind.Deflect, o.Who, at, 1f, back);
                        return;
                    }
                    Cue(CueKind.Block, o.Who, at, 0.3f, -way);
                    o.Drain(0.12f);
                    t.On = false;
                    return;
                }
                t.On = false;
                if (dart)
                {
                    o.Poison = Rules.PoisonFor;
                    Cue(CueKind.DartHit, o.Who, at, 1f, way);
                    o.Hurt(Rules.DartDamage, 0f, Vector3.zero);
                    return;
                }
                bool head = at.y > o.Pos.y + 1.35f;
                Cue(CueKind.KunaiHit, o.Who, at, head ? 1f : 0f, way);
                o.Hurt(head ? Rules.KunaiHead : Rules.KunaiDamage, 0.28f, World.Flat(way) * 1.5f);
                return;
            }
            t.Pos = end;
            if (stop)
            {
                t.Settled = true;
                t.Age = 0f;
                t.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                if (h.Solid != null && h.Solid.Stuff == Stuff.Water) t.On = false;
                Cue(CueKind.KunaiStuck, t.Owner, end, dart ? 0f : 1f, h.Out);
                if (!dart) Noise(t.Owner, end, Rules.HearRun);
            }
            else if (t.Age > 4f) t.On = false;
        }

        void Calmless(Ninja o) => o.Calm = Mathf.Min(o.Calm, 1.3f);

        static bool Near(Vector3 a, Vector3 way, float far, Vector3 p, float r)
        {
            float t = Mathf.Clamp(Vector3.Dot(p - a, way), 0f, far);
            return (a + way * t - p).sqrMagnitude < r * r;
        }

        /// <summary>A line meets somebody's body.</summary>
        static bool Body(Vector3 a, Vector3 way, float far, Ninja o, out Vector3 at)
        {
            at = a;
            for (float y = 0.25f; y <= o.Size - 0.1f; y += 0.18f)
            {
                Vector3 p = o.Pos + Vector3.up * y;
                if (!Near(a, way, far, p, y > 1.4f ? 0.2f : 0.34f)) continue;
                at = a + way * Mathf.Clamp(Vector3.Dot(p - a, way), 0f, far);
                return true;
            }
            return false;
        }

        /// <summary>A straw double gives up the ghost, in the face of whoever fell for it.</summary>
        void Pop(Thing t, Ninja by)
        {
            t.On = false;
            Cue(CueKind.DoublePop, t.Owner, t.Pos + Vector3.up);
            Noise(t.Owner, t.Pos, Rules.HearDash);
            if (by != null) by.Daze(0.45f, Act.Stunned);
        }
    }

    public sealed partial class Ninja
    {
        /// <summary>Off its feet, on somebody's hook.</summary>
        public void Yanked(Vector3 vel)
        {
            Vel = vel;
            jumped = true;
            offGround = 9f;
            Go(Mode.Air);
        }
    }
}
