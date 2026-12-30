// Races two bots down a map of Thin Ice with the game's own race and view, and writes down for page.js what the camera sees at the moments
// that press.js was asked for. Started by press.js.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Skate;
using Skate.Sim;
using UnityEngine;

static class Press
{
    static BinaryWriter bytes;
    static readonly List<object> meshes = new List<object>(), shots = new List<object>();
    static readonly Dictionary<(Mesh, int), int> kept = new Dictionary<(Mesh, int), int>();
    static readonly Dictionary<string, string> pictures = new Dictionary<string, string>();

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] M(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, 0, m.m01, m.m11, m.m21, 0, m.m02, m.m12, m.m22, 0, m.m03, m.m13, m.m23, 1 }; // by column

    // <folder> <map> <width> <height> <who looks> <moments ...>: 3.5 seconds, @240 metres, burst, burst+0.5, ready, done+2
    static void Main(string[] a)
    {
        string folder = a[0]; Directory.CreateDirectory(folder);
        string here = Path.GetDirectoryName(Here());
        Resources.Folder = Path.Combine(here, "../../Assets/Resources"); Resources.Models = Path.Combine(here, "out/models");
        int map = Course.All.ToList().FindIndex(c => c.Folder.Equals(a[1], StringComparison.OrdinalIgnoreCase));
        if (map < 0) map = int.Parse(a[1]);
        Screen.width = int.Parse(a[2]); Screen.height = int.Parse(a[3]); GameManager.Who = int.Parse(a[4]);
        bytes = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, "meshes.bin")), 1 << 20));

        var host = new Host(Course.SeedFor(map, 5), new Brain(1, 0.95f, 11));
        var one = new Brain(0, 1f, 7);
        var root = new GameObject("World").transform;
        var view = new SkateView(root, host.Race); var hud = new SkateHud();
        var asked = a.Skip(5).ToList();
        float ready = -1f, burst = -1f, done = -1f, step = Rules.Dt * 2f, before = 3.4f;
        for (float t = -before; asked.Count > 0 && t < 200f; t += step)
        {
            bool racing = t >= 0f;
            Time.unscaledTime = Time.time = t + before; Time.deltaTime = step;
            for (int i = 0; racing && i < 2; i++) host.Run(Rules.Dt, one.Think(host.Race), default);
            foreach (var e in host.Happened) { hud.React(e); view.React(host, e); if (e.Kind == Happening.Burst && e.Who == GameManager.Who) burst = t; }
            host.Happened.Clear();
            Graphics.Drawn.Clear(); view.Update(host, true, racing, step); hud.Update(host.Race, step);
            var s = host.Race.S[GameManager.Who];
            ready = s.Ready ? ready < 0f ? t : ready : -1f;
            if (s.Done && done < 0f) done = t;
            bool Now(string w)
            {
                if (w[0] == '@') return s.S >= F(w.Substring(1));
                string[] p = w.Split('+'); float after = p.Length > 1 ? F(p[1]) : 0f;
                float from = p[0] == "burst" ? burst : p[0] == "ready" ? ready : p[0] == "done" ? done : -99f;
                if (p[0] == "burst" || p[0] == "ready" || p[0] == "done") return from >= 0f && t >= from + after;
                return t >= F(w);
            }
            foreach (var w in asked.Where(Now).ToList())
            {
                asked.Remove(w); UI.Drawn.Clear(); hud.Draw(host, racing);
                Shoot(root, w.Replace("@", "at").Replace("+", "_"), $"{t:0.0} s, {s.S:0} m, {s.V * 3.6f:0} km/h");
            }
        }
        foreach (var w in asked) Console.WriteLine("never: " + w);
        bytes.Dispose();
        File.WriteAllText(Path.Combine(folder, "scene.json"), JsonSerializer.Serialize(new { map = Course.All[map].Folder, meshes, shots, pictures = pictures.Keys }));
        File.WriteAllText(Path.Combine(folder, "pictures.json"), JsonSerializer.Serialize(pictures));
        Console.WriteLine($"{Course.All[map].Name}: {host.Race.S[0].Finished:0.0} s and {host.Race.S[1].Finished:0.0} s");
    }
    static string Here([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;

    static void Shoot(Transform root, string name, string about)
    {
        var eye = root.GetComponentsInChildren<Camera>()[0];
        var materials = new List<Material>(); var things = new List<object>();
        int Of(Material m) { int i = materials.IndexOf(m); if (i < 0) { i = materials.Count; materials.Add(m); } return i; }
        void Add(string of, int mesh, Material m, Matrix4x4 at, Dictionary<string, float[]> own, Bounds b, bool everywhere) => things.Add(new { name = of, mesh, material = Of(m), at = M(at), own, middle = V(at.MultiplyPoint3x4(b.center)), size = everywhere ? 1e6f : at.MultiplyVector(b.size).magnitude });
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            var skin = r as SkinnedMeshRenderer; var mesh = skin != null ? Posed(skin) : r.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || mesh.Piece == null && mesh.triangles.Length == 0) continue;
            int kept = Keep(mesh);
            foreach (var m in r.sharedMaterials) Add(r.name, kept, m, skin != null ? Matrix4x4.identity : r.transform.localToWorldMatrix, r.Own, mesh.bounds, skin != null || mesh.Piece == null);
        }
        foreach (var d in Graphics.Drawn) Add("folk", Keep(d.mesh), d.look, d.at, d.own, d.mesh.bounds, false);
        Graphics.Steps.Clear();
        GameObject.Say(eye.GetComponent<PostFx>(), "OnRenderImage", new RenderTexture { name = "picture", width = Screen.width, height = Screen.height, format = RenderTextureFormat.DefaultHDR }, null);
        string Picture(Texture t) { if (t == null) return "grey"; if (t is Texture2D p && p.Path != null) pictures[t.name] = Path.GetFullPath(p.Path); return t.name; }
        shots.Add(new
        {
            name, about, width = Screen.width, height = Screen.height, time = Time.time, eye = V(eye.transform.position), right = V(eye.transform.right), up = V(eye.transform.up), ahead = V(eye.transform.forward), fov = eye.fieldOfView, near = eye.nearClipPlane, far = eye.farClipPlane, things,
            globals = Shader.Globals.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()), images = Shader.GlobalTextures.ToDictionary(p => p.Key, p => Picture(p.Value)),
            materials = materials.Select(m => new { shader = m.shader.name, queue = m.renderQueue, values = m.Values, images = m.Textures.ToDictionary(p => p.Key, p => Picture(p.Value)) }).ToList(),
            post = Graphics.Steps.ToList(), hud = UI.Drawn.ToList(),
        });
    }

    /// <summary>Where page.js finds it. What is made anew every frame is kept anew for every picture.</summary>
    static int Keep(Mesh m)
    {
        bool still = m.Piece != null || m.name == "Halos" || m.name == "Snow" || m.name == "Sky";
        var key = (m, still ? 0 : shots.Count);
        if (kept.TryGetValue(key, out int i)) return i;
        if (m.Piece != null) meshes.Add(new { file = m.From.File, m.Piece.at, m.Piece.vertices, m.Piece.indices });
        else
        {
            bytes.Flush(); long at = bytes.BaseStream.Position; int n = m.vertices.Length;
            void Put(params float[] v) { foreach (float f in v) bytes.Write(f); }
            foreach (var p in m.vertices) Put(p.x, p.y, p.z);
            for (int k = 0; k < n; k++) { var p = k < m.normals.Length ? m.normals[k] : Vector3.up; Put(p.x, p.y, p.z); }
            byte B(float f) => (byte)Mathf.Clamp(f * 255f + 0.5f, 0f, 255f);
            for (int k = 0; k < n; k++) { var c = k < m.colors.Length ? m.colors[k] : Color.white; bytes.Write(B(c.r)); bytes.Write(B(c.g)); bytes.Write(B(c.b)); bytes.Write(B(c.a)); }
            foreach (var uv in new[] { m.uv, m.uv2, new Vector2[0] }) for (int k = 0; k < n; k++) { var p = k < uv.Length ? uv[k] : Vector2.zero; Put(p.x, p.y, 0f, 0f); }
            foreach (int k in m.triangles) bytes.Write(k);
            meshes.Add(new { file = "meshes.bin", at, vertices = n, indices = m.triangles.Length });
        }
        return kept[key] = meshes.Count - 1;
    }

    // ---------------------------------------------------------------- the skaters' bones

    static readonly Dictionary<Part, (Vector3[] at, Vector3[] normals, Color[] colors, Vector2[] uv, int[] tris, float[] weights)> loaded = new Dictionary<Part, (Vector3[], Vector3[], Color[], Vector2[], int[], float[])>();

    /// <summary>A skater's piece where its bones have it now.</summary>
    static Mesh Posed(SkinnedMeshRenderer r)
    {
        var p = r.sharedMesh.Piece; var bones = r.sharedMesh.From.bones; int n = p.vertices, many = bones.Count;
        if (!loaded.TryGetValue(p, out var d))
        {
            using var f = new BinaryReader(File.OpenRead(Path.Combine(Resources.Models, r.sharedMesh.From.File)));
            f.BaseStream.Position = p.at;
            Vector3 V3() => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            d.at = new Vector3[n]; for (int i = 0; i < n; i++) d.at[i] = V3();
            d.normals = new Vector3[n]; for (int i = 0; i < n; i++) d.normals[i] = V3();
            d.colors = new Color[n]; for (int i = 0; i < n; i++) d.colors[i] = new Color(f.ReadByte() / 255f, f.ReadByte() / 255f, f.ReadByte() / 255f, f.ReadByte() / 255f);
            d.uv = new Vector2[n]; for (int i = 0; i < n; i++) { d.uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle()); f.ReadSingle(); f.ReadSingle(); }
            f.BaseStream.Position += n * 32;
            d.tris = new int[p.indices]; for (int i = 0; i < p.indices; i++) d.tris[i] = f.ReadInt32();
            f.BaseStream.Position = p.weights; d.weights = new float[n * many]; for (int i = 0; i < d.weights.Length; i++) d.weights[i] = f.ReadSingle();
            loaded[p] = d;
        }
        var ways = new Matrix4x4[many];
        for (int b = 0; b < many; b++) ways[b] = r.Holder.GetComponentsInChildren<Transform>(true).First(t => t.name == bones[b].name).localToWorldMatrix * Matrix4x4.Translate(new Vector3(-bones[b].at[0], -bones[b].at[1], -bones[b].at[2]));
        var at = new Vector3[n]; var normals = new Vector3[n];
        for (int i = 0; i < n; i++)
            for (int b = 0; b < many; b++)
            {
                float w = d.weights[i * many + b];
                if (w > 0f) { at[i] += ways[b].MultiplyPoint3x4(d.at[i]) * w; normals[i] += ways[b].MultiplyVector(d.normals[i]) * w; }
            }
        return new Mesh { name = r.name, vertices = at, normals = normals, colors = d.colors, uv = d.uv, triangles = d.tris };
    }
}
