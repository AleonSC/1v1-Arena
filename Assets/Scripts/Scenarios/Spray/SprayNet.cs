using System.IO;
using UnityEngine;

/// <summary>
/// The net under the rooftops of Spray Rush: whoever jumps or falls off a roof is thrown back up, higher than all of them but the tower
/// in the middle. It reaches past the town on every side and turns up at the edge, so there's no way off it.
/// SprayRunner uses the numbers. VoxelView puts up what it looks like, so the online joiner's machine makes its own.
/// </summary>
public sealed class SprayNet
{
    /// <summary>How high it hangs, just over the mist, and how fast it throws: to about 13.</summary>
    public const float Top = 1f, Throw = 24.5f;
    /// <summary>How far it goes on past the town, and how far out you can still get about at full speed.</summary>
    public const float Reach = 12f, Free = 4f;
    /// <summary>It gives way this much at most, and pushes back at least this hard.</summary>
    public const float Give = 0.8f, Push = 345f;
    const float Fine = 0.5f; // between the corners of its mesh

    static readonly int[] dentIds = { Shader.PropertyToID("_SprayDent0"), Shader.PropertyToID("_SprayDent1") };
    static readonly int reachId = Shader.PropertyToID("_SprayReach");

    /// <summary>What it's made of, to be shown the light of the paint.</summary>
    public readonly Material Material;
    readonly Mesh mesh;
    readonly GameObject sheet;
    readonly byte[] bounces = new byte[2]; // per player, going round
    readonly Vector4[] dents = { new Vector4(0, 0, 99f, 0), new Vector4(0, 0, 99f, 0) }; // where each last came down (x, z), and how long ago

    /// <summary>How far outside the town this is along one axis; below 0 = inside.</summary>
    public static float Outside(float at, float size) => Mathf.Max(-at, at - size);

    /// <summary>How high the net is here.</summary>
    public static float Height(float x, float z)
    {
        float past = Mathf.Max(0f, Mathf.Max(Outside(x, SprayMap.Size), Outside(z, SprayMap.Size)) - 6f);
        return Top + 0.07f * past * past;
    }

    /// <summary>Out past the town, the speed further out along one axis dies down to nothing before the net ends.</summary>
    public static float Fence(float speed, float at, float fastest)
    {
        float past = Outside(at, SprayMap.Size) - Free;
        if (past <= 0f) return speed;
        float most = fastest * Mathf.Clamp01(1f - past / (Reach - 1f - Free));
        return at < 0f ? Mathf.Max(speed, -most) : Mathf.Min(speed, most);
    }

    /// <summary>What the net adds to the speed along one axis as it throws: back towards the town, if it's from outside.</summary>
    public static float Back(float at) => Mathf.Clamp(Outside(at, SprayMap.Size), 0f, 7f) * (at < 0f ? 0.9f : -0.9f);

    // ---------------------------------------------------------------- looks

    public SprayNet(Transform parent, VoxelGrid grid, SpraySite site)
    {
        int w = Mathf.RoundToInt((grid.W + Reach * 2f) / Fine), d = Mathf.RoundToInt((grid.D + Reach * 2f) / Fine);
        var at = new Vector3[(w + 1) * (d + 1)];
        var normals = new Vector3[at.Length];
        var corners = new int[w * d * 6];
        for (int z = 0, i = 0, c = 0; z <= d; z++)
            for (int x = 0; x <= w; x++, i++)
            {
                float px = x * Fine - Reach, pz = z * Fine - Reach;
                at[i] = new Vector3(px, Height(px, pz), pz);
                normals[i] = Vector3.up;
                if (x == w || z == d) continue;
                corners[c++] = i; corners[c++] = i + w + 1; corners[c++] = i + w + 2;
                corners[c++] = i; corners[c++] = i + w + 2; corners[c++] = i + 1;
            }
        mesh = new Mesh { name = "Spray Net" }; // not a primitive's name, or the Mirror would send it
        mesh.vertices = at;
        mesh.normals = normals;
        mesh.triangles = corners;
        mesh.RecalculateBounds();

        Material = SprayNight.Look("Net", site);
        Material.SetFloat(reachId, Reach);
        sheet = new GameObject("Net");
        sheet.transform.SetParent(parent, false);
        sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = sheet.AddComponent<MeshRenderer>();
        r.sharedMaterial = Material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>Somebody comes down in it here.</summary>
    public void Dent(int player, Vector3 at)
    {
        bounces[player]++;
        dents[player] = new Vector4(at.x, at.z, 0f, 0f);
    }

    public void Tick(float dt)
    {
        for (int p = 0; p < 2; p++)
        {
            Material.SetVector(dentIds[p], dents[p]);
            dents[p].z = Mathf.Min(dents[p].z + dt, 99f);
        }
    }

    public void Drop()
    {
        Object.Destroy(mesh);
        Object.Destroy(Material);
        Object.Destroy(sheet);
    }

    public void Write(BinaryWriter w)
    {
        for (int p = 0; p < 2; p++) { w.Write(bounces[p]); w.Write(dents[p].x); w.Write(dents[p].y); }
    }

    public void Read(BinaryReader r)
    {
        for (int p = 0; p < 2; p++)
        {
            byte n = r.ReadByte();
            float x = r.ReadSingle(), z = r.ReadSingle();
            if (n == bounces[p]) continue;
            bounces[p] = n;
            dents[p] = new Vector4(x, z, 0f, 0f);
        }
    }
}
