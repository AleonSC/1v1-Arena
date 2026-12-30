// A mock-up of how an Apex Rush race could begin. The road is laid along its length from one place, and the world follows from there. A quiet look down the road, until the
// music slams in and a car flies over. Quick cuts from one of the traffic to the next, slow ones for the two players, everyone stops in
// their place on the grid, and the countdown the game already has begins.
//   dotnet ApexIntro.dll <circuit 0-4> <folder> <width> <height> <frames a second> <first frame> <end> <every how many>
//   dotnet ApexIntro.dll sounds <folder>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Racing;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

static class Intro
{
    // ---------------------------------------------------------------- when things happen, in seconds
    const float PrintFrom = 0.5f, PrintTo = 4.0f;    // the road is laid, slab after slab, from the origin once round and back to it
    const float WorldFrom = 2.2f, WorldTo = 6.2f;    // everything else follows from the same place, along the road and outwards from it
    const float Low = 7.3f;                           // down by the road, and quiet
    const float Beat = 0.4f, Music = 10.2f;            // the game's music, at 150 beats a minute. Every cut is on a beat
    const float Cuts = Music + 4 * Beat, Each = 2 * Beat, Grid = Cuts + 5 * Each, Red = Grid + 4 * Beat, Blue = Red + 8 * Beat, Both = Blue + 8 * Beat, Behind = Both + 1.6f;
    public const float Count = Both + 5 * Beat, Go = Count + 3f, End = Go + 1.6f;
    const float Origin = -176;                        // where both begin: just behind where the quiet look down the road is from
    const float GateOpens = 0.38f;

    const float Gravity = 27f; // the same as in Car.cs

    /// <summary>One car on its way from a portal to its place.</summary>
    sealed class Arrival
    {
        public int car;
        public float leaves, opens, fromS, fromX, fromY, toS, toX; // when, out of where, and to where
        public float age;                                       // since it came out, by its own clock
        public float s, x, y, speed, lift, yaw, pitch, pitchRate, was, rear, front;
        public bool there, landed, stopped;
        public float landedAt = -1, stoppedAt = -1;
        public Vector3 Middle(Track track) => track.At(s).Point(x, y + 0.6f);
    }

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    static float Part(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float Printed(float t, float length) => t < PrintFrom ? -60 : t >= PrintTo ? 1e6f : (0.02f * Part(t, PrintFrom, PrintTo) + 0.98f * Mathf.Pow(Part(t, PrintFrom, PrintTo), 2.7f)) * length;
    /// <summary>Once it has come round to where it began, all of it lights up and settles.</summary>
    static float Lit(float t) => 1 + 2f * Part(t, PrintTo, PrintTo + 0.6f);
    /// <summary>How far the world has followed. Off the road it takes longer: see Emerge.</summary>
    static float Grown(float t, float length) => t < WorldFrom ? -60 : t >= WorldTo + 0.5f ? 1e7f : (length + 1500f) * Mathf.Pow(Part(t, WorldFrom, WorldTo + 0.5f), 2.1f);

    /// <summary>How fast time goes: slowly while a player comes out and comes down.</summary>
    static float Pace(float t)
    {
        foreach (float from in new[] { Red, Blue })
        {
            float k = t - from;
            if (k < 0 || k >= 8 * Beat) continue;
            if (k < 0.5f) return 1;
            if (k < 4 * Beat) return Mathf.Lerp(1, 0.20f, Ease((k - 0.5f) / 0.12f)); // the first shot
            if (k < 6 * Beat) return 0.42f; // coming down
            return Mathf.Lerp(0.42f, 1, Ease((k - 6 * Beat) / 0.25f));
        }
        // And for a moment as the first one comes over.
        if (t > Music + 0.16f && t < Music + 1.2f) return t < Music + 0.9f ? Mathf.Lerp(1, 0.5f, Ease((t - Music - 0.16f) / 0.1f)) : Mathf.Lerp(0.5f, 1, Ease((t - Music - 0.9f) / 0.3f));
        return 1;
    }

    /// <summary>When a cut leaves some of a car's way out: the car, and how many metres it has left.</summary>
    static readonly (float at, int car, float left)[] Skips =
    {
        (Grid, 3, 15), (Grid, 4, 25), (Grid, 5, 35), (Grid, 6, 44), (Grid, 7, 53), (Both, 0, 22), (Both, 1, 32),
    };

    static T Private<T>(object of, string name) => (T)of.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(of);

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        if (args[0] == "sounds") { Noises.Write(args[1]); return; }
        var track = Track.Of(int.Parse(args[0]));
        string folder = args[1];
        Screen.width = int.Parse(args[2]);
        Screen.height = int.Parse(args[3]);
        int fps = int.Parse(args[4]), first = int.Parse(args[5]), end = Math.Min(int.Parse(args[6]), Mathf.CeilToInt(End * fps)), every = int.Parse(args[7]);
        GameManager.Who = 0;
        Paper.Begin(folder);

        var race = new Race(track, 1f, 77);
        race.Computer[0] = race.Computer[1] = true;
        var root = new GameObject("Race").transform;
        var view = new RaceView(root, track);
        var look = Private<Look>(Private<Surroundings>(view, "surroundings"), "look");
        var effects = Private<Effects>(view, "effects");
        var views = Private<CarView[]>(view, "cars");
        var chase = Private<ChaseCamera[]>(view, "chase")[0].Camera;
        var post = chase.GetComponent<PostFx>();
        float shafts = post.Shafts;
        foreach (var g in GameObject.All) for (var p = g.transform; p != null; p = p.parent) if (p.gameObject.name.StartsWith("Car ") && p != g.transform) { g.name = "car" + p.gameObject.name.Substring(4) + " " + g.name; break; }
        var trails = GameObject.All.SelectMany(g => g.Parts).OfType<TrailRenderer>().ToList();

        // Who comes out of which portal, and when: one of the traffic over the camera, five in quick cuts, the two players last.
        var places = new (int car, float x, float y, float s, float opens, float leaves)[]
        {
            (2, -0.4f, 6.2f, -182, Music - 0.55f, Music - 0.22f),
            (3, 3.5f, 8.5f, -150, Cuts - 0.4f, Cuts + 0.12f), (4, -5.5f, 7f, -150, Cuts + Each - 0.6f, Cuts + Each - 0.12f), (5, 5f, 7.5f, -150, Cuts + 2 * Each - 0.5f, Cuts + 2 * Each - 0.02f),
            (6, -3.5f, 8f, -150, Cuts + 3 * Each - 0.5f, Cuts + 3 * Each), (7, 1.5f, 7f, -150, Cuts + 4 * Each - 0.7f, Cuts + 4 * Each - 0.30f),
            (0, -3.4f, 12f, -150, Red + 0.08f, Red + 0.55f), (1, 3.4f, 12f, -150, Blue + 0.08f, Blue + 0.55f),
        };
        var arrivals = places.Select(p => new Arrival { car = p.car, opens = p.opens, leaves = p.leaves, fromX = p.x, fromY = p.y, fromS = p.s, toS = race.Cars[p.car].pose.progress, toX = race.Cars[p.car].pose.x }).ToList();
        Mesh disc = Look.Upload("Gate", ItemMesh.Portal());
        var gates = arrivals.Select(a =>
        {
            var m = new Material(Resources.Load<Shader>("IntroPortal"));
            Color n = Look.Styles[a.car].neon.linear;
            m.SetVector("_Color", new Vector4(n.r * 1.5f, n.g * 1.5f, n.b * 1.5f, 1));
            m.SetFloat("_Seed", a.car);
            var r = Look.Spawn("Gate " + a.car, disc, root, m, false);
            return (r, m);
        }).ToList();
        var debts = new float[8];

        // The road, for the page: x, z, how far from the origin, half of how wide. Side lanes count from the main road's metres.
        var way = new List<float>();
        void Along(int lane, float from, float to) { for (float s = from; s < to; s += 2f) { var p = track.At(lane, s).pos; way.Add(p.x); way.Add(p.z); way.Add(Mathf.Repeat(s - Origin, track.Length)); way.Add(track.HalfWidthOf(lane)); } }
        Along(0, Origin, track.Length + Origin);
        foreach (var fork in track.Forks) Along(fork.Lane, fork.Nose, fork.Rejoin);

        var eyes = new Eyes(track);
        var state = new RaceState();
        var events = new List<object>();
        void Heard(string what, float when, float loud = 1, float pan = 0, float s = 0) => events.Add(new { what, when, loud, pan, s });
        Heard("print", PrintFrom); Heard("closed", PrintTo); Heard("world", WorldFrom);
        foreach (var a in arrivals) if (a.car != 2) Heard("gate", a.opens, a.car < 2 ? 1f : 0.5f, a.fromX / 14f);
        Heard("music", Music);
        for (int i = 0; i < 3; i++) Heard("count", Count + i);
        Heard("go", Go);

        const float dt = 1f / 120f;
        int steps = Mathf.RoundToInt(1f / dt / fps);
        float t = 0, clock = 0;
        var frames = new List<object>();
        var heard = new List<object>();
        List<float> paces = new List<float>(); var slides = new List<float[]>();
        bool reset = true;
        for (int frame = 0; frame < end; frame++)
        {
            float was = clock;
            for (int k = 0; k < steps; k++, t += dt)
            {
                float pace = Pace(t);
                clock += dt * pace;
                foreach (var (at, car, left) in Skips)
                    if (t >= at && t - dt < at)
                    {
                        var a = arrivals.First(q => q.car == car);
                        // What the cut leaves out: it is further along by now.
                        a.there = a.landed = true; a.stopped = false; a.landedAt = -9; a.age = 9; a.y = a.lift = a.pitch = a.pitchRate = a.rear = a.front = 0;
                        a.s = a.toS - left; a.fromS = a.toS - left - 16; a.fromX = a.x = a.toX + (car % 2 == 0 ? 1.4f : -1.4f); a.speed = 58f;
                        views[car].Reset();
                        a.leaves = -9; a.opens = -9;
                    }
                foreach (float at in new[] { Red + 4 * Beat, Blue + 4 * Beat }) // nor all of the fall
                    if (t >= at && t - dt < at) for (int n = 0; n < 48; n++) Drive(arrivals.First(q => q.car == (at < Blue ? 0 : 1)), t, dt, views, effects, Heard);
                foreach (var a in arrivals) Drive(a, t, dt * pace, views, effects, Heard);
                if (t >= Go) race.Step(new CarInput[Race.Players]);
            }
            Time.time = Time.unscaledTime = clock;
            float step = Mathf.Max(clock - was, 0.0001f);
            float air = Ease(Part(t, WorldFrom + 0.8f, WorldTo)), sky = Part(t, WorldFrom + 1.2f, WorldTo + 0.1f);
            Shader.SetGlobalFloat("_IntroAir", air);
            state.Take(race, 1, t < Count ? 0 : 1);
            if (t < Go)
            {
                foreach (var a in arrivals)
                {
                    ref CarState c = ref state.cars[a.car];
                    c.pose = new CarPose { progress = a.there ? a.s : a.fromS, x = a.there ? a.x : a.fromX, y = a.there ? a.y : -500f, yaw = a.yaw, pitch = a.pitch, wheel = Mathf.Clamp(a.yaw * 0.8f, -0.3f, 0.3f) };
                    c.along = a.there ? a.speed : 0;
                    c.lift = a.lift;
                    c.airborne = a.there && a.y > 0.01f;
                    c.throttle = a.there && !a.stopped && a.speed > 50 ? 1 : 0;
                    c.rearSlide = a.rear;
                    c.frontSlide = a.front;
                    c.boosting = a.there && !a.stopped && a.rear == 0 && a.age < (a.car < 2 ? 1.6f : 0.6f); // flames, as it bursts out
                }
            }
            if (reset) { view.Update(state, 0); reset = false; }
            view.Update(state, step);
            for (int i = 0; i < gates.Count; i++)
            {
                var (r, m) = gates[i];
                Arrival a = arrivals[i];
                float opened = a.opens, shut = a.car < 2 ? a.leaves + 1.05f : a.leaves + 0.75f, open = Mathf.Min(Part(t, opened, opened + GateOpens), 1 - Part(t, shut, shut + 0.22f));
                r.enabled = open > 0;
                if (!r.enabled) continue;
                Frame f = track.At(a.fromS);
                Vector3 at = f.Point(a.fromX, a.fromY + 0.7f);
                Quaternion facing = Quaternion.LookRotation(f.forward, f.up);
                // A line first, then it springs open.
                float over = 1 - open, wide = Mathf.Min(1, open * 2.4f), high = Mathf.Max(0.02f, open < 0.35f ? 0.02f : 1 - Mathf.Pow(1 - (open - 0.35f) / 0.65f, 3) * Mathf.Cos((open - 0.35f) * 9f));
                float burst = t < a.leaves - 0.12f ? 0 : t < a.leaves ? (t - a.leaves + 0.12f) / 0.12f : Mathf.Exp(-a.age * 5f);
                r.transform.SetPositionAndRotation(at, facing);
                r.transform.localScale = new Vector3(wide, high, 1) * (3.15f * (1 + 0.12f * burst));
                m.SetFloat("_Power", open);
                m.SetFloat("_Burst", burst);
                Color neon = Look.Styles[a.car].neon;
                effects.Portal(at, facing, 3.15f * high, neon * (0.7f + 2f * burst), Vector3.zero, -1, ref debts[i], step * (0.25f + burst));
            }
            foreach (var trail in trails) trail.Follow(clock);

            // Whose eyes: ours, until the game's own camera takes over behind the player's car.
            float own = Ease(Part(t, Both + 0.5f, Behind));
            var game = (at: chase.transform.position, turn: chase.transform.rotation, fov: chase.fieldOfView);
            if (own < 1)
            {
                eyes.At(t, arrivals, out Vector3 at, out Vector3 to, out float fov, out float roll, out float shake);
                var turn = Quaternion.LookRotation(to - at, Vector3.up) * Quaternion.Euler(Mathf.Sin(t * 71f) * shake, Mathf.Sin(t * 83f) * shake, roll);
                chase.transform.SetPositionAndRotation(Vector3.Lerp(at, game.at, own), Quaternion.Slerp(turn, game.turn, own));
                chase.fieldOfView = Mathf.Lerp(fov, game.fov, own);
                post.Rush = 0;
            }
            post.Shafts = shafts * sky;

            {
                Vector3 eye = chase.transform.position, right = chase.transform.right;
                heard.Add(Enumerable.Range(0, 8).Select(i => { Vector3 d = views[i].Middle - eye; float far = d.magnitude; return new[] { state.cars[i].Speed, far, Vector3.Dot(d, right) / Mathf.Max(far, 1), arrivals.First(a => a.car == i).there ? 1 : 0, state.cars[i].throttle }; }).ToArray());
            }
            paces.Add(Pace(t)); slides.Add(Enumerable.Range(0, 8).Select(i => t < Go ? arrivals.First(a => a.car == i).rear : 0).ToArray());
            if (frame < first || (frame - first) % every != 0) continue;
            UI.Drawn.Clear();
            view.DrawHud(state);
            UI.Drawn.RemoveAll(d => (string)d[0] == "circle" && (float)d[3] > 200); // the map, which would only be a blot here
            Paper.Shoot(chase, frame.ToString("D5"), $"t {t:F2}");
            frames.Add(new
            {
                t, clock, air, sky, front = t < PrintTo ? Printed(t, track.Length) : 1e6f * Lit(t), before = t < PrintTo ? Printed(t - 0.30f, track.Length) : 1e6f * (Lit(t) - 1), wave = Grown(t, track.Length), waveBefore = Grown(t, track.Length) > 1e6f ? 1e7f : Grown(t - 0.42f, track.Length),
                hud = Ease(Part(t, Behind - 0.35f, Behind + 0.1f)), count = t < Count ? 0 : t < Go ? Go - t : t < Go + 0.7f ? -1 : 0, flash = Mathf.Exp(-Mathf.Abs(t - PrintTo) * 9f), origin = Ease(Part(t, 0.1f, 0.4f)) * (1 - 0.7f * Part(t, 1.5f, 3f)),
                cut = arrivals.Select(a => { Frame f = track.At(a.fromS); return new[] { a.car, f.forward.x, f.forward.y, f.forward.z, -Vector3.Dot(f.forward, f.Point(a.fromX, a.fromY)), a.there ? Mathf.Exp(-a.age * 6f) : 0 }; }).ToArray(),
            });
        }
        Paper.End(track.Layout.name);
        Vector3 start = track.At(Origin).pos;
        Theme theme = Theme.Of(track);
        float[] C(Color c) => new[] { c.linear.r, c.linear.g, c.linear.b };
        File.WriteAllText(Path.Combine(folder, "film.json"), JsonSerializer.Serialize(new { fps, frames, way, start = new[] { start.x, start.y, start.z }, length = track.Length, left = C(theme.left), right = C(theme.right), neon = Look.Styles.Select(s => C(s.neon)), title = "APEX RUSH", low = track.Frames.Min(f => f.pos.y) - 3f }));
        if (end >= Mathf.CeilToInt(End * fps)) File.WriteAllText(Path.Combine(folder, "heard.json"), JsonSerializer.Serialize(new { fps, seconds = End, events, cars = heard, pace = paces, slide = slides }));
        Console.WriteLine($"{track.Layout.name}: {frames.Count} frames; stopped at {string.Join(" ", arrivals.Select(a => a.stoppedAt.ToString("F2")))}");
    }

    /// <summary>Out of the portal, through the air, onto its wheels, to its place, and stop there exactly.</summary>
    static void Drive(Arrival a, float t, float dt, CarView[] views, Effects effects, Action<string, float, float, float, float> heard)
    {
        if (t < a.leaves || a.stopped && a.stoppedAt < t - 1.5f) return;
        if (a.there) a.age += dt;
        const float Fast = 58f, Brake = 33f;
        if (!a.there)
        {
            a.there = true;
            a.age = 0;
            a.s = a.fromS - 2.3f; a.x = a.fromX; a.y = a.fromY;
            a.speed = a.was = Fast;
            a.lift = 1.5f;
            views[a.car].Reset();
            heard("burst", a.car == 2 ? Music : t, a.car < 2 ? 1f : 0.7f, a.fromX / 14f, 0);
        }
        float left = a.toS - a.s;
        float most = Mathf.Sqrt(Mathf.Max(0, left > 1f ? 2 * Brake * (left - 1f) + 16f : 16f * left));
        bool braking = most < a.speed;
        if (a.landed) a.speed = Mathf.Min(a.speed, most);
        a.s += a.speed * dt;
        // From where it came out to its own side of the grid.
        float way = (a.s - a.fromS) / (a.toS - 16f - a.fromS), x = Mathf.Lerp(a.fromX, a.toX, Ease(way)), across = (x - a.x) / Mathf.Max(a.speed * dt, 0.001f);
        a.x = x;
        // The two players throw the tail out a little as they pull up.
        float throwing = a.car < 2 && a.landed ? Mathf.Sin(Mathf.Clamp01((26f - left) / 26f) * Mathf.PI) * 0.30f * (a.car == 0 ? -1 : 1) * Mathf.Clamp01(left * 0.4f) : 0;
        a.yaw = Mathf.Lerp(a.yaw, Mathf.Atan(across) + throwing, 1 - Mathf.Exp(-14f * dt));
        float want = 0;
        if (a.y > 0 || !a.landed)
        {
            a.lift -= Gravity * dt;
            a.y += a.lift * dt;
            want = Mathf.Clamp(-a.lift * 0.011f, -0.05f, 0.16f);
            if (a.y <= 0)
            {
                float hard = -a.lift;
                a.y = 0;
                if (!a.landed) { a.landed = true; a.landedAt = t; heard("land", t, Mathf.Clamp01(hard / 26f), a.x / 14f, 0); effects.Landing(views[a.car], Mathf.Clamp01(hard / 22f)); a.lift = 2.4f; a.y = 0.001f; a.pitchRate += 1.6f; }
                else a.lift = 0;
            }
        }
        bool down = a.landed && a.y <= 0;
        if (down && braking && a.speed > 4f) { want = 0.05f; if (a.rear == 0) heard("skid", t, 0.6f, a.x / 14f, 0); a.rear = Mathf.Min(0.75f, a.rear + dt * 6f); a.front = a.rear * 0.7f; }
        else a.rear = a.front = down && a.age < 1.5f ? 0.5f : 0;
        a.pitchRate += ((want - a.pitch) * 190f - a.pitchRate * 13f) * dt;
        a.pitch += a.pitchRate * dt;
        a.was = a.speed;
        if (!a.stopped && left < 0.03f) { a.stopped = true; a.stoppedAt = t; a.pitchRate -= 0.35f; heard("stop", t, 0.5f, a.x / 14f, 0); }
        if (!a.stopped) return;
        a.speed = 0; a.s = Mathf.Lerp(a.s, a.toS, 0.2f); a.x = a.toX;
    }

    /// <summary>Where the picture is taken from, in metres along, across and above the road, except high up over the circuit.</summary>
    sealed class Eyes
    {
        readonly Track track;
        readonly Vector3 middle;
        readonly float size;
        readonly List<(float t, Vector3 at, Vector3 to, float fov)> rise = new List<(float, Vector3, Vector3, float)>();

        public Eyes(Track track)
        {
            this.track = track;
            Vector3 min = track.Frames[0].pos, max = min;
            foreach (var f in track.Frames) { min = Vector3.Min(min, f.pos); max = Vector3.Max(max, f.pos); }
            middle = (min + max) * 0.5f;
            size = Mathf.Max(max.x - min.x, max.z - min.z);
            Vector3 start = track.At(0).pos, out2 = start - middle;
            out2.y = 0;
            out2 = out2.normalized;
            Vector3 High(float back, float up, float turn) => middle + Quaternion.Euler(0, turn, 0) * out2 * (size * back) + Vector3.up * (size * up);
            // Behind the origin, low, as the first slabs go down and away from us. Up, to see it run round. Down again to where it began.
            const float O = Origin;
            rise.Add((0f, P(O - 9, -3.6f, 3.4f), P(O + 14, 0.5f, 0), 60));
            rise.Add((0.9f, P(O - 6, -3.4f, 3.6f), P(O + 26, 0.3f, 0), 62));
            rise.Add((1.75f, P(O - 2, -2f, 7f), P(O + 80, 0, 0), 66));
            rise.Add((2.6f, P(O - 40, 6f, 95f), P(O + 260, 0, 0), 62));
            rise.Add((3.6f, High(0.80f, 0.50f, 6), middle + out2 * size * 0.10f, 52));
            rise.Add((4.7f, High(0.76f, 0.42f, -5), middle + out2 * size * 0.14f, 50));
            rise.Add((5.75f, Vector3.Lerp(High(0.55f, 0.24f, -8), P(-200, 4, 60), 0.72f), P(-20, 0, 0), 58));
            rise.Add((6.4f, P(-196, 1.5f, 24f), P(-60, 0, 2), 62));
            rise.Add((6.95f, P(-162, -0.6f, 4.5f), P(-125, -0.4f, 0), 62));
            rise.Add((Low + 0.25f, P(-151, -1.2f, 0.72f), P(-138, -0.8f, -1.55f), 60));
        }

        Vector3 P(float s, float x, float y) => track.At(s).Point(x, y);

        public void At(float t, List<Arrival> cars, out Vector3 at, out Vector3 to, out float fov, out float roll, out float shake)
        {
            roll = shake = 0;
            if (t < Low + 0.25f)
            {
                // Through all of them in one go.
                int i = 0;
                while (i < rise.Count - 2 && rise[i + 1].t <= t) i++;
                var (a, b, before, after) = (rise[i], rise[i + 1], rise[Math.Max(0, i - 1)], rise[Math.Min(rise.Count - 1, i + 2)]);
                float k = (t - a.t) / (b.t - a.t), h = b.t - a.t;
                Vector3 Smooth(Func<(float t, Vector3 at, Vector3 to, float fov), Vector3> of)
                {
                    // Never past the next one: under the road, say.
                    float Slope(float d0, float h0, float d1, float h1) => d0 * d1 <= 0 ? 0 : Mathf.Sign(d1) * Mathf.Min(Mathf.Abs((d0 + d1) / (h0 + h1)), 2.6f * Mathf.Min(Mathf.Abs(d0 / h0), Mathf.Abs(d1 / h1)));
                    Vector3 Way(Vector3 d0, float h0, Vector3 d1, float h1) => new Vector3(Slope(d0.x, h0, d1.x, h1), Slope(d0.y, h0, d1.y, h1), Slope(d0.z, h0, d1.z, h1)) * h;
                    Vector3 v0 = i == 0 ? Vector3.zero : Way(of(a) - of(before), a.t - before.t, of(b) - of(a), h), v1 = i + 2 >= rise.Count ? Vector3.zero : Way(of(b) - of(a), h, of(after) - of(b), after.t - b.t);
                    float k2 = k * k, k3 = k2 * k;
                    return of(a) * (2 * k3 - 3 * k2 + 1) + v0 * (k3 - 2 * k2 + k) + of(b) * (3 * k2 - 2 * k3) + v1 * (k3 - k2);
                }
                at = Smooth(p => p.at);
                to = Smooth(p => p.to);
                fov = Mathf.Lerp(a.fov, b.fov, Ease(k));
                return;
            }
            Arrival Car(int n) => cars.First(c => c.car == n);
            float Thud(int n, float much) { var c = Car(n); return c.landedAt > 0 && t >= c.landedAt ? much * Mathf.Exp(-(t - c.landedAt) * 8f) : 0; }
            if (t < Cuts)
            {
                // Close to the road and still, but for a breath, until one comes over.
                var c = Car(2);
                float k = Part(t, Low + 0.25f, Cuts), after = Mathf.Clamp01(c.age / 0.8f);
                at = P(-151 + 1.6f * k, -1.2f, 0.72f);
                to = Vector3.Lerp(P(-138 + 1.6f * k, -0.8f, -1.55f), P(-110, -1.5f, 0.6f), c.there ? Ease(after) : 0);
                fov = 60;
                shake = Thud(2, 1.1f) + (c.there ? 0.7f * Mathf.Exp(-Mathf.Abs(c.age - 0.5f) * 9f) : 0);
                return;
            }
            if (t < Grid)
            {
                int n = Mathf.Min(4, (int)((t - Cuts) / Each));
                var c = Car(3 + n);
                float k = (t - Cuts) / Each - n;
                Vector3 it = c.there ? c.Middle(track) : P(c.fromS, c.fromX, c.fromY + 0.7f);
                shake = Thud(3 + n, 1f);
                switch (n)
                {
                    case 0: at = P(-118, 6.2f, 1.1f); to = it; fov = Mathf.Lerp(40, 58, k); roll = -6; return;              // from below, as it comes over
                    case 1: at = P(-104, 3.2f, 0.8f); to = it; fov = 46; roll = 4; return;                                      // from the side, coming down
                    case 2: at = P(c.s - 9.5f + 1.5f * k, c.x - 2.6f, c.y + 2.6f); to = it + track.At(c.s).forward * 7f; fov = 64; roll = -4; return; // through the portal behind it
                    case 3: at = P(-46, 1.5f, 0.8f); to = it; fov = Mathf.Lerp(9, 22, k * k); return;                            // far away, straight at us
                    default: at = P(-101, 4.6f, 0.45f); to = it + track.At(c.s).forward * 1.5f; fov = 60; roll = -5; return;      // where it comes down
                }
            }
            if (t < Red)
            {
                // From the front of the grid, as the traffic pulls up at it.
                float k = Part(t, Grid, Red);
                at = P(1.5f - 1.4f * k, 1.2f - 1.6f * k, 2.7f + 0.5f * k);
                to = P(-22, 0.1f, 0.2f);
                fov = 43;
                return;
            }
            if (t < Both)
            {
                int who = t < Blue ? 0 : 1;
                float from = who == 0 ? Red : Blue, k = t - from, side = who == 0 ? 1 : -1;
                var c = Car(who);
                Vector3 it = c.there ? c.Middle(track) : P(c.fromS, c.fromX, c.fromY + 0.7f);
                if (k < 4 * Beat)
                {
                    // Under the portal, looking up into it, as the nose comes through.
                    float g = k / (4 * Beat);
                    at = who == 0 ? P(-121 - 2f * g, c.fromX + 4.2f - 1.2f * g, 8.2f - 0.8f * g) : P(-122 - 2.5f * g, c.fromX - 4.6f + 1.4f * g, 13.6f - 1.6f * g);
                    to = Vector3.Lerp(P(c.fromS, c.fromX, c.fromY + 0.7f), it, 0.8f);
                    fov = Mathf.Lerp(24, 34, g);
                    roll = side * Mathf.Lerp(9, 3, g);
                    return;
                }
                {
                    // Coming down beside us.
                    float g = (k - 4 * Beat) / (4 * Beat);
                    at = who == 0 ? P(c.s + 6.5f - 6.5f * g, c.x + 4.4f - 0.6f * g, 0.55f + 0.5f * g) : P(c.s + 8.5f - 3f * g, c.x - 2.6f - 1.6f * g, 0.45f + 0.3f * g);
                    to = it + Vector3.up * (-0.15f);
                    fov = Mathf.Lerp(50, 58, g);
                    roll = -side * 4 * (1 - g);
                    shake = Thud(who, 1.8f);
                }
                return;
            }
            {
                // Round the player's own car as it slides into its place.
                var me = cars.First(c => c.car == 0);
                float k = Ease(Part(t, Both, Behind));
                float turn = Mathf.Lerp(-0.62f, -Mathf.PI * 0.98f, k), away = Mathf.Lerp(7.2f, 6.6f, k);
                float s = me.toS + 0.6f * (me.s - me.toS);
                at = P(s + Mathf.Cos(turn) * away, me.x + Mathf.Sin(turn) * away * 0.72f, Mathf.Lerp(0.8f, 2.1f, k));
                to = P(s + 0.4f + 3f * k, me.x + 0.9f * (1 - k), 0.7f);
                fov = Mathf.Lerp(52, 60, k);
            }
        }
    }
}
