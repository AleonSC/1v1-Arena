using UnityEngine;

namespace Shoulder
{
    /// <summary>The truck's two mirrors: all the driver sees of whoever climbs up behind them. Each has a small camera; they take turns, one a frame.</summary>
    public sealed class ShoulderMirrors
    {
        static readonly int textureId = Shader.PropertyToID("_MainTex");
        /// <summary>Left and right: the middle of the glass, and which way it faces.</summary>
        static readonly Vector3[] at = { new Vector3(-1.62f, 2.50f, 1.78f), new Vector3(1.46f, 2.40f, 2.90f) }, face = { new Vector3(0.311f, 0.041f, -0.949f), new Vector3(-0.315f, -0.034f, -0.948f) };
        static readonly float[] open = { 47f, 40f }, shape = { 0.46f / 0.70f, 0.36f / 0.46f };

        readonly Camera eye;
        readonly RenderTexture[] pictures;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int turn, wait;

        /// <summary>For Tools/ShoulderPress, which takes the picture itself.</summary>
        public Camera Camera => eye;

        public ShoulderMirrors(Transform root, MeshRenderer left, MeshRenderer right)
        {
            pictures = new[] { New(320, 486, "Left mirror"), New(256, 328, "Right mirror") };
            block.SetTexture(textureId, pictures[0]); left.SetPropertyBlock(block);
            block.SetTexture(textureId, pictures[1]); right.SetPropertyBlock(block);
            eye = new GameObject("Mirrors").AddComponent<Camera>();
            eye.transform.SetParent(root, false);
            eye.enabled = false; // it is told when
            eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black;
            eye.allowHDR = true; eye.allowMSAA = false; eye.useOcclusionCulling = false;
            eye.nearClipPlane = 0.2f; eye.farClipPlane = 700f;
        }

        static RenderTexture New(int wide, int high, string name) => new RenderTexture(wide, high, 24, RenderTextureFormat.DefaultHDR) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        public void Destroy()
        {
            if (eye != null) eye.targetTexture = null;
            foreach (var p in pictures) { p.Release(); Object.Destroy(p); }
        }

        /// <summary>Puts the camera behind one of them. rig: what the truck rocks with; from: where the driver's eyes are.</summary>
        public void Point(int i, Transform rig, Vector3 from)
        {
            Vector3 d = (at[i] - from).normalized, n = face[i].normalized;
            d -= n * (2f * Vector3.Dot(d, n));
            // Their head moves the picture only a little, as if the glass were further off
            var still = i == 0 ? new Vector3(-0.255f, 0.03f, -0.966f) : new Vector3(0.20f, -0.01f, -0.98f);
            d = Vector3.Lerp(still.normalized, d, 0.35f).normalized;
            eye.transform.SetPositionAndRotation(rig.TransformPoint(at[i] + d * 0.1f), rig.rotation * Quaternion.LookRotation(d));
            eye.fieldOfView = open[i]; eye.aspect = shape[i];
            eye.targetTexture = pictures[i];
        }

        /// <summary>Just before the driver's camera draws.</summary>
        public void Look(Transform rig, Vector3 from)
        {
            if (!PostFx.On && ++wait % 3 != 0) return; // for computers that have a hard enough time already
            turn = 1 - turn;
            Point(turn, rig, from);
            eye.Render();
        }
    }
}
