using UnityEngine;
using UnityEngine.Rendering;

namespace Sunder
{
    /// <summary>
    /// Ink and light: every effect of the fight that is drawn, as one mesh of cards that is filled anew for every picture. What comes
    /// later lies over what came before. The shader (SunderStorm) has the shapes, and turns the cards to whichever camera is looking.
    /// </summary>
    public sealed class SunderStorm
    {
        /// <summary>The shapes the shader knows. What each wants in k is written there.</summary>
        public const int Ink = 0, Cut = 1, Ring = 2, Arc = 3, Core = 4, Streak = 5, Beam = 6, Burst = 7, Shield = 8, Jet = 9, Aura = 10, Chip = 11, Boom = 12, Sun = 13, Gate = 14;

        /// <summary>Whose inks: a fighter's (0, 1), bone and spray, and the same fighter's sparks in their other colour (Bolt + who), and the stage's own.</summary>
        public const int Pale = 2, Bolt = 3, White = 5, Stage = 6, Sets = 8;

        readonly int Max;

        readonly Mesh mesh;
        readonly Vector3[] at;
        readonly Vector4[] uv, x, y, rest;
        readonly Vector2[] more;
        readonly int[] tris;
        int n;

        /// <param name="most">How many cards there may be at once.</param>
        public SunderStorm(Transform parent, Material material, int most)
        {
            Max = most;
            at = new Vector3[Max * 4]; uv = new Vector4[Max * 4]; x = new Vector4[Max * 4]; y = new Vector4[Max * 4]; rest = new Vector4[Max * 4]; more = new Vector2[Max * 4]; tris = new int[Max * 6];
            var go = new GameObject("Storm");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Sunder storm", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            SunderLook.Plain(go.AddComponent<MeshRenderer>(), material);
            for (int q = 0; q < Max; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        public int Count => n;
        public void Begin() => n = 0;

        void Add(int kind, int ink, Vector3 p, Vector4 lies, Vector4 across, Vector4 k, float seed, float full, float behind)
        {
            if (n >= Max || full <= 0.004f) return;
            across.w = ink;
            for (int c = 0; c < 4; c++)
            {
                int i = n * 4 + c;
                at[i] = p; x[i] = lies; y[i] = across; rest[i] = k;
                uv[i] = new Vector4(c < 2 ? -1f : 1f, c == 1 || c == 2 ? 1f : -1f, kind, seed);
                more[i] = new Vector2(full, behind);
            }
            n++;
        }

        /// <summary>Faces whoever looks, `size` to each side. behind: it counts as so much further off than it is. tip, lean: how far its right and its upper edge go away from the eye. turn: in radians.</summary>
        public void Facing(int kind, int ink, Vector3 p, float size, Vector4 k, float seed = 0f, float full = 1f, float behind = 0f, float tip = 0f, float lean = 0f, float turn = 0f)
        {
            if (size > 0f) Add(kind, ink, p, new Vector4(size, tip, lean, 1f), new Vector4(turn, 0f, 0f, 0f), k, seed, full, behind);
        }

        /// <summary>A card that lies as it is told: from its middle to its right and to its upper edge.</summary>
        public void Card(int kind, int ink, Vector3 p, Vector3 right, Vector3 up, Vector4 k, float seed = 0f, float full = 1f, float behind = 0f) =>
            Add(kind, ink, p, new Vector4(right.x, right.y, right.z, 0f), new Vector4(up.x, up.y, up.z, 0f), k, seed, full, behind);

        /// <summary>Lies flat across `way`.</summary>
        public void Across(int kind, int ink, Vector3 p, Vector3 way, float size, Vector4 k, float seed = 0f, float full = 1f, float behind = 0f)
        {
            if (size <= 0f) return;
            Vector3 right = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f * way.magnitude ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(right, way).normalized;
            Card(kind, ink, p, right * size, up * size, k, seed, full, behind);
        }

        /// <summary>From a to b, where its point is, `wide` to either side.</summary>
        public void Along(int kind, int ink, Vector3 a, Vector3 b, float wide, Vector4 k, float seed = 0f, float full = 1f, float behind = 0f)
        {
            var way = b - a;
            if (wide > 0f && way.sqrMagnitude > 1e-6f) Add(kind, ink, a, new Vector4(way.x, way.y, way.z, 2f), new Vector4(wide, 0f, 0f, 0f), k, seed, full, behind);
        }

        /// <summary>Flat in the picture and straight away from p: at which angle, from how far off, how long. Less than nought runs inwards.</summary>
        public void Ray(int kind, int ink, Vector3 p, float angle, float from, float length, float wide, Vector4 k, float seed = 0f, float full = 1f, float behind = 0f)
        {
            if (wide > 0f) Add(kind, ink, p, new Vector4(angle, from, length, 3f), new Vector4(wide, 0f, 0f, 0f), k, seed, full, behind);
        }

        public void End()
        {
            mesh.Clear(true);
            if (n == 0) return;
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(at, 0, n * 4, quick);
            mesh.SetUVs(0, uv, 0, n * 4, quick);
            mesh.SetUVs(1, x, 0, n * 4, quick);
            mesh.SetUVs(2, y, 0, n * 4, quick);
            mesh.SetUVs(3, rest, 0, n * 4, quick);
            mesh.SetUVs(4, more, 0, n * 4, quick);
            mesh.SetIndices(tris, 0, n * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        }
    }
}
