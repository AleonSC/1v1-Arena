using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>The late sun, which goes down a little while they hunt; the wind; who goes through the grass; and the rings on the pond.</summary>
    public sealed class CatsLight
    {
        static readonly int sunId = Shader.PropertyToID("_CatsSun"), lookId = Shader.PropertyToID("_CatsSunLook"), walkId = Shader.PropertyToID("_CatsWalk"), ringId = Shader.PropertyToID("_CatsRing");

        readonly Light sun;
        readonly Vector4[] walk = new Vector4[5], rings = new Vector4[8];
        int nextRing;
        /// <summary>Where the sun is.</summary>
        public Vector3 From { get; private set; } = Vector3.up;

        public CatsLight(Transform root)
        {
            Make.Atmosphere(new Color(0.60f, 0.62f, 0.70f), new Color(0.50f, 0.44f, 0.36f), new Color(0.26f, 0.26f, 0.16f), Color.black, 0f); // for whatever isn't drawn by the garden's own shaders
            sun = Make.Sun(root, new Color(1f, 0.86f, 0.64f), 1.1f, Vector3.zero);
            sun.shadowStrength = 1f; sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.25f;
            for (int i = 0; i < rings.Length; i++) rings[i] = new Vector4(0f, 0f, 99f, 0f);
        }

        /// <summary>Something touched the water.</summary>
        public void Ring(Vector2 at, float strength) => rings[nextRing++ % rings.Length] = new Vector4(at.x, at.y, 0f, strength);

        public void Update(CatsState s, float over, float dt)
        {
            float late = Mathf.SmoothStep(0f, 1f, s.Late), high = Mathf.Lerp(33f, 17f, late), way = Mathf.Lerp(245f, 252f, late); // degrees; from the south-west
            var turn = Quaternion.Euler(high, way + 180f, 0f);
            From = turn * Vector3.back;
            sun.transform.rotation = turn;
            Shader.SetGlobalVector(sunId, new Vector4(From.x, From.y, From.z, s.Time + over));
            var look = Vector3.Lerp(new Vector3(3.10f, 2.36f, 1.52f), new Vector3(3.15f, 1.82f, 0.86f), late);
            Shader.SetGlobalVector(lookId, new Vector4(look.x, look.y, look.z, late));

            for (int i = 0; i < 2; i++)
            {
                var c = s.Cats[i];
                walk[i] = new Vector4(c.At.x, c.At.y, c.High > 0.2f ? 0f : 0.34f, Mathf.Clamp01(c.Going.magnitude / 4f) * (c.Sneaking ? 0.4f : 1f));
            }
            var ahead = Garden.Heading(s.Owner.Yaw) * 0.12f;
            walk[2] = new Vector4(s.Owner.At.x + ahead.x, s.Owner.At.y + ahead.y, 0.42f, 0f);
            // The two mice, or the rat, that make the most of a stir: the grass gives them away.
            int a = -1, b = -1;
            for (int i = 0; i < s.Prey.Length; i++)
            {
                var p = s.Prey[i];
                if (p.Kind != Kind.Mouse && p.Kind != Kind.Rat || !p.Loose || Garden.Long(p.At) < 0.3f) continue;
                if (a < 0) a = i; else if (b < 0) b = i;
            }
            walk[3] = Stir(s, a); walk[4] = Stir(s, b);
            Shader.SetGlobalVectorArray(walkId, walk);

            for (int i = 0; i < rings.Length; i++) rings[i].z += dt;
            Shader.SetGlobalVectorArray(ringId, rings);
        }

        static Vector4 Stir(CatsState s, int i) => i < 0 ? Vector4.zero : new Vector4(s.Prey[i].At.x, s.Prey[i].At.y, s.Prey[i].Kind == Kind.Rat ? 0.30f : 0.20f, 0.8f);
    }
}
