using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// Makes a guest's skin and clothes bend. Art/Den/soft.py wrote into the second and third texture coordinates of a mesh which bones move
    /// each spot: four numbers, the whole part a bone of Rig, the rest its share. Meshes without them are stiff, and hang on a limb as they are.
    /// </summary>
    public static class DenSkin
    {
        static readonly Dictionary<Mesh, Mesh> made = new Dictionary<Mesh, Mesh>();

        /// <summary>Puts something that bends in the place of r, or gives r back if it's stiff. root: what the bones are under, straight and at size 1 in there.</summary>
        public static Renderer Bend(Renderer r, Transform root, Transform[] bones)
        {
            var filter = r.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2)) return r;
            if (!made.TryGetValue(mesh, out var soft) || soft == null) made[mesh] = soft = Soften(mesh, root.worldToLocalMatrix * r.transform.localToWorldMatrix);

            var go = new GameObject(r.name) { layer = r.gameObject.layer };
            go.transform.SetParent(root, false);
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = soft;
            skin.bones = bones;
            skin.rootBone = root;
            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = false; // DenKid says how much room it takes up
            skin.skinnedMotionVectors = false;
            skin.sharedMaterial = r.sharedMaterial;
            skin.lightProbeUsage = r.lightProbeUsage;
            skin.reflectionProbeUsage = r.reflectionProbeUsage;
            skin.motionVectorGenerationMode = r.motionVectorGenerationMode;
            skin.shadowCastingMode = r.shadowCastingMode;
            skin.receiveShadows = r.receiveShadows;
            r.gameObject.SetActive(false);
            Object.Destroy(r.gameObject);
            return skin;
        }

        /// <summary>place: from the mesh to the body it was made on.</summary>
        static Mesh Soften(Mesh from, Matrix4x4 place)
        {
            var mesh = Object.Instantiate(from);
            mesh.name = from.name;
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            List<Vector2> first = new List<Vector2>(), second = new List<Vector2>();
            from.GetUVs(1, first);
            from.GetUVs(2, second);
            var weights = new BoneWeight[first.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                Vector2 a = first[i], b = second[i];
                int i0 = Bone(a.x), i1 = Bone(a.y), i2 = Bone(b.x), i3 = Bone(b.y);
                float w0 = a.x - i0, w1 = a.y - i1, w2 = b.x - i2, w3 = b.y - i3, all = 1f / Mathf.Max(1e-4f, w0 + w1 + w2 + w3);
                weights[i] = new BoneWeight { boneIndex0 = i0, boneIndex1 = i1, boneIndex2 = i2, boneIndex3 = i3, weight0 = w0 * all, weight1 = w1 * all, weight2 = w2 * all, weight3 = w3 * all };
            }
            var rest = new Matrix4x4[Rig.Count];
            for (int i = 0; i < rest.Length; i++) rest[i] = Matrix4x4.TRS(Rig.RestAt[i], Rig.RestTurn[i], Vector3.one).inverse * place;
            mesh.boneWeights = weights;
            mesh.bindposes = rest;
            mesh.uv2 = mesh.uv3 = null; // they've done their work
            return mesh;
        }

        // The numbers went through a file: a share of 0 can end up a hair under its bone.
        static int Bone(float number) => Mathf.Clamp(Mathf.FloorToInt(number + 1e-4f), 0, Rig.Count - 1);
    }
}
