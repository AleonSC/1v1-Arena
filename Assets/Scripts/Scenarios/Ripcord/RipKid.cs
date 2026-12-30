using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rip
{
    /// <summary>A player as they are in the living room, clothes and all, but drawn like everything else here.</summary>
    public sealed class RipKid
    {
        static readonly Dictionary<(Material of, int sort), Material> drawn = new Dictionary<(Material, int), Material>();
        static readonly int partId = Shader.PropertyToID("_Part");
        readonly DenKid kid;
        int layer;

        /// <summary>Where a shout comes out.</summary>
        public Vector3 Mouth { get; private set; }

        public RipKid(Transform parent, string name)
        {
            DenLook.Prepare();
            kid = new DenKid(parent, name);
        }

        /// <summary>What sort of thing it is: where two of them meet there's a line, see Rip.cginc.</summary>
        static int Sort(string part, string made)
        {
            if (made == "Skin" || part == "Head" || part == "Eyes" || part == "Smile" || part == "Grin" || part == "Oh" || part == "Grit" || part.StartsWith("Hand") || part.StartsWith("ArmSkin") || part.StartsWith("LegSkin")) return 0;
            if (part.StartsWith("Hair") || part == "Brows" || part == "Scowl" || part == "Mustache") return 1;
            if (part.StartsWith("Chest") || part.StartsWith("Arm") || part.StartsWith("Print")) return 2;
            return part.StartsWith("Legs") ? 3 : 4;
        }

        public void Dress(in Outfit o)
        {
            kid.Dress(o);
            var shader = RipLook.Load("RipKid");
            foreach (var (part, made, r) in kid.Worn())
            {
                var of = r.sharedMaterial;
                if (of == null || of.shader == shader) continue; // from the last time
                int sort = Sort(part, made);
                if (!drawn.TryGetValue((of, sort), out var m) || m == null)
                {
                    m = new Material(shader) { name = "Ripcord " + of.name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                    m.CopyPropertiesFromMaterial(of);
                    m.renderQueue = -1;
                    m.SetFloat(partId, 0.20f + 0.06f * sort);
                    drawn[(of, sort)] = m;
                }
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            if (layer != 0) kid.Put(layer);
        }

        /// <summary>t: any clock. on: which layer they are on, so that only one of the cameras sees them.</summary>
        public void Show(Vector3 at, Quaternion turn, float size, float t, in Blader b, int on = 0)
        {
            if (on != layer) kid.Put(layer = on);
            kid.Show(at, turn, size, t, 0.6f, b);
            Mouth = at + turn * new Vector3(0f, 1.0f, 0.16f) * size;
        }
    }
}
