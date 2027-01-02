using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieFilming
{
    /// <summary>What the camera and the picture are like at one moment.</summary>
    sealed class View
    {
        public Vector3 Eye, To; public float Fov = 50f, Roll, Shake = 1f;
        public Color Fog = new Color(0.004f, 0.005f, 0.008f); public float Thick = 0.045f;
        public Color Sky = new Color(0.006f, 0.008f, 0.014f), Below = new Color(0.003f, 0.003f, 0.004f);
        public Color Moon = new Color(0f, 0f, 0f);
        public float Bright = 1f, Black;                // Black: 1 is nothing at all
        public float Focus = 6f, Blur;                  // depth of field: what is sharp, and how soft the rest gets
        public float Air = 1f;                          // how dusty it is
        public float Night;                             // how much of the night sky there is to see
    }

    sealed class Shot
    {
        public string Name, What; public float From, To;
        public Func<float, View> Eye;
        public Action<Stage, float> Play;
    }

    /// <summary>All of the intro: what happens when, and where the camera is. Seconds everywhere.</summary>
    sealed class Film
    {
        // ---------------------------------------------------------------- when
        public const float Pass = 6.6f, Still = 7.35f, EyesOpen = 8.45f, Lights = 10.1f, Charge = 10.7f, Chase = 13.7f;
        public const float Horde = 15.9f, Boots = 16.9f, Gap = 18.0f, Halt = 19.9f, Wall = 21.7f, Above = 23.7f, Look = 25.6f, Turn = 28.2f, Red = 30.4f, Blue = 31.5f, Aim = 32.6f, Rush = 34.4f, Dark = 36.3f;
        public const float Zombie = 36.85f, Survival = 38.75f, End = 43f;
        /// <summary>When the lamps come on over the horde, the furthest first.</summary>
        public static readonly (int lamp, float at)[] Surge = { (6, 9.75f), (5, 10.1f), (4, 10.55f), (3, 11.0f) };
        /// <summary>How long cocking the rifle takes, and when in that the bolt goes back and forward (see Survivor).</summary>
        public const float Racking = 1.0f, BoltBack = 0.44f, BoltHome = 0.58f;

        public readonly List<Shot> Shots = new List<Shot>();
        readonly Set set;
        readonly Survivor[] two = { new Survivor(0), new Survivor(1) };
        readonly List<(Dead who, float lane, float row, float fast)> horde = new List<(Dead, float, float, float)>();

        static float Step(float a, float b, float x) => Stage.Step(a, b, x);
        static float Drift(float t, int seed) => Stage.Drift(t, seed);
        static float Mix(float a, float b, float k) => Mathf.Lerp(a, b, k);

        public Film(int seed)
        {
            set = new Set(seed);
            // Shoulder to shoulder, in uneven rows, the quick ones in front.
            int n = 0;
            for (int row = 0; row < 24; row++)
                for (int k = 0; k < 7; k++)
                {
                    int id = n++ + seed * 1000;
                    bool brute = row == 2 && k == 4 || row == 6 && k == 1 || row == 11 && k == 5 || row == 17 && k == 2;
                    int kind = brute ? 2 : Stage.Luck(id, 30) < (row < 3 ? 0.45f : 0.2f) ? 1 : 0;
                    float lane = ((k + 0.5f + (row % 2 - 0.5f) * 0.5f + Stage.Luck(id, 31, -0.3f, 0.3f)) / 7f) * 2f - 1f;
                    horde.Add((new Dead(id, kind), Mathf.Clamp(lane, -0.97f, 0.97f), row * 1.75f + Stage.Luck(id, 32, -0.7f, 0.7f) - (kind == 1 && row < 3 ? 1.6f : 0f), Stage.Luck(id, 33, 0.95f, 1.05f)));
                }
            Direct();
        }

        // ---------------------------------------------------------------- who does what

        static Survivor.Pose Running(Vector3 at, float yaw, float gone, float run = 1f) => new Survivor.Pose { At = at, Yaw = yaw, Phase = gone * 2.05f, Run = run, LookPitch = 9f };

        /// <summary>
        /// The horde, coming down the street. front(t): where its first row is; it moves towards -z. Beyond the wall it spreads out over the map.
        /// close: up to where they are drawn at all, from the front. seen: how much of each there is to see yet.
        /// </summary>
        void Come(Stage s, float t, float from, Func<float, float> front, float close = 60f, float reach = 0.9f, Func<int, float, float> seen = null)
        {
            // How far each is through its steps follows from how fast they've been going, all the way. Added up once, in bits.
            const float Bit = 0.08f; int bits = Mathf.Max(0, Mathf.CeilToInt((t - 0.0001f - from) / Bit)); float Pace(int k) => Mathf.Abs(front(from + k * Bit + 0.03f) - front(from + k * Bit - 0.03f)) / 0.06f;
            if (!walked.TryGetValue(from, out var steps)) walked[from] = steps = new List<float[]> { new float[horde.Count] };
            for (int k = steps.Count; k < bits; k++) { var all = new float[horde.Count]; float pace = Pace(k - 1); for (int i = 0; i < all.Length; i++) all[i] = steps[k - 1][i] + horde[i].who.Rate(pace) * Bit; steps.Add(all); }
            float last = bits > 0 ? Pace(bits - 1) : 0f, rest = t - from - (bits - 1) * Bit;
            for (int i = 0; i < horde.Count; i++)
            {
                var (who, lane, row, fast) = horde[i]; if (row > close) continue;
                Vector3 At(float w)
                {
                    float z = front(w) * 1f + row - (fast - 1f) * (front(from) - front(w)) * 0.6f;
                    float wide = z > 30f ? 6.4f : z > 24f ? Mix(4.1f, 6.4f, Step(24f, 30f, z)) : Mix(13.5f, 4.1f, Step(6f, 24f, z));
                    if (z < 4f) wide = Mix(6.5f, 13.5f, Step(-13f, 4f, z));
                    var p = set.Around(new Vector3(lane * wide + 0.35f * Drift(w * 0.8f + i * 7.3f, 5), 0, z));
                    p.y = set.Ground(p.x, p.z); return p;
                }
                var at = At(t); var way = (At(t + 0.06f) - At(t - 0.06f)) * (1f / 0.12f); way.y = 0f; float speed = way.magnitude;
                float step = bits > 0 ? steps[bits - 1][i] + who.Rate(last) * rest : 0f;
                float yaw = speed > 0.3f ? Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg : 180f;
                if (yaw < 0f) yaw += 360f; yaw = Mix(yaw, 180f, 0.35f) + 9f * Drift(t * 0.7f + i, 9);
                int first = s.Things.Count; who.Draw(s, at, yaw, t, step, speed, reach * Mix(0.6f, 1f, Stage.Luck(i, 40)));
                float hidden = seen == null ? 0f : 1f - seen(i, row); if (hidden > 0f) for (int k = first; k < s.Things.Count; k++) { var part = s.Things[k]; part.Fx.y = hidden; s.Things[k] = part; }
            }
        }

        /// <summary>Eyes in the dark.</summary>
        static void Eyes(Stage s, Vector3 eye, Func<int, float> open = null, float size = 1f)
        {
            for (int i = 0; i < Dead.Eyes.Count; i++)
            {
                var (at, way, c) = Dead.Eyes[i]; var to = eye - at; float far = to.magnitude, seen = Step(0.1f, 0.6f, Vector3.Dot(way, to / far)) * (open?.Invoke(i / 2) ?? 1f);
                if (seen > 0.02f) s.Glow(at, (0.10f + 0.0045f * far) * size, UI.Alpha(c, 0.85f * seen), 0.02f);
            }
        }

        static void StreetLight(Stage s, int i, float on, bool shadow, float power = 1f) => Set.Lamp(s, Set.StreetLamps[i], on, power, shadow, 0.9f);

        /// <summary>A little cold light from beside the camera, so that whoever is in front of it can be made out.</summary>
        static void Fill(Stage s, Vector3 at, Vector3 way, float power) => s.Lamps.Add(new Stage.Lamp { At = at, Way = way.normalized, Colour = new Color(0.72f, 0.84f, 1f), Power = power, Reach = 24f, Wide = 80f, Core = 0.15f });

        /// <summary>A lamp coming on: a clunk, a dip, and then it holds.</summary>
        static float Comes(float t, float at) => t < at ? 0f : Mathf.Clamp01((t - at) / 0.03f) * (1f - 0.75f * Step(0.1f, 0.14f, t - at) * Step(0.34f, 0.26f, t - at)) * (0.93f + 0.07f * Drift(t * 11f, (int)(at * 100f)));

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Direct()
        {
            void Add(string name, float from, float to, string what, Func<float, View> eye, Action<Stage, float> play) => Shots.Add(new Shot { Name = name, From = from, To = to, What = what, Eye = eye, Play = play });

            // ------------------------------------------------ 1. Nothing. Then two lights, a long way off, running
            const float Fast = 6.7f; Vector3 low = V(0.15f, 0.6f, 70f);
            Vector3 RedRuns(float t) => V(-1.0f + 0.25f * Mathf.Sin(t * 1.3f), 0f, 70f + Fast * (Pass - t)); Vector3 BlueRuns(float t) => V(1.15f + 0.2f * Mathf.Sin(t * 1.1f + 1f), 0f, 70f + Fast * (Pass + 0.32f - t));
            View Low(float t)
            {
                float near = Mathf.Exp(-Mathf.Pow((t - Pass - 0.15f) * 2.6f, 2f)), horde_ = Step(Charge, Chase, t), murk = Mix(0.3f, 0.8f, Step(2f, Pass, t)) + 0.9f * Step(Pass - 0.6f, Still, t) - 0.7f * Step(Charge - 0.5f, Charge + 1f, t);
                return new View { Eye = low, To = V(0.05f, 1.15f + 0.1f * horde_, 78f), Fov = Mix(46f, 41f, Step(0.5f, Pass, t)) + 7f * Step(Pass, EyesOpen, t), Shake = 0.5f + 2.6f * near + 2.2f * horde_, Roll = 1.2f, Black = 1f - Step(0.9f, 1.8f, t), Thick = Mix(0.034f, 0.021f, Step(Pass, EyesOpen + 1f, t)), Moon = new Color(0.66f, 0.72f, 1f) * (0.10f * Step(Pass - 1.2f, Still, t)), Fog = new Color(0.004f, 0.005f, 0.008f) * murk, Sky = new Color(0.006f, 0.008f, 0.014f) * murk, Below = new Color(0.003f, 0.003f, 0.004f) * murk, Air = 0.9f, Focus = Mathf.Max(3f, 70f + Fast * (Pass - t) - 70f), Blur = 0.25f * Step(3f, 6f, t) * Step(Still, Pass, t) };
            }
            Add("run", 0f, Still, "Pitch dark. Two head torches come out of it, running for their lives, and pass the camera", Low, (s, t) =>
            {
                for (int who = 0; who < 2; who++)
                {
                    var at = who == 0 ? RedRuns(t) : BlueRuns(t); if (at.z < 66f) continue;
                    var p = Running(at, 180f, Fast * t + who * 0.8f); float back = who == 0 ? Step(2.7f, 3.0f, t) * Step(4.0f, 3.6f, t) : Step(4.35f, 4.65f, t) * Step(5.5f, 5.15f, t);
                    p.LookYaw = (who == 0 ? 128f : -128f) * back; p.Twist = (who == 0 ? 30f : -30f) * back; p.LookPitch = 9f - 5f * back;
                    two[who].Draw(s, p); two[who].Light(s, Step(0.9f, 2.4f, t));
                }
            });

            // ------------------------------------------------ 2. A second of nothing at all. Eyes. Then the lamps, one after another
            float Front(float t) { float a = Mathf.Max(0f, Mathf.Min(t, Charge) - EyesOpen) * 1.5f, b = Mathf.Max(0f, t - Charge), up = 0.7f; return 85.3f - a - (b < up ? 1.5f * b + 0.5f * 2.8f / up * b * b : 1.5f * up + 0.5f * 2.8f * up + 4.3f * (b - up)); }
            Add("still", Still, EyesOpen, "The dark street, empty, and a second without a sound", Low, (s, t) => { });
            Add("horde", EyesOpen, Chase, "A horde that fills the street fades in out of the dark, eyes first. One street lamp after another comes on over it, and it charges", Low, (s, t) =>
            {
                Come(s, t, EyesOpen, Front, 46f, Mix(0.35f, 1f, Step(Charge - 0.3f, Charge + 0.6f, t)), (i, row) => Step(0f, 1.5f, t - EyesOpen - 0.15f - 0.03f * row - 0.5f * Stage.Luck(i, 50)));
                Eyes(s, low, i => Step(0f, 1.0f, t - EyesOpen - 0.1f - 1.1f * Stage.Luck(i, 50)), 1.15f);
                foreach (var (lamp, at) in Surge) StreetLight(s, lamp, Comes(t, at), true, lamp == 3 ? 1.5f : 2.6f);
                Fill(s, V(1.4f, 2.6f, 68.5f), V(-0.12f, -0.12f, 1f), 26f * Step(Charge - 0.2f, Charge + 1.4f, t));
                // One jumps at the camera, and that's the end of it.
                float j = (t - (Chase - 0.55f)) / 0.6f; if (j > 0f) leaper.Draw(s, Vector3.Lerp(V(0.85f, 0f, 75.4f), V(0.12f, -0.5f, 71.8f), j) + Vector3.up * 0.55f * 4f * j * (1f - j), 184f, t, t * 6f, 5f, 1f, 0.5f * j, Step(0f, 0.3f, j));
            });

            // ------------------------------------------------ 3. After them
            float Away(float t) => 66f - Fast * (t - Chase);
            void Two(Stage s, float t, Func<float, float> z, float apart, Action<Survivor.Pose[]> more = null, float torch = 1f, float yaw = 180f)
            {
                var p = new Survivor.Pose[2];
                for (int who = 0; who < 2; who++) p[who] = Running(V((who == 0 ? -1f : 1f) * apart + 0.12f * Mathf.Sin(t * 2f + who), 0, z(t) + (who == 0 ? 0f : 0.75f)), yaw, Mathf.Abs(z(t) - 200f) + who * 0.7f);
                more?.Invoke(p); for (int who = 0; who < 2; who++) { two[who].Draw(s, p[who]); two[who].Light(s, torch); }
            }
            Add("chase", Chase, Horde, "Ahead of them as they run, the horde right behind", t => new View { Eye = V(1.05f - 0.5f * (t - Chase), 1.02f, Away(t) - 3.5f - 0.25f * (t - Chase)), To = V(0.0f, 1.3f, Away(t) + 1f), Fov = 50f, Shake = 2.6f, Roll = -2.5f, Focus = 4f, Blur = 0.5f, Thick = 0.03f, Air = 0.55f }, (s, t) =>
            {
                Two(s, t, Away, 0.75f, p => { float b = Step(14.5f, 14.75f, t) * Step(15.5f, 15.25f, t); p[0].LookYaw = 135f * b; p[0].Twist = 32f * b; p[0].LookPitch = p[1].LookPitch = 17f; p[1].LookYaw = -14f; }, 0.7f);
                Fill(s, V(-1.6f, 2.3f, Away(t) - 4f), V(0.2f, -0.2f, 1f), 14f);
                Come(s, t, Chase - 1f, w => Away(w) + 6.5f - 0.25f * (w - Chase), 34f, 1f);
                Eyes(s, V(1f, 1f, Away(t) - 3.5f)); for (int i = 1; i < 5; i++) StreetLight(s, i, 0.95f + 0.05f * Drift(t * 9f, i), i >= 2 && i < 4);
            });
            Add("jaws", Horde, Boots, "The horde itself, a brute in the middle of it", t => { float z = 57f - 5.6f * (t - Horde); return new View { Eye = V(-0.9f, 1.75f, z - 4.4f), To = V(0.55f, 1.4f, z), Fov = 40f, Shake = 3f, Roll = 3f, Focus = 5f, Blur = 0.6f, Thick = 0.03f, Air = 0.6f }; }, (s, t) =>
            {
                Come(s, t, Horde - 1f, w => 56.5f - 5.6f * (w - Horde), 30f, 1f); Eyes(s, V(-0.9f, 1.75f, 52f)); for (int i = 0; i < 5; i++) StreetLight(s, i, 1f, i >= 1 && i < 4);
                Fill(s, V(-1.9f, 2.2f, 57f - 5.6f * (t - Horde) - 4.6f), V(0.35f, -0.12f, 1f), 26f);
            });
            Add("boots", Boots, Gap, "Boots through the puddles", t => { float z = 56f - Fast * (t - Boots); return new View { Eye = V(2.35f, 0.3f, z - 1.9f), To = V(-0.35f, 0.62f, z + 0.9f), Fov = 44f, Shake = 2.4f, Roll = -4f, Focus = 3.4f, Blur = 0.6f, Thick = 0.03f, Air = 0.5f }; }, (s, t) =>
            {
                float Z(float w) => 56f - Fast * (w - Boots); Two(s, t, Z, 0.6f, p => { p[0].LookPitch = p[1].LookPitch = 20f; });
                Come(s, t, Boots - 1f, w => Z(w) + 5.6f, 24f, 1f); Eyes(s, V(2.3f, 0.3f, Z(t) - 2f)); Fill(s, V(3f, 1.4f, Z(t) - 2.4f), V(-0.8f, -0.05f, 0.8f), 11f); for (int i = 0; i < 4; i++) StreetLight(s, i, 1f, i >= 1 && i < 3);
            });
            Add("gap", Gap, Halt, "Behind them: a hole in a wall, and a sign they don't read", t => { float z = 44.5f - Fast * (t - Gap); return new View { Eye = V(0.9f - 0.35f * (t - Gap), 1.75f, z + 3.1f), To = V(-0.55f, 1.35f, z - 6f), Fov = 56f, Shake = 2.4f, Roll = 2f, Focus = 6f, Blur = 0.2f, Thick = 0.022f, Air = 0.17f, Fog = new Color(0.010f, 0.012f, 0.022f), Sky = new Color(0.02f, 0.024f, 0.042f), Night = 0.7f, Moon = new Color(0.66f, 0.72f, 1f) * 0.12f }; }, (s, t) =>
            {
                Two(s, t, w => 44.5f - Fast * (w - Gap), 0.72f, p => { p[0].LookYaw = 18f * Step(Gap + 0.1f, Gap + 0.45f, t) * Step(Gap + 1.2f, Gap + 0.8f, t); p[1].LookYaw = 5f * Drift(t, 4); p[0].LookPitch = p[1].LookPitch = 3f; }, 1.1f);
                StreetLight(s, 0, 0.8f + 0.2f * Drift(t * 5f, 3), true); StreetLight(s, 1, 1f, true); Set.MapLights(s, t, 0, 0.8f);
            });

            // ------------------------------------------------ 4. The map. There is no other way out of it
            View Map(View v) { v.Fog = new Color(0.016f, 0.019f, 0.034f); v.Thick = 0.026f; v.Sky = new Color(0.035f, 0.041f, 0.07f); v.Below = new Color(0.016f, 0.015f, 0.018f); v.Moon = new Color(0.66f, 0.72f, 1f) * 0.32f; v.Night = 1f; return v; }
            float Skid(float t) { float k = t - Halt, stop = 0.75f; return 5.5f - (k < stop ? Fast * k : Fast * stop + (k < stop + 0.55f ? Fast * (k - stop) - 0.5f * Fast / 0.55f * (k - stop) * (k - stop) : Fast * 0.55f * 0.5f)); }
            float Slow(float t) => Mathf.Clamp01(1f - (t - Halt - 0.75f) / 0.55f);
            Add("halt", Halt, Wall, "Into the map, and they pull up short", t => Map(new View { Eye = V(0.75f, 0.6f, -5.9f - 0.25f * (t - Halt)), To = V(-0.05f, 1.45f, 0f), Fov = 48f, Shake = 1.6f - 1f * Step(Halt + 0.8f, Halt + 1.3f, t), Roll = 2.5f, Focus = Mathf.Max(3f, Skid(t) + 5.9f), Blur = 0.35f, Air = 0.45f }), (s, t) =>
            {
                float run = Slow(t), z = Skid(t), stop = Step(Halt + 0.7f, Halt + 0.95f, t) * Step(Halt + 1.6f, Halt + 1.2f, t), up = Step(Halt + 1.0f, Halt + 1.6f, t);
                for (int who = 0; who < 2; who++)
                {
                    var p = Running(V(who == 0 ? -0.95f : 0.85f, 0, z + who * 0.5f), 180f, 300f - z + who * 0.7f, Mathf.Sqrt(run)); p.Lean = -15f * stop; p.Dip = 0.07f * stop + 0.03f; p.LookPitch = Mix(16f, -7f, up); p.LookYaw = (who == 0 ? 22f : -26f) * up * Step(0f, 0.35f, t - Halt - 1.15f); p.Ready = 0.5f * up;
                    two[who].Draw(s, p); two[who].Light(s, 0.8f);
                }
                Set.MapLights(s, t, 2);
            });
            Add("wall", Wall, Above, "Their light goes up a wall: NO WAY OUT", t => Map(new View { Eye = V(Mix(0.5f, -0.35f, Step(Wall, Above, t)), 1.55f + 0.15f * Step(Wall, Above, t), -10.2f - 4.6f * Step(Wall, Above + 0.5f, t)), To = V(Mix(-0.6f, -2.45f, Step(Wall, Above, t)), 1.75f, -25f), Fov = Mix(50f, 36f, Step(Wall + 0.3f, Above + 0.3f, t)), Shake = 0.7f, Focus = 11f, Blur = 0.3f, Air = 0.11f }).With(v => v.Thick = 0.012f), (s, t) =>
            {
                for (int who = 0; who < 2; who++)
                {
                    float k = t - Wall; var p = Panting(V(who == 0 ? -1.25f : 1.2f, 0, -13f - who * 0.3f), 180f, t, who); p.Ready = 0.5f;
                    if (who == 0) { p.LookYaw = Mix(58f, 5f, Step(0.05f, 0.75f, k)) + Mix(0f, -9f, Step(1.3f, 1.9f, k)); p.LookPitch = Mix(7f, -3.5f, Step(0f, 0.7f, k)) - 6f * Step(1.2f, 1.9f, k); }
                    else { p.LookYaw = Mix(-20f, 4f, Step(0.35f, 1.0f, k)) + Mix(0f, -46f, Step(1.25f, 1.9f, k)); p.LookPitch = Mix(-12f, -1.5f, Step(0.3f, 1.0f, k)); }
                    two[who].Draw(s, p); two[who].Light(s, 1.7f);
                }
                Set.MapLights(s, t, 1, 0.8f);
            });
            Add("above", Above, Look, "From above: four walls, two lights, and the horde coming in", t => Map(new View { Eye = V(-3.5f + 1.2f * (t - Above), 16f + 1.2f * (t - Above), -32.5f), To = V(0.3f, 0f, -7f + 0.8f * (t - Above)), Fov = 57f, Shake = 0.4f, Focus = 30f, Air = 0.35f, Bright = 1.35f, Thick = 0.02f }).With(v => v.Thick = 0.013f), (s, t) =>
            {
                for (int who = 0; who < 2; who++) { float k = t - Above; var p = Panting(V(who == 0 ? -0.8f : 0.8f, 0, -16.5f), 180f, t, who); p.LookYaw = (who == 0 ? 1f : -1f) * Mix(20f, 95f, Step(0.1f, 1.1f, k)); two[who].Draw(s, p); two[who].Light(s); }
                Come(s, t, Above - 1f, w => 25f - 5f * (w - Above), 40f, 1f); Eyes(s, V(-3f, 16f, -31f), null, 0.45f); Set.MapLights(s, t, 2, 1.25f); StreetLight(s, 0, 1f, false); StreetLight(s, 1, 1f, false);
            });

            // ------------------------------------------------ 5. They look at each other, and turn round
            float Late(float t) => 24f - 1.9f * (t - Look) - 2.2f * Mathf.Max(0f, t - Turn);
            Add("look", Look, Red, "They look at each other. Then they turn to face it", t => Map(new View { Eye = V(Mix(0.12f, 0f, Step(Look, Red, t)), 1.6f - 0.06f * Step(Turn, Red, t), -20.3f + 0.35f * Step(Look, Turn, t) - 0.75f * Step(Turn, Turn + 1.2f, t)), To = V(0f, 1.5f, -12f), Fov = 40f, Shake = 0.6f, Focus = Mix(3.4f, 16f, Step(Turn + 0.8f, Turn + 1.7f, t)), Blur = Mix(0.9f, 0.45f, Step(Turn + 0.6f, Turn + 1.6f, t)), Air = 0.22f }), (s, t) =>
            {
                for (int who = 0; who < 2; who++)
                {
                    float side = who == 0 ? -1f : 1f, lag = who == 0 ? 0f : 0.22f, at = Step(Look + 0.45f + lag, Look + 0.95f + lag, t), nod = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - Look - 1.75f - (who == 0 ? 0f : 0.35f)) / 0.45f)), round = Step(Turn + lag * 0.5f, Turn + 0.95f + lag * 0.5f, t);
                    var p = Panting(V(side * 0.62f, 0, -17f), 180f + side * 180f * round, t, who); // each turns past the other
                    p.LookYaw = side * 78f * at * (1f - round) + side * 25f * Mathf.Sin(round * Mathf.PI); p.LookPitch = 5f + 11f * nod - 3f * round; p.Twist = side * 16f * at * (1f - round);
                    p.Phase = round * Mathf.PI * 2f + who; p.Run = 0.28f * Mathf.Sin(round * Mathf.PI); p.Ready = Step(Turn + 0.2f, Turn + 1.1f, t);
                    two[who].Draw(s, p); two[who].Light(s, Mix(0.32f, 1f, round), true);
                }
                // The light that falls on their faces.
                s.Lamps.Add(new Stage.Lamp { At = V(-2.4f, 2.6f, -21.5f), Way = V(0.45f, -0.22f, 1f).normalized, Colour = new Color(1f, 0.62f, 0.3f), Power = 5.5f, Reach = 9f, Wide = 70f, Core = 0.2f });
                Come(s, t, Look - 1f, Late, 40f, 1f); Eyes(s, V(0, 1.6f, -20f)); Set.MapLights(s, t, 1); StreetLight(s, 0, 1f, false);
            });

            // ------------------------------------------------ 6. The rifles
            for (int k = 0; k < 2; k++)
            {
                int who = k; float from = who == 0 ? Red : Blue, to = who == 0 ? Blue : Aim; var gun = two[who]; Matrix4x4 rest = default;
                Survivor.Pose Racks(float t) { var p = Panting(V(who == 0 ? -0.62f : 0.62f, 0, -17f), 0f, t * 0.6f, who); p.Ready = 1f; p.Aim = 0.42f; p.AimPitch = -4f; p.LookPitch = 6f; p.Rack = Mathf.Clamp01((t - from - 0.04f) / Racking); return p; }
                Add(who == 0 ? "rack-red" : "rack-blue", from, to, who == 0 ? "Red cocks the rifle" : "Blue cocks theirs", t =>
                {
                    gun.Draw(aside, Racks(from)); aside.Clear(); rest = gun.Gun; // the camera doesn't jerk along
                    var eye = rest.MultiplyPoint3x4(who == 0 ? V(0.5f - 0.03f * (t - from), 0.17f, 0.24f) : V(0.42f, 0.22f, 0.36f - 0.03f * (t - from)));
                    return Map(new View { Eye = eye, To = rest.MultiplyPoint3x4(V(0.02f, 0.0f, -0.02f)), Fov = 38f, Shake = 0.35f, Roll = who == 0 ? -5f : 6f, Focus = 0.5f, Blur = 0.75f, Air = 0.2f });
                }, (s, t) =>
                {
                    two[1 - who].Draw(s, Panting(V(who == 0 ? 0.62f : -0.62f, 0, -17f), 0f, t, 1 - who).With(ready: 1f)); two[1 - who].Light(s, 0.8f, false);
                    gun.Draw(s, Racks(t)); gun.Light(s, 0.8f, false); var g = gun.Gun;
                    s.Lamps.Add(new Stage.Lamp { At = rest.MultiplyPoint3x4(V(0.7f, 0.85f, 0.75f)), Way = rest.MultiplyVector(V(-0.55f, -0.7f, -0.7f)).normalized, Colour = new Color(1f, 0.78f, 0.55f), Power = 1.5f, Reach = 4f, Wide = 60f, Core = 0.3f, Shadow = true, Near = 0.2f });
                    s.Lamps.Add(new Stage.Lamp { At = rest.MultiplyPoint3x4(V(0.35f, 0.25f, -0.95f)), Wide = 0f, Colour = who == 0 ? new Color(1f, 0.25f, 0.2f) : new Color(0.25f, 0.5f, 1f), Power = 0.5f, Reach = 3f });
                    Set.MapLights(s, t, 0, 0.7f);
                    // Sparks off the bolt as it slams home.
                    float age = t - from - 0.04f - BoltHome * Racking; if (age > 0f && age < 0.3f) for (int n = 0; n < 9; n++) { var v = V(Stage.Luck(n, 90, 0.3f, 1.1f), Stage.Luck(n, 91, 0f, 1.1f), Stage.Luck(n, 92, -0.8f, 0.4f)); s.Glow(g.MultiplyPoint3x4(V(0.04f, 0.03f, 0.05f) + v * age * 0.7f) + Vector3.down * 3f * age * age, 0.014f, new Color(1f, 0.7f, 0.3f, 1f - age / 0.3f), 0.001f); }
                    Come(s, t, Look - 1f, w => Late(Red) - 4.2f * (w - Red), 16f, 1f); Eyes(s, rest.MultiplyPoint3x4(Vector3.zero));
                });
            }

            // ------------------------------------------------ 7. Ready
            Add("ready", Aim, Rush, "Back to the wall, they take aim", t => Map(new View { Eye = V(0.5f - 0.3f * (t - Aim), 1.15f, -13.7f - 0.42f * (t - Aim)), To = V(0f, 1.42f, -17f), Fov = 38f, Shake = 0.8f, Roll = -1.5f, Focus = 3.6f, Blur = 0.45f, Air = 0.10f }), (s, t) =>
            {
                for (int who = 0; who < 2; who++) { float up = Step(Aim + 0.12f + who * 0.16f, Aim + 0.6f + who * 0.16f, t); var p = Panting(V(who == 0 ? -0.62f : 0.62f, 0, -17f + who * 0.1f), who == 0 ? 6f : -6f, t * 0.7f, who); p.Ready = 1f; p.Aim = Mix(0.3f, 1f, up); p.Twist = 24f * up; p.Dip += 0.05f * up; p.Lean += 5f * up; p.LookPitch = Mix(4f, 7f, up); p.LookRoll = -7f * up; p.AimPitch = 0f; two[who].Draw(s, p); two[who].Light(s, 0.16f); }
                s.Lamps.Add(new Stage.Lamp { At = V(-3f, 3f, -12.5f), Way = V(0.45f, -0.3f, -0.8f).normalized, Colour = new Color(1f, 0.74f, 0.45f), Power = 20f, Reach = 14f, Wide = 60f, Core = 0.2f, Shadow = true });
                Set.MapLights(s, t, 1);
            });
            Add("rush", Rush, Dark, "And it's on them", t => { float k = Step(Rush, Dark, t); return Map(new View { Eye = V(0.05f, 1.62f, -19.0f + 0.35f * k), To = V(0f, 1.38f, -10f), Fov = Mix(50f, 44f, k), Shake = 0.9f + 1.6f * k, Focus = Mix(12f, 3.5f, k), Blur = 0.3f, Air = 0.09f }); }, (s, t) =>
            {
                for (int who = 0; who < 2; who++) { var p = Panting(V(who == 0 ? -0.78f : 0.78f, 0, -17f), who == 0 ? 3f : -3f, t * 0.7f, who); p.Ready = 1f; p.Aim = 1f; p.Twist = 24f; p.Dip += 0.05f; p.Lean += 5f; p.LookPitch = 3f; p.LookYaw = 5f * Drift(t * 1.4f, who + 60); p.AimYaw = p.LookYaw; two[who].Draw(s, p); two[who].Light(s, 0.9f); }
                Come(s, t, Look - 1f, w => -4.6f - 5.4f * (w - Rush), 34f, 1f); 
                float j = (t - (Dark - 0.5f)) / 0.56f; if (j > 0f) leaper.Draw(s, Vector3.Lerp(V(0.15f, 0f, -12.4f), V(0.0f, 0.2f, -17.0f), j) + Vector3.up * 1.0f * 4f * j * (1f - j), 181f, t, t * 6f, 5f, 1f, 0.6f * j, Step(0f, 0.35f, j));
                Eyes(s, V(0f, 1.6f, -19f)); Set.MapLights(s, t, 1);
            });
            Add("title", Dark, End, "ZOMBIE. Then SURVIVAL", t => new View { Eye = V(0, 1, 0), To = V(0, 1, 5), Black = 1f, Shake = 0f }, (s, t) => { });
        }

        readonly Dictionary<float, List<float[]>> walked = new Dictionary<float, List<float[]>>();
        readonly Stage aside = new Stage(); // for what is only drawn to see where it is
        readonly Dead leaper = new Dead(4242, 1);

        /// <summary>Standing, out of breath.</summary>
        static Survivor.Pose Panting(Vector3 at, float yaw, float t, int who)
        {
            float breath = Mathf.Sin(t * 8.2f + who * 2f);
            return new Survivor.Pose { At = at, Yaw = yaw, Lean = 7f + 2.2f * breath, Dip = 0.03f + 0.007f * breath, LookPitch = 3f, Ready = 0.35f, Phase = who };
        }

        // ---------------------------------------------------------------- a picture

        public Shot During(float t) { for (int i = Shots.Count - 1; i > 0; i--) if (t >= Shots[i].From - 0.0005f) return Shots[i]; return Shots[0]; }

        /// <summary>Goes through all of it once, so that every model it ever uses has its number.</summary>
        public Film Rehearsed() { foreach (var shot in Shots) for (float t = shot.From; t < shot.To; t += 0.25f) At(shot, t, aside); aside.Clear(); return this; }

        /// <summary>Everything at a moment of a shot. The camera is held by somebody, so it is never quite still.</summary>
        public View At(Shot shot, float t, Stage s)
        {
            var v = shot.Eye(t); s.Clear(); Dead.Eyes.Clear();
            if (shot.Name != "title") set.Draw(s, shot.Name != "above");
            shot.Play(s, t);
            var way = (v.To - v.Eye).normalized;
            float N(int seed, float f) => Drift(t * f, seed) * 0.7f + Drift(t * f * 2.3f, seed + 50) * 0.3f;
            var turn = Quaternion.LookRotation(way) * Quaternion.Euler(N(1, 3.1f) * 0.75f * v.Shake, N(2, 2.7f) * 0.75f * v.Shake, v.Roll + N(3, 2.1f) * 0.6f * v.Shake);
            v.Eye += turn * new Vector3(N(4, 2.3f), N(5, 3.7f), 0f) * 0.022f * v.Shake;
            ahead = turn * Vector3.forward; right = turn * Vector3.right; up = turn * Vector3.up;
            return v;
        }
        public Vector3 ahead, right, up;
    }

    static class More
    {
        public static View With(this View v, Action<View> change) { change(v); return v; }
        public static Survivor.Pose With(this Survivor.Pose p, float ready) { p.Ready = ready; return p; }
    }
}
