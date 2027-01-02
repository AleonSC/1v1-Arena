using System.Collections.Generic;
using UnityEngine;

namespace Cats
{
    /// <summary>
    /// The bones of a model: where each is and how it's turned, seen from the spot it stands on. Turn is what's different from the
    /// way it was made, so Quaternion.identity everywhere is the model as it came out of Blender.
    /// </summary>
    public class CatsBones
    {
        public readonly Vector3[] Rest, At;
        public readonly Quaternion[] Turn;
        readonly int[] parent;
        readonly Transform[] bones;
        readonly Quaternion[] made;
        protected readonly Transform root;
        /// <summary>False if the model is missing something: then it just stands there.</summary>
        public readonly bool Whole;

        protected CatsBones(Transform root, Dictionary<string, Transform> found, string[] names, int[] parent)
        {
            this.root = root; this.parent = parent;
            int n = names.Length;
            Rest = new Vector3[n]; At = new Vector3[n]; Turn = new Quaternion[n]; bones = new Transform[n]; made = new Quaternion[n];
            Whole = root != null;
            for (int i = 0; i < n; i++)
            {
                Turn[i] = Quaternion.identity;
                if (!found.TryGetValue(names[i], out bones[i])) { if (Whole) Debug.LogError(root.name + " has no bone called " + names[i]); Whole = false; continue; }
                Rest[i] = root.InverseTransformPoint(bones[i].position);
                made[i] = Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
        }

        /// <summary>Hangs a bone on the one it belongs to, turned a bit further.</summary>
        protected void Hang(int i, Quaternion more)
        {
            int p = parent[i];
            At[i] = At[p] + Turn[p] * (Rest[i] - Rest[p]);
            Turn[i] = Turn[p] * more;
        }

        /// <summary>The same, but turned a given way, whatever it hangs on.</summary>
        protected void Point(int i, Quaternion turn) { int p = parent[i]; At[i] = At[p] + Turn[p] * (Rest[i] - Rest[p]); Turn[i] = turn; }

        /// <summary>Where a spot of the model as it was made is now, going along with a bone.</summary>
        public Vector3 On(int bone, Vector3 made_) => At[bone] + Turn[bone] * (made_ - Rest[bone]);

        static Quaternion Aim(Vector3 was, Vector3 now, Vector3 wasPole, Vector3 pole) => Quaternion.LookRotation(now, pole) * Quaternion.Inverse(Quaternion.LookRotation(was, wasPole));

        /// <summary>
        /// Two bones that reach from where the first hangs (shift: a bit away from there) to a spot, bending towards the pole. The third
        /// starts where they end. Returns how much too far that was.
        /// </summary>
        protected float Limb(int up, int low, int end, Vector3 to, Vector3 wasPole, Vector3 pole, Vector3 shift = default)
        {
            int p = parent[up];
            var from = At[p] + Turn[p] * (Rest[up] - Rest[p]) + shift;
            Vector3 a = Rest[low] - Rest[up], b = Rest[end] - Rest[low], way = to - from;
            // Never quite straight: a limb slows down on its way there, or the joint would snap open and shut.
            float l1 = a.magnitude, l2 = b.magnitude, want = way.magnitude, most = (l1 + l2) * 0.998f, soft = most * 0.05f;
            float d = Mathf.Max(want > most - soft ? most - soft * Mathf.Exp((most - soft - want) / soft) : want, Mathf.Abs(l1 - l2) + 0.004f);
            way = want < 1e-4f ? Vector3.down : way / want;
            var side = pole - way * Vector3.Dot(pole, way);
            side = side.sqrMagnitude < 1e-6f ? Vector3.Cross(way, Vector3.right) : side.normalized;
            float along = (l1 * l1 - l2 * l2 + d * d) / (2f * d), off = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
            var mid = from + way * along + side * off;
            // Both are turned round the hinge between them. The pole won't do for that: a bone that points along it, as in a leg that's folded up, would flip over.
            Vector3 hinge = Vector3.Cross(way, side), wasHinge = Vector3.Cross(a + b, wasPole);
            At[up] = from; Turn[up] = Aim(a, mid - from, wasHinge, hinge);
            At[low] = mid; At[end] = from + way * d; Turn[low] = Aim(b, At[end] - mid, wasHinge, hinge);
            return want - d;
        }

        /// <summary>Points a bone from where it already is to a spot.</summary>
        protected void Toward(int i, Vector3 was, Vector3 to, Vector3 wasPole, Vector3 pole) { var d = to - At[i]; if (d.sqrMagnitude > 1e-8f) Turn[i] = Aim(was, d, wasPole, pole); }

        /// <summary>Puts the model there and all its bones in place.</summary>
        protected void Place(Vector3 at, Quaternion turn)
        {
            if (root == null) return;
            root.SetPositionAndRotation(at, turn);
            if (!Whole) return;
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(at + turn * At[i], turn * Turn[i] * made[i]);
        }

        protected static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        protected static float Follow(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-rate * dt));
        protected static float Between(float a, float b, float v) => Ease(Mathf.InverseLerp(a, b, v));

        /// <summary>
        /// Follows something as if on a spring: sets off gently, and takes its speed along when that something changes its mind. Worked out exactly, so
        /// it's the same however long a frame lasts. quick: the more, the sooner it's there. damp: 1 stops right there, less goes a little past it first.
        /// </summary>
        protected static void Swing(ref float at, ref float speed, float to, float quick, float damp, float dt)
        {
            damp = Mathf.Min(damp, 0.999f);
            float slows = damp * quick, turns = quick * Mathf.Sqrt(1f - damp * damp), left = Mathf.Exp(-slows * dt), c = Mathf.Cos(turns * dt), s = Mathf.Sin(turns * dt) / turns, off = at - to, was = speed;
            at = to + left * ((c + slows * s) * off + s * was);
            speed = left * ((c - slows * s) * was - quick * quick * s * off);
        }

        /// <summary>
        /// Where a foot is in its step: from 0.5 ahead to 0.5 behind while it's down, for `duty` of the time, and back through the air. It leaves
        /// the ground and comes down again as fast as the ground goes by, so there's no jerk in it. rise: 0 to 1, how high it's lifted.
        /// </summary>
        protected static float Step(float phase, float duty, out float rise)
        {
            rise = 0f;
            if (phase < duty) return 0.5f - phase / duty;
            float u = (phase - duty) / (1f - duty), back = Mathf.Min((1f - duty) / duty, 2f);
            rise = 16f * u * u * (1f - u) * (1f - u);
            return Ease(u) - 0.5f - back * u * (1f - u) * (1f - 2f * u);
        }
    }
}
