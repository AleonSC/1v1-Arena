using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// Where the insides of the wormholes are: one for each player, dead straight, far below the city. The way out is
    /// at the end of it, so the time left says how far along a car is.
    /// </summary>
    public static class Tunnel
    {
        /// <summary>The same as in ApexWorm.cginc.</summary>
        public const float Radius = 8.5f;
        public const float Length = Wormholes.Speed * Wormholes.InsideTime;

        public static Vector3 End(int player) => new Vector3(player * 300f, -1500f, 0);

        /// <summary>The wall under a car, as if it were a road. x still counts from the bottom of the tunnel.</summary>
        public static Frame At(int player, in CarState car) => At(player, -car.wormhole * Wormholes.Speed, car.pose.x);

        public static Frame At(int player, float z, float x)
        {
            float a = x / Radius, s = Mathf.Sin(a), c = Mathf.Cos(a);
            var right = new Vector3(c, s, 0);
            var up = new Vector3(-s, c, 0);
            return new Frame { forward = Vector3.forward, right = right, up = up, scale = 1, pos = End(player) + Vector3.forward * z - up * Radius - right * x };
        }
    }

    /// <summary>Draws the portals on the road, and the tunnel around a player who has gone through one.</summary>
    public sealed class WormholeView
    {
        /// <summary>Half the width of a portal, and how far its middle is above the road.</summary>
        const float Radius = 3.4f, High = 2.2f;
        /// <summary>The way in, and the way out.</summary>
        public static readonly Color In = new Color(0.08f, 1.5f, 0.50f), Out = new Color(0.95f, 0.16f, 2.1f);

        sealed class Hole
        {
            public Transform root;
            public Material light;
            public Vector3 last;
            public float debt;
        }

        readonly Track track;
        readonly Hole[] holes = new Hole[Race.Players * 2];
        readonly GameObject[] tunnels = new GameObject[Race.Players];

        public WormholeView(Look look, Track track, Transform parent)
        {
            this.track = track;
            Mesh disc = Look.Upload("Portal", ItemMesh.Portal()), tube = Look.Upload("Wormhole", ItemMesh.Tunnel(Tunnel.Radius, Tunnel.Length + 60f));
            Material wall = look.Wormhole(false, Color.white);
            wall.renderQueue = 2990; // behind everything else that is see-through
            for (int i = 0; i < tunnels.Length; i++)
            {
                tunnels[i] = Look.Spawn("Wormhole", tube, parent, wall, false).gameObject;
                tunnels[i].transform.localPosition = Tunnel.End(i);
                tunnels[i].layer = Make.PrivateLayer(i);
                tunnels[i].SetActive(false);
            }
            for (int i = 0; i < holes.Length; i++)
            {
                Material light = look.Wormhole(true, i < Race.Players ? In : Out);
                holes[i] = new Hole { light = light, root = Look.Spawn("Portal", disc, parent, light, false).transform };
                holes[i].root.gameObject.SetActive(false);
            }
        }

        public void Update(RaceState state, Effects effects, float dt)
        {
            for (int i = 0; i < tunnels.Length; i++)
                if (tunnels[i].activeSelf != state.cars[i].Inside) tunnels[i].SetActive(state.cars[i].Inside);
            for (int i = 0; i < holes.Length; i++)
            {
                Portal p = state.portals[i];
                Hole hole = holes[i];
                bool there = p.open > 0, was = hole.root.gameObject.activeSelf;
                if (was != there) hole.root.gameObject.SetActive(there);
                if (!there) continue;
                Frame f = track.At(p.lane, p.s);
                Vector3 at = f.Point(p.x, High), moved = at - hole.last;
                Quaternion facing = Quaternion.LookRotation(f.forward, f.up) * Quaternion.Euler(0, track.Leads(p.lane, p.s, p.x) * Mathf.Rad2Deg, 0);
                float k = 1 - p.open, size = Radius * Mathf.Max(0.01f, 1 - 2.7f * k * k * k + 1.7f * k * k); // overshoots, then settles
                hole.root.SetPositionAndRotation(at, facing);
                hole.root.localScale = Vector3.one * size;
                Color light = i < Race.Players ? In : Out;
                Look.Tint(hole.light, light, p.open);
                if (dt > 0)
                {
                    bool steady = was && moved.sqrMagnitude < 100f;
                    effects.Portal(at, facing, size, light, steady ? moved / dt : Vector3.zero, i < Race.Players ? 1 : -1, ref hole.debt, dt);
                }
                hole.last = at;
            }
        }
    }
}
