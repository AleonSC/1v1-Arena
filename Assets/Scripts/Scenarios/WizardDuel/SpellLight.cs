using System.Collections.Generic;
using Saber;
using UnityEngine;

namespace Wizardry
{
    /// <summary>
    /// The dim hall, and the light of spells in it: hands WizardLit.shader up to eight lamps for every picture, the
    /// brightest there are, and what the two wizards keep them from.
    /// </summary>
    public static class SpellLight
    {
        const int Lamps = 8, Limbs = BladeLight.Limbs * 2;
        /// <summary>How much of a spell's light hangs in the air around it.</summary>
        const float Dust = 0.006f;

        struct Lamp { public Vector3 At, Light; public float Size, Peak; }

        static readonly List<Lamp> all = new List<Lamp>();
        static readonly Vector4[] at = new Vector4[Lamps], light = new Vector4[Lamps], limbA = new Vector4[Limbs], limbB = new Vector4[Limbs], body = new Vector4[4];

        public static void Begin() => all.Clear();

        /// <summary>size: how big it is, in metres. Bigger ones throw softer shadows.</summary>
        public static void Add(Vector3 where, Color c, float power, float size = 0.05f)
        {
            if (power < 0.01f) return;
            all.Add(new Lamp { At = where, Light = new Vector3(c.r, c.g, c.b) * power, Size = size, Peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * power });
        }

        public static void Body(int player, Limb[] limbs) => BladeLight.Pack(player, limbs, limbA, limbB, body);

        public static void Send()
        {
            all.Sort((a, b) => b.Peak.CompareTo(a.Peak));
            // The dimmest ones fade out as brighter ones push them off the list.
            float least = all.Count > Lamps ? all[Lamps].Peak : 0f;
            for (int i = 0; i < Lamps; i++)
            {
                at[i] = new Vector4(0f, -50f, 0f, 0f); light[i] = Vector4.zero;
                if (i >= all.Count) continue;
                var l = all[i];
                float k = Mathf.Clamp01((l.Peak - least) / (0.35f * l.Peak));
                at[i] = new Vector4(l.At.x, l.At.y, l.At.z, l.Size);
                light[i] = new Vector4(l.Light.x * k, l.Light.y * k, l.Light.z * k, Dust);
            }
            Shader.SetGlobalVectorArray("_WizAt", at);
            Shader.SetGlobalVectorArray("_WizLight", light);
            Shader.SetGlobalVectorArray("_WizLimbA", limbA);
            Shader.SetGlobalVectorArray("_WizLimbB", limbB);
            Shader.SetGlobalVectorArray("_WizBody", body);
            Shader.SetGlobalFloat("_WizTime", Mathf.Repeat(Time.time, 1000f));
            // Every frame: other games set these too, and the one before this still does so in its last frame.
            Shader.SetGlobalVector("_ArtZenith", new Vector4(0.01f, 0.014f, 0.026f));
            Shader.SetGlobalVector("_ArtGround", new Vector4(0.007f, 0.006f, 0.006f));
            Shader.SetGlobalVector("_ArtFog", new Vector4(0f, -1000f, 0f, 1f));
        }

        /// <summary>What the brass circle in the floor glows in, and how far from its middle a wave of light is right now.</summary>
        public static void Inlay(Color c, float light, float wave) => Shader.SetGlobalVector("_WizInlay", new Vector4(c.r * c.r * light, c.g * c.g * light, c.b * c.b * light, wave));

        /// <summary>What doesn't change: moon and candles, as strong as they were when Blender worked out their light.</summary>
        public static void Night(Texture air)
        {
            BakedLight.Set("_WizAir", air);
            Shader.SetGlobalVector("_WizMoon", new Vector4(0.55f, 0.8f, 1.35f));
            Shader.SetGlobalVector("_WizMoonDir", new Vector3(-0.8f, 0.62f, 0.3f).normalized); // MOON in hall.py
            Shader.SetGlobalVector("_WizCandle", new Vector4(1.25f, 0.62f, 0.24f));
            Shader.SetGlobalVector("_WizDust", new Vector4(0.006f, 0.008f, 0.014f, 0.012f));
        }
    }
}
