using Foresight;
using UnityEngine;

namespace Aces.Sim
{
    /// <summary>What a pilot does with their hands.</summary>
    public struct Stick
    {
        /// <summary>x: turn right, y: nose up. No longer than 1 each way.</summary>
        public Vector2 Fly;
        public bool Guns, Rocket, Boost, Brake, Roll, Flares;

        public int Buttons => (Guns ? 1 : 0) | (Rocket ? 2 : 0) | (Boost ? 4 : 0) | (Brake ? 8 : 0) | (Roll ? 16 : 0) | (Flares ? 32 : 0);
        public static Stick From(float x, float y, int buttons) => new Stick
        {
            Fly = new Vector2(x, y), Guns = (buttons & 1) != 0, Rocket = (buttons & 2) != 0, Boost = (buttons & 4) != 0, Brake = (buttons & 8) != 0, Roll = (buttons & 16) != 0, Flares = (buttons & 32) != 0,
        };

        /// <summary>What counts even if it was only pressed for a moment: all the buttons.</summary>
        public const long Taps = 63;

        void Through(ref Press p)
        {
            p.Do(ref Guns); p.Do(ref Rocket); p.Do(ref Boost); p.Do(ref Brake); p.Do(ref Roll); p.Do(ref Flares);
            p.Do(ref Fly, 16);
        }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Through(ref p); return s; }
    }

    /// <summary>One plane and all that is going on with it. Times are in seconds left.</summary>
    public sealed class Plane
    {
        public Vector3 Pos, Fwd = Vector3.forward, Up = Vector3.up;
        /// <summary>Pushed about by scrapes and hits, on top of flying ahead; and falling, once shot down.</summary>
        public Vector3 Knock;
        public float Speed = Rules.Cruise;
        /// <summary>Degrees a second: x to the right, y nose up.</summary>
        public Vector2 Turning;
        /// <summary>How far it leans over, degrees to the right. Only to look at: Up doesn't know of it.</summary>
        public float Lean;
        public float Hp = Rules.Health, Energy = 100f, Heat;
        public bool Boosting, Braking, Jammed;
        public float GunIn, RocketIn, RocketBack, Lock, RollLeft, RollIn, FlareIn, Safe, Hot, ScrapeIn;
        public int RollWay = 1, Rockets = Rules.Rockets, Kills, Barrel;
        /// <summary>Counts down to flying again after being shot down; 0 is in the air.</summary>
        public float Down;
        /// <summary>Shot down, and already in pieces.</summary>
        public bool Burst;
        /// <summary>Which of the places it comes back at, once that is settled, and which way it flies then.</summary>
        public int Next = -1;
        public Vector3 Facing;
        public Stick Held;
        public int Before; // the buttons one step ago

        public bool Flying => Down <= 0f;
        public bool Rolling => RollLeft > 0f;
        /// <summary>Its flares are burning: rockets go for those.</summary>
        public bool Flaring => FlareIn > Rules.FlareEvery - Rules.FlareFor;
        public Vector3 Right => Vector3.Cross(Up, Fwd);
        public Vector3 Vel => Flying ? Fwd * Speed + Knock : Knock;

        public void Sync(Tape t)
        {
            int what = (RollWay > 0 ? 1 : 0) | Barrel << 1 | Rockets << 2 | Kills << 5 | Next + 1 << 8 | Held.Buttons << 12;
            t.Do(ref what);
            RollWay = (what & 1) != 0 ? 1 : -1; Barrel = what >> 1 & 1; Rockets = what >> 2 & 7; Kills = what >> 5 & 7; Next = Mathf.Min((what >> 8 & 15) - 1, 11);
            var fly = Held.Fly;
            t.Do(ref fly);
            Held = Stick.From(fly.x, fly.y, Before = what >> 12 & 63);
            t.Do(ref Pos); t.Do(ref Fwd); t.Do(ref Up); t.Do(ref Speed); t.Do(ref Turning); t.Do(ref Lean); t.Do(ref Hp); t.Do(ref Energy);
            t.Open();
            t.Rare(ref Knock); t.Rare(ref Facing); t.Rare(ref Heat); t.Rare(ref GunIn); t.Rare(ref RocketIn); t.Rare(ref RocketBack); t.Rare(ref Lock); t.Rare(ref RollLeft); t.Rare(ref RollIn);
            t.Rare(ref FlareIn); t.Rare(ref Safe); t.Rare(ref Hot); t.Rare(ref ScrapeIn); t.Rare(ref Down); t.Rare(ref Boosting); t.Rare(ref Braking); t.Rare(ref Jammed); t.Rare(ref Burst);
            t.Close();
        }
    }

    public struct Bullet
    {
        public Vector3 Pos, Way;
        public float Left;
        public int Who;
        public bool Hot;
        /// <summary>On a machine that isn't the host's: the other one has only fired this if they still hold the trigger.</summary>
        public bool Guess;
    }

    public struct Rocket
    {
        public Vector3 Pos, Way;
        public float Speed, Left;
        public int Who;
        public bool Homing;
        /// <summary>On a machine that isn't the host's: it has reached the other plane, and flies along with that until the host says what comes of it.</summary>
        public bool Waits;

        public void Sync(Tape t)
        {
            if (!t.Writing || Left <= 0f) this = default;
            bool second = Who == 1;
            t.Open(); t.Rare(ref Pos); t.Rare(ref Way); t.Rare(ref Speed); t.Rare(ref Left); t.Rare(ref second); t.Rare(ref Homing); t.Close();
            Who = second ? 1 : 0;
        }
    }

    /// <summary>What hangs from a balloon.</summary>
    public enum Gift { Repair, Rockets, Guns }

    public struct Balloon
    {
        public Gift Gift;
        public int Spot;
        /// <summary>Until it floats up again; 0 is there.</summary>
        public float Back;

        public void Sync(Tape t)
        {
            int what = (int)Gift | Spot << 2;
            t.Do(ref what); t.Do(ref Back);
            Gift = (Gift)Mathf.Min(what & 3, 2); Spot = Mathf.Clamp(what >> 2, 0, World.Moorings.Length - 1);
        }
    }

    public enum Ev
    {
        Shot, Hit, Deflect, Chip, Spray,           // guns: fired, hit a plane, bounced off one rolling, hit rock, hit the sea
        Rocket, RocketHit, RocketMiss, Shaken, Empty,
        Locked, Roll, Jam, Scrape, Bump,
        Down, Boom, Back, Pop, Restock,
        Flares, Lured, FlaresBack,                 // dropped, blew up a rocket, ready again
    }

    /// <summary>Something that has just happened, for whoever draws it and makes it heard.</summary>
    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>Whose doing it is; for Hit, RocketHit, Deflect, Scrape, Down, Boom and Lured, who it happened to.</summary>
        public int Who;
        /// <summary>Where. For whatever goes along with their plane (OnThem) it is counted from that, so that it is still in the right place when it is heard of a moment later.</summary>
        public Vector3 At;

        public bool OnThem => Kind == Ev.Hit || Kind == Ev.Deflect || Kind == Ev.RocketHit || Kind == Ev.Shaken || Kind == Ev.Roll || Kind == Ev.Jam || Kind == Ev.Flares || Kind == Ev.Down || Kind == Ev.Bump;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5;
            t.Do(ref what); t.Do(ref At);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.FlaresBack); Who = what >> 5 & 1;
        }
    }
}
