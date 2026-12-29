// The two colours Unity has that Tools/Tests/Unity.cs does without.
namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
        public static Color black => new Color(0, 0, 0);
        public static Color operator *(Color c, float by) => new Color(c.r * by, c.g * by, c.b * by, c.a * by);
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static Color Lerp(Color a, Color b, float t) => a + (b + a * -1f) * Mathf.Clamp01(t);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }
}
