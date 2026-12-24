using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>
    /// Everything on screen but the buttons, drawn from a SiegeState: the land, the walls and the rooms between them, and
    /// the camera. Weapons and people are in SiegeEngines.cs, and what a hit looks and sounds like in SiegeFx.cs. Host and
    /// joiner each have their own.
    /// </summary>
    public sealed partial class SiegeView
    {
        public readonly Transform Root;
        public readonly SiegeCamera Camera;
        ArtModel land;
        int map = -1, frame;
        SiegeState now;

        public SiegeView(Transform root)
        {
            Root = root;
            Camera = new SiegeCamera(root);
        }

        public void Update(SiegeState state, float dt)
        {
            now = state;
            if (state.Map < 0) return;
            if (map != state.Map) Settle(state);
            frame++;
            Survey();
            Walls(dt);
            Rooms();
            Banners(dt);
            Engines(dt);
            Men(dt);
            Flyers(dt);
            Fires(dt);
            Happenings();
            Camera.Update(dt);
            Prepare();
        }

        void Settle(SiegeState state)
        {
            map = state.Map;
            shown = Mathf.Max(0, state.MomentCount - 2);
            // The light on everything sculpted comes from SiegeArt.Mood. These are for loose sparks, and cast the shadows.
            Make.Atmosphere(new Color(0.6f, 0.66f, 0.76f), new Color(0.6f, 0.58f, 0.54f), new Color(0.55f, 0.55f, 0.56f), new Color(0.7f, 0.76f, 0.86f), 0.001f);
            Make.Sun(Root, SiegeArt.SunColor(map), 0.9f, SiegeArt.SunAngles(map)).shadowStrength = 1f;
            land = ArtModel.Add(Root, Art.SiegeWorld, map);
            for (int side = 0; side < 2; side++) flags[side] = new Banner(Root, side);
            Queue();
        }

        // ---------------------------------------------------------------- the shape of both castles

        const int W = Field.Columns + 1, H = Field.Rows + 2;
        /// <summary>Walls of each castle by their place: up from a joint, or right from it. 0 none, 1 timber, 2 stone.</summary>
        readonly byte[,,] ups = new byte[2, W, H], floors = new byte[2, W, H], machines = new byte[2, W, H];
        /// <summary>The highest joint of each column.</summary>
        readonly int[,] tops = new int[2, W];

        void Survey()
        {
            System.Array.Clear(ups, 0, ups.Length); System.Array.Clear(floors, 0, floors.Length); System.Array.Clear(tops, 0, tops.Length); System.Array.Clear(machines, 0, machines.Length);
            foreach (var w in now.Walls)
            {
                if (!w.Held) continue;
                byte stuff = (byte)(1 + (int)w.Stuff);
                if (w.Upright) ups[w.Side, w.C0, Mathf.Min(w.R0, w.R1)] = stuff;
                else if (w.Level) floors[w.Side, Mathf.Min(w.C0, w.C1), w.R0] = stuff;
                tops[w.Side, w.C0] = Mathf.Max(tops[w.Side, w.C0], w.R0);
                tops[w.Side, w.C1] = Mathf.Max(tops[w.Side, w.C1], w.R1);
            }
            foreach (var e in now.Engines) if (!e.Falling && e.Column >= 0 && e.Column < W && e.Row >= 0 && e.Row < H) machines[e.Side, e.Column, e.Row] = (byte)(1 + (int)e.Kind);
        }

        /// <summary>Its number for SiegeArt.</summary>
        int Look(in SiegeState.Wall w)
        {
            int n = w.Stuff == Stuff.Stone ? SiegeArt.StoneWall : 0;
            if (w.Health < 0.34f) n |= SiegeArt.Ruined; else if (w.Health < 0.7f) n |= SiegeArt.Cracked;
            int low = Mathf.Min(w.R0, w.R1), left = Mathf.Min(w.C0, w.C1);
            if (w.Upright)
            {
                n |= SiegeArt.Upright;
                if (low == 0) n |= SiegeArt.Foot;
                if (w.Held && tops[w.Side, w.C0] == low + 1 && low + 1 <= Field.Rows) n |= SiegeArt.Crown;
            }
            else if (!w.Level) n |= SiegeArt.Slanting;
            else if (w.Held && tops[w.Side, left] <= w.R0 && tops[w.Side, left + 1] <= w.R0) n |= SiegeArt.Crown;
            return n + w.Id % 3 * SiegeArt.Sort;
        }

        // ---------------------------------------------------------------- walls

        sealed class WallView
        {
            public int Seen, Look = -1;
            public ArtModel Model;
            public Transform Flames;
            public Renderer Warning;
            public Vector2 Middle;
            public Stuff Stuff;
            public float Strain;
        }

        readonly Dictionary<int, WallView> walls = new Dictionary<int, WallView>();
        readonly List<int> gone = new List<int>();

        void Walls(float dt)
        {
            foreach (var w in now.Walls)
            {
                int look = Look(w);
                if (!walls.TryGetValue(w.Id, out var v)) walls[w.Id] = v = new WallView { Model = ArtModel.Add(Root, Art.SiegeWall, look), Look = look, Stuff = w.Stuff };
                v.Seen = frame;
                if (v.Look != look) v.Model.Become(Art.SiegeWall, v.Look = look);
                v.Middle = w.Middle;

                Vector2 a = w.A, b = w.B;
                bool flip = w.Upright ? w.R0 > w.R1 : (w.C0 > w.C1) != (w.Side == 1); // from the bottom up, or from left to right on screen
                if (flip) (a, b) = (b, a);
                var d = b - a;
                float length = d.magnitude, full = w.Upright || w.Level ? Field.Cell : Field.Cell * 1.41421f;
                float grown = w.Built >= 1f ? 1f : Mathf.Lerp(0.12f, 1f, w.Built * w.Built * (3f - 2f * w.Built));
                var t = v.Model.transform;
                t.localPosition = a;
                t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - (w.Upright ? 90f : 0f));
                float along = length / full; // what's being built rises: a post from the ground, a floor from its beams
                t.localScale = w.Upright ? new Vector3(1f, along * grown, 1f) : new Vector3(along, grown, 1f);

                Strain(v, w, a, b, dt);
                Burning(v, w, a, b);
            }
            Sweep(walls, v => v.Seen, v => { Object.Destroy(v.Model.gameObject); if (v.Flames != null) Object.Destroy(v.Flames.gameObject); if (v.Warning != null) Object.Destroy(v.Warning.gameObject); });
        }

        /// <summary>Drops the views of whatever is no longer there.</summary>
        void Sweep<T>(Dictionary<int, T> views, System.Func<T, int> seen, System.Action<T> drop)
        {
            gone.Clear();
            foreach (var pair in views) if (seen(pair.Value) != frame) gone.Add(pair.Key);
            foreach (int id in gone) { drop(views[id]); views.Remove(id); }
        }

        /// <summary>A wall that is close to giving way glows yellow, then red.</summary>
        void Strain(WallView v, in SiegeState.Wall w, Vector2 a, Vector2 b, float dt)
        {
            v.Strain = Mathf.MoveTowards(v.Strain, w.Held ? w.Strain : 0f, dt * 3f);
            float k = Mathf.InverseLerp(0.62f, 1f, v.Strain);
            if (k <= 0f) { if (v.Warning != null) v.Warning.enabled = false; return; }
            if (v.Warning == null) v.Warning = Make.Glow(PrimitiveType.Cube, Root, Vector3.zero, Vector3.one, Color.clear, "Strain").GetComponent<Renderer>();
            v.Warning.enabled = true;
            float pulse = 0.75f + 0.25f * Mathf.Sin(now.Time * Mathf.Lerp(4f, 14f, k));
            v.Warning.transform.localPosition = (Vector3)((a + b) / 2f) + Vector3.back * (SiegeArt.Deep + 0.16f);
            v.Warning.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            v.Warning.transform.localScale = new Vector3((b - a).magnitude * 0.94f, 0.34f, 0.01f);
            v.Warning.material.color = UI.Alpha(Color.Lerp(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.15f, 0.08f), k), Mathf.Lerp(0.15f, 0.62f, k) * pulse);
        }

        void Burning(WallView v, in SiegeState.Wall w, Vector2 a, Vector2 b)
        {
            if (w.Fire <= 0.01f) { if (v.Flames != null) v.Flames.gameObject.SetActive(false); return; }
            if (v.Flames == null) v.Flames = Flames(3);
            v.Flames.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                float t = 0.2f + 0.3f * i, k = Mathf.Lerp(0.8f, 1.7f, w.Fire) * (0.85f + 0.25f * Mathf.PerlinNoise(now.Time * 3f, w.Id * 0.7f + i));
                var f = v.Flames.GetChild(i);
                f.localPosition = (Vector3)Vector2.Lerp(a, b, t) + new Vector3(0f, k * 0.42f, i % 2 == 0 ? -SiegeArt.Deep - 0.2f : -0.2f);
                f.localScale = new Vector3(k * 0.9f, k * 1.25f, k);
            }
            if (Random.value < Time.deltaTime * 1.6f) ArtFx.Smoke(Root, (Vector3)Vector2.Lerp(a, b, Random.value) + new Vector3(0f, 1f, -0.4f), new Vector3(now.Wind * 0.8f, 2.4f, 0f), 0.7f, 2.6f, 2.4f, new Color(0.13f, 0.12f, 0.12f, 0.5f));
        }

        Transform Flames(int count)
        {
            var t = new GameObject("Flames").transform;
            t.SetParent(Root, false);
            for (int i = 0; i < count; i++) ArtModel.Add(t, Art.Glow, 1).Tint = new Color(1f, 0.92f, 0.85f, 1f);
            return t;
        }

        // ---------------------------------------------------------------- rooms

        readonly ArtModel[,,] rooms = new ArtModel[2, Field.Columns, Field.Rows];

        /// <summary>Between two walls there is a back wall, with things on it.</summary>
        void Rooms()
        {
            for (int side = 0; side < 2; side++)
                for (int c = 0; c < Field.Columns; c++)
                    for (int r = 0; r < Field.Rows; r++)
                    {
                        byte left = ups[side, c, r], right = ups[side, c + 1, r];
                        bool there = left > 0 && right > 0 && (r == 0 || floors[side, c, r] > 0) && floors[side, c, r + 1] > 0;
                        var m = rooms[side, c, r];
                        if (!there) { if (m != null && m.gameObject.activeSelf) m.gameObject.SetActive(false); continue; }
                        int sort = (c * 5 + r * 3 + side) % 6;
                        if (machines[side, c, r] == 1) sort = 0; // the king has his banner
                        int look = (left + right >= 4 || left + right == 3 && r == 0 ? SiegeArt.StoneRoom : 0) | (side == 1 ? SiegeArt.RoomSide : 0) | sort * SiegeArt.RoomSort;
                        if (m == null) rooms[side, c, r] = m = ArtModel.Add(Root, Art.SiegeRoom, look, new Vector3(Mathf.Min(Field.X(side, c), Field.X(side, c + 1)), r * Field.Cell, 0f));
                        if (m.Which != look) m.Become(Art.SiegeRoom, look);
                        if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
                    }
        }

        // ---------------------------------------------------------------- flags

        sealed class Banner
        {
            public readonly Transform Pole, Cloth;
            public Banner(Transform root, int side)
            {
                Pole = ArtModel.Add(root, Art.SiegePart, SiegeArt.Of(SiegeArt.EnginePart.FlagPole, side)).transform;
                Cloth = ArtModel.Add(Pole, Art.SiegePart, SiegeArt.Of(SiegeArt.EnginePart.Flag, side), new Vector3(0f, 2.12f, 0f)).transform;
            }
        }
        readonly Banner[] flags = new Banner[2];
        float blowing = 1f;

        /// <summary>One on the highest point of each castle, for as long as there is a castle. It shows the wind.</summary>
        void Banners(float dt)
        {
            blowing = Mathf.MoveTowards(blowing, now.Wind >= 0f ? 1f : -1f, dt * 1.5f);
            for (int side = 0; side < 2; side++)
            {
                int best = -1;
                for (int c = 0; c < W; c++) if (tops[side, c] > 0 && (best < 0 || tops[side, c] > tops[side, best])) best = c;
                bool up = best >= 0 && now.King(side) > 0f;
                flags[side].Pole.gameObject.SetActive(up);
                if (!up) continue;
                flags[side].Pole.localPosition = new Vector3(Field.X(side, best), tops[side, best] * Field.Cell + 0.3f, SiegeArt.Deep - 0.2f);
                flags[side].Cloth.localRotation = Quaternion.Euler(0f, 90f - 90f * blowing, 0f);
            }
        }

        // ---------------------------------------------------------------- ahead of time

        // What will be needed later in the battle, sculpted a piece at a time during the truce.
        readonly Queue<(Art, int)> later = new Queue<(Art, int)>();

        void Queue()
        {
            for (int side = 0; side < 2; side++)
            {
                foreach (SiegeArt.EnginePart p in System.Enum.GetValues(typeof(SiegeArt.EnginePart))) later.Enqueue((Art.SiegePart, SiegeArt.Of(p, side)));
                foreach (SiegeArt.ManPart p in System.Enum.GetValues(typeof(SiegeArt.ManPart))) later.Enqueue((Art.SiegeMan, SiegeArt.Of(p, side)));
            }
            for (int i = 0; i < 5; i++) later.Enqueue((Art.SiegeShot, i));
            foreach (int hurt in new[] { 0, SiegeArt.Cracked, SiegeArt.Ruined })
                for (int sort = 0; sort < 3; sort++)
                    for (int stuff = 0; stuff < 2; stuff++)
                        foreach (int way in new[] { 0, SiegeArt.Crown, SiegeArt.Slanting, SiegeArt.Upright, SiegeArt.Upright | SiegeArt.Crown, SiegeArt.Upright | SiegeArt.Foot })
                            later.Enqueue((Art.SiegeWall, stuff | way | hurt | sort * SiegeArt.Sort));
        }

        void Prepare()
        {
            if (later.Count == 0 || frame % 2 == 0) return;
            var (art, which) = later.Dequeue();
            ArtModel.Prepare(art, which);
        }
    }

    /// <summary>
    /// Looks at the field from the side, from far away with a long lens, so that it's nearly flat but near and far still
    /// slide past each other.
    /// </summary>
    public sealed class SiegeCamera
    {
        const float Lens = 25f, Tilt = 4.5f;
        /// <summary>Metres across the screen, at least.</summary>
        public const float Closest = 26f, Whole = 100f;

        public readonly UnityEngine.Camera Eye;
        /// <summary>What it is on its way to: the middle of the picture, and how many metres wide that is.</summary>
        public Vector2 Focus;
        public float Wide;
        Vector2 at;
        float width, shake;

        public SiegeCamera(Transform root)
        {
            Eye = Make.Cam(root, "Eye", new Color(0.7f, 0.76f, 0.86f));
            Eye.orthographic = false;
            Eye.fieldOfView = Lens;
            Eye.nearClipPlane = 5f;
            Eye.farClipPlane = 1200f;
            var fx = Eye.GetComponent<PostFx>();
            if (fx != null) { fx.Set(0.42f, 0.95f, 0.24f, 1.12f, 0.14f); fx.Occlusion = 0.7f; }
            All();
            Jump();
        }

        float Aspect => Mathf.Max(0.5f, Eye.aspect);
        /// <summary>The whole field fits at this width, also on a narrow screen.</summary>
        float Widest => Mathf.Max(Whole, 44f * Aspect);
        public bool SeesAll => Wide > Widest * 0.86f;

        /// <summary>The whole field.</summary>
        public void All() { Wide = Widest; Focus = Vector2.zero; Keep(); }

        /// <summary>One side's castle.</summary>
        public void Home(int side) { Wide = Mathf.Min(Widest, 58f); Focus = new Vector2(-Field.Way(side) * 30f, 0f); Keep(); }

        public void Jump() { at = Focus; width = Wide; }
        public void Shake(float by) => shake = Mathf.Min(1.2f, shake + by);

        /// <summary>Closer or further, while this point stays where it is on screen.</summary>
        public void Zoom(float by, Vector2 around)
        {
            float to = Mathf.Clamp(Wide * Mathf.Pow(0.86f, by), Closest, Widest);
            Focus = around + (Focus - around) * (to / Wide);
            Wide = to;
            Keep();
        }

        public void Pan(Vector2 by) { Focus += by; Keep(); }

        /// <summary>Never past the ends of the field. The buttons are at the bottom, so the ground stays above them.</summary>
        void Keep()
        {
            float tall = Wide / Aspect, side = Mathf.Max(0f, (Widest + 14f - Wide) / 2f);
            Focus.x = Mathf.Clamp(Focus.x, -side, side);
            float low = tall * 0.27f;
            Focus.y = Mathf.Clamp(Focus.y, low, Mathf.Max(low, 36f - tall * 0.3f));
        }

        public void Update(float dt)
        {
            Keep();
            float k = 1f - Mathf.Exp(-9f * dt);
            at = Vector2.Lerp(at, Focus, k);
            width = Mathf.Lerp(width, Wide, k);
            shake = Mathf.Max(0f, shake - dt * (0.6f + shake * 2f));
            float away = width / Aspect / 2f / Mathf.Tan(Lens / 2f * Mathf.Deg2Rad), t = Time.time * 23f;
            var turn = Quaternion.Euler(Tilt, 0f, 0f);
            var off = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * shake * width * 0.022f;
            Eye.transform.localPosition = (Vector3)at + turn * Vector3.back * away + off;
            Eye.transform.localRotation = turn;
        }

        /// <summary>From the middle of the screen in screen heights (see Controls.Pointer) to the field, at the front of the castles.</summary>
        public Vector2 ToField(Vector2 screen)
        {
            var ray = Eye.ViewportPointToRay(new Vector3(screen.x / Aspect + 0.5f, screen.y + 0.5f, 0f));
            float t = (-SiegeArt.Deep - ray.origin.z) / ray.direction.z;
            return ray.origin + ray.direction * t;
        }

        /// <summary>From the field to the virtual screen that UI draws on.</summary>
        public Vector2 ToScreen(Vector2 field, float z = -SiegeArt.Deep)
        {
            var v = Eye.WorldToViewportPoint(Eye.transform.parent.TransformPoint(new Vector3(field.x, field.y, z)));
            return new Vector2(v.x * UI.W, (1f - v.y) * UI.H);
        }

        /// <summary>UI units to a metre.</summary>
        public float Scale => UI.W / width;
    }
}
