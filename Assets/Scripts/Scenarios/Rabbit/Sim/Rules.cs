using UnityEngine;

namespace Rabbit.Sim
{
    /// <summary>Every number that decides how Rabbit Hole plays. Metres and seconds.</summary>
    public static class Rules
    {
        public const int StepsPerSecond = 120;
        public const float Dt = 1f / StepsPerSecond;

        public const int Hearts = 3;
        /// <summary>From the middle of the hole to its papered wall, and how far out anybody can fly.</summary>
        public const float Radius = 10f, Reach = 9f;

        // ---- Steering
        /// <summary>As fast as anybody flies sideways, and how quickly they get to that: the share of what is missing, a second.</summary>
        public const float Speed = 17f, Answer = 9f;
        /// <summary>They have just jumped in: it takes them so many seconds until they can steer at all, and as many again until they are good at it.</summary>
        public const float Leap = 0.35f;
        /// <summary>How big somebody is: for what is in the way, and for each other. The rest of them bends out of the way.</summary>
        public const float Body = 0.47f, Apart = 2f;
        /// <summary>How much of their speed goes over when they bump into each other, and from what speed on it's worth a noise.</summary>
        public const float Bounce = 0.95f, BumpFrom = 6f;

        // ---- Hitting something
        /// <summary>Seconds that nothing can hurt them after losing a heart.</summary>
        public const float Safe = 1.7f;
        /// <summary>How big a hole they leave in it.</summary>
        public const float Hole = 2f;
        public const float Thick = 1.3f;

        // ---- How it gets harder on the way down
        public const float StartSpeed = 27f, DeepSpeed = 74f;
        /// <summary>The depth by which about two thirds of all that has happened.</summary>
        public const float DeepAt = 2600f;
        /// <summary>From here on it never stops getting faster, and what is in the way comes closer together: nobody can fall for ever.</summary>
        public const float EndlessFrom = 6000f, EndlessSpeed = 0.004f, EndlessGap = 0.00006f, LeastGap = 0.5f;
        public const float FirstWall = 95f;
        /// <summary>Seconds from one to the next, at the top and further down.</summary>
        public const float Gap = 1.95f, DeepGap = 1.2f;
        /// <summary>How far down they are known, and how far above they are forgotten.</summary>
        public const float Ahead = 260f, Behind = 25f;
        public const int Walls = 10;

        /// <summary>0 at the top, towards 1 the deeper it is.</summary>
        public static float Hard(float depth) => 1f - Mathf.Exp(-Mathf.Max(0f, depth) / DeepAt);
        public static float Falling(float depth) => Mathf.Lerp(StartSpeed, DeepSpeed, Hard(depth)) + Mathf.Max(0f, depth - EndlessFrom) * EndlessSpeed;
        /// <summary>Metres to the next one.</summary>
        public static float Next(float depth) => Falling(depth) * Mathf.Max(LeastGap, Mathf.Lerp(Gap, DeepGap, Hard(depth)) - Mathf.Max(0f, depth - EndlessFrom) * EndlessGap);
    }
}
