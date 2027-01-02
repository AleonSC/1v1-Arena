using System.Collections.Generic;
using UnityEngine;

namespace Skate
{
    /// <summary>The skater's bones, in the order SkaterPose works them out.</summary>
    public enum Bone { Hips, Spine, Chest, Neck, Head, ArmL, ForeL, HandL, LegL, ShinL, FootL, ArmR, ForeR, HandR, LegR, ShinR, FootR }

    /// <summary>One skater on screen: the model from Blender, put into whatever pose SkaterPose has in mind.</summary>
    public sealed class SkaterModel
    {
        public const int Bones = 17;
        /// <summary>From the soles down to the ice: BLADE in Art/ThinIce/skater.py.</summary>
        public const float Blade = 0.075f;

        public readonly Transform Root;
        public bool Whole { get; private set; } = true;
        readonly Transform[] bones = new Transform[Bones];
        readonly Quaternion[] own = new Quaternion[Bones];
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Color color;

        /// <summary>Where each bone begins on the model as it was made, standing on its blades.</summary>
        public readonly Vector3[] From = new Vector3[Bones];

        public SkaterModel(int player, Transform parent, Color color)
        {
            this.color = color;
            Root = SkateLook.Put("Skater", parent, (r, part) =>
            {
                renderers.Add(r);
                if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
                if (r.name.EndsWith(player == 0 ? "_Two" : "_One")) r.enabled = false; // the number on their back
            });
            Root.name = "Skater " + (player + 1);
            var found = new Dictionary<string, Transform>();
            foreach (var t in Root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            for (int i = 0; i < Bones; i++)
                if (!found.TryGetValue(((Bone)i).ToString(), out bones[i])) { Whole = false; Debug.LogError("The skater has no bone called " + (Bone)i); }
            if (!Whole) return;
            for (int i = 0; i < Bones; i++)
            {
                From[i] = Root.InverseTransformPoint(bones[i].position) + Vector3.up * Blade;
                own[i] = Quaternion.Inverse(Root.rotation) * bones[i].rotation;
            }
        }

        /// <summary>Puts every bone where the pose has it. s and x: where on the canal, for the light.</summary>
        public void Show(SkaterPose pose, float s, float x)
        {
            if (!Whole) return;
            // Parents first: moving one takes its children along.
            for (int i = 0; i < Bones; i++) bones[i].SetPositionAndRotation(Root.TransformPoint(pose.At[i]), Root.rotation * pose.Turn[i] * own[i]);
            SkateLook.Place(block, color, s, x, SkateLook.Racer);
            foreach (var r in renderers) r.SetPropertyBlock(block);
        }
    }
}
