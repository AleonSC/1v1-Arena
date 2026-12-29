using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>What is above and around the place they fight in: the sky, clouds or smoke, and what drifts about in the air.</summary>
    public sealed class RipAir
    {
        readonly RipPuffs[] clouds;
        readonly Place place;
        readonly Vector3[] motes = new Vector3[Motes];
        const int Motes = 70;

        static float Any(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4.1f) * 43758.5453f, 1f);

        public RipAir(Transform root, Place place)
        {
            this.place = place;
            var sky = new GameObject("Sky");
            sky.transform.SetParent(root, false);
            sky.AddComponent<MeshFilter>().sharedMesh = Box();
            RipLook.Plain(sky.AddComponent<MeshRenderer>(), RipLook.Sky());
            clouds = new RipPuffs[place == Place.Canyon ? 3 : 2];
            for (int i = 0; i < clouds.Length; i++) clouds[i] = new RipPuffs(root, "Clouds", RipLook.Cloud(), false);
            if (place == Place.Canyon) Cumulus(); else Smoke();
            for (int i = 0; i < Motes; i++) motes[i] = new Vector3(Any(i) * 24f - 12f, Any(i + 100) * 8f - 1f, Any(i + 200) * 22f - 10f);
            foreach (var c in clouds) c.Draw();
        }

        static Mesh box;
        static Mesh Box()
        {
            if (box != null) return box;
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1);
            return box = new Mesh
            {
                name = "Ripcord sky", hideFlags = HideFlags.DontUnloadUnusedAsset, vertices = v, bounds = new Bounds(Vector3.zero, Vector3.one * 5000f),
                triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 },
            };
        }

        /// <summary>A heap of balls so many degrees round to the right of straight ahead, with its foot on the horizon: small at its ends, large in the middle.</summary>
        void Heap(ref int n, int count, float turn, float foot, float wide, float high, float far, float kind, int seed)
        {
            Vector3 ahead = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, right = new Vector3(ahead.z, 0f, -ahead.x);
            for (int i = 0; i < count; i++, n++)
            {
                float u = (i + 0.5f) / count * 2f - 1f + (Any(seed + i * 7) - 0.5f) * 0.25f, dome = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), up = dome * Mathf.Sqrt(Any(seed + i * 7 + 3)), size = Mathf.Lerp(0.14f, 0.40f, dome * (0.5f + 0.5f * Any(seed + i * 7 + 5))) * (1f - 0.35f * up);
                float metres = far * Mathf.Deg2Rad;
                clouds[n / RipPuffs.Balls].Set(n % RipPuffs.Balls, ahead * (far + Any(seed + i) * 30f) + right * (u * wide * 0.5f * metres) + Vector3.up * ((foot + up * high * 0.8f) * metres), size * high * metres, kind);
            }
        }

        void Cumulus()
        {
            int n = 0;
            // The three in the picture, then the rest of the way round.
            Heap(ref n, 26, -19f, 0.5f, 19f, 9.5f, 480f, 0f, 1); Heap(ref n, 28, 15f, 0.5f, 21f, 10.5f, 500f, 0f, 41); Heap(ref n, 14, -2f, 0.5f, 15f, 4.5f, 560f, 0f, 81);
            for (int i = 0; i < 8; i++) Heap(ref n, 15, 48f + i * 34f + Any(i) * 10f, 0.5f, 15f + 8f * Any(i + 9), 6f + 5f * Any(i + 19), 500f + 40f * Any(i + 5), 0f, 120 + i * 31);
        }

        void Smoke()
        {
            int n = 0;
            Heap(ref n, 9, -25f, 1.5f, 20f, 5.5f, 600f, 0.5f, 3); Heap(ref n, 10, 23f, 1f, 23f, 6f, 600f, 0.5f, 33);
            for (int i = 0; i < 5; i++) Heap(ref n, 9, 62f + i * 47f, 1f, 22f + 8f * Any(i + 9), 5f + 3f * Any(i + 19), 600f, 0.5f, 120 + i * 31);
            Plume(0f);
        }

        /// <summary>What comes out of the mountain, and drifts off to the right. Where that stands: see volcano() in Art/Ripcord/places.py.</summary>
        void Plume(float t)
        {
            const float k = 0.7727f;
            var top = new Vector3(14f * k, 36f * k, 420f * k);
            for (int i = 0; i < RipPuffs.Balls; i++)
            {
                float a = Mathf.Repeat((i + 0.5f) / RipPuffs.Balls + t * 0.008f, 1f), wide = 3f + 21f * a;
                var at = top + new Vector3(62f * Mathf.Pow(a, 1.4f) + (Any(i) - 0.5f) * wide, 58f * a + (Any(i + 90) - 0.5f) * wide * 0.8f, (Any(i + 50) - 0.5f) * 20f * a);
                clouds[1].Set(i, at, (3.2f + 11.5f * a * Mathf.Lerp(0.6f, 1.1f, Any(i + 30))) * Mathf.Clamp01(a * 12f) * Mathf.Clamp01((1f - a) * 5f), 1f);
            }
        }

        /// <summary>One picture. now: seconds.</summary>
        public void Update(RipGlow glow, float now, float dt)
        {
            if (place == Place.Volcano) { Plume(now); clouds[1].Draw(); }
            for (int i = 0; i < Motes; i++)
            {
                // Embers go up, dust goes by.
                ref var m = ref motes[i];
                float own = Any(i + 300);
                m += (place == Place.Volcano ? new Vector3(0.25f + 0.3f * Mathf.Sin(now + i), 0.5f + own * 0.9f, 0.2f * Mathf.Sin(now * 0.7f + i * 2f)) : new Vector3(1.1f + own, 0.12f * Mathf.Sin(now * 0.8f + i), -0.15f)) * dt;
                if (m.y > 8f) m.y -= 9f;
                if (m.x > 13f) m.x -= 26f;
                if (place == Place.Volcano) glow.Line(m - new Vector3(0.03f, 0.07f, 0f) * (1f + 2f * own), m, 0.012f + 0.02f * own * own, new Color(1f, 0.55f + 0.3f * own, 0.2f));
                else if (i < 26) glow.Dot(m, 0.010f + 0.012f * own, new Color(1f, 0.95f, 0.8f), 0.8f);
            }
        }
    }
}
