using Posts.Sim;
using UnityEngine;
using Pose = Posts.Sim.Pose;

namespace Posts
{
    /// <summary>One of the masters as the shader wants them: bones as numbers, and two things that swing after them, the ends of the sash and the beard.</summary>
    public sealed class PostsBody
    {
        const int Sash = Stance.Bones, Beard = Stance.Bones + 1;
        /// <summary>Where those two hang, on the model as it was made; the same as in Art/PostHaste/masters.py.</summary>
        static readonly Vector3 sashAt = new Vector3(-0.072f, 1.045f, 0.125f), beardAt = new Vector3(0f, 1.555f, 0.10f);

        /// <summary>Three rows for each bone: how they turn, and where to.</summary>
        public readonly Vector4[] Rows = new Vector4[(Stance.Bones + 2) * 3];

        struct Rope { public Vector3 End, Was; public bool There; }
        Rope sash, beard;

        public void Reset() { sash.There = beard.There = false; }

        public void Set(Pose p, float dt)
        {
            for (int k = 0; k < Stance.Bones; k++) Put(k, p.At[k], p.Turn[k], Stance.Rest[k]);
            // The knot sits between hips and belly
            Vector3 one = p.At[Stance.Hips] + p.Turn[Stance.Hips] * (sashAt - Stance.Rest[Stance.Hips]), two = p.At[Stance.Spine] + p.Turn[Stance.Spine] * (sashAt - Stance.Rest[Stance.Spine]);
            Vector3 front = p.Turn[Stance.Hips] * Vector3.forward, knot = (one + two) * 0.5f;
            Put(Sash, knot, Hang(ref sash, knot, 0.30f, Vector3.down + front * 0.22f, front, 0.12f, dt, 5f), sashAt);
            Vector3 face = p.Turn[Stance.Head] * Vector3.forward, chin = p.At[Stance.Head] + p.Turn[Stance.Head] * (beardAt - Stance.Rest[Stance.Head]);
            Put(Beard, chin, Hang(ref beard, chin, 0.22f, (p.Turn[Stance.Head] * Vector3.down + Vector3.down * 0.7f).normalized + face * 0.06f, face, 0.04f, dt, 9f), beardAt);
        }

        void Put(int k, Vector3 at, Quaternion turn, Vector3 made)
        {
            Vector3 x = turn * Vector3.right, y = turn * Vector3.up, z = turn * Vector3.forward, o = at - turn * made;
            Rows[k * 3] = new Vector4(x.x, y.x, z.x, o.x);
            Rows[k * 3 + 1] = new Vector4(x.y, y.y, z.y, o.y);
            Rows[k * 3 + 2] = new Vector4(x.z, y.z, z.z, o.z);
        }

        /// <summary>Something of a certain length that hangs from a spot, falls, and doesn't go into the body: away from it at least so far.</summary>
        static Quaternion Hang(ref Rope r, Vector3 from, float length, Vector3 rest, Vector3 front, float least, float dt, float stiff)
        {
            if (!r.There || (r.End - from).sqrMagnitude > 1f) { r.End = r.Was = from + rest.normalized * length; r.There = true; }
            if (dt > 0f)
            {
                var speed = (r.End - r.Was) * Mathf.Exp(-3.2f * dt);
                r.Was = r.End;
                r.End += speed + (Vector3.down * 7f + (from + rest.normalized * length - r.End) * (stiff * stiff)) * (dt * dt);
            }
            var way = (r.End - from).normalized;
            float out0 = Vector3.Dot(way, front);
            if (out0 < least) way = (way + front * (least - out0)).normalized;
            r.End = from + way * length;
            var z = front - way * Vector3.Dot(front, way);
            return Quaternion.LookRotation(z.sqrMagnitude > 1e-5f ? z.normalized : Vector3.Cross(way, Vector3.right), -way);
        }
    }
}
