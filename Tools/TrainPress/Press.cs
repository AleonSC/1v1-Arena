// Plays Last Train with two bots and writes down what there is to see at certain moments. Art/LastTrain/press.py turns that into pictures.
//     TrainPress <work> <seed> <skill> <width> <height> <who: solo or client> <moment> [<moment> ...]
// A moment is a second, or something that happens and which one of its kind, with how long after it: shot2+0.05
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Train;
using Train.Sim;
using UnityEngine;

public static class Press
{
    static string S(float v) => v.ToString("G6", CultureInfo.InvariantCulture);
    static string S(Vector3 v) => S(v.x) + " " + S(v.y) + " " + S(v.z);
    static string S(Vector4 v) => S(v.x) + " " + S(v.y) + " " + S(v.z) + " " + S(v.w);
    static string S(in Matrix4x4 m) => string.Join(" ", new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 }.Select(S));
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>What press.py has found in Assets/Resources: models and their parts, bones, letters and pictures.</summary>
    public static void Read(string list)
    {
        GameObject model = null;
        Font font = null;
        foreach (string line in File.ReadAllLines(list))
        {
            var q = line.Split(' ');
            switch (q[0])
            {
                case "model": Resources.All["LastTrain/" + q[1]] = model = new GameObject(q[1]); break;
                case "part":
                {
                    var go = new GameObject(q[1]); go.transform.SetParent(model.transform, false);
                    var mesh = new Mesh { name = q[1], File = model.name + "." + q[1] };
                    if (q[2] == "1") go.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
                    else { go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>(); }
                    break;
                }
                case "bone": { var go = new GameObject(q[1]); go.transform.SetParent(model.transform, false); go.transform.localPosition = new Vector3(F(q[2]), F(q[3]), F(q[4])); break; }
                case "font": Resources.All["Fonts/" + q[1]] = font = new Font { name = q[1] }; break;
                case "letter": font.Wide[(char)int.Parse(q[1])] = F(q[2]); break;
                case "picture": Resources.All[q[1]] = new Texture2D(int.Parse(q[2]), int.Parse(q[3]), TextureFormat.RGBA32, true, false) { name = q[1] }; break;
            }
        }
        foreach (string shader in new[] { "TrainSolid", "TrainPage", "TrainCut" }) Resources.All["LastTrain/" + shader] = new Shader { name = shader };
    }

    public static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string work = a[0];
        Read(Path.Combine(work, "resources.txt"));
        int seed = int.Parse(a[1]); float skill = F(a[2]);
        Screen.width = int.Parse(a[3]); Screen.height = int.Parse(a[4]);
        GameManager.LocalPlayer = a[5] == "client" ? 1 : 0; Controls.Pad = Environment.GetEnvironmentVariable("PAD") == "1"; Bot.Active = a[5] == "solo";
        var wanted = new List<(string name, float at)>(); var after = new Dictionary<string, List<(string name, float by)>>(); var seen = new Dictionary<string, int>();
        foreach (string x in a.Skip(6))
        {
            if (float.TryParse(x, out float t)) { wanted.Add((x, t)); continue; }
            var q = x.Split('+'); string key = q[0]; if (!char.IsDigit(key[^1])) key += "1";
            if (!after.ContainsKey(key)) after[key] = new List<(string, float)>();
            after[key].Add((x, q.Length > 1 ? F(q[1]) : 0f));
        }

        const float dt = 1f / 60f;
        UnityEngine.Random.Dice = new System.Random(seed);
        var root = new GameObject("Last Train").transform;
        var sim = new TrainSim(seed);
        var brains = new[] { new Brain(sim, 0, skill, seed * 2 + 1), new Brain(sim, 1, skill, seed * 2 + 2) };
        var state = new TrainState();
        state.Take(sim, 0f);
        var view = new TrainView(root) { IntroAt = TrainIntro.End }; // that's for Tools/TrainIntro
        view.Update(state, 0f);
        Event.current = new Event { type = EventType.Repaint };
        var told = new List<string>();
        for (float time = 0f; (wanted.Count > 0 || after.Count > 0) && sim.Over < 9f && time < 200f; time += dt)
        {
            foreach (var w in wanted.Where(w => time >= w.at - 0.001f).ToList()) { wanted.Remove(w); using var o = new StreamWriter(Path.Combine(work, "shots", w.name + ".txt")); Write(o, root, view, state); }
            int heard = sim.MomentCount;
            sim.Step(brains[0].Think(dt), brains[1].Think(dt), dt);
            for (; heard < sim.MomentCount; heard++)
            {
                var m = sim.Moments[heard % TrainSim.Kept];
                string k = m.Kind.ToString().ToLowerInvariant(); seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; k += seen[k];
                if (m.Kind >= Happening.Turn && m.Kind != Happening.Land && m.Kind != Happening.Step && m.Kind != Happening.Drop) told.Add($"{time:0.0} {k} {(m.Who == 0 ? "red" : "blue")}" + (m.Kind == Happening.Hurt ? " " + (Hurt)m.What : "") + (m.Kind == Happening.Turn ? $" (hearts {sim.Board.Hearts0}:{sim.Board.Hearts1}, tunnel {sim.Tunnel})" : ""));
                if (after.TryGetValue(k, out var those)) { foreach (var x in those) wanted.Add((x.name, time + dt + x.by)); after.Remove(k); }
            }
            UnityEngine.Time.unscaledTime += dt; UnityEngine.Time.frameCount++;
            Graphics.Loose.Clear();
            state.Take(sim, 1f);
            view.Update(state, dt);
            view.DrawHud(state);
        }
        File.WriteAllLines(Path.Combine(work, "shots", "log.txt"), told);
        foreach (var x in after.Values.SelectMany(v => v).Select(v => v.name).Concat(wanted.Select(w => w.name))) Console.WriteLine("Never came: " + x);
    }

    static void Write(StreamWriter o, Transform root, TrainView view, TrainState state)
    {
        Picture(o, root);
        o.WriteLine("hud");
        GUI.Out = o; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(UI.Scale, UI.Scale, 1f)); GUI.color = Color.white;
        view.DrawHud(state);
        GUI.Out = TextWriter.Null;
    }

    /// <summary>Everything there is to see, and from where. Tools/TrainIntro has a scene of its own.</summary>
    public static void Picture(TextWriter o, Transform root)
    {
        foreach (var g in Shader.Globals) o.WriteLine("global " + Shader.Ids[g.Key] + " " + string.Join(" ", g.Value.Select(S)));
        var meshes = new Dictionary<Mesh, string>();
        string Name(Mesh m)
        {
            if (m.File != null) return m.File;
            if (meshes.TryGetValue(m, out string id)) return id;
            meshes[m] = id = "@" + meshes.Count;
            o.WriteLine("mesh " + id + " " + m.vertices.Length + " " + m.triangles.Length + " " + string.Join(" ", m.vertices.Select(S)) + " " + string.Join(" ", m.normals.Select(S)) + " " + string.Join(" ", m.colors.Select(c => S(new Vector4(c.r, c.g, c.b, c.a)))) + " " + string.Join(" ", m.triangles));
            return id;
        }
        string Given(Material m) => string.Join(" ", m.Vectors.Select(v => Shader.Ids[v.Key] + "=" + S(v.Value).Replace(' ', ',')).Concat(m.Arrays.Select(v => Shader.Ids[v.Key] + "=" + string.Join(",", v.Value.Select(S)).Replace(' ', ','))));
        string Look(Material m, MaterialPropertyBlock own)
        {
            var all = new Dictionary<int, float>(m.Floats);
            if (own != null) foreach (var f in own.Floats) all[f.Key] = f.Value;
            return string.Join(" ", all.Select(f => Shader.Ids[f.Key] + "=" + S(f.Value)));
        }
        // Whose it is, for the picture on the menu: TrainPerson puts one of each of these there, one person after the other.
        var whose = new Dictionary<Transform, int>(); int last = -1;
        foreach (var k in root.kids) { bool body = k.name.StartsWith("Gunman"); if (body) last++; if (body || k.name is "Colt" or "HatRed" or "HatBlue" or "Bullet" or "Coat") whose[k] = last; }
        string Whose(Transform t) { for (; t != null; t = t.parent) if (whose.TryGetValue(t, out int who)) return " _Who=" + who; return ""; }
        foreach (var r in root.gameObject.GetComponentsInChildren<Renderer>())
        {
            if (r is SkinnedMeshRenderer s)
            {
                var holder = r.transform.parent;
                o.WriteLine("skin " + Name(s.sharedMesh) + " " + string.Join(" ", Enumerable.Range(0, TrainPose.Bones).Select(i => { var b = holder.kids.First(k => k.name == ((Bone)i).ToString()); return S(b.localToWorldMatrix); })) + " " + Look(r.sharedMaterial, r.Own) + Whose(r.transform));
            }
            else o.WriteLine("draw " + Name(r.GetComponent<MeshFilter>().sharedMesh) + " " + S(r.transform.localToWorldMatrix) + " " + Look(r.sharedMaterial, r.Own) + Whose(r.transform));
        }
        foreach (var l in Graphics.Loose) o.WriteLine("draw " + Name(l.Mesh) + " " + S(l.At) + " " + Look(l.Material, null) + " _Who=9"); // only there for a moment
        foreach (var page in root.gameObject.GetComponentsInChildren<TrainPage>().OrderBy(p => p.GetComponent<Camera>().depth))
        {
            var shown = page.GetComponent<Camera>(); var eye = page.World;
            if (!shown.enabled) continue;
            Graphics.Pages.Clear();
            typeof(TrainPage).GetMethod("OnRenderImage", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(page, new object[] { null, null });
            var t = eye.transform;
            o.WriteLine("shot " + S(new Vector4(shown.rect.x, shown.rect.y, shown.rect.width, shown.rect.height)) + " " + S(t.position) + " " + S(t.right) + " " + S(t.up) + " " + S(t.forward) + " " + S(eye.fieldOfView) + " " + S(eye.aspect) + " " + page.Film.width + " " + page.Film.height + " " + S(eye.nearClipPlane) + " " + S(eye.farClipPlane) + " "
                + Given(Graphics.Pages[0]));
            if (Graphics.Pages.Count > 1) o.WriteLine("cut " + Given(Graphics.Pages[1]));
        }
    }
}
