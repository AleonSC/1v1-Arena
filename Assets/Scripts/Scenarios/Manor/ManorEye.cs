using Manor.Sim;
using UnityEngine;

namespace Manor
{
    /// <summary>A camera that looks at one side of the game, onto a film of 240 lines. The room behind it all is a picture (ManorRoom.shader).</summary>
    public sealed class ManorEye
    {
        const float Back = 30f;
        static readonly int light = Shader.PropertyToID("_Light"), own = Shader.PropertyToID("_Own"), flame = Shader.PropertyToID("_Flame");

        public readonly Camera Camera;
        public readonly RenderTexture Film;
        readonly GameObject quad;
        readonly Material room;
        /// <summary>For the picture that is made of it: how bright, how much of it is static, how much is red.</summary>
        public float Bright = 1f, Static, Red;
        public readonly bool House;
        /// <summary>Which room and which camera it showed last, and when it got into that room.</summary>
        public int Was = -1;
        public float Since = -9f;

        public ManorEye(Transform parent, bool house)
        {
            House = house;
            var go = new GameObject(house ? "Camera (house)" : "Camera (guest)");
            go.transform.SetParent(parent, false);
            Film = new RenderTexture(ManorLook.Wide, ManorLook.High, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = house ? "House film" : "Guest film", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            Camera = go.AddComponent<Camera>();
            Camera.enabled = false; // it is told when
            Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = Color.black;
            Camera.allowHDR = Camera.allowMSAA = false; Camera.renderingPath = RenderingPath.Forward; Camera.useOcclusionCulling = false;
            Camera.nearClipPlane = 0.08f; Camera.farClipPlane = 60f; Camera.cullingMask = 1;
            Camera.targetTexture = Film; Camera.aspect = Shot.Wide;

            room = ManorLook.Paint("ManorRoom");
            var mesh = new Mesh { name = "Backdrop", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new System.Collections.Generic.List<Vector3> { new Vector3(-1f, -1f, 0f), new Vector3(-1f, 1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1f, -1f, 0f) });
            mesh.SetUVs(0, new System.Collections.Generic.List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            quad = new GameObject("Backdrop");
            quad.transform.SetParent(go.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0f, Back);
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = quad.AddComponent<MeshRenderer>();
            r.sharedMaterial = room; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>Takes its place in a room.</summary>
        /// <param name="lights">The evenness, the lamps, the fires, the moon.</param>
        /// <param name="lighter">Where the guest's is, and how bright.</param>
        public void Look(Room r, int cam, Vector4 lights, bool green, float shot, Vector4 lighter)
        {
            var s = Sim.House.Shots[(int)r][cam];
            Vector3 at = new Vector3(s.At.x, s.At.y, -s.At.z), to = new Vector3(s.To.x, s.To.y, -s.To.z);
            From(at, to, s.Fov, true);
            room.SetTexture("_Room", ManorLook.Backdrop(r, cam));
            room.SetVector(light, lights); room.SetVector(own, new Vector4(green ? 1f : 0f, shot, Back, ManorLook.Far)); room.SetVector(flame, lighter);
        }

        public void From(Vector3 at, Vector3 to, float fov, bool backdrop)
        {
            Camera.transform.localPosition = at; Camera.transform.localRotation = Quaternion.LookRotation(to - at, Vector3.up);
            Camera.fieldOfView = fov;
            float t = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Back;
            quad.transform.localScale = new Vector3(t * Shot.Wide, t, 1f);
            Show(backdrop);
        }

        void Show(bool on) { if (quad.activeSelf != on) quad.SetActive(on); }
        /// <summary>Its backdrop is out of the way, for another eye.</summary>
        public void Hide() => Show(false);
        public void Shoot() => Camera.Render();

        public void Free()
        {
            if (Camera != null) Camera.targetTexture = null;
            Film.Release();
            Object.Destroy(Film); Object.Destroy(room);
        }
    }

    /// <summary>Puts one film, or two next to each other, on the screen (ManorFilm.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ManorPicture : MonoBehaviour
    {
        public ManorEye[] Eyes;
        public float Clock;
        Material material;
        Camera shown;

        void Awake() => shown = GetComponent<Camera>();

        /// <summary>Where one of them is, 0 to 1 from the top left. It is always 16 : 9.</summary>
        public static Rect Place(int i, int of)
        {
            float w = Mathf.Max(1, Screen.width) / (float)of, h = Mathf.Max(1, Screen.height), high = Mathf.Min(h, w / Shot.Wide), wide = high * Shot.Wide;
            return new Rect((i * w + (w - wide) * 0.5f) / (w * of), (h - high) * 0.5f / h, wide / (w * of), high / h);
        }

        static Vector4 Upright(Rect r) => new Vector4(r.x, 1f - r.y - r.height, r.width, r.height);

        RenderTexture Grade(ManorEye e)
        {
            var t = RenderTexture.GetTemporary(ManorLook.Wide, ManorLook.High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            material.SetVector("_State", new Vector4(e.Bright, e.Static, e.Red, Clock % 97f));
            material.SetVector("_Kind", new Vector4(e.House ? 1f : 0f, ManorLook.Wide, ManorLook.High, 0f));
            Graphics.Blit(e.Film, t, material, 0);
            return t;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Eyes == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = ManorLook.Paint("ManorFilm");
            var first = Grade(Eyes[0]);
            var second = Eyes.Length > 1 ? Grade(Eyes[1]) : null;
            material.SetVector("_Place0", Upright(Place(0, Eyes.Length)));
            material.SetVector("_Place1", second != null ? Upright(Place(1, 2)) : Vector4.zero);
            material.SetTexture("_Other", second != null ? second : (Texture)Texture2D.blackTexture);
            material.SetVector("_Out", new Vector4(1f / Mathf.Max(1, shown.pixelWidth), 1f / Mathf.Max(1, shown.pixelHeight), QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f, 0f));
            Graphics.Blit(first, destination, material, 1);
            RenderTexture.ReleaseTemporary(first);
            if (second != null) RenderTexture.ReleaseTemporary(second);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
