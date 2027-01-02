namespace Robed.Sim
{
    /// <summary>How high a blow comes in: that says what gets out of its way.</summary>
    public enum Height { High, Mid, Low, Focus }
    /// <summary>What a blow does to whoever it hits.</summary>
    public enum Pain { High, Mid, Low, Down, Blind }
    /// <summary>What it is struck with. A fighter leads with the right.</summary>
    public enum Limb { Lead, Rear, Elbow, Both, LeadFoot, RearFoot }
    public enum Move { None, Jab, Cross, Elbow, Front, Round, Heel, Low, Twin, Palm, Sweep, Back, Fly, Eyes, Chin }

    public sealed class Blow
    {
        public string Name;
        public Height Height;
        public Pain Pain;
        public Limb Limb;
        /// <summary>Seconds: when it lands, when it is over, and when the next press may take over.</summary>
        public float At, End, Next = 9f;
        /// <summary>What it takes from their health and adds to their strain.</summary>
        public float Hurts, Strains;
        /// <summary>Metres: how far off it lands, and how far it steps in to get there.</summary>
        public float Gap, Step;
        /// <summary>Seconds that they can do nothing, and how hard they are pushed.</summary>
        public float Stun, Push;
        /// <summary>Which way the head goes: 1 to its right, -1 to its left.</summary>
        public int Side;
        /// <summary>Goes through a guard.</summary>
        public bool Heavy, Crushes;
    }

    /// <summary>Every number of the fight. Metres and seconds.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        public const float Seconds = 120f;

        // ---- the stage
        public const float Wide = 6.2f, Deep = 3.3f; // from the middle
        public const float Start = 1.5f;             // from the middle, at the start
        public const float Body = 0.74f;             // closer than this they push each other

        // ---- before and after
        public const float DressFor = 15f;           // to choose a robe
        public const float IntroFor = 1.7f;          // they form out of light
        public const float OverFor = 4.6f;           // the end is looked at

        // ---- health, strain, focus
        public const float Health = 100f, SecondHealth = 85f;
        public const float Strain = 100f, Focus = 2f, FirstFocus = 0.6f, FocusCost = 0.86f;
        public const int Falls = 2;                  // taken down this often: lost
        public const float SecondBuild = 1.25f;      // whoever has got up again hits that much harder
        public const float TakeHeals = 22f, TakeReach = 2.3f;

        // ---- guard and dodging
        public const float Parry = 0.18f, ParrySpam = 0.07f;
        public const float AvoidFor = 0.42f;         // nothing at the right height touches them that long
        public const float LastMoment = 0.16f;       // begun this shortly before the blow: it pays more
        public const float AvoidEnd = 0.46f, DodgeSafe = 0.26f, DodgeEnd = 0.38f;

        // ---- getting about
        public const float Walk = 2.5f, Run = 5.2f;

        // ---- how fast time goes
        public const float FocusPace = 0.1f, SlowPace = 0.28f, FocusFor = 2.4f;

        static readonly Blow[] blows =
        {
            null,
            new Blow { Name = "Straight", Height = Height.High, At = 0.17f, End = 0.46f, Next = 0.27f, Hurts = 5, Strains = 8, Gap = 0.98f, Step = 0.75f, Stun = 0.4f, Push = 1.2f, Pain = Pain.High, Side = 1, Limb = Limb.Lead },
            new Blow { Name = "Cross", Height = Height.High, At = 0.17f, End = 0.48f, Next = 0.28f, Hurts = 6, Strains = 9, Gap = 0.98f, Step = 0.7f, Stun = 0.42f, Push = 1.4f, Pain = Pain.High, Side = -1, Limb = Limb.Rear },
            new Blow { Name = "Elbow", Height = Height.High, At = 0.19f, End = 0.52f, Next = 0.32f, Hurts = 7, Strains = 11, Gap = 0.8f, Step = 0.8f, Stun = 0.46f, Push = 1.4f, Pain = Pain.High, Side = 1, Limb = Limb.Elbow },
            new Blow { Name = "Front kick", Height = Height.Mid, At = 0.27f, End = 0.68f, Hurts = 9, Strains = 16, Gap = 1.08f, Step = 0.8f, Stun = 0.7f, Push = 6.4f, Pain = Pain.Mid, Limb = Limb.RearFoot, Heavy = true },
            new Blow { Name = "Roundhouse", Height = Height.Mid, At = 0.34f, End = 0.78f, Next = 0.5f, Hurts = 10, Strains = 17, Gap = 1.02f, Step = 0.9f, Stun = 0.56f, Push = 2.6f, Pain = Pain.Mid, Side = 1, Limb = Limb.RearFoot, Heavy = true },
            new Blow { Name = "Spinning heel", Height = Height.High, At = 0.4f, End = 0.86f, Hurts = 14, Strains = 22, Gap = 1.02f, Step = 0.9f, Stun = 0.8f, Push = 5f, Pain = Pain.Down, Side = -1, Limb = Limb.LeadFoot, Heavy = true },
            new Blow { Name = "Low kick", Height = Height.Low, At = 0.25f, End = 0.62f, Next = 0.42f, Hurts = 7, Strains = 14, Gap = 1f, Step = 0.7f, Stun = 0.55f, Push = 1.2f, Pain = Pain.Low, Limb = Limb.RearFoot, Heavy = true },
            new Blow { Name = "Double palm", Height = Height.Mid, At = 0.26f, End = 0.7f, Hurts = 11, Strains = 20, Gap = 0.95f, Step = 0.9f, Stun = 0.75f, Push = 6f, Pain = Pain.Mid, Limb = Limb.Both, Heavy = true },
            new Blow { Name = "Palm strike", Height = Height.Mid, At = 0.3f, End = 0.72f, Hurts = 10, Strains = 24, Gap = 1.05f, Step = 1.5f, Stun = 0.8f, Push = 8.4f, Pain = Pain.Mid, Limb = Limb.Rear, Heavy = true },
            new Blow { Name = "Sweep", Height = Height.Low, At = 0.36f, End = 0.95f, Hurts = 8, Strains = 14, Gap = 1.12f, Step = 0.9f, Stun = 1f, Push = 1.4f, Pain = Pain.Down, Limb = Limb.RearFoot, Heavy = true },
            new Blow { Name = "Charged backfist", Height = Height.High, At = 0.3f, End = 0.8f, Hurts = 15, Strains = 34, Gap = 1f, Step = 1.2f, Stun = 0.9f, Push = 5f, Pain = Pain.Down, Side = -1, Limb = Limb.Rear, Heavy = true, Crushes = true },
            new Blow { Name = "Flying kick", Height = Height.High, At = 0.3f, End = 0.82f, Hurts = 11, Strains = 20, Gap = 1.05f, Step = 2.4f, Stun = 0.8f, Push = 6f, Pain = Pain.Down, Limb = Limb.RearFoot, Heavy = true },
            new Blow { Name = "Eye strike", Height = Height.Focus, At = 0.2f, End = 0.55f, Next = 0.36f, Hurts = 6, Strains = 12, Gap = 0.98f, Step = 2f, Stun = 1.7f, Push = 0.8f, Pain = Pain.Blind, Limb = Limb.Lead },
            new Blow { Name = "Rising palm", Height = Height.Focus, At = 0.26f, End = 0.8f, Hurts = 12, Strains = 26, Gap = 0.88f, Step = 2f, Stun = 1f, Push = 3.4f, Pain = Pain.Down, Limb = Limb.Rear, Heavy = true },
        };
        public static Blow Of(Move m) => blows[(int)m];

        /// <summary>The two ways to finish somebody: when each blow lands, how long it takes, and how far apart they stand.</summary>
        public static readonly (float[] Hits, float End, float Gap)[] Takes = { (new[] { 0.42f, 1f, 1.72f }, 2.5f, 0.82f), (new[] { 0.36f, 1.05f }, 2.1f, 0.95f) };

        // A string so far is a number: 1 for every light press and 2 for every heavy one, three times what came before.
        const int L = 1, H = 2, LL = 4, LH = 5, HH = 8, LLL = 13, LLH = 14, LHL = 16, LHH = 17, LLLL = 40, LLLH = 41;
        public static Move String(int presses)
        {
            switch (presses)
            {
                case L: return Move.Jab;
                case H: return Move.Round;
                case LL: case LHL: return Move.Cross;
                case LLL: return Move.Elbow;
                case LLLL: return Move.Front;
                case LH: return Move.Low;
                case LLH: return Move.Twin;
                case HH: case LHH: case LLLH: return Move.Heel;
                default: return Move.None;
            }
        }
    }
}
