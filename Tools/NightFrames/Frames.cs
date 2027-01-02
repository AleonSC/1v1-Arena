using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

public enum Sound { Shoot, Hit, Hurt, PlayerDie, Jump, Land, Dash, Splash, Pickup, Click, Reload, Heart, Growl, Howl, Snap, Clash, Sizzle }

/// <summary>
/// Plays Until Sunrise up to a few moments with the game's own scripts, and writes down what they'd have Unity show.
/// dotnet run [scene ...], then node see.js. Everything goes to Art/UntilSunrise/work. --reel writes every picture of a second or two instead, for a film.
/// </summary>
static class Frames
{
    const float Dt = 1f / 60f;

    /// <summary>One moment. Prey, Hunter: x, z, yaw and pitch at the start. Seconds: how long it goes on for before the picture is taken.</summary>
    internal sealed class Scene
    {
        public string Name;
        public int Who, Monster = 1, Seed = 5;
        public float[] Prey, Hunter;
        public float Night = 0.3f, Seconds = 1.2f, Leader = -1f;
        public FpsInput Runs, Hunts;
        /// <summary>Something that happens this many seconds before the picture.</summary>
        public float Ago; public Action<UntilSunrise, Survivor, NightMonster> Then;
        public Action<UntilSunrise, Survivor, NightMonster> First;
        public bool Calm;
        /// <summary>How long it is in the film, and how much of the leader is left when that ends.</summary>
        public float Reel;
        /// <summary>For a good look at a model, by an even light and without words: where from (x, y, z), where to, and how wide.</summary>
        public float[] From, To; public float Wide = 40f;
    }

    static readonly Scene[] reel =
    {
        new Scene { Name = "1leader", Who = 0, Prey = new[] { -7.2f, 0.4f, -96f, 2f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0f, Leader = 1.99f, Seconds = 1.98f, Reel = 1.95f },
        new Scene { Name = "2card", Who = 0, Prey = new[] { -14f, 0.4f, 84f, 0f }, Hunter = new[] { 14f, -14f, 45f, 0f }, Night = 0.0165f, Seconds = 1.98f, Runs = Go(0.35f), Reel = 1.95f },
        new Scene { Name = "3chase", Who = 0, Prey = new[] { -7.2f, 0.4f, -96f, 2f }, Hunter = new[] { -16.6f, -0.9f, 82f, 0f }, Runs = Go(-0.2f), Hunts = Go(1f), Night = 0.42f, Seconds = 2.3f, Ago = 0.55f, Then = (g, p, m) => p.Hurt(m.transform.position), First = Carry, Reel = 2.3f },
        new Scene { Name = "4hunt", Who = 1, Hunter = new[] { 0.2f, -18f, 2f, -4f }, Prey = new[] { 0f, -12f, 4f, 0f }, Runs = Go(1f), Hunts = Go(1f), Seconds = 2.4f, Night = 0.3f, First = Carry, Reel = 1.95f },
        new Scene { Name = "5sunrise", Who = 0, Prey = new[] { -14.6f, 0.4f, 84f, 3f }, Hunter = new[] { -9.4f, 0.1f, -92f, 0f }, Night = 0.9999f, Seconds = 1.98f, Reel = 1.98f },
    };

    static FpsInput Go(float ahead, float aside = 0f) => new FpsInput { Move = new Vector2(aside, ahead) };

    static readonly Scene[] scenes =
    {
        new Scene { Name = "survivor", Who = 0, Prey = new[] { -7.2f, 0.4f, -96f, 2f }, Hunter = new[] { -16.6f, -0.9f, 80f, 0f }, Hunts = Go(0.35f), Night = 0.42f, First = Carry },
        new Scene { Name = "monster", Who = 1, Hunter = new[] { 0.2f, -17.5f, 2f, -4f }, Prey = new[] { 0f, -13f, 4f, 0f }, Runs = Go(1f), Hunts = Go(0.25f), Seconds = 1.5f, Night = 0.3f, First = Carry },
        new Scene { Name = "clawed", Who = 0, Prey = new[] { 2.5f, 13f, 178f, 0f }, Hunter = new[] { 1.9f, 11.2f, 10f, 0f }, Night = 0.6f, Ago = 0.18f, Seconds = 0.5f, Then = (g, p, m) => p.Hurt(m.transform.position) },
        new Scene { Name = "caught", Who = 0, Prey = new[] { 2.5f, 13f, 178f, 0f }, Hunter = new[] { 1.9f, 11.2f, 10f, 0f }, Night = 0.6f, Ago = 1.3f, Seconds = 1.6f, First = (g, p, m) => Set(p, "Hearts", 1), Then = (g, p, m) => p.Hurt(m.transform.position) },
        new Scene { Name = "sunrise", Who = 0, Prey = new[] { -14.6f, 0.4f, 84f, 3f }, Hunter = new[] { -9.4f, 0.1f, -92f, 0f }, Night = 0.9999f, Ago = 0f, Seconds = 1.0f },
        new Scene { Name = "burning", Who = 1, Prey = new[] { -14.6f, 0.4f, 84f, 3f }, Hunter = new[] { -9.4f, 0.1f, 92f, 0f }, Night = 0.9999f, Seconds = 0.9f },
        new Scene { Name = "late", Who = 0, Prey = new[] { 2.5f, 15f, 172f, 2f }, Hunter = new[] { 2.2f, 6f, 0f, 0f }, Night = 0.93f, Hunts = Go(0.3f) },
        new Scene { Name = "leader", Who = 0, Prey = new[] { -7.2f, 0.4f, -96f, 2f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0f, Leader = 2.72f },
        new Scene { Name = "card", Who = 0, Prey = new[] { 16.6f, 16.6f, 225f, 0f }, Hunter = new[] { -16.6f, -16.6f, 45f, 0f }, Night = 0.0085f, Seconds = 1f },
        new Scene { Name = "cardmonster", Who = 1, Prey = new[] { 16.6f, 16.6f, 225f, 0f }, Hunter = new[] { -16.6f, -16.6f, 45f, 0f }, Night = 0.0085f, Seconds = 1f },
        new Scene { Name = "snared", Who = 1, Hunter = new[] { 2.4f, 16f, 180f, -8f }, Prey = new[] { 2.5f, 10f, 182f, 0f }, Runs = Go(1f), Night = 0.5f, Ago = 0.5f, Seconds = 0.9f, Then = (g, p, m) => { g.PlaceTrap(NightTrap.Kind.Bear, m.Feet); } },
        new Scene { Name = "wall", Who = 0, Prey = new[] { 0f, -16f, 0f, 4f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0.2f, First = Carry },
        // What's said about a trap: some way off, close by, with full hands, and once it's taken.
        new Scene { Name = "trapfar", Who = 0, Prey = new[] { 0f, -18f, 0f, -2f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0.2f, First = (g, p, m) => Lay(g, 0.6f, -8.5f, NightTrap.Kind.Bear) },
        new Scene { Name = "trapnear", Who = 0, Prey = new[] { 0f, -18f, 0f, -10f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0.2f, First = (g, p, m) => { p.Take(NightTrap.Kind.Bear); Lay(g, -0.3f, -14.6f, NightTrap.Kind.Tar); } },
        new Scene { Name = "trapfull", Who = 0, Prey = new[] { 0f, -18f, 0f, -10f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0.2f, First = (g, p, m) => { Carry(g, p, m); p.Take(NightTrap.Kind.Tar); Lay(g, 0.3f, -14.6f, NightTrap.Kind.Bear); } },
        new Scene { Name = "traptaken", Who = 0, Prey = new[] { 0f, -18f, 0f, 0f }, Hunter = new[] { 14f, 14f, 80f, 0f }, Night = 0.2f, Ago = 0.7f, Then = (g, p, m) => Lay(g, 0f, -17.6f, NightTrap.Kind.Tar) },
        new Scene { Name = "graves", Who = 0, Prey = new[] { 6.6f, -5.4f, 118f, 0f }, Hunter = new[] { 13.5f, -10.2f, 300f, 0f }, Night = 0.15f, First = Carry },
        new Scene { Name = "dark", Who = 0, Prey = new[] { 2.5f, 15f, 172f, 2f }, Hunter = new[] { -14f, 14f, 80f, 0f }, Night = 0.2f, Seconds = 0.6f, Runs = new FpsInput { Crouch = true }, First = (g, p, m) => { Carry(g, p, m); Get(p, "torch").GetType().GetField("enabled").SetValue(Get(p, "torch"), false); foreach (string s in new[] { "torchGlow", "beam", "beamSeen" }) ((GameObject)Get(p, s)).SetActive(false); } },
        new Scene { Name = "calm", Who = 0, Calm = true, Prey = new[] { -7.2f, 0.4f, -96f, 2f }, Hunter = new[] { -16.6f, -0.9f, 80f, 0f }, Hunts = Go(0.35f), Night = 0.42f, First = Carry },
    };

    // The models, close by: dotnet run -- --models, then node see.js --raw.
    static Scene Look(string name, int who, float x, float y, float z, float ty, float wide, Action<UntilSunrise, Survivor, NightMonster> then = null, FpsInput moves = default, float tx = 0f, float tz = 0f)
    {
        float[] here = { 2.5f, 13f, 0f, 0f }, away = { 14f, -14f, 0f, 0f };
        return new Scene { Name = name, Who = who, Prey = who == 1 ? here : away, Hunter = who == 1 ? away : here, Runs = moves, Hunts = moves, Night = 0.1f, Seconds = 0.6f, Ago = 0.13f, Then = then, From = new[] { x, y, z }, To = new[] { tx, ty, tz }, Wide = wide };
    }
    static readonly Scene[] models =
    {
        Look("m-front", 0, 0.7f, 1.6f, 4.2f, 1.25f, 40f), Look("m-side", 0, 4.2f, 1.5f, 0.6f, 1.25f, 40f), Look("m-back", 0, -1.6f, 1.9f, -4f, 1.25f, 40f),
        Look("m-head", 0, 0.75f, 2.0f, 1.75f, 1.98f, 38f, tz: 0.55f), Look("m-chest", 0, 0.35f, 1.5f, 1.9f, 1.55f, 42f, tz: 0.2f), Look("m-walk", 0, 3.6f, 1.3f, 2.2f, 1.2f, 40f, null, Go(1f)),
        Look("s-front", 1, 0.5f, 1.4f, 3.1f, 0.95f, 40f), Look("s-side", 1, -3.1f, 1.3f, 0.5f, 0.95f, 40f), Look("s-back", 1, 1.0f, 1.5f, -3f, 0.95f, 40f),
        Look("s-head", 1, 0.28f, 1.72f, 0.95f, 1.62f, 34f), Look("s-run", 1, 2.6f, 1.2f, 1.7f, 0.9f, 40f, null, Go(1f)), Look("s-hand", 1, 0.9f, 1.4f, 0.9f, 1.2f, 30f, tx: 0.2f, tz: 0.35f),
    };

    /// <summary>The first trap that lies about, moved here.</summary>
    static void Lay(UntilSunrise g, float x, float z, NightTrap.Kind kind) => ((List<NightTrap>)Get(g, "traps")).First(t => t.State == NightTrap.Stage.Loose && t.Type == kind).transform.position = new Vector3(x, 0f, z);

    static void Carry(UntilSunrise g, Survivor p, NightMonster m) { p.Take(NightTrap.Kind.Bear); p.Take(NightTrap.Kind.Tar); }

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    internal static object Get(object on, string name) => on.GetType().GetField(name, Any).GetValue(on);
    internal static void Set(object on, string name, object v)
    {
        for (var t = on.GetType(); t != null; t = t.BaseType)
        {
            if (t.GetProperty(name, Any | BindingFlags.DeclaredOnly) is PropertyInfo p && p.GetSetMethod(true) != null) { p.SetValue(on, v); return; }
            if (t.GetField(name, Any | BindingFlags.DeclaredOnly) is FieldInfo f) { f.SetValue(on, v); return; }
        }
        throw new Exception(name);
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
    internal static string work = Path.Combine(Folder(), "..", "..", "Art", "UntilSunrise", "work");
    static string L(params float[] v) => "[" + string.Join(",", v.Select(f => f.ToString("0.######", CultureInfo.InvariantCulture))) + "]";
    static string L(Color c) => L(c.r, c.g, c.b, c.a);
    static string L(Matrix4x4 m) => L(m.X.x, m.X.y, m.X.z, 0f, m.Y.x, m.Y.y, m.Y.z, 0f, m.Z.x, m.Z.y, m.Z.z, 0f, m.At.x, m.At.y, m.At.z, 1f);

    static void Main(string[] args)
    {
        Directory.CreateDirectory(work);
        foreach (string old in Directory.GetFiles(work, "*.scene.*")) File.Delete(old);
        bool film = args.Contains("--reel"), close = args.Contains("--models");
        args = args.Where(a => !a.StartsWith("--")).ToArray();
        foreach (var s in film ? reel : close ? models : scenes) if (args.Length == 0 || args.Contains(s.Name)) { Play(s, film); Console.Write(s.Name + " "); }
        // The pictures the words are made of.
        using var to = new BinaryWriter(File.Create(Path.Combine(work, "pictures.bin")));
        foreach (var t in GUI.Pictures.Prepend((Texture2D)Shader.Pictures["_NightNoise"])) { to.Write(t.width); to.Write(t.height); foreach (var c in t.Pixels) { to.Write(c.r); to.Write(c.g); to.Write(c.b); to.Write(c.a); } }
        Console.WriteLine();
    }

    static void Play(Scene s, bool film)
    {
        meshes.Clear();
        using var to = new BinaryWriter(File.Create(Path.Combine(work, s.Name + ".scene.bin")));
        while (GameObject.All.Count > 0) UnityEngine.Object.Destroy(GameObject.All[0]);
        UnityEngine.Random.Seed(s.Seed);
        NightFilm.Flicker = !s.Calm;
        GameManager.Who = s.Who;
        Controls.Held[0] = Controls.Held[1] = default;
        Time.time = Time.unscaledTime = 40f + s.Night * 7f;
        Time.deltaTime = Time.unscaledDeltaTime = Dt;
        typeof(UntilSunrise).GetField("lastMonster", Any).SetValue(null, 1 - s.Monster);
        var game = new GameObject("Until Sunrise").AddComponent<UntilSunrise>();
        game.BuildWorld();
        var yard = GameObject.All.First(g => g.name == "Yard").transform;
        yard.localRotation = Quaternion.identity;
        var prey = (Survivor)Get(game, "prey"); var hunter = (NightMonster)Get(game, "hunter");
        void Stand(NightActor a, float[] v) { a.transform.position = new Vector3(v[0], 1f, v[1]); a.transform.rotation = Quaternion.Euler(0f, v[2], 0f); Set(a, "pitch", v[3]); }
        Stand(prey, s.Prey); Stand(hunter, s.Hunter);
        var yardOf = (Graveyard)Get(game, "yard");
        Physics.SyncTransforms();
        typeof(Graveyard).GetMethod("BuildMap", Any).Invoke(yardOf, null);
        foreach (var t in ((List<NightTrap>)Get(game, "traps")).ToArray()) if (t.transform.position.magnitude < 0.01f || Physics.OverlapCapsule(t.transform.position + Vector3.up * 0.6f, t.transform.position + Vector3.up, 0.5f).Length > 0) t.transform.position = yardOf.RandomSpot();
        s.First?.Invoke(game, prey, hunter);
        if (s.Leader < 0f) game.StartRound();
        Controls.Held[1 - s.Monster] = s.Runs; Controls.Held[s.Monster] = s.Hunts;
        if (s.Leader < 0f) Set(game, "TimeLeft", UntilSunrise.NightSeconds * (1f - s.Night) + (s.Night > 0.999f ? 0.02f : s.Seconds));
        bool done = false;
        int shot = 0;
        UI.Begin();
        for (float t = 0f; t < s.Seconds; t += Dt)
        {
            Time.time += Dt; Time.unscaledTime += Dt; Time.frameCount++;
            if (!done && s.Then != null && t >= s.Seconds - s.Ago) { done = true; s.Then(game, prey, hunter); }
            GameObject.Everybody();
            GUI.Inked.Clear(); GUI.Shown.Clear();
            UI.Begin();
            game.DrawHud(game.HudData());
            if (s.Leader >= 0f) game.DrawCountdown(film ? s.Leader - t : s.Leader);
            if (!film || t < s.Seconds - s.Reel + shot / 18f) continue;
            Time.frameCount++;
            Write(s, to, $"{s.Name}-{shot++:000}");
        }
        if (film) return;
        // The film looks at the picture before the words of that frame are drawn: one more.
        Time.frameCount++;
        if (s.From != null) Aim(s, s.Who == 0 ? (NightActor)prey : hunter, s.Who == 0 ? (NightActor)hunter : prey);
        Write(s, to, s.Name);
    }

    /// <summary>Takes a player's eyes off them, and has them look at the other one.</summary>
    static void Aim(Scene s, NightActor from, NightActor at)
    {
        Vector3 On(float[] v) => at.transform.position + Vector3.down + new Vector3(v[0], v[1], v[2]);
        var cam = (Camera)Get2(from, "cam");
        foreach (var l in GameObject.All.SelectMany(g => g.Parts.OfType<Light>())) if (l.type != LightType.Directional) l.enabled = false;
        ((Transform)Get2(from, "hands")).localScale = Vector3.zero;
        cam.transform.position = On(s.From);
        cam.transform.rotation = Quaternion.LookRotation(On(s.To) - On(s.From));
        cam.fieldOfView = s.Wide;
        var side = cam.transform.right;
        Make.Lamp(null, On(s.From) + side * -2f + Vector3.up * 1.6f, Color.white, 12f, 2.2f);
        Make.Lamp(null, On(s.To) + side * 1.8f + Vector3.up * 1.2f - cam.transform.forward * -1.2f, Color.white, 6f, 1.3f);
        GUI.Inked.Clear(); GUI.Shown.Clear();
        foreach (var g in GameObject.All) if (g.GetComponent<MeshRenderer>() is MeshRenderer r && r.sharedMaterial.shader.name is "GroundMist" or "LightBeam" or "SoftSmoke") r.enabled = false;
    }
    static object Get2(object on, string name) { for (var t = on.GetType(); ; t = t.BaseType) if (t.GetField(name, Any | BindingFlags.DeclaredOnly) is FieldInfo f) return f.GetValue(on); }

    static readonly List<(Mesh Of, string Where)> meshes = new List<(Mesh, string)>();

    /// <summary>A camera of a film's own, seen in place of the players'.</summary>
    internal static Camera filming;

    internal static void Write(Scene s, BinaryWriter to, string name)
    {
        var things = new List<string>();
        foreach (var go in GameObject.All)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r == null || !r.enabled || !go.activeInHierarchy) continue;
            var mesh = go.GetComponent<MeshFilter>().sharedMesh; var m = r.sharedMaterial;
            int which = meshes.FindIndex(q => ReferenceEquals(q.Of, mesh));
            if (which < 0) { which = meshes.Count; meshes.Add((mesh, Put(mesh, to))); }
            string look = m.shader.name;
            things.Add($"{{\"mesh\":{which},\"look\":\"{look}\",\"name\":\"{go.name}\",\"layer\":{go.layer},\"at\":{L(go.transform.localToWorldMatrix)},\"color\":{L(m.color)},\"kind\":{L(m.GetFloat("_Kind"), m.GetFloat("_Glossiness"), m.GetFloat("_Metallic"))},\"casts\":{(r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ? "true" : "false")}}}");
        }
        var lights = GameObject.All.SelectMany(g => g.Parts.OfType<Light>()).Where(l => l.enabled && l.gameObject.activeInHierarchy && l.intensity > 0f).Select(l =>
            $"{{\"type\":\"{l.type}\",\"color\":{L(l.color)},\"power\":{L(l.intensity)},\"range\":{l.range.ToString(CultureInfo.InvariantCulture)},\"angle\":{l.spotAngle.ToString(CultureInfo.InvariantCulture)},\"dark\":{l.shadowStrength.ToString(CultureInfo.InvariantCulture)},\"mask\":{l.cullingMask},\"at\":{L(l.transform.position.x, l.transform.position.y, l.transform.position.z)},\"way\":{L(l.transform.forward.x, l.transform.forward.y, l.transform.forward.z)},\"up\":{L(l.transform.up.x, l.transform.up.y, l.transform.up.z)}}}");
        var eyes = new List<string>();
        for (int p = 0; p < 2; p++)
        {
            if (filming != null ? p != 0 : !GameManager.ViewportFor(p).HasValue) continue;
            var c = filming != null ? filming : GameObject.All.SelectMany(g => g.Parts.OfType<PlayerView>()).First(v => v.Player == p).GetComponent<Camera>();
            var film = c.GetComponent<NightFilm>();
            film.GetType().GetMethod("OnRenderImage", Any).Invoke(film, new object[] { new RenderTexture((int)(Screen.width * c.rect.width), Screen.height, 0), null });
            var made = Material.All.Last(m => m.shader.name == "NightFilm");
            eyes.Add($"{{\"part\":{L(c.rect.x, c.rect.y, c.rect.width, c.rect.height)},\"at\":{L(c.transform.localToWorldMatrix)},\"fov\":{c.fieldOfView.ToString(CultureInfo.InvariantCulture)},\"near\":{L(c.nearClipPlane)},\"far\":{L(c.farClipPlane)},\"mask\":{c.cullingMask},\"back\":{L(c.backgroundColor)},\"film\":{{{string.Join(",", made.Vectors.Select(v => $"\"{v.Key}\":{L(v.Value.x, v.Value.y, v.Value.z, v.Value.w)}"))}}}}}");
        }
        string air = $"\"sky\":{L(RenderSettings.ambientSkyColor)},\"side\":{L(RenderSettings.ambientEquatorColor)},\"ground\":{L(RenderSettings.ambientGroundColor)},\"fog\":{L(RenderSettings.fogColor)},\"thick\":{L(RenderSettings.fogDensity)}";
        File.WriteAllText(Path.Combine(work, name + ".scene.json"), $"{{\"bin\":\"{s.Name}\",\"time\":{Time.time.ToString(CultureInfo.InvariantCulture)},{air},\"meshes\":[{string.Join(",", meshes.Select(m => m.Where))}],\"things\":[{string.Join(",\n", things)}],\"lights\":[{string.Join(",\n", lights)}],\"eyes\":[{string.Join(",\n", eyes)}],\"ink\":[{string.Join(",\n", GUI.Inked)}],\"shown\":[{string.Join(",\n", GUI.Shown)}]}}");
    }

    static string Put(Mesh m, BinaryWriter to)
    {
        long at = to.BaseStream.Position;
        for (int i = 0; i < m.vertices.Length; i++) { var c = m.colors.Length > 0 ? m.colors[i] : Color.white; var n = m.normals[i]; foreach (float v in new[] { m.vertices[i].x, m.vertices[i].y, m.vertices[i].z, n.x, n.y, n.z, c.r, c.g, c.b, c.a }) to.Write(v); }
        long corners = to.BaseStream.Position;
        foreach (int i in m.triangles) to.Write(i);
        return $"{{\"points\":{at},\"index\":{corners},\"corners\":{m.triangles.Length}}}";
    }
}
