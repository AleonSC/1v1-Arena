using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>A cable from the wall to its plug: a string of points that keep their distance, with a tube round them. Only for show; the game just knows how long it is.</summary>
    public sealed class EndsCable
    {
        const int Points = 22, Fine = 4, Rings = (Points - 1) * Fine + 1, Sides = 7;
        const float Thick = 0.019f, Gap = Rules.Cord * 1.04f / (Points - 1);

        readonly Vector3[] now = new Vector3[Points], old = new Vector3[Points], was = new Vector3[Points], line = new Vector3[Points];
        readonly Vector3[] at = new Vector3[Rings * Sides], normal = new Vector3[Rings * Sides], curve = new Vector3[Rings];
        readonly Mesh mesh;
        readonly Vector3 root, away;
        bool placed;

        public EndsCable(Transform parent, int plug)
        {
            root = Station.Roots[plug] + Station.RootOut(plug) * 0.05f;
            away = Station.RootOut(plug);
            var colour = new Color32[at.Length];
            var tris = new int[(Rings - 1) * Sides * 6];
            // Black rubber with a yellow ring now and then
            for (int i = 0; i < Rings; i++) for (int k = 0; k < Sides; k++) colour[i * Sides + k] = i % 21 == 10 ? new Color32(239, 190, 37, 110) : new Color32(52, 58, 66, 96);
            for (int i = 0, n = 0; i < Rings - 1; i++)
                for (int k = 0; k < Sides; k++)
                {
                    int a = i * Sides + k, b = i * Sides + (k + 1) % Sides;
                    tris[n++] = a; tris[n++] = b; tris[n++] = a + Sides; tris[n++] = b; tris[n++] = b + Sides; tris[n++] = a + Sides;
                }
            mesh = new Mesh { name = "Cable", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.vertices = at; mesh.normals = normal; mesh.colors32 = colour; mesh.triangles = tris;
            mesh.bounds = new Bounds(root, Vector3.one * (Rules.Cord * 2.4f));
            EndsLook.Body("Cable " + plug, parent, mesh);
        }

        public void Destroy() => Object.Destroy(mesh);
        public void Jump() => placed = false;

        /// <summary>Where a cable leaves its plug, and which way.</summary>
        static Vector3 Tail(Vector3 plug, Quaternion turn, out Vector3 way) { way = turn * Vector3.down; return plug + way * 0.105f; }

        /// <summary>One step of the game. pull: the engines.</summary>
        public void Tick(Vector3 plug, Quaternion turn, Vector3 pull)
        {
            const float dt = Rules.Frame;
            Vector3 end = Tail(plug, turn, out var way);
            if (!placed)
            {
                placed = true;
                Vector3 side = Vector3.Cross(away, end - root).normalized;
                for (int i = 0; i < Points; i++)
                {
                    float u = i / (Points - 1f), v = 1f - u;
                    now[i] = v * v * v * root + 3f * v * v * u * (root + away * 0.9f + side * 0.5f) + 3f * v * u * u * (end + way * 0.9f - side * 0.5f) + u * u * u * end;
                    old[i] = was[i] = now[i];
                }
            }
            for (int i = 0; i < Points; i++)
            {
                was[i] = now[i];
                Vector3 step = (now[i] - old[i]) * 0.975f;
                old[i] = now[i];
                now[i] += Vector3.ClampMagnitude(step, 0.12f) + pull * (dt * dt);
            }
            for (int k = 0; k < 14; k++)
            {
                now[0] = root; now[1] = root + away * Gap; now[Points - 1] = end; now[Points - 2] = end + way * Gap;
                for (int i = 1; i < Points - 2; i++) Hold(i, i + 1, Gap);
                // It doesn't bend sharply
                for (int i = 0; i < Points - 2; i++) Apart(i, i + 2, Gap * 1.86f);
                for (int i = 0; i < Points - 4; i++) Apart(i, i + 4, Gap * 3.1f);
            }
            for (int i = 2; i < Points - 2; i++) { Vector3 none = Vector3.zero; Station.Keep(ref now[i], ref none, 0.05f, 0f); }
        }

        void Apart(int a, int b, float least) { if ((now[b] - now[a]).sqrMagnitude < least * least) Hold(a, b, least, 0.5f); }

        void Hold(int a, int b, float far, float firm = 1f)
        {
            Vector3 way = now[b] - now[a];
            float length = way.magnitude;
            if (length < 1e-5f) return;
            way *= (length - far) / length * 0.5f * firm;
            now[a] += way; now[b] -= way;
        }

        /// <summary>One picture: t from the last step to this one, and where the plug is shown.</summary>
        public void Draw(float t, Vector3 plug, Quaternion turn)
        {
            if (!placed) return;
            Vector3 end = Tail(plug, turn, out var way);
            for (int i = 0; i < Points; i++) line[i] = Vector3.LerpUnclamped(was[i], now[i], t);
            line[0] = root; line[Points - 1] = end; line[Points - 2] = end + way * Gap;
            // A smooth curve through all of them
            for (int i = 0; i < Rings; i++)
            {
                int k = Mathf.Min(i / Fine, Points - 2);
                float u = i / (float)Fine - k, uu = u * u, uuu = uu * u;
                Vector3 p = line[Mathf.Max(k - 1, 0)], q = line[k], r = line[k + 1], s = line[Mathf.Min(k + 2, Points - 1)];
                curve[i] = 0.5f * (2f * q + (r - p) * u + (2f * p - 5f * q + 4f * r - s) * uu + (3f * q - p - 3f * r + s) * uuu);
            }
            Vector3 side = Mathf.Abs(away.y) > 0.5f ? Vector3.right : Vector3.up;
            for (int i = 0; i < Rings; i++)
            {
                Vector3 along = (curve[Mathf.Min(i + 1, Rings - 1)] - curve[Mathf.Max(i - 1, 0)]).normalized;
                side = (side - along * Vector3.Dot(side, along)).normalized;
                Vector3 up = Vector3.Cross(along, side);
                for (int k = 0; k < Sides; k++)
                {
                    float a = k * 2f * Mathf.PI / Sides;
                    Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    normal[i * Sides + k] = n;
                    at[i * Sides + k] = curve[i] + n * Thick;
                }
            }
            mesh.vertices = at;
            mesh.normals = normal;
        }
    }
}
