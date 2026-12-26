using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>One of the two cars: where it stands, how it squats and dives on its springs, and everything that comes out of it.</summary>
    public sealed class StripRacer
    {
        static readonly int team = Shader.PropertyToID("_Team"), state = Shader.PropertyToID("_State"), origin = Shader.PropertyToID("_Origin");

        public readonly Transform Root;
        /// <summary>For the shaders' globals: see Strip.cginc.</summary>
        public Vector4 Lamps, Glow;
        /// <summary>Metres per second per second, smoothed: the camera feels it too.</summary>
        public float Push { get; private set; }

        readonly int who;
        readonly float side;
        readonly Transform body, chute;
        readonly Transform[] wheels = new Transform[4];
        readonly Renderer[] looks;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float tilt, tilting, sway, swaying, was, front, rear, flash, open, over, spit, smoke, dust, time;

        public StripRacer(int who, Transform parent)
        {
            this.who = who;
            side = who == 0 ? -1f : 1f;
            Root = new GameObject("Car " + (who + 1)).transform;
            Root.SetParent(parent, false);
            body = Holder("Body", Root); chute = Holder("Chute", Root);
            StripLook.Put("Racer", Root, (r, part) =>
            {
                if (part == "Body" || part == "Number" + who) r.transform.SetParent(body, true);
                else if (part == "Chute") r.transform.SetParent(chute, true);
                else if (part == "Front" || part == "Rear")
                {
                    var at = part == "Front" ? StripLook.Front : StripLook.Rear;
                    for (int s = 0; s < 2; s++)
                    {
                        // The model is the wheel on the left, round its own middle. The right one is the same, turned round.
                        var hub = Holder(part + s, Root);
                        hub.localPosition = new Vector3(s == 0 ? -at.x : at.x, at.z, at.y);
                        var wheel = Holder("Wheel", hub);
                        hub.localRotation = Quaternion.Euler(0f, s == 0 ? 0f : 180f, 0f);
                        var copy = Object.Instantiate(r.gameObject, r.transform.parent, false).transform;
                        copy.SetParent(Root, true);
                        copy.SetParent(wheel, false); // where it is in the file, but now round the hub
                        wheels[(part == "Front" ? 0 : 2) + s] = wheel;
                    }
                    r.gameObject.SetActive(false);
                }
                else r.gameObject.SetActive(false);
            });
            chute.localPosition = new Vector3(0f, 0.8f, -2.42f);
            chute.gameObject.SetActive(false);
            looks = Root.GetComponentsInChildren<Renderer>(true);
        }

        static Transform Holder(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>Back behind the line.</summary>
        public void Fresh() { tilt = tilting = sway = swaying = Push = flash = open = over = spit = smoke = 0f; was = 0f; chute.gameObject.SetActive(false); }

        Vector3 Behind(float x, float y, float z) => Root.TransformPoint(new Vector3(x, y, z));

        /// <summary>How much the rear wheels spin, 0 to 1. It's only for show: off the line, and a chirp in every gear.</summary>
        public static float Slip(in Car c) => !c.Moving || c.Done ? 0f : c.Gear == 1 ? Mathf.Clamp01(1.05f - c.Since / 1.3f) : c.Since < 0.22f && c.Gear < 5 ? 0.4f : 0f;

        /// <summary>A shift went in, or didn't.</summary>
        public void Shifted(in Car car, Grade grade, StripFx fx)
        {
            if (grade == Grade.Early)
            {
                flash = 0.6f; tilting -= 45f; swaying += Random.value < 0.5f ? 30f : -30f;
                fx.Grind(Behind(0f, 0.35f, -2.2f), car.V);
                return;
            }
            float big = grade == Grade.Perfect ? 1f : grade == Grade.Good ? 0.6f : 0.3f;
            flash = big; tilting += grade == Grade.Late ? -25f : 22f * big;
            foreach (float x in Pipes) fx.Flame(Behind(x, 0.40f, -2.5f), car.V, big);
        }

        static readonly float[] Pipes = { -0.27f, 0.27f };

        /// <summary>The pedal was hit on the beat, or not: the car nods along.</summary>
        public void Tapped(in Car car, Grade grade, StripFx fx)
        {
            bool hit = grade == Grade.Perfect || grade == Grade.Good;
            tilting += hit ? grade == Grade.Perfect ? 20f : 11f : -14f;
            if (!hit) { if (grade == Grade.Missed) fx.Cough(Behind(Pipes[Random.Range(0, 2)], 0.42f, -2.6f), car.V); return; }
            flash = Mathf.Max(flash, 0.4f);
            fx.Flame(Behind(Pipes[Random.Range(0, 2)], 0.40f, -2.5f), car.V, grade == Grade.Perfect ? 0.4f : 0.2f);
        }

        /// <param name="nose">Metres from the line.</param>
        public void Update(in Car car, float nose, bool running, StripFx fx, float dt)
        {
            time += dt;
            float a = dt > 0f ? (car.V - was) / dt : 0f;
            was = car.V;
            Push = Mathf.Lerp(Push, Mathf.Clamp(a, -16f, 16f), 1f - Mathf.Exp(-12f * dt));

            // On its springs: the tail squats under power, the nose dives when that stops.
            float rev = running && !car.Moving ? Mathf.InverseLerp(Rules.Idle, Rules.Limit, car.Revs) : 0f, to = Push * 0.24f + rev * 0.35f, slip = Slip(car);
            for (int i = 0; i < 2; i++)
            {
                float h = Mathf.Min(dt, 0.05f) * 0.5f;
                tilting += ((to - tilt) * 210f - tilting * 13f) * h; tilt += tilting * h;
                swaying += ((slip * 1.1f * Mathf.Sin(time * 7f + who)) * 60f - sway * 60f - swaying * 9f) * h; sway += swaying * h;
            }
            tilt = Mathf.Clamp(tilt, -5f, 5f); sway = Mathf.Clamp(sway, -4f, 4f);
            float shiver = running ? 0.0022f * (0.4f + rev) * Mathf.Sin(time * 61f + who) + 0.004f * Mathf.Clamp01(car.V / 60f) * (Mathf.PerlinNoise(time * 11f, who * 9f) - 0.5f) : 0f;
            float x = side * StripLook.Lane + slip * 0.12f * Mathf.Sin(time * 3.1f + who * 2f);
            Root.localPosition = new Vector3(x, 0f, nose - StripLook.Nose);
            Root.localRotation = Quaternion.Euler(0f, sway * 0.55f, 0f);
            body.localPosition = new Vector3(0f, shiver - Mathf.Abs(tilt) * 0.004f, 0f);
            body.localRotation = Quaternion.Euler(-tilt, 0f, shiver * 60f + sway * 0.25f);

            front += car.V * dt / StripLook.Front.z * Mathf.Rad2Deg; rear += (car.V + slip * 11f) * dt / StripLook.Rear.z * Mathf.Rad2Deg;
            front %= 360f; rear %= 360f;
            for (int i = 0; i < 4; i++) wheels[i].localRotation = Quaternion.Euler((i < 2 ? front : rear) * (i % 2 == 0 ? 1f : -1f), 0f, 0f);

            // The parachute.
            over = car.Made ? over + dt : 0f;
            bool pulled = over > 0.75f && car.V > 5f; // once the camera is out of its way
            open = Mathf.MoveTowards(open, pulled ? 1f : 0f, dt * (pulled ? 2.4f : 1.2f));
            if (open > 0.01f != chute.gameObject.activeSelf) chute.gameObject.SetActive(open > 0.01f);
            if (open > 0.01f)
            {
                float wide = Mathf.SmoothStep(0.12f, 1f, open * 1.6f - 0.4f) * (1f + 0.05f * Mathf.Sin(time * 17f)), sag = 1f - Mathf.Clamp01(car.V / 14f);
                chute.localScale = new Vector3(wide, wide, Mathf.Clamp01(open * 1.8f));
                chute.localRotation = Quaternion.Euler(4f + 9f * sag + 2.5f * Mathf.Sin(time * 5.3f), 3.5f * Mathf.Sin(time * 4.1f + who), 0f);
            }

            Breathe(car, running, slip, fx, dt);

            bool brake = running && (!car.Moving && car.Blip < 0.3f || car.Done && car.V > 0.3f);
            float tail = brake ? 1f : 0.28f, on = running ? 1f : 0.85f;
            flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
            Lamps = new Vector4(x, nose, on, tail);
            Glow = StripLook.Light(StripLook.Paint(who), 0.85f); Glow.w = flash;
            block.SetVector(team, StripLook.Paint(who));
            block.SetVector(state, new Vector4(tail, on, 1f, Mathf.Clamp01(car.V / 18f + slip)));
            block.SetVector(origin, new Vector4(x, 0f, nose - StripLook.Nose, Mathf.Tan(sway * 0.55f * Mathf.Deg2Rad)));
            foreach (var r in looks) r.SetPropertyBlock(block);
        }

        void Breathe(in Car car, bool running, float slip, StripFx fx, float dt)
        {
            if (!running) return;
            // Smoke off the rear tyres.
            smoke += dt * (slip > 0.03f ? 16f + 26f * slip : 0f);
            for (; smoke > 1f; smoke -= 1f)
            {
                float s = Random.value < 0.5f ? -1f : 1f;
                fx.Tyre(Behind(s * 1.02f, 0.14f, -1.75f), s, slip);
            }
            // Bangs in the exhaust while the limiter holds it back.
            spit -= dt;
            if (car.Cut > 0f && spit <= 0f && !car.Done)
            {
                spit = Random.Range(0.05f, 0.14f); flash = Mathf.Max(flash, 0.45f);
                fx.Flame(Behind(Pipes[Random.Range(0, 2)], 0.40f, -2.5f), car.V, 0.12f);
            }
            dust += dt * Mathf.Clamp01((car.V - 24f) / 30f) * 9f;
            for (; dust > 1f; dust -= 1f) fx.Dust(Behind(Random.Range(-0.9f, 0.9f), 0.12f, -2.6f), car.V);
        }
    }
}
