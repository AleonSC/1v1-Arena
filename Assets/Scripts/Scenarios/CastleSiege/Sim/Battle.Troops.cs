using System.Collections.Generic;
using UnityEngine;

namespace Siege.Sim
{
    /// <summary>One soldier, or a ram with its crew.</summary>
    public sealed class Soldier
    {
        public int Id, Side;
        public Troop Kind;
        public Vector2 At, Speed;
        public float Health;
        /// <summary>Goes from 1 to 0 with every blow.</summary>
        public float Swing;
        public bool Fighting;
        internal float pause;
    }

    /// <summary>Those who walk over and take on the walls.</summary>
    public sealed partial class Battle
    {
        /// <summary>Troops only reach this high.</summary>
        const float Reach = 2.2f;

        Trouble Recruit(int side, Troop kind)
        {
            var spec = Rules.Of(kind);
            if (!AtWar) return Trouble.Truce;
            if (Wait[side, (int)kind] > 0f) return Trouble.NotReady;
            int mine = 0;
            foreach (var s in Soldiers) if (s.Side == side) mine++;
            if (mine + spec.Count > Rules.MaxTroops / 2) return Trouble.Crowded;
            if (spec.Price > Castles[side].Gold) return Trouble.NoGold;
            Castles[side].Gold -= spec.Price;
            Wait[side, (int)kind] = spec.Wait;
            for (int i = 0; i < spec.Count; i++)
            {
                float x = -Field.Way(side) * Field.Camp;
                Soldiers.Add(new Soldier { Id = NewId(), Side = side, Kind = kind, At = new Vector2(x, Field.Ground(Map, x)), Health = spec.Health, pause = i * 0.55f });
            }
            Say(Happening.March, new Vector2(-Field.Way(side) * Field.Camp, 1f), side, (float)kind);
            return Trouble.None;
        }

        internal void Hurt(Soldier s, float damage)
        {
            if (s.Health <= 0f) return;
            s.Health -= damage;
            if (s.Health > 0f) return;
            Say(Happening.Down, s.At, s.Side, (float)s.Kind);
            if (s.Kind == Troop.Sapper) Blast(s.At + new Vector2(0f, 0.6f), s.Side, Rules.BlastDamage, Rules.BlastReach);
        }

        /// <summary>Rubble comes down on whoever stands there.</summary>
        internal void Crush(Vector2 at, float speed)
        {
            foreach (var s in Soldiers)
                if (Mathf.Abs(s.At.x - at.x) < 1.5f && Mathf.Abs(s.At.y - at.y) < 1.5f) Hurt(s, speed * 9f);
        }

        void March(float dt)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                var s = Soldiers[i];
                s.Speed = Vector2.zero;
                if (s.Health <= 0f) continue;
                s.Swing = Mathf.Max(0f, s.Swing - dt / Beat(s.Kind));
                if (s.pause > 0f) { s.pause -= dt; continue; }
                March(s, dt);
            }
            Soldiers.RemoveAll(s => s.Health <= 0f);
        }

        /// <summary>Seconds between blows.</summary>
        static float Beat(Troop t) => t == Troop.Ram ? 1.6f : 0.75f;

        void March(Soldier s, float dt)
        {
            var spec = Rules.Of(s.Kind);
            int way = Field.Way(s.Side);
            s.Fighting = false;

            // Whoever comes the other way has to be dealt with first. Sappers don't stop for anyone.
            Soldier foe = null;
            float close = spec.Reach;
            foreach (var x in Soldiers)
            {
                float d = (x.At.x - s.At.x) * way;
                if (x.Side == s.Side || x.Health <= 0f || d < -0.8f || d > close) continue;
                close = d;
                foe = x;
            }
            if (foe != null && s.Kind == Troop.Sapper) { Hurt(s, 1000f); return; }
            if (foe != null && s.Kind == Troop.Swords)
            {
                if (Blow(s)) { Hurt(foe, spec.Damage); Say(Happening.Clash, foe.At + Vector2.up, s.Side, 0f); }
                return;
            }

            // The closest thing they can reach that is part of the castle.
            var castle = Castles[1 - s.Side];
            Beam wall = null; Machine machine = null;
            float far = float.MaxValue;
            foreach (var b in castle.Truss.Beams)
            {
                if (!b.Held) continue;
                var low = b.A.At.y < b.B.At.y ? b.A.At : b.B.At;
                float d = (low.x - s.At.x) * way;
                if (low.y - s.At.y > Reach || Mathf.Abs(d) >= far) continue;
                far = Mathf.Abs(d);
                wall = b;
            }
            foreach (var m in castle.Machines)
            {
                float d = Mathf.Abs(m.At.x - s.At.x) - 0.8f;
                if (m.Falling || m.At.y - s.At.y > Reach || d >= far) continue;
                far = d;
                machine = m;
            }
            if (machine == null && wall == null) return;
            if (far <= spec.Reach)
            {
                if (s.Kind == Troop.Sapper) { Hurt(s, 1000f); return; }
                if (!Blow(s)) return;
                if (machine != null) castle.Hurt(machine, spec.WallDamage * 1.5f);
                else
                {
                    Push(wall, new Vector2(way, 0f), s.Kind == Troop.Ram ? 9f : 0.5f);
                    castle.Hurt(wall, spec.WallDamage * (wall.Stuff == Stuff.Stone && s.Kind == Troop.Swords ? 0.6f : 1f));
                }
                Say(Happening.Clash, new Vector2(s.At.x + way * spec.Reach, s.At.y + 1f), s.Side, 1f + (int)s.Kind);
                return;
            }

            // On they go, without walking into each other.
            float toward = Mathf.Sign((machine != null ? machine.At.x : (wall.A.At.y < wall.B.At.y ? wall.A.At.x : wall.B.At.x)) - s.At.x), speed = spec.Speed;
            foreach (var x in Soldiers)
                if (x != s && x.Side == s.Side && x.Health > 0f && (x.At.x - s.At.x) * toward is float gap && (gap > 0f || gap == 0f && x.Id < s.Id) && gap < (x.Kind == Troop.Ram || s.Kind == Troop.Ram ? 1.6f : 0.7f) && Rules.Of(x.Kind).Speed <= spec.Speed)
                    speed = 0f;
            float to = s.At.x + toward * speed * dt, slope = (Field.Ground(Map, to) - s.At.y) / Mathf.Max(0.001f, Mathf.Abs(to - s.At.x));
            if (slope > 0f) to = s.At.x + (to - s.At.x) / (1f + slope); // uphill is slower
            var next = new Vector2(to, Field.Ground(Map, to));
            s.Speed = (next - s.At) / dt;
            s.At = next;
        }

        bool Blow(Soldier s)
        {
            s.Fighting = true;
            if (s.Swing > 0f) return false;
            s.Swing = 1f;
            return true;
        }
    }
}
