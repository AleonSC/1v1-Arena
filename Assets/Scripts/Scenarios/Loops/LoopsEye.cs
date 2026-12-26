using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>What one player sees: themselves, over the shoulder. It stays inside the ship.</summary>
    public sealed class LoopsEye
    {
        const float Behind = 3.15f, Beside = 0.52f, High = 1.52f;
        readonly int who;
        readonly LoopsPaper paper;
        readonly PostFx post;
        float far = Behind, shake, white, yaw, pitch;
        Vector3 pivot;
        bool placed;

        public readonly Camera Camera;

        public LoopsEye(Transform parent, int who)
        {
            this.who = who;
            Camera = New(parent, "Camera " + (who + 1), out paper);
            post = Camera.GetComponent<PostFx>();
            Camera.cullingMask &= ~(1 << Make.PrivateLayer(1 - who));
            Camera.gameObject.AddComponent<PlayerView>().Player = who;
        }

        public static Camera New(Transform parent, string name, out LoopsPaper paper)
        {
            var c = Make.Cam(parent, name, new Color(0.03f, 0.03f, 0.09f));
            c.nearClipPlane = 0.08f;
            c.farClipPlane = 150f;
            c.allowMSAA = false; // the paint would be taken off it again
            c.GetComponent<PostFx>().Set(0.55f, 0.78f, 0.12f, 1.06f, 0.06f);
            c.gameObject.AddComponent<LoopsPaint>();
            paper = c.gameObject.AddComponent<LoopsPaper>(); // comes after PostFx
            return c;
        }

        public void Jump() { placed = false; shake = white = 0f; }
        public void Shake(float much) => shake = Mathf.Max(shake, much);
        public void Flash(float much) => white = Mathf.Max(white, much);

        /// <summary>How far back one can go from a spot before a wall is in the way.</summary>
        static float Room(Vector3 from, Vector3 way, float want, in Aboard a)
        {
            const float skin = 0.22f;
            float room = want;
            void Plane(float along, float at, float limit) { if (along > 1e-4f) room = Mathf.Min(room, (limit - at) / along); }
            // Floor, ceiling, and the walls, which lean outwards up to the middle and inwards above it
            Plane(-way.y, -from.y, -0.30f);
            Plane(way.y, from.y, 3.45f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * from.x, dx = s * way.x;
                Plane(dx - way.y * 0.465f, x - from.y * 0.465f, 3.2f - skin);
                Plane(dx + way.y * 0.739f, x + from.y * 0.739f, 5.271f - skin * 1.24f);
            }
            Plane(-way.z, -from.z, 4.35f);
            // Walls across: through a door that is open, one can look on
            for (int w = 0; w < 3; w++)
            {
                float z = Deck.WallZ(w), side = from.z > z ? 1f : -1f, along = -way.z * side;
                if (along < 1e-4f) continue;
                float near = (Mathf.Abs(from.z - z) - Deck.WallHalf - skin) / along, past = (Mathf.Abs(from.z - z) + Deck.WallHalf) / along;
                if (near > room) continue;
                bool Through(float k) { Vector3 p = from + way * Mathf.Max(0f, k); float off = Mathf.Abs(Mathf.Abs(p.x) - Mathf.Abs(Deck.DoorX(w, 0))); return off < Deck.HalfDoor(w) - 0.16f && p.y < 2.2f; }
                bool open = a.Open(Deck.Station(Deck.Opens(w), Deck.Side(from.x))) > 0.75f && w < 2;
                if (open && Through(near) && Through(Mathf.Min(past, room))) continue;
                room = Mathf.Min(room, Mathf.Max(0.35f, near));
            }
            return Mathf.Max(0.35f, room);
        }

        /// <summary>back: how fast the film runs backwards, 0 to 1.</summary>
        public void Draw(in Moment m, LoopsBody body, in Aboard a, float yawTo, float pitchTo, float back, float floats, float time, float dt)
        {
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f); white = Mathf.MoveTowards(white, 0f, dt * 1.6f);
            float follow = back > 0f ? 1f - Mathf.Exp(-dt * 9f) : 1f;
            yaw = placed ? Mathf.LerpAngle(yaw, yawTo, follow) : yawTo;
            pitch = pitchTo;
            Vector3 root = body.Root;
            float y = High + (m.Act == Act.Fall ? Mathf.Max(-1.5f, root.y * 0.55f) : 0f) + floats * 0.3f - (m.Act == Act.Down ? 0.45f * Mathf.Sin(Mathf.Clamp01(m.Since / Rules.Down) * Mathf.PI) : 0f);
            Vector3 want = new Vector3(root.x, y, Mathf.Min(root.z, Deck.EndZ - 1.1f)); // it doesn't climb into the pod with them
            // Up and down it follows slowly, and along the floor at once
            pivot = placed && (want - pivot).sqrMagnitude < 9f ? new Vector3(want.x, Mathf.Lerp(pivot.y, want.y, 1f - Mathf.Exp(-dt * 9f)), want.z) : want;

            var q = Quaternion.Euler(-pitch, yaw, 0f);
            Vector3 right = q * Vector3.right;
            // A step to the side, unless there's a wall
            float aside = Mathf.Min(Beside, Mathf.Max(0f, Room(pivot, right, Beside + 0.25f, a) - 0.25f));
            Vector3 from = pivot + right * aside;
            float want_ = Behind + 0.9f * back, room = Room(from, q * Vector3.back, want_, a);
            far = !placed || room < far ? room : Mathf.MoveTowards(far, room, dt * 3.5f);
            placed = true;
            Vector3 at = from + q * Vector3.back * far + Vector3.up * (0.10f * (1f - far / Behind));
            float N(float seed, float fast) => Mathf.PerlinNoise(seed + who * 31f, time * fast) * 2f - 1f;
            float s = shake * shake;
            Camera.transform.SetPositionAndRotation(at, q * Quaternion.Euler(s * 3f * N(1f, 17f) + 0.25f * N(4f, 0.4f), s * 3f * N(2f, 17f) + 0.25f * N(5f, 0.4f), s * 3f * N(3f, 14f) + floats * 4f * N(6f, 0.5f) + 5f * back * N(7f, 1.5f)));
            Camera.fieldOfView = (Camera.aspect < 1.25f ? 66f : 60f) + 12f * back;
            paper.Back = back; paper.White = white; paper.Dark = 0f; paper.Shake = Mathf.Max(back * 0.6f, s);
            post.Rush = 0.55f * back;
        }
    }

    /// <summary>The camera for the end, on the whole screen: the pod leaves, and then back to whoever is still there.</summary>
    public sealed class LoopsTour
    {
        /// <summary>When it cuts from the player to the outside, and from there to the bunks.</summary>
        public const float First = 0.9f, Second = 4.3f;
        public readonly Camera Camera;
        readonly LoopsPaper paper;

        public LoopsTour(Transform parent)
        {
            Camera = LoopsEye.New(parent, "The end", out paper);
            Camera.depth = 5f;
            Camera.enabled = false;
        }

        public void Jump() => Camera.enabled = false;

        public void Draw(Voyage v, Vector3 pod, float time, float dt)
        {
            bool on = v.Over && v.Since > First;
            if (Camera.enabled != on) Camera.enabled = on;
            if (!on) return;
            float s = v.Since, open;
            Vector3 at, to;
            bool away = v.Escaped && s < Second;
            if (away)
            {
                float k = (s - First) / (Second - First);
                Vector3 nose = LoopsShip.Outside + new Vector3(0f, 0f, Deck.EndZ * 0.36f);
                at = nose + new Vector3(-7.5f - 1.5f * k, 1.7f + 0.8f * k, 7.5f + 3f * k);
                to = Vector3.Lerp(nose + new Vector3(0f, 0.1f, -1.5f), pod, Mathf.Clamp01(0.25f + 1.1f * k));
                open = 46f;
            }
            else
            {
                float k = Mathf.Clamp01((s - (v.Escaped ? Second : First)) / 4f);
                at = new Vector3(0.35f - 0.5f * k, 1.55f + 0.20f * k, 4.6f + 0.9f * k);
                to = new Vector3(0f, 1.02f, -1.5f);
                open = 50f;
            }
            if (Camera.aspect < 1.25f) open *= 1.3f;
            Camera.fieldOfView = Mathf.Min(85f, open);
            Camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at) * Quaternion.Euler(0.4f * Mathf.Sin(time * 0.9f), 0.4f * Mathf.Sin(time * 0.7f), 0.8f * Mathf.Sin(time * 0.5f)));
            float cut = Mathf.Min(s - First, v.Escaped ? Mathf.Abs(s - Second) : 9f), end = v.Escaped ? Rules.Finale : Rules.Finale * 0.6f;
            paper.White = Mathf.Clamp01(1f - cut * 6f);
            paper.Dark = Mathf.Clamp01((s - end + 0.7f) * 0.8f);
            paper.Shake = away ? 0.35f * Mathf.Clamp01(1.4f - (s - First)) : 0f;
        }
    }
}
