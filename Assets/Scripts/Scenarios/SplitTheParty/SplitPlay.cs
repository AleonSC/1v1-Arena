using System.Collections.Generic;
using UnityEngine;
using Split.Sim;
using Random = UnityEngine.Random;

namespace Split
{
    // Plays back what happened, event by event: figures hop from spot to spot, dice roll, things fall over.
    public sealed partial class SplitView
    {
        static float Ease(float t) => t * t * (3f - 2f * t);
        static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        static Color Hex(int c) => SplitLook.Hex(c);
        static readonly Color ember = Hex(0xff7a1c), spark = Hex(0xffd060), goldA = Hex(0xffd76a), goldB = Hex(0xfff0b0), dust = Hex(0x7a6a58);

        IEnumerable<Wait> Play(Sim.Event e)
        {
            switch (e.What)
            {
                case Ev.Room: return NextRoom(e);
                case Ev.Order: Order.Clear(); foreach (float id in e.More) Order.Add((int)id); break;
                case Ev.Turn: return Turns(e);
                case Ev.Round: Round = (int)e.A; break;
                case Ev.Walk: return Walks(e);
                case Ev.Shuffle: { var f = Find(e.Id); if (f != null) { f.X = e.A; f.Y = e.B; Place(f); } break; }
                case Ev.Roll: return Rolls(e);
                case Ev.Strike: return Strikes(e);
                case Ev.Miss: return Misses(e);
                case Ev.Hurt: return Hurts(e);
                case Ev.Heal: return Heals(e);
                case Ev.Down: return Downs(e);
                case Ev.Dead: return Dies(e);
                case Ev.Push: return Pushed(e);
                case Ev.Gone: { var f = Find(e.Id); if (f != null) { f.Gone = true; f.Shown = false; if (turn == f) Follow(); } break; }
                case Ev.Loot: return Takes(e);
                case Ev.Drop: return Drops(e);
                case Ev.Open: return Opens(e);
                case Ev.Mimic: return Bites(e);
                case Ev.Boom: return Booms(e);
                case Ev.Blast: return Blasts(e);
                case Ev.Held: return Ties(e);
                case Ev.Free: { var f = Find(e.Id); if (f != null) f.Tied = 0f; break; }
                case Ev.Creak: return Creaks(e);
                case Ev.Wake: return Wakes(e);
                case Ev.Cry: return Cries_(e);
                case Ev.Steal: return Steals(e);
                case Ev.Fetch: return Fetches(e);
                case Ev.Swing: return Swings(e);
                case Ev.Leap: return Leaps(e);
                case Ev.Chance: return Catches(e);
                case Ev.Leave: return Leaves(e);
            }
            return new Wait[0];
        }

        // ------------------------------------------------------------ helpers

        Wait Float(Vector3 at, string text, Say like, float seconds = 1.1f)
        {
            var w = new Word { At = at, Text = text, Like = like };
            Words.Add(w);
            return reel.Do(seconds, t => { w.T = t; if (t >= 1f) Words.Remove(w); });
        }

        /// <summary>The ring under whoever's turn it is.</summary>
        void Follow()
        {
            if (turn == null || !turn.Up) { Marks.Active.Shown = false; return; }
            Marks.Active.Dashes = turn.Side < 2 ? 14f : 0f;
            Marks.Active.Set(new Vector3(turn.At.x, High(turn.X, turn.Y) + 0.06f, turn.At.z), turn.Kind == Kind.Dragon ? 1.75f : turn.Kind == Kind.Cube ? 1.35f : 0.62f, SplitLook.Tint[turn.Side]);
        }

        Wait Face(Figure f, Vector3 at)
        {
            var d = at - f.At;
            float to = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, from = f.Yaw, by = Mathf.DeltaAngle(from, to);
            if (Mathf.Abs(by) < 3f || f.Nap || d.x * d.x + d.z * d.z < 0.01f) return null;
            return reel.Do(0.12f, t => f.Yaw = from + by * t);
        }

        /// <summary>At somebody and back: tells when it lands.</summary>
        IEnumerable<Wait> Lunge(Figure f, Vector3 at, float far, System.Action then)
        {
            Vector3 p = f.At, v = at - p;
            v.y = 0f;
            v = v.normalized * far;
            yield return reel.Do(0.1f, t => { f.At = p - v * (0.35f * t); f.Pitch = -10f * t; });
            yield return reel.Do(0.09f, t => { f.At = p + v * Mathf.Lerp(-0.35f, 1f, t); f.Pitch = Mathf.Lerp(-10f, 17f, t); });
            then?.Invoke();
            reel.Do(0.2f, t => { f.At = p + v * (1f - Ease(t)); f.Pitch = 17f * (1f - t); });
        }

        IEnumerable<Wait> Shot(Vector3 a, Vector3 b, float fast, float arc, Piece body, Sparks.Look? trail)
        {
            float l = (b - a).magnitude;
            yield return reel.Do(Mathf.Min(0.5f, 0.08f + l / fast), t =>
            {
                var p = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * l * arc);
                if (body != null) { var way = b - p; body.At.localPosition = p; if (way.sqrMagnitude > 0.01f) body.At.localRotation = Quaternion.LookRotation(way); }
                if (trail != null) { Fly.Puff(3, p, trail.Value); Flash(p, 7f, ember, 30f); }
            });
            body?.Away();
        }

        IEnumerable<Wait> Burst(Vector3 floor, float r)
        {
            var p = floor + Vector3.up * 0.3f;
            Sound(Snd.Boom, 1f);
            shake = 2.4f;
            Fly.Puff(150, p, new Sparks.Look(ember) { Speed = r * 2.6f, Heavy = 1.5f, Long = 0.85f, Size = 0.85f, Up = 0.7f, Wide = 0.8f, Solid = 0.75f, Fire = true });
            Fly.Puff(26, p, new Sparks.Look(Hex(0x4d433d)) { Speed = r * 1.5f, Heavy = -1.4f, Long = 1.5f, Size = 0.9f, Up = 0.9f, Grow = 1.6f, Solid = 0.4f, Wide = 1.6f });
            reel.Do(0.7f, t => { Flash(p + Vector3.up * 2f, 16f, Hex(0xff8a30), 200f * (1f - t) * (1f - t)); Fly.Glint(p, r * 3.2f * Out(t), Hex(0xffb050), 0.95f * (1f - t)); });
            yield return reel.Do(0.3f);
        }

        // ------------------------------------------------------------ what can happen

        IEnumerable<Wait> NextRoom(Sim.Event e)
        {
            var g = new Game();
            g.Read(e.More, 0);
            turn = null; TurnOf = 0; Round = 1;
            Order.Clear();
            Build(g);
            for (int s = 0; s < 2; s++) Bank[s] = g.Bank[s];
            atZoom = 1.18f; Middle = Vector2.zero; Zoom = 1f;
            Card = 1; CardLeft = 2.3f;
            yield return reel.Do(0.9f);
        }

        IEnumerable<Wait> Turns(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            turn = f; TurnOf = e.Id;
            Follow();
            yield return reel.Do(f.Side == 2 ? 0.12f : 0.2f);
        }

        IEnumerable<Wait> Walks(Sim.Event e)
        {
            var f = Find(e.Id);
            var way = e.Way();
            if (f == null || way.Length < 2) yield break;
            var far = new float[way.Length];
            for (int i = 1; i < way.Length; i++) far[i] = far[i - 1] + (float)Spot.Far(way[i - 1], way[i]);
            float l = far[far.Length - 1];
            if (l < 0.02f) yield break;
            bool big = f.Kind == Kind.Dragon || f.Kind == Kind.Cube;
            int steps = Mathf.Max(1, Mathf.RoundToInt(l / (big ? 1.6f : 1.05f))), last = 0;
            yield return reel.Do(Mathf.Min(1.7f, 0.16f + l / (big ? 6f : 8.5f)), t =>
            {
                float d = t * l;
                int i = 1;
                while (i < way.Length - 1 && d > far[i]) i++;
                Spot a = way[i - 1], b = way[i], at = Spot.Between(a, b, Mathf.Clamp01((d - far[i - 1]) / Mathf.Max(0.0001f, far[i] - far[i - 1])));
                f.X = at.X; f.Y = at.Y;
                Place(f);
                float s = t * steps % 1f, h = t >= 1f ? 0f : Mathf.Sin(s * Mathf.PI);
                if (f.Kind == Kind.Cube) f.Size = new Vector3(1f + 0.06f * h, 1f - 0.09f * h, 1f + 0.06f * h);
                else { f.At += Vector3.up * (h * (big ? 0.3f : 0.24f)); f.Roll = ((int)(t * steps) % 2 == 0 ? 1f : -1f) * h * 7.5f; }
                f.Yaw += Mathf.DeltaAngle(f.Yaw, Mathf.Atan2((float)(b.X - a.X), -(float)(b.Y - a.Y)) * Mathf.Rad2Deg) * 0.3f;
                int n = (int)(t * steps);
                if (n != last)
                {
                    last = n;
                    Sound(big ? Snd.Stomp : Snd.Step, 0.9f + Random.value * 0.2f);
                    Fly.Puff(3, new Vector3(f.At.x, High(f.X, f.Y) + 0.1f, f.At.z), new Sparks.Look(Hex(0x6b5c4c)) { Speed = 0.9f, Long = 0.4f, Size = 0.16f, Heavy = 1f, Solid = 0.6f });
                }
                if (turn == f) Follow();
            });
            f.Roll = 0f;
        }

        Vector3? Where(int id)
        {
            if (figures.TryGetValue(id, out var f)) return f.At;
            if (chests.TryGetValue(id, out var c)) return c.At.localPosition;
            if (barrels.TryGetValue(id, out var b)) return b.At.localPosition;
            return loot.TryGetValue(id, out var l) ? l.At : (Vector3?)null;
        }

        IEnumerable<Wait> Rolls(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Vector3 a = f.At, b = Where(e.To) ?? a;
            if (e.To != 0 && e.To != e.Id) { var w = Face(f, b); if (w != null) yield return w; }
            int die = Mathf.Clamp((int)e.B, 1, 20), other = (int)e.C;
            bool two = other > 0, crit = e.F > 1.5f;
            float yaw = atYaw * Mathf.Deg2Rad, from = f.Side == 1 ? 4.5f : -4.5f;
            Vector3 mid = new Vector3(Mathf.Clamp((a.x + b.x) / 2f, -9f, 9f), Mathf.Max(a.y, b.y), Mathf.Max(-5.4f, Mathf.Min(a.z, b.z) - 1.5f));
            Vector3 view = (Eye.transform.position - mid).normalized, side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)), up = (Vector3.up * 0.45f + view * 0.75f).normalized;
            var flat = Quaternion.LookRotation(up, Vector3.up);
            var dice = new List<Piece>(); var ends = new List<Vector3>(); var turns = new List<Quaternion>();
            for (int i = 0; i < (two ? 2 : 1); i++)
            {
                ends.Add(mid + side * (two ? i == 1 ? 0.95f : -0.75f : 0f) + Vector3.up * 0.62f);
                turns.Add(flat * Clay.Shows(i == 0 ? die : Mathf.Clamp(other, 1, 20)));
                dice.Add(SplitBoard.Die(stage, f.Side, 1, ends[i] + Vector3.up * 50f, 0f));
            }
            var round = new Vector3(0.6f, 0.2f, f.Side == 1 ? -1f : 1f).normalized;
            Sound(Snd.Dice, 1f);
            yield return reel.Do(0.62f, k =>
            {
                float s = Out(k);
                for (int i = 0; i < dice.Count; i++)
                {
                    var p = Vector3.Lerp(ends[i] + side * from + new Vector3(0f, 1.5f, -1.6f), ends[i], s);
                    p.y = ends[i].y + Mathf.Abs(Mathf.Cos(k * k * 9.4f)) * Mathf.Pow(1f - k, 1.4f) * 1.7f;
                    dice[i].Put(p, Quaternion.AngleAxis((1f - s) * 745f, round) * turns[i]);
                }
            });
            Rolled = e; RolledAt = mid + Vector3.up * 0.6f;
            if (crit) { Sound(Snd.Crit, 1f); Fly.Puff(40, mid + Vector3.up * 0.7f, new Sparks.Look(goldA, Hex(0xfff3c4)) { Speed = 5f, Long = 0.8f }); }
            else Sound(Snd.Tok, 1f);
            yield return reel.Do(crit || die == 1 ? 0.75f : 0.5f, k =>
            {
                if (two) dice[1].At.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, Mathf.Min(1f, k * 3f));
                if (crit) dice[0].At.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Mathf.Min(1f, k * 2f) * Mathf.PI));
            });
            reel.Do(0.18f, k =>
            {
                foreach (var d in dice) { d.At.localScale = Vector3.one * Mathf.Max(0.001f, 1f - k); if (k >= 1f) d.Away(); }
                if (k >= 1f && Rolled == e) Rolled = null;
            });
        }

        static Form Arrow()
        {
            var c = new Clay { Paint = Clay.Tinted(0xcaa36a, 0.2f), Place = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one) };
            c.Tube(0.018f, 0.018f, -0.45f, 0.45f, 6);
            c.Paint = Clay.Tinted(0xb9c4ce, 0.8f); c.Tube(0.045f, 0f, 0.45f, 0.58f, 6);
            c.Paint = Clay.Tinted(0xe4dcc8, 0.1f); c.Tube(0.05f, 0.03f, -0.45f, -0.28f, 4);
            return c.Form;
        }

        IEnumerable<Wait> Strikes(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            var d = Deed.Of((Act)(int)e.A);
            Vector3 b = Floor(e.B, e.C) + Vector3.up * 0.9f, a = f.At + Vector3.up * 1.4f;
            if (e.E > 0.5f) Float(f.Top(), "From behind", Say.Note);
            if (d.Far && d.Fire)
            {
                Sound(Snd.Fire, 1f);
                foreach (var w in Shot(a, b, 24f, 0.04f, null, new Sparks.Look(ember) { Fire = true, Solid = 0.7f, Speed = 0.7f, Heavy = -1f, Long = 0.45f, Size = 0.42f })) yield return w;
            }
            else if (d.Far)
            {
                Sound(Snd.Bow, 1f);
                foreach (var w in Shot(a, b, 42f, 0.05f, new Piece(stage, SplitLook.Kept("arrow", Arrow)).Put(a, Quaternion.identity), null)) yield return w;
            }
            else foreach (var w in Lunge(f, b, f.Kind == Kind.Dragon ? 1f : 0.55f, () => Sound(e.D > 0.5f ? Snd.Hit : Snd.Whiff, 1f))) yield return w;
        }

        IEnumerable<Wait> Misses(Sim.Event e)
        {
            var f = Find(e.To);
            if (f == null) yield break;
            bool hand = e.A > 0.5f;
            if (!hand && f.Hp > 0) reel.Do(0.3f, t => { float k = Mathf.Sin(t * Mathf.PI); f.Off.x = k * 0.35f; f.Roll = k * 14f; });
            Float(f.Top(), hand ? "Nope" : "Miss", Say.Miss);
            yield return reel.Do(0.28f);
        }

        IEnumerable<Wait> Hurts(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            bool fire = e.B > 0.5f && e.B < 1.5f;
            var c = f.Kind == Kind.Skeleton || f.Kind == Kind.Archer ? Hex(0xe8dcc0) : f.Kind == Kind.Cube ? Hex(0x8ff0a0) : Hex(0xc21a1a);
            Fly.Puff(Mathf.Min(26, 8 + (int)e.A), f.At + Vector3.up * (f.Tall * 0.6f), new Sparks.Look(fire ? ember : c, fire ? spark : c) { Speed = 3.4f, Solid = fire ? 0f : 0.9f, Size = 0.11f });
            Float(f.Top(), "−" + (int)e.A, e.A >= 12f ? Say.Big : Say.Hurt);
            shake = Mathf.Min(1.6f, shake + e.A * 0.035f);
            f.Hp = (int)e.C;
            yield return reel.Do(0.26f, t => { float k = Mathf.Sin(t * 30f) * (1f - t); f.Off.x = k * 0.12f; f.Roll = k * 9f; });
            f.Off.x = 0f; f.Roll = 0f;
        }

        IEnumerable<Wait> Heals(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Sound(Snd.Heal, 1f);
            Fly.Puff(26, f.At + Vector3.up * 0.4f, new Sparks.Look(Hex(0xffe9a0), Hex(0xb8ffd0)) { Speed = 1f, Up = 2.4f, Heavy = -1.5f, Long = 0.9f, Wide = 0.7f, Size = 0.14f });
            if (e.B > 0.5f) yield return reel.Do(0.35f, t => { f.Pitch = Mathf.Lerp(-90f, 0f, Ease(t)); f.Off.y = Mathf.Lerp(0.18f, 0f, t); });
            if (e.B > 0.5f) f.Rise();
            f.Hp = (int)e.C;
            Float(f.Top(), "+" + (int)e.A, Say.Heal);
            yield return reel.Do(0.3f);
        }

        IEnumerable<Wait> Downs(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            f.Hp = 0;
            Sound(Snd.Fall, 1f);
            yield return reel.Do(0.34f, t => { f.Pitch = -90f * t * t; f.Off = new Vector3(0f, 0.18f * t, 0f); });
            f.Lie();
            shake = 0.5f;
            Fly.Puff(12, f.At, new Sparks.Look(dust) { Speed = 2f, Heavy = 2f, Long = 0.5f, Size = 0.25f, Solid = 0.7f });
            if (turn == f) Follow();
        }

        IEnumerable<Wait> Dies(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            f.Hp = 0;
            Sound(Snd.Fall, 1f);
            if (f.Kind == Kind.Cube)
            {
                Fly.Puff(120, f.At + Vector3.up * 0.9f, new Sparks.Look(Hex(0x8ff0a0), Hex(0x5cc870)) { Speed = 5f, Solid = 0.6f, Size = 0.24f, Wide = 1.4f });
                f.Gone = true; f.Shown = false;
                yield return reel.Do(0.2f);
                yield break;
            }
            bool dragon = f.Kind == Kind.Dragon;
            yield return reel.Do(dragon ? 1.1f : 0.36f, t => { f.Roll = 90f * t * t * (dragon ? 0.45f : 1f); f.Off.y = 0.2f * t; });
            shake = dragon ? 2f : 0.5f;
            // The hand that takes it off the board isn't in the picture
            reel.Do(0.7f, t => { f.At += Vector3.up * (t * t * 0.9f); if (t >= 1f) { f.Gone = true; f.Shown = false; } });
        }

        IEnumerable<Wait> Pushed(Sim.Event e)
        {
            Figure f = Find(e.Id), by = Find(e.To);
            if (f == null) yield break;
            Sound(Snd.Shove, 1f);
            if (by != null) { var w = Face(by, f.At); if (w != null) yield return w; foreach (var l in Lunge(by, f.At, 0.5f, null)) yield return l; }
            Spot a = new Spot(e.A, e.B), b = new Spot(e.C, e.D);
            float h0 = High(a.X, a.Y), far = (float)Spot.Far(a, b);
            bool pit = e.E > 0.5f && e.E < 1.5f, ledge = e.E > 1.5f;
            yield return reel.Do(0.12f + far * 0.075f, t =>
            {
                var s = Spot.Between(a, b, Out(t));
                f.X = s.X; f.Y = s.Y;
                f.At = SplitBoard.At(s.X, s.Y, Mathf.Max(High(s.X, s.Y), h0 - (ledge ? t * t * h0 : 0f)));
                f.Pitch = -20f * Mathf.Sin(t * Mathf.PI);
            });
            if (!pit) { Place(f); yield break; }
            Sound(Snd.Scream, 1f);
            Float(f.Top(), "Aaaaa", Say.Note);
            yield return reel.Do(0.75f, t => { f.At = SplitBoard.At(f.X, f.Y, -t * t * 7f); f.Pitch = -172f * t; });
            f.Gone = true; f.Shown = false;
            f.Rise();
        }

        /// <summary>Gold flies from here to there.</summary>
        void Coins(Vector3 from, Figure to, int n, float seconds)
        {
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) a[i] = from + new Vector3((Random.value - 0.5f) * 0.8f, 0.3f, (Random.value - 0.5f) * 0.8f);
            reel.Do(seconds, t =>
            {
                for (int i = 0; i < n; i++)
                {
                    float k = Mathf.Clamp01(t * 1.35f - i * 0.02f);
                    Fly.Glint(Vector3.Lerp(a[i], to.At + Vector3.up * 1.1f, k * k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.1f), 0.32f, Hex(0xffc24a), 1f);
                }
            });
        }

        IEnumerable<Wait> Takes(Sim.Event e)
        {
            var f = Find(e.Id);
            if (loot.TryGetValue(e.To, out var l)) { loot.Remove(e.To); l.Body.Away(); }
            if (f == null) yield break;
            Sound(Snd.Coin, 1f);
            Coins(l != null ? l.At : Where(e.To) ?? Floor(e.E, e.F), f, Mathf.Min(14, 3 + Mathf.RoundToInt(e.A / 7f)), 0.42f);
            Float(f.Top(0.75f), "+" + (int)e.A, Say.Gold);
            f.Carry = (int)e.D;
            if (e.A >= 40f) yield return reel.Do(0.55f);
        }

        IEnumerable<Wait> Drops(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f != null) f.Carry = (int)e.A;
            if (e.More == null || e.More.Length == 0) yield break;
            Sound(Snd.Coin, 0.9f);
            var m = e.More;
            var from = f != null ? new Vector3(f.At.x, Mathf.Max(0.6f, f.At.y + 0.6f), f.At.z) : (Vector3?)null;
            for (int i = 0; i + 5 < m.Length; i += 6) Put((int)m[i], (Sort)(int)m[i + 1], new Spot(m[i + 4], m[i + 5]), from);
            yield return reel.Do(0.3f);
        }

        IEnumerable<Wait> Opens(Sim.Event e)
        {
            if (!chests.TryGetValue(e.To, out var c)) yield break;
            Sound(Snd.Creak, 1f);
            c.Mesh = SplitLook.Shape("chestopen");
            Fly.Puff(34, c.At.localPosition + Vector3.up * 0.6f, new Sparks.Look(goldA, goldB) { Speed = 3f, Up = 1.6f, Long = 0.9f });
            yield return reel.Do(0.2f);
        }

        IEnumerable<Wait> Bites(Sim.Event e)
        {
            if (chests.TryGetValue(e.To, out var c)) { chests.Remove(e.To); c.Away(); }
            var u = new Unit { Id = e.Id, Kind = Kind.Mimic, Side = 2, At = new Spot(e.A, e.B), Hp = Breed.Of(Kind.Mimic).Hp, R = Breed.Of(Kind.Mimic).R };
            var f = new Figure(stage, u);
            figures[e.Id] = f;
            Place(f);
            Sound(Snd.Roar, 1.7f);
            shake = 1f;
            Float(f.Top(), "Not a chest!", Say.Note, 1.4f);
            yield return reel.Do(0.45f, t => { float k = Mathf.Sin(t * Mathf.PI), s = 1.3f * (1f + 0.35f * k); f.Size = new Vector3(1.3f + (s - 1.3f) * 0.5f, s, 1.3f + (s - 1.3f) * 0.5f); f.Off.y = k * 0.7f; });
        }

        IEnumerable<Wait> Booms(Sim.Event e)
        {
            if (barrels.TryGetValue(e.Id, out var b)) { barrels.Remove(e.Id); b.Away(); }
            return Burst(Floor(e.A, e.B), e.C);
        }

        IEnumerable<Wait> Blasts(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            var to = Floor(e.B, e.C);
            { var w = Face(f, to); if (w != null) yield return w; }
            if ((Act)(int)e.A != Act.Breath)
            {
                Sound(Snd.Fire, 0.8f);
                foreach (var w in Shot(f.At + Vector3.up * 1.6f, to + Vector3.up * 0.4f, 17f, 0.16f, null, new Sparks.Look(ember) { Fire = true, Solid = 0.7f, Speed = 0.6f, Heavy = -1f, Long = 0.5f, Size = 0.8f })) yield return w;
                foreach (var w in Burst(to, e.D)) yield return w;
                yield break;
            }
            Sound(Snd.Roar, 0.8f);
            reel.Do(1f, t => f.Pitch = 7f * Mathf.Sin(t * Mathf.PI));
            var d = to - f.At;
            float a = Mathf.Atan2(d.z, d.x);
            var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float owed = 0f, was = 0f;
            yield return reel.Do(0.95f, t =>
            {
                owed += (t - was) * 513f; was = t; // nine in a sixtieth of a second
                for (; owed >= 1f; owed -= 1f)
                {
                    float b = a + (Random.value - 0.5f) * 1.05f, v = 11f + Random.value * 4f;
                    Fly.Puff(1, f.At + way * 1.9f + Vector3.up * (2.3f - t * 0.3f), new Sparks.Look(ember) { Speed = 0.8f, Way = new Vector3(Mathf.Cos(b) * v, 0f, Mathf.Sin(b) * v), Heavy = 4.6f, Long = 0.8f, Size = 1.05f, Wide = 0.3f, Solid = 0.8f, Fire = true });
                }
                Flash(f.At + way * (2f + t * 4f) + Vector3.up * 1.5f, 13f, Hex(0xff6a18), 70f);
                shake = Mathf.Max(shake, 0.8f);
            });
        }

        IEnumerable<Wait> Ties(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Float(f.Top(), "Stuck", Say.Note);
            yield return reel.Do(0.2f, t => f.Tied = Mathf.Max(0.01f, t));
        }

        IEnumerable<Wait> Creaks(Sim.Event e)
        {
            Figure d = null;
            foreach (var f in figures.Values) if (f.Kind == Kind.Dragon) d = f;
            if (d == null) yield break;
            Rolled = e; RolledAt = d.At + Vector3.up * 2f;
            if (e.C < 0.5f) { Float(d.Top(0f), (int)e.A % 3 == 0 ? "Zzz" : (int)e.A % 3 == 1 ? "Zzzz…" : "Hm? …zzz", Say.Note); yield return reel.Do(0.55f); }
            else yield return reel.Do(0.7f);
            if (Rolled == e) Rolled = null;
        }

        IEnumerable<Wait> Wakes(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Sound(Snd.Roar, 0.55f);
            f.Wake();
            Float(f.Top(0.4f), "WHO TOUCHED IT", Say.Roar, 1.7f);
            shake = 3f;
            Fly.Puff(90, f.At, new Sparks.Look(goldA, Hex(0x8a6a50)) { Speed = 7f, Long = 1.1f, Solid = 0.5f, Size = 0.2f, Wide = 2f });
            yield return reel.Do(0.9f, t =>
            {
                float k = 1f + 0.18f * Mathf.Sin(Mathf.Min(1f, t * 1.4f) * Mathf.PI), o = Out(t);
                f.Size = new Vector3(Mathf.Lerp(0.6f, 1f, o), Mathf.Lerp(0.3f, 1f, o), Mathf.Lerp(0.6f, 1f, o)) * k;
                shake = Mathf.Max(shake, 1.6f * (1f - t));
            });
            f.Size = Vector3.one;
        }

        IEnumerable<Wait> Cries_(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Float(f.Top(), Cries.Of((int)e.A), Say.Note);
            Sound(Snd.Tok, 1f);
            yield return reel.Do(0.25f);
        }

        IEnumerable<Wait> Steals(Sim.Event e)
        {
            Figure a = Find(e.To), b = Find(e.Id);
            if (a == null || b == null) yield break;
            Sound(Snd.Coin, 1.1f);
            Float(a.Top(), "−" + (int)e.A, Say.Gold); Float(b.Top(), "+" + (int)e.A, Say.Gold);
            a.Carry = (int)e.C; b.Carry = (int)e.B;
            Coins(a.At + Vector3.up * 0.9f, b, 8, 0.45f);
            yield return reel.Do(0.45f);
        }

        static Form Ferret()
        {
            var c = new Clay { Paint = Clay.Tinted(0xc48d54, 0.2f) };
            void Part(float y, float z, float w, float h, float l) { c.Place = Matrix4x4.TRS(new Vector3(0f, y, z), Quaternion.identity, new Vector3(w, h, l)); c.Ball(12, 8); }
            Part(0.16f, 0f, 0.13f, 0.13f, 0.32f); Part(0.24f, 0.3f, 0.1f, 0.09f, 0.13f); Part(0.14f, -0.4f, 0.05f, 0.05f, 0.22f);
            c.Paint = Clay.Tinted(0x0c0b0d, 0.6f); Part(0.24f, 0.43f, 0.025f, 0.02f, 0.02f);
            return c.Form;
        }

        IEnumerable<Wait> Fetches(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            loot.TryGetValue(e.To, out var l);
            Vector3 a = f.At, b = Floor(e.A, e.B);
            float far = (b - a).magnitude;
            var body = new Piece(stage, SplitLook.Kept("ferret", Ferret)).Put(a, Quaternion.identity);
            Sound(Snd.Squeak, 1f);
            Wait Run(Vector3 p, Vector3 q, bool with) => reel.Do(0.1f + far / 15f, t =>
            {
                var way = q - p; way.y = 0f;
                body.Put(Vector3.Lerp(p, q, t) + Vector3.up * (Mathf.Abs(Mathf.Sin(t * far * 2.4f)) * 0.22f), way.sqrMagnitude > 0.001f ? Quaternion.LookRotation(way) : Quaternion.identity);
                if (with && l != null) l.At = body.At.localPosition + Vector3.up * 0.35f;
            });
            yield return Run(a, b, false);
            yield return Run(b, a, true);
            body.Away();
        }

        IEnumerable<Wait> Swings(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            float y = f.Yaw;
            var ring = new Ring(stage, Hex(0xffe9b0), e.A, 3f, 0.12f);
            Sound(Snd.Whiff, 0.8f);
            yield return reel.Do(0.42f, t => { f.Yaw = y + Ease(t) * 360f; ring.Alpha = 1f - t; ring.Set(f.At + Vector3.up * 0.6f, -1f, null, Ease(t) * 400f); });
            f.Yaw = y;
            ring.Away();
        }

        IEnumerable<Wait> Leaps(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f == null) yield break;
            Vector3 a = Floor(e.A, e.B), b = Floor(e.C, e.D);
            if (e.E > 0.5f)
            {
                Sound(Snd.Blink, 1f);
                var mist = new Sparks.Look(Hex(0xb08cff), Hex(0x7ab8ff)) { Speed = 2.6f, Heavy = -1f, Long = 0.8f, Size = 0.3f, Wide = 0.7f };
                Fly.Puff(50, a + Vector3.up, mist);
                yield return reel.Do(0.14f, t => f.Size = Vector3.one * Mathf.Max(0.01f, 1f - t));
                f.X = e.C; f.Y = e.D;
                Place(f);
                Fly.Puff(50, b + Vector3.up, mist);
                yield return reel.Do(0.16f, t => f.Size = Vector3.one * Mathf.Max(0.01f, t));
            }
            else
            {
                var w = Face(f, b);
                if (w != null) yield return w;
                float l = (b - a).magnitude;
                Sound(Snd.Whiff, 0.9f);
                yield return reel.Do(0.28f + l * 0.05f, t => { f.At = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * (1f + l * 0.22f)); f.Pitch = Mathf.Lerp(-14f, 14f, t); });
                f.Pitch = 0f;
                f.X = e.C; f.Y = e.D;
                Place(f);
                Sound(Snd.Stomp, 1f);
                Fly.Puff(10, b, new Sparks.Look(dust) { Speed = 1.8f, Heavy = 2f, Long = 0.5f, Size = 0.2f, Solid = 0.6f });
            }
            if (turn == f) Follow();
        }

        IEnumerable<Wait> Catches(Sim.Event e)
        {
            var f = Find(e.Id);
            if (f != null) Float(f.Top(), "Not so fast", Say.Note);
            yield return reel.Do(0.18f);
        }

        IEnumerable<Wait> Leaves(Sim.Event e)
        {
            Marks.Active.Shown = false;
            turn = null; TurnOf = 0;
            Order.Clear();
            Left = e; Card = 2; CardLeft = 1.6f;
            foreach (var f in figures.Values) f.Carry = 0;
            Bank[0] = (int)e.D; Bank[1] = (int)e.E;
            for (int s = 0; s < 2; s++) board.Bank(s, Bank[s], false);
            if (e.B + e.C > 0f) Sound(Snd.Pour, 1f);
            Zoom = 1.06f; Middle = Vector2.zero;
            yield return reel.Do(1.7f);
        }
    }
}
