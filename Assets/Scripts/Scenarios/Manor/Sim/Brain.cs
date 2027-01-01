using System;
using UnityEngine;

namespace Manor.Sim
{
    /// <summary>Plays for somebody who isn't there: the guest in one visit and the house in the other. It does nothing that a player couldn't, but it knows which rooms the keys are in when it is the house, as every house does.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        Stick hand;
        int visit = -1;

        // The guest
        /// <summary>Until it presses something again. Still: how long it hasn't got anywhere.</summary>
        float pull, still;
        /// <summary>Rooms it has been all through, a bit for each.</summary>
        int went;
        Vector2 was;

        // The house
        float wait;
        bool planned, saves;

        /// <param name="skill">0 to 1.</param>
        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Luck() => (float)dice.NextDouble();

        public Stick Think(Match g, int who)
        {
            if (visit != g.Visit)
            {
                visit = g.Visit;
                hand.Room = hand.Cam = 0; pull = still = 0f; went = 1; wait = 1.5f; planned = saves = false;
            }
            var s = Stick.Idle(hand);
            if (g.Phase == Phase.Visit) { if (g.IsGuest == who) Visit(g, ref s); else Haunt(g, ref s); }
            hand = s;
            return Stick.Unpack(s.Pack());
        }

        // ---------------------------------------------------------------- the guest

        void Visit(Match m, ref Stick o)
        {
            const float dt = Rules.Frame;
            var g = m.Guest;
            pull -= dt;
            if (g.Away) return;
            if (g.Held > 0f) { if (pull <= 0f) { pull = Mathf.Lerp(0.3f, 0.16f, skill); o.Use = true; } return; }
            if (g.Act != Act.None) return;

            int foe = -1;
            float near = 99f;
            for (int i = 0; i < m.Foes.Length; i++)
            {
                float l = (m.Foes[i].At - g.At).magnitude;
                if (m.Foes[i].Alive && m.Foes[i].Mood != Mood.Rise && m.Foes[i].Room == g.Room && l < near) { near = l; foe = i; }
            }
            if (g.Hp < 48f && g.Tonics > 0 && near > 2.5f) { o.Drink = true; return; }
            if (foe >= 0 && House.Clear(g.Room, g.At, m.Foes[foe].At, 0f, 1.1f))
            {
                var kind = m.Foes[foe].Kind;
                bool shoots = g.Ammo > 0 && kind != Card.Cook && near < 6.5f && (near > 0.9f || kind == Card.Hound) || g.Ammo > 9 && near > 2.4f && kind == Card.Cook;
                if (shoots || g.Ammo == 0 && near < 1.25f && m.Foes[foe].Mood != Mood.Rest)
                {
                    o.Aim = true;
                    if (g.Aim > 0.95f && pull <= 0f && g.Wait <= 0f) { pull = 0.12f + Luck() * Mathf.Lerp(0.7f, 0.1f, skill); o.Fire = true; }
                    return;
                }
            }

            // Where to?
            var goal = Vector2.zero;
            bool has = false, thing = false, hides = g.Hp < 32f && g.Tonics == 0 && m.Candle > 4f;
            if (g.Count == Rules.Keys) { if (g.Room == House.ExitRoom) { goal = House.Exit - new Vector2(0f, 0.6f); has = true; } }
            else
            {
                float least = 99f;
                for (int i = 0; i < m.Loot.Length; i++)
                {
                    float l = (House.Spots[i].At - g.At).magnitude;
                    if (m.Loot[i] != Loot.Gone && House.Spots[i].Room == g.Room && l < least) { least = l; goal = House.Spots[i].At; has = thing = true; }
                }
                foreach (var t in m.Traps)
                {
                    float l = (t.At - g.At).magnitude;
                    if (t.Id != 0 && t.Gift && t.Fools && t.Room == g.Room && l < least) { least = l; goal = t.At; has = thing = true; }
                }
                if (!has) went |= 1 << (int)g.Room;
            }
            if (hides && g.Room == Room.Sewing) { if (foe < 0) return; has = thing = false; }
            if (!has) { goal = House.At(Next(m, hides), g.Room, 0.45f); }
            if ((goal - g.At).magnitude < (thing ? 0.8f : 0.4f)) { if (pull <= 0f) { pull = 0.35f; o.Use = true; } return; }

            var way = (m.Nav.Way(g.Room, g.At, goal) - g.At).normalized;
            if (still < 3f)
                foreach (var f in m.Foes)
                {
                    var off = g.At - f.At;
                    float l = off.magnitude;
                    if (f.Alive && f.Mood != Mood.Rise && f.Room == g.Room && l < 2.3f && l > 1e-3f) way += off / l * ((2.3f - l) * 0.9f);
                }
            if ((g.At - was).magnitude > 0.5f) { was = g.At; still = 0f; } else still += dt;
            if (still < 2f)
                foreach (var t in m.Traps)
                {
                    var to = t.At - g.At;
                    float l = to.magnitude;
                    if (t.Id == 0 || t.Gift || t.Fools || t.Room != g.Room || l >= 1f) continue;
                    float side = to.x * way.y - to.y * way.x < 0f ? -1f : 1f;
                    way += new Vector2(-way.y, way.x) * (side * (1.1f - l) * 2f);
                }
            o.Move = Vector2.ClampMagnitude(way, 1f);
            if (o.Move.magnitude < 0.3f) o.Move = way.normalized;
            o.Run = foe >= 0 || g.Count == Rules.Keys || m.Left < 110f || (int)(m.Time / 5f) % 3 > 0;
        }

        /// <summary>The door to go through: to the hall with all the keys, else to the nearest room it hasn't been through.</summary>
        Door Next(Match m, bool hides)
        {
            var g = m.Guest;
            Door best = null;
            if (!hides && m.Lead >= 0 && m.Lead != (int)g.Room && (best = m.Nav.Route(g.Room, (Room)m.Lead, 0, m.Locks, out _)) != null) return best; // the clock said so
            int least = 99;
            for (int pass = 0; pass < 2 && best == null; pass++)
                for (int r = 0; r < House.Rooms; r++)
                {
                    var to = (Room)r;
                    bool wants = hides ? to == Room.Sewing : g.Count == Rules.Keys ? to == House.ExitRoom : pass == 0 ? (went >> r & 1) == 0 && to != Room.Sewing : Any(m, to);
                    if (!wants || to == g.Room) continue;
                    var d = m.Nav.Route(g.Room, to, 0, m.Locks, out int l);
                    if (d != null && l < least) { least = l; best = d; }
                }
            if (best != null) return best;
            foreach (var d in House.DoorsOf[(int)g.Room]) if (m.Locks[d.Id] <= 0f) return d;
            return House.DoorsOf[(int)g.Room][0];
        }

        static bool Any(Match m, Room r) { for (int i = 0; i < m.Loot.Length; i++) if (m.Loot[i] != Loot.Gone && House.Spots[i].Room == r) return true; return false; }
        static bool Key(Match m, Room r) { for (int i = 0; i < m.Loot.Length; i++) if (m.Loot[i] >= Loot.Key0 && House.Spots[i].Room == r) return true; return false; }
        static int Foes(Match m, Room r, bool awake = false) { int n = 0; foreach (var f in m.Foes) if (f.Alive && f.Room == r && (!awake || f.Mood == Mood.Walk)) n++; return n; }

        // ---------------------------------------------------------------- the house

        readonly float[] weights = new float[Rules.Deck.Length];

        void Haunt(Match m, ref Stick o)
        {
            if ((wait -= Rules.Frame) > 0f) return;
            wait = Think(m, ref o) * Mathf.Lerp(1.7f, 0.85f, skill);
        }

        /// <summary>One thought. Returns how long it takes until the next.</summary>
        float Think(Match m, ref Stick o)
        {
            var g = m.Guest;
            var h = m.Host;
            var room = g.To;
            bool all = g.Count == Rules.Keys;
            if (!planned)
            {
                // To where they are, or to a room next to it, rather one with something worth having
                float sum = 0f;
                Room to = room;
                void Option(Room r, float w) { sum += w; if (Luck() * sum < w) to = r; }
                Option(room, g.Away ? 0.01f : 2.2f);
                foreach (var d in House.DoorsOf[(int)room])
                {
                    var n = d.Other(room);
                    Option(n, (Key(m, n) ? 2.6f : Any(m, n) ? 1f : 0.35f) * (House.Of(n).Safe ? 0.1f : 1f) * (Foes(m, n) > 1 ? 0.3f : 1f) + (all && n == House.ExitRoom ? 4f : 0f));
                }
                if (all) Option(House.ExitRoom, 3f);
                planned = true;
                if (to == h.Room) return 0.3f;
                o.Room = (int)to; o.Cam = dice.Next(House.Shots[(int)to].Length);
                return 0.8f + Luck() * 0.7f;
            }
            // Now and then it saves up for the cook
            if (!saves && h.Back[(int)Card.Cook] <= 0f && m.Time > 20f && h.Dread < Rules.Deck[(int)Card.Cook].Cost && Luck() < 0.12f) saves = true;
            if (saves && h.Dread < Rules.Deck[(int)Card.Cook].Cost) { if (Luck() < 0.4f) planned = false; return 1f; }
            saves = false;

            var r0 = h.Room;
            bool here = r0 == g.Room && !g.Away;
            int shots = House.Shots[(int)r0].Length;
            if (here && shots > 1 && h.Cam == g.Cam && Luck() < 0.5f) { o.Cam = (h.Cam + 1) % shots; return 0.35f; }

            Vector2? worth = null, door = null;
            for (int i = 0; i < m.Loot.Length; i++) if (m.Loot[i] != Loot.Gone && House.Spots[i].Room == r0 && (worth == null || m.Loot[i] >= Loot.Key0)) worth = House.Spots[i].At;
            foreach (var d in House.DoorsOf[(int)r0]) if (d.Other(r0) == room) door = House.At(d, r0, 1.3f);
            bool company = here && Foes(m, r0) > 0;
            weights[(int)Card.Butler] = 3f; weights[(int)Card.Hound] = 2.6f; weights[(int)Card.Cook] = 30f;
            weights[(int)Card.Snare] = here ? 0.8f : 2.2f; weights[(int)Card.Gift] = here ? 0.5f : 1.4f;
            weights[(int)Card.Lock] = company ? 3f : 0f; weights[(int)Card.Dark] = company ? 1.5f : 0.2f; weights[(int)Card.Angle] = here && Foes(m, r0, true) > 0 ? 1.5f : 0f;
            float total = 0f;
            int card = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f || h.Back[i] > 0f || h.Dread < Rules.Deck[i].Cost) continue;
                total += weights[i];
                if (Luck() * total < weights[i]) card = i;
            }
            planned = false;
            if (card < 0) return 1f + Luck();

            var c = (Card)card;
            for (int i = 0; i < 5; i++)
            {
                Vector2? at = c == Card.Lock || c == Card.Dark || c == Card.Angle ? g.At
                    : i > 0 || c == Card.Gift || c == Card.Cook ? Somewhere(r0, null, 0f)
                    : c == Card.Snare ? Somewhere(r0, Luck() < 0.6f && door != null ? door : worth, 0.6f)
                    : Somewhere(r0, Luck() < 0.6f ? worth : null, 1.6f);
                if (c == Card.Lock)
                {
                    float least = 99f;
                    foreach (var d in House.DoorsOf[(int)r0]) if ((d.At - g.At).magnitude < least) { least = (d.At - g.At).magnitude; at = d.At; }
                }
                if (at == null) continue;
                o.Play(c, r0, at.Value);
                if (m.Why(c, Stick.Unpack(o.Pack()).Place) == null) return 1.6f + Luck() * 2.6f;
                o.Order = hand.Order; // never mind
            }
            return 0.6f;
        }

        Vector2? Somewhere(Room r, Vector2? near, float far)
        {
            var q = House.Of(r);
            for (int i = 0; i < 24; i++)
            {
                var p = near != null ? near.Value + House.Way(Luck() * 6.28f) * (far * (0.4f + Luck())) : q.At + new Vector2(Luck() * q.Size.x, Luck() * q.Size.y);
                if (House.Free(r, p, 0.32f)) return p;
            }
            return null;
        }
    }
}
