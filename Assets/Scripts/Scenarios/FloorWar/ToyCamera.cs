using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>One player's view of the floor, from over the floor and towards its far end. Both look the same way, so left is left for both.</summary>
    public sealed class ToyCamera
    {
        const float Pitch = 54f, Fov = 46f, Closest = 0.75f, Furthest = 2.55f;

        public readonly Camera Cam;
        readonly int player;
        Vector2 focus, focusNow;
        float far, farNow, shake, away;

        public bool On => GameManager.ViewportFor(player).HasValue;
        /// <summary>The screen's own ways, for whatever faces whoever looks.</summary>
        public Vector3 Right => Cam.transform.right;
        public Vector3 Up => Cam.transform.up;
        public Vector3 Eye => Cam.transform.position;
        /// <summary>What it looks at.</summary>
        public Vector2 Focus => focusNow;

        public ToyCamera(Transform root, int player, Map map, Color sky)
        {
            this.player = player;
            Cam = Make.Cam(root, "Player " + (player + 1), sky);
            Cam.gameObject.AddComponent<PlayerView>().Player = player;
            Cam.fieldOfView = Fov;
            Cam.nearClipPlane = 0.05f;
            Cam.farClipPlane = 14f;
            Cam.cullingMask &= ~(1 << Make.PrivateLayer(1 - player));
            var fx = Cam.GetComponent<PostFx>();
            fx.Set(0.6f, 0.85f, 0.40f, 1.12f, 0.16f);
            fx.Occlusion = 0.3f;
            // Half a screen is higher than it is wide: from further away, then.
            var part = GameManager.ViewportFor(player);
            if (part.HasValue) Cam.rect = part.Value;
            far = farNow = part.HasValue && part.Value.width < 0.9f ? 2.1f : 1.6f;
            Go(Vector2.Lerp(map.Gate(player), map.Spots[1], 0.45f));
            focusNow = focus;
            Place(0f);
        }

        /// <summary>Puts this spot in the middle.</summary>
        public void Go(Vector2 at) => focus = Within(at);

        static Vector2 Within(Vector2 p) => new Vector2(Mathf.Clamp(p.x, Field.Left + 0.35f, Field.Right - 0.35f), Mathf.Clamp(p.y, Field.Near + 0.35f, Field.Far - 0.45f));

        public void Pan(Vector2 way, float dt) => focus = Within(focus + way * (0.95f * farNow * dt));
        public void Zoom(float by) { if (by != 0f) far = Mathf.Clamp(far * Mathf.Exp(-by), Closest, Furthest); }
        public void Shake(float much, Vector2 at) => shake = Mathf.Max(shake, much * Mathf.InverseLerp(1.8f, 0.2f, (at - focusNow).magnitude));

        /// <summary>back: 0 to 1, how far it draws back to see who's at the door.</summary>
        public void Update(float dt, float back)
        {
            float k = 1f - Mathf.Exp(-10f * dt);
            focusNow = Vector2.Lerp(focusNow, focus, k);
            farNow = Mathf.Lerp(farNow, far, k);
            away = Mathf.Lerp(away, back, 1f - Mathf.Exp(-3f * dt));
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
            Place(shake * shake);
        }

        void Place(float rough)
        {
            var turn = Quaternion.Euler(Pitch - 5f * away, 0f, 0f);
            float d = farNow * (1f + 0.10f * away), t = Time.unscaledTime * 31f;
            var off = new Vector3(Mathf.PerlinNoise(t, player * 9f) - 0.5f, Mathf.PerlinNoise(player * 9f, t) - 0.5f, 0f) * (0.05f * rough);
            Cam.transform.SetPositionAndRotation(new Vector3(focusNow.x, 0f, focusNow.y) + turn * (Vector3.back * d + off), turn);
        }

        /// <summary>The spot on the floor under a pixel, or on something that's so high.</summary>
        public Vector2 OnFloor(Vector2 pixel, float high = 0f)
        {
            var ray = Cam.ScreenPointToRay(pixel);
            float t = (ray.origin.y - high) / Mathf.Max(0.05f, -ray.direction.y);
            var p = ray.origin + ray.direction * t;
            return new Vector2(p.x, p.z);
        }

        /// <summary>Where something shows on the virtual screen of UI. False if it's behind the camera.</summary>
        public bool OnScreen(Vector3 p, out Vector2 at)
        {
            var q = Cam.WorldToScreenPoint(p);
            at = new Vector2(q.x / UI.Scale, (Screen.height - q.y) / UI.Scale);
            return q.z > 0f;
        }
    }
}
