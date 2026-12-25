using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// One player's eye: behind their own plane, a little late in every turn so that you see it lean. Before the start it comes
    /// round from the nose, a plane that goes down is watched to the end, and the winner gets a lap of honour.
    /// </summary>
    public sealed class AcesCamera
    {
        readonly int player;
        readonly PostFx post;
        Quaternion follow = Quaternion.identity;
        Vector3 at, look, mourn;
        float open, rush, back, intro, end;
        bool placed, down;

        public readonly Camera Camera;
        /// <summary>How deep in a cloud it is, 0 to 1.</summary>
        public float Mist { get; private set; }

        public AcesCamera(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.6f, 0.75f, 0.9f));
            Camera.nearClipPlane = 0.5f;
            Camera.farClipPlane = 6000f;
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.42f, 0.95f, 0.22f, 1.1f, 0.14f);
            post.Grain = 0.05f;
        }

        public void Jump() { placed = false; intro = 0f; end = 0f; }

        public void Draw(Battle b, AcesPlane[] planes, bool started, float dt)
        {
            Aces.Sim.Plane me = b.P[player], other = b.P[1 - player];
            AcesPlane mine = planes[player], theirs = planes[1 - player];
            float aspect = Mathf.Max(0.3f, Camera.aspect), want = 62f, fast = 0f;
            bool narrow = aspect < 1.25f;
            intro = started ? Mathf.MoveTowards(intro, 1f, dt * 0.9f) : Mathf.Min(0.8f, intro + dt * 0.27f);

            if (!me.Flying)
            {
                // Watch it fall from where the camera was, drifting after it a little
                if (!down || !placed) { down = true; mourn = placed ? at : mine.At + new Vector3(18f, 9f, -18f); }
                Vector3 away = mourn - mine.At;
                if (away.magnitude > 60f) mourn = mine.At + away.normalized * 60f;
                at = Vector3.Lerp(at, mourn + Vector3.up * 5f, 1f - Mathf.Exp(-dt * 3f));
                look = Vector3.Lerp(look, mine.At, 1f - Mathf.Exp(-dt * 9f));
                Set(at, Quaternion.LookRotation(look - at), 56f, 0f, narrow, dt);
                return;
            }
            bool cut = !placed || down;
            down = false;
            if (b.Over && b.Winner == player)
            {
                end += dt;
                float a = 150f + end * 26f;
                Vector3 eye = mine.At + mine.Heading * (Quaternion.AngleAxis(a, Vector3.up) * new Vector3(0f, 0.16f, 1f)) * (narrow ? 24f : 17f);
                at = cut ? eye : Vector3.Lerp(at, eye, 1f - Mathf.Exp(-dt * 5f));
                look = cut ? mine.At : Vector3.Lerp(look, mine.At, 1f - Mathf.Exp(-dt * 12f));
                Set(at, Quaternion.LookRotation(look - at, Vector3.up), 50f, 0f, narrow, dt);
                return;
            }

            follow = cut ? mine.Heading : Quaternion.Slerp(follow, mine.Heading, 1f - Mathf.Exp(-dt * 6.5f));
            float far = 17.5f + (me.Boosting ? 3.5f : me.Braking ? -3f : 0f) + (narrow ? 2.5f : 0f);
            back = cut ? far : Mathf.Lerp(back, far, 1f - Mathf.Exp(-dt * 3f));
            fast = Mathf.InverseLerp(72f, 100f, me.Speed) * 0.5f;
            want = 60f + 12f * Mathf.InverseLerp(55f, 100f, me.Speed);
            Quaternion lean = follow * Quaternion.AngleAxis(-me.Lean * 0.16f, Vector3.forward);
            Vector3 ahead = follow * Vector3.forward, up = lean * Vector3.up, spot = mine.At - ahead * back + up * 5.2f;
            look = mine.At + ahead * 60f + up * 3f;

            // Round from the front, at the very beginning
            if (intro < 1f)
            {
                float u = Mathf.SmoothStep(0f, 1f, intro), a = Mathf.Lerp(142f, 0f, u);
                Vector3 round = mine.At + mine.Heading * (Quaternion.AngleAxis(a, Vector3.up) * new Vector3(0f, 0.12f, -1f)) * Mathf.Lerp(narrow ? 21f : 15f, back, u);
                spot = Vector3.Lerp(round, spot, u * u);
                look = Vector3.Lerp(mine.At, look, u * u * u);
                want = Mathf.Lerp(48f, want, u);
            }
            at = spot;
            float room = World.Solid(b.Tick, at, out var outward);
            if (room < 2.5f) at += outward * (2.5f - room);
            if (at.y < 1.6f) at.y = 1.6f;
            Set(at, Quaternion.LookRotation(look - at, intro < 1f ? Vector3.Slerp(Vector3.up, up, intro) : up), want, fast, narrow, dt);
        }

        void Set(Vector3 p, Quaternion turn, float want, float fast, bool narrow, float dt)
        {
            // A picture taller than it is wide needs a taller angle to show as much to the sides.
            if (narrow) want = Mathf.Min(82f, want * 1.12f);
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-dt * 5f)) : want;
            rush = Mathf.Lerp(rush, fast, 1f - Mathf.Exp(-dt * 6f));
            placed = true;
            Camera.fieldOfView = open;
            post.Rush = rush;
            Camera.transform.position = p;
            Camera.transform.rotation = turn;
            Mist = Mathf.MoveTowards(Mist, World.Mist(p), dt * 5f);
        }
    }
}
