using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieFilming
{
    /// <summary>
    /// Draws a Stage. Nothing in it is in the scene, and none of Unity's lights are used: up to 14 lamps light each dot, four of them with
    /// shadows, and what they light in the air is added up along the line of sight. Then come the camera's own faults. The shaders are Resources/ZombieSurvival/Film*.shader.
    /// </summary>
    sealed class Painter
    {
        const int Lit = 14, Shades = 4, Shade = 1024, Tile = 20, Row = 1024, Each = 8; // Each: dots of the list that a thing takes
        const float Near = 0.06f, Far = 400f;

        static int Id(string name) => Shader.PropertyToID("_ZFilm" + name);
        static readonly int things = Id("Things"), order = Id("Order"), from = Id("From"), rows = Id("Rows"), see = Id("See"), was = Id("Was"), flip = Id("Flip"), lampAt = Id("LampAt"), lampWay = Id("LampWay"), lampColour = Id("LampColour"), lampMore = Id("LampMore"),
            lampSee = Id("LampSee"), lampCount = Id("Lamps"), shade = Id("Shade"), eye = Id("Eye"), right = Id("Right"), up = Id("Up"), ahead = Id("Ahead"), right0 = Id("Right0"), up0 = Id("Up0"), ahead0 = Id("Ahead0"), lens = Id("Lens"),
            fog = Id("Fog"), sky = Id("Sky"), below = Id("Below"), moon = Id("Moon"), air = Id("Air"), size = Id("Size"), shape = Id("Shape"), a = Id("A"), b = Id("B"), c = Id("C"), step = Id("Step"), last = Id("Last"), title = Id("Title"),
            word = Id("Word"), second = Id("Second"), splat = Id("Splat"), runs = Id("Runs"), sparks = Id("Sparks");

        /// <summary>0 all there is, 1 how it moves and how far away it is, 2 what is in a lamp's way, 3 and 4 the sky, as 0 and 1.</summary>
        readonly Material solid;
        /// <summary>0 light in the air, 1 softer, 2 on top of the picture.</summary>
        readonly Material mist;
        readonly Material card;
        /// <summary>0 what moves most nearby, 1 smeared, 2 out of focus, 3 and 4 glow, 5 the finished picture.</summary>
        readonly Material camera;
        readonly Material letters;

        readonly CommandBuffer work = new CommandBuffer { name = "Zombie Survival film" };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh quad;
        readonly List<RenderTexture> sheets = new List<RenderTexture>();
        readonly Title words;
        readonly Texture2D zombie, survival, blood;
        readonly bool backwards, shadows;
        readonly float turned; // -1 where pictures are drawn upside down

        Texture2D list, sorted; Vector4[] dots = new Vector4[0]; float[] turns = new float[0]; int turnsUsed;
        int[] first = new int[0], byMesh = new int[0]; Vector3[] middles = new Vector3[0]; float[] sizes = new float[0];
        readonly List<(int mesh, int from, int many)> batches = new List<(int, int, int)>();
        readonly Vector4[] at = new Vector4[Lit], way = new Vector4[Lit], colour = new Vector4[Lit], more = new Vector4[Lit], flying = new Vector4[Title.Sparks];
        readonly Matrix4x4[] lampSees = new Matrix4x4[Shades];
        readonly List<Stage.Lamp> lamps = new List<Stage.Lamp>();
        readonly List<(Stage.Card card, float far)> cards = new List<(Stage.Card, float)>();

        /// <summary>False where it can't be drawn at all.</summary>
        public readonly bool Works;

        public Painter(Title title)
        {
            words = title;
            solid = Load("FilmSolid"); mist = Load("FilmAir"); card = Load("FilmCard"); camera = Load("FilmLens"); letters = Load("FilmTitle");
            Works = solid != null && mist != null && card != null && camera != null && letters != null && SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat) && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            if (!Works) return;
            backwards = SystemInfo.usesReversedZBuffer;
            shadows = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Shadowmap);
            turned = Mathf.Sign(GL.GetGPUProjectionMatrix(Matrix4x4.identity, true).m11);
            ModelShop.MaterialFor(Shape.Wall); // makes the noise that Grit weathers things with, _GritTex
            quad = new Mesh { name = "Film quad", hideFlags = HideFlags.HideAndDontSave };
            quad.SetVertices(new List<Vector3> { new Vector3(0, 0), new Vector3(0, 1), new Vector3(1, 1), new Vector3(1, 0) });
            quad.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            zombie = Picture(Title.Wide, Title.High, title.Zombie); survival = Picture(Title.Wide, Title.Low, title.Survival); blood = Picture(Title.SplatWide, Title.SplatHigh, title.Splat);
        }

        static Material Load(string name)
        {
            var s = Resources.Load<Shader>("ZombieSurvival/" + name);
            return s == null || !s.isSupported ? null : new Material(s) { name = name, hideFlags = HideFlags.HideAndDontSave };
        }

        static Texture2D Picture(int w, int h, Color32[] dots)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "Film picture", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(dots); t.Apply(false, true);
            return t;
        }

        static Texture2D List(int rows, TextureFormat format) => new Texture2D(Row, rows, format, false, true) { name = "Film list", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };

        /// <summary>It's over: frees everything.</summary>
        public void Free()
        {
            work.Release();
            foreach (var o in new Object[] { solid, mist, card, camera, letters, quad, zombie, survival, blood, list, sorted }) if (o != null) Object.Destroy(o);
        }

        // ---------------------------------------------------------------- from where

        static Matrix4x4 Look(Vector3 p, Vector3 r, Vector3 u, Vector3 f)
        {
            var m = Matrix4x4.identity; // the camera looks along -z, as OpenGL has it and Unity's own
            m.SetRow(0, new Vector4(r.x, r.y, r.z, -Vector3.Dot(r, p))); m.SetRow(1, new Vector4(u.x, u.y, u.z, -Vector3.Dot(u, p))); m.SetRow(2, new Vector4(-f.x, -f.y, -f.z, Vector3.Dot(f, p)));
            return m;
        }
        static Matrix4x4 Picture(float tallness, float wideness, float near, float far)
        {
            var m = new Matrix4x4();
            m.SetRow(0, new Vector4(1f / wideness, 0, 0, 0)); m.SetRow(1, new Vector4(0, 1f / tallness, 0, 0)); m.SetRow(2, new Vector4(0, 0, -(far + near) / (far - near), -2f * far * near / (far - near))); m.SetRow(3, new Vector4(0, 0, -1, 0));
            return m;
        }
        /// <summary>From a place in the world to one on the sheet of shadows and how far away it is, each from 0 to 1.</summary>
        Matrix4x4 OnSheet(Matrix4x4 sees)
        {
            var m = Matrix4x4.identity; m.m00 = m.m11 = m.m03 = m.m13 = m.m23 = 0.5f; m.m22 = backwards ? -0.5f : 0.5f;
            return m * sees;
        }

        /// <summary>The camera at one moment: where, and the directions of its picture. Tall and Wide: how far up and across it sees, a metre ahead.</summary>
        public struct Eye
        {
            public Vector3 At, Right, Up, Ahead; public float Tall, Wide;
            /// <summary>Shots are laid out for 16 by 9. On something narrower there is more to see above and below, not less at the sides.</summary>
            public Eye(Vector3 at, Vector3 right, Vector3 up, Vector3 ahead, float fov, float aspect)
            {
                At = at; Right = right; Up = up; Ahead = ahead; Tall = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 16f / 9f / aspect); Wide = Tall * aspect;
            }
            public Matrix4x4 Sees => Picture(Tall, Wide, Near, Far) * Look(At, Right, Up, Ahead);
        }

        // ---------------------------------------------------------------- lists of what there is

        void Dots(int i, Matrix4x4 m) { dots[i] = m.GetRow(0); dots[i + 1] = m.GetRow(1); dots[i + 2] = m.GetRow(2); }

        /// <summary>Everything, sorted by mesh, as numbers in a picture that the shaders read: where it is, where it was, tint and the rest. And then the cards.</summary>
        void Tell(Stage now, Stage before, Vector3 from, Vector3 ahead)
        {
            int n = now.Things.Count, models = Stage.Models; bool same = before.Things.Count == n;
            cards.Clear(); foreach (var q in now.Cards) { float far = Vector3.Dot(q.At - from, ahead); if (far > 0.05f) cards.Add((q, far)); }
            cards.Sort((x, y) => y.far.CompareTo(x.far));

            int all = n * Each + cards.Count * 3, listRows = 1, turnRows = 1; while (listRows * Row < all) listRows *= 2; while (turnRows * Row < n * (Shades + 1)) turnRows *= 2;
            if (list == null || list.height < listRows) { if (list != null) Object.Destroy(list); list = List(listRows, TextureFormat.RGBAFloat); dots = new Vector4[Row * listRows]; }
            if (sorted == null || sorted.height < turnRows) { if (sorted != null) Object.Destroy(sorted); sorted = List(turnRows, TextureFormat.RFloat); turns = new float[Row * turnRows]; }
            if (first.Length < models + 1) first = new int[models + 64];
            if (byMesh.Length < n) { byMesh = new int[n + 512]; middles = new Vector3[n + 512]; sizes = new float[n + 512]; }
            System.Array.Clear(first, 0, first.Length);
            for (int i = 0; i < n; i++) first[now.Things[i].Mesh + 1]++;
            for (int m = 1; m <= models; m++) first[m] += first[m - 1];
            for (int i = 0; i < n; i++)
            {
                var t = now.Things[i]; int k = first[t.Mesh]++; byMesh[k] = t.Mesh;
                Dots(k * Each, t.At); Dots(k * Each + 3, same && before.Things[i].Mesh == t.Mesh ? before.Things[i].At : t.At); dots[k * Each + 6] = new Vector4(t.Tint.r, t.Tint.g, t.Tint.b, t.Tint.a); dots[k * Each + 7] = t.Fx;
                Stage.Ball(t.Mesh, out var middle, out float round); middles[k] = t.At.MultiplyPoint3x4(middle);
                sizes[k] = round * Mathf.Sqrt(Mathf.Max(Mathf.Max(t.At.MultiplyVector(Vector3.right).sqrMagnitude, t.At.MultiplyVector(Vector3.up).sqrMagnitude), t.At.MultiplyVector(Vector3.forward).sqrMagnitude));
            }
            for (int i = 0; i < cards.Count; i++)
            {
                var q = cards[i].card; int k = n * Each + i * 3;
                dots[k] = new Vector4(q.At.x, q.At.y, q.At.z, q.Mode); dots[k + 1] = new Vector4(q.Wide, q.High, q.Seed, q.Soft); dots[k + 2] = new Vector4(q.Colour.r, q.Colour.g, q.Colour.b, q.Colour.a);
            }
            turnsUsed = 0;
        }

        delegate bool Seen(Vector3 middle, float size);

        /// <summary>What can be seen from somewhere, as so many of each mesh.</summary>
        void Choose(int n, Seen seen)
        {
            batches.Clear();
            for (int i = 0; i < n;)
            {
                int mesh = byMesh[i], start = turnsUsed;
                for (; i < n && byMesh[i] == mesh; i++) if (seen(middles[i], sizes[i])) turns[turnsUsed++] = i;
                if (turnsUsed > start) batches.Add((mesh, start, turnsUsed - start));
            }
        }

        void Draw(int pass)
        {
            foreach (var (mesh, start, many) in batches)
            {
                block.SetVector(from, new Vector4(start, 0f, 0f, 0f));
                work.DrawMeshInstancedProcedural(Stage.Mesh(mesh), 0, solid, pass, many, block);
            }
        }

        // ---------------------------------------------------------------- a picture

        RenderTexture Sheet(int w, int h, RenderTextureFormat format = RenderTextureFormat.ARGBHalf, int depth = 0, int smooth = 1, FilterMode filter = FilterMode.Bilinear)
        {
            var t = RenderTexture.GetTemporary(w, h, depth, format, RenderTextureReadWrite.Linear, smooth);
            t.filterMode = filter; t.wrapMode = TextureWrapMode.Clamp; sheets.Add(t);
            return t;
        }

        void Fill(RenderTexture to, Material with, int pass) { work.SetRenderTarget(to); work.DrawMesh(quad, Matrix4x4.identity, with, 0, pass); }
        static Vector4 V(Vector3 v, float w = 0f) => new Vector4(v.x, v.y, v.z, w);
        static Vector4 V(Color k, float w = 0f) => new Vector4(k.r, k.g, k.b, w);

        /// <summary>The film at t. now and before are only for it to work with. High: how many lines it's worked out at; the finished picture is as big as `to` is.</summary>
        public void Show(Film film, float t, float shutter, Stage now, Stage before, RenderTexture source, RenderTexture to, int high)
        {
            var shot = film.During(t); float aspect = source.width / (float)source.height;
            var v = film.At(shot, t - shutter, before); var then = new Eye(v.Eye, film.right, film.up, film.ahead, v.Fov, aspect);
            v = film.At(shot, t, now);
            Paint(source, to, high, v, new Eye(v.Eye, film.right, film.up, film.ahead, v.Fov, aspect), now, then, before, t, t >= Film.Dark);
        }

        void Paint(RenderTexture source, RenderTexture to, int high, View view, Eye now, Stage stage, Eye then, Stage before, float t, bool titled)
        {
            int w = Mathf.Max(16, Mathf.RoundToInt(high * (source.width / (float)source.height))), h = Mathf.Max(16, high);
            work.Clear();
            work.SetGlobalFloat(flip, turned);
            work.SetGlobalVector(size, new Vector4(w, h, t, Mathf.Round(t * 24f) % 64f));
            var picture = Sheet(w, h);
            if (titled) Write(picture, w, h, t); else picture = Street(picture, w, h, view, now, stage, then, before);

            // Bright things glow.
            var chain = new RenderTexture[6]; var last_ = picture;
            for (int i = 0; i < 6; i++)
            {
                chain[i] = Sheet(Mathf.Max(2, w >> (i + 1)), Mathf.Max(2, h >> (i + 1)));
                work.SetGlobalTexture(a, last_); work.SetGlobalVector(step, new Vector4(1f / last_.width, 1f / last_.height, i == 0 ? 1f : 0f, 0f)); Fill(chain[i], camera, 3); last_ = chain[i];
            }
            for (int i = 5; i > 0; i--) { work.SetGlobalTexture(a, chain[i]); work.SetGlobalVector(step, new Vector4(1f / chain[i].width, 1f / chain[i].height, 0.85f, 0f)); Fill(chain[i - 1], camera, 4); }
            Graphics.ExecuteCommandBuffer(work);

            camera.SetTexture(b, chain[0]);
            camera.SetVector(last, new Vector4(titled ? 1f : view.Bright * (1f - view.Black), 0.05f, 0.012f, source.height));
            Graphics.Blit(picture, to, camera, 5);
            foreach (var s in sheets) RenderTexture.ReleaseTemporary(s);
            sheets.Clear();
        }

        RenderTexture Street(RenderTexture picture, int w, int h, View v, Eye now, Stage stage, Eye then, Stage before)
        {
            int n = stage.Things.Count;
            Tell(stage, before, now.At, now.Ahead);

            // The lamps that matter most here.
            lamps.Clear(); foreach (var l in stage.Lamps) if (l.Power > 0.003f && (l.At - now.At).magnitude - l.Reach < 95f) lamps.Add(l);
            float Matters(Stage.Lamp l) => l.Power * l.Reach / ((l.At - now.At).magnitude + 6f);
            lamps.Sort((x, y) => Matters(y).CompareTo(Matters(x)));
            int lit = Mathf.Min(lamps.Count, Lit), cast = 0; bool dusty = false;

            // What stands in their light.
            var sheet = shadows ? Sheet(Shade * 2, Shade * 2, RenderTextureFormat.Shadowmap, 24) : null;
            work.SetGlobalTexture(things, list); work.SetGlobalTexture(order, sorted); work.SetGlobalVector(rows, new Vector4(list.height, sorted.height, 0f, 0f));
            if (shadows) { work.SetRenderTarget(sheet); work.ClearRenderTarget(true, false, Color.clear); }
            for (int i = 0; i < Lit; i++) at[i] = way[i] = colour[i] = more[i] = Vector4.zero;
            for (int i = 0; i < lit; i++)
            {
                var l = lamps[i]; int which = -1; var f = l.Way.normalized;
                if (shadows && l.Shadow && l.Wide > 0f && cast < Shades)
                {
                    which = cast++; float angle = Mathf.Min(l.Wide + 4f, 140f) * 0.5f * Mathf.Deg2Rad, tall = Mathf.Tan(angle), sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                    Vector3 r = Vector3.Cross(Mathf.Abs(f.y) > 0.95f ? Vector3.forward : Vector3.up, f).normalized, u = Vector3.Cross(f, r);
                    Matrix4x4 from = Look(l.At, r, u, f), onto = Picture(tall, tall, l.Near, l.Reach + 1f); lampSees[which] = OnSheet(onto * from);
                    work.SetViewport(new Rect(which % 2 * Shade, which / 2 * Shade, Shade, Shade)); work.SetGlobalMatrix(see, GL.GetGPUProjectionMatrix(onto, true) * from);
                    Choose(n, (middle, round) =>
                    {
                        var d = middle - l.At; float far = d.magnitude; if (far > l.Reach + round || round > 12f && round > l.Reach) return false;
                        float along = Vector3.Dot(d, f), side = Mathf.Sqrt(Mathf.Max(far * far - along * along, 0f)); return side * cos - along * sin < round;
                    });
                    Draw(2);
                }
                dusty |= l.Air > 0f;
                at[i] = V(l.At, l.Reach); way[i] = V(f, Mathf.Cos(l.Wide * 0.5f * Mathf.Deg2Rad)); colour[i] = V(l.Colour * l.Power, Mathf.Cos(l.Wide * l.Core * 0.5f * Mathf.Deg2Rad)); more[i] = new Vector4(l.Air, which, l.Wide > 0f ? 1f : 0f, 0f);
            }
            work.SetGlobalVectorArray(lampAt, at); work.SetGlobalVectorArray(lampWay, way); work.SetGlobalVectorArray(lampColour, colour); work.SetGlobalVectorArray(lampMore, more); work.SetGlobalMatrixArray(lampSee, lampSees);
            work.SetGlobalVector(lampCount, new Vector4(lit, backwards ? 1f : -1f, 1f / Shade, 0f)); if (shadows) work.SetGlobalTexture(shade, sheet);

            work.SetGlobalMatrix(see, GL.GetGPUProjectionMatrix(Picture(now.Tall, now.Wide, Near, Far), true) * Look(now.At, now.Right, now.Up, now.Ahead));
            work.SetGlobalMatrix(was, then.Sees);
            work.SetGlobalVector(eye, V(now.At)); work.SetGlobalVector(right, V(now.Right)); work.SetGlobalVector(up, V(now.Up)); work.SetGlobalVector(ahead, V(now.Ahead));
            work.SetGlobalVector(right0, V(then.Right)); work.SetGlobalVector(up0, V(then.Up)); work.SetGlobalVector(ahead0, V(then.Ahead)); work.SetGlobalVector(lens, new Vector4(now.Wide, now.Tall, then.Wide, then.Tall));
            work.SetGlobalVector(fog, V(v.Fog, v.Thick)); work.SetGlobalVector(sky, V(v.Sky, v.Night)); work.SetGlobalVector(below, V(v.Below)); work.SetGlobalVector(moon, V(v.Moon)); work.SetGlobalVector(air, new Vector4(v.Air, 0.07f, v.Focus, v.Blur));

            // Everything there is, and then again: how it moves, and how far away it is.
            float nx = Mathf.Sqrt(1f + now.Wide * now.Wide), ny = Mathf.Sqrt(1f + now.Tall * now.Tall);
            Choose(n, (middle, round) =>
            {
                var d = middle - now.At; float z = Vector3.Dot(d, now.Ahead), x = Mathf.Abs(Vector3.Dot(d, now.Right)), y = Mathf.Abs(Vector3.Dot(d, now.Up)), dim = Mathf.Max(0f, z - round) * v.Thick;
                return z > -round && x - z * now.Wide < round * nx && y - z * now.Tall < round * ny && dim * dim < 5.5f; // the rest is behind us, beside us, or lost in the dark
            });
            var full = Sheet(w, h, RenderTextureFormat.ARGBHalf, 24, 4); var shapes = Sheet(w, h, RenderTextureFormat.ARGBHalf, 24, 1, FilterMode.Point);
            work.SetRenderTarget(full); work.ClearRenderTarget(true, true, Color.black); work.DrawMesh(quad, Matrix4x4.identity, solid, 0, 3); Draw(0);
            work.SetRenderTarget(shapes); work.ClearRenderTarget(true, true, Color.clear); work.DrawMesh(quad, Matrix4x4.identity, solid, 0, 4); Draw(1);
            list.SetPixelData(dots, 0); list.Apply(false); sorted.SetPixelData(turns, 0); sorted.Apply(false); // before any of the work is done
            work.SetGlobalTexture(shape, shapes);

            // Light in the air.
            if (dusty && v.Air > 0f)
            {
                RenderTexture one = Sheet((w + 1) / 2, (h + 1) / 2), two = Sheet((w + 1) / 2, (h + 1) / 2);
                Fill(one, mist, 0);
                work.SetGlobalTexture(a, one); work.SetGlobalVector(step, new Vector4(1f / one.width, 0f, 0f, 0f)); Fill(two, mist, 1);
                work.SetGlobalTexture(a, two); work.SetGlobalVector(step, new Vector4(0f, 1f / one.height, 0f, 0f)); Fill(one, mist, 1);
                work.SetGlobalTexture(b, one);
            }
            else work.SetGlobalTexture(b, Texture2D.blackTexture);
            work.SetGlobalTexture(a, full); Fill(picture, mist, 2);

            if (cards.Count > 0) { block.SetVector(from, new Vector4(n * Each, 0f, 0f, 0f)); work.DrawMeshInstancedProcedural(quad, 0, card, 0, cards.Count, block); }

            // What isn't in focus is soft; what moved is smeared.
            var spare = Sheet(w, h);
            if (v.Blur > 0.02f) { work.SetGlobalTexture(a, picture); Fill(spare, camera, 2); (picture, spare) = (spare, picture); }
            int tw = (w + Tile - 1) / Tile, th = (h + Tile - 1) / Tile; var near = shapes; var tiles = new[] { Sheet(tw, h, RenderTextureFormat.ARGBHalf, 0, 1, FilterMode.Point), Sheet(tw, th, RenderTextureFormat.ARGBHalf, 0, 1, FilterMode.Point), Sheet(tw, th), Sheet(tw, th) };
            for (int i = 0; i < 4; i++) { work.SetGlobalTexture(c, near); work.SetGlobalVector(step, i == 0 ? new Vector4(1f / w, 0f, Tile, 0f) : i == 1 ? new Vector4(0f, 1f / h, Tile, 0f) : i == 2 ? new Vector4(1f / tw, 0f, 3f, 0f) : new Vector4(0f, 1f / th, 3f, 0f)); Fill(tiles[i], camera, 0); near = tiles[i]; }
            work.SetGlobalTexture(a, picture); work.SetGlobalTexture(c, near); Fill(spare, camera, 1);
            return spare;
        }

        void Write(RenderTexture to, int w, int h, float t)
        {
            words.Fly(flying, t - Film.Survival);
            letters.SetTexture(word, zombie); letters.SetTexture(second, survival); letters.SetTexture(splat, blood); letters.SetVectorArray(runs, words.Runs); letters.SetVectorArray(sparks, flying);
            letters.SetVector(title, new Vector4(t - Film.Zombie, t - Film.Survival, Film.End, w / (float)h));
            Fill(to, letters, 0);
        }
    }
}
