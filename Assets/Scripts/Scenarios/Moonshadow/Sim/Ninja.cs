using UnityEngine;

namespace Moon.Sim
{
    /// <summary>How a ninja is getting about.</summary>
    public enum Mode
    {
        Ground, Air,
        /// <summary>On a set course: over, up or round something (see Ninja.Way).</summary>
        Path,
        WallUp, Hang, WallRun, WallSlide, Slide, Roll,
        /// <summary>Balancing on a rope, a pole or a post.</summary>
        Line,
        Hook,
    }

    public enum Way { Vault, Climb, Eave, DropToHang }

    /// <summary>What a ninja's arms are at.</summary>
    public enum Act { None, Light, Heavy, Throw, Cast, Stunned, Broken, Downed, Kill, Killed, Dead }

    /// <summary>One of the two. Moving is in Moves.cs, fighting in Fight.cs, tools and abilities in Tools.cs.</summary>
    public sealed partial class Ninja
    {
        public readonly int Who;
        readonly MoonSim sim;
        World World => sim.World;

        public Kit Kit;

        // ---- where it is
        /// <summary>The feet.</summary>
        public Vector3 Pos, Vel;
        /// <summary>Where its owner looks, and where the body faces. Degrees; pitch up is positive.</summary>
        public float Yaw, Pitch, Face;
        public Mode Mode;
        public Way Way;
        /// <summary>Seconds in this mode; and how far along a path (0..1).</summary>
        public float ModeFor, Done;
        /// <summary>Out of the wall it is on.</summary>
        public Vector3 Wall;
        /// <summary>Where the hands hold on.</summary>
        public Vector3 Grip;
        public int LineOn = -1;
        public float LineAt;
        public bool Dashing, Sneaking, Wading;
        public Stuff Under;
        /// <summary>What is left of the breath for dashing, 0..1.</summary>
        public float Breath = 1f;

        // ---- how it's doing
        public float Health = Rules.Health, Guard = 1f;
        public Act Act;
        public float ActFor;
        /// <summary>Which cut of the chain, or which of the two throws.</summary>
        public int Step;
        public bool Guarding;
        /// <summary>Hits landed in a row.</summary>
        public int Flow;
        /// <summary>Seconds left of being stunned, poisoned, hobbled by spikes, a shadow.</summary>
        public float Stun, Poison, Hobbled, Shadow;
        /// <summary>How many clicks it has fought a stun with, and the seconds left in which nothing stuns it, for having got out of one.</summary>
        public int Shaken;
        public float Firm;
        /// <summary>Seconds until the ability is back.</summary>
        public float Cool;
        public readonly int[] Left = new int[2];
        public readonly float[] Filling = new float[2];
        /// <summary>Holding a blink ready: where to, and whether that would work.</summary>
        public bool Aiming, SpotGood;
        public Vector3 Spot;
        /// <summary>Its last blow began with a click right on the rival: if it misses, the rival has been noticed all the same.</summary>
        public bool Eyed;
        /// <summary>How long ago the rival last had this one in view; and since either of them did the other any harm.</summary>
        public float Unseen, Calm;
        public int Wins;
        public bool Ready;

        public bool Alive => Act != Act.Dead && Act != Act.Killed;
        public bool IsShadow => Shadow > 0f;
        public bool Attacking => Act == Act.Light || Act == Act.Heavy;
        /// <summary>Its arms and legs do what it's told.</summary>
        public bool Free => Act == Act.None || Attacking || Act == Act.Throw || Act == Act.Cast;
        public bool Held => Act == Act.Stunned || Act == Act.Broken || Act == Act.Downed;
        public Vector3 Forward => Solid.Dir(Yaw);
        public Vector3 Right => Solid.Dir(Yaw + 90f);
        public Vector3 Look => Quaternion.Euler(-Pitch, Yaw, 0f) * Vector3.forward;
        public Vector3 Chest => Pos + Vector3.up * (IsShadow ? 0.15f : Low ? 0.6f : 1.15f);
        public Vector3 Head => Pos + Vector3.up * (IsShadow ? 0.2f : Low ? 0.95f : 1.55f);
        /// <summary>The point the camera looks past: everything that is aimed is aimed from here.</summary>
        public Vector3 Eye
        {
            get
            {
                // Beside its head, but never on the other side of a wall.
                Vector3 head = Pos + Vector3.up * 1.6f;
                return head + Right * (World.Ray(head, head + Right * 0.6f, Through.Nothing, out var h) ? Mathf.Clamp(h.Far * 0.6f - 0.15f, 0f, 0.45f) : 0.45f);
            }
        }
        public bool Low => Mode == Mode.Slide || Mode == Mode.Roll || Sneaking && Mode == Mode.Ground;
        public float Size => IsShadow ? 0.35f : Mode == Mode.Slide || Mode == Mode.Roll ? Rules.Low : Low ? 1.25f : Rules.Tall;

        public Ninja(MoonSim sim, int who)
        {
            this.sim = sim;
            Who = who;
        }

        /// <summary>Back at its own end of the street, with everything it chose.</summary>
        public void Reset()
        {
            Pos = Village.Spawn(Who);
            Vel = Vector3.zero;
            Yaw = Face = Who == 0 ? 0f : 180f;
            Pitch = -4f;
            Mode = Mode.Ground;
            Act = Act.None;
            ModeFor = ActFor = Done = 0f;
            Breath = Guard = 1f;
            Health = Rules.Health;
            Stun = Poison = Hobbled = Shadow = Cool = Firm = 0f;
            Shaken = 0;
            Guarding = Dashing = Sneaking = Wading = Aiming = false;
            Flow = Step = 0;
            LineOn = -1;
            Unseen = Calm = 10f;
            carry = 0f;
            wallUsed = dashWas = dodges = leapt = crouched = tapping = calledOff = Eyed = false;
            Equip();
            ResetFight();
        }

        public void Equip()
        {
            for (int i = 0; i < 2; i++) { Left[i] = Rules.Carried(Kit[i]); Filling[i] = 0f; }
        }

        void Go(Mode mode)
        {
            if (Mode == Mode.Line && mode != Mode.Line) LineOn = -1;
            Mode = mode;
            ModeFor = 0f;
            dodges = false;
            if (mode != Mode.Air) leapt = false;
        }
    }
}
