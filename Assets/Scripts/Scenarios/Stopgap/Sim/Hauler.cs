using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>How something is carried: straight ahead, across, or standing up.</summary>
    public enum Hold : byte { Ahead, Across, Up }

    /// <summary>What letting go would come to: nothing special, a bridge, or something that is too short for one.</summary>
    public enum Laid : byte { No, Safe, Short }

    /// <summary>A bridge that isn't there yet. Near and Far: where its ends would lie on the ground.</summary>
    public struct Plan
    {
        public Laid How;
        public Vector3 Near, Far;
        /// <summary>How the thing in their hands would lie.</summary>
        internal Vector3 At;
        internal Quaternion Face;
    }

    /// <summary>One of the two in a hurry.</summary>
    public sealed class Hauler
    {
        public Body Body;
        public Legs Legs;
        public float Yaw, Pitch;
        public bool Grounded;
        /// <summary>What they stand on.</summary>
        public Body Under;

        public Hands Hands;
        public Hold Hold;
        /// <summary>Which end is out ahead: 1 the far end of its z, -1 the near one.</summary>
        public int End = 1;
        public Body Held => Hands?.B;
        /// <summary>Everything in their hands: what they hold, and what is taped to it.</summary>
        public readonly List<Body> Crew = new List<Body>();
        /// <summary>What was let go of a moment ago and may still be in the way.</summary>
        public readonly List<Body> Ghosts = new List<Body>();
        /// <summary>What all of it weighs, and how far it goes from the end in their hands to the other.</summary>
        public float Heft, Long;
        /// <summary>How thick the thickest part of it is, if it is taped together.</summary>
        internal float Thick;
        /// <summary>Where it would lie if they let go now.</summary>
        public Plan Plan;

        public int Tape = Rules.Tape;
        /// <summary>0 to 1 while they wind up for a throw.</summary>
        public float Wind;
        /// <summary>Seconds of reeling left, and seconds since the arms last did something.</summary>
        public float Reel, SinceShove = 9f, SinceThrow = 9f, SinceGrab = 9f, SinceTape = 9f;
        /// <summary>Over the edge. After Back seconds they are on the rim again.</summary>
        public bool Fallen;
        public float Back;
        /// <summary>Inside, door shut.</summary>
        public bool Relieved;
        /// <summary>How far across they have ever stood, in metres, and the farthest pillar (-1 none, 3 the far rim).</summary>
        public float Best;
        public int Rock = -1;
        /// <summary>How fast they walk over the ground: the picture's legs go by it.</summary>
        public float Pace;

        /// <summary>Which way what they hold is meant to point, with its top up.</summary>
        internal Quaternion Frame = Quaternion.identity;
        /// <summary>Which of its sides is up. Once something is taped to it, that stays so.</summary>
        internal int Way;
        internal float NoLegs, Air, Lost, AimYaw, AimPitch, Winded, LagWas;
        internal bool GrabWas, ThrowWas, TurnWas, TapeWas, JumpWas, Winding;

        public static readonly float Middle = (Rules.StepUp + Rules.Tall) * 0.5f;
        /// <summary>The soles of their feet.</summary>
        public Vector3 At => Body.At - new Vector3(0f, Middle, 0f);
        public Vector3 Going => Body.Going;
        public Vector3 Eye => Body.At + new Vector3(0f, Rules.Eye - Middle, 0f);
        public Vector3 Look => Geo.Way(Yaw, Pitch);
        public Junk Load => Held != null ? Junk.Of(Held.Tag) : null;
        /// <summary>Where the hands go on something, as it sees that itself.</summary>
        public static Vector3 HandsOn(Junk j, Hold hold, int end)
        {
            float tail = Mathf.Clamp(j.Length * Rules.Tail, Rules.TailLeast, Rules.TailMost);
            return hold == Hold.Ahead ? new Vector3(0f, 0f, end * (tail - j.Half.z)) : hold == Hold.Across ? Vector3.zero : new Vector3(0f, 0f, end * Mathf.Min(0f, 0.8f - j.Half.z));
        }
        /// <summary>How fast something of so many kilos leaves the hands, and which way.</summary>
        public static float Throws(float mass, float wind)
        {
            float hard = Mathf.Lerp(Rules.ThrowTap, 1f, wind);
            return Mathf.Min(Rules.ThrowMost * hard, Rules.ThrowPush * hard / mass);
        }
        public static Vector3 ThrowWay(float yaw, float pitch) => Geo.Way(yaw, Mathf.Min(80f, pitch + 7f));
        public bool Free => !Fallen && !Relieved;
    }
}
