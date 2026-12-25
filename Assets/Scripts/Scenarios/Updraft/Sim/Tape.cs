using System;
using UnityEngine;

namespace Fold.Sim
{
    /// <summary>Writes a game into an array of floats, or reads it back: the same lines of code do both, so the two can't disagree.</summary>
    public sealed class Tape
    {
        public float[] Data = new float[128];
        public int At;
        public bool Writing;

        public Tape Start(bool writing) { Writing = writing; At = 0; return this; }

        public void Do(ref float v)
        {
            if (Writing && At >= Data.Length) Array.Resize(ref Data, At * 2);
            if (Writing) Data[At] = v; else v = Data[At];
            At++;
        }

        public void Do(ref Vector3 v) { Do(ref v.x); Do(ref v.y); Do(ref v.z); }
        public void Do(ref Quaternion v) { Do(ref v.x); Do(ref v.y); Do(ref v.z); Do(ref v.w); }
        public void Do(ref int v) { float f = v; Do(ref f); v = (int)f; }
        public void Do(ref bool v) { float f = v ? 1f : 0f; Do(ref f); v = f > 0.5f; }

        public void Do<T>(ref T v) where T : struct, Enum
        {
            float f = Writing ? Convert.ToInt32(v) : 0f;
            Do(ref f);
            if (!Writing) v = (T)Enum.ToObject(typeof(T), (int)f);
        }
    }
}
