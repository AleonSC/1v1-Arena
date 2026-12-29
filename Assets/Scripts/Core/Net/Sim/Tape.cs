using System;
using UnityEngine;

namespace Foresight
{
    /// <summary>Writes a game into an array of floats, or reads it back: the same lines of code do both, so the two can't disagree.</summary>
    public sealed class Tape
    {
        public float[] Data = new float[1024];
        public int At;
        public bool Writing;
        int mask, bit, slot;

        public Tape Start(bool writing) { Writing = writing; At = 0; return this; }

        public void Do(ref float v)
        {
            if (Writing && At >= Data.Length) Array.Resize(ref Data, At * 2);
            if (Writing) Data[At] = v; else v = Data[At];
            At++;
        }

        /// <summary>Up to 24 bits: that's what a float holds exactly.</summary>
        public void Do(ref int v) { float f = v; Do(ref f); v = (int)f; }
        public void Do(ref bool v) { float f = v ? 1f : 0f; Do(ref f); v = f > 0.5f; }
        public void Do(ref Vector2 v) { Do(ref v.x); Do(ref v.y); }
        public void Do(ref Vector3 v) { Do(ref v.x); Do(ref v.y); Do(ref v.z); }

        /// <summary>
        /// Between these two, up to 24 numbers that are nothing most of the time (Rare). Only those that are something get a place
        /// on the tape; one number in front says which. Yes or no needs no place at all.
        /// </summary>
        public void Open()
        {
            slot = At; mask = 0; bit = 0;
            Do(ref mask);
        }

        public void Rare(ref float v)
        {
            if (Writing) { if (v != 0f) { mask |= 1 << bit; Do(ref v); } }
            else if ((mask >> bit & 1) != 0) Do(ref v);
            else v = 0f;
            bit++;
        }

        public void Rare(ref Vector2 v) { Rare(ref v.x); Rare(ref v.y); }
        public void Rare(ref Vector3 v) { Rare(ref v.x); Rare(ref v.y); Rare(ref v.z); }

        public void Rare(ref bool v)
        {
            if (Writing) { if (v) mask |= 1 << bit; }
            else v = (mask >> bit & 1) != 0;
            bit++;
        }

        public void Close()
        {
            if (bit > 24) throw new InvalidOperationException("more than fits into one number: " + bit);
            if (Writing) Data[slot] = mask;
        }

        /// <summary>A list of yes and no.</summary>
        public void Do(bool[] all)
        {
            for (int i = 0; i < all.Length; i += 24)
            {
                int bits = 0;
                for (int k = 0; k < 24 && i + k < all.Length; k++) if (all[i + k]) bits |= 1 << k;
                Do(ref bits);
                for (int k = 0; k < 24 && i + k < all.Length; k++) all[i + k] = (bits >> k & 1) != 0;
            }
        }
    }

    /// <summary>Like System.Random, but it can go over the line: then the same is thrown on both machines.</summary>
    public sealed class Dice
    {
        uint state;

        public Dice(int seed) { state = (uint)seed * 747796405u + 2891336453u; }

        uint Throw()
        {
            state += 0x9E3779B9u;
            uint z = state;
            z = (z ^ z >> 16) * 0x85EBCA6Bu;
            z = (z ^ z >> 13) * 0xC2B2AE35u;
            return z ^ z >> 16;
        }

        /// <summary>From 0 to one less than this.</summary>
        public int Next(int most) => (int)((ulong)Throw() * (ulong)most >> 32);
        /// <summary>From 0 to just under 1.</summary>
        public double NextDouble() => Throw() / 4294967296.0;

        public void Sync(Tape t)
        {
            int low = (int)(state & 0xFFFF), high = (int)(state >> 16);
            t.Do(ref low); t.Do(ref high);
            state = (uint)high << 16 | (uint)low;
        }
    }
}
