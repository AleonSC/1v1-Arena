using System.Collections.Generic;
using System.Globalization;
using Skate.Sim;
using UnityEngine;

namespace Skate
{
    /// <summary>
    /// The picture, on every machine, from a Race. Each map and the light on it were made in Blender (Art/ThinIce); this
    /// puts skaters on the ice, keeps the cameras behind them, and lets the thin ice break.
    /// </summary>
    public sealed class SkateView
    {
        static readonly Color Warm = new Color(1f, 0.60f, 0.26f), Red = new Color(1f, 0.13f, 0.05f), Gold = new Color(1f, 0.72f, 0.25f), Frost = new Color(0.55f, 0.85f, 1f);

        sealed class Lantern { public Transform At; public Vector3 Stands, Going, Turning; public Quaternion Turn; public float S, X; public bool Hit, Lies; public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock(); public Renderer[] Looks; }
        sealed class Floe { public Transform At; public Vector3 Rest; public Quaternion Turn; public float Phase, Tip; }
        sealed class Hole { public Transform Root; public readonly List<Floe> Floes = new List<Floe>(); public float Age; }

        /// <summary>One player's own camera, right behind them.</summary>
        sealed class Eye
        {
            public Camera Cam; public PostFx Fx; public int Who;
            public float X, Roll, Fast, Won, Burst;
        }

        readonly Transform root;
        readonly Eye[] eyes = new Eye[2];
        readonly SkaterModel[] models = new SkaterModel[2];
        readonly SkaterPose[] poses = new SkaterPose[2];
        readonly SkateScarf[] scarves = new SkateScarf[2];
        readonly SkateFx fx;
        readonly SkateFolk folk;
        readonly Quads halos, flakes;
        readonly List<(Transform turns, float speed)> sails = new List<(Transform, float)>();
        readonly List<Lantern> lanterns = new List<Lantern>();
        readonly Hole[] holes = new Hole[Course.Patches];
        readonly Vector4[] patches = new Vector4[Course.Patches], broken = new Vector4[Course.Patches], feet = new Vector4[4];
        static readonly int patchId = Shader.PropertyToID("_SkatePatch"), brokenId = Shader.PropertyToID("_SkateBroken"), feetId = Shader.PropertyToID("_SkateFeet"), moodId = Shader.PropertyToID("_SkateMood");
        readonly float[] viewers = new float[2], spray = new float[2], trail = new float[2];
        readonly Mesh dome;
        float time, start = 9f, cheer;
        int laid = -1;
        bool live, off;

        public static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public SkateView(Transform root, Race race)
        {
            this.root = root;
            SkateLook.Prepare(race.Course);
            var mood = SkateLook.Mood;
            Make.Atmosphere(new Color(0.42f, 0.36f, 0.42f), mood.Back, new Color(0.3f, 0.3f, 0.36f), mood.Back, 0f); // only for what Unity lights itself, which is nothing much

            var places = new Dictionary<string, List<string[]>>();
            var file = SkateLook.Places;
            if (file == null) Debug.LogError("Missing: Resources/ThinIce/" + race.Course.Folder + "/Places");
            else
                foreach (var line in file.text.Split('\n'))
                {
                    var words = line.Trim().Split(' ');
                    if (words.Length < 2) continue;
                    if (!places.TryGetValue(words[0], out var all)) places[words[0]] = all = new List<string[]>();
                    all.Add(words);
                }
            List<string[]> Of(string kind) => places.TryGetValue(kind, out var all) ? all : new List<string[]>();

            SkateLook.Put("Canal", root);
            dome = Dome();
            var sky = new GameObject("Sky");
            sky.transform.SetParent(root, false);
            sky.AddComponent<MeshFilter>().sharedMesh = dome;
            var r = sky.AddComponent<MeshRenderer>();
            r.sharedMaterial = SkateLook.Sky;
            SkateLook.Plain(r);

            // The glow round every lamp and bulb, and what the ice mirrors of it.
            var lamps = Of("lamp"); var bulbs = Of("bulb");
            halos = new Quads(root, "Halos", Mathf.Max(1, lamps.Count + bulbs.Count), SkateLook.Fx(1), SkateLook.Fx(1, true));
            halos.Begin();
            foreach (var l in lamps) { float k = Number(l[4]); halos.Dot(new Vector3(Number(l[1]), Number(l[2]), Number(l[3])), 1.15f * Mathf.Sqrt(k), Clear(Warm, 0.72f * k * mood.Lamps), Quads.Glow); }
            foreach (var b in bulbs) halos.Dot(new Vector3(Number(b[1]), Number(b[2]), Number(b[3])), 0.17f, Clear(new Color(Number(b[4]), Number(b[5]), Number(b[6])), 0.85f * mood.Lamps), Quads.Glow);
            halos.End();

            flakes = new Quads(root, "Snow", mood.Flakes, SkateLook.Fx(2));
            flakes.Begin();
            for (int i = 0; i < mood.Flakes; i++) flakes.Dot(new Vector3(Random.value, Random.value, Random.value), Random.Range(0.007f, 0.019f), new Color(0.55f, 0.57f, 0.62f, 0.75f), Random.value);
            flakes.End();

            foreach (var w in Of("sails"))
            {
                var holder = new GameObject("Mill").transform;
                holder.SetParent(root, false);
                holder.localPosition = new Vector3(Number(w[1]), Number(w[2]), Number(w[3]));
                holder.localRotation = Quaternion.Euler(0f, Number(w[4]), 0f);
                holder.localScale = Vector3.one * Number(w[6]);
                var block = new MaterialPropertyBlock();
                var turns = SkateLook.Put("Sails", holder);
                turns.localRotation = Quaternion.Euler(0f, 0f, Number(w[5]) * 360f);
                sails.Add((turns, 14f + 5f * sails.Count % 11));
            }
            folk = new SkateFolk(Of("folk"));
            fx = new SkateFx(root);

            for (int p = 0; p < 2; p++)
            {
                models[p] = new SkaterModel(p, root, Suit(p));
                poses[p] = new SkaterPose(models[p].From);
                scarves[p] = new SkateScarf(root, Suit(p));
                if (!GameManager.ViewportFor(p).HasValue) continue;
                var cam = Make.Cam(root, "Camera " + (p + 1), mood.Back);
                cam.nearClipPlane = 0.12f; cam.farClipPlane = 1500f;
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                var post = cam.GetComponent<PostFx>();
                // Bloom counts in whichever numbers the project keeps its light in: half as bright is 0.5 in one and 0.74 in the other.
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) post.Set(0.75f * mood.Bloom, mood.BloomFrom, mood.Corners, 1.1f, 0.18f);
                else post.Set(0.42f * mood.Bloom, mood.BloomFrom + 0.09f, mood.Corners, 1.1f, 0.18f);
                eyes[p] = new Eye { Cam = cam, Fx = post, Who = p, X = race.S[p].X };
            }
            Lay(race);
        }

        /// <summary>The players' colours, a little deeper: wool, not light.</summary>
        static Color Suit(int p) => Color.Lerp(Make.PlayerColors[p], p == 0 ? new Color(0.78f, 0.05f, 0.04f) : new Color(0.03f, 0.22f, 0.72f), 0.55f);
        static Color Clear(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 0f);

        public void Destroy()
        {
            fx.Destroy(); halos.Destroy(); flakes.Destroy();
            foreach (var s in scarves) s.Destroy();
            if (dome != null) Object.Destroy(dome);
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
            return new Mesh { name = "Sky", hideFlags = HideFlags.DontSave, vertices = v, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 4000f) };
        }

        // ---------------------------------------------------------------- thin ice

        /// <summary>Marks the thin ice, which the joiner only knows once the host has said which race it is.</summary>
        void Lay(Race race)
        {
            laid = race.Seed;
            foreach (var l in lanterns) if (l.At != null) Object.Destroy(l.At.gameObject);
            lanterns.Clear();
            for (int i = 0; i < race.Ice.Length; i++)
            {
                var p = race.Ice[i];
                patches[i] = new Vector4(p.S, p.X, p.Long, p.Wide);
                broken[i] = new Vector4(-1f, 0f, 0f, 0f);
                if (holes[i] != null) Object.Destroy(holes[i].Root.gameObject);
                holes[i] = null;
                for (int side = -1; side <= 1; side += 2)
                {
                    float s = p.S - p.Long * 0.9f, x = Mathf.Clamp(p.X + side * (p.Wide * 0.72f + 0.12f), -4.75f, 4.75f);
                    var l = new Lantern { S = s, X = x };
                    l.Stands = SkateLook.World(s, x, 0f, out l.Turn);
                    l.Turn *= Quaternion.Euler(0f, 40f * side + 13f * i, 0f);
                    l.At = SkateLook.Put("Lantern", root);
                    l.At.localPosition = l.Stands; l.At.localRotation = l.Turn;
                    l.Looks = l.At.GetComponentsInChildren<Renderer>();
                    SkateLook.Place(l.Block, Color.white, s, x);
                    foreach (var r in l.Looks) r.SetPropertyBlock(l.Block);
                    lanterns.Add(l);
                }
            }
        }

        void Break(Race race, int i, bool sudden)
        {
            var p = race.Ice[i];
            var hole = new Hole { Root = new GameObject("Hole " + i).transform };
            hole.Root.SetParent(root, false);
            hole.Root.localPosition = SkateLook.World(p.S, p.X, 0f, out var turn);
            hole.Root.localRotation = turn;
            var block = new MaterialPropertyBlock();
            SkateLook.Place(block, Color.white, p.S, p.X);
            var shards = SkateLook.Put("Floes", hole.Root, (r, part) =>
            {
                r.SetPropertyBlock(block);
                // Each shard's own middle is where it was in the model: a hinge of its own lets it tip.
                var hinge = new GameObject(part).transform;
                hinge.SetParent(hole.Root, false);
                float a = part.Length > 1 ? (part[1] - '0') * Mathf.PI / 4f : 0f;
                hole.Floes.Add(new Floe { At = hinge, Phase = a * 3f, Tip = Random.Range(3f, 11f) });
            });
            var pieces = shards.GetComponentsInChildren<Renderer>();
            for (int k = 0; k < pieces.Length && k < hole.Floes.Count; k++)
            {
                var f = hole.Floes[k];
                f.Rest = new Vector3(Spots[k % Spots.Length].x * p.Wide * 0.92f, 0f, Spots[k % Spots.Length].y * p.Long * 0.92f);
                f.Turn = Quaternion.identity;
                f.At.localPosition = f.Rest;
                pieces[k].transform.SetParent(f.At, true);
                pieces[k].transform.localPosition = Vector3.zero;
                f.At.localScale = new Vector3(p.Wide * 0.8f, 1.1f, p.Long * 0.8f);
            }
            hole.Age = sudden ? 0f : 20f;
            holes[i] = hole;
        }

        /// <summary>Where the shards fit, on a hole one metre round: export.py prints these.</summary>
        static readonly Vector2[] Spots =
        {
            new Vector2(-0.619f, -0.267f), new Vector2(-0.270f, -0.654f), new Vector2(0.248f, -0.611f), new Vector2(0.616f, -0.176f),
            new Vector2(0.589f, 0.309f), new Vector2(0.261f, 0.660f), new Vector2(-0.272f, 0.638f), new Vector2(-0.660f, 0.314f),
        };

        // ---------------------------------------------------------------- things that happen

        public void React(Runner run, Moment m)
        {
            var race = run.Race;
            ref var s = ref race.S[m.Who];
            Vector3 here = SkateLook.World(m.At.x, m.At.y, 0f, out var turn), way = turn * Vector3.forward;
            switch (m.Kind)
            {
                case Happening.Push:
                {
                    var g = (Grade)m.What;
                    float strength = g == Grade.Perfect ? 1f : g == Grade.Good || g == Grade.Start ? 0.7f : 0.35f, side = m.Foot == 0 ? -1f : 1f;
                    Vector3 foot = Foot(m.Who, m.Foot), out_ = turn * Vector3.right * side;
                    fx.Chips(foot, out_ - way * 0.4f, strength);
                    if (g == Grade.Perfect) fx.Shine(foot, way, side, Color.Lerp(Gold, Make.PlayerColors[m.Who], 0.15f), s.Flow / (float)Rules.MostFlow);
                    break;
                }
                case Happening.Burst:
                    for (int f = 0; f < 2; f++)
                    {
                        fx.Shine(Foot(m.Who, f), way, f == 0 ? -1f : 1f, Color.Lerp(Frost, Make.PlayerColors[m.Who], 0.35f), 1f);
                        fx.Chips(Foot(m.Who, f), turn * Vector3.right * (f == 0 ? -1f : 1f) - way * 0.8f, 1f);
                    }
                    fx.Powder(here, way * s.V * 0.3f, 2.4f);
                    Jolt(m.Who, 0.14f);
                    break;
                case Happening.Wrong: fx.Powder(here, way * s.V, 0.8f); Jolt(m.Who, 0.12f); break;
                case Happening.Crack:
                    fx.Splash(here, way * Mathf.Max(3f, s.V));
                    Jolt(m.Who, 0.4f);
                    break;
                case Happening.Bump: fx.Powder((here + Foot(1 - m.Who, 0)) / 2f + Vector3.up * 0.3f, way * s.V * 0.5f, 0.6f); Jolt(0, 0.18f); Jolt(1, 0.18f); break;
                case Happening.Snow: fx.Powder(here + turn * Vector3.right * Mathf.Sign(m.At.y) * 0.3f, way * s.V, 2.2f); Jolt(m.Who, 0.1f); break;
                case Happening.Finish:
                    if (race.Winner == m.Who || race.Winner < 0)
                    {
                        cheer = 1f;
                        for (int side = -1; side <= 1; side += 2) fx.Confetti(SkateLook.World(Course.Length + 0.5f, side * 4.6f, 1.2f));
                    }
                    break;
            }
        }

        void Jolt(int who, float much) { if (eyes[who] != null) Fx.Shake(eyes[who].Cam, much); }

        Vector3 Foot(int who, int foot) { var p = models[who].Root.TransformPoint(poses[who].Blade[foot]); p.y = 0.01f; return p; }

        // ---------------------------------------------------------------- every frame

        /// <summary>soon: the countdown is running, or the race is.</summary>
        public void Update(Runner run, bool soon, bool racing, float dt)
        {
            var race = run.Race;
            time += dt;
            if (race.Seed != laid) Lay(race);
            if (soon && !live) { live = true; start = 0f; }
            if (live) start += dt;
            off |= racing;
            for (int i = 0; i < holes.Length; i++) if ((race.Broken >> i & 1) != 0 && holes[i] == null) Break(race, i, true);

            fx.Begin();
            for (int p = 0; p < 2; p++) Skater(run, p, dt);
            Shader.SetGlobalVectorArray(feetId, feet);
            Lanterns(run, dt);
            Holes(dt);
            foreach (var (turns, speed) in sails) turns.localRotation *= Quaternion.Euler(0f, 0f, speed * dt);

            int seen = 0;
            Vector2 a = run.At(0), b = run.At(1);
            for (int p = 0; p < 2; p++) if (eyes[p] != null) { viewers[seen++] = p == 0 ? a.x : b.x; Follow(eyes[p], run, dt); }
            cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.12f);
            folk.Draw(viewers, seen, a, b, cheer);
            fx.End(dt);
            // Lamps breathe, just a little.
            Shader.SetGlobalVector(moodId, new Vector4(1f + 0.012f * Mathf.Sin(time * 1.7f) + 0.01f * Mathf.Sin(time * 4.3f), 0f, 0f, 0f));
        }

        void Skater(Runner run, int p, float dt)
        {
            var race = run.Race;
            ref var s = ref race.S[p];
            Vector2 at = run.At(p);
            var where = SkateLook.World(at.x, at.y, 0f, out var turn);
            float drift = s.V > 0.5f ? Mathf.Atan2(s.Side, s.V) * Mathf.Rad2Deg * 0.7f : 0f;
            models[p].Root.localPosition = where;
            models[p].Root.localRotation = turn * Quaternion.Euler(0f, drift, 0f);
            float set = off ? 2f : live ? Mathf.Clamp01((start - 1.2f) / 1.4f) : 0f;
            var pose = poses[p];
            pose.Update(s, set, race.Winner < 0 ? -1 : race.Winner == p ? 0 : 1, dt);
            models[p].Show(pose, at.x, at.y);

            Vector3 going = turn * new Vector3(s.Side, 0f, s.V);
            var chest = models[p].Root.localRotation * pose.Turn[(int)Bone.Chest];
            Vector3 neck = models[p].Root.TransformPoint(pose.At[(int)Bone.Neck]);
            scarves[p].Update(neck + chest * new Vector3(0f, 0.03f, -0.075f), chest * Vector3.back, chest * Vector3.right, going, at.x, at.y, dt);

            for (int f = 0; f < 2; f++)
            {
                var foot = models[p].Root.TransformPoint(pose.Blade[f]);
                feet[p * 2 + f] = new Vector4(foot.x, foot.z, Mathf.Max(0f, foot.y), 0.85f);
                // Whichever foot pushes cuts deeper.
                fx.Blade(p * 2 + f, new Vector3(foot.x, 0f, foot.z), models[p].Root.localRotation * pose.Way[f], pose.Down[f] && s.V > 0.3f, f == s.Foot && s.Glide < 0.4f ? 1f : 0.35f, s.Sprints && !s.Done ? Color.Lerp(Frost, Make.PlayerColors[p], 0.15f) : (Color?)null);
            }
            // A sprint leaves light and powder hanging behind it.
            if (s.Sprints && !s.Done)
            {
                trail[p] += dt;
                var glow = Color.Lerp(Frost, Make.PlayerColors[p], 0.4f);
                for (int f = 0; f < 2; f++) fx.Glow(models[p].Root.TransformPoint(pose.Blade[f]) + Vector3.up * 0.03f, 0.55f, glow, 0.5f);
                for (; trail[p] > 0.022f; trail[p] -= 0.022f) fx.Trail(where - turn * Vector3.forward * Random.Range(0.1f, 0.5f), going, glow);
            }
            // Snow flies while they plough through it, and when they brake behind the line.
            spray[p] += dt;
            bool brake = s.Done && s.V > 2f && s.Finished + 0.6f < race.Time;
            if ((s.InSnow && s.V > 3f || brake) && spray[p] > 0.05f)
            {
                spray[p] = 0f;
                fx.Powder(where + turn * Vector3.right * (brake ? 0f : Mathf.Sign(at.y) * 0.3f) + Vector3.up * 0.06f, going * (brake ? 1f : 0.7f), brake ? 0.35f : 0.6f);
            }
        }

        void Lanterns(Runner run, float dt)
        {
            foreach (var l in lanterns)
            {
                float near = 0f;
                for (int p = 0; p < 2; p++)
                {
                    Vector2 at = run.At(p);
                    near = Mathf.Max(near, 1f - Mathf.Abs(l.S - at.x) / 140f);
                    ref var s = ref run.Race.S[p];
                    if (l.Hit || s.V < 1f || Mathf.Abs(at.x - l.S) > 0.4f || Mathf.Abs(at.y - l.X) > 0.42f) continue;
                    l.Hit = true;
                    var turn = models[p].Root.localRotation;
                    l.Going = turn * new Vector3((l.X >= at.y ? 1f : -1f) * Random.Range(1f, 2.4f), Random.Range(1.6f, 2.8f), s.V * Random.Range(0.5f, 0.8f));
                    l.Turning = Random.onUnitSphere * Random.Range(300f, 700f);
                    fx.Sparks(l.Stands + Vector3.up * 0.3f, Red, 12, 2f);
                }
                if (l.Hit && !l.Lies)
                {
                    var at = l.At.localPosition + l.Going * dt;
                    l.Going += Vector3.down * 9.8f * dt;
                    l.At.localRotation = Quaternion.Euler(l.Turning * dt) * l.At.localRotation;
                    if (at.y < 0.09f && l.Going.y < 0f)
                    {
                        at.y = 0.09f;
                        l.Going = new Vector3(l.Going.x * 0.72f, -l.Going.y * 0.35f, l.Going.z * 0.72f);
                        l.Turning *= 0.6f;
                        if (l.Going.sqrMagnitude < 0.15f) l.Lies = true;
                    }
                    l.At.localPosition = at;
                }
                if (near <= 0f) continue;
                // They wink, so that they can't be taken for a string of bulbs.
                float wink = 0.72f + 0.28f * Mathf.Sin(time * 6f + l.S), k = Mathf.Clamp01(near * 1.6f) * (l.Lies ? 0.3f : 1f);
                var lit = l.At.TransformPoint(new Vector3(0f, 0.21f, 0f));
                fx.Glow(lit, 0.85f, Red, 0.95f * wink * k);
                if (!l.Hit) fx.Glow(new Vector3(lit.x, 0.02f, lit.z), 0.6f, Red, 0.22f * wink * k);
            }
        }

        void Holes(float dt)
        {
            for (int i = 0; i < holes.Length; i++)
            {
                var h = holes[i];
                if (h == null) continue;
                h.Age += dt;
                broken[i] = new Vector4(h.Age, 0f, 0f, 0f);
                float shock = Mathf.Exp(-h.Age * 1.6f);
                foreach (var f in h.Floes)
                {
                    float a = Mathf.Sin(h.Age * 5.5f + f.Phase), b = Mathf.Cos(h.Age * 4.3f + f.Phase * 1.7f), drift = 1f + 0.10f * (1f - Mathf.Exp(-h.Age));
                    f.At.localPosition = new Vector3(f.Rest.x * drift, -0.035f + a * (0.012f + 0.09f * shock) - 0.10f * shock, f.Rest.z * drift);
                    f.At.localRotation = Quaternion.Euler(b * (1.5f + 24f * shock) + f.Tip * 0.4f, 12f * Mathf.Sin(f.Phase) * (1f - shock), a * (1.5f + 20f * shock) - f.Tip * 0.4f);
                }
            }
            Shader.SetGlobalVectorArray(patchId, patches);
            Shader.SetGlobalVectorArray(brokenId, broken);
        }

        // ---------------------------------------------------------------- cameras

        /// <summary>Behind the skater and a little above, looking up the canal to where they'll be.</summary>
        void Follow(Eye eye, Runner run, float dt)
        {
            var race = run.Race;
            ref var s = ref race.S[eye.Who];
            Vector2 at = run.At(eye.Who);
            float ease(float speed) => 1f - Mathf.Exp(-speed * dt);
            float fast = Mathf.Clamp01((s.V - 4f) / 12f);
            eye.Fast = Mathf.Lerp(eye.Fast, fast, ease(1.8f));
            eye.X = Mathf.Lerp(eye.X, at.y, ease(5f));
            eye.Roll = Mathf.Lerp(eye.Roll, -race.Course.Bend(at.x + 3f) * s.V * s.V * 0.9f - poses[eye.Who].Sway * 3.2f * (s.Done ? 0f : 1f), ease(4f));

            float far = Mathf.Lerp(4.2f, 4.6f, eye.Fast), high = Mathf.Lerp(1.85f, 1.75f, eye.Fast);
            Vector3 from = SkateLook.World(at.x - far, eye.X * 0.8f, high), to = SkateLook.World(at.x + 7f, eye.X * 0.62f, 0.95f);
            var look = Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, 0f, eye.Roll);
            // A sprint pulls away from the camera for a moment.
            eye.Burst = Mathf.Lerp(eye.Burst, s.Sprints && !s.Done ? 1f : 0f, ease(s.Sprints ? 7f : 2.2f));
            from -= look * Vector3.forward * (0.55f * eye.Burst);
            float wide = 58f + 13f * eye.Fast + 9f * eye.Burst;

            // The way in: from in front of them, round to their back.
            float t = live ? Mathf.Clamp01(start / 2.6f) : 0f;
            if (t < 1f && !off)
            {
                float k = t * t * (3f - 2f * t), turn = Mathf.Lerp(eye.Who == 0 ? -152f : 152f, 0f, k) + 5f * Mathf.Sin(time * 0.35f) * (1f - k);
                Vector3 middle = SkateLook.World(at.x, Mathf.Lerp(0f, eye.X * 0.8f, k), 0f, out var way);
                Vector3 ring = middle + way * Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, Mathf.Lerp(1.25f, high, k), -Mathf.Lerp(4.6f, far, k));
                var aim = Vector3.Lerp(middle + Vector3.up * 1.05f, to, k * k);
                from = ring; look = Quaternion.LookRotation(aim - from);
                wide = Mathf.Lerp(46f, wide, k);
            }
            // And after the finish round to their face.
            if (s.Done && race.Winner >= 0)
            {
                eye.Won += dt;
                float k = Mathf.SmoothStep(0f, 1f, (eye.Won - 0.35f) / 2.4f);
                Vector3 middle = SkateLook.World(at.x, at.y, 0f, out var way);
                Vector3 ring = middle + way * Quaternion.Euler(0f, (eye.Who == 0 ? -1f : 1f) * 150f * k, 0f) * new Vector3(0f, Mathf.Lerp(high, 1.35f, k), -Mathf.Lerp(far, 3.4f, k));
                var aim = Vector3.Lerp(to, middle + Vector3.up * 1.15f, Mathf.Clamp01(k * 1.8f));
                from = ring; look = Quaternion.LookRotation(aim - from);
                wide = Mathf.Lerp(wide, 50f, k);
            }
            // Fx.Shake moves the camera from wherever it is put.
            eye.Cam.transform.localPosition = from;
            eye.Cam.transform.localRotation = look;
            // A tall, narrow window still sees both banks.
            float shape = eye.Cam.pixelHeight > 0 ? (float)eye.Cam.pixelWidth / eye.Cam.pixelHeight : 1.78f;
            float narrow = 2f * Mathf.Atan(Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * Mathf.Min(1.45f, Mathf.Max(1f, 1.25f / Mathf.Max(0.3f, shape)))) * Mathf.Rad2Deg;
            eye.Cam.fieldOfView = narrow;
            eye.Fx.Rush = Mathf.Clamp01(Mathf.Clamp01(eye.Fast - 0.55f) * 0.9f + 0.55f * eye.Burst) * (s.Done ? 0f : 1f);
        }
    }
}
