using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sim
{
    /// <summary>One plastic soldier.</summary>
    public sealed class Man
    {
        public readonly int Id, Side, Squad, N;
        public readonly Kind Kind;
        public Act Act;
        public Vector2 At;
        public float Yaw, Health;
        /// <summary>How long he has been doing what he does. SinceShot: also counts for Mom.</summary>
        public float ActT, SinceShot = 9f;
        /// <summary>0 to 1: melted. And for how long he can still be seen, if he's a crawler.</summary>
        public float Heat, Shown;
        /// <summary>He has covered some ground this step.</summary>
        public bool Moves;

        internal float Load, Lit, Think, Wet;
        internal int Target = -1;
        public Vector2 Slot;
        /// <summary>His place on the train, or -1; and whether he sits on it yet.</summary>
        public int Seat = -1;
        public bool Aboard;
        /// <summary>He's on it, or about to jump: nothing is in his way.</summary>
        internal bool Climbs => Seat >= 0 && Way.Count <= 1;
        public readonly List<Vector2> Way = new List<Vector2>();

        /// <summary>The one with the mine detector.</summary>
        public bool Sweeps => Kind == Kind.Rifles && N == Rules.Men - 1;
        public bool Here => Act != Act.Gone;
        public bool Fit => Act != Act.Gone && Act != Act.Held && Act != Act.Down;
        /// <summary>Whether the other side knows where he is.</summary>
        public bool Seen => Kind != Kind.Crawlers || Shown > 0f;

        public Man(int id)
        {
            Id = id;
            Side = id / Rules.PerSide;
            Squad = id % Rules.PerSide / Rules.Men;
            N = id % Rules.Men;
            Kind = (Kind)Squad;
        }

        internal void Do(Act what) { if (Act == what) return; Act = what; ActT = 0f; }

        public void Appear(Vector2 at, float yaw)
        {
            At = Slot = at; Yaw = yaw; Health = Rules.Health; Heat = Shown = Lit = Wet = 0f; Seat = -1; Aboard = false; SinceShot = 9f; Target = -1; Moves = false;
            Way.Clear();
            Act = Act.Stand; ActT = 0f;
        }
    }

    public sealed class Squad
    {
        public readonly Kind Kind;
        /// <summary>Where it was sent.</summary>
        public Vector2 Goal;
        /// <summary>Seconds until its special is ready again; until it's back on the floor; and since Mom's hand has it, below 0 if she hasn't.</summary>
        public float Wait, Away, Hand = -1f;
        /// <summary>It's away because Mom put it in the box, not because it was wiped out.</summary>
        public bool Tidied;
        /// <summary>It was told to take the train.</summary>
        public bool Rides;
        /// <summary>How many are still to come out of the box, one after the other.</summary>
        internal int Coming;
        internal float Next;

        public Squad(Kind kind) => Kind = kind;
    }

    public sealed class Side
    {
        public float Points;
        /// <summary>Soldiers left in the box.</summary>
        public int Reserve = Rules.Reserve;
        /// <summary>Nobody moves a muscle.</summary>
        public bool Frozen;
        public readonly Squad[] Squads = { new Squad(Kind.Rifles), new Squad(Kind.Rockets), new Squad(Kind.Crawlers) };
    }

    /// <summary>A mine on the carpet. Found: by the other side's man with the detector; it does no harm then.</summary>
    public struct Mine
    {
        public bool Here, Found;
        public int Side;
        public Vector2 At;
        /// <summary>How long it has been lying there, or since it was found.</summary>
        public float Age;
    }

    /// <summary>A rocket or a grenade on its way.</summary>
    struct Missile
    {
        public Happening Kind;
        public int Side;
        public Vector2 To;
        public float Left;
    }
}
