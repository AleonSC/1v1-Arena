using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// One player's eye, over their miner's shoulder. While playing it stands exactly where the rules think it does (Dig.Eye), since
    /// what lies under the cross is what the cutter hits. Before the start it comes round from the front, and the winner is
    /// watched with their ship.
    /// </summary>
    public sealed class ClaimCamera
    {
        readonly int player;
        readonly PostFx post;
        float open = 60f, rush, intro, end;
        Vector3 bump;
        bool placed;

        public readonly Camera Camera;

        public ClaimCamera(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), Color.black);
            Camera.nearClipPlane = 0.15f;
            Camera.farClipPlane = 4000f;
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.75f, 0.85f, 0.32f, 1.12f, 0.2f);
            post.Grain = 0.05f;
        }

        public void Jump() { placed = false; intro = end = 0f; bump = Vector3.zero; }
        public void Bump(Vector3 way) => bump = Vector3.ClampMagnitude(bump + way, 0.8f);

        public void Draw(Dig d, Vector3 at, float yaw, float pitch, float time, bool started, float dt)
        {
            var m = d.M[player];
            bool narrow = Camera.aspect < 1.25f;
            intro = started ? Mathf.MoveTowards(intro, 1f, dt * 1.1f) : Mathf.Min(0.8f, intro + dt * 0.25f);
            bump = Vector3.Lerp(bump, Vector3.zero, 1f - Mathf.Exp(-dt * 9f));
            var turn = Miner.Look(yaw, pitch);
            Vector3 eye = d.Eye(at, turn, time);
            float speed = m.Vel.magnitude, want = 62f + 13f * Mathf.InverseLerp(14f, 36f, speed) + (m.Boosting ? 4f : 0f), fast = m.Boosting ? 0.35f : 0f;

            if (d.Over && d.Winner == player)
            {
                // A look at the winner, with home behind them
                end += dt;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(end / 0.9f));
                Vector3 off = Quaternion.AngleAxis(yaw + 150f + end * 14f, Vector3.up) * new Vector3(0f, 0.22f, 1f) * (narrow ? 7f : 5f), round = at + off;
                float room = d.Field.Trace(at, off.normalized, off.magnitude + 0.6f, time, out _);
                if (room < off.magnitude + 0.5f) round = at + off.normalized * Mathf.Max(1f, room - 0.6f);
                eye = Vector3.Lerp(eye, round, u);
                turn = Quaternion.Slerp(turn, Quaternion.LookRotation(at + Vector3.up * 0.3f - eye), u);
                want = Mathf.Lerp(want, 50f, u);
            }
            else if (intro < 1f)
            {
                float u = Mathf.SmoothStep(0f, 1f, intro), a = Mathf.Lerp(168f, 0f, u);
                Vector3 round = at + turn * (Quaternion.AngleAxis(a, Vector3.up) * new Vector3(0f, 0.12f, -1f)) * Mathf.Lerp(narrow ? 5.2f : 3.6f, 6.2f, u);
                eye = Vector3.Lerp(round, eye, u * u);
                turn = Quaternion.Slerp(Quaternion.LookRotation(at + Vector3.up * 0.25f - eye), turn, u * u * u);
                want = Mathf.Lerp(46f, want, u);
            }
            // A picture taller than it is wide needs a taller angle to show as much to the sides
            if (narrow) want = Mathf.Min(84f, want * 1.12f);
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-dt * 5f)) : want;
            rush = Mathf.Lerp(rush, fast, 1f - Mathf.Exp(-dt * 6f));
            placed = true;
            Camera.fieldOfView = open;
            post.Rush = rush;
            Camera.transform.SetPositionAndRotation(eye + bump * 0.5f, turn);
        }
    }
}
