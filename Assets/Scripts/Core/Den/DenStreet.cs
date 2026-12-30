using System;
using System.Collections.Generic;
using System.Globalization;
using Den.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Den
{
    /// <summary>
    /// The neighbourhood outside: houses, trees and whoever goes by. It has a camera of its own that stands where the room's does and draws only what the doors and windows show, to a picture
    /// that they look out on (Outside in Den.cginc). The models and where they stand come from Art/Den/street.py, and what moves from Sim/Traffic.cs. Nobody gets to walk there.
    /// </summary>
    public sealed class DenStreet
    {
        /// <summary>Nothing else is on this layer, and no other camera of the room's looks at it.</summary>
        public const int Layer = 29;
        const int Lamps = 16, Cars = 8, Folk = 10; // as many as Street.cginc has room for

        /// <summary>One thing out there. The street's shader gets to know it by these four.</summary>
        sealed class Thing
        {
            public readonly Renderer Look;
            readonly Transform at;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            static readonly int tint = Shader.PropertyToID("_Tint"), trim = Shader.PropertyToID("_Trim"), of = Shader.PropertyToID("_Of"), walk = Shader.PropertyToID("_Walk");

            public Thing(Transform under, string name, Mesh mesh, Material made)
            {
                var go = new GameObject(name) { layer = Layer };
                at = go.transform;
                at.SetParent(under, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                Look = go.AddComponent<MeshRenderer>();
                Look.sharedMaterial = made;
                Look.lightProbeUsage = LightProbeUsage.Off;
                Look.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Look.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                Look.shadowCastingMode = ShadowCastingMode.Off;
                Look.receiveShadows = false;
            }

            public void Put(Vector3 to, Quaternion turn, float size) { at.SetLocalPositionAndRotation(to, turn); at.localScale = Vector3.one * size; }

            public void Paint(Color main, Color second, Vector4 what, Vector4 how)
            {
                block.SetColor(tint, main); block.SetColor(trim, second); block.SetVector(of, what); block.SetVector(walk, how);
                Look.SetPropertyBlock(block);
            }
        }

        readonly GameObject root;
        readonly Camera eye;
        readonly Material solid, leafy, sky;
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly Dictionary<string, List<Thing>> movers = new Dictionary<string, List<Thing>>(); // as many of each model as there have ever been at once
        readonly Dictionary<string, int> used = new Dictionary<string, int>();
        readonly List<Renderer> yard = new List<Renderer>(); // the yard's own fence and tree, for whoever sees them from outside
        readonly List<Vector3> lamps = new List<Vector3>();
        readonly List<Vector4> parked = new List<Vector4>();
        readonly List<Renderer> panes = new List<Renderer>(); // the bedroom's windows
        readonly List<Traffic.Mover> now = new List<Traffic.Mover>();
        readonly double began = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 - Time.realtimeSinceStartupAsDouble; // everybody's clock says much the same, so they see the same cars

        static readonly int view = Shader.PropertyToID("_StreetView"), sees = Shader.PropertyToID("_StreetSees"), from = Shader.PropertyToID("_StreetEye"), edge = Shader.PropertyToID("_StreetEdge");
        static readonly int lampsAt = Shader.PropertyToID("_StreetLamps"), carsAt = Shader.PropertyToID("_StreetCars"), carsHow = Shader.PropertyToID("_StreetSizes"), folkAt = Shader.PropertyToID("_StreetFolk");

        public DenStreet(Transform under)
        {
            root = new GameObject("Street");
            root.transform.SetParent(under, false);
            var shader = Resources.Load<Shader>("Den/Street");
            solid = new Material(shader) { name = "Street", enableInstancing = true, hideFlags = HideFlags.DontUnloadUnusedAsset };
            leafy = new Material(solid) { name = "Leaves", enableInstancing = true, hideFlags = HideFlags.DontUnloadUnusedAsset };
            leafy.SetFloat("_Sides", 0f);
            sky = new Material(Resources.Load<Shader>("Den/StreetSky")) { name = "Street sky", hideFlags = HideFlags.DontUnloadUnusedAsset };
            sky.SetTexture("_Main", Resources.Load<Texture2D>("Den/Outside"));

            eye = new GameObject("Street camera").AddComponent<Camera>();
            eye.transform.SetParent(root.transform, false);
            eye.enabled = false; // it is told when
            eye.cullingMask = 1 << Layer;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.allowHDR = false; // its picture has room for all of it as it is
            eye.allowMSAA = true;
            eye.useOcclusionCulling = false;
            eye.nearClipPlane = Near; eye.farClipPlane = Far;
            new Thing(eye.transform, "Sky", Box(), sky);

            Models();
            Stand();
        }

        /// <summary>A box all round, for the sky.</summary>
        static Mesh Box()
        {
            const float far = 300f;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1) * far;
            return new Mesh { name = "Sky", hideFlags = HideFlags.DontUnloadUnusedAsset, vertices = corners, triangles = new[] { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 } };
        }

        /// <summary>The models, each turned the way the game counts: the shader goes by where on them something is, so no turn may be left on a node.</summary>
        void Models()
        {
            var source = Resources.Load<GameObject>("Den/Street");
            if (source == null) { Debug.LogError("Missing model: Resources/Den/Street"); return; }
            foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
            {
                int cut = f.name.IndexOf('_');
                string name = cut > 0 ? f.name.Substring(0, cut) : f.name;
                var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = f.sharedMesh.vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.CombineMeshes(new[] { new CombineInstance { mesh = f.sharedMesh, transform = f.transform.localToWorldMatrix } }, true, true);
                if (name == "Man" || name == "Woman" || name == "Runner" || name == "Lady" || name == "Kid" || name == "Dog") { var b = m.bounds; b.Expand(0.8f); m.bounds = b; } // their legs swing
                m.UploadMeshData(true);
                meshes[name] = m;
            }
        }

        static bool Leaves(string model) => model.StartsWith("Tree") || model.StartsWith("Far") || model.StartsWith("Bush") || model.StartsWith("Pine") || model == "Flowers" || model == "Boards";
        Thing New(string model) => meshes.TryGetValue(model, out var m) ? new Thing(root.transform, model, m, Leaves(model) ? leafy : solid) : null;

        /// <summary>Puts everything where StreetPlan.txt has it.</summary>
        void Stand()
        {
            var list = Resources.Load<TextAsset>("Den/StreetPlan");
            if (list == null) { Debug.LogError("Missing list: Resources/Den/StreetPlan.txt"); return; }
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            Color C(string s) => DenLook.Rgb(uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
            foreach (string row in list.text.Split('\n'))
            {
                var w = row.Trim().Split(' ');
                if (w.Length < 4 || w[0] == "#") continue;
                var at = new Vector3(N(w[1]), N(w[2]), N(w[3]));
                if (w[0] == "lamp") { lamps.Add(at); continue; }
                var thing = New(w[0]);
                if (thing == null) continue;
                bool car = w[9] == "parked";
                thing.Put(at, Quaternion.Euler(0f, N(w[4]), 0f), N(w[5]));
                thing.Paint(C(w[6]), C(w[7]), new Vector4(w[0] == "Land" ? 0f : Mathf.Max(0.001f, N(w[8])), 1f, car ? 1f : 0f, 0f), Vector4.zero); // the ground's 0 tells its slabs from the garden path's
                if (car) parked.Add(new Vector4(at.x, at.y, at.z, N(w[4]) * Mathf.Deg2Rad));
                if (w[9] == "yard") yard.Add(thing.Look);
            }
        }

        /// <summary>Has the bedroom's windows, wherever they've put them.</summary>
        public void Windows(DenModel pieces) { foreach (var (_, made, r) in pieces.All) if (made == "Pane") panes.Add(r); }
        /// <summary>And what you see through the garage's big door: it isn't drawn while nobody can see in there.</summary>
        public void Garage(DenModel room) { foreach (var (part, _, r) in room.All) if (part == "Sky") garage = r; }
        /// <summary>And through the attic's round window.</summary>
        public void Attic(Renderer sky) => attic = sky;
        Renderer garage, attic;

        /// <summary>One frame: everybody goes on.</summary>
        public void Step()
        {
            Traffic.Now(began + Time.realtimeSinceStartupAsDouble, now);
            used.Clear();
            foreach (var m in now)
            {
                if (!movers.TryGetValue(m.Model, out var all)) movers[m.Model] = all = new List<Thing>();
                used.TryGetValue(m.Model, out int n);
                if (n == all.Count) { var more = New(m.Model); if (more == null) continue; all.Add(more); }
                used[m.Model] = n + 1;
                var t = all[n];
                if (!t.Look.enabled) t.Look.enabled = true;
                t.Put(m.At, Quaternion.Euler(-m.Climb, m.Turn, 0f), 1f);
                Vector3 gait = m.Kind == 1 ? new Vector3(Mathf.Repeat(m.Gone / Traffic.Wheel(m.Model), Mathf.PI * 2f), 0f, 0f) : Traffic.Gait(m.Model, m.Gone);
                t.Paint(DenLook.Rgb(m.Tint), DenLook.Rgb(m.Trim), new Vector4(m.Seed, m.There, m.Kind, m.Brake), new Vector4(gait.x, gait.y, gait.z, m.Kind == 1 ? 1f : 0f));
            }
            foreach (var (model, all) in movers)
            {
                used.TryGetValue(model, out int n);
                for (; n < all.Count; n++) if (all[n].Look.enabled) all[n].Look.enabled = false;
            }
        }

        // ---------------------------------------------------------------- what they see of it

        const float Near = 0.1f, Far = 1000f;
        RenderTexture picture;
        readonly Plane[] sides = new Plane[6];
        readonly Vector3[] four = new Vector3[4];
        Vector2 least, most; // how far to the left and down, and to the right and up, the camera has to see, a metre ahead

        /// <summary>
        /// Draws what this camera is going to see through the doors and windows. own: how much of its picture is through somebody's own eyes, 0 to 1. From up where the room's camera hangs you'd see
        /// little but lawn, so for that one the street's camera is where a person's eyes would be. door: how far that is open.
        /// </summary>
        public void Draw(Camera of, float own, float door, int wide, int tall)
        {
            Vector3 at = of.transform.position, low = at;
            Quaternion turn = of.transform.rotation;
            bool outdoors = Floor.InYard(new Vector2(at.x, at.z));
            bool aloft = at.y > Floor.AtticUp; // up there the camera hangs no higher than the window
            if (!outdoors && !aloft) low.y = Mathf.Lerp(Mathf.Min(at.y, 1.15f + (at.y - 2.05f) * 0.3f), at.y, own);
            float up = Mathf.Tan(of.fieldOfView * 0.5f * Mathf.Deg2Rad), across = up * wide / tall;
            GeometryUtility.CalculateFrustumPlanes(of, sides);
            least = Vector2.positiveInfinity; most = Vector2.negativeInfinity;

            // Shut, the front door has three little panes near its top. The garage's is as in Art/Den/garage.py, and it's always open.
            bool open = door > 0f;
            Look(low, turn, new Vector3(Floor.DoorX - Floor.DoorWide / 2f, open ? 0f : 1.5f, Floor.Deep), new Vector3(Floor.DoorX + Floor.DoorWide / 2f, open ? Floor.DoorTall : 1.92f, Floor.Deep + 0.05f));
            if (garage != null && garage.enabled) Look(low, turn, new Vector3(-9.27f, 0f, 2.7f), new Vector3(-6.53f, 2.14f, 2.7f));
            if (attic != null && attic.enabled) Look(low, turn, new Vector3(Floor.AtticMid - 0.48f, Floor.AtticUp + 1.24f, Floor.GarageFar), new Vector3(Floor.AtticMid + 0.48f, Floor.AtticUp + 2.20f, Floor.GarageFar + 0.02f)); // WINDOW in Art/Den/attic.py
            foreach (var r in panes) if (r != null && r.enabled && r.gameObject.activeInHierarchy) { var b = r.bounds; Look(low, turn, b.min, b.max); }
            // What's over the yard's fence is seen the way the camera looks, so that opening isn't any lower (see Outside in Den.cginc).
            bool beyond = outdoors || Look(at, turn, new Vector3(Floor.YardWall, 0f, Floor.YardZ - Floor.YardWide / 2f), new Vector3(Floor.YardWall, Floor.YardTall, Floor.YardZ + Floor.YardWide / 2f));
            if (outdoors) { least = new Vector2(-across, -up); most = -least; }
            else if (own >= 1f) { least = Vector2.Max(least, new Vector2(-across, -up)); most = Vector2.Min(most, new Vector2(across, up)); }
            if (!(least.x < most.x && least.y < most.y)) return;

            // Its pixels are those of the screen, if it's the same eye, and there are one or two more on every side. Too many of them, and they have to be larger.
            Size(ref wide, ref tall);
            float dot = 2f * up / tall;
            dot *= Mathf.Max(1f, (most.x - least.x) / dot / wide, (most.y - least.y) / dot / tall);
            float left = (Mathf.Floor((least.x + across) / dot) - 1f) * dot - across, under = (Mathf.Floor((least.y + up) / dot) - 1f) * dot - up;
            int w = Mathf.Min(picture.width, Mathf.CeilToInt((most.x - left) / dot) + 1), h = Mathf.Min(picture.height, Mathf.CeilToInt((most.y - under) / dot) + 1);

            eye.transform.SetPositionAndRotation(low, turn);
            eye.targetTexture = picture;
            eye.pixelRect = new Rect(0f, 0f, w, h);
            var lens = Matrix4x4.Frustum(left * Near, (left + w * dot) * Near, under * Near, (under + h * dot) * Near, Near, Far);
            eye.projectionMatrix = lens;
            foreach (var r in yard) if (r.enabled == beyond) r.enabled = !beyond;
            Around(low);
            eye.Render();

            // From where something is to where that is in the picture.
            float u = (float)w / picture.width, v = (float)h / picture.height;
            var into = Matrix4x4.identity;
            into.m00 = into.m03 = u * 0.5f; into.m11 = into.m13 = v * 0.5f;
            Shader.SetGlobalTexture(view, picture);
            Shader.SetGlobalMatrix(sees, into * lens * eye.worldToCameraMatrix);
            Shader.SetGlobalVector(from, low);
            Shader.SetGlobalVector(edge, new Vector4(0.5f / picture.width, 0.5f / picture.height, u - 0.5f / picture.width, v - 0.5f / picture.height));
        }

        /// <summary>Makes room for this opening as it's seen from there, if the camera sees it at all. Returns whether it does.</summary>
        bool Look(Vector3 from, Quaternion turn, Vector3 a, Vector3 b)
        {
            var box = new Bounds();
            box.SetMinMax(a, b);
            if (!GeometryUtility.TestPlanesAABB(sides, box)) return false;
            var back = Quaternion.Inverse(turn);
            bool sideways = b.x - a.x < b.z - a.z;
            for (int deep = 0; deep < 2; deep++)
            {
                for (int i = 0; i < 4; i++)
                {
                    bool far = i == 1 || i == 2, high = i > 1;
                    var c = sideways ? new Vector3(deep == 0 ? a.x : b.x, high ? b.y : a.y, far ? b.z : a.z) : new Vector3(far ? b.x : a.x, high ? b.y : a.y, deep == 0 ? a.z : b.z);
                    four[i] = back * (c - from);
                }
                // Only what's in front of it.
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = four[i], q = four[(i + 1) % 4];
                    if (p.z >= 0.02f) Room(p);
                    if (p.z >= 0.02f != q.z >= 0.02f) Room(Vector3.Lerp(p, q, (0.02f - p.z) / (q.z - p.z)));
                }
            }
            return true;
        }

        void Room(Vector3 p)
        {
            var on = new Vector2(Mathf.Clamp(p.x / p.z, -8f, 8f), Mathf.Clamp(p.y / p.z, -8f, 8f));
            least = Vector2.Min(least, on); most = Vector2.Max(most, on);
        }

        /// <summary>A picture as large as the screen, or smaller where it has to be quick.</summary>
        void Size(ref int wide, ref int tall)
        {
            float less = Mathf.Min(1f, 1440f / tall) * (PostFx.On ? 1f : 0.6f);
            wide = Mathf.Max(16, Mathf.RoundToInt(wide * less)); tall = Mathf.Max(16, Mathf.RoundToInt(tall * less));
            int soft = PostFx.On ? 4 : 2;
            if (picture != null && picture.width >= wide + 4 && picture.height >= tall + 4 && picture.antiAliasing == soft) return;
            var size = new Vector2Int(wide + 4, tall + 4);
            if (picture != null) size = Vector2Int.Max(size, new Vector2Int(picture.width, picture.height)); // the instant camera's picture is another shape than the screen
            Drop();
            picture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Street", antiAliasing = soft, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave };
        }

        /// <summary>The picture goes: nobody is going to look out for a while.</summary>
        public void Drop()
        {
            if (picture == null) return;
            eye.targetTexture = null;
            Object.Destroy(picture);
            picture = null;
        }

        /// <summary>Tells the shaders about the lamps, the cars and the people nearest to there.</summary>
        void Around(Vector3 here)
        {
            float Off(Vector3 p) => (new Vector2(p.x - here.x, p.z - here.z)).sqrMagnitude;
            lamps.Sort((a, b) => Off(a).CompareTo(Off(b)));
            for (int i = 0; i < Lamps; i++) lampOf[i] = i < lamps.Count ? new Vector4(lamps[i].x, lamps[i].y, lamps[i].z, 1f) : new Vector4(0f, -9999f, 0f, 0f);
            near.Clear();
            foreach (var p in parked) near.Add((Off(p), p, new Vector4(0.85f, 2.2f, 0f, 1f)));
            foreach (var m in now) if (m.Kind == 1) near.Add((Off(m.At), new Vector4(m.At.x, m.At.y, m.At.z, m.Turn * Mathf.Deg2Rad), new Vector4(0.85f, m.Model == "Van" ? 2.4f : 2.2f, m.There, m.There)));
            near.Sort((a, b) => a.far.CompareTo(b.far));
            for (int i = 0; i < Cars; i++) { carOf[i] = i < near.Count ? near[i].at : new Vector4(0f, -9999f, 0f, 0f); carHow[i] = i < near.Count ? near[i].how : Vector4.zero; }
            near.Clear();
            foreach (var m in now) if (m.Kind != 1) near.Add((Off(m.At), new Vector4(m.At.x, m.At.y, m.At.z, (m.Model == "Kid" || m.Model == "Dog" ? 0.3f : 0.42f) * m.There), Vector4.zero));
            near.Sort((a, b) => a.far.CompareTo(b.far));
            for (int i = 0; i < Folk; i++) folkOf[i] = i < near.Count ? near[i].at : Vector4.zero;
            Shader.SetGlobalVectorArray(lampsAt, lampOf);
            Shader.SetGlobalVectorArray(carsAt, carOf);
            Shader.SetGlobalVectorArray(carsHow, carHow);
            Shader.SetGlobalVectorArray(folkAt, folkOf);
        }
        readonly List<(float far, Vector4 at, Vector4 how)> near = new List<(float, Vector4, Vector4)>();
        readonly Vector4[] lampOf = new Vector4[Lamps], carOf = new Vector4[Cars], carHow = new Vector4[Cars], folkOf = new Vector4[Folk];
    }
}
