using UnityEngine;

namespace Claim.Sim
{
    /// <summary>What miners do with their hands: the cutter, drawing ore in, and charges.</summary>
    public sealed partial class Dig
    {
        /// <summary>awake: as it was when the step began.</summary>
        void Work(int i, bool awake)
        {
            var m = M[i];
            int down = m.Held.Buttons, fresh = down & ~m.Before;
            m.Before = down;
            bool drew = false;
            if (awake && !Over)
            {
                if ((fresh & 16) != 0 && m.Count > 0) Fling(i);
                if ((fresh & 8) != 0) Throw(i);
                if (m.Held.Cut) Cut(i); else { m.LineCut = 0f; m.LineAt = -1; }
                if (m.Held.Pull) drew = Draw(i);
            }
            if (!drew) m.Drawing = -1;
        }

        // ---------------------------------------------------------------- aiming

        /// <summary>Works out what is under the cross.</summary>
        void Point(int i)
        {
            var m = M[i];
            Vector3 eye = Eye(m), way = m.Fwd;
            // Nothing between the eye and the miner counts
            float skip = Mathf.Max(0f, Vector3.Dot(m.Pos - eye, way)) + 0.6f, far = skip + Rules.Reach;
            var from = eye + way * skip;
            float best = Field.Trace(from, way, Rules.Reach, Time, out int rock) + skip;
            m.Target = rock >= 0 ? Aim.Rock : Aim.Nothing; m.Which = rock;

            // near: how far off the line it is; size: how far off it may be. Of two, the one that is further in front counts, unless it hides behind rock.
            float wall = best + 1.6f;
            best = Mathf.Min(best, far);
            void Try(Vector3 p, float size, Aim what, int which, float along = -1f)
            {
                float t = along >= 0f ? along : Vector3.Dot(p - eye, way);
                if (t < skip || t > far || t > wall) return;
                float off = (p - (eye + way * t)).magnitude;
                if (off > size) return;
                t -= size - off; // aimed at well, it wins over what is a little nearer
                if (t >= best) return;
                best = t; m.Target = what; m.Which = which; m.Spot = p;
            }
            m.Spot = eye + way * best;

            for (int s = 0; s < 2; s++)
            {
                // Along the body of a ship
                for (float u = 0f; u <= 1f; u += 0.25f)
                {
                    var c = Vector3.Lerp(Ships[s].Stern, Ships[s].Bow, u);
                    float t = Vector3.Dot(c - eye, way), off = (eye + way * t - c).magnitude;
                    if (off > Ship.Thick) continue;
                    t -= Mathf.Sqrt(Ship.Thick * Ship.Thick - off * off);
                    if (t > skip && t < best) { best = t; wall = Mathf.Min(wall, t + 1.6f); m.Target = Aim.Ship; m.Which = s; m.Spot = eye + way * t; }
                }
            }
            for (int k = 0; k < Field.Veins.Count; k++)
            {
                if (Left[k] <= 0f) continue;
                var v = Field.Veins[k];
                if ((Field.Rocks[v.Rock].Pos - m.Pos).magnitude > Field.Rocks[v.Rock].Size * 1.5f + Rules.Reach + 2f) continue;
                var at = Field.Spot(k, Time);
                if (Vector3.Dot(Field.OutOf(k, Time), way) > 0.35f) continue; // on the far side
                Try(at, Rules.VeinSize, Aim.Vein, k);
            }
            var o = M[1 - i];
            if (Ships[1 - i].HatchIn <= 0f && Ships[1 - i].Score > 0) Try(Ships[1 - i].HatchAt, Rules.HatchSize, Aim.Hatch, 1 - i);
            for (int k = 0; k < MaxPieces; k++)
                if (Pieces[k].There && Pieces[k].Into < 0 && Pieces[k].On < 0) Try(Pieces[k].Pos, Pieces[k].Radius + 0.25f, Aim.Loose, k);
            // The rival's line: whichever link comes nearest
            for (int k = 0; k < o.Count; k++)
            {
                Vector3 a = k == 0 ? Belt(o) : Pieces[o.Line[k - 1]].Pos, b = Pieces[o.Line[k]].Pos;
                Try(Closest(eye, way, a, b, out float t), Rules.LineSize, Aim.Line, k, t);
                Try(b, Pieces[o.Line[k]].Radius * 0.9f, Pieces[o.Line[k]].Kind == Ore.Crystal ? Aim.Loose : Aim.Line, Pieces[o.Line[k]].Kind == Ore.Crystal ? o.Line[k] : k);
            }
            Try(o.Pos, Rules.RivalSize, Aim.Rival, 1 - i);
            for (int k = 0; k < MaxCharges; k++)
                if (Charges[k].State > Stuck.Flying) Try(Spot(k), 0.8f, Aim.Charge, k);
        }

        /// <summary>The point of a piece of line that is nearest to a ray, and how far along the ray that is.</summary>
        static Vector3 Closest(Vector3 eye, Vector3 way, Vector3 a, Vector3 b, out float along)
        {
            Vector3 d = b - a, w = a - eye;
            float dd = Vector3.Dot(d, d), dw = Vector3.Dot(d, way), det = dd - dw * dw;
            float u = det > 1e-5f ? Mathf.Clamp01((dw * Vector3.Dot(way, w) - Vector3.Dot(d, w)) / det) : 0f;
            var p = a + d * u;
            along = Mathf.Max(0f, Vector3.Dot(p - eye, way));
            return p;
        }

        // ---------------------------------------------------------------- the cutter

        void Cut(int i)
        {
            var m = M[i];
            var o = M[1 - i];
            if (m.Target != Aim.Line) { m.LineCut = 0f; m.LineAt = -1; }
            // What it pointed at may be gone: the other one is at work in the same moment
            switch (m.Target)
            {
                case Aim.Vein:
                    int v = m.Which;
                    if (Left[v] <= 0f) break;
                    var kind = Field.Veins[v].Kind;
                    float was = Left[v], part = was - Mathf.Floor(was);
                    // The part that isn't whole is how far the next piece is
                    part += Dt / Rules.Hard[(int)kind];
                    if (part < 1f || Waits(i)) { Left[v] = Mathf.Floor(was) + Mathf.Min(part, 0.999f); break; }
                    Left[v] = Mathf.Floor(was) - 1f;
                    var away = Field.OutOf(v, Time);
                    var at = Field.Spot(v, Time) + away * 1.3f;
                    int k = Spawn(kind, at, away * 6f + Any() * 1.5f, i);
                    if (k >= 0) Pieces[k].Home = 2.2f;
                    Say(Ev.Mined, i, at, (int)kind);
                    if (Left[v] <= 0f) { Left[v] = -Rules.Regrow; Say(Ev.Dry, i, at, (int)kind); }
                    break;
                case Aim.Line:
                    if (m.LineAt < 0) m.LineCut = 0f; // it may slip from one link to the next: that still counts
                    m.LineAt = m.Which;
                    m.LineCut += Dt;
                    if (m.LineCut < Rules.LineTime || o.Safe > 0f || Led >= 0) break;
                    Loosen(1 - i, Mathf.Min(m.LineAt, o.Count - 1), i, Ev.Cut);
                    m.LineCut = 0f; m.LineAt = -1;
                    break;
                case Aim.Rival:
                    if (o.Safe > 0f || !o.Awake) break;
                    if (Tick % 6 == 0) Say(Ev.Burn, 1 - i, m.Spot);
                    o.Vel += m.Fwd * (5f * Dt);
                    Hurt(1 - i, Dt / Rules.SuitTime, true);
                    break;
                case Aim.Loose:
                    ref var p = ref Pieces[m.Which];
                    if (!p.There) break;
                    if (p.Kind == Ore.Crystal) { if (Waits(i)) break; if (p.Fuse <= 0f) p.Fuse = 0.22f; p.By = i; }
                    else p.Vel += m.Fwd * (9f * Dt);
                    break;
                case Aim.Charge:
                    var c = Charges[m.Which];
                    if (c.State <= Stuck.Flying || c.State == Stuck.Rock && c.Left > Rules.ChargeArm - 0.25f || Waits(i)) break; // not the moment it lands
                    Say(Ev.Defused, i, m.Spot);
                    Blow(m.Which);
                    break;
                case Aim.Hatch:
                    var ship = Ships[m.Which];
                    if (ship.HatchIn > 0f || ship.Score <= 0) break;
                    if (ship.Alarm <= 0f) Say(Ev.Alarm, m.Which, ship.HatchAt);
                    ship.Alarm = 1.5f;
                    if ((ship.Hatch += Dt / Rules.HatchTime) < 1f) break;
                    if (Led >= 0) { ship.Hatch = 0.999f; break; }
                    ship.Hatch = 0f; ship.HatchIn = Rules.HatchEvery;
                    int gone = Spill(m.Which, Rules.Spill, ship.HatchAt - ship.Ahead * 1.5f, -ship.Ahead, i);
                    Say(Ev.Spill, m.Which, ship.HatchAt, gone);
                    break;
            }
        }

        // ---------------------------------------------------------------- drawing ore in, and letting it go

        bool Draw(int i)
        {
            var m = M[i];
            if (m.Count >= Rules.Most) return false;
            Vector3 eye = Eye(m), way = m.Fwd;
            int best = -1;
            float least = Rules.PullAngle;
            for (int k = 0; k < MaxPieces; k++)
            {
                var p = Pieces[k];
                if (!p.There || p.On >= 0 || p.Into >= 0) continue;
                var to = p.Pos - eye;
                if ((p.Pos - m.Pos).magnitude > Rules.PullReach) continue;
                float off = Vector3.Angle(way, to) - (k == m.Drawing ? 7f : 0f); // it holds on to what it has
                if (off < least && Field.Clear(m.Pos, p.Pos + (m.Pos - p.Pos).normalized * p.Radius, Time)) { least = off; best = k; }
            }
            if (best < 0) return false;
            m.Drawing = best;
            m.NoSnag = 0f;
            ref var q = ref Pieces[best];
            var home = m.Pos - q.Pos;
            float far = Mathf.Max(0.01f, home.magnitude);
            q.Vel += (home / far * 24f + m.Vel * 0.5f - q.Vel) * Mathf.Min(1f, Rules.Pull / 12f / Mathf.Max(1f, q.Mass) * Dt);
            q.By = i;
            return true;
        }

        /// <summary>Lets go of everything, and throws it the way the miner looks.</summary>
        void Fling(int i)
        {
            var m = M[i];
            for (int k = 0; k < m.Count; k++) { ref var p = ref Pieces[m.Line[k]]; p.Vel = m.Vel + m.Fwd * (16f / Mathf.Max(1f, p.Mass * 0.7f)); }
            Loosen(i, 0, i, Ev.Dropped);
        }

        // ---------------------------------------------------------------- charges

        /// <summary>Where a charge is now.</summary>
        public Vector3 Spot(int k)
        {
            var c = Charges[k];
            switch (c.State)
            {
                case Stuck.Rock: { var r = Field.Rocks[c.On]; return r.Pos + r.Turn(Time) * c.Pos; }
                case Stuck.Piece: return Pieces[c.On].Pos + c.Pos;
                case Stuck.Miner: return M[c.On].Pos + M[c.On].Turn * c.Pos;
                case Stuck.Ship: return Ships[c.On].Pos + c.Pos;
                default: return c.Pos;
            }
        }

        void Throw(int i)
        {
            var m = M[i];
            if (m.Charges <= 0) { Say(Ev.Empty, i, m.Pos); return; }
            if (m.Charges == Rules.Charges) m.ChargeIn = Rules.ChargeEvery;
            m.Charges--;
            // Only so many of them: the oldest makes room
            int slot = -1, mine = 0;
            for (int k = i * Rules.Out; k < (i + 1) * Rules.Out; k++) if (Charges[k].State == Stuck.Not) slot = k; else mine++;
            if (slot < 0) { slot = i * Rules.Out; for (int k = slot; k < (i + 1) * Rules.Out; k++) if (Charges[k].State == Stuck.Rock && Charges[k].Left < Charges[slot].Left) slot = k; }
            var from = m.Pos + m.Turn * new Vector3(0.5f, 0.2f, 1.2f);
            var to = m.Target == Aim.Nothing ? Eye(m) + m.Fwd * 60f : m.Spot;
            Charges[slot] = new Charge { State = Stuck.Flying, Who = i, On = 0, Pos = from, Vel = Unit(to - from, m.Fwd) * Rules.ChargeSpeed + m.Vel * 0.6f, Left = Rules.ChargeFor };
            Say(Ev.Throw, i, from);
        }

        void Smoulder()
        {
            for (int k = 0; k < MaxCharges; k++)
            {
                ref var c = ref Charges[k];
                switch (c.State)
                {
                    case Stuck.Flying: if (!c.Waits) Fly(k, ref c); break;
                    case Stuck.Rock:
                        c.Left -= Dt; // goes on below 0: that is how old it is
                        if (c.Left > 0f) break;
                        var o = M[1 - c.Who];
                        if (o.Safe <= 0f && !Waits(1 - c.Who) && (o.Pos - Spot(k)).magnitude < Rules.ChargeNear) Blow(k);
                        break;
                    case Stuck.Piece: if (!Pieces[c.On].There) c = default; break;
                    case Stuck.Miner:
                    case Stuck.Ship: if ((c.Left -= Dt) <= 0f) Blow(k); break;
                }
            }
        }

        void Fly(int k, ref Charge c)
        {
            Vector3 was = c.Pos, next = c.Pos + c.Vel * Dt;
            void Land(ref Charge x, Stuck on, int which, Vector3 own, float left, Vector3 at) { x.State = on; x.On = which; x.Pos = own; x.Vel = default; x.Left = left; Say(Ev.Stick, x.Who, at, (int)on); }

            var o = M[1 - c.Who];
            if (o.Safe <= 0f && (Nearest(was, next, o.Pos) - o.Pos).magnitude < Rules.Body + 0.45f)
            {
                if (Waits(1 - c.Who)) { c.Waits = true; return; }
                // On their back, where they can't see it
                Land(ref c, Stuck.Miner, 1 - c.Who, new Vector3(0f, 0.35f, -0.75f), Rules.Fuse, o.Pos);
                return;
            }
            for (int n = 0; n < MaxPieces; n++)
            {
                var p = Pieces[n];
                if (!p.There || p.Into >= 0 || (Nearest(was, next, p.Pos) - p.Pos).magnitude > p.Radius + 0.4f) continue;
                if (p.On >= 0 && Waits(p.On)) { c.Waits = true; return; }
                Land(ref c, Stuck.Piece, n, Unit(was - p.Pos, Vector3.up) * p.Radius, 0f, p.Pos);
                return;
            }
            var ship = Ships[1 - c.Who];
            if (InShip(ship, next, 0.2f) || (next - ship.Intake).magnitude < 4f) { Land(ref c, Stuck.Ship, 1 - c.Who, next - ship.Pos, Rules.Fuse, next); return; }
            float far = (next - was).magnitude;
            if (Field.Trace(was, Unit(next - was, Vector3.up), far, Time, out int rock) is var t && rock >= 0)
            {
                var r = Field.Rocks[rock];
                var at = was + (next - was) * (t / Mathf.Max(far, 0.001f));
                Land(ref c, Stuck.Rock, rock, Quaternion.Inverse(r.Turn(Time)) * (at - r.Pos), Rules.ChargeArm, at);
                return;
            }
            c.Pos = next;
            if ((c.Left -= Dt) <= 0f) c = default;
        }

        /// <summary>Whatever is stuck to something that is no more, is no more either.</summary>
        void Unstick(Stuck what, int which) { for (int k = 0; k < MaxCharges; k++) if (Charges[k].State == what && Charges[k].On == which) Charges[k] = default; }

        void Blow(int k)
        {
            var c = Charges[k];
            var at = Spot(k);
            Charges[k] = default;
            Say(Ev.Blast, c.Who, at);
            if (c.State == Stuck.Ship) Jam(c.On, false);
            Burst(at, c.Who, 1f);
        }

        void Shatter(int k)
        {
            var p = Pieces[k];
            Unhook(k);
            Lose(k);
            Say(Ev.Crystal, Mathf.Max(0, p.By), p.Pos);
            Burst(p.Pos, p.By, 0.8f);
        }

        /// <summary>Pushes everything away, knocks out suits and breaks lines.</summary>
        void Burst(Vector3 at, int by, float much)
        {
            for (int i = 0; i < 2; i++)
            {
                var m = M[i];
                float near = 1f - (m.Pos - at).magnitude / Rules.Blast;
                if (near > 0f && m.Safe <= 0f)
                {
                    m.Vel += Unit(m.Pos - at, Vector3.up) * (Rules.BlastPush * much * (0.35f + 0.65f * near));
                    Hurt(i, Rules.BlastHurt * much * Mathf.Min(1f, near * 1.6f));
                }
                for (int k = 0; k < m.Count; k++)
                    if ((Pieces[m.Line[k]].Pos - at).magnitude < Rules.Blast * 0.55f && m.Safe <= 0f) { Loosen(i, k, by >= 0 ? by : 1 - i, Ev.Cut); break; }
            }
            for (int k = 0; k < MaxPieces; k++)
            {
                ref var p = ref Pieces[k];
                if (!p.There || p.Into >= 0) continue;
                float near = 1f - (p.Pos - at).magnitude / Rules.Blast;
                if (near <= 0f) continue;
                p.Vel += Unit(p.Pos - at, Vector3.up) * (Rules.BlastPush * 0.7f * much * near / Mathf.Max(1f, p.Mass));
                if (p.Kind == Ore.Crystal && p.Fuse <= 0f && near > 0.25f) p.Fuse = 0.12f;
            }
        }
    }
}
