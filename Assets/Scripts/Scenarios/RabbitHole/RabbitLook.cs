using UnityEngine;

namespace Rabbit
{
    /// <summary>What the shaders and the view have to agree on: see Resources/RabbitHole/Rabbit.cginc.</summary>
    public static class RabbitLook
    {
        /// <summary>What the shaders of Rabbit.cginc want to know: see there.</summary>
        public static readonly int Now = Shader.PropertyToID("_RabbitNow"), Walls = Shader.PropertyToID("_RabbitWalls"), Fallers = Shader.PropertyToID("_RabbitFallers");

        public static Material Paint(string name)
        {
            var shader = Resources.Load<Shader>("RabbitHole/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/RabbitHole/" + name);
            return new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        /// <summary>The colour of the mist at the bottom, on the screen: as Film in Rabbit.cginc.</summary>
        public static Color Mist => Film(0.018f, 0.030f, 0.036f);
        static Color Film(float r, float g, float b)
        {
            float F(float c) { c *= 0.98f; c = Mathf.Clamp01(c * (2.51f * c + 0.03f) / (c * (2.43f * c + 0.59f) + 0.14f)); return Mathf.Pow(c, 1f / 2.2f); }
            return new Color(F(r * 1.15f), F(g * 0.98f), F(b * 0.80f));
        }

        // ---- The way down winds: the same as in Rabbit.cginc
        static Vector2 Way(float d) => new Vector2(Mathf.Sin(d / 71f) * 13f + Mathf.Sin(d / 173f) * 16f, Mathf.Cos(d / 93f) * 11f + Mathf.Sin(d / 211f) * 14f);
        static Vector2 Bend(float d) => new Vector2(Mathf.Cos(d / 71f) * 13f / 71f + Mathf.Cos(d / 173f) * 16f / 173f, -Mathf.Sin(d / 93f) * 11f / 93f + Mathf.Cos(d / 211f) * 14f / 211f);
        /// <summary>Where the middle of the hole is at this depth, for somebody who is this deep.</summary>
        public static Vector2 Middle(float d, float now) => Way(d) - Way(now) - Bend(now) * (d - now);
    }
}
