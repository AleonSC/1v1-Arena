using Den;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>
    /// What's round the floor they fight on: the living room, a child's bedroom or the garden. Everything built in, its light, and how Mom
    /// comes into it. The last two are baked (Art/FloorWar/places.py), and Art/FloorWar/ingame.py reads their numbers out of this file.
    /// </summary>
    public sealed class ToyPlace
    {
        // What the Air pictures cover, as in places.py: from which x and z, how wide and how deep.
        static readonly Vector4 Area = new Vector4(-4.2f, -3.2f, 8.2f, 6.4f);
        static readonly Vector4[] none = new Vector4[DenLook.Balls];

        /// <summary>Where Mom waits, where she comes in, and where she stands to look. And how high the ground is there.</summary>
        public readonly Vector2 Outside, Sill, Inside;
        public readonly float Low;
        /// <summary>The small camera that shows her coming.</summary>
        public readonly Vector3 PeepAt, PeepTo;
        public readonly Color Sky = new Color(0.02f, 0.02f, 0.04f);

        readonly Map map;
        readonly Transform door;
        readonly Texture lit, air; // kept here, or Unity takes them for unused and unloads them
        readonly Vector3 hall = new Vector3(-2.3f, 1.9f, 3.3f); // the lamp behind the bedroom's door
        Vector4 way;                 // to the light that counts most, and how much of the rest comes from all round
        Color low, high;             // what smooth things show of the place
        Vector4[] bulbs, burns;      // two lights that show up in them: where, and how bright

        public ToyPlace(Map map, Transform root)
        {
            this.map = map;
            switch (map.Index)
            {
                case 1: // Bedroom
                    Outside = new Vector2(-2.3f, 3.35f); Sill = new Vector2(-2.3f, 2.35f); Inside = new Vector2(-1.42f, 1.45f);
                    PeepAt = new Vector3(-0.95f, 1.02f, -0.25f); PeepTo = new Vector3(-1.85f, 1.19f, 2.1f);
                    way = new Vector4(-0.6f, 0.85f, 0.3f, 0.5f);
                    low = new Color(0.045f, 0.032f, 0.026f); high = new Color(0.10f, 0.105f, 0.16f);
                    bulbs = new[] { new Vector4(-2.6f, 1.05f, 1.0f), new Vector4(-0.75f, 1.6f, 2.4f) };
                    burns = new[] { new Vector4(1.7f, 1.0f, 0.48f), new Vector4(0.55f, 0.7f, 1.1f) };
                    break;
                    // ----
                case 2: // Sandbox
                    Outside = new Vector2(-3.62f, 1.75f); Sill = new Vector2(-3.02f, 1.60f); Inside = new Vector2(-1.30f, 1.55f); Low = -0.035f;
                    PeepAt = new Vector3(-0.35f, 0.95f, -0.45f); PeepTo = new Vector3(-1.75f, 1.02f, 1.6f);
                    Sky = new Color(0.035f, 0.055f, 0.115f);
                    way = new Vector4(-0.25f, 0.9f, 0.4f, 0.5f);
                    low = new Color(0.055f, 0.045f, 0.035f); high = new Color(0.075f, 0.105f, 0.19f);
                    bulbs = new[] { new Vector4(-3.5f, 2.5f, 1.0f), new Vector4(5f, 8f, 4.5f) };
                    burns = new[] { new Vector4(2.0f, 1.25f, 0.62f), new Vector4(3.6f, 4.8f, 7.5f) };
                    break;
                    // ----
                default:
                    Outside = new Vector2(-2.3f, 3.35f); Sill = new Vector2(-2.3f, 2.35f); Inside = new Vector2(-1.42f, 1.45f);
                    PeepAt = new Vector3(-1.05f, 1.02f, -0.25f); PeepTo = new Vector3(-1.85f, 1.16f, 2.1f);
                    door = LivingRoom(root);
                    break;
            }
            if (map.Index == 0) return;
            string name = map.Index == 1 ? "Bedroom" : "Sandbox";
            foreach (string part in map.Index == 1 ? new[] { name, name + "Walls", name + "Loose" } : new[] { name, name + "Loose" }) ToyLook.Add(part, root).Glow("", 1f);
            if (map.Index == 1) door = ToyLook.Add("BedroomDoor", root).Root;
            if (door != null) door.localPosition = new Vector3(-2.745f, 0f, 2.49f);
            Shader.SetGlobalTexture("_ToyLit", lit = Picture(name + "Light"));
            Shader.SetGlobalTexture("_ToyAir", air = Picture(name + "Air"));
            Shader.SetGlobalVector("_ToyArea", new Vector4(Area.x, Area.y, 1f / Area.z, 1f / Area.w));
            float far = new Vector3(way.x, way.y, way.z).magnitude;
            Shader.SetGlobalVector("_ToyWay", new Vector4(way.x / far, way.y / far, way.z / far, way.w));
            Shader.SetGlobalVector("_ToyLow", low); Shader.SetGlobalVector("_ToyHigh", high); // light, not colours: they stay as they are
            Shader.SetGlobalVectorArray("_ToyBulbs", bulbs); Shader.SetGlobalVectorArray("_ToyBulbColors", burns);
        }

        static Texture Picture(string name)
        {
            var t = Resources.Load<Texture2D>("FloorWar/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/FloorWar/" + name);
            return t != null ? t : Texture2D.grayTexture;
        }

        // What had to go from the living room, for its light: where each stood, and half its size.
        readonly Vector4[] leftAt = new Vector4[DenLook.Moves], leftHalf = new Vector4[DenLook.Moves];
        static readonly Vector4[] still = new Vector4[DenLook.Moves];
        int left;

        /// <summary>The lobby gets rearranged now and then (Art/Den/room.py). Whatever stands or lies on the battlefield there, or before the camera, isn't here tonight.</summary>
        static bool InTheWay(Den.Sim.Decoration p, out Vector4 at, out Vector4 half)
        {
            new Den.Sim.Placement { Of = p, Now = p.Home }.Box(out var mid, out var size);
            float turn = p.Home.Turn * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(turn)), c = Mathf.Abs(Mathf.Cos(turn));
            at = new Vector4(mid.x, mid.y, mid.z, turn); half = size;
            return !p.Hangs && !p.Beyond && p.Name != "Rug" && mid.y - size.y < 1f
                && Mathf.Abs(mid.x - Field.Mid) - (size.x * c + size.z * s) < 1.65f && mid.z - (size.x * s + size.z * c) < 1.10f;
        }

        /// <summary>The den's own, without its near wall. It gives back the door.</summary>
        Transform LivingRoom(Transform root)
        {
            DenLook.Prepare();
            var room = DenLook.Add("Room", root, true);
            if (Den.Sim.Props.All.Count == 0) DenDecor.Load();
            var away = new System.Collections.Generic.HashSet<string>();
            foreach (var p in Den.Sim.Props.All)
            {
                if (!p.Own || !InTheWay(p, out var at, out var half)) continue;
                away.Add(p.Name);
                if (left < DenLook.Moves) { leftAt[left] = at; leftHalf[left++] = half; }
            }
            foreach (var (part, made, r) in room.All)
            {
                if (part == "Under" && away.Count > 0) { r.sharedMaterial = DenLook.Get(made, DenLook.Hidden); r.gameObject.SetActive(true); } // what they stood on
                if (away.Contains(part) || part == "Near" || part == "Nook" || part == "Hall" || part == "Bed" || Den.Sim.Props.Find(part) is { Beyond: true }) r.enabled = false; // the wall behind the camera, and what's behind that
                if (part != "Screen" && part != "Screen2") continue;
                var off = DenLook.Screen();
                off.SetFloat("_Show", 0f);
                off.SetVector("_On", Vector4.zero);
                r.sharedMaterial = off;
            }
            var door = DenLook.Add("Door", root).Root;
            door.localPosition = new Vector3(Den.Sim.Floor.Hinge.x, 0f, Den.Sim.Floor.Hinge.y);
            DenLook.Add("Stick", root).Root.localPosition = Den.Sim.Floor.StickFoot; // the arcade's
            return door;
        }

        /// <summary>One frame of its light. open: how far the door is, 0 to 1. The garden has none.</summary>
        public void Update(float open)
        {
            if (door != null) door.localRotation = Quaternion.Euler(0f, Den.Sim.Floor.DoorTurn * Mathf.SmoothStep(0f, 1f, open), 0f);
            Shader.SetGlobalFloat("_ToyPlace", map.Index == 0 ? 0f : 1f);
            if (map.Index > 0) { Shader.SetGlobalVector("_ToyDoor", new Vector4(hall.x, hall.y, hall.z, map.Index == 1 ? Mathf.Clamp01(open * 1.4f) : 0f)); return; }
            DenLook.Moved(leftAt, leftHalf, left, still, still, 0);
            // Night: the lamps are down, and the TV is off. When she opens the door, the light from outside falls in.
            DenLook.Shade(none, 0);
            DenLook.Light(0.80f, Vector3.zero, Vector3.zero, Mathf.Clamp01(open * 1.4f) * 1.2f);
        }

        /// <summary>How high the floor is under somebody as big as Mom or the dog, who also go where no soldier does.</summary>
        public float Step(Vector2 p)
        {
            if (map.Index != 2) return ToyMarks.Ground(p);
            float x = Mathf.Abs(p.x - Field.Mid);
            if (x > 2.10f || p.y > 1.14f || p.y < -2.25f) return Low;
            if (x > 1.94f || p.y > 0.99f || p.y < -2.10f) return 0.137f; // the frame
            return x > 1.86f || p.y > 0.92f ? 0.03f : ToyMarks.Ground(p);
        }

        public void Close()
        {
            Shader.SetGlobalFloat("_ToyPlace", 0f);
            if (left > 0) DenLook.Moved(still, still, 0, still, still, 0); // the lobby has everything where it was
        }
    }
}
