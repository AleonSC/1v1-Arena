using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>One drone on screen: how it leans, how its rotors turn, and the ribbons of light it leaves behind.</summary>
    public sealed class BuzzDrone
    {
        struct Piece { public Vector3 Left, Right; public float Age, Power; }

        const int Marks = 80;
        const float Far = 4f; // put further away than this it's simply there: about what it flies while a word is on its way
        /// <summary>Where the rotors are: Drone in Art/BuzzOff/pieces.py.</summary>
        static readonly Vector3 arm = new Vector3(0.112f, -0.006f, 0.108f);

        readonly BuzzLook.Mover body;
        readonly BuzzLook.Mover[] rotors = new BuzzLook.Mover[4];
        readonly Piece[] marks = new Piece[Marks];
        readonly Color color;
        Foresight.Slip slide;
        Vector3 seen, was;
        Vector2 turned, faced; // the same for where it points, yaw and pitch: how far that is still off, and what was shown
        Quaternion tumble = Quaternion.identity;
        float bank, tilt, spin, gone, yaw, age, sway;
        int last;
        bool shown = true, placed;

        /// <summary>Where it is in the picture, which way it flies, and how it leans in the bend.</summary>
        public Vector3 At { get; private set; }
        public Quaternion Turn { get; private set; }
        public float Bank => bank;
        /// <summary>The way it is held, leaning and all.</summary>
        public Quaternion Held { get; private set; } = Quaternion.identity;
        public float Power { get; private set; }

        public BuzzDrone(Transform root, int player, Color color)
        {
            this.color = color;
            body = new BuzzLook.Mover("Drone", root, color);
            body.At.name = "Drone " + (player + 1);
            for (int i = 0; i < 4; i++)
            {
                rotors[i] = new BuzzLook.Mover("Rotor", body.At);
                rotors[i].At.localPosition = new Vector3(i % 2 == 0 ? -arm.x : arm.x, arm.y, i < 2 ? arm.z : -arm.z);
            }
        }

        public void Reset() { placed = false; Fade(0f); for (int i = 0; i < Marks; i++) marks[i].Age = 9f; }

        /// <summary>So far from where it is in the race: see Foresight.IPicture.</summary>
        public Vector3 Off => slide.By;

        /// <summary>From one step to the next. True if it has been set back: then it's simply there.</summary>
        static bool Between(in Drone before, in Drone d, float t, out Vector3 at, out Vector2 points)
        {
            bool jump = (d.Pos - before.Pos).sqrMagnitude > 0.25f;
            at = jump ? d.Pos : Vector3.Lerp(before.Pos, d.Pos, t);
            points = jump ? new Vector2(d.Yaw, d.Pitch) : new Vector2(before.Yaw + Race.Apart(before.Yaw, d.Yaw) * t, Mathf.Lerp(before.Pitch, d.Pitch, t));
            return jump;
        }

        // See Foresight.IPicture
        public void Mark(in Drone before, in Drone d, float t)
        {
            Between(before, d, t, out var at, out var points);
            slide.Mark(at);
            seen = at + slide.By; faced = points + turned;
        }
        public void Settle(in Drone before, in Drone d, float t)
        {
            Between(before, d, t, out var at, out var points);
            slide.Settle(at, Far);
            turned = (seen - at).sqrMagnitude > Far * Far ? Vector2.zero : new Vector2(Race.Apart(points.x, faced.x), faced.y - points.y);
        }
        public void Fade(float left) { slide.Fade(left); turned *= left; }

        /// <summary>Out of sight for the camera that sits in it.</summary>
        public void Show(bool on)
        {
            if (on == shown) return;
            shown = on;
            body.Show(on);
            foreach (var r in rotors) r.Show(on);
        }

        public void Draw(in Drone before, in Drone d, float t, float time, float dt)
        {
            bool jump = Between(before, d, t, out var at, out var points);
            At = at + slide.By;
            float now = points.x + turned.x, pitch = points.y + turned.y;
            Turn = Quaternion.Euler(-pitch, now, 0f);
            if (!placed) { placed = true; yaw = now; was = At; }

            float ease(float speed) => 1f - Mathf.Exp(-speed * dt);
            float turning = dt > 1e-5f ? Mathf.Clamp(Race.Apart(yaw, now) / dt, -300f, 300f) : 0f;
            yaw = now;
            // It leans with the stick at once, and with the bend.
            bank = Mathf.Lerp(bank, d.Flying ? Mathf.Clamp(-turning * 0.20f - (d.Done ? 0f : d.Held.Fly.x * 18f), -58f, 58f) : 0f, ease(11f));
            float push = d.Boosting ? 30f : d.Held.Brake ? -14f : 9f + 9f * Mathf.InverseLerp(4f, Rules.Cruise, d.Speed);
            tilt = Mathf.Lerp(tilt, d.Flying ? push : 0f, ease(7f));
            Power = Mathf.Lerp(Power, d.State == State.Tumbling || d.Fizz > 0f ? 0.15f : d.Boosting ? 1f : 0.5f, ease(10f));
            sway += dt;
            // It flies with its nose down, and level rather than along a steep way: that's what holds it up.
            var level = Quaternion.Euler(-pitch * 0.62f, now, 0f);
            Held = level * Quaternion.Euler(tilt, 0f, bank);
            if (d.State == State.Tumbling) { tumble *= Quaternion.AngleAxis(1080f * dt, new Vector3(0.7f, 0.2f, 0.66f)); Held = level * tumble; }
            else tumble = Quaternion.Slerp(tumble, Quaternion.identity, ease(8f));
            float idle = 1f - Mathf.InverseLerp(0.5f, 4f, d.Speed);
            At += new Vector3(Mathf.Sin(sway * 2.1f), Mathf.Sin(sway * 3.3f + 1f), Mathf.Cos(sway * 1.7f)) * 0.014f * idle;

            gone = d.State == State.Held ? Mathf.Clamp01(d.Left / Rules.HoldTime) : Mathf.MoveTowards(gone, 0f, dt * 5f);
            body.At.localPosition = At;
            body.At.localRotation = Held;
            float u = BuzzLook.Along(d.S);
            bool safe = d.Safe > 0f && d.Flying && !d.Done;
            body.Light(u, (0.30f + 0.85f * Power) * (safe ? 0.65f + 0.35f * Mathf.Sin(time * 26f) : 1f) * (d.Fizz > 0f ? 0.5f + 0.5f * Mathf.Sin(time * 71f) : 1f), gone);
            spin += dt * (900f + 2300f * Power);
            for (int i = 0; i < 4; i++)
            {
                rotors[i].At.localRotation = Quaternion.Euler(0f, (i == 0 || i == 3 ? spin : -spin) + i * 40f, 0f);
                rotors[i].Light(u, 1f, gone);
            }

            // Its ribbons start at the rear rotors.
            for (int i = 0; i < Marks; i++) marks[i].Age += dt;
            if (jump || (At - was).sqrMagnitude > 1f) { marks[last].Age = 9f; was = At; }
            if ((At - was).sqrMagnitude < 0.012f) return;
            was = At;
            last = (last + 1) % Marks;
            marks[last] = new Piece { Left = At + Held * new Vector3(-arm.x, -0.02f, -arm.z - 0.05f), Right = At + Held * new Vector3(arm.x, -0.02f, -arm.z - 0.05f), Power = d.Flying ? Power : 0f };
        }

        /// <summary>The ribbons, as far as they haven't faded.</summary>
        public void Ribbons(Skate.Quads flat)
        {
            Vector3 l = At + Held * new Vector3(-arm.x, -0.02f, -arm.z), r = At + Held * new Vector3(arm.x, -0.02f, -arm.z);
            float before = Mathf.Max(0f, Power - 0.35f);
            for (int k = 0; k < Marks - 1; k++)
            {
                ref var m = ref marks[(last - k + Marks) % Marks];
                float lasts = 0.16f + 0.5f * Mathf.Max(0f, m.Power - 0.5f) * 2f, bright = Mathf.Clamp01(1f - m.Age / lasts);
                if (bright <= 0f || (m.Left - l).sqrMagnitude > 1f) break;
                float now = bright * bright * Mathf.Max(0.12f, m.Power - 0.3f) * 1.3f, w = 0.010f + 0.012f * m.Power;
                var up = Vector3.up * w;
                Color a = Clear(color, before), b = Clear(color, now);
                flat.Band(l - up, l + up, m.Left + up, m.Left - up, a, b);
                flat.Band(r - up, r + up, m.Right + up, m.Right - up, a, b);
                var side = Held * Vector3.right * w;
                flat.Band(l - side, l + side, m.Left + side, m.Left - side, a, b);
                flat.Band(r - side, r + side, m.Right + side, m.Right - side, a, b);
                l = m.Left; r = m.Right; before = now;
            }
        }

        static Color Clear(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 0f);
    }
}
