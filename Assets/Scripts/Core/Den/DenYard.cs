using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The backyard behind the sliding door (Art/Den/yard.py), and that door. It's always there, right next to the living room: you walk out into it, and see it through the glass.
    /// Den.cginc sees to it that from either side nothing of the other shows but through the door (DenDoor.cginc).
    /// </summary>
    public sealed class DenYard
    {
        const float Near = 1.10f, Far = 1.30f; // how close to the door somebody has to be for it to open, and to stay open
        const float Slides = Floor.YardWide / 2f - 0.03f; // how far: until it's right over the other leaf

        readonly List<Renderer> all = new List<Renderer>(), fence = new List<Renderer>(); // fence: the near one, which the camera looks over
        readonly Transform leaf;
        readonly Plane[] sides = new Plane[6];
        float open;

        /// <summary>The door is open, or on its way.</summary>
        public bool Opens { get; private set; }

        public DenYard(Transform root)
        {
            foreach (var (part, _, r) in DenLook.Add("Yard", root, false, DenLook.Outdoors).All) (part == "YardNear" ? fence : all).Add(r);
            foreach (var (_, _, r) in DenLook.Add("YardPlants", root, false, DenLook.Standing).All) all.Add(r);
            leaf = DenLook.Add("Slider", root, false, DenLook.Standing).Joint("Slide", Vector3.zero);
        }

        /// <summary>One frame: the door opens for whoever comes close.</summary>
        public void Step(Party party, float dt)
        {
            bool any = false;
            foreach (var g in party.Guests) any |= g.Here && Floor.FromYardDoor(g.At) < (Opens ? Far : Near);
            Opens = any;
            open = Mathf.MoveTowards(open, any ? 1f : 0f, dt / (any ? 0.32f : 0.60f));
            leaf.localPosition = new Vector3(0f, 0f, Slides * Q.Ease(open));
        }

        /// <summary>Before this camera looks: none of the yard has to be drawn if it can't even see the door from inside. And the near fence is only there for whoever is on this side of it.</summary>
        public void For(Camera c)
        {
            Vector3 eye = c.transform.position;
            bool outside = Floor.InYard(new Vector2(eye.x, eye.z)), seen = outside;
            if (!outside)
            {
                GeometryUtility.CalculateFrustumPlanes(c, sides);
                seen = GeometryUtility.TestPlanesAABB(sides, new Bounds(new Vector3(Floor.YardWall, Floor.YardTall / 2f, Floor.YardZ), new Vector3(0.2f, Floor.YardTall, Floor.YardWide)));
            }
            Show(all, seen);
            Show(fence, seen && (!outside || eye.z > Floor.YardNear));
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }
    }
}
