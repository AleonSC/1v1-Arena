using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The backyard behind the sliding door (Art/Den/yard.py). Only one of the two is ever loaded with all that belongs to it: out here the living room is switched off, and the pictures that its
    /// light and its view are in are let go of, and inside there's nothing of the yard but a picture behind the glass. The screen is black for as long as the change takes.
    /// </summary>
    public sealed class DenYard
    {
        static readonly string[] files = { "Yard", "YardPlants", "YardLight" };

        readonly Transform root;
        readonly GameObject house;
        readonly List<Renderer> fence = new List<Renderer>(); // the near one, which the camera looks over
        readonly List<ResourceRequest> asked = new List<ResourceRequest>();
        DenModel yard, plants;
        Texture2D light;
        bool changing;

        /// <summary>The yard itself, while it's loaded, or null.</summary>
        public DenModel Model => yard;
        /// <summary>The yard is what there is to see, not the house.</summary>
        public bool Shown { get; private set; }
        /// <summary>How dark the screen has to be, 0 to 1.</summary>
        public float Dark { get; private set; }
        /// <summary>It's still being loaded: nobody can see where they're going.</summary>
        public bool Busy => changing;

        public DenYard(Transform root, GameObject house) { this.root = root; this.house = house; }

        /// <summary>One frame. outside: whoever plays here is out there. leaving: they're about to go through the door.</summary>
        public void Step(bool outside, bool leaving, float dt)
        {
            if (outside != Shown && !changing)
            {
                changing = true;
                Dark = 1f;
                asked.Clear();
                foreach (string file in outside ? files : DenLook.Baked) asked.Add(Resources.LoadAsync("Den/" + file));
            }
            if (changing)
            {
                foreach (var a in asked) if (!a.isDone) return;
                changing = false;
                if (outside != Shown) { if (outside) Open(); else Close(); }
                asked.Clear();
                return; // the first picture is always a long one
            }
            Dark = Mathf.MoveTowards(Dark, leaving ? 1f : 0f, Mathf.Min(dt, 0.05f) / (leaving ? 0.22f : 0.45f));
        }

        void Open()
        {
            Shown = true;
            house.SetActive(false);
            DenLook.Rest();
            yard = DenLook.Add("Yard", root, true);
            plants = DenLook.Add("YardPlants", root, false, DenLook.Standing);
            foreach (var (part, _, r) in yard.All) if (part == "YardNear") fence.Add(r);
            light = Resources.Load<Texture2D>("Den/YardLight");
            DenLook.Outdoors(light);
        }

        void Close()
        {
            Shown = false;
            DenLook.Outdoors(null);
            foreach (var model in new[] { yard, plants })
            {
                foreach (var (_, _, r) in model.All) if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null) Resources.UnloadAsset(filter.sharedMesh);
                Object.Destroy(model.Root.gameObject);
            }
            yard = plants = null;
            fence.Clear();
            if (light != null) Resources.UnloadAsset(light);
            light = null;
            DenLook.Wake();
            house.SetActive(true);
        }

        /// <summary>The near fence is only there for whoever is on this side of it.</summary>
        public void Fence(Vector3 eye) { bool within = eye.z > Floor.YardNear; foreach (var r in fence) if (r.enabled != within) r.enabled = within; }
    }
}
