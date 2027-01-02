using UnityEngine;

namespace Tapes
{
    /// <summary>What the shaders in Resources/RunItBack and the view have to agree on.</summary>
    public static class TapesLook
    {
        public static readonly int Main = Shader.PropertyToID("_MainTex"), Face = Shader.PropertyToID("_Face"), Tint = Shader.PropertyToID("_Tint"), Kind = Shader.PropertyToID("_Kind"), Test = Shader.PropertyToID("_Test"), Now = Shader.PropertyToID("_TapeNow");
        /// <summary>Where the sun is: as TapeSun in Tapes.cginc.</summary>
        public static readonly Vector3 Sun = new Vector3(-0.620f, 0.620f, -0.480f);
        /// <summary>What belongs to whom.</summary>
        public static readonly Color[] Team = { new Color(1.00f, 0.38f, 0.26f), new Color(0.16f, 0.90f, 0.82f) };
        public static readonly Color32[] Ink = { Pix.C(0xFF6A4A), Pix.C(0x35E6D2) };

        public static Material Paint(string name)
        {
            var shader = Resources.Load<Shader>("RunItBack/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/RunItBack/" + name);
            return new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        static Texture2D plain;
        /// <summary>For what is painted by its corners alone.</summary>
        public static Texture2D Plain => plain != null ? plain : plain = new Pix(4, 4, new Color32(255, 255, 255, 255)).Done("Plain");
    }
}
