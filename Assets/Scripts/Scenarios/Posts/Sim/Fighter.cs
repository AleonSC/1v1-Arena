using UnityEngine;

namespace Posts.Sim
{
    /// <summary>What somebody is up to. Blocking isn't one of them: that is Stand or Dodge, with the arms up. Held: in a clinch. Reel: off balance.</summary>
    public enum Act { Stand, Dodge, Hop, Blow, Hurt, Held, Reel, Out }

    /// <summary>What two hands ask for in one step. The sticks: x to their right, y up.</summary>
    public struct Stick
    {
        /// <summary>Length ≤ 1. Where the body goes, if Dodge is held as well, and where the arms go, whatever else is held.</summary>
        public Vector2 Move, Arms;
        /// <summary>Held. High and Low make the next punch a hook, or a kick. Fake makes another blow out of the one that is coming. With Test a punch only pretends.</summary>
        public bool Left, Right, High, Low, Fake, Dodge, Test;

        /// <summary>To a side: a punch from there. Down: a kick. Up: a little of everything.</summary>
        public bool Block => Arms.sqrMagnitude >= Rules.Push * Rules.Push;
        public int Buttons => (Left ? 1 : 0) | (Right ? 2 : 0) | (High ? 4 : 0) | (Low ? 8 : 0) | (Fake ? 16 : 0) | (Dodge ? 32 : 0) | (Test ? 64 : 0);
        public const int All = 127;
        public static Stick From(Vector2 move, Vector2 arms, int buttons) => new Stick { Move = move, Arms = arms, Left = (buttons & 1) != 0, Right = (buttons & 2) != 0, High = (buttons & 4) != 0, Low = (buttons & 8) != 0, Fake = (buttons & 16) != 0, Dodge = (buttons & 32) != 0, Test = (buttons & 64) != 0 };
        /// <summary>Pushed far enough for a dodge.</summary>
        public bool Bends => Dodge && Move.sqrMagnitude >= Rules.Flick * Rules.Flick;
        /// <summary>Pushed straight up: a hop. Up and to a side: the body goes that way and the other foot comes up. Anywhere else it is a lean.</summary>
        public bool Hops { get { var way = Move.normalized; return Bends && way.y > 0f && Mathf.Abs(way.x) < Rules.Straight; } }
        public bool Lifts => Bends && Foot(Move.normalized) >= 0;
        /// <summary>The foot that goes up for a dodge that way: the one on the other side, as the weight goes with the stick. -1: neither.</summary>
        public static int Foot(Vector2 way) => way.y <= Rules.Rising || Mathf.Abs(way.x) < Rules.Straight ? -1 : way.x < 0f ? Fighter.Right : Fighter.Left;
    }

    /// <summary>Numbers written one after the other, and read back in the same order by the same lines.</summary>
    public struct Tape
    {
        readonly float[] d;
        readonly bool writes;
        public int At { get; private set; }

        public Tape(float[] d, int at, bool writes) { this.d = d; this.writes = writes; At = at; }

        public void Pass(ref float v) { if (writes) d[At] = v; else v = d[At]; At++; }
        public void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        public void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
        public void Pass(ref int v, int least, int most) { if (writes) d[At] = v; else v = Mathf.Clamp((int)d[At], least, most); At++; }
        public void Pass(ref bool v) { int n = v ? 1 : 0; Pass(ref n, 0, 1); v = n != 0; }
    }

    /// <summary>A blow, and how far it has got.</summary>
    public struct Limb
    {
        public Blow Kind;
        /// <summary>Since the button went down. Long ago: it hangs there.</summary>
        public float T;
        public Went Went;
        /// <summary>Where it goes, their own way round. It follows whoever it is for until it is too late to.</summary>
        public Vector3 Spot;
        /// <summary>How long ago it was broken off. Long ago: it wasn't.</summary>
        public float Broken;
        /// <summary>It only pretends. Nobody can see that from it until it is taken back.</summary>
        public bool Test;
        public static readonly Limb None = new Limb { T = 9f, Broken = 9f };

        /// <summary>How brightly it lights up, 0 to 1: here comes something.</summary>
        public float Glint { get { float u = T / Rules.Flash; return u >= 1f || Broken < 1f || Kind == Blow.Catch ? 0f : 1f - u * u; } }

        internal void Pass(ref Tape t)
        {
            int kind = (int)Kind, went = (int)Went;
            t.Pass(ref kind, 0, (int)Blow.Catch); t.Pass(ref this.T); t.Pass(ref went, 0, (int)Went.Stopped); t.Pass(ref Spot); t.Pass(ref Broken); t.Pass(ref Test);
            Kind = (Blow)kind; Went = (Went)went;
        }
    }

    /// <summary>One of the two, on their posts.</summary>
    public sealed class Fighter
    {
        public const int Left = 0, Right = 1;

        public readonly int Who;
        public Act Act;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>The side they hit with now, or did last.</summary>
        public int Hand;
        /// <summary>The last blow with the left and with the right; and the ones before those, as long as they can still be seen.</summary>
        public readonly Limb[] Limbs = { Limb.None, Limb.None, Limb.None, Limb.None };
        /// <summary>How much longer than usual it takes them to come back from it.</summary>
        public float Late;
        /// <summary>It came in place of another one, and is quicker for it.</summary>
        public bool Rushed;
        /// <summary>Which jab in a row this one is, or was: 1 to 3. 0: it is something else.</summary>
        public int Jabs;
        /// <summary>A jab has landed: for this much longer the next one is a quick one.</summary>
        public float Chain;
        /// <summary>How long ago the left and the right punch were pressed.</summary>
        public Vector2 Pressed = new Vector2(9f, 9f);
        /// <summary>A superman punch: how far through the hop it began, 0 to 1.</summary>
        public float Leap;
        /// <summary>They have blocked a kick where it came from: for this much longer they can catch the leg.</summary>
        public float Catch;
        /// <summary>How long they are off balance, since when, and how much of that can be seen; and how far they are pulled down in a clinch.</summary>
        public float Reels, SinceReel = 9f, Wobble, Grip;
        /// <summary>How much of a fake out they have saved up. 1: they can.</summary>
        public float Trick;

        /// <summary>How far the body hangs over to the right (x), and, less than 0, how far it is down (y).</summary>
        public Vector2 Lean, LeanVel;
        /// <summary>Which way this dodge goes. Length 1.</summary>
        public Vector2 Way;
        /// <summary>How far the left foot (x) and the right one (y) are up, 0 to 1. A hop is something else.</summary>
        public Vector2 Feet;
        /// <summary>The stick has to come back before the next hop.</summary>
        public bool Spent;
        /// <summary>How long they have been where a blow doesn't get them.</summary>
        public float Away;

        /// <summary>How far the arms are up, 0 to 1, and where to.</summary>
        public float Guard;
        public Vector2 Aim;

        /// <summary>1: the next punch is a hook. 2: a kick. For how long yet, and since when.</summary>
        public int Loaded;
        public float LoadLeft;
        /// <summary>How far that can be seen: x high, y low.</summary>
        public Vector2 Cocked;
        /// <summary>A blow that waits for its turn: its kind, and 3 more for the right hand. 6 and 7: a test jab, left and right. Two: both hands. -1: none.</summary>
        public int Queued = -1;
        public const int Two = 8;
        public float QueuedFor;

        /// <summary>What last hit them: which blow, and from which of the other one's hands.</summary>
        public Blow By;
        public int ByHand;
        /// <summary>The hit before that, if it came so soon that it can still be seen; and when that was cut short.</summary>
        public Blow Before;
        public int BeforeHand;
        public float SinceBefore = 9f, Cut = 9f;
        /// <summary>Hit in the middle of a hop: how far through it they were, 0 to 1. In the middle of a superman punch: 1, and how high they were.</summary>
        public float Knocked;
        public float SinceHurt = 9f, SinceBlock = 9f, SinceDodge = 9f;
        /// <summary>While this lasts, what they land is a counter.</summary>
        public float Edge;

        public float Health = Rules.Health;
        /// <summary>Goes on and on: that is their breath.</summary>
        public float Breath;
        /// <summary>Since they won.</summary>
        public float Won = -1f;
        public Stick Held;

        public Fighter(int who) { Who = who; Breath = who * 0.37f; }

        /// <summary>1: all the way down.</summary>
        public float Low => Mathf.Clamp01(-Lean.y);
        /// <summary>How high the feet are off the posts.</summary>
        public float Air => Act == Act.Hop ? High(T / Rules.HopFor) : Flying ? Glide(T / (Rules.Lands[(int)Blow.Superman] + 0.05f)) : 0f;
        /// <summary>The foot they are lifting. -1: neither.</summary>
        public int Foot => Act == Act.Dodge ? Stick.Foot(Way) : -1;
        /// <summary>They have made a punch out of a hop.</summary>
        public bool Flying => Act == Act.Blow && Limbs[Hand].Kind == Blow.Superman;
        /// <summary>From wherever the hop was, a little further up, and down on to the posts as it lands.</summary>
        float Glide(float u) { u = Mathf.Clamp01(u); float a = High(Leap); return a * (1f - u * u) + Mathf.Max(0f, 0.30f - 0.6f * a) * 4f * u * (1f - u); }
        internal static float High(float u) => 4f * Mathf.Clamp01(u) * (1f - Mathf.Clamp01(u)) * Rules.HopHigh;
        public bool Blocking => Ready && Guard >= Rules.Up;
        /// <summary>On the posts, and in command of themselves.</summary>
        public bool Ready => Act == Act.Stand || Act == Act.Dodge;
        public bool Hitting => Act == Act.Blow && Limbs[Hand].Went == Went.Coming;
        /// <summary>They have the other one by the neck.</summary>
        public bool Holding => Hitting && Limbs[Hand].Kind == Blow.Knee;
        /// <summary>How fast the blow that is coming goes. 1: as usual.</summary>
        public float Pace => !Hitting ? 1f : Rushed ? Rules.Rush : Jabs > 1 ? Rules.Quick : 1f;
        /// <summary>Can they still make another blow out of the one that is coming?</summary>
        public bool CanFake => Trick >= 1f && Hitting && !Limbs[Hand].Test && Limbs[Hand].Kind < Blow.Superman && T < Rules.Lands[(int)Limbs[Hand].Kind] - Rules.Commit;

        /// <summary>Would this one miss them, the way they are now? Hand: the other one's.</summary>
        public bool Clear(Blow kind, int hand)
        {
            switch (kind)
            {
                case Blow.Kick: return Air > Rules.Over || (hand == Left ? Feet.y : Feet.x) > Rules.Lifted; // their left leg goes for this one's right
                case Blow.Uppercut: return Mathf.Abs(Lean.x) > Rules.Slip && Low <= Rules.Under; // it comes from below: down there is the worst place to be, to a side or not
                case Blow.Jab: return Low > Rules.Under || Mathf.Abs(Lean.x) > Rules.Slip;
                case Blow.Knee: case Blow.Catch: return false; // they have them already
                default: return Low > Rules.Under;
            }
        }

        /// <summary>How far they have fallen.</summary>
        public float Fallen { get { float t = Act == Act.Out ? Mathf.Max(0f, T - Rules.HangOn) : 0f; return 0.5f * Rules.Gravity * t * t; } }
        public Vector3 Root => new Vector3(0f, -Fallen, (Who == 0 ? -0.5f : 0.5f) * Rules.Gap);
        public Quaternion Turn => Who == 0 ? Quaternion.identity : new Quaternion(0f, 1f, 0f, 0f);
        /// <summary>Somewhere in the world, their own way round.</summary>
        public Vector3 Mine(Vector3 p) => Quaternion.Inverse(Turn) * (p - Root);

        internal void Change(Act to) { Act = to; T = 0f; }

        // ---------------------------------------------------------------- over the network

        public const int Size = 86;

        void Pass(ref Tape t)
        {
            int act = (int)Act, by = (int)By, before = (int)Before, buttons = Held.Buttons;
            t.Pass(ref act, 0, (int)Act.Out); t.Pass(ref T); t.Pass(ref Hand, 0, 1); for (int k = 0; k < 4; k++) Limbs[k].Pass(ref t); t.Pass(ref Late); t.Pass(ref Rushed); t.Pass(ref Jabs, 0, Rules.Jabs); t.Pass(ref Chain); t.Pass(ref Trick);
            t.Pass(ref Pressed); t.Pass(ref Leap); t.Pass(ref Catch); t.Pass(ref Reels); t.Pass(ref SinceReel); t.Pass(ref Wobble); t.Pass(ref Grip);
            t.Pass(ref Lean); t.Pass(ref LeanVel); t.Pass(ref Way); t.Pass(ref Feet); t.Pass(ref Spent); t.Pass(ref Away); t.Pass(ref Guard); t.Pass(ref Aim);
            t.Pass(ref Loaded, 0, 2); t.Pass(ref LoadLeft); t.Pass(ref Cocked); t.Pass(ref Queued, -1, Two); t.Pass(ref QueuedFor);
            t.Pass(ref by, 0, (int)Blow.Catch); t.Pass(ref ByHand, 0, 1); t.Pass(ref before, 0, (int)Blow.Catch); t.Pass(ref BeforeHand, 0, 1); t.Pass(ref SinceBefore); t.Pass(ref Cut); t.Pass(ref Knocked); t.Pass(ref SinceHurt); t.Pass(ref SinceBlock); t.Pass(ref SinceDodge); t.Pass(ref Edge);
            t.Pass(ref Health); t.Pass(ref Breath); t.Pass(ref Won); t.Pass(ref Held.Move); t.Pass(ref Held.Arms); t.Pass(ref buttons, 0, Stick.All);
            Act = (Act)act; By = (Blow)by; Before = (Blow)before; Held = Stick.From(Held.Move, Held.Arms, buttons);
        }

        public void Save(float[] d, int at) { var t = new Tape(d, at, true); Pass(ref t); }
        public void Load(float[] d, int at) { var t = new Tape(d, at, false); Pass(ref t); }
        /// <summary>How many numbers that really are: a test holds it against Size.</summary>
        public int Counted() { var t = new Tape(new float[200], 0, true); Pass(ref t); return t.At; }
    }
}
