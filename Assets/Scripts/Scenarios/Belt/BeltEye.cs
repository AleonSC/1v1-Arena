using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>One player's eye: over their own station, always in the same place. It comes down to it at the start, and nods at a knock.</summary>
    public sealed class BeltEye
    {
        readonly int player;
        readonly PostFx post;
        float intro, knock, near;

        public readonly Camera Camera;

        public BeltEye(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.30f, 0.24f, 0.18f));
            Camera.nearClipPlane = 0.2f;
            Camera.farClipPlane = 60f;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.35f, 0.92f, 0.26f, 1.06f, 0.05f);
            post.Occlusion = 0.6f;
        }

        public void Jump(bool arrived) { intro = arrived ? 1f : 0f; knock = near = 0f; }
        public void Knock(float much) => knock = Mathf.Min(1f, knock + much);

        /// <summary>The place and the angle that Art/Belt/look.py has too.</summary>
        public void Draw(Sorting g, bool started, float dt)
        {
            float real = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            intro = Mathf.MoveTowards(intro, 1f, real * (started ? 1.2f : 0.35f));
            knock = Mathf.MoveTowards(knock, 0f, real * 3f);
            float u = Mathf.SmoothStep(0f, 1f, intro);
            near = Mathf.Lerp(near, g.Over ? 1f : 0f, 1f - Mathf.Exp(-real * 1.5f));
            Vector3 eye = Vector3.Lerp(new Vector3(0f, 3.0f, -6.2f), new Vector3(0f, 5.0f, -4.55f), u), to = Vector3.Lerp(new Vector3(0f, 0.6f, 1.6f), new Vector3(0f, 0f, 0.18f), u);
            eye.y += 0.05f * knock * Mathf.Sin(knock * 22f);
            eye.y -= 0.20f * near;
            var mid = new Vector3(Place.Middle(player), 0f, 0f);
            Camera.transform.position = mid + eye;
            Camera.transform.rotation = Quaternion.LookRotation(to - eye);
            Camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(24f * Mathf.Deg2Rad) / Mathf.Min(Camera.aspect, 1.14f)) * Mathf.Rad2Deg;
        }
    }
}
