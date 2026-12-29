using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The bedroom as you see it: its walls, wherever they are by now, what's in them, and everything that has been put into it. The rules are in Sim/Furniture.cs,
    /// the walls in Sim/Shell.cs, and the models in Art/Den/bedroom.py, furniture.py and toys.py. There's just one of everything, so every piece has its place here from the
    /// start, and is only shown once it's in the room.
    /// </summary>
    public sealed class DenNest
    {
        /// <summary>All that's only there while you see the bedroom, what's only there from inside, and what's only there from outside.</summary>
        public readonly List<Renderer> Inside = new List<Renderer>(), Near = new List<Renderer>(), Past = new List<Renderer>();

        /// <summary>One piece in the scene.</summary>
        sealed class Thing
        {
            public DenModel Model;
            public Transform At;
            public bool Here;
            public Color Shine;
            public Transform[] Cars; // the track sets' own
            public Texture2D Screen; // the pets'
        }

        readonly Transform root, lamp;
        readonly DenModel fittings;
        /// <summary>What's built in, the light switch with it.</summary>
        public DenModel Fittings => fittings;
        /// <summary>The model that most of the furniture is in, the arcade cabinet with it.</summary>
        public readonly DenModel Pieces;
        readonly Dictionary<string, MeshFilter> walls = new Dictionary<string, MeshFilter>();
        readonly Thing[] things = new Thing[Furniture.All.Length];
        readonly List<Put> puts = new List<Put>();
        ulong off, hidden;
        int held = -1;
        bool fits;
        /// <summary>The one that's pointed at while the room is being arranged, or -1.</summary>
        public int Chosen = -1;
        /// <summary>How far along its wall the closet has been pushed that somebody is still moving.</summary>
        public float Pushed { get; private set; }

        public DenNest(Transform parent)
        {
            root = new GameObject("Bedroom").transform;
            root.SetParent(parent, false);
            fittings = DenLook.Add("Bedroom", root, false, DenLook.Shell);
            lamp = fittings.Joint("Lamp", Vector3.zero);
            DenModel furniture = Pieces = DenLook.Add("Furniture", root, false, DenLook.Standing), toys = DenLook.Add("Toys", root, false, DenLook.Standing);
            foreach (var m in new[] { fittings, furniture, toys }) foreach (var (part, made, r) in m.All)
            {
                Inside.Add(r);
                if (part.EndsWith("Rug") && m == furniture) r.sharedMaterial = DenLook.Get(made, DenLook.Shell); // as good as the floor
            }
            var cars = new[] { toys.Joint("CarA", Vector3.zero), toys.Joint("CarB", Vector3.zero) };
            for (int i = 0; i < things.Length; i++)
            {
                var piece = Furniture.All[i];
                if (piece.Model == null) continue;
                var model = piece.Goes == Goes.Built ? fittings : Has(toys, piece.Model) ? toys : furniture;
                var t = things[i] = new Thing { Model = model, At = model.Joint(piece.Model, Vector3.zero) };
                if (piece.Trick == Trick.Track)
                {
                    t.Cars = new Transform[cars.Length];
                    for (int k = 0; k < cars.Length; k++)
                    {
                        t.Cars[k] = Object.Instantiate(cars[k].gameObject, t.At, false).transform;
                        Inside.AddRange(t.Cars[k].GetComponentsInChildren<Renderer>(true));
                    }
                }
                if (piece.Trick == Trick.Pet)
                {
                    t.Screen = new Texture2D(Pet.Wide, Pet.Tall, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
                    model.Joint(piece.Model + "Screen", Vector3.zero, t.At);
                    foreach (var (part, _, r) in model.All) if (part == piece.Model + "Screen") r.sharedMaterial = DenLook.Display(t.Screen);
                    Draw(i, null);
                }
                if (piece.Model == Furniture.Cabinet) foreach (string part in new[] { "Bulb0", "Bulb1", "Bulb2", "Start" }) model.Joint(piece.Model + part, Vector3.zero, t.At); // these come on by themselves
                t.At.gameObject.SetActive(false);
            }
            foreach (var c in cars) c.gameObject.SetActive(false);
        }

        /// <summary>One more of a piece, by its model's name, to stand anywhere else. Null if there's no such thing.</summary>
        public Transform Copy(string model, Transform under)
        {
            for (int i = 0; i < things.Length; i++) if (things[i] != null && Furniture.All[i].Model == model) return Object.Instantiate(things[i].At.gameObject, under, false).transform;
            return null;
        }

        /// <summary>What a piece hangs on, by its model's name: that goes where the piece goes, and is only there if it is.</summary>
        public Transform Place(string model)
        {
            for (int i = 0; i < things.Length; i++) if (things[i] != null && Furniture.All[i].Model == model) return things[i].At;
            return root;
        }

        /// <summary>The same for a piece by its number, or null.</summary>
        public Transform Piece(int piece) => things[piece]?.At;

        static bool Has(DenModel m, string part) { foreach (var (name, _, _) in m.All) if (name == part) return true; return false; }

        static readonly Vector4[] standAt = new Vector4[DenLook.Stands], standHalf = new Vector4[DenLook.Stands], glowAt = new Vector4[DenLook.Lights], glows = new Vector4[DenLook.Lights];

        /// <summary>
        /// Everything where it belongs. carried: what somebody has just picked up, and whether it could go where it is now. off: which lamps are switched off, a bit for each piece.
        /// </summary>
        public void Build(Nest nest, List<Put> carried, bool may, ulong off)
        {
            this.off = off;
            fits = may;
            held = carried != null && carried.Count > 0 ? carried[0].Piece : -1;
            puts.Clear();
            foreach (var p in nest.All) if (p.Piece != held) puts.Add(p);
            if (carried != null) puts.AddRange(carried);
            Pushed = 0f;
            foreach (var p in puts) if (p.Piece == Furniture.Closet) Pushed = p.At.y - nest.Room.Closet;

            foreach (var t in things) if (t != null) t.Here = false;
            foreach (var p in puts)
            {
                var t = things[p.Piece];
                if (t == null) continue;
                t.Here = true;
                bool built = p.Of.Goes == Goes.Built;
                // What's in a wall is made from the wall's own face, and from the floor up.
                t.At.localPosition = built ? new Vector3(nest.Room.Left, 0f, p.At.y) : new Vector3(p.At.x, p.Up, p.At.y);
                t.At.localRotation = Quaternion.Euler(0f, p.Degrees, 0f);
            }
            for (int i = 0; i < things.Length; i++) Show(i);
            lamp.localPosition = new Vector3(nest.Room.Lamp.x, 0f, nest.Room.Lamp.y);

            int n = 0;
            foreach (var p in puts)
            {
                var goes = p.Of.Goes;
                if (goes == Goes.Rug || goes == Goes.Toy || goes == Goes.Built || n >= DenLook.Stands || p.Piece == held && !fits) continue;
                standAt[n] = new Vector4(p.At.x, p.Up + p.Of.High * 0.5f, p.At.y, p.Degrees * Mathf.Deg2Rad);
                standHalf[n++] = new Vector4(p.Of.Half.x, p.Of.High * 0.5f, p.Of.Half.y, 0f);
            }
            DenLook.Bedroom(nest.Room, standAt, standHalf, n);
            Walls(Shell.Build(nest.Room, puts));
        }

        void Show(int i)
        {
            var t = things[i];
            bool on = t != null && t.Here && (hidden >> i & 1ul) == 0;
            if (t != null && t.At.gameObject.activeSelf != on) t.At.gameObject.SetActive(on);
        }

        void Walls(List<Shell.Part> parts)
        {
            foreach (var p in parts)
            {
                string name = (p.Near ? "Near " : p.Past ? "Past " : "") + p.Made;
                if (!walls.TryGetValue(name, out var filter))
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(root, false);
                    filter = walls[name] = go.AddComponent<MeshFilter>();
                    filter.sharedMesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = DenLook.Get(p.Made, DenLook.Shell);
                    r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    (p.Near ? Near : p.Past ? Past : Inside).Add(r);
                }
                var mesh = filter.sharedMesh;
                mesh.Clear();
                var paint = new List<Color32>(p.Paint.Count);
                foreach (int c in p.Paint) paint.Add(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 0));
                mesh.SetVertices(p.At); mesh.SetNormals(p.Out); mesh.SetColors(paint); mesh.SetUVs(0, p.Uv);
                mesh.SetTriangles(p.Corners, 0);
                mesh.RecalculateBounds();
            }
        }

        /// <summary>The light that each of them gives, at how far to its right, up and ahead.</summary>
        static bool Lamp(string model, out Vector3 at, out Vector3 light)
        {
            switch (model)
            {
                case "RaceCarBed": at = new Vector3(0f, 0.20f, 1.22f); light = new Vector3(0.100f, 0.080f, 0.045f); return true;
                case "DeskLamp": at = new Vector3(0f, 0.30f, 0.10f); light = new Vector3(0.300f, 0.205f, 0.105f); return true;
                case "MegaLava": at = new Vector3(0f, 0.30f, 0f); light = new Vector3(0.095f, 0.020f, 0.060f); return true;
                case "NeonSign": at = new Vector3(0f, 0.24f, 0.18f); light = new Vector3(0.210f, 0.045f, 0.160f); return true;
                case "StringLights": at = new Vector3(0f, 0.22f, 0.20f); light = new Vector3(0.120f, 0.085f, 0.045f); return true;
                case "HomeComputer": at = new Vector3(0f, 0.30f, 0.36f); light = new Vector3(0.028f, 0.050f, 0.075f); return true;
                case Furniture.Cabinet: at = new Vector3(0f, 1.10f, 0.62f); light = new Vector3(0.130f, 0.085f, 0.110f); return true;
                case "WindowNook": at = new Vector3(0f, 1.70f, -0.34f); light = new Vector3(0.150f, 0.105f, 0.055f); return true;
                case "ReadingNook": at = new Vector3(0f, 1.66f, -0.36f); light = new Vector3(0.150f, 0.105f, 0.055f); return true;
                default: at = light = Vector3.zero; return false;
            }
        }

        /// <summary>One frame: what flickers, and what shows where it can go.</summary>
        public void Step(float t)
        {
            int n = 0;
            for (int i = 0; i < things.Length; i++)
            {
                var it = things[i];
                if (it == null || !it.Here) continue;
                var piece = Furniture.All[i];
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f);
                Color shine = i == held ? fits ? new Color(0.02f, 0.10f, 0.03f) * (0.5f + pulse) : new Color(0.34f, 0.02f, 0.02f) * (0.6f + 0.4f * pulse) : i == Chosen ? new Color(0.10f, 0.08f, 0.02f) * (0.4f + pulse) : Color.black;
                if (shine != it.Shine) { it.Shine = shine; it.Model.Shine(piece.Model, shine); }
                if (!Lamp(piece.Model, out var at, out var light)) continue;
                bool on = (off >> i & 1ul) == 0;
                float strength = !on ? 0f : piece.Model == "NeonSign" ? Mathf.PerlinNoise(t * 9f, 3f) > 0.16f ? 1f : 0.55f : piece.Model == "MegaLava" ? 0.92f + 0.08f * Mathf.Sin(t * 0.9f) : piece.Model == "HomeComputer" ? 0.96f + 0.04f * Mathf.Sin(t * 21f) : 1f;
                it.Model.Glow(piece.Model, Mathf.Lerp(0.05f, 2.6f, strength));
                if (n >= glows.Length || strength <= 0f || !it.At.gameObject.activeSelf) continue;
                glowAt[n] = root.InverseTransformPoint(it.At.TransformPoint(at));
                glows[n++] = light * strength;
            }
            for (; n < glows.Length; n++) glows[n] = Vector4.zero;
            DenLook.Glows(glowAt, glows);
            fittings.Glow("Lamp", 2.6f * 1.6f * DenLook.Bulb(Den.Sim.Lamp.Bed));
        }

        /// <summary>Takes whatever is between a camera and what it's meant to show out of the picture. but: that's what it is, if it's a piece.</summary>
        public void Clear(Vector3 from, List<Vector3> to, int but = -1)
        {
            ulong was = hidden;
            hidden = 0;
            foreach (var p in puts)
            {
                var goes = p.Of.Goes;
                if (p.Piece == but || p.Piece == held || goes == Goes.Built || goes == Goes.Rug || goes == Goes.Toy) continue;
                foreach (var end in to) if (Crosses(p, from, end)) hidden |= 1ul << p.Piece;
            }
            // What stood on it doesn't stay behind in the air.
            foreach (var p in puts) foreach (var on in puts) if (p.Of.Goes == Goes.Top && p.Up > 0f && (hidden >> on.Piece & 1ul) != 0 && Mathf.Abs(on.Top - p.Up) < 0.01f && on.Placed.Off(p.At) <= 0f) hidden |= 1ul << p.Piece;
            if (hidden == was) return;
            for (int i = 0; i < things.Length; i++) if (((hidden ^ was) >> i & 1ul) != 0) Show(i);
        }

        static bool Crosses(in Put p, Vector3 from, Vector3 to)
        {
            for (int s = 0; s < 18; s++)
            {
                Vector3 at = Vector3.Lerp(from, to, s / 18f);
                if (at.y < p.Top + 0.10f && at.y > p.Up - 0.10f && p.Placed.Off(new Vector2(at.x, at.z)) < 0.12f) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- toys

        /// <summary>Where the cars are on one of the tracks.</summary>
        public void Race(int piece, SlotRace race)
        {
            var it = things[piece];
            if (it?.Cars == null) return;
            var course = race.Course;
            for (int lane = 0; lane < it.Cars.Length; lane++)
            {
                var car = race.Cars[lane];
                course.Where(lane, car.Dist, out var at, out var way, out float bend);
                Vector3 up = Vector3.up * Course.Thick;
                Quaternion turn = Quaternion.LookRotation(way);
                float side = Mathf.Sign(bend);
                if (car.Off > 0f)
                {
                    // Out of the curve and over the rail, tumbling, until a big hand puts it back.
                    float t = SlotCar.Gone - car.Off, fly = Mathf.Min(t, 0.62f), back = Mathf.Clamp01((t - 1.05f) / 0.40f);
                    Vector3 out_ = turn * new Vector3(-side * 0.35f, 0f, 1f);
                    Vector3 lies = at + out_ * (Mathf.Min(car.Flew, 1.7f) * 0.28f * (1f - (1f - fly / 0.62f) * (1f - fly / 0.62f)));
                    lies.y = Mathf.Max(0.018f, at.y + 0.9f * fly - 3.0f * fly * fly);
                    Quaternion tumbled = Quaternion.Euler(0f, -side * 520f * fly, side * 620f * fly) * turn;
                    at = Vector3.Lerp(lies, at, Q.Ease(back)) + Vector3.up * (0.10f * Mathf.Sin(back * Mathf.PI));
                    turn = Quaternion.Slerp(tumbled, turn, Q.Ease(back));
                }
                else turn *= Quaternion.Euler(0f, side * 34f * car.Slip, 0f); // its tail hangs out
                it.Cars[lane].localPosition = at + up;
                it.Cars[lane].localRotation = turn;
            }
        }

        static readonly Color32 paper = new Color32(0xb9, 0xc4, 0x8e, 255), ink = new Color32(0x2a, 0x36, 0x20, 255), ghost = new Color32(0xae, 0xb9, 0x84, 255);
        readonly Color32[] pixels = new Color32[Pet.Wide * Pet.Tall];

        /// <summary>What's on a pet's little screen, the first row on top. Null: nothing.</summary>
        public void Draw(int piece, bool[] dots)
        {
            var it = things[piece];
            if (it == null || it.Screen == null) return;
            // Dots throw a shadow on what's behind the glass, as they did.
            for (int y = 0; y < Pet.Tall; y++)
                for (int x = 0; x < Pet.Wide; x++)
                {
                    int k = y * Pet.Wide + x;
                    bool on = dots != null && dots[k], shade = dots != null && x > 0 && y > 0 && dots[k - Pet.Wide - 1];
                    pixels[(Pet.Tall - 1 - y) * Pet.Wide + x] = on ? ink : shade ? ghost : paper;
                }
            it.Screen.SetPixels32(pixels);
            it.Screen.Apply(false);
        }

        public Texture Screen(int piece) => things[piece]?.Screen;

        /// <summary>Which piece a ray meets first, or -1. only: what may be meant.</summary>
        public int Under(Ray ray, System.Func<int, bool> only)
        {
            int nearest = -1;
            float least = 99f;
            foreach (var p in puts)
            {
                if (!only(p.Piece)) continue;
                bool built = p.Of.Goes == Goes.Built;
                Vector3 mid = new Vector3(p.At.x, (built ? 0f : p.Up) + p.Of.High * 0.5f, p.At.y), half = new Vector3(p.Of.Half.x, p.Of.High * 0.5f, p.Of.Half.y) + Vector3.one * 0.02f;
                var turn = Quaternion.Inverse(Quaternion.Euler(0f, p.Degrees, 0f));
                var box = new Bounds(Vector3.zero, half * 2f);
                if (box.IntersectRay(new Ray(turn * (ray.origin - mid), turn * ray.direction), out float far) && far < least) { least = far; nearest = p.Piece; }
            }
            return nearest;
        }
    }
}
