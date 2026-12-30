using UnityEngine;

namespace Tapes
{
    /// <summary>What whoever films holds up to their eye: grey plastic, a big lens, and a red light that says it's on.</summary>
    public sealed class Camcorder
    {
        readonly MeshRenderer body, light;
        readonly Material paint, glow;
        readonly Mesh mesh, lamp;

        public Camcorder(Transform parent)
        {
            Color32 grey = Pix.C(0x4A4658), dark = Pix.C(0x2A2636), pale = Pix.C(0x8E8AA0), glass = Pix.C(0x6FB7E8);
            var s = new Shape();
            s.Of(grey).Block(0f, 0f, 0f, 0.13f, 0.17f, 0.30f); s.Of(dark).Block(0.075f, -0.01f, -0.02f, 0.03f, 0.13f, 0.20f); // body, and the lid the tape goes into
            s.Of(pale).Block(0.092f, 0.03f, 0f, 0.008f, 0.02f, 0.12f); s.Of(Pix.C(0xE0322B)).Block(0.092f, -0.02f, 0.03f, 0.008f, 0.02f, 0.04f);
            s.Of(dark).Rod(new Vector3(0f, 0.01f, 0.14f), new Vector3(0f, 0.01f, 0.26f), 0.075f, 0.085f, 8); s.Of(glass).Rod(new Vector3(0f, 0.01f, 0.255f), new Vector3(0f, 0.01f, 0.265f), 0.06f, 0.055f, 8);
            s.Of(dark).Block(-0.03f, 0.12f, -0.06f, 0.05f, 0.05f, 0.20f); s.Of(pale).Block(0.02f, 0.125f, 0.13f, 0.035f, 0.035f, 0.14f); // finder, microphone
            s.Of(dark).Block(0f, 0.115f, 0.05f, 0.03f, 0.02f, 0.18f);
            mesh = s.Mesh("Camcorder"); paint = TapesLook.Paint("TapeSolid"); paint.SetTexture(TapesLook.Main, TapesLook.Plain); paint.SetVector(TapesLook.Face, new Vector4(0f, 1f, 0f, 0f));
            body = Shape.Hang(parent, "Camcorder", mesh, paint);
            var l = new Shape(); l.Of(Pix.C(0xFF4030)).Block(-0.045f, 0.07f, 0.155f, 0.03f, 0.03f, 0.02f); lamp = l.Mesh("Light");
            glow = TapesLook.Paint("TapeSolid"); glow.SetTexture(TapesLook.Main, TapesLook.Plain); glow.SetVector(TapesLook.Face, new Vector4(0f, 1f, 1f, 0f));
            light = Shape.Hang(body.transform, "Light", lamp, glow, false);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(lamp); Object.Destroy(paint); Object.Destroy(glow); }

        public void Hide() => body.enabled = light.enabled = false;

        /// <summary>In somebody's hands.</summary>
        public void Hold(Kid kid, bool on)
        {
            body.enabled = true; light.enabled = on;
            var turn = kid.Turn(Bone.Head); var t = body.transform;
            t.rotation = Quaternion.LookRotation(turn * Vector3.forward, Vector3.up);
            t.position = kid.Eye + t.rotation * new Vector3(0.05f, 0.0f, 0.19f);
        }
    }
}
