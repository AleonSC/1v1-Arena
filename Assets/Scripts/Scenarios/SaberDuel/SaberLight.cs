using UnityEngine;

namespace Saber
{
    /// <summary>
    /// The dark, and the light of the blades in it: hands SaberLit.shader the two lines of light, the flash where they
    /// meet, and what stands in the way of them.
    /// </summary>
    public static class BladeLight
    {
        /// <summary>Per duelist: head, upper arms, forearms and trunk; then skirt, cape, thighs and shins. As in SaberLit.cginc.</summary>
        public const int Limbs = 12, Half = 6;

        static readonly Vector4[] low = new Vector4[2], high = new Vector4[2], light = new Vector4[2], body = new Vector4[4], limbA = new Vector4[Limbs * 2], limbB = new Vector4[Limbs * 2];

        public static void Blade(int player, Vector3 from, Vector3 to, Vector3 perMetre)
        {
            low[player] = from; high[player] = to; light[player] = perMetre;
        }

        public static void Body(int player, Limb[] limbs) => Pack(player, limbs, limbA, limbB, body);

        /// <summary>The limbs of one of them as the shaders want them, with a ball round each half.</summary>
        public static void Pack(int player, Limb[] limbs, Vector4[] limbA, Vector4[] limbB, Vector4[] body)
        {
            for (int half = 0; half < 2; half++)
            {
                int first = half * Half, last = first + Half;
                Vector3 min = limbs[first].A, max = min;
                for (int i = first; i < last; i++)
                {
                    var l = limbs[i];
                    limbA[player * Limbs + i] = new Vector4(l.A.x, l.A.y, l.A.z, l.Ra);
                    limbB[player * Limbs + i] = new Vector4(l.B.x, l.B.y, l.B.z, l.Rb);
                    min = Vector3.Min(min, Vector3.Min(l.A, l.B)); max = Vector3.Max(max, Vector3.Max(l.A, l.B));
                }
                var mid = (min + max) * 0.5f;
                float far = 0f;
                for (int i = first; i < last; i++)
                    far = Mathf.Max(far, Mathf.Max((limbs[i].A - mid).magnitude + limbs[i].Ra, (limbs[i].B - mid).magnitude + limbs[i].Rb));
                body[player * 2 + half] = new Vector4(mid.x, mid.y, mid.z, far + 0.2f); // and the soft edge of its shadow
            }
        }

        /// <summary>Call once everything is in place, for every picture. ahead: which way the camera looks.</summary>
        public static void Send(Vector3 flash, Vector3 flashLight, Vector3 ahead)
        {
            var away = (ahead + Vector3.up * 0.75f).normalized; // always from behind them, so it only catches edges
            // Hardly anything: a cold trace of light from behind, enough to tell a shoulder from the night.
            Shader.SetGlobalVector("_ArtSunDir", away);
            Shader.SetGlobalVector("_ArtSun", new Vector4(0.075f, 0.095f, 0.15f));
            Shader.SetGlobalVector("_ArtZenith", new Vector4(0.02f, 0.025f, 0.042f));
            Shader.SetGlobalVector("_ArtGround", new Vector4(0.006f, 0.006f, 0.01f));
            Shader.SetGlobalVector("_ArtFog", new Vector4(0f, -1000f, 0f, 1f));
            Shader.SetGlobalVectorArray("_SaberLow", low);
            Shader.SetGlobalVectorArray("_SaberHigh", high);
            Shader.SetGlobalVectorArray("_SaberLight", light);
            Shader.SetGlobalVectorArray("_SaberBody", body);
            Shader.SetGlobalVectorArray("_SaberLimbA", limbA);
            Shader.SetGlobalVectorArray("_SaberLimbB", limbB);
            Shader.SetGlobalVector("_SaberFlash", flash);
            Shader.SetGlobalVector("_SaberFlashLight", flashLight);
        }
    }

    /// <summary>A round piece of somebody, thicker at one end. Stops light, and cloth.</summary>
    public struct Limb
    {
        public Vector3 A, B;
        public float Ra, Rb;
        public Limb(Vector3 a, Vector3 b, float ra, float rb) { A = a; B = b; Ra = ra; Rb = rb; }

        /// <summary>Moves a point that is inside to the surface.</summary>
        public Vector3 Out(Vector3 p, float skin)
        {
            var d = B - A;
            float t = Mathf.Clamp01(Vector3.Dot(p - A, d) / Mathf.Max(d.sqrMagnitude, 1e-6f)), r = Mathf.Lerp(Ra, Rb, t) + skin;
            var off = p - (A + d * t);
            float far = off.magnitude;
            return far >= r || far < 1e-5f ? p : p + off * ((r - far) / far);
        }

        /// <summary>The same for cloth that lies on this limb: whatever is in or behind it, seen along `way`, comes out on that side.</summary>
        public Vector3 Over(Vector3 p, Vector3 way, float skin, float deepest)
        {
            var d = B - A;
            Vector3 flat = Vector3.ProjectOnPlane(d, way), off = Vector3.ProjectOnPlane(p - A, way);
            float t = Mathf.Clamp01(Vector3.Dot(off, flat) / Mathf.Max(flat.sqrMagnitude, 1e-6f)), r = Mathf.Lerp(Ra, Rb, t) + skin;
            float aside = (off - flat * t).sqrMagnitude;
            if (aside >= r * r) return p;
            float deep = Vector3.Dot(A + d * t - p, way) + Mathf.Sqrt(r * r - aside);
            return deep > 0f && deep < deepest ? p + way * deep : p;
        }
    }
}
