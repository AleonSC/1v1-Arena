using System;

namespace Den.Sim
{
    /// <summary>What can be switched: the two lamps in the living room, each by itself, and the one lamp that every other room has.</summary>
    public enum Lamp { Floor, Table, Nook, Kitchen, Hall, Bed, Garage }

    /// <summary>
    /// A lamp's switch: every one of them has its own. A tap turns it on or off, holding it slides it down, and the next time up again.
    /// Each player has their own latest setting, with a number that says whose is newer: whoever touched it last has it their way, on every machine.
    /// </summary>
    public sealed class Dimmer
    {
        /// <summary>Cosy is how the room looks in its Blender picture (Art/Den/look.py room).</summary>
        public const float Least = 0.1f, Cosy = 0.5f, Wait = 0.28f, Pace = 0.45f;
        const int Most = 1 << 20;

        struct Setting { public int Touch; public float Level; public bool On; }
        readonly Setting[] of = new Setting[Party.Most];
        readonly float[] held = new float[Party.Most]; // for how long, or -1
        readonly float[] way = new float[Party.Most];  // which way it slides, or 0
        bool rise;

        public Dimmer() { for (int p = 0; p < of.Length; p++) Forget(p); }

        Setting Now
        {
            get
            {
                var now = of[0];
                foreach (var s in of) if (s.Touch > now.Touch) now = s;
                return now;
            }
        }
        public float Level => Now.Level;
        public bool On => Now.On;
        /// <summary>How bright the lamps are: 0 to 1.</summary>
        public float Light => On ? Level : 0f;
        public bool Sliding(int p) => way[p] != 0f;

        void Touch(int p, float level, bool on) => of[p] = new Setting { Touch = Math.Min(Most, Now.Touch + 1), Level = level, On = on };

        /// <summary>A hand on the switch. What it does depends on how long it stays there.</summary>
        public void Press(int p) { held[p] = 0f; way[p] = 0f; }

        /// <summary>Every frame. down: they still hold it. True when they're done with it.</summary>
        public bool Step(int p, bool down, float dt)
        {
            if (held[p] < 0f) return false;
            if (!down)
            {
                if (way[p] == 0f) Touch(p, Level, !On);
                held[p] = -1f; way[p] = 0f;
                return true;
            }
            held[p] += dt;
            if (held[p] < Wait) return false;
            if (way[p] == 0f)
            {
                if (!On) { Touch(p, Least, true); rise = true; } // from dark there's only up
                else Touch(p, Level, true);
                if (Level <= Least + 0.01f) rise = true;
                else if (Level >= 0.99f) rise = false;
                way[p] = rise ? 1f : -1f;
                rise = !rise;
            }
            of[p].Level = Math.Max(Least, Math.Min(1f, of[p].Level + way[p] * Pace * dt));
            return false;
        }

        /// <summary>A new evening at home, with the lamps the way they were left.</summary>
        public void Load(float level)
        {
            for (int p = 0; p < of.Length; p++) Forget(p);
            of[0].Level = level >= Least && level <= 1f ? level : Cosy;
        }

        /// <summary>Someone has gone, but the light stays as it is: from now on it's how Player 1 has it.</summary>
        public void Leave(int p) { of[0] = Now; Forget(p); }

        void Forget(int p) { of[p] = new Setting { Level = Cosy, On = true }; held[p] = -1f; way[p] = 0f; }

        /// <summary>A player's own setting in two numbers for the other machine: below zero is off.</summary>
        public void Tell(int p, out float touch, out float level) { touch = of[p].Touch; level = of[p].On ? of[p].Level : -of[p].Level; }

        public void Hear(int p, float touch, float level) =>
            of[p] = new Setting { Touch = (int)Math.Max(0f, Math.Min(Most, touch)), Level = Math.Max(Least, Math.Min(1f, Math.Abs(level))), On = level > 0f };
    }
}
