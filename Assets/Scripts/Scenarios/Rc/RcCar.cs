using Rc.Sim;
using UnityEngine;

namespace Rc
{
    using Model = Sim.Model; // the arena has another one

    /// <summary>One car on screen: its body on springs, and four wheels that steer, turn and go up and down with the ground.</summary>
    public sealed class RcCar
    {
        /// <summary>The models are as long as the mock-up's cars; the game's are smaller, or the track would be too narrow for two.</summary>
        public const float Size = 0.82f;
        sealed class Frame { public string Name, Back; public float X, Front, Behind, RFront, RBack; }
        static readonly Frame[] frames =
        {
            new Frame { Name = "buggy", Back = "buggyBack", X = 0.36f, Front = 0.29f, Behind = 0.30f, RFront = 0.135f, RBack = 0.165f },
            new Frame { Name = "truck", Back = "truckFront", X = 0.36f, Front = 0.34f, Behind = 0.34f, RFront = 0.20f, RBack = 0.20f },
            new Frame { Name = "rally", Back = "rallyFront", X = 0.34f, Front = 0.25f, Behind = 0.25f, RFront = 0.13f, RBack = 0.13f },
        };

        readonly Transform root;
        readonly Prop body;
        readonly Prop[] wheels = new Prop[4];
        readonly float[] ground = new float[4];
        int model = -1, color = -1;
        float pitch, pitchSpeed, roll, rollSpeed, sink, sinkSpeed, turned, steer, was;

        public RcCar(Transform parent)
        {
            root = new GameObject("Car").transform;
            root.SetParent(parent, false);
            body = new Prop(root, "buggy0");
            for (int i = 0; i < 4; i++) wheels[i] = new Prop(root, "buggyFront");
        }

        public bool Shown { set => root.gameObject.SetActive(value); }
        /// <summary>Where its wheels touch the ground: the two at the back, for what they leave behind.</summary>
        public Vector2 Rear(int side) { float s = side == 0 ? 1f : -1f; var f = frames[Mathf.Max(0, model)]; var p = root.localRotation * new Vector3(-f.X * Size, 0f, s * f.Behind * Size * 0.95f) + root.localPosition; return new Vector2(p.x, p.z); }

        public void Look(Model which, int who)
        {
            if (model == (int)which && color == who) return;
            model = (int)which; color = who;
            var f = frames[model];
            body.Model = f.Name + who;
            for (int i = 0; i < 4; i++) wheels[i].Model = i < 2 ? f.Name + "Front" : f.Back;
        }

        /// <summary>On a stand, or wherever it does nothing but be looked at.</summary>
        public void Pose(Vector3 at, float yaw, float size, float wheel)
        {
            root.localPosition = at; root.localRotation = Quaternion.Euler(0f, -yaw, 0f); root.localScale = Vector3.one * size;
            body.Put(Vector3.zero, Quaternion.identity);
            steer = wheel;
            Wheels(0f);
        }

        /// <summary>No spring remembers anything.</summary>
        public void Jump() { pitch = pitchSpeed = roll = rollSpeed = sink = sinkSpeed = 0f; }
        public void Hit(float hard) { rollSpeed += Random.Range(-1f, 1f) * 160f * hard; pitchSpeed += Random.Range(-1f, 1f) * 90f * hard; }
        public void Land(float hard) => sinkSpeed -= 0.9f * hard;

        /// <summary>at: its middle, on the ground. high: how far above that it is. on, across: how fast it goes, ahead and to its left.</summary>
        public void Drive(Place place, Vector2 at, float high, float yaw, float wheel, float on, float across, bool flies, float up, float dt)
        {
            var f = frames[Mathf.Max(0, model)];
            float a = yaw * Mathf.Deg2Rad; Vector2 ahead = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), left = new Vector2(-ahead.y, ahead.x);
            float middle = RcLook.Height(place, at), front = 0f, behind = 0f, port = 0f;
            var track = Track.Of((int)place);
            for (int i = 0; i < 4; i++)
            {
                var p = at + ahead * ((i < 2 ? f.X : -f.X) * Size) + left * ((i % 2 == 0 ? 1f : -1f) * f.Front * Size);
                // What it stands on under each wheel: over the edge of a ramp there is nothing
                ground[i] = RcLook.Height(place, p) + (flies ? high : Mathf.Lerp(high, track.Height(p, ahead, out _), 0.85f));
                if (i < 2) front += ground[i] * 0.5f; else behind += ground[i] * 0.5f;
                port += (i % 2 == 0 ? 0.5f : -0.5f) * ground[i];
            }
            float tilt = flies ? Mathf.Clamp(up * 5f, -16f, 20f) : Mathf.Atan2(front - behind, 2f * f.X * Size) * Mathf.Rad2Deg, lean = flies ? 0f : Mathf.Atan2(port, 2f * f.Front * Size) * Mathf.Rad2Deg;
            // The body leans out of bends, back when it pulls away, and forward when it brakes
            float pull = dt > 0f ? Mathf.Clamp((on - was) / Mathf.Max(dt, 0.004f), -14f, 14f) : 0f;
            was = on;
            Spring(ref pitch, ref pitchSpeed, pull * 0.42f, dt); Spring(ref roll, ref rollSpeed, Mathf.Clamp(-wheel * on * 1.9f - across * 1.2f, -11f, 11f), dt); Spring(ref sink, ref sinkSpeed, 0f, dt);
            float stands = flies ? middle + high : (front + behind) * 0.5f;
            root.localPosition = new Vector3(at.x, stands, at.y);
            root.localRotation = Quaternion.Euler(0f, -yaw, 0f) * Quaternion.Euler(lean, 0f, tilt);
            root.localScale = Vector3.one * Size;
            sink = Mathf.Clamp(sink, -0.07f, 0.05f);
            body.Put(new Vector3(0f, sink, 0f), Quaternion.Euler(roll, 0f, pitch));
            steer = Mathf.Lerp(steer, wheel * 27f, 1f - Mathf.Exp(-24f * dt));
            Wheels(on * dt / Size);
        }

        /// <summary>gone: how far they have rolled, for a car of size 1.</summary>
        void Wheels(float gone)
        {
            var f = frames[Mathf.Max(0, model)];
            turned = Mathf.Repeat(turned + gone, 1000f);
            for (int i = 0; i < 4; i++)
            {
                bool first = i < 2; float r = first ? f.RFront : f.RBack, side = i % 2 == 0 ? 1f : -1f;
                wheels[i].Put(new Vector3(first ? f.X : -f.X, r, side * (first ? f.Front : f.Behind)), Quaternion.Euler(0f, first ? -steer : 0f, 0f) * Quaternion.Euler(0f, 0f, -turned / r * Mathf.Rad2Deg));
            }
        }

        static void Spring(ref float v, ref float speed, float to, float dt)
        {
            for (float left = dt; left > 0f; left -= 0.01f) { float h = Mathf.Min(left, 0.01f); speed += ((to - v) * 260f - speed * 17f) * h; v += speed * h; }
        }
    }
}
