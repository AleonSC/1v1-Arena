using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// Where the players face off before a match: both of them, dressed as they were in the living room, a camera, and what's
    /// around them (DenStage.shader). FaceOff.cs says what happens when, and Entrances.cs for whoever picked how they come on. This only shows it.
    /// </summary>
    public sealed class DenStage
    {
        readonly GameObject root;
        readonly DenKid[] kids = new DenKid[2];
        readonly Vector4[] balls = new Vector4[DenLook.Balls];
        readonly Transform behind, sparks, air, front;
        readonly Camera cam;
        readonly PostFx fx;
        static readonly int stage = Shader.PropertyToID("_DenStage"), show = Shader.PropertyToID("_DenShow"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight"),
            act = Shader.PropertyToID("_DenAct"), cue = Shader.PropertyToID("_DenCue"), man = Shader.PropertyToID("_DenMan");

        const float Far = 14f;

        public DenStage()
        {
            DenLook.Prepare();
            root = new GameObject("Face-off");
            for (int side = 0; side < 2; side++) kids[side] = new DenKid(root.transform, side == 0 ? "Red corner" : "Blue corner");
            cam = Make.Cam(root.transform, "Face-off camera", Color.black);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            fx = cam.GetComponent<PostFx>();
            fx.Set(0.75f, 0.85f, 0.5f, 1.12f, 0.22f);
            fx.Occlusion = 0.3f;
            fx.Grain = 0.12f;
            var quad = new Mesh { name = "Quad", vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            behind = Quad(quad, "Behind them", cam.transform, 0);
            behind.localPosition = new Vector3(0f, 0f, Far);
            var floor = Quad(quad, "Floor", root.transform, 1);
            floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
            floor.localScale = new Vector3(14f, 14f, 1f);
            sparks = Quad(quad, "Sparks", root.transform, 2);
            sparks.localScale = new Vector3(1.5f, 1.5f, 1f);
            air = Quad(quad, "In the air", root.transform, 3);
            front = Quad(quad, "In front of them", root.transform, 4);
            air.localScale = front.localScale = new Vector3(14f, 9f, 1f);
            root.SetActive(false);
        }

        /// <summary>part: see DenStage.shader. What's behind them is drawn first, then the floor, then them, and what's in the air last.</summary>
        static Transform Quad(Mesh mesh, string name, Transform parent, int part)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = DenLook.Stage(part);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        public bool Shown
        {
            get => root.activeSelf;
            set
            {
                if (root.activeSelf == value) return;
                root.SetActive(value);
                if (!value) Shader.SetGlobalVector(stage, Vector4.zero); // or the living room would stay dark
            }
        }

        public void Dress(int side, in Outfit o) => kids[side].Dress(o);

        static Vector4 Light(Color c, float strength) { c = c.linear; return new Vector4(c.r * strength, c.g * strength, c.b * strength, 0f); }

        /// <summary>The white flash over everything just now, 0 to 1.</summary>
        public float Flash { get; private set; }

        /// <summary>In front of any other camera.</summary>
        public bool OnTop { set => cam.depth = value ? 10 : 0; }

        /// <summary>One frame of it. seed: the same number on every machine. red and blue: how each of them comes on. seconds: any clock.</summary>
        public void Step(in FaceMoment now, int seed, Entrance red, Entrance blue, float seconds)
        {
            Shown = true;
            float t = now.T;
            int alone = FaceOff.Alone(t);
            bool own = alone >= 0 && now.Does != Entrance.Classic;
            air.gameObject.SetActive(own);
            front.gameObject.SetActive(own);
            if (own) { Solo(alone, now.Does, now.Clock, seconds); return; }
            float aspect = Mathf.Max(0.5f, cam.aspect), after = t - FaceOff.Clash, met = after > 0f ? 1f : 0f, burst = after > 0f ? 0.35f + 0.65f * Mathf.Exp(-after / 0.5f) : 0f;

            // The camera, and how it shakes.
            Flash = FaceOff.Flash(t);
            FaceOff.Camera(t, aspect, alone >= 0 ? kids[alone].Tall : Mathf.Max(kids[0].Tall, kids[1].Tall), out Vector3 at, out Vector3 look, out float fov, out float roll);
            Shoot(at, look, fov, roll, FaceOff.Shake(t), t);

            int bodies = 0;
            for (int side = 0; side < 2; side++)
            {
                bool on = alone < 0 || alone == side;
                kids[side].Shown = on;
                if (!on) continue;
                kids[side].Show(side, t, FaceOff.Shows(side, seed), at);
                kids[side].Balls(balls, bodies++ * DenKid.BallCount);
            }
            DenLook.Shade(balls, bodies * DenKid.BallCount);

            // Sparks as long as their heads are pressed together.
            float flicker = 0.75f + 0.5f * (Mathf.PerlinNoise(t * 19f, 1.7f) - 0.25f), power = met * (0.25f + 1.5f * Mathf.Exp(-after / 0.22f)) * flicker;
            sparks.gameObject.SetActive(met > 0f);
            sparks.localPosition = new Vector3(0f, FaceOff.High, -0.24f);
            sparks.localRotation = cam.transform.localRotation;

            // Alone, everything is in their colour. Together, each has their own half.
            float split = alone == 0 ? all : alone == 1 ? Mathf.Lerp(all, -all, Q.Ease(0f, 0.16f, t - FaceOff.Blue)) : Mathf.Lerp(-all, 0f, Q.Ease(0f, 0.16f, t - FaceOff.March));
            Color hot = new Color(1f, 0.20f, 0.13f), cold = new Color(0.16f, 0.46f, 1f), ember = new Color(1f, 0.55f, 0.25f), ice = new Color(0.45f, 0.85f, 1f);
            Shader.SetGlobalVector(stage, new Vector4(1f, power, Flash, aspect));
            Shader.SetGlobalVector(show, new Vector4(t, split, alone >= 0 ? 0.55f : met > 0f ? 0.35f : 1f, burst));
            Shader.SetGlobalVector(key, Light(new Color(1f, 0.95f, 0.90f), alone >= 0 ? 1f : 0.75f));
            Shader.SetGlobalVector(left, Light(alone == 1 ? ice : hot, alone == 1 ? 1.1f : 2.6f));
            Shader.SetGlobalVector(right, Light(alone == 0 ? ember : cold, alone == 0 ? 1.1f : 2.6f));
            // With both of them there, a bit of the place that each came from is still round them.
            Shader.SetGlobalVector(act, alone >= 0 || red == Entrance.Classic && blue == Entrance.Classic ? Vector4.zero : new Vector4((float)red, (float)blue, t, 0.5f));
            fx.Rush = alone >= 0 ? 0f : after < 0f ? 0.5f * Q.Ease(FaceOff.March, FaceOff.Clash, t) : 0.8f * Mathf.Exp(-after / 0.25f);
            fx.Fringe = 0.15f + (after > 0f ? 0.85f * Mathf.Exp(-after / 0.3f) : 0f);
        }

        const float all = 1.2f; // the line between the halves is out of the picture

        /// <summary>One of them, coming on in the way they picked.</summary>
        void Solo(int side, Entrance e, float clock, float seconds)
        {
            float aspect = Mathf.Max(0.5f, cam.aspect), way = side == 0 ? 1f : -1f;
            Act a = Entrances.Show(e, side, clock, aspect, kids[side].Tall);
            Flash = a.Flash;
            Shoot(a.Eye, a.Look, a.Fov, a.Roll, a.Shake, seconds);
            kids[1 - side].Shown = false;
            kids[side].Shown = a.Here;
            if (a.Here)
            {
                kids[side].Show(side, e, clock, a);
                kids[side].Balls(balls, 0);
            }
            DenLook.Shade(balls, a.Here ? DenKid.BallCount : 0);
            sparks.gameObject.SetActive(false);
            float high = Mathf.Max(2.1f, a.At.y + 1f); // it comes down with them
            air.localPosition = new Vector3(0f, high, Entrances.Behind);
            front.localPosition = new Vector3(0f, high, Entrances.Before);

            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, a.Flash, aspect));
            Shader.SetGlobalVector(show, new Vector4(clock, way * all, 0.55f, 0f));
            Shader.SetGlobalVector(key, a.Key);
            Shader.SetGlobalVector(left, a.Left);
            Shader.SetGlobalVector(right, a.Right);
            Shader.SetGlobalVector(act, new Vector4((float)e, (float)e, clock, 1f));
            Shader.SetGlobalVector(cue, a.Cue);
            Shader.SetGlobalVector(man, new Vector4(a.At.x * way, a.At.y, a.At.z, way));
            fx.Rush = 0f;
            fx.Fringe = 0.15f + 0.5f * a.Shake;
        }

        /// <summary>The camera, and how it shakes: 0 to 1.</summary>
        void Shoot(Vector3 at, Vector3 look, float fov, float roll, float shake, float t)
        {
            Vector3 Shiver(float n) => new Vector3(Mathf.PerlinNoise(t * 27f, n) - 0.5f, Mathf.PerlinNoise(n, t * 27f) - 0.5f, 0f) * shake;
            cam.transform.localPosition = at + Shiver(3.3f) * 0.12f;
            cam.transform.localRotation = Quaternion.LookRotation(look + Shiver(8.8f) * 0.14f - at) * Quaternion.Euler(0f, 0f, roll + (Mathf.PerlinNoise(t * 23f, 5.5f) - 0.5f) * 6f * shake);
            cam.fieldOfView = fov;
            float tall = 2.1f * Far * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); // a bit more than the picture
            behind.localScale = new Vector3(tall * Mathf.Max(0.5f, cam.aspect), tall, 1f);
        }

        /// <summary>Where their noses meet, on the screen, in pixels from the top left.</summary>
        public Vector2 Middle
        {
            get
            {
                Vector3 s = cam.WorldToScreenPoint(root.transform.TransformPoint(new Vector3(0f, FaceOff.High, 0f)));
                return new Vector2(s.x, Screen.height - s.y);
            }
        }
    }
}
