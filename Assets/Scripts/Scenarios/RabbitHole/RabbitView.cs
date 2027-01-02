using Foresight;
using Rabbit.Sim;
using UnityEngine;

namespace Rabbit
{
    /// <summary>
    /// The way down the hole, from behind the two of them. They stay where they are, and everything else comes up to meet them. What it looks
    /// like is in Resources/RabbitHole; nothing here changes the game.
    /// </summary>
    public sealed class RabbitView : IPicture<Tumble>
    {
        /// <summary>How far above them the eye is, and how much of the way it goes along with whoever plays here, the rest being the rival's.</summary>
        const float Back = 9.4f, Own = 0.78f;
        const int Around = 144, Rows = 290;
        const float Step = 0.75f;

        public readonly Camera Camera;
        readonly PostFx film;
        readonly Material paper;
        readonly Material[] card = new Material[Rules.Walls];
        readonly GameObject[] disc = new GameObject[Rules.Walls];
        readonly Mesh tube, round;
        readonly RabbitPerson[] people = new RabbitPerson[2];
        readonly RabbitThings things;
        readonly Vector4[] shade = new Vector4[2], fallers = new Vector4[2];
        readonly int who;

        // A step ago, and what the joiner's machine had wrong
        readonly Vector2[] was = new Vector2[2];
        float depthWas, timeWas;
        readonly Slip[] slip = new Slip[2];
        Slip deep;

        Vector2 eye;
        bool looked;
        float clock, shake, drift, rush;

        static readonly int shape = Shader.PropertyToID("_Shape"), holes = Shader.PropertyToID("_Holes"), which = Shader.PropertyToID("_Which"), top = Shader.PropertyToID("_Top"), step = Shader.PropertyToID("_Step");

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public RabbitView(Transform parent, int who)
        {
            this.who = who;
            Camera = Make.Cam(parent, "Rabbit camera", RabbitLook.Mist);
            Camera.nearClipPlane = 0.1f; Camera.farClipPlane = 420f; Camera.fieldOfView = 76f;
            film = Camera.GetComponent<PostFx>();
            film.Set(0.36f, 0.86f, 0.30f, 1f, 0f); // the shaders have done the rest already
            film.Grain = 0.25f; film.Fringe = 0.25f;

            paper = RabbitLook.Paint("RabbitHole");
            paper.SetFloat(step, Step);
            tube = Grid();
            Sculptor.Show(Child(parent, "Hole"), tube, paper);
            round = Disc();
            for (int i = 0; i < card.Length; i++)
            {
                card[i] = RabbitLook.Paint("RabbitWall");
                card[i].renderQueue = 3000 + card.Length - i; // the furthest first
                Sculptor.Show(disc[i] = Child(parent, "In the way"), round, card[i]);
                disc[i].SetActive(false);
            }
            for (int p = 0; p < 2; p++) people[p] = new RabbitPerson(parent, p);
            things = new RabbitThings(parent);
        }

        static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }

        /// <summary>A grid, which RabbitHole.shader rolls up: x how far round, y which row.</summary>
        static Mesh Grid()
        {
            var points = new Vector3[(Rows + 1) * (Around + 1)]; var triangles = new int[Rows * Around * 6];
            for (int k = 0, v = 0; k <= Rows; k++) for (int a = 0; a <= Around; a++) points[v++] = new Vector3(a * Mathf.PI * 2f / Around, k, 0f);
            for (int k = 0, t = 0; k < Rows; k++)
                for (int a = 0; a < Around; a++)
                {
                    int i = k * (Around + 1) + a;
                    triangles[t++] = i; triangles[t++] = i + 1; triangles[t++] = i + Around + 1; triangles[t++] = i + 1; triangles[t++] = i + Around + 2; triangles[t++] = i + Around + 1;
                }
            var mesh = new Mesh { name = "Hole", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            return mesh;
        }

        static Mesh Disc()
        {
            const int sides = 72; const float r = 12.2f;
            var points = new Vector3[sides + 2]; var triangles = new int[sides * 3];
            for (int i = 0; i <= sides; i++) points[i + 1] = new Vector3(Mathf.Cos(i * Mathf.PI * 2f / sides), Mathf.Sin(i * Mathf.PI * 2f / sides), 0f) * r;
            for (int i = 0; i < sides; i++) { triangles[i * 3 + 1] = i + 2; triangles[i * 3 + 2] = i + 1; }
            var mesh = new Mesh { name = "In the way", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            return mesh;
        }

        public void Destroy()
        {
            foreach (var p in people) p.Destroy();
            things.Destroy();
            foreach (var m in card) Object.Destroy(m);
            Object.Destroy(paper); Object.Destroy(tube); Object.Destroy(round);
        }

        // ---------------------------------------------------------------- where everything is

        /// <summary>Another game: nothing of the last one is left.</summary>
        public void Reset(Tumble f)
        {
            Before(f);
            looked = false; shake = rush = 0f; deep = default;
            for (int p = 0; p < 2; p++) { slip[p] = default; people[p].Reset(); }
        }

        /// <summary>A step is about to be taken, from here.</summary>
        public void Before(Tumble f) { for (int p = 0; p < 2; p++) was[p] = f.P[p].At; depthWas = f.Depth; timeWas = f.Time; }

        void IPicture<Tumble>.Mark(Tumble a, Tumble b, float t)
        {
            for (int p = 0; p < 2; p++) slip[p].Mark(Vector2.Lerp(a.P[p].At, b.P[p].At, t));
            deep.Mark(new Vector3(0f, 0f, Mathf.Lerp(a.Depth, b.Depth, t)));
        }
        void IPicture<Tumble>.Settle(Tumble a, Tumble b, float t)
        {
            for (int p = 0; p < 2; p++) slip[p].Settle(Vector2.Lerp(a.P[p].At, b.P[p].At, t), 5f);
            // It runs a little further with every word: that isn't a slip
            deep.Settle(new Vector3(0f, 0f, Mathf.Lerp(a.Depth, b.Depth, t)), 6f);
        }
        void IPicture<Tumble>.Fade(float left) { for (int p = 0; p < 2; p++) slip[p].Fade(left); deep.Fade(left); }

        /// <summary>Where somebody is on the screen, 0 to 1 both ways.</summary>
        public Vector2 Seen(int p) => Camera.WorldToViewportPoint(new Vector3(fallers[p].x, fallers[p].y + 2.6f, 0f));

        public Vector2 At(Vector2 spot) => Camera.WorldToViewportPoint(new Vector3(spot.x, spot.y, 0f));

        public void Happen(Tumble f, in Moment m)
        {
            bool mine = who < 0 || m.Who == who;
            switch (m.Kind)
            {
                case Happening.Hit: things.Tear(m.At, f.P[m.Who].Speed); shake = Mathf.Max(shake, mine ? 1f : 0.35f); break;
                case Happening.Bump: shake = Mathf.Max(shake, 0.012f * m.What); break;
                case Happening.Out: shake = Mathf.Max(shake, 0.6f); break;
            }
        }

        // ---------------------------------------------------------------- the picture

        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        /// <param name="open">It has begun. Before that they only fall, and nothing comes closer.</param>
        public void Draw(Tumble f, float blend, bool open, float dt)
        {
            clock += dt;
            shake *= Mathf.Exp(-6f * dt);
            if (!open) drift += Rules.StartSpeed * dt;
            // Everything is so much deeper than in the game, from what they fell before it began
            float depth = Mathf.Lerp(depthWas, f.Depth, blend) + deep.By.z + drift, time = Mathf.Lerp(timeWas, f.Time, blend), falling = Rules.Falling(f.Depth), high = depth - Back;
            for (int p = 0; p < 2; p++)
            {
                ref var now = ref f.P[p];
                Vector2 at = Vector2.Lerp(was[p], now.At, blend) + (Vector2)slip[p].By;
                bool lost = now.Hearts <= 0;
                people[p].Pose(at, open ? now.Speed : Vector2.zero, now.Safe, lost, dt);
                fallers[p] = new Vector4(at.x, at.y, depth, lost ? 0f : 1f);
            }

            // The eye
            int mine = who < 0 ? 0 : who, other = 1 - mine;
            Vector2 a = new Vector2(fallers[mine].x, fallers[mine].y), b = new Vector2(fallers[other].x, fallers[other].y), to = fallers[mine].w == 0f ? b : fallers[other].w == 0f ? a : Vector2.Lerp(b, a, who < 0 ? 0.5f : Own);
            if (!looked) { looked = true; eye = to; }
            eye += (to - eye) * (1f - Mathf.Exp(-7f * dt));
            var bend = RabbitLook.Middle(high, depth);
            var jolt = new Vector2(Mathf.Sin(clock * 71f), Mathf.Sin(clock * 83f)) * (shake * 0.5f);
            var from = new Vector3(eye.x * 0.76f + bend.x + jolt.x, eye.y * 0.76f + 0.5f + bend.y + jolt.y, -Back);
            float sideways = open && who >= 0 ? f.P[who].Speed.x : 0f;
            rush = Mathf.Lerp(rush, open ? 0.10f + 0.55f * Rules.Hard(f.Depth) : 0.1f, 1f - Mathf.Exp(-3f * dt));
            Camera.transform.localPosition = from;
            Camera.transform.localRotation = Quaternion.LookRotation(new Vector3(eye.x * 0.68f, eye.y * 0.68f, 16f) - from, new Vector3(-sideways * 0.004f + Mathf.Sin(clock * 0.31f) * 0.10f, 1f, 0f));
            film.Rush = rush;

            // What the shaders want to know
            float pixel = 2f * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Camera.pixelHeight);
            Shader.SetGlobalVector(RabbitLook.Now, new Vector4(time, depth, high, pixel));
            Shader.SetGlobalVectorArray(RabbitLook.Fallers, fallers);
            paper.SetFloat(top, Mathf.Floor((high - 2f) / Step) * Step); // it goes down in whole steps, so what is on it stays put
            for (int i = 0; i < 8; i++) shade[i / 4][i % 4] = -10000f;
            int seen = 0;
            for (int i = 0; i < card.Length; i++)
            {
                bool there = i < f.Count && f.Walls[i].Depth + drift > high - 1f;
                if (disc[i].activeSelf != there) disc[i].SetActive(there);
                if (!there) continue;
                ref var w = ref f.Walls[i];
                float d = w.Depth + drift;
                if (seen < 8) { shade[seen / 4][seen % 4] = d; seen++; }
                card[i].SetVector(shape, new Vector4((int)w.Kind, w.A, w.B, w.C));
                card[i].SetVector(holes, new Vector4(w.RedAt.x, w.RedAt.y, w.BlueAt.x, w.BlueAt.y));
                card[i].SetVector(which, new Vector4(w.Red ? 1f : 0f, w.Blue ? 1f : 0f, w.Number % 97, d));
            }
            Shader.SetGlobalVectorArray(RabbitLook.Walls, shade);
            things.Draw(depth, high, falling, dt);
        }
    }
}
