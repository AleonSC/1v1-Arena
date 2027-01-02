using System.Collections.Generic;
using UnityEngine;

namespace Sector
{
    /// <summary>The colours of Sector 7, and what everything in it is drawn with.</summary>
    public static class SectorLook
    {
        static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        public static readonly Color Ink = C(0x07060f), Night = C(0x0c0a1c), Tower = C(0x1c1740), Edge = C(0x2b2160), Cyan = C(0x19f0ff), Pink = C(0xff2a6d), Amber = C(0xffbe1a), White = C(0xe9fbff), Violet = C(0x8b3dff),
            Hull = C(0xcfd6ee), Hull2 = C(0x97a0c8), Hull3 = C(0x7a83b3), Dark = C(0x3b3370), Dark2 = C(0x2a2354), Steel = C(0xc3cfe2), Steel2 = C(0x66739a), Cloth = C(0x2c2558), Cloth2 = C(0x1d1840), Skin = C(0xc98f74);
        /// <summary>Whoever plays here is cyan, the other one pink. On both machines.</summary>
        public static Color Of(bool mine) => mine ? Cyan : Pink;

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("DoubleTime/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/DoubleTime/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }
    }

    /// <summary>Things that hang on the view: a mesh, its ink, and once more upside down in the wet road.</summary>
    public sealed class SectorThing
    {
        public readonly Transform At;
        readonly Renderer[] all;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Renderer wet;
        static readonly int floor = Shader.PropertyToID("_Floor"), tint = Shader.PropertyToID("_Tint"), flip = Shader.PropertyToID("_Flip");

        public SectorThing(Transform parent, string name, Mesh mesh, Material solid, Material ink = null, Material mirror = null)
        {
            At = new GameObject(name).transform;
            At.SetParent(parent, false);
            var some = new List<Renderer> { Part(At, name, mesh, solid) };
            if (ink != null) some.Add(Part(At, name + " ink", mesh, ink));
            if (mirror != null) some.Add(wet = Part(At, name + " wet", mesh, mirror));
            all = some.ToArray();
        }

        public static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material paint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        public bool Shown { set { if (At.gameObject.activeSelf != value) At.gameObject.SetActive(value); } }

        /// <param name="ground">How high the road is where it is. Its reflection hangs on that.</param>
        /// <param name="light">What its lights are mixed with, and how much.</param>
        public void Set(float ground, Color light)
        {
            block.SetVector(tint, light);
            block.SetFloat(floor, ground); block.SetFloat(flip, 0f);
            all[0].SetPropertyBlock(block);
            if (wet == null) return;
            block.SetFloat(flip, 1f);
            wet.SetPropertyBlock(block);
        }
    }
}
