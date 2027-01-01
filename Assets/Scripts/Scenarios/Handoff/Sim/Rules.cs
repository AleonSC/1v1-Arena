using System;

namespace Bridge.Sim
{
    /// <summary>Walk: they come out of the fog. Talk: they pick what's in their case, promise and lie. Swap: the cases change hands, and are opened.</summary>
    public enum Stage : byte { Walk, Talk, Swap }

    /// <summary>What a player can do while they talk.</summary>
    public enum Press : byte { None, Full, Empty, Promise, Doubt, Ready }

    /// <summary>The numbers to tune the wildcard with. Seconds, and points.</summary>
    public static class Rules
    {
        // ---- when it turns up

        /// <summary>How likely it is before a round that could be one.</summary>
        public const float Chance = 0.34f;
        /// <summary>The least number of normal rounds between two of them.</summary>
        public const int Apart = 3;

        /// <summary>
        /// Whether the next round is a handoff. played: how many rounds this match has had; since: normal ones since the last
        /// handoff; roll: 0 to 1. Not at match point, and not if it could win the match.
        /// </summary>
        public static bool Due(int played, int since, int red, int blue, int toWin, float roll) =>
            played >= 1 && since >= Apart && Math.Max(red, blue) <= toWin - 2 && roll < Chance;

        // ---- what it's worth

        /// <summary>Points for somebody who handed over a full case or an empty one, and got one of those back.</summary>
        public static int Gain(bool gaveFull, bool gotFull) => gotFull ? 1 : gaveFull ? -1 : 0;
        /// <summary>Nobody goes below zero.</summary>
        public static int Settle(int score, int gain) => Math.Max(0, score + gain);

        // ---- how long it takes

        public const float WalkTime = 3.2f, TalkTime = 20f;
        /// <summary>When both are ready, this is all that's left of the talking.</summary>
        public const float LastCall = 3f;
        /// <summary>The least time between two things that somebody says, and how long it stays over their head.</summary>
        public const float SayEvery = 0.9f, SayTime = 2.6f;

        // In the swap: they're there, and nobody lets go; the cases change hands, they're back, the lids go up, and it's over.
        public const float MeetAt = 1.0f, TradeAt = 2.1f, LeaveAt = 2.45f, BackAt = 3.55f, OpenAt = 4.9f, SwapTime = 8.8f;

        public const float Seconds = WalkTime + TalkTime + SwapTime;
    }

    /// <summary>What they can say. It means nothing, and that's the point of it.</summary>
    public static class Lines
    {
        public static readonly string[] Promises = { "Full case. Promise.", "Trust me.", "We both win here.", "Pinky swear!", "I'd never do that to you.", "Mine's full. Yours?" };
        public static readonly string[] Doubts = { "That looks light...", "Don't you dare.", "I remember last time.", "You're sweating.", "Show me your hands.", "You sure about that?" };
        public static int Count => Promises.Length + Doubts.Length;

        public static bool IsPromise(int line) => line >= 0 && line < Promises.Length;
        public static string Text(int line) => line < 0 || line >= Count ? "" : IsPromise(line) ? Promises[line] : Doubts[line - Promises.Length];
    }
}
