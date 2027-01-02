using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>What one player sees. It narrows on whatever they look at: their own planet, the other one, or the other god's face.</summary>
    public sealed class GodsEye
    {
        readonly int who;
        readonly GodsFilm film;
        float open = 58f, intro, shake;
        bool placed;

        public readonly Camera Camera;
        /// <summary>How much slower they turn while they look at something small.</summary>
        public float Slow => Mathf.Clamp(open / 46f, 0.4f, 1.15f);

        public GodsEye(Transform parent, int who)
        {
            this.who = who;
            Camera = New(parent, "Camera " + (who + 1), out film);
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - who));
            Camera.gameObject.AddComponent<PlayerView>().Player = who;
        }

        public static Camera New(Transform parent, string name, out GodsFilm film)
        {
            var c = Make.Cam(parent, name, new Color(0.02f, 0.018f, 0.01f));
            c.nearClipPlane = 0.03f;
            c.farClipPlane = 80f;
            c.allowMSAA = false; // it's meant to have steps
            c.GetComponent<PostFx>().Set(0.55f, 0.80f, 0.22f, 1.02f, 0.10f);
            film = c.gameObject.AddComponent<GodsFilm>(); // comes after PostFx
            return c;
        }

        public void Jump() { placed = false; intro = 0f; shake = 0f; }
        public void Shake(float much) => shake = Mathf.Max(shake, much);

        public void Draw(Creation c, float yaw, float pitch, float clock, bool started, float dark, float dt)
        {
            intro = started ? Mathf.MoveTowards(intro, 1f, dt * 1.1f) : Mathf.Min(0.2f, intro + dt * 0.05f);
            float k = Mathf.SmoothStep(0f, 1f, intro);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
            pitch = Mathf.Lerp(3f, pitch, k); yaw = Mathf.Lerp(who == 0 ? -9f : 9f, yaw, k); // first they look down the hallway

            var on = c.Sight(who, yaw, pitch);
            Vector3 look = Table.Facing(who, yaw, pitch) * Vector3.forward, eye = Table.Eye(who);
            float Off(Vector3 p) => Vector3.Angle(p - eye, look);
            float want = on.Planet == who ? 46f : on.Planet == 1 - who || Off(Table.Planet(1 - who)) < 10f ? 25f : Off(Table.Eye(1 - who)) < 9f ? 30f : Off(Table.Planet(who)) < 26f ? 48f : 54f;
            if (k < 0.5f) want = 56f;
            open = placed ? Mathf.Lerp(open, want, 1f - Mathf.Exp(-dt * 5f)) : want;
            placed = true;
            Camera.fieldOfView = open;

            float N(float seed, float fast) => Mathf.PerlinNoise(seed + who * 31f, clock * fast) * 2f - 1f;
            Vector3 at = eye + new Vector3(0.006f * N(1f, 0.35f), 0.006f * N(2f, 0.3f) + 0.002f * Mathf.Sin(clock * 1.25f + who * 2f), 0f);
            var act = c.G[who].Act;
            if (act == Act.Good || act == Act.Bad || act == Act.Ice) at += look * (0.03f * Mathf.Clamp01(c.G[who].Done * 3f));
            Camera.transform.SetPositionAndRotation(at, Table.Facing(who, yaw + 0.25f * N(5f, 0.4f) + shake * 1.6f * N(3f, 19f), pitch + 0.25f * N(6f, 0.4f) + shake * 1.6f * N(4f, 19f)) * Quaternion.Euler(0f, 0f, 0.5f * N(7f, 0.25f) + shake * 1.2f * N(8f, 15f)));
            film.Dark = dark;
            film.Worn = 1f + shake * 2f;
        }
    }

    /// <summary>The camera for the end, on the whole screen: the rocket leaves, or time is up, and somebody looks in.</summary>
    public sealed class GodsTour
    {
        public const float Second = 2.7f, Third = 5.1f; // when it cuts to the next place
        public readonly Camera Camera;
        readonly GodsFilm film;

        public GodsTour(Transform parent)
        {
            Camera = GodsEye.New(parent, "The end", out film);
            Camera.depth = 5f;
            Camera.enabled = false;
        }

        public void Jump() => Camera.enabled = false;

        /// <summary>rocket: where the one is that has just left.</summary>
        public void Draw(Creation c, Vector3 rocket, float clock, float dt)
        {
            bool on = c.Over && c.Since > 0.05f;
            if (Camera.enabled != on) Camera.enabled = on;
            if (!on) return;
            float s = c.Since, wide = Camera.aspect < 1.25f ? 1.3f : 1f, open;
            Vector3 at, to;
            if (s < Second)
            {
                if (c.Launched)
                {
                    int w = Mathf.Max(0, c.Winner);
                    Vector3 p = Table.Planet(w);
                    at = p + new Vector3(-0.62f, 0.14f - 0.10f * s, -Table.Side(w) * (0.36f + 0.05f * s));
                    to = Vector3.Lerp(p + Vector3.up * 0.20f, rocket, Mathf.Clamp01(s * 1.4f));
                    open = 38f;
                }
                else
                {
                    float a = -0.5f + 0.35f * s;
                    at = new Vector3(-1.25f * Mathf.Cos(a), 1.66f - 0.08f * s, 1.25f * Mathf.Sin(a));
                    to = new Vector3(0f, 0.98f, 0f);
                    open = 50f;
                }
            }
            else if (s < Third)
            {
                // The hallway pulls away while one gets closer
                float k = (s - Second) / (Third - Second), way = c.Launched ? 1f : -1f;
                at = new Vector3(-1.05f, 1.42f, way * (3.1f + 1.1f * k));
                to = c.Launched ? Vector3.Lerp(new Vector3(-0.35f, 1.20f, 0f), rocket, 0.25f) : new Vector3(-0.8f, 1.25f, 4f);
                open = Mathf.Lerp(52f, 34f, k * k);
            }
            else
            {
                float k = Mathf.Clamp01((s - Third) / 2.6f);
                at = new Vector3(-1.53f, 1.50f, 7.6f + 1.5f * k);
                to = new Vector3(-1.53f, 1.50f, 12f);
                open = 36f;
            }
            Camera.fieldOfView = Mathf.Min(80f, open * wide);
            Camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at) * Quaternion.Euler(0.3f * Mathf.Sin(clock * 0.9f), 0.3f * Mathf.Sin(clock * 0.7f), 0.6f * Mathf.Sin(clock * 0.5f)));
            // A blink between the shots
            float cut = Mathf.Min(Mathf.Abs(s - Second), Mathf.Abs(s - Third));
            film.Dark = Mathf.Max(Mathf.Clamp01(1f - cut * 9f), Mathf.Clamp01((s - Rules.Finale + 0.8f) * 0.5f));
            film.Worn = 1.6f;
        }
    }
}
