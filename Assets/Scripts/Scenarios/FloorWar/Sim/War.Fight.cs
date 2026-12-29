using UnityEngine;

namespace Toys.Sim
{
    /// <summary>Shooting, and everything that goes off.</summary>
    public sealed partial class War
    {
        /// <summary>What protects somebody at p from somebody at `from`: a number in Map.Things, or after those one of the train's parts while it waits, or -1.</summary>
        public int Covered(Vector2 p, Vector2 from)
        {
            var things = Map.Things;
            for (int i = 0; i < things.Length; i++)
                if ((Broken >> i & 1) == 0 && Field.Off(things[i], p, out _) < Rules.Hug && Field.Cuts(things[i], p, from)) return i;
            if (parked != null)
                for (int i = 0; i < parked.Length; i++) if (Field.Off(parked[i], p, out _) < Rules.Hug && Field.Cuts(parked[i], p, from)) return things.Length + i;
            return -1;
        }

        void Fight(Man m)
        {
            if (m.Sweeps) return;
            int kind = (int)m.Kind;
            // Only riflemen shoot as they run.
            if (m.Moves && m.Kind != Kind.Rifles) return;
            m.Think -= Dt;
            if (m.Think <= 0f || m.Target >= 0 && !Men[m.Target].Here) { m.Think = Roll(0.2f, 0.35f); m.Target = Choose(m); }
            if (m.Target < 0) return;
            var t = Men[m.Target];
            Vector2 to = t.At - m.At;
            if (!m.Moves) m.Yaw = Mathf.MoveTowardsAngle(m.Yaw, Field.YawOf(to), 420f * Dt);
            if (m.Load > 0f || m.Act == Act.Throw && m.ActT < 0.4f) return;
            if (!m.Moves && Mathf.Abs(Mathf.DeltaAngle(m.Yaw, Field.YawOf(to))) > 12f) return;
            if (to.magnitude > Rules.Range[kind] || !Map.Sight(m.At, t.At)) { m.Target = -1; return; }
            m.Load = Rules.Reload[kind] * Roll(0.85f, 1.2f);
            if (m.Kind == Kind.Rockets) Launch(m, t.At, 0.03f); else Shoot(m, t, to.magnitude);
        }

        int Choose(Man m)
        {
            int kind = (int)m.Kind, best = -1;
            float least = Rules.Range[kind];
            foreach (var o in Men)
            {
                if (o.Side == m.Side || !o.Here || o.Act == Act.Held || !o.Seen) continue;
                float far = (o.At - m.At).magnitude;
                if (far > Rules.Range[kind] || m.Kind == Kind.Rockets && far < Rules.RocketNear || !Map.Sight(m.At, o.At)) continue;
                bool safe = Covered(o.At, m.At) >= 0;
                // Rockets are for whoever hides, bullets for whoever doesn't.
                float worth = far + (safe == (m.Kind == Kind.Rockets) ? 0f : 0.25f) + (m.Kind == Kind.Rockets && o.Moves ? 0.3f : 0f) + (o.Id == m.Target ? -0.08f : 0f) - 0.1f;
                if (worth < least) { least = worth; best = o.Id; }
            }
            return best;
        }

        void Shoot(Man m, Man t, float far)
        {
            bool ambush = m.Kind == Kind.Crawlers && m.Shown <= 0f;
            int safe = Covered(t.At, m.At);
            float chance = Mathf.Lerp(Rules.HitClose, Rules.HitFar, far / Rules.Range[(int)m.Kind]);
            if (safe >= 0) chance *= Rules.BehindCover;
            if (t.Kind == Kind.Crawlers) chance *= Rules.Lying;
            if (t.Moves || t.Aboard && TrainRuns) chance *= Rules.Running;
            if (m.Moves) chance *= Rules.OnTheRun;
            if (ambush) chance = 0.95f;
            m.SinceShot = 0f;
            if (!m.Moves) { m.Do(Act.Shoot); m.ActT = 0f; }
            if (m.Kind == Kind.Crawlers) m.Shown = Rules.Shown;
            bool hit = Roll() < chance;
            Vector2 way = (t.At - m.At) / Mathf.Max(far, 1e-4f), to = hit ? t.At : t.At + way * Roll(-0.05f, 0.18f) + new Vector2(-way.y, way.x) * (Roll(0.03f, 0.07f) * (Roll() < 0.5f ? -1f : 1f));
            Tell(Happening.Shot, m.Id, hit ? t.Id : 255, m.At, to);
            if (hit) Hurt(t, ambush ? Rules.Ambush : Rules.RifleHit, Death.Shot);
            else if (safe >= 0) Chip(safe, Rules.BlockHit);
        }

        void Launch(Man m, Vector2 at, float stray)
        {
            m.SinceShot = 0f;
            m.Do(Act.Shoot); m.ActT = 0f;
            m.Yaw = Field.YawOf(at - m.At);
            float turn = Roll(0f, 360f);
            at = Field.Clamp(at + Field.Way(turn) * Roll(0f, stray), 0f);
            // It goes off at the first thing that's too tall for it.
            float far = (at - m.At).magnitude;
            for (float d = 0.06f; d < far; d += 0.02f)
            {
                var p = Vector2.Lerp(m.At, at, d / far);
                bool wall = false;
                foreach (var c in Map.Things) if (c.Tall && Field.Off(c, p, out _) < 0f) { wall = true; break; }
                if (!wall) continue;
                at = p;
                far = d;
                break;
            }
            flying.Add(new Missile { Kind = Happening.Rocket, Side = m.Side, To = at, Left = far / Rules.RocketSpeed });
            Tell(Happening.Rocket, m.Id, 0, m.At, at);
        }

        void Fly()
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var f = flying[i];
                f.Left -= Dt;
                flying[i] = f;
                if (f.Left > 0f) continue;
                flying.RemoveAt(i);
                if (f.Kind == Happening.Rocket) Boom(f.To, f.Side, Rules.RocketBlast, Rules.RocketHit, Rules.RocketEdge, 0);
                else Boom(f.To, f.Side, Rules.GrenadeBlast, Rules.GrenadeHit, Rules.GrenadeEdge, 1);
            }
        }

        /// <summary>size: 0 a rocket, 1 a grenade, 2 a mine.</summary>
        void Boom(Vector2 at, int side, float reach, float hit, float edge, int size)
        {
            Tell(Happening.Boom, side, size, at);
            if (Winner >= 0) return;
            foreach (var m in Men)
            {
                if (m.Side == side || !m.Here || m.Act == Act.Held) continue;
                float far = (m.At - at).magnitude;
                if (far > reach) continue;
                Hurt(m, Mathf.Lerp(hit, edge, far / reach), Death.Blast);
                if (m.Here && far < reach * 0.6f) { m.Do(Act.Down); m.ActT = Rules.DogDown * 0.5f; }
            }
            for (int i = 0; i < Map.Things.Length; i++)
            {
                float far = Mathf.Max(0f, Field.Off(Map.Things[i], at, out _));
                if (far < reach) Chip(i, Rules.BlockBlast * Mathf.Lerp(1f, 0.4f, far / reach) * (size == 1 ? 1.5f : 1f));
            }
        }

        void Chip(int thing, float much)
        {
            if (thing >= Map.Things.Length || !Map.Things[thing].Breaks || (Broken >> thing & 1) != 0) return;
            whole[thing] -= much;
            if (whole[thing] > 0f) return;
            Broken |= 1 << thing;
            paths.Survey(Broken, parked);
            Tell(Happening.Smashed, 0, thing, Map.Things[thing].At);
        }

        void Hurt(Man m, float much, Death how)
        {
            if (!m.Here || m.Act == Act.Held) return;
            m.Health -= much;
            if (m.Health <= 0f) Die(m, how);
        }

        void Die(Man m, Death how)
        {
            if (!m.Here) return;
            m.Do(Act.Gone);
            m.Way.Clear();
            m.Seat = -1; m.Aboard = false;
            Tell(Happening.Died, m.Id, (int)how, m.At);
            var squad = Sides[m.Side].Squads[m.Squad];
            if (Alive(m.Side, m.Squad) > 0 || squad.Coming > 0) return;
            squad.Away = Rules.Regroup;
            squad.Goal = Map.Gate(m.Side) + Map.By(m.Side, 0f, (1 - m.Squad) * 0.2f);
            squad.Rides = false;
            Tell(Happening.Wiped, m.Side, m.Squad, m.At);
        }

        // ---------------------------------------------------------------- specials

        Answer Special(int side, int s, Vector2 at)
        {
            Vector2 middle = Middle(side, s);
            float far = (at - middle).magnitude;
            switch (Sides[side].Squads[s].Kind)
            {
                case Kind.Rifles:
                    if (far > Rules.GrenadeRange) return Answer.TooFar;
                    int thrown = 0;
                    for (int n = 0; n < Rules.Men && thrown < 2; n++)
                    {
                        var m = Men[Index(side, s, n)];
                        if (!m.Fit) continue;
                        if (m.Sweeps && thrown > 0) continue; // only if nobody else is left
                        m.Do(Act.Throw); m.ActT = 0f; m.SinceShot = 0f;
                        m.Yaw = Field.YawOf(at - m.At);
                        var to = thrown == 0 ? at : Field.Clamp(at + Field.Way(Roll(0f, 360f)) * Roll(0.05f, 0.11f), 0f);
                        flying.Add(new Missile { Kind = Happening.Grenade, Side = side, To = to, Left = Rules.GrenadeTime + 0.18f * thrown });
                        Tell(Happening.Grenade, m.Id, thrown, m.At, to);
                        thrown++;
                    }
                    return thrown > 0 ? Answer.Done : Answer.Nobody;

                case Kind.Rockets:
                    if (far > Rules.BarrageRange) return Answer.TooFar;
                    bool any = false;
                    for (int n = 0; n < Rules.Men; n++)
                    {
                        var m = Men[Index(side, s, n)];
                        if (!m.Fit || (at - m.At).magnitude < 0.1f) continue;
                        m.Load = Mathf.Max(m.Load, Rules.Reload[1] * 0.6f);
                        Launch(m, at, Rules.BarrageStray);
                        any = true;
                    }
                    return any ? Answer.Done : Answer.Nobody;

                default:
                    // Where they lie, not where the cursor is.
                    int mine = -1, laid = 0;
                    for (int i = 0; i < Mines; i++) if (!Laid[i].Here) mine = i; else if (Laid[i].Side == side) laid++;
                    if (mine < 0 || laid >= Rules.MostMines) return Answer.TooMany;
                    Laid[mine] = new Mine { Here = true, Side = side, At = middle };
                    Tell(Happening.Mine, side, mine, middle);
                    return Answer.Done;
            }
        }

        /// <summary>Who steps on what.</summary>
        void Tread()
        {
            for (int i = 0; i < Mines; i++)
            {
                if (!Laid[i].Here) continue;
                Laid[i].Age += Dt;
                var mine = Laid[i];
                if (mine.Found)
                {
                    if (mine.Age > Rules.DefuseTime) Laid[i].Here = false;
                    continue;
                }
                if (mine.Age < Rules.MineArm) continue;
                foreach (var m in Men)
                {
                    if (m.Side == mine.Side || !m.Fit) continue;
                    float far = (m.At - mine.At).magnitude;
                    if (m.Sweeps && far < Rules.MineFind)
                    {
                        Laid[i].Found = true; Laid[i].Age = 0f;
                        if (!m.Moves && !Sides[m.Side].Frozen) { m.Do(Act.Defuse); m.Yaw = Field.YawOf(mine.At - m.At); }
                        Tell(Happening.MineFound, m.Id, i, mine.At);
                        break;
                    }
                    if (far > Rules.MineStep) continue;
                    Laid[i].Here = false;
                    Boom(mine.At, mine.Side, Rules.MineBlast, Rules.MineHit, Rules.MineEdge, 2);
                    break;
                }
            }
        }
    }
}
