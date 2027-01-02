using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>
    /// The two mirrors the driver keeps an eye on the officer with. Each has a small camera of its own that looks back; they take
    /// turns, one a frame.
    /// </summary>
    public sealed class CauseMirrors
    {
        static readonly int textureId = Shader.PropertyToID("_MainTex");
        readonly Camera eye;
        readonly MeshRenderer[] glass;
        readonly RenderTexture[] pictures;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int turn, wait;

        public CauseMirrors(Transform root, CauseWagon wagon)
        {
            glass = new[] { wagon.MirrorGlass, wagon.SideGlass };
            pictures = new[] { New(448, 101), New(256, 162) };
            for (int i = 0; i < 2; i++)
            {
                block.SetTexture(textureId, pictures[i]);
                glass[i].SetPropertyBlock(block);
            }
            eye = new GameObject("Mirrors").AddComponent<Camera>();
            eye.transform.SetParent(root, false);
            eye.enabled = false; // it is told when
            eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black;
            eye.allowHDR = false; eye.allowMSAA = false; eye.useOcclusionCulling = false;
            eye.farClipPlane = 160f;
        }

        static RenderTexture New(int wide, int high) => new RenderTexture(wide, high, 24, RenderTextureFormat.Default) { name = "Mirror", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        public void Drop()
        {
            if (eye != null) eye.targetTexture = null;
            foreach (var p in pictures) { p.Release(); Object.Destroy(p); }
        }

        /// <summary>Just before the driver's camera draws.</summary>
        public void Look(CauseWagon wagon)
        {
            if (!PostFx.On && ++wait % 3 != 0) return; // for computers that have a hard enough time already
            turn = 1 - turn;
            var car = wagon.Root;
            bool side = turn == 1;
            // What was put behind the middle mirror turned it out of the way: then it shows the back seat.
            var at = side ? new Vector3(-1.00f, 1.12f, 0.93f) : Car.Spots[Car.Mirror].At + new Vector3(0f, 0f, -0.03f);
            var way = side ? Quaternion.Euler(4f, 187f, 0f) : Quaternion.Euler(3f, 178f + 40f * wagon.Open(Car.Mirror), 0f);
            eye.transform.SetPositionAndRotation(car.position + car.rotation * at, car.rotation * way);
            eye.nearClipPlane = side ? 0.10f : 0.22f;
            eye.fieldOfView = side ? 27f : 15.5f;
            eye.aspect = side ? 126f / 80f : 240f / 54f;
            eye.targetTexture = pictures[turn];
            eye.Render();
        }
    }
}
