using UnityEngine;

namespace Giants
{
    /// <summary>What films it: a camera low behind the ball that looks up the pitch, so that the men tower over it.</summary>
    public sealed class GiantsEye
    {
        /// <summary>Where the light comes from: the floodlights behind the far stand.</summary>
        public static readonly Vector3 Lamp = new Vector3(-20f, 46f, 66f).normalized;

        public readonly Camera World;
        Vector3 eye, look;
        float shake;
        bool fresh = true;

        public GiantsEye(Transform parent)
        {
            World = Make.Cam(parent, "Camera (pitch)", new Color(0.01f, 0.02f, 0.04f));
            World.nearClipPlane = 0.5f; World.farClipPlane = 330f;
            World.fieldOfView = 48f;
            var film = World.GetComponent<PostFx>();
            film.Set(0.62f, 0.84f, 0.46f, 1.10f, 0.14f);
            film.Light = new Color(1.04f, 1f, 0.94f); film.Dark = new Color(0.96f, 1.0f, 1.06f); film.Grain = 0.25f;
        }

        public void Jump() => fresh = true;
        public void Shake(float much) => shake = Mathf.Max(shake, much);

        public void Show(Vector3 ball, float now, float dt)
        {
            Vector3 e = new Vector3(ball.x * 0.93f, 12.5f, ball.z - 22f), l = new Vector3(ball.x * 0.97f, 6.4f, ball.z + 14f);
            float k = fresh ? 1f : 1f - Mathf.Exp(-7f * dt);
            fresh = false;
            eye = Vector3.Lerp(eye, e, k); look = Vector3.Lerp(look, l, k);
            // However hard it is kicked, it doesn't get out of the picture
            eye.z = Mathf.Min(eye.z, ball.z - 20.5f); eye.x = Mathf.Clamp(eye.x, ball.x - 9f, ball.x + 9f);
            look.z = Mathf.Min(look.z, eye.z + 38f); look.x = Mathf.Clamp(look.x, eye.x - 5f, eye.x + 5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.7f);
            var off = new Vector3(Mathf.Sin(now * 70f), Mathf.Cos(now * 61f) * 0.6f, 0f) * (0.55f * shake * shake);
            World.transform.localPosition = eye + off;
            World.transform.localRotation = Quaternion.LookRotation(look - eye);
        }

        /// <summary>Where something is on the HUD (1080 high). z below 0: it is behind us.</summary>
        public Vector3 Spot(Vector3 at)
        {
            var v = World.WorldToViewportPoint(at);
            return new Vector3(v.x * UI.W, (1f - v.y) * 1080f, v.z);
        }
    }
}
