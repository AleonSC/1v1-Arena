using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tin
{
    /// <summary>
    /// Puts on the screen what TinShow asks for. The models come from Art/KickTheCan, all of them in two files (Resources/KickTheCan/Street.bytes and Things.bytes); how those
    /// are laid out is in write() in Art/KickTheCan/shapes.py.
    /// </summary>
    public sealed class TinStage
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly int own = Shader.PropertyToID("_Own"), shown = Shader.PropertyToID("_Shown"), bones = Shader.PropertyToID("_Rig");

        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Camera camera;

        public TinStage(Camera camera)
        {
            this.camera = camera;
            if (meshes.Count == 0) { Read("Street"); Read("Things"); }
        }

        // ---------------------------------------------------------------- what TinShow calls

        public void Sky() => Put("Sky", Matrix4x4.Translate(camera.transform.position), "TinSky");
        public void Street() => Put("Street", Matrix4x4.identity, "TinStreet");

        /// <summary>own: what its white parts look like. glow: how much of that needs no light. shade: it throws a shadow.</summary>
        public void Thing(string mesh, in Matrix4x4 m, Color own, float glow, bool shade)
        {
            block.SetVector(TinStage.own, new Vector4(own.r, own.g, own.b, glow));
            Put(mesh, m, "TinThing");
            if (shade) Put(mesh, m, "TinShadeStill");
        }

        /// <summary>Somebody with arms and legs. See Fair.Pose for rig, Looks for shown. own: seen with their own eyes, so without a head. Its shadow is there.</summary>
        public void Kid(string mesh, in Matrix4x4 m, Vector4[] rig, int shown, bool own)
        {
            block.SetFloat(TinStage.shown, shown);
            block.SetVectorArray(bones, rig);
            Put(mesh, m, "TinShade");
            if (own)
            {
                // All of it in one point
                for (int i = 6; i < 9; i++) rig[i] = Vector4.zero;
                block.SetVectorArray(bones, rig);
            }
            Put(mesh, m, "TinKid");
        }

        void Put(string mesh, in Matrix4x4 m, string by)
        {
            if (meshes.TryGetValue(mesh, out var shape)) Graphics.DrawMesh(shape, m, Get(by), 0, camera, 0, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        // ---------------------------------------------------------------- where it comes from

        public static Material Get(string name)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            var shader = Resources.Load<Shader>("KickTheCan/" + name);
            if (shader == null) { Debug.LogError("Missing shader: Resources/KickTheCan/" + name); shader = Make.LitBase.shader; }
            return materials[name] = new Material(shader) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static void Read(string file)
        {
            var asset = Resources.Load<TextAsset>("KickTheCan/" + file);
            if (asset == null) { Debug.LogError("Missing models: Resources/KickTheCan/" + file + ".bytes"); return; }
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
                var mesh = new Mesh { name = "Tin " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.vertices = Take<Vector3>(points);
                var packed = Take<sbyte>(points * 3);
                var normals = new Vector3[points];
                for (int i = 0; i < points; i++) normals[i] = new Vector3(packed[i * 3], packed[i * 3 + 1], packed[i * 3 + 2]) / 127f;
                mesh.normals = normals;
                mesh.colors32 = Take<Color32>(points);
                if (bends)
                {
                    // Which bone it hangs from and which part of the face it is; and how far along the arm or leg
                    var bone = Take<byte>(points * 2);
                    var along = Take<float>(points);
                    Vector2[] a = new Vector2[points], b = new Vector2[points];
                    for (int i = 0; i < points; i++) { a[i] = new Vector2(bone[i * 2], bone[i * 2 + 1]); b[i] = new Vector2(along[i], 0f); }
                    mesh.SetUVs(0, a);
                    mesh.SetUVs(1, b);
                }
                if (points < 65536) mesh.SetIndices(Take<ushort>(corners), MeshTopology.Triangles, 0, false);
                else { mesh.indexFormat = IndexFormat.UInt32; mesh.SetIndices(Take<int>(corners), MeshTopology.Triangles, 0, false); }
                // The street and the sky are always there, and nobody can tell from a mesh how far its shadow falls
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (name == "Street" || name == "Sky" ? 500f : 16f));
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }
}
