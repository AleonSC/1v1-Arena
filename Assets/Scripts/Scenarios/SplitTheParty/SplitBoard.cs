using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Split.Sim;

namespace Split
{
    /// <summary>The lights of a scene, for SplitTable.shader: one lamp that throws shadows, and eight small ones.</summary>
    public static class Lamps
    {
        static readonly Vector4[] where = new Vector4[8], hue = new Vector4[8];
        static readonly int key = Shader.PropertyToID("_SplitKey"), aim = Shader.PropertyToID("_SplitAim"), tone = Shader.PropertyToID("_SplitHue"), sky = Shader.PropertyToID("_SplitSky"), fog = Shader.PropertyToID("_SplitFog"),
            lamp = Shader.PropertyToID("_SplitLamp"), fire = Shader.PropertyToID("_SplitFire"), time = Shader.PropertyToID("_SplitTime");

        /// <summary>wide: half the angle of its cone, in radians; soft: how much of that it takes to fade.</summary>
        public static void Key(Vector3 from, Vector3 to, Color c, float power, float wide, float soft, Light sun)
        {
            Shader.SetGlobalVector(key, new Vector4(from.x, from.y, from.z, power / Mathf.PI));
            Shader.SetGlobalVector(aim, new Vector4(to.x, to.y, to.z, Mathf.Cos(wide)));
            Shader.SetGlobalVector(tone, new Vector4(c.r, c.g, c.b, Mathf.Cos(wide * (1f - soft))));
            if (sun != null) sun.transform.rotation = Quaternion.LookRotation(to - from);
        }
        public static void Rest(float around, float ahead, float near, float far)
        {
            Shader.SetGlobalVector(sky, new Vector4(around / Mathf.PI, ahead * 0.62f / Mathf.PI, 0f, 0f));
            Shader.SetGlobalVector(fog, new Vector4(near, far, 0f, 0f));
        }
        public static void Set(int n, Vector3 at, float reach, Color linear, float power)
        {
            where[n] = new Vector4(at.x, at.y, at.z, reach);
            hue[n] = (Vector4)linear * (power / Mathf.PI);
        }
        public static void Off(int n) => where[n] = hue[n] = Vector4.zero;
        public static void Clear() { for (int i = 0; i < 8; i++) Off(i); }
        /// <summary>Once a frame, when everything is where it is.</summary>
        public static void Send(float now)
        {
            Shader.SetGlobalVectorArray(lamp, where);
            Shader.SetGlobalVectorArray(fire, hue);
            Shader.SetGlobalVector(time, new Vector4(now % 1000f, 0f, 0f, 0f));
            Shader.SetGlobalTexture("_SplitDigits", SplitLook.Digits);
        }
    }

    /// <summary>The dungeon as something that stands on a table: slabs, bricks and furniture, a candle, two dice, and the loot each side has got out.</summary>
    public sealed class SplitBoard
    {
        /// <summary>Where the table is. The floor of the rooms is at 0.</summary>
        public const float Drop = -2.1f;
        const int W = Rules.W, H = Rules.H, Coins = 420;
        /// <summary>Lights: 0 to 3 the braziers, 4 the candle, the others are for whoever needs one.</summary>
        public const int Candle = 4, Spare = 5;
        static readonly int hue = Shader.PropertyToID("_Hue"), mark = Shader.PropertyToID("_Mark"), pour = Shader.PropertyToID("_Pour"), ink = Shader.PropertyToID("_Ink");

        readonly Transform table, room;
        readonly Material flames = SplitLook.Glow(3, 5), mist = SplitLook.Glow(4, 0);
        readonly Light sun;
        readonly Piece[] piles = new Piece[2];
        readonly int[] had = new int[2], has = new int[2];
        readonly float[] since = new float[2];
        readonly List<Vector3> fires = new List<Vector3>();
        Color light = Color.white;
        float now, bright = 1f;

        public static float X(double x) => (float)x - W / 2f;
        public static float Z(double y) => H / 2f - (float)y;
        public static Vector3 At(double x, double y, float high) => new Vector3(X(x), high, Z(y));
        /// <summary>Looking this way across the room.</summary>
        public static Quaternion Facing(double dx, double dy) => Quaternion.Euler(0f, Mathf.Atan2((float)dx, -(float)dy) * Mathf.Rad2Deg, 0f);

        public SplitBoard(Transform parent, Light sun)
        {
            this.sun = sun;
            table = new GameObject("Table").transform; table.SetParent(parent, false);
            room = new GameObject("Room").transform; room.SetParent(parent, false);
            new Piece(table, SplitLook.Kept("planks", () => Flat(120f, 90f, new Color32(0x4a, 0x2c, 0x1a, SplitLook.Wood)))).Put(new Vector3(0f, Drop, 0f), Quaternion.identity).Body.shadowCastingMode = ShadowCastingMode.Off;
            for (int s = 0; s < 2; s++)
            {
                int side = s;
                var at = new Vector3(side == 0 ? -14.2f : 14.2f, Drop, -4.4f);
                new Piece(table, SplitLook.Kept("cloth" + side, () => { var c = new Clay { Paint = Clay.Tinted(side == 0 ? 0x7d1f1c : 0x1d4683, 0.05f) }; c.Tube(2.1f, 2.1f, 0f, 0.02f, 48); return c.Form; })).Put(at, Quaternion.identity).Body.shadowCastingMode = ShadowCastingMode.Off;
                piles[side] = new Piece(table, SplitLook.Kept("pile" + side, () => Pile(77 + side))).Put(at, Quaternion.identity);
                Bank(side, 0, true);
            }
            new Piece(table, SplitLook.Shape("candle")).Put(new Vector3(-15f, Drop, 6f), Quaternion.identity, 4.4f);
            Flame(table, new Vector3(-15f, Drop + 2.4f, 6f), 0.9f, 0xffa040, 3f);
            Die(table, 0, 14, new Vector3(14.2f, Drop + 0.57f, 5.6f), 20f);
            Die(table, 1, 3, new Vector3(15.9f, Drop + 0.57f, 4.3f), -35f);
        }

        /// <summary>A die lying on something, with this number up.</summary>
        public static Piece Die(Transform parent, int side, int number, Vector3 at, float turn)
        {
            var p = new Piece(parent, SplitLook.Kept("die" + side, () => Dyed(side)), null, "Die").Put(at, Quaternion.Euler(0f, turn, 0f) * Quaternion.LookRotation(Vector3.up, Vector3.forward) * Clay.Shows(number));
            Color c = SplitLook.Hex(side == 0 ? 0xffe9c8 : side == 1 ? 0xf2f6ff : 0xf0dfb4);
            p.Set(ink, c);
            return p;
        }
        static Form Dyed(int side)
        {
            var d = Clay.Die();
            var c = Clay.Tinted(side == 0 ? 0xa5241f : side == 1 ? 0x215aa8 : 0x221f26, 0.92f);
            var all = new Color32[d.At.Length];
            for (int i = 0; i < all.Length; i++) all[i] = c;
            return new Form { At = d.At, Facing = d.Facing, More = d.More, Turns = d.Turns, Color = all };
        }

        static Form Flat(float w, float h, Color32 c)
        {
            return new Form { At = new[] { new Vector3(-w / 2f, 0f, -h / 2f), new Vector3(-w / 2f, 0f, h / 2f), new Vector3(w / 2f, 0f, h / 2f), new Vector3(w / 2f, 0f, -h / 2f) },
                Facing = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, Color = new[] { c, c, c, c }, Turns = new[] { 0, 1, 2, 0, 2, 3 } };
        }

        // ------------------------------------------------------------ gold

        static Form coin;
        /// <summary>One coin. It lies on the floor.</summary>
        public static Form Coin { get { if (coin != null) return coin; var c = new Clay { Paint = Clay.Tinted(0xe0a52e, 0.78f) }; c.Tube(0.085f, 0.085f, -0.012f, 0.012f, 12); return coin = c.Form; } }

        static Form Pile(int seed)
        {
            var luck = new System.Random(seed);
            float R() => (float)luck.NextDouble();
            var c = new Clay();
            for (int n = 0; n < Coins; n++)
            {
                float full = (float)n / Coins, r = 0.35f + Mathf.Sqrt(full) * 1.35f, a = R() * 6.283f, q = Mathf.Sqrt(R()) * r, high = Mathf.Max(0f, 1f - Mathf.Pow(q / r, 1.5f)) * full * 1.5f;
                c.Extra = new Vector4(-1f, 0f, n + 1, 0f);
                c.Add(Coin, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * q, 0.04f + high + R() * 0.03f, Mathf.Sin(a) * q), Quaternion.Euler((R() - 0.5f) * 51f, R() * 344f, (R() - 0.5f) * 51f), Vector3.one));
            }
            return c.Form;
        }

        /// <summary>So many coins, higher in the middle.</summary>
        public static void Heap(Clay c, int n, float r, float top, int seed, Vector3 at)
        {
            var luck = new System.Random(seed);
            float R() => (float)luck.NextDouble();
            for (int i = 0; i < n; i++)
            {
                float a = R() * 6.283f, q = Mathf.Sqrt(R()) * r, k = 1f - Mathf.Pow(q / r, 1.7f);
                c.Add(Coin, Matrix4x4.TRS(at + new Vector3(Mathf.Cos(a) * q, Mathf.Max(0.015f, k * top) + R() * 0.03f, Mathf.Sin(a) * q), Quaternion.Euler((R() - 0.5f) * 63f, R() * 344f, (R() - 0.5f) * 63f), Vector3.one));
            }
        }

        /// <summary>What a side has got out lies on its cloth, and what is new falls there.</summary>
        public void Bank(int side, int gold, bool atOnce)
        {
            int n = Mathf.Min(Coins, Mathf.RoundToInt(gold / 2.4f));
            had[side] = atOnce ? n : Mathf.Min(has[side], n);
            has[side] = n; since[side] = 0f;
            piles[side].Shown = n > 0;
            piles[side].Set(pour, new Vector4(n, had[side], 0f, 0f));
        }

        // ------------------------------------------------------------ rooms

        Piece Flame(Transform on, Vector3 at, float size, int color, float which)
        {
            var c = SplitLook.Hex(color).linear;
            var p = new Piece(on, SplitLook.Kept("leaf", Leaf), flames, "Flame").Put(at, Quaternion.identity);
            p.Set(mark, new Vector4(size, which, 0f, 0f)); p.Set(hue, c);
            return p;
        }
        static Form Leaf()
        {
            var white = new Color32(255, 255, 255, 255);
            return new Form { At = new[] { new Vector3(-0.5f, 0f, -0.1f), new Vector3(-0.5f, 2f, 0.1f), new Vector3(0.5f, 2f, 0.1f), new Vector3(0.5f, 0f, -0.1f) }, Facing = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                Color = new[] { white, white, white, white }, More = new[] { new Vector4(0, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(1, 1, 0, 0), new Vector4(1, 0, 0, 0) }, Turns = new[] { 0, 1, 2, 0, 2, 3 } };
        }

        public void Room(int n)
        {
            foreach (Transform t in Children(room)) UnityEngine.Object.Destroy(t.gameObject);
            fires.Clear();
            for (int i = 0; i < 4; i++) Lamps.Off(i);
            var r = Sim.Room.All[n];
            var g = new Ground(r);
            new Piece(room, SplitLook.Kept("room" + n, () => Built(r, g, n)));
            bool deep = false;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                char c = g[x, y];
                deep |= c == ' ';
                if (c != 'F') continue;
                var at = At(x + 0.5, y + 0.5, 0.86f);
                Flame(room, at, 0.95f, 0xff8428, (x * 7 + y * 13) % 50);
                if (fires.Count < 4) fires.Add(at + Vector3.up * 0.94f);
            }
            if (deep) new Piece(room, SplitLook.Kept("mist", () => Flat(W - 1f, H - 0.6f, new Color32(255, 255, 255, 255))), mist).Put(new Vector3(0f, -1.1f, 0f), Quaternion.identity).Set(hue, new Vector4(0.22f, 0.42f, 0.72f, 1f));
            light = Color.Lerp(SplitLook.Hex(r.Light).linear, SplitLook.Hex(0xffe2b4).linear, 0.45f);
            bright = n == 1 ? 0.85f : 1f;
        }

        /// <summary>Glow above the braziers: where they are.</summary>
        public IReadOnlyList<Vector3> Fires => fires;

        static List<Transform> Children(Transform t)
        {
            var all = new List<Transform>();
            foreach (var k in t.GetComponentsInChildren<Transform>(true)) if (k.parent == t) all.Add(k);
            return all;
        }

        /// <summary>The letters of a room, both halves.</summary>
        readonly struct Ground
        {
            readonly Sim.Room room;
            public Ground(Sim.Room r) => room = r;
            public char this[int x, int y] => x < 0 || y < 0 || x >= W || y >= H ? '#' : room.Ground[y][x < W / 2 ? x : W - 1 - x];
        }

        static readonly Vector2Int[] ways = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        static Form Built(Sim.Room R, Ground cell, int n)
        {
            var luck = new System.Random(n * 31 + 7);
            float r() => (float)luck.NextDouble();
            var clay = new Clay();
            Form[] slabs = new Form[4], bricks = new Form[4];
            for (int i = 0; i < 4; i++) { slabs[i] = SplitLook.Painted("slab" + i, 2, R); bricks[i] = SplitLook.Painted("brick" + i, 2, R); }
            Vector3 one = Vector3.one, wide = new Vector3(1.02f, 1f, 1.02f);
            // x and z as the room's letters count them: z towards whoever looks
            void Lay(Form[] of, float x, float y, float z, float turn, Vector3 size, float c = 0f) =>
                clay.Add(of[luck.Next(4)], Matrix4x4.TRS(new Vector3(x, y, -z), Quaternion.Euler((r() - 0.5f) * 1.15f, turn, (r() - 0.5f) * 1.15f), size), c > 0f ? c : 0.86f + r() * 0.28f);
            void Put(string name, float x, float z, float size, float turn) => clay.Add(SplitLook.Painted(name, 2, R), Matrix4x4.TRS(new Vector3(x, 0f, -z), Quaternion.Euler(0f, turn, 0f), one * size));

            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                char c = cell[x, y];
                float x0 = x + 0.5f - W / 2f, z0 = y + 0.5f - H / 2f;
                if (c == ' ')
                {
                    foreach (var d in ways)
                        if (cell[x + d.x, y + d.y] != ' ' && cell[x + d.x, y + d.y] != '#')
                            for (int k = 0; k < 3; k++) Lay(bricks, x0 + d.x * 0.76f, -0.5f - k * 0.58f, z0 + d.y * 0.76f, d.x != 0 ? 90f : 0f, one, 0.62f - k * 0.17f);
                    continue;
                }
                if (c == '^')
                {
                    Lay(slabs, x0, 1.09f, z0, luck.Next(4) * 90f, wide, 1.06f + r() * 0.2f);
                    for (int k = 0; k < 2; k++) foreach (int s in new[] { -1, 1 }) Lay(bricks, x0, 0.24f + k * 0.5f, z0 + s * 0.25f, 0f, new Vector3(1.02f, 0.88f, 1f), 0.8f + r() * 0.2f);
                }
                else if (c == '/')
                {
                    var d = ways[0];
                    foreach (var w in ways) if (cell[x + w.x, y + w.y] == '^') { d = w; break; }
                    for (int k = 0; k < 3; k++) Lay(slabs, x0 + d.x * (k - 1) * 0.31f, 0.12f + k * 0.31f, z0 + d.y * (k - 1) * 0.31f, Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, new Vector3(1f, 1.45f, 0.42f), 1f);
                    Lay(slabs, x0, -0.11f, z0, 0f, one);
                }
                else Lay(slabs, x0, -0.11f + (r() - 0.5f) * 0.035f, z0, luck.Next(4) * 90f, wide);
                if (c == 'P') Put("pillar", x0, z0, 1.05f, r() * 344f);
                if (c == 'S') Put("statue", x0, z0, 1f, x < W / 2 ? 146f : 214f);
                if (c == '~') Put("rubble", x0, z0, 0.72f, r() * 344f);
                if (c == 'F') Put("brazier", x0, z0, 1f, 0f);
            }

            // Walls: tall at the back, falling away towards the front, so that nothing is ever behind one
            void Wall(float x, float z, bool turned, int rows)
            {
                for (int k = 0; k < rows; k++) Lay(bricks, x + (turned ? 0f : k % 2 * 0.5f), 0.27f + k * 0.56f, z + (turned ? k % 2 * 0.5f : 0f), turned ? 90f : 0f, one, 0.92f + r() * 0.2f);
            }
            for (int x = 0; x < W; x++) Wall(x + 0.25f - W / 2f, -H / 2f - 0.26f, false, r() < 0.12f ? 4 : 5);
            foreach (int s in new[] { -1, 1 })
            {
                for (int y = 0; y < H; y++)
                {
                    if (y == 6 || y == 7) continue;
                    int k = y < 5 ? 5 - (int)(y * 0.55f) : y < 9 ? 2 : 1;
                    Wall(s * (W / 2f + 0.26f), y + 0.35f - H / 2f, true, Mathf.Max(1, k - (r() < 0.15f ? 1 : 0)));
                }
                // The doors, each with its party's banner
                foreach (float z in new[] { -1.35f, 1.35f }) for (int k = 0; k < 5; k++) Lay(bricks, s * (W / 2f + 0.26f), 0.27f + k * 0.52f, z, 90f, new Vector3(0.6f, 0.95f, 1.35f), 1.05f);
                for (int k = -1; k < 2; k++) Lay(bricks, s * (W / 2f + 0.26f), 2.85f + (k != 0 ? 0f : 0.08f), k * 0.95f, 90f, new Vector3(1f, 1f, 1.35f), 1.12f);
                for (int x = 0; x < 3; x++) for (int z = 0; z < 2; z++) Lay(slabs, s * (W / 2f + 0.5f + x), -0.13f, z - 0.5f, 0f, wide, 0.7f);
                clay.Paint = Clay.Tinted(s < 0 ? 0xb22c26 : 0x2a66bb, 0.07f);
                clay.Place = Matrix4x4.TRS(new Vector3(s * (W / 2f - 0.06f), 1.75f, 2.35f), Quaternion.Euler(0f, s * 74f, 0f), one);
                clay.Sheet(0.95f, 1.7f, 8, 8, p => new Vector3(p.x, p.y < -0.8f ? -0.61f - Mathf.Abs(p.x) * 0.5f : p.y, Mathf.Sin(p.x * 8f) * 0.05f));
                clay.Place = Matrix4x4.identity;
            }
            // The block it all stands on
            for (int k = 0; k < 3; k++)
            {
                for (int x = 0; x < W + 1; x++) Lay(bricks, x - W / 2f + k % 2 * 0.5f, -0.52f - k * 0.57f, H / 2f - 0.1f, 0f, one, 0.6f - k * 0.1f);
                foreach (int s in new[] { -1, 1 }) for (int y = 0; y < H; y++) Lay(bricks, s * (W / 2f + 0.1f), -0.52f - k * 0.57f, y + 0.5f - H / 2f + k % 2 * 0.4f, 90f, one, 0.55f - k * 0.1f);
            }
            bool deep = false;
            foreach (string row in R.Ground) deep |= row.Contains(" ");
            clay.Add(Flat(W - 0.4f, H - 0.4f, new Color32(7, 7, 12, 20)), Matrix4x4.TRS(new Vector3(0f, deep ? -1.95f : -0.24f, 0f), Quaternion.identity, one));
            if (n == 3)
                for (int i = 0; i < 9; i++)
                {
                    float x = 4f + r() * 14f, y = 2f + r() * 10f;
                    if (cell[(int)x, (int)y] == '.') Heap(clay, 22, 0.8f, 0.02f, i + 3, At(x, y, 0.01f));
                }
            return clay.Form;
        }

        // ------------------------------------------------------------ every frame

        public void Tick(float dt)
        {
            now += dt;
            float t = now;
            Lamps.Key(new Vector3(-9f, 25f, -9f), Vector3.zero, light, 2600f * bright * (1f + 0.012f * Mathf.Sin(t * 7f)), 0.62f, 0.75f, sun);
            for (int i = 0; i < fires.Count; i++) Lamps.Set(i, fires[i], 9f, new Color(1f, 0.279f, 0.051f), 26f * (1f + 0.18f * Mathf.Sin(t * 9f + i * 3f) + 0.12f * Mathf.Sin(t * 23f + i)));
            Lamps.Set(Candle, new Vector3(-14.6f, Drop + 4f, 5.6f), 16f, new Color(1f, 0.323f, 0.060f), 90f * (1f + 0.07f * Mathf.Sin(t * 11f) + 0.05f * Mathf.Sin(t * 27f)));
            for (int s = 0; s < 2; s++)
                if (since[s] < 9f) { since[s] += dt; piles[s].Set(pour, new Vector4(has[s], had[s], since[s], 0f)); }
        }
        public void Show(bool on) { table.gameObject.SetActive(on); room.gameObject.SetActive(on); }
    }
}
