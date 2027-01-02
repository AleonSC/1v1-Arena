using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Cursed;
using Cursed.Sim;
using UnityEngine;

/// <summary>
/// Sets The Curse up at a few moments, lets the game's own CurseView and CurseHud draw them, and writes down what they'd
/// have Unity show. dotnet run, then node see.js. Everything goes to Art/TheCurse/work.
/// </summary>
static class Frames
{
    const float Dt = 1f / 60f;

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
    static readonly string work = Path.Combine(Folder(), "..", "..", "Art", "TheCurse", "work");
    static string N(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    static string L(IEnumerable<float> v) => "[" + string.Join(",", v.Select(N)) + "]";
    static float[] F(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
    static float[] F(Matrix4x4 m) => new[] { m.X.x, m.X.y, m.X.z, 0f, m.Y.x, m.Y.y, m.Y.z, 0f, m.Z.x, m.Z.y, m.Z.z, 0f, m.At.x, m.At.y, m.At.z, 1f };

    /// <summary>One moment. me and rival: x, z, yaw, pitch. seconds: how long it goes on for before the picture is taken.</summary>
    sealed class Scene
    {
        public string Name;
        public float[] Me, Rival, It;
        public int Holder, Outcome, Slam = -1;
        public float Clock = 74f, Seconds = 1.5f, Time = 2f, Flash, Walks, Runs, Passed = -1f, Safe;
        public Action<CurseState> Also;
    }

    static readonly Scene[] scenes =
    {
        new Scene { Name = "cursed", Me = new[] { -3.3f, 0.2f, -28f, -9f }, It = new[] { -4.85f, 3.3f, 158f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 0, Walks = 0.01f },
        new Scene { Name = "safe", Me = new[] { -2.4f, -2.7f, -62f, -6f }, It = new[] { -12.5f, 8.4f, 130f }, Rival = new[] { -5.4f, 0.7f, 135f, 0f }, Holder = 1, Clock = 51f, Runs = 0.01f },
        new Scene { Name = "caught", Me = new[] { -2.9f, -2.3f, -24f, 0f }, It = new[] { -3.2f, -1.6f, 156f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 0, Clock = 38f, Outcome = 1, Seconds = 0.75f },
        new Scene { Name = "over", Me = new[] { -2.9f, -2.3f, -24f, 0f }, It = new[] { -3.2f, -1.6f, 156f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 0, Clock = 38f, Outcome = 1, Seconds = 2f },
        new Scene { Name = "watching", Me = new[] { 4.6f, -2.4f, -60f, 0f }, It = new[] { -3.2f, -1.6f, 156f }, Rival = new[] { -2.9f, -2.3f, -24f, 0f }, Holder = 1, Clock = 38f, Outcome = 1, Seconds = 0.9f },
        new Scene { Name = "passed", Me = new[] { -3.3f, 0.2f, -28f, -2f }, It = new[] { -12f, 8f, 158f }, Rival = new[] { -3.9f, 1.4f, 150f, 0f }, Holder = 0, Time = 20f, Passed = 0.6f, Safe = 3f },
        new Scene { Name = "lightning", Me = new[] { -9f, 6.4f, 20f, 4f }, It = new[] { -8.1f, 8.6f, 200f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 1, Time = 30f, Flash = 0.55f },
        new Scene { Name = "wave", Me = new[] { -9f, 6.4f, 110f, -6f }, It = new[] { 3f, 1f, 250f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 1, Time = 30f, Also = s => Pulse(s, 0, 29.8f) },
        new Scene { Name = "pulse", Me = new[] { -3.3f, 0.2f, 100f, -4f }, It = new[] { 3.6f, 2.2f, 250f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 1, Time = 30f, Runs = 0.01f, Also = s => Pulse(s, 0, 28.6f) },
        new Scene { Name = "pulsed", Me = new[] { -3.3f, 0.2f, 100f, -4f }, It = new[] { -12f, 8f, 250f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 0, Time = 30f, Also = s => Pulse(s, 1, 29.6f) },
        new Scene { Name = "frozen", Me = new[] { -3.3f, 0.2f, -28f, -9f }, It = new[] { -4.85f, 3.3f, 158f }, Rival = new[] { 4.6f, -2.4f, -60f, 0f }, Holder = 0, Time = 30f, Also = s => { s.Frozen = Mathf.Min(Rules.FreezeTime, 30f + Rules.FreezeTime - 0.1f - s.Time); s.Cursed.TrickWait = 15f; } },
        new Scene { Name = "parlour", Me = new[] { -8.2f, 1.6f, 252f, -10f }, It = new[] { 8f, 8f, 158f }, Rival = new[] { -10.6f, -1.2f, 60f, 0f }, Holder = 1, Time = 20f },
        new Scene { Name = "bedroom", Me = new[] { 9.6f, -7.2f, 105f, -8f }, It = new[] { -8f, 8f, 158f }, Rival = new[] { -10.6f, -1.2f, 60f, 0f }, Holder = 0, Time = 20f },
        new Scene { Name = "gallery", Me = new[] { 7.2f, 1.6f, 118f, -8f }, It = new[] { -8f, 8f, 158f }, Rival = new[] { 11.6f, -1.6f, -40f, 0f }, Holder = 0, Time = 20f },
        new Scene { Name = "kitchen", Me = new[] { 12f, 5.0f, 300f, -8f }, It = new[] { -8f, 8f, 158f }, Rival = new[] { -10.6f, -1.2f, 60f, 0f }, Holder = 1, Time = 20f },
        new Scene { Name = "nursery", Me = new[] { -8.2f, -5.0f, 235f, -14f }, It = new[] { 8f, 8f, 158f }, Rival = new[] { -10.6f, -1.2f, 60f, 0f }, Holder = 1, Time = 20f },
        new Scene { Name = "library", Me = new[] { -8.0f, 5.2f, 300f, -4f }, It = new[] { 8f, -8f, 158f }, Rival = new[] { -10.8f, 6.8f, 120f, 0f }, Holder = 1, Time = 20f },
        new Scene { Name = "foyer", Me = new[] { 0f, -8.6f, 5f, -2f }, It = new[] { 8f, 8f, 158f }, Rival = new[] { 1f, -5f, 180f, 0f }, Holder = 1, Time = 20f },
        new Scene { Name = "dining", Me = new[] { 0f, 4.6f, 20f, -8f }, It = new[] { 8f, -8f, 158f }, Rival = new[] { -10.8f, 6.8f, 120f, 0f }, Holder = 0, Time = 20f },
    };

    /// <summary>A player's pulse, sent out at this second from where they stand.</summary>
    static void Pulse(CurseState s, int who, float when)
    {
        var b = s.Bodies[who];
        b.Pulse = s.Time < when ? 0f : Rules.PulseTime - (s.Time - when);
        b.PulseWait = b.Pulse > 0f ? Rules.PulseWait - (s.Time - when) : 0f;
        b.PulseFrom = b.At;
    }

    static void Main(string[] args)
    {
        Directory.CreateDirectory(work);
        var root = new GameObject("The Curse").transform;
        var shots = new List<string>();
        using var rays = new BinaryWriter(File.Create(Path.Combine(work, "rays.bin")));
        int first = GameObject.All.Count;
        foreach (var scene in scenes)
        {
            if (args.Length > 0 && !args.Contains(scene.Name)) continue;
            GameObject.All.RemoveRange(first, GameObject.All.Count - first);
            var view = new CurseView(root);
            var s = new CurseState { Pace = 1f, Holder = scene.Holder, Passes = scene.Time > 5f ? 2 : 0, Held = 5f, Time = scene.Time - scene.Seconds };
            Vector4 P(float[] v) => new Vector4(v[0], v[1], v[2], v.Length > 3 ? v[3] : 0f);
            Vector4 me = P(scene.Me), rival = P(scene.Rival), it = P(scene.It);
            for (int i = 0; i < 2; i++) { var from = i == 0 ? me : rival; s.Bodies[i].At = House.Settle(new Vector2(from.x, from.y), Rules.Radius, s.Shut); s.Bodies[i].Yaw = from.z; s.Bodies[i].Pitch = from.w; }
            s.It = new Vector2(it.x, it.y); s.ItYaw = it.z;
            view.Update(s, 0f);
            for (float t = 0f; t < scene.Seconds; t += Dt)
            {
                Time.unscaledTime = 100f + scene.Time - scene.Seconds + t;
                s.Time += Dt;
                s.Clock = scene.Clock + scene.Seconds - t;
                if (scene.Outcome != 0) { s.Outcome = scene.Outcome; s.Clock = scene.Clock; }
                // Everybody keeps walking on the spot, as good as.
                s.ItGoing = scene.Outcome != 0 ? Vector2.zero : CurseSim.Heading(it.z) * 1.3f;
                s.Bodies[1].Going = CurseSim.Heading(rival.z) * (scene.Runs > 0f ? 4.6f : 0f);
                float ago = t - (scene.Seconds - scene.Passed);
                if (scene.Passed > 0f)
                {
                    s.Holder = ago >= 0f ? scene.Holder : 1 - scene.Holder;
                    if (ago >= 0f && ago < Dt) { s.Moments[0] = new Moment { Kind = Happening.Passed, At = s.Bodies[scene.Holder].At, What = scene.Holder }; s.MomentCount = 1; s.Passes = 3; }
                    s.Held = ago >= 0f ? ago : 9f;
                    s.Bodies[1 - scene.Holder].Safe = ago >= 0f ? 4f - ago : 0f;
                    s.Bodies[scene.Holder].Shock = Mathf.Max(0f, ago >= 0f ? 0.5f - ago : 0f);
                    s.Pause = ago >= 0f ? 2f : 0f;
                }
                s.Flash = scene.Flash > 0f ? Mathf.Max(0f, scene.Flash - Dt * 4f + scene.Seconds - t) : 0f;
                if (s.Flash > Rules.LightningTime) s.Flash = 0f;
                s.Bodies[1].Slam = scene.Slam;
                scene.Also?.Invoke(s);
                view.Update(s, Dt);
            }
            UI.Told.Clear();
            view.DrawHud(s); // the first time it only finds out what time it is
            UI.Told.Clear();
            view.DrawHud(s);
            shots.Add(Shot(scene.Name, view, rays));
        }
        Models();
        File.WriteAllText(Path.Combine(work, "shots.json"), "[" + string.Join(",\n", shots) + "]");
        Console.WriteLine(string.Join(" ", scenes.Where(s => args.Length == 0 || args.Contains(s.Name)).Select(s => s.Name)));
    }

    static readonly List<Mesh> meshes = new List<Mesh>();

    static string Shot(string name, CurseView view, BinaryWriter rays)
    {
        foreach (var v in Shader.Pictures["_CurseRay"].Floats) foreach (float f in F(v)) rays.Write(f);
        var things = new List<string>();
        foreach (var go in GameObject.All)
        {
            var skin = go.GetComponent<SkinnedMeshRenderer>();
            Renderer r = skin ?? (Renderer)go.GetComponent<MeshRenderer>();
            if (!r || !go.Seen) continue;
            var mesh = skin ? skin.sharedMesh : go.GetComponent<MeshFilter>().sharedMesh;
            if (!meshes.Contains(mesh)) meshes.Add(mesh);
            var turns = skin ? skin.bones.Select((b, i) => b.Matrix * mesh.bindposes[i]).ToArray() : new[] { go.transform.Matrix };
            things.Add($"{{\"mesh\":{meshes.IndexOf(mesh)},\"name\":\"{mesh.name}\",\"layer\":{go.layer},\"haunt\":{L(F(r.sharedMaterial.Set.TryGetValue("_Haunt", out var haunt) ? haunt : default))},\"echo\":{(r.sharedMaterial.Set.TryGetValue("_Echo", out var echo) ? L(F(echo)) : "null")},\"skinned\":{(skin ? "true" : "false")},\"turns\":{L(turns.SelectMany(F))}}}");
        }
        var eyes = new List<string>();
        for (int p = 0; p < 2; p++)
        {
            if (!(GameManager.ViewportFor(p) is Rect part)) continue;
            var c = view.People[p].Cam; var t = c.GetComponent<CurseTape>();
            eyes.Add($"{{\"part\":{L(new[] { part.x, part.y, part.width, part.height })},\"at\":{L(F(c.transform.Matrix))},\"fov\":{N(c.fieldOfView)},\"near\":{N(c.nearClipPlane)},\"far\":{N(c.farClipPlane)},\"mask\":{c.cullingMask},\"self\":{t.Self},\"tape\":{L(new[] { t.Near, t.Jolt, t.Black, Time.unscaledTime })}}}");
        }
        string known = string.Join(",", Shader.Known.Select(k => $"\"{k.Key}\":{L(k.Value.SelectMany(F))}"));
        return $"{{\"name\":\"{name}\",\"eyes\":[{string.Join(",", eyes)}],\"known\":{{{known}}},\"things\":[{string.Join(",\n", things)}],\"hud\":[{string.Join(",\n", UI.Told)}]}}";
    }

    /// <summary>Every point: place, normal, paint, colour, bones and weights, 22 numbers in all. Then the corners.</summary>
    static void Models()
    {
        using var to = new BinaryWriter(File.Create(Path.Combine(work, "models.bin")));
        var table = new List<string>();
        foreach (var m in meshes)
        {
            long at = to.BaseStream.Position;
            for (int i = 0; i < m.Points.Length; i++)
            {
                Vector3 p = m.Points[i], n = m.Normals[i]; var q = m.Paint[i]; var c = m.Colors[i];
                var w = m.boneWeights != null ? m.boneWeights[i] : default;
                foreach (float v in new[] { p.x, p.y, p.z, n.x, n.y, n.z, q.x, q.y, q.z, q.w, c.r, c.g, c.b, c.a, w.boneIndex0, w.boneIndex1, w.boneIndex2, 0f, w.weight0, w.weight1, w.weight2, 0f }) to.Write(v);
            }
            long corners = to.BaseStream.Position;
            foreach (int i in m.Corners) to.Write(i);
            table.Add($"{{\"name\":\"{m.name}\",\"points\":{at},\"count\":{m.Points.Length},\"index\":{corners},\"corners\":{m.Corners.Length}}}");
        }
        File.WriteAllText(Path.Combine(work, "models.json"), "[" + string.Join(",", table) + "]");
        File.WriteAllBytes(Path.Combine(work, "shade.bin"), Shader.Pictures["_CurseShade"].Bytes.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
    }
}
