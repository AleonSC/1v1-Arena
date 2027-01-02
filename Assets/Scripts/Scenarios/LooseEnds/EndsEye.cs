using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>What one player sees. Until it starts they look out at the Earth, and turn round to the mess when it does.</summary>
    public sealed class EndsEye
    {
        readonly int player;
        readonly PostFx post;
        float open = 78f, intro, roll, sway;
        Vector3 bump, was;
        bool placed;

        public readonly Camera Camera;
        /// <summary>How they are turned right now, all the rolling aside.</summary>
        public Quaternion Turn { get; private set; }

        public EndsEye(Transform parent, int player)
        {
            this.player = player;
            Camera = New(parent, "Camera " + (player + 1));
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
        }

        public static Camera New(Transform parent, string name)
        {
            var c = Make.Cam(parent, name, Color.black);
            c.nearClipPlane = 0.04f;
            c.farClipPlane = 120f;
            var post = c.GetComponent<PostFx>();
            post.Set(0.45f, 0.92f, 0.28f, 1.08f, 0.14f);
            post.Grain = 0.03f;
            return c;
        }

        public void Jump() { placed = false; intro = 0f; bump = Vector3.zero; roll = 0f; }
        public void Bump(Vector3 way) => bump = Vector3.ClampMagnitude(bump + way, 0.6f);

        /// <summary>shake: 0 to 1, the engines.</summary>
        public void Draw(Crew me, Vector3 at, float yaw, float pitch, float clock, float shake, bool started, float dt)
        {
            if (!placed) was = at;
            Vector3 vel = dt > 0f ? Vector3.ClampMagnitude((at - was) / dt, 8f) : Vector3.zero;
            was = at;
            intro = started ? Mathf.MoveTowards(intro, 1f, dt * 1.3f) : Mathf.Min(0.42f, intro + dt * 0.10f);
            float k = Mathf.SmoothStep(0f, 1f, intro);
            Turn = Crew.Facing(yaw + 180f * (1f - k) * (player == 0 ? 1f : -1f), Mathf.Lerp(-6f, pitch, k));
            // Leaning into where they drift, and dizzy after a knock
            float side = Vector3.Dot(vel, Turn * Vector3.right);
            roll = Mathf.Lerp(roll, Mathf.Clamp(-side * 1.6f, -5f, 5f), 1f - Mathf.Exp(-dt * 4f));
            sway = Mathf.MoveTowards(sway, me.Dazed > 0f ? 1f : 0f, dt * (me.Dazed > 0f ? 10f : 2.2f));
            bump = Vector3.Lerp(bump, Vector3.zero, 1f - Mathf.Exp(-dt * 9f));
            float N(float seed, float fast) => Mathf.PerlinNoise(seed, clock * fast) * 2f - 1f;
            Quaternion off = Quaternion.Euler(shake * 1.1f * N(3f, 17f) + sway * 7f * Mathf.Sin(clock * 7f), shake * 1.1f * N(7f, 17f), roll + shake * 1.4f * N(11f, 13f) + sway * 13f * Mathf.Sin(clock * 5.3f));
            bool narrow = Camera.aspect < 1.25f;
            float want = (narrow ? 86f : 76f) + 5f * Mathf.InverseLerp(2.5f, 5.5f, vel.magnitude);
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-dt * 6f)) : want;
            placed = true;
            Camera.fieldOfView = open;
            post.Rush = 0.25f * Mathf.InverseLerp(3f, 6f, vel.magnitude);
            Camera.transform.SetPositionAndRotation(at + bump * 0.25f + Turn * new Vector3(N(17f, 15f), N(19f, 15f), 0f) * (shake * 0.012f), Turn * off);
        }
    }

    /// <summary>Mission Control's camera: from job to job once time is up, on the whole screen, and then on who has won.</summary>
    public sealed class EndsTour
    {
        public readonly Camera Camera;
        int stop = -2;

        public EndsTour(Transform parent)
        {
            Camera = EndsEye.New(parent, "Mission Control");
            Camera.depth = 5f;
            Camera.enabled = false;
        }

        public void Jump() { stop = -2; Camera.enabled = false; }

        /// <summary>Whether something there would only be in the way. Whoever inspects floats right through it all.</summary>
        public bool Blocked(Vector3 by, float size) => Camera.enabled && stop >= 0 && (by - Camera.transform.position).sqrMagnitude < (1.7f + size) * (1.7f + size);

        /// <summary>Where both of them hang at the end.</summary>
        public static Vector3 Spot(bool won) => won ? new Vector3(0.42f, -0.20f, 0.45f) : new Vector3(-0.72f, -0.06f, 0.70f);

        static void Look(int slot, out Vector3 at, out Quaternion turn)
        {
            var s = Station.All[slot];
            if (s.Kind == Kind.Plug)
            {
                // Four in a row: one look at all of them
                bool lab = s.Room == Room.Lab;
                Vector3 mid = lab ? new Vector3(0f, 0.55f, Station.End) : new Vector3(0f, Station.Half, 0.58f);
                at = lab ? new Vector3(0.25f, 0.30f, 6.45f) : new Vector3(-0.2f, -0.25f, -0.35f);
                turn = Quaternion.LookRotation(mid - at, s.Up);
                return;
            }
            Vector3 way = Station.Way(s.Room);
            float along = Vector3.Dot(s.Pos, way);
            Vector3 wall = s.Pos - way * along;
            at = way * Mathf.Max(along - 1.75f, Station.Far + 0.15f) - wall * 0.18f; // never still in the hatch
            turn = Quaternion.LookRotation(Vector3.Lerp(way * (along + 1f), s.Pos, 0.42f) - at, Vector3.up);
        }

        public void Draw(Cleanup c, float since, float clock, float dt)
        {
            var report = c.Report;
            var (now, _, here) = report.Where(since);
            bool verdict = since >= report.Verdict, on = c.Over && (now >= 0 || verdict);
            if (Camera.enabled != on) Camera.enabled = on;
            if (!on) return;
            Vector3 at; Quaternion turn;
            float open = 66f;
            if (verdict)
            {
                float k = Mathf.SmoothStep(0f, 1f, (since - report.Verdict) / 2.5f);
                at = new Vector3(-0.30f + 0.35f * k, 0.12f, -1.32f + 0.1f * k);
                turn = Quaternion.LookRotation(new Vector3(-0.05f + 0.2f * k, 0f, 0.5f) - at);
                Camera.transform.SetPositionAndRotation(at, turn);
                Camera.fieldOfView = Camera.aspect < 1.25f ? 78f : 60f;
                stop = -1;
                return;
            }
            int next = 0; // the next job in this room, but not before the last stamp has been seen; and then the last one
            for (int i = 0; i < report.All.Count; i++)
                if (Report.Stop(report.All[i].Slot) == now) { next = i; if (report.When(i) + 0.42f > since) break; }
            Look(report.All[next].Slot, out at, out turn);
            if (stop != now)
            {
                // A new room: cut to it, from a little further back
                stop = now;
                Camera.transform.SetPositionAndRotation(at - turn * Vector3.forward * 0.35f, turn);
            }
            float s = 1f - Mathf.Exp(-dt * 7f);
            at += turn * new Vector3(Mathf.Sin(clock * 0.9f), Mathf.Cos(clock * 0.7f), 0f) * 0.02f;
            Camera.transform.SetPositionAndRotation(Vector3.Lerp(Camera.transform.position, at, s), Quaternion.Slerp(Camera.transform.rotation, turn, s));
            Camera.fieldOfView = Camera.aspect < 1.25f ? 84f : open;
        }
    }
}
