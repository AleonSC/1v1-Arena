using UnityEngine;

namespace Robbers.Sim
{
    /// <summary>
    /// Robs the house with the same buttons as everybody else. It knows its way about, hears guards that are near and sees what can
    /// be seen from where it stands; what the other one has taken elsewhere it only finds out on the spot. The better it is, the
    /// better it judges what is worth the walk, the sooner it gets out of a torch's way, and the more often it makes trouble.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly bool[] gone = new bool[House.Pieces.Length];
        readonly float[] taste = new float[House.Pieces.Length], shun = new float[House.Pieces.Length];
        int target = -1;
        float think, trouble, seenAgo = 99f, aimFor = -1f, hide, press, stuck, wander, wait, dare, calm, round, dawdle;
        Vector2 seenAt, seenWay, flee, was, aim, shy, other;
        bool fleeing, tapped;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            trouble = Any(6f, 14f);
            for (int i = 0; i < taste.Length; i++) taste[i] = 1f + Any(-1f, 1f) * By(0.6f, 0.12f);
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.P[who]; var foe = g.P[1 - who];
            var s = new Stick { Aim = me.Held.Aim };
            seenAgo += dt; think -= dt; trouble -= dt; hide -= dt; press -= dt;
            if (g.Over || me.Act > Act.Shove) { target = -1; aimFor = -1f; fleeing = false; return s; }

            if (foe.Loose && (foe.Pos - me.Pos).sqrMagnitude < 225f && House.Sees(me.Pos, foe.Pos, false, g.Open)) { seenAgo = 0f; seenAt = foe.Pos; seenWay = foe.Vel; }

            // Somebody is after it, or about to be
            Guard near = null, hunter = null;
            float least = 99f;
            foreach (var x in g.G)
            {
                if (!x.Awake) continue;
                float far = (x.Pos - me.Pos).magnitude;
                if (far < least && far < 9f) { least = far; near = x; }
                if (x.Mode == Mode.Chase && x.After == who || x.Sure[who] > By(0.75f, 0.2f)) hunter = x;
            }
            if (hunter != null) { if (!fleeing || think <= 0f) { flee = Refuge(g, me, hunter); fleeing = true; think = 0.35f; } }
            else if (fleeing) { fleeing = false; think = 0f; calm = Any(0.6f, 1.6f); Elsewhere(g, me, 0.8f); if (target >= 0 && target < shun.Length) shun[target] = g.Time + 5f; }
            calm -= dt; round -= dt;

            if (fleeing)
            {
                aimFor = -1f;
                Walk(g, me, flee, ref s);
                s.Run = true;
                return Loose(me, s, dt);
            }

            // Round the outside to another door
            if (round > 0f)
            {
                if (House.Inside(me.Pos) || (other - me.Pos).sqrMagnitude < 0.6f) { round = 0f; think = 0f; }
                else { Walk(g, me, Around(me.Pos, other), ref s); s.Run = true; return Loose(me, s, dt); }
            }

            if (calm > 0f && near != null && least < 6f) { if (!House.Inside(me.Pos)) Walk(g, me, House.Cars[who], ref s); return s; }

            if (aimFor >= 0f) return Throwing(g, me, s, dt);
            if (trouble <= 0f) { Trouble(g, me, foe, near, ref s); if (aimFor >= 0f || s.Phone || s.Light || s.Tip) return s; }

            // Close to the other one: hands
            if (seenAgo <= 0f && me.Safe < 9f)
            {
                var off = foe.Pos - me.Pos;
                float far = off.magnitude;
                if (g.Behind(who) && g.Load(who) < Rules.Sack) { s.Take = true; s.Move = off.normalized * 0.8f; return s; }
                if (far < Rules.ShoveReach * 0.9f && me.Rest <= 0f && foe.Safe <= 0f && foe.Act == Act.Free && House.Inside(foe.Pos) && press <= 0f)
                {
                    if (Chance(By(0.01f, 0.06f))) { s.Shove = !me.Held.Shove; press = Any(1f, By(6f, 3f)); }
                    s.Move = off.normalized * 0.5f;
                    return s;
                }
            }

            // Out of the way of a torch
            if (near != null && hide <= 0f && Shy(g, me, near, out shy)) hide = Any(0.25f, 0.5f);
            if (hide > 0f && near != null) { s.Move = shy; s.Run = near.Mode != Mode.Stroll; return s; }

            Notice(g, me);
            if (think <= 0f || target >= 0 && target < gone.Length && gone[target]) { think = By(1.2f, 0.5f); int had = target; Choose(g, who, me); if (target != had) dawdle = Any(0.4f, 1f) * By(5f, -0.5f); }
            // Not everybody knows at once what they want
            if ((dawdle -= dt) > 0f && House.Inside(me.Pos)) return s;

            bool quiet = near != null && Paths.Far(me.Pos, near.Pos, g.Open) < By(3.4f, 4.6f);
            if (target == Thief.Dial)
            {
                if (g.AtDial(who)) { s.Take = true; return s; }
                Walk(g, me, House.Dial, ref s);
            }
            else if (target >= 0)
            {
                // Where it is, or was: it only finds out there that somebody has been quicker
                var at = g.Loot[target].There ? g.Loot[target].Pos : House.Pieces[target].At;
                if (g.Nearest(who) == target || (at - me.Pos).sqrMagnitude < 0.5f)
                {
                    if (g.Nearest(who) != target) { Turn(at - me.Pos, ref s, 0.35f); }
                    else s.Take = me.Fresh || !me.Held.Take;
                    if (me.On != target && (stuck += dt) > 1.2f) { gone[target] = true; stuck = 0f; }
                    return s;
                }
                Walk(g, me, Paths.Stand(at, g.Open), ref s);
            }
            else Walk(g, me, House.Cars[who], ref s);
            s.Run = !quiet || !House.Inside(me.Pos);
            if (g.Open && Mathf.Abs(me.Pos.x) < House.BeamHalf && me.Pos.y > -3.4f && me.Pos.y < 0f && Dance(g, me, ref s)) { stuck = 0f; return s; }

            // Somebody with a torch is in the way: let him go past, or do something else
            if (dare > 0f) dare -= dt;
            else if (House.Inside(me.Pos + s.Move * 1.2f) && Risky(g, me, s.Move))
            {
                if (wait <= 0f && !Chance(By(0.35f, 1f))) { dare = 1.5f; return s; }
                wait += dt;
                if (wait > By(1.6f, 1.1f)) { wait = 0f; if (target >= 0 && target < shun.Length) shun[target] = g.Time + 7f; think = 0f; dare = target < 0 ? 0.8f : 0f; Elsewhere(g, me, 1f); }
                // Not in the doorway
                s.Move = House.Inside(me.Pos) ? Vector2.zero : (me.Pos - new Vector2(Mathf.Clamp(me.Pos.x, -11f, 11f), 0f)).normalized * 0.6f;
                if (!House.Inside(me.Pos) && !House.Inside(me.Pos + (House.Middle(Room.Hall) - me.Pos).normalized * 2f)) s.Move = Vector2.zero;
                s.Run = false;
                return s;
            }
            else wait = Mathf.Max(0f, wait - dt);

            return Loose(me, s, dt);
        }

        /// <summary>Caught on some corner: a step or two anywhere.</summary>
        Stick Loose(Thief me, Stick s, float dt)
        {
            if (s.Move.sqrMagnitude > 0.1f && (me.Pos - was).sqrMagnitude < 1e-5f) { if ((stuck += dt) > 0.4f) { wander = 0.35f; stuck = 0f; aim = new Vector2(Any(-1f, 1f), Any(-1f, 1f)); } } else stuck = Mathf.Max(0f, stuck - dt * 0.5f);
            was = me.Pos;
            if ((wander -= dt) > 0f) s.Move = aim;
            return s;
        }

        /// <summary>The next few steps this way lead into somebody's light, or right up to him. It hears those who are near.</summary>
        bool Risky(Game g, Thief me, Vector2 way)
        {
            if (way.sqrMagnitude < 0.01f) return false;
            way.Normalize();
            foreach (var x in g.G)
            {
                if (!x.Awake || (x.Pos - me.Pos).sqrMagnitude > 81f) continue;
                for (int k = 1; k <= 3; k++)
                {
                    var p = me.Pos + way * (k * By(0.6f, 0.75f));
                    var off = p - x.Pos;
                    float far = off.magnitude;
                    if (far < 1.5f && Vector2.Dot(-off, way) > 0f && House.Sees(x.Pos, me.Pos, false, g.Open)) return true;
                    if (far < Rules.Torch + 0.5f && Vector2.Dot(off, x.Ahead) > far * 0.89f && House.Sees(x.Pos, p, true, g.Open)) return true;
                }
            }
            return false;
        }

        /// <summary>In front of the three doors of the house.</summary>
        static readonly Vector2[] ways = { new Vector2(-12.9f, 0.2f), new Vector2(12.9f, 0.6f), new Vector2(-0.8f, -8.9f) };

        /// <summary>Somebody is behind this door: another one, then, if nobody seems to be at that.</summary>
        void Elsewhere(Game g, Thief me, float often)
        {
            if (House.Inside(me.Pos) || g.Carried(me.Who) > 0 || g.Left < 30f || !Chance(By(0.4f, 1f) * often)) return;
            float best = 99f;
            foreach (var at in ways)
            {
                float far = (at - me.Pos).magnitude;
                if (far < 3.5f) continue;
                foreach (var x in g.G) if (x.Awake && (x.Pos - at).sqrMagnitude < 20f) far += 12f * skill;
                far += Any(0f, 4f);
                if (far < best) { best = far; other = at; }
            }
            if (best < 99f) round = 14f;
        }

        /// <summary>The next corner of the garden on the way there, outside all the time.</summary>
        static Vector2 Around(Vector2 from, Vector2 to)
        {
            if (from.y > -8.5f && Mathf.Abs(from.x) > 12f && (to.y < -8f || to.x * from.x < 0f)) return new Vector2(12.9f * Mathf.Sign(from.x), -9f);
            return to.y > -8f && (from.x - to.x) * Mathf.Sign(to.x) < -0.5f ? new Vector2(to.x, -9f) : to;
        }

        void Walk(Game g, Thief me, Vector2 to, ref Stick s)
        {
            var off = Paths.Next(me.Pos, to, g.Open) - me.Pos;
            s.Move = off.sqrMagnitude > 0.0004f ? off.normalized * Mathf.Clamp01(off.magnitude * 6f) : Vector2.zero;
        }
        static void Turn(Vector2 way, ref Stick s, float how) { if (way.sqrMagnitude > 0.001f) s.Move = way.normalized * how; }

        /// <summary>What isn't where it was. Only what can be seen from here counts.</summary>
        void Notice(Game g, Thief me)
        {
            int i = g.Tick % gone.Length;
            if ((House.Pieces[i].At - me.Pos).sqrMagnitude > 64f) return;
            if (gone[i] && !g.Loot[i].There || !House.Sees(me.Pos, Vector2.MoveTowards(House.Pieces[i].At, me.Pos, 0.4f), false, g.Open)) return;
            gone[i] = !g.Loot[i].There;
        }

        void Choose(Game g, int who, Thief me)
        {
            float home = Paths.Far(me.Pos, House.Cars[who], g.Open), pace = Rules.Run * g.Pace(who) * 0.85f, spare = g.Left - home / pace;
            int load = g.Load(who), carried = g.Carried(who);
            target = -1;
            stuck = 0f;
            if (carried > 0 && (spare < By(3f, 7f) || load >= Rules.Sack - (skill > 0.4f ? 1 : 2) || g.Arms(who) >= 0 && load > 5)) return;
            float best = carried > 0 ? carried / (home + 4f) * By(0.8f, 1f) : 0f;
            for (int i = 0; i < gone.Length; i++)
            {
                if (gone[i] || g.Loot[i].Safe || g.Loot[i].By == who || !g.Fits(who, i)) continue;
                var at = g.Loot[i].There ? g.Loot[i].Pos : House.Pieces[i].At;
                // What lies about somewhere it only knows if it is near enough to have seen it
                if (g.Loot[i].There && g.Loot[i].Moved && (at - me.Pos).sqrMagnitude > 49f) continue;
                if (shun[i] > g.Time) continue;
                bool vault = House.RoomAt(at) == Room.Vault;
                if (vault && (skill < 0.25f || g.Bell > 0f || g.Time < 25f)) continue;
                var stand = vault && !g.Open ? House.Dial : at;
                float walk = Paths.Far(me.Pos, stand, g.Open), back = Paths.Far(stand, House.Cars[who], g.Open);
                float takes = House.Pieces[i].Takes + (vault ? 4f + (g.Open ? 0f : (1f - g.Crack) * Rules.CrackFor) : 0f);
                if ((walk + back) / pace + takes + By(2f, 6f) > g.Left) continue;
                float worth = (carried + g.Worth[i] * taste[i]) / (walk + back + takes * 3f + 4f);
                foreach (var x in g.G) if (x.Awake && (x.Pos - me.Pos).sqrMagnitude < 100f && (x.Pos - at).sqrMagnitude < 20f) worth *= By(0.8f, 0.3f);
                if (seenAgo < 3f && (seenAt - at).sqrMagnitude < 4f) worth *= 0.6f;
                if (worth <= best) continue;
                best = worth;
                target = vault && !g.Open ? Thief.Dial : i;
            }
        }

        /// <summary>Where to run: far from him, near to it, and best of all outside.</summary>
        Vector2 Refuge(Game g, Thief me, Guard from)
        {
            Vector2 best = House.Cars[me.Who];
            float most = -999f;
            for (int i = 0; i <= House.Rooms + 2; i++)
            {
                Vector2 at = i < House.Rooms ? Paths.Stand(House.Middle((Room)i), g.Open) : i == House.Rooms ? new Vector2(-12.9f, 0.2f) : i == House.Rooms + 1 ? new Vector2(12.9f, 0.6f) : new Vector2(-0.8f, -8.7f);
                if (i == (int)Room.Vault || i < House.Rooms && (at - me.Pos).sqrMagnitude < 9f) continue;
                float mine = Paths.Far(me.Pos, at, g.Open), his = Paths.Far(from.Pos, at, g.Open);
                float good = his - mine * 1.15f - mine * 0.25f + (i >= House.Rooms ? 3f : 0f) + (House.Sees(from.Pos, at, true, g.Open) ? -2f : 1f);
                var first = Paths.Next(me.Pos, at, g.Open) - me.Pos;
                if (Vector2.Dot(first.normalized, (from.Pos - me.Pos).normalized) > 0.5f) good -= 6f;
                if (good > most) { most = good; best = at; }
            }
            return best;
        }

        /// <summary>His light is on it, or will be in a moment. Which way is out?</summary>
        bool Shy(Game g, Thief me, Guard from, out Vector2 way)
        {
            way = Vector2.zero;
            if (!House.Inside(me.Pos)) return false;
            float ahead = By(0.15f, 0.6f);
            var soon = new Guard(from.N) { Pos = from.Pos + from.Ahead * (from.Speed * ahead), Yaw = from.Yaw, Mode = from.Mode };
            bool In(Vector2 p) { var off = p - soon.Pos; float far = off.magnitude; return far < Rules.Torch + 0.6f && Vector2.Dot(off, soon.Ahead) > far * 0.84f && House.Sees(soon.Pos, p, true, g.Open) || g.Lights(from, p); }
            if (!In(me.Pos)) return false;
            float best = -99f;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var at = me.Pos + d * 1.6f;
                if (!House.Free(at, 0.3f, g.Open) || !House.Free(me.Pos + d * 0.8f, 0.3f, g.Open)) continue;
                float good = (In(at) ? 0f : 3f) + (at - from.Pos).magnitude * 0.5f - (at - soon.Pos - soon.Ahead * 2f).magnitude * 0.05f + (In(me.Pos + d * 0.8f) ? 0f : 1f);
                if (good > best) { best = good; way = d; }
            }
            return best > -99f;
        }

        /// <summary>Not into a beam that is on, or will be before it's through.</summary>
        bool Dance(Game g, Thief me, ref Stick s)
        {
            if (Mathf.Abs(s.Move.y) < 0.1f || g.Bell > 0f) return false;
            float way = Mathf.Sign(s.Move.y);
            for (int n = 0; n < House.Beams.Length; n++)
            {
                int k = way > 0f ? n : House.Beams.Length - 1 - n;
                float ahead = (House.Beams[k] - me.Pos.y) * way;
                if (ahead < -Rules.BeamWide - 0.03f || ahead > 0.95f) continue;
                s.Run = false;
                if (ahead > 0.36f || ahead < Rules.BeamWide) return true; // slowly up to it; and in it already: on
                if (g.BeamOn(k) || g.BeamFor(k) < By(0.25f, 0.4f)) s.Move = Vector2.zero;
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- trouble

        void Trouble(Game g, Thief me, Thief foe, Guard near, ref Stick s)
        {
            trouble = Any(0.3f, 0.8f);
            if (seenAgo > 2.5f || !House.Inside(seenAt) || foe.Act > Act.Stumble) return;
            float far = 99f;
            foreach (var x in g.G) if (x.Mode != Mode.Chase) far = Mathf.Min(far, Paths.Far(x.Pos, seenAt, g.Open) * (x.Awake ? 1f : 2.4f));
            float mine = (seenAt - me.Pos).magnitude;
            if (seenAgo < 0.3f && me.Throws > 0 && far < Rules.ThrowLoud && mine > 2.6f && mine < Rules.ThrowFar + 1f && me.Toss < 0f) { aimFor = By(0.75f, 0.35f); trouble = Any(By(12f, 5f), By(24f, 10f)); return; }
            if (!Chance(By(0.15f, 0.5f))) return;
            if (me.Phones > 0 && House.RoomAt(seenAt) != Room.Vault && far < Rules.RingLoud && far > 3f && mine > 5f) s.Phone = !me.Held.Phone;
            else if (me.Lights > 0 && far < Rules.LitLoud) s.Light = !me.Held.Light;
            else if (me.Tips > 0 && (g.Left < 130f || g.Carried(foe.Who) > 2500)) s.Tip = !me.Held.Tip;
            if (s.Phone || s.Light || s.Tip) trouble = Any(By(14f, 7f), By(28f, 14f));
        }

        Stick Throwing(Game g, Thief me, Stick s, float dt)
        {
            float lead = 0.32f + (seenAt - me.Pos).magnitude * 0.055f;
            var to = seenAt + seenWay * (lead * By(0f, 0.8f));
            s.Aim = Vector2.MoveTowards(me.Held.Aim, to, dt * By(14f, 40f));
            aimFor -= dt;
            s.Throw = aimFor > 0f;
            if (aimFor <= 0f) aimFor = -1f;
            if (seenAgo > 0.8f && aimFor > 0f && Chance(0.05f)) aimFor = 0.01f;
            return s;
        }
    }
}
