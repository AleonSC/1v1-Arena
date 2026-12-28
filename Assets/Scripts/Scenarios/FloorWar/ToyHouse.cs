using System.Collections.Generic;
using Den;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>The living room at night, and everybody in it who is bigger than a soldier: Mom, her hand, the dog, the vacuum cleaner and the lamp.</summary>
    public sealed class ToyHouse
    {
        static readonly int from = Shader.PropertyToID("_ToyFrom"), pool = Shader.PropertyToID("_ToyPool"), color = Shader.PropertyToID("_ToyColor");
        static readonly Color torchColor = new Color(1f, 0.93f, 0.76f), lampColor = new Color(1f, 0.72f, 0.36f);

        readonly Transform root, door;
        readonly ToyBits bits;
        readonly Vector4[] froms = new Vector4[2], pools = new Vector4[2], colors = { torchColor, lampColor };

        // ---- Mom
        readonly ToyModel mom;
        readonly Transform momHead, momArm, momFootR, momFootL;
        static readonly Vector2 outside = new Vector2(Field.Door.x, 3.35f), inside = new Vector2(-1.42f, 1.45f);
        Vector2 momAt = outside;
        float momYaw = 180f, open, torch, stride;
        public Camera Peep { get; }

        sealed class Grab { public ToyModel Open, Shut; public Vector3 At; public bool Used; }
        readonly Grab[] grabs = new Grab[Rules.Squads * 2];
        readonly Vector2[] taken = new Vector2[Rules.Squads * 2];

        // ---- the dog
        readonly ToyModel dog, sleeper;
        readonly Transform dogHead, dogTail, dogBody;
        readonly Transform[] legs = new Transform[4];
        Vector2 dogLast;
        float gait, dogSpeed;
        ToyModel prey;

        // ---- the vacuum cleaner
        readonly ToyModel vacuum;
        readonly Transform neck, bag;
        float eyes, gulp;

        // ---- the lamp
        readonly ToyModel lamp;
        public float Heat { get; private set; }
        float veil = 1f;

        /// <summary>How far the door is open, and where she is: for the sound.</summary>
        public float Open => open;
        public bool MomIn => momAt.y < 2.45f;

        public ToyHouse(Transform parent, ToyBits bits)
        {
            this.bits = bits;
            root = new GameObject("House").transform;
            root.SetParent(parent, false);
            DenLook.Prepare();
            var room = DenLook.Add("Room", root, true);
            if (Den.Sim.Props.All.Count == 0) DenDecor.Load();
            foreach (var (part, _, r) in room.All)
            {
                if (part == "Near" || part == "Nook" || part == "Hall" || part == "Bed" || Den.Sim.Props.Find(part) is { Beyond: true }) r.enabled = false; // the wall behind the camera, and what's behind that
                if (part != "Screen" && part != "Screen2") continue;
                var off = DenLook.Screen();
                off.SetFloat("_Show", 0f);
                off.SetVector("_On", Vector4.zero);
                r.sharedMaterial = off;
            }
            door = DenLook.Add("Door", root).Root;
            door.localPosition = new Vector3(Den.Sim.Floor.Hinge.x, 0f, Den.Sim.Floor.Hinge.y);
            DenLook.Add("Stick", root).Root.localPosition = Den.Sim.Floor.StickFoot; // the arcade's

            mom = ToyLook.Add("Mom", root, "Head", "ArmR", "Lens", "ArmL", "FootR", "FootL");
            mom.Paint(Color.white);
            momHead = mom.Joint(new Vector3(0f, 1.46f, 0f), null, "Head");
            momArm = mom.Joint(new Vector3(0.165f, 1.33f, 0f), null, "ArmR", "Lens");
            momFootR = mom.Joint(new Vector3(0.095f, 0.34f, 0f), null, "FootR");
            momFootL = mom.Joint(new Vector3(-0.095f, 0.34f, 0f), null, "FootL");
            mom.Shown = false;
            Peep = Make.Cam(root, "At the door", new Color(0.02f, 0.02f, 0.04f));
            Peep.GetComponent<PostFx>().enabled = false;
            Peep.transform.SetPositionAndRotation(new Vector3(-1.05f, 1.02f, -0.25f), Quaternion.LookRotation(new Vector3(-1.85f, 1.16f, 2.1f) - new Vector3(-1.05f, 1.02f, -0.25f)));
            Peep.fieldOfView = 38f; Peep.nearClipPlane = 0.05f; Peep.farClipPlane = 12f; Peep.depth = 5f; Peep.enabled = false;
            Peep.cullingMask &= ~(1 << Make.PrivateLayer(0) | 1 << Make.PrivateLayer(1));

            dog = ToyLook.Add("Dog", root, "Head", "FrontR", "FrontL", "BackR", "BackL", "Tail");
            dog.Paint(Color.white);
            dogBody = dog.Joint(new Vector3(0f, 0.20f, 0f), null, "");
            dogHead = dog.Joint(new Vector3(0f, 0.330f, 0.170f), dogBody, "Head");
            dogTail = dog.Joint(new Vector3(0f, 0.275f, -0.165f), dogBody, "Tail");
            legs[0] = dog.Joint(new Vector3(0.046f, 0.200f, 0.115f), null, "FrontR"); legs[1] = dog.Joint(new Vector3(-0.046f, 0.200f, 0.115f), null, "FrontL");
            legs[2] = dog.Joint(new Vector3(0.046f, 0.215f, -0.125f), null, "BackR"); legs[3] = dog.Joint(new Vector3(-0.046f, 0.215f, -0.125f), null, "BackL");
            sleeper = ToyLook.Add("DogSleeps", root, "Head");
            sleeper.Paint(Color.white);
            sleeper.Root.localPosition = new Vector3(Field.Basket.x, 0f, Field.Basket.y);
            sleeper.Root.localRotation = Quaternion.Euler(0f, 20f, 0f);
            var basket = ToyLook.Add("Basket", root);
            basket.Root.localPosition = sleeper.Root.localPosition;

            vacuum = ToyLook.Add("Vacuum", root, "Neck", "Bag", "Eyes");
            vacuum.Paint(Color.white);
            neck = vacuum.Joint(new Vector3(0f, 0.075f, -0.065f), null, "Neck", "Bag");
            bag = vacuum.Joint(new Vector3(0f, 0.30f, -0.17f), neck, "Bag");

            lamp = ToyLook.Add("Lamp", root, "Bulb");
            foreach (var c in Field.Things) if (c.What == Prop.Lamp) lamp.Root.localPosition = new Vector3(c.At.x, 0f, c.At.y);
        }

        static Vector3 On(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        /// <summary>It has eaten somebody.</summary>
        public void Gulp() => gulp = 1f;

        /// <summary>The dog has this one between its teeth.</summary>
        public void Bite(int side, string pose)
        {
            if (prey == null) { prey = ToyLook.Add(pose, dogHead); prey.Root.localScale = Vector3.one * ToyMen.Size; }
            else ToyLook.Pose(prey.First, pose);
            prey.Shown = true;
            prey.Root.localPosition = new Vector3(-0.045f, -0.022f, 0.135f);
            prey.Root.localRotation = Quaternion.Euler(8f, 0f, -90f);
            prey.Man(ToyMen.Plastic(side), Color.black, 0f, 1f, ToyMen.Tall);
        }

        /// <summary>Where Mom's hand has got to with a soldier it holds.</summary>
        public Vector3? Held(ToyState s, int id)
        {
            int unit = id / Rules.Men;
            float t = s.Units[unit].Hand / Rules.HandTime;
            if (t < 0f) return null;
            var m = s.Men[id];
            var at = On(m.At, ToyMarks.Ground(m.At));
            if (t < 0.36f) return at;
            float a = id % Rules.Men * 72f * Mathf.Deg2Rad, k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.48f, t));
            return Vector3.Lerp(at, grabs[unit].At + new Vector3(Mathf.Cos(a) * 0.028f, 0.002f + id % 2 * 0.012f, Mathf.Sin(a) * 0.024f), k);
        }

        public void Update(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light, Vector3 eye)
        {
            DoMom(s, dt, time, marks, light, eye);
            DoHands(s, marks);
            DoDog(s, dt, time, marks);
            DoVacuum(s, dt, time, marks, light);
            DoLamp(s, dt, time, marks, light, eye);
            Shader.SetGlobalVectorArray(from, froms);
            Shader.SetGlobalVectorArray(pool, pools);
            Shader.SetGlobalVectorArray(color, colors);
            // Night: the lamps are down, and the TV is off. When she opens the door, the light from outside falls in.
            DenLook.Shade(none, 0);
            DenLook.Light(0.80f, Vector3.zero, Vector3.zero, Mathf.Clamp01(open * 1.4f) * 1.2f);
        }
        static readonly Vector4[] none = new Vector4[DenLook.Balls];

        void DoMom(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light, Vector3 eye)
        {
            bool here = s.Mom == Sim.Mom.Looking || s.Mom == Sim.Mom.Coming && s.MomT > Rules.MomWarn - 1.45f;
            open = Mathf.MoveTowards(open, here || momAt.y < 2.9f ? 1f : 0f, dt * 2.6f);
            door.localRotation = Quaternion.Euler(0f, Den.Sim.Floor.DoorTurn * Mathf.SmoothStep(0f, 1f, open), 0f);
            // Straight through the door, and then to where she can see everything.
            Vector2 sill = new Vector2(Field.Door.x, 2.35f), to = here ? momAt.y > 2.4f ? sill : inside : momAt.y < 2.3f ? sill : outside;
            Vector2 before = momAt;
            if (!here || open > 0.35f) momAt = Vector2.MoveTowards(momAt, to, 1.75f * dt);
            float went = (momAt - before).magnitude;
            stride += went;
            mom.Shown = momAt.y < 3.3f;
            bool looks = s.Mom == Sim.Mom.Looking;
            torch = Mathf.MoveTowards(torch, looks ? 1f : 0f, dt * 5f);
            Vector2 way = went > 1e-5f ? momAt - before : s.Beam - momAt;
            momYaw = Mathf.MoveTowardsAngle(momYaw, looks ? Field.YawOf(s.Beam - momAt) : went > 1e-5f ? Field.YawOf(way) : momYaw, 260f * dt);
            Vector3 lens = On(momAt, 1.1f);
            if (mom.Shown)
            {
                float swing = went > 1e-5f ? Mathf.Sin(stride * 7f) : 0f, breath = Mathf.Sin(time * 1.6f);
                mom.Root.localPosition = On(momAt, went > 1e-5f ? Mathf.Abs(swing) * 0.018f : 0f);
                mom.Root.localRotation = Quaternion.Euler(breath * 0.5f + (looks ? 5f : 0f), momYaw, swing * 2.2f);
                momFootR.localRotation = Quaternion.Euler(swing * 24f, 0f, 0f);
                momFootL.localRotation = Quaternion.Euler(-swing * 24f, 0f, 0f);
                // She points her light at the floor, and looks where it goes.
                var shoulder = momArm.position;
                var aim = Quaternion.LookRotation(On(looks ? s.Beam : momAt + Field.Way(momYaw) * 1.4f) - (shoulder + Vector3.down * 0.2f));
                momArm.rotation = Quaternion.Slerp(momArm.rotation, aim, 1f - Mathf.Exp(-9f * dt));
                momHead.rotation = Quaternion.Slerp(momHead.rotation, Quaternion.LookRotation(On(looks ? s.Beam : momAt + Field.Way(momYaw) * 3f, looks ? 0f : 1.2f) - momHead.position), 1f - Mathf.Exp(-6f * dt));
                lens = momArm.TransformPoint(new Vector3(0.05f, -0.215f, 0.50f));
                marks.Round(Shape.Spot, momAt, 0.38f, new Color(0f, 0f, 0f, 0.6f), 0f, false, 0.002f);
            }
            mom.Glow("Lens", torch * 6f);
            froms[0] = new Vector4(lens.x, Mathf.Max(0.5f, lens.y), lens.z, torch * 1.5f);
            pools[0] = new Vector4(s.Beam.x, s.Beam.y, Rules.Beam, 0f);
            if (torch < 0.01f) return;
            // What is dark needs light added to it, what is bright only gets brighter.
            light.Round(Shape.Pool, s.Beam, Rules.Beam, UI.Alpha(torchColor, 0.62f * torch), time * 0.2f, false, 0.0166f);
            marks.Round(Shape.Pool, s.Beam, Rules.Beam, UI.Alpha(torchColor, 0.13f * torch), time * 0.2f, true, 0.0166f);
            marks.Through(Shape.Beam, lens, On(s.Beam, 0.02f), 0.02f, Rules.Beam * 0.85f, eye, new Color(1f, 0.93f, 0.76f, 0.10f * torch), true);
            Long(s, marks, lens, s.Beam, Rules.Beam, 0.6f * torch);
        }

        /// <summary>The long shadows of everybody who stands in a lamp's light.</summary>
        static void Long(ToyState s, ToyMarks marks, Vector3 lamp, Vector2 middle, float reach, float dark)
        {
            for (int id = 0; id < s.Men.Length; id++)
            {
                var m = s.Men[id];
                if (!m.Here || !m.Seen || m.Act == Act.Held) continue;
                float off = (m.At - middle).magnitude;
                if (off > reach) continue;
                Vector2 way = m.At - new Vector2(lamp.x, lamp.z);
                float far = way.magnitude, high = id % Rules.PerSide / Rules.Men == (int)Kind.Crawlers ? 0.03f : 0.09f, length = Mathf.Min(0.22f, high * far / Mathf.Max(0.2f, lamp.y - high));
                if (far < 0.01f) continue;
                way /= far;
                marks.Floor(Shape.Spot, m.At + way * (length * 0.5f), new Vector2(0.032f, 0.030f + length * 0.62f), Field.YawOf(way), new Color(0f, 0f, 0f, dark * Mathf.InverseLerp(reach, reach * 0.8f, off)));
            }
        }

        void DoHands(ToyState s, ToyMarks marks)
        {
            for (int u = 0; u < grabs.Length; u++)
            {
                float t = s.Units[u].Hand / Rules.HandTime;
                var g = grabs[u];
                if (t < 0f) { if (g != null && g.Used) { g.Open.Shown = g.Shut.Shown = false; g.Used = false; } continue; }
                if (g == null)
                {
                    g = grabs[u] = new Grab { Open = ToyLook.Add("HandOpen", root), Shut = ToyLook.Add("HandShut", root) };
                    foreach (var h in new[] { g.Open, g.Shut }) { h.Paint(Color.white); h.Root.localScale = Vector3.one * 1.45f; }
                }
                if (!g.Used) { g.Used = true; if (s.Middle(u / Rules.Squads, u % Rules.Squads, out var at)) taken[u] = at; }
                // Down, shut, and up and away.
                float high = t < 0.36f ? Mathf.Lerp(1.3f, 0f, 1f - Mathf.Pow(1f - t / 0.36f, 3f)) : t < 0.5f ? 0f : 1.6f * Mathf.Pow((t - 0.5f) / 0.5f, 2f);
                g.At = On(taken[u] + new Vector2(-0.35f, 0.45f) * (high * 0.5f), ToyMarks.Ground(taken[u]) + high);
                bool shut = t > 0.42f;
                g.Open.Shown = !shut; g.Shut.Shown = shut;
                var turn = Quaternion.Euler(0f, -28f, 0f) * Quaternion.Euler(-6f, 0f, 5f * Mathf.Sin(t * 9f));
                g.Open.Root.SetPositionAndRotation(g.At, turn); g.Shut.Root.SetPositionAndRotation(g.At, turn);
                marks.Round(Shape.Spot, taken[u], 0.20f + high * 0.25f, new Color(0f, 0f, 0f, 0.62f * Mathf.Clamp01(1f - high)));
            }
        }

        void DoDog(ToyState s, float dt, float time, ToyMarks marks)
        {
            bool up = s.Dog != Sim.Dog.Sleeps;
            dog.Shown = up; sleeper.Shown = !up;
            if (!up) sleeper.Root.localScale = new Vector3(1f, 1f + 0.025f * Mathf.Sin(time * 1.7f), 1f);
            if (prey != null && s.Dog != Sim.Dog.Carries) prey.Shown = false;
            marks.Round(Shape.Spot, Field.Basket, 0.30f, new Color(0f, 0f, 0f, 0.55f), 0f, false, 0.0012f);
            if (!up) { dogLast = s.DogAt; return; }
            float went = (s.DogAt - dogLast).magnitude;
            dogLast = s.DogAt;
            if (dt > 0f) dogSpeed = Mathf.Lerp(dogSpeed, Mathf.Min(1.2f, went / dt), 1f - Mathf.Exp(-9f * dt));
            gait += Mathf.Min(went, 0.1f) / 0.30f * 2f * Mathf.PI;
            float run = Mathf.InverseLerp(0.05f, 0.6f, dogSpeed), bob = Mathf.Abs(Mathf.Sin(gait)) * 0.022f * run, floor = ToyMarks.Ground(s.DogAt);
            if ((s.DogAt - Field.Basket).magnitude < 0.12f) floor = 0.055f;
            dog.Root.SetPositionAndRotation(On(s.DogAt, floor), Quaternion.Euler(0f, s.DogYaw, 0f));
            float stretch = s.Dog == Sim.Dog.Wakes ? Mathf.Sin(Mathf.Clamp01(s.DogT / 1.3f) * Mathf.PI) : 0f, wonder = s.Dog == Sim.Dog.Sits ? 1f : 0f;
            dogBody.localPosition = new Vector3(0f, 0.20f + bob - 0.015f * stretch, 0f);
            dogBody.localRotation = Quaternion.Euler(Mathf.Sin(gait) * 5f * run + 12f * stretch, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float phase = gait + (i < 2 ? 0f : Mathf.PI * 0.9f) + (i % 2) * 0.55f;
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(phase) * 38f * run + (i < 2 ? -26f : 8f) * stretch, 0f, 0f);
                legs[i].localPosition = new Vector3(legs[i].localPosition.x, (i < 2 ? 0.200f : 0.215f) + bob + Mathf.Max(0f, Mathf.Cos(phase)) * 0.02f * run, legs[i].localPosition.z);
            }
            dogTail.localRotation = Quaternion.Euler(-20f * run, 0f, Mathf.Sin(time * (9f + 6f * run)) * (s.Dog == Sim.Dog.Carries ? 34f : 18f));
            // Nose down when it's after somebody. Its head goes from one side to the other when nobody moves.
            bool hunts = s.Dog == Sim.Dog.Hunts;
            dogHead.localRotation = Quaternion.Slerp(dogHead.localRotation, Quaternion.Euler(hunts ? 34f + Mathf.Sin(gait * 2f) * 5f : wonder * 22f, wonder * Mathf.Sin(time * 1.9f) * 34f, wonder * Mathf.Sin(time * 2.6f) * 20f), 1f - Mathf.Exp(-8f * dt));
            marks.Floor(Shape.Spot, s.DogAt, new Vector2(0.13f, 0.24f), s.DogYaw, new Color(0f, 0f, 0f, 0.62f));
            if (run > 0.6f && Random.value < dt * 9f) bits.Smoke(On(s.DogAt + Random.insideUnitCircle * 0.05f, floor + 0.01f), 0.02f, 0.05f, 0.6f, new Color(0.55f, 0.47f, 0.38f, 0.28f), new Vector3(0f, 0.08f, 0f));
        }

        void DoVacuum(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light)
        {
            bool runs = s.Vacuum >= 0f, wakes = s.VacuumWakes > 0f;
            Vector2 at = Field.Garage;
            float yaw = 215f;
            if (runs) at = War.VacuumAt(s.RightFirst, s.Vacuum, out yaw);
            float want = runs ? 1f : wakes ? (Mathf.Repeat(s.VacuumWakes * 3f, 1f) < 0.55f || s.VacuumWakes < 1.2f ? 1f : 0.1f) : 0f, shudder = runs ? 1f : wakes ? 1f - s.VacuumWakes / Rules.VacuumWarn : 0f;
            eyes = Mathf.MoveTowards(eyes, want, dt * 9f);
            gulp = Mathf.MoveTowards(gulp, 0f, dt * 2.6f);
            float shake = shudder * 0.0022f;
            var spot = On(at, ToyMarks.Ground(at) - 0.001f) + new Vector3(Mathf.Sin(time * 71f), Mathf.Abs(Mathf.Sin(time * 57f)), Mathf.Cos(time * 63f)) * shake;
            vacuum.Root.SetPositionAndRotation(spot, Quaternion.RotateTowards(vacuum.Root.rotation, Quaternion.Euler(0f, yaw, 0f), 220f * dt));
            neck.localRotation = Quaternion.Euler(-4f * shudder + Mathf.Sin(time * 5f) * 2.5f * shudder, 0f, Mathf.Sin(time * 3.1f) * 5f * shudder);
            float full = 1f + 0.05f * shudder * Mathf.Sin(time * 11f) + 0.30f * Mathf.Sin(gulp * Mathf.PI);
            bag.localScale = new Vector3(0.86f + 0.14f * shudder, 1f, 0.86f + 0.14f * shudder) * full;
            vacuum.Glow("Eyes", eyes * 5f + 0.05f);
            marks.Floor(Shape.Box, at, new Vector2(0.185f, 0.150f), vacuum.Root.eulerAngles.y, new Color(0f, 0f, 0f, 0.65f), 0.35f);
            if (eyes > 0.05f)
            {
                Vector2 ahead = Field.Way(vacuum.Root.eulerAngles.y);
                light.Floor(Shape.Spot, at + ahead * 0.36f, new Vector2(0.20f, 0.30f), vacuum.Root.eulerAngles.y, new Color(1f, 0.92f, 0.66f, 1.1f * eyes), 0f, false, 0.0166f);
            }
            if (runs && Random.value < dt * 16f) bits.Smoke(On(at + Random.insideUnitCircle * 0.12f, 0.03f), 0.02f, 0.07f, 0.7f, new Color(0.6f, 0.53f, 0.44f, 0.3f), new Vector3(0f, 0.1f, 0f));
            if (!runs && !wakes) return;
            // The lanes that it's still going to take.
            var r = War.VacuumRoute(s.RightFirst);
            float gone = 0f, pulse = 0.34f + 0.14f * Mathf.Sin(time * 9f);
            for (int i = 1; i < r.Length; i++)
            {
                float leg = (r[i] - r[i - 1]).magnitude, start = gone;
                gone += leg;
                if (i < 4 || i > 6 || runs && s.Vacuum > gone - 0.05f) continue;
                Vector2 a = runs && s.Vacuum > start ? Vector2.Lerp(r[i - 1], r[i], (s.Vacuum - start) / leg) : r[i - 1];
                marks.Along(Shape.Danger, a, r[i], Rules.VacuumWide, new Color(1f, 0.30f, 0.12f, pulse), time * 1.6f, start);
            }
        }

        void DoLamp(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light, Vector3 eye)
        {
            float t = War.LampT(s.Played), on = t >= 0f && t < Rules.LampLasts ? 1f : t > -Rules.LampClick && t < 0f ? (Mathf.Repeat(t * 3.3f, 1f) < 0.3f ? 0.45f : 0.06f) : 0f;
            Heat = Mathf.MoveTowards(Heat, on, dt * (on > Heat ? 14f : 5f));
            Vector2 spot = Field.Spots[Field.Lit];
            lamp.Glow("Bulb", 0.12f + 9f * Heat);
            // Its head is in the way of whoever stands behind it, as seen from the players' side of the room.
            bool hides = false;
            foreach (var m in s.Men) hides |= m.Here && (m.At - spot - new Vector2(0f, 0.20f)).sqrMagnitude < 0.17f * 0.17f;
            veil = Mathf.MoveTowards(veil, hides ? 0.34f : 1f, dt * 4f);
            lamp.Veil(veil);
            froms[1] = new Vector4(spot.x, 0.30f, spot.y, 1.7f * Heat);
            pools[1] = new Vector4(spot.x, spot.y, Rules.LampReach * 1.06f, 0f);
            foreach (var c in Field.Things) if (c.What == Prop.Lamp) marks.Round(Shape.Spot, c.At, 0.085f, new Color(0f, 0f, 0f, 0.7f));
            // Its head keeps the room's own light off the spot when it's out.
            marks.Round(Shape.Spot, spot + new Vector2(0f, 0.02f), 0.16f, new Color(0f, 0f, 0f, 0.3f * (1f - Heat)));
            if (Heat < 0.01f) return;
            light.Round(Shape.Pool, spot, Rules.LampReach * 1.06f, UI.Alpha(lampColor, 0.95f * Heat), time * 0.3f, false, 0.0167f);
            marks.Round(Shape.Pool, spot, Rules.LampReach * 1.06f, UI.Alpha(lampColor, 0.20f * Heat), time * 0.3f, true, 0.0167f);
            light.Round(Shape.Spot, spot, 0.55f, UI.Alpha(lampColor, 0.35f * Heat), 0f, false, 0.0166f);
            marks.Through(Shape.Beam, On(spot, 0.29f), On(spot, 0.02f), 0.07f, Rules.LampReach, eye, UI.Alpha(lampColor, 0.16f * Heat), true);
            marks.Round(Shape.Ring, spot, Rules.LampReach * 1.06f, new Color(1f, 0.42f, 0.10f, (0.5f + 0.3f * Mathf.Sin(time * 8f)) * Heat), 0.035f, true, 0.0168f);
            Long(s, marks, new Vector3(spot.x, 0.30f, spot.y), spot, Rules.LampReach, 0.55f * Heat);
            if (Random.value < dt * 6f * Heat) bits.Glow(On(spot + Random.insideUnitCircle * Rules.LampReach, 0.03f), 0.006f, 0f, 1.2f, new Color(1f, 0.6f, 0.25f, 0.5f), new Vector3(0f, 0.09f, 0f));
        }

        public void Close() { Shader.SetGlobalVectorArray(from, new Vector4[2]); Shader.SetGlobalVectorArray(color, new Vector4[2]); }
    }
}
