using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum Sound : byte
{
    Shoot, Hit, ZombieDie, Hurt, PlayerDie, Spawn,
    Jump, Land, Shove, Bump, Dash, Splash, Pickup,
    Beep, Go, Win, Click,
    Reload, Empty, Headshot, Explode, Heal, Stomp, Spring, Crumble, Power, Clash, Brace,
    Sniper, Bolt, Glass, Ding,
    Spray, Splat,
    BowDraw, BowShot, ArrowHit, Cheer,
    Growl, Howl, Heart, Snap, Sizzle,
    Shade,
}

/// <summary>
/// Procedurally synthesized sound effects (no audio files). When hosting, every sound is also
/// forwarded to the joiner inside the next snapshot.
/// </summary>
public static class Sfx
{
    /// <summary>How loud effects and music are, 0 to 1. The master volume goes on top, for everything at once.</summary>
    public static float Volume = 1f, Music = 1f;
    /// <summary>Music is off for now (the M key), whatever its volume.</summary>
    public static bool MusicOff;
    public static float MusicVolume => MusicOff ? 0f : Music;

    static float master = 0.8f;
    static bool muted;
    public static float Master { get => master; set { master = Mathf.Clamp01(value); SetMaster(); } }
    public static bool Muted { get => muted; set { muted = value; SetMaster(); } }
    static void SetMaster() => AudioListener.volume = muted ? 0f : master;

    const int Rate = 44100;

    static AudioClip[] clips;
    static AudioSource[] sources;
    static int next;
    static readonly List<(byte id, float vol, float pitch)> pending = new List<(byte, float, float)>();

    public static void Play(Sound s, float volume = 1f, float pitch = 1f)
    {
        PlayLocal(s, volume, pitch);
        if (NetSession.Mode == NetSession.Role.Host && NetSession.Instance.PeerConnected && pending.Count < 64)
            pending.Add(((byte)s, volume, pitch));
    }

    /// <summary>Only on this machine: for menus.</summary>
    public static void PlayLocal(Sound s, float volume = 1f, float pitch = 1f) => PlayAt(s, Mathf.Clamp01(volume) * Volume, pitch);

    /// <summary>A short sound to judge a new volume by: a tick for effects, a few notes for music.</summary>
    public static void Preview(bool music)
    {
        if (Time.unscaledTime - lastPreview < 0.15f) return; // dragging a slider changes it every frame
        lastPreview = Time.unscaledTime;
        if (music) PlayAt(Sound.Heal, MusicVolume, 1f);
        else PlayAt(Sound.Pickup, Volume, 1f);
    }
    static float lastPreview = -1f;

    static void PlayAt(Sound s, float volume, float pitch)
    {
        Init();
        var src = sources[next++ % sources.Length];
        src.pitch = pitch * UnityEngine.Random.Range(0.94f, 1.06f);
        src.PlayOneShot(clips[(int)s], volume);
    }

    // ---- network ----
    public static void WriteEvents(BinaryWriter w)
    {
        w.Write((byte)pending.Count);
        foreach (var e in pending) { w.Write(e.id); w.Write(e.vol); w.Write(e.pitch); }
        pending.Clear();
    }

    public static void ReadEvents(BinaryReader r)
    {
        int n = r.ReadByte();
        for (int i = 0; i < n; i++)
        {
            byte id = r.ReadByte(); float vol = r.ReadSingle(), pitch = r.ReadSingle();
            if (id < Enum.GetValues(typeof(Sound)).Length) PlayLocal((Sound)id, vol, pitch);
        }
    }

    // ---- synthesis ----
    static void Init()
    {
        if (sources != null && sources[0] != null) return;
        var go = new GameObject("Sfx");
        UnityEngine.Object.DontDestroyOnLoad(go);
        sources = new AudioSource[20];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = go.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].spatialBlend = 0f;
        }
        if (clips != null) return;

        int count = Enum.GetValues(typeof(Sound)).Length;
        clips = new AudioClip[count];
        clips[(int)Sound.Shoot] = Synth("Shoot", 0.22f, 1, (t, n) => n.Low(0.55f) * Env(t, 28) * 0.9f + Sine(95, t) * Env(t, 22) * 0.8f);
        clips[(int)Sound.Hit] = Synth("Hit", 0.12f, 2, (t, n) => n.Low(0.25f) * Env(t, 40) * 0.9f + Sine(170, t) * Env(t, 30) * 0.5f);
        clips[(int)Sound.ZombieDie] = Synth("ZombieDie", 0.5f, 3, (t, n) => Square(Sweep(190, 55, t, 0.5f), t) * Env(t, 5) * 0.25f + n.Low(0.1f) * Env(t, 6) * 0.4f);
        clips[(int)Sound.Hurt] = Synth("Hurt", 0.22f, 4, (t, n) => Saw(Sweep(160, 90, t, 0.22f), t) * Env(t, 12) * 0.45f);
        clips[(int)Sound.PlayerDie] = Synth("PlayerDie", 0.9f, 5, (t, n) => Sine(Sweep(420, 70, t, 0.9f), t) * (1f - t / 0.9f) * 0.6f + n.Low(0.08f) * Env(t, 4) * 0.3f);
        clips[(int)Sound.Spawn] = Synth("Spawn", 0.5f, 6, (t, n) => n.Low(0.04f) * Mathf.Sin(Mathf.PI * t / 0.5f) * 1.2f);
        clips[(int)Sound.Jump] = Synth("Jump", 0.16f, 7, (t, n) => (Sine(Sweep(280, 720, t, 0.16f), t) + 0.3f * Sine(Sweep(840, 2160, t, 0.16f), t)) * Env(t, 9) * 0.4f);
        clips[(int)Sound.Land] = Synth("Land", 0.1f, 8, (t, n) => n.Low(0.12f) * Env(t, 45) * 1.0f);
        clips[(int)Sound.Shove] = Synth("Shove", 0.18f, 9, (t, n) => n.Low(0.4f) * Env(t, 25) * 0.7f + Sine(110, t) * Env(t, 18) * 0.6f);
        clips[(int)Sound.Bump] = Synth("Bump", 0.3f, 10, (t, n) => Sine(Sweep(110, 50, t, 0.3f), t) * Env(t, 12) * 0.9f + n.Low(0.3f) * Env(t, 40) * 0.5f);
        clips[(int)Sound.Dash] = Synth("Dash", 0.28f, 11, (t, n) => n.Low(Mathf.Lerp(0.03f, 0.5f, t / 0.28f)) * Mathf.Sin(Mathf.PI * t / 0.28f) * 0.9f);
        clips[(int)Sound.Splash] = Synth("Splash", 0.7f, 12, (t, n) => n.Low(0.35f) * Env(t, 5) * (0.6f + 0.4f * Mathf.Sin(t * 90f)) * 0.7f);
        clips[(int)Sound.Pickup] = Synth("Pickup", 0.35f, 13, (t, n) => Arp(t, 0.06f, 784, 988, 1175, 1568) * 0.35f);
        clips[(int)Sound.Beep] = Synth("Beep", 0.13f, 14, (t, n) => Sine(660, t) * Fade(t, 0.13f) * 0.35f);
        clips[(int)Sound.Go] = Synth("Go", 0.4f, 15, (t, n) => (Sine(988, t) + 0.5f * Sine(1318, t)) * Env(t, 5) * 0.35f);
        clips[(int)Sound.Win] = Synth("Win", 0.9f, 16, (t, n) => Arp(t, 0.11f, 523, 659, 784, 1047) * 0.35f);
        clips[(int)Sound.Click] = Synth("Click", 0.05f, 17, (t, n) => Sine(1200, t) * Env(t, 80) * 0.3f);
        clips[(int)Sound.Reload] = Synth("Reload", 0.3f, 18, (t, n) => (n.Low(0.7f) * Env(t, 70) + (t > 0.16f ? n.Low(0.5f) * Env(t - 0.16f, 45) + Sine(320, t) * Env(t - 0.16f, 60) * 0.5f : 0f)) * 0.7f);
        clips[(int)Sound.Empty] = Synth("Empty", 0.06f, 19, (t, n) => (n.Low(0.8f) + Sine(900, t)) * Env(t, 90) * 0.35f);
        clips[(int)Sound.Headshot] = Synth("Headshot", 0.22f, 20, (t, n) => n.Low(0.6f) * Env(t, 50) * 0.8f + (Sine(1480, t) + 0.5f * Sine(2220, t)) * Env(t, 18) * 0.3f);
        clips[(int)Sound.Explode] = Synth("Explode", 1.1f, 21, (t, n) => n.Low(Mathf.Lerp(0.35f, 0.03f, Mathf.Clamp01(t * 3f))) * Env(t, 4.5f) * 1.3f + Sine(Sweep(95, 32, t, 1.1f), t) * Env(t, 5) * 0.8f);
        clips[(int)Sound.Heal] = Synth("Heal", 0.45f, 22, (t, n) => Arp(t, 0.08f, 523, 784, 1047) * 0.3f);
        clips[(int)Sound.Stomp] = Synth("Stomp", 0.25f, 23, (t, n) => Sine(Sweep(520, 110, t, 0.25f), t) * Env(t, 12) * 0.7f + n.Low(0.3f) * Env(t, 50) * 0.5f);
        clips[(int)Sound.Spring] = Synth("Spring", 0.4f, 24, (t, n) => Sine(Sweep(180, 900, t, 0.4f) + 14f * Mathf.Sin(t * 120f) * Env(t, 6), t) * Env(t, 7) * 0.5f);
        clips[(int)Sound.Crumble] = Synth("Crumble", 0.5f, 25, (t, n) => n.Low(0.12f) * Env(t, 7) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 70f))) * 1.1f);
        clips[(int)Sound.Power] = Synth("Power", 0.6f, 26, (t, n) => (Saw(Sweep(90, 360, t, 0.6f), t) * 0.25f + Sine(Sweep(180, 720, t, 0.6f), t) * 0.4f) * Mathf.Sin(Mathf.PI * t / 0.6f));
        clips[(int)Sound.Clash] = Synth("Clash", 0.5f, 27, (t, n) => Sine(Sweep(140, 42, t, 0.5f), t) * Env(t, 8) + n.Low(0.5f) * Env(t, 22) * 0.7f + Sine(1900, t) * Env(t, 30) * 0.15f);
        clips[(int)Sound.Brace] = Synth("Brace", 0.18f, 28, (t, n) => n.Low(0.18f) * Env(t, 16) * 0.8f + Sine(75, t) * Env(t, 20) * 0.6f);
        clips[(int)Sound.Sniper] = Synth("Sniper", 1.3f, 29, (t, n) => n.Low(Mathf.Lerp(0.8f, 0.05f, Mathf.Clamp01(t * 5f))) * (Env(t, 16) * 1.3f + Env(t, 3.2f) * 0.3f) + Sine(Sweep(150, 45, t, 1.3f), t) * Env(t, 11) * 0.8f);
        clips[(int)Sound.Bolt] = Synth("Bolt", 0.42f, 30, (t, n) => (n.Low(0.8f) * Env(t, 60) + (t > 0.12f ? n.Low(0.5f) * Env(t - 0.12f, 30) * 0.4f : 0f) + (t > 0.28f ? n.Low(0.7f) * Env(t - 0.28f, 55) + Sine(420, t) * Env(t - 0.28f, 60) * 0.5f : 0f)) * 0.6f);
        // A ratchet running down a spring roller, and the bar knocking at the end.
        clips[(int)Sound.Shade] = Synth("Shade", 0.42f, 37, (t, n) => n.Low(0.75f) * (0.25f + 0.75f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 95f)), 5f)) * Mathf.Clamp01(t * 25f) * Mathf.Clamp01((0.36f - t) * 14f) * 0.4f + (t > 0.32f ? (n.Low(0.3f) + Sine(170, t) * 0.6f) * Env(t - 0.32f, 45) * 0.6f : 0f));
        clips[(int)Sound.Glass] = Synth("Glass", 0.8f, 31, (t, n) => n.Low(0.95f) * Env(t, 14) * 0.6f + (Sine(2637, t) + Sine(3520, t) * 0.8f + Sine(4699, t) * 0.6f) * Env(t, 7) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 61f))) * 0.16f);
        clips[(int)Sound.Ding] = Synth("Ding", 0.9f, 32, (t, n) => (Sine(1047, t) + 0.4f * Sine(2094, t) + 0.15f * Sine(3141, t)) * Env(t, 5) * 0.3f);
        clips[(int)Sound.Spray] = Synth("Spray", 0.16f, 33, (t, n) => n.Low(0.92f) * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.6f);
        clips[(int)Sound.Splat] = Synth("Splat", 0.2f, 34, (t, n) => n.Low(0.2f) * Env(t, 30) * 0.9f + Sine(Sweep(260, 620, t, 0.2f), t) * Env(t, 22) * 0.5f);
        clips[(int)Sound.BowDraw] = Synth("BowDraw", 0.75f, 33, (t, n) => n.Low(0.3f) * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(55f, 120f, t / 0.75f))), 6f) * Mathf.Sin(Mathf.PI * t / 0.75f) * 0.5f + Sine(Sweep(120, 210, t, 0.75f), t) * Mathf.Sin(Mathf.PI * t / 0.75f) * 0.06f);
        clips[(int)Sound.BowShot] = Synth("BowShot", 0.4f, 34, (t, n) => (Sine(150, t) + 0.5f * Sine(303, t) + 0.25f * Sine(611, t)) * Env(t, 14) * 0.5f + n.Low(0.5f) * Env(t, 26) * 0.8f);
        clips[(int)Sound.ArrowHit] = Synth("ArrowHit", 0.3f, 35, (t, n) => n.Low(0.35f) * Env(t, 60) * 0.9f + Sine(Sweep(230, 120, t, 0.3f), t) * Env(t, 26) * 0.6f + Sine(46f, t) * Sine(410, t) * Env(t, 14) * 0.25f);
        clips[(int)Sound.Cheer] = Synth("Cheer", 2.4f, 36, (t, n) => n.Low(0.16f + 0.05f * Mathf.Sin(t * 9f)) * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((2.4f - t) / 1.6f) * (0.75f + 0.25f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7.3f)) * 0.75f);
        clips[(int)Sound.Growl] = Synth("Growl", 0.9f, 33, (t, n) => (Saw(Sweep(88, 46, t, 0.9f), t) * 0.5f + n.Low(0.12f) * 0.7f) * (0.55f + 0.45f * Mathf.Sin(t * 170f)) * Mathf.Sin(Mathf.PI * Mathf.Pow(t / 0.9f, 0.6f)) * 0.8f);
        clips[(int)Sound.Howl] = Synth("Howl", 2.6f, 34, (t, n) => { float hz = t < 0.7f ? Sweep(210, 430, t, 0.7f) : (Sweep(210, 430, 0.7f, 0.7f) * 0.7f + Sweep(430, 250, t - 0.7f, 1.9f) * (t - 0.7f)) / t; return (Sine(hz, t) + 0.35f * Sine(hz * 2f, t) + n.Low(0.2f) * 0.12f) * Mathf.Sin(Mathf.PI * Mathf.Pow(t / 2.6f, 0.7f)) * 0.4f; });
        clips[(int)Sound.Heart] = Synth("Heart", 0.42f, 35, (t, n) => Sine(Sweep(68, 44, t, 0.42f), t) * Env(t, 20) + (t > 0.2f ? Sine(Sweep(60, 40, t - 0.2f, 0.22f), t - 0.2f) * Env(t - 0.2f, 22) * 0.8f : 0f));
        clips[(int)Sound.Snap] = Synth("Snap", 0.5f, 36, (t, n) => n.Low(0.8f) * Env(t, 55) + (Sine(1240, t) + Sine(1870, t) * 0.7f + Sine(2930, t) * 0.4f) * Env(t, 13) * 0.28f + Sine(120, t) * Env(t, 25) * 0.6f);
        clips[(int)Sound.Sizzle] = Synth("Sizzle", 1.8f, 37, (t, n) => n.Low(0.75f) * Mathf.Sin(Mathf.PI * Mathf.Pow(t / 1.8f, 0.4f)) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 47f) * Mathf.Sin(t * 31f))) * 0.7f);
    }

    class Noise
    {
        readonly System.Random rng;
        float lp;
        public Noise(int seed) { rng = new System.Random(seed); }
        public float White() => (float)rng.NextDouble() * 2f - 1f;
        /// <summary>Low-passed noise; smaller k = darker/rumblier.</summary>
        public float Low(float k) { lp += (White() - lp) * k; return lp / Mathf.Sqrt(k / (2f - k)) * 0.6f; } // ~constant loudness for any k
    }

    static AudioClip Synth(string name, float duration, int seed, Func<float, Noise, float> f)
    {
        int n = Mathf.CeilToInt(duration * Rate);
        var data = new float[n];
        var noise = new Noise(seed);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float edge = Mathf.Clamp01((n - i) / (Rate * 0.005f)); // 5 ms fade-out, no clicks
            data[i] = Mathf.Clamp(f(t, noise) * edge, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Env(float t, float decay) => Mathf.Exp(-t * decay);
    static float Fade(float t, float d) => Mathf.Clamp01(1f - t / d);
    static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    static float Square(float hz, float t) => Mathf.Sign(Sine(hz, t)) * 0.7f;
    static float Saw(float hz, float t) => 2f * (t * hz - Mathf.Floor(t * hz + 0.5f));
    // Exponential pitch sweep, integrated so the phase stays continuous.
    static float Sweep(float from, float to, float t, float dur)
    {
        float k = Mathf.Log(to / from) / dur;
        return Mathf.Abs(k) < 1e-4f ? from : from * (Mathf.Exp(k * t) - 1f) / (k * Mathf.Max(t, 1e-5f));
    }
    static float Arp(float t, float step, params float[] notes)
    {
        int i = Mathf.Min((int)(t / step), notes.Length - 1);
        float local = t - i * step;
        float decay = i == notes.Length - 1 ? 4f : 14f;
        return (Sine(notes[i], t) + 0.3f * Sine(notes[i] * 2f, t)) * Env(local, decay);
    }
}
