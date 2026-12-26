using Push.Sim;
using UnityEngine;

namespace Push
{
    /// <summary>
    /// One player's eye, above and behind their own end. It drops in at the start, shakes with whatever hits hard, leans in when the
    /// statue gets close to an edge, and goes along to see it fall.
    /// </summary>
    public sealed class PushCamera
    {
        readonly int player;
        readonly PostFx post;
        float shake, near, side, intro, end, kick;

        public readonly Camera Camera;

        public PushCamera(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), Color.black);
            Camera.nearClipPlane = 0.2f;
            Camera.farClipPlane = 120f;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.75f, 0.78f, 0.32f, 1.10f, 0.12f);
            post.Occlusion = 0.8f;
        }

        public void Jump(bool arrived) { intro = arrived ? 1f : 0f; end = shake = near = kick = 0f; }
        public void Shake(float much) => shake = Mathf.Min(1.4f, shake + much);
        /// <summary>A knock backwards.</summary>
        public void Kick(float much) => kick = Mathf.Min(0.8f, kick + much);

        public void Draw(Scene s, float chute, bool started, float dt)
        {
            float way = Game.Way(player), real = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool narrow = Camera.aspect < 1.25f;
            // Everything as if from the red end; turned round at the very end for the blue one
            Vector3 eye = narrow ? new Vector3(0f, 12.0f, -15.0f) : new Vector3(0f, 10.0f, -16.6f), to = narrow ? new Vector3(0f, 0f, -2.8f) : new Vector3(0f, 0.9f, -0.35f);
            float open = narrow ? Mathf.Clamp(61f * 0.89f / Camera.aspect, 50f, 74f) : 45f;
            Vector3 statue = s.Statue; statue.x *= way; statue.z *= way;

            side = Mathf.Lerp(side, chute * way, 1f - Mathf.Exp(-real * 5f));
            eye.x += side * 0.28f; to.x += side * 0.12f;
            float close = s.Over ? 0f : Mathf.InverseLerp(0.45f, 0.95f, Mathf.Abs(statue.z) / Rules.HalfLong);
            near = Mathf.Lerp(near, close, 1f - Mathf.Exp(-real * 1.8f));
            open -= near * 3f;
            to = Vector3.Lerp(to, new Vector3(statue.x * 0.4f, to.y, to.z + Mathf.Sign(statue.z) * 0.8f), near);

            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-real * 9f));
            eye.z -= kick;

            intro = Mathf.MoveTowards(intro, 1f, real * (started ? 0.9f : 0.28f));
            if (intro < 1f)
            {
                // Low over the coins, round the statue and up to its place
                float u = Mathf.SmoothStep(0f, 1f, intro);
                Vector3 from = Quaternion.Euler(0f, Mathf.Lerp(150f, 0f, u), 0f) * new Vector3(0f, 1.6f + 1.2f * u, -Mathf.Lerp(3.4f, 6.8f, u));
                eye = Vector3.Lerp(from, eye, u * u);
                to = Vector3.Lerp(new Vector3(0f, 1.5f, 0f), to, u * u);
                open = Mathf.Lerp(narrow ? 62f : 48f, open, u);
            }
            if (s.Over && s.Winner >= 0)
            {
                end += real;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(end / 0.9f));
                float edge = (s.Winner == player ? 1f : -1f) * Rules.HalfLong;
                bool fell = Mathf.Abs(statue.z) > Rules.HalfLong - 1f;
                Vector3 what = fell ? new Vector3(statue.x, Mathf.Max(-1.1f, statue.y) + 0.6f, edge + Mathf.Sign(edge) * 0.7f) : statue + Vector3.up * 1.3f;
                // From inside the table, looking out over the edge it went over
                Vector3 from = fell ? new Vector3(Mathf.Clamp(statue.x, -2f, 2f) + 1.6f + 0.35f * end, 4.6f - 0.25f * end, edge - Mathf.Sign(edge) * (narrow ? 6.4f : 5.0f)) : what + Quaternion.Euler(0f, 25f + end * 14f, 0f) * new Vector3(0f, 1.6f, narrow ? -7.6f : -5.6f);
                eye = Vector3.Lerp(eye, from, u); to = Vector3.Lerp(to, what, u);
                open = Mathf.Lerp(open, narrow ? 60f : 46f, u);
            }

            shake = Mathf.MoveTowards(shake, 0f, real * (1.2f + shake * 4f));
            float t = Time.unscaledTime, m = shake * shake * 0.22f + s.Shake * 0.05f;
            eye += new Vector3(Mathf.Sin(t * 71f + player), Mathf.Sin(t * 83f + 2f), Mathf.Sin(t * 59f + 4f)) * m;
            var turn = Quaternion.Euler(0f, player == 0 ? 0f : 180f, 0f);
            Camera.transform.position = turn * eye;
            Camera.transform.rotation = Quaternion.LookRotation(turn * (to - eye)) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 47f) * m * 6f);
            Camera.fieldOfView = open;
            post.Vignette = 0.32f + 0.14f * near * (0.5f + 0.5f * Mathf.Sin(t * 6f));
            post.Saturation = 1.10f;
            post.Fringe = Mathf.Clamp01(shake - 0.4f) * 0.7f;
        }
    }
}
