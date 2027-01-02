using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wheels
{
    /// <summary>A sheet over the whole room that everything sprayed during a race goes on: splashes, falls, and what the wheels leave behind.</summary>
    public sealed class WheelsPaint
    {
        /// <summary>Half of how wide and how deep it is, in metres.</summary>
        public const float X = 61f, Z = 45f;
        const int Wide = 4096, High = 3022;
        /// <summary>The dab, after both splashes.</summary>
        public const int Dab = 2;

        readonly RenderTexture sheet;
        readonly Material brush = WheelsLook.Paint("WheelsSpray", "Stamps");
        readonly Mesh quads = new Mesh { name = "Spray", hideFlags = HideFlags.DontSave };
        readonly CommandBuffer orders = new CommandBuffer { name = "Small Wheels: spray" };
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color> color = new List<Color>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<int> turns = new List<int>();
        bool wipe = true;

        public Texture Sheet => sheet;

        public WheelsPaint()
        {
            sheet = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Small Wheels: paint", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave };
            quads.MarkDynamic();
        }

        public void Destroy() { sheet.Release(); Object.Destroy(sheet); Object.Destroy(brush); Object.Destroy(quads); orders.Release(); }

        public void Clear() { wipe = true; at.Clear(); color.Clear(); uv.Clear(); turns.Clear(); }

        /// <param name="kind">0 or 1: that player's splash, or Dab.</param>
        /// <param name="turn">Radians.</param>
        public void Stamp(int kind, Color c, Vector3 where, float wide, float high, float turn, float thick = 1f)
        {
            float cos = Mathf.Cos(turn) * 0.5f, sin = Mathf.Sin(turn) * 0.5f;
            int n = at.Count;
            c.a = thick;
            for (int i = 0; i < 4; i++)
            {
                float a = (i & 1) * 2 - 1, b = (i >> 1) * 2 - 1, x = a * wide, z = b * high;
                at.Add(new Vector3((where.x + x * cos - z * sin) / X, (where.z + x * sin + z * cos) / Z, 0f));
                color.Add(c); uv.Add(new Vector4((kind + 0.5f + a * 0.499f) / 3f, 0.5f + b * 0.5f, 0f, 0f));
            }
            turns.Add(n); turns.Add(n + 2); turns.Add(n + 3); turns.Add(n); turns.Add(n + 3); turns.Add(n + 1);
        }

        /// <summary>Puts on it what has come together since the last time.</summary>
        public void Spray()
        {
            if (!sheet.IsCreated()) { sheet.Create(); wipe = true; } // new, or the graphics card has lost it
            if (!wipe && at.Count == 0) return;
            orders.Clear();
            orders.SetRenderTarget(sheet);
            if (wipe) orders.ClearRenderTarget(false, true, Color.clear);
            wipe = false;
            if (at.Count > 0)
            {
                quads.Clear();
                quads.SetVertices(at); quads.SetColors(color); quads.SetUVs(0, uv); quads.SetTriangles(turns, 0);
                orders.DrawMesh(quads, Matrix4x4.identity, brush, 0, 0);
                at.Clear(); color.Clear(); uv.Clear(); turns.Clear();
            }
            var was = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(orders);
            RenderTexture.active = was;
        }
    }
}
