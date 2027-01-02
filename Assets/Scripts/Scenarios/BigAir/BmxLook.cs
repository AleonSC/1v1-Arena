using UnityEngine;

namespace Bmx
{
    /// <summary>What it's all drawn with. The shaders are in Resources/BigAir.</summary>
    public static class BmxLook
    {
        /// <summary>Alpha says what it's made of: see BmxInk.shader. The page only cares about what is painted.</summary>
        public static Color Ply(Color c) => UI.Alpha(c, 0.8f);
        public static Color Concrete(Color c) => UI.Alpha(c, 0.6f);
        public static Color Steel(Color c) => UI.Alpha(c, 0.4f);
        public static Color Lit(Color c) => UI.Alpha(c, 0.2f);

        public static readonly Color Gold = new Color(1f, 0.80f, 0.06f);
        /// <summary>The four walls, in the order of Spot.</summary>
        public static readonly Color[] Walls = { new Color(0.98f, 0.55f, 0.16f), new Color(0.95f, 0.38f, 0.62f), new Color(0.30f, 0.74f, 0.42f), new Color(0.56f, 0.40f, 0.86f) };

        /// <summary>The page, and the pens: as in BmxPage.shader.</summary>
        public static readonly Color Paper = new Color(0.985f, 0.978f, 0.945f), Pen = new Color(0.10f, 0.20f, 0.62f), RedPen = new Color(0.80f, 0.09f, 0.13f), BluePen = new Color(0.05f, 0.22f, 0.85f);

        public static readonly Vector3 Sun = new Vector3(-0.62f, 0.42f, 0.66f).normalized;

        static Material ink, page;
        static Material From(string shader)
        {
            var s = Resources.Load<Shader>("BigAir/" + shader);
            if (s == null || !s.isSupported) return null;
            return new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        }

        /// <summary>What is where, and the sun's maps. Null: this machine can't.</summary>
        public static Material Ink => ink != null ? ink : ink = From("BmxInk");
        /// <summary>The drawing made from that.</summary>
        public static Material Page => page != null ? page : page = From("BmxPage");
    }
}
