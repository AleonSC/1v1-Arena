using Fair.Sim;
using UnityEngine;

namespace Fair
{
    /// <summary>
    /// What one player's hands want. A mouse points wherever it likes. Pads and keys start slowly and then pick up speed, get heavier
    /// over something that can be hit, and drift onto it. Presses wait until the next step of the game takes them.
    /// </summary>
    public sealed class Hands
    {
        const int Buttons = 4;
        Vector2 move;
        float idle, going;
        int held, pressed;
        readonly int[] presses = new int[Buttons], heard = new int[Buttons];
        bool met;
        Act act;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        /// <summary>How often they've pulled the trigger, all in all.</summary>
        public int Shots => presses[0];
        public bool Firing => (held & 1) != 0;

        public void Reset() { move = Vector2.zero; Yaw = Pitch = idle = going = 0f; held = pressed = 0; act = Act.Booth; }

        /// <summary>Once every picture. mouse: it's in charge of the aim.</summary>
        public void Read(FpsInput f, Game g, int who, bool mouse, float dt)
        {
            var p = g.P[who];
            // Over the hoop they look straight down, and that begins in the middle; so does whatever comes after
            if (p.Act != act) { if (p.Act == Act.Perch || act == Act.Perch) Yaw = Pitch = 0f; act = p.Act; }
            bool still = p.Act == Act.Booth || p.Act == Act.Perch;
            var look = f.Look;
            if (!mouse)
            {
                bool pushing = look.sqrMagnitude > 1e-6f;
                idle = pushing ? 0f : idle + dt;
                going = pushing ? Mathf.Min(1f, going + dt / 0.35f) : 0f;
                look *= Mathf.Lerp(0.3f, 1f, going) * (still ? 0.42f : 0.62f);
                // At the booth nobody walks, so the other stick aims as well
                if (p.Act == Act.Booth) look += f.Move * (dt * 26f);
                if (Nearest(g, p, out var off, out float size) && off.magnitude < size + 3.2f)
                {
                    float near = Mathf.InverseLerp(size + 3.2f, size, off.magnitude);
                    look *= 1f - 0.5f * near;
                    look += Vector2.ClampMagnitude(off, 1f) * (near * dt * (idle < 0.5f ? 7f : 3f));
                }
                else if (!still && !g.There[who] && idle > 0.6f && move.sqrMagnitude > 0.1f)
                {
                    Yaw = Mathf.MoveTowards(Yaw, 0f, dt * 55f); Pitch = Mathf.MoveTowards(Pitch, 0f, dt * 40f);
                }
            }
            else if (still) look *= 0.8f; // it's a close-up
            Game.Limits(p, out float side, out float low, out float high);
            Yaw = Mathf.Clamp(Yaw + look.x, -side, side);
            Pitch = Mathf.Clamp(Pitch + look.y, low, high);
            move = f.Move;
            int was = held;
            held = new Stick { Fire = f.Fire, Jump = f.JumpHeld || f.Jump, Shove = f.Aim, Reload = f.Reload }.Buttons;
            pressed |= held;
            for (int i = 0; i < Buttons; i++) if ((held & ~was & 1 << i) != 0) presses[i]++;
        }

        /// <summary>What can be hit closest to where they aim: how many degrees to the right and up it is, and how large.</summary>
        bool Nearest(Game g, Toon p, out Vector2 off, out float size)
        {
            Vector3 eye = g.Eye(p);
            Vector2 best = default; float least = 99f, big = 0f;
            void Try(Vector3 at, float r)
            {
                var d = at - eye;
                bool down = p.Act == Act.Perch;
                float far = down ? -d.y : d.z;
                if (far < 1f || far > 45f) return;
                var to = down ? new Vector2(Mathf.Atan2(d.x, far), Mathf.Atan2(d.z, far)) * Mathf.Rad2Deg : new Vector2(Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)) * Mathf.Rad2Deg;
                to -= new Vector2(Yaw, Pitch);
                float a = Mathf.Atan2(r, far) * Mathf.Rad2Deg, m = to.magnitude - a;
                if (m < least) { least = m; best = to; big = a; }
            }
            if (g.Faces(p) && g.Stop != Stop.Hammer) for (int i = 0; i < Game.Most; i++) if (g.Main[i].State != 0 && g.Open(i) && g.Spot(i, out var at, out float r)) Try(at, p.Act == Act.Perch ? r * 0.4f : r);
            if (g.Faces(p) && g.Stop == Stop.Hammer) Try(Track.Pad, Track.PadSize);
            for (int i = 0; i < Track.Strays; i++) if (g.Strays[i].State == 1) Try(Track.Stray(g.At, i, g.Since), Track.StraySize(g.At));
            for (int i = 0; i < Game.Souls; i++) if (g.Ghosts[i].On && g.Ghosts[i].T > Ghost.Safe) Try(g.Ghosts[i].At, Ghost.Radius);
            if (g.Peek.State == 2) Try(g.HatAt + Vector3.up * 0.13f, 0.27f);
            off = best; size = big;
            return least < 90f;
        }

        // What the joiner sends: which round it is for, where they aim, where they push, what they hold, and how often each button went down,
        // all in all, so that no press gets lost.
        public const int Size = 6 + Buttons;

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = Yaw; d[2] = Pitch; d[3] = move.x; d[4] = move.y; d[5] = held;
            for (int i = 0; i < Buttons; i++) d[6 + i] = presses[i];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            for (int i = 1; i < Size; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return;
            Yaw = Mathf.Clamp(d[1], -90f, 90f);
            Pitch = Mathf.Clamp(d[2], -90f, 90f);
            move = Vector2.ClampMagnitude(new Vector2(d[3], d[4]), 1f);
            held = (int)d[5] & (1 << Buttons) - 1;
            pressed |= held;
            for (int i = 0; i < Buttons; i++)
            {
                int n = (int)d[6 + i];
                if (met && n > heard[i]) pressed |= 1 << i;
                heard[i] = n;
            }
            met = true;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, Pitch, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
