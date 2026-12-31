using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SprayFilming
{
    /// <summary>Somebody in a shot: where they go, what they point at and when they spray. All of it depends on the time and nothing else.</summary>
    sealed class Actor
    {
        public readonly int Who;
        /// <summary>What the can points at.</summary>
        public Func<float, Vector3> Aim = _ => Vector3.zero;
        public Func<float, bool> On = _ => true;
        /// <summary>How far paint spreads round the block that is hit. 0: just that one.</summary>
        public float Spread = 1.05f;
        /// <summary>Leaning to a side, a flip, and which way to face if not where they go.</summary>
        public Func<float, float> Roll = _ => 0f, Turn = _ => 0f, Face;
        readonly List<(float t, Vector3 at, char how)> keys = new List<(float, Vector3, char)>();
        float[] stride;

        public Actor(int who) { Who = who; }

        /// <summary>how: r run there, j jump there, b jump high.</summary>
        public Actor Go(float t, float x, float y, float z, char how = 'r') { keys.Add((t, new Vector3(x, y, z), how)); return this; }

        public Vector3 At(float t)
        {
            int i = 0; while (i + 1 < keys.Count && keys[i + 1].t <= t) i++;
            if (i + 1 >= keys.Count || t <= keys[0].t) return t <= keys[0].t ? keys[0].at : keys[i].at;
            float k = (t - keys[i].t) / (keys[i + 1].t - keys[i].t), long_ = keys[i + 1].t - keys[i].t;
            var p = Vector3.Lerp(keys[i].at, keys[i + 1].at, k);
            if (keys[i + 1].how != 'r') p.y += (keys[i + 1].how == 'b' ? 24f : 13f) * k * (1f - k) * long_ * long_ + (keys[i + 1].how == 'b' ? 0.3f : 0.5f) * 4f * k * (1f - k);
            return p;
        }

        float Air(float t)
        {
            for (int i = 0; i + 1 < keys.Count; i++)
                if (keys[i + 1].how != 'r' && t > keys[i].t && t < keys[i + 1].t) return Mathf.Clamp01(Mathf.Min(t - keys[i].t, keys[i + 1].t - t) / 0.07f);
            return 0f;
        }

        float Dip(float t)
        {
            float most = 0f;
            for (int i = 1; i < keys.Count; i++) if (keys[i].how != 'r' && t >= keys[i].t) most = Mathf.Max(most, Mathf.Exp(-(t - keys[i].t) * 9f));
            return most;
        }

        public Figure.Pose Pose(float t)
        {
            var way = (At(t + 0.03f) - At(t - 0.03f)) * (1f / 0.06f); way.y = 0f;
            float speed = way.magnitude;
            if (stride == null)
            {
                stride = new float[1000]; float sum = Who * 1.3f;
                for (int i = 0; i < 1000; i++) { var a = At(i * 0.01f - 1f); var b = At(i * 0.01f - 0.99f); a.y = b.y; sum += (b - a).magnitude * 1.7f; stride[i] = sum; }
            }
            var feet = At(t); var aim = Aim(t) - (feet + Vector3.up * 1.3f);
            float to = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, yaw = Face != null ? Face(t) : Mathf.LerpAngle(to, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Clamp01((speed - 0.5f) / 3f));
            return new Figure.Pose { Feet = feet, Aim = aim, Yaw = yaw, Stride = stride[Mathf.Clamp((int)((t + 1f) * 100f), 0, 999)], Run = Mathf.Clamp01(speed / 7f) * (1f - Air(t)), Air = Air(t), Dip = Dip(t), Roll = Roll(t), Turn = Turn(t), Sprays = On(t) };
        }

        /// <summary>To and fro over a wall or a floor: from corner a, along u, a row further along v each time.</summary>
        public static Func<float, Vector3> Sweep(Vector3 a, Vector3 u, Vector3 v, int rows, float seconds) => t =>
        {
            float k = Mathf.Clamp01(t / seconds) * rows; int row = Math.Min((int)k, rows - 1); k -= row;
            k = Mathf.SmoothStep(0f, 1f, k) * 0.5f + k * 0.5f;
            return a + u * (row % 2 == 0 ? k : 1f - k) + v * (rows == 1 ? 0f : (row + 0.12f * Mathf.Sin(k * 3f)) / (rows - 1));
        };
    }

    struct Look { public Vector3 Eye, To; public float Fov, Roll; public Look(Vector3 eye, Vector3 to, float fov = 62f, float roll = 0f) { Eye = eye; To = to; Fov = fov; Roll = roll; } }

    sealed class Shot
    {
        public string Name;
        public float Beats, From, Long; // From and Long in seconds
        /// <summary>How much of the town has been painted before this.</summary>
        public float Painted;
        /// <summary>What is painted on top of that, for this shot.</summary>
        public Action<Reel> Ready = _ => { };
        public Actor[] Cast = new Actor[0];
        public Func<float, Look> Eye;
        /// <summary>How hard the camera shakes, and how much it smears.</summary>
        public float Shake = 1f, Rush = 0.25f, Bright = 1.7f;
    }

    /// <summary>What the film needs made before it runs: the town, what is painted as each shot begins, and the words. No scene objects: made away from the main thread.</summary>
    sealed class Reel
    {
        public readonly SprayMap Map;
        public readonly Letters Words = new Letters();
        public readonly Color32[] Written;
        /// <summary>All of the town's cells: with no paint, as each shot begins, and at the end.</summary>
        public readonly byte[] Bare, Done;
        public readonly byte[][] Begins;

        readonly VoxelGrid grid = new VoxelGrid(SprayMap.Size, SprayMap.Tall, SprayMap.Size); // to paint on

        public Reel()
        {
            Map = SprayMap.Build(SpraySite.Rooftops, 5); // the one the film was made for
            for (int x = 19; x <= 23; x++) Map.Grid.Set(x, 9, 16, Block.Air); // a low wall that would stand in front of the tower's long one
            for (int y = 6; y <= 7; y++) Map.Grid.Set(9, y, 5, Block.Air); // and a box in front of the first bridge
            Bare = (byte[])Map.Grid.Cells.Clone();
            Begins = new byte[SprayFilm.Shots.Count][];
            for (int i = 0; i < Begins.Length; i++)
            {
                var shot = SprayFilm.Shots[i];
                Bare.CopyTo(grid.Cells, 0);
                if (shot.Painted > 0f) Town(shot.Painted, 0.55f);
                shot.Ready(this);
                Begins[i] = (byte[])grid.Cells.Clone();
            }
            Bare.CopyTo(grid.Cells, 0);
            Town(1f, 0.8f);
            Done = (byte[])grid.Cells.Clone();
            Written = Words.Picture();
        }

        public static float Hash(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + s * 1274126177); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xFFFF) / 65535f; } }
        public static float Cloud(float x, float y, float z, int s)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z); float fx = x - ix, fy = y - iy, fz = z - iz, sum = 0f;
            for (int k = 0; k < 8; k++) sum += Hash(ix + (k & 1), iy + (k >> 1 & 1), iz + (k >> 2), s) * ((k & 1) == 1 ? fx : 1f - fx) * ((k >> 1 & 1) == 1 ? fy : 1f - fy) * ((k >> 2) == 1 ? fz : 1f - fz);
            return sum;
        }

        /// <summary>As if the two had been at it for a while: patches that grow from where each began. much: 0 none, 1 everything.</summary>
        void Town(float much, float mixed)
        {
            for (int y = 0; y < grid.H; y++) for (int z = 0; z < grid.D; z++) for (int x = 0; x < grid.W; x++)
            {
                int i = grid.Index(x, y, z);
                if (!grid.Paintable(i)) continue;
                float side = (x + z) / (float)(grid.W + grid.D) - 0.5f; // below 0: nearer to where red begins
                int who = side + (Cloud(x * 0.21f, y * 0.21f, z * 0.21f, 3) - 0.5f) * mixed * 1.5f + (Cloud(x * 0.55f, y * 0.55f, z * 0.55f, 4) - 0.5f) * mixed * 0.35f < 0f ? 0 : 1;
                float home = who == 0 ? side + 0.5f : 0.5f - side; // how far from its own corner
                float when = 0.48f * home * 1.6f + 0.52f * Mathf.InverseLerp(0.16f, 0.84f, Cloud(x * 0.42f, y * 0.42f, z * 0.42f, 7)) + 0.12f * (Hash(x, y, z, 9) - 0.5f);
                if (much >= 1f || when < much * 1.02f - 0.06f) grid.Paint(i, who);
            }
        }

        /// <summary>All of a box, corners included, to one of them. -1: nobody.</summary>
        public void Box(int x0, int y0, int z0, int x1, int y1, int z1, int who)
        {
            for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                if (!grid.Inside(x, y, z)) continue;
                int i = grid.Index(x, y, z);
                if (who < 0) grid.Cells[i] = Bare[i]; else grid.Paint(i, who);
            }
        }
    }

    /// <summary>The town and its paint, and everything that is put in front of the camera. Make it on the main thread.</summary>
    sealed class Stage
    {
        /// <summary>Nothing of the round's is on it, and nobody but the film's camera sees it.</summary>
        public const int Layer = 29;
        /// <summary>The shots are framed for a screen this wide.</summary>
        const float Framed = 16f / 9f;

        public readonly Camera Eye;
        public readonly Shapes Shapes = new Shapes();
        public readonly Mist Mist = new Mist();
        readonly VoxelGrid grid;
        readonly VoxelView town;
        readonly PostFx post;
        readonly SprayNight.Palette night = SprayNight.Of(SpraySite.Rooftops);
        readonly Material body, haze, letters, dark;
        readonly List<Material> lit = new List<Material>();
        readonly List<Object> made = new List<Object>(); // Unity won't clean these up by itself
        readonly Mesh bodies, mist, title, veil;
        readonly GameObject titleSheet, veilSheet;
        /// <summary>Every spray that hit something, in this shot.</summary>
        readonly List<(float t, int who, Vector3 at, Vector3 normal, int was)> hits = new List<(float, int, Vector3, Vector3, int)>();

        static readonly int low = Shader.PropertyToID("_SprayLow"), high = Shader.PropertyToID("_SprayHigh"), edge = Shader.PropertyToID("_SprayEdge"), floor = Shader.PropertyToID("_SprayFloor"),
            studio = Shader.PropertyToID("_Studio"), fill = Shader.PropertyToID("_Fill"), now = Shader.PropertyToID("_Now");

        public Stage(Transform root, Reel reel)
        {
            grid = reel.Map.Grid;
            reel.Bare.CopyTo(grid.Cells, 0); // it has been painted, if the film ran before
            town = new GameObject("City").AddComponent<VoxelView>();
            town.transform.SetParent(root, false);
            town.Show(grid, reel.Map.Site, true);
            var moon = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-night.Moon).eulerAngles);
            moon.cullingMask = 1 << Layer;

            Eye = Make.Cam(root, "Film camera", night.Air);
            Eye.depth = 5f;
            Eye.nearClipPlane = 0.08f;
            Eye.farClipPlane = 1200f;
            Eye.cullingMask = 1 << Layer;
            post = Eye.GetComponent<PostFx>();

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (!lit.Contains(r.sharedMaterial)) lit.Add(r.sharedMaterial);

            Mesh Empty(string name) { var m = new Mesh { name = name }; m.MarkDynamic(); made.Add(m); return m; }
            Material Own(string name, int queue)
            {
                var m = SprayNight.Look(name, reel.Map.Site);
                m.renderQueue = queue;
                town.Light(m);
                made.Add(m);
                return m;
            }
            GameObject Put(string name, Mesh mesh, Material m, bool casts)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.receiveShadows = casts;
                r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }
            Put("Bodies", bodies = Empty("Film bodies"), body = Own("FilmBody", 2000), true);
            veilSheet = Put("Veil", veil = Empty("Film veil"), dark = Own("FilmMist", 3005), false);
            titleSheet = Put("Title", title = Empty("Film title"), letters = Own("FilmTitle", 3010), false);
            Put("Mist", mist = Empty("Film mist"), haze = Own("FilmMist", 3020), false);
            var written = new Texture2D(Letters.W, Letters.H, TextureFormat.RGBA32, false, true) { name = "Film letters", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            written.SetPixels32(reel.Written);
            written.Apply(false, true);
            made.Add(written);
            letters.SetTexture("_Letters", written);

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        }

        public void Drop()
        {
            foreach (var o in made) Object.Destroy(o);
            made.Clear();
        }

        // ---------------------------------------------------------------- paint

        /// <summary>What is painted as a shot begins. Only what differs is done anew: between two shots that isn't much.</summary>
        public void Begin(byte[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
                if (grid.Cells[i] != cells[i]) { grid.Cells[i] = cells[i]; town.Repaint(i); }
            hits.Clear();
        }

        /// <summary>One moment of somebody spraying.</summary>
        public void Spray(Actor a, float t)
        {
            if (!a.On(t)) return;
            var from = a.At(t) + Vector3.up * 1.45f;
            if (!grid.Raycast(from, a.Aim(t) - from, 9f, out var hit)) return;
            int was = grid.Owner(hit.Index);
            bool any = false;
            int r = Mathf.CeilToInt(a.Spread);
            for (int dy = -r; dy <= r; dy++) for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
            {
                int x = hit.X + dx, y = hit.Y + dy, z = hit.Z + dz;
                if (Mathf.Abs(dx * hit.Normal.x + dy * hit.Normal.y + dz * hit.Normal.z) > 0.5f || (dx * dx + dy * dy + dz * dz) > a.Spread * a.Spread + 0.01f || !grid.Inside(x, y, z)) continue;
                if (dx * dx + dy * dy + dz * dz > 0 && (new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) + hit.Normal * 0.5f - hit.Point).magnitude > a.Spread) continue;
                if (grid.Solid(x + (int)hit.Normal.x, y + (int)hit.Normal.y, z + (int)hit.Normal.z)) continue;
                int i = grid.Index(x, y, z);
                if (grid.Paint(i, a.Who)) { town.Repaint(i); any = true; }
            }
            hits.Add((t, a.Who, hit.Point, hit.Normal, any ? was : -2));
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>0 to 1: always the same for the same two numbers.</summary>
        public static float Luck(int k, int s) => Reel.Hash(k, s, 17, 5);
        static Vector3 Any(int k, int s) => new Vector3(Luck(k, s) - 0.5f, Luck(k, s + 1) - 0.5f, Luck(k, s + 2) - 0.5f) * 2f;

        /// <summary>Everyone in a shot, and the paint that is in the air.</summary>
        public void Play(Shot shot, float t)
        {
            foreach (var a in shot.Cast)
            {
                var pose = a.Pose(t);
                var nozzle = Figure.Build(Shapes, a.Who, pose);
                // Their shadow, on whatever is below.
                if (grid.Raycast(pose.Feet + Vector3.up * 0.4f, Vector3.down, 6f, out var under)) Mist.Shade(under.Point + Vector3.up * 0.015f, 0.62f, 0.62f * Mathf.Clamp01(1f - (under.Distance - 0.4f) * 0.25f));
                if (!pose.Sprays) continue;
                Color paint = SprayNight.Paint[a.Who], hot = SprayNight.Hot[a.Who], pale = SprayNight.Neon[a.Who];
                var to = a.Aim(t); var from = pose.Feet + Vector3.up * 1.45f;
                to = grid.Raycast(from, to - from, 9f, out var hit) ? hit.Point + hit.Normal * 0.03f : from + (to - from).normalized * 5f;
                float far = (to - nozzle).magnitude;
                Mist.Cone(nozzle, to, Mathf.Max(0.22f, far * 0.15f), Color.Lerp(paint, pale, 0.3f), 1f, 1.5f);
                Mist.Cone(nozzle, nozzle + (to - nozzle) * 0.6f, far * 0.05f, Color.Lerp(pale, Color.white, 0.4f), 1f, 1.3f);
                Mist.Dot(nozzle, 0.22f, hot, 0.7f, 0f, 1.3f);
                Mist.Dot(to, 1.05f, paint, 0.55f, 0f, 1.2f);
                int now = (int)(t * 260f);
                for (int k = now - 42; k <= now; k++)
                {
                    float age = t - k / 260f, life = 0.16f; if (age < 0f || age > life) continue;
                    var end = to + Any(k, 3) * (far * 0.10f); float u = age / life;
                    var p = Vector3.Lerp(nozzle, end, u);
                    Mist.Streak(p, (end - nozzle) * 0.045f, 0.016f + 0.022f * Luck(k, 8), Color.Lerp(paint, pale, Luck(k, 9)), 0.95f, 1.15f);
                }
            }
            // What splashes off.
            for (int n = 0; n < hits.Count; n++)
            {
                var h = hits[n]; float age = t - h.t; if (age < 0f || age > 0.55f) continue;
                bool taken = h.was >= 0 && h.was != h.who, fresh = h.was != -2;
                if (fresh) Mist.Dot(h.at + h.normal * 0.05f, 1.5f + age * 2f, SprayNight.Paint[h.who], 0.85f * Mathf.Exp(-age * 13f), 0f, 1.5f);
                int drops = taken ? 16 : fresh ? 10 : 3;
                for (int k = 0; k < drops; k++)
                {
                    int id = n * 31 + k; float life = 0.25f + 0.3f * Luck(id, 1); if (age > life) continue;
                    var v = (h.normal * (0.8f + 1.4f * Luck(id, 2)) + Any(id, 4) * 1.1f) * (taken ? 3.0f : 2.2f); 
                    var p = h.at + h.normal * 0.04f + v * age + Vector3.down * (5f * age * age);
                    var c = taken && k % 2 == 0 ? SprayNight.Paint[h.was] : Color.Lerp(SprayNight.Paint[h.who], SprayNight.Neon[h.who], Luck(id, 7));
                    Mist.Streak(p, (v + Vector3.down * (10f * age)) * 0.022f, (0.025f + 0.045f * Luck(id, 6)) * (1f - age / life), c, 1f, 1.2f);
                }
            }
        }

        /// <summary>Nothing over the picture yet.</summary>
        public void Clear()
        {
            titleSheet.SetActive(false);
            veilSheet.SetActive(false);
            body.SetVector(studio, Vector4.zero);
            body.SetVector(fill, Vector4.zero);
        }

        /// <summary>Everything as this one picture has it. bright, edges, below: how much of the night's light there is, of the neon, and of what lies under the town.</summary>
        public void Shoot(Look look, float time, float shake, float rush, float bright, float edges, float fringe = 0f, float bloom = 0.25f, float below = 1f)
        {
            float N(int s, float f) => (Reel.Cloud(time * f, s * 3.7f, 0.5f, 21) - 0.5f) * 2f;
            var ahead = (look.To - look.Eye).normalized;
            var up = Mathf.Abs(ahead.y) > 0.98f ? Vector3.forward : Vector3.up;
            var turn = Quaternion.LookRotation(ahead, up) * Quaternion.Euler(N(1, 7f) * 0.7f * shake, N(2, 6f) * 0.7f * shake, look.Roll + N(3, 5f) * 0.9f * shake);
            Eye.transform.SetPositionAndRotation(look.Eye, turn);
            float fov = look.Fov, aspect = Eye.aspect;
            if (aspect < Framed) fov = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f) * Framed / aspect) * Mathf.Rad2Deg; // a narrower screen sees more
            Eye.fieldOfView = fov;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            post.Set(linear ? bloom * 1.6f : bloom, linear ? 0.35f : 0.62f, 0.24f, 1.38f, 0.14f);
            post.Rush = rush; post.Fringe = fringe; post.Grain = 0.25f;
            foreach (var m in lit)
            {
                m.SetVector(low, Times(night.Low, bright)); m.SetVector(high, Times(night.High, bright));
                m.SetVector(edge, Times(night.Edge, edges)); m.SetVector(floor, Times(night.Floor, below));
            }
            body.SetVector(low, night.Low * 1.6f); body.SetVector(high, night.High * 1.6f);
            Mist.Eye = look.Eye; Mist.Right = turn * Vector3.right; Mist.Up = turn * Vector3.up;
            Shapes.Fill(bodies); Mist.Fill(mist);
            town.Send();
        }

        /// <summary>The colour alone: the last number is for something else.</summary>
        static Vector4 Times(Vector4 c, float by) => new Vector4(c.x * by, c.y * by, c.z * by, c.w);

        /// <summary>Two lamps for the cans over the town: towards each of them.</summary>
        public void Lamps(Vector3 one, Vector3 other) { body.SetVector(studio, new Vector4(one.x, one.y, one.z, 1f)); body.SetVector(fill, new Vector4(other.x, other.y, other.z, 0f)); }

        /// <summary>The words, on a sheet before the camera: its middle, and its edges from there.</summary>
        public void Title(Vector3 mid, Vector3 right, Vector3 up, Vector4 how)
        {
            titleSheet.SetActive(true);
            Lay(title, mid, right, up);
            title.SetUVs(0, corners);
            title.RecalculateBounds();
            letters.SetVector(now, how);
        }

        /// <summary>Dark over the town, behind the words. much: 0 to 1.</summary>
        public void Veil(Vector3 mid, Vector3 right, Vector3 up, float much)
        {
            if (much <= 0.002f) return;
            veilSheet.SetActive(true);
            Lay(veil, mid, right, up);
            Color32 c = new Color(0f, 0f, 0f, Mathf.Clamp01(much));
            veil.SetColors(new[] { c, c, c, c });
            veil.SetUVs(0, middle);
            veil.RecalculateBounds();
        }

        static readonly Vector4[] corners = { new Vector4(0, 0, 0, 0), new Vector4(1, 0, 0, 0), new Vector4(1, 1, 0, 0), new Vector4(0, 1, 0, 0) };
        static readonly Vector4[] middle = Enumerable.Repeat(new Vector4(0.5f, 0.5f, 3f, 1f), 4).ToArray(); // see FilmMist.shader: a shadow, where it's darkest

        static void Lay(Mesh sheet, Vector3 mid, Vector3 right, Vector3 up)
        {
            sheet.Clear();
            sheet.SetVertices(new[] { mid - right - up, mid + right - up, mid + right + up, mid - right + up });
            sheet.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        }
    }
}
