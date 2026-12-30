// Writes down for page.js what a camera of a view sees: every mesh, material, number and what is asked of the picture afterwards.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

static class Paper
{
    /// <summary>How many times larger than its mesh it is drawn.</summary>
    static float Grown(Matrix4x4 m) { float Long(Vector3 v) => m.MultiplyVector(v).magnitude; return Mathf.Max(Long(Vector3.right), Mathf.Max(Long(Vector3.up), Long(Vector3.forward))); }
    static BinaryWriter bytes;
    static readonly Dictionary<string, object> meshes = new Dictionary<string, object>();
    static readonly List<object> shots = new List<object>();
    static readonly List<Dictionary<string, float[]>> blocks = new List<Dictionary<string, float[]>>();
    static readonly Dictionary<(Texture, int), string> textures = new Dictionary<(Texture, int), string>();
    static string folder;

    /// <summary>For a view that has a picture made from somewhere else first, all of it with one shader: how far things are from a lamp. page.js draws it; the shader knows it by its name.</summary>
    public sealed class Aside { public string image, shader; public int size, without; public float fov, near, far; public Vector3 eye; public Quaternion turn; }
    public static Aside Map;

    public static void Begin(string into)
    {
        Directory.CreateDirectory(folder = into);
        bytes = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, "meshes.bin"))));
    }

    /// <summary>fonts: how many the HUD writes with. The first is font.ttf, the next font2.ttf.</summary>
    public static void End(string name, bool font = false, int fonts = 0)
    {
        bytes.Dispose();
        File.WriteAllText(Path.Combine(folder, "scene.json"), JsonSerializer.Serialize(new { name, fonts = Math.Max(fonts, font ? 1 : 0), keywords = Shader.Keywords, meshes, blocks, shots, textures = textures.Values }, new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }));
    }

    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] M(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, 0, m.m01, m.m11, m.m21, 0, m.m02, m.m12, m.m22, 0, m.m03, m.m13, m.m23, 1 }; // by column

    /// <summary>What a camera sees now. painter: if it films onto a texture instead, whatever makes the picture of that (its OnRenderImage).</summary>
    public static void Shoot(Camera eye, string name, string about, Component painter = null)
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
            things.Add(new { name = r.gameObject.name, r.gameObject.layer, mesh = Keep(mesh), material = Of(r.sharedMaterial), block, at = r is TrailRenderer ? M(Matrix4x4.identity) : M(r.transform.localToWorldMatrix), pictures = r.OwnTextures?.ToDictionary(p => p.Key, p => Image(p.Value)), casts = r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On, takes = r.receiveShadows, middle = V(r is TrailRenderer ? b.center : r.transform.TransformPoint(b.center)), size = b.size.magnitude * 0.5f * (r is TrailRenderer ? 1f : Grown(r.transform.localToWorldMatrix)) });
        }
        Graphics.Steps.Clear();
        if (painter != null || eye.GetComponent<PostFx>()?.enabled == true) GameObject.Say(painter ?? eye.GetComponent<PostFx>(), "OnRenderImage", new RenderTexture { name = "picture", width = eye.pixelWidth, height = eye.pixelHeight, format = RenderTextureFormat.DefaultHDR }, null);
        int sky = RenderSettings.skybox == null ? -1 : Of(RenderSettings.skybox);
        foreach (var p in Shader.GlobalTextures) Image(p.Value);
        var sun = GameObject.All.First(g => g.name == "Sun" && g.activeInHierarchy).transform.forward;
        shots.Add(new
        {
            name, about, width = eye.pixelWidth, height = eye.pixelHeight, film = eye.targetTexture?.name, smooth = eye.targetTexture?.filterMode == FilterMode.Bilinear, screenWidth = Screen.width, screenHeight = Screen.height, eye = V(eye.transform.position), right = V(eye.transform.right), up = V(eye.transform.up), ahead = V(eye.transform.forward), fov = eye.fieldOfView, near = eye.nearClipPlane, far = eye.farClipPlane,
            sun = V(sun), back = new[] { eye.backgroundColor.r, eye.backgroundColor.g, eye.backgroundColor.b, eye.backgroundColor.a }, sky, things,
            globals = Shader.Globals.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()), images = Shader.GlobalTextures.ToDictionary(p => p.Key, p => Image(p.Value)),
            materials = materials.Select(m => new { shader = m.shader.name, queue = m.renderQueue, values = m.Values.ToDictionary(p => p.Key, p => (float[])p.Value.Clone()), images = m.Textures.Where(p => p.Value is Texture3D || p.Value is Texture2D q && (q.Pixels ?? (object)q.Raw) != null).ToDictionary(p => p.Key, p => Image(p.Value)) }).ToList(),
            post = Graphics.Steps.Select(s => new { s.shader, from = s.from.name, to = s.to?.name, width = s.to?.width ?? Screen.width, height = s.to?.height ?? Screen.height, fromWidth = s.from.width, fromHeight = s.from.height, hdr = s.to != null && (s.to.format == RenderTextureFormat.DefaultHDR || s.to.format == RenderTextureFormat.ARGBHalf), s.pass, s.values, textures = s.textures.ToDictionary(p => p.Key, p => p.Value is Texture2D q && q.Pixels != null ? Image(q) : p.Value.name) }).ToList(),
            hud = UI.Drawn.ToList(), keywords = Shader.Keywords.ToArray(),
            map = Map == null ? null : new { Map.image, Map.shader, Map.size, Map.without, Map.fov, Map.near, Map.far, eye = V(Map.eye), right = V(Map.turn * Vector3.right), up = V(Map.turn * Vector3.up), ahead = V(Map.turn * Vector3.forward) },
        });
    }

    /// <summary>Under which name page.js knows it.</summary>
    public static string Image(Texture t)
    {
        if (t is RenderTexture) return t.name; // a shot before this one made it
        if (t is Texture3D deep)
        {
            if (textures.TryGetValue((t, deep.Version), out string known)) return known;
            known = textures[(t, deep.Version)] = $"texture{textures.Count}.{t.width}.{t.height}.{deep.depth}" + (t.filterMode == FilterMode.Point ? ".point" : "") + ".deep";
            File.WriteAllBytes(Path.Combine(folder, known), deep.Raw);
            return known;
        }
        var p = t as Texture2D;
        if (textures.TryGetValue((t, p?.Version ?? 0), out string name) || p == null) return name;
        if (p.Raw != null)
        {
            name = textures[(t, p.Version)] = $"texture{textures.Count}.{t.width}.numbers";
            var raw = new byte[p.Raw.Length * 4];
            Buffer.BlockCopy(p.Raw, 0, raw, 0, raw.Length);
            File.WriteAllBytes(Path.Combine(folder, name), raw);
            return name;
        }
        name = textures[(t, p.Version)] = "texture" + textures.Count + "." + t.width + (t.filterMode == FilterMode.Point ? ".point" : "");
        File.WriteAllBytes(Path.Combine(folder, name), p.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
        return name;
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
