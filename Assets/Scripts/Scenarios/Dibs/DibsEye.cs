using Dibs.Sim;
using UnityEngine;

namespace Dibs
{
    /// <summary>What films it: from above and behind for as long as they shop, then down through the shop and low behind whoever sits here, and past the car at the end.</summary>
    public sealed class DibsEye
    {
        readonly Camera cam;
        readonly PostFx post;
        Vector3 at, look;
        float roll, fov, shake, swoop, end, fast;
        bool fresh = true;

        public DibsEye(Transform parent)
        {
            cam = Make.Cam(parent, "Camera", new Color(0.02f, 0.05f, 0.07f));
            cam.nearClipPlane = 0.15f; cam.farClipPlane = 420f;
            cam.renderingPath = RenderingPath.Forward;
            post = cam.GetComponent<PostFx>();
            post.Set(0.55f, 0.80f, 0.42f, 1.10f, 0.20f); post.Occlusion = 0.75f;
            post.Dark = new Color(0.90f, 1.00f, 1.06f); post.Light = new Color(1.05f, 1.00f, 0.93f); post.Grain = 0.05f; post.Fringe = 0.12f;
        }

        public Camera Camera => cam;
        public Vector3 At => cam.transform.position;
        /// <summary>It is inside the shop, below the ceiling.</summary>
        public bool Below => at.y < 3.5f && !fresh;
        /// <summary>0 it still looks down on the shop, 1 it runs along.</summary>
        public float Swoop => swoop;

        /// <summary>How far it has gone round the car, once it is over.</summary>
        public float End => end;

        public void Fresh() { fresh = true; swoop = end = shake = 0f; }
        public void Shake(float much) => shake = Mathf.Max(shake, much);

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>who: where the one it runs behind is. rush: how much faster than usual they are.</summary>
        public void Show(Game g, Vector2 who, float high, float rush, float now, float dt)
        {
            float aspect = Mathf.Max(0.6f, cam.aspect);
            // The whole shop has to fit in, however wide the screen is
            float wide = Mathf.Max(1f, 1.6f / aspect);
            Vector3 above = new Vector3(0f, 15.6f, -26.0f) * wide + new Vector3(0f, 0f, 8f * (wide - 1f)), down = new Vector3(0f, 0f, -8.3f);

            swoop = g.Open ? Mathf.MoveTowards(swoop, 1f, dt / 1.05f) : 0f;
            end = g.Over ? Mathf.MoveTowards(end, 1f, dt / 0.9f) : 0f;
            float k = Ease(swoop);
            var behind = new Vector3(who.x * 0.72f + 0.9f, 2.75f + 0.25f * high, who.y - 7.6f);
            var ahead = new Vector3(who.x * 0.45f + 0.1f, 1.25f + 0.35f * high, who.y + 9f);
            // Through the doors, not through the wall
            float door = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(behind.z) - 1.2f) / 2.5f);
            behind.x = Mathf.Lerp(behind.x, Mathf.Clamp(behind.x, -1.5f, 1.5f), door);
            behind.y = Mathf.Lerp(behind.y, 2.2f, door);
            // By the car it looks from the side
            float near = Ease(1f - (Place.Goal - who.y - 3f) / 8f);
            behind = Vector3.Lerp(behind, new Vector3(who.x * 0.5f + 1.3f, 2.9f, who.y - 6f), near); ahead = Vector3.Lerp(ahead, new Vector3(0.25f, 1.1f, Place.Goal), near);

            Vector3 to = Vector3.Lerp(above, behind, k), eye = Vector3.Lerp(down, ahead, k);
            float lens = Mathf.Lerp(43f, 42f, k), tilt = -2.2f * k;
            if (end > 0f)
            {
                float e = Ease(end), a = -0.55f + 0.20f * end;
                var side = new Vector3(0.2f + 5.2f * Mathf.Sin(a), 1.75f, Place.Goal - 5.4f * Mathf.Cos(a));
                to = Vector3.Lerp(to, side, e); eye = Vector3.Lerp(eye, new Vector3(-0.85f, 1.05f, Place.Goal - 0.2f), e); lens = Mathf.Lerp(lens, 40f, e); tilt = Mathf.Lerp(tilt, 0f, e);
            }
            bool stiff = swoop <= 0f || swoop < 1f || end > 0f;
            float along = fresh || stiff ? 1f : 1f - Mathf.Exp(-14f * dt);
            // Up the lot it is never late, only from side to side and up and down
            at = new Vector3(Mathf.Lerp(at.x, to.x, fresh ? 1f : 1f - Mathf.Exp(-9f * dt)), Mathf.Lerp(at.y, to.y, along), to.z);
            look = Vector3.Lerp(look, eye, along);
            fast = Mathf.Lerp(fast, rush, 1f - Mathf.Exp(-6f * dt));
            fov = lens + 9f * fast * k; roll = tilt;
            fresh = false;

            shake = Mathf.MoveTowards(shake, 0f, dt * 1.7f);
            float s = shake * shake;
            var turn = Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, roll + 1.6f * s * Mathf.Sin(now * 51f));
            var off = turn * new Vector3(Mathf.Sin(now * 71f) + 0.5f * Mathf.Sin(now * 113f), Mathf.Sin(now * 83f + 1f), 0f) * (0.13f * s) + turn * new Vector3(Mathf.Sin(now * 1.7f), Mathf.Sin(now * 2.3f), 0f) * (0.025f * k);
            cam.transform.localPosition = at + off; cam.transform.localRotation = turn;
            cam.fieldOfView = Mathf.Min(100f, k > 0f ? Mathf.Max(fov, 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.33f / aspect)) * Mathf.Rad2Deg) : fov);
            post.Rush = 0.25f * fast * k;
        }

        /// <summary>Where something in the world is on the HUD (1080 high). seen: it is in front of the camera.</summary>
        public Vector2 Spot(Vector3 p, out bool seen)
        {
            var v = cam.WorldToViewportPoint(p);
            seen = v.z > 0.2f;
            return new Vector2(v.x * UI.W, (1f - v.y) * 1080f);
        }
    }
}
