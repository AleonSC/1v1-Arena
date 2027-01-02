using Doodle.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Doodle
{
    /// <summary>Puts what DoodleArt draws on the screen: one mesh, made anew for every picture, and a camera that looks straight down on it.</summary>
    public sealed class DoodleView
    {
        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        readonly Ink ink = new Ink();
        readonly Mesh mesh;
        readonly Material look;
        readonly Camera eye;
        int fits; // that many corners

        public readonly DoodleArt Art;

        public DoodleView(Transform root)
        {
            Art = new DoodleArt(ink);
            ink.Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            mesh = new Mesh { name = "Draw the Line", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            look = Make.Unlit(Color.white);
            var sheet = new GameObject("Paper");
            sheet.transform.SetParent(root, false);
            sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = sheet.AddComponent<MeshRenderer>();
            shown.sharedMaterial = look;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;

            eye = Make.Cam(root, "Desk camera", new Color(DoodleArt.Desk.x, DoodleArt.Desk.y, DoodleArt.Desk.z));
            Object.Destroy(eye.GetComponent<PostFx>()); // it's drawn as it should look
            eye.allowHDR = false;
            eye.orthographic = true;
            eye.nearClipPlane = 0.1f; eye.farClipPlane = 20f;
            Fit();
        }

        /// <summary>The whole sheet fits, whatever shape the window has.</summary>
        void Fit()
        {
            float wide = Screen.width / (float)Mathf.Max(1, Screen.height);
            Art.Half.y = Mathf.Max(440f, 520f / wide);
            Art.Half.x = Art.Half.y * wide;
            eye.orthographicSize = Art.Half.y;
            eye.transform.localPosition = new Vector3(0f, Art.Up, -10f);
        }

        /// <summary>From the middle of the screen, in screen heights with y going up, to a place on the sheet.</summary>
        public Vector2 ToSheet(Vector2 p) => new Vector2(500f + p.x * 2f * Art.Half.y, 320f - Art.Up - p.y * 2f * Art.Half.y);
        /// <summary>From there to a place on the HUD, 1080 high.</summary>
        public Vector2 ToHud(Vector2 p) => new Vector2(UI.W / 2f + (p.x - 500f) / (2f * Art.Half.y) * 1080f, 540f + (p.y - 320f + Art.Up) / (2f * Art.Half.y) * 1080f);

        public void Draw(Game g)
        {
            Fit();
            Art.Draw(g);
            if (ink.Count > fits) Grow(ink.Corners.Length);
            mesh.SetVertexBufferData(ink.Corners, 0, 0, ink.Count, 0, Quietly);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, ink.Count), Quietly);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(9000f, 9000f, 2f));
        }

        void Grow(int corners)
        {
            fits = corners;
            mesh.Clear();
            mesh.SetVertexBufferParams(corners, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4));
            mesh.SetIndexBufferParams(corners, IndexFormat.UInt32);
            var all = new uint[corners];
            for (uint i = 0; i < all.Length; i++) all[i] = i;
            mesh.SetIndexBufferData(all, 0, 0, corners, Quietly);
            mesh.subMeshCount = 1;
        }

        public void Free() { Object.Destroy(mesh); Object.Destroy(look); }
    }
}
