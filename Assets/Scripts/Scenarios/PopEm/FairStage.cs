using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fair
{
    /// <summary>
    /// Puts on the screen what FairShow asks for, for one camera at a time. The models come from Art/PopEm, all of them in two files
    /// (Resources/PopEm/Places.bytes and Toons.bytes); how those are laid out is in write() in Art/PopEm/kit.py.
    /// </summary>
    public sealed class FairStage
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly int own = Shader.PropertyToID("_Own"), shown = Shader.PropertyToID("_Shown"), bones = Shader.PropertyToID("_Rig");

        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        /// <summary>Whose picture it goes in.</summary>
        public Camera Camera;

        public FairStage() { if (meshes.Count == 0) { Read("Places"); Read("Toons"); } }

        // ---------------------------------------------------------------- what FairShow calls

        public void Sky() => Put("Sky", Matrix4x4.Translate(Camera.transform.position), "FairSky");

        /// <summary>tone: how light its dyed parts are; paint: 0 grey, 1 red, 2 blue; up: lighter all over; key: another one for each of the same kind, so that there's a line between them.</summary>
        public void Draw(string mesh, in Matrix4x4 m, float tone = 0.7f, int paint = 0, float up = 0f, int key = 0)
        {
            block.SetVector(own, new Vector4(tone, paint, up, (key % 24 + 24) % 24));
            Put(mesh, m, "FairWorld");
        }

        /// <summary>Somebody with arms and legs. See Pose for rig, Face for shown.</summary>
        public void Toon(string mesh, in Matrix4x4 m, Vector4[] rig, int shown, float tone = 0.7f, int paint = 0, float up = 0f, int key = 0)
        {
            block.SetVector(own, new Vector4(tone, paint, up, (key % 24 + 24) % 24));
            block.SetFloat(FairStage.shown, shown);
            block.SetVectorArray(bones, rig);
            Put(mesh, m, "FairToon");
        }

        void Put(string mesh, in Matrix4x4 m, string by)
        {
            if (meshes.TryGetValue(mesh, out var shape)) Graphics.DrawMesh(shape, m, Get(by), 0, Camera, 0, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        // ---------------------------------------------------------------- where it comes from

        public static Material Get(string name)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            var shader = Resources.Load<Shader>("PopEm/" + name);
            if (shader == null) { Debug.LogError("Missing shader: Resources/PopEm/" + name); shader = Make.LitBase.shader; }
            return materials[name] = new Material(shader) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static void Read(string file)
        {
            var asset = Resources.Load<TextAsset>("PopEm/" + file);
            if (asset == null) { Debug.LogError("Missing models: Resources/PopEm/" + file + ".bytes"); return; }
            var all = asset.bytes;
            Resources.UnloadAsset(asset);
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(all, at - 4); }
            T[] Take<T>(int n) where T : struct
            {
                var v = new T[n];
                var to = MemoryMarshal.AsBytes(v.AsSpan());
                new ReadOnlySpan<byte>(all, at, to.Length).CopyTo(to);
                at += to.Length;
                return v;
            }
            for (int left = Int(); left > 0; left--)
            {
                int letters = all[at++];
                string name = System.Text.Encoding.ASCII.GetString(all, at, letters);
                at += letters;
                int points = Int(), corners = Int();
                bool bends = all[at++] != 0;
                var mesh = new Mesh { name = "Fair " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.vertices = Take<Vector3>(points);
                var packed = Take<sbyte>(points * 3);
                var normals = new Vector3[points];
                for (int i = 0; i < points; i++) normals[i] = new Vector3(packed[i * 3], packed[i * 3 + 1], packed[i * 3 + 2]) / 127f;
                mesh.normals = normals;
                mesh.colors32 = Take<Color32>(points);
                if (bends)
                {
                    // Which bone it hangs from and which part of the face it is; and how far along the hose
                    var bone = Take<byte>(points * 2);
                    var along = Take<float>(points);
                    Vector2[] a = new Vector2[points], b = new Vector2[points];
                    for (int i = 0; i < points; i++) { a[i] = new Vector2(bone[i * 2], bone[i * 2 + 1]); b[i] = new Vector2(along[i], 0f); }
                    mesh.SetUVs(0, a);
                    mesh.SetUVs(1, b);
                }
                if (points < 65536) mesh.SetIndices(Take<ushort>(corners), MeshTopology.Triangles, 0, !bends);
                else { mesh.indexFormat = IndexFormat.UInt32; mesh.SetIndices(Take<int>(corners), MeshTopology.Triangles, 0, true); }
                // Nobody can tell from the mesh where its arms will be, and the sky is all around
                if (bends) mesh.bounds = new Bounds(new Vector3(0f, 0.9f, 0f), Vector3.one * 4f);
                else if (name == "Sky") mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }
}
