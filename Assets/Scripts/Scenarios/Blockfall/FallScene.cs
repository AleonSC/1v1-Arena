using System.Collections.Generic;
using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>What was modelled in Blender: the names of the meshes in Blocks.fbx, Shaft.fbx and Runner.fbx. Tile and Box are made by code.</summary>
    public enum Model
    {
        Cell0, Cell1, Cell2, Cell3, CellFar, Link, Chunk0, Chunk1, Chunk2, Gold,
        Wall0, Wall1, Wall2, Floor, Board, Bar,
        Torso, Head, UpperArm, Forearm, Thigh, Shin, Foot, HandOpenL, HandOpenR, HandGripL, HandGripR, HandFistL, HandFistR, Hat,
        Tile, Box, Count
    }

    /// <summary>What throws a shadow: with it, without it, or nothing but it.</summary>
    public enum Cast { Shadow, None, Only, Count }

    /// <summary>When each column gets hit next, and by what.</summary>
    public sealed class FallDanger
    {
        /// <summary>From when on a square closes in on the spot. Before that there is only an outline.</summary>
        public const float Soon = 3.6f;
        /// <summary>Seconds until a block comes down on the column (99: nothing is coming), and which body it is.</summary>
        public readonly float[] Left = new float[Pit.Wide * Pit.Wide];
        public readonly Body[] By = new Body[Pit.Wide * Pit.Wide];
        /// <summary>It stops higher up and leaves room underneath.</summary>
        public readonly bool[] Over = new bool[Pit.Wide * Pit.Wide];
        /// <summary>Metres between the pile and the lowest thing over it, for the shade.</summary>
        public readonly float[] Room = new float[Pit.Wide * Pit.Wide];

        public void Look(FallState s)
        {
            for (int c = 0; c < Left.Length; c++) { Left[c] = 99f; By[c] = null; Over[c] = false; Room[c] = 99f; }
            float beat = Rules.Beat(s.Level);
            foreach (var m in s.Bodies)
                for (int i = 0; i < m.Count; i++)
                {
                    int c = (m.Z + m.Zs[i]) * Pit.Wide + m.X + m.Xs[i], top = s.Pit.Top[c];
                    if (m.Y + m.Ys[i] < top - 0.5f) continue; // something has come to rest over it
                    float left = FallSim.Until(m, i, top, 0f, beat, s.Beat);
                    if (m.Wait <= 0f) Room[c] = Mathf.Min(Room[c], (m.Y + m.Ys[i] - top) * Rules.Cell);
                    if (left >= Left[c]) continue;
                    Left[c] = left; By[c] = m; Over[c] = m.Land + m.Ys[i] > top + 0.5f;
                }
        }

        /// <summary>Seconds until somebody standing there gets it on the head, looking at every column they stand in.</summary>
        public float Above(Vector3 feet, Pit pit, float beat, float through, out Body what)
        {
            float best = 99f;
            what = null;
            for (int k = 0; k < 4; k++)
            {
                int x = Pit.Column(feet.x + (k % 2 * 2 - 1) * Rules.Slim), z = Pit.Column(feet.z + (k / 2 * 2 - 1) * Rules.Slim), c = z * Pit.Wide + x;
                if (By[c] == null || Over[c] || pit.Top[c] * Rules.Cell > feet.y + 0.3f) continue;
                for (int i = 0; i < By[c].Count; i++)
                    if (By[c].X + By[c].Xs[i] == x && By[c].Z + By[c].Zs[i] == z)
                    {
                        float left = FallSim.Until(By[c], i, 0, (feet.y + Rules.Tall) / Rules.Cell, beat, through);
                        if (left < best) { best = left; what = By[c]; }
                    }
            }
            return best;
        }
    }

    /// <summary>What every shader of this game is told: see Fall.cginc.</summary>
    public sealed class FallMood
    {
        /// <summary>Which way the sun is: nearly straight up, so that shadows lie where things will land.</summary>
        public static readonly Vector3 ToSun = Geo.Way(35f, 84f);
        public Vector4 Time, Lamp, Air, Flash, FlashColor;
        float ceiling = -1f, level = 1f, bright;
        Vector3 at;
        Color color;

        public void Light(Vector3 where, Color c, float much) { at = where; color = c; bright = Mathf.Max(bright, much * 0.6f); }

        /// <summary>over: how long ago it was decided, in seconds.</summary>
        public void Update(FallState s, float over, float dt)
        {
            float want = FallScene.Ceiling(s);
            ceiling = ceiling < 0f || dt <= 0f ? want : Mathf.MoveTowards(ceiling, want, 6f * dt);
            level = dt <= 0f ? s.Level : Mathf.MoveTowards(level, s.Level, dt * 0.8f);
            bright = Mathf.Max(0f, bright - (bright * 5f + 0.2f) * dt);
            var lamp = FallScene.Lamp(level);
            Time = new Vector4(s.Time, s.Beat, Rules.Beat(s.Level), Mathf.Clamp01((level - 3f) / 5f));
            Lamp = new Vector4(lamp.r, lamp.g, lamp.b, 1.5f);
            Air = new Vector4(ceiling, 0.35f * Mathf.Clamp01(over * 2f) * Mathf.Clamp01(3f - over * 2f), 0f, 0f);
            Flash = new Vector4(at.x, at.y, at.z, bright);
            FlashColor = new Vector4(color.r, color.g, color.b, 1f);
        }
    }

    /// <summary>The pile as the shaders see it, for the shade in its corners and under whatever comes down.</summary>
    public sealed class FallShade
    {
        /// <summary>A block more than the pit on every side: walls all round, floor below.</summary>
        public const int Wide = Pit.Wide + 2, High = Pit.High + 2;
        public readonly byte[] Pile = new byte[Wide * High * Wide], Over = new byte[Wide * Wide];
        readonly byte[] was = new byte[Wide * High * Wide];

        /// <summary>True if the pile has changed.</summary>
        public bool Look(FallState s, FallDanger danger)
        {
            for (int z = 0; z < Wide; z++)
                for (int y = 0; y < High; y++)
                    for (int x = 0; x < Wide; x++)
                    {
                        bool wall = x == 0 || z == 0 || x == Wide - 1 || z == Wide - 1;
                        Pile[(z * High + y) * Wide + x] = (byte)(y == 0 ? 255 : wall ? 120 : y <= Pit.High && s.Pit.Cells[Pit.At(x - 1, y - 1, z - 1)] != 0 ? 255 : 0);
                    }
            for (int z = 0; z < Wide; z++)
                for (int x = 0; x < Wide; x++)
                {
                    int a = Mathf.Clamp(x - 1, 0, Pit.Wide - 1), b = Mathf.Clamp(z - 1, 0, Pit.Wide - 1);
                    Over[z * Wide + x] = (byte)(255f * Mathf.Clamp01(1f - danger.Room[b * Pit.Wide + a] / 11f));
                }
            bool changed = false;
            for (int i = 0; i < Pile.Length; i++) { changed |= Pile[i] != was[i]; was[i] = Pile[i]; }
            return changed;
        }
    }

    /// <summary>Lumps that fly off when a block breaks, and hats of those it falls on. They bounce on whatever lies there.</summary>
    public sealed class FallDebris
    {
        public struct Lump { public Vector3 At, Going, Axis; public float Size, Turn, Spin, Left; public int Color, Look; } // Look 3 is a hat, in the colour of player `Color`
        public readonly Lump[] Lumps = new Lump[260];
        readonly System.Random dice = new System.Random(5);
        int next;

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        public void Break(Vector3 at, Vector3 way, int color, int count, float wide, float speed, float size = 0.34f)
        {
            for (int i = 0; i < count; i++)
                Lumps[next++ % Lumps.Length] = new Lump
                {
                    At = at + new Vector3(Any(-wide, wide), Any(-wide, wide), Any(-wide, wide)), Going = way + new Vector3(Any(-1f, 1f), Any(-0.2f, 1.2f), Any(-1f, 1f)) * speed,
                    Axis = new Vector3(Any(-1f, 1f), Any(-1f, 1f), 0.4f).normalized, Size = size * Any(0.35f, 1.2f), Turn = Any(0f, 360f), Spin = Any(-500f, 500f), Left = Any(1.4f, 3f), Color = Any(0f, 1f) < 0.35f ? Pit.Rubble : color, Look = dice.Next(3),
                };
        }

        /// <summary>All that is left to see of somebody: their hat, which pops out beside the block or on top of it.</summary>
        public void Pop(Pit pit, Vector3 feet, int who)
        {
            int x = Pit.Column(feet.x), z = Pit.Column(feet.z), y = Mathf.FloorToInt((feet.y + 0.3f) / Rules.Cell);
            var way = Vector3.up;
            foreach (var w in Runner.Ways)
                if (Pit.Inside(x + (int)w.x, z + (int)w.z) && !pit.Solid(x + (int)w.x, y, z + (int)w.z)) { way = w; break; }
            var at = way.y > 0f ? new Vector3(feet.x, pit.Top[z * Pit.Wide + x] * Rules.Cell + 0.4f, feet.z) : new Vector3(Pit.Middle(x), feet.y + 0.5f, Pit.Middle(z)) + way * 1.3f;
            Lumps[next++ % Lumps.Length] = new Lump { At = at, Going = way * 2.2f + Vector3.up * 5.5f, Axis = new Vector3(0.8f, 0.1f, 0.6f).normalized, Size = 0.3f, Spin = 420f, Left = 60f, Color = who, Look = 3 };
        }

        public void Update(Pit pit, float dt)
        {
            for (int i = 0; i < Lumps.Length; i++)
            {
                ref var l = ref Lumps[i];
                if (l.Left <= 0f) continue;
                l.Left -= dt;
                l.Going.y -= 20f * dt;
                var to = l.At + l.Going * dt;
                for (int k = 0; k < 3; k += 2) if (Mathf.Abs(to[k]) > Rules.Half - l.Size * 0.4f) { l.Going[k] *= -0.4f; to[k] = l.At[k]; }
                int x = Pit.Column(to.x), z = Pit.Column(to.z), y = Mathf.FloorToInt((to.y - l.Size * 0.4f) / Rules.Cell);
                if (pit.Solid(x, y, z))
                {
                    if (!pit.Solid(x, Mathf.FloorToInt((l.At.y - l.Size * 0.4f + 0.05f) / Rules.Cell), z)) { to.y = (y + 1) * Rules.Cell + l.Size * 0.4f; l.Going.y *= -0.32f; l.Going.x *= 0.65f; l.Going.z *= 0.65f; l.Spin *= 0.5f; }
                    else { to = l.At; l.Going.x *= -0.4f; l.Going.z *= -0.4f; }
                }
                l.At = to; l.Turn += l.Spin * dt;
                if (l.Look == 3 && l.Going.sqrMagnitude < 1f) { l.Turn = Mathf.Lerp(l.Turn, 360f * Mathf.Round(l.Turn / 360f), 1f - Mathf.Exp(-8f * dt)); l.Spin = 0f; } // it settles the right way up
            }
        }
    }

    /// <summary>
    /// What there is to draw for one pair of eyes, sorted by model so that all of a kind go in one go: walls, the pile, what is
    /// falling, the marks where it will land, and the two runners. Only sums; FallLook hands it to Unity.
    /// </summary>
    public sealed class FallScene
    {
        /// <summary>
        /// Up to 250 of one model. Tint: a colour, and how much it is lit up. Team: for blocks, how cracked, which grain, and how much
        /// it trembles; for clothes the player's colour; w is how lamps glow. For the marks see FallMark.shader.
        /// </summary>
        public sealed class Batch
        {
            public const int Most = 250;
            public readonly Matrix4x4[] At = new Matrix4x4[Most];
            public readonly Vector4[] Tint = new Vector4[Most], Team = new Vector4[Most];
            public int Count;
        }

        public readonly List<Batch>[,] All = new List<Batch>[(int)Model.Count, (int)Cast.Count];

        /// <summary>The seven pieces, then old concrete. The same as in Art/Blockfall/stuff.py.</summary>
        public static readonly Color[] Colors =
        {
            new Color(0.098f, 0.722f, 0.839f), new Color(0.949f, 0.761f, 0.102f), new Color(0.604f, 0.271f, 0.847f), new Color(0.208f, 0.710f, 0.290f), new Color(0.878f, 0.227f, 0.208f),
            new Color(0.184f, 0.384f, 0.867f), new Color(0.941f, 0.490f, 0.110f), new Color(0.72f, 0.73f, 0.74f),
        };
        /// <summary>Make.PlayerColors, as this game shows them.</summary>
        public static readonly Color[] Teams = { new Color(1f, 0.28f, 0.22f), new Color(0.25f, 0.55f, 1f) };
        public static readonly Color GoldColor = new Color(1f, 0.80f, 0.26f), Alarm = new Color(1f, 0.16f, 0.08f);
        public static Color Of(int color) => Colors[Mathf.Clamp(color, 1, 8) - 1];
        /// <summary>One of the three looks for each shape, so that it isn't all down to the colour.</summary>
        static readonly Model[] looks = { Model.Cell0, Model.Cell1, Model.Cell2, Model.Cell0, Model.Cell2, Model.Cell1, Model.Cell0, Model.Cell3 };

        /// <summary>What the lamps look like: cold at first, and red once it gets out of hand.</summary>
        public static Color Lamp(float level)
        {
            Color a = new Color(0.55f, 0.82f, 1f), b = new Color(0.45f, 1f, 0.72f), c = new Color(1f, 0.72f, 0.24f), d = new Color(1f, 0.22f, 0.12f);
            return level < 3f ? Mixed(a, b, (level - 1f) / 2f) : level < 5f ? Mixed(b, c, (level - 3f) / 2f) : Mixed(c, d, (level - 5f) / 3f);
        }
        static Color Mixed(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f); }

        /// <summary>Metres up where the haze begins that everything comes out of.</summary>
        public static float Ceiling(FallState s) => Mathf.Max(Rules.From, s.Pit.Highest + Rules.Clear) * Rules.Cell - 7f;

        Vector3 eye, ahead;
        const float Near = 5f, Wide = 0.36f, Fine = 17f;

        public FallScene() { for (int m = 0; m < (int)Model.Count; m++) for (int c = 0; c < (int)Cast.Count; c++) All[m, c] = new List<Batch>(); }

        public static Matrix4x4 Place(Vector3 at, Quaternion q, float size) => Place(at, q, new Vector3(size, size, size));
        public static Matrix4x4 Place(Vector3 at, Quaternion q, Vector3 size)
        {
            Vector3 x = q * Vector3.right * size.x, y = q * Vector3.up * size.y, z = q * Vector3.forward * size.z;
            return new Matrix4x4(new Vector4(x.x, x.y, x.z, 0f), new Vector4(y.x, y.y, y.z, 0f), new Vector4(z.x, z.y, z.z, 0f), new Vector4(at.x, at.y, at.z, 1f));
        }

        public void Add(Model m, Cast cast, Matrix4x4 at, Vector4 tint, Vector4 team)
        {
            var list = All[(int)m, (int)cast];
            Batch b = null;
            foreach (var one in list) if (one.Count < Batch.Most) { b = one; break; }
            if (b == null) list.Add(b = new Batch());
            b.At[b.Count] = at; b.Tint[b.Count] = tint; b.Team[b.Count++] = team;
        }

        bool Seen(Vector3 at, float size)
        {
            var to = at - eye;
            float far = to.magnitude;
            return far < Near + size || Vector3.Dot(to, ahead) > far * Wide - size;
        }

        static Vector4 Tint(Color c, float lit = 0f) => new Vector4(c.r, c.g, c.b, lit);
        static readonly Quaternion straight = new Quaternion(0f, 0f, 0f, 1f), alongY = Geo.Spin(Vector3.forward, 90f), alongZ = Geo.Spin(Vector3.up, -90f);
        static float Chance(int i) { uint h = (uint)(i * 73856093 ^ 19349663); h = (h ^ h >> 13) * 1274126177u; return (h >> 8) / 16777216f; }

        /// <summary>viewer: whose eyes, or -1 if it's somebody floating about. ghosts: also what only the viewer sees.</summary>
        public void Build(FallState s, FallDanger danger, FallDebris debris, FallPose[] bodies, FallPose arms, int viewer, Vector3 from, Quaternion turn)
        {
            foreach (var list in All) foreach (var b in list) b.Count = 0;
            eye = from; ahead = turn * Vector3.forward;
            Shaft(s);
            Pile(s);
            Falling(s);
            Marks(s, danger, viewer);
            if (s.HasGold)
            {
                var at = s.Gold + Vector3.up * (0.72f + 0.09f * Mathf.Sin(s.Time * 2.6f));
                Add(Model.Gold, Cast.Shadow, Place(at, Geo.Facing(s.Time * 95f, 0f), 1f), new Vector4(1f, 1f, 1f, 0.18f + 0.12f * Mathf.Sin(s.Time * 5f)), new Vector4(0f, 0f, 0f, 0.8f + 0.5f * Mathf.Sin(s.Time * 5f)));
            }
            foreach (var l in debris.Lumps)
                if (l.Left > 0f && l.Look == 3) Add(Model.Hat, Cast.Shadow, Place(l.At - Vector3.up * 0.1f, Geo.Spin(l.Axis, l.Turn), 1f), new Vector4(1f, 1f, 1f, 0f), Tint(Teams[l.Color], 0.8f));
                else if (l.Left > 0f && Seen(l.At, 0.3f)) Add(Model.Chunk0 + l.Look, Cast.None, Place(l.At, Geo.Spin(l.Axis, l.Turn), l.Size * Mathf.Clamp01(l.Left * 2.5f)), Tint(Of(l.Color)), new Vector4(0f, l.Look * 3f, 0f, 0f));
            for (int i = 0; i < 2; i++) Person(s, i, bodies[i], viewer);
            if (viewer >= 0 && !s.Runners[viewer].Dead) Arms(arms, Teams[viewer]);
        }

        // ---------------------------------------------------------------- the shaft

        static readonly bool[][] digits = // top, top left, top right, middle, bottom left, bottom right, bottom
        {
            new[] { true, true, true, false, true, true, true }, new[] { false, false, true, false, false, true, false }, new[] { true, false, true, true, true, false, true }, new[] { true, false, true, true, false, true, true },
            new[] { false, true, true, true, false, true, false }, new[] { true, true, false, true, false, true, true }, new[] { true, true, false, true, true, true, true }, new[] { true, false, true, false, false, true, false },
            new[] { true, true, true, true, true, true, true }, new[] { true, true, true, true, false, true, true },
        };

        void Shaft(FallState s)
        {
            var white = new Vector4(1f, 1f, 1f, 0f);
            Add(Model.Floor, Cast.None, Place(Vector3.zero, straight, 1f), white, Vector4.zero);
            int low = Mathf.Max(0, Mathf.FloorToInt((eye.y - 40f) / 8f)), high = Mathf.CeilToInt((Ceiling(s) + 16f) / 8f);
            var lamp = Lamp(s.Level);
            float hit = Mathf.Exp(-s.Beat * Rules.Beat(s.Level) * 5f);
            for (int w = 0; w < 4; w++)
            {
                var turn = Geo.Facing(w * 90f, 0f);
                var foot = turn * new Vector3(0f, 0f, -Rules.Half);
                for (int y = low; y < high; y++)
                    if (Seen(foot + Vector3.up * (y * 8f + 4f), 9f)) Add(Model.Wall0 + (y * 2 + w) % 3, Cast.None, Place(foot + Vector3.up * (y * 8f), turn, 1f), white, new Vector4(1f, 0f, 0f, 1f));
                // The level, on every wall.
                var mid = foot + Vector3.up * 14f;
                if (!Seen(mid, 4f)) continue;
                Add(Model.Board, Cast.None, Place(mid + turn * new Vector3(0f, 0f, 0.062f), turn, 1f), white, Vector4.zero);
                int number = Mathf.Min(s.Level, 99);
                for (int d = 0; d < (number > 9 ? 2 : 1); d++)
                {
                    var shape = digits[d == 0 ? number % 10 : number / 10];
                    float x = number > 9 ? (d == 0 ? -1.25f : 1.25f) : 0f; // seen from inside, +x is on the left
                    for (int k = 0; k < 7; k++)
                    {
                        if (!shape[k]) continue;
                        bool stands = k != 0 && k != 3 && k != 6;
                        var at = new Vector3(x + (stands ? (k == 1 || k == 4 ? 0.72f : -0.72f) : 0f), k == 0 ? 1.5f : k == 3 ? 0f : k == 6 ? -1.5f : k < 3 ? 0.75f : -0.75f, 0.066f);
                        Add(Model.Bar, Cast.None, Place(mid + turn * at, stands ? turn * alongY : turn, new Vector3(1.40f, 1.40f, 1f)), Tint(lamp), new Vector4(0f, 0f, 0f, 0.55f + 0.7f * hit));
                    }
                }
            }
        }

        // ---------------------------------------------------------------- blocks

        void Block(Vector3 mid, int color, Quaternion q, float size, float lit, Vector4 team, bool always, Color? glow = null)
        {
            if (!always && !Seen(mid, 1.8f)) return;
            bool fine = (mid - eye).sqrMagnitude < Fine * Fine;
            var look = looks[Mathf.Clamp(color, 1, 8) - 1];
            Add(fine || look == Model.Cell3 ? look : Model.CellFar, Cast.Shadow, Place(mid, q, size), Tint(glow ?? Of(color), lit), team);
        }

        void Join(Vector3 mid, Vector3 to, Quaternion way, int color, float lit, Vector4 team, bool always)
        {
            var at = mid + to;
            if ((at - eye).sqrMagnitude > Fine * Fine || !always && !Seen(at, 1.4f)) return;
            Add(Model.Link, Cast.None, Place(at, way, 1f), Tint(Of(color), lit), team);
        }

        static Vector3 Middle(int x, float y, int z) => new Vector3(Pit.Middle(x), (y + 0.5f) * Rules.Cell, Pit.Middle(z));

        void Pile(FallState s)
        {
            var pit = s.Pit;
            int high = pit.Highest;
            for (int y = 0; y < high; y++)
                for (int z = 0; z < Pit.Wide; z++)
                    for (int x = 0; x < Pit.Wide; x++)
                    {
                        int v = pit.Cells[Pit.At(x, y, z)];
                        if (v == 0) continue;
                        // Nobody sees what is walled in on all sides.
                        if (pit.Solid(x + 1, y, z) && pit.Solid(x - 1, y, z) && pit.Solid(x, y, z + 1) && pit.Solid(x, y, z - 1) && pit.Solid(x, y - 1, z) && y + 1 < Pit.High && pit.Solid(x, y + 1, z)) continue;
                        float lit = 0f, size = 1f;
                        foreach (var r in s.Rows)
                            if (r.Y == y && (r.Along == 0 ? z : x) == r.At)
                            {
                                // It flashes from the middle outwards, and shrinks away at the end.
                                float along = Mathf.Abs((r.Along == 0 ? x : z) - 3.5f) / 3.5f, t = 1f - r.Left / Rules.FlashTime;
                                lit = Mathf.Max(lit, Mathf.Clamp01(t * 5f - along) * (0.75f + 0.25f * Mathf.Cos(t * 38f)));
                                size = Mathf.Min(size, 1f - Mathf.Pow(Mathf.Clamp01((t - 0.72f) / 0.28f), 2f) * 0.6f);
                            }
                        float cracked = 0f;
                        int cell = Pit.At(x, y, z);
                        foreach (var c in s.Cracks) if (c.Cell == cell) cracked = c.Kicks / (float)Rules.Kicks;
                        var mid = Middle(x, y, z);
                        // The roof over somebody who hides begins to tremble.
                        foreach (var r in s.Runners)
                            if (!r.Dead && r.Roof > Rules.Hide - Rules.Warn && x == Pit.Column(r.At.x) && z == Pit.Column(r.At.z) && y > r.At.y / Rules.Cell && Lowest(pit, x, z, r.At.y) == y)
                            {
                                float k = (r.Roof - Rules.Hide + Rules.Warn) / Rules.Warn;
                                cracked = Mathf.Max(cracked, k * 0.9f);
                                mid += new Vector3(Mathf.Sin(s.Time * 71f), 0.6f * Mathf.Sin(s.Time * 83f), Mathf.Sin(s.Time * 64f)) * (0.012f + 0.03f * k);
                            }
                        int color = v & Pit.ColorBits;
                        var team = new Vector4(cracked, Grain(x, z, color), 0f, 0f);
                        Block(mid, color, straight, size, lit, team, false);
                        if (size < 1f) continue;
                        if ((v & Pit.LinkX) != 0) Join(mid, Vector3.right, straight, color, lit, team, false);
                        if ((v & Pit.LinkY) != 0) Join(mid, Vector3.up, alongY, color, lit, team, false);
                        if ((v & Pit.LinkZ) != 0) Join(mid, Vector3.forward, alongZ, color, lit, team, false);
                    }
        }

        static int Lowest(Pit pit, int x, int z, float feet)
        {
            for (int y = Mathf.FloorToInt((feet + 0.1f) / Rules.Cell) + 1; y < Pit.High; y++) if (pit.Cells[Pit.At(x, y, z)] != 0) return y;
            return -1;
        }

        /// <summary>The scratches on a block stay the same when it lands.</summary>
        static float Grain(int x, int z, int color) => Mathf.Floor(Chance(x * 64 + z * 8 + color) * 32f);

        void Falling(FallState s)
        {
            foreach (var m in s.Bodies)
            {
                if (m.Wait > 0f && m.Slam) continue; // not there yet: see the marks
                int color = m.Color;
                float lit = m.Slam ? 0.35f + 0.15f * Mathf.Sin(s.Time * 30f) : 0f;
                for (int i = 0; i < m.Count; i++)
                {
                    int x = m.X + m.Xs[i], z = m.Z + m.Zs[i];
                    var mid = Middle(x, m.Y + m.Ys[i], z);
                    var team = new Vector4(0f, Grain(x, z, color), 0f, 0f);
                    Block(mid, color, straight, 1f, lit, team, true);
                    if (m.Loose) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int a = m.Xs[k] - m.Xs[i], b = m.Ys[k] - m.Ys[i], c = m.Zs[k] - m.Zs[i];
                        if (a == 1 && b == 0 && c == 0) Join(mid, Vector3.right, straight, color, lit, team, true);
                        if (a == 0 && b == 1 && c == 0) Join(mid, Vector3.up, alongY, color, lit, team, true);
                        if (a == 0 && b == 0 && c == 1) Join(mid, Vector3.forward, alongZ, color, lit, team, true);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- where it will land

        void Marks(FallState s, FallDanger danger, int viewer)
        {
            if (s.Going)
                for (int c = 0; c < danger.Left.Length; c++)
                {
                    var m = danger.By[c];
                    float left = danger.Left[c];
                    if (m == null) continue;
                    var at = new Vector3(Pit.Middle(c % Pit.Wide), s.Pit.Top[c] * Rules.Cell + 0.025f, Pit.Middle(c / Pit.Wide));
                    float near = Mathf.Clamp01(1f - left / FallDanger.Soon), haste = Mathf.Clamp01((1.7f - left) / 1.2f);
                    var color = m.Slam && m.Owner >= 0 ? Teams[m.Owner] : Mixed(Of(m.Color), Alarm, haste);
                    float seen = Mathf.Clamp01((22f - left) * 0.5f) * (danger.Over[c] ? 0.4f : near > 0f ? 1f : 0.85f);
                    Add(Model.Tile, Cast.None, Place(at, straight, 1.92f), new Vector4(color.r, color.g, color.b, seen), new Vector4(near, danger.Over[c] ? 1f : 0f, haste, m.Slam ? 1f : 0f));
                }
            if (viewer < 0 || !s.Runners[viewer].Aiming || s.Runners[viewer].Holds < 0 || !s.Going) return;
            var r = s.Runners[viewer];
            var p = Shapes.All[r.Holds][Mathf.Min(r.AimWay, Shapes.All[r.Holds].Length - 1)];
            int land = Pit.Rest(p.X, p.Y, p.Z, 4, r.AimX, r.AimZ, s.Tops);
            var mine = Teams[viewer];
            for (int i = 0; i < 4; i++)
            {
                int x = r.AimX + p.X[i], z = r.AimZ + p.Z[i];
                if (!Pit.Inside(x, z)) continue;
                Add(Model.Box, Cast.None, Place(Middle(x, land + p.Y[i], z), straight, 1.94f), new Vector4(mine.r, mine.g, mine.b, 0.9f), new Vector4(1f, 2f, 0f, 0f));
            }
        }

        // ---------------------------------------------------------------- the runners

        static readonly Model[] parts =
        {
            Model.Torso, Model.Head, Model.UpperArm, Model.UpperArm, Model.Forearm, Model.Forearm, Model.HandOpenL, Model.HandOpenR, Model.Thigh, Model.Thigh, Model.Shin, Model.Shin, Model.Foot, Model.Foot,
        };

        static Model Part(FallPose p, Bone b) => b == Bone.HandL ? Model.HandOpenL + (int)p.Hands[0] * 2 : b == Bone.HandR ? Model.HandOpenR + (int)p.Hands[1] * 2 : parts[(int)b];

        void Person(FallState s, int who, FallPose p, int viewer)
        {
            var r = s.Runners[who];
            if (r.Dead || r.At.y < -50f) return;
            var team = Tint(Teams[who], 0.8f);
            for (int b = 0; b < (int)Bone.Count; b++) Add(Part(p, (Bone)b), who == viewer ? Cast.Only : Cast.Shadow, Place(p.At[b], p.Turn[b], 1f), new Vector4(1f, 1f, 1f, 0f), team);
            if (who == viewer || r.Holds < 0) return;
            // What they are holding turns over their head, for the other one to see.
            var shape = Shapes.All[r.Holds][0];
            var mid = r.At + Vector3.up * (r.Height + 0.62f);
            var turn = Geo.Facing(s.Time * 80f, 0f);
            for (int i = 0; i < 4; i++)
                Add(Model.CellFar, Cast.None, Place(mid + turn * (new Vector3(shape.X[i] - (shape.Wide - 1) * 0.5f, shape.Y[i] - (shape.High - 1) * 0.5f, shape.Z[i] - (shape.Deep - 1) * 0.5f) * 0.15f), turn, 0.074f), Tint(Of(r.Holds + 1), 0.5f), Vector4.zero);
        }

        void Arms(FallPose p, Color color)
        {
            var team = Tint(color, 0.25f);
            for (int b = (int)Bone.UpperArmL; b <= (int)Bone.HandR; b++) Add(Part(p, (Bone)b), Cast.None, Place(p.At[b], p.Turn[b], 1f), new Vector4(1f, 1f, 1f, 0f), team);
        }
    }
}
