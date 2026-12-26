using System;

namespace Bridge.Sim
{
    /// <summary>What goes from the host to the joiner and to whoever watches, and how they keep up with it.</summary>
    public static class Online
    {
        const int Each = 6;
        public const int Size = 3 + 2 * Each;

        /// <summary>What the host picked stays on the host's machine until the cases are open. pace: how fast its clock runs, 0 while nothing moves.</summary>
        public static float[] Write(Deal deal, float pace, float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            int at = 0;
            into[at++] = (int)deal.Stage; into[at++] = deal.Since; into[at++] = pace;
            for (int i = 0; i < 2; i++)
            {
                var s = deal.Sides[i];
                bool told = i == 1 || deal.Open;
                into[at++] = told ? s.Full ? 1f : 0f : -1f;
                into[at++] = s.Ready ? 1f : 0f; into[at++] = s.Picks; into[at++] = s.Line; into[at++] = s.Said; into[at++] = s.Ago;
            }
            return into;
        }

        /// <summary>The joiner's copy. Its clock runs on between two messages, and leans towards the host's.</summary>
        public sealed class Follower
        {
            public readonly Deal Deal = new Deal(1);
            /// <summary>Something has been heard.</summary>
            public bool On { get; private set; }
            float pace, late;

            public Follower() { Deal.Sides[0].Known = false; }

            public void Receive(float[] data)
            {
                if (data == null || data.Length != Size) return;
                foreach (float v in data) if (float.IsNaN(v) || float.IsInfinity(v)) return;
                int at = 0;
                var stage = (Stage)Math.Max(0, Math.Min((int)Stage.Swap, (int)data[at++]));
                float since = data[at++];
                pace = Math.Max(0f, Math.Min(4f, data[at++]));
                late = since - Deal.Since;
                if (!On || stage != Deal.Stage || Math.Abs(late) > 0.35f) { Deal.Stage = stage; Deal.Since = since; late = 0f; }
                for (int i = 0; i < 2; i++)
                {
                    ref var s = ref Deal.Sides[i];
                    float full = data[at++];
                    s.Known = full >= 0f; s.Full = full != 0f;
                    s.Ready = data[at++] != 0f; s.Picks = (int)data[at++]; s.Line = Math.Max(-1, Math.Min(Lines.Count - 1, (int)data[at++])); s.Said = (int)data[at++]; s.Ago = data[at++];
                }
                On = true;
            }

            public void Run(float dt)
            {
                if (!On) return;
                float lean = late * Math.Min(1f, dt * 6f), by = Math.Max(0f, dt * pace + lean); // never backwards
                late -= lean;
                Deal.Since += by;
                for (int i = 0; i < 2; i++) Deal.Sides[i].Ago += dt * pace;
                // Only the host knows when the next stage begins.
                float end = Deal.Stage == Stage.Walk ? Rules.WalkTime : Deal.Stage == Stage.Talk ? Rules.TalkTime : Rules.SwapTime + 9f;
                Deal.Since = Math.Min(Deal.Since, end);
            }
        }
    }
}
