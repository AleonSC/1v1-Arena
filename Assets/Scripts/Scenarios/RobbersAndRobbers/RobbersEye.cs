using Robbers.Sim;
using UnityEngine;

namespace Robbers
{
    /// <summary>
    /// What films it: a camera that never moves and has RobbersInk write down what there is on a film larger than the screen, and another one
    /// that has RobbersPage paint that. And what the two shaders have to know about who sees how far, and whose light falls where.
    /// </summary>
    public sealed class RobbersEye
    {
        /// <summary>As in Art/RobbersAndRobbers and the mock-up: from the south, high up and far away.</summary>
        const float Far = 60f, Up = 54f;
        /// <summary>What has to fit into the picture: half of the width, and of the height, at that distance.</summary>
        const float HalfWide = 17.42f, HalfHigh = 9.8f;

        public readonly Camera World;
        readonly Camera shown;
        readonly RobbersPage page;
        RenderTexture film;
        Vector3 rest;
        float shake;

        // How far one sees: 0 and 1 the two, 2 to 5 the guards' torches
        const int Wide = 2048, Rows = 2 + Rules.Guards;
        readonly Color32[] sight = new Color32[Wide * Rows];
        Texture2D sights;
        readonly Vector3[] from = new Vector3[Rows];
        readonly bool[] was = new bool[Rows];
        readonly Vector4[] eyes = new Vector4[2], torches = new Vector4[Rules.Guards], lamps = new Vector4[4];
        static readonly int eyesId = Shader.PropertyToID("_RobbersEyes"), torchId = Shader.PropertyToID("_RobbersTorch"), lampsId = Shader.PropertyToID("_RobbersLamps"),
            allId = Shader.PropertyToID("_RobbersAll"), sunId = Shader.PropertyToID("_RobbersSun");

        public float Aspect => Mathf.Max(0.5f, shown.aspect);

        public RobbersEye(Transform parent)
        {
            var go = new GameObject("Camera (house)");
            go.transform.SetParent(parent, false);
            World = go.AddComponent<Camera>();
            World.clearFlags = CameraClearFlags.SolidColor;
            World.backgroundColor = new Color(RobbersLook.Color("lawn") * 16f + 2f, 4f, 0f, 0f);
            World.allowHDR = World.allowMSAA = false; // numbers can't be mixed
            World.renderingPath = RenderingPath.Forward;
            World.nearClipPlane = 30f; World.farClipPlane = 110f;
            World.cullingMask = 1;
            World.depth = -10;
            float up = Up * Mathf.Deg2Rad;
            rest = new Vector3(0f, Far * Mathf.Sin(up), -0.75f - Far * Mathf.Cos(up));
            World.transform.localPosition = rest;
            World.transform.localRotation = Quaternion.Euler(Up, 0f, 0f);

            shown = Make.Cam(parent, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            page = shown.gameObject.AddComponent<RobbersPage>();
            sights = new Texture2D(Wide, Rows, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);

        /// <summary>looks: whose eyes see the house. open: how far his torch is turned up, by guard, 0 to 1. at, yaw: where the picture shows them.</summary>
        public void Show(Game g, bool[] looks, bool all, Vector2[] at, float[] yaw, float[] torch, float now, float dt)
        {
            int w = Mathf.Max(1, shown.pixelWidth), h = Mathf.Max(1, shown.pixelHeight);
            float over = Mathf.Clamp(2160f / h, 1f, 2f);
            int fw = Mathf.RoundToInt(w * over), fh = Mathf.RoundToInt(h * over);
            if (film == null || film.width != fw || film.height != fh)
            {
                Drop();
                film = new RenderTexture(fw, fh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Robbers film", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false };
            }
            World.targetTexture = film;
            World.aspect = Aspect;
            World.fieldOfView = 2f * Mathf.Atan(Mathf.Max(HalfHigh, HalfWide / Aspect) / Far) * Mathf.Rad2Deg;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            World.transform.localPosition = rest + World.transform.localRotation * new Vector3(Mathf.Sin(now * 71f), Mathf.Sin(now * 83f + 1f), 0f) * (0.16f * shake * shake);
            page.Film = film; page.Over = over; page.Now = now;

            bool changed = false;
            for (int p = 0; p < 2; p++)
            {
                eyes[p] = new Vector4(at[p].x, at[p].y, looks[p] ? 1f : 0f, 0f);
                if (looks[p] && !all) changed |= See(p, at[p], 0f, 180f, 99f, g.Open);
            }
            for (int i = 0; i < Rules.Guards; i++)
            {
                float far = Rules.Torch * torch[i];
                torches[i] = new Vector4(at[2 + i].x, at[2 + i].y, far, g.G[i].Mode == Mode.Chase || g.G[i].Mode == Mode.Go || g.G[i].Mode == Mode.Wonder ? 1f : 0f);
                if (far > 0f) changed |= See(2 + i, at[2 + i], yaw[2 + i], Rules.TorchHalf, far, g.Open);
            }
            int n = 0;
            for (int i = 0; i < lamps.Length; i++) lamps[i] = Vector4.zero;
            for (int r = 0; r < House.Rooms && n < lamps.Length; r++) if (g.Lit[r] > 0f) { var s = House.Size((Room)r); lamps[n++] = new Vector4(s.xMin, s.yMin, s.xMax, s.yMax); }
            if (changed) { sights.SetPixels32(sight); sights.Apply(false); }
            Shader.SetGlobalTexture("_RobbersSight", sights);
            Shader.SetGlobalVectorArray(eyesId, eyes);
            Shader.SetGlobalVectorArray(torchId, torches);
            Shader.SetGlobalVectorArray(lampsId, lamps);
            Shader.SetGlobalVector(allId, new Vector4(all ? 1f : 0f, 0f, 0f, 0f));
            Shader.SetGlobalVector(sunId, new Vector4(-Sun.x, -Sun.y, -Sun.z, now));
        }

        /// <summary>Which way the moon's light goes.</summary>
        public static readonly Vector3 Sun = new Vector3(5f, -14f, 4f).normalized;

        /// <summary>How far it is to the next wall (or whatever else hides somebody from a torch) all the way round.</summary>
        bool See(int row, Vector2 at, float yaw, float half, float far, bool open)
        {
            var key = new Vector3(at.x, at.y, yaw + (half < 180f ? far : 0f) * 1000f);
            if ((key - from[row]).sqrMagnitude < 1e-7f && was[row] == open && far > 0f && from[row] != Vector3.zero) return false;
            from[row] = key; was[row] = open;
            bool torch = half < 180f;
            for (int i = 0; i < Wide; i++)
            {
                float a = ((i + 0.5f) / Wide - 0.5f) * 360f, off = Mathf.Abs(Mathf.DeltaAngle(a, yaw)), d = 0f;
                if (off < half) d = House.Ray(at, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)), torch ? far + 0.5f : 60f, torch, open);
                float v = Mathf.Clamp(d, 0f, 63.9f) / 64f * 255f;
                int high = (int)v;
                sight[row * Wide + i] = new Color32((byte)high, (byte)Mathf.RoundToInt((v - high) * 255f), 0, 255);
            }
            return true;
        }

        /// <summary>Where something in the world is on the HUD (1080 high).</summary>
        public Vector2 Spot(Vector3 at)
        {
            var v = World.WorldToViewportPoint(at);
            return new Vector2(v.x * UI.W, (1f - v.y) * 1080f);
        }

        /// <summary>What somebody points at on the floor. at: as from Controls.LocalPointer.</summary>
        public Vector2 Floor(Vector2 at)
        {
            float t = Mathf.Tan(World.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f;
            var way = World.transform.localRotation * new Vector3(at.x * t, at.y * t, 1f);
            var hit = rest + way * (rest.y / Mathf.Max(0.01f, -way.y));
            return new Vector2(hit.x, hit.z);
        }

        void Drop()
        {
            if (film == null) return;
            if (World != null) World.targetTexture = null;
            film.Release();
            Object.Destroy(film);
            film = null;
        }

        public void Free() { Drop(); if (sights != null) Object.Destroy(sights); sights = null; }
    }

    /// <summary>Paints what that saw (Resources/RobbersAndRobbers/RobbersPage.shader).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RobbersPage : MonoBehaviour
    {
        public RenderTexture Film;
        public float Over = 1f, Now;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Film == null) { Graphics.Blit(source, destination); return; }
            if (material == null)
            {
                material = new Material(RobbersLook.Get("RobbersPage")) { hideFlags = HideFlags.DontSave };
                material.SetTexture("_Table", RobbersLook.Table);
                material.SetTexture("_Grain", RobbersLook.Grain);
            }
            // Lines and brushes are as large on every screen
            material.SetVector("_Page", new Vector4(Film.height / 2160f, Over, Now, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f));
            var lines = RenderTexture.GetTemporary(Film.width, Film.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            lines.filterMode = FilterMode.Bilinear;
            Graphics.Blit(Film, lines, material, 0);
            material.SetTexture("_Lines", lines);
            Graphics.Blit(Film, destination, material, 1);
            RenderTexture.ReleaseTemporary(lines);
        }

        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
