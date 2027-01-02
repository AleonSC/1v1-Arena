using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>One player's eye: low behind the bike, further back while it's in the air, and always this side of the wall.</summary>
    public sealed class BmxCamera
    {
        readonly int player;
        readonly BmxPage page;
        Vector3 back, eye, look;
        float yaw, wide = 62f, intro, far = 4.6f, high = 1.9f, tour, hurt, lap;
        bool placed;

        public readonly Camera Camera;

        public BmxCamera(Transform parent, BmxStage stage, int player)
        {
            this.player = player;
            var go = new GameObject("Camera " + (player + 1));
            go.transform.SetParent(parent, false);
            Camera = go.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = BmxLook.Paper;
            Camera.cullingMask = 0; Camera.allowHDR = Camera.allowMSAA = false; // the page draws all of it
            Camera.nearClipPlane = 0.1f; Camera.farClipPlane = 700f;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            page = Camera.gameObject.AddComponent<BmxPage>();
            page.Stage = stage;
        }

        public void Reset() { placed = false; intro = lap = 0f; }

        static float Ease(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        /// <summary>stage: 0 while the rules are read, 1 once it is about to begin, 2 once it has.</summary>
        public void Draw(in Rider r, Vector3 at, int stage, bool won, float dt)
        {
            float aspect = Mathf.Max(0.3f, Camera.aspect);
            if (stage == 0)
            {
                // Round the park, over the deck
                tour += dt * 7f;
                float a = (tour + player * 180f) * Mathf.Deg2Rad;
                eye = new Vector3(Mathf.Sin(a) * 27f, 8.5f, Mathf.Cos(a) * 18f); look = new Vector3(0f, 0.6f, 0f);
                placed = false; intro = 0f;
                page.Rush = page.Hurt = 0f;
                Set(58f, aspect);
                return;
            }
            var level = new Vector3(r.Vel.x, 0f, r.Vel.z);
            bool up = r.State == State.Air && r.Wall;
            // Off the wall it keeps looking at the wall until they're nearly down again
            float want = up ? Mathf.Atan2(r.FromUp.x, r.FromUp.z) * Mathf.Rad2Deg + 180f : level.magnitude > 1.5f ? Mathf.Atan2(level.x, level.z) * Mathf.Rad2Deg : r.State == State.Down ? yaw : r.Yaw;
            if (!placed) yaw = want;
            yaw += Mathf.DeltaAngle(yaw, want) * Ease(r.State == State.Air ? 3f : r.State == State.Down ? 0f : 4.4f, dt);
            float over = Mathf.Max(0f, at.y - Park.Height(at)), speed = Mathf.Clamp01(r.Vel.magnitude / 14f);
            far = Mathf.Lerp(far, r.State == State.Air ? 5.4f + Mathf.Min(2.4f, over * 0.42f) : 4.5f + speed * 0.7f, Ease(4f, dt));
            high = Mathf.Lerp(high, r.State == State.Air ? r.Wall ? Mathf.Lerp(1.4f, 1.9f, Mathf.Clamp01(over / 4f)) : Mathf.Lerp(1.2f, 0.4f, Mathf.Clamp01(over / 4f)) : 1.75f, Ease(5f, dt));

            float round = 0f;
            if (stage == 1) { intro = 0f; round = player == 0 ? 150f : -150f; }
            else if (intro < 1f) { intro = Mathf.MoveTowards(intro, 1f, dt * 1.3f); round = (player == 0 ? 150f : -150f) * (1f - Mathf.SmoothStep(0f, 1f, intro)); }
            if (won) round += lap += 40f * dt; // from behind them, all the way round
            back = Quaternion.AngleAxis(yaw + round, Vector3.up) * Vector3.back;
            var spot = at + back * far + Vector3.up * high;
            // This side of the lip, and over whatever is there
            float inside = Park.Inside(spot.x, spot.z);
            if (inside < 0.6f) { spot += Park.In(spot.x, spot.z) * (0.6f - inside); }
            spot.y = Mathf.Max(spot.y, Park.Height(spot) + 1.15f);
            eye = placed ? Vector3.Lerp(eye, spot, Ease(11f, dt)) : spot;
            eye.y = Mathf.Max(eye.y, Park.Height(eye) + 0.7f);
            var aim = at + Vector3.up * 0.85f - back * (r.State == State.Air ? 0.2f : 1.4f) + Vector3.down * (r.State == State.Air && r.Wall ? Mathf.Min(1.5f, over * 0.3f) : 0f);
            look = placed ? Vector3.Lerp(look, aim, Ease(18f, dt)) : aim;
            wide = Mathf.Lerp(wide, 58f + 11f * speed, Ease(3f, dt));
            hurt = Mathf.MoveTowards(hurt, 0f, dt * 1.1f);
            placed = true;
            page.Rush = Mathf.Clamp01((speed - 0.70f) * 5f);
            page.Hurt = hurt;
            Set(wide, aspect);
        }

        void Set(float fov, float aspect)
        {
            Camera.transform.localPosition = eye;
            Camera.transform.localRotation = Quaternion.LookRotation(look - eye);
            float shape = aspect < 1.25f ? Mathf.Min(1.3f, 1.25f / aspect) : 1f; // a narrow window sees as much to the sides, or nearly
            Camera.fieldOfView = Mathf.Min(100f, 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * shape) * Mathf.Rad2Deg);
        }

        /// <summary>The red pen.</summary>
        public void Hurt() => hurt = 1f;
        public void Shake(float much) => Fx.Shake(Camera, much);
    }
}
