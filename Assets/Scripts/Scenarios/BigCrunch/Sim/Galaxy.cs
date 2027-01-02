using Foresight;
using UnityEngine;

namespace Crunch.Sim
{
    /// <summary>A black hole and how it moves, with or without a god above it. Its planets are in the Swarm; here is only how many there are.</summary>
    public sealed class Galaxy
    {
        public readonly int Id;
        /// <summary>Which way it turns.</summary>
        public readonly int Spin;
        public bool God => Id < Rules.Gods;

        /// <summary>Whose it became, if it isn't there any more, or -1.</summary>
        public int Into = -1;
        public bool Alive => Into < 0;
        public Vector2 At, V;
        /// <summary>The black hole, in percent of what it can hold, and its radius.</summary>
        public float Mass, R;
        /// <summary>How many planets go round it.</summary>
        public int Count;
        /// <summary>It has just eaten: 0 to 1.</summary>
        public float Pulse;

        // ---- Only a god's
        public Stick Held;
        /// <summary>Length 1.</summary>
        public Vector2 Aim = Vector2.right;
        /// <summary>How far they have wound up, and how long ago they threw or used a power: from 1 down to 0.</summary>
        public float Wind, Threw, Cast;
        /// <summary>For each power: how long until it can be used, and how long it still works on this galaxy.</summary>
        public readonly float[] Wait = new float[Rules.Powers], On = new float[Rules.Powers];

        public Galaxy(int id)
        {
            Id = id;
            Spin = id % 2 == 0 ? 1 : -1;
            At = Rules.Starts[id];
            Mass = God ? Rules.Start : Rules.StrayStart;
            Count = God ? Rules.Each : Rules.Stray;
            Aim = id == 1 ? Vector2.left : Vector2.right;
            if (God) for (int k = 0; k < Rules.Powers; k++) Wait[k] = 3f + k * 1.5f;
            Shape();
        }

        public bool Has(Power p) => On[(int)p] > 0f;
        /// <summary>How wide the disc is for each of the ten steps that planets go round in, and out to where they do.</summary>
        public float Scale => Mathf.Max(0.16f, Mathf.Sqrt(Count / (float)Rules.Each)) * Rules.Wide / 10f;
        public float Out => R + 0.7f + 10f * Scale;
        /// <summary>How hard it pulls at what flies by.</summary>
        public float Pull => 13f * (Mass + 12f);
        /// <summary>How hard it holds on to its planets.</summary>
        public float Grip => (Mass + 14f) * (God ? 3f : 1f) * (Has(Power.Lead) ? Rules.LeadGrip : 1f);
        public void Shape() => R = 0.8f + Mass * 0.021f;
        /// <summary>How fast they throw by now.</summary>
        public float Speed => (Rules.Throw + Rules.ThrowMore * Wind) * (Has(Power.Swift) ? Rules.SwiftThrow : 1f);
        /// <summary>How many planets they are holding by now, if there are enough.</summary>
        public int Wants => Mathf.RoundToInt(Mathf.Min(Rules.Takes + Rules.TakesMore * Wind, Count * Rules.TakesPart + Rules.TakesLeast));

        public void Sync(Tape t)
        {
            t.Do(ref Into); t.Do(ref At); t.Do(ref V); t.Do(ref Mass); t.Do(ref R); t.Do(ref Count);
            Into = Mathf.Clamp(Into, -1, Rules.Galaxies - 1); Count = Mathf.Clamp(Count, 0, Rules.Planets);
            t.Open(); t.Rare(ref Pulse); t.Rare(ref Wind); t.Rare(ref Threw); t.Rare(ref Cast);
            for (int k = 0; k < Rules.Powers; k++) { t.Rare(ref Wait[k]); t.Rare(ref On[k]); }
            t.Close();
            if (!God) return;
            t.Do(ref Aim);
            long all = Held.Pack();
            int low = (int)(all & 0xFFFFFF), high = (int)(all >> 24);
            t.Do(ref low); t.Do(ref high);
            if (!t.Writing) Held = Stick.Unpack((long)high << 24 | (uint)low);
        }
    }
}
