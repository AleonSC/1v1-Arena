namespace Quiz.Sim
{
    /// <summary>Every number to tune, in seconds.</summary>
    public static class Rules
    {
        public const int Bolts = 4;               // what holds a trapdoor
        public const int Dares = 3;               // how often each can hand a question on

        public const float Card = 2.0f;           // what the next question is about
        public const float Letters = 30f;         // a second
        public const float EachAnswer = 0.35f;    // between one answer and the next, once the question is out
        public const float Nobody = 7f;           // nobody buzzes: then both have to answer
        public const float Answer = 6f, Dared = 8f, Everyone = 8f, Dial = 10f;
        public const float Twice = 0.3f;          // no dare that soon after the buzz: that's a thumb that bounced
        public const float Drums = 1.0f;          // before they hear if it's right
        public const float Reveal = 3.0f;
        public const float Fall = 5.5f;

        // Turning the dial.
        public const float FirstStep = 0.28f;     // held that long it starts to run
        public const float Slowly = 9f;           // steps a second, and then faster
        public const float Sweep = 2.6f;          // from one end to the other, at its fastest

        /// <summary>How often each sort comes up, out of 100. The rest is from the list of questions with four answers.</summary>
        public const int Numbers = 14, Truths = 13, Quick = 15;
    }

    /// <summary>Which button stands for which answer. True is Left, false is Right.</summary>
    public enum Way { None, Up, Left, Right, Down }

    /// <summary>What one player does in one step.</summary>
    public struct Pad
    {
        /// <summary>Pressed since the last step.</summary>
        public Way Pick;
        public bool Go;
        /// <summary>Held: left and right turn the dial, up and down faster.</summary>
        public int Turn, Lift;
    }

    public enum Happening
    {
        None,
        /// <summary>The next question is announced. What: its Sort.</summary>
        Card,
        /// <summary>Who was first.</summary>
        Buzzed,
        /// <summary>Who hands it to the other.</summary>
        Dared,
        /// <summary>Who has decided.</summary>
        Picked,
        /// <summary>Who said nothing in time.</summary>
        Silent,
        /// <summary>Nobody buzzed, so both have to.</summary>
        Everyone,
        /// <summary>The dials are open.</summary>
        Dials,
        Right, Wrong,
        /// <summary>Who has lost a bolt. What: how many are left.</summary>
        Bolt,
        /// <summary>Exactly right: a bolt goes back in. What: how many there are now.</summary>
        Bullseye,
        /// <summary>Equally far off.</summary>
        DeadHeat,
        /// <summary>Both would have gone down at once. The show must go on.</summary>
        Mercy,
        /// <summary>Whose trapdoor opens.</summary>
        Drop,
        Count
    }

    public struct Moment { public Happening Kind; public int Who, What; }
}
