using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The basement under the garage (Art/Den/basement.py), the stairs down to it and the door to those, and whatever they've bought and don't use, in boxes (Storeroom.cs).
    /// It's always there, but its ceiling and its walls are only as thick as paper: the house is left out of a picture from down there, and the other way round.
    /// </summary>
    public sealed class DenBasement
    {
        /// <summary>What the picture is of: something else, or one of these from outside, where a wall is missing.</summary>
        public enum Of { House, Cellar, Stairs }

        /// <summary>The room, for the outlines.</summary>
        public readonly DenModel Room;
        /// <summary>The door, on its hinge.</summary>
        public readonly Transform Leaf;
        // What's seen in every picture of it, its near wall, the stairs, the wall between those and the bedroom, and the black all round them, for the picture without that wall.
        readonly List<Renderer> body = new List<Renderer>(), close = new List<Renderer>(), stairs = new List<Renderer>(), wall = new List<Renderer>(), cut = new List<Renderer>(), door = new List<Renderer>();
        readonly (Transform at, List<Renderer> all)[] boxes = new (Transform, List<Renderer>)[Furniture.All.Length];
        readonly bool[] kept = new bool[Furniture.All.Length];
        readonly Vector4[] piles = new Vector4[DenLook.Piles], sizes = new Vector4[DenLook.Piles];
        readonly Plane[] sides = new Plane[6];
        ulong? had;

        public DenBasement(Transform root)
        {
            Room = DenLook.Add("Basement", root, false, DenLook.Buried);
            foreach (var (part, _, r) in Room.All) (part == "Close" ? close : part == "Stairs" ? stairs : part == "Wall" ? wall : part == "Cut" ? cut : body).Add(r);
            var leaf = DenLook.Add("CellarDoor", root, false, DenLook.Standing);
            Leaf = leaf.Root;
            Leaf.localPosition = new Vector3(CellarDoor.Hinge.x, 0f, CellarDoor.Hinge.y);
            foreach (var (_, _, r) in leaf.All) door.Add(r);
            var stock = DenLook.Add("Storage", root, false, DenLook.Standing);
            foreach (var k in Storeroom.Lay(~0ul))
            {
                string name = k.Name.Replace(" ", "");
                var all = new List<Renderer>();
                foreach (var (part, _, r) in stock.All) if (part == name) { r.enabled = false; all.Add(r); }
                boxes[k.Piece] = (stock.Joint(name, Vector3.zero), all);
            }
        }

        /// <summary>One frame: the door is where the party has it, and the boxes are those of what's kept, a bit for each (see Storeroom.Of).</summary>
        public void Step(Party party, ulong now)
        {
            Leaf.localRotation = Quaternion.Euler(0f, -party.Cellar.Turned, 0f);
            if (had == now) return;
            had = now;
            System.Array.Clear(kept, 0, kept.Length);
            int n = 0;
            foreach (var k in Storeroom.Lay(now))
            {
                kept[k.Piece] = true;
                boxes[k.Piece].at.localPosition = Floor.World(k.At, Floor.CellarFloor + k.Up);
                boxes[k.Piece].at.localRotation = Quaternion.Euler(0f, k.Turn, 0f) * Quaternion.Euler(-k.Lean, 0f, 0f);
                if (!k.Low || k.Up > 0.9f || n == piles.Length) continue;
                Vector3 mid = Floor.World(k.At, Floor.CellarFloor + k.Up + k.High / 2f);
                piles[n] = new Vector4(mid.x, mid.y, mid.z, k.Turn * Mathf.Deg2Rad);
                sizes[n++] = new Vector4(k.Half.x, k.High / 2f, k.Half.y);
            }
            DenLook.Stow(piles, sizes, n);
        }

        // ------------------------------------------------------------------ who sees it

        /// <summary>This camera is down there, or on the stairs.</summary>
        public static bool Holds(Vector3 eye) => Floor.Below(Floor.OnPlan(eye));

        /// <summary>None of the house is in the picture.</summary>
        public bool Alone { get; private set; }
        /// <summary>Some of what's down there is.</summary>
        public bool Seen { get; private set; }
        Of of;
        bool low, ajar;

        /// <summary>Before this camera looks. what: the picture is of that, from outside if that's where the camera is. walled: the kitchen's near wall is there.</summary>
        public void For(Camera c, Of what, Party party, bool walled)
        {
            Vector3 eye = c.transform.position;
            low = Holds(eye);
            ajar = party.Cellar.Slid > 0f;
            of = low ? Of.House : what;
            Seen = low || of != Of.House;
            if (!Seen && walled && ajar && eye.z > Floor.CellarLine)
            {
                GeometryUtility.CalculateFrustumPlanes(c, sides);
                Seen = GeometryUtility.TestPlanesAABB(sides, new Bounds(new Vector3(Floor.CellarDoor, Floor.CellarDoorTall / 2f, Floor.CellarLine), new Vector3(Floor.CellarDoorRight - Floor.CellarDoorLeft + 0.1f, Floor.CellarDoorTall, 0.3f)));
            }
            Alone = of == Of.Cellar || (low || of == Of.Stairs) && !ajar || low && Floor.InCellar(Floor.OnPlan(eye));
            bool front = of == Of.Cellar, side = of == Of.Stairs;
            Show(body, Seen); Show(close, Seen && !front); Show(stairs, Seen && !front); Show(wall, Seen && !front && !side); Show(cut, side);
            Show(door, low || side || of == Of.House && walled);
            for (int i = 0; i < boxes.Length; i++) if (boxes[i].all != null) Show(boxes[i].all, Seen && kept[i]);
        }

        /// <summary>Whoever stands there isn't in that picture: there's a wall, a floor or a missing wall in between.</summary>
        public bool Hides(Vector2 at)
        {
            bool under = Floor.InCellar(at), well = Floor.OnStairs(at);
            if (of == Of.Cellar) return !under;
            if (!low && of == Of.House) return (under || well) && !Seen;
            return !under && !well && (Alone || at.y < -Floor.Deep);
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }

        // ------------------------------------------------------------------ the mouse

        /// <summary>Where this ray first comes down on the stairs or on the basement's floor, on the plan.</summary>
        public bool Under(Ray ray, out Vector2 floor)
        {
            floor = Vector2.zero;
            for (float far = 0f; far < 14f; far += 0.04f)
            {
                Vector3 p = ray.GetPoint(far);
                if (p.z < Floor.StairsNear || p.x < Floor.GarageLeft || p.x > Floor.StairsRight) continue;
                bool well = p.z < Floor.CellarLine;
                if (well ? of == Of.Cellar || p.x < Floor.StairsLeft : p.x > Floor.GarageRight) continue;
                floor = new Vector2(p.x, well ? p.z : p.z - Floor.Under);
                if (p.y <= Floor.Step(floor.x, floor.y)) return true;
            }
            return false;
        }
    }
}
