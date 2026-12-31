using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

/// <summary>
/// The intro of Until Sunrise, as a mockup: a cutscene with the game's own graveyard, monster, survivor, bear trap and film.
/// dotnet run [-- seconds ...] writes every frame (or only those at the given moments) into Art/Night/work/intro for
/// Tools/NightFrames/see.js to draw, and cues.json for sound.py.
/// </summary>
static class Intro
{
    const int Fps = 24;
    const float Dt = 1f / Fps;

    // When each shot begins.
    const float Strike = 1.0f, Build = 4.8f, Face = 9.0f, Hunt = 13.0f, Trap = 16.4f, Far = 19.6f, Pull = 23.2f, Title = 26.6f, End = 30.5f;
    const float Snap = Trap + 0.8f;

    /// <summary>The bolts: when, and how bright.</summary>
    static readonly (float At, float Power)[] Bolts = { (Strike, 1f), (Strike + 0.21f, 0.7f), (2.9f, 1f), (3.06f, 0.55f), (3.2f, 0.95f), (6.9f, 0.45f), (Title, 1f), (Title + 0.17f, 0.6f) };

    // The row north of the chapel is the longest straight run in the yard; the chase is on it.
    const float Row = 6.6f, TrapX = -1.5f;

    static UntilSunrise game;
    static Survivor prey;
    static NightMonster hunter;
    static Camera cam;
    static Light torch, bolt, fill;
    static NightTrap trap;
    static readonly List<(float At, string Who, float Loud)> steps = new List<(float, string, float)>();

    static object Get(object on, string name)
    {
        for (var t = on.GetType(); t != null; t = t.BaseType)
            if (t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is FieldInfo f) return f.GetValue(on);
        throw new Exception(name);
    }
    static T Get<T>(object on, string name) => (T)Get(on, name);
    static void Set(object on, string name, object v) => Frames.Set(on, name, v);

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
    static float Span(float from, float to, float t) => Mathf.Clamp01((t - from) / (to - from));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    /// <summary>How much of the lightning is in the air.</summary>
    static float Flash(float t)
    {
        float f = 0f;
        foreach (var (at, power) in Bolts)
            if (t >= at - 0.001f) f = Mathf.Max(f, power * Mathf.Exp(-(t - at) * (at == 3.2f || at == Title + 0.17f ? 2.6f : at == Strike + 0.21f ? 3.2f : 9f)));
        return f;
    }

    // ---------------------------------------------------------------- where everybody is

    /// <summary>A place on the ground, which way they face, and how fast they're running (1: flat out).</summary>
    struct Spot { public Vector3 At; public float Yaw, Run; }

    static Spot At(float x, float z, float yaw, float run) => new Spot { At = V(x, 1f, z), Yaw = yaw, Run = run };

    static Spot PreyAt(float t)
    {
        if (t < Face) return At(7f - 1.7f * Mathf.Max(0f, t - Strike), -7.6f, -90f, 0.55f); // where the chapel doesn't hide them
        if (t < Hunt) return At(7f - 4.6f * (t - Face), Row, -90f, 0.9f);
        if (t < Trap) return At(HunterAt(t).At.x - Mathf.Lerp(5.6f, 2.7f, Span(Hunt, Trap, t)), Row + 0.3f * Mathf.Sin((t - Hunt) * 2.3f), -90f, 1f);
        if (t < Far) return At(-12f, -12f, 0f, 0f);
        // South of the chapel, far from it: running, the howl, and pulling up to look back.
        const float from = -8.2f, speed = 4.8f, hears = Far + 1.15f, stops = 0.9f;
        float u = t - Far, k = Mathf.Clamp(t - hears, 0f, stops);
        float x = from + speed * Mathf.Min(u, hears - Far) + speed * (k - k * k / (2f * stops));
        return At(x, -7.6f, 90f, t < hears ? 0.9f : 0.9f * (1f - k / stops));
    }

    static Spot HunterAt(float t)
    {
        if (t < Face) return At(13.6f, -15f + 1.5f * Mathf.Max(0f, t - Strike), 0f, 0.3f); // among the graves
        if (t < Hunt) return At(PreyAt(t).At.x + Mathf.Lerp(10.5f, 7f, Span(Face, Hunt, t)), Row + 0.2f, -90f, 1f);
        if (t < Trap) return At(9.3f - 5.2f * (t - Hunt), Row, -90f, 1f);
        return At(TrapX + 5.4f * Mathf.Max(0f, Snap - t), Row, -90f, t < Snap ? 0.95f : 0f);
    }

    // ---------------------------------------------------------------- the film

    static void Main(string[] args)
    {
        var moments = args.Select(a => float.Parse(a, CultureInfo.InvariantCulture)).ToArray();
        Frames.work = Path.Combine(Folder(), "..", "..", "Art", "Night", "work", "intro");
        if (Directory.Exists(Frames.work)) Directory.Delete(Frames.work, true);
        Directory.CreateDirectory(Frames.work);

        UnityEngine.Random.Seed(5);
        GameManager.Who = 0; // the survivor's camera is the one that films
        Time.time = Time.unscaledTime = 40f;
        Time.deltaTime = Time.unscaledDeltaTime = Dt;
        typeof(UntilSunrise).GetField("lastMonster", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 0);
        game = new GameObject("Until Sunrise").AddComponent<UntilSunrise>();
        game.BuildWorld();
        GameObject.All.First(g => g.name == "Yard").transform.localRotation = Quaternion.identity;
        prey = (Survivor)Get(game, "prey");
        hunter = (NightMonster)Get(game, "hunter");
        Physics.SyncTransforms();
        game.StartRound();
        Set(game, "TimeLeft", UntilSunrise.NightSeconds * 0.8f);

        // No traps lying about: there is one, and it's waiting.
        var loose = Get<List<NightTrap>>(game, "traps");
        foreach (var t in loose) UnityEngine.Object.Destroy(t.gameObject);
        loose.Clear();
        trap = NightTrap.Create(game, V(TrapX - 0.05f, 0f, Row + 0.17f), NightTrap.Kind.Bear, NightTrap.Stage.Set, prey.Index);
        trap.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var marker = (Transform)Get(trap, "marker");
        UnityEngine.Object.Destroy(marker.gameObject);
        Set(trap, "marker", null);

        // The flashlight stays with them when the camera leaves their eyes.
        cam = Get<Camera>(prey, "cam");
        torch = Get<Light>(prey, "torch");
        var mount = new GameObject("Torch mount").transform;
        torch.transform.SetParent(mount, false);
        bolt = Make.Sun(game.transform, Color.white, 0f, new Vector3(58f, 25f, 0f));
        fill = Make.Lamp(null, Vector3.zero, Color.white, 6f, 0f);

        var sky = RenderSettings.ambientSkyColor; var side = RenderSettings.ambientEquatorColor; var ground = RenderSettings.ambientGroundColor;
        var fog = RenderSettings.fogColor;
        var scene = new Frames.Scene { Name = "intro" };
        using var to = new BinaryWriter(File.Create(Path.Combine(Frames.work, "intro.scene.bin")));
        int frames = Mathf.RoundToInt(End * Fps), written = 0;
        for (int n = 0; n < frames; n++)
        {
            float t = n * Dt;
            Time.time += Dt; Time.unscaledTime += Dt; Time.frameCount++;

            Spot p = PreyAt(t), h = HunterAt(t);
            Controls.Held[prey.Index] = new FpsInput { Move = new Vector2(0f, p.Run) };
            Controls.Held[hunter.Index] = new FpsInput { Move = new Vector2(0f, h.Run) };
            Put(prey, p);
            Put(hunter, h);
            Set(hunter, "pitch", -7f);
            if (n == Mathf.RoundToInt(Far * Fps)) { Set(prey, "Planar", V(4.3f, 0f, 0f)); }
            float preyStride = Get<float>(prey, "stride"), hunterStride = Get<float>(hunter, "stride");

            GameObject.Everybody();

            Put(prey, p);
            Put(hunter, h);
            Step(t, "prey", preyStride, Get<float>(prey, "stride"));
            Step(t, "hunter", hunterStride, Get<float>(hunter, "stride"));
            if (n == Mathf.RoundToInt(Snap * Fps))
            {
                // Not Trigger(): its sparks are meant to be seen from further off than this camera is.
                Set(trap, "State", NightTrap.Stage.Sprung);
                var at = trap.transform.position + V(0f, 0.25f, 0f);
                Fx.Sparks(game.transform, at, Color.white, 26, 4.5f, 0.035f, 0.45f, 10f);
                for (int i = 0; i < 8; i++) Fx.Smoke(game.transform, at, new Color(0.3f, 0.28f, 0.25f, 0.3f), 0.22f, 0.8f, 0.9f, Quaternion.Euler(0f, i * 45f, 0f) * V(1.8f, 0.35f, 0f), 3f);
                hunter.Snare(trap);
            }
            if (t >= Snap) Set(hunter, "held", 100f); // it doesn't get out again
            Act(t);
            mount.SetPositionAndRotation(prey.transform.position + V(0f, 0.55f, 0f) + prey.transform.forward * 0.25f, prey.transform.rotation * Quaternion.Euler(8f, 0f, 0f));

            // Light and air. High up there has to be less fog, or there's nothing but fog.
            float flash = Flash(t), high = Mathf.Clamp01((Shoot(t) - 2.5f) / 22f);
            RenderSettings.fogDensity = Mathf.Lerp(0.045f, 0.0075f, Mathf.Sqrt(high));
            float more = 1f + flash * 0.9f + high * 0.25f;
            RenderSettings.ambientSkyColor = sky * more; RenderSettings.ambientEquatorColor = side * more; RenderSettings.ambientGroundColor = ground * more;
            RenderSettings.fogColor = fog * (t < Face ? Mathf.Lerp(0.45f, 1.3f, flash) : 1f);
            cam.backgroundColor = RenderSettings.fogColor;
            bolt.intensity = Mathf.Max(2.3f * flash, t >= Pull ? 0.55f * high : 0f); // a little more moon, over the whole map at the end
            bolt.enabled = bolt.intensity > 0.02f;

            var mood = Mood(t, flash, high);
            NightFilm.Set(prey.Index, mood);
            UI.Begin();
            GUI.Inked.Clear(); GUI.Shown.Clear();
            Words(t);

            if (moments.Length > 0 && !moments.Any(m => Mathf.RoundToInt(m * Fps) == n)) continue;
            Time.frameCount++;
            Frames.Write(scene, to, $"intro-{n:0000}");
            written++;
        }

        using (var pictures = new BinaryWriter(File.Create(Path.Combine(Frames.work, "pictures.bin"))))
            foreach (var t in GUI.Pictures.Prepend((Texture2D)Shader.Pictures["_NightNoise"])) { pictures.Write(t.width); pictures.Write(t.height); foreach (var c in t.Pixels) { pictures.Write(c.r); pictures.Write(c.g); pictures.Write(c.b); pictures.Write(c.a); } }
        Cues();
        Console.WriteLine($"{written} frames");
    }

    static void Put(NightActor who, Spot s)
    {
        who.transform.position = s.At;
        who.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
    }

    static void Step(float t, string who, float before, float after)
    {
        if (Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(after / Mathf.PI)) steps.Add((t, who, 1f));
    }

    // ---------------------------------------------------------------- acting, over the game's own animation

    static void Act(float t)
    {
        var upper = Get<Transform>(prey, "upper");
        float back = 0f;
        if (t >= Face && t < Hunt) back = 68f * (Ease(Span(Face + 1.9f, Face + 2.4f, t)) - Ease(Span(Face + 3.0f, Face + 3.45f, t)));
        if (t >= Hunt && t < Trap) back = -72f * (Ease(Span(Hunt + 1.5f, Hunt + 1.85f, t)) - Ease(Span(Hunt + 2.4f, Hunt + 2.75f, t)));
        if (t >= Far) back = -105f * Ease(Span(Far + 1.45f, Far + 2.2f, t)) + 18f * Mathf.Sin((t - Pull) * 1.1f) * Span(Pull, Pull + 1f, t);
        if (back != 0f) upper.localRotation = Quaternion.Euler(0f, back, 0f) * upper.localRotation;

        // One swipe that comes up short.
        if (Mathf.RoundToInt(t * Fps) == Mathf.RoundToInt((Trap - 0.6f) * Fps)) { Set(hunter, "clawT", 0f); Set(hunter, "clawLeft", false); }

        if (t < Snap + 0.55f) return;
        // Head back, jaws wide: the howl.
        float up = Ease(Span(Snap + 0.55f, Snap + 1.15f, t)), shake = Mathf.Sin(t * 31f);
        var head = Get<Transform>(hunter, "head"); var jaw = Get<Transform>(hunter, "jaw"); var torso = Get<Transform>(hunter, "torso");
        torso.localRotation = Quaternion.Euler(Mathf.Lerp(24f, -6f, up), shake * 4f, shake * 2f);
        head.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, -62f, up), shake * 7f, shake * 5f);
        jaw.localRotation = Quaternion.Euler(Mathf.Lerp(8f, 40f, up) + shake * 3f, 0f, 0f);
        foreach (var (arm, fore, s) in new[] { ("armL", "foreL", -1f), ("armR", "foreR", 1f) })
        {
            Get<Transform>(hunter, arm).localRotation = Quaternion.Euler(Mathf.Lerp(-26f, 14f, up), 0f, s * Mathf.Lerp(13f, 48f, up));
            Get<Transform>(hunter, fore).localRotation = Quaternion.Euler(-30f + shake * 6f, 0f, 0f);
        }
    }

    // ---------------------------------------------------------------- the camera

    static void Aim(Vector3 eye, Vector3 at, float fov, float roll = 0f)
    {
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.LookRotation(at - eye) * Quaternion.Euler(0f, 0f, roll);
        cam.fieldOfView = fov;
    }

    /// <summary>A hand that isn't quite steady, or a blow to the camera.</summary>
    static Vector3 Shake(float t, float much) => V(Mathf.Sin(t * 23.1f) + 0.5f * Mathf.Sin(t * 57f), Mathf.Sin(t * 31.7f + 1f) + 0.5f * Mathf.Sin(t * 49f), Mathf.Sin(t * 19f + 2f)) * much;

    static readonly Vector3 Over = new Vector3(1.5f, 43f, -28f), OverAt = new Vector3(0f, 0f, 0f);

    /// <summary>Puts the camera where it is at this moment, and says how high that is.</summary>
    static float Shoot(float t)
    {
        var hands = Get<Transform>(prey, "hands"); var claws = Get<Transform>(hunter, "hands");
        bool pov = t >= Hunt && t < Trap;
        hands.localScale = Vector3.zero;
        trap.gameObject.SetActive(!pov);
        claws.localScale = pov ? Vector3.one : Vector3.zero;
        Get<GameObject>(prey, "beam").SetActive(false);
        Get<GameObject>(prey, "torchGlow").SetActive(t < Face || t >= Pull + 1.5f);
        Get<GameObject>(prey, "torchGlow").transform.localScale = Vector3.one * (t >= Build - 1f && t < Face ? 1.1f + 2.6f * (1f - Span(Face - 1.2f, Face - 0.2f, t)) : 1.1f);
        if (!pov) foreach (var print in (IEnumerable)Get(game, "prints")) ((GameObject)Get(print, "Go")).SetActive(false);
        // Each camera leaves out what isn't its own to see.
        cam.cullingMask = pov ? Get<Camera>(hunter, "cam").cullingMask : -1;
        fill.intensity = 0f;
        fill.range = 6f;

        Vector3 who = prey.transform.position, feet = who - V(0f, 1f, 0f);
        // Seen from far up, their light is what finds them.
        void Lantern(float much) { fill.transform.position = feet + prey.transform.forward * 1.2f + V(0f, 2.4f, 0f); fill.range = 8f; fill.intensity = much; }
        if (t < Build)
        {
            float k = Span(0f, Build, t);
            Aim(Vector3.Lerp(Over, V(0.5f, 39f, -26f), k), OverAt, 50f);
            Lantern(1.6f);
        }
        else if (t < Face)
        {
            // Down towards the only light that moves, slowly and then all at once.
            float k = Span(Build, Face, t), dive = k * k * k;
            var near = feet + V(7f, 4.2f, 0.4f); // from behind them, down the row
            Aim(Vector3.Lerp(V(0.5f, 39f, -26f), near, 0.28f * k + 0.72f * dive), Vector3.Lerp(OverAt, feet + V(0f, 1.2f, 0f), Ease(k * 1.25f)), Mathf.Lerp(50f, 36f, dive));
            Lantern(Mathf.Lerp(3.2f, 0.8f, dive));
        }
        else if (t < Hunt)
        {
            // Backing away in front of the face.
            float k = Span(Face, Hunt, t);
            var face = feet + V(-0.16f, 1.68f, 0f);
            var eye = face + V(-Mathf.Lerp(1.75f, 1.2f, Ease(k)), 0.02f, Mathf.Lerp(-0.45f, 0.28f, Ease(k))) + Shake(t, 0.008f) + V(0f, 0.018f * Mathf.Sin(t * 11f), 0f);
            Aim(eye, face + V(0f, -0.025f, 0f) + Shake(t + 5f, 0.006f), 30f, Mathf.Sin(t * 1.7f) * 2.5f);
            fill.transform.position = eye + V(0.1f, 0.5f, -0.6f);
            fill.intensity = 0.75f;
        }
        else if (pov)
        {
            var own = Get<Camera>(hunter, "cam").transform;
            cam.transform.position = own.position + Shake(t, 0.018f);
            cam.transform.rotation = own.rotation * Quaternion.Euler(0f, 0f, 2.4f * Mathf.Sin(t * 8.5f));
            cam.fieldOfView = 76f - 8f * Ease(Span(Hunt, Trap, t));
            // It sees them pale as a ghost.
            fill.transform.position = feet - prey.transform.forward * -0.2f + V(1.3f, 2.1f, 0.3f);
            fill.range = 3.6f;
            fill.intensity = 1.1f;
        }
        else if (t < Far)
        {
            float k = Ease(Span(Snap + 0.45f, Snap + 1.3f, t)), hit = t >= Snap ? Mathf.Exp(-(t - Snap) * 7f) : 0f;
            var jaws = V(TrapX, 0.22f, Row + 0.15f);
            var low = V(TrapX - 1.55f, 0.5f, Row + 1.35f);
            var wide = V(TrapX - 3.3f, 0.8f, Row + 1.75f);
            var eye = Vector3.Lerp(low, wide, k) + V(-0.12f, 0f, 0.05f) * Span(Snap + 1.3f, Far, t) + Shake(t, 0.07f * hit + 0.006f);
            Aim(eye, Vector3.Lerp(jaws, V(TrapX, 1.75f, Row), k) + Shake(t + 3f, 0.05f * hit), Mathf.Lerp(40f, 52f, k), 6f * (1f - k) - 3f * k);
            fill.transform.position = V(TrapX - 1f, 1.1f, Row + 1.2f);
            fill.intensity = Mathf.Lerp(0.7f, 0.45f, k);
        }
        else
        {
            // Ahead of them, on the chapel side; then up and away until it's all there is.
            float since = Mathf.Min(t, Pull) - Far;
            var stands = PreyAt(Mathf.Min(t, Pull)).At - V(0f, 1f, 0f);
            var near = stands + V(Mathf.Lerp(3.1f, 2.3f, Ease(since / (Pull - Far))), 1.6f, 1.75f);
            var nearAt = stands + V(0f, 1.42f, 0f);
            float k = Span(Pull, Title + 0.6f, t), drift = Span(Pull, End, t);
            float rise = Ease(k), along = Ease(Mathf.Clamp01((k - 0.08f) / 0.92f));
            var far = V(0f, 44f, -28.5f) + V(0f, 2.2f, -1.6f) * drift;
            var eye = V(Mathf.Lerp(near.x, far.x, along), Mathf.Lerp(near.y, far.y, rise), Mathf.Lerp(near.z, far.z, along));
            var at = Vector3.Lerp(nearAt, V(0f, 0f, 4.5f), Ease(Mathf.Clamp01(k * 1.1f)));
            Aim(eye + Shake(t, 0.006f * (1f - k)), at, Mathf.Lerp(44f, 52f, rise));
            if (rise < 0.5f) { fill.transform.position = near + V(-0.4f, 0.5f, 0.2f); fill.intensity = 0.6f * (1f - 2f * rise); }
            else Lantern(1.8f * (2f * rise - 1f));
        }
        fill.enabled = fill.intensity > 0f;
        return cam.transform.position.y;
    }

    static NightFilm.Mood Mood(float t, float flash, float high)
    {
        var m = new NightFilm.Mood { Leader = -1f, Light = 1.1f + 0.45f * high };
        if (t < Strike) m.Light = 0f;
        else if (t < Build) m.Light = 0.05f + 1.35f * flash + 0.28f * Span(3.5f, Build, t);
        else if (t < Face) { m.Light = Mathf.Lerp(0.8f, 1.2f, Span(Build, Face, t)) + 0.8f * flash; m.Fear = 0.7f * Span(Build + 1f, Face, t); m.Speed = 0.8f * Span(Face - 0.7f, Face, t); }
        else if (t < Hunt) { m.Light = 1.15f; m.Fear = 0.45f; m.Splice = Mathf.Max(0f, 0.55f - (t - Face) * 5f); }
        else if (t < Trap) { m.Light = 1.3f; m.Fear = 0.75f; m.Speed = 0.2f; m.Splice = Mathf.Max(0f, 0.35f - (t - Hunt) * 4f); }
        else if (t < Far) { m.Light = 1.2f; m.Jolt = t >= Snap ? Mathf.Exp(-(t - Snap) * 4f) : 0f; m.Splice = t >= Snap ? Mathf.Max(0f, 0.7f - (t - Snap) * 5f) : 0f; m.Fear = 0.25f; }
        else { m.Light += 0.55f * flash; m.Splice = t >= Title ? Mathf.Max(0f, 0.45f - (t - Title) * 3f) : 0f; }
        m.Light *= 1f - Span(End - 0.9f, End - 0.1f, t);
        return m;
    }

    /// <summary>The mode's name, in the hand the game's own cards are painted in.</summary>
    static void Words(float t)
    {
        float on = Span(Title, Title + 0.12f, t) * (1f - Span(End - 0.8f, End - 0.15f, t));
        if (on <= 0f || !NightFilm.Print(true)) return;
        var write = typeof(NightHud).GetMethod("Words", BindingFlags.Static | BindingFlags.NonPublic);
        float tall = 215f * (1f + 0.12f * Mathf.Exp(-(t - Title) * 9f) + 0.012f * (t - Title));
        write.Invoke(null, new object[] { "Until Sunrise", new Vector2(UI.W / 2f, 185f), tall, true, new Color(1f, 1f, 1f, on), 0f, 0.022f, false, 0f });
        NightFilm.Printed();
    }

    static void Cues()
    {
        string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        var all = new (string, float)[] { ("strike", Strike), ("build", Build), ("face", Face), ("hunt", Hunt), ("trap", Trap), ("snap", Snap), ("far", Far), ("pull", Pull), ("title", Title), ("end", End) };
        File.WriteAllText(Path.Combine(Frames.work, "cues.json"), "{" + string.Join(",", all.Select(c => $"\"{c.Item1}\":{N(c.Item2)}")) +
            $",\"bolts\":[{string.Join(",", Bolts.Select(b => $"[{N(b.At)},{N(b.Power)}]"))}],\"steps\":[{string.Join(",", steps.Select(s => $"[{N(s.At)},\"{s.Who}\"]"))}]}}");
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
