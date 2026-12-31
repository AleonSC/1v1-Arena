using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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

    public Player.Pose Pose(float t)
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
        return new Player.Pose { Feet = feet, Aim = aim, Yaw = yaw, Stride = stride[Mathf.Clamp((int)((t + 1f) * 100f), 0, 999)], Run = Mathf.Clamp01(speed / 7f) * (1f - Air(t)), Air = Air(t), Dip = Dip(t), Roll = Roll(t), Turn = Turn(t), Sprays = On(t) };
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
    public Action<Stage> Ready = _ => { };
    public Actor[] Cast = new Actor[0];
    public Func<float, Look> Eye;
    /// <summary>How hard the camera shakes, and how much it smears.</summary>
    public float Shake = 1f, Rush = 0.25f, Bright = 1.7f;
}

/// <summary>The town and its paint, and everything that is put in front of the camera.</summary>
sealed class Stage
{
    public readonly SprayMap Map;
    readonly VoxelView town;
    readonly Camera eye;
    readonly PostFx post;
    readonly Mesh bodies = new Mesh { name = "Bodies" }, mist = new Mesh { name = "Mist" }, title = new Mesh { name = "Title" }, veil = new Mesh { name = "Veil" };
    readonly Material body, haze, letters, dark;
    readonly GameObject titleSheet, veilSheet;
    readonly Dictionary<Material, Dictionary<string, float[]>> asWas = new Dictionary<Material, Dictionary<string, float[]>>();
    public readonly Shapes Shapes = new Shapes();
    public readonly Mist Mist = new Mist();
    readonly byte[] bare;
    /// <summary>Every spray that hit something, in this shot.</summary>
    public readonly List<(float t, int who, Vector3 at, Vector3 normal, int was)> Hits = new List<(float, int, Vector3, Vector3, int)>();

    public Stage(Texture2D words)
    {
        Map = SprayMap.Build(SpraySite.Rooftops, 5);
        for (int x = 19; x <= 23; x++) Map.Grid.Set(x, 9, 16, Block.Air); // a low wall that would stand in front of the tower's long one
        for (int y = 6; y <= 7; y++) Map.Grid.Set(9, y, 5, Block.Air); // and a box in front of the first bridge
        bare = (byte[])Map.Grid.Cells.Clone();
        town = new GameObject("City").AddComponent<VoxelView>();
        town.Show(Map.Grid, Map.Site);
        new GameObject("Sun").transform.rotation = Quaternion.LookRotation(-SprayNight.Of(Map.Site).Moon);
        eye = new GameObject("Eyes").AddComponent<Camera>();
        eye.nearClipPlane = 0.08f; eye.farClipPlane = 1200f; eye.backgroundColor = SprayNight.Of(Map.Site).Air;
        post = eye.gameObject.AddComponent<PostFx>();
        foreach (var r in GameObject.All.SelectMany(g => g.Parts).OfType<Renderer>())
            if (!asWas.ContainsKey(r.sharedMaterial)) asWas[r.sharedMaterial] = r.sharedMaterial.Values.ToDictionary(p => p.Key, p => (float[])p.Value.Clone());

        Material Own(string name, int queue)
        {
            var m = new Material(new Shader { name = "../../Tools/SprayIntro/" + name }) { name = name, renderQueue = queue };
            var from = SprayNight.Look("Town", Map.Site);
            foreach (var p in from.Values) m.Values[p.Key] = p.Value;
            foreach (var p in from.Textures) m.Textures[p.Key] = p.Value;
            GameObject.Say(town, "Light", m);
            return m;
        }
        GameObject Put(string name, Mesh mesh, Material m, bool casts)
        {
            var g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.receiveShadows = casts; r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        Put("Bodies", bodies, body = Own("Body", 2000), true);
        veilSheet = Put("Veil", veil, dark = Own("Mist", 3005), false);
        titleSheet = Put("Title", title, letters = Own("Title", 3010), false);
        Put("Mist", mist, haze = Own("Mist", 3020), false);
        letters.SetTexture("_Letters", words);
        Clean();
    }

    // ---------------------------------------------------------------- paint

    public void Clean()
    {
        for (int i = 0; i < bare.Length; i++) if (Map.Grid.Cells[i] != bare[i]) { Map.Grid.Cells[i] = bare[i]; town.Repaint(i); }
        Map.Grid.Painted[0] = Map.Grid.Painted[1] = 0;
        Hits.Clear();
    }

    static float Hash(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + s * 1274126177); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xFFFF) / 65535f; } }
    static float Cloud(float x, float y, float z, int s)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z); float fx = x - ix, fy = y - iy, fz = z - iz, sum = 0f;
        for (int k = 0; k < 8; k++) sum += Hash(ix + (k & 1), iy + (k >> 1 & 1), iz + (k >> 2), s) * ((k & 1) == 1 ? fx : 1f - fx) * ((k >> 1 & 1) == 1 ? fy : 1f - fy) * ((k >> 2) == 1 ? fz : 1f - fz);
        return sum;
    }

    /// <summary>As if the two had been at it for a while: patches that grow from where each began. much: 0 none, 1 everything.</summary>
    public void Town(float much, float mixed = 0.55f)
    {
        var g = Map.Grid;
        for (int y = 0; y < g.H; y++) for (int z = 0; z < g.D; z++) for (int x = 0; x < g.W; x++)
        {
            int i = g.Index(x, y, z);
            if (!g.Paintable(i)) continue;
            float side = (x + z) / (float)(g.W + g.D) - 0.5f; // below 0: nearer to where red begins
            int who = side + (Cloud(x * 0.21f, y * 0.21f, z * 0.21f, 3) - 0.5f) * mixed * 1.5f + (Cloud(x * 0.55f, y * 0.55f, z * 0.55f, 4) - 0.5f) * mixed * 0.35f < 0f ? 0 : 1;
            float home = who == 0 ? side + 0.5f : 0.5f - side; // how far from its own corner
            float when = 0.48f * home * 1.6f + 0.52f * Mathf.InverseLerp(0.16f, 0.84f, Cloud(x * 0.42f, y * 0.42f, z * 0.42f, 7)) + 0.12f * (Hash(x, y, z, 9) - 0.5f);
            if (much >= 1f || when < much * 1.02f - 0.06f) Own(i, who);
        }
    }

    void Own(int i, int who)
    {
        if (who < 0) { if (Map.Grid.Cells[i] == bare[i]) return; Map.Grid.Cells[i] = bare[i]; town.Repaint(i); }
        else if (Map.Grid.Paint(i, who)) town.Repaint(i);
    }

    /// <summary>All of a box, corners included, to one of them. -1: nobody.</summary>
    public void Box(int x0, int y0, int z0, int x1, int y1, int z1, int who)
    {
        for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (Map.Grid.Inside(x, y, z)) Own(Map.Grid.Index(x, y, z), who);
    }

    /// <summary>One moment of somebody spraying.</summary>
    public void Spray(Actor a, float t)
    {
        if (!a.On(t)) return;
        var from = a.At(t) + Vector3.up * 1.45f;
        if (!Map.Grid.Raycast(from, a.Aim(t) - from, 9f, out var hit)) return;
        int was = Map.Grid.Owner(hit.Index);
        bool any = false;
        int r = Mathf.CeilToInt(a.Spread);
        for (int dy = -r; dy <= r; dy++) for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
        {
            int x = hit.X + dx, y = hit.Y + dy, z = hit.Z + dz;
            if (Mathf.Abs(dx * hit.Normal.x + dy * hit.Normal.y + dz * hit.Normal.z) > 0.5f || (dx * dx + dy * dy + dz * dz) > a.Spread * a.Spread + 0.01f || !Map.Grid.Inside(x, y, z)) continue;
            if (dx * dx + dy * dy + dz * dz > 0 && (new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) + hit.Normal * 0.5f - hit.Point).magnitude > a.Spread) continue;
            if (Map.Grid.Solid(x + (int)hit.Normal.x, y + (int)hit.Normal.y, z + (int)hit.Normal.z)) continue;
            int i = Map.Grid.Index(x, y, z);
            if (Map.Grid.Paint(i, a.Who)) { town.Repaint(i); any = true; }
        }
        Hits.Add((t, a.Who, hit.Point, hit.Normal, any ? was : -2));
    }

    // ---------------------------------------------------------------- pictures

    static float Luck(int k, int s) => Hash(k, s, 17, 5);
    static Vector3 Any(int k, int s) => new Vector3(Luck(k, s) - 0.5f, Luck(k, s + 1) - 0.5f, Luck(k, s + 2) - 0.5f) * 2f;

    /// <summary>Everyone in a shot, and the paint that is in the air.</summary>
    public void Play(Shot shot, float t)
    {
        foreach (var a in shot.Cast)
        {
            var pose = a.Pose(t);
            var nozzle = Player.Build(Shapes, a.Who, pose);
            // Their shadow, on whatever is below.
            if (Map.Grid.Raycast(pose.Feet + Vector3.up * 0.4f, Vector3.down, 6f, out var under)) Mist.Shade(under.Point + Vector3.up * 0.015f, 0.62f, 0.62f * Mathf.Clamp01(1f - (under.Distance - 0.4f) * 0.25f));
            if (!pose.Sprays) continue;
            Color paint = SprayNight.Paint[a.Who], hot = SprayNight.Hot[a.Who], pale = SprayNight.Neon[a.Who];
            var to = a.Aim(t); var from = pose.Feet + Vector3.up * 1.45f;
            to = Map.Grid.Raycast(from, to - from, 9f, out var hit) ? hit.Point + hit.Normal * 0.03f : from + (to - from).normalized * 5f;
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
        for (int n = 0; n < Hits.Count; n++)
        {
            var h = Hits[n]; float age = t - h.t; if (age < 0f || age > 0.55f) continue;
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

    /// <summary>Paint over the whole town, as somebody sees it who isn't there: nothing to draw, only the camera.</summary>
    public void Shoot(Look look, string name, string about, float time, float shake, float rush, float bright, float edges, float fringe = 0f, float bloom = 0.25f, float below = 1f)
    {
        Time.time = time;
        Shader.SetGlobalVector("_Time", new Vector4(time / 20f, time, time * 2f, time * 3f));
        float N(int s, float f) => (Cloud(time * f, s * 3.7f, 0.5f, 21) - 0.5f) * 2f;
        var ahead = (look.To - look.Eye).normalized;
        var up = Mathf.Abs(ahead.y) > 0.98f ? Vector3.forward : Vector3.up;
        var turn = Quaternion.LookRotation(ahead, up) * Quaternion.Euler(N(1, 7f) * 0.7f * shake, N(2, 6f) * 0.7f * shake, look.Roll + N(3, 5f) * 0.9f * shake);
        eye.transform.position = look.Eye; eye.transform.rotation = turn; eye.fieldOfView = look.Fov;
        post.Set(bloom, 0.62f, 0.24f, 1.38f, 0.14f); post.Rush = rush; post.Fringe = fringe; post.Grain = 0.25f;
        foreach (var p in asWas)
        {
            void Times(string what, float by) { if (p.Value.TryGetValue(what, out var v)) p.Key.Values[what] = new[] { v[0] * by, v[1] * by, v[2] * by, v[3] }; }
            Times("_SprayLow", bright); Times("_SprayHigh", bright); Times("_SprayEdge", edges); Times("_SprayFloor", below);
        }
        body.SetVector("_SprayLow", SprayNight.Of(Map.Site).Low * 1.6f); body.SetVector("_SprayHigh", SprayNight.Of(Map.Site).High * 1.6f);
        Mist.Eye = look.Eye; Mist.Right = turn * Vector3.right; Mist.Up = turn * Vector3.up;
        Shapes.Fill(bodies); Mist.Fill(mist);
        GameObject.Say(town, "LateUpdate");
        Paper.Shoot(eye, name, about);
        titleSheet.SetActive(false); veilSheet.SetActive(false);
        body.SetVector("_Studio", Vector4.zero); body.SetVector("_Fill", Vector4.zero);
    }

    public void Lamps(Vector3 one, Vector3 other) { body.SetVector("_Studio", new Vector4(one.x, one.y, one.z, 1f)); body.SetVector("_Fill", new Vector4(other.x, other.y, other.z, 0f)); }

    /// <summary>The words, on a sheet before the camera: its middle, and its edges from there.</summary>
    public void Title(Vector3 mid, Vector3 right, Vector3 up, Vector4 now)
    {
        titleSheet.SetActive(true);
        title.Clear();
        title.SetVertices(new[] { mid - right - up, mid + right - up, mid + right + up, mid - right + up });
        title.SetUVs(0, new[] { new Vector4(0, 0, 0, 0), new Vector4(1, 0, 0, 0), new Vector4(1, 1, 0, 0), new Vector4(0, 1, 0, 0) });
        title.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); title.RecalculateBounds();
        letters.SetVector("_Now", now);
    }

    public void Veil(Vector3 mid, Vector3 right, Vector3 up, float much)
    {
        if (much <= 0.002f) return;
        veilSheet.SetActive(true);
        var c = (Color32)new Color(0f, 0f, 0f, Mathf.Clamp01(much));
        veil.Clear();
        veil.SetVertices(new[] { mid - right - up, mid + right - up, mid + right + up, mid - right + up });
        veil.SetColors(new[] { c, c, c, c });
        veil.SetUVs(0, Enumerable.Repeat(new Vector4(0.5f, 0.5f, 3f, 1f), 4).ToArray());
        veil.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); veil.RecalculateBounds();
    }
}
