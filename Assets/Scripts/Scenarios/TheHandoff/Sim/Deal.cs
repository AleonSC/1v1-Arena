using System;

namespace Bridge.Sim
{
    /// <summary>One side of the deal.</summary>
    public struct Side
    {
        /// <summary>What's in the case they brought. It is, unless they say otherwise.</summary>
        public bool Full;
        /// <summary>Whether this machine knows that: online, the joiner's doesn't until the cases are open.</summary>
        public bool Known;
        public bool Ready;
        /// <summary>How often they've picked, whatever it was. It's all that anybody else gets to see of it.</summary>
        public int Picks;
        /// <summary>What they said last, or -1; how often they've said something; and how long ago.</summary>
        public int Line, Said;
        public float Ago;
    }

    /// <summary>The handoff itself: two players, two cases, twenty seconds of talk.</summary>
    public sealed class Deal
    {
        public Stage Stage;
        /// <summary>Seconds since the stage began.</summary>
        public float Since;
        public readonly Side[] Sides = new Side[2];
        readonly Random dice;

        public Deal(int seed)
        {
            dice = new Random(seed);
            for (int i = 0; i < 2; i++) Sides[i] = new Side { Full = true, Known = true, Line = -1, Ago = 99f };
        }

        /// <summary>What's left of the talking.</summary>
        public float Left => Stage == Stage.Walk ? Rules.TalkTime : Stage == Stage.Talk ? Math.Max(0f, Rules.TalkTime - Since) : 0f;
        public bool LastCall => Stage == Stage.Talk && Left <= Rules.LastCall;
        /// <summary>The lids are up.</summary>
        public bool Open => Stage == Stage.Swap && Since >= Rules.OpenAt && Sides[0].Known && Sides[1].Known;
        public bool Over => Stage == Stage.Swap && Since >= Rules.SwapTime;

        public int Gain(int who) => Rules.Gain(Sides[who].Full, Sides[1 - who].Full);
        /// <summary>Both cases were full.</summary>
        public bool Trusted => Sides[0].Full && Sides[1].Full;
        /// <summary>The only one who sold the other out, or -1.</summary>
        public int Seller => Sides[0].Full == Sides[1].Full ? -1 : Sides[0].Full ? 1 : 0;

        /// <summary>Whether it did anything.</summary>
        public bool Do(int who, Press press)
        {
            if (Stage != Stage.Talk || press == Press.None) return false;
            ref var s = ref Sides[who];
            switch (press)
            {
                case Press.Full: case Press.Empty:
                    s.Full = press == Press.Full;
                    s.Picks++;
                    return true;
                case Press.Ready:
                    if (LastCall) return false;
                    s.Ready = !s.Ready;
                    if (Sides[0].Ready && Sides[1].Ready) Since = Math.Max(Since, Rules.TalkTime - Rules.LastCall);
                    return true;
                default:
                    if (s.Ago < Rules.SayEvery) return false;
                    int first = press == Press.Promise ? 0 : Lines.Promises.Length, many = press == Press.Promise ? Lines.Promises.Length : Lines.Doubts.Length;
                    int line = first + dice.Next(many);
                    if (line == s.Line) line = first + (line - first + 1) % many;
                    s.Line = line; s.Said++; s.Ago = 0f;
                    return true;
            }
        }

        public void Step(float dt)
        {
            Since += dt;
            for (int i = 0; i < 2; i++) Sides[i].Ago += dt;
            if (Stage == Stage.Walk && Since >= Rules.WalkTime) Next(Rules.WalkTime);
            if (Stage == Stage.Talk && Since >= Rules.TalkTime) Next(Rules.TalkTime);
        }

        void Next(float took) { Stage++; Since -= took; }
    }
}
