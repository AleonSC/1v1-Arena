using System.Collections.Generic;
using Foresight;
using Hang.Sim;
using UnityEngine;

namespace Hang
{
    /// <summary>A word that hangs in the air where something has just happened.</summary>
    public struct HangWord { public string Text; public Vector3 At; public float Age; public bool Big; }

    /// <summary>Everything there is to see of the chase, and the camera behind whoever plays here.</summary>
    public sealed class HangView : IPicture<Chase>
    {
        const int Sparks = 160;
        const float StarFor = 0.26f;
        /// <summary>How long whoever has fallen is looked at.</summary>
        const float Down = 1.6f;

        struct Spark { public Vector3 At, Speed; public float Age, Life, Size, Falls; public byte Grey; }

        public readonly Camera Camera;
        public readonly HangFilm Film;
        public readonly HangPerson[] People = new HangPerson[2];
        public readonly List<HangWord> Words = new List<HangWord>();
        /// <summary>Where the two of them are shown.</summary>
        public readonly Vector3[] At = new Vector3[2];

        readonly int who;
        readonly HangCity city;
        readonly Transform world, sky, star;
        readonly Material lines, night;
        readonly List<Mesh> made = new List<Mesh>();
        readonly Vector3[] was = new Vector3[2];
        readonly Slip[] slip = new Slip[2];
        readonly Spark[] sparks = new Spark[Sparks];
        readonly Vector3[] sparkAt = new Vector3[Sparks * 6];
        readonly Color32[] sparkColors = new Color32[Sparks * 6];
        readonly Mesh sparkMesh;
        int nextSpark, seenSparks;
        Vector3 off, look, starAt, fallen;
        float now, starFor = 9f, shake, wide = 62f, tilt;
        bool cut = true;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public HangView(Transform world, Chase g, int who, int seed)
        {
            this.world = world; this.who = who;
            Camera = Make.Cam(world, "Camera", Color.black);
            Camera.nearClipPlane = 0.25f; Camera.farClipPlane = 1100f;
            Camera.GetComponent<PostFx>().enabled = false; // it is on film already
            Film = Camera.gameObject.AddComponent<HangFilm>();
            var moon = Make.Sun(world, Color.white, 1f, Quaternion.LookRotation(new Vector3(0.55f, -0.62f, 0.56f)).eulerAngles);
            moon.shadowStrength = 1f; moon.shadowBias = 0.05f; moon.shadowNormalBias = 0.6f;
            lines = HangLook.Paint("HangLine"); night = HangLook.Paint("HangSky");
            city = new HangCity(world, g.Avenue, seed);

            var knot = Keep(Ball());
            for (int i = 0; i < 2; i++) People[i] = new HangPerson(world, i, lines, knot);
            sky = Put("Sky", Keep(Box()), night); sky.localScale = Vector3.one * 400f;
            star = Put("Star", Keep(Star()), lines); star.gameObject.SetActive(false);
            sparkMesh = Keep(new Mesh { name = "Sparks", hideFlags = HideFlags.DontSave });
            sparkMesh.MarkDynamic();
            var t = new int[Sparks * 24];
            for (int i = 0; i < Sparks; i++) for (int k = 0; k < 24; k++) t[i * 24 + k] = i * 6 + eight[k];
            sparkMesh.SetVertices(sparkAt); sparkMesh.SetColors(sparkColors); sparkMesh.SetTriangles(t, 0);
            sparkMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            Put("Sparks", sparkMesh, lines);
            Reset(g);
        }

        public void Destroy()
        {
            city.Destroy();
            foreach (var p in People) p.Destroy();
            foreach (var m in made) Object.Destroy(m);
            Object.Destroy(lines); Object.Destroy(night);
        }

        // ---------------------------------------------------------------- small shapes

        static readonly Vector3[] points = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly int[] eight = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 4, 3, 0, 1, 3, 4, 5, 3, 1, 0, 3, 5 };

        Mesh Keep(Mesh m) { made.Add(m); return m; }

        Transform Put(string name, Mesh mesh, Material paint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        static Mesh Shape(string name, Vector3[] at, Color32[] colors, int[] triangles)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(at); m.SetColors(colors); m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        static Color32[] All(int n, byte grey) { var c = new Color32[n]; for (int i = 0; i < n; i++) c[i] = new Color32(grey, grey, grey, 255); return c; }
        static Mesh Ball() => Shape("Knot", points, All(6, 255), eight);

        static Mesh Box()
        {
            var at = new Vector3[8];
            for (int i = 0; i < 8; i++) at[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1);
            return Shape("Sky", at, All(8, 255), new[] { 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 3, 7, 1, 7, 5 });
        }

        /// <summary>A white star with a black one behind it.</summary>
        static Mesh Star()
        {
            const int n = 13;
            var at = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            for (int layer = 0; layer < 2; layer++)
            {
                int middle = at.Count;
                byte g = (byte)(layer == 0 ? 0 : 255);
                at.Add(new Vector3(0f, 0f, layer * -0.05f)); c.Add(new Color32(g, g, g, 255));
                for (int i = 0; i < n * 2; i++)
                {
                    float a = i * Mathf.PI / n + layer * 0.06f, r = i % 2 == 1 ? 1f - layer * 0.2f : (2.5f - layer * 0.45f) * (0.7f + 0.3f * Mathf.Repeat(Mathf.Sin(i * 74f) * 99f, 1f));
                    at.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, layer * -0.05f)); c.Add(new Color32(g, g, g, 255));
                    t.Add(middle); t.Add(middle + 1 + i); t.Add(middle + 1 + (i + 1) % (n * 2));
                }
            }
            return Shape("Star", at.ToArray(), c.ToArray(), t.ToArray());
        }

        // ---------------------------------------------------------------- flow

        public void Reset(Chase g)
        {
            Before(g);
            slip[0].Fade(0f); slip[1].Fade(0f);
            foreach (var p in People) p.Reset();
            Words.Clear();
            for (int i = 0; i < Sparks; i++) sparks[i].Life = 0f;
            starFor = 9f; shake = 0f; Film.Shock = 0f;
            cut = true;
        }

        /// <summary>The next step is about to be taken: this is where they come from.</summary>
        public void Before(Chase g) { for (int i = 0; i < 2; i++) was[i] = g.P[i].At; }

        void IPicture<Chase>.Mark(Chase a, Chase b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Vector3.Lerp(a.P[i].At, b.P[i].At, t)); }
        void IPicture<Chase>.Settle(Chase a, Chase b, float t) { for (int i = 0; i < 2; i++) { slip[i].Settle(Vector3.Lerp(a.P[i].At, b.P[i].At, t), 9f); was[i] = a.P[i].At; } }
        void IPicture<Chase>.Fade(float left) { slip[0].Fade(left); slip[1].Fade(left); }

        void Burst(Vector3 at, int n, float speed, float size, byte dark, float ahead, float life = 0.7f, float up = 0f, float falls = 14f)
        {
            for (int i = 0; i < n; i++)
            {
                var v = Random.onUnitSphere * (speed * Random.Range(0.4f, 1.4f));
                if (up > 0f) v.y = Mathf.Abs(v.y) * up;
                v.z += ahead;
                sparks[nextSpark++ % Sparks] = new Spark { At = at, Speed = v, Life = life * Random.Range(0.6f, 1.3f), Size = size * Random.Range(0.5f, 1.5f), Falls = falls, Grey = (byte)Random.Range(dark, 256) };
            }
        }

        public void Happen(Chase g, in Moment m)
        {
            var at = m.At;
            void Word(string text, bool big = false) => Words.Add(new HangWord { Text = text, At = at, Big = big });
            switch (m.Kind)
            {
                case Ev.Hit: Word("POW!", true); Film.Shock = 1f; shake = 1f; starAt = at; starFor = 0f; Burst(at, 20, 13f, 0.12f, 180, 26f); break;
                case Ev.Yank: Word("GOTCHA!", true); shake = 0.6f; Burst(at, 12, 9f, 0.12f, 180, 26f); break;
                case Ev.Read: Word("MISSED ME!", true); break;
                case Ev.Snap: Word("SNAP!"); People[m.Who].Lost(at); break;
                case Ev.Let: case Ev.Cut: People[m.Who].Lost(at); break;
                case Ev.Wall: Burst(at, 7, 4f, 0.08f, 180, 20f); break;
                case Ev.Fall: Words.Clear(); Word("CURTAINS!", true); shake = 1f; fallen = at; Burst(at, 140, 10f, 0.2f, 150, 0f, 1.5f, 1.5f, 11f); break;
            }
        }

        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        /// <param name="ready">Once it counts down the camera goes to its place.</param>
        public void Draw(Chase g, float blend, bool ready, float dt)
        {
            now += dt;
            float slow = dt * (g.Tick > 0 ? g.Pace : 1f);
            for (int i = 0; i < 2; i++) At[i] = Vector3.Lerp(was[i], g.P[i].At, blend) + slip[i].By;
            for (int i = 0; i < 2; i++) People[i].Draw(g.P[i], At[i], At[1 - i], slow, now);
            Follow(g, ready, dt);
            var eye = Camera.transform.localPosition;
            city.Update(eye.z, now);
            sky.localPosition = eye;

            Fly(slow);
            starFor += dt;
            star.gameObject.SetActive(starFor < StarFor);
            if (starFor < StarFor)
            {
                float t = starFor / StarFor;
                starAt.z += 27f * slow;
                star.localPosition = starAt + (starAt - eye).normalized * 0.8f;
                star.localRotation = Camera.transform.localRotation * Quaternion.Euler(0f, 0f, 17f);
                star.localScale = Vector3.one * Mathf.Max(0.01f, 0.62f * (0.35f + 0.75f * Mathf.SmoothStep(0f, 1f, t * 2.2f)) * (t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f));
            }
            for (int i = Words.Count - 1; i >= 0; i--)
            {
                var w = Words[i];
                w.Age += dt; w.At.z += Rules.Run * slow * (g.Over && w.Text[0] == 'C' ? 0f : 1f);
                if (w.Age > 0.95f) Words.RemoveAt(i); else Words[i] = w;
            }
            Film.Shock = Mathf.Max(0f, Film.Shock - dt * 9f);
            Film.Now = now;
            Film.Lean = tilt * 0.2f * Mathf.Deg2Rad;
            Shader.SetGlobalVector(shared, new Vector4(now % 1000f, NightFilm.Flicker ? 1f : 0f, 0f, 0f));
        }
        static readonly int shared = Shader.PropertyToID("_HangNow");

        void Fly(float dt)
        {
            int most = 0;
            for (int i = 0; i < Sparks; i++)
            {
                ref var s = ref sparks[i];
                bool there = (s.Age += dt) < s.Life;
                if (there) { s.Speed.y -= s.Falls * dt; s.Speed *= Mathf.Max(0.1f, 1f - 0.9f * dt); s.At += s.Speed * dt; most++; }
                float size = there ? s.Size * (1f - s.Age / s.Life) : 0f;
                var turn = there ? Quaternion.LookRotation(s.Speed) : Quaternion.identity; // drawn out, the way they fly
                var shape = new Vector3(size * 0.45f, size * 0.45f, size * (1f + s.Speed.magnitude * 0.12f));
                for (int k = 0; k < 6; k++) { sparkAt[i * 6 + k] = there ? s.At + turn * Vector3.Scale(points[k], shape) : Vector3.zero; sparkColors[i * 6 + k] = new Color32(s.Grey, s.Grey, s.Grey, 255); }
            }
            if (most == 0 && seenSparks == 0) return;
            seenSparks = most;
            sparkMesh.SetVertices(sparkAt); sparkMesh.SetColors(sparkColors);
        }

        // ---------------------------------------------------------------- the camera

        void Follow(Chase g, bool ready, float dt)
        {
            int me = Mathf.Max(0, who);
            Vector3 a = At[me], b = At[1 - me], mid = (a + b) * 0.5f, to, at, round;
            float apart = (a - b).magnitude, fov = 60f, quick = 4.5f, lean = 0f;
            bool down = g.Over && g.Since < Down, on = g.Over && !down;
            if (on != away) { away = on; cut = true; }
            if (on) { me = g.Winner; a = At[me]; b = a + new Vector3(0f, 0f, 6f); apart = 6f; }
            var v = g.P[me].Speed;
            if (down) // whoever has fallen, and then a cut to the other one, on their way home
            {
                round = fallen; to = new Vector3(fallen.x > 0f ? -4f : 4f, 5.2f, -9f); at = fallen + new Vector3(0f, 1.2f, 0f); fov = 58f; quick = 2.5f;
            }
            else if (!ready) // the two of them, from the front
            {
                round = mid; to = new Vector3(2.4f, -1.4f, 13f); at = mid + new Vector3(0f, 0.4f, 0f); fov = 52f;
            }
            else if (who < 0 && !on) // from behind, both of them
            {
                float need = Mathf.Max(Mathf.Abs(a.y - b.y) * 1.5f, new Vector2(a.x - b.x, a.z - b.z).magnitude * 0.8f), far = Mathf.Clamp(5f + need, 7f, 28f);
                round = mid; to = new Vector3(-mid.x * 0.4f, 1.5f + far * 0.15f, -far); at = mid + new Vector3(0f, 0.3f, 1f); fov = 56f;
            }
            else
            {
                float back = Mathf.Clamp01((a.z - b.z + 2f) / 12f); // further back, the further behind the rival is
                round = a;
                to = new Vector3(-a.x * 0.3f - Mathf.Clamp(b.x - a.x, -5f, 5f) * 0.2f, 1.5f + back * 2.4f, -4.9f - back * 7f - Mathf.Clamp(apart - 10f, 0f, 8f) * 0.15f);
                at = a + Vector3.ClampMagnitude(b - a, 9f) * 0.26f + new Vector3(-a.x * 0.12f, 0.7f, 3.2f);
                fov += Mathf.Clamp(v.magnitude - 30f, 0f, 14f) * 0.7f;
                lean = Mathf.Clamp(v.x * -0.7f, -9f, 9f);
            }
            float k = 1f - Mathf.Exp(-quick * dt);
            if (cut) { cut = false; off = to; look = at - round; wide = fov; tilt = lean; middle = round; }
            off = Vector3.Lerp(off, to, k);
            look = Vector3.Lerp(look, at - round, 1f - Mathf.Exp(-7f * dt));
            wide = Mathf.Lerp(wide, fov, 1f - Mathf.Exp(-4f * dt));
            tilt = Mathf.Lerp(tilt, lean, 1f - Mathf.Exp(-4f * dt));
            middle = down ? Vector3.Lerp(middle, round, 1f - Mathf.Exp(-6f * dt)) : round;

            var eye = middle + off;
            eye.x = Mathf.Clamp(eye.x, 1.4f - Rules.Half, Rules.Half - 1.4f);
            eye.y = Mathf.Max(1.6f, eye.y);
            shake = Mathf.Max(0f, shake - dt * 2.6f);
            float s = shake * shake * 0.35f;
            eye += new Vector3(Mathf.Sin(now * 71f), Mathf.Cos(now * 83f), 0f) * s;
            var t = Camera.transform;
            t.localPosition = eye;
            t.localRotation = Quaternion.LookRotation(middle + look - eye) * Quaternion.Euler(0f, 0f, tilt);
            Camera.fieldOfView = wide + (Camera.aspect < 1f ? 14f : 0f);
        }
        Vector3 middle;
        bool away;

        /// <summary>Where on the screen, from 0 to 1 and from the bottom up. z below 0: behind the camera.</summary>
        public Vector3 Seen(Vector3 at) => Camera.WorldToViewportPoint(at);
    }
}
