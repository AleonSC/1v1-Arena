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
        public Stick Held;
        public int Before; // the buttons one step ago

        public bool Flying => Down <= 0f;
        public bool Rolling => RollLeft > 0f;
        /// <summary>Its flares are burning: rockets go for those.</summary>
        public bool Flaring => FlareIn > Rules.FlareEvery - Rules.FlareFor;
        public Vector3 Right => Vector3.Cross(Up, Fwd);
        public Vector3 Vel => Flying ? Fwd * Speed + Knock : Knock;

        public const int Size = 40;

        public int Save(float[] d, int at)
        {
            void V(Vector3 v) { d[at++] = v.x; d[at++] = v.y; d[at++] = v.z; }
            V(Pos); V(Fwd); V(Up); V(Knock);
            d[at++] = Speed; d[at++] = Turning.x; d[at++] = Turning.y; d[at++] = Lean;
            d[at++] = Hp; d[at++] = Energy; d[at++] = Heat;
            d[at++] = (Boosting ? 1 : 0) | (Braking ? 2 : 0) | (Jammed ? 4 : 0) | (Burst ? 8 : 0);
            d[at++] = GunIn; d[at++] = RocketIn; d[at++] = RocketBack; d[at++] = Lock; d[at++] = RollLeft; d[at++] = RollIn; d[at++] = Safe; d[at++] = Hot; d[at++] = ScrapeIn;
            d[at++] = RollWay; d[at++] = Rockets; d[at++] = Kills; d[at++] = Barrel; d[at++] = Down;
            d[at++] = Held.Fly.x; d[at++] = Held.Fly.y; d[at++] = Held.Buttons; d[at++] = Before; d[at++] = FlareIn;
            return at + 1; // room for more
        }

        public int Load(float[] d, int at)
        {
            Vector3 V() { var v = new Vector3(d[at], d[at + 1], d[at + 2]); at += 3; return v; }
            Pos = V(); Fwd = V(); Up = V(); Knock = V();
            Speed = d[at++]; Turning.x = d[at++]; Turning.y = d[at++]; Lean = d[at++];
            Hp = d[at++]; Energy = d[at++]; Heat = d[at++];
            int flags = (int)d[at++];
            Boosting = (flags & 1) != 0; Braking = (flags & 2) != 0; Jammed = (flags & 4) != 0; Burst = (flags & 8) != 0;
            GunIn = d[at++]; RocketIn = d[at++]; RocketBack = d[at++]; Lock = d[at++]; RollLeft = d[at++]; RollIn = d[at++]; Safe = d[at++]; Hot = d[at++]; ScrapeIn = d[at++];
            RollWay = (int)d[at++]; Rockets = (int)d[at++]; Kills = (int)d[at++]; Barrel = (int)d[at++]; Down = d[at++];
            float x = d[at++], y = d[at++];
            Held = Stick.From(x, y, (int)d[at++]); Before = (int)d[at++]; FlareIn = d[at++];
            return at + 1;
        }
    }

    public struct Bullet { public Vector3 Pos, Way; public float Left; public int Who; public bool Hot; }

    public struct Rocket { public Vector3 Pos, Way; public float Speed, Left; public int Who; public bool Homing; }

    /// <summary>What hangs from a balloon.</summary>
    public enum Gift { Repair, Rockets, Guns }

    public struct Balloon { public Gift Gift; public int Spot; /* until it floats up again; 0 is there */ public float Back; }

    public enum Ev
    {
        Shot, Hit, Deflect, Chip, Spray,           // guns: fired, hit a plane, bounced off one rolling, hit rock, hit the sea
        Rocket, RocketHit, RocketMiss, Shaken, Empty,
        Locked, Roll, Jam, Scrape, Bump,
        Down, Boom, Back, Pop, Restock,
        Flares, Lured, FlaresBack,                 // dropped, blew up a rocket, ready again
    }

    /// <summary>Something that has just happened, for whoever draws it and makes it heard.</summary>
    public struct Event
    {
        public Ev Kind;
        /// <summary>Whose doing it is; for Hit, RocketHit, Deflect, Scrape, Down, Boom and Lured, who it happened to.</summary>
        public int Who;
        public Vector3 At;
    }
}
