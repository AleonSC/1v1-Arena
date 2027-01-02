using System.Collections.Generic;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// The picture, on every machine, from a Runner. The strips, one in every place (Tour), and the light on them were made in Blender
    /// (Art/Redline); this puts two cars on one, works the start lights, keeps the cameras behind their drivers, and everything in time.
    /// The shaders make a comic of it: see Strip.cginc and StripPage. Each run is somewhere else: the page turns, and there it is.
    /// </summary>
    public sealed class StripView
    {
        static readonly Color Dusk = new Color(0.30f, 0.17f, 0.30f), Amber = new Color(1f, 0.62f, 0.10f), Green = new Color(0.16f, 1f, 0.36f), Red = new Color(1f, 0.12f, 0.06f), Yellow = new Color(1f, 0.83f, 0.16f);

        /// <summary>One player's own camera, right behind them.</summary>
        sealed class Eye
        {
            public Camera Cam; public StripPage Page; public int Who;
            public float Fast, Lag, Kick, Over, Burst;
        }

        sealed class Bulb { public Renderer Look; public Vector3 At; public float On; public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock(); }

        readonly Transform root;
        readonly Eye[] eyes = new Eye[2];
        readonly StripRacer[] cars = new StripRacer[2];
        readonly Bulb[,] bulbs = new Bulb[2, 7];
        readonly StripFx fx;
        readonly Mesh dome;
        readonly float[] viewers = new float[2];
        readonly Vector4[] lamps = new Vector4[2], glows = new Vector4[2];
        static readonly int carsId = Shader.PropertyToID("_StripCars"), glowId = Shader.PropertyToID("_StripGlow"), beatId = Shader.PropertyToID("_StripBeat"), treeId = Shader.PropertyToID("_StripTree"), onId = Shader.PropertyToID("_On");
        float time, cheer, pulse, into = 9f, open = 9f;
        bool live, first = true;

        // Where it is: a number in Tour, or -1 as long as the joiner doesn't know. And the place after it, on its way from the disk while everyone reads the slip.
        int place = -1, coming = -1;
        Transform strip;
        StripFolk folk;
        ResourceRequest model, light;

        /// <summary>0 to 1: how far the page is turned between two runs, or before anyone knows where the first one is.</summary>
        public float Dark { get; private set; }

        public StripView(Transform root)
        {
            this.root = root;
            Make.Atmosphere(new Color(0.35f, 0.25f, 0.4f), Dusk, new Color(0.3f, 0.25f, 0.35f), Dusk, 0f); // only for what Unity lights itself, which is nothing much
            StripLook.Put("Tree", root, (r, part) =>
            {
                if (part.Length != 3 || part[0] != 'B') return;
                int who = part[1] - '0', which = part[2] - '0';
                bulbs[who, which] = new Bulb { Look = r, At = new Vector3(who == 0 ? -0.30f : 0.30f, Heights[which], StripLook.TreeAt - 0.08f) };
            }).localPosition = new Vector3(0f, 0f, StripLook.TreeAt);

            dome = Dome();
            var sky = new GameObject("Sky");
            sky.transform.SetParent(root, false);
            sky.AddComponent<MeshFilter>().sharedMesh = dome;
            var look = sky.AddComponent<MeshRenderer>();
            look.sharedMaterial = StripLook.Get("Sky");
            StripLook.Plain(look);

            fx = new StripFx(root);
            for (int p = 0; p < 2; p++)
            {
                cars[p] = new StripRacer(p, root);
                if (!GameManager.ViewportFor(p).HasValue) continue;
                var cam = Make.Cam(root, "Camera " + (p + 1), Dusk);
                cam.nearClipPlane = 0.15f; cam.farClipPlane = 4000f;
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                eyes[p] = new Eye { Cam = cam, Page = StripPage.On(cam), Who = p };
            }
        }

        /// <summary>How high the lamps hang on the pole: Tree in Art/Redline/car.py.</summary>
        static readonly float[] Heights = { 2.76f, 2.61f, 2.36f, 2.06f, 1.76f, 1.44f, 1.12f };

        public void Destroy()
        {
            fx.Destroy();
            if (dome != null) Object.Destroy(dome);
        }

        /// <summary>Leaves one place for another.</summary>
        void Go(int to)
        {
            if (strip != null) { strip.gameObject.SetActive(false); Object.Destroy(strip.gameObject); }
            place = to; coming = -1; model = light = null; // if they aren't here yet, Unity waits for them
            StripLook.Show(place);
            strip = StripLook.Put(StripLook.Model(place), root, StripLook.Stretch);
            folk = new StripFolk(place);
            fx.Go(place);
        }

        /// <summary>Has the place of the next run brought in, and lets go of the one before this. Neither is noticed while the slip is out.</summary>
        void Fetch(Meet meet)
        {
            if (meet.Champion >= 0 || meet.Shown < 0.4f) return;
            int next = Tour.At(meet.Seed, meet.Run + 1);
            if (coming == next) return;
            coming = next;
            Resources.UnloadUnusedAssets();
            model = Resources.LoadAsync<GameObject>("Redline/" + StripLook.Model(next));
            light = Resources.LoadAsync<Texture2D>(StripLook.File(next, "Light"));
        }

        /// <summary>A ball round the viewer, seen from inside.</summary>
        static Mesh Dome()
        {
            const int across = 32, up = 18;
            var v = new Vector3[(across + 1) * (up + 1)];
            var tris = new int[across * up * 6];
            for (int j = 0, k = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    float a = i * 2f * Mathf.PI / across, h = Mathf.Lerp(-0.5f, 0.5f, (float)j / up) * Mathf.PI;
                    v[j * (across + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(a) * Mathf.Cos(h));
                    if (i == across || j == up) continue;
                    int q = j * (across + 1) + i;
                    tris[k++] = q; tris[k++] = q + across + 1; tris[k++] = q + 1; tris[k++] = q + 1; tris[k++] = q + across + 1; tris[k++] = q + across + 2;
                }
            return new Mesh { name = "Sky", hideFlags = HideFlags.DontSave, vertices = v, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 8000f) };
        }

        // ---------------------------------------------------------------- things that happen

        public void React(Runner run, Moment m)
        {
            var meet = run.Meet;
            switch (m.Kind)
            {
                case Happening.Run:
                    foreach (var c in cars) c.Fresh();
                    foreach (var e in eyes) if (e != null) { e.Over = e.Kick = e.Lag = e.Fast = e.Burst = 0f; }
                    fx.Clear();
                    into = 0f; first = m.What == 0; cheer = 0.25f;
                    break;
                case Happening.Green: cheer = Mathf.Max(cheer, 0.8f); break;
                case Happening.Foul: Jolt(m.Who, 0.3f, 0f); Spikes(m.Who, 0.8f, Red); break;
                case Happening.Tap: cars[m.Who].Tapped(meet.Cars[m.Who], (Grade)m.What, fx); break;
                case Happening.Launch: case Happening.Shift:
                {
                    var g = (Grade)m.What;
                    cars[m.Who].Shifted(meet.Cars[m.Who], g, fx);
                    Jolt(m.Who, g == Grade.Early ? 0.35f : g == Grade.Perfect ? 0.16f : 0.07f, g == Grade.Perfect ? 0.8f : g == Grade.Good ? 0.4f : 0f);
                    if (g == Grade.Perfect) Spikes(m.Who, m.Kind == Happening.Launch ? 0.85f : 0.6f, Yellow);
                    break;
                }
                case Happening.Finish:
                    if (m.What == 0 || cheer > 0.95f) break; // the first one over the line gets the glitter
                    cheer = 1f;
                    for (int side = -1; side <= 1; side += 2) fx.Confetti(new Vector3(side * 8.6f, 1f, Rules.Length + 6f));
                    break;
                case Happening.Won: case Happening.Match:
                    if (m.Who > 1) break;
                    cheer = 1f;
                    Spikes(m.Who, 1f, StripLook.Paint(m.Who));
                    fx.Fireworks(new Vector3(0f, 40f, run.At(m.Who) + 230f), Make.PlayerColors[m.Who], m.Kind == Happening.Match ? 9 : 4);
                    break;
            }
        }

        void Spikes(int who, float much, Color c) { if (eyes[who] == null) return; eyes[who].Burst = much; eyes[who].Page.Color = c; }

        void Jolt(int who, float much, float kick) { if (eyes[who] == null) return; Fx.Shake(eyes[who].Cam, much); eyes[who].Kick = Mathf.Max(eyes[who].Kick, kick); }

        // ---------------------------------------------------------------- every frame

        /// <summary>soon: the countdown is running, or the match is.</summary>
        public void Update(Runner run, bool soon, bool running, float dt)
        {
            time += dt;
            if (soon && !live) { live = true; into = 0f; }
            if (live) into += dt;
            var meet = run.Meet;
            open += dt;
            if (meet.Seed != 0)
            {
                if (meet.Place != place) Go(meet.Place);
                Fetch(meet);
            }
            else open = 0f;
            fx.Begin();
            Vector2 a = default, b = default;
            for (int p = 0; p < 2; p++)
            {
                ref var car = ref meet.Cars[p];
                float at = run.At(p);
                cars[p].Update(car, at, running, fx, dt);
                lamps[p] = cars[p].Lamps; glows[p] = cars[p].Glow;
                var here = new Vector2(at, Mathf.Clamp01(car.V / 30f));
                if (p == 0) a = here; else b = here;
            }
            Shader.SetGlobalVectorArray(carsId, lamps);
            Shader.SetGlobalVectorArray(glowId, glows);
            float beat = running ? run.Now / meet.Chart.Beat : time * 2f;
            pulse = Mathf.Exp(-4f * Mathf.Repeat(beat, 1f));
            Shader.SetGlobalVector(beatId, new Vector4(Mathf.Repeat(beat + 64f, 1024f), pulse, StripPage.Dots, time));
            Lights(run, running, dt);

            int seen = 0;
            foreach (var e in eyes) if (e != null) { Follow(e, run, running, dt); viewers[seen++] = e.Cam.transform.position.z; fx.Weather(e.Cam.transform.position, time); }
            cheer = Mathf.MoveTowards(cheer, 0.2f, dt * 0.13f);
            folk?.Draw(viewers, seen, a, b, cheer);
            fx.End(dt);

            float left = meet.Champion < 0 && meet.Shown >= 0f ? Rules.SlipTime - meet.Shown : 9f;
            Dark = Mathf.Max(Mathf.Clamp01(1f - left / 0.45f), first || !running ? 0f : Mathf.Clamp01(1f - into / 0.5f), Mathf.Clamp01(1f - open / 0.5f));
            foreach (var e in eyes) if (e != null) e.Page.Turn = Dark;
        }

        void Lights(Runner run, bool running, float dt)
        {
            var throws = Vector4.zero;
            int lit = running ? run.Lights : 0;
            for (int p = 0; p < 2; p++)
            {
                ref var c = ref run.Meet.Cars[p];
                float at = run.At(p);
                bool foul = c.Fouls > 0;
                for (int i = 0; i < 7; i++)
                {
                    var bulb = bulbs[p, i];
                    if (bulb == null) continue;
                    bool on = i == 0 ? at > -0.6f && at < 0.4f : i == 1 ? at > -0.05f && at < 0.2f : i < 5 ? lit == i - 1 && !foul : i == 5 ? lit > Rules.Ambers && !foul && run.Now < 6f : foul && run.Now < 6f;
                    // A filament takes a moment to go out.
                    bulb.On = on ? 1f : Mathf.MoveTowards(bulb.On, 0f, dt * 9f);
                    bulb.Block.SetFloat(onId, bulb.On);
                    bulb.Look.SetPropertyBlock(bulb.Block);
                    if (bulb.On <= 0f) continue;
                    var color = i < 5 ? Amber : i == 5 ? Green : Red;
                    if (i > 1) fx.Glow(bulb.At, 0.85f, color, bulb.On);
                    if (i > 1) throws += StripLook.Light(color, 0.35f * bulb.On);
                }
            }
            Shader.SetGlobalVector(treeId, throws);
        }

        // ---------------------------------------------------------------- cameras

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Low behind the car, a little to the inside so that the other one can be seen beside it.</summary>
        void Follow(Eye eye, Runner run, bool running, float dt)
        {
            ref var car = ref run.Meet.Cars[eye.Who];
            float ease(float speed) => 1f - Mathf.Exp(-speed * dt);
            float side = eye.Who == 0 ? -1f : 1f, middle = run.At(eye.Who) - StripLook.Nose;
            eye.Fast = Mathf.Lerp(eye.Fast, Mathf.Clamp01(car.V / 72f), ease(3f));
            eye.Lag = Mathf.Lerp(eye.Lag, car.Moving ? Mathf.Clamp(cars[eye.Who].Push * 0.085f, -0.5f, 1.2f) : 0f, ease(4.5f));
            eye.Kick = Mathf.MoveTowards(eye.Kick, 0f, dt * 2.2f);

            float shape = eye.Cam.pixelHeight > 0 ? (float)eye.Cam.pixelWidth / eye.Cam.pixelHeight : 1.78f, half = Mathf.Clamp01((1.5f - shape) / 0.6f);
            float x = side * (StripLook.Lane - 1.05f), far = Mathf.Lerp(6.4f, 5.5f, eye.Fast) + eye.Lag + half * 1.2f, high = Mathf.Lerp(1.95f, 1.45f, eye.Fast) + half * 0.15f;
            float hum = car.Moving && !car.Done ? eye.Fast * eye.Fast * 0.022f : 0f;
            Vector3 from = new Vector3(x + hum * Mathf.Sin(time * 47f), high + hum * Mathf.Sin(time * 61f + 1f), middle - far), to = new Vector3(side * (StripLook.Lane - 1.25f), 1.02f, middle + 12f);
            var look = Quaternion.LookRotation(to - from);
            float wide = Mathf.Lerp(50f, 70f, eye.Fast) + eye.Kick * 3f - (car.Moving && !car.Done ? pulse * car.Groove * 0.9f : 0f); // it breathes with the music

            // The way in: from low in front of the car, round its outside to its back. Quicker before the second run.
            float way = live ? Mathf.Clamp01(into / (first ? 3.0f : 2.0f)) : 0f;
            if (way < 1f)
            {
                float k = Ease(way), turn = Mathf.Lerp(-side * (first ? 147f : 62f), 0f, k) + 4f * Mathf.Sin(time * 0.4f) * (1f - k);
                var centre = new Vector3(Mathf.Lerp(side * StripLook.Lane, x, k), 0f, middle);
                var ring = centre + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, Mathf.Lerp(0.75f, high, k), -Mathf.Lerp(first ? 5.4f : 6.2f, far, k));
                ring.x = Mathf.Clamp(ring.x, -8.4f, 8.4f); // this side of the fence
                from = ring; look = Quaternion.LookRotation(Vector3.Lerp(centre + Vector3.up * 0.65f, to, k * k) - from);
                wide = Mathf.Lerp(44f, wide, k);
            }
            // And over the line it lets the car go on ahead, then swings round to see it under its parachute.
            if (car.Made)
            {
                eye.Over += dt;
                float k = Ease((eye.Over - 0.15f) / 3.2f);
                var centre = new Vector3(side * StripLook.Lane, 0f, middle);
                var ring = centre + Quaternion.Euler(0f, side * -152f * k, 0f) * new Vector3(0f, Mathf.Lerp(high, 0.95f, k), -Mathf.Lerp(far, 7.4f, k));
                ring.x = Mathf.Lerp(from.x, ring.x, Mathf.Clamp01(k * 4f));
                ring.x = Mathf.Clamp(ring.x, -8.4f, 8.4f);
                from = ring; look = Quaternion.LookRotation(Vector3.Lerp(to, centre + Vector3.up * 0.8f, Mathf.Clamp01(k * 3f)) - from);
                // Beside the time slip, not behind it.
                look = look * Quaternion.Euler(0f, k * (half <= 0f ? -17f : eye.Who == 0 ? 11f : -11f), 0f);
                wide = Mathf.Lerp(wide, 48f, k);
            }
            // Fx.Shake moves the camera from wherever it is put.
            eye.Cam.transform.localPosition = from;
            eye.Cam.transform.localRotation = look;
            // A tall, narrow window still sees both lanes.
            eye.Cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * Mathf.Clamp(1.2f / Mathf.Max(0.3f, shape), 1f, 1.35f)) * Mathf.Rad2Deg;
            eye.Burst = Mathf.MoveTowards(eye.Burst, 0f, dt * (0.6f + eye.Burst * 3.2f));
            eye.Page.Burst = eye.Burst;
            eye.Page.Rush = car.Done || !car.Moving ? 0f : Mathf.Clamp01(Mathf.Clamp01(eye.Fast - 0.3f) * 1.1f + eye.Kick * 0.35f);
        }
    }
}
