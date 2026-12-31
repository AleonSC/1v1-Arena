using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Den.Sim;
using Foam;
using Foam.Sim;
using UnityEngine;
using Pose = Den.Sim.Stance;

/// <summary>
/// The cutscene: each shot's length (in bars of the music), where the camera is and what both players do. Writes frames.json for
/// models.py and see.js, and has Sound.cs write sound.wav. dotnet run -- [folder]
/// </summary>
public static class Intro
{
    public const int Fps = 30;
    public const float Bar = 16f * 3158f / 32000f; // as in FoamMusic
    // Where each shot begins
    public const float Gun = 3 * Bar, Face = 4 * Bar, Full = 5 * Bar, Pan = 6 * Bar, Warm = 7 * Bar, Rise = 11 * Bar, Title = 13 * Bar, End = 14.75f * Bar;

    public struct Cue { public float At, Loud; public Noise What; }
    public static readonly List<Cue> Cues = new List<Cue>();
    static void Sound(float at, Noise what, float loud) => Cues.Add(new Cue { At = at, What = what, Loud = loud });

    sealed class Kid
    {
        public Vector3 Root;
        public float Yaw, Open = 1f, Stride;
        public Mouth Mouth;
        public bool Angry, Holds;
        public readonly Pose Stance = new Pose();
        public Quaternion Turn => Q.Euler(0f, Yaw, 0f);
        public Vector3 At(Limb l, Vector3 off = default) => Root + Turn * (Stance.At[(int)l] + Stance.Turn[(int)l] * off);
        public Vector3 Own(Vector3 spot) => Quaternion.Inverse(Turn) * (spot - Root);
    }

    struct View { public Vector3 Eye, Target, Up; public float Fov; }

    static readonly Kid red = new Kid { Yaw = 0f, Holds = true }, blue = new Kid { Yaw = 180f, Stride = 0.4f };

    static float Smooth(float a, float b, float t) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
    static float Glide(float u) { u = Mathf.Clamp01(u); return u * u * u * (u * (u * 6f - 15f) + 10f); }
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    /// <summary>Round something: which way the eye is from it, flat on the ground, how far up (90 is straight down on it) and how far off.</summary>
    static View Orbit(Vector3 target, float hx, float hz, float up, float far, float fov)
    {
        float e = up * Mathf.Deg2Rad;
        var h = V(hx, 0f, hz).normalized;
        return new View { Target = target, Eye = target + h * (Mathf.Cos(e) * far) + Vector3.up * (Mathf.Sin(e) * far), Up = h * -Mathf.Sin(e) + Vector3.up * Mathf.Cos(e), Fov = fov };
    }

    // ---------------------------------------------------------------- walking in

    const float From = 5.6f, Sets = 0.20f, Stops = 3.95f, Gets = 0.35f, Brakes = 0.7f;

    /// <summary>Metres a second on the way in: off, along, and to a stop on the mat.</summary>
    static float Pace(float t)
    {
        float most = (From - Rules.Mark) / (Stops - Sets - (Gets + Brakes) / 2f);
        return most * Mathf.Clamp01((t - Sets) / Gets) * Mathf.Clamp01((Stops - t) / Brakes);
    }

    // ---------------------------------------------------------------- the warm-up

    // A backflip on the spot, and then stretches: the game's own lean, with the stick eased over and held, a bar of the music each
    const float Flips = 0.06f; // seconds into the warm-up

    /// <summary>Where blue's stick is, w seconds into the warm-up: over to their left, across to their right, round to the back and home.</summary>
    static Vector2 Stretch(float w)
    {
        if (w < 2f * Bar) return new Vector2(-Smooth(Bar, Bar + 0.55f, w), 0f);
        if (w < 3f * Bar) return new Vector2(Mathf.Lerp(-1f, 1f, Smooth(2f * Bar, 2f * Bar + 0.75f, w)), 0f);
        float a = Mathf.Lerp(90f, 180f, Smooth(3f * Bar, 3f * Bar + 0.65f, w)) * Mathf.Deg2Rad; // 90 is their right, 180 straight back
        return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (1f - Smooth(4f * Bar - 0.5f, 4f * Bar - 0.12f, w));
    }

    // Round blue: seconds into the warm-up, degrees from their front, how far, how high, how wide.
    // From the side for the flip and the back bend, from the front for the leans to either side
    static readonly float[][] round =
    {
        new[] { 0f, 58f, 3.40f, 0.95f, 42f }, new[] { 0.8f, 68f, 3.30f, 0.95f, 41f }, new[] { Bar + 0.3f, 14f, 2.75f, 0.95f, 40f },
        new[] { 3f * Bar - 0.5f, -12f, 2.75f, 0.95f, 40f }, new[] { 3f * Bar + 0.75f, 66f, 2.80f, 0.55f, 40f }, new[] { Rise - Warm, 74f, 3.30f, 1.35f, 41f },
    };

    static float Spline(float t, int i)
    {
        int k = 0;
        while (k < round.Length - 2 && t > round[k + 1][0]) k++;
        float[] a = round[Math.Max(0, k - 1)], b = round[k], c = round[k + 1], d = round[Math.Min(round.Length - 1, k + 2)];
        float u = Mathf.Clamp01((t - b[0]) / (c[0] - b[0])), m = (c[i] - a[i]) / (c[0] - a[0]) * (c[0] - b[0]), n = (d[i] - b[i]) / (d[0] - b[0]) * (c[0] - b[0]), u2 = u * u, u3 = u2 * u;
        if (k == 0) m = 0f;
        return (2 * u3 - 3 * u2 + 1) * b[i] + (u3 - 2 * u2 + u) * m + (-2 * u3 + 3 * u2) * c[i] + (u3 - u2) * n;
    }

    static View Round(float t)
    {
        var about = V(0f, 0f, Rules.Mark); // where blue stands, all through it
        float a = Spline(t, 1) * Mathf.Deg2Rad, far = Spline(t, 2), high = Spline(t, 3);
        var target = V(about.x, 0.66f, about.z);
        return new View { Target = target, Eye = V(Mathf.Max(-4.3f, about.x - Mathf.Sin(a) * far), high, about.z - Mathf.Cos(a) * far), Up = Vector3.up, Fov = Spline(t, 4) };
    }

    static View FullShot(float k)
    {
        float a = Mathf.Lerp(-64f, -46f, k) * Mathf.Deg2Rad, far = Mathf.Lerp(2.60f, 2.38f, k);
        var target = V(0f, 0.68f, -Rules.Mark + 0.05f);
        return new View { Target = target, Eye = V(Mathf.Sin(a) * far, Mathf.Lerp(0.34f, 0.46f, k), target.z + Mathf.Cos(a) * far), Up = Vector3.up, Fov = 38f };
    }

    // ---------------------------------------------------------------- all of it

    static void Main(string[] args)
    {
        string work = args.Length > 0 ? args[0] : "work";
        Directory.CreateDirectory(work);

        int seed = 1;
        while (new Game(seed, false).First != 0) seed++; // red has the blaster first
        var sim = new Game(seed, false);

        var frames = new List<string>();
        Vector3 eyeHeld = default;
        bool wasDodging = false;
        int loaded = 0;
        View top = default;
        float turn = 0f, slid = 0f;
        int steps = Mathf.CeilToInt(End * 60f);

        for (int n = 0; n < steps; n++)
        {
            float t = n / 60f, dt = 1f / 60f;

            // ---- where they are and how they stand
            float speed = Pace(t), flow = speed / Rules.Run;
            foreach (var kid in new[] { red, blue })
            {
                float before = kid.Stride;
                kid.Stride = Mathf.Repeat(kid.Stride + dt * Runner.Strides(flow), 1f);
                if (flow > 0.2f && (kid.Stride < before || before < 0.5f && kid.Stride >= 0.5f)) Sound(t, Noise.Grass, 0.55f);
            }
            float gone = 0f;
            for (int k = 0; k < n; k++) gone += Pace(k / 60f) * dt;
            float along = Mathf.Max(Rules.Mark, From - gone);
            red.Root = V(0f, 0f, -along);
            blue.Root = V(0f, 0f, along);

            // Blue's warm-up is the game itself, with a script for a player. They stay where they are: in a round a backflip takes them back
            Dodger other;
            if (t >= Pan)
            {
                var me = sim.R[1];
                var stick = new Stick();
                float w = t - Warm;
                if (w >= Flips && w < Flips + 0.15f) { stick.Move = new Vector2(0f, -1f); stick.Dodge = w < Flips + 0.08f; }
                else if (w >= Bar && w < 4f * Bar - 0.05f) { stick.Lean = true; stick.Move = Stretch(w); }
                sim.Step(new Stick(), stick);
                foreach (var e in sim.Events)
                    if (e.Kind == Ev.Dodge && e.Who == 1)
                    {
                        if ((Dodge)e.N == Dodge.Flip) Sound(t, Noise.Whirl, 0.8f);
                        Sound(t, Noise.Plant, 0.5f);
                    }
                sim.Events.Clear();
                if (wasDodging && !me.Dodging) Sound(t, Noise.Plant, 0.7f);
                wasDodging = me.Dodging;
                if (Crossed(t, Warm + 2f * Bar) || Crossed(t, Warm + 3f * Bar)) Sound(t, Noise.Plant, 0.35f);
                other = sim.Look(1);
            }
            else other = new Dodger { Flow = new Vector2(0f, flow), Stride = blue.Stride, Reach = Runner.Reach(flow) };
            other.T = t + 1.7f;
            if (other.Now != Dodge.Flip) // at red, and up at the sky as they arch back
                other.Eyes = Vector3.Lerp(blue.Own(red.Root + Vector3.up * 0.95f), V(0f, 2.2f, 0.8f), t < Pan ? 0f : Mathf.Clamp01(-other.Lean.y));
            blue.Stance.Take(other);
            blue.Open = blue.Stance.Eyes; blue.Mouth = blue.Stance.Mouth; blue.Angry = blue.Stance.Angry;
            if (other.Now == Dodge.Plant) { blue.Mouth = Mouth.Smile; blue.Open = 1f; } // only stretching: no darts about

            // Red: in with the blaster, loads it, looks at us, brings it up
            var d = new Dodger { T = t, Holds = 1f, Flow = new Vector2(0f, flow), Stride = red.Stride, Reach = Runner.Reach(flow), Eyes = red.Own(blue.Root + Vector3.up * 0.95f) };
            const float each = 0.13f;
            float load = Gun + 0.16f;
            int in_ = t < load ? 0 : Math.Min(Rules.Darts, 1 + (int)((t - load) / each));
            if (in_ > loaded) Sound(t, Noise.Load, 0.8f);
            loaded = in_;
            if (t >= Gun && t < Face)
            {
                d.Fill = Smooth(Gun, Gun + 0.16f, t) * (1f - Smooth(Face - 0.16f, Face, t));
                d.Load = loaded > 0 ? Mathf.Clamp01(1f - (t - load - (loaded - 1) * each) / each) : 0f;
            }
            d.Aiming = t < Pan + 1f ? Smooth(Full + 0.45f, Full + 0.85f, t) * (1f - Smooth(Pan + 0.6f, Pan + 1f, t)) : Smooth(Rise + 1.5f, Rise + 2.1f, t);
            if (t >= Face && t < Full) d.Eyes = red.Own(eyeHeld);
            red.Stance.Take(d);
            red.Open = red.Stance.Eyes; red.Mouth = red.Stance.Mouth; red.Angry = red.Stance.Angry;
            if (t >= Face && t < Full)
            {
                red.Open = Mathf.Lerp(1.05f, 0.48f, Smooth(Face + 0.35f, Face + 0.75f, t));
                red.Angry = t > Face + 0.45f;
                red.Mouth = t > Face + 0.95f ? Mouth.Grin : Mouth.Grit;
            }

            slid = Mathf.MoveTowards(slid, 0f, dt * 5f);
            if (Crossed(t, Full + 1.05f)) { slid = 1f; Sound(t, Noise.Click, 1f); }
            if (Crossed(t, Gun + 0.02f)) Sound(t, Noise.Grab, 0.7f);
            if (Crossed(t, Face + 0.45f)) Sound(t, Noise.Whine, 0.12f);
            if (Crossed(t, Full + 0.45f)) Sound(t, Noise.Grab, 0.9f);
            turn = Mathf.MoveTowards(turn, 36f * Math.Max(0, loaded - 1), dt * 560f);

            // ---- the camera
            View view;
            string shot;
            float blur = 0f;
            int hero = -1;
            if (t < Gun)
            {
                shot = "walk";
                view = Orbit(Vector3.zero, -1f, 0f, 90f, Mathf.Lerp(10.3f, 9.7f, Smooth(0f, Gun, t)), 30f);
            }
            else if (t < Face)
            {
                shot = "gun"; blur = 6f; hero = 0;
                float k = (t - Gun) / (Face - Gun);
                var middle = red.Root + red.Turn * (red.Stance.Gun + red.Stance.GunTurn * (V(0f, 0.035f, 0.19f) * Pose.GunSize));
                var way = V(Mathf.Lerp(0.90f, 0.70f, k), Mathf.Lerp(0.52f, 0.60f, k), Mathf.Lerp(0.34f, 0.58f, k)).normalized;
                view = new View { Target = middle + V(0f, -0.075f, 0f), Eye = middle + V(0f, -0.075f, 0f) + way * Mathf.Lerp(1.22f, 1.02f, Glide(k)), Up = Vector3.up, Fov = 28f };
            }
            else if (t < Full)
            {
                shot = "face"; blur = 7f; hero = 0;
                float k = (t - Face) / (Full - Face);
                var head = red.At(Limb.Head, V(0f, 0.19f, 0f));
                var way = V(Mathf.Lerp(0.42f, 0.24f, k), -0.04f, 0.92f).normalized;
                view = new View { Target = head, Eye = head + way * Mathf.Lerp(1.24f, 1.02f, Glide(k)), Up = Vector3.up, Fov = 27f };
                eyeHeld = view.Eye;
            }
            else if (t < Pan)
            {
                shot = "full"; blur = 2.5f; hero = 0;
                view = FullShot((t - Full) / (Pan - Full));
            }
            else if (t < Warm)
            {
                // Round the side of the yard, from one to the other
                shot = "pan";
                float u = Glide((t - Pan) / (Warm - Pan));
                View a = FullShot(1f), b = Round(0f);
                var side = V(-4.3f, 1.35f, -0.3f);
                view = new View { Eye = a.Eye * ((1 - u) * (1 - u)) + side * (2 * u * (1 - u)) + b.Eye * (u * u), Target = Vector3.Lerp(a.Target, b.Target, u), Up = Vector3.up, Fov = Mathf.Lerp(a.Fov, b.Fov, u) };
                blur = 2.5f * (1f - Smooth(Pan, Pan + 0.4f, t)); hero = blur > 0.05f ? 0 : -1;
            }
            else if (t < Rise)
            {
                shot = "warm";
                view = Round(t - Warm);
            }
            else if (t < Title)
            {
                // Up and over, until it is where it began
                shot = "rise";
                float u = Glide((t - Rise) / (Title - Rise - 0.2f));
                if (top.Fov == 0f) top = Round(Rise - Warm);
                var off = top.Eye - top.Target;
                float far = off.magnitude, up = Mathf.Asin(off.y / far) * Mathf.Rad2Deg, a = Mathf.Lerp(Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg, 90f, u) * Mathf.Deg2Rad;
                var target = Vector3.Lerp(top.Target, Vector3.zero, Glide((t - Rise) / (Title - Rise - 0.5f)));
                view = Orbit(target, -Mathf.Sin(a), -Mathf.Cos(a), Mathf.Lerp(up, 90f, Mathf.Pow(u, 0.6f)), Mathf.Lerp(far, 9.9f, u * u), Mathf.Lerp(top.Fov, 30f, u));
            }
            else
            {
                shot = "title";
                float since = t - Title;
                view = Orbit(Vector3.zero, -1f, 0f, 90f, 9.9f - 0.45f * (1f - Mathf.Exp(-since * 9f)) - 0.10f * since, 30f);
            }

            if (n % (60 / Fps) == 0) frames.Add(Frame(t, shot, view, blur, hero, loaded, turn, slid));
        }

        File.WriteAllText(Path.Combine(work, "frames.json"), "[\n" + string.Join(",\n", frames) + "\n]\n");
        global::Sound.Write(Path.Combine(work, "sound.wav"));
        Console.WriteLine($"{frames.Count} pictures, {frames.Count / (float)Fps:0.0} s");
    }

    static bool Crossed(float t, float at) => t >= at && t - 1f / 60f < at;

    static string N(params float[] v) => "[" + string.Join(",", v.Select(f => Math.Round(f, 4).ToString(CultureInfo.InvariantCulture))) + "]";
    static string N(Vector3 p) => N(p.x, p.y, p.z);
    static string F(float f) => Math.Round(f, 4).ToString(CultureInfo.InvariantCulture);

    static string One(Kid k)
    {
        var limbs = string.Join(",", Enumerable.Range(0, Den.Sim.Frame.Limbs).Select(i => { Vector3 p = k.Stance.At[i]; Quaternion q = k.Stance.Turn[i]; return N(p.x, p.y, p.z, q.x, q.y, q.z, q.w); }));
        string gun = "null";
        if (k.Holds)
        {
            Vector3 p = k.Root + k.Turn * k.Stance.Gun; Quaternion q = k.Turn * k.Stance.GunTurn;
            gun = N(p.x, p.y, p.z, q.x, q.y, q.z, q.w);
        }
        return $"{{\"root\":{N(k.Root)},\"yaw\":{F(k.Yaw)},\"open\":{F(k.Open)},\"mouth\":\"{k.Mouth}\",\"angry\":{(k.Angry ? "true" : "false")},\"limbs\":[{limbs}],\"gun\":{gun}}}";
    }

    static string Frame(float t, string shot, View v, float blur, int hero, int darts, float drum, float slid) =>
        $"{{\"t\":{F(t)},\"shot\":\"{shot}\",\"since\":{F(t - Title)},\"eye\":{N(v.Eye)},\"target\":{N(v.Target)},\"up\":{N(v.Up)},\"fov\":{F(v.Fov)},\"blur\":{F(blur)},\"hero\":{hero},"
        + $"\"darts\":{darts},\"drum\":{F(drum)},\"slide\":{F(slid)},\"kids\":[{One(red)},{One(blue)}]}}";
}
