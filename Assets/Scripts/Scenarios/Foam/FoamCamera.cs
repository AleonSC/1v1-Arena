using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// One player's eye, always behind them. With the blaster it comes in over their right shoulder and goes with the aim. Without it,
    /// it stands back far enough to see all of them and what comes at them. Before the game it goes round them, after it round whoever won.
    /// </summary>
    public sealed class FoamCamera
    {
        readonly int player;
        readonly PostFx post;
        readonly FoamTape tape;
        readonly float seed;
        Vector3 foot, bump;
        float aim, tilt, open, near, side, low, roll, intro, end, armed, torn;
        bool placed;

        public readonly Camera Camera;

        public FoamCamera(Transform parent, int player)
        {
            this.player = player;
            seed = player * 17.3f;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.35f, 0.6f, 0.95f));
            Camera.nearClipPlane = 0.06f;
            Camera.farClipPlane = 160f;
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            Camera.gameObject.AddComponent<FoamEyes>();
            post = Camera.GetComponent<PostFx>();
            post.Set(0.30f, 0.90f, 0.24f, 1.22f, 0.12f);
            tape = Camera.gameObject.AddComponent<FoamTape>();
        }

        public void Jump(bool arrived, bool shooter) { placed = false; intro = arrived ? 1f : 0f; end = near = 0f; armed = shooter ? 1f : 0f; bump = Vector3.zero; torn = arrived ? 0f : 1f; }
        /// <summary>A knock, in metres.</summary>
        public void Bump(Vector3 way) => bump = Vector3.ClampMagnitude(bump + way, 0.25f);
        /// <summary>The tape has a bad spot.</summary>
        public void Tear(float much) => torn = Mathf.Max(torn, much);

        /// <summary>For FoamFilm, instead of Draw: where it says, with its soft background (or null), and nothing of the game's shakes.</summary>
        public void Film(Vector3 eye, Vector3 toward, Vector3 up, float fov, Material soft)
        {
            Camera.fieldOfView = fov;
            Camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(toward - eye, up));
            post.Before = soft;
            post.Rush = 0f; post.Vignette = 0.24f; post.Saturation = 1.22f;
            tape.Torn = 0f;
        }

        /// <summary>The film is over.</summary>
        public void FilmDone() => post.Before = null;

        /// <summary>slow: how far time has slowed down on account of this player, 0 to 1.</summary>
        public void Draw(Game g, FoamKid[] kids, float yaw, float pitch, float slow, bool started, float dt)
        {
            var r = g.R[player];
            var me = kids[player];
            var turn = r.Turn;
            bool narrow = Camera.aspect < 1.25f, has = g.Shooter == player && !g.Over;
            float real = Mathf.Max(dt, Mathf.Min(0.05f, Time.unscaledDeltaTime));

            // Where they are, a little late, so that a lean shows as a lean
            Vector3 hips = me.At(Limb.Hips), at = Vector3.Lerp(me.Root, new Vector3(hips.x, 0f, hips.z), r.Now == Dodge.Plant ? 0.2f : 0.7f);
            foot = placed ? Vector3.Lerp(foot, at, 1f - Mathf.Exp(-dt * 9f)) : at;
            aim = placed ? Mathf.Lerp(aim, yaw, 1f - Mathf.Exp(-real * 16f)) : yaw;
            tilt = placed ? Mathf.Lerp(tilt, pitch, 1f - Mathf.Exp(-real * 16f)) : pitch;
            near = Mathf.Lerp(near, slow, 1f - Mathf.Exp(-real * (slow > near ? 9f : 4f)));
            side = Mathf.Lerp(side, has ? 0f : r.Now == Dodge.Plant ? r.Lean.x : r.Now == Dodge.Dive || r.Now == Dodge.Skid ? r.Way.x : 0f, 1f - Mathf.Exp(-real * 7f));
            low = Mathf.Lerp(low, has ? 0f : r.Now == Dodge.Skid ? 1f : r.Low, 1f - Mathf.Exp(-real * 7f));
            armed = Mathf.MoveTowards(armed, has && (g.Phase != Phase.Hand || g.Wait < Rules.HandFor - Rules.LoadAt) ? 1f : 0f, real * 1.7f);
            bump = Vector3.Lerp(bump, Vector3.zero, 1f - Mathf.Exp(-real * 12f));
            var shake = new Vector3(Mathf.Sin(Time.unscaledTime * 71f + seed), Mathf.Sin(Time.unscaledTime * 83f + seed * 2f), 0f) * (bump.magnitude * 0.3f);

            // Out of the way: all of them, from behind
            Vector3 off = Vector3.Lerp(narrow ? new Vector3(0.50f, 1.52f, -2.62f) : new Vector3(0.66f, 1.42f, -2.28f), narrow ? new Vector3(0.40f - 0.20f * side, 1.10f, -2.25f) : new Vector3(0.52f - 0.28f * side, 1.02f, -1.95f), near);
            off.y -= 0.24f * low;
            Vector3 eye = foot + turn * off, toward = foot + turn * new Vector3(off.x * 0.35f, 0.86f - 0.14f * low, 5f);
            float want = Mathf.Lerp(narrow ? 60f : 50f, narrow ? 54f : 45f, near);

            // Behind the sights
            float arm = Mathf.SmoothStep(0f, 1f, armed);
            if (arm > 0f)
            {
                var round = turn * Quaternion.Euler(0f, aim * 0.75f, 0f);
                Vector3 shoulder = foot + round * (narrow ? new Vector3(0.62f, 1.40f, -1.78f) : new Vector3(0.76f, 1.36f, -1.38f)), spot = foot + turn * Quaternion.Euler(-tilt * 0.75f, aim * 0.85f, 0f) * new Vector3(0.06f, 0f, 6.2f) + Vector3.up * 0.84f;
                eye = Vector3.Lerp(eye, shoulder, arm); toward = Vector3.Lerp(toward, spot, arm);
                want = Mathf.Lerp(want, narrow ? 48f : 40f, arm);
            }
            var way = Quaternion.LookRotation(toward - eye);
            float bank = -side * 5f * near;

            // At the start it comes round them
            intro = Mathf.MoveTowards(intro, 1f, real * (started ? 0.9f : 0.26f));
            if (intro < 1f)
            {
                float u = Mathf.SmoothStep(0f, 1f, intro), a = Mathf.Lerp(-158f, 0f, u), v = u * u * u;
                Vector3 mid = foot + Vector3.up * Mathf.Lerp(0.74f, 0.9f, u), from = mid + turn * (Quaternion.Euler(0f, a, 0f) * new Vector3(0.30f, Mathf.Lerp(-0.18f, 0.5f, u), -Mathf.Lerp(1.95f, 2.5f, u)));
                way = Quaternion.Slerp(Quaternion.LookRotation(mid - from), way, v);
                eye = Vector3.Lerp(from, eye, v);
                want = Mathf.Lerp(46f, want, v);
            }
            if (g.Over)
            {
                end += real;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((end - 0.35f) / 1.1f));
                Vector3 eyeB, seen;
                if (g.Winner >= 0)
                {
                    // Round whoever has won, with the other one behind them for as long as it lasts
                    seen = kids[g.Winner].Root + Vector3.up * 0.86f;
                    eyeB = seen + g.R[g.Winner].Turn * (Quaternion.Euler(0f, 34f - end * 11f, 0f) * new Vector3(0f, -0.28f, narrow ? 3.0f : 2.2f));
                }
                else { seen = new Vector3(0f, 0.6f, 0f); eyeB = new Vector3(-2.2f + 0.12f * end, 1.75f, -0.4f); want = 78f; }
                var wayB = Quaternion.LookRotation(seen - eyeB);
                eye = Vector3.Lerp(eye, eyeB, u); way = Quaternion.Slerp(way, wayB, u);
                want = Mathf.Lerp(want, g.Winner >= 0 ? 46f : 78f, u); bank *= 1f - u;
            }
            roll = Mathf.Lerp(roll, bank, 1f - Mathf.Exp(-real * 7f));
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-real * 9f)) : want;
            placed = true;
            eye = new Vector3(Mathf.Clamp(eye.x, -4.3f, 4.3f), Mathf.Max(0.22f, eye.y), Mathf.Clamp(eye.z, -6.25f, 6.15f)); // inside the fence
            Camera.fieldOfView = open;
            Camera.transform.SetPositionAndRotation(eye + bump + way * shake, way * Quaternion.Euler(0f, 0f, roll));
            post.Rush = 0.45f * near;
            post.Vignette = 0.24f + 0.22f * near;
            post.Saturation = 1.22f - 0.15f * near;
            torn = Mathf.MoveTowards(torn, 0f, real * (started ? 2.2f : 0.7f));
            tape.Torn = Mathf.Max(torn, 0.22f * near);
        }
    }
}
