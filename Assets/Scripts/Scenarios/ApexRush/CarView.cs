using Racing.Procedural;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>Draws one car: position, body lean, wheels, lights, flames, shield, light trails, the rubber it leaves behind, and how it glitches when it phases out.</summary>
    public sealed class CarView
    {
        static readonly int AtId = Shader.PropertyToID("_At"), RightId = Shader.PropertyToID("_Right"), AheadId = Shader.PropertyToID("_Ahead"), StateId = Shader.PropertyToID("_State"), PhaseId = Shader.PropertyToID("_Phase"), TunnelId = Shader.PropertyToID("_Tunnel");
        static readonly Color TrailRed = new Color(1f, 0.10f, 0.08f, 0.6f), TrailHot = new Color(0.30f, 0.60f, 1f, 0.6f);

        public readonly Transform Root;
        public Vector3 Velocity { get; private set; }
        /// <summary>The road under it.</summary>
        public Frame Road { get; private set; }
        /// <summary>How brightly its flames burn and its brake lights shine, 0 to 1.</summary>
        public float Flames { get; private set; }
        public float Brakes { get; private set; }
        public Vector3 Middle => body.TransformPoint(Centre);

        static readonly Vector3 Centre = new Vector3(0, 0.6f, 0);
        readonly Transform body;
        readonly Transform[] wheels = new Transform[4];
        readonly Transform[] flames = new Transform[2];
        readonly TrailRenderer[] trails = new TrailRenderer[2];
        readonly TrailRenderer[] marks = new TrailRenderer[4];
        readonly GameObject tails, beams, bubble, embers;
        readonly Material paint, flameLight, shieldLight, emberLight;
        readonly Look look;
        readonly Look.Style style;
        float spin, dip, wasLift, wasAlong, hit, popped, wasShield, gone;
        bool away; // its lights are out, because it isn't there
        bool inside;
        readonly int index;

        public CarView(Look look, Meshes meshes, Material rubber, int index, Transform parent)
        {
            this.index = index;
            this.look = look;
            style = Look.Styles[index];
            paint = look.Paint(style);
            Root = new GameObject("Car " + index).transform;
            Root.SetParent(parent, false);
            body = Look.Spawn("Body", meshes.Bodies[style.body], Root, paint, true).transform;
            for (int i = 0; i < 4; i++)
            {
                Vector3 hub = CarMesh.Wheels[i];
                wheels[i] = Look.Spawn("Wheel", meshes.Wheel, body, paint, true).transform;
                wheels[i].localPosition = hub;

                marks[i] = Trail(Root, new Vector3(hub.x, 0.035f, hub.z), rubber, 5f, 0.27f, 0.27f);
                marks[i].transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                marks[i].alignment = LineAlignment.TransformZ; // flat on the road
                marks[i].startColor = new Color(0.01f, 0.01f, 0.012f, 0.55f);
                marks[i].endColor = new Color(0.01f, 0.01f, 0.012f, 0f);
            }
            flameLight = look.Glow(Shine.Flame, new Color(0.45f, 1.5f, 5f));
            shieldLight = look.Glow(Shine.Shield, new Color(0.12f, 0.85f, 1.3f));
            Material trailLight = look.Glow(Shine.Trail, new Color(1.5f, 1.5f, 1.5f));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                flames[i] = Look.Spawn("Flame", meshes.Flame, body, flameLight, false).transform;
                flames[i].localPosition = new Vector3(side * 0.30f, 0.43f, -2.34f);
                trails[i] = Trail(body, new Vector3(side * 0.80f, 0.72f, -2.30f), trailLight, 0.18f, 0.10f, 0f);
            }
            Look.Spawn("Headlight glare", meshes.HeadGlare, body, look.Glow(Shine.Flare, new Color(1.6f, 1.6f, 1.7f)), false);
            tails = Look.Spawn("Tail glare", meshes.TailGlare, body, look.Glow(Shine.Flare, new Color(2f, 2f, 2f)), false).gameObject;
            beams = Look.Spawn("Headlight beams", meshes.Beams, body, look.Glow(Shine.Beam, new Color(0.55f, 0.62f, 0.72f), 0.10f), false).gameObject;
            // Light at the rear wheels, for as long as a drift has a slingshot ready.
            embers = new GameObject("Charge");
            embers.transform.SetParent(Root, false);
            emberLight = look.Glow(Shine.Flare, Color.white);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform glow = Look.Spawn("Glare", meshes.Glare, embers.transform, emberLight, false).transform;
                glow.localPosition = new Vector3(side * 0.95f, 0.22f, CarMesh.Wheels[2].z - 0.25f);
                glow.localScale = Vector3.one * 0.8f;
            }
            embers.SetActive(false);
            bubble = Look.Spawn("Shield", meshes.Ball, body, shieldLight, false).gameObject;
            bubble.transform.localPosition = Centre;
            bubble.SetActive(false);
            Reset();
        }

        static TrailRenderer Trail(Transform parent, Vector3 at, Material material, float seconds, float startWidth, float endWidth)
        {
            var go = new GameObject("Trail");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = material;
            t.time = seconds;
            t.startWidth = startWidth;
            t.endWidth = endWidth;
            t.minVertexDistance = 0.8f;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.emitting = false;
            return t;
        }

        static readonly int PartId = Shader.PropertyToID("_ApexPart"), CutId = Shader.PropertyToID("_ApexCut"), CutHueId = Shader.PropertyToID("_ApexCutHue");
        MaterialPropertyBlock cut;
        Renderer[] solid; // all of it but the trails

        /// <summary>For the intro, where it isn't always there.</summary>
        public void Show(bool on)
        {
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
        }

        /// <summary>It is coming through a portal: only what is in front of this plane is there, glowing where it comes out. See ApexEmerge.cginc.</summary>
        public void Cut(Vector4 plane, Color neon, float glow)
        {
            if (cut == null)
            {
                cut = new MaterialPropertyBlock();
                cut.SetFloat(PartId, 3);
                solid = System.Array.FindAll(body.GetComponentsInChildren<Renderer>(true), r => !(r is TrailRenderer));
            }
            cut.SetVector(CutId, plane);
            cut.SetVector(CutHueId, new Vector4(neon.r, neon.g, neon.b, glow));
            foreach (var r in solid) r.SetPropertyBlock(cut);
        }

        /// <summary>All of it is there again.</summary>
        public void Whole()
        {
            if (cut == null) return;
            foreach (var r in solid) r.SetPropertyBlock(null);
        }

        /// <summary>Call after moving a car back to the grid so nothing streaks across the map.</summary>
        public void Reset()
        {
            foreach (var t in trails) Stop(t);
            foreach (var t in marks) Stop(t);
            Flames = Brakes = dip = wasLift = wasAlong = hit = wasShield = gone = 0;
            popped = 1;
            away = inside = false;
        }

        static void Stop(TrailRenderer t)
        {
            t.emitting = false;
            t.Clear();
        }

        public void Update(Track track, in CarState car, float dt, float time)
        {
            CarPose pose = car.pose;
            Frame f = Road = car.Inside ? Tunnel.At(index, car) : track.At(pose.lane, pose.progress);
            bool jumped = car.Inside != inside;
            inside = car.Inside;
            if (jumped) wasAlong = car.along;
            Vector3 up = f.up;
            Root.SetPositionAndRotation(f.Point(pose.x, pose.y),
                Quaternion.LookRotation(f.forward, up) * Quaternion.Euler(0, pose.yaw * Mathf.Rad2Deg, 0));
            Velocity = f.forward * car.along + f.right * car.side + up * car.lift;

            if (dt > 0) Move(car, dt, time);
            if (jumped)
            {
                // It has gone from one place to another: nothing may streak across in between.
                foreach (var t in trails) Stop(t);
                foreach (var t in marks) Stop(t);
            }
            Colour(track, car, f);
        }

        void Move(in CarState car, float dt, float time)
        {
            CarPose pose = car.pose;
            float speed = car.Speed;
            if (wasLift < -4f && !car.airborne) dip = Mathf.Max(dip, Mathf.Clamp(-wasLift * 0.012f, 0, 0.12f)); // just landed
            wasLift = car.airborne ? car.lift : 0;
            dip = Damp(dip, 0, 9f, dt);
            float rumble = Mathf.Sin(time * 71f) * (0.004f + 0.01f * car.Slide) * Mathf.Clamp01(speed / 80f);
            Quaternion lean = Quaternion.Euler(pose.pitch * Mathf.Rad2Deg, 0, -pose.roll * Mathf.Rad2Deg);
            Vector3 at = new Vector3(0, rumble - dip, 0);
            if (car.tumble > 0)
            {
                // Head over heels, with a twist, back on its wheels as it runs out.
                float t = 1 - car.tumble / Items.TumbleTime, turn = t * t * (3 - 2 * t);
                Quaternion flip = Quaternion.Euler(-360f * turn, 0, 0) * Quaternion.Euler(0, 0, Mathf.Sin(turn * Mathf.PI) * 24f);
                at += Centre - flip * Centre + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.9f);
                lean = flip * lean;
            }
            body.localRotation = lean;
            body.localPosition = at;

            hit = car.tumble > Items.TumbleTime - 0.12f ? 1 : Damp(hit, 0, 16f, dt);
            float slowing = (wasAlong - car.along) / dt;
            Brakes = Damp(Brakes, car.throttle < 0.1f && slowing > 7f || speed < 1f ? 1 : 0, 20f, dt);
            wasAlong = car.along;

            // Gone at once, and flickering back into being just before it is solid again.
            float flicker = car.phase < 0.4f ? 0.6f + 0.4f * Mathf.Sin(car.phase * 70f) : 1;
            gone = Mathf.MoveTowards(gone, car.phase > 0 ? flicker : 0, dt * (car.phase > 0 ? 9f : 5f));
            away = gone > 0.3f && Mathf.Repeat(time * 2.5f, 1) < 0.88f;

            spin = Mathf.Repeat(spin + car.Forward / CarMesh.WheelRadius * Mathf.Rad2Deg * dt, 360f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                wheels[i].localRotation = Quaternion.Euler(0, front ? pose.wheel * Mathf.Rad2Deg : 0, 0) * Quaternion.Euler(spin, 0, 0);
                marks[i].emitting = !car.airborne && !car.Inside && car.phase <= 0 && speed > 8f && (front ? car.frontSlide : car.rearSlide) > 0.3f;
            }

            int level = Car.LevelOf(car.charge);
            Flames = Damp(Flames, car.boosting ? 1 : 0, car.boosting ? 18f : 9f, dt);
            Color hot = car.turbo ? new Color(2.6f, 0.62f, 0.09f) : new Color(0.16f, 0.60f, 2.4f);
            Look.Tint(flameLight, hot, Mathf.Clamp01(Flames * 1.3f));
            for (int i = 0; i < 2; i++)
            {
                bool on = Flames > 0.02f && !away;
                if (flames[i].gameObject.activeSelf != on) flames[i].gameObject.SetActive(on);
                float waver = 0.85f + 0.15f * Mathf.Sin(time * 93f + i * 2f), size = car.turbo ? 1.45f : 1.15f;
                flames[i].localScale = new Vector3(size, size, (car.turbo ? 3.0f : 2.2f) * waver) * Mathf.Max(Flames, 0.02f);
                trails[i].emitting = speed > 35f && car.tumble <= 0 && car.phase <= 0;
                trails[i].startWidth = 0.09f + 0.05f * Flames + 0.05f * level;
                Color tail = Look.Charge[level];
                trails[i].startColor = level > 0 ? new Color(tail.r, tail.g, tail.b, 0.75f) : Color.Lerp(TrailRed, TrailHot, Flames);
                trails[i].endColor = level > 0 ? new Color(tail.r, tail.g, tail.b, 0f) : Color.Lerp(new Color(1f, 0.05f, 0.25f, 0f), new Color(0.2f, 0.4f, 1f, 0f), Flames);
            }
            bool glows = level > 0 && !away;
            if (embers.activeSelf != glows) embers.SetActive(glows);
            if (glows) Look.Tint(emberLight, Look.Charge[level] * (1.6f + 0.5f * level), 0.8f + 0.2f * Mathf.Sin(time * (30f + 25f * level)));
            bool dead = away || car.stall > 0 && Mathf.Sin(time * 60f) < 0.3f;
            if (tails.activeSelf == dead) tails.SetActive(!dead);
            if (beams.activeSelf == dead) beams.SetActive(!dead);

            // The shield swells into place, blinks as it runs out, and bursts when it has done its job.
            if (car.shield > 0) popped = 0;
            else if (wasShield > 0 || popped < 1) popped = Mathf.Min(1, popped + dt * 4f);
            wasShield = car.shield;
            bool showing = popped < 1 && !away;
            if (bubble.activeSelf != showing) bubble.SetActive(showing);
            if (!showing) return;
            float fresh = Mathf.Clamp01((7f - car.shield) * 5f), left = car.shield > 0 && car.shield < 1.5f ? 0.55f + 0.45f * Mathf.Sin(car.shield * 24f) : 1;
            float grown = car.shield > 0 ? 0.6f + 0.4f * fresh : 1 + popped * 0.9f;
            bubble.transform.localScale = new Vector3(1.75f, 1.35f, 3.0f) * grown;
            Look.Tint(shieldLight, new Color(0.12f, 0.85f, 1.3f), car.shield > 0 ? left : 1 - popped);
        }

        void Colour(Track track, in CarState car, in Frame f)
        {
            if (car.Inside)
            {
                paint.SetVector(AtId, new Vector4(0, car.pose.y, 0, Tunnel.Radius));
                paint.SetVector(RightId, new Vector4(f.right.x, f.right.y, f.right.z, 1));
                paint.SetVector(AheadId, new Vector4(f.forward.x, f.forward.y, f.forward.z, Brakes));
            }
            else Place(paint, track, car.pose.lane, car.pose.progress, car.pose.x, car.pose.y, f, Brakes);
            Vector3 end = Tunnel.End(index);
            paint.SetVector(TunnelId, new Vector4(end.x, end.y, end.z, car.Inside ? 1 : 0));
            paint.SetVector(StateId, new Vector4(Flames, Mathf.Clamp01((car.Speed - 8f) / 30f), car.stall, hit));
            Vector3 at = Root.position;
            paint.SetVector(PhaseId, new Vector4(at.x, at.y, at.z, gone));
            look.Lamps(paint, new Bounds(at, Vector3.zero));
        }

        /// <summary>Tells ApexCar.shader where on the road something is, which is where its light comes from.</summary>
        public static void Place(Material m, Track track, int lane, float s, float x, float y, in Frame f, float brakes)
        {
            m.SetVector(AtId, new Vector4(x, y, track.Wrap(s), track.HalfWidthOf(lane)));
            m.SetVector(RightId, new Vector4(f.right.x, f.right.y, f.right.z, TrackMesh.Cover(track, lane, track.Wrap(s))));
            m.SetVector(AheadId, new Vector4(f.forward.x, f.forward.y, f.forward.z, brakes));
        }

        /// <summary>This car's entries in the lists that ApexArt.cginc lights everything else with.</summary>
        public void Light(in CarState car, int i, Vector4[] at, Vector4[] way, Vector4[] glow)
        {
            Vector3 p = away ? Vector3.down * 9999f : Root.position, d = Root.forward; // far from everything, it lights nothing
            bool dead = car.stall > 0 && Mathf.Repeat(car.stall * 17f, 1) < 0.5f;
            at[i] = new Vector4(p.x, p.y, p.z, Flames);
            way[i] = new Vector4(d.x, d.y, d.z, Brakes);
            Color neon = style.neon.linear * (dead ? 0 : 1);
            glow[i] = new Vector4(neon.r, neon.g, neon.b, car.pose.y);
        }

        public static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));
    }

    /// <summary>The meshes cars and power-ups share.</summary>
    public sealed class Meshes
    {
        public readonly Mesh[] Bodies = new Mesh[CarMesh.Kinds];
        public readonly Mesh Wheel = Look.Upload("Wheel", CarMesh.Wheel()), Flame = Look.Upload("Flame", CarMesh.Flame()), Beams = Look.Upload("Beams", CarMesh.Beams());
        public readonly Mesh HeadGlare = Look.Upload("Glare", CarMesh.Glare(true)), TailGlare = Look.Upload("Glare", CarMesh.Glare(false));
        public readonly Mesh Ball = Look.Upload("Ball", ItemMesh.Ball()), Box = Look.Upload("Item box", ItemMesh.Box()), Mine = Look.Upload("Mine", ItemMesh.Mine()), Rocket = Look.Upload("Rocket", ItemMesh.Rocket());
        public readonly Mesh Glare = Look.Upload("Glare", ItemMesh.Glare(1f, Color.white)), Pool = Look.Upload("Pool", ItemMesh.Pool());

        public Meshes()
        {
            for (int i = 0; i < Bodies.Length; i++) Bodies[i] = Look.Upload("Body", CarMesh.Body(i));
        }
    }
}
