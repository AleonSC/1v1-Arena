using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Which way is out at every corner of a model, for the ink round the fighters. A hard edge has a normal for each of its sides, and ink
/// pushed out along those would tear open there: so all corners on one spot get one way out between them.
/// </summary>
public static class SunderEdge
{
    public static Vector4[] Outward(Vector3[] at, Vector3[] normals, int[] tris)
    {
        float big = 1e-6f;
        foreach (var p in at) big = Mathf.Max(big, Mathf.Max(Mathf.Abs(p.x), Mathf.Max(Mathf.Abs(p.y), Mathf.Abs(p.z))));
        float fine = 2000f / big; // whatever it is measured in
        var spots = new Dictionary<(int, int, int), int>();
        var spot = new int[at.Length];
        for (int i = 0; i < at.Length; i++)
        {
            var key = (Mathf.RoundToInt(at[i].x * fine), Mathf.RoundToInt(at[i].y * fine), Mathf.RoundToInt(at[i].z * fine));
            if (!spots.TryGetValue(key, out spot[i])) spots[key] = spot[i] = spots.Count;
        }
        var sum = new Vector3[spots.Count];
        for (int t = 0; t < tris.Length; t += 3)
            for (int k = 0; k < 3; k++)
            {
                int a = tris[t + k], b = tris[t + (k + 1) % 3], c = tris[t + (k + 2) % 3];
                Vector3 u = (at[b] - at[a]) / big, v = (at[c] - at[a]) / big, n = Vector3.Cross(u, v);
                float long_ = n.magnitude;
                if (long_ < 1e-12f) continue;
                n /= long_;
                if (Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f) n = -n;
                sum[spot[a]] += n * Mathf.Atan2(long_, Vector3.Dot(u, v)); // as much as it takes up of the corner
            }
        var result = new Vector4[at.Length];
        for (int i = 0; i < at.Length; i++)
        {
            var s = sum[spot[i]];
            float long_ = s.magnitude;
            s = long_ > 1e-5f ? s / long_ : normals[i];
            result[i] = new Vector4(s.x, s.y, s.z, 1f);
        }
        return result;
    }
}
