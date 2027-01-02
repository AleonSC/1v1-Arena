using Racing.Procedural;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>Says when a camera is about to draw.</summary>
    public sealed class RaceLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>What is round the circuit besides cars: the ground and everything on it, the sky, the weather and the water.</summary>
    public sealed class Surroundings
    {
        static readonly int BoltId = Shader.PropertyToID("_ApexBolt"), TintId = Shader.PropertyToID("_Tint"), DriftId = Shader.PropertyToID("_Drift");
        static readonly string[] Places = { "APEX_HARBOUR", "APEX_PASS", "APEX_MESA", "APEX_ORBIT" };

        readonly Track track;
        readonly Theme theme;
        readonly Look look;
        readonly Material sea;
        readonly Renderer[] weather = new Renderer[Race.Players];
        readonly Vector3[] last = new Vector3[Race.Players];

        public Surroundings(Track track, World world, Look look, Transform root)
        {
            this.track = track;
            this.look = look;
            theme = world.Theme;
            Enter(theme.keyword);
            Shader.SetGlobalFloat(BoltId, 0);
            RenderSettings.skybox = new Material(Resources.Load<Shader>("ApexSky"));
            // Every shader here does its own lighting; this is for the shadows.
            Make.Sun(root, Color.white, 1f, Vector3.zero).transform.rotation = Quaternion.LookRotation(-theme.sun.normalized);
            foreach (var piece in TrackMesh.Build(track, world)) look.Spawn(piece, root);
            foreach (var piece in world.Build()) look.Spawn(piece, root);
            sea = look.Of(Surface.Water);
            if (theme.weather.count > 0) Fall(theme.weather, root);
        }

        /// <summary>Tells the shaders where they are. Null: the city.</summary>
        static void Enter(string place)
        {
            foreach (string other in Places)
                if (other == place) Shader.EnableKeyword(other);
                else Shader.DisableKeyword(other);
        }

        /// <summary>After the last race.</summary>
        public static void Leave()
        {
            Enter(null);
            IntroView.Leave();
        }

        /// <summary>Nothing falls yet: in the intro, before there is a sky.</summary>
        public bool Dry;

        void Fall(Weather w, Transform root)
        {
            var random = new System.Random(5);
            float R() => (float)random.NextDouble();
            var at = new Vector3[w.count * 4];
            var corner = new System.Collections.Generic.List<Vector3>(at.Length);
            var triangles = new int[w.count * 6];
            for (int i = 0, k = 0; i < w.count; i++)
            {
                var p = new Vector3(R(), R(), R());
                float own = R();
                int v = i * 4;
                for (int c = 0; c < 4; c++)
                {
                    at[v + c] = p;
                    corner.Add(new Vector3(c & 1, c >> 1, own));
                }
                foreach (int c in new[] { 0, 1, 2, 2, 1, 3 }) triangles[k++] = v + c;
            }
            // The shader moves it to wherever the camera is, so it is never out of the picture.
            var mesh = new Mesh { name = "Weather", indexFormat = at.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = at, triangles = triangles };
            mesh.SetUVs(0, corner);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            for (int i = 0; i < weather.Length; i++)
            {
                var m = new Material(Resources.Load<Shader>("ApexWeather"));
                m.SetFloat("_Kind", w.kind);
                m.SetFloat("_Size", w.size);
                m.SetVector("_Fall", w.fall);
                weather[i] = Look.Spawn("Weather", mesh, root, m, false);
                weather[i].gameObject.layer = Make.PrivateLayer(i); // each camera has its own, as it moves on its own
            }
        }

        public void Update(RaceState state, ChaseCamera[] cameras, float clock, float dt)
        {
            if (theme.weather.lightning) Shader.SetGlobalFloat(BoltId, Bolt(clock));
            for (int i = 0; i < weather.Length; i++)
            {
                if (weather[i] == null) continue;
                CarState car = state.cars[i];
                // Neither in the tunnel nor in a wormhole.
                float open = car.Inside || Dry ? 0 : 1 - TrackMesh.Cover(track, car.pose.lane, track.Wrap(car.pose.progress - 4f));
                if (weather[i].enabled != open > 0) weather[i].enabled = open > 0;
                Vector3 now = cameras[i].Camera.transform.position, moved = now - last[i];
                last[i] = now;
                if (open <= 0 || dt <= 0) continue;
                Color c = theme.weather.light;
                weather[i].sharedMaterial.SetVector(TintId, new Vector4(c.r, c.g, c.b, open));
                weather[i].sharedMaterial.SetVector(DriftId, moved.sqrMagnitude < 400f ? moved / dt : Vector3.zero); // from one place to another in no time
            }
        }

        /// <summary>How bright the lightning is, 0 to 1. It strikes at most once in five seconds. ApexSky.shader works out where from the same clock.</summary>
        static float Bolt(float clock)
        {
            int n = Mathf.FloorToInt(clock * 0.2f);
            if (Relief.Hash(n, 7, 2) > 0.7f) return 0;
            float t = clock - n * 5f - 0.4f - 3f * Relief.Hash(n, 3, 1);
            float Stroke(float after, float quick) => t < after ? 0 : Mathf.Exp((after - t) * quick);
            return Mathf.Min(1, Stroke(0, 11f) + 0.7f * Stroke(0.17f, 8f));
        }

        /// <summary>Just before a camera draws: the lamps that the water it looks at shows.</summary>
        public void Seen(Camera eye)
        {
            if (sea == null) return;
            Vector3 at = eye.transform.position, way = eye.transform.forward;
            at += way * (way.y < -0.05f ? Mathf.Min(400f, at.y / -way.y) : 120f);
            at.y = 0;
            look.Lamps(sea, new Bounds(at, new Vector3(180f, 0, 180f)));
        }
    }
}
