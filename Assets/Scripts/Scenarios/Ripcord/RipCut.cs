using Den.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>
    /// Whoever shouts, close by: a camera that sees nothing but them, far away from everything else, and draws a picture of them for
    /// RipPage to lay over the fight. The second player comes in from the right; the first is the mirror image of that.
    /// </summary>
    public sealed class RipCut
    {
        const int Layer = Make.HeldLayer;
        /// <summary>Everything is measured from here, where nobody ever gets to.</summary>
        static readonly Vector3 Away = new Vector3(0f, 420f, 0f);
        /// <summary>Which way the light should fall on them, and where the camera stands, looks, and how it's held.</summary>
        static readonly Vector3 Light = new Vector3(0.62f, -0.50f, 0.55f), Eye = new Vector3(-0.02f, 0.74f, -1.62f), To = new Vector3(0.10f, 0.84f, 0f);
        const float Fov = 38.7f, Roll = -5f, Drawn = 16f / 9f;

        readonly Camera cam;
        readonly RipPage page;
        RenderTexture picture;

        public RipCut(Transform parent)
        {
            cam = Make.Cam(parent, "Portrait", Color.clear);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 8f;
            cam.cullingMask = 1 << Layer;
            cam.depth = -5; // before the other one, which needs its picture
            cam.enabled = false;
            page = RipPage.On(cam);
            page.Portrait = true;
        }

        public void Destroy() { cam.targetTexture = null; if (picture != null) { picture.Release(); Object.Destroy(picture); } }

        public void Off() { if (cam.enabled) cam.enabled = false; }

        /// <summary>Puts them there and has their picture taken. sun: which way the light goes for everybody else.</summary>
        public void Show(RipKid kid, int who, Yell yell, float since, float t, Vector3 sun, RipPage on)
        {
            int wide = Mathf.Max(16, Screen.width), high = Mathf.Max(16, Screen.height);
            if (picture == null || picture.width != wide || picture.height != high)
            {
                if (picture != null) { cam.targetTexture = null; picture.Release(); Object.Destroy(picture); }
                picture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Ripcord portrait", hideFlags = HideFlags.DontSave };
                cam.targetTexture = picture;
            }
            float side = who == 1 ? 1f : -1f, aspect = wide / (float)high;
            Vector3 Of(Vector3 v) => new Vector3(v.x * side, v.y, v.z);
            // The sun can't be moved, so they are, camera and all.
            var turn = Quaternion.FromToRotation(Of(Light).normalized, sun);
            // As far from the edge of the picture as ever, however wide that is.
            float shift = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * (aspect - Drawn) * 1.62f, push = 0.05f * Mathf.Clamp01(since);
            Vector3 aside = Vector3.right * shift, eye = Eye + (To - Eye) * push;
            float facing = yell == Yell.Flee ? -150f : yell == Yell.Beast ? -152f : -142f, x = yell == Yell.Flee ? 0.74f : 0.70f;
            kid.Show(Away + turn * Of(new Vector3(x, 0f, 0.05f)), turn * Quaternion.Euler(0f, facing * side, 0f), 1f, t, new Blader { Yell = yell, Since = since, Pulled = 9f, Close = true, Mirrored = who == 0 }, Layer);
            cam.transform.localPosition = Away + turn * Of(eye - aside);
            cam.transform.localRotation = turn * Quaternion.LookRotation(Of(To - Eye)) * Quaternion.Euler(0f, 0f, Roll * side);
            cam.fieldOfView = Fov;
            cam.enabled = true;
            on.Kid = picture;
        }
    }
}
