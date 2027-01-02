using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>
    /// Looks at the field from the side, from far away with a long lens, so that it's nearly flat but near and far still
    /// slide past each other.
    /// </summary>
    public sealed class SiegeCamera
    {
        const float Lens = 25f, Tilt = 4.5f;
        /// <summary>Metres across the screen, at least.</summary>
        public const float Closest = 26f, Whole = 100f;

        public readonly UnityEngine.Camera Eye;
        /// <summary>What it is on its way to: the middle of the picture, and how many metres wide that is.</summary>
        public Vector2 Focus;
        public float Wide;
        Vector2 at;
        float width, shake;

        public SiegeCamera(Transform root)
        {
            Eye = Make.Cam(root, "Eye", new Color(0.7f, 0.76f, 0.86f));
            Eye.orthographic = false;
            Eye.fieldOfView = Lens;
            Eye.nearClipPlane = 5f;
            Eye.farClipPlane = 1200f;
            var fx = Eye.GetComponent<PostFx>();
            if (fx != null) { fx.Set(0.42f, 0.95f, 0.24f, 1.12f, 0.14f); fx.Occlusion = 0.7f; }
            All();
            Jump();
        }

        float Aspect => Mathf.Max(0.5f, Eye.aspect);
        /// <summary>The whole field fits at this width, also on a narrow screen.</summary>
        float Widest => Mathf.Max(Whole, 44f * Aspect);
        public bool SeesAll => Wide > Widest * 0.86f;

        /// <summary>The whole field.</summary>
        public void All() { Wide = Widest; Focus = Vector2.zero; Keep(); }

        /// <summary>One side's castle.</summary>
        public void Home(int side) { Wide = Mathf.Min(Widest, 58f); Focus = new Vector2(-Field.Way(side) * 30f, 0f); Keep(); }

        public void Jump() { at = Focus; width = Wide; }
        public void Shake(float by) => shake = Mathf.Min(1.2f, shake + by);

        /// <summary>Closer or further, while this point stays where it is on screen.</summary>
        public void Zoom(float by, Vector2 around)
        {
            float to = Mathf.Clamp(Wide * Mathf.Pow(0.86f, by), Closest, Widest);
            Focus = around + (Focus - around) * (to / Wide);
            Wide = to;
            Keep();
        }

        public void Pan(Vector2 by) { Focus += by; Keep(); }

        /// <summary>Never past the ends of the field. The bar and its tabs are at the bottom, so the ground stays above them.</summary>
        void Keep()
        {
            float tall = Wide / Aspect, side = Mathf.Max(0f, (Widest + 14f - Wide) / 2f);
            Focus.x = Mathf.Clamp(Focus.x, -side, side);
            float low = tall * 0.225f;
            Focus.y = Mathf.Clamp(Focus.y, low, Mathf.Max(low, 36f - tall * 0.3f));
        }

        public void Update(float dt)
        {
            Keep();
            float k = 1f - Mathf.Exp(-9f * dt);
            at = Vector2.Lerp(at, Focus, k);
            width = Mathf.Lerp(width, Wide, k);
            shake = Mathf.Max(0f, shake - dt * (0.6f + shake * 2f));
            float away = width / Aspect / 2f / Mathf.Tan(Lens / 2f * Mathf.Deg2Rad), t = Time.time * 23f;
            var turn = Quaternion.Euler(Tilt, 0f, 0f);
            var off = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * shake * width * 0.022f;
            Eye.transform.localPosition = (Vector3)at + turn * Vector3.back * away + off;
            Eye.transform.localRotation = turn;
        }

        /// <summary>From the middle of the screen in screen heights (see Controls.Pointer) to the field, at the front of the castles.</summary>
        public Vector2 ToField(Vector2 screen)
        {
            var ray = Eye.ViewportPointToRay(new Vector3(screen.x / Aspect + 0.5f, screen.y + 0.5f, 0f));
            float t = (-SiegeArt.Deep - ray.origin.z) / ray.direction.z;
            return ray.origin + ray.direction * t;
        }

        /// <summary>From the field to the virtual screen that UI draws on.</summary>
        public Vector2 ToScreen(Vector2 field, float z = -SiegeArt.Deep)
        {
            var v = Eye.WorldToViewportPoint(Eye.transform.parent.TransformPoint(new Vector3(field.x, field.y, z)));
            return new Vector2(v.x * UI.W, (1f - v.y) * UI.H);
        }

        /// <summary>UI units to a metre.</summary>
        public float Scale => UI.W / width;
    }
}
