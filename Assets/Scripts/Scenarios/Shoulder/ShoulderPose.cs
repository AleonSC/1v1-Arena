using System.Collections.Generic;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>
    /// How one of the two stands, sits, hangs and hits: a body, a head, and hands and feet without arms and legs between them. Where hips,
    /// chest and head are is what the game itself counts with (Fighter.Body), so whoever aims at what they see hits it.
    /// </summary>
    public sealed class ShoulderPose
    {
        static readonly int own = Shader.PropertyToID("_Own"), hotId = Shader.PropertyToID("_Hot"), bendA = Shader.PropertyToID("_BendA"), bendB = Shader.PropertyToID("_BendB"), bendC = Shader.PropertyToID("_BendC");
        static readonly string[] arms = { "shotgun", "pistol", "bat", "silenced", "knife", null };
        static readonly Vector3[] muzzles = { new Vector3(0f, 0.062f, 0.72f), new Vector3(0f, 0.062f, 0.142f), default, new Vector3(0f, 0.062f, 0.326f) };
        /// <summary>The middle of the steering wheel, how large it is, and which way it faces.</summary>
        public static readonly Vector3 Wheel = new Vector3(-0.55f, 2.10f, 0.90f), Tilt = new Vector3(0f, 0.6f, -0.8f);
        public const float Rim = 0.225f;

        struct Limb { public Vector3 At, Rel; public Quaternion Turn; public bool On; }
        /// <summary>A hand or foot that holds on to one spot until that is too far away, and then takes the next one.</summary>
        struct Plant { public Vector3 From, To; public float T; public bool On; }

        readonly int look;
        readonly Transform root;
        readonly MeshRenderer body, head;
        readonly Transform[] limbs = new Transform[4];
        readonly Limb[] limb = new Limb[4];
        readonly Plant[] plant = new Plant[4];
        readonly Dictionary<string, Transform> held = new Dictionary<string, Transform>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3 spine, neck;
        readonly Mesh coat;
        readonly Vector3[] coatAt, coatNormals;
        float turn, dead, fired = 9f, kick, swing = 9f, walked, flinch, hot, throwing = 9f;
        Vector3 flinchWay, fell;
        Arm swung;
        int fist;
        bool on;

        /// <summary>Where a bullet of theirs seems to leave the gun, and where their head is.</summary>
        public Vector3 Muzzle { get; private set; }
        public Vector3 HeadAt { get; private set; }

        public ShoulderPose(Transform parent, Material world, bool drives)
        {
            look = drives ? 0 : 1;
            string who = drives ? "hero." : "villain.";
            root = new GameObject(drives ? "Driver" : "Assassin").transform;
            root.SetParent(parent, false);
            MeshRenderer Part(string name) => ShoulderLook.Put(root, name, ShoulderLook.Piece(name).Mesh, world);
            body = Part(who + "body"); head = Part(who + "head");
            var names = new[] { "handL", "handR", "footL", "footR" };
            for (int i = 0; i < 4; i++) limbs[i] = Part(who + names[i]).transform;
            foreach (string s in drives ? new[] { "shotgun", "pistol", "bat", "clipboard", "bandage" } : new[] { "silenced", "knife", "bandage", "canister", "charge" }) { held[s] = Part(s).transform; held[s].gameObject.SetActive(false); }
            spine = ShoulderLook.Joint(look, ShoulderLook.Spine); neck = ShoulderLook.Joint(look, ShoulderLook.Head);
            if (drives) return;
            coat = new Mesh { name = "Coat", hideFlags = HideFlags.DontSave };
            coat.MarkDynamic();
            coatAt = new Vector3[Tails * Wide * Long]; coatNormals = new Vector3[coatAt.Length];
            var colors = new Color32[coatAt.Length]; var how = new Vector4[coatAt.Length]; var triangles = new List<int>();
            for (int i = 0; i < coatAt.Length; i++) { colors[i] = new Color32(23, 24, 28, 200); how[i] = new Vector4(0.72f, 0f, 0f, 0.1f); }
            for (int t = 0; t < Tails; t++) for (int v = 0; v + 1 < Long; v++) for (int u = 0; u + 1 < Wide; u++) { int i = (t * Long + v) * Wide + u; triangles.AddRange(new[] { i, i + Wide, i + 1, i + 1, i + Wide, i + Wide + 1 }); }
            coat.SetVertices(coatAt); coat.SetNormals(coatNormals); coat.SetColors(colors); coat.SetUVs(0, how); coat.SetTriangles(triangles.ToArray(), 0);
            coat.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            ShoulderLook.Put(root, "Coat", coat, world);
        }

        public void Destroy() { if (coat != null) Object.Destroy(coat); }
        public void Reset() { on = false; dead = 0f; fired = swing = throwing = 9f; kick = flinch = hot = walked = 0f; for (int i = 0; i < 4; i++) { limb[i].On = false; plant[i].On = false; } }

        public void Shot() { fired = 0f; kick = 1f; }
        public void Swing(Arm arm, int which) { swing = 0f; swung = arm; fist = which; }
        public void Hurt(Vector3 way) { flinch = 1f; flinchWay = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.back; hot = 1f; }
        public void Throw() => throwing = 0f;

        // ---------------------------------------------------------------- small things

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static Quaternion Facing(Vector3 ahead, Vector3 up) { up.Normalize(); ahead -= up * Vector3.Dot(ahead, up); return Quaternion.LookRotation(ahead.sqrMagnitude < 1e-4f ? Vector3.Cross(Vector3.right, up) : ahead, up); }

        void Go(int i, Vector3 at, Vector3 along, Vector3 up, Vector3 anchor, float quick, float dt)
        {
            var q = Quaternion.LookRotation(along, up);
            ref var l = ref limb[i];
            if (!l.On) { l.On = true; l.Rel = at - anchor; l.Turn = q; }
            float k = 1f - Mathf.Exp(-quick * dt);
            l.Rel = Vector3.Lerp(l.Rel, at - anchor, k); l.Turn = Quaternion.Slerp(l.Turn, q, k);
            l.At = anchor + l.Rel;
            limbs[i].localPosition = l.At; limbs[i].localRotation = l.Turn;
        }

        Vector3 Hold(int i, Vector3 want, Vector3 speed, Vector3 out_, float reach, float dt)
        {
            ref var p = ref plant[i];
            if (!p.On || (p.To - want).sqrMagnitude > 1.7f) { p.On = true; p.From = p.To = want; p.T = 1f; }
            if (p.T < 1f)
            {
                p.T = Mathf.Min(1f, p.T + dt / 0.17f);
                return Vector3.Lerp(p.From, p.To, Ease(p.T)) + out_ * (Mathf.Sin(p.T * Mathf.PI) * 0.09f);
            }
            int busy = 0;
            foreach (var other in plant) if (other.On && other.T < 1f) busy++;
            if (busy < 2 && (p.To - want).sqrMagnitude > reach * reach) { p.From = p.To; p.To = want + speed * 0.16f; p.T = 0f; }
            return p.To;
        }

        // ---------------------------------------------------------------- a picture

        /// <param name="eyes">These are the eyes that look: only the hands are to be seen.</param>
        /// <param name="steer">How far the steering wheel is turned, in degrees.</param>
        public void Draw(Fighter p, Match g, bool eyes, bool show, float yaw, float pitch, float steer, float dt, float clock)
        {
            fired += dt; swing += dt; throwing += dt;
            kick = Mathf.Max(0f, kick - dt * 6f); flinch = Mathf.Max(0f, flinch - dt * 4f); hot = Mathf.Max(0f, hot - dt * 7f);
            dead = p.Dead ? dead + dt : 0f;

            p.Body(out var hips, out var chest, out var skull);
            Vector3 aim = Fighter.Look(yaw, pitch), flat = Fighter.Look(yaw, 0f), way = Vector3.up;
            if (p.Place == Place.Truck) Truck.Spot(p.Z, p.S, out way);
            float side = p.Place == Place.Truck ? Mathf.Clamp01(Mathf.Abs(way.x)) : 0f, lie = p.Place == Place.Truck ? Mathf.Clamp01(-p.Lean.y) * Mathf.Clamp01(way.y) : 0f, wind = Mathf.Clamp01(g.Speed / Rules.Top);
            int window = p.Window;
            bool hangs = side > 0.5f;

            // ---- which way they face
            Vector3 face = flat;
            if (p.Place == Place.Seat) face = Fighter.Look(Mathf.Clamp(yaw * 0.45f, -46f, 46f), 0f);
            else if (hangs)
            {
                var into = new Vector3(-Mathf.Sign(way.x), 0f, 0f);
                face = window >= 0 ? into + Vector3.back * 0.25f : Vector3.forward * 0.94f + into * 0.35f + flat * 0.9f;
                float off = Vector3.Dot(face, into);
                if (off < 0.15f) face += into * (0.15f - off);
            }
            else if (lie > 0.5f) face = Vector3.Lerp(flat, Vector3.forward, 0.9f);
            float to = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
            if (!on) { turn = to; on = true; }
            turn = Mathf.LerpAngle(turn, to, 1f - Mathf.Exp(-(p.Place == Place.Foot ? 26f : 11f) * dt));
            face = Fighter.Look(turn, 0f);

            // ---- the back
            Vector3 up = skull - hips, belly = Vector3.Lerp(face, Vector3.down, lie);
            float length = up.magnitude;
            up = length > 0.01f ? up / length : Vector3.up;
            if (p.Place == Place.Foot && length < 0.70f && !p.Dead)
            {
                float a = Mathf.Min(1.05f, Mathf.Acos(Mathf.Clamp01(length / 0.70f)));
                up = Vector3.up * Mathf.Cos(a) + face * Mathf.Sin(a); hips -= face * (Mathf.Sin(a) * 0.36f);
            }
            if (p.Place == Place.Foot && !p.Dead) up = (up + Vector3.ClampMagnitude(new Vector3(p.Speed.x, 0f, p.Speed.z), 6f) * 0.028f).normalized;
            up = (up + flinchWay * (flinch * flinch * 0.22f)).normalized;
            var low = p.Place == Place.Truck && lie < 0.5f ? Vector3.Lerp(Vector3.up, up, hangs ? 0.7f : 0.45f) : p.Place == Place.Foot ? Vector3.Lerp(Vector3.up, up, 0.35f) : up;
            if (p.Dead) Fall(p, ref hips, ref up, ref belly, ref low, face, way, hangs, wind);
            Quaternion h = Facing(belly, low), c = Facing(belly, up);
            if (p.Place == Place.Foot && p.Roll > 0f && !p.Dead)
            {
                var go = new Vector3(p.Speed.x, 0f, p.Speed.z);
                var spin = Quaternion.AngleAxis((1f - p.Roll / Rules.RollFor) * 360f, go.sqrMagnitude > 0.1f ? Vector3.Cross(Vector3.up, go.normalized) : Vector3.right);
                hips = p.At + V(0f, 0.42f, 0f) + spin * V(0f, -0.16f, 0f); h = spin * h; c = spin * c;
            }
            var bend = Quaternion.Inverse(h) * c;
            body.transform.localPosition = hips; body.transform.localRotation = h;
            block.Clear();
            block.SetVector(own, new Vector4(1f, 1f, 1f, 0f)); block.SetVector(hotId, new Vector4(0.5f, 0.03f, 0.02f, 0f) * (hot * hot));
            Vector3 x = bend * Vector3.right, y = bend * Vector3.up, z = bend * Vector3.forward, still = spine - bend * spine;
            block.SetVector(bendA, new Vector4(x.x, y.x, z.x, still.x)); block.SetVector(bendB, new Vector4(x.y, y.y, z.y, still.y)); block.SetVector(bendC, new Vector4(x.z, y.z, z.z, still.z));
            body.SetPropertyBlock(block);
            Vector3 Back(Vector3 v) => hips + h * (spine + bend * (v - spine));

            // ---- the head
            head.transform.localPosition = Back(neck);
            var see = p.Dead ? c * V(0.25f, -0.2f, 1f) : aim;
            float off_ = Vector3.Angle(see, c * Vector3.forward);
            if (off_ > 72f) see = Vector3.Slerp(c * Vector3.forward, see, 72f / off_);
            head.transform.localRotation = Facing(see, Vector3.Lerp(c * Vector3.up, Vector3.up, 0.35f));
            block.SetVector(bendA, V(1f, 0f, 0f)); block.SetVector(bendB, V(0f, 1f, 0f)); block.SetVector(bendC, V(0f, 0f, 1f));
            head.SetPropertyBlock(block);
            HeadAt = head.transform.localPosition + Vector3.up * 0.12f;

            foreach (var thing in held) if (thing.Value.gameObject.activeSelf) thing.Value.gameObject.SetActive(false);
            Feet(p, hips, h, face, way, hangs, lie, dt);
            Hands(p, g, eyes, hips, c, aim, face, way, hangs, lie, window, yaw, pitch, steer, dt, clock);
            if (coat != null) Tail(hips, h, wind, clock, p);

            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (body.enabled == eyes) { body.enabled = head.enabled = !eyes; limbs[2].gameObject.SetActive(!eyes); limbs[3].gameObject.SetActive(!eyes); }
        }

        void Fall(Fighter p, ref Vector3 hips, ref Vector3 up, ref Vector3 belly, ref Vector3 low, Vector3 face, Vector3 way, bool hangs, float wind)
        {
            float f = Ease(dead / 0.6f), t = dead;
            if (p.Place == Place.Seat) { up = low = (Vector3.up + Vector3.forward * (0.75f * f) + Vector3.left * (0.25f * f)).normalized; return; }
            if (p.Place == Place.Truck && hangs)
            {
                // They let go
                hips += new Vector3(way.x * Mathf.Min(t, 0.8f) * 1.8f, 0f, -wind * 26f * t * Mathf.Min(1f, t * 1.4f));
                hips.y = Mathf.Max(0.16f, hips.y - 4.9f * t * t);
                var spin = Quaternion.Euler(-200f * Mathf.Min(t, 1.2f), 60f * t, 0f);
                up = low = spin * Vector3.up; belly = spin * face;
                return;
            }
            var ground = p.Place == Place.Truck ? new Vector3(p.S, Truck.Tall(p.Z), p.Z) : p.At;
            hips = Vector3.Lerp(p.Place == Place.Truck ? ground + Vector3.up * 0.42f : ground + Vector3.up * 0.92f, ground + V(0f, 0.15f, 0f) - face * 0.25f, f);
            up = low = Vector3.Slerp(Vector3.up, (-face + Vector3.up * 0.06f).normalized, f); belly = Vector3.Slerp(face, Vector3.up, f);
        }

        // ---------------------------------------------------------------- feet

        void Feet(Fighter p, Vector3 hips, Quaternion h, Vector3 face, Vector3 way, bool hangs, float lie, float dt)
        {
            Vector3 right = Vector3.Cross(Vector3.up, face);
            for (int i = 2; i < 4; i++)
            {
                float s = i == 2 ? -1f : 1f;
                if (p.Dead) { Go(i, hips + h * V(s * 0.16f, -0.82f, 0.02f), h * V(s * 0.4f, -0.3f, 1f), h * V(0f, 1f, 0.6f), hips, 14f, dt); continue; }
                if (p.Place == Place.Seat) { Go(i, V(-0.55f + s * 0.13f, 1.36f, 0.86f), V(s * 0.1f, 0.35f, 1f), Vector3.up, hips, 20f, dt); continue; }
                if (p.Place == Place.Truck)
                {
                    var speed = V(0f, 0f, p.Pace.y);
                    if (hangs)
                    {
                        float o = Mathf.Sign(way.x);
                        var want = V(o * (Truck.Wide(p.Z) + 0.16f), hips.y - (i == 2 ? 0.86f : 0.72f), hips.z + (i == 2 ? -0.32f : 0.12f));
                        Go(i, Hold(i, want, speed, way, 0.22f, dt), V(-o * 0.3f, 0.3f, 0.9f), V(o, 0.35f, -0.1f), hips, 26f, dt);
                    }
                    else if (lie > 0.5f) Go(i, hips + V(s * 0.15f, -0.06f, -0.86f), V(s * 0.25f, -0.35f, -1f), Vector3.up + Vector3.back * 0.3f, hips, 14f, dt);
                    else
                    {
                        var want = hips + right * (s * 0.17f) + face * (s * 0.17f - 0.02f);
                        want.y = Truck.Tall(want.z) + 0.085f; want.x = Mathf.Clamp(want.x, -Truck.Wide(p.Z), Truck.Wide(p.Z));
                        Go(i, Hold(i, want, V(p.Pace.x, 0f, p.Pace.y), Vector3.up, 0.20f, dt), face + right * (s * 0.25f), Vector3.up, hips, 26f, dt);
                    }
                    continue;
                }
                // On the road
                plant[i].On = false;
                var go = new Vector3(p.Speed.x, 0f, p.Speed.z);
                float fast = go.magnitude, cycle = Mathf.Lerp(1.05f, 2.1f, fast / 5.6f);
                if (i == 2) walked = Mathf.Repeat(walked + fast * dt / cycle, 1f);
                if (p.Roll > 0f) { Go(i, hips + h * V(s * 0.12f, -0.34f, 0.24f), h * Vector3.forward, h * Vector3.up, hips, 30f, dt); continue; }
                float u = Mathf.Repeat(walked + (i == 2 ? 0f : 0.5f), 1f), a = cycle * 0.25f, k = Mathf.Clamp01(fast / 1.2f), step = u < 0.5f ? Mathf.Lerp(a, -a, u * 2f) : Mathf.Lerp(-a, a, Ease(u * 2f - 1f)), lift = u < 0.5f ? 0f : Mathf.Sin((u * 2f - 1f) * Mathf.PI) * Mathf.Lerp(0.08f, 0.24f, fast / 5.6f);
                var stand = p.At + right * (s * (p.Crouched ? 0.17f : 0.13f)) + face * (-s * 0.13f);
                var at = Vector3.Lerp(stand, p.At + right * (s * 0.10f) + (fast > 0.01f ? go / fast : face) * step, k) + Vector3.up * (0.09f + lift * k);
                var toe = Vector3.Lerp(face + right * (s * 0.3f), fast > 0.01f && Vector3.Dot(go, face) > 0f ? face + go / fast * 0.5f : face, k);
                float heel = u >= 0.5f ? Mathf.Sin((u * 2f - 1f) * Mathf.PI) * 0.8f * k : 0f;
                Go(i, at, toe.normalized + Vector3.down * heel, Vector3.up, p.At, 40f, dt);
            }
        }

        // ---------------------------------------------------------------- hands

        Transform Use(string name, int hand, bool fistful = false)
        {
            var t = held[name];
            t.gameObject.SetActive(true);
            t.localPosition = limb[hand].At;
            t.localRotation = fistful ? limb[hand].Turn * Quaternion.LookRotation(Vector3.up, Vector3.back) : limb[hand].Turn;
            return t;
        }

        void Hands(Fighter p, Match g, bool eyes, Vector3 hips, Quaternion c, Vector3 aim, Vector3 face, Vector3 way, bool hangs, float lie, int window, float yaw, float pitch, float steer, float dt, float clock)
        {
            var arm = p.Arm;
            Quaternion q = Quaternion.Euler(-pitch, yaw, 0f);
            bool seat = p.Place == Place.Seat, truck = p.Place == Place.Truck, gun = Rules.Shoots(arm), drives = p.Drives;
            // What they aim from: just before the eyes that look, or the shoulders
            p.Body(out _, out var chest, out var skull);
            Vector3 from = eyes ? skull : seat ? skull + q * V(0f, 0.02f, 0.02f) : window == Truck.Shield && truck && p.OnRoof ? p.Muzzle : chest + q * V(0f, 0.16f, 0f);
            if (p.Place == Place.Foot && p.Crouched) from += face * 0.2f;
            Vector3 At(float x, float y, float z) => from + q * V(x, y, z);
            Vector3 Way(float x, float y, float z) => q * V(x, y, z);

            if (p.Dead)
            {
                for (int i = 0; i < 2; i++) Go(i, hips + c * V(i == 0 ? -0.55f : 0.5f, i == 0 ? 0.35f : 0.05f, 0.02f), c * V(i == 0 ? -1f : 1f, 0.2f, 0.1f), c * V(0f, 0.4f, 1f), hips, 9f, dt);
                return;
            }

            var gunHand = drives || !hangs || p.S > 0f || window >= 0 ? 1 : 0;
            int free = 1 - gunHand;
            float m = gunHand == 1 ? 1f : -1f;

            // ---- the hand that holds on, or drives, or steadies the gun
            bool wheel = seat && (Mathf.Abs(yaw) < 115f || p.Healing > 0f);
            void OnWheel(int i)
            {
                float a = ((i == 0 ? 152f : 28f) - steer) * Mathf.Deg2Rad; var rise = Vector3.Cross(Vector3.right, Tilt); if (rise.y < 0f) rise = -rise;
                Vector3 outer = Vector3.right * Mathf.Cos(a) + rise * Mathf.Sin(a), round = (rise * Mathf.Cos(a) - Vector3.right * Mathf.Sin(a)) * (i == 1 ? 1f : -1f);
                Go(i, Wheel + outer * Rim, -Tilt * 0.75f - outer * 0.12f, round, Vector3.zero, 22f, dt);
            }
            void Grip(int i)
            {
                float s = i == 1 ? 1f : -1f, high = Truck.Tall(p.Z), broad = Truck.Wide(p.Z);
                var right = Vector3.Cross(Vector3.up, face);
                if (hangs)
                {
                    float o = Mathf.Sign(way.x), z = hips.z + 0.28f + right.z * s * 0.28f;
                    var want = V(o * (Truck.Wide(z) + 0.07f), Mathf.Min(Truck.Tall(z) + 0.03f, chest.y + 0.92f), z);
                    Go(i, Hold(i, want, V(0f, 0f, p.Pace.y), way, 0.24f, dt), V(-o, -0.25f, 0.3f), V(0f, 1f, 0.3f), hips, 30f, dt);
                }
                else
                {
                    var want = chest + right * (s * 0.27f) + face * (lie > 0.5f ? 0.5f : 0.34f);
                    want.x = Mathf.Clamp(want.x, -broad, broad); want.z = Mathf.Min(want.z, 1.5f); want.y = Truck.Tall(want.z) + 0.045f;
                    Go(i, Hold(i, want, V(p.Pace.x, 0f, p.Pace.y), Vector3.up, 0.26f, dt), face + Vector3.down * 0.15f, right * -s + Vector3.up * 0.2f, hips, 30f, dt);
                }
            }

            bool busy = false;
            if (p.Healing > 0f)
            {
                float a = clock * 9f;
                var mid = eyes ? At(-0.02f, -0.20f, 0.36f) : chest + c * V(-0.06f, -0.08f, 0.30f);
                var turned = eyes ? q : c;
                Go(0, mid + turned * V(-0.10f, 0f, 0f), turned * V(0.9f, 0.2f, 0.4f), turned * V(0f, 1f, 0f), hips, 16f, dt);
                Go(1, mid + turned * V(0.05f + Mathf.Cos(a) * 0.02f, Mathf.Cos(a) * 0.075f, Mathf.Sin(a) * 0.075f), turned * V(-0.8f, 0f, 0.4f), turned * V(0.2f, Mathf.Cos(a), Mathf.Sin(a)), hips, 24f, dt);
                Use("bandage", 1);
                Muzzle = from;
                return;
            }
            if (p.Raised > 0f && p.Stun <= 0f)
            {
                float shake = flinch * Mathf.Sin(clock * 70f) * 0.012f;
                if (drives && p.Shield > 0f)
                {
                    Go(0, At(-0.19f, seat ? -0.25f : -0.14f, 0.44f + shake), Way(1f, 0f, 0.12f), Way(0.05f, 1f, -0.12f), eyes ? skull : hips, 26f, dt);
                    Use("clipboard", 0);
                    busy = true; free = -1;
                    if (seat) { OnWheel(1); Muzzle = from; return; }
                }
                else
                {
                    Go(0, At(-0.10f, -0.03f, 0.34f + shake), Way(0.45f, 0.5f, 0.35f), Way(0.2f, 0.7f, -0.7f), hips, 24f, dt); Go(1, At(0.10f, -0.03f, 0.36f + shake), Way(-0.45f, 0.5f, 0.35f), Way(-0.2f, 0.7f, -0.7f), hips, 24f, dt);
                    Muzzle = from;
                    return;
                }
            }

            var striking = swing < Rules.Of(swung).Wind + 0.42f;
            bool aims = fired < 1.1f || p.Held.Fire || p.Held.Guard && !busy, ready = !seat || aims || striking || Mathf.Abs(yaw) > 30f || p.Loading > 0f;
            if (throwing < 0.5f && !drives)
            {
                float t = throwing / 0.5f; int i = free < 0 ? 0 : free;
                Go(i, At(-0.1f, 0.05f, 0.25f + Ease(t * 1.6f) * 0.4f), aim, Vector3.up, hips, 26f, dt);
                if (t < 0.45f && !busy) Use("canister", i);
                busy = true; free = -1;
            }

            // ---- a blow
            if (striking && !Rules.Shoots(swung))
            {
                var b = Rules.Of(swung);
                float wound = Ease(swing / b.Wind), hit = Ease((swing - b.Wind + 0.05f) / 0.11f), back = Ease((swing - b.Wind - 0.16f) / 0.24f);
                Vector3 Along(Vector3 rest, Vector3 wide, Vector3 end) => Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(rest, wide, wound), end, hit), rest, back);
                int i = swung == Arm.Fists ? fist == 0 ? 1 : 0 : gunHand;
                float s = i == 1 ? 1f : -1f;
                Vector3 place, dir;
                if (swung == Arm.Bat) { place = Along(V(0.24f, -0.20f, 0.42f), V(0.40f, 0.05f, 0.10f), V(-0.24f, -0.10f, 0.52f)); dir = Along(V(0.1f, 0.95f, 0.25f), V(0.7f, 0.75f, -0.35f), V(-0.85f, 0.12f, 0.65f)); }
                else if (swung == Arm.Knife) { place = Along(V(0.2f, -0.12f, 0.36f), V(0.26f, 0.16f, 0.12f), V(0.02f, -0.06f, 0.72f)); dir = Along(V(0f, 0.7f, 0.7f), V(-0.2f, 0.8f, 0.5f), V(-0.1f, 0.35f, 1f)); }
                else { place = Along(V(0.16f, -0.12f, 0.32f), V(0.22f, -0.10f, 0.14f), V(0.0f, -0.03f, 0.68f)); dir = V(-0.6f, 0.8f, 0f); }
                place.x *= s; dir.x *= s; dir.Normalize();
                var along = Vector3.forward - dir * dir.z;
                Go(i, from + q * place, q * along, q * dir, eyes ? skull : hips, 60f, dt);
                if (swung != Arm.Fists) Use(arms[(int)swung], i, true);
                if (i == 1 && free == 0 || i == 0 && free < 0) free = 0; else if (i == 0) { free = 1; }
            }
            // ---- what they hold
            else if (ready && gun)
            {
                bool two = arm == Arm.Shotgun || p.Place == Place.Foot;
                float load = p.Loading > 0f ? 1f : 0f, down = aims || seat ? 0f : p.Place == Place.Foot ? 0.45f : 0.12f, far = seat ? 0.42f : arm == Arm.Shotgun ? 0.26f : truck ? 0.36f : 0.5f;
                var place = V(m * (seat ? 0.15f : arm == Arm.Shotgun ? 0.13f : 0.10f), (seat ? -0.15f : -0.05f) - down * 0.30f - load * 0.07f, far - down * 0.12f - kick * 0.05f - load * 0.08f);
                if (arm == Arm.Shotgun && seat) place += V(0.01f, -0.03f, 0.04f);
                var barrel = V(-m * 0.02f, kick * 0.16f - down * 0.9f + load * 0.5f, 1f); var top = V(m * (0.06f + load * 0.75f), 1f, 0f);
                Go(gunHand, from + q * place, q * barrel, q * top, eyes ? skull : hips, eyes ? 44f : 26f, dt);
                var t = Use(arms[(int)arm], gunHand);
                Muzzle = t.localPosition + t.localRotation * muzzles[(int)arm];
                if (free >= 0 && (two || load > 0f) && !(seat && wheel && load == 0f) && !truck)
                {
                    var turned = limb[gunHand].Turn;
                    if (arm == Arm.Shotgun) Go(free, limb[gunHand].At + turned * V(0f, 0.005f, load > 0f ? 0.18f + Mathf.Sin(clock * 14f) * 0.07f : 0.40f), turned * V(0.55f, 0.35f, 0.7f), turned * V(-0.45f, 0.5f, 0.3f), eyes ? skull : hips, 30f, dt);
                    else Go(free, limb[gunHand].At + turned * V(-0.035f * m, load > 0f ? -0.09f + Mathf.Sin(clock * 11f) * 0.035f : -0.02f, 0.02f), turned * V(0.5f * m, 0.1f, 1f), turned * V(-0.35f * m, 1f, 0f), eyes ? skull : hips, 30f, dt);
                    free = -1;
                }
            }
            else if (ready && arm != Arm.Fists)
            {
                var dir = arm == Arm.Bat ? V(0.12f, 0.95f, 0.28f) : V(0f, 0.65f, 0.75f); dir.Normalize();
                Go(gunHand, At(m * 0.22f, seat ? -0.22f : -0.14f, arm == Arm.Bat ? 0.38f : 0.34f), q * (Vector3.forward - dir * dir.z), q * dir, eyes ? skull : hips, 24f, dt);
                Use(arms[(int)arm], gunHand, true);
                Muzzle = limb[gunHand].At;
            }
            else if (seat) { OnWheel(gunHand); Muzzle = from + aim * 0.4f; }
            else if (truck) Grip(gunHand);
            else Go(gunHand, At(m * 0.16f, -0.10f, 0.33f), Way(-m * 0.3f, 0.35f, 1f), Way(-m * 0.5f, 0.8f, 0f), hips, 24f, dt);

            if (free < 0) return;
            if (seat) { if (wheel) OnWheel(free); else Go(free, At(-0.2f, -0.24f, 0.30f), Way(0.2f, 0f, 1f), Way(0.4f, 1f, 0f), eyes ? skull : hips, 20f, dt); }
            else if (truck) Grip(free);
            else Go(free, At(-m * 0.17f, -0.10f, 0.32f), Way(m * 0.3f, 0.35f, 1f), Way(m * 0.5f, 0.8f, 0f), hips, 24f, dt);
        }

        // ---------------------------------------------------------------- the coat

        const int Tails = 2, Wide = 5, Long = 8;

        void Tail(Vector3 hips, Quaternion h, float wind, float clock, Fighter p)
        {
            Vector3 air = Vector3.back * (wind * 1.5f) + Vector3.up * (wind * 0.28f), hang = Vector3.down;
            if (p.Place == Place.Foot) air -= new Vector3(p.Speed.x, 0f, p.Speed.z) * 0.13f;
            float blows = Mathf.Clamp01(air.magnitude);
            for (int t = 0; t < Tails; t++)
            {
                float s = t == 0 ? -1f : 1f;
                Vector3 a = hips + h * V(s * 0.165f, 0.0f, -0.005f), b = hips + h * V(s * 0.012f, 0.0f, -0.125f), across = (b - a) / (Wide - 1);
                var d = (hang + air * 1.1f + h * V(s * 0.12f, -0.2f, -0.12f)).normalized;
                var n = Vector3.Cross(d, across).normalized;
                for (int v = 0; v < Long; v++)
                    for (int u = 0; u < Wide; u++)
                    {
                        float k = v / (Long - 1f), wave = (Mathf.Sin(clock * (7f + 9f * blows) - k * 5.5f + s * 1.3f + u * 0.5f) * 0.05f + Mathf.Sin(clock * 23f - k * 9f + u) * 0.014f * blows) * k * (0.25f + 0.75f * blows);
                        int i = (t * Long + v) * Wide + u;
                        coatAt[i] = a + across * u * (1f + k * 0.35f) + d * (k * 0.38f) + n * wave + Vector3.down * (k * k * 0.05f);
                    }
                for (int v = 0; v < Long; v++)
                    for (int u = 0; u < Wide; u++)
                    {
                        int i = (t * Long + v) * Wide + u;
                        Vector3 e = coatAt[u < Wide - 1 ? i + 1 : i] - coatAt[u > 0 ? i - 1 : i], f = coatAt[v < Long - 1 ? i + Wide : i] - coatAt[v > 0 ? i - Wide : i];
                        coatNormals[i] = Vector3.Cross(e, f).normalized;
                    }
            }
            coat.SetVertices(coatAt); coat.SetNormals(coatNormals);
        }
    }
}
