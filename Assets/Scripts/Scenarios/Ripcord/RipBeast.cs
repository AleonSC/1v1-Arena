using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>The beast of one blade: a spirit sculpted by Art/Ripcord/beasts.py, moved by its shader.</summary>
    public sealed class RipBeast
    {
        readonly Transform root;
        readonly Dictionary<Beast, Renderer> bodies = new Dictionary<Beast, Renderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Renderer body;
        float phase;

        /// <summary>The middle of it, for its light.</summary>
        public Vector3 Heart { get; private set; }

        public RipBeast(Transform parent)
        {
            root = new GameObject("Beast").transform;
            root.SetParent(parent, false);
        }

        /// <summary>How tall each stands, as Art/Ripcord/beasts.py makes them.</summary>
        static float Tall(Beast b) => b switch { Beast.Phoenix => 1.55f, Beast.Wyvern => 1.55f, Beast.Tortoise => 1.65f, Beast.Stag => 2.65f, Beast.Mammoth => 1.85f, _ => 2.2f };
        /// <summary>How fast each moves, in radians a second.</summary>
        static float Pace(Beast b) => b switch { Beast.Phoenix => 5f, Beast.Wyvern => 5.6f, Beast.Tortoise => 2.2f, Beast.Stag => 4.4f, Beast.Mammoth => 2.6f, _ => 2.8f };

        /// <summary>What burns round each: how wide, how high it licks (both in metres), how fast, how strong.</summary>
        static Vector4 Aura(Beast b) => b switch
        {
            Beast.Phoenix => new Vector4(0.055f, 0.20f, 2.4f, 1.15f), Beast.Wyvern => new Vector4(0.045f, 0.09f, 1.7f, 0.9f), Beast.Tortoise => new Vector4(0.050f, 0.07f, 0.6f, 0.8f),
            Beast.Stag => new Vector4(0.045f, 0.10f, 1.2f, 1f), Beast.Mammoth => new Vector4(0.055f, 0.10f, 0.7f, 0.9f), _ => new Vector4(0.050f, 0.10f, 1.0f, 1f),
        };

        public void Hide() { if (body != null && body.gameObject.activeSelf) body.gameObject.SetActive(false); }

        /// <summary>
        /// there: how much of it has come, 0..1. solid: against looking through it. pace and reach: how fast and how far it moves,
        /// 1 as ever.
        /// </summary>
        public void Pose(Beast which, Vector3 at, Quaternion facing, float size, float there, float solid, float bright, float pace, float reach, float dt)
        {
            if (there <= 0f) { Hide(); return; }
            if (!bodies.TryGetValue(which, out var next))
            {
                RipLook.Put(which + "Spirit", root, (r, part, surface) => next = r);
                if (next == null) return;
                bodies[which] = next;
            }
            if (body != next) { Hide(); body = next; }
            if (!body.gameObject.activeSelf) body.gameObject.SetActive(true);
            phase = Mathf.Repeat(phase + dt * Pace(which) * pace, 200f * Mathf.PI);
            root.localPosition = at; root.localRotation = facing; root.localScale = Vector3.one * size;
            Heart = at + facing * Vector3.up * (Tall(which) * 0.5f * size);
            var c = RipLook.Of(which);
            block.SetColor(RipLook.Shine, c);
            block.SetVector(RipLook.Move, new Vector4(phase, reach, size, 0f));
            block.SetVector(RipLook.Show, new Vector4(there, solid, bright, 0f));
            block.SetVector(RipLook.Aura, Aura(which));
            body.SetPropertyBlock(block);
        }
    }
}
