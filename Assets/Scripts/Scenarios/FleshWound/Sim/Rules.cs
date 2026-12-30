namespace Flesh.Sim
{
    /// <summary>
    /// Every number to tune. Metres, seconds, kilograms, newtons, joules. x runs along the floor, y is up, and everything happens in
    /// one flat plane.
    ///
    /// There is no attack button and there are no hit points:
    /// - The sword is a weight on the end of an arm. The arm can only pull so hard, so speed has to be built up.
    /// - Where the edge or point meets a body, its energy is spent going through skin, flesh and bone.
    /// - Whatever the steel really touches on the way in (tendon, artery, lung...) stops working.
    /// </summary>
    public static class Rules
    {
        public const double Step = 1.0 / 600;

        // A round: how many falls win it, how long each may take and how many there can be, how fast time runs next to the clock on
        // the wall, and the wait before the next one, or before the result.
        public const int Falls = 2, MostBouts = 5;
        public const double Seconds = 90, Pace = 0.6, Rest = 2.6, Last = 1.6;

        // The sword. Weight: how hard the hand is to move. Swing: how hard the blade is to turn.
        public const double Blade = 0.92, GuardAt = 0.05, GuardSize = 0.075, Weight = 2.2, Swing = 0.16;

        // The arm. An arm being forced back holds `Brace` times more than it can pull.
        public const double Push = 170, Twist = 22, Brace = 2.2, Reach = 0.565, Fold = 0.18, Upper = 0.3, Lower = 0.27;

        // Getting about.
        public const double Walk = 1.5, Back = 1.35, LungeSpeed = 3.3, LungeTime = 0.26, LungeWait = 0.9, Room = 4, Apart = 0.8;

        // Breath, in joules of swinging.
        public const double Breath = 900, BreathBack = 100, LungeCost = 55;

        // What it takes to go one metre further in, by what's in the way (newtons). Slice: drawing the edge along while it bites makes
        // flesh this much easier to cut.
        public const double CutSkin = 2500, CutFlesh = 600, CutBone = 4200, CutSlowest = 3.5, Slice = 1.3;
        public const double ThrustSkin = 300, ThrustFlesh = 140, ThrustBone = 6500, ThrustSlowest = 0.5;

        // A wound holds on to the blade: newtons per metre of blade in it, and what a bitten bone adds (all of it after `GripBite`
        // joules). GripPry: how well a stuck blade works as a lever, as metres times the hold.
        public const double GripThrust = 3000, GripCut = 2500, GripBone = 1300, GripBite = 9, GripStuck = 90, GripArm = 260, GripPry = 0.45;

        // A flick of the mouse, once the blade is stuck: faster than `FlickFrom` (m/s) it wrenches, `FlickPer` newtons for each m/s more,
        // at most `FlickMost`. Every `FlickLoosen` newton-seconds of it halves the hold, then thirds it, and so on.
        public const double FlickFrom = 4, FlickPer = 170, FlickMost = 1000, FlickOver = 0.06, FlickLoosen = 45, FlickCost = 0.55, FlickTear = 0.0011;

        // The shield, on the other arm: half its height, how far out it's held, its weight, how hard the arm holds it there, how long it
        // takes to raise, the breath it costs to hold (a second) and to block (times the blow's energy), how much slower it makes your
        // feet and weaker your sword arm. Below `ShieldWinded` breath the arm drops, until you've got some back.
        public const double ShieldHalf = 0.27, ShieldOut = 0.36, ShieldWeight = 3, ShieldHold = 330, ShieldRaise = 0.16, ShieldCost = 150, ShieldSlow = 0.45, ShieldBlock = 2, ShieldHinder = 0.4, ShieldWinded = 0.12;

        // Legs and arms. Ground: how hard a planted foot resists. Knee, Elbow: newton-metres the wrong way before it breaks, if a blow or
        // a blade is behind it (at least `Felt` newton-seconds of late): nobody breaks a knee by stepping back.
        public const double Thigh = 0.44, Shin = 0.43, Ground = 180, Legs = 650, ArmRest = 130, Knee = 55, Elbow = 75, Felt = 12, Body = 45;

        // Bodies. Rounds: how often a step goes over every bone and joint of a fallen body (half as often while it stands). Limp: how fast the joints of a fallen body lose their swing.
        public const int Rounds = 14;
        // Topples: how hard it goes on tipping over until it lies (m/s²).
        public const double Limp = 5, Topples = 3;

        // A dropped sword: its weight, how far from the hilt its middle is, how hard it is to turn, and how high it lies.
        public const double SteelWeight = 1.5, SteelMiddle = 0.25, SteelSwing = 0.13, SteelLies = 0.015;

        public const double Skin = 0.002, Faint = 0.5, UselessArm = 0.22, UselessLeg = 0.3, SwapTime = 0.9;
    }

    /// <summary>Something inside a body part that can be hit: `T` along the part, `O` forward of its middle. Arm, Grip, Leg and Breath take that share away; Bleed is the share of all blood lost a second.</summary>
    public sealed class Organ
    {
        public string Name = "", Say = "";
        public double T, O, R, Arm, Grip, Leg, Breath, Bleed;
        public bool Dead;
    }

    public enum Kind { Head, Neck, Chest, Belly, Upper, Fore, Hand, Thigh, Shin, Foot }

    /// <summary>What a body part is made of. R: half its thickness. Side: which way round "front" is. A bone is a rod along it, BoneO forward of its middle; ribs or skull are a shell between two depths.</summary>
    public sealed class Tissue
    {
        public Kind Kind;
        public string Name = "";
        public double R, Side = 1;
        public bool Bone, Shell;
        public double BoneO, BoneR, Breaks, ShellFrom, ShellTo, ShellForce;
        public Organ[] Inside = System.Array.Empty<Organ>();
        public bool IsArm => Kind == Kind.Upper || Kind == Kind.Fore || Kind == Kind.Hand;
        public bool IsLeg => Kind == Kind.Thigh || Kind == Kind.Shin || Kind == Kind.Foot;
    }

    /// <summary>One part of a body, by its number: which limb it belongs to, and what it's called.</summary>
    public sealed class Part
    {
        public readonly Tissue Of;
        public readonly int Limb;
        public readonly string Label;
        Part(Tissue of, string which, int limb) { Of = of; Limb = limb; Label = which + of.Name; }

        static readonly Tissue
            Head = new Tissue { Kind = Kind.Head, Name = "head", R = 0.09, Shell = true, ShellFrom = 0.006, ShellTo = 0.014, ShellForce = 3300, Inside = new[] {
                new Organ { Name = "brain", T = 0.5, O = 0, R = 0.062, Dead = true, Say = "brain pierced" } } },
            Neck = new Tissue { Kind = Kind.Neck, Name = "neck", R = 0.055, Bone = true, BoneO = -0.02, BoneR = 0.017, Inside = new[] {
                new Organ { Name = "windpipe", T = 0.5, O = 0.036, R = 0.01, Breath = 0.7, Bleed = 0.02, Say = "windpipe cut, choking" },
                new Organ { Name = "throat artery", T = 0.5, O = 0.018, R = 0.011, Bleed = 0.13, Say = "throat artery cut, seconds left" },
                new Organ { Name = "spine", T = 0.5, O = -0.02, R = 0.009, Dead = true, Say = "spine cut" } } },
            Chest = new Tissue { Kind = Kind.Chest, Name = "chest", R = 0.13, Bone = true, BoneO = -0.095, BoneR = 0.02, Shell = true, ShellFrom = 0.01, ShellTo = 0.024, ShellForce = 850, Inside = new[] {
                new Organ { Name = "heart", T = 0.42, O = 0.03, R = 0.038, Bleed = 0.4, Say = "heart pierced, one last second" },
                new Organ { Name = "lung", T = 0.62, O = 0.01, R = 0.085, Breath = 0.45, Bleed = 0.014, Say = "lung pierced, short of breath" } } },
            Belly = new Tissue { Kind = Kind.Belly, Name = "belly", R = 0.115, Bone = true, BoneO = -0.08, BoneR = 0.02, Inside = new[] {
                new Organ { Name = "gut", T = 0.5, O = 0.03, R = 0.062, Bleed = 0.018, Breath = 0.15, Say = "gut pierced, bleeding inside" },
                new Organ { Name = "great artery", T = 0.5, O = -0.048, R = 0.012, Bleed = 0.13, Say = "great artery cut, seconds left" } } },
            Upper = new Tissue { Kind = Kind.Upper, Name = "upper arm", R = 0.048, Side = -1, Bone = true, BoneR = 0.013, Breaks = 14, Inside = new[] {
                new Organ { Name = "shoulder joint", T = 0.06, O = 0, R = 0.022, Arm = 0.6, Say = "shoulder joint hit" },
                new Organ { Name = "biceps", T = 0.55, O = 0.03, R = 0.013, Arm = 0.45, Say = "biceps cut, weak arm" },
                new Organ { Name = "arm artery", T = 0.5, O = -0.017, R = 0.006, Bleed = 0.028, Say = "arm artery cut" },
                new Organ { Name = "triceps", T = 0.6, O = -0.032, R = 0.012, Arm = 0.35, Say = "triceps cut, weak arm" } } },
            Fore = new Tissue { Kind = Kind.Fore, Name = "forearm", R = 0.038, Side = -1, Bone = true, BoneR = 0.012, Breaks = 12, Inside = new[] {
                new Organ { Name = "top tendons", T = 0.62, O = 0.021, R = 0.011, Grip = 0.4, Say = "tendons cut, loose grip" },
                new Organ { Name = "grip tendons", T = 0.7, O = -0.021, R = 0.011, Grip = 0.7, Say = "grip tendons cut" },
                new Organ { Name = "wrist artery", T = 0.92, O = -0.022, R = 0.007, Bleed = 0.016, Say = "wrist artery cut" } } },
            Hand = new Tissue { Kind = Kind.Hand, Name = "hand", R = 0.04, Side = -1, Bone = true, BoneR = 0.012, Breaks = 8, Inside = new[] {
                new Organ { Name = "fingers", T = 0.8, O = 0.012, R = 0.02, Grip = 0.5, Say = "fingers cut, loose grip" } } },
            Thigh = new Tissue { Kind = Kind.Thigh, Name = "thigh", R = 0.078, Side = -1, Bone = true, BoneR = 0.017, Breaks = 40, Inside = new[] {
                new Organ { Name = "thigh muscle", T = 0.55, O = 0.05, R = 0.018, Leg = 0.4, Say = "thigh muscle cut, limping" },
                new Organ { Name = "thigh artery", T = 0.35, O = 0.03, R = 0.008, Bleed = 0.05, Say = "thigh artery cut, bleeding fast" },
                new Organ { Name = "hamstring", T = 0.65, O = -0.05, R = 0.016, Leg = 0.4, Say = "hamstring cut, limping" } } },
            Shin = new Tissue { Kind = Kind.Shin, Name = "shin", R = 0.05, Side = -1, Bone = true, BoneO = 0.016, BoneR = 0.015, Breaks = 26, Inside = new[] {
                new Organ { Name = "knee tendon", T = 0.03, O = 0.036, R = 0.013, Leg = 0.75, Say = "knee tendon cut, leg gone" },
                new Organ { Name = "calf", T = 0.35, O = -0.028, R = 0.015, Leg = 0.35, Say = "calf cut, limping" },
                new Organ { Name = "heel tendon", T = 0.9, O = -0.03, R = 0.01, Leg = 0.75, Say = "heel tendon cut, leg gone" } } },
            Foot = new Tissue { Kind = Kind.Foot, Name = "foot", R = 0.034, Bone = true, BoneR = 0.012, Breaks = 14, Inside = new[] {
                new Organ { Name = "toes", T = 0.8, O = 0, R = 0.018, Leg = 0.2, Say = "toes cut" } } };

        public static readonly Part[] All =
        {
            new Part(Head, "", 0), new Part(Neck, "", 0), new Part(Chest, "", 0), new Part(Belly, "", 0),
            new Part(Upper, "right ", 0), new Part(Fore, "right ", 0), new Part(Hand, "right ", 0),
            new Part(Upper, "left ", 1), new Part(Fore, "left ", 1), new Part(Hand, "left ", 1),
            new Part(Thigh, "front ", 0), new Part(Shin, "front ", 0), new Part(Foot, "front ", 0),
            new Part(Thigh, "back ", 1), new Part(Shin, "back ", 1), new Part(Foot, "back ", 1),
        };
        /// <summary>In Fighter.Gone, next to a bit for each organ: the bone is broken.</summary>
        public const int BoneBit = 1 << 7;
    }

    /// <summary>
    /// The skeleton: hip, neck, head, then elbow and wrist (right, left), knee and ankle (front, back).
    /// Standing, the hip, neck and head go where the player walks and the sword arm goes where the sword is. The rest are pulled into
    /// place by muscles that are only so strong, so a blow or a stuck blade can move them. Fallen, nothing is held up any more.
    /// </summary>
    public static class Bones
    {
        public const int Hip = 0, Neck = 1, Head = 2, Count = 11, Shoulder = -1; // the shoulder is a place on the trunk
        public static int Elbow(int i) => 3 + 2 * i;
        public static int Wrist(int i) => 4 + 2 * i;
        public static int Knee(int i) => 7 + 2 * i;
        public static int Ankle(int i) => 8 + 2 * i;
        /// <summary>What each joint weighs, in kilograms.</summary>
        public static readonly double[] Weigh = { 30, 25, 5, 2, 1.2, 2, 1.2, 4.5, 3, 4.5, 3 };
        public const double Trunk = 0.53, Skull = 0.2, ShoulderAt = 0.46 / Trunk;

        /// <summary>Where a body part starts or ends: a share of the way from one joint to another.</summary>
        public readonly struct Spot { public readonly int A, B; public readonly double U; public Spot(int a, int b, double u) { A = a; B = b; U = u; } }

        public static readonly Spot[,] Ends = Lay();
        static Spot[,] Lay()
        {
            var e = new Spot[16, 2];
            void Set(int n, Spot a, Spot b) { e[n, 0] = a; e[n, 1] = b; }
            Spot At(int j) => new Spot(j, j, 0);
            Set(0, new Spot(Neck, Head, 0.85), new Spot(Neck, Head, 1.125)); Set(1, new Spot(Neck, Head, 0), new Spot(Neck, Head, 0.5));
            Set(2, new Spot(Hip, Neck, 0.453), new Spot(Hip, Neck, 0.849)); Set(3, new Spot(Hip, Neck, 0), new Spot(Hip, Neck, 0.377));
            for (int i = 0; i < 2; i++)
            {
                Set(4 + 3 * i, new Spot(Hip, Neck, ShoulderAt), At(Elbow(i))); Set(5 + 3 * i, At(Elbow(i)), At(Wrist(i))); Set(6 + 3 * i, At(Wrist(i)), At(Wrist(i)));
                Set(10 + 3 * i, At(Hip), At(Knee(i))); Set(11 + 3 * i, At(Knee(i)), At(Ankle(i))); Set(12 + 3 * i, At(Ankle(i)), At(Ankle(i)));
            }
            return e;
        }

        /// <summary>
        /// How far a joint bends, in radians from straight, the natural way being positive. Way: which way round that is, facing right.
        /// Pushed past the end it resists like a stiff spring for `Give` more, then not at all: that's as far as it goes.
        /// A knee or an elbow breaks if holding it there takes more than it can bear, and then it bends the wrong way too, down to `Broken`.
        /// </summary>
        public sealed class Bend
        {
            public int FromA, FromB, ToA, ToB, Limb, Way;
            public double Least, Most, Stiff, Bears; // Bears: newton-metres. 0: doesn't break
            public string Name = "";
            public bool Knee;
        }
        public const double Give = 0.08, Broken = -2.1;

        /// <summary>Front and back knee, right and left elbow, hips, shoulders, neck. The first four can break: their number is their bit in Fighter.Broken.</summary>
        public static readonly Bend[] Bends =
        {
            new Bend { FromA = Hip, FromB = 7, ToA = 7, ToB = 8, Way = -1, Least = 0, Most = 2.5, Stiff = 1500, Bears = Rules.Knee, Limb = 0, Name = "front knee", Knee = true },
            new Bend { FromA = Hip, FromB = 9, ToA = 9, ToB = 10, Way = -1, Least = 0, Most = 2.5, Stiff = 1500, Bears = Rules.Knee, Limb = 1, Name = "back knee", Knee = true },
            new Bend { FromA = Shoulder, FromB = 3, ToA = 3, ToB = 4, Way = 1, Least = 0, Most = 2.5, Stiff = 1500, Bears = Rules.Elbow, Limb = 0, Name = "right elbow" },
            new Bend { FromA = Shoulder, FromB = 5, ToA = 5, ToB = 6, Way = 1, Least = 0, Most = 2.5, Stiff = 1500, Bears = Rules.Elbow, Limb = 1, Name = "left elbow" },
            new Bend { FromA = Neck, FromB = Hip, ToA = Hip, ToB = 7, Way = 1, Least = -0.45, Most = 2.1, Stiff = 900 },
            new Bend { FromA = Neck, FromB = Hip, ToA = Hip, ToB = 9, Way = 1, Least = -0.45, Most = 2.1, Stiff = 900 },
            new Bend { FromA = Neck, FromB = Hip, ToA = Shoulder, ToB = 3, Way = 1, Least = -1.1, Most = 3.1, Stiff = 500 },
            new Bend { FromA = Neck, FromB = Hip, ToA = Shoulder, ToB = 5, Way = 1, Least = -1.1, Most = 3.1, Stiff = 500 },
            new Bend { FromA = Hip, FromB = Neck, ToA = Neck, ToB = Head, Way = 1, Least = -0.6, Most = 0.6, Stiff = 400 },
        };
    }
}
