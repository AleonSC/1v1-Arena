// What RaceAudio.cs needs of Unity, and a mixer that writes down what it would sound like.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnityEngine
{
    public static class SystemInfo { public static int processorCount => 5; }
    public enum RuntimePlatform { LinuxPlayer, WebGLPlayer }
    public static partial class Application { public static RuntimePlatform platform => RuntimePlatform.LinuxPlayer; }
    public static partial class Debug { public static void LogException(Exception e) => Console.WriteLine(e); }

    public sealed class AudioClip : Object
    {
        public float[] Data;
        public int channels, frequency, samples;
        public float length => (float)samples / frequency;
        public static AudioClip Create(string name, int length, int channels, int rate, bool stream) => new AudioClip { name = name, samples = length, channels = channels, frequency = rate };
        public bool SetData(float[] data, int from) { Data = data; return true; }
    }

    public sealed class AudioLowPassFilter : Behaviour { public float cutoffFrequency = 5000; }

    public sealed class AudioSource : Behaviour
    {
        public static readonly List<AudioSource> All = new List<AudioSource>();
        public AudioSource() => All.Add(this);
        public AudioClip clip;
        public bool playOnAwake, loop;
        public float spatialBlend, volume = 1, pitch = 1, panStereo;
        public bool isPlaying { get; private set; }
        public float time { get => clip == null ? 0 : (float)(at / clip.frequency); set => at = value * clip.frequency; }
        double at;
        float left, right; // as loud as it was a moment ago
        Racing.Procedural.Filter lowLeft, lowRight;
        public void Play() { if (!loop) { at = 0; left = right = -1; } isPlaying = clip != null; }
        public void Pause() => isPlaying = false;
        public void Stop() { isPlaying = false; at = 0; }

        public void Mix(float[] into, int from, int n, int rate)
        {
            float l = isPlaying ? volume * Mathf.Min(1, 1 - panStereo) : 0, r = isPlaying ? volume * Mathf.Min(1, 1 + panStereo) : 0;
            if (left < 0) { left = l; right = r; }
            if (clip == null || !isPlaying && left == 0 && right == 0) return;
            AudioLowPassFilter low = GetComponent<AudioLowPassFilter>();
            bool filtered = low != null && low.enabled;
            if (filtered) { lowLeft.Tune(low.cutoffFrequency, 0.7f, rate); lowRight.Tune(low.cutoffFrequency, 0.7f, rate); }
            double step = pitch * clip.frequency / rate;
            for (int i = 0; i < n; i++)
            {
                if (at >= clip.samples - 1) { if (loop) at %= clip.samples - 1; else { isPlaying = false; left = right = 0; return; } }
                int k = (int)at, c = clip.channels;
                float f = (float)(at - k), a = clip.Data[k * c] * (1 - f) + clip.Data[(k + 1) * c] * f, b = c == 1 ? a : clip.Data[k * 2 + 1] * (1 - f) + clip.Data[k * 2 + 3] * f, u = (i + 1f) / n;
                if (filtered) { lowLeft.Run(a); a = lowLeft.Low; lowRight.Run(b); b = lowRight.Low; }
                into[(from + i) * 2] += a * (left + (l - left) * u);
                into[(from + i) * 2 + 1] += b * (right + (r - right) * u);
                at += step;
            }
            left = l; right = r;
        }
    }
}

public static class Sfx { public static float Volume = 1, MusicVolume = 1; public static bool MusicOff; }

static class Ears
{
    const int Rate = 44100;
    static float[] all;

    /// <summary>Everything there is to hear in this film, a picture at a time. Waits until all of the sounds are made.</summary>
    public static void Listen(float seconds)
    {
        all = new float[(int)(seconds * Rate) * 2];
        Racing.SoundBank.Prepare();
        while (Racing.SoundBank.Get(Racing.Noise.Music) == null || Racing.SoundBank.Get(Racing.Noise.Building) == null || Racing.SoundBank.Get(Racing.Noise.Portal) == null || Racing.SoundBank.Get(Racing.Noise.Lost) == null)
            if (!Racing.SoundBank.Collect()) System.Threading.Thread.Sleep(20);
        while (Racing.SoundBank.Collect()) { }
    }

    public static void Hear(int frame, int fps)
    {
        int from = (int)((long)frame * Rate / fps), to = Math.Min((int)((long)(frame + 1) * Rate / fps), all.Length / 2);
        foreach (var s in UnityEngine.AudioSource.All) s.Mix(all, from, to - from, Rate);
    }

    /// <summary>The countdown, as in Sfx.cs.</summary>
    public static void Beep(float at, bool go)
    {
        int from = (int)(at * Rate), n = (int)((go ? 0.4f : 0.13f) * Rate);
        for (int i = 0; i < n && from + i < all.Length / 2; i++)
        {
            float t = (float)i / Rate, v = go ? (MathF.Sin(988 * MathF.Tau * t) + 0.5f * MathF.Sin(1318 * MathF.Tau * t)) * MathF.Exp(-5 * t) * 0.35f : MathF.Sin(660 * MathF.Tau * t) * Math.Max(0, 1 - t / 0.13f) * 0.35f;
            all[(from + i) * 2] += v;
            all[(from + i) * 2 + 1] += v;
        }
    }

    public static void Write(string file)
    {
        using var w = new BinaryWriter(File.Create(file));
        w.Write("RIFF".ToCharArray()); w.Write(36 + all.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(all.Length * 2);
        foreach (float v in all) w.Write((short)(Math.Clamp(v * 0.8f, -1f, 1f) * 32767)); // 0.8: the game's own master volume
        for (int s = 0; s < all.Length / 2 / Rate; s++) Console.Write($"{s} {Math.Sqrt(all.Skip(s * Rate * 2).Take(Rate * 2).Average(v => v * v)):F3}  ");
        Console.WriteLine($"loudest {all.Max(Math.Abs):F2}, over the top {all.Count(v => Math.Abs(v * 0.8f) > 1)}");
    }
}
