using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showroom
{
    /// <summary>The models, in the order of Art/FloorModel/pack.py. The first ten are what a player can be, and the legs it stands on.</summary>
    public enum Model
    {
        Armchair, ArmchairFeet, Diner, DinerFeet, Lamp, LampFeet, Plant, PlantFeet, Clock, ClockFeet, Sofa, Bed, Wardrobe, Bookcase, Coffee, Dining, Nightstand, Charger, Pillow, Tag, Frame, DoorA, DoorB, Sign, Arrow, PendantA, PendantB, PictureA, PictureB,
        GuardTorso, GuardHead, GuardArm, GuardForearm, GuardThigh, GuardShin, GuardBoot, GuardTorch, LegThigh, LegShin, LegShoe, LegFingers, Count
    }

    /// <summary>Corners that are put together, for ShowInlay.shader.</summary>
    public sealed class ShowForm
    {
        readonly List<Vector3> at = new List<Vector3>(), ways = new List<Vector3>();
        readonly List<Vector4> own = new List<Vector4>(), side = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        /// <param name="thing">Which one it is: all of its wood is its own.</param>
        /// <param name="other">What it is made of in place of what it is made of.</param>
        public ShowForm Add(Model model, Vector3 to, float yaw, int thing, float size = 1f, Func<byte, byte> other = null)
        {
            var m = ShowLook.Of(model);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            int first = at.Count;
            for (int i = 0; i < m.At.Length; i++)
            {
                at.Add(to + turn * m.At[i] * size); ways.Add(turn * m.Ways[i]);
                own.Add(new Vector4(m.At[i].x, m.At[i].y, m.At[i].z, to.x)); side.Add(new Vector4(m.Ways[i].x, m.Ways[i].y, m.Ways[i].z, to.z)); // and where it stands
                colors.Add(new Color32(other != null ? other(m.Role[i]) : m.Role[i], m.Part[i], (byte)thing, 255));
            }
            foreach (int t in m.Triangles) triangles.Add(first + t);
            return this;
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 color, Vector3 middle)
        {
            int first = at.Count;
            foreach (var p in new[] { a, b, c, d }) { at.Add(p); ways.Add(n); own.Add(p - middle); side.Add(n); colors.Add(color); }
            foreach (int t in new[] { 0, 1, 2, 0, 2, 3 }) triangles.Add(first + t);
        }

        /// <summary>A box, from its middle to its sides. inside: seen from within.</summary>
        public ShowForm Box(Vector3 middle, Vector3 half, byte role, int part, int thing, bool inside = false)
        {
            var c = new Color32(role, (byte)part, (byte)thing, 255);
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s < 2; s += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = s; u[(axis + 1) % 3] = half[(axis + 1) % 3]; v[(axis + 2) % 3] = half[(axis + 2) % 3];
                    var p = middle + n * half[axis];
                    if (s > 0 == inside) { var w = u; u = v; v = w; }
                    Quad(p - u - v, p + u - v, p + u + v, p - u + v, inside ? -n : n, c, middle);
                }
            return this;
        }

        /// <summary>A flat ring on the floor, or a disc.</summary>
        public ShowForm Ring(Vector3 middle, float from, float to, byte role, int part, int thing, int sides = 72)
        {
            var c = new Color32(role, (byte)part, (byte)thing, 255);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides, b = (i + 1) * 2f * Mathf.PI / sides;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), q = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                Quad(middle + p * from, middle + p * to, middle + q * to, middle + q * from, Vector3.up, c, middle);
            }
            return this;
        }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (at.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(at); m.SetNormals(ways); m.SetColors(colors); m.SetUVs(0, own); m.SetUVs(1, side); m.SetTriangles(triangles, 0);
            if (at.Count > 0) m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>The models from Resources/FloorModel/Showroom.bytes, and what they are drawn with. Art/FloorModel/pack.py builds that and says what is in it.</summary>
    public static class ShowLook
    {
        public sealed class Shape { public Vector3[] At, Ways; public byte[] Role, Part; public int[] Triangles; }

        static Shape[] all;

        public static Shape Of(Model m) { if (all == null) Load(); return all[(int)m]; }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("FloorModel/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/FloorModel/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        static void Load()
        {
            var b = Resources.Load<TextAsset>("FloorModel/Showroom").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            var list = new Shape[Int()];
            for (int k = 0; k < list.Length; k++)
            {
                int n = Int(), corners = Int();
                var s = list[k] = new Shape { At = new Vector3[n], Ways = new Vector3[n], Role = new byte[n], Part = new byte[n], Triangles = new int[corners] };
                for (int i = 0; i < n; i++, at += 6) s.At[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * 1e-4f;
                for (int i = 0; i < n; i++, at += 3) s.Ways[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f;
                for (int i = 0; i < n; i++) s.Role[i] = b[at++];
                for (int i = 0; i < n; i++) s.Part[i] = b[at++];
                for (int i = 0; i < corners; i++, at += 2) s.Triangles[i] = BitConverter.ToUInt16(b, at);
            }
            all = list;
        }
    }
}
