using System;

namespace Den.Sim
{
    /// <summary>What can be switched: the two lamps in the living room, each by itself, the one lamp that every other room has, the living room's ceiling fan with its light, and the basement's, which came last.</summary>
    public enum Lamp { Floor, Table, Nook, Kitchen, Hall, Bed, Garage, Fan, Cellar }

    /// <summary>
    /// A lamp's switch: every one of them has its own. A click turns it on or off, always as bright as it was set, and how bright that is goes in steps, on a bar.
    /// Each player has their own latest setting, with a number that says whose is newer: whoever touched it last has it their way, on every machine.
    /// </summary>
    public sealed class Dimmer
    {
        /// <summary>How many steps the bar has. The first is as dark as it gets without being off.</summary>
        public const int Steps = 10;
        /// <summary>How far up a lamp with a shade goes: any more than this is glaring. What lights a whole room goes all the way.</summary>
        public const int LampTop = 6;
        public static int TopOf(Lamp lamp) => lamp == Lamp.Floor || lamp == Lamp.Table ? LampTop : Steps;
        /// <summary>Cosy is how the room looks in its Blender picture (Art/Den/look.py room).</summary>
        public const float Least = 1f / Steps, Cosy = 0.5f;
        const int Most = 1 << 20;

        /// <summary>How bright a step is, and which step that is.</summary>
        public static float Bright(int step) => Math.Max(1, Math.Min(Steps, step)) / (float)Steps;
        public static int Step(float level) => Math.Max(1, Math.Min(Steps, (int)Math.Round(level * Steps)));

        struct Setting { public int Touch; public float Level; public bool On; }
        readonly Setting[] of = new Setting[Party.Most];

        /// <summary>The highest step that this one goes to.</summary>
        public readonly int Top;

        public Dimmer(int top = Steps) { Top = top; for (int p = 0; p < of.Length; p++) Forget(p); }

        Setting Now
        {
            get
            {
                var now = of[0];
                foreach (var s in of) if (s.Touch > now.Touch) now = s;
                return now;
            }
        }
        /// <summary>How bright it is whenever it's on.</summary>
        public float Level => Now.Level;
        public bool On => Now.On;
        /// <summary>How bright the lamps are: 0 to 1.</summary>
        public float Light => On ? Level : 0f;

        void Touch(int p, float level, bool on) => of[p] = new Setting { Touch = Math.Min(Most, Now.Touch + 1), Level = level, On = on };

        /// <summary>On or off, at once.</summary>
        public void Flip(int p) => Touch(p, Level, !On);

        /// <summary>How bright, 1 to Top. That turns it on as well, to see what it's like. False if it was like that already.</summary>
        public bool Set(int p, int step)
        {
            step = Math.Min(Top, step);
            if (On && Level == Bright(step)) return false;
            Touch(p, Bright(step), true);
            return true;
        }

        /// <summary>A new evening at home, with the lamps the way they were left.</summary>
        public void Load(float level)
        {
            for (int p = 0; p < of.Length; p++) Forget(p);
            of[0].Level = level >= Least && level <= 1f ? Math.Min(Bright(Top), level) : Cosy;
        }

        /// <summary>Someone has gone, but the light stays as it is: from now on it's how Player 1 has it.</summary>
        public void Leave(int p) { of[0] = Now; Forget(p); }

        void Forget(int p) { of[p] = new Setting { Level = Cosy, On = true }; }

        /// <summary>A player's own setting in two numbers for the other machine: below zero is off.</summary>
        public void Tell(int p, out float touch, out float level) { touch = of[p].Touch; level = of[p].On ? of[p].Level : -of[p].Level; }

        public void Hear(int p, float touch, float level) =>
            of[p] = new Setting { Touch = (int)Math.Max(0f, Math.Min(Most, touch)), Level = Math.Max(Least, Math.Min(Bright(Top), Math.Abs(level))), On = level > 0f };
    }
}
