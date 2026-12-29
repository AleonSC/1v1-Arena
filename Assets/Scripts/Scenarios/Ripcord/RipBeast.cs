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

        /// <summary>The middle of it, for its light, and for what burns round it.</summary>
        public Vector3 Heart { get; private set; }
        /// <summary>How high its head is above its feet, as large as it is now.</summary>
        public float High { get; private set; }
        public bool Shown => body != null && body.gameObject.activeSelf;

        readonly int whose;

        public RipBeast(Transform parent, int whose)
        {
            this.whose = whose;
            root = new GameObject("Beast").transform;
            root.SetParent(parent, false);
        }

        /// <summary>How tall each stands, as Art/Ripcord/beasts.py makes them.</summary>
        static float Tall(Beast b) => b switch { Beast.Phoenix => 1.55f, Beast.Wyvern => 1.55f, Beast.Tortoise => 1.65f, Beast.Stag => 2.65f, Beast.Mammoth => 1.85f, _ => 2.2f };
        /// <summary>How fast each moves, in radians a second.</summary>
        static float Pace(Beast b) => b switch { Beast.Phoenix => 5f, Beast.Wyvern => 5.6f, Beast.Tortoise => 2.2f, Beast.Stag => 4.4f, Beast.Mammoth => 2.6f, _ => 2.8f };

        /// <summary>How wildly each burns.</summary>
        static float Wild(Beast b) => b switch { Beast.Phoenix => 2.4f, Beast.Wyvern => 1.7f, Beast.Tortoise => 0.6f, Beast.Stag => 1.2f, Beast.Mammoth => 0.7f, _ => 1.0f };

        public void Hide() { if (body != null && body.gameObject.activeSelf) body.gameObject.SetActive(false); }

        /// <summary>
        /// there: how much of it has come, 0..1. bright: more than 1 while it uses its power. pace and reach: how fast and how far it
        /// moves, 1 as ever.
        /// </summary>
        public void Pose(Beast which, Vector3 at, Quaternion facing, float size, float there, float bright, float pace, float reach, float dt)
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
            High = Tall(which) * size;
            var c = RipLook.Of(which);
            block.SetColor(RipLook.Shine, c);
            block.SetVector(RipLook.Move, new Vector4(phase, reach, size, 0f));
            block.SetVector(RipLook.Show, new Vector4(there, 1f, bright, 0f));
            block.SetVector(RipLook.Aura, new Vector4(0f, 0f, Wild(which), 0f));
            block.SetFloat(RipLook.Whose, whose);
            body.SetPropertyBlock(block);
        }
    }
}
