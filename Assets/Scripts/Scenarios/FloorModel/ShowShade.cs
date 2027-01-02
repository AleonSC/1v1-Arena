using UnityEngine;

namespace Showroom
{
    /// <summary>What the guard's flashlight falls on first, as a picture from where it is. The shader cuts its shadows from that: see Inlay.cginc.</summary>
    public sealed class ShowShade
    {
        /// <summary>Dots across, and the angle it covers: a little more than the light has.</summary>
        public const int Size = 1024;
        public const float Angle = 38f;

        readonly Camera camera;
        readonly RenderTexture map;
        readonly Shader depth;

        public ShowShade(Transform world)
        {
            depth = Resources.Load<Shader>("FloorModel/ShowDepth");
            map = new RenderTexture(Size, Size, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = "Flashlight", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var go = new GameObject("Flashlight");
            go.transform.SetParent(world, false);
            camera = go.AddComponent<Camera>();
            camera.enabled = false; // only when it is asked to
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.white;
            camera.fieldOfView = Angle; camera.aspect = 1f; camera.nearClipPlane = 0.05f; camera.farClipPlane = 40f;
            camera.allowMSAA = false; camera.allowHDR = false; camera.renderingPath = RenderingPath.Forward;
            camera.cullingMask = ~(1 << ShowView.Held);
            camera.targetTexture = map;
        }

        public void Draw(Vector3 at, Quaternion turn)
        {
            camera.transform.SetPositionAndRotation(at, turn);
            camera.RenderWithShader(depth, "");
            Shader.SetGlobalTexture("_TorchMap", map);
        }

        public void Destroy() { camera.targetTexture = null; map.Release(); Object.Destroy(map); }
    }
}
