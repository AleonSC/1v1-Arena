using System;

namespace Racing.Sim
{
    /// <summary>Writes a race into an array of floats, or reads it back: the same lines of code do both, so the two can't disagree.</summary>
    public sealed class Tape
    {
        public float[] Data = new float[1024];
        public int At;
        public bool Writing;

        public Tape Start(bool writing) { Writing = writing; At = 0; return this; }

        public void Do(ref float v)
        {
            if (Writing && At >= Data.Length) Array.Resize(ref Data, At * 2);
            if (Writing) Data[At] = v; else v = Data[At];
            At++;
        }

        public void Do(ref int v) { float f = v; Do(ref f); v = (int)f; }
        public void Do(ref bool v) { float f = v ? 1f : 0f; Do(ref f); v = f > 0.5f; }
        public void Do(ref Item v) { int i = (int)v; Do(ref i); v = (Item)i; }
    }
}
