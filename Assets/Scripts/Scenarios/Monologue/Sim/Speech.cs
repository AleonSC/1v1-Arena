namespace Lair.Sim
{
    /// <summary>How a sentence is delivered.</summary>
    public enum Mood { Read, Grand, Fist, Point, Scheme, Cackle }

    /// <summary>What the villain has to get through before the laser is charged. Both computers know every word; only numbers travel.</summary>
    public static class Speech
    {
        public struct Sentence
        {
            public Mood Mood;
            public string Text;
            /// <summary>Seconds it takes to say.</summary>
            public float Long;
        }

        public static readonly Sentence[][] All =
        {
            Make(
                "R So! We meet at last. Please, don't get up.",
                "S Why a volcano? The rent is extremely reasonable.",
                "F But mostly, it is because they LAUGHED at me!",
                "R At school. At the bank. At my own birthday party.",
                "P Well, who is laughing now?",
                "C MWA HA HA HA HAAA! It's me. I am laughing now.",
                "S Behind me stands the largest laser ever bought second-hand.",
                "G With it, I shall carve MY FACE into the MOON!",
                "F Except when it's cloudy. I am working on that.",
                "S My henchmen are loyal, highly trained, and mostly insured.",
                "R Where was I? Ah yes. Page nine. Doom.",
                "G The world will TREMBLE! And then send flowers!",
                "C And now, with nothing left to say... FIRE! HA HA HA!"),
            Make(
                "R Welcome to my lair. Do mind the carpet.",
                "R Let me tell you about my childhood. Chapter one.",
                "F It was RAINING! And I had no umbrella!",
                "P From that day, I swore to own ALL of the umbrellas.",
                "R I now own four million. Umbrellas take up a lot of room.",
                "S Hence the volcano. It all makes sense, you see.",
                "G With this laser, I will make it rain EVERYWHERE!",
                "C And who will sell them the umbrellas? ME! HA HA HA HA!",
                "R Fluffy thinks the plan has holes. Fluffy is a cat.",
                "S You could join me, of course. There is a dental plan.",
                "R No? They never want the dental plan.",
                "G Then behold the dawn of a new, much wetter age!",
                "C Goodbye, sunshine! HA HA HA HA HAAA!"),
            Make(
                "R Ahem. Is this on? One two. One two. Doom. Doom.",
                "R Good evening, world. You know me from the posters.",
                "F For years you have IGNORED my demands!",
                "S They were not even big demands. A parade. A statue.",
                "S We started in a garage. Now look at us. A volcano!",
                "G Behold! The DOOM RAY nine thousand!",
                "R It replaces the Doom Ray eight thousand, which exploded.",
                "F At noon it will melt every ice cream on EARTH!",
                "C Every! Single! One! MWA HA HA HA HA!",
                "R You will beg for mercy. And possibly for napkins.",
                "S Did I mention the sharks? I like to mention the sharks.",
                "G History will remember my name! It's on all the mugs!",
                "C Three! Two! One! Ha ha ha! HA HA HA HA!"),
        };

        static Sentence[] Make(params string[] lines)
        {
            var made = new Sentence[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                string text = lines[i].Substring(2);
                made[i] = new Sentence { Mood = (Mood)"RGFPSC".IndexOf(lines[i][0]), Text = text, Long = 1.1f + text.Length * 0.0475f };
            }
            return made;
        }

        // What the villain says when somebody else gets the last word.
        public static readonly string[] Lost =
        {
            "Wh... where was I?", "That was NOT in the script!", "I... now I've lost my page.", "Who SAYS that?!", "That was actually quite good. NO! Stop it!", "Do you MIND? I'm monologuing!",
            "Hrmpf. Line? LINE?!", "Everyone's a comedian.",
        };

        // What the hero says, by what he just got away from, and last for a henchman who is having a lie-down.
        public static readonly string[][] Quips =
        {
            new[] { "Tell your boss I'll be right up.", "Looks like he's off the clock.", "Steve had to lie down." },
            new[] { "Sorry, I had other fish to fry.", "That plan had no bite.", "Jaw-some try." },
            new[] { "I prefer my tan natural.", "Not the sharpest beam in the lair.", "That idea was a bit... light." },
            new[] { "You really let the floor down.", "I'm not falling for that.", "One door closes, another one opens." },
            new[] { "No pressure.", "I don't crack under pressure.", "I'm not that impressed." },
        };
    }
}
