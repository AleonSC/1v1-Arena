using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saber
{
    /// <summary>
    /// A duelist modelled in Blender (Art/Blender, imported from Resources/Saber): one skinned body and some loose parts.
    /// Whatever way the importer turned the bones, each remembers how it sat on its joint when the model stood still, and
    /// Put moves it along with that joint from then on.
    /// </summary>
    public class Rig
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Shader shader;

        readonly Transform parent;
        readonly Dictionary<string, Transform> all = new Dictionary<string, Transform>();

        /// <summary>model: a file in Resources/Saber.</summary>
        public Rig(Transform parent, string model)
        {
            this.parent = parent;
            foreach (var t in Load(parent, model).GetComponentsInChildren<Transform>(true)) all[t.name] = t;
        }

        /// <summary>Puts a model in the scene with the game's own materials. They go by the names they have in Blender: see Skin.</summary>
        public static GameObject Load(Transform parent, string model)
        {
            var go = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Saber/" + model), parent, false);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Named(mats[i] != null ? mats[i].name : "Plain");
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the shader does its own
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer s) { s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = true; }
            }
            return go;
        }

        static Material Named(string name)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            if (!Enum.TryParse(name, out Skin skin)) skin = Skin.Plain;
            if (shader == null) shader = Resources.Load<Shader>("SaberLit");
            m = new Material(Skins.Of(skin)) { name = name, shader = shader }; // keeps the pictures and numbers
            m.SetFloat("_Cull", skin == Skin.Cloth ? 0f : 2f); // robes are one layer of cloth, seen from both sides
            return materials[name] = m;
        }

        public bool Has(string bone) => all.ContainsKey(bone);

        /// <summary>Where a bone is while the model stands still, seen from the model's feet.</summary>
        public Vector3 Rest(string bone) => parent.InverseTransformPoint(all[bone].position);

        /// <summary>
        /// Ties a bone or part to a joint. rest: which way the joint is turned while the model stands still.
        /// </summary>
        public Bone Tie(string name, Quaternion rest) => new Bone(all[name], Quaternion.Inverse(rest) * (Quaternion.Inverse(parent.rotation) * all[name].rotation));

        public void Show(string name, bool on)
        {
            var go = all[name].gameObject;
            if (go.activeSelf != on) go.SetActive(on);
        }
    }

    public readonly struct Bone
    {
        readonly Transform bone;
        readonly Quaternion sits;
        public Bone(Transform bone, Quaternion sits) { this.bone = bone; this.sits = sits; }
        public void Put(Vector3 at, Quaternion turn) => bone.SetPositionAndRotation(at, turn * sits);
        public void Put(Transform joint) => Put(joint.position, joint.rotation);
    }
}
