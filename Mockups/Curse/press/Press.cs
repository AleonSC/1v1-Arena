using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Cursed;
using Cursed.Sim;
using UnityEngine;

/// <summary>
/// Writes ../models/curse.js: the house as it is, the same house done up as a home from the nineties
/// (for the Skinamarink look), what walks, the rival and the hands, with a few seconds of each moving.
/// </summary>
static class Press
{
    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
    static readonly MemoryStream data = new MemoryStream();
    static readonly BinaryWriter to = new BinaryWriter(data);
    static readonly List<string> parts = new List<string>();
    static string N(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static byte B(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
    static ushort Half(float v) => BitConverter.HalfToUInt16Bits((System.Half)v);

    static long Pad() { while (data.Length % 4 != 0) to.Write((byte)0); return data.Length; }

    /// <summary>Point: 4 shorts of place (0 to 65535 between low and low + size), 4 halves of paint, 4 signed bytes of normal, 4 bytes of colour, then 4 bones and 4 weights if it has a rig.</summary>
    static void Mesh(string name, Carpenter c, Rig rig = null)
    {
        // Points that are all alike are written once.
        var index = new Dictionary<(Vector3, Vector3, Vector4, Color), int>();
        var used = new List<int>(); var map = new int[c.Points.Count];
        for (int i = 0; i < map.Length; i++)
        {
            var key = (c.Points[i], c.Normals[i], c.Paint[i], c.Colors[i]);
            if (rig != null || !index.TryGetValue(key, out int at)) { at = used.Count; used.Add(i); if (rig == null) index[key] = at; }
            map[i] = at;
        }
        long start = Pad();
        Vector3 low = c.Points[0], high = low;
        foreach (var p in c.Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
        ushort Part(float v, float from, float till) => (ushort)Mathf.RoundToInt((v - from) / Mathf.Max(till - from, 1e-6f) * 65535f);
        foreach (int i in used)
        {
            Vector3 p = c.Points[i], n = c.Normals[i]; var q = c.Paint[i]; var k = c.Colors[i];
            to.Write(Part(p.x, low.x, high.x)); to.Write(Part(p.y, low.y, high.y)); to.Write(Part(p.z, low.z, high.z)); to.Write((ushort)0);
            to.Write(Half(q.x)); to.Write(Half(q.y)); to.Write(Half(q.z)); to.Write(Half(q.w));
            foreach (float v in new[] { n.x, n.y, n.z, 0f }) to.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f));
            to.Write(B(k.r)); to.Write(B(k.g)); to.Write(B(k.b)); to.Write(B(k.a));
            if (rig == null) continue;
            var w = c.Weights[i];
            to.Write(w.A); to.Write(w.B); to.Write(w.C); to.Write((byte)0);
            to.Write(B(w.OnA)); to.Write(B(w.OnB)); to.Write(B(w.OnC)); to.Write((byte)0);
        }
        long tri = Pad();
        foreach (int i in c.Triangles) to.Write(map[i]);
        parts.Add($"\"{name}\":{{\"points\":{start},\"count\":{used.Count},\"low\":[{N(low.x)},{N(low.y)},{N(low.z)}],\"size\":[{N(high.x - low.x)},{N(high.y - low.y)},{N(high.z - low.z)}],\"index\":{tri},\"corners\":{c.Triangles.Count},\"bones\":{(rig == null ? 0 : rig.Rest.Length)}}}");
        Console.WriteLine($"{name}: {used.Count} points, {c.Triangles.Count / 3} triangles");
    }

    /// <summary>For every frame, for every bone, what turns the shape as it was built into how it stands: three rows of four.</summary>
    static void Clip(string name, Rig rig, float seconds, Action<float> set)
    {
        const float rate = 24f;
        int frames = Mathf.RoundToInt(seconds * rate), bones = rig.Rest.Length, soft = 8;
        var all = new float[frames + soft][];
        for (int f = 0; f < all.Length; f++)
        {
            set(f / rate);
            var m = all[f] = new float[bones * 12];
            for (int b = 0; b < bones; b++)
            {
                Pose r = rig.Rest[b], n = rig.Now[b];
                for (int row = 0; row < 3; row++)
                {
                    float At(Vector3 v) => row == 0 ? v.x : row == 1 ? v.y : v.z;
                    // now * inverse(rest)
                    float x = At(n.X), y = At(n.Y), z = At(n.Z);
                    float mx = x * r.X.x + y * r.Y.x + z * r.Z.x, my = x * r.X.y + y * r.Y.y + z * r.Z.y, mz = x * r.X.z + y * r.Y.z + z * r.Z.z;
                    int o = b * 12 + row * 4;
                    m[o] = mx; m[o + 1] = my; m[o + 2] = mz; m[o + 3] = At(n.At) - (mx * r.At.x + my * r.At.y + mz * r.At.z);
                }
            }
        }
        // The first few frames come out of what would have followed the last, so that it goes round.
        for (int f = 0; f < soft; f++) for (int i = 0; i < all[f].Length; i++) all[f][i] = Mathf.Lerp(all[frames + f][i], all[f][i], (f + 1f) / (soft + 1f));
        long start = Pad();
        for (int f = 0; f < frames; f++) foreach (float v in all[f]) to.Write(Half(v));
        parts.Add($"\"{name}\":{{\"frames\":{frames},\"rate\":{N(rate)},\"bones\":{bones},\"at\":{start}}}");
    }

    static void Shadows(string name)
    {
        long start = Pad();
        foreach (var c in Shade.Bake()) { to.Write(c.r); to.Write(c.g); to.Write(c.b); to.Write(c.a); }
        parts.Add($"\"{name}\":{{\"size\":{Shade.Size},\"at\":{start}}}");
        string L(Vector4 v) => $"[{N(v.x)},{N(v.y)},{N(v.z)},{N(v.w)}]";
        var lamps = new List<string>(); var rooms = new List<string>();
        for (int i = 0; i < House.Lamps.Length; i++)
        {
            var l = House.Lamps[i]; var r = House.Rooms[(int)l.Room];
            float reach = name == "homeShade" ? (l.Kind == LampKind.Fire ? 8f : 5f) : l.Kind switch { LampKind.Chandelier => 8f, LampKind.Hanging => 7.6f, LampKind.Fire => 7.8f, LampKind.Standing => 6.5f, _ => 6f };
            lamps.Add($"[{N(l.At.x)},{N(l.At.y)},{N(l.At.z)},{N(reach)},{(int)l.Kind}]"); rooms.Add(L(new Vector4(r.Min.x, r.Min.y, r.Max.x, r.Max.y)));
        }
        parts.Add($"\"{name}Lamps\":[{string.Join(",", lamps)}],\"{name}Rooms\":[{string.Join(",", rooms)}]");
        string S(Solid s) => $"[{N(s.At.x)},{N(s.At.y)},{N(s.Half.x)},{N(s.Half.y)},{N(s.High)},{(s.Round ? 1 : 0)}]";
        parts.Add($"\"{name}Solids\":[{string.Join(",", House.Solids.Where(s => s.High > 0f).Select(S))}]");
    }

    static Carpenter Together(IEnumerable<Carpenter> all)
    {
        var c = new Carpenter();
        foreach (var o in all)
        {
            int first = c.Points.Count;
            c.Points.AddRange(o.Points); c.Normals.AddRange(o.Normals); c.Colors.AddRange(o.Colors); c.Paint.AddRange(o.Paint);
            foreach (int t in o.Triangles) c.Triangles.Add(first + t);
        }
        return c;
    }

    static Color Coat(Color c) { float grey = (c.r + c.g + c.b) / 3f; return C(Mathf.Lerp(c.r, grey, 0.25f) * 0.6f, Mathf.Lerp(c.g, grey, 0.25f) * 0.6f, Mathf.Lerp(c.b, grey, 0.25f) * 0.6f); }

    static void Main()
    {
        Mesh("house", Together(Enumerable.Range(0, House.Rooms.Length).Select(Rooms.Build)));
        Mesh("leaf", Rooms.Leaf());
        Shadows("houseShade");
        for (int i = 0; i < 2; i++) Mesh("flame" + i, Rig.Flame(i));

        var it = new Figure();
        Mesh("it", it.Shape, it);
        const float speed = 2.4f, stride = 0.95f; // four pairs of steps, so that it comes round
        float round = 8f * stride / speed;
        void It(string name, float going, float reach, float scream, float seconds) => Clip(name, it, seconds, t => it.Set(new Figure.Mood { Time = t + 3f, Steps = t * going / stride, Going = new Vector2(0f, going), Trail = new Vector2(0f, going), Reach = reach, Scream = scream, Height = 1.45f, Up = -6f * reach }));
        It("itWalk", speed, 0f, 0f, round); It("itReach", speed, 1f, 0.12f, round); It("itStill", 0f, 0f, 0f, 4f); It("itScream", 0f, 1f, 1f, 2f);

        var coats = new[] { Coat(C(1f, 0.36f, 0.32f)), Coat(C(0.28f, 0.62f, 1f)) };
        var rival = new Visitor(coats[1], 1);
        Mesh("rival", rival.Shape, rival);
        void Rival(string name, float going, float cursed, float held, float seconds) => Clip(name, rival, seconds, t => rival.Set(new Visitor.Mood { Time = t, Steps = t * going / 1.75f, Going = new Vector2(0f, going), Cursed = cursed, Held = held, Candle = V(-0.22f, 1.38f, 0.42f) }));
        Rival("rivalStand", 0f, 0f, 0f, 4f); Rival("rivalRun", 4.8f, 0f, 0f, 4f * 1.75f / 4.8f); Rival("rivalCursed", 4.8f, 1f, 0.6f, 4f * 1.75f / 4.8f);

        var hands = new Hands(coats[0], 0);
        Mesh("hands", hands.Shape, hands);
        void Own(string name, float cursed, float held) => Clip(name, hands, 4f, t => hands.Set(t, new Vector2(0.010f * Mathf.Cos(t * Mathf.PI), -0.012f * Mathf.Abs(Mathf.Sin(t * Mathf.PI))), cursed, held, 0f, 0f));
        Own("handsSafe", 0f, 0f); Own("handsCursed", 1f, 0f); Own("handsHeld", 1f, 1f);

        Home();
        var home = Enumerable.Range(0, House.Rooms.Length).Select(Rooms.Build).ToArray();
        // The boards round the doors are white as well. Their colour isn't in the rooms' styles.
        foreach (var r in home)
            for (int i = 0; i < r.Points.Count; i++)
                if (Mathf.Abs(r.Paint[i].z - (float)Stuff.Wood) < 0.1f)
                    foreach (var d in House.Doors)
                    {
                        float x = Mathf.Abs(r.Points[i].x - d.At.x), z = Mathf.Abs(r.Points[i].z - d.At.y);
                        if (d.Across ? x < 0.2f && z < 0.95f : z < 0.2f && x < 0.95f) { r.Colors[i] = C(0.86f, 0.85f, 0.82f); break; }
                    }
        Mesh("home", Together(home.Append(Things())));
        PutLamps();
        Shadows("homeShade");

        string S(Solid s) => $"[{N(s.At.x)},{N(s.At.y)},{N(s.Half.x)},{N(s.Half.y)},{N(s.High)},{(s.Round ? 1 : 0)}]";
        parts.Add($"\"walls\":[{string.Join(",", House.Walls.Select(S))}]");
        parts.Add($"\"doors\":[{string.Join(",", House.Doors.Select(d => { var r = House.Rooms[(int)d.A].Middle - d.At; return $"[{N(d.At.x)},{N(d.At.y)},{(d.Across ? 1 : 0)},{(d.Across ? Mathf.Sign(r.x) : Mathf.Sign(r.y))}]"; }))}]");
        parts.Add($"\"windows\":[{string.Join(",", House.Windows.Select(w => $"[{w.Wall},{N(w.Along)}]"))}]");

        string into = Path.Combine(Folder(), "..", "models");
        Directory.CreateDirectory(into);
        // As a script, so that the page also opens straight from a folder.
        var small = new MemoryStream();
        using (var zip = new System.IO.Compression.GZipStream(small, System.IO.Compression.CompressionLevel.SmallestSize, true)) zip.Write(data.ToArray());
        File.WriteAllText(Path.Combine(into, "curse.js"), "const PARTS = {" + string.Join(",\n", parts) + "};\nconst MODELS = \"" + Convert.ToBase64String(small.ToArray()) + "\";\n");
        Console.WriteLine($"{data.Length / 1024} KB, {small.Length / 1024} KB zipped");
    }

    // ---------------------------------------------------------------- a home from the nineties

    static readonly List<(Vector3 At, Vector3 Lamp, float Yaw)> screens = new List<(Vector3, Vector3, float)>
    {
        (V(-13.35f, 0.42f, 0f), V(-12.75f, 0.62f, 0f), 90f), // the parlour, where the fireplace was
        (V(-5.25f, 0f, -2.85f), V(-4.8f, 0.36f, -2.35f), 42f), // on the floor of the hall
        (V(13.5f, 0.86f, -8.4f), V(12.95f, 1.12f, -8.4f), -90f), // on the bedroom's dresser
    };
    /// <summary>Night-lights, each with the way out of its wall.</summary>
    static readonly (Vector3 At, Vector3 Out, Place Room)[] plugs =
    {
        (V(-9.6f, 0.42f, 9.88f), V(0f, 0f, -1f), Place.Library), (V(4.6f, 0.42f, 9.88f), V(0f, 0f, -1f), Place.Dining), (V(6.12f, 0.95f, 8.6f), V(1f, 0f, 0f), Place.Kitchen),
        (V(-6.12f, 0.42f, -2.2f), V(-1f, 0f, 0f), Place.Parlour), (V(-5.88f, 1.15f, 2.35f), V(1f, 0f, 0f), Place.Hall), (V(5.38f, 0.42f, 1.9f), V(-1f, 0f, 0f), Place.Hall),
        (V(13.88f, 0.42f, 1.4f), V(-1f, 0f, 0f), Place.Gallery), (V(-13.88f, 0.42f, -6.4f), V(1f, 0f, 0f), Place.Nursery), (V(3.88f, 0.42f, -7.6f), V(-1f, 0f, 0f), Place.Foyer), (V(4.12f, 0.42f, -8.4f), V(1f, 0f, 0f), Place.Bedroom),
    };

    /// <summary>Plain walls, white woodwork and carpet; no fire, no beams, no panels, and nothing that hangs from the ceiling.</summary>
    static void Home()
    {
        var styles = (Array)typeof(Rooms).GetField("Styles", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        void Set(object s, string what, object v) => s.GetType().GetField(what).SetValue(s, v);
        var paper = new[] { C(0.60f, 0.56f, 0.50f), C(0.62f, 0.54f, 0.50f), C(0.66f, 0.63f, 0.52f), C(0.56f, 0.58f, 0.60f), C(0.62f, 0.58f, 0.52f), C(0.60f, 0.58f, 0.56f), C(0.66f, 0.54f, 0.54f), C(0.60f, 0.58f, 0.52f), C(0.58f, 0.53f, 0.60f) };
        for (int i = 0; i < styles.Length; i++)
        {
            var s = styles.GetValue(i);
            Set(s, "Panels", false); Set(s, "Beams", false); Set(s, "RugX", 0f); Set(s, "RugZ", 0f);
            Set(s, "Paper", paper[i]); Set(s, "Wood", C(0.86f, 0.85f, 0.82f)); Set(s, "Floor", C(0.52f, 0.49f, 0.45f)); Set(s, "Curtain", C(0.5f, 0.46f, 0.42f));
            if (i != (int)Place.Kitchen) Set(s, "Ground", Stuff.Boards);
        }
        for (int i = 0; i < House.Lamps.Length; i++) House.Lamps[i].Kind = (LampKind)99;
        for (int i = 0; i < House.Pieces.Length; i++)
        {
            var kind = House.Pieces[i].Kind;
            if (kind != Thing.Globe && kind != Thing.Fireplace && kind != Thing.Showcase && kind != Thing.CoatStand && kind != Thing.Clock) continue;
            House.Pieces[i].Kind = (Thing)99;
            House.Solids[i].High = -1f;
            House.Solids[i].Half = default;
        }
    }

    static void PutLamps()
    {
        // Three screens first, then the night-lights.
        for (int i = 0; i < House.Lamps.Length; i++)
        {
            bool screen = i < screens.Count;
            int k = i - screens.Count;
            if (!screen && k >= plugs.Length) { House.Lamps[i] = new Lamp { At = V(0f, -50f, 0f), Kind = LampKind.Sconce, Room = Place.Hall }; continue; }
            var at = screen ? screens[i].Lamp : plugs[k].At + plugs[k].Out * 0.10f;
            House.Lamps[i] = new Lamp { At = at, Kind = screen ? LampKind.Fire : LampKind.Sconce, Room = screen ? new[] { Place.Parlour, Place.Hall, Place.Bedroom }[i] : plugs[k].Room };
        }
    }

    static Carpenter Things()
    {
        var c = new Carpenter();
        for (int i = 0; i < screens.Count; i++)
        {
            var (at, _, yaw) = screens[i];
            if (i == 0) { c.Put(V(at.x, 0f, at.z), yaw); c.Use(Stuff.Wood, C(0.22f, 0.16f, 0.12f), 0.3f); c.Box(V(0f, 0.21f, 0f), V(1.1f, 0.42f, 0.5f), 0.012f); }
            // An old set: a deep box, a bulging screen, two knobs and a pair of ears.
            c.Put(at, yaw);
            c.Use(Stuff.Plain, C(0.10f, 0.095f, 0.09f), 0.45f);
            c.Box(V(0f, 0.27f, 0.05f), V(0.66f, 0.52f, 0.30f), 0.022f);
            c.Box(V(0f, 0.26f, -0.18f), V(0.46f, 0.38f, 0.26f), 0.05f);
            c.Use((Stuff)19, C(1f, 1f, 1f), 0.8f, i);
            c.Skin(10, 8, false, (u, v) => { float x = 1f - u * 2f, y = v * 2f - 1f; return V(x * 0.235f - 0.045f, 0.285f + y * 0.185f, 0.204f + 0.022f * (1f - x * x) * (1f - y * y)); }, null, 1f, 1f);
            c.Use(Stuff.Plain, C(0.3f, 0.29f, 0.27f), 0.5f);
            for (int k = 0; k < 2; k++) c.Lathe(V(0.262f, 0.40f - 0.1f * k, 0.2f), 10, 0.022f, -0.01f, 0.022f, 0.012f, 0.001f, 0.013f);
            if (i == 2) continue;
            for (int k = -1; k <= 1; k += 2) c.Bar(V(0.02f * k, 0.53f, 0f), V(0.24f * k, 1.0f - 0.08f * k, -0.05f), 0.004f, 5, 0.0025f);
        }
        for (int i = 0; i < plugs.Length; i++)
        {
            var (at, way, _) = plugs[i];
            c.Place = Pose.Along(at, way, Vector3.up);
            c.Use(Stuff.Plain, C(0.75f, 0.74f, 0.70f), 0.5f);
            c.Box(V(0f, 0f, 0.004f), V(0.075f, 0.12f, 0.008f), 0.003f);
            c.Box(V(0f, 0.012f, 0.03f), V(0.05f, 0.05f, 0.045f), 0.008f);
            c.Use(Stuff.Glow, C(1f, 0.96f, 0.86f), 0.4f, i + screens.Count);
            c.Ball(V(0f, 0.055f, 0.045f), V(0.030f, 0.045f, 0.026f), 14, 10);
        }
        // Bricks, left where they were played with, in front of both screens on the floor.
        var hues = new[] { C(0.75f, 0.12f, 0.10f), C(0.10f, 0.25f, 0.70f), C(0.85f, 0.70f, 0.10f), C(0.80f, 0.80f, 0.78f), C(0.10f, 0.50f, 0.20f) };
        for (int i = 0; i < 46; i++)
        {
            float a = Carpenter.Odd(i, 1f), b = Carpenter.Odd(i, 2f);
            var middle = i < 26 ? new Vector2(-3.9f, -1.5f) : new Vector2(-11.9f, 0.9f);
            c.Put(V(middle.x + (a - 0.5f) * 1.5f, 0.016f, middle.y + (b - 0.5f) * 1.2f), Carpenter.Odd(i, 3f) * 360f);
            c.Use(Stuff.Plain, hues[i % 5], 0.6f);
            int studs = i % 3 == 0 ? 2 : 4;
            c.Box(Vector3.zero, V(studs * 0.022f, 0.030f, 0.044f), 0.002f);
            for (int x = 0; x < studs; x++) for (int z = 0; z < 2; z++) c.Lathe(V((x - (studs - 1) / 2f) * 0.022f, 0.015f, z * 0.022f - 0.011f), 7, 0.007f, 0f, 0.007f, 0.006f, 0.001f, 0.006f);
        }
        return c;
    }
}
