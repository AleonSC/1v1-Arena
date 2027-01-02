using Foresight;
using UnityEngine;

namespace Gods.Sim
{
    /// <summary>What a god does with their hands. Yaw and pitch are where they look, not how fast they turn.</summary>
    public struct Gesture
    {
        public float Yaw, Pitch;
        /// <summary>How they spin their planet. x: the side they see goes to the right, y: up. No longer than 1.</summary>
        public Vector2 Spin;
        /// <summary>On their own planet: sun, rain, a good idea. On the other one: a meteor, ice, a bad idea. Use also catches meteors.</summary>
        public bool Use, Cool, Say;

        public int Buttons => (Use ? 1 : 0) | (Cool ? 2 : 0) | (Say ? 4 : 0);
        public static Gesture From(Vector2 spin, float yaw, float pitch, int buttons) => new Gesture
        {
            Spin = spin, Yaw = yaw, Pitch = pitch, Use = (buttons & 1) != 0, Cool = (buttons & 2) != 0, Say = (buttons & 4) != 0,
        };

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 7;

        void Through(ref Press p) { p.Do(ref Use); p.Do(ref Cool); p.Do(ref Say); p.Do(ref Spin, 8); p.Do(ref Yaw, -Rules.Widest, Rules.Widest, 14); p.Do(ref Pitch, -Rules.Down, Rules.Up, 14); }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Gesture Unpack(long all) { var p = Press.Unpacking(all); var g = new Gesture(); g.Through(ref p); return g; }
    }

    public enum Act { None, Sun, Rain, Ice, Good, Bad }

    /// <summary>What they look at: whose planet (-1: neither), which lot or sea of it, and where that is.</summary>
    public struct Spot
    {
        public int Planet, Lot;
        public Vector3 At;
        public static readonly Spot None = new Spot { Planet = -1, Lot = -1 };
    }

    /// <summary>One six-sided piece of land.</summary>
    public struct Lot
    {
        /// <summary>-1: dust, 0: just right, 1: a swamp.</summary>
        public float Wet;
        public float Folk;
        /// <summary>0 to 1.</summary>
        public float Ice;
        /// <summary>Above 0: how much longer they have a bad idea. Below: how much longer they won't fall for another one.</summary>
        public float Idea;
        /// <summary>Which one it is, see Words.</summary>
        public int Which;
        /// <summary>0 to 1: how much of a crater there is.</summary>
        public float Scar;

        public bool Green => Mathf.Abs(Wet) < Rules.Green;
        public bool Harsh => Mathf.Abs(Wet) > Rules.Harsh;
        public bool Frozen => Ice > Rules.Frozen;
        public bool Silly => Idea > 0f;
        /// <summary>How many of them get something done.</summary>
        public float Busy => Frozen || Silly ? 0f : Folk * (Green ? 1f : Rules.Lazy);

        /// <summary>Six numbers, all of them Rare.</summary>
        public void Sync(Tape t)
        {
            float which = Which;
            t.Rare(ref Wet); t.Rare(ref Folk); t.Rare(ref Ice); t.Rare(ref Idea); t.Rare(ref which); t.Rare(ref Scar);
            Which = Mathf.Clamp((int)which, 0, Words.Ideas.Length - 1);
        }
    }

    /// <summary>A god, and the planet they look after.</summary>
    public sealed class God
    {
        public float Yaw, Pitch;
        public Gesture Held;
        public int Before; // the buttons one step ago
        public Act Act;
        /// <summary>How long they've been at it, and how long until they can do the next thing.</summary>
        public float Done, Wait;
        /// <summary>They caught one: the next meteor costs nothing, and is quicker. How many times it has gone over the table; 0 for none.</summary>
        public int Ember;
        /// <summary>Worked out anew every step.</summary>
        public Spot On = Spot.None;

        public Quaternion Turn = Quaternion.identity;
        public Vector2 Spin; // degrees a second
        public readonly Lot[] Lots = new Lot[Globe.Lots];
        /// <summary>0 to 100: how far they have got.</summary>
        public float Work, Faith = Rules.Start;
        /// <summary>The furthest age they have reached: 0 huts, 1 houses, 2 chimneys, 3 the rocket.</summary>
        public int Age;
        /// <summary>Where the rocket stands, or -1.</summary>
        public int Pad = -1;
        /// <summary>Seconds until it leaves; 0 if it isn't ready.</summary>
        public float Count;
        /// <summary>How long nobody has lived there at all.</summary>
        public float Empty;

        public float Folk { get { float n = 0f; foreach (var l in Lots) n += l.Folk; return n; } }
        public float Busy { get { float n = 0f; foreach (var l in Lots) n += l.Busy; return n; } }
        public bool Stuck => Pad >= 0 && (Lots[Pad].Frozen || Lots[Pad].Silly);

        /// <summary>Over the network: everything but On, which follows from the rest.</summary>
        public void Sync(Tape t)
        {
            int what = (int)Act | Age << 3 | Pad + 1 << 5 | Ember << 10 | Held.Buttons << 17 | Before << 20;
            t.Do(ref what); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Turn.x); t.Do(ref Turn.y); t.Do(ref Turn.z); t.Do(ref Turn.w); t.Do(ref Work); t.Do(ref Faith);
            t.Open();
            t.Rare(ref Held.Spin); t.Rare(ref Spin); t.Rare(ref Done); t.Rare(ref Wait); t.Rare(ref Count); t.Rare(ref Empty);
            t.Close();
            for (int i = 0; i < Lots.Length; i++)
            {
                if (i % 4 == 0) t.Open();
                Lots[i].Sync(t);
                if (i % 4 == 3) t.Close();
            }
            if (t.Writing) return;
            Held = Gesture.From(Held.Spin, Yaw, Pitch, what >> 17 & 7);
            Act = (Act)Mathf.Min(what & 7, (int)Act.Bad); Age = what >> 3 & 3; Pad = Mathf.Min((what >> 5 & 31) - 1, Globe.Lots - 1); Ember = what >> 10 & 127; Before = what >> 20 & 7;
            // Nonsense
            if (Pad < 0) Count = 0f;
            if (Turn.x * Turn.x + Turn.y * Turn.y + Turn.z * Turn.z + Turn.w * Turn.w < 0.5f) Turn = Quaternion.identity;
        }

        public static Quaternion Unit(Quaternion q)
        {
            float n = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (n < 1e-6f) return Quaternion.identity;
            n = 1f / Mathf.Sqrt(n);
            return new Quaternion(q.x * n, q.y * n, q.z * n, q.w * n);
        }
    }
}
