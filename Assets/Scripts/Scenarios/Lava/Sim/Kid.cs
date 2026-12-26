using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>What a player does in one step. Move and Look are as in Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Jump, Act: pressed since the last step. Hold: the jump button is still down.</summary>
        public bool Jump, Hold, Act;
    }

    public enum Doing : byte { Ground, Air, Mantle, Hang, Rail, Burn, Safe }

    /// <summary>One of the two: feet, hands, and the seat of their pants.</summary>
    public sealed class Kid
    {
        public readonly int Who;
        readonly House house;

        public Doing Doing = Doing.Ground;
        public float DoingFor;
        /// <summary>The soles.</summary>
        public Vector3 At, Vel;
        /// <summary>Which way they look (the camera) and which way the body faces, in degrees; 0 is +z.</summary>
        public float Yaw, Pitch, Face;
        /// <summary>Which way they want to go, in the house. Length ≤ 1.</summary>
        public Vector3 Wish;
        /// <summary>Seconds they can't do anything after a knock, and nothing can touch them after a burn.</summary>
        public float Stunned, Ghost;
        /// <summary>Steps taken, for the legs: one round is two of them.</summary>
        public float Stride;
        /// <summary>Seconds since they last threw or shoved something: the arms show it.</summary>
        public float Threw = 9f, Shoved = 9f;
        public int Burns;
        /// <summary>Which cushion is under their arm, or -1.</summary>
        public int Holds = -1;
        /// <summary>Metres along the course, and which way it goes from here.</summary>
        public float Along, Heading;
        public Solid Ground;
        public Grip Grip;
        public int Rail = -1;
        /// <summary>1, or a little more for whoever is far behind.</summary>
        public float Hurry = 1f;

        public Action<Happening, Vector3, float> Tell = (a, b, c) => { };

        /// <summary>Where a burn takes them back to.</summary>
        Solid safe;
        Vector3 safeAt, from, spot;
        float stood, since, wanted, lookedAgo = 9f, letGo = 9f, offRail = 9f, down, railAt, railSpeed;
        int key = -1;

        public Kid(House house, int who)
        {
            this.house = house; Who = who;
            At = new Vector3(who == 0 ? -House.Start.x : House.Start.x, House.Start.y, House.Start.z);
            safe = house.Named("Chest");
            safeAt = safe.In(new Vector3(safe.At.x + (who == 0 ? -0.3f : 0.3f), safe.Top, safe.At.z));
        }

        public Vector3 Safe => safe.Out(safeAt);

        public static Vector3 Dir(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); }
        static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Do(Doing d) { Doing = d; DoingFor = 0f; }

        /// <summary>For tests: puts them somewhere.</summary>
        public void Put(Vector3 at) { At = at; Vel = Vector3.zero; Ground = null; Along = House.Along(at, Nearest(at), out Heading); Do(Doing.Air); }

        static float Nearest(Vector3 at)
        {
            float best = float.MaxValue, along = 0f;
            for (int i = 0; i + 1 < House.Path.Length; i++)
            {
                Vector3 a = House.Path[i], d = House.Path[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(at - a, d) / d.sqrMagnitude), far = (a + d * t - at).sqrMagnitude;
                if (far < best) { best = far; along = House.Mark[i] + t * (House.Mark[i + 1] - House.Mark[i]); }
            }
            return along;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Pad pad, float time, float dt)
        {
            DoingFor += dt; since += dt; lookedAgo += dt; letGo += dt; offRail += dt; Threw += dt; Shoved += dt;
            Stunned = Mathf.Max(0f, Stunned - dt);
            Ghost = Mathf.Max(0f, Ghost - dt);
            Look(pad, dt);
            Wish = Dir(Yaw + 90f) * pad.Move.x + Dir(Yaw) * pad.Move.y;
            if (Wish.sqrMagnitude > 1f) Wish.Normalize();
            if (Stunned > 0f || Doing == Doing.Safe) Wish = Vector3.zero;
            wanted = pad.Jump ? Rules.JumpBuffer : Mathf.Max(0f, wanted - dt);

            switch (Doing)
            {
                case Doing.Mantle: Climb(dt); break;
                case Doing.Hang: Hanging(dt); break;
                case Doing.Rail: Slide(dt); break;
                case Doing.Burn: Fly(); break;
                case Doing.Safe: Rest(dt); break;
                default: Free(pad, time, dt); break;
            }
            if (Doing != Doing.Burn && Doing != Doing.Safe) Scorch(time);
            Along = House.Along(At, Along, out Heading);
        }

        void Look(Pad pad, float dt)
        {
            if (pad.Look.sqrMagnitude > 1e-6f) lookedAgo = 0f;
            Yaw = Mathf.Repeat(Yaw + pad.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + pad.Look.y, -35f, 40f);
            // Left alone, the view turns back along the course.
            if (lookedAgo < 1.1f) return;
            float back = Mathf.Clamp01((lookedAgo - 1.1f) / 0.6f) * 2.8f * dt;
            Yaw = Mathf.Repeat(Yaw + Mathf.DeltaAngle(Yaw, Heading) * back + 180f, 360f) - 180f;
            Pitch = Mathf.Lerp(Pitch, 0f, back);
        }

        void Turn(Vector3 to, float speed)
        {
            if (to.x * to.x + to.z * to.z > 0.02f) Face = Mathf.MoveTowardsAngle(Face, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, speed);
            Face = Mathf.Repeat(Face + 180f, 360f) - 180f;
        }

        // ---------------------------------------------------------------- on foot and in the air

        void Free(Pad pad, float time, float dt)
        {
            bool on = Doing == Doing.Ground;
            float speed = Rules.Run * Hurry;
            Vector3 flat = Level(Vel);
            if (on && Ground == house.Roller)
            {
                // It's the chair that moves; they only keep their balance on it.
                Vector3 middle = Level(Ground.At - At);
                Vector3 want = Level(Ground.Vel) + middle * 7f;
                Vel.x = want.x; Vel.z = want.z;
            }
            else if (on)
            {
                Vector3 floor = Ground != null ? Level(Ground.VelAt(At)) : Vector3.zero, need = Wish * speed + floor - flat;
                float most = (Wish.sqrMagnitude < 0.01f ? Rules.Brake : Rules.Accel) * (Stunned > 0f ? 0.25f : 1f) * dt, n = need.magnitude;
                Vel += n > most ? need * (most / n) : need;
                Stride += (Level(Vel) - floor).magnitude * dt / 1.5f;
            }
            else if (Wish.sqrMagnitude > 0.01f || Stunned <= 0f)
            {
                // Whoever comes flying in faster than they can run stays that fast, as long as they lean into it.
                float fast = flat.magnitude, along = fast > 0.1f ? Vector3.Dot(flat / fast, Wish) : 0f;
                if (fast > speed && along > 0.5f) speed = Mathf.Max(speed, fast - 2.5f * dt);
                Vector3 need = Wish * speed - flat;
                float most = (Wish.sqrMagnitude < 0.01f ? 0.45f : 1f) * Rules.AirAccel * dt, n = need.magnitude;
                Vel += n > most ? need * (most / n) : need;
            }
            Turn(Wish, (on ? 900f : 520f) * dt);

            if (wanted > 0f && Stunned <= 0f && (on || since < Rules.Coyote))
            {
                Vel.y = Mathf.Max(Rules.Jump, Ground != null ? Ground.Bounce : 0f) + (Ground != null && Ground.Way != Way.Float && Ground.Way != Way.Cushion ? Mathf.Max(0f, Ground.VelAt(At).y) : 0f);
                Tell(Ground != null && Ground.Bounce > Rules.Jump ? Happening.Bounce : Happening.Jump, At, 1f);
                wanted = 0f; since = 9f;
                Leave();
                on = false;
            }

            Vel.y -= Rules.Gravity * (Doing == Doing.Air && Vel.y > 0f && !pad.Hold && since > 1f ? Rules.CutShort : 1f) * dt;
            float fall = -Vel.y;
            At += Vel * dt;
            Solid stand = Push(time);
            // Before it melts, the carpet is just a carpet.
            float floorAt = House.LavaAt(At);
            bool carpet = At.y < floorAt + 0.02f && At.y > floorAt - 0.4f && time < House.MeltsAt(At);
            if (carpet) { At.y = floorAt; Vel.y = Mathf.Max(0f, Vel.y); }

            if (stand != null && Doing == Doing.Air)
            {
                if (stand.Way == Way.Popper) { Pop(stand, 1f, Happening.Toast); stand = null; }
                else if (stand.Bounce > 0f && fall > 3f && (pad.Hold || wanted > 0f)) { Pop(stand, 1f, Happening.Bounce); stand = null; }
                else
                {
                    if (fall > 2f) Tell(stand.Soft ? Happening.Flop : Happening.Land, At, fall);
                    if (stand.Soft) { Vel.x *= 0.55f; Vel.z *= 0.55f; }
                    if (stand == house.Roller) house.Rolling = Mathf.Clamp(house.Rolling * 0.3f + Vel.x * 0.85f, -5f, 5f);
                }
            }
            else if (stand != null && stand.Way == Way.Popper) { Pop(stand, 1f, Happening.Toast); stand = null; }

            if (stand != null || carpet)
            {
                if (stand != Ground) { stood = 0f; key = -1; }
                Ground = stand; since = 0f;
                if (Doing != Doing.Ground) Do(Doing.Ground);
                Stood(dt);
            }
            else if (Doing == Doing.Ground) { down = 0f; Leave(); }
            if (Doing == Doing.Air) { down += dt; if (!Catch()) Ledge(); }
        }

        void Pop(Solid s, float much, Happening how)
        {
            Vel.y = s.Bounce * much;
            Ground = s;
            since = 9f; wanted = 0f;
            Tell(how, At, s.Bounce);
        }

        void Leave() { if (Doing == Doing.Ground) { Do(Doing.Air); down = 0f; } }

        void Stood(float dt)
        {
            stood += dt;
            if (Ground == null) return;
            bool still = Ground.Way == Way.Still || Ground.Way == Way.Keys || Ground.Way == Way.Tipper && house.Fallen;
            if (still && stood > 0.22f && Ground.Half.x > 0.15f && Ground.Half.z > 0.15f) { safe = Ground; safeAt = safe.In(safe.Over(At, 0.3f)); }
            if (Ground.Way == Way.Keys)
            {
                int now = Mathf.Clamp((int)((Ground.In(At).x / Ground.Half.x + 1f) * 11f), 0, 21);
                if (now != key) { key = now; Tell(Happening.Key, At, now); }
            }
            if (Ground.Way == Way.Couch) { Do(Doing.Safe); Vel = Vector3.zero; spot = Ground.Over(At, 0.34f); from = At; Tell(Happening.Safe, At, 1f); }
        }

        /// <summary>Out of whatever the body has got into. Returns what it stands on, if anything.</summary>
        Solid Push(float time)
        {
            Solid stand = null;
            float steepest = 0.6f;
            for (int round = 0; round < 3; round++)
            {
                bool touched = false;
                foreach (var s in house.Solids)
                {
                    if (s.Off || Far(s)) continue;
                    for (int ball = 0; ball < 3; ball++)
                    {
                        Vector3 mid = At + new Vector3(0f, ball == 0 ? Rules.Low : ball == 1 ? Rules.Middle : Rules.High, 0f);
                        float far = s.Distance(mid, out Vector3 n) - Rules.Body;
                        if (far >= 0f) continue;
                        touched = true;
                        // Low edges are for walking up. Something that sinks doesn't push anybody under.
                        if (ball == 0 && Doing == Doing.Ground && n.y < 0.6f && s.Way != Way.Wall && s.Lean == 0f && s.Top - At.y < Rules.Step && s.Top > At.y) { At.y = s.Top; stand = s; steepest = 1f; continue; }
                        At -= n * far;
                        Vector3 v = Vel - s.VelAt(mid - n * Rules.Body);
                        float into = Vector3.Dot(v, n);
                        if (into < 0f)
                        {
                            if (into < -3f && n.y < 0.5f && ball > 0) Tell(Happening.Bump, mid - n * Rules.Body, -into);
                            Vel -= n * into;
                        }
                        if (s.Way == Way.Tipper && !house.Fallen && n.y < 0.6f && n.x > 0.5f && into < -1f && house.Tipping <= 0f) { house.Tipping = Mathf.Clamp(-into * 0.16f, 0.35f, 0.9f); Tell(Happening.Tips, s.At, 1f); }
                        if (ball == 0 && n.y > steepest) { stand = s; steepest = n.y; }
                    }
                }
                if (!touched) break;
            }
            // Something that sinks, or goes round a bend: keep the feet on it.
            if (stand == null && Doing == Doing.Ground && Ground != null && !Ground.Off && Vel.y <= 0.6f + Mathf.Max(0f, Ground.VelAt(At).y))
            {
                float far = Ground.Distance(At + new Vector3(0f, Rules.Low, 0f), out Vector3 n) - Rules.Body;
                if (far < 0.12f && n.y > 0.6f)
                {
                    At.y -= far / n.y;
                    Vector3 v = Vel - Ground.VelAt(At);
                    Vel -= n * Vector3.Dot(v, n);
                    stand = Ground;
                }
            }
            return stand;
        }

        bool Far(Solid s)
        {
            float wide = s.Half.x + s.Half.z + (s.Way == Way.Tipper ? 3f : 0f) + 1f;
            return Mathf.Abs(s.At.x - At.x) > wide || Mathf.Abs(s.At.z - At.z) > wide || s.At.y - s.Half.y > At.y + 2.6f || s.At.y + s.Half.y + (s.Way == Way.Tipper ? 1f : 0f) < At.y - 1f;
        }

        // ---------------------------------------------------------------- up on to things

        Solid ledge;
        Vector3 ledgeAt;
        float climbs;

        void Ledge()
        {
            if (Vel.y > 3f || Stunned > 0f) return;
            Vector3 go = Wish.sqrMagnitude > 0.05f ? Wish.normalized : Level(Vel).normalized;
            if (go == Vector3.zero) return;
            foreach (var s in house.Solids)
            {
                if (s.Off || s.Way == Way.Wall || s.Lean != 0f || s.Half.x < 0.12f || s.Half.z < 0.12f || Far(s)) continue;
                float up = s.Top - At.y;
                if (up < 0.1f || up > Rules.Reach || Vel.y > 0f && Vel.y * Vel.y / (2f * Rules.Gravity) > up + 0.04f) continue;
                Vector3 over = s.Over(At, 0.02f), to = Level(over - At);
                float far = to.magnitude;
                if (far < 0.03f || far > Rules.Body + 0.2f || Vector3.Dot(to / far, go) < 0.25f) continue;
                ledge = s; from = At; ledgeAt = s.In(s.Over(At, 0.24f)); climbs = 0.14f + 0.2f * up;
                Do(Doing.Mantle);
                Ground = s;
                Tell(Happening.Mantle, At, up);
                return;
            }
        }

        void Climb(float dt)
        {
            Vector3 to = ledge.Out(ledgeAt), was = At;
            float t = Mathf.Min(1f, DoingFor / climbs), up = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.4f)), on = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.8f - 0.8f));
            At = new Vector3(Mathf.Lerp(from.x, to.x, on), Mathf.Lerp(from.y, to.y + 0.01f, up), Mathf.Lerp(from.z, to.z, on));
            Turn(to - from, 900f * dt);
            if (t < 1f) return;
            Vel = Level(ledge.VelAt(At)) + Wish * 2.6f;
            Ground = ledge; since = 0f; stood = 0f;
            Do(Doing.Ground);
        }

        // ---------------------------------------------------------------- lamps, and the banister

        /// <summary>Whether there's something to catch hold of.</summary>
        bool Catch()
        {
            if (Stunned > 0f) return false;
            if (letGo > 0.45f)
                foreach (var g in house.Grips)
                {
                    if (g.By >= 0) continue;
                    float up = g.At.y - At.y;
                    if (up < Rules.Hang - 0.45f || up > Rules.Hang + 0.3f || Level(g.At - At).magnitude > Rules.HangNear) continue;
                    Grip = g; g.By = Who; from = At;
                    if (g.Blade < 0) { Vector3 v = Vel * (0.8f / (g.Length + 0.75f)); g.Swing = g.Swing * 0.3f + new Vector2(v.x, v.z); }
                    Do(Doing.Hang);
                    Tell(Happening.Grab, g.At, 1f);
                    return true;
                }
            if (offRail > 0.5f && Vel.y < 1.5f)
                for (int i = 0; i < house.Rails.Count; i++)
                {
                    var r = house.Rails[i];
                    Vector3 way = r.Way;
                    float t = Vector3.Dot(At - r.A, way);
                    if (t < -0.35f || t > r.Length - 0.4f) continue;
                    t = Mathf.Clamp(t, 0f, r.Length);
                    Vector3 d = At - (r.A + way * t);
                    if (Level(d).magnitude > 0.45f || d.y < -0.45f || d.y > 0.4f) continue;
                    Rail = i; railAt = t; railSpeed = Mathf.Max(2.5f, Vector3.Dot(Vel, way)); from = d;
                    Do(Doing.Rail);
                    Tell(Happening.Rail, At, 1f);
                    return true;
                }
            return false;
        }

        void Hanging(float dt)
        {
            Vector3 hands = Grip.At - Vector3.up * Rules.Hang;
            if (Grip.Blade < 0) hands += new Vector3(Grip.Lean.x, 0f, Grip.Lean.y) * 0.25f;
            At = Vector3.Lerp(from, hands, Mathf.Clamp01(DoingFor / 0.12f));
            Vel = Grip.Vel;
            Turn(Wish.sqrMagnitude > 0.05f ? Wish : Level(Vel), 360f * dt);
            if (wanted <= 0f || DoingFor < 0.1f) return;
            Vector3 way = Level(Vel) * 1.12f + Wish * (Grip.Blade >= 0 ? 2.8f : 1.9f);
            Vel = way + Vector3.up * (Mathf.Max(0f, Grip.Vel.y) * 0.5f + 4.9f);
            Tell(Happening.LetGo, Grip.At, 1f);
            LetGo();
        }

        public void LetGo()
        {
            if (Grip != null) Grip.By = -1;
            Grip = null; letGo = 0f; wanted = 0f; since = 9f; Ground = null;
            if (Doing == Doing.Hang) Do(Doing.Air);
        }

        void Slide(float dt)
        {
            var r = house.Rails[Rail];
            Vector3 way = r.Way;
            railSpeed += (Rules.Gravity * (-way.y - 0.1f * Level(way).magnitude) - 0.012f * railSpeed * railSpeed) * dt;
            railAt += railSpeed * dt;
            At = r.A + way * railAt + from * Mathf.Clamp01(1f - DoingFor / 0.15f);
            Vel = way * railSpeed;
            Turn(way, 700f * dt);
            Vector3 flat = Level(way).normalized;
            if (wanted > 0f && DoingFor > 0.08f) { Vel = flat * railSpeed * 0.92f + Vector3.up * 6.4f + Wish * 1.5f; Tell(Happening.Jump, At, 1f); OffRail(); }
            else if (railAt >= r.Length) { Vel = flat * railSpeed * 0.92f + Vector3.up * 3.6f; Tell(Happening.Launch, At, railSpeed); OffRail(); }
        }

        void OffRail() { Rail = -1; offRail = 0f; wanted = 0f; since = 9f; Ground = null; Do(Doing.Air); }

        // ---------------------------------------------------------------- ouch

        void Scorch(float time)
        {
            if (Doing == Doing.Mantle) return;
            float lava = House.LavaAt(At);
            if (At.y < lava + 0.05f && time >= House.MeltsAt(At)) { Burn(1f); return; }
            if (Ghost > 0f) return;
            if (Doing == Doing.Ground && Ground != null && Ground.Hot) { Burn(0.5f); return; }
            foreach (var g in house.Geysers)
                if (g.State(time) >= 1f && Level(g.At - At).magnitude < Rules.GeyserWide + Rules.Body * 0.7f && At.y < g.At.y + Rules.GeyserHigh && At.y > g.At.y - 0.5f) { Burn(0.8f); return; }
        }

        public void Burn(float much)
        {
            LetGo();
            Rail = -1;
            Burns++;
            from = At; spot = Safe;
            Vel = Vector3.zero; Ground = null; Stunned = 0f;
            Do(Doing.Burn);
            Tell(Happening.Burn, At, much);
        }

        /// <summary>Up like a rocket, pants on fire, and back to where it was still safe.</summary>
        void Fly()
        {
            float t = Mathf.Clamp01(DoingFor / Rules.BurnTime), go = Mathf.SmoothStep(0f, 1f, t);
            Vector3 was = At;
            float rise = Mathf.Max(0.6f, Mathf.Max(from.y, spot.y) + 1.9f - Mathf.Lerp(from.y, spot.y, 0.5f));
            At = Vector3.Lerp(from, spot, go) + Vector3.up * (4f * rise * t * (1f - t));
            Vel = (At - was) * 60f;
            Turn(spot - from, 6f);
            if (t < 1f) return;
            At = spot; Vel = Vector3.zero;
            Ground = safe; since = 0f; stood = 0f;
            Ghost = Rules.Ghost; Holds = -1;
            Do(Doing.Ground);
            Tell(Happening.Back, At, 1f);
        }

        void Rest(float dt)
        {
            Vector3 was = At;
            At = Vector3.Lerp(from, spot, Mathf.SmoothStep(0f, 1f, DoingFor / 0.5f)) + Vector3.up * (0.22f * Mathf.Abs(Mathf.Sin(DoingFor * 7f)) * Mathf.Clamp01(DoingFor * 2f));
            Vel = (At - was) / Mathf.Max(dt, 1e-4f);
            Turn(new Vector3(1f, 0f, 0f), 400f * dt);
        }

        // ---------------------------------------------------------------- the other one

        /// <summary>A shove or a cushion in the back.</summary>
        public void Knock(Vector3 push, float stun)
        {
            if (Ghost > 0f || Doing == Doing.Burn || Doing == Doing.Safe) return;
            if (Doing == Doing.Hang) LetGo();
            if (Doing == Doing.Rail) OffRail();
            Vel = Level(Vel) * 0.4f + push;
            Stunned = stun;
            since = 9f;
            if (Doing != Doing.Air) { Do(Doing.Air); down = 0f; }
        }

        public bool Free_ => Doing == Doing.Ground || Doing == Doing.Air;

        /// <summary>Off the other one's head.</summary>
        public void Hop() { Vel.y = Rules.Stomp; since = 9f; Ground = null; if (Doing == Doing.Ground) Leave(); }
    }
}
