using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>One player's eye: behind their shoulder, looking along the belt to where it all comes from. It goes along with them a little, and nods at a knock.</summary>
    public sealed class BeltEye
    {
        readonly int player;
        readonly PostFx post;
        float intro, knock, near, along;

        public readonly Camera Camera;
        /// <summary>Which way it looks, seen from the station: that is what "ahead" means for a hand.</summary>
        public static readonly float Yaw = Mathf.Atan2(ToX - FromX, ToZ - FromZ);
        const float FromX = 0.72f, FromY = 2.06f, FromZ = -1.72f, ToX = -0.22f, ToY = 0.98f, ToZ = 0.18f;

        public BeltEye(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.80f, 0.82f, 0.82f));
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 40f;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.22f, 0.96f, 0.20f, 1.06f, 0.10f);
            post.Occlusion = 0.45f;
        }

        public void Jump(bool arrived) { intro = arrived ? 1f : 0f; knock = near = along = 0f; }
        public void Knock(float much) => knock = Mathf.Min(1f, knock + much);

        /// <summary>The place and the angle that Art/MixedSignals/look.py has too.</summary>
        public void Draw(Sorting g, Stick hand, bool started, float dt)
        {
            float real = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            intro = Mathf.MoveTowards(intro, 1f, real * (started ? 1.0f : 0.25f));
            knock = Mathf.MoveTowards(knock, 0f, real * 3f);
            near = Mathf.Lerp(near, g.Over ? 1f : 0f, 1f - Mathf.Exp(-real * 1.5f));
            along = Mathf.Lerp(along, g.Over ? 0f : Mathf.Clamp(hand.X, -1.5f, 1.5f) * 0.32f, 1f - Mathf.Exp(-real * 3f));
            float u = Mathf.SmoothStep(0f, 1f, intro);
            var eye = new Vector3(along + FromX, FromY, FromZ); var to = new Vector3(along + ToX, ToY, ToZ);
            // Told: up to whoever stands there, and across to the other one
            if (Report.Told(g)) told = Mathf.Lerp(told, 1f, 1f - Mathf.Exp(-real * 2f)); else told = 0f;
            eye = Vector3.Lerp(new Vector3(2.3f, 1.65f, -1.9f), eye, u) + new Vector3(0.25f, 0.05f, -0.35f) * near + new Vector3(0.3f, -0.15f, -0.35f) * told;
            to = Vector3.Lerp(new Vector3(-1.6f, 1.0f, 0.1f), to, u) + new Vector3(0.1f, 0.25f, 0.2f) * told;
            eye.y += 0.03f * knock * Mathf.Sin(knock * 22f);
            Camera.transform.position = Stage.World(player, eye);
            Camera.transform.rotation = Stage.Facing(player) * Quaternion.LookRotation(to - eye);
            Camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(30f * Mathf.Deg2Rad) / Mathf.Min(Camera.aspect, 1.30f) * (1.25f + 0.3f * Mathf.Max(0f, 1.30f - Camera.aspect))) * Mathf.Rad2Deg;
        }
        float told;
    }
}
