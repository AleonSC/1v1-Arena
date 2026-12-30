// Races two bots round a map of Buzz Off with the game's own race and view, and writes down for page.js what the camera sees at the
// moments that press.js was asked for. Started by press.js.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Buzz;
using Buzz.Sim;
using UnityEngine;

static class Presser
{
    static BinaryWriter bytes;
    static readonly List<object> meshes = new List<object>(), shots = new List<object>();
    static readonly Dictionary<(Mesh, int), int> kept = new Dictionary<(Mesh, int), int>();
    static readonly Dictionary<string, string> pictures = new Dictionary<string, string>();

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] M(Matrix4x4 m) => new[] { m.m00, m.m10, m.m20, 0, m.m01, m.m11, m.m21, 0, m.m02, m.m12, m.m22, 0, m.m03, m.m13, m.m23, 1 }; // by column

    // <folder> <map> <width> <height> <who looks> <moments ...>: 3.5 seconds, or @240: put down there, half a second before; @240+7: with 7 seconds on the clock
    static void Main(string[] a)
    {
        string folder = a[0]; Directory.CreateDirectory(folder);
        string here = Path.GetDirectoryName(Here());
        Resources.Folder = Path.Combine(here, "../../Assets/Resources"); Resources.Models = Path.Combine(here, "out/models");
        var map = Map.All.First(m => (m.Folder == "" ? "House" : m.Folder).Equals(a[1], StringComparison.OrdinalIgnoreCase));
        Screen.width = int.Parse(a[2]); Screen.height = int.Parse(a[3]); GameManager.Who = int.Parse(a[4]);
        bytes = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, "meshes.bin")), 1 << 20));

        var root = new GameObject("World").transform; var walls = BuzzLook.Walls(map); var setting = BuzzSetting.Of(map);
        var race = new Race(map, walls); var view = new BuzzView(root, map, walls, setting); var hud = new BuzzHud(map, setting);
        Brain one = new Brain(1f, 7), two = new Brain(0.9f, 11);
        view.Reset(race); hud.Reset();
        const float step = Rules.Dt * 2f; float clock = 0f;
        void Frame(int stage)
        {
            Time.unscaledTime = Time.time = clock += step; Time.deltaTime = step;
            for (int i = 0; i < 2 && stage == 2; i++)
            {
                view.Before(race); race.Step(one.Think(race, 0), two.Think(race, 1)); view.Step(race);
                foreach (var e in race.Events) { view.Happen(race, e); hud.Happen(race, e); }
                race.Events.Clear();
            }
            view.Draw(race, 1f, stage, step); hud.Update(race, stage == 2, step);
        }
        void Shot(string w) { UI.Drawn.Clear(); hud.Draw(race, view, new[] { new Hands(), new Hands() }, true); ref var d = ref race.D[GameManager.Who]; Shoot(root, w.Replace("@", "at").Replace("+", "_"), $"{race.Time:0.0} s, {d.S:0.0} along, {map.Place(d.S).Key}"); }
        foreach (string w in a.Skip(5).Where(w => w[0] == '@'))
        {
            string[] q = w.Substring(1).Split('+'); float s = F(q[0]);
            race = new Race(map, walls);
            if (q.Length > 1) for (float t = F(q[1]) - 0.5f; race.Time < t;) { race.D[0].Safe = race.D[1].Safe = 1f; race.Step(default, default); }
            for (int i = 0; i < 2; i++)
            {
                ref var d = ref race.D[i]; float at = s + (i == GameManager.Who ? 0f : 2.6f) - Rules.Cruise * 0.5f;
                d = new Drone { S = at, Best = at, Pos = map.Course.At(at), Speed = Rules.Cruise, Vel = map.Course.Way(at) * Rules.Cruise, Charge = 0.6f, Hoop = -1 };
                Race.Point(map.Course.Way(at), out d.Yaw, out d.Pitch);
            }
            race.Events.Clear(); view.Reset(race); hud.Reset();
            for (int i = 0; i < 100; i++) Frame(1); // past the swing round their face
            for (int i = 0; i < 30; i++) Frame(2);
            Shot(w);
        }
        var asked = a.Skip(5).Where(w => w[0] != '@').ToList();
        race = new Race(map, walls); view.Reset(race); hud.Reset();
        for (int i = 0; asked.Count > 0 && i < 100; i++) Frame(1);
        while (asked.Count > 0 && race.Time < 200f) { Frame(2); foreach (var w in asked.Where(w => race.Time >= F(w)).ToList()) { asked.Remove(w); Shot(w); } }
        bytes.Dispose();
        File.WriteAllText(Path.Combine(folder, "scene.json"), JsonSerializer.Serialize(new { map = a[1], meshes, shots, pictures = pictures.Keys }));
        File.WriteAllText(Path.Combine(folder, "pictures.json"), JsonSerializer.Serialize(pictures));
        Console.WriteLine($"{map.Name}: {map.Course.Length:0} round");
    }
    static string Here([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;

    static void Shoot(Transform root, string name, string about)
    {
        var eye = root.GetComponentsInChildren<Camera>()[0];
        eye.GetComponent<Buzz.BuzzLens>().Before(); // what can be seen from there
        var materials = new List<Material>(); var things = new List<object>();
        int Of(Material m) { int i = materials.IndexOf(m); if (i < 0) { i = materials.Count; materials.Add(m); } return i; }
        void Add(string of, int mesh, Material m, Matrix4x4 at, Dictionary<string, float[]> own, Bounds b, bool everywhere) => things.Add(new { name = of, mesh, material = Of(m), at = M(at), own, middle = V(at.MultiplyPoint3x4(b.center)), size = everywhere ? 1e6f : at.MultiplyVector(b.size).magnitude });
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r.forceRenderingOff) continue;
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || mesh.Piece == null && mesh.triangles.Length == 0) continue;
            int kept = Keep(mesh);
            foreach (var m in r.sharedMaterials) Add(r.name, kept, m, r.transform.localToWorldMatrix, r.Own, mesh.bounds, mesh.Piece == null);
        }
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
        bool still = m.Piece != null || m.name == "Motes";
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
}
namespace Buzz { public sealed class Hands { public Vector2 Mouse; } }
