using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What's in the arcade cabinet: a taste of Vector Sector. One wave, played as the DPS Soldier with the Burst SMG, with that game's
    /// own numbers. Until somebody steps up it plays by itself.
    ///
    /// The machine of whoever plays works it all out. The others hear thirty times a second where everything is (Write, Read), and
    /// keep it moving in between, so whoever stands beside the cabinet sees the same. VectorPicture draws it.
    /// All places are in the game's own pixels, with y up and the middle of the arena at 0. Angles go against the clock from the right.
    /// </summary>
    public sealed class VectorSector
    {
        public enum Stage : byte { Attract, Coin, Ready, Wave, Cleared, Over }
        public enum Foe : byte { Swarmer, Grunt, Brute }
        public enum Mark : byte { Spark, Case, Ring, Shard, Flash }

        /// <summary>What the player does. Aim: which way, or nothing to have it aimed at whatever is nearest. Start: a press.</summary>
        public struct Keys { public Vector2 Move, Aim; public bool Fire, Dump, Start; }

        public sealed class Enemy
        {
            public int Id;
            public Foe Kind;
            public Vector2 At, Speed;
            public float Health, Face, Clock, Age, Hit, Rest;
            /// <summary>The later they come, the more of a hurry they're in.</summary>
            public float Haste = 1f;
            /// <summary>How far a Grunt has got with lining up its shots, 0 to 1.</summary>
            public float Aims => Kind == Foe.Grunt ? Mathf.Clamp01((Clock - (ShotEvery - WindUp)) / WindUp) : 0f;
            public bool Ready => Age >= Arrival;
            public float Size => Sizes[(int)Kind];
            public float Full => Healths[(int)Kind];
        }

        public struct Bullet { public Vector2 At, Speed; public float Life, Damage; }

        /// <summary>Something that's only there to be looked at.</summary>
        public struct Bit { public Mark Kind; public Vector2 At, Speed; public float Life, Full, Size, Turn; public Vector4 Tint; }

        public const float Wide = 1200f, Tall = 720f, ViewWide = 760f, ViewTall = 427.5f;

        // The Soldier, and the Burst SMG.
        public const float FullHealth = 110f, Pace = 240f, Body = 12f, HitBody = 6f, ShotEveryGun = 0.055f, Damage = 5f, BulletSpeed = 760f, BulletLife = 0.8f, BulletSize = 3.5f;
        public const float SpinUp = 2f, SpinDown = 0.6f, LooseSpray = 0.16f, TightSpray = 0.04f, SpinMore = 0.6f, Muzzle = 26f;
        public const float DumpFor = 1f, HotFor = 1.5f, DumpEvery = 8f, StackFor = 4f, StackMore = 0.03f;
        public const int MostStacks = 5, KillsPerStack = 3;

        // The others. Alone against them, they have 85% of their health.
        static readonly float[] Healths = { 14f * 0.85f, 60f * 0.85f, 200f * 0.85f }, Sizes = { 9f, 14f, 19f }, Paces = { 115f, 85f, 62f }, Hurts = { 6f, 6f, 24f };
        static readonly int[] Worth = { 10, 50, 200 };
        public const float Arrival = 0.7f, ShotEvery = 1.8f, WindUp = 0.55f, ShotSpeed = 175f, ShotDamage = 9f, ShotLife = 3.2f, ShotSize = 5f, Fan = 0.22f, Keeps = 230f;
        const float ShotFrom = 430f;

        /// <summary>What's in the way: the middle of each wall, and half its size.</summary>
        public static readonly Vector4[] Walls =
        {
            new Vector4(-265f, 120f, 78f, 12f), new Vector4(265f, -120f, 78f, 12f), new Vector4(-265f, -130f, 12f, 66f), new Vector4(265f, 130f, 12f, 66f),
            new Vector4(0f, 212f, 92f, 12f), new Vector4(0f, -212f, 92f, 12f),
        };

        struct Group { public float At; public int Packs, Grunts, Brutes; }
        static readonly Group[] Wave =
        {
            new Group { At = 0.4f, Packs = 2 }, new Group { At = 4f, Packs = 1, Grunts = 2 }, new Group { At = 7.5f, Packs = 3 }, new Group { At = 12f, Packs = 2, Grunts = 2 },
            new Group { At = 17f, Packs = 4 }, new Group { At = 22f, Packs = 1, Grunts = 4 }, new Group { At = 27f, Packs = 2, Brutes = 1 }, new Group { At = 33f, Packs = 3, Grunts = 3 },
            new Group { At = 39f, Packs = 5 }, new Group { At = 45f, Packs = 3, Grunts = 2, Brutes = 2 },
        };
        const int Pack = 4;
        /// <summary>How many there are in all.</summary>
        public static readonly int Total = CountAll();
        static int CountAll() { int n = 0; foreach (var g in Wave) n += g.Packs * Pack + g.Grunts + g.Brutes; return n; }

        public Stage Now { get; private set; }
        /// <summary>Seconds in that stage.</summary>
        public float Clock { get; private set; }
        /// <summary>Seconds since it was switched on: what blinks goes by this.</summary>
        public float Age { get; private set; }

        public Vector2 At, Speed;
        public float Aim, Health = FullHealth, Spin, DumpLeft, HotLeft, DumpWait, StackLeft;
        public int Stacks, Score, Hi = FirstHi, Down;
        public bool Firing;
        /// <summary>Seconds since they last shot, and since they were last hurt.</summary>
        public float SinceShot = 9f, SinceHurt = 9f;
        /// <summary>The middle of the picture, and how hard it shakes.</summary>
        public Vector2 Eye;
        public float Shake;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Bullet> Shots = new List<Bullet>(), Theirs = new List<Bullet>();
        public readonly List<Bit> Bits = new List<Bit>();
        /// <summary>How often something has happened, for whoever makes the noises.</summary>
        public int Fired, Killed, Hurt, Popped;
        /// <summary>What the last game was worth when it was won, for what's left of their health.</summary>
        public int Bonus;

        public bool Alive => Health > 0f;
        public int Left => Mathf.Max(0, Total - Down);
        /// <summary>Somebody plays, or has only just stopped.</summary>
        public bool Busy => Now != Stage.Attract;
        /// <summary>It waits for a press.</summary>
        public bool Waits => Now == Stage.Attract || Now >= Stage.Cleared && Clock > AskAfter;
        public bool Fighting => Now == Stage.Wave || Now == Stage.Attract;

        public const int FirstHi = 4730; // what the cabinet says in Pixel Clicker's intro
        public const float CoinFor = 0.8f, ReadyFor = 1.7f, AskAfter = 1.4f, StaysFor = 14f, LeftFor = 2f;
        const int MostEnemies = 60, MostTheirs = 60, MostShots = 60, MostBits = 260;

        System.Random dice = new System.Random(1996);
        readonly System.Random looks = new System.Random(7); // for what nobody's life depends on
        float gun, waveClock, alone, slow;
        int group, ids;
        bool told; // we only hear about it

        public VectorSector() { NewWave(); Now = Stage.Attract; }

        float Roll(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        float Some(float a, float b) => a + (b - a) * (float)looks.NextDouble();
        public static Vector2 Way(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x);
        static float Turned(float from, float to, float most)
        {
            float d = Mathf.Repeat(to - from + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            return Mathf.Repeat(from + Mathf.Clamp(d, -most, most) + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
        }

        // ------------------------------------------------------------------ a game from the coin to the score

        void Set(Stage next) { Now = next; Clock = 0f; }

        void NewWave()
        {
            Enemies.Clear(); Shots.Clear(); Theirs.Clear();
            At = Speed = Eye = Vector2.zero;
            Aim = 0f; Health = FullHealth; Spin = DumpLeft = HotLeft = DumpWait = StackLeft = Shake = slow = 0f;
            Stacks = Down = group = Bonus = 0;
            waveClock = gun = 0f;
            SinceShot = SinceHurt = 9f;
            Firing = false;
        }

        /// <summary>As if it had just been switched on, with this score to beat.</summary>
        public void Reset(int hi)
        {
            told = false; alone = 0f; Score = 0; Hi = hi;
            NewWave(); Bits.Clear(); Set(Stage.Attract);
        }

        /// <summary>For the tests, and so that no two games are the same.</summary>
        public void Seed(int seed) => dice = new System.Random(seed);

        /// <summary>One frame on the machine that runs it. manned: somebody stands at it.</summary>
        public void Step(float dt, Keys keys, bool manned)
        {
            if (told) { told = false; NewWave(); Set(Stage.Attract); }
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            Age += dt;
            alone = manned ? 0f : alone + dt;
            if (Busy && alone > LeftFor) { NewWave(); Set(Stage.Attract); }
            if (manned && keys.Start && Waits) { Seed(Environment.TickCount); Score = 0; NewWave(); Bits.Clear(); Set(Now == Stage.Attract ? Stage.Coin : Stage.Ready); }
            while (dt > 0f)
            {
                float d = Mathf.Min(dt, 1f / 60f);
                dt -= d;
                Clock += d;
                switch (Now)
                {
                    case Stage.Attract:
                        Tick(d, Demo());
                        if (!Alive && SinceHurt > 2.5f || Left == 0 && Clock > 3f && Enemies.Count == 0 && SinceShot > 2.5f) { NewWave(); Clock = 0f; }
                        break;
                    case Stage.Coin: Tick(d, default); if (Clock > CoinFor) Set(Stage.Ready); break;
                    case Stage.Ready: Tick(d, new Keys { Aim = keys.Aim }); if (Clock > ReadyFor) Set(Stage.Wave); break;
                    case Stage.Wave:
                        Tick(d, manned ? keys : default);
                        if (!Alive) Set(Stage.Over);
                        else if (Left == 0) { Bonus = Mathf.CeilToInt(Health) * 20; Score += Bonus; Set(Stage.Cleared); }
                        if (Now != Stage.Wave) Hi = Mathf.Max(Hi, Score);
                        break;
                    default:
                        Tick(d, new Keys { Move = Now == Stage.Cleared ? keys.Move : Vector2.zero, Aim = keys.Aim });
                        if (Clock > StaysFor) { NewWave(); Set(Stage.Attract); }
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ one moment

        void Tick(float dt, Keys keys)
        {
            // The last one falls slowly.
            slow = Mathf.Max(0f, slow - dt);
            if (slow > 0f) dt *= 0.3f;
            if (!told && Fighting) Send(dt);
            Player(dt, keys);
            foreach (var e in Enemies) Foes(e, dt);
            Crowd();
            Fly(dt);
            if (!told) for (int i = Enemies.Count - 1; i >= 0; i--) if (Enemies[i].Health <= 0f) Fell(i);
            Drift(dt);
        }

        void Player(float dt, Keys keys)
        {
            SinceShot += dt; SinceHurt += dt;
            DumpLeft -= dt; HotLeft -= dt; DumpWait = Mathf.Max(0f, DumpWait - dt); StackLeft -= dt;
            if (StackLeft <= 0f) Stacks = 0;
            if (!Alive) { Firing = false; Speed = Vector2.zero; Watch(dt); return; }

            if (told) { At += Speed * dt; }
            else
            {
                Vector2 move = keys.Move.sqrMagnitude > 1f ? keys.Move.normalized : keys.Move;
                Speed = Vector2.Lerp(Speed, move * (Pace * (1f + StackMore * Stacks)), 1f - Mathf.Exp(-dt * 18f));
                At += Speed * dt;
                Vector2 to = keys.Aim;
                if (to.sqrMagnitude < 1e-4f && Nearest(At, 560f) is Enemy e) to = Lead(e) - At;
                if (to.sqrMagnitude > 1e-4f) Aim = keys.Aim.sqrMagnitude > 1e-4f ? Angle(to) : Turned(Aim, Angle(to), dt * 14f);
                else if (move.sqrMagnitude > 0.01f) Aim = Turned(Aim, Angle(move), dt * 10f);
                if (keys.Dump && DumpWait <= 0f && HotLeft <= 0f) { DumpWait = DumpEvery; DumpLeft = DumpFor; HotLeft = DumpFor + HotFor; Spin = 1f; Shake = Mathf.Max(Shake, 3f); }
                Firing = DumpLeft > 0f || keys.Fire && HotLeft <= 0f;
            }
            At = Inside(At, Body);
            Spin = Mathf.Clamp01(Spin + (Firing ? dt / SpinUp : -dt / SpinDown));
            if (DumpLeft > 0f) Spin = 1f;
            gun -= dt;
            if (!Firing) gun = Mathf.Max(gun, 0f);
            while (Firing && gun <= 0f) { Shoot(); gun += ShotEveryGun / ((1f + StackMore * Stacks) * (DumpLeft > 0f ? 2f : 1f)); }
            Watch(dt);
        }

        void Shoot()
        {
            float spray = Mathf.Lerp(LooseSpray, TightSpray, Spin), a = Aim + Roll(-spray, spray);
            Vector2 way = Way(a), from = At + Way(Aim) * Muzzle;
            if (Shots.Count < MostShots) Shots.Add(new Bullet { At = Wall(At, from, 0f, out _) ? At : from, Speed = way * BulletSpeed, Life = BulletLife, Damage = Damage * (1f + SpinMore * Spin) });
            SinceShot = 0f;
            Fired++;
            Add(Mark.Flash, from, Vector2.zero, 0.05f, 9f, a, Orange);
            Vector2 side = new Vector2(way.y, -way.x);
            if ((Fired & 1) == 0) Add(Mark.Case, At + Way(Aim) * 14f, side * Some(60f, 120f) - way * Some(0f, 40f), Some(0.5f, 0.9f), 3.2f, Some(0f, 6f), Brass);
        }

        void Watch(float dt)
        {
            Vector2 to = At + (Alive ? Way(Aim) * 46f : Vector2.zero);
            float x = Wide / 2f + 26f - ViewWide / 2f, y = Tall / 2f + 26f - ViewTall / 2f;
            to = new Vector2(Mathf.Clamp(to.x, -x, x), Mathf.Clamp(to.y, -y, y));
            Eye = Vector2.Lerp(Eye, to, 1f - Mathf.Exp(-dt * 5f));
            Shake = Mathf.MoveTowards(Shake, 0f, dt * (6f + Shake * 5f));
        }

        // ------------------------------------------------------------------ the others

        /// <summary>The next ones come when it's time, or as soon as there's nobody left.</summary>
        void Send(float dt)
        {
            waveClock += dt;
            if (group >= Wave.Length || !Alive) return;
            if (Enemies.Count == 0 && group > 0) waveClock = Mathf.Max(waveClock, Wave[group].At - 0.4f);
            if (waveClock < Wave[group].At) return;
            var g = Wave[group++];
            for (int i = 0; i < g.Packs; i++)
            {
                Vector2 mid = Edge();
                for (int k = 0; k < Pack; k++) Come(Foe.Swarmer, mid + Way(k * Mathf.PI / 2f + 0.4f) * 21f);
            }
            for (int i = 0; i < g.Grunts; i++) Come(Foe.Grunt, Edge());
            for (int i = 0; i < g.Brutes; i++) Come(Foe.Brute, Edge());
        }

        /// <summary>Somewhere along the arena's edge, but not right next to the player.</summary>
        Vector2 Edge()
        {
            Vector2 p = Vector2.zero;
            for (int i = 0; i < 12; i++)
            {
                float x = Wide / 2f - 46f, y = Tall / 2f - 46f, along = Roll(-1f, 1f);
                p = dice.Next(5) < 2 ? new Vector2(dice.Next(2) == 0 ? -x : x, along * y) : new Vector2(along * x, dice.Next(2) == 0 ? -y : y);
                float far = (p - At).magnitude;
                if (far > 300f && far < 620f) break;
            }
            return p;
        }

        void Come(Foe kind, Vector2 at)
        {
            var e = new Enemy { Id = ids = (ids + 1) % 256, Kind = kind, At = Inside(at, Sizes[(int)kind]), Health = Healths[(int)kind], Clock = Roll(0f, 0.6f), Haste = 1f + 0.5f * Mathf.Clamp01(waveClock / 45f) };
            e.Face = Angle(At - e.At);
            Enemies.Add(e);
        }

        void Foes(Enemy e, float dt)
        {
            e.Age += dt; e.Hit = Mathf.Max(0f, e.Hit - dt); e.Rest = Mathf.Max(0f, e.Rest - dt);
            if (!e.Ready) return;
            Vector2 to = At - e.At;
            float far = Mathf.Max(1f, to.magnitude), pace = Paces[(int)e.Kind] * e.Haste;
            Vector2 want;
            if (!Alive) { want = Way(e.Id * 2.4f + Age * 0.3f) * pace * 0.35f; e.Clock = 0f; }
            else if (e.Kind == Foe.Grunt)
            {
                // Keeps its distance, lines up, and lets three go.
                bool sees = far < ShotFrom && !Wall(e.At, At, 2f, out _);
                if (sees || e.Aims > 0f) e.Clock += dt; else e.Clock = Mathf.Min(e.Clock, ShotEvery - WindUp - 0.05f);
                Vector2 way = to / far;
                want = !sees ? Round(e.At, At, e.Size) * pace : (way * Mathf.Clamp((far - Keeps) / 60f, -1f, 1f) + new Vector2(-way.y, way.x) * ((e.Id & 1) == 0 ? 0.45f : -0.45f)) * pace;
                if (e.Aims > 0f) want = Vector2.zero;
                if (e.Aims < 0.7f) e.Face = Turned(e.Face, Angle(to), dt * 6f); // after that it has made up its mind
                if (e.Clock >= ShotEvery)
                {
                    e.Clock = 0f;
                    for (int k = -1; k <= 1 && Theirs.Count < MostTheirs; k++) Theirs.Add(new Bullet { At = e.At + Way(e.Face + k * Fan) * (e.Size + 4f), Speed = Way(e.Face + k * Fan) * ShotSpeed, Life = ShotLife, Damage = ShotDamage });
                    Popped++;
                }
            }
            else
            {
                Vector2 way = Round(e.At, At, e.Size);
                float weave = e.Kind == Foe.Swarmer ? 0.5f * Mathf.Sin(Age * 3.1f + e.Id * 1.7f) * Mathf.Clamp01(far / 160f) : 0f;
                want = (way + new Vector2(-way.y, way.x) * weave) * pace;
                e.Face = Turned(e.Face, Angle(want), dt * (e.Kind == Foe.Brute ? 3f : 8f));
            }
            e.Speed = Vector2.Lerp(e.Speed, want, 1f - Mathf.Exp(-dt * (e.Kind == Foe.Brute ? 5f : 7f)));
            e.At = Inside(e.At + e.Speed * dt, e.Size);
            if (told || !Alive || e.Rest > 0f || !Fighting || (At - e.At).magnitude > e.Size + HitBody + 3f) return;
            e.Rest = 0.6f;
            e.Speed = to / -far * 190f;
            Hit(Hurts[(int)e.Kind], e.Kind == Foe.Brute ? 7f : 3.5f);
        }

        void Crowd()
        {
            for (int i = 0; i < Enemies.Count; i++)
                for (int k = i + 1; k < Enemies.Count; k++)
                {
                    Enemy a = Enemies[i], b = Enemies[k];
                    Vector2 off = b.At - a.At;
                    float need = (a.Size + b.Size) * 1.05f, far = off.magnitude;
                    if (far >= need) continue;
                    Vector2 way = far > 0.01f ? off / far : Way(i * 2.4f);
                    float mine = b.Size / (a.Size + b.Size);
                    a.At = Inside(a.At - way * ((need - far) * mine * 0.5f), a.Size);
                    b.At = Inside(b.At + way * ((need - far) * (1f - mine) * 0.5f), b.Size);
                }
        }

        void Hit(float damage, float shake)
        {
            Health = Mathf.Max(0f, Health - damage);
            SinceHurt = 0f; Shake = Mathf.Max(Shake, shake);
            Hurt++;
            for (int i = 0; i < 8; i++) Add(Mark.Spark, At, Way(Some(0f, 6.3f)) * Some(60f, 220f), Some(0.2f, 0.4f), 3f, 0f, Red);
            if (!Alive) Burst(At, Orange, 26f, 34);
        }

        void Fell(int i)
        {
            var e = Enemies[i];
            Enemies.RemoveAt(i);
            Killed++;
            Gone(e);
            Down++;
            if (Now == Stage.Wave) Score += Worth[(int)e.Kind] * (10 + 2 * Stacks) / 10;
            StackLeft = StackFor;
            if (Down % KillsPerStack == 0) Stacks = Mathf.Min(MostStacks, Stacks + 1);
            if (Left == 0) { slow = 0.5f; Theirs.Clear(); }
        }

        void Gone(Enemy e)
        {
            Burst(e.At, Colours[(int)e.Kind], e.Size, e.Kind == Foe.Swarmer ? 7 : e.Kind == Foe.Grunt ? 14 : 30);
            Shake = Mathf.Max(Shake, e.Kind == Foe.Swarmer ? 0.8f : e.Kind == Foe.Grunt ? 2f : 6f);
        }

        // ------------------------------------------------------------------ what flies

        void Fly(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var b = Shots[i];
                Vector2 to = b.At + b.Speed * dt;
                bool end = (b.Life -= dt) <= 0f;
                Vector2 way = b.Speed / BulletSpeed;
                if (!end && (Wall(b.At, to, 0f, out float share) || Mathf.Abs(to.x) > Wide / 2f || Mathf.Abs(to.y) > Tall / 2f))
                {
                    Splash(Vector2.Lerp(b.At, to, share), way, Cyan, 2);
                    end = true;
                }
                if (!end)
                {
                    Enemy hit = null;
                    float first = 2f;
                    foreach (var e in Enemies)
                    {
                        if (!e.Ready || e.Health <= 0f) continue;
                        float t = Mathf.Clamp01(Vector2.Dot(e.At - b.At, to - b.At) / Mathf.Max(1e-4f, (to - b.At).sqrMagnitude));
                        if ((b.At + (to - b.At) * t - e.At).magnitude < e.Size + BulletSize && t < first) { first = t; hit = e; }
                    }
                    if (hit != null)
                    {
                        hit.Hit = 0.09f;
                        if (!told) { hit.Health -= b.Damage; hit.Speed += way * (hit.Kind == Foe.Swarmer ? 34f : hit.Kind == Foe.Grunt ? 16f : 6f); }
                        Splash(hit.At - way * hit.Size, way, Orange, 3);
                        end = true;
                    }
                }
                b.At = to;
                if (end) Shots.RemoveAt(i); else Shots[i] = b;
            }
            for (int i = Theirs.Count - 1; i >= 0; i--)
            {
                var b = Theirs[i];
                Vector2 to = b.At + b.Speed * dt;
                bool end = (b.Life -= dt) <= 0f;
                if (!end && (Wall(b.At, to, 0f, out _) || Mathf.Abs(to.x) > Wide / 2f || Mathf.Abs(to.y) > Tall / 2f)) { Splash(b.At, b.Speed / ShotSpeed, Red, 2); end = true; }
                else if (!end && Alive && (to - At).magnitude < ShotSize + HitBody + 1f)
                {
                    end = true;
                    if (!told && Fighting) Hit(b.Damage, 3.5f);
                }
                b.At = to;
                if (end) Theirs.RemoveAt(i); else Theirs[i] = b;
            }
        }

        // ------------------------------------------------------------------ to look at

        public static readonly Vector4 Orange = new Vector4(1f, 0.55f, 0.25f, 1f), Red = new Vector4(1f, 0.35f, 0.35f, 1f), Cyan = new Vector4(0.32f, 0.88f, 1f, 1f), Brass = new Vector4(1f, 0.78f, 0.30f, 1f);
        /// <summary>The others' colours.</summary>
        public static readonly Vector4[] Colours = { new Vector4(1f, 0.30f, 0.45f, 1f), Red, new Vector4(0.86f, 0.30f, 0.62f, 1f) };

        void Add(Mark kind, Vector2 at, Vector2 speed, float life, float size, float turn, Vector4 tint)
        {
            if (Bits.Count >= MostBits) Bits.RemoveAt(0);
            Bits.Add(new Bit { Kind = kind, At = at, Speed = speed, Life = life, Full = life, Size = size, Turn = turn, Tint = tint });
        }

        void Splash(Vector2 at, Vector2 way, Vector4 tint, int n)
        {
            for (int i = 0; i < n; i++) Add(Mark.Spark, at, Way(Angle(way) + Mathf.PI + Some(-0.9f, 0.9f)) * Some(70f, 240f), Some(0.12f, 0.28f), 2.2f, 0f, tint);
        }

        void Burst(Vector2 at, Vector4 tint, float size, int n)
        {
            Add(Mark.Ring, at, Vector2.zero, 0.35f, size * 3.2f, 0f, tint);
            for (int i = 0; i < n; i++) Add(i % 3 == 0 ? Mark.Shard : Mark.Spark, at, Way(Some(0f, 6.3f)) * Some(50f, 130f + size * 9f), Some(0.25f, 0.6f), i % 3 == 0 ? 4f + size * 0.2f : 3f, Some(0f, 6.3f), tint);
        }

        void Drift(float dt)
        {
            for (int i = Bits.Count - 1; i >= 0; i--)
            {
                var b = Bits[i];
                if ((b.Life -= dt) <= 0f) { Bits.RemoveAt(i); continue; }
                b.At += b.Speed * dt;
                b.Speed *= Mathf.Exp(-dt * (b.Kind == Mark.Case ? 4f : 3f));
                if (b.Kind == Mark.Case || b.Kind == Mark.Shard) b.Turn += dt * 9f;
                Bits[i] = b;
            }
        }

        // ------------------------------------------------------------------ what's in the way

        /// <summary>The nearest place for something this large that's in the arena and not in a wall.</summary>
        public static Vector2 Inside(Vector2 p, float r)
        {
            foreach (var w in Walls)
            {
                float x = w.z + r - Mathf.Abs(p.x - w.x), y = w.w + r - Mathf.Abs(p.y - w.y);
                if (x <= 0f || y <= 0f) continue;
                if (x < y) p.x = w.x + (p.x < w.x ? -1f : 1f) * (w.z + r); else p.y = w.y + (p.y < w.y ? -1f : 1f) * (w.w + r);
            }
            float a = Wide / 2f - r, b = Tall / 2f - r;
            return new Vector2(Mathf.Clamp(p.x, -a, a), Mathf.Clamp(p.y, -b, b));
        }

        /// <summary>Whether a wall is between the two, for something this large, and how far along the way.</summary>
        public static bool Wall(Vector2 a, Vector2 b, float r, out float share)
        {
            share = 1f;
            bool any = false;
            foreach (var w in Walls) if (Cuts(w, a, b, r, out float s)) { any = true; share = Mathf.Min(share, s); }
            return any;
        }

        static bool Cuts(Vector4 w, Vector2 a, Vector2 b, float r, out float from)
        {
            from = 0f;
            float to = 1f;
            return Clip(a.x - w.x, b.x - a.x, w.z + r, ref from, ref to) && Clip(a.y - w.y, b.y - a.y, w.w + r, ref from, ref to);
        }

        static bool Clip(float at, float way, float half, ref float from, ref float to)
        {
            if (Mathf.Abs(way) < 1e-6f) return Mathf.Abs(at) < half;
            float a = (-half - at) / way, b = (half - at) / way;
            if (a > b) (a, b) = (b, a);
            from = Mathf.Max(from, a); to = Mathf.Min(to, b);
            return from < to;
        }

        /// <summary>Which way to go: straight there, or round the end of whatever is in between.</summary>
        static Vector2 Round(Vector2 from, Vector2 to, float r)
        {
            float least = 1e9f;
            Vector2 by = to;
            foreach (var w in Walls)
            {
                if (!Cuts(w, from, to, r * 0.9f, out float s) || s > least) continue;
                least = s;
                float best = 1e9f;
                for (int k = 0; k < 4; k++)
                {
                    var c = new Vector2(w.x + ((k & 1) == 0 ? -1f : 1f) * (w.z + r + 5f), w.y + ((k & 2) == 0 ? -1f : 1f) * (w.w + r + 5f));
                    if ((c - from).magnitude < 6f || Cuts(w, from, c, r * 0.9f, out _)) continue;
                    float d = (c - from).magnitude + (to - c).magnitude;
                    if (d < best) { best = d; by = c; }
                }
            }
            Vector2 way = by - from;
            return way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.zero;
        }

        // ------------------------------------------------------------------ playing by itself

        Enemy Nearest(Vector2 p, float within)
        {
            Enemy best = null;
            foreach (var e in Enemies)
            {
                float far = (e.At - p).magnitude + (Wall(p, e.At, 0f, out _) ? 260f : 0f);
                if (e.Ready && far < within) { within = far; best = e; }
            }
            return best;
        }

        /// <summary>Where it will be when a bullet gets there.</summary>
        Vector2 Lead(Enemy e) => e.At + e.Speed * Mathf.Min(0.6f, (e.At - At).magnitude / BulletSpeed);

        /// <summary>What a fair player does: away from whatever comes too close, round the arena, and shooting all the time.</summary>
        public Keys Demo()
        {
            var keys = new Keys();
            Vector2 push = At * -0.0016f;
            int near = 0;
            foreach (var e in Enemies)
            {
                Vector2 off = At - e.At;
                float far = Mathf.Max(8f, off.magnitude), reach = e.Kind == Foe.Brute ? 230f : e.Kind == Foe.Grunt ? 170f : 150f;
                if (far < 260f) near += e.Kind == Foe.Swarmer ? 1 : 2;
                if (e.Ready && far < reach) push += off / far * ((reach - far) / reach * 2.2f);
            }
            foreach (var b in Theirs)
            {
                Vector2 off = At - b.At, way = b.Speed / ShotSpeed;
                float ahead = Vector2.Dot(off, way), side = off.x * -way.y + off.y * way.x;
                if (ahead > 0f && ahead < 170f && Mathf.Abs(side) < 26f) push += new Vector2(-way.y, way.x) * ((side >= 0f ? 1f : -1f) * 1.5f);
            }
            push += Way(Age * 0.55f) * 0.35f;
            foreach (var w in Walls) // along them rather than into them
            {
                var d = new Vector2(Mathf.Max(0f, Mathf.Abs(At.x - w.x) - w.z) * (At.x < w.x ? -1f : 1f), Mathf.Max(0f, Mathf.Abs(At.y - w.y) - w.w) * (At.y < w.y ? -1f : 1f));
                float far = d.magnitude;
                if (far < 40f && far > 0.1f) push += d / far * ((40f - far) / 40f);
            }
            keys.Move = push.sqrMagnitude > 1f ? push.normalized : push;
            var at = Nearest(At, 520f);
            keys.Fire = at != null && !Wall(At, at.At, 0f, out _);
            if (at != null) keys.Aim = Way(Turned(Aim, Angle(Lead(at) - At), 0.10f) + 0.07f * Mathf.Sin(Age * 5.3f) * Mathf.Sin(Age * 1.9f)); // a hand is never quite there yet
            keys.Dump = near >= 5;
            return keys;
        }

        // ------------------------------------------------------------------ telling the others

        /// <summary>The most bytes that Write ever writes.</summary>
        public const int Most = Fixed + 2 + MostEnemies * EnemySize + MostTheirs * ShotBytes;
        const int Fixed = 1 + 4 + 4 + 4 + 4 * 2 + 2 + 8 + 4, EnemySize = 10, ShotBytes = 5;

        static short Short(float v, float by) => (short)Mathf.Clamp(Mathf.RoundToInt(v * by), short.MinValue, short.MaxValue);
        static byte Byte(float v, float by) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * by), 0, 255);
        const float Fine = 32f, Slow = 32f, Radians = 10000f;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)Now); w.Write(Clock); w.Write(Score); w.Write(Hi);
            w.Write(Short(At.x, Fine)); w.Write(Short(At.y, Fine)); w.Write(Short(Speed.x, Slow)); w.Write(Short(Speed.y, Slow)); w.Write(Short(Mathf.Repeat(Aim + Mathf.PI, Mathf.PI * 2f) - Mathf.PI, Radians));
            w.Write(Byte(Alive ? Mathf.Max(1f, Health) : 0f, 1f)); w.Write(Byte(Spin, 255f)); w.Write(Byte(Mathf.Max(0f, DumpLeft), 100f)); w.Write(Byte(Mathf.Max(0f, HotLeft), 100f)); w.Write(Byte(DumpWait, 25f)); w.Write((byte)((Firing ? 128 : 0) | Stacks)); w.Write(Byte(Mathf.Max(0f, StackLeft), 60f)); w.Write((byte)Mathf.Min(255, Down));
            w.Write((ushort)Mathf.Clamp(Bonus, 0, 65535)); w.Write((byte)Hurt); w.Write((byte)0);
            int n = Mathf.Min(Enemies.Count, MostEnemies);
            w.Write((byte)n);
            for (int i = 0; i < n; i++)
            {
                var e = Enemies[i];
                w.Write((byte)e.Id); w.Write((byte)e.Kind); w.Write(Short(e.At.x, Fine)); w.Write(Short(e.At.y, Fine)); w.Write(Byte(Mathf.Repeat(e.Face, Mathf.PI * 2f), 40f)); w.Write(Byte(Mathf.Clamp01(e.Health / e.Full), 255f)); w.Write(Byte(e.Clock, 100f)); w.Write(Byte(Mathf.Min(1f, e.Age), 255f));
            }
            n = Mathf.Min(Theirs.Count, MostTheirs);
            w.Write((byte)n);
            for (int i = 0; i < n; i++) { w.Write(Short(Theirs[i].At.x, Fine)); w.Write(Short(Theirs[i].At.y, Fine)); w.Write(Byte(Mathf.Repeat(Angle(Theirs[i].Speed), Mathf.PI * 2f), 40f)); }
        }

        static float Real(float v, float least, float most) => float.IsNaN(v) ? least : Mathf.Clamp(v, least, most);
        static readonly HashSet<int> still = new HashSet<int>();

        /// <summary>What another machine says about it. False if that makes no sense: then nothing has changed.</summary>
        public bool Read(byte[] all, int from)
        {
            int size = all.Length - from;
            if (from < 0 || size < Fixed + 2 || size > Most) return false;
            int many = all[from + Fixed], more = from + Fixed + 1 + many * EnemySize;
            if (many > MostEnemies || more >= all.Length || all[more] > MostTheirs || all.Length != more + 1 + all[more] * ShotBytes) return false;
            var r = new BinaryReader(new MemoryStream(all, from, size));
            bool first = !told;
            if (first) { told = true; NewWave(); Bits.Clear(); }
            var stage = (Stage)Mathf.Min(r.ReadByte(), (int)Stage.Over);
            float clock = Real(r.ReadSingle(), 0f, 3600f);
            if (stage != Now || Mathf.Abs(clock - Clock) > 0.25f) { if (stage == Stage.Ready && Now != stage) NewWave(); Now = stage; Clock = clock; }
            Score = Mathf.Clamp(r.ReadInt32(), 0, 999999); Hi = Mathf.Max(Hi, Mathf.Clamp(r.ReadInt32(), 0, 999999));
            var at = new Vector2(r.ReadInt16() / Fine, r.ReadInt16() / Fine);
            Speed = new Vector2(r.ReadInt16() / Slow, r.ReadInt16() / Slow);
            Aim = r.ReadInt16() / Radians;
            bool lived = Alive;
            Health = Mathf.Min(FullHealth, r.ReadByte()); Spin = r.ReadByte() / 255f; DumpLeft = r.ReadByte() / 100f; HotLeft = r.ReadByte() / 100f; DumpWait = r.ReadByte() / 25f;
            int flags = r.ReadByte();
            Firing = flags >= 128; Stacks = Mathf.Min(flags & 127, MostStacks); StackLeft = r.ReadByte() / 60f; Down = r.ReadByte();
            Bonus = r.ReadUInt16();
            int hurt = r.ReadByte();
            r.ReadByte();
            At = Inside(first || (at - At).magnitude > 60f ? at : Vector2.Lerp(At, at, 0.4f), Body);
            if (first) { Eye = At; Hurt = hurt; }
            else if (hurt != (Hurt & 255)) { Hurt = (Hurt & ~255) + hurt + (hurt < (Hurt & 255) ? 256 : 0); SinceHurt = 0f; Shake = Mathf.Max(Shake, 3.5f); if (lived && !Alive) Burst(At, Orange, 26f, 34); }

            still.Clear();
            many = r.ReadByte();
            for (int i = 0; i < many; i++)
            {
                int id = r.ReadByte();
                var kind = (Foe)Mathf.Min(r.ReadByte(), (int)Foe.Brute);
                at = Inside(new Vector2(r.ReadInt16() / Fine, r.ReadInt16() / Fine), Sizes[(int)kind]);
                float face = r.ReadByte() / 40f, health = r.ReadByte() / 255f * Healths[(int)kind], count = r.ReadByte() / 100f, age = r.ReadByte() / 255f;
                if (!still.Add(id)) continue;
                var e = Enemies.Find(o => o.Id == id);
                if (e == null) Enemies.Add(e = new Enemy { Id = id, At = at, Face = face });
                e.Kind = kind; e.Health = Mathf.Max(0.1f, health); e.Clock = count;
                e.Age = age < Arrival ? age : Mathf.Max(e.Age, age);
                e.At = (at - e.At).magnitude > 60f ? at : Vector2.Lerp(e.At, at, 0.4f);
                e.Face = Turned(e.Face, face, 0.5f);
            }
            for (int i = Enemies.Count - 1; i >= 0; i--)
                if (!still.Contains(Enemies[i].Id)) { Killed++; Gone(Enemies[i]); Enemies.RemoveAt(i); }
            many = r.ReadByte();
            Theirs.Clear();
            for (int i = 0; i < many; i++)
            {
                at = new Vector2(r.ReadInt16() / Fine, r.ReadInt16() / Fine);
                Theirs.Add(new Bullet { At = at, Speed = Way(r.ReadByte() / 40f) * ShotSpeed, Life = ShotLife, Damage = ShotDamage });
            }
            return true;
        }

        /// <summary>One frame on a machine that only hears about it.</summary>
        public void Follow(float dt)
        {
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            Age += dt; Clock += dt;
            while (dt > 0f) { float d = Mathf.Min(dt, 1f / 60f); dt -= d; Tick(d, default); }
        }

        /// <summary>We've been hearing about it from somebody else's machine.</summary>
        public bool Told => told;
    }
}
