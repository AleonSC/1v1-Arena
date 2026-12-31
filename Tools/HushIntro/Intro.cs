using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Hushed;
using Hushed.Sim;
using Racing.Procedural;
using UnityEngine;

/// <summary>
/// The shots of the intro: where the camera is, who is where and where the trains are, frame by frame, into frames.json for
/// see.js; and the sound, into sound.wav. Times are in beats of the game's own music.
/// </summary>
static class Intro
{
    const int Fps = 30;
    public const float Beat = 5217f * 4f / 32000f; // 92 to the minute
    /// <summary>The beat each shot starts on, and the last one.</summary>
    public const float RedIn = 6f, RedFace = 12f, RedWaist = 16f, BlueIn = 19f, BlueFace = 24f, BlueWaist = 28f, Over = 31f, Zoom1 = 34f, Zoom2 = 35.5f, Zoom3 = 37f, Title = 38f, Last = 43.5f;

    static string N(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static string P(Vector3 q) => $"{N(q.x)},{N(q.y)},{N(q.z)}";
    static string Q(Quaternion q) => $"{N(q.x)},{N(q.y)},{N(q.z)},{N(q.w)}";
    static float Ease(float a, float b, float v) => Bend.Ease(a, b, v);
    static float Lerp(float a, float b, float k) => a + (b - a) * k;

    // ---------------------------------------------------------------- people

    static readonly string[] Kinds = { "Overcoat", "Lady", "Puffer", "Hoodie", "Trench", "Beret", "Suit", "Denim" };
    static readonly string[] Coats = { "4a4f5c", "8a3a44", "3f6a4e", "8a8f98", "b59b6c", "4a5a78", "2f3646", "5878a0", "6b5a48", "7d6a58", "2c3a4c", "5a6a58", "56584e", "8a6a50", "5c5448", "3c3f48" };
    static readonly string[] Legs = { "2b2d33", "39425a", "3a3530", "26262c", "4a4438" }, Hairs = { "3b2417", "1c1512", "5a4030", "8a8580", "c98a4a", "2a2220" }, Skins = { "e8b894", "8a5a3c", "d9a47e", "f0c4a4", "6a4430", "c98a64" }, Extras = { "8a5a3a", "c9a23a", "4a4038", "5a3a28", "6a7a5a", "d8d8d8" };
    static Dictionary<string, Vector3[]> rest;

    sealed class Actor
    {
        public string Name, Tints;
        public HushPose Pose;
        public Vector3 From, Vel, At;
        public float Yaw, Own;
        public Mood Mood;
        public HushPose.Habit Habit;
        public Func<float, float> Look;
        /// <summary>Degrees the pistol hand is drawn back behind the leg, by the world's time. Below -90: no pistol.</summary>
        public Func<float, float> Gun;
        float back = -180f;
        public bool Hero;
        public Vector3[] Round;
        Vector3 was; Vector2 going; bool placed;

        public void Step(float t, float dt)
        {
            At = From + Vel * t;
            if (Round != null)
                foreach (var p in Round)
                {
                    float aside = At.x - p.x, along = At.z - p.z;
                    if (Mathf.Abs(aside) < 0.75f) At.x += (aside < 0f ? -1f : 1f) * Mathf.Max(0f, 0.68f - Mathf.Abs(aside)) * Mathf.Exp(-along * along / 0.5f);
                }
            var step = Geo.Flat(At - was);
            if (!placed) step = Vector2.zero;
            placed = true; was = At;
            going = Vector2.Lerp(going, step / dt, 1f - Mathf.Exp(-14f * dt));
            float speed = going.magnitude;
            var way = speed > 0.12f ? new Vector2(Vector2.Dot(going, Geo.RightOf(Yaw)), Vector2.Dot(going, Geo.Heading(Yaw))) / speed : Vector2.zero;
            float look = Look != null ? Look(t) : Mathf.Sin(t * 0.6f + Own * 17f) * 11f;
            Pose.Person(new HushPose.Doing { Way = way, Speed = speed, Far = step.magnitude, Look = look, Time = t, Own = Own, Mood = Mood, Habit = Habit }, dt);
            back = Gun?.Invoke(t) ?? -180f;
            if (back < -90f) return;
            // The whole right arm swings from the shoulder, a little in against the coat.
            var swing = Bend.Euler(back, 0f, -3f); var shoulder = Pose.Joint[HushPose.ArmR];
            for (int i = HushPose.ArmR; i <= HushPose.HandR; i++) { Pose.Joint[i] = shoulder + swing * (Pose.Joint[i] - shoulder); Pose.Turn[i] = swing * Pose.Turn[i]; }
        }

        public Vector3 Head() => At + Bend.Euler(0f, Yaw, 0f) * Pose.Joint[HushPose.Head];

        public string Write()
        {
            var r = Bend.Euler(0f, Yaw, 0f);
            var bones = string.Join(",", Enumerable.Range(0, 17).Select(i => P(At + r * Pose.Joint[i]) + "," + Q(r * Pose.Turn[i])));
            string all = $"{{\"model\":\"{Name}\",\"layer\":{(Hero ? 1 : 0)},\"tints\":{Tints},\"bones\":[{bones}]}}";
            bool gun = back > -90f;
            if (Mood != Mood.Phone && !gun) return all;
            const int hand = HushPose.HandR;
            var turn = gun ? Bend.Frame(HushPose.Fingers(1f), Vector3.forward) : Bend.Frame(HushPose.Fingers(1f), HushPose.Palm(1f));
            return all + $",{{\"model\":\"{(gun ? "Gun" : "Phone")}\",\"layer\":{(Hero ? 1 : 0)},\"at\":[{P(At + r * (Pose.Joint[hand] + Pose.Turn[hand] * (Pose.Grip(hand) - Pose.Rest[hand])))},{Q(r * Pose.Turn[hand] * turn)}]}}";
        }
    }

    static string Tint(params string[] c) => "[" + string.Join(",", c.Select(h => "\"" + h + "\"")) + "]";

    static Actor Person(int i, Vector3 from, Vector3 vel, float? yaw = null, Mood mood = Mood.Calm)
    {
        string kind = Kinds[(i * 5 + i / 8) % Kinds.Length];
        return new Actor
        {
            Name = kind, Pose = new HushPose(rest[kind]), From = from, Vel = vel, Yaw = yaw ?? Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, Own = i * 0.618f % 1f, Mood = mood,
            Habit = mood == Mood.Calm && i % 5 == 0 ? HushPose.Habit.Pockets : i % 11 == 3 ? HushPose.Habit.Strap : i % 17 == 5 ? HushPose.Habit.Case : HushPose.Habit.None,
            Tints = Tint(Coats[(i * 7 + 3) % Coats.Length], Legs[i * 3 % Legs.Length], Hairs[i * 5 % Hairs.Length], Skins[i * 7 % Skins.Length], Extras[i % Extras.Length]),
        };
    }

    static Actor Player(int who, Vector3 at, float yaw, Func<float, float> look, float cut = -1f) => new Actor
    {
        // From the cut to the waist (`cut`, the world's time) the pistol is there, and they draw it back out of sight.
        Gun = t => cut < 0f || t < cut - 0.5f ? -180f : Lerp(-9f, 4f, Ease(cut + 0.8f, cut + 1.6f, t)),
        Name = who == 0 ? "Agent" : "Shadow", Pose = new HushPose(rest[who == 0 ? "Agent" : "Shadow"]), From = at, Yaw = yaw, Look = look, Hero = true, Own = 0.3f + who * 0.4f,
        Tints = who == 0 ? Tint("24252b", "191a1f", "17110e", "e0ae8a", "e6453c") : Tint("24252b", "191a1f", "2a1610", "e8bc9c", "3c82f0"),
    };

    /// <summary>Degrees of the head at given times, gently from each to the next.</summary>
    static Func<float, float> Keys(params (float t, float a)[] k) => t =>
    {
        if (t <= k[0].t) return k[0].a;
        for (int i = 1; i < k.Length; i++) if (t < k[i].t) return Lerp(k[i - 1].a, k[i].a, Ease(k[i - 1].t, k[i].t, t));
        return k[k.Length - 1].a;
    };

    /// <summary>People walking up and down the platform in lanes, so that nobody walks through anybody.</summary>
    static void Lanes(List<Actor> to, System.Random luck, ref int i, float[] lanes, float from, float till, float gap, Func<float, float, bool> free, float seconds)
    {
        for (int l = 0; l < lanes.Length; l++)
        {
            float way = l % 2 == 0 ? 1f : -1f, speed = 0.95f + 0.4f * (float)luck.NextDouble();
            for (float z = from + (float)luck.NextDouble() * gap; z < till; z += gap * (0.7f + 0.8f * (float)luck.NextDouble()))
            {
                float start = z - way * speed * seconds * 0.5f;
                bool ok = true;
                for (float t = -2f; t < seconds && ok; t += 0.25f) ok = free(lanes[l], start + way * speed * t);
                if (ok) to.Add(Person(i++, new Vector3(lanes[l] + 0.24f * (float)(luck.NextDouble() - 0.5), 0f, start), new Vector3(0f, 0f, way * speed)));
            }
        }
    }

    // ---------------------------------------------------------------- the four places it is filmed

    const float RedZ = 2.6f, BlueZ = -2.6f;

    static List<Actor> Feet()
    {
        var all = new List<Actor>(); var luck = new System.Random(3); int i = 0;
        Lanes(all, luck, ref i, new[] { 2.45f, 3.05f, 4.3f, 4.95f, 5.65f }, -5f, 10f, 1.25f, (x, z) => true, 4f);
        Lanes(all, luck, ref i, new[] { -2.45f, -4.3f, -5.4f }, -8f, 12f, 2f, (x, z) => true, 4f);
        foreach (var a in all) a.Hero = a.From.x > 0f && a.From.x < 3.6f; // sharp; the rest of the platform is soft
        // Two who pass right under the camera.
        all.Add(Person(i++, new Vector3(2.0f, 0f, 3.9f - 1.3f * 0.7f), new Vector3(0f, 0f, 1.3f)));
        all.Add(Person(i++, new Vector3(2.05f, 0f, 1.3f + 1.2f * 2.9f), new Vector3(0f, 0f, -1.2f)));
        for (int k = all.Count - 2; k < all.Count; k++) all[k].Hero = true;
        return all;
    }

    static List<Actor> Red()
    {
        var all = new List<Actor>(); var luck = new System.Random(8); int i = 7;
        all.Add(Player(0, new Vector3(5.45f, 0f, RedZ), 90f, Keys((0f, 0f), (2.75f, 0f), (3.2f, 36f), (3.95f, 36f), (4.35f, -48f), (5.05f, -48f), (5.55f, 44f), (6.15f, 44f), (6.55f, 6f)), (RedWaist - RedIn) * Beat));
        Lanes(all, luck, ref i, new[] { 4.25f, 2.45f, 1.75f, -1.75f, -2.45f, -4.6f }, -11f, 16f, 1.5f, (x, z) => true, 8.6f);
        all.Add(Person(i++, new Vector3(5.1f, 0f, RedZ - 2.3f), Vector3.zero, 70f, Mood.Phone));
        all.Add(Person(i++, new Vector3(5.0f, 0f, RedZ + 2.2f), Vector3.zero, 100f));
        return all;
    }

    static List<Actor> Blue()
    {
        var all = new List<Actor>(); var luck = new System.Random(21); int i = 40;
        all.Add(Player(1, new Vector3(-5.45f, 0f, BlueZ), -90f, Keys((0f, 0f), (2.4f, 0f), (2.85f, -40f), (3.25f, -40f), (3.7f, 46f), (4.35f, 46f), (4.9f, -44f), (5.45f, -44f), (5.85f, -8f)), (BlueWaist - BlueIn) * Beat));
        Lanes(all, luck, ref i, new[] { -4.25f, -2.45f, -1.75f, 1.75f, 2.45f, 4.6f }, -16f, 11f, 1.5f, (x, z) => true, 8f);
        all.Add(Person(i++, new Vector3(-5.1f, 0f, BlueZ + 2.4f), Vector3.zero, -75f));
        all.Add(Person(i++, new Vector3(-5.0f, 0f, BlueZ - 2.1f), Vector3.zero, -105f, Mood.Phone));
        return all;
    }

    static List<Actor> Above()
    {
        var all = new List<Actor>(); var luck = new System.Random(13); int i = 3;
        Vector3 red = new Vector3(4.55f, 0f, 1.6f), blue = new Vector3(-4.55f, 0f, -2.2f);
        all.Add(Player(0, red, 90f, t => Mathf.Sin(t * 2.1f) * 50f));
        all.Add(Player(1, blue, -90f, t => Mathf.Sin(t * 1.9f + 2f) * 50f));
        Lanes(all, luck, ref i, new[] { -5.65f, -4.9f, -4.2f, -2.45f, -1.75f, 1.75f, 2.45f, 4.2f, 4.9f, 5.65f }, -19.5f, 19.5f, 1.25f, (x, z) => true, 9f);
        foreach (var a in all) if (!a.Hero) a.Round = new[] { red, blue };
        // Waiting in the middle, between the news-stand, the machines and the ends.
        foreach (var (z0, z1) in new[] { (2.0f, 7.4f), (-7.4f, -2.0f), (15.6f, 20.5f), (-20.5f, -15.6f) })
            for (int k = 0; k < 14; k++)
                all.Add(Person(i++, new Vector3((k % 2 == 0 ? -0.55f : 0.55f) + (float)(luck.NextDouble() - 0.5) * 0.7f, 0f, Lerp(z0, z1, (k + 0.5f + (float)(luck.NextDouble() - 0.5) * 1.1f) / 14f)), Vector3.zero, (float)luck.NextDouble() * 360f, k % 3 == 0 ? Mood.Phone : Mood.Calm));
        return all;
    }

    // ---------------------------------------------------------------- the shots

    struct Cam
    {
        public Vector3 At, To, Up;
        public float Fov, Near, Cut, Closer;
    }

    sealed class Shot
    {
        public string Name;
        public float From, Till; // beats
        public int World;
        public Func<float, List<Actor>, Cam> Look; // seconds into the shot
        public Func<float, string> More; // trains, extra light
    }

    static Cam At(Vector3 at, Vector3 to, float fov, float near = 0f) => new Cam { At = at, To = to, Up = Vector3.up, Fov = fov, Near = near };
    /// <summary>Straight down, the platform lying across the picture.</summary>
    static Cam Down(float x, float z, float high) => new Cam { At = new Vector3(x, high, z), To = new Vector3(x, 0f, z), Up = Vector3.right, Fov = 40f, Cut = 2.6f, Closer = Mathf.Max(0f, high - 5f) };

    static string Trains(params (int side, float z, float speed)[] all)
    {
        var near = all.Where(t => Mathf.Abs(t.z) < 62f).ToArray();
        if (near.Length == 0) return "";
        var first = near[0];
        return $",\"apart\":true,\"speed\":{N(Mathf.Abs(first.speed))},\"trains\":[{string.Join(",", near.Select(t => $"[{t.side},{N(t.z)}]"))}],\"train\":[{first.side},0],\"lit\":[{N(first.z)},1.3]";
    }

    /// <summary>Where a train is whose nose is just coming to z0 at `start` (before the shot: it opens on the train): it moves towards -z.</summary>
    static float Passing(float z0, float t, float start, float speed) => z0 + 26f - speed * (t - start);

    /// <summary>From their right side, down at the hip, pushing in.</summary>
    static Cam Waist(Actor a, float t)
    {
        Vector2 f = Geo.Heading(a.Yaw), r = Geo.RightOf(a.Yaw);
        Vector3 ahead = new Vector3(f.x, 0f, f.y), right = new Vector3(r.x, 0f, r.y);
        float angle = 74f * Mathf.Deg2Rad, far = Lerp(1.6f, 1.25f, Ease(0f, 2f, t));
        var hip = a.From + right * 0.22f + Vector3.up * (0.73f * a.Pose.Size);
        return At(hip + (ahead * Mathf.Cos(angle) + right * Mathf.Sin(angle)) * far + Vector3.up * 0.22f, hip, 30f);
    }

    /// <summary>Cool light from the track side on a face, as if train windows were still going by behind the camera.</summary>
    static string Key(float x, float z, float t)
    {
        float k = 0.55f + 0.45f * Mathf.Clamp01(Mathf.Sin(t * 19f) * 2.2f) * (t < 1.1f ? 1f : 0.25f);
        return $",\"key\":[{N(x)},2.05,{N(z)},{N(0.50f * k)},{N(0.60f * k)},{N(0.80f * k)}]";
    }

    static readonly Shot[] Shots =
    {
        new Shot { Name = "feet", From = 0f, Till = RedIn, World = 0,
            Look = (t, a) => At(new Vector3(0.85f, 0.13f, 2.0f + t * 0.09f), new Vector3(4.0f, 0.33f, 2.8f + t * 0.09f), 25f),
            More = t => ",\"calm\":0.75,\"matte\":0.6" },
        new Shot { Name = "red", From = RedIn, Till = RedFace, World = 1,
            Look = (t, a) => At(new Vector3(13.2f, 1.5f, RedZ + 0.15f), new Vector3(5.45f, 1.06f, RedZ + 0.15f), Lerp(23.5f, 20.5f, Ease(0f, 4f, t)), 3.3f),
            More = t => ",\"matte\":0.85" + Trains((1, Passing(RedZ, t, -0.2f, 20f), -20f)) },
        new Shot { Name = "redface", From = RedFace, Till = RedWaist, World = 1,
            Look = (t, a) => { var head = a[0].From + new Vector3(0f, 1.66f * a[0].Pose.Size, 0f); return At(head + new Vector3(Lerp(1.3f, 1.05f, Ease(0f, 2.6f, t)), 0.02f, 0.30f), head + new Vector3(0f, -0.06f, 0f), 24.5f); },
            More = t => Key(6.6f, RedZ + 1.2f, t) },
        new Shot { Name = "redwaist", From = RedWaist, Till = BlueIn, World = 1,
            Look = (t, a) => Waist(a[0], t),
            More = t => ",\"matte\":0.6,\"key\":[6.15,1.6,1.55,0.6,0.68,0.85]" },
        new Shot { Name = "blue", From = BlueIn, Till = BlueFace, World = 2,
            Look = (t, a) => At(new Vector3(-13.2f, 1.5f, BlueZ - 0.15f), new Vector3(-5.45f, 1.06f, BlueZ - 0.15f), Lerp(23.5f, 20.5f, Ease(0f, 3.3f, t)), 3.3f),
            More = t => ",\"matte\":0.85" + Trains((-1, Passing(BlueZ, t, -0.2f, 22f), -22f)) },
        new Shot { Name = "blueface", From = BlueFace, Till = BlueWaist, World = 2,
            Look = (t, a) => { var head = a[0].From + new Vector3(0f, 1.66f * a[0].Pose.Size, 0f); return At(head + new Vector3(Lerp(-1.3f, -1.05f, Ease(0f, 2.6f, t)), 0.02f, -0.30f), head + new Vector3(0f, -0.06f, 0f), 24.5f); },
            More = t => Key(-6.6f, BlueZ - 1.2f, t) },
        new Shot { Name = "bluewaist", From = BlueWaist, Till = Over, World = 2,
            Look = (t, a) => Waist(a[0], t),
            More = t => ",\"matte\":0.6,\"key\":[-6.15,1.6,-1.55,0.6,0.68,0.85]" },
        new Shot { Name = "over", From = Over, Till = Zoom1, World = 3,
            Look = (t, a) => Down(3.75f, 1.6f, 7.6f + t * 0.25f) },
        new Shot { Name = "zoom1", From = Zoom1, Till = Zoom2, World = 3,
            Look = (t, a) => Down(2.2f, 0.8f, 11.5f + t * 0.6f) },
        new Shot { Name = "zoom2", From = Zoom2, Till = Zoom3, World = 3,
            Look = (t, a) => Down(0.8f, 0.2f, 17.5f + t * 1.1f) },
        new Shot { Name = "zoom3", From = Zoom3, Till = Title, World = 3,
            Look = (t, a) => Down(0f, 0f, 26f + t * 2.4f),
            More = t => Trains((1, 40f - 24f * t, -24f), (-1, -44f + 24f * t, 24f)) },
        new Shot { Name = "title", From = Title, Till = Last, World = 3,
            Look = (t, a) => Down(0f, 0f, 35f + 8f * Ease(-1f, 3.6f, t)),
            More = t => Trains((1, 30f - 19f * t, -19f), (-1, -34f + 19f * t, 19f)) },
    };

    // ---------------------------------------------------------------- filming

    static void Film(string work)
    {
        var worlds = new[] { Feet(), Red(), Blue(), Above() };
        var time = new float[worlds.Length];
        foreach (var w in worlds) for (float t = -2f; t < -1e-4f; t += 1f / Fps) foreach (var a in w) a.Step(t, 1f / Fps);
        var made = new List<string>(); var cuts = new List<string>();
        int frames = Mathf.RoundToInt(Last * Beat * Fps), last = -1;
        for (int n = 0; n < frames; n++)
        {
            float beat = n / (float)Fps / Beat;
            int s = Array.FindIndex(Shots, q => beat < q.Till);
            var shot = Shots[s];
            if (s != last) { cuts.Add($"{shot.Name} {n}"); last = s; }
            var people = worlds[shot.World]; float t = (n - Mathf.CeilToInt(shot.From * Beat * Fps - 1e-3f)) / (float)Fps;
            foreach (var a in people) a.Step(time[shot.World], 1f / Fps);
            time[shot.World] += 1f / Fps;
            var cam = shot.Look(t, people);
            var forward = (cam.To - cam.At).normalized;
            var turn = Bend.Frame(forward, cam.Up);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up;
            float tall = Mathf.Tan(cam.Fov * Mathf.Deg2Rad * 0.5f), wide = tall * 16f / 9f;
            var seen = people.Where(a => { var d = a.At + Vector3.up - cam.At; float z = Vector3.Dot(d, forward); return z > -1.2f && Mathf.Abs(Vector3.Dot(d, right)) < z * wide + 1.4f && Mathf.Abs(Vector3.Dot(d, up)) < z * tall + 2f; });
            string more = shot.More?.Invoke(t) ?? "";
            if (!more.Contains("\"train\":")) more += ",\"train\":[1,0]";
            bool top = cam.Cut > 0f, face = shot.Name.EndsWith("face") || shot.Name.EndsWith("waist") || shot.Name == "feet";
            made.Add($"{{\"shot\":\"{shot.Name}\",\"t\":{N(t)},\"who\":{(shot.World == 2 ? 1 : 0)},\"both\":{(top ? 1 : 0)},\"eye\":[{P(cam.At)},{Q(turn)},{N(cam.Fov)}],\"ride\":false,\"dark\":0,\"time\":{N(n / (float)Fps)},\"near\":{N(cam.Near)},\"cut\":{N(cam.Cut)},\"closer\":{N(cam.Closer)},\"lamps\":{(shot.Name == "title" ? "true" : "false")},\"layers\":{(face ? "true" : "false")}{more},\"bodies\":[{string.Join(",", seen.Select(a => a.Write()))}]}}");
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[" + string.Join(",\n", made) + "]");
        File.WriteAllText(Path.Combine(work, "cuts.txt"), string.Join("\n", cuts) + "\n");
        Console.WriteLine($"{made.Count} frames: " + string.Join(", ", cuts));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);

    static void Main(string[] args)
    {
        string root = Path.Combine(Folder(), "..", "..");
        string work = args.Length > 0 ? args[0] : Path.Combine(root, "Art", "Hush", "work", "intro");
        Directory.CreateDirectory(work);
        rest = JsonSerializer.Deserialize<Dictionary<string, float[][]>>(File.ReadAllText(Path.Combine(root, "Art", "Hush", "work", "frames", "rest.json"))).ToDictionary(k => k.Key, k => k.Value.Select(v => new Vector3(v[0], v[1], v[2])).ToArray());
        Film(work);
        Sound.Make(Path.Combine(work, "sound.wav"), Last * Beat);
    }
}
