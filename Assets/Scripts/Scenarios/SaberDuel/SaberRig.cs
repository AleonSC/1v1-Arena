using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saber
{
    /// <summary>
    /// Somebody modelled in Blender (Art/Blender and Art/WizardDuel, imported from Resources): one skinned body and some loose parts.
    /// Whatever way the importer turned the bones, each remembers how it sat on its joint when the model stood still, and
    /// Put moves it along with that joint from then on.
    /// </summary>
    public class Rig
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        readonly Transform parent;
        readonly Dictionary<string, Transform> all = new Dictionary<string, Transform>();
        readonly Dictionary<Transform, Matrix4x4> stood = new Dictionary<Transform, Matrix4x4>();

        /// <summary>Everything of the model that is drawn.</summary>
        public readonly Renderer[] Drawn;

        /// <summary>model: a file in Resources/SaberDuel.</summary>
        public Rig(Transform parent, string model) : this(parent, Load(parent, model)) { }

        /// <summary>One that is in the scene already: see Load.</summary>
        public Rig(Transform parent, GameObject model)
        {
            this.parent = parent;
            Drawn = model.GetComponentsInChildren<Renderer>(true);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                all[t.name] = t;
                stood[t] = parent.worldToLocalMatrix * t.localToWorldMatrix;
            }
        }

        public static GameObject Load(Transform parent, string model) => Load(parent, "SaberDuel/" + model, "SaberLit");

        /// <summary>Puts a model in the scene with the game's own materials. They go by the names they have in Blender: see Skin.</summary>
        public static GameObject Load(Transform parent, string path, string shader)
        {
            var go = UnityEngine.Object.Instantiate(Resources.Load<GameObject>(path), parent, false);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Named(mats[i] != null ? mats[i].name : "Plain", shader);
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the shader does its own
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer s) { s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = true; }
            }
            return go;
        }

        public static Material Named(string name, string shader)
        {
            if (materials.TryGetValue(shader + name, out var m) && m != null) return m;
            if (!Enum.TryParse(name, out Skin skin)) skin = Skin.Plain;
            m = new Material(Skins.Of(skin)) { name = name, shader = Resources.Load<Shader>(shader) }; // keeps the pictures and numbers
            m.SetFloat("_Cull", skin == Skin.Cloth ? 0f : 2f); // robes are one layer of cloth, seen from both sides
            return materials[shader + name] = m;
        }

        public bool Has(string bone) => all.ContainsKey(bone);

        /// <summary>Where a bone is while the model stands still, seen from the model's feet.</summary>
        public Vector3 Rest(string bone) => parent.InverseTransformPoint(all[bone].position);

        public Transform Find(string bone) => all[bone];
        /// <summary>From a bone or part to the model, the way it all was while the model stood still.</summary>
        public Matrix4x4 Stood(Transform bone) => stood[bone];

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
