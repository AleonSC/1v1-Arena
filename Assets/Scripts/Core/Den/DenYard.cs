using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The backyard behind the sliding door (Art/Den/yard.py), and that door. It's always there, right next to the living room: you walk out into it, and see it through the glass.
    /// Den.cginc sees to it that from either side nothing of the other shows but through the door (DenDoor.cginc). The treehouse (Art/Den/treehouse.py) is part of it: its roof and its walls come off for
    /// whoever looks into it from outside.
    /// </summary>
    public sealed class DenYard
    {
        readonly List<Renderer> all = new List<Renderer>(), fence = new List<Renderer>(), roof = new List<Renderer>(); // fence: the near one, which the camera looks over
        /// <summary>The half of the door that slides.</summary>
        public readonly Transform Leaf;
        readonly List<Renderer>[] walls = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() }; // the treehouse's: see Treehouse.Open
        static readonly string[] sidesOf = { "TreeNear", "TreeFar", "TreeLeft", "TreeRight" };
        readonly Plane[] sides = new Plane[6];

        public DenYard(Transform root)
        {
            foreach (var (part, _, r) in DenLook.Add("Yard", root, false, DenLook.Outdoors).All) (part == "YardNear" ? fence : part == "TreeRoof" ? roof : System.Array.IndexOf(sidesOf, part) is var wall && wall >= 0 ? walls[wall] : all).Add(r);
            foreach (var (_, _, r) in DenLook.Add("YardPlants", root, false, DenLook.Standing).All) all.Add(r);
            Leaf = DenLook.Add("Slider", root, false, DenLook.Standing).Joint("Slide", Vector3.zero);
        }

        /// <summary>One frame: the door is where the party has it.</summary>
        public void Step(Party party) => Leaf.localPosition = new Vector3(0f, 0f, party.Yard.Off);

        /// <summary>The half that slides is what's under this ray, wherever it is by now.</summary>
        public static bool Under(Ray ray, Party party, out Vector3 at)
        {
            at = default;
            if (Mathf.Abs(ray.direction.x) < 1e-3f) return false;
            float far = (Floor.YardWall - ray.origin.x) / ray.direction.x;
            if (far <= 0f) return false;
            at = ray.GetPoint(far);
            float along = at.z - party.Yard.Off - (Floor.YardZ - Floor.YardWide / 2f);
            return at.y > 0f && at.y < Floor.YardTall && along > 0f && along < Floor.YardWide / 2f;
        }

        /// <summary>Before this camera looks: none of the yard has to be drawn if it can't even see the door from inside. And the near fence is only there for whoever is on this side of it.
        /// never: none of the house is in the picture, so neither is its sliding door. open: it looks into the treehouse from outside. stairs: that's about whoever is on its stairs.</summary>
        public void For(Camera c, bool never = false, bool open = false, bool stairs = false)
        {
            Vector3 eye = c.transform.position;
            bool outside = Floor.InYard(new Vector2(eye.x, eye.z)), seen = outside;
            if (!outside && !never)
            {
                GeometryUtility.CalculateFrustumPlanes(c, sides);
                seen = GeometryUtility.TestPlanesAABB(sides, new Bounds(new Vector3(Floor.YardWall, Floor.YardTall / 2f, Floor.YardZ), new Vector3(0.2f, Floor.YardTall, Floor.YardWide)));
            }
            Show(all, seen);
            Show(roof, seen && !open);
            for (int i = 0; i < walls.Length; i++) Show(walls[i], seen && !(open && Treehouse.Open(i, eye, stairs)));
            Show(fence, seen && (!outside || eye.z > Floor.YardNear));
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }
    }
}
