using Neon.Sim;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// One player's eye, over their shoulder and on their rival. It leans with the aim, goes down and in when a ball is about to
    /// pass them, and comes round the two of them at the start. When somebody falls apart it watches that, and then the winner.
    /// </summary>
    public sealed class NeonCamera
    {
        readonly int player;
        readonly PostFx post;
        Vector3 foot, bump, shake;
        float aim, tilt, open, near, side, roll, intro, end, seed;
        bool placed;

        public readonly Camera Camera;

        public NeonCamera(Transform parent, int player)
        {
            this.player = player;
            seed = player * 17.3f;
            Camera = Make.Cam(parent, "Camera " + (player + 1), Color.black);
            Camera.nearClipPlane = 0.08f;
            Camera.farClipPlane = 400f;
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.95f, 0.72f, 0.34f, 1.14f, 0.22f);
            post.Grain = 0.06f;
        }

        public void Jump(bool arrived) { placed = false; intro = arrived ? 1f : 0f; end = near = 0f; bump = Vector3.zero; }
        /// <summary>A knock, in metres.</summary>
        public void Bump(Vector3 way) => bump = Vector3.ClampMagnitude(bump + way, 0.5f);

        /// <summary>slow: how far time has slowed down on account of this player, 0 to 1.</summary>
        public void Draw(Game g, NeonBody[] bodies, float yaw, float pitch, float slow, bool started, float dt)
        {
            var r = g.R[player];
            var me = bodies[player];
            bool narrow = Camera.aspect < 1.25f;
            float face = r.Face, real = Mathf.Max(dt, Mathf.Min(0.05f, Time.unscaledDeltaTime));
            var turn = r.Turn;

            // Where they are, a little late, so that a lean shows as a lean
            Vector3 at = (me.At[Stance.FootL] + me.At[Stance.FootR]) * 0.5f, hips = me.At[Stance.Hips];
            at = Vector3.Lerp(new Vector3(at.x, 0f, at.z), new Vector3(hips.x, 0f, hips.z), r.Act == Act.Plant ? 0.25f : 0.8f);
            foot = placed ? Vector3.Lerp(foot, at, 1f - Mathf.Exp(-dt * 9f)) : at;
            aim = placed ? Mathf.Lerp(aim, yaw, 1f - Mathf.Exp(-real * 14f)) : yaw;
            tilt = placed ? Mathf.Lerp(tilt, pitch, 1f - Mathf.Exp(-real * 14f)) : pitch;
            near = Mathf.Lerp(near, slow, 1f - Mathf.Exp(-real * (slow > near ? 9f : 4f)));
            side = Mathf.Lerp(side, r.Act == Act.Plant ? r.Lean.x : r.Act == Act.Dive ? r.Way.x : 0f, 1f - Mathf.Exp(-real * 7f));
            bump = Vector3.Lerp(bump, Vector3.zero, 1f - Mathf.Exp(-real * 10f));
            shake = new Vector3(Mathf.Sin(Time.unscaledTime * 71f + seed), Mathf.Sin(Time.unscaledTime * 83f + seed * 2f), 0f) * bump.magnitude * 0.35f;

            float over = aim * (narrow ? 0.60f : 0.52f), up = Mathf.Clamp(tilt * 0.42f, -14f, 26f);
            var look = turn * Quaternion.Euler(-up, over, 0f);
            var round = turn * Quaternion.Euler(-up * 0.35f, over, 0f);
            Vector3 off = Vector3.Lerp(narrow ? new Vector3(0.62f, 1.95f, -4.3f) : new Vector3(0.95f, 1.85f, -3.85f), narrow ? new Vector3(0.42f - 0.25f * side, 1.45f, -3.5f) : new Vector3(0.65f - 0.40f * side, 1.35f, -2.9f), near);
            Vector3 eye = foot + round * off;
            eye.x = Mathf.Clamp(eye.x, -Rules.HalfWide + 0.22f, Rules.HalfWide - 0.22f); // the glass is in the way
            Vector3 toward = foot + turn * Quaternion.Euler(0f, over, 0f) * new Vector3(off.x * 0.45f, 1.30f, 7f) + look * Vector3.forward * 6f - turn * Quaternion.Euler(0f, over, 0f) * Vector3.forward * 6f;
            float want = Mathf.Lerp(narrow ? 58f : 49f, narrow ? 52f : 43f, near) - 4f * r.Charge * (r.Winding ? 1f : 0f), bank = -side * 7f * near - r.Mine(r.Vel).x * 0.35f;
            var way = Quaternion.LookRotation(toward - eye);

            // At the start it comes down round them while they come together
            intro = Mathf.MoveTowards(intro, 1f, real * (started ? 0.9f : 0.24f));
            if (intro < 1f)
            {
                float u = Mathf.SmoothStep(0f, 1f, intro), a = Mathf.Lerp(-150f, 0f, u);
                Vector3 mid = foot + Vector3.up * Mathf.Lerp(1.05f, 1.2f, u), from = mid + turn * (Quaternion.Euler(0f, a, 0f) * new Vector3(0.35f, Mathf.Lerp(0.25f, 0.75f, u), -Mathf.Lerp(2.9f, 3.9f, u)));
                float v = u * u * u;
                way = Quaternion.Slerp(Quaternion.LookRotation(mid + turn * Vector3.right * 0.35f * u - from), way, v);
                eye = Vector3.Lerp(from, eye, v);
                want = Mathf.Lerp(50f, want, v);
            }
            if (g.Over && g.Winner >= 0)
            {
                // First whoever falls apart, then whoever is left
                end += real;
                int lost = 1 - g.Winner;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(end / 0.35f)), v = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((end - 2.0f) / 0.9f));
                Vector3 a = bodies[lost].At[Stance.Hips], b = bodies[g.Winner].At[Stance.Hips];
                a.y = 1.15f; b.y = 1.15f;
                float faceA = lost == 0 ? 0f : 180f, faceB = lost == 0 ? 180f : 0f, swing = player == lost ? 1f : -1f;
                Vector3 eyeA = a + Quaternion.Euler(0f, faceA + swing * (62f + end * 13f), 0f) * new Vector3(0f, 0.15f, narrow ? 4.6f : 3.5f), eyeB = b + Quaternion.Euler(0f, faceB + 28f - end * 9f, 0f) * new Vector3(0f, -0.35f, narrow ? 4.0f : 3.1f);
                var wayA = Quaternion.LookRotation(a - eyeA); var wayB = Quaternion.LookRotation(b + Vector3.up * 0.05f - eyeB);
                eye = Vector3.Lerp(eye, Inside(eyeA), u); way = Quaternion.Slerp(way, wayA, u);
                eye = Vector3.Lerp(eye, Inside(eyeB), v); way = Quaternion.Slerp(way, wayB, v);
                want = Mathf.Lerp(want, 48f, u); bank = Mathf.Lerp(bank, swing * 5f, u * (1f - v));
                near = Mathf.Max(near, u * (1f - v));
            }
            roll = Mathf.Lerp(roll, bank, 1f - Mathf.Exp(-real * 7f));
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-real * 8f)) : want;
            placed = true;
            eye.y = Mathf.Max(0.25f, eye.y);
            Camera.fieldOfView = open;
            Camera.transform.SetPositionAndRotation(eye + bump + way * shake, way * Quaternion.Euler(0f, 0f, roll));
            // Time slows down: colours come apart, the rest goes dim
            post.Fringe = 0.9f * near;
            post.Vignette = 0.34f + 0.30f * near;
            post.Saturation = 1.14f - 0.25f * near;
            post.Rush = 0.7f * near + (r.Act == Act.Dive || r.Act == Act.Slide ? 0.4f : 0f);
        }

        /// <summary>Not through the glass, nor far past it.</summary>
        static Vector3 Inside(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -Rules.HalfWide + 0.25f, Rules.HalfWide - 0.25f), Mathf.Clamp(p.y, 0.3f, Rules.High - 0.3f), Mathf.Clamp(p.z, -Rules.HalfLong + 0.25f, Rules.HalfLong - 0.25f));
    }
}
