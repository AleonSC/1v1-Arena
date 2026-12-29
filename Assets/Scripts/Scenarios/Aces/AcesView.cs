using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// Everything you see of a battle, on every machine: the world, the planes, bullets, rockets and balloons, and all the smoke
    /// and fire. It only looks at the battle and never changes it.
    /// </summary>
    public sealed class AcesView : Foresight.IPicture<Battle>
    {
        struct Bit
        {
            public Vector3 Pos, Way;
            public float Age, Life, From, To, Bright, Covers, Drag, Fall, Seed;
            public int Kind; // of AcesGlow's; Tracer: a streak along the way it flies
            public Color Color;
        }

        struct Wave { public Vector3 Pos, Way; public float Age, Life, From, To, Bright, Covers; public int Kind; public Color Color; }

        /// <summary>A line drawn through the air by something that flies.</summary>
        sealed class Trail
        {
            const int Most = 90;
            readonly Vector3[] at = new Vector3[Most];
            readonly float[] full = new float[Most], age = new float[Most];
            int next, count;
            float far;
            public float Life = 1.2f, Wide = 0.2f, Grow = 0.6f, Ragged = 0.2f, Covers = 0.6f, Gap = 1.6f;
            public Color Color = Color.white;

            public void Clear() { count = 0; }

            /// <summary>Lets time go by, and adds where it is now. strong: 0 lets go of it.</summary>
            public void Add(Vector3 p, float strong, float dt)
            {
                for (int i = 0; i < count; i++) age[(next - 1 - i + Most * 2) % Most] += dt;
                while (count > 0 && age[(next - count + Most) % Most] > Life) count--;
                int last = (next - 1 + Most) % Most;
                if (count > 0 && (at[last] - p).sqrMagnitude > 60f * 60f) count = 0; // it is somewhere else all of a sudden
                if (count > 1 && (at[(next - 2 + Most) % Most] - p).sqrMagnitude < Gap * Gap) { at[last] = p; full[last] = strong; age[last] = 0f; return; }
                if (count == 0 && strong <= 0.01f) return;
                if (count > 0) far += (at[last] - p).magnitude;
                at[next] = p; full[next] = strong; age[next] = 0f;
                next = (next + 1) % Most;
                count = Mathf.Min(Most, count + 1);
            }

            public void Draw(AcesGlow glow)
            {
                float along = far;
                for (int i = 0; i < count - 1; i++)
                {
                    int a = (next - 1 - i + Most * 2) % Most, b = (a - 1 + Most) % Most, c = i + 2 < count ? (b - 1 + Most) % Most : b, z = i > 0 ? (a + 1) % Most : a;
                    float u = age[a] / Life, v = age[b] / Life, step = (at[a] - at[b]).magnitude, fromA = full[a] * (1f - u) * (1f - u), fromB = full[b] * (1f - v) * (1f - v);
                    if (fromA > 0.003f || fromB > 0.003f)
                    {
                        // Rounded off between the points: a barrel roll has only so many of them
                        const int cuts = 3;
                        Vector3 p = at[a], way = at[z] - at[b];
                        for (int k = 1; k <= cuts; k++)
                        {
                            float x = k / (float)cuts, w = (k - 1) / (float)cuts;
                            Vector3 q = Round(at[z], at[a], at[b], at[c], x), then = Vector3.Lerp(at[z] - at[b], at[a] - at[c], x);
                            glow.Strip(p, q, way, then, Wide + Grow * Mathf.Lerp(u, v, w), Wide + Grow * Mathf.Lerp(u, v, x), Mathf.Lerp(fromA, fromB, w), Mathf.Lerp(fromA, fromB, x), along - step * w, along - step * x, Color, Ragged, Covers);
                            p = q; way = then;
                        }
                    }
                    along -= step;
                }
            }

            /// <summary>A smooth line through b and c, on its way from a to d.</summary>
            static Vector3 Round(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
                0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        /// <summary>One flare, falling away on its smoke.</summary>
        sealed class Flare
        {
            public const float Life = 1.7f;
            public readonly Trail Smoke = new Trail { Life = 1.5f, Wide = 0.22f, Grow = 1.3f, Covers = 0.8f, Ragged = 1f, Gap = 2.5f, Color = new Color(0.96f, 0.94f, 0.9f) };
            public Vector3 Pos, Way;
            public float Age = 99f, Seed; // Life and older: burnt out
        }

        readonly Transform root, ship, sky, sea;
        readonly Hinge[] fans = new Hinge[2];
        readonly Transform[] balloons = new Transform[Battle.Balloons], missiles = new Transform[Battle.MaxRockets];
        readonly Renderer[][] signs = new Renderer[Battle.Balloons][];
        readonly int[] dressed = { -1, -1, -1 };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly AcesCamera[] eyes = new AcesCamera[2];
        readonly AcesGlow glow;
        readonly AcesClouds clouds;
        readonly AcesAudio audio;
        readonly Bit[] bits = new Bit[1400];
        readonly Wave[] waves = new Wave[60];
        readonly Trail[,] tips = new Trail[2, 2], pipes = new Trail[2, 2];
        readonly Trail[] smoke = new Trail[Battle.MaxRockets];
        const int Flares = 8; // of each player, two at a time
        const float FlareGap = 0.15f;
        readonly Flare[,] flares = new Flare[2, Flares];
        readonly int[] flaresOut = { Flares, Flares }; // how many have left the plane since they were last dropped
        readonly float[] flareIn = new float[2];
        readonly Vector3[] rocketWas = new Vector3[Battle.MaxRockets];
        readonly Foresight.Slip[] rocketSlide = new Foresight.Slip[Battle.MaxRockets];
        readonly float[] puffIn = new float[2], fireIn = new float[2], sprayIn = new float[2], muzzle = new float[4], rocketIn = new float[Battle.MaxRockets];
        int nextBit, nextWave;
        float time;

        public readonly AcesPlane[] Planes = new AcesPlane[2];
        /// <summary>Counts up from when each player last hit something, and was last hit, for the HUD.</summary>
        public readonly float[] SinceHit = { 9f, 9f }, SinceHurt = { 9f, 9f }, SinceKill = { 9f, 9f }, SinceGift = { 9f, 9f }, SinceEmpty = { 9f, 9f };
        public readonly Gift[] LastGift = new Gift[2];

        public Camera Eye(int player) => eyes[player].Camera;
        public float Mist(int player) => eyes[player].Mist;

        public AcesView(Transform parent)
        {
            root = new GameObject("Aces").transform;
            root.SetParent(parent, false);
            AcesLook.Set(0f);
            AcesLook.Put("Islands", root);
            AcesLook.Put("Far", root);
            sea = Slab("Sea", 9000f, 24, AcesLook.Sea());
            sky = Dome("Sky", 4000f, AcesLook.Sky());
            ship = AcesLook.Put("Airship", root, null);
            foreach (var r in ship.GetComponentsInChildren<Renderer>(true))
                for (int k = 0; k < 2; k++) if (r.name.StartsWith("Fan" + k)) fans[k] = new Hinge(r, ship, new Vector3(k == 0 ? 5.5f : -5.5f, -13f, -2.75f), Vector3.forward);
            for (int k = 0; k < balloons.Length; k++)
            {
                balloons[k] = AcesLook.Put("Balloon", root, null);
                signs[k] = balloons[k].GetComponentsInChildren<Renderer>(true);
            }
            for (int k = 0; k < missiles.Length; k++) { missiles[k] = AcesLook.Put("Rocket", root, null); missiles[k].gameObject.SetActive(false); }
            clouds = new AcesClouds(root);
            for (int i = 0; i < 2; i++)
            {
                Planes[i] = new AcesPlane(root, i);
                eyes[i] = new AcesCamera(root, i);
                for (int s = 0; s < 2; s++)
                {
                    tips[i, s] = new Trail { Life = 1.1f, Wide = 0.07f, Grow = 0.35f, Covers = 0.5f, Ragged = 0f, Color = Color.white };
                    pipes[i, s] = new Trail { Life = 0.5f, Wide = 0.3f, Grow = 0.5f, Covers = 0f, Ragged = 0.6f, Gap = 1f, Color = i == 0 ? new Color(1f, 0.5f, 0.15f) : new Color(0.35f, 0.7f, 1f) };
                }
            }
            for (int k = 0; k < smoke.Length; k++) smoke[k] = new Trail { Life = 2.2f, Wide = 0.5f, Grow = 1.9f, Covers = 0.85f, Ragged = 1f, Gap = 2f, Color = new Color(0.93f, 0.92f, 0.9f) };
            for (int i = 0; i < 2; i++) for (int k = 0; k < Flares; k++) flares[i, k] = new Flare();
            glow = new AcesGlow(root);
            audio = new AcesAudio(eyes[0].Camera.gameObject);
        }

        public void Destroy() { glow.Destroy(); clouds.Destroy(); }

        Transform Slab(string name, float half, int cuts, Material m)
        {
            // Finer in the middle than at the edges, where nobody looks closely
            var at = new Vector3[(cuts + 1) * (cuts + 1)];
            var tris = new int[cuts * cuts * 6];
            float Spread(int i) { float u = i * 2f / cuts - 1f; return Mathf.Sign(u) * u * u * half; }
            for (int j = 0; j <= cuts; j++) for (int i = 0; i <= cuts; i++) at[j * (cuts + 1) + i] = new Vector3(Spread(i), 0f, Spread(j));
            for (int j = 0, k = 0; j < cuts; j++)
                for (int i = 0; i < cuts; i++)
                {
                    int a = j * (cuts + 1) + i, b = a + cuts + 1;
                    tris[k++] = a; tris[k++] = b; tris[k++] = a + 1; tris[k++] = a + 1; tris[k++] = b; tris[k++] = b + 1;
                }
            return Hold(name, at, tris, m);
        }

        Transform Dome(string name, float r, Material m)
        {
            const int round = 24, high = 12;
            var at = new Vector3[(round + 1) * (high + 1)];
            var tris = new int[round * high * 6];
            for (int j = 0; j <= high; j++)
                for (int i = 0; i <= round; i++)
                {
                    float a = i * 2f * Mathf.PI / round, e = Mathf.Lerp(-0.35f, Mathf.PI / 2f, j / (float)high);
                    at[j * (round + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)) * r;
                }
            for (int j = 0, k = 0; j < high; j++)
                for (int i = 0; i < round; i++)
                {
                    int a = j * (round + 1) + i, b = a + round + 1;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = b; tris[k++] = a + 1; tris[k++] = b + 1; tris[k++] = b;
                }
            return Hold(name, at, tris, m);
        }

        Transform Hold(string name, Vector3[] at, int[] tris, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = name, vertices = at, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 20000f) };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            AcesLook.Plain(go.AddComponent<MeshRenderer>(), m);
            return go.transform;
        }

        public void Reset()
        {
            for (int i = 0; i < 2; i++)
            {
                Planes[i].Jump(); eyes[i].Jump();
                SinceHit[i] = SinceHurt[i] = SinceKill[i] = SinceGift[i] = SinceEmpty[i] = 9f;
                for (int s = 0; s < 2; s++) { tips[i, s].Clear(); pipes[i, s].Clear(); }
            }
            foreach (var s in smoke) s.Clear();
            for (int k = 0; k < rocketSlide.Length; k++) rocketSlide[k] = default;
            foreach (var f in flares) { f.Age = Flare.Life; f.Smoke.Clear(); }
            flaresOut[0] = flaresOut[1] = Flares;
            for (int i = 0; i < bits.Length; i++) bits[i].Life = 0f;
            for (int i = 0; i < waves.Length; i++) waves[i].Life = 0f;
        }

        // ---------------------------------------------------------------- throwing things about

        static float Any(float a, float b) => Random.Range(a, b);
        static Vector3 Ball => Random.insideUnitSphere;

        void Throw(int kind, Vector3 at, Vector3 way, float life, float from, float to, Color c, float bright, float covers = 0f, float drag = 1.5f, float fall = 0f)
        {
            bits[nextBit] = new Bit { Kind = kind, Pos = at, Way = way, Life = life, From = from, To = to, Color = c, Bright = bright, Covers = covers, Drag = drag, Fall = fall, Seed = Random.value };
            nextBit = (nextBit + 1) % bits.Length;
        }

        void Ripple(Vector3 at, Vector3 way, float life, float from, float to, Color c, float bright, int kind = AcesGlow.Ring, float covers = 0f)
        {
            waves[nextWave] = new Wave { Pos = at, Way = way, Life = life, From = from, To = to, Color = c, Bright = bright, Kind = kind, Covers = covers };
            nextWave = (nextWave + 1) % waves.Length;
        }

        void Sparks(Vector3 at, Vector3 way, int count, float speed, Color c, float size = 0.12f)
        {
            for (int k = 0; k < count; k++) Throw(AcesGlow.Tracer, at, way + Ball * speed, Any(0.2f, 0.55f), size, size * 0.3f, c, 1.6f, 0f, 2.5f, 14f);
        }

        void Shake(Vector3 at, float much, float reach)
        {
            for (int i = 0; i < 2; i++) { float d = (eyes[i].Camera.transform.position - at).magnitude; if (d < reach) Fx.Shake(eyes[i].Camera, much * (1f - d / reach)); }
        }

        void Splash(Vector3 at, float size)
        {
            at.y = 0.3f;
            for (int k = 0; k < 6 + (int)(size * 5f); k++) Throw(AcesGlow.Puff, at + Ball * size * 0.5f, new Vector3(Any(-3f, 3f), Any(6f, 15f), Any(-3f, 3f)) * size, Any(0.6f, 1.1f), size * 0.5f, size * 1.7f, Color.white, 1f, 0.8f, 0.9f, 22f);
            Ripple(at, Vector3.up, 0.9f, size, size * 6f, Color.white, 0.5f, AcesGlow.Ring, 0.5f);
        }

        void Blast(Vector3 at, Vector3 way, float size)
        {
            Ripple(at, Vector3.zero, 0.22f, size * 3f, size * 5f, new Color(1f, 0.85f, 0.55f), 2.2f, AcesGlow.Soft);
            Ripple(at, Vector3.zero, 0.5f, size, size * 5.5f, new Color(1f, 0.9f, 0.75f), 0.6f, AcesGlow.Ring);
            for (int k = 0; k < 9; k++) Throw(AcesGlow.Fire, at + Ball * size * 0.7f, way + Ball * size * 5f, Any(0.7f, 1.25f), size * Any(0.5f, 0.8f), size * Any(1.3f, 2f), Color.white, 1f, 1f, 2.4f, -3f);
            for (int k = 0; k < 9; k++) Throw(AcesGlow.Puff, at + Ball * size, way * 0.6f + Ball * size * 3.5f, Any(1.6f, 3f), size * 0.7f, size * Any(1.8f, 2.8f), new Color(0.22f, 0.21f, 0.21f), 1f, 0.85f, 1.8f, -2.5f);
            for (int k = 0; k < 26; k++) Throw(AcesGlow.Tracer, at, way * 0.7f + Ball * size * 14f, Any(0.5f, 1.2f), 0.2f, 0.05f, new Color(1f, 0.62f, 0.2f), 2f, 0f, 1.6f, 18f);
        }

        // ---------------------------------------------------------------- what has just happened

        /// <summary>On every machine. The joiner's hears a moment later of what it couldn't foresee.</summary>
        public void Happen(Battle b, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var own = Planes[who];
            if (e.OnThem) e.At += b.P[who].Pos + own.Off(Vector3.zero);
            var c = AcesLook.Of(who);
            switch (e.Kind)
            {
                case Ev.Shot: muzzle[who * 2 + b.P[who].Barrel] = 0.05f; break;
                case Ev.Hit:
                    own.Flash(0.18f);
                    Sparks(e.At, b.P[who].Vel * 0.7f, 5, 22f, new Color(1f, 0.8f, 0.4f));
                    Throw(AcesGlow.Glint, e.At, b.P[who].Vel, 0.12f, 1.6f, 0.6f, new Color(1f, 0.9f, 0.6f), 1.5f, 0f, 0f);
                    Throw(AcesGlow.Puff, e.At, b.P[who].Vel * 0.6f + Ball * 4f, 0.5f, 0.3f, 1.3f, new Color(0.35f, 0.34f, 0.34f), 1f, 0.6f);
                    SinceHit[other] = 0f; SinceHurt[who] = 0f;
                    break;
                case Ev.Deflect:
                    Sparks(e.At, b.P[who].Vel * 0.5f, 4, 40f, new Color(0.7f, 0.9f, 1f));
                    break;
                case Ev.Chip:
                    Throw(AcesGlow.Puff, e.At, Ball * 3f + Vector3.up * 3f, Any(0.5f, 0.9f), 0.5f, 2.4f, new Color(0.8f, 0.74f, 0.64f), 1f, 0.7f);
                    Sparks(e.At, Vector3.zero, 2, 16f, new Color(1f, 0.75f, 0.4f), 0.09f);
                    break;
                case Ev.Spray:
                    for (int k = 0; k < 3; k++) Throw(AcesGlow.Puff, e.At, new Vector3(Any(-1f, 1f), Any(7f, 14f), Any(-1f, 1f)), Any(0.4f, 0.7f), 0.35f, 1.1f, Color.white, 1f, 0.75f, 0.8f, 26f);
                    break;
                case Ev.Rocket:
                    for (int k = 0; k < 6; k++) Throw(AcesGlow.Puff, e.At, b.P[who].Vel * 0.3f + Ball * 6f, Any(0.5f, 0.9f), 0.5f, 2.2f, Color.white, 1f, 0.7f, 3f);
                    break;
                case Ev.RocketHit:
                    own.Flash(0.5f);
                    Blast(e.At, b.P[who].Vel * 0.6f, 2.6f);
                    Shake(e.At, 0.55f, 90f);
                    SinceHit[other] = 0f; SinceHurt[who] = 0f;
                    break;
                case Ev.RocketMiss:
                    if (e.At.y < 1.5f) Splash(e.At, 1.6f); else Blast(e.At, Vector3.zero, 1.9f);
                    Shake(e.At, 0.3f, 60f);
                    break;
                case Ev.Shaken: Ripple(e.At, b.P[who].Fwd, 0.45f, 4f, 13f, Color.Lerp(c, Color.white, 0.5f), 1f); break;
                case Ev.Flares: flaresOut[who] = 0; flareIn[who] = 0f; break;
                case Ev.Lured:
                    Blast(e.At, Vector3.zero, 2.1f);
                    Sparks(e.At, Vector3.zero, 12, 38f, new Color(1f, 0.92f, 0.7f), 0.16f);
                    Shake(e.At, 0.35f, 70f);
                    break;
                case Ev.Empty: SinceEmpty[who] = 0f; break;
                case Ev.Jam:
                    for (int s = 0; s < 2; s++) for (int k = 0; k < 3; k++) Throw(AcesGlow.Puff, own.Muzzle(s), b.P[who].Vel * 0.8f + Ball * 2f, 0.8f, 0.3f, 1.4f, new Color(0.85f, 0.85f, 0.85f), 1f, 0.6f);
                    break;
                case Ev.Scrape:
                    own.Flash(0.45f);
                    Sparks(e.At, b.P[who].Vel * 0.5f, 16, 26f, new Color(1f, 0.75f, 0.35f), 0.16f);
                    for (int k = 0; k < 6; k++) Throw(AcesGlow.Puff, e.At + Ball, b.P[who].Vel * 0.2f + Ball * 5f, Any(0.7f, 1.3f), 0.8f, 3.4f, new Color(0.78f, 0.72f, 0.62f), 1f, 0.8f);
                    Shake(e.At, 0.5f, 45f);
                    SinceHurt[who] = 0f;
                    break;
                case Ev.Bump:
                    for (int i = 0; i < 2; i++) { Planes[i].Flash(0.5f); SinceHurt[i] = 0f; }
                    Sparks(e.At, Vector3.zero, 26, 34f, new Color(1f, 0.85f, 0.5f), 0.18f);
                    Shake(e.At, 0.6f, 60f);
                    break;
                case Ev.Down:
                    own.Flash(0.6f);
                    Blast(e.At, b.P[who].Knock * 0.8f, 2.4f);
                    Shake(e.At, 0.5f, 120f);
                    SinceKill[other] = 0f;
                    break;
                case Ev.Boom:
                    Blast(e.At, b.P[who].Knock * 0.12f, 4.6f);
                    for (int k = 0; k < 12; k++) Throw(AcesGlow.Tracer, e.At, Ball * 45f + Vector3.up * 14f, Any(1f, 1.9f), 0.35f, 0.12f, k % 2 == 0 ? c : new Color(1f, 0.6f, 0.2f), 1.5f, 0f, 0.7f, 26f);
                    if (e.At.y < 9f) Splash(e.At, 4f);
                    Shake(e.At, 0.8f, 170f);
                    break;
                case Ev.Back: Ripple(e.At, b.P[who].Fwd, 0.7f, 3f, 16f, c, 1.2f); break;
                case Ev.Pop:
                    var gift = AcesLook.Gifts[(int)Which(b, e.At)];
                    Ripple(e.At, Vector3.zero, 0.5f, 3f, 14f, gift, 1f);
                    for (int k = 0; k < 34; k++) Throw(AcesGlow.Glint, e.At + Vector3.up * 3f + Ball * 5f, Ball * 24f, Any(0.5f, 1.3f), 0.9f, 0.1f, k % 3 == 0 ? Color.white : gift, 1.3f, 0f, 2f, 9f);
                    for (int k = 0; k < 6; k++) Throw(AcesGlow.Puff, e.At + Vector3.up * 3f + Ball * 4f, Ball * 6f, 0.8f, 2f, 5f, Color.Lerp(gift, Color.white, 0.5f), 1f, 0.7f, 2.5f);
                    LastGift[who] = Which(b, e.At); SinceGift[who] = 0f;
                    break;
            }
            audio.Happen(b, e, eyes);
        }

        /// <summary>What was in the balloon that was here. It is told apart by its place.</summary>
        static Gift Which(Battle b, Vector3 at)
        {
            int best = 0;
            for (int k = 1; k < Battle.Balloons; k++) if ((World.Moorings[b.Floats[k].Spot] - at).sqrMagnitude < (World.Moorings[b.Floats[best].Spot] - at).sqrMagnitude) best = k;
            return b.Floats[best].Gift;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Battle b) { for (int i = 0; i < 2; i++) Planes[i].Tick(b.P[i]); }

        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Battle before, Battle b) { for (int i = 0; i < 2; i++) Planes[i].Follow(before.P[i], b.P[i]); }

        // See Foresight.IPicture
        static Vector3 RocketAt(Battle b, int k, float t) => b.Shots[k].Pos + b.Shots[k].Way * (b.Shots[k].Speed * Rules.Frame * (t - 1f));
        void Foresight.IPicture<Battle>.Mark(Battle a, Battle b, float t)
        {
            for (int i = 0; i < 2; i++) Planes[i].Mark(a.P[i], b.P[i], t);
            for (int k = 0; k < rocketSlide.Length; k++) rocketSlide[k].Mark(RocketAt(b, k, t));
        }
        void Foresight.IPicture<Battle>.Settle(Battle a, Battle b, float t)
        {
            for (int i = 0; i < 2; i++) Planes[i].Settle(a.P[i], b.P[i], t);
            for (int k = 0; k < rocketSlide.Length; k++) rocketSlide[k].Settle(RocketAt(b, k, t), 20f);
        }
        void Foresight.IPicture<Battle>.Fade(float left)
        {
            foreach (var p in Planes) p.Fade(left);
            for (int k = 0; k < rocketSlide.Length; k++) rocketSlide[k].Fade(left);
        }

        /// <summary>Where to shoot to hit the other one, seen from the plane as it is on screen.</summary>
        public Vector3 LeadOn(Battle b, int shooter) { var lead = b.LeadOn(shooter); return lead + Planes[1 - shooter].Off(lead - b.P[1 - shooter].Pos); }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Battle b, float t, bool started, float dt)
        {
            time += dt;
            AcesLook.Set(time);
            glow.Begin();
            for (int i = 0; i < 2; i++)
            {
                SinceHit[i] += dt; SinceHurt[i] += dt; SinceKill[i] += dt; SinceGift[i] += dt; SinceEmpty[i] += dt;
                Planes[i].Draw(b.P[i], b.Tick, t, dt);
                eyes[i].Draw(b, Planes, started, dt);
                if (GameManager.ViewportFor(i).HasValue) clouds.Draw(i, eyes[i].Camera.transform.position);
            }
            Scenery(b, t);
            for (int i = 0; i < 2; i++) Wake(b, i, dt);
            for (int i = 0; i < 2; i++) Burn(b, i, dt);
            Rockets(b, t, dt);
            Pieces(dt);
            for (int i = 0; i < 2; i++) Lights(b, i, dt);
            Bullets(b, t);
            glow.End();
            audio.Draw(b, Planes, eyes, started, dt);
        }

        void Scenery(Battle b, float t)
        {
            World.Ship(b.Tick, out var at, out var ahead);
            World.Ship(b.Tick + 1, out var next, out _);
            ship.localPosition = Vector3.Lerp(at, next, t);
            ship.localRotation = Quaternion.LookRotation(ahead) * Quaternion.AngleAxis(Mathf.Sin(time * 0.4f) * 1.5f, Vector3.forward);
            foreach (var f in fans) f?.Bend(time * 420f % 360f);
            for (int k = 0; k < balloons.Length; k++)
            {
                bool on = b.Floats[k].Back <= 0f;
                if (balloons[k].gameObject.activeSelf != on) { balloons[k].gameObject.SetActive(on); dressed[k] = -1; }
                if (!on) continue;
                balloons[k].localPosition = b.Float(k) + Vector3.down * 6f; // what counts is the middle of all of it
                balloons[k].localRotation = Quaternion.AngleAxis(time * 9f + k * 70f, Vector3.up) * Quaternion.AngleAxis(Mathf.Sin(time * 0.8f + k) * 3f, Vector3.right);
                int gift = (int)b.Floats[k].Gift;
                if (dressed[k] == gift) continue;
                dressed[k] = gift;
                block.Clear();
                AcesLook.Dress(block, 0f, 1f, 0f, Color.clear);
                AcesLook.Tint(block, AcesLook.Gifts[gift]);
                foreach (var r in signs[k]) { r.SetPropertyBlock(block); if (r.name.StartsWith("Sign")) r.enabled = r.name.StartsWith("Sign" + gift); }
            }
        }

        /// <summary>What a plane leaves behind: streamers off its wings, smoke once it is hurt, spray when it skims the sea.</summary>
        void Wake(Battle b, int i, float dt)
        {
            var p = b.P[i];
            var plane = Planes[i];
            bool there = p.Flying || !p.Burst;
            Vector3 vel = p.Vel;
            float hard = p.Flying ? Mathf.Clamp01((p.Turning.magnitude - 34f) / 50f) : 0f, strong = p.Rolling ? 1f : Mathf.Max(hard, p.Boosting ? 0.45f : 0f);
            for (int s = 0; s < 2; s++)
            {
                tips[i, s].Add(there ? plane.Tip(s) : plane.At, there ? strong : 0f, dt);
                tips[i, s].Draw(glow);
                pipes[i, s].Add(plane.Pipe(s), p.Boosting ? 1f : 0f, dt);
                pipes[i, s].Draw(glow);
            }
            if (!there) return;

            float hurt = p.Flying ? p.Hp / Rules.Health : 0f;
            if (hurt < 0.55f && (puffIn[i] -= dt) <= 0f)
            {
                puffIn[i] = p.Flying ? Mathf.Lerp(0.022f, 0.06f, hurt / 0.55f) : 0.016f;
                float dark = Mathf.Lerp(0.10f, 0.62f, hurt / 0.55f);
                Throw(AcesGlow.Puff, plane.Point(new Vector3(Any(-0.4f, 0.4f), 0.3f, 1.6f)), vel * 0.25f + Ball * 2f, Any(1.1f, 2f), 0.6f, Any(2.2f, 3.6f), new Color(dark, dark, dark), 1f, p.Flying ? 0.7f : 0.9f, 2.2f, -1.5f);
            }
            if (hurt < 0.28f && (fireIn[i] -= dt) <= 0f)
            {
                fireIn[i] = p.Flying ? 0.03f : 0.014f;
                Throw(AcesGlow.Fire, plane.Point(new Vector3(Any(-0.6f, 0.6f), 0.5f, Any(0.5f, 2f))), vel * 0.72f + Ball * 2f, Any(0.25f, 0.5f), 0.8f, 1.9f, Color.white, 1f, 1f, 1.2f, -4f);
            }
            float low = Mathf.Clamp01(1f - plane.At.y / 15f);
            if (low > 0f && (sprayIn[i] -= dt) <= 0f)
            {
                sprayIn[i] = 0.02f;
                for (int s = -1; s <= 1; s += 2)
                    Throw(AcesGlow.Puff, new Vector3(plane.At.x, 0.4f, plane.At.z) + plane.Heading * new Vector3(s * Any(1f, 4.5f), 0f, -3f), new Vector3(0f, Any(2f, 7f) * low, 0f) + plane.Heading * new Vector3(s * 5f, 0f, 0f), Any(0.5f, 1f), 0.6f, Any(1.6f, 3.2f) * (0.5f + low * 0.7f), Color.white, 1f, 0.75f * low, 1.6f, 9f);
            }
        }

        /// <summary>The flares: they leave the plane in pairs, one to each side, and fall behind it.</summary>
        void Burn(Battle b, int i, float dt)
        {
            var plane = Planes[i];
            if (!b.P[i].Flying) flaresOut[i] = Flares;
            flareIn[i] -= dt;
            while (flaresOut[i] < Flares && flareIn[i] <= 0f)
            {
                flareIn[i] += FlareGap;
                for (int s = -1; s <= 1; s += 2)
                {
                    var f = flares[i, flaresOut[i]++];
                    f.Pos = plane.Point(new Vector3(s * 0.9f, -0.7f, -2.4f));
                    f.Way = b.P[i].Vel * 0.72f + plane.Heading * new Vector3(s * Any(17f, 27f), Any(-9f, 3f), 0f);
                    f.Age = 0f; f.Seed = Random.value;
                    f.Smoke.Clear();
                    Throw(AcesGlow.Puff, f.Pos, b.P[i].Vel * 0.6f + f.Way * 0.1f, 0.5f, 0.3f, 1.5f, Color.white, 1f, 0.6f, 2.5f);
                }
            }
            for (int k = 0; k < Flares; k++)
            {
                var f = flares[i, k];
                bool lit = f.Age < Flare.Life;
                if (!lit && f.Age > Flare.Life + f.Smoke.Life) continue; // nothing left of it
                f.Age += dt;
                f.Way = f.Way * (1f - Mathf.Min(1f, 1.1f * dt)) + Vector3.down * (11f * dt);
                f.Pos += f.Way * dt;
                if (f.Pos.y < 0.5f) { f.Pos.y = 0.5f; f.Way = Vector3.zero; if (lit) { Splash(f.Pos, 0.5f); f.Age = Flare.Life; lit = false; } }
                float left = Mathf.Clamp01((Flare.Life - f.Age) * 2.5f);
                f.Smoke.Add(f.Pos, lit ? 0.35f + 0.65f * left : 0f, dt);
                f.Smoke.Draw(glow);
                if (!lit) continue;
                float flicker = Any(0.8f, 1.2f);
                glow.Dot(f.Pos, 6.5f * flicker, new Color(1f, 0.55f, 0.2f), 0.55f * left);
                glow.Dot(f.Pos, 1.5f, new Color(1f, 0.93f, 0.75f), 2.6f * left);
                glow.Dot(f.Pos, 3.4f * flicker, new Color(1f, 0.85f, 0.55f), 1.7f * left, AcesGlow.Glint, f.Seed);
            }
        }

        void Rockets(Battle b, float t, float dt)
        {
            for (int k = 0; k < missiles.Length; k++)
            {
                var r = b.Shots[k];
                bool on = r.Left > 0f;
                var at = RocketAt(b, k, t) + rocketSlide[k].By;
                if (missiles[k].gameObject.activeSelf != on) missiles[k].gameObject.SetActive(on);
                if (on && (at - rocketWas[k]).sqrMagnitude > 400f) smoke[k].Clear();
                if (on)
                {
                    rocketWas[k] = at;
                    missiles[k].localPosition = at;
                    missiles[k].localRotation = Quaternion.LookRotation(r.Way) * Quaternion.AngleAxis(time * 300f, Vector3.forward);
                    var tail = at - r.Way * 1.5f;
                    glow.Line(tail - r.Way * Any(2.6f, 4.2f), tail, 0.5f, new Color(1f, 0.55f, 0.2f), 2.2f);
                    glow.Dot(tail, 2.6f, new Color(1f, 0.6f, 0.25f), 0.8f);
                    glow.Dot(at, 5f, AcesLook.Of(r.Who), 0.25f);
                }
                smoke[k].Add(on ? at - r.Way * 1.9f : rocketWas[k], on ? 1f : 0f, dt);
                smoke[k].Draw(glow);
            }
        }

        /// <summary>Lets everything that was thrown fly on, and draws it.</summary>
        void Pieces(float dt)
        {
            for (int i = 0; i < waves.Length; i++)
            {
                ref var w = ref waves[i];
                if (w.Life <= 0f) continue;
                if ((w.Age += dt) >= w.Life) { w.Life = 0f; continue; }
                float u = w.Age / w.Life, size = Mathf.Lerp(w.From, w.To, 1f - (1f - u) * (1f - u)), bright = w.Bright * (1f - u);
                if (w.Way == Vector3.zero) glow.Dot(w.Pos, size, w.Color, bright, w.Kind, 0f, u, w.Covers); else glow.Flat(w.Pos, w.Way, size, w.Color, bright, w.Kind, 0f, u, w.Covers);
            }
            for (int n = 0; n < bits.Length; n++)
            {
                ref var p = ref bits[(nextBit + n) % bits.Length]; // the oldest first
                if (p.Life <= 0f) continue;
                if ((p.Age += dt) >= p.Life) { p.Life = 0f; continue; }
                p.Way = p.Way * (1f - Mathf.Min(1f, p.Drag * dt)) + Vector3.down * (p.Fall * dt);
                p.Pos += p.Way * dt;
                float u = p.Age / p.Life, size = Mathf.Lerp(p.From, p.To, 1f - (1f - u) * (1f - u));
                if (p.Kind == AcesGlow.Tracer) glow.Line(p.Pos - p.Way * 0.035f, p.Pos, size, p.Color, p.Bright * (1f - u));
                else if (p.Covers > 0f) glow.Dot(p.Pos, size, p.Color, p.Kind == AcesGlow.Fire ? p.Bright : Mathf.Clamp01(u * 14f) * (1f - u) * (1f - u * 0.4f), p.Kind, p.Seed, u, p.Covers);
                else glow.Dot(p.Pos, size, p.Color, p.Bright * (1f - u), p.Kind, 0f, u);
            }
        }

        /// <summary>Muzzle flashes, propellers and glints.</summary>
        void Lights(Battle b, int i, float dt)
        {
            var p = b.P[i];
            var plane = Planes[i];
            for (int s = 0; s < 2; s++)
            {
                int k = i * 2 + s;
                if (muzzle[k] <= 0f) continue;
                muzzle[k] -= dt;
                Vector3 at = plane.Muzzle(s), ahead = plane.Turn * Vector3.forward;
                var c = p.Hot > 0f ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.72f, 0.38f);
                glow.Line(at - ahead * 0.3f, at + ahead * Any(1.6f, 2.6f), 0.42f, c, 2f);
                glow.Dot(at + ahead * 0.5f, Any(0.8f, 1.3f), c, 1.6f, AcesGlow.Glint, Random.value);
                glow.Dot(at, 3f, c, 0.5f);
            }
            if (!p.Flying) return;
            glow.Flat(plane.PropAt, plane.Turn * Vector3.forward, plane.PropSize, new Color(0.75f, 0.77f, 0.8f), 1f, AcesGlow.Propeller, i * 0.3f, 0f, 0.26f, plane.Blades);
            if (p.Hot > 0f) for (int s = 0; s < 2; s++) glow.Dot(plane.Muzzle(s), 1.1f, AcesLook.Gifts[2], 0.5f + 0.2f * Mathf.Sin(time * 14f));
        }

        void Bullets(Battle b, float t)
        {
            for (int k = 0; k < Battle.MaxBullets; k++)
            {
                var s = b.Bullets[k];
                if (s.Left <= 0f) continue;
                float gone = (Rules.GunFor - s.Left) * Rules.GunSpeed + Rules.GunSpeed * Rules.Frame * (t - 1f), length = Mathf.Min(15f, gone);
                if (length < 1f) continue;
                var head = s.Pos + s.Way * (Rules.GunSpeed * Rules.Frame * (t - 1f));
                var c = s.Hot ? new Color(1f, 0.86f, 0.25f) : s.Who == 0 ? new Color(1f, 0.42f, 0.22f) : new Color(0.32f, 0.72f, 1f);
                glow.Line(head - s.Way * length, head, s.Hot ? 0.34f : 0.24f, c, Mathf.Clamp01(s.Left * 5f) * (s.Hot ? 2.4f : 1.9f));
            }
        }
    }
}
