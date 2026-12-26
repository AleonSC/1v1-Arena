using Push.Sim;
using UnityEngine;

namespace Push
{
    /// <summary>What one player's hands want: where the chute should go, and which buttons are down. A press waits until a step of the game has taken it.</summary>
    public sealed class PushHands
    {
        // Which of the buttons that Controls knows each Act is on (see FpsInput.Spells). F shoots as well
        static readonly int[] On = { 1 | 1 << 5, 1 << 7, 1 << 1, 1 << 2, 1 << 3, 1 << 4 };
        const float PerDegree = 0.030f;

        int held, pressed;
        readonly int[] count = new int[(int)Act.Count], heard = new int[(int)Act.Count];

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        /// <summary>-1 to 1, to their own right.</summary>
        public float X { get; private set; }

        public void Reset() { X = 0f; held = pressed = 0; for (int k = 0; k < heard.Length; k++) heard[k] = -1; }

        /// <summary>Once every picture.</summary>
        public void Read(FpsInput f, float dt)
        {
            float push = f.Move.x;
            X = Mathf.Clamp(X + push * dt * Rules.ChuteRun / Rules.ChuteReach + f.Look.x * PerDegree, -1f, 1f);
            int now = 0, fresh = 0;
            for (int k = 0; k < On.Length; k++)
            {
                if ((f.Spells & On[k]) != 0) now |= 1 << k;
                if ((f.Cast & On[k]) != 0) fresh |= 1 << k;
            }
            fresh |= now & ~held;
            for (int k = 0; k < On.Length; k++) if ((fresh & (1 << k)) != 0) count[k]++;
            held = now;
            pressed |= fresh;
        }

        /// <summary>For the next steps of the game.</summary>
        public Stick Take()
        {
            var s = new Stick { X = X, Held = held | pressed };
            pressed = 0;
            return s;
        }

        // What the joiner sends: which round it is for, where the chute is, what is held, and how often each went down
        public const int Size = 3 + (int)Act.Count;

        public void Write(float[] d, int round) { d[0] = round; d[1] = X; d[2] = held; for (int k = 0; k < count.Length; k++) d[3 + k] = count[k]; }

        /// <summary>The host's side of that. A press that fell between two updates still counts.</summary>
        public void Hear(float[] d)
        {
            for (int i = 1; i < Size; i++) if (float.IsNaN(d[i])) return;
            X = Mathf.Clamp(d[1], -1f, 1f);
            held = (int)Mathf.Clamp(d[2], 0f, 63f);
            for (int k = 0; k < heard.Length; k++)
            {
                int n = (int)Mathf.Clamp(d[3 + k], 0f, 1e6f);
                if (heard[k] >= 0 && n > heard[k]) pressed |= 1 << k;
                heard[k] = n;
            }
        }
    }
}
