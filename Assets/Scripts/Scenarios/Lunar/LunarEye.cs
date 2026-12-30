using Lunar.Sim;
using UnityEngine;

namespace Lunar
{
    /// <summary>
    /// What films it: a camera that goes round whoever it follows, turned by the mouse or the right stick. As long as nobody moves it up or
    /// down, it does that by itself: it looks down on the rings from high up, and up at the hoop on the way home.
    /// </summary>
    public sealed class LunarEye
    {
        /// <summary>Where the lamp is.</summary>
        public static readonly Vector3 Lamp = new Vector3(-0.743f, 0.629f, -0.229f).normalized;

        public readonly Camera World;
        /// <summary>Which way it looks: 0 is east, 90 north. Down: degrees below the horizon.</summary>
        public float Yaw { get; private set; }
        float down, want, far, near = 99f, shake, still;
        bool hands, fresh = true;
        Vector3 focus;

        public LunarEye(Transform parent)
        {
            World = Make.Cam(parent, "Camera (moon)", new Color(0.004f, 0.005f, 0.012f));
            World.nearClipPlane = 0.25f; World.farClipPlane = 260f;
            World.fieldOfView = 58f;
            var film = World.GetComponent<PostFx>();
            film.Set(0.50f, 0.86f, 0.42f, 1.10f, 0.12f);
            film.Light = new Color(1.03f, 1f, 0.95f); film.Grain = 0.22f;
        }

        public void Jump(float yaw) { Yaw = yaw; hands = false; fresh = true; }
        /// <summary>Something else is going on: it goes back to doing that by itself.</summary>
        public void Anew() => hands = false;
        public void Swing(float yaw, float dt) => Yaw = Mathf.LerpAngle(Yaw, yaw, 1f - Mathf.Exp(-3f * dt));

        /// <summary>Degrees, right and up.</summary>
        public void Turn(Vector2 by)
        {
            Yaw = Mathf.Repeat(Yaw - by.x + 180f, 360f) - 180f;
            if (Mathf.Abs(by.y) < 0.01f) return;
            if (!hands) { still += Mathf.Abs(by.y); if (still < 1.5f) return; hands = true; still = 0f; }
            down -= by.y;
        }

        /// <summary>What is ahead of the picture, in the game's east and north.</summary>
        public Vector2 Out(Vector2 stick)
        {
            float a = Yaw * Mathf.Deg2Rad;
            var ahead = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return ahead * stick.y + new Vector2(ahead.y, -ahead.x) * stick.x;
        }

        public void Shake(float much) => shake = Mathf.Max(shake, much);

        /// <summary>low, high: how far up and down it may be turned. by itself: where it looks if nobody does that.</summary>
        public void Show(Game g, Vector3 at, float distance, float itself, float low, float high, float haste, float now, float dt)
        {
            if (fresh) { focus = at; far = distance; down = want = itself; fresh = false; }
            float k = 1f - Mathf.Exp(-haste * dt);
            focus = Vector3.Lerp(focus, at, k);
            far = Mathf.Lerp(far, distance, 1f - Mathf.Exp(-3.5f * dt));
            want = Mathf.Lerp(want, itself, 1f - Mathf.Exp(-2.5f * dt));
            if (!hands) down = Mathf.Lerp(down, want, 1f - Mathf.Exp(-5f * dt));
            down = Mathf.Clamp(down, low, high);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            var turn = Quaternion.Euler(down, 90f - Yaw, 0f);
            var back = turn * Vector3.back;
            // Not into a lander, and not under the sheet
            float free = far;
            for (float d = 1f; d < far; d += 0.3f)
            {
                var spot = focus + back * d;
                bool shut = false;
                foreach (var p in g.P)
                {
                    if (!p.Landed || p.Split && spot.y > Luna.At(p.Site) + 3.2f) continue;
                    var off = new Vector2(spot.x, spot.z) - p.Site;
                    var own = new Vector2(focus.x, focus.z) - p.Site;
                    if (off.sqrMagnitude < 7.3f && own.sqrMagnitude > 7.3f && spot.y < Luna.At(p.Site) + 6.6f) shut = true;
                }
                if (!shut) continue;
                free = Mathf.Max(2.2f, d - 0.4f);
                break;
            }
            // In at once, and out again slowly
            near = Mathf.Min(free, near + 5f * dt); free = Mathf.Min(free, near);
            if (near >= far) near = 99f;
            var eye = focus + back * free;
            eye.y = Mathf.Max(eye.y, Luna.At(eye) + 0.55f);
            eye += turn * new Vector3(Mathf.Sin(now * 71f), Mathf.Sin(now * 83f + 1f), 0f) * (0.16f * shake * shake);
            World.transform.localPosition = eye;
            World.transform.localRotation = turn;
        }

        /// <summary>Where something is on the HUD (1080 high). z below 0: it is behind us.</summary>
        public Vector3 Spot(Vector3 at)
        {
            var v = World.WorldToViewportPoint(at);
            return new Vector3(v.x * UI.W, (1f - v.y) * 1080f, v.z);
        }
    }
}
