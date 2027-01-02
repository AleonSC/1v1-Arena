using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Split.Sim;
using Random = UnityEngine.Random;

namespace Split
{
    public enum Snd { Step, Stomp, Dice, Tok, Crit, Fire, Bow, Hit, Whiff, Heal, Fall, Shove, Scream, Coin, Creak, Roar, Boom, Blink, Squeak, Pour, Turn, Win, Hearth, Count }

    /// <summary>Words that float up from somewhere.</summary>
    public sealed class Word { public Vector3 At; public string Text; public Say Like; public float T; }
    public enum Say { Note, Miss, Hurt, Big, Heal, Gold, Roar }

    /// <summary>
    /// The game as it is seen: the board, and everything that has happened in it, told one thing after the other. It only reads what the rules wrote down
    /// (Game.Log), and is always a little behind them; nobody can do anything until it has caught up.
    /// </summary>
    public sealed partial class SplitView
    {
        public readonly Camera Eye;
        public readonly SplitMarks Marks;
        public readonly Sparks Fly;
        readonly Transform root, stage;
        readonly SplitBoard board;
        readonly Reel reel = new Reel();
        readonly Light sun;

        sealed class Lying { public Piece Body; public Sort Sort; public Vector3 At; public float Spin, Turn; }
        readonly Dictionary<int, Figure> figures = new Dictionary<int, Figure>();
        readonly Dictionary<int, Lying> loot = new Dictionary<int, Lying>();
        readonly Dictionary<int, Piece> chests = new Dictionary<int, Piece>(), barrels = new Dictionary<int, Piece>();

        /// <summary>What the HUD shows, as far as it has been told.</summary>
        public readonly List<int> Order = new List<int>();
        public int TurnOf, Round = 1, Room = -1;
        public readonly int[] Bank = new int[2];
        public readonly List<Word> Words = new List<Word>();
        /// <summary>The roll that lies on the table, or null; and where.</summary>
        public Sim.Event Rolled;
        public Vector3 RolledAt;
        /// <summary>A title across the picture: 1 the room's name, 2 what was got out of it. Seconds left.</summary>
        public int Card;
        public float CardLeft;
        public Sim.Event Left;
        /// <summary>A sound, and how high.</summary>
        public Action<Snd, float> Sound = (s, f) => { };
        /// <summary>How fast things are told.</summary>
        public float Speed = 1f;

        int read, gaps;
        /// <summary>How many of the events have been told, or are being.</summary>
        public int Told => read;
        /// <summary>How often it had to start again from what there is now.</summary>
        public int Gaps => gaps;
        Game game;
        Figure turn;
        float now, shake;
        int flash;

        public SplitView(Transform parent)
        {
            root = new GameObject("Dungeon").transform;
            root.SetParent(parent, false);
            Eye = Make.Cam(root, "Eye", SplitLook.Hex(0x0b0807));
            Eye.fieldOfView = 30f; Eye.nearClipPlane = 1f;
            var fx = Eye.GetComponent<PostFx>();
            fx.Set(0.22f, 0.9f, 0.3f, 1.04f, 0.04f);
            sun = Make.Sun(root, Color.white, 1f, new Vector3(60f, 45f, 0f));
            sun.shadowStrength = 1f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.4f;
            board = new SplitBoard(root, sun);
            stage = new GameObject("Stage").transform;
            stage.SetParent(root, false);
            Marks = new SplitMarks(root);
            Fly = new Sparks(root);
            Lamps.Clear();
            Lamps.Rest(0.75f, 1f, 34f, 62f);
        }

        /// <summary>Everything that has happened has been seen.</summary>
        public bool Settled => game != null && reel.Idle && read >= game.Log.Count;
        public IEnumerable<Figure> Figures => figures.Values;
        public Figure Find(int id) => figures.TryGetValue(id, out var f) ? f : null;
        public float High(double x, double y) => Marks.High(x, y);

        // ------------------------------------------------------------ putting things there

        public void Start(Game g)
        {
            game = g; read = 0; gaps = 0;
            reel.Clear(); Fly.Clear(); Words.Clear();
            Rolled = null; Card = 0; CardLeft = 0f; turn = null; shake = 0f; TurnOf = 0; Round = 1; Room = -1;
            Order.Clear();
            for (int s = 0; s < 2; s++) { Bank[s] = 0; board.Bank(s, 0, true); }
            Clear();
            atYaw = Yaw = 0f; atZoom = 1.25f; Zoom = 1f; atMiddle = Middle = Vector2.zero;
        }

        /// <summary>Something was missed: everything as it is now.</summary>
        void Snap(Game g)
        {
            reel.Clear(); Words.Clear(); Rolled = null;
            read = g.Log.Count;
            Build(g);
            Order.Clear(); Order.AddRange(g.Order);
            Round = g.Round;
            turn = g.Now != null ? Find(g.Now.Id) : null;
            TurnOf = turn?.Id ?? 0;
            for (int s = 0; s < 2; s++) { Bank[s] = g.Bank[s]; board.Bank(s, Bank[s], true); }
            Follow();
        }

        void Clear()
        {
            foreach (var f in figures.Values) UnityEngine.Object.Destroy(f.Root.gameObject);
            foreach (var l in loot.Values) l.Body.Away();
            foreach (var p in chests.Values) p.Away();
            foreach (var p in barrels.Values) p.Away();
            figures.Clear(); loot.Clear(); chests.Clear(); barrels.Clear();
        }

        /// <summary>A room with everything in it.</summary>
        void Build(Game g)
        {
            Clear();
            Marks.Room(g, g.N);
            if (Room != g.N) board.Room(Room = g.N);
            foreach (var u in g.Units)
            {
                if (!u.Hero && u.Hp <= 0) continue;
                var f = new Figure(stage, u);
                figures[u.Id] = f;
                Place(f);
                if (u.Out) { f.Gone = true; f.Shown = false; }
                else if (u.Hp <= 0) f.Lie();
                if (u.Held > 0) f.Tied = 1f;
            }
            foreach (var l in g.Loot) Put(l.Id, l.Is.Sort, l.At, null);
            foreach (var c in g.Chests) if (!c.Gone) chests[c.Id] = new Piece(stage, SplitLook.Shape(c.Open ? "chestopen" : "chest")).Put(Floor(c.At), Quaternion.Euler(0f, 180f - (c.Y < 3 ? 0f : c.X < 10 ? 20f : c.X > 12 ? -20f : 0f), 0f), c.Big ? 1.65f : 1.3f);
            foreach (var b in g.Barrels) barrels[b.Id] = new Piece(stage, SplitLook.Shape("barrel")).Put(Floor(b.At), Quaternion.Euler(0f, (float)b.X * 57f, 0f), 1.05f);
        }

        Vector3 Floor(Spot s) => Floor(s.X, s.Y);
        Vector3 Floor(double x, double y) => SplitBoard.At(x, y, High(x, y));
        void Place(Figure f) => f.At = Floor(f.X, f.Y);

        static Mesh Shape(Sort s, int id)
        {
            if (s != Sort.Hoard) return SplitLook.Shape(s == Sort.Coins ? "coins" : s == Sort.Gem ? "gem" : s == Sort.Crown ? "crown" : "goblet");
            int k = id % 3;
            return SplitLook.Kept("hoard+" + k, () =>
            {
                var c = new Clay();
                c.Add(SplitLook.Painted("hoard"), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * 0.8f));
                SplitBoard.Heap(c, 80, 0.86f, 0.32f, k + 11, Vector3.zero);
                c.Add(SplitLook.Painted(k == 0 ? "goblet" : k == 1 ? "crown" : "gem"), Matrix4x4.TRS(new Vector3(0.2f, 0.27f, -0.1f), Quaternion.Euler(-40f, id * 57f, 23f), Vector3.one));
                return c.Form;
            });
        }

        /// <summary>Something worth having lies there from now on, and flies there from somewhere.</summary>
        void Put(int id, Sort s, Spot where, Vector3? from)
        {
            var l = new Lying { Sort = s, At = Floor(where), Turn = id * 97f, Spin = s == Sort.Crown || s == Sort.Gem ? 34f : 0f };
            l.Body = new Piece(stage, Shape(s, id)).Put(l.At, Quaternion.Euler(0f, l.Turn, 0f), s == Sort.Crown ? 1.7f : s == Sort.Gem ? 1.5f : s == Sort.Goblet ? 1.45f : s == Sort.Coins ? 1.25f : s == Sort.Chest ? 1.25f : 1f);
            loot[id] = l;
            if (from == null) return;
            Vector3 a = from.Value, b = l.At;
            reel.Do(0.4f + Random.value * 0.15f, t => { l.At = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.1f); l.Turn += 6f; });
        }

        // ------------------------------------------------------------ every frame

        /// <summary>Where the camera should go: round the table, how near (1 all of it), and what it looks at. It follows slowly.</summary>
        public float Yaw, Zoom = 1f;
        public Vector2 Middle;
        float atYaw, atZoom = 1.25f;
        Vector2 atMiddle;

        public void Tick(Match m, float dt)
        {
            if (m?.Game != null)
            {
                if (game != m.Game) Start(m.Game);
                if (gaps != m.Gaps) { gaps = m.Gaps; Snap(game); }
            }
            for (int i = SplitBoard.Spare; i < 8; i++) Lamps.Off(i);
            flash = SplitBoard.Spare;
            float s = dt * Speed;
            now += dt;
            reel.Tick(s);
            while (game != null && reel.Idle && read < game.Log.Count) reel.Tell(Play(game.Log[read++]));
            if (CardLeft > 0f && (CardLeft -= dt) <= 0f) Card = 0;

            board.Tick(dt);
            foreach (var f in figures.Values) if (!f.Gone) f.Tick(now);
            foreach (var l in loot.Values)
            {
                l.Turn += l.Spin * dt;
                l.Body.At.localPosition = l.At; l.Body.At.localRotation = Quaternion.Euler(0f, l.Turn, 0f);
                float wide = l.Sort == Sort.Crown ? 2.6f : l.Sort == Sort.Hoard ? 2.4f : 1.5f;
                Fly.Glint(l.At + Vector3.up * 0.25f, wide, SplitLook.Hex(l.Sort == Sort.Gem ? 0xff4a5a : 0xffc24a), 0.13f + 0.05f * Mathf.Sin(now * 3f + l.At.x * 2f));
            }
            foreach (var f in board.Fires) Fly.Glint(f + Vector3.down * 0.6f, 3.4f, SplitLook.Hex(0xff7a20), 0.16f);
            Look(dt);
            Lamps.Send(now);
            Fly.Tick(s);
        }

        void Look(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 4.5f);
            atYaw += Mathf.DeltaAngle(atYaw, Yaw) * k; atZoom += (Zoom - atZoom) * k; atMiddle += (Middle - atMiddle) * k;
            const float pitch = 1f;
            float fit = Mathf.Max(1f, 1.62f / Eye.aspect), far = 32.5f * fit * atZoom, a = atYaw * Mathf.Deg2Rad;
            shake *= Mathf.Exp(-dt * 7f);
            float j = shake * 0.25f;
            // A little lower than the middle, because the bar is down there
            var at = new Vector3(atMiddle.x, 0f, atMiddle.y - 1.75f * fit * atZoom);
            var eye = at + new Vector3(Mathf.Sin(a) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(a) * Mathf.Cos(pitch)) * far;
            Eye.transform.localRotation = Quaternion.LookRotation(at - eye);
            Eye.transform.localPosition = eye + new Vector3(Random.value - 0.5f, Random.value - 0.5f, 0f) * j;
            Eye.farClipPlane = 120f * fit;
            Lamps.Rest(0.75f, 1f, 34f * fit, 62f * fit);
        }

        public void Show(bool on) => root.gameObject.SetActive(on);

        /// <summary>A light that is only there now.</summary>
        void Flash(Vector3 at, float reach, Color c, float power) { if (flash < 8) Lamps.Set(flash++, at, reach, c.linear, power); }

        // ------------------------------------------------------------ what is under the cursor

        public struct Under { public Figure Who; public int Loot, Chest, Barrel; public bool Floor; public Spot Spot; }

        /// <summary>u and v: where in the picture, 0 to 1 from the lower left.</summary>
        public Under At(float u, float v)
        {
            var o = new Under();
            float t = Mathf.Tan(Eye.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var turned = Eye.transform.rotation;
            Vector3 from = Eye.transform.position, way = (turned * new Vector3((u * 2f - 1f) * t * Eye.aspect, (v * 2f - 1f) * t, 1f)).normalized;
            if (way.y > -0.01f) return o;
            // The floor, from the ledges down
            float floor = float.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                float high = k == 0 ? 1.2f : k == 1 ? 0.6f : 0f, far = (high - from.y) / way.y;
                var p = from + way * far;
                double x = p.x + Rules.W / 2.0, y = Rules.H / 2.0 - p.z;
                if (x < 0 || y < 0 || x >= Rules.W || y >= Rules.H || k < 2 && Mathf.Abs(High(x, y) - high) > 0.3f) continue;
                o.Floor = true; o.Spot = new Spot(x, y); floor = far;
                break;
            }
            float best = floor + 1.2f;
            bool Hit(Vector3 foot, float r, float tall)
            {
                // A cylinder: somewhere along the ray it is nearer to the middle than r, and that is between its foot and its top
                float dx = foot.x - from.x, dz = foot.z - from.z, flat = way.x * way.x + way.z * way.z, b = (dx * way.x + dz * way.z) / flat, off = dx * dx + dz * dz - b * b * flat;
                if (off > r * r) return false;
                float half = Mathf.Sqrt((r * r - off) / flat), near = b - half, end = b + half, top = (foot.y + tall - from.y) / way.y, low = (foot.y - from.y) / way.y;
                near = Mathf.Max(near, top); end = Mathf.Min(end, low);
                if (near > end || near >= best) return false;
                best = near;
                return true;
            }
            foreach (var f in figures.Values) if (!f.Gone && f != turn && Hit(f.At, Mathf.Max(0.5f, f.R * 1.05f), f.Hp > 0 ? f.Tall : 0.8f)) { o.Who = f; o.Loot = o.Chest = o.Barrel = 0; }
            foreach (var l in loot) if (Hit(l.Value.At, l.Value.Sort == Sort.Hoard ? 1f : 0.55f, 0.7f)) { o.Who = null; o.Loot = l.Key; o.Chest = o.Barrel = 0; }
            foreach (var c in chests) if (Hit(c.Value.At.localPosition, 0.75f, 1.2f)) { o.Who = null; o.Chest = c.Key; o.Loot = o.Barrel = 0; }
            foreach (var b in barrels) if (Hit(b.Value.At.localPosition, 0.58f, 0.95f)) { o.Who = null; o.Barrel = b.Key; o.Loot = o.Chest = 0; }
            return o;
        }

        /// <summary>Where something is on the HUD, in its units.</summary>
        public Vector2 OnHud(Vector3 p)
        {
            var v = Eye.WorldToViewportPoint(p);
            return new Vector2(v.x * UI.W, (1f - v.y) * 1080f);
        }
    }
}
