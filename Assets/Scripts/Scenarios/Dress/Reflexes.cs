using Robed.Sim;
using UnityEngine;

namespace Robed
{
    /// <summary>What the hands at this machine want. A press between two steps of the game waits for the next one.</summary>
    public sealed class Reflexes
    {
        DressInput held;
        int tapped;

        /// <summary>What they put on, and whether they are done choosing.</summary>
        public int Robe;
        public bool Ready;

        public void Reset(Fighter p) { held = default; tapped = 0; Robe = p.Robe; Ready = false; }

        static int Buttons(in DressInput f) => (f.Light ? Keys.Light : 0) | (f.Heavy ? Keys.Heavy : 0) | (f.Guard ? Keys.Guard : 0) | (f.Dodge ? Keys.Dodge : 0) | (f.Focus ? Keys.Focus : 0) | (f.Take ? Keys.Take : 0);

        /// <summary>Once every picture.</summary>
        public void Read(in DressInput f) { held = f; tapped |= Buttons(f); }

        /// <summary>For one step of the game.</summary>
        public int Take()
        {
            var k = new Keys { Buttons = Buttons(held) | tapped, Way = held.Move, Robe = Robe, Ready = Ready };
            tapped = 0;
            return k.Pack();
        }
    }
}
