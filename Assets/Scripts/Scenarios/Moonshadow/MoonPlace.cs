using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>What there is to see and hear of a village besides what its rules know: which models it's made of (see Art/Moonshadow), its water, and what falls from the sky.</summary>
    public sealed class MoonPlace
    {
        /// <summary>A sheet of water, corner by corner, the way round that it is seen from. Flow: how fast it runs, where its middle is along z and how far that is from either bank (see MoonWater.shader); w 1: it falls.</summary>
        public struct Sheet { public Vector3[] At; public Vector4 Flow; }

        public string[] Models;
        /// <summary>Half of a village that looks the same from either side: it's there twice, half a turn round the middle from one another.</summary>
        public string Half;
        public Sheet[] Water = new Sheet[0];
        /// <summary>Where a waterfall comes down along x. It's white there.</summary>
        public float Falls = -1000f;
        public bool Snows;
        /// <summary>How loud the water is, and how far it carries. 0: there's nothing to hear.</summary>
        public float Loud, Carries = 6f;
        /// <summary>The middle of what's heard: it runs along x. Without: it's all round.</summary>
        public Vector3? Heard;

        const float Far = 60f;

        static Vector3[] Flat(float y, float z0, float z1, float x0 = -Far) => new[] { new Vector3(x0, y, z0), new Vector3(Far, y, z0), new Vector3(Far, y, z1), new Vector3(x0, y, z1) };

        static string[] Parts(string of, string far = "Far", bool trees = true) => trees ? new[] { of + "Earth", of + "Rest", of + "Trees", far } : new[] { of + "Earth", of + "Rest", far };

        public static MoonPlace Of(Village v)
        {
            switch (v)
            {
                case VillageLake _:
                    return new MoonPlace { Models = Parts("Lake"), Half = "LakeSide", Loud = 0.32f, Water = new[] { new Sheet { At = Flat(v.Water, -Far, Far), Flow = new Vector4(0f, 0f, 1000f, 0f) } } };
                case VillageGorge _:
                    return new MoonPlace
                    {
                        Models = Parts("Gorge", "GorgeFar"), Half = "GorgeSide", Loud = 1.15f, Carries = 9f, Heard = new Vector3(0f, v.Water, 2f), Falls = -27.7f,
                        Water = new[]
                        {
                            new Sheet { At = Flat(v.Water, -1.6f, 5.4f, -29f), Flow = new Vector4(1.7f, 1.76f, 3.24f, 0f) },
                            new Sheet { At = new[] { new Vector3(-27.7f, v.Water, -0.8f), new Vector3(-27.7f, v.Water, 3.9f), new Vector3(-28.3f, 4.4f, 3.4f), new Vector3(-28.3f, 4.4f, -0.3f) }, Flow = new Vector4(1f, 0f, 0f, 1f) },
                        },
                    };
                case VillageTemple _: return new MoonPlace { Models = Parts("Temple", "TempleFar"), Half = "TempleSide", Snows = true };
                case VillageTown _: return new MoonPlace { Models = Parts("Town", trees: false), Half = "TownSide" };
                default:
                    // The stream goes on under the walls and out into the dark.
                    return new MoonPlace
                    {
                        Models = new[] { "Earth", "Grounds", "Inn", "Tea", "Kura", "Dojo", "Home", "Trees", "Bamboo", "Far" }, Loud = 1f, Heard = Vector3.zero,
                        Water = new[] { new Sheet { At = Flat(v.Water, -VillageStream.Bank - 0.4f, VillageStream.Bank + 0.4f), Flow = new Vector4(1f, 0f, VillageStream.Bank - 0.05f, 0f) } },
                    };
            }
        }
    }
}
