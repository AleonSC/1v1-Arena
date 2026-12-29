// Runs a race of Apex Rush and writes down what its view shows at some moments, for press.js.
//   dotnet run -c Release -- <circuit 0-4> <folder> <width> <height> <who looks: 0, 1, -1 both> <seconds, or lane:metres> ...
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Racing;
using Racing.Sim;
using UnityEngine;

static class Press
{
    static BinaryWriter bytes;
    static readonly Dictionary<string, object> meshes = new Dictionary<string, object>();
    static readonly List<object> shots = new List<object>();
    static readonly List<Dictionary<string, float[]>> blocks = new List<Dictionary<string, float[]>>();
    static readonly Dictionary<Texture, string> textures = new Dictionary<Texture, string>();
    static string folder;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var track = Track.Of(int.Parse(args[0]));
        Directory.CreateDirectory(folder = args[1]);
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        GameManager.Who = int.Parse(args[4]);
        var wanted = args.Skip(5).ToList();
        bytes = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, "meshes.bin"))));

        var clock = System.Diagnostics.Stopwatch.StartNew();
        var race = new Race(track, 1f, 77);
        race.Computer[0] = race.Computer[1] = true;
        var view = new RaceView(new GameObject("Race").transform, track);
        Console.WriteLine($"{track.Layout.name}: built in {clock.ElapsedMilliseconds} ms");
        var trails = GameObject.All.SelectMany(g => g.Parts).OfType<TrailRenderer>().ToList();
        foreach (var camera in Cameras()) camera.rect = GameManager.ViewportFor(camera.GetComponent<PlayerView>().Player) ?? camera.rect;
        var now = new RaceState();
        const float dt = 1f / 60f;
        float t = 0;
        void Frame()
        {
            for (int k = 0; k < 2; k++) race.Step(new CarInput[Race.Players]);
            Time.time = Time.unscaledTime = t;
            now.Take(race, 1, 1);
            view.Update(now, dt);
            foreach (var trail in trails) trail.Follow(t);
            t += dt;
        }
        void Picture(string name)
        {
            CarPose me = race.Cars[Math.Max(0, GameManager.Who)].pose;
            UI.Drawn.Clear();
            view.DrawHud(now);
            foreach (var camera in Cameras())
            {
                int who = camera.GetComponent<PlayerView>().Player;
                if (GameManager.ViewportFor(who).HasValue) Shoot(camera, name + (GameManager.Who < 0 ? "-" + who : ""), $"t {t:F1} lane {me.lane} s {track.Wrap(me.progress):F0}");
            }
        }
        foreach (float at in wanted.Where(w => !w.Contains(':')).Select(float.Parse).OrderBy(w => w))
        {
            while (t < at) Frame();
            Picture(at.ToString());
        }
        // Everyone put down a little before a place, on their way through it.
        foreach (string w in wanted.Where(w => w.Contains(':')))
        {
            int lane = int.Parse(w.Split(':')[0]);
            float s = float.Parse(w.Split(':')[1]);
            for (int i = 0; i < Race.CarCount; i++)
            {
                Car car = race.Cars[i];
                car.pose = car.previous = new CarPose { lane = lane, progress = s - 50 + (i + 1) / 2 * 15 + i % 2 * 5, x = (i % 2 * 2 - 1) * (lane == 0 ? 4f : 2.1f) };
                car.along = 75;
                car.side = car.verticalSpeed = car.stall = car.tumble = 0;
                car.airborne = false;
            }
            foreach (var trail in trails) trail.Clear();
            for (int n = 0; n < 45; n++) Frame();
            Picture(w.Replace(':', '-'));
        }
        bytes.Dispose();
        File.WriteAllText(Path.Combine(folder, "scene.json"), JsonSerializer.Serialize(new { name = track.Layout.name, keywords = Shader.Keywords, meshes, blocks, shots, textures = textures.Values }, new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }));
    }

    static List<Camera> Cameras() => GameObject.All.SelectMany(g => g.Parts).OfType<Camera>().ToList();
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] M(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, 0, m.m01, m.m11, m.m21, 0, m.m02, m.m12, m.m22, 0, m.m03, m.m13, m.m23, 1 }; // by column

    static void Shoot(Camera eye, string name, string about)
    {
        foreach (var part in eye.gameObject.Parts) GameObject.Say(part, "OnPreCull");
        var materials = new List<Material>();
        var things = new List<object>();
        int Of(Material m) { int i = materials.IndexOf(m); if (i < 0) { i = materials.Count; materials.Add(m); } return i; }
        foreach (var r in GameObject.All.Where(g => g.activeInHierarchy && (eye.cullingMask & 1 << g.layer) != 0).SelectMany(g => g.Parts).OfType<Renderer>())
        {
            if (!r.enabled || r.sharedMaterial.shader.name == "") continue;
            Mesh mesh = r is TrailRenderer t ? Ribbon(t, eye.transform.position) : r.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null) continue;
            int block = -1;
            if (r.Own != null && (block = blocks.IndexOf(r.Own)) < 0) { block = blocks.Count; blocks.Add(r.Own); }
            var b = mesh.bounds;
            things.Add(new { name = r.gameObject.name, mesh = Keep(mesh), material = Of(r.sharedMaterial), block, at = r is TrailRenderer ? M(Matrix4x4.identity) : M(r.transform.localToWorldMatrix), casts = r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On, takes = r.receiveShadows, middle = V(r is TrailRenderer ? b.center : r.transform.TransformPoint(b.center)), size = b.size.magnitude * 0.5f });
        }
        Graphics.Steps.Clear();
        GameObject.Say(eye.GetComponent<PostFx>(), "OnRenderImage", new RenderTexture { name = "picture", width = eye.pixelWidth, height = eye.pixelHeight, format = RenderTextureFormat.DefaultHDR }, null);
        int sky = Of(RenderSettings.skybox);
        foreach (var p in Shader.GlobalTextures) Image(p.Value);
        var sun = GameObject.All.First(g => g.name == "Sun" && g.activeInHierarchy).transform.forward;
        shots.Add(new
        {
            name, about, width = eye.pixelWidth, height = eye.pixelHeight, eye = V(eye.transform.position), right = V(eye.transform.right), up = V(eye.transform.up), ahead = V(eye.transform.forward), fov = eye.fieldOfView, near = eye.nearClipPlane, far = eye.farClipPlane,
            sun = V(sun), sky, things,
            globals = Shader.Globals.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()), images = Shader.GlobalTextures.ToDictionary(p => p.Key, p => textures[p.Value]),
            materials = materials.Select(m => new { shader = m.shader.name, queue = m.renderQueue, values = m.Values.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()) }).ToList(),
            post = Graphics.Steps.Select(s => new { from = s.from.name, to = s.to?.name, width = s.to?.width ?? eye.pixelWidth, height = s.to?.height ?? eye.pixelHeight, fromWidth = s.from.width, fromHeight = s.from.height, hdr = s.to != null && s.to.format == RenderTextureFormat.DefaultHDR, s.pass, s.values, textures = s.textures.ToDictionary(p => p.Key, p => p.Value.name) }).ToList(),
            hud = UI.Drawn.ToList(),
        });
    }

    static void Image(Texture t)
    {
        if (textures.ContainsKey(t) || !(t is Texture2D p)) return;
        string name = textures[t] = "texture" + textures.Count + "." + t.width;
        File.WriteAllBytes(Path.Combine(folder, name), p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
    }

    static string Keep(Mesh m)
    {
        string key = m.Number + "." + m.Version;
        if (meshes.ContainsKey(key)) return key;
        int n = m.vertices.Length;
        long at = bytes.BaseStream.Position;
        foreach (var p in m.vertices) { bytes.Write(p.x); bytes.Write(p.y); bytes.Write(p.z); }
        for (int i = 0; i < n; i++) { Vector3 v = i < m.Normals.Length ? m.Normals[i] : Vector3.up; bytes.Write(v.x); bytes.Write(v.y); bytes.Write(v.z); }
        for (int i = 0; i < n; i++) { Color32 c = i < m.Colors.Length ? m.Colors[i] : new Color32(255, 255, 255, 255); bytes.Write(c.r); bytes.Write(c.g); bytes.Write(c.b); bytes.Write(c.a); }
        foreach (var more in m.More) for (int i = 0; i < n; i++) { Vector4 v = more != null ? more[i] : Vector4.zero; bytes.Write(v.x); bytes.Write(v.y); bytes.Write(v.z); bytes.Write(v.w); }
        foreach (int t in m.triangles) bytes.Write(t);
        bytes.Flush();
        meshes[key] = new { at, vertices = n, indices = m.triangles.Length };
        return key;
    }

    /// <summary>A trail as Unity draws it: a band that is turned to the camera, from where it is now to where it was.</summary>
    static Mesh Ribbon(TrailRenderer t, Vector3 eye)
    {
        if (t.Points.Count < 1) return null;
        var at = t.Points.Select(p => p.at).Append(t.transform.position).Reverse().ToList();
        var points = new List<Vector3>(); var colors = new List<Color32>(); var uv = new List<Vector4>(); var triangles = new List<int>();
        for (int i = 0; i < at.Count; i++)
        {
            float k = (float)i / (at.Count - 1);
            Vector3 way = at[Math.Min(i + 1, at.Count - 1)] - at[Math.Max(i - 1, 0)], wide = Vector3.Cross(way, at[i] - eye).normalized * (Mathf.Lerp(t.startWidth, t.endWidth, k) * 0.5f);
            points.Add(at[i] - wide); points.Add(at[i] + wide);
            colors.Add(Color.Lerp(t.startColor, t.endColor, k)); colors.Add(Color.Lerp(t.startColor, t.endColor, k));
            uv.Add(new Vector4(k, 0, 0, 0)); uv.Add(new Vector4(k, 1, 0, 0));
            if (i > 0) { int v = i * 2; triangles.AddRange(new[] { v - 2, v - 1, v, v, v - 1, v + 1 }); }
        }
        var mesh = new Mesh();
        mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
