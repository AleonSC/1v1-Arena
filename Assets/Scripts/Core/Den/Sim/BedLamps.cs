using System;
using System.Collections.Generic;
using System.IO;

namespace Den.Sim
{
    /// <summary>What shines among the furniture in somebody's bedroom: what of it is switched off, and how bright each is when it's on, in the steps of a Dimmer.</summary>
    public sealed class BedLamps
    {
        static readonly int[] all = Array.FindAll(Every(), i => Furniture.All[i].Trick == Trick.Light);
        static int[] Every() { var n = new int[Furniture.All.Length]; for (int i = 0; i < n.Length; i++) n[i] = i; return n; }

        ulong off;
        readonly byte[] steps = new byte[Furniture.All.Length];

        public BedLamps() { for (int i = 0; i < steps.Length; i++) steps[i] = (byte)Top(i); }

        /// <summary>The highest step that it goes to: the lamps among them stop where those in the living room do.</summary>
        public static int Top(int piece) => Furniture.All[piece].Model == "DeskLamp" || Furniture.All[piece].Model == "MegaLava" ? Dimmer.LampTop : Dimmer.Steps;

        public bool On(int piece) => (off >> piece & 1ul) == 0;
        public int Step(int piece) => steps[piece];
        /// <summary>How bright it is now: 0 to 1.</summary>
        public float Light(int piece) => On(piece) ? Dimmer.Bright(steps[piece]) : 0f;

        public void Flip(int piece) => off ^= 1ul << piece;

        /// <summary>How bright, 1 to its Top, and on. False if it was like that already.</summary>
        public bool Set(int piece, int step)
        {
            step = Math.Max(1, Math.Min(Top(piece), step));
            if (On(piece) && steps[piece] == step) return false;
            off &= ~(1ul << piece);
            steps[piece] = (byte)step;
            return true;
        }

        // ------------------------------------------------------------------ kept by name: the catalogue may grow

        public string SaveOff()
        {
            var names = new List<string>();
            foreach (int i in all) if (!On(i)) names.Add(Furniture.All[i].Name);
            return string.Join(";", names);
        }

        public string SaveSteps()
        {
            var names = new List<string>();
            foreach (int i in all) if (steps[i] != Top(i)) names.Add(Furniture.All[i].Name + "=" + steps[i]);
            return string.Join(";", names);
        }

        public static BedLamps Load(string off, string steps)
        {
            var l = new BedLamps();
            foreach (string s in steps.Split(';'))
            {
                int cut = s.IndexOf('='), piece = cut > 0 ? Furniture.Find(s.Substring(0, cut)) : -1;
                if (piece >= 0 && int.TryParse(s.Substring(cut + 1), out int step)) l.Set(piece, step);
            }
            foreach (string name in off.Split(';')) { int piece = Furniture.Find(name); if (piece >= 0) l.off |= 1ul << piece; }
            return l;
        }

        // ------------------------------------------------------------------ on the line

        public static int Size => 8 + all.Length;

        public void Write(BinaryWriter w)
        {
            w.Write(off);
            foreach (int i in all) w.Write(steps[i]);
        }

        public static BedLamps Read(BinaryReader r)
        {
            var l = new BedLamps();
            ulong off = r.ReadUInt64();
            foreach (int i in all) l.Set(i, r.ReadByte());
            l.off = off;
            return l;
        }
    }
}
