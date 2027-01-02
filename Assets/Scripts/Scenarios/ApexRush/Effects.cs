using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>The same order as in ApexFx.shader.</summary>
    public enum Particle { Spark, Smoke, Ember, Fire, Confetti, Ring, Dust, Flash }

    /// <summary>
    /// A pool of particles. Each is written into a mesh once, when it is born; ApexFx.shader moves it from there.
    /// Only the part of the pool that got new ones is sent to the graphics card.
    /// </summary>
    sealed class Cloud
    {
        const int PerPart = 256;

        sealed class Part
        {
            public readonly Vector3[] from = new Vector3[PerPart * 4];
            public readonly Color32[] color = new Color32[PerPart * 4];
            public readonly Vector4[] corner = new Vector4[PerPart * 4], move = new Vector4[PerPart * 4], more = new Vector4[PerPart * 4];
            public Mesh mesh;
            public Renderer renderer;
            public bool changed;
            public float until;
        }

        readonly Part[] parts;
        int next;

        public Cloud(string name, Transform parent, Material material, int size, int layer)
        {
            parts = new Part[Mathf.CeilToInt((float)size / PerPart)];
            var triangles = new int[PerPart * 6];
            for (int i = 0; i < PerPart; i++)
            {
                int t = i * 6, v = i * 4;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 3;
                triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 1;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i] = new Part { mesh = new Mesh { name = name } };
                part.mesh.MarkDynamic();
                Send(part);
                part.mesh.SetTriangles(triangles, 0);
                part.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f); // they move in the shader, so never cull them
                part.renderer = Look.Spawn(name, part.mesh, parent, material, false);
                part.renderer.gameObject.layer = layer;
                part.renderer.enabled = false;
            }
        }

        static void Send(Part part)
        {
            part.mesh.SetVertices(part.from);
            part.mesh.SetColors(part.color);
            part.mesh.SetUVs(0, part.corner);
            part.mesh.SetUVs(1, part.move);
            part.mesh.SetUVs(2, part.more);
        }

        public void Emit(Particle kind, float now, Vector3 at, Vector3 velocity, float size, float life, Color color, float gravity = 0, float drag = 0)
        {
            Part part = parts[next / PerPart];
            int v = next % PerPart * 4;
            next = (next + 1) % (parts.Length * PerPart);
            var move = new Vector4(velocity.x, velocity.y, velocity.z, now);
            var more = new Vector4((float)kind, gravity, drag, Random.value);
            for (int i = 0; i < 4; i++)
            {
                part.from[v + i] = at;
                part.color[v + i] = color;
                part.corner[v + i] = new Vector4(i % 2 * 2 - 1, i / 2 * 2 - 1, size, life);
                part.move[v + i] = move;
                part.more[v + i] = more;
            }
            part.changed = true;
            part.until = Mathf.Max(part.until, now + life);
        }

        public void Flush(float now)
        {
            foreach (var part in parts)
            {
                if (part.changed) Send(part);
                part.changed = false;
                bool alive = part.until > now;
                if (part.renderer.enabled != alive) part.renderer.enabled = alive;
            }
        }

        public void Clear()
        {
            foreach (var part in parts)
            {
                System.Array.Clear(part.corner, 0, part.corner.Length); // no size, no life
                part.changed = true;
                part.until = 0;
            }
        }
    }

    /// <summary>Everything that flies about: sparks, tyre smoke, explosions, confetti, air rushing past, and the light bursts give off.</summary>
    public sealed class Effects
    {
        struct Burst
        {
            public Vector3 at;
            public Color light;
            public float reach, born, life;
        }

        /// <summary>A bubble of light that spreads and fades.</summary>
        sealed class Wave
        {
            public Renderer renderer;
            public Material material;
            public float born = -9, life = 1, size;
            public Color light;
            public Vector3 at, velocity;
        }

        const int Lights = 4;
        readonly Track track;
        readonly Cloud cloud;
        readonly Cloud[] air = new Cloud[Race.Players];
        readonly float[] airDebt = new float[Race.Players], smokeDebt = new float[Race.CarCount], sparkDebt = new float[Race.CarCount], flameDebt = new float[Race.CarCount], chargeDebt = new float[Race.CarCount];
        readonly List<Burst> bursts = new List<Burst>();
        readonly Wave[] waves = new Wave[3];
        readonly Vector4[] flashAt = new Vector4[Lights], flashLight = new Vector4[Lights];
        float now, confettiUntil, confettiDebt;

        public Effects(Look look, Meshes meshes, Track track, Transform parent)
        {
            this.track = track;
            var material = new Material(Resources.Load<Shader>("ApexFx"));
            cloud = new Cloud("Particles", parent, material, 3072, 0);
            for (int i = 0; i < air.Length; i++) air[i] = new Cloud("Air", parent, material, 256, Make.PrivateLayer(i));
            for (int i = 0; i < waves.Length; i++)
            {
                var m = look.Glow(Shine.Dome, Color.white);
                waves[i] = new Wave { material = m, renderer = Look.Spawn("Shockwave", meshes.Ball, parent, m, false) };
                waves[i].renderer.enabled = false;
            }
        }

        public void Clear()
        {
            cloud.Clear();
            foreach (var a in air) a.Clear();
            bursts.Clear();
            foreach (var w in waves) w.born = -9;
            confettiUntil = 0;
        }

        static float R(float a, float b) => Random.Range(a, b);
        static Vector3 Anywhere => Random.onUnitSphere;

        /// <summary>Call first, with the time everything this frame happens at.</summary>
        public void Begin(float time) => now = time;

        /// <summary>Call last: hands the frame's particles and lights to the shaders.</summary>
        public void Finish(float dt)
        {
            if (now < confettiUntil) Confetti(dt);
            cloud.Flush(now);
            foreach (var a in air) a.Flush(now);

            for (int i = bursts.Count - 1; i >= 0; i--) if (now > bursts[i].born + bursts[i].life) bursts.RemoveAt(i);
            for (int i = 0; i < Lights; i++)
            {
                flashAt[i] = flashLight[i] = Vector4.zero;
                if (i >= bursts.Count) continue;
                Burst b = bursts[bursts.Count - 1 - i];
                float left = 1 - (now - b.born) / b.life;
                flashAt[i] = new Vector4(b.at.x, b.at.y, b.at.z, b.reach);
                flashLight[i] = new Vector4(b.light.r, b.light.g, b.light.b, 0) * (left * left);
            }
            Shader.SetGlobalVectorArray("_ApexFlash", flashAt);
            Shader.SetGlobalVectorArray("_ApexFlashColor", flashLight);

            foreach (var w in waves)
            {
                float k = (now - w.born) / w.life;
                bool on = k >= 0 && k < 1;
                if (w.renderer.enabled != on) w.renderer.enabled = on;
                if (!on) continue;
                w.renderer.transform.localScale = Vector3.one * (w.size * (1 - (1 - k) * (1 - k) * (1 - k)) + 0.1f);
                w.renderer.transform.position = w.at + w.velocity * (now - w.born);
                Look.Tint(w.material, w.light, (1 - k) * (1 - k));
            }
        }

        public void Light(Vector3 at, Color light, float reach, float life) => bursts.Add(new Burst { at = at, light = light, reach = reach, born = now, life = life });

        void Spread(Vector3 at, Vector3 velocity, Color light, float size, float life)
        {
            Wave oldest = waves[0];
            foreach (var w in waves) if (w.born < oldest.born) oldest = w;
            oldest.born = now;
            oldest.life = life;
            oldest.size = size;
            oldest.light = light;
            oldest.at = at;
            oldest.velocity = velocity;
        }

        /// <summary>A burst where the car touches the wall on the given side (-1 or 1).</summary>
        public void Sparks(CarView view, float side, int count)
        {
            for (int i = 0; i < count; i++)
                cloud.Emit(Particle.Spark, now, view.Root.TransformPoint(new Vector3(side * 1.05f, R(0.2f, 0.75f), R(-1.8f, 2f))),
                    view.Velocity * R(0.55f, 0.95f) + view.Root.TransformDirection(new Vector3(-side * R(0.5f, 6f), R(0.5f, 7.5f), 0)),
                    R(0.010f, 0.022f), R(0.2f, 0.65f), Color.white, 11f, 0.6f);
            if (count > 6 || Random.value < 0.25f) Light(view.Root.TransformPoint(new Vector3(side * 1.3f, 0.6f, 0)), new Color(3.2f, 1.6f, 0.5f), 7f, 0.12f);
        }

        /// <summary>Touching down hard: dust from under the car, and sparks off its floor.</summary>
        public void Landing(CarView view, float strength)
        {
            for (int i = 0; i < 8 + strength * 14; i++)
            {
                float a = R(0, Mathf.PI * 2);
                cloud.Emit(Particle.Smoke, now, view.Root.TransformPoint(new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a) * 2)), view.Velocity * 0.6f + view.Root.TransformDirection(new Vector3(Mathf.Cos(a) * 5, 0.6f, Mathf.Sin(a) * 4)),
                    R(0.5f, 1.0f), R(0.4f, 0.8f), new Color(0.8f, 0.75f, 0.75f, 0.35f), 0, 2.5f);
            }
            for (int i = 0; i < strength * 40; i++)
                cloud.Emit(Particle.Spark, now, view.Root.TransformPoint(new Vector3(R(-0.8f, 0.8f), 0.08f, R(-2f, 1.8f))), view.Velocity * R(0.6f, 0.95f) + new Vector3(R(-4, 4), R(0.5f, 4), R(-4, 4)),
                    R(0.010f, 0.020f), R(0.2f, 0.5f), Color.white, 11f, 0.6f);
        }

        /// <summary>What a car does all the time: tyre smoke, each axle by how far it has let go, scraping, and embers from the exhausts.</summary>
        public void Update(CarView view, in CarState car, int index, float dt)
        {
            if (car.scraping && car.Speed > 15f)
            {
                sparkDebt[index] += dt * 110f;
                int n = (int)sparkDebt[index];
                sparkDebt[index] -= n;
                Sparks(view, Mathf.Sign(car.pose.x), n);
            }
            if (view.Flames > 0.3f)
            {
                flameDebt[index] += dt * (car.turbo ? 70f : 28f);
                for (; flameDebt[index] >= 1; flameDebt[index]--)
                    cloud.Emit(Particle.Ember, now, view.Root.TransformPoint(new Vector3(Random.value < 0.5f ? -0.3f : 0.3f, 0.45f, -2.6f)), view.Velocity * R(0.55f, 0.85f) + Anywhere * 1.8f + Vector3.up,
                        R(0.05f, 0.11f), R(0.2f, 0.5f), car.turbo ? new Color(1f, 0.45f, 0.12f) : new Color(0.35f, 0.6f, 1f), 1f, 1f);
            }
            if (car.stall > 0 && Random.value < dt * 34f)
                cloud.Emit(Particle.Spark, now, view.Middle + view.Root.TransformDirection(new Vector3(R(-0.9f, 0.9f), R(-0.1f, 0.4f), R(-2, 2))), view.Velocity * 0.95f + Anywhere * 6f, 0.014f, R(0.1f, 0.3f), new Color(0.3f, 0.6f, 1.6f), 4f, 1f);

            if (car.airborne || car.phase > 0) return;
            if (car.drifting && car.charge > 0.08f)
            {
                // Sparks off the rear wheels, more and in another colour the bigger the slingshot.
                int level = Car.LevelOf(car.charge);
                Color light = (level == 0 ? new Color(0.75f, 0.85f, 0.98f) : Look.Charge[level]) * 0.62f; // or they burn out to white
                light.a = 1;
                chargeDebt[index] += dt * (26f + 38f * level);
                for (; chargeDebt[index] >= 1; chargeDebt[index]--)
                {
                    float side = Random.value < 0.5f ? -1 : 1;
                    cloud.Emit(Random.value < 0.25f && level > 0 ? Particle.Ember : Particle.Spark, now, view.Root.TransformPoint(new Vector3(side * R(0.8f, 1.05f), 0.08f, -1.6f)),
                        view.Velocity * R(0.62f, 0.86f) + view.Road.right * R(-3f, 3f) + Vector3.up * R(1.5f, 4f + 1.6f * level), R(0.016f, 0.024f) + 0.005f * level, R(0.18f, 0.40f + 0.06f * level), light, 13f, 0.8f);
                }
            }
            float heat = Mathf.Clamp01(car.Speed / 30f), rear = Mathf.Max(car.rearSlide, car.drifting ? 0.4f : 0f);
            float front = car.frontSlide > 0.25f ? car.frontSlide : 0f;
            if (rear < 0.25f) rear = 0;
            if (rear + front <= 0) return;
            smokeDebt[index] += dt * heat * (75f * rear + 34f * front);
            float full = car.drifting ? 1.3f : 1f;
            for (; smokeDebt[index] >= 1; smokeDebt[index]--)
                cloud.Emit(Particle.Smoke, now, view.Root.TransformPoint(new Vector3((Random.value < 0.5f ? -0.9f : 0.9f) + R(-0.1f, 0.1f), 0.15f, Random.value * (rear + front) < rear ? -1.5f : 1.5f)),
                    view.Velocity * (car.drifting ? R(0.45f, 0.75f) : R(0.3f, 0.5f)) + new Vector3(R(-1, 1), R(0.4f, 1.8f), R(-1, 1)), R(0.8f, 1.4f) * full, R(0.5f, 1.3f) * full, new Color(0.95f, 0.92f, 0.95f, 0.42f), -0.4f, 1.6f);
        }

        /// <summary>A drift has saved up enough for the next size of slingshot.</summary>
        public void Charged(CarView view, int level)
        {
            Color light = Look.Charge[level];
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 at = view.Root.TransformPoint(new Vector3(side * 0.95f, 0.25f, -1.6f));
                cloud.Emit(Particle.Flash, now, at, view.Velocity, 0.9f + 0.35f * level, 0.22f, light);
                for (int i = 0; i < 8 + 6 * level; i++)
                    cloud.Emit(Particle.Spark, now, at, view.Velocity * R(0.8f, 1f) + Anywhere * R(3f, 6f + 2f * level) + Vector3.up * 2f, 0.022f, R(0.2f, 0.5f), light, 12f, 0.8f);
            }
            Light(view.Root.TransformPoint(new Vector3(0, 0.6f, -1.8f)), light * (1.6f + level), 7f + 2f * level, 0.3f);
        }

        /// <summary>A slingshot let go: a ring on the road and a burst out of the back.</summary>
        public void Sling(CarView view, int level)
        {
            Color light = Look.Charge[level];
            Vector3 at = view.Root.TransformPoint(new Vector3(0, 0.1f, -2.2f));
            cloud.Emit(Particle.Ring, now, at, Vector3.zero, 2.5f + 1.8f * level, 0.4f + 0.08f * level, light);
            cloud.Emit(Particle.Flash, now, at + Vector3.up * 0.4f, view.Velocity * 0.95f, 1.2f + 0.5f * level, 0.22f, light);
            for (int i = 0; i < 14 * level; i++)
                cloud.Emit(Particle.Spark, now, at + Vector3.up * 0.3f, view.Velocity * R(0.35f, 0.8f) + Anywhere * R(3f, 9f) + Vector3.up * 2f, 0.024f, R(0.25f, 0.6f), light, 9f, 0.9f);
            Light(at + Vector3.up, light * (2f + level), 9f + 3f * level, 0.35f);
        }

        /// <summary>A pop of flame from the exhausts as the engine changes gear.</summary>
        public void Backfire(CarView view)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 at = view.Root.TransformPoint(new Vector3(side * 0.3f, 0.44f, -2.55f));
                cloud.Emit(Particle.Flash, now, at, view.Velocity, R(0.45f, 0.7f), 0.09f, new Color(1f, 0.55f, 0.25f));
                cloud.Emit(Particle.Fire, now, at, view.Velocity * 0.96f - view.Root.forward * 3f, 0.22f, 0.14f, Color.white);
            }
        }

        public void Trail(Vector3 at, Vector3 velocity)
        {
            cloud.Emit(Particle.Smoke, now, at, velocity * 0.1f + Anywhere * 0.5f, R(0.28f, 0.42f), R(0.5f, 0.9f), new Color(0.8f, 0.78f, 0.8f, 0.5f), -0.5f, 1f);
            cloud.Emit(Particle.Ember, now, at, velocity * 0.4f + Anywhere * 2f, R(0.08f, 0.16f), R(0.15f, 0.35f), new Color(1f, 0.5f, 0.15f), 0, 1f);
        }

        /// <summary>A portal standing open: sparks whirling round its rim, and its light on the road.</summary>
        /// <param name="pull">1 when things are drawn into it, -1 when they come out.</param>
        public void Portal(Vector3 at, Quaternion facing, float size, Color light, Vector3 velocity, float pull, ref float debt, float dt)
        {
            Vector3 right = facing * Vector3.right, up = facing * Vector3.up, forward = facing * Vector3.forward;
            Color spark = light * 0.5f;
            spark.a = 1;
            for (debt += dt * 130f; debt >= 1; debt--)
            {
                float a = R(0, Mathf.PI * 2), s = Mathf.Sin(a), c = Mathf.Cos(a);
                Vector3 way = right * c + up * s, round = up * c - right * s;
                cloud.Emit(Random.value < 0.35f ? Particle.Ember : Particle.Spark, now, at + way * (size * R(0.92f, 1.12f)), velocity + round * R(5f, 12f) - way * (pull * R(1f, 6f)) + forward * R(-2f, 5f), R(0.018f, 0.03f), R(0.2f, 0.5f), spark, 1f, 1.2f);
            }
            Light(at, light * (1.1f * size / 3.4f), 17f, dt * 1.5f);
        }

        /// <summary>One of the happenings the simulation reports.</summary>
        /// <param name="velocity">How fast the car next to it is going.</param>
        public void Show(in Moment e, Vector3 at, Vector3 forward, Vector3 velocity)
        {
            switch (e.what)
            {
                case Happening.Box:
                    for (int i = 0; i < 34; i++)
                    {
                        Color c = Color.HSVToRGB(Random.value, 0.75f, 1f);
                        cloud.Emit(Particle.Ember, now, at, Anywhere * R(3f, 13f) + forward * R(10f, 45f), R(0.12f, 0.26f), R(0.3f, 0.8f), c, 4f, 2f);
                    }
                    cloud.Emit(Particle.Flash, now, at, forward * 25f, 2.4f, 0.22f, new Color(0.6f, 0.8f, 1f));
                    Light(at, new Color(1.2f, 1.6f, 2.2f), 14f, 0.3f);
                    break;
                case Happening.Launch:
                    for (int i = 0; i < 14; i++) cloud.Emit(Particle.Smoke, now, at + forward * 2f, -forward * R(2f, 12f) + Anywhere * 3f, R(0.5f, 0.9f), R(0.5f, 1.1f), new Color(0.8f, 0.8f, 0.82f, 0.6f), -0.3f, 2f);
                    cloud.Emit(Particle.Flash, now, at + forward * 2.5f, forward * 60f, 2.2f, 0.16f, new Color(1f, 0.6f, 0.25f));
                    Light(at + forward * 3f, new Color(4f, 2f, 0.7f), 16f, 0.25f);
                    break;
                case Happening.Drop:
                    for (int i = 0; i < 8; i++) cloud.Emit(Particle.Spark, now, at - forward * 3.5f, Anywhere * 5f + Vector3.up * 2f, 0.016f, R(0.2f, 0.4f), new Color(1f, 0.4f, 0.3f), 9f);
                    break;
                case Happening.Pulse:
                    Spread(at, velocity, new Color(0.35f, 0.8f, 2.6f), 45f, 0.75f);
                    cloud.Emit(Particle.Flash, now, at, velocity, 5f, 0.25f, new Color(0.25f, 0.45f, 1f));
                    for (int i = 0; i < 60; i++)
                    {
                        Vector3 way = Anywhere;
                        way.y = Mathf.Abs(way.y) * 0.5f;
                        cloud.Emit(Particle.Spark, now, at, velocity + way * R(20f, 60f), 0.022f, R(0.25f, 0.6f), new Color(0.35f, 0.7f, 1.8f), 5f, 1.5f);
                    }
                    Light(at, new Color(0.7f, 1.3f, 3.4f), 46f, 0.6f);
                    break;
                case Happening.Bang:
                    Explode(at, forward);
                    break;
                case Happening.Block:
                    Spread(at, velocity, new Color(0.2f, 1.1f, 1.6f), 6f, 0.45f);
                    for (int i = 0; i < 46; i++) cloud.Emit(Particle.Spark, now, at, velocity * 0.9f + Anywhere * R(8f, 24f), 0.018f, R(0.3f, 0.7f), new Color(0.3f, 0.9f, 1.4f), 6f, 1f);
                    cloud.Emit(Particle.Flash, now, at, velocity, 4.5f, 0.28f, new Color(0.3f, 0.9f, 1f));
                    Light(at, new Color(1f, 4f, 5f), 20f, 0.35f);
                    break;
                case Happening.Portal:
                    for (int i = 0; i < 26; i++) cloud.Emit(Particle.Spark, now, at + Vector3.up * 1.6f, forward * 60f + Anywhere * R(8f, 20f), 0.022f, R(0.2f, 0.45f), new Color(0.5f, 1.1f, 0.9f), 2f, 2f);
                    cloud.Emit(Particle.Flash, now, at + Vector3.up * 1.6f, forward * 40f, 3.4f, 0.18f, new Color(0.45f, 1f, 0.8f));
                    break;
                case Happening.WarpIn:
                case Happening.WarpOut:
                    // Swallowed in one go, or spat out down the road.
                    bool gone = e.what == Happening.WarpIn;
                    Color warp = gone ? new Color(0.25f, 1f, 0.6f) : new Color(0.8f, 0.42f, 1.3f);
                    Vector3 blown = gone ? forward * 6f : velocity;
                    Spread(at, forward * 8f, warp * 1.6f, 7f, 0.4f); // left behind, not taken along
                    cloud.Emit(Particle.Flash, now, at + Vector3.up, blown, gone ? 5f : 6.5f, 0.2f, warp);
                    for (int i = 0; i < 60; i++)
                    {
                        Vector3 way = Anywhere;
                        cloud.Emit(i % 3 == 0 ? Particle.Ember : Particle.Spark, now, at + way * R(0.4f, 1.6f) + Vector3.up * 0.8f, blown * R(0.5f, 1.05f) + way * R(5f, 16f), i % 3 == 0 ? R(0.08f, 0.16f) : 0.024f, R(0.25f, 0.7f), warp, 4f, 1.4f);
                    }
                    Light(at + Vector3.up, warp * 4f, 26f, 0.4f);
                    break;
                case Happening.PhaseOut:
                case Happening.PhaseIn:
                    // Scraps of a broken picture, thrown out as it goes and left behind as it comes back.
                    bool leaving = e.what == Happening.PhaseOut;
                    for (int i = 0; i < 60; i++)
                    {
                        Color c = i % 2 == 0 ? Look.Cyan : Look.Pink;
                        Vector3 way = Anywhere, from = at + forward * R(-2.2f, 2.2f) + new Vector3(way.x, way.y * 0.4f, way.z);
                        if (i < 36) cloud.Emit(Particle.Ember, now, from, velocity * (leaving ? 0.8f : 0.97f) + way * R(2f, 9f), R(0.08f, 0.2f), R(0.2f, 0.55f), c, 0, 2f);
                        else cloud.Emit(Particle.Spark, now, from, velocity * 0.95f + way * R(6f, 18f), 0.02f, R(0.15f, 0.4f), new Color(c.r * 0.9f, c.g, 1.8f), 0, 2f);
                    }
                    cloud.Emit(Particle.Flash, now, at, velocity, 3.6f, 0.2f, leaving ? Look.Pink : Look.Cyan);
                    Light(at, leaving ? new Color(3f, 0.6f, 2f) : new Color(0.6f, 2.4f, 3f), 14f, 0.25f);
                    break;
            }
        }

        void Explode(Vector3 at, Vector3 forward)
        {
            Vector3 drift = forward * 14f;
            cloud.Emit(Particle.Flash, now, at + Vector3.up * 0.6f, drift, 7.5f, 0.16f, new Color(0.9f, 0.6f, 0.32f));
            cloud.Emit(Particle.Ring, now, at + Vector3.up * 0.25f, Vector3.zero, 13f, 0.45f, new Color(1f, 0.55f, 0.25f));
            for (int i = 0; i < 18; i++)
            {
                Vector3 way = Anywhere;
                way.y = Mathf.Abs(way.y);
                cloud.Emit(Particle.Smoke, now, at + way * 0.8f, way * R(3f, 9f) + drift * 0.6f + Vector3.up * 2f, R(1.3f, 2.4f), R(0.9f, 2.1f), new Color(0.24f, 0.21f, 0.23f, 0.85f), -1.4f, 1.7f);
            }
            for (int i = 0; i < 20; i++)
            {
                Vector3 way = Anywhere;
                way.y = Mathf.Abs(way.y) * 1.2f;
                cloud.Emit(Particle.Fire, now, at + way * 0.5f, way * R(4f, 13f) + drift, R(0.9f, 1.9f), R(0.35f, 0.75f), Color.white, -3f, 2.4f);
            }
            for (int i = 0; i < 70; i++)
            {
                Vector3 way = Anywhere;
                way.y = Mathf.Abs(way.y) * 1.3f;
                cloud.Emit(Particle.Spark, now, at, way * R(9f, 32f) + drift, R(0.014f, 0.03f), R(0.35f, 1.1f), Color.white, 14f, 0.8f);
            }
            for (int i = 0; i < 26; i++) cloud.Emit(Particle.Ember, now, at, Anywhere * R(2f, 11f) + drift + Vector3.up * 5f, R(0.06f, 0.13f), R(0.6f, 1.6f), new Color(1f, 0.42f, 0.10f), 3f, 1.4f);
            Light(at + Vector3.up * 1.2f, new Color(9f, 4.2f, 1.3f), 32f, 0.6f);
        }

        /// <summary>Paper raining on the finish line for a while.</summary>
        public void Celebrate()
        {
            confettiUntil = now + 7f;
            Frame f = track.At(0);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 130; i++)
                    Paper(f.Point(side * (Track.HalfWidth + 1f), 1.5f), f.right * (-side * R(3f, 12f)) + f.up * R(9f, 21f) + f.forward * R(-3f, 14f));
        }

        void Confetti(float dt)
        {
            for (confettiDebt += dt * 90f; confettiDebt >= 1; confettiDebt--)
            {
                float s = R(-25f, 75f);
                Frame f = track.At(s);
                Paper(f.Point(R(-1f, 1f) * Track.HalfWidth, R(11f, 15f)), new Vector3(R(-1, 1), -1f, R(-1, 1)));
            }
        }

        void Paper(Vector3 at, Vector3 velocity) =>
            cloud.Emit(Particle.Confetti, now, at, velocity, R(0.09f, 0.16f), R(3.5f, 6f), Color.HSVToRGB(Random.value, 0.8f, 1f), 1.1f, 1.1f);

        /// <summary>Air rushing past one player's camera, along the road ahead.</summary>
        public void Rush(int player, in CarState car, float dt)
        {
            float rush = Mathf.Clamp01((car.along - 62f) / 55f);
            if (rush <= 0 || car.Inside) return;
            ref float debt = ref airDebt[player];
            for (debt += dt * rush * 110f; debt >= 1; debt--)
            {
                float a = R(0, Mathf.PI * 2), r = R(3.2f, 9f);
                Frame f = track.At(car.pose.lane, car.pose.progress + R(30f, 75f));
                Vector3 at = f.Point(car.pose.x + Mathf.Cos(a) * r, 2.4f + Mathf.Sin(a) * r * 0.65f);
                if (Mathf.Sin(a) * r * 0.65f < -2.2f) continue; // under the road
                air[player].Emit(Particle.Dust, now, at, -f.forward * R(1.5f, 5f), R(0.008f, 0.02f), 0.8f, new Color(1, 1, 1, 0.5f * rush));
            }
        }
    }
}
