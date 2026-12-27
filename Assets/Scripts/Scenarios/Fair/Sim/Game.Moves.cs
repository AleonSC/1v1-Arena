using UnityEngine;

namespace Fair.Sim
{
    public sealed partial class Game
    {
        /// <summary>How long the crowd takes to hand somebody on.</summary>
        public const float Handed = 1.35f;

        static void Go(Toon p, Act act) { p.Act = act; p.T = 0f; }

        void Hand(Toon p, Vector3 to)
        {
            p.From = p.Pos; p.Vel = to; p.Stun = 0f; p.Boost = 0f;
            Go(p, Act.Toss);
            Tell(Ev.Caught, p.Who, p.Pos);
        }

        /// <summary>The one behind is a little faster.</summary>
        float Keen(Toon p) => 1f + 0.14f * Mathf.Clamp01((Other(p).Pos.z - p.Pos.z - 4f) / 12f);

        void Move(Toon p, Stick s, float dt)
        {
            p.T += dt; p.Lunged += dt;
            p.Stun = Mathf.Max(0f, p.Stun - dt); p.Safe = Mathf.Max(0f, p.Safe - dt); p.Boost = Mathf.Max(0f, p.Boost - dt); p.Rest = Mathf.Max(0f, p.Rest - dt);
            float back = p.Act == Act.Climb ? 3.7f : p.Act == Act.Ride ? 4.1f : p.Act == Act.Drop || p.Act == Act.Toss ? 4.2f : There[p.Who] ? 2.1f : Roofs(p) ? 3.7f : 3.0f;
            p.Back = Mathf.Lerp(p.Back, back, 1f - Mathf.Exp(-dt * 4f));
            bool jump = s.Jump && !p.Held.Jump;
            switch (p.Act)
            {
                case Act.Booth: return;
                case Act.Foot: case Act.Air: Walk(p, s, jump, dt); break;
                case Act.Sag: Sag(p, s, dt); break;
                case Act.Ride: Ride(p, s, jump, dt); break;
                case Act.Climb: Climb(p, s, jump, dt); break;
                case Act.Perch: p.Pos = Vector3.Lerp(p.From, Track.Seat(p.Who), Mathf.SmoothStep(0f, 1f, p.T / 0.4f)); return;
                case Act.Drop: Drop(p, s, dt); break;
                case Act.Toss:
                    float u = Mathf.Clamp01(p.T / Handed);
                    p.Pos = Vector3.Lerp(p.From, p.Vel, u) + Vector3.up * (2.6f * 4f * u * (1f - u));
                    if (u < 1f) return;
                    // Onto a roof they come down as fast as they were thrown
                    p.Vel = Vector3.up * (p.Vel.y > 1f ? (p.Vel.y - p.From.y - 4f * 2.6f) / Handed : 0f); Go(p, Act.Air);
                    break;
            }
            if (p.Act == Act.Toss) return;
            float wide = Track.HalfWide(p.Pos.z) - (p.Act == Act.Climb ? 0.2f : 0f), before = At > 0 ? Track.Gate[At - 1] - (At == 5 ? 0f : 1.5f) : -3.6f;
            if (p.Pos.x < -wide) { p.Pos.x = -wide; p.Vel.x = Mathf.Max(0f, p.Vel.x); }
            if (p.Pos.x > wide) { p.Pos.x = wide; p.Vel.x = Mathf.Min(0f, p.Vel.x); }
            if (p.Pos.z < before) { p.Pos.z = before; p.Vel.z = Mathf.Max(0f, p.Vel.z); }
            if (Stop != Stop.Hoop && p.Pos.z > Track.Gate[At]) { p.Pos.z = Track.Gate[At]; p.Vel.z = Mathf.Min(0f, p.Vel.z); }
        }

        /// <summary>In the air over the tents, or in one.</summary>
        bool Roofs(Toon p) => At == (int)Stop.Clowns && (p.Act == Act.Air || p.Act == Act.Sag) && p.Pos.z > Track.PackedFrom && p.Pos.z < Track.StageFrom;

        /// <summary>From roof to roof the eye doesn't go up and down quite as much as they do.</summary>
        void Trail(Toon p, float was, float dt)
        {
            if (Roofs(p)) p.Lag -= p.Pos.y - was;
            p.Lag *= Mathf.Exp(-15f * dt);
        }

        // ---------------------------------------------------------------- on their feet

        void Walk(Toon p, Stick s, bool jump, float dt)
        {
            bool ground = p.Act == Act.Foot;
            var turn = Quaternion.Euler(0f, p.Yaw, 0f);
            var wish = p.Stun > 0f ? Vector3.zero : turn * new Vector3(s.Move.x, 0f, s.Move.y);
            float top = p.Boost > 0f ? Rules.HeadOn : ground ? Rules.Run * (There[p.Who] ? 0.75f : 1f) : Rules.Fly;
            var flat = new Vector3(p.Vel.x, 0f, p.Vel.z);
            bool roofs = Roofs(p);
            flat = Vector3.MoveTowards(flat, roofs ? Drawn(p, wish * (top * Keen(p))) : wish * (top * Keen(p)), (ground ? p.Stun > 0f ? 9f : Rules.Quick : p.Boost > 0f ? 5f : roofs && wish.sqrMagnitude > 0.05f ? Rules.Swerve : Rules.Drift) * dt);
            float up = p.Vel.y;
            if (ground && jump && p.Stun <= 0f) { up = Rules.Leap; ground = false; Go(p, Act.Air); p.Jumped = true; Tell(Ev.Jump, p.Who, p.Pos); }
            if (!ground) up -= Rules.Fall * dt;
            p.Vel = new Vector3(flat.x, up, flat.z);
            var from = p.Pos;
            p.Pos += p.Vel * dt;
            p.Stride += flat.magnitude * dt;

            Walls(p, from, wish);
            if (p.Act == Act.Air) ground = false;
            if (At == (int)Stop.Cups) Crowd(p, wish);
            if (At >= (int)Stop.Hoop && p.Pos.z > Track.Shelf - 0.42f && p.Pos.z < 213f && p.Pos.y < Track.ShelfHigh - 0.3f)
            {
                p.Pos.z = Track.Shelf - 0.36f; p.Vel = Vector3.zero; p.Lunged = 0.4f; p.Stun = 0f;
                Go(p, Act.Climb); Tell(Ev.Grab, p.Who, p.Pos);
                return;
            }
            if (At == (int)Stop.Clowns && Canvas(p, s)) return;
            if (At == (int)Stop.Clowns && p.Pos.z > Track.PackedFrom && p.Pos.z < Track.PackedTo && p.Pos.y < 0.75f && p.Vel.y <= 0f)
            {
                var t = Track.Tents[p.Home];
                Hand(p, new Vector3(t.X, t.High + 0.3f, t.Z));
                return;
            }
            if (At >= (int)Stop.Holes && p.Pos.z > Track.WaterFrom && p.Pos.z < Track.WaterTo)
            {
                if (p.Pos.y > Track.Water + 0.05f) { Go2Air(p); return; }
                p.Vel.y = 0f; p.Vel.z = Mathf.Max(p.Vel.z, 4f);
                Go(p, Act.Ride); Tell(Ev.Splash, p.Who, p.Pos);
                return;
            }

            float floor = Track.Floor(p.Pos.x, p.Pos.y, p.Pos.z, At);
            // Over the edge of the ski ball ramp
            if (p.Act == Act.Foot && from.z < Track.LipTo - 0.05f && p.Pos.z >= Track.LipTo - 0.05f && from.y > 0.7f) { p.Vel.y = 6.4f; p.Vel.z = Mathf.Max(p.Vel.z, 5.5f); Go(p, Act.Air); Tell(Ev.Ramp, p.Who, p.Pos); return; }
            if (p.Act == Act.Foot)
            {
                if (p.Pos.y > floor + Rules.Step) { Go2Air(p); return; }
                p.Pos.y = floor; p.Vel.y = 0f;
            }
            else if (p.Vel.y <= 0f && p.Pos.y <= floor)
            {
                if (p.Vel.y < -4f) Tell(Ev.Land, p.Who, p.Pos);
                p.Pos.y = floor; p.Vel.y = 0f; p.Jumped = false; p.Boost = 0f;
                Go(p, Act.Foot);
            }
        }

        static void Go2Air(Toon p) { if (p.Act != Act.Air) Go(p, Act.Air); }

        /// <summary>Boxes that stand in the way. What isn't too high they hop over by themselves, but that's slower than a jump.</summary>
        void Walls(Toon p, Vector3 from, Vector3 wish)
        {
            foreach (var b in Track.Blocks)
            {
                if (At > b.Until || p.Pos.y + Rules.Step >= b.High.y) continue;
                float r = Rules.Body;
                if (p.Pos.x < b.Low.x - r || p.Pos.x > b.High.x + r || p.Pos.z < b.Low.z - r || p.Pos.z > b.High.z + r) continue;
                bool side = from.x <= b.Low.x - r || from.x >= b.High.x + r;
                float into = side ? (b.Low.x + b.High.x) * 0.5f - from.x : (b.Low.z + b.High.z) * 0.5f - from.z, along = side ? wish.x : wish.z;
                if (side) { p.Pos.x = from.x < b.Low.x ? b.Low.x - r : b.High.x + r; } else p.Pos.z = from.z < (b.Low.z + b.High.z) * 0.5f ? b.Low.z - r : b.High.z + r;
                Hop(p, b.High.y, along * into > 0.1f);
                if (p.Act == Act.Foot) { if (side) p.Vel.x = 0f; else p.Vel.z = 0f; }
            }
            if (At != (int)Stop.Clowns) return;
            foreach (var t in Track.Tents)
            {
                var d = new Vector3(p.Pos.x - t.X, 0f, p.Pos.z - t.Z);
                if (d.sqrMagnitude > t.R * t.R || p.Pos.y + 0.55f > t.Low) continue;
                var at = new Vector3(t.X, p.Pos.y, t.Z) + d.normalized * (t.R + 0.02f);
                p.Pos = at;
                Hop(p, t.Low, Vector3.Dot(wish, d) < -0.1f, 0.9f);
            }
        }

        /// <summary>keep: how much of their speed. Below 0: about half.</summary>
        void Hop(Toon p, float high, bool pushing, float keep = -1f)
        {
            // Off the ground as well: they get hold of the edge
            if (!pushing || p.Stun > 0f || high - p.Pos.y > Rules.Vault || p.Vel.y > 1.5f) return;
            p.Vel.y = Mathf.Sqrt(2f * Rules.Fall * (high - p.Pos.y + 0.12f)); p.Vel.x *= keep < 0f ? 0.5f : keep; p.Vel.z *= keep < 0f ? 0.55f : keep;
            Go(p, Act.Air);
            Tell(Ev.Vault, p.Who, p.Pos);
        }

        /// <summary>Tents catch them, and throw them back up a moment later. True: they've just come down on one.</summary>
        bool Canvas(Toon p, Stick s)
        {
            if (p.Vel.y > 0f) return false;
            for (int i = 0; i < Track.Tents.Length; i++)
            {
                var t = Track.Tents[i];
                float roof = Track.Roof(t, p.Pos.x, p.Pos.z);
                if (roof < 0f || p.Pos.y > roof || p.Pos.y < roof - 1.1f) continue;
                p.From = p.Pos; p.Home = i; p.Stun = 0f;
                p.Fell = Mathf.Min(-p.Vel.y, 12f);
                p.Top = Mathf.Max(t.Low, Track.Roof(t, p.Pos.x + p.Vel.x * Rules.Sink, p.Pos.z + p.Vel.z * Rules.Sink));
                p.Spring = s.Jump ? Rules.Bound : Rules.Bounce;
                Go(p, Act.Sag);
                Tell(Ev.Dip, p.Who, p.Pos, 0, i);
                return true;
            }
            return false;
        }

        /// <summary>In the canvas: it slows them down, turns them round and lets go, without a jolt anywhere. They keep going meanwhile.</summary>
        void Sag(Toon p, Stick s, float dt)
        {
            var wish = Quaternion.Euler(0f, p.Yaw, 0f) * new Vector3(s.Move.x, 0f, s.Move.y);
            var flat = Vector3.MoveTowards(new Vector3(p.Vel.x, 0f, p.Vel.z), wish * (Rules.Fly * Keen(p)), Rules.Drift * dt);
            // There's still time to jump
            if (s.Jump) p.Spring = Mathf.MoveTowards(p.Spring, Rules.Bound, 70f * dt);
            float u = Mathf.Clamp01(p.T / Rules.Sink), was = p.Pos.y;
            p.Pos += flat * dt; p.Stride += flat.magnitude * dt;
            // A curve that starts as fast as they fell, and ends as fast as they're thrown
            p.Pos.y = Mathf.Lerp(p.From.y, p.Top, u * u * (3f - 2f * u)) - Rules.Sink * u * (1f - u) * ((1f - u) * p.Fell + u * p.Spring);
            p.Vel = new Vector3(flat.x, (p.Pos.y - was) / dt, flat.z);
            if (u < 1f) return;
            p.Vel.y = p.Spring; p.Jumped = true;
            Go(p, Act.Air);
            Tell(Ev.Bounce, p.Who, p.Pos, p.Spring > (Rules.Bounce + Rules.Bound) * 0.5f ? 1 : 0, p.Home);
        }

        /// <summary>Which way they go in the air, if it's to: that way, or a little to the side if a roof would otherwise be missed by a hair.</summary>
        Vector3 Drawn(Toon p, Vector3 to)
        {
            if (to.sqrMagnitude < 1f) return to;
            var flat = new Vector3(p.Vel.x, 0f, p.Vel.z);
            float turn = (to - flat).magnitude / Rules.Swerve, least = Rules.Near;
            var by = Vector3.zero;
            foreach (var t in Track.Tents)
            {
                // When they're down at its edge again, and where
                float high = p.Pos.y - t.Low - 0.1f, root = p.Vel.y * p.Vel.y + 2f * Rules.Fall * high;
                if (root < 0f) continue;
                float time = (p.Vel.y + Mathf.Sqrt(root)) / Rules.Fall;
                if (time < 0.05f) continue;
                var at = p.Pos + to * time - (to - flat) * (Mathf.Min(turn, time) * 0.5f);
                if (at.z > Track.StageFrom) return to;
                var off = new Vector3(t.X - at.x, 0f, t.Z - at.z);
                float miss = off.magnitude - t.R * 0.85f;
                if (miss <= 0f) return to;
                if (miss >= least) continue;
                least = miss; by = off.normalized * Mathf.Min(Rules.Pull, miss / time);
            }
            return to + by;
        }

        /// <summary>Everybody runs the other way. Land on somebody's head and it's quicker than running.</summary>
        void Crowd(Toon p, Vector3 wish)
        {
            if (p.Pos.z < 3f || p.Pos.z > 43f || p.Pos.y > Track.Head) return;
            for (int i = 0; i < Track.People; i++)
            {
                var at = Track.Person(i, Since, out _);
                float x = p.Pos.x - at.x, z = p.Pos.z - at.z;
                if (x * x + z * z > Track.Wide * Track.Wide) continue;
                if (p.Act == Act.Air && p.Vel.y < 0f && p.Pos.y > 0.5f)
                {
                    var on = wish.sqrMagnitude > 0.05f ? wish.normalized : Vector3.forward;
                    p.Vel = on * Rules.HeadOn + Vector3.up * Rules.HeadUp;
                    p.Boost = 1f; p.Safe = 0.25f; p.Jumped = true;
                    Go(p, Act.Air);
                    Tell(Ev.Head, p.Who, p.Pos, 0, i);
                    return;
                }
                if (p.Safe > 0f || p.Pos.y > 0.75f) continue;
                p.Stun = 0.36f; p.Safe = 0.95f; p.Boost = 0f;
                p.Vel = new Vector3((x >= 0f ? 1f : -1f) * 2.4f, 2.6f, -2.8f);
                Go(p, Act.Air);
                Tell(Ev.Bump, p.Who, p.Pos, 0, i);
                return;
            }
        }

        /// <summary>The two of them can't be in the same place.</summary>
        void Apart()
        {
            Toon a = P[0], b = P[1];
            if (a.Act == Act.Toss || b.Act == Act.Toss || a.Act == Act.Perch || b.Act == Act.Perch) return;
            var d = b.Pos - a.Pos;
            float room = a.Act == Act.Ride && b.Act == Act.Ride ? 1.35f : 0.62f, far = new Vector2(d.x, d.z).magnitude;
            if (Mathf.Abs(d.y) > 1f || far >= room) return;
            var off = far > 0.01f ? new Vector3(d.x, 0f, d.z) / far : Vector3.right;
            if (a.Act == Act.Climb || b.Act == Act.Climb) off = d.x >= 0f ? Vector3.right : Vector3.left;
            a.Pos -= off * ((room - far) * 0.5f); b.Pos += off * ((room - far) * 0.5f);
        }

        // ---------------------------------------------------------------- the rest of the way

        void Ride(Toon p, Stick s, bool jump, float dt)
        {
            bool ok = p.Stun <= 0f;
            float fast = !ok ? 2.5f : p.Boost > 0f ? Rules.Boost : (Rules.Float + 1.8f * s.Move.y) * Keen(p);
            p.Vel.z = Mathf.MoveTowards(p.Vel.z, fast, (p.Vel.z > fast ? 9f : 12f) * dt);
            p.Vel.x = Mathf.MoveTowards(p.Vel.x, ok ? s.Move.x * Rules.Steer : 0f, 17f * dt);
            float wave = Track.Water + Track.Wave(p.Pos.x, p.Pos.z, Since);
            bool afloat = p.Pos.y <= wave + 0.03f && p.Vel.y <= 0f;
            if (afloat && jump && ok) { p.Vel.y = Rules.Hop; afloat = false; p.Jumped = true; Tell(Ev.Jump, p.Who, p.Pos); }
            p.Pos.x += p.Vel.x * dt; p.Pos.z += p.Vel.z * dt;
            wave = Track.Water + Track.Wave(p.Pos.x, p.Pos.z, Since);
            if (!afloat)
            {
                p.Vel.y -= Rules.Wash * dt; p.Pos.y += p.Vel.y * dt;
                if (p.Pos.y <= wave && p.Vel.y < 0f) { Tell(Ev.Splash, p.Who, p.Pos); p.Vel.y = 0f; p.Pos.y = wave; p.Jumped = false; }
            }
            else { p.Pos.y = wave; p.Vel.y = 0f; }
            foreach (var t in Track.Things)
            {
                if (Mathf.Abs(p.Pos.x - t.X) > t.W + 0.45f || Mathf.Abs(p.Pos.z - t.Z) > t.L + 0.45f) continue;
                if (t.Kind == Track.Junk.Ramp)
                {
                    if (!afloat || p.Vel.y > 0f) continue;
                    p.Vel.y = 6.6f; p.Vel.z = Rules.Boost; p.Boost = 1.1f; p.Jumped = true;
                    Tell(Ev.Ramp, p.Who, p.Pos);
                }
                else if (p.Safe <= 0f && p.Pos.y < t.H - 0.12f)
                {
                    p.Stun = 0.55f; p.Safe = 1.4f; p.Boost = 0f;
                    p.Vel.z = -1.5f; p.Vel.x = (p.Pos.x >= t.X ? 1f : -1f) * 4f;
                    Tell(Ev.Crash, p.Who, p.Pos);
                }
            }
            if (p.Pos.z < Track.WaterTo) return;
            p.Pos.y = Mathf.Max(0f, p.Pos.y); p.Vel.y = 3f; p.Vel.z = Mathf.Min(p.Vel.z, 6f); p.Boost = 0f;
            Go(p, Act.Air); Tell(Ev.Splash, p.Who, p.Pos);
        }

        void Climb(Toon p, Stick s, bool jump, float dt)
        {
            Vector2 go = p.Stun > 0f ? new Vector2(0f, -3.4f) : new Vector2(s.Move.x * Rules.Along, s.Move.y * Rules.Climb);
            if (jump && p.Stun <= 0f && p.Lunged > Rules.LungeRest)
            {
                var way = s.Move.sqrMagnitude > 0.1f ? s.Move.normalized : Vector2.up;
                p.Vel = way * Rules.Lunge; p.Lunged = 0f;
                Tell(Ev.Jump, p.Who, p.Pos);
            }
            p.Vel *= Mathf.Exp(-4.6f * dt); p.Vel.z = 0f;
            var by = new Vector3(go.x + p.Vel.x, go.y + p.Vel.y, 0f) * dt;
            p.Pos += by; p.Pos.z = Track.Shelf - 0.36f;
            p.Stride += by.magnitude;
            if (p.Pos.y < 0f) p.Pos.y = 0f;
            for (int i = 0; i < Track.Prizes && p.Safe <= 0f; i++)
            {
                if (!Track.Prize(i, Since, out var at) || Mathf.Abs(at.x - p.Pos.x) > 0.52f || Mathf.Abs(at.y - p.Pos.y - 0.9f) > 0.62f) continue;
                p.Stun = 0.5f; p.Safe = 1.3f; p.Vel = Vector3.zero;
                Tell(Ev.Knocked, p.Who, at, 0, i);
            }
            if (p.Pos.y < Track.ShelfHigh - 0.25f) return;
            p.From = p.Pos; p.Vel = Vector3.zero;
            Go(p, Act.Perch); Tell(Ev.Perched, p.Who, p.Pos);
        }

        void Drop(Toon p, Stick s, float dt)
        {
            p.Vel.y -= 11f * dt;
            p.Vel.x = Mathf.MoveTowards(p.Vel.x, s.Move.x * 3f, 9f * dt);
            p.Vel.z = Mathf.MoveTowards(p.Vel.z, 3.4f + s.Move.y * 0.9f, 6f * dt);
            p.Pos += p.Vel * dt;
            if (p.Pos.y > 0f) return;
            // Flat as a pancake, for a moment
            p.Pos.y = 0f; p.Vel = Vector3.zero; p.Stun = 0.65f; p.Pos.z = Mathf.Max(p.Pos.z, 217.5f);
            Go(p, Act.Foot); Tell(Ev.Flat, p.Who, p.Pos);
        }

        // ---------------------------------------------------------------- manners

        void Push(Toon p, Stick s, float dt)
        {
            if (!s.Shove || p.Held.Shove || p.Rest > 0f || p.Stun > 0f || p.Act == Act.Toss || p.Act == Act.Drop || Over || Sudden) return;
            var q = Other(p);
            bool booth = p.Act == Act.Booth, hoop = p.Act == Act.Perch;
            var d = q.Pos - p.Pos;
            float reach = p.Act == Act.Ride ? Rules.Reach + 1f : Rules.Reach;
            bool near = booth || hoop && q.Act == Act.Perch || q.Act != Act.Toss && q.Act != Act.Perch && q.Act != Act.Drop && Mathf.Abs(d.y) < 1.3f && new Vector2(d.x, d.z).sqrMagnitude < reach * reach;
            Tell(Ev.Shove, p.Who, p.Pos, near ? 1 : 0);
            p.Rest = !near ? 0.6f : booth ? Rules.BoothRest : Rules.ShoveRest;
            if (!near || !Judge) return;
            float side = d.x >= 0f ? 1f : -1f;
            q.Kick = new Vector2(side * Rules.Kick, Rules.Kick * (0.35f + 0.5f * Roll()));
            if (!booth && !hoop)
            {
                q.Stun = Mathf.Max(q.Stun, q.Act == Act.Climb ? 0.35f : 0.42f);
                var way = new Vector3(d.x, 0f, q.Act == Act.Ride ? 0f : d.z); way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.right * side;
                if (q.Act == Act.Ride) q.Vel.x = way.x * Rules.Knock;
                else if (q.Act == Act.Climb) q.Vel = new Vector3(side * 3f, 0f, 0f);
                else { q.Vel = way * Rules.Knock + Vector3.up * 2.4f; Go(q, Act.Air); }
            }
            else q.Cool = Mathf.Max(q.Cool, 0.3f);
            Tell(Ev.Shoved, q.Who, q.Pos + Vector3.up * 0.8f);
        }
    }
}
