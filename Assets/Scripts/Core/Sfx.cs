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
    SaberOn, SaberOff, SaberSwing, SaberHeavy, SaberClash, SaberParry, SaberBurn, ForcePush, SaberGrind, ForcePull, SaberStorm,
    WarHorn, Hammer, Mallet, Ballista, Catapult, Cannon, StoneHit, Collapse, Creak, Ignite, Swords, Coins,
    SpellCharge, SpellSpark, SpellFire, SpellBurst, SpellFrost, FreezeHit, IceCrack, IceShatter, WardUp, WardHit, WardBreak, WardReflect,
    RuneDraw, LiftOff, HoleOpen, HoleSwallow, HoleBurst, Thunder, Blink,
    SunderPunch, SunderSmash, SunderBlink, SunderChime, SunderEmber, SunderShard, SunderFurnace, SunderLance, SunderGather, SunderRise, SunderBurst, SunderReady, SunderSwirl,
    AceGun, AceClang, AceRocket, AceBlast, AceScrape, AceRoll, AceLock, AcePop, AceJam, AceFlare,
    Sever,
    FaceWhoosh, FaceBoom, FaceStep, FaceKick, FaceHat, FaceBass, FaceSpark, FaceWheels, FaceTock, FaceCharge, FacePuff, FaceLick, FaceChord,
    MicroHum, Munch, Gulp, Burp,
    Shutter, Whirr, Clack, // the instant camera, and a magnet on the fridge
    WormOpen, WormTake, WormGive, WormShut, // the front door's: see Den/Sim/Wormhole.cs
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
    /// <summary>A new match: nobody has to hear the end of the last one.</summary>
    public static void Forget() => pending.Clear();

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
        // A blade is a low buzz: two saws a little apart. Moving, it swells and bends up; meeting another, it spits.
        clips[(int)Sound.SaberOn] = Synth("SaberOn", 0.75f, 38, (t, n) => Buzz(Sweep(48, 98, t, 0.75f), t) * Mathf.Clamp01(t * 9f) * Mathf.Clamp01((0.75f - t) * 3f) * 0.6f + n.Low(0.7f) * Env(t, 13) * 0.4f + Sine(Sweep(500, 1500, t, 0.75f), t) * Env(t, 9) * 0.12f);
        clips[(int)Sound.SaberOff] = Synth("SaberOff", 0.6f, 39, (t, n) => Buzz(Sweep(98, 34, t, 0.6f), t) * Mathf.Clamp01((0.6f - t) * 2.4f) * 0.55f + n.Low(0.35f) * Mathf.Sin(Mathf.PI * t / 0.6f) * 0.15f);
        clips[(int)Sound.SaberSwing] = Synth("SaberSwing", 0.36f, 40, (t, n) => { float up = Mathf.Sin(Mathf.PI * Mathf.Pow(t / 0.36f, 0.8f)); return (Buzz(96f, t + 0.0135f * Mathf.Sin(Mathf.PI * t / 0.36f)) * 0.55f + n.Low(0.12f + 0.2f * up) * 0.35f) * up * up; });
        clips[(int)Sound.SaberHeavy] = Synth("SaberHeavy", 0.52f, 41, (t, n) => { float up = Mathf.Sin(Mathf.PI * Mathf.Pow(t / 0.52f, 0.75f)); return (Buzz(74f, t + 0.024f * Mathf.Sin(Mathf.PI * t / 0.52f)) * 0.7f + n.Low(0.08f + 0.16f * up) * 0.45f) * up * up; });
        clips[(int)Sound.SaberClash] = Synth("SaberClash", 0.62f, 42, (t, n) => n.Low(0.95f) * Env(t, 26) * 0.75f + Crackle(t, n) * Env(t, 7) * 0.7f + Buzz(Sweep(230, 88, t, 0.62f), t) * Env(t, 8) * 0.55f + Sine(Sweep(130, 52, t, 0.62f), t) * Env(t, 13) * 0.6f);
        clips[(int)Sound.SaberParry] = Synth("SaberParry", 0.8f, 43, (t, n) => n.Low(0.95f) * Env(t, 34) * 0.7f + Crackle(t, n) * Env(t, 9) * 0.5f + (Sine(1480, t) + 0.6f * Sine(2217, t) + 0.35f * Sine(3520, t)) * Env(t, 6.5f) * 0.2f + Buzz(Sweep(190, 380, t, 0.8f), t) * Env(t, 9) * 0.45f);
        clips[(int)Sound.SaberBurn] = Synth("SaberBurn", 0.55f, 44, (t, n) => Sine(Sweep(140, 48, t, 0.55f), t) * Env(t, 15) * 0.8f + n.Low(0.75f) * (0.3f + 0.7f * Mathf.Abs(Mathf.Sin(t * 47f) * Mathf.Sin(t * 31f))) * Env(t, 7) * 0.75f + Buzz(Sweep(170, 80, t, 0.55f), t) * Env(t, 11) * 0.4f);
        // A chop, and then something wet that comes in spurts.
        clips[(int)Sound.Sever] = Synth("Sever", 0.9f, 60, (t, n) => n.Low(0.9f) * Env(t, 48) * 0.8f + Sine(Sweep(170, 46, t, 0.9f), t) * Env(t, 14) * 0.9f + n.Low(0.3f) * Mathf.Clamp01(t * 24f) * Env(t, 5) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 39f) * Mathf.Sin(t * 27f + 1f))) * 1.3f + Sine(Sweep(520, 240, t, 0.9f) + 90f * Mathf.Sin(t * 61f), t) * Mathf.Clamp01(t * 12f) * Env(t, 9) * 0.14f);
        clips[(int)Sound.ForcePush] = Synth("ForcePush", 0.9f, 45, (t, n) => Sine(Sweep(115, 30, t, 0.9f), t) * Mathf.Clamp01(t * 40f) * Env(t, 4.5f) + n.Low(Mathf.Lerp(0.3f, 0.02f, Mathf.Clamp01(t * 2f))) * Mathf.Clamp01(t * 30f) * Env(t, 5) * 0.9f);
        clips[(int)Sound.ForcePull] = Synth("ForcePull", 0.6f, 46, (t, n) => { float swell = Mathf.Pow(Mathf.Clamp01(t / 0.17f), 1.6f) * Env(Mathf.Max(0f, t - 0.17f), 11f); return (Sine(Sweep(34, 120, Mathf.Min(t, 0.2f), 0.2f), t) + n.Low(Mathf.Lerp(0.03f, 0.35f, Mathf.Clamp01(t / 0.17f))) * 0.9f) * swell; });
        clips[(int)Sound.SaberStorm] = Synth("SaberStorm", 1.15f, 47, (t, n) => { float up = Mathf.Clamp01(t / 0.6f), rise = up * up * Mathf.Clamp01((0.62f - t) * 40f), hit = t > 0.6f ? t - 0.6f : 0f; return (Buzz(Sweep(52, 210, Mathf.Min(t, 0.6f), 0.6f), t) * 0.6f + n.Low(0.05f + 0.3f * up) * 0.4f + (Sine(Sweep(420, 1680, Mathf.Min(t, 0.6f), 0.6f), t) + 0.5f * Sine(Sweep(630, 2520, Mathf.Min(t, 0.6f), 0.6f), t)) * 0.12f) * rise + (t > 0.6f ? (Sine(Sweep(120, 34, hit, 0.55f), hit) * Env(hit, 6f) + n.Low(0.4f) * Env(hit, 11f) * 0.8f) : 0f); });
        // Two calls, the second a fifth up, on a horn that takes a moment to speak.
        clips[(int)Sound.WarHorn] = Synth("WarHorn", 2.6f, 48, (t, n) =>
        {
            float Call(float at, float hz, float last) { float u = t - at; return u < 0f || u > last ? 0f : (Saw(hz, u + 0.0006f * Mathf.Sin(u * 34f)) * 0.3f + Saw(hz * 1.006f, u) * 0.25f + Sine(hz, u) * 0.5f + Sine(hz * 2f, u) * 0.25f) * Mathf.Clamp01(u * 11f) * Mathf.Clamp01((last - u) * 5f); }
            return (Call(0f, 147f, 0.75f) + Call(0.8f, 220f, 1.8f)) * 0.55f + n.Low(0.2f) * 0.03f * Mathf.Clamp01((2.6f - t) * 2f);
        });
        clips[(int)Sound.Hammer] = Synth("Hammer", 0.3f, 49, (t, n) => n.Low(0.7f) * Env(t, 70) * 0.7f + (Sine(1710, t) + 0.6f * Sine(2740, t) + 0.3f * Sine(4390, t)) * Env(t, 26) * 0.22f + Sine(210, t) * Env(t, 40) * 0.4f);
        clips[(int)Sound.Mallet] = Synth("Mallet", 0.26f, 50, (t, n) => n.Low(0.35f) * Env(t, 55) * 0.8f + (Sine(Sweep(330, 240, t, 0.26f), t) + 0.4f * Sine(615, t)) * Env(t, 30) * 0.6f);
        clips[(int)Sound.Ballista] = Synth("Ballista", 0.55f, 51, (t, n) => (Sine(92, t) + 0.6f * Sine(187, t) + 0.35f * Sine(379, t)) * Env(t, 10) * 0.65f + n.Low(0.55f) * Env(t, 34) * 0.9f + n.Low(0.4f) * Mathf.Clamp01(t * 20f) * Env(t, 9) * 0.25f);
        // The arm comes round, and slams into its stop.
        clips[(int)Sound.Catapult] = Synth("Catapult", 0.9f, 52, (t, n) => n.Low(0.2f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f)) * 0.5f + (t > 0.11f ? (n.Low(0.3f) * Env(t - 0.11f, 28) + Sine(Sweep(120, 58, t - 0.11f, 0.8f), t - 0.11f) * Env(t - 0.11f, 9) + Sine(310, t) * Env(t - 0.11f, 24) * 0.4f) * 0.9f : 0f) + n.Low(0.5f) * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 42f)), 8f) * Env(t, 4) * 0.25f);
        clips[(int)Sound.Cannon] = Synth("Cannon", 1.6f, 53, (t, n) => n.Low(Mathf.Lerp(0.7f, 0.025f, Mathf.Clamp01(t * 6f))) * (Env(t, 9) * 1.4f + Env(t, 2.6f) * 0.45f) + Sine(Sweep(130, 28, t, 1.6f), t) * Env(t, 5.5f) * 1.1f);
        clips[(int)Sound.StoneHit] = Synth("StoneHit", 0.6f, 54, (t, n) => n.Low(0.45f) * Env(t, 30) * 0.9f + Sine(Sweep(150, 48, t, 0.6f), t) * Env(t, 12) * 0.9f + n.Low(0.22f) * Env(t, 6) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 83f) * Mathf.Sin(t * 37f))) * 0.7f);
        clips[(int)Sound.Collapse] = Synth("Collapse", 1.9f, 55, (t, n) => n.Low(0.1f) * Env(t, 2.2f) * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 51f) * Mathf.Sin(t * 23f))) * 1.5f + n.Low(0.5f) * Env(Mathf.Repeat(t * 1.37f, 0.23f), 30) * Env(t, 2.4f) * 0.6f + Sine(Sweep(80, 34, t, 1.9f), t) * Env(t, 3) * 0.8f);
        // Wood about to give: little slips that come faster and faster.
        clips[(int)Sound.Creak] = Synth("Creak", 0.7f, 56, (t, n) => { float slip = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(46f, 120f, t / 0.7f))), 10f); return (Sine(Sweep(420, 610, t, 0.7f), t) * 0.4f + n.Low(0.35f) * 0.7f) * slip * Mathf.Sin(Mathf.PI * t / 0.7f) * 0.8f; });
        clips[(int)Sound.Ignite] = Synth("Ignite", 1.1f, 57, (t, n) => n.Low(Mathf.Lerp(0.06f, 0.3f, Mathf.Clamp01(t * 4f))) * Mathf.Clamp01(t * 9f) * Env(t, 3.2f) * 1.3f + n.Low(0.9f) * (Mathf.Sin(t * 173f) * Mathf.Sin(t * 91f) > 0.55f ? 0.5f : 0f) * Env(t, 2.5f));
        clips[(int)Sound.Swords] = Synth("Swords", 0.5f, 58, (t, n) => n.Low(0.95f) * Env(t, 60) * 0.5f + (Sine(2210, t) + 0.7f * Sine(3370, t) + 0.5f * Sine(5120, t)) * Env(t, 11) * 0.2f + Sine(740, t) * Env(t, 30) * 0.2f);
        clips[(int)Sound.Coins] = Synth("Coins", 0.4f, 59, (t, n) => { float s = 0f; for (int i = 0; i < 4; i++) { float u = t - i * 0.055f; if (u > 0f) s += (Sine(3100 + i * 430, u) + 0.6f * Sine(4700 + i * 610, u)) * Env(u, 30); } return s * 0.2f; });
        clips[(int)Sound.SaberGrind] = Synth("SaberGrind", 0.26f, 46, (t, n) => (Crackle(t, n) * 0.75f + Buzz(150f + 24f * Mathf.Sin(t * 60f) / 60f, t) * 0.4f) * Mathf.Sin(Mathf.PI * t / 0.26f));
        // Magic: bells a little out of tune, over fire, ice and thunder made of noise.
        clips[(int)Sound.SpellCharge] = Synth("SpellCharge", 0.6f, 48, (t, n) => (Chime(Sweep(330, 990, t, 0.6f), t) * 0.4f + n.Low(0.5f) * 0.12f) * Mathf.Pow(t / 0.6f, 1.5f) * Mathf.Clamp01((0.6f - t) * 12f));
        clips[(int)Sound.SpellSpark] = Synth("SpellSpark", 0.24f, 49, (t, n) => Sine(Sweep(2100, 420, t, 0.24f), t) * Env(t, 15) * 0.4f + Chime(1320, t) * Env(t, 20) * 0.22f + n.Low(0.8f) * Env(t, 38) * 0.45f);
        clips[(int)Sound.SpellFire] = Synth("SpellFire", 0.8f, 50, (t, n) => n.Low(Mathf.Lerp(0.4f, 0.05f, Mathf.Clamp01(t * 1.7f))) * Mathf.Clamp01(t * 22f) * Env(t, 4) * (0.8f + 0.2f * Mathf.Sin(t * 83f)) * 1.1f + Sine(Sweep(170, 52, t, 0.8f), t) * Env(t, 7) * 0.7f);
        clips[(int)Sound.SpellBurst] = Synth("SpellBurst", 1.3f, 51, (t, n) => Sine(Sweep(120, 28, t, 1.3f), t) * Env(t, 4.5f) * 0.95f + n.Low(Mathf.Lerp(0.55f, 0.025f, Mathf.Clamp01(t * 3.2f))) * Env(t, 3.6f) * 1.2f + Crackle(t, n) * Env(t, 3.2f) * Mathf.Clamp01(t * 9f) * 0.22f);
        clips[(int)Sound.SpellFrost] = Synth("SpellFrost", 0.7f, 52, (t, n) => n.Low(0.95f) * Mathf.Clamp01(t * 30f) * Env(t, 8) * 0.4f + (Chime(1568, t) + 0.7f * Chime(2349, t)) * Env(t, 7) * (0.7f + 0.3f * Sine(27, t)) * 0.26f);
        clips[(int)Sound.FreezeHit] = Synth("FreezeHit", 1f, 53, (t, n) => n.Low(0.95f) * Env(t, 20) * 0.7f + Snaps(t, n, 26f) * Env(t, 3.4f) * 0.8f + (Sine(1976, t) + Sine(2960, t) * 0.7f + Sine(4186, t) * 0.4f) * Env(t, 5) * 0.12f + Sine(Sweep(200, 62, t, 1f), t) * Env(t, 9) * 0.6f);
        clips[(int)Sound.IceCrack] = Synth("IceCrack", 0.26f, 54, (t, n) => n.Low(0.95f) * Env(t, 42) * 0.8f + Snaps(t, n, 60f) * Env(t, 14) * 0.7f + Sine(2489, t) * Env(t, 32) * 0.18f);
        clips[(int)Sound.IceShatter] = Synth("IceShatter", 1f, 55, (t, n) => n.Low(0.95f) * Env(t, 15) * 0.8f + Snaps(t, n, 34f) * Env(t, 4) * 0.7f + (Sine(2637, t) + Sine(3729, t) * 0.8f + Sine(5274, t) * 0.5f) * Env(t, 7) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 73f))) * 0.15f + Sine(Sweep(150, 60, t, 1f), t) * Env(t, 14) * 0.5f);
        clips[(int)Sound.WardUp] = Synth("WardUp", 0.9f, 56, (t, n) => (Chime(392, t) + Chime(588, t) * 0.8f + Chime(784, t) * 0.6f) * Mathf.Clamp01(t * 16f) * Env(t, 4) * 0.28f + n.Low(0.25f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 3f)) * 0.35f);
        clips[(int)Sound.WardHit] = Synth("WardHit", 0.5f, 57, (t, n) => (Chime(294, t) + Chime(441, t) * 0.7f) * Env(t, 9) * 0.38f + Sine(Sweep(150, 70, t, 0.5f), t) * Env(t, 16) * 0.6f + n.Low(0.6f) * Env(t, 40) * 0.5f);
        clips[(int)Sound.WardBreak] = Synth("WardBreak", 1f, 58, (t, n) => (Chime(Sweep(620, 190, t, 1f), t) + Chime(Sweep(880, 260, t, 1f), t) * 0.7f) * Env(t, 4.5f) * 0.3f + Snaps(t, n, 30f) * Env(t, 4) * 0.7f + n.Low(0.9f) * Env(t, 18) * 0.7f);
        clips[(int)Sound.WardReflect] = Synth("WardReflect", 0.8f, 59, (t, n) => (Chime(1175, t) + Chime(1762, t) * 0.7f) * Env(t, 5) * 0.32f + Sine(Sweep(400, 1600, t, 0.8f), t) * Env(t, 12) * 0.3f + n.Low(0.95f) * Env(t, 40) * 0.5f);
        clips[(int)Sound.RuneDraw] = Synth("RuneDraw", 0.9f, 60, (t, n) => Arp(t, 0.09f, 330, 440, 554, 659, 880) * 0.26f + n.Low(0.85f) * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 41f)), 3f) * Env(t, 4) * 0.22f);
        clips[(int)Sound.LiftOff] = Synth("LiftOff", 1.1f, 61, (t, n) => Chime(Sweep(196, 784, t, 1.1f) + 3f * Mathf.Sin(t * 38f) / Mathf.Max(t, 0.05f) * 0.2f, t) * Mathf.Sin(Mathf.PI * Mathf.Pow(t / 1.1f, 0.6f)) * 0.42f + n.Low(Mathf.Lerp(0.04f, 0.4f, t / 1.1f)) * Mathf.Sin(Mathf.PI * t / 1.1f) * 0.4f);
        clips[(int)Sound.HoleOpen] = Synth("HoleOpen", 1.1f, 62, (t, n) => Buzz(Sweep(240, 36, t, 1.1f), t) * Env(t, 3) * 0.6f + Sine(Sweep(90, 30, t, 1.1f), t) * Env(t, 2.4f) * 0.8f + n.Low(0.12f) * Mathf.Clamp01(t * 5f) * Env(t, 3) * 0.6f);
        clips[(int)Sound.HoleSwallow] = Synth("HoleSwallow", 0.4f, 63, (t, n) => Sine(Sweep(880, 70, t, 0.4f), t) * Env(t, 6) * 0.6f + n.Low(0.3f) * Mathf.Sin(Mathf.PI * t / 0.4f) * 0.5f);
        clips[(int)Sound.HoleBurst] = Synth("HoleBurst", 1.3f, 64, (t, n) => t < 0.14f ? n.Low(0.4f) * t / 0.14f * 0.6f : Sine(Sweep(170, 26, t - 0.14f, 1.16f), t - 0.14f) * Env(t - 0.14f, 4) + n.Low(0.3f) * Env(t - 0.14f, 9) * 0.9f + Chime(233, t) * Env(t - 0.14f, 4) * 0.3f);
        clips[(int)Sound.Thunder] = Synth("Thunder", 1.7f, 65, (t, n) => n.Low(0.98f) * Env(t, 24) * 1.1f + Crackle(t, n) * Env(t, 8) * 0.9f + Buzz(Sweep(260, 70, t, 1.7f), t) * Env(t, 9) * 0.4f + n.Low(0.05f) * Mathf.Clamp01(t * 10f) * Env(t, 2.4f) * (0.7f + 0.3f * Mathf.Sin(t * 21f)) * 1.2f);
        clips[(int)Sound.Blink] = Synth("Blink", 0.45f, 66, (t, n) => n.Low(Mathf.Lerp(0.08f, 0.8f, t / 0.2f)) * Mathf.Pow(Mathf.Clamp01(t / 0.16f), 2f) * (t < 0.16f ? 1f : Env(t - 0.16f, 26)) * 0.8f + Chime(Sweep(520, 1560, t, 0.45f), t) * Mathf.Sin(Mathf.PI * t / 0.45f) * 0.3f);
        // Skysunder: stone fists, a furnace against a lake.
        clips[(int)Sound.SunderPunch] = Synth("SunderPunch", 0.26f, 60, (t, n) => Sine(Sweep(210, 52, t, 0.26f), t) * Env(t, 19) * 1.1f + n.Low(0.5f) * Env(t, 52) * 0.9f + n.Low(0.16f) * Env(t, 20) * 0.5f);
        clips[(int)Sound.SunderSmash] = Synth("SunderSmash", 0.95f, 61, (t, n) => Mathf.Clamp(Sine(Sweep(170, 30, t, 0.95f), t) * Env(t, 5.5f) * 1.6f, -0.9f, 0.9f) + n.Low(0.6f) * Env(t, 34) + n.Low(0.07f) * Env(t, 4.5f) * 0.9f);
        // There one moment: a breath sucked in, and a click.
        clips[(int)Sound.SunderBlink] = Synth("SunderBlink", 0.3f, 62, (t, n) => { float up = Mathf.Clamp01(t / 0.11f); return t < 0.11f ? (n.Low(0.05f + 0.6f * up) * 0.6f + Sine(Sweep(380, 2600, t, 0.11f), t) * 0.25f) * up * up : (Sine(Sweep(1900, 260, t - 0.11f, 0.19f), t - 0.11f) * 0.4f + n.Low(0.8f) * 0.5f) * Env(t - 0.11f, 30); });
        clips[(int)Sound.SunderChime] = Synth("SunderChime", 1.1f, 63, (t, n) => (Sine(1175, t) + 0.7f * Sine(1762, t) + 0.5f * Sine(2637, t) * Env(t, 6) + 0.35f * Sine(3951, t) * Env(t, 10)) * Env(t, 4.2f) * 0.22f + n.Low(0.9f) * Env(t, 70) * 0.6f + Sine(196, t) * Env(t, 16) * 0.5f);
        clips[(int)Sound.SunderEmber] = Synth("SunderEmber", 0.42f, 64, (t, n) => n.Low(Mathf.Lerp(0.4f, 0.06f, t / 0.42f)) * Env(t, 9) * 1.1f + Sine(Sweep(300, 80, t, 0.42f), t) * Env(t, 14) * 0.6f);
        clips[(int)Sound.SunderShard] = Synth("SunderShard", 0.5f, 65, (t, n) => (Sine(Sweep(3100, 1450, t, 0.5f), t) + 0.6f * Sine(Sweep(4650, 2170, t, 0.5f), t)) * Env(t, 13) * 0.22f + n.Low(0.95f) * Env(t, 24) * 0.45f + (t > 0.05f ? Sine(2350, t) * Env(t - 0.05f, 11) * 0.1f : 0f));
        clips[(int)Sound.SunderFurnace] = Synth("SunderFurnace", 1.7f, 66, (t, n) => { float on = Mathf.Clamp01(t * 22f) * Mathf.Clamp01((1.7f - t) * 1.6f); return Mathf.Clamp((Saw(58, t + 0.002f * Mathf.Sin(t * 41f)) * 0.5f + Saw(87.4f, t) * 0.3f + n.Low(0.22f + 0.1f * Mathf.Sin(t * 57f)) * 1.1f) * on, -0.85f, 0.85f) + Sine(Sweep(150, 34, Mathf.Min(t, 0.6f), 0.6f), Mathf.Min(t, 0.6f)) * Env(t, 7); });
        clips[(int)Sound.SunderLance] = Synth("SunderLance", 1.7f, 67, (t, n) => { float on = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((1.7f - t) * 1.6f), wave = 0.65f + 0.35f * Mathf.Sin(t * 73f); return ((Sine(784, t + 0.0009f * Mathf.Sin(t * 33f)) + 0.7f * Sine(1181, t) + 0.35f * Saw(196, t)) * 0.24f * wave + n.Low(0.85f) * 0.3f * wave) * on + Sine(Sweep(190, 48, Mathf.Min(t, 0.5f), 0.5f), Mathf.Min(t, 0.5f)) * Env(t, 9) * 0.8f; });
        clips[(int)Sound.SunderGather] = Synth("SunderGather", 1.2f, 68, (t, n) => (Saw(Sweep(62, 98, t, 1.2f), t) * 0.22f + Sine(Sweep(186, 294, t, 1.2f), t) * 0.2f * (0.7f + 0.3f * Mathf.Sin(t * 60f)) + n.Low(0.1f + 0.15f * t) * 0.55f) * Mathf.Sin(Mathf.PI * Mathf.Pow(t / 1.2f, 0.8f)));
        // As long as the wait before a new form breaks open: 48 frames.
        clips[(int)Sound.SunderRise] = Synth("SunderRise", 0.86f, 69, (t, n) => { float u = t / 0.86f, up = u * u * Mathf.Clamp01((0.86f - t) * 30f); return (Saw(Sweep(49, 294, t, 0.86f), t) * 0.3f + Saw(Sweep(73.5f, 441, t, 0.86f), t) * 0.22f + Sine(Sweep(392, 2352, t, 0.86f), t) * 0.16f + n.Low(0.04f + 0.5f * u) * 0.6f) * up * (0.8f + 0.2f * Mathf.Sin(t * t * 160f)); });
        clips[(int)Sound.SunderBurst] = Synth("SunderBurst", 2.2f, 70, (t, n) => Mathf.Clamp(Sine(Sweep(120, 26, t, 2.2f), t) * Env(t, 2.6f) * 1.5f + n.Low(Mathf.Lerp(0.6f, 0.04f, Mathf.Clamp01(t * 2.6f))) * Env(t, 3.4f) * 1.1f, -0.9f, 0.9f) + (Sine(294, t) + 0.8f * Sine(440, t) + 0.6f * Sine(587, t) + 0.3f * Sine(1175, t)) * Mathf.Clamp01(t * 14f) * Env(t, 1.9f) * 0.13f);
        clips[(int)Sound.SunderReady] = Synth("SunderReady", 0.7f, 71, (t, n) => (Arp(t, 0.07f, 587, 880, 1175) + Sine(294, t) * Env(t, 6) * 0.6f) * 0.34f);
        clips[(int)Sound.SunderSwirl] = Synth("SunderSwirl", 2.1f, 72, (t, n) => { float turn = 0.55f + 0.45f * Mathf.Sin(t * Mathf.Lerp(9f, 34f, t / 2.1f)); return (n.Low(0.10f + 0.28f * turn) * 1.1f + Sine(Sweep(70, 130, t, 2.1f), t) * 0.35f) * (0.45f + 0.55f * turn) * Mathf.Clamp01(t * 5f) * Mathf.Clamp01((2.1f - t) * 4f); });
        clips[(int)Sound.AceGun] = Synth("AceGun", 0.16f, 80, (t, n) => Mathf.Clamp(n.Low(0.5f) * Env(t, 46) * 1.5f + Sine(Sweep(230, 70, t, 0.16f), t) * Env(t, 34) * 1.2f, -0.85f, 0.85f) + n.Low(0.1f) * Env(t, 22) * 0.35f);
        clips[(int)Sound.AceClang] = Synth("AceClang", 0.24f, 81, (t, n) => n.Low(0.7f) * Env(t, 90) * 0.7f + (Sine(1130, t) + 0.7f * Sine(1741, t) + 0.5f * Sine(2893, t)) * Env(t, 30) * 0.24f + Sine(150, t) * Env(t, 40) * 0.6f);
        clips[(int)Sound.AceRocket] = Synth("AceRocket", 1.1f, 82, (t, n) => n.Low(Mathf.Lerp(0.55f, 0.08f, t / 1.1f)) * Mathf.Clamp01(t * 60f) * Env(t, 3.2f) * 1.1f + Sine(Sweep(140, 60, t, 1.1f), t) * Env(t, 8) * 0.6f);
        clips[(int)Sound.AceBlast] = Synth("AceBlast", 1.8f, 83, (t, n) => Mathf.Clamp(n.Low(Mathf.Lerp(0.55f, 0.025f, Mathf.Clamp01(t * 2.4f))) * Env(t, 3f) * 1.5f + Sine(Sweep(110, 26, t, 1.8f), t) * Env(t, 3.4f) * 1.3f, -0.95f, 0.95f) + Crackle(t, n) * Env(t, 5) * 0.12f);
        clips[(int)Sound.AceScrape] = Synth("AceScrape", 0.6f, 84, (t, n) => (Sine(Sweep(1900, 700, t, 0.6f) + 90f * Mathf.Sin(t * 170f), t) * 0.25f + n.Low(0.35f) * 0.8f) * Env(t, 6) * (0.65f + 0.35f * Mathf.Sin(t * 120f)) + Sine(75, t) * Env(t, 14) * 0.8f);
        clips[(int)Sound.AceRoll] = Synth("AceRoll", 0.62f, 85, (t, n) => { float u = t / 0.62f; return n.Low(0.05f + 0.35f * Mathf.Sin(Mathf.PI * u)) * Mathf.Sin(Mathf.PI * u) * (0.75f + 0.25f * Mathf.Sin(t * 62f)) * 1.1f; });
        clips[(int)Sound.AceLock] = Synth("AceLock", 0.34f, 86, (t, n) => (Sine(1568, t) + 0.35f * Sine(3136, t)) * (t < 0.07f || t > 0.11f ? 1f : 0f) * Fade(t, 0.34f) * 0.34f);
        clips[(int)Sound.AcePop] = Synth("AcePop", 0.5f, 87, (t, n) => n.Low(0.8f) * Env(t, 60) + Sine(Sweep(620, 90, t, 0.5f), t) * Env(t, 20) * 0.8f + n.Low(0.12f) * Env(t, 9) * 0.35f);
        clips[(int)Sound.AceJam] = Synth("AceJam", 0.8f, 88, (t, n) => (Square(92, t) * 0.4f + n.Low(0.4f) * 0.6f) * (t < 0.24f && (int)(t * 25f) % 2 == 0 ? 1f : 0f) * 0.8f + n.Low(0.9f) * Mathf.Clamp01((t - 0.22f) * 20f) * Env(Mathf.Max(0f, t - 0.22f), 6) * 0.45f);
        // Four pops as they leave the plane, and the hiss of them burning
        clips[(int)Sound.AceFlare] = Synth("AceFlare", 1.5f, 89, (t, n) => { float p = t < 0.6f ? t % 0.15f : t - 0.45f; return n.Low(0.75f) * (Env(p, 55) * 0.65f + Mathf.Clamp01(t * 6f) * Env(t, 1.3f) * Fade(t, 1.5f) * 0.55f) + Sine(Sweep(340, 110, p, 0.6f), p) * Env(p, 38) * 0.5f; });
        // Before a match: round and soft, with nothing sharp at the start of them. See GameManager.FaceOff.cs for how loud.
        clips[(int)Sound.FaceWhoosh] = Synth("FaceWhoosh", 0.7f, 90, (t, n) => { float up = Mathf.Sin(Mathf.PI * Mathf.Pow(t / 0.7f, 0.6f)); return n.Low(0.02f + 0.16f * up) * up * up * 0.9f; });
        clips[(int)Sound.FaceBoom] = Synth("FaceBoom", 1.4f, 91, (t, n) => (Sine(Sweep(92, 38, t, 1.4f), t) * Env(t, 4.2f) * 0.78f + n.Low(Mathf.Lerp(0.12f, 0.015f, Mathf.Clamp01(t * 4f))) * Env(t, 5f) * 0.42f) * Mathf.Clamp01(t * 160f));
        clips[(int)Sound.FaceStep] = Synth("FaceStep", 0.26f, 92, (t, n) => (Sine(Sweep(120, 58, t, 0.26f), t) * Env(t, 17) * 0.8f + n.Low(0.14f) * Env(t, 26) * 0.6f) * Mathf.Clamp01(t * 250f));
        clips[(int)Sound.FaceKick] = Synth("FaceKick", 0.3f, 93, (t, n) => Sine(Sweep(150, 46, t, 0.3f), t) * Env(t, 12) * Mathf.Clamp01(t * 300f) * 0.95f);
        clips[(int)Sound.FaceHat] = Synth("FaceHat", 0.09f, 94, (t, n) => (n.White() - n.Low(0.5f)) * Env(t, 55) * Mathf.Clamp01(t * 500f) * 0.5f);
        clips[(int)Sound.FaceBass] = Synth("FaceBass", 0.3f, 95, (t, n) => (Sine(87.3f, t) + 0.45f * Sine(174.6f, t) * Env(t, 9) + 0.2f * Sine(261.9f, t) * Env(t, 16)) * Mathf.Clamp01(t * 90f) * Mathf.Clamp01((0.3f - t) * 9f) * Env(t, 3) * 0.7f);
        clips[(int)Sound.FaceSpark] = Synth("FaceSpark", 1f, 96, (t, n) => { float s = 0f; for (int i = 0; i < 4; i++) { float u = t - i * 0.05f; if (u > 0f) s += Sine(1047f * Mathf.Pow(2f, i * 5f / 12f), u) * Env(u, 6.5f) * Mathf.Clamp01(u * 200f); } return s * 0.22f; });
        // Four small wheels over something rough.
        clips[(int)Sound.FaceWheels] = Synth("FaceWheels", 0.8f, 97, (t, n) => n.Low(0.10f) * (0.7f + 0.3f * Mathf.Sin(t * 61f) * Mathf.Sin(t * 23f)) * Mathf.Clamp01(t * 8f) * Mathf.Clamp01((0.8f - t) * 12f) * 0.8f);
        clips[(int)Sound.FaceTock] = Synth("FaceTock", 0.16f, 98, (t, n) => (Sine(Sweep(520, 330, t, 0.16f), t) * Env(t, 38) * 0.6f + Sine(150, t) * Env(t, 30) * 0.5f + n.Low(0.45f) * Env(t, 70) * 0.4f) * Mathf.Clamp01(t * 500f));
        // As long as they take to gather it: see Entrances.Burst.
        clips[(int)Sound.FaceCharge] = Synth("FaceCharge", 1.4f, 99, (t, n) => { float u = t / 1.4f, up = u * u; return ((Sine(Sweep(110, 330, t, 1.4f), t) + 0.5f * Sine(Sweep(165.5f, 496, t, 1.4f), t)) * (0.75f + 0.25f * Mathf.Sin(t * Mathf.Lerp(30f, 90f, u))) * 0.45f + n.Low(0.05f + 0.25f * u) * 0.35f) * (0.12f + 0.88f * up) * Mathf.Clamp01(t * 10f) * Mathf.Clamp01((1.4f - t) * 25f); });
        clips[(int)Sound.FacePuff] = Synth("FacePuff", 0.8f, 100, (t, n) => (n.Low(Mathf.Lerp(0.3f, 0.03f, Mathf.Clamp01(t * 2.4f))) * Env(t, 6) * 0.75f + Sine(Sweep(150, 60, t, 0.8f), t) * Env(t, 16) * 0.5f) * Mathf.Clamp01(t * 90f));
        // An electric guitar: a short run up the neck, and a chord that rings.
        clips[(int)Sound.FaceLick] = Synth("FaceLick", 1.3f, 101, (t, n) =>
        {
            float[] notes = { 220f, 261.6f, 293.7f, 329.6f, 392f, 440f };
            int i = Mathf.Min((int)(t / 0.14f), notes.Length - 1);
            float u = t - i * 0.14f, bend = i == notes.Length - 1 ? 0.0009f * Mathf.Sin(u * 36f) * Mathf.Clamp01(u * 4f) : 0f;
            return Guitar(notes[i], u + bend, i == notes.Length - 1 ? 3.2f : 5f) * Mathf.Clamp01(u * 220f) * (i == notes.Length - 1 ? 1f : Mathf.Clamp01((0.14f - u) * 120f)) * 0.55f;
        });
        // The kitchen: the microwave for as long as it runs (Den.Sim.Kitchen), a crunch, a swallow, and what comes back up.
        clips[(int)Sound.MicroHum] = Synth("MicroHum", 1.4f, 110, (t, n) => (Sine(60, t) * 0.35f + Sine(120, t) * 0.45f + Sine(240, t) * 0.12f + n.Low(0.05f) * 0.25f) * (0.88f + 0.12f * Sine(7f, t)) * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1.4f - t) * 25f) * 0.6f);
        clips[(int)Sound.Munch] = Synth("Munch", 0.42f, 111, (t, n) =>
        {
            float s = 0f, white = n.Low(0.55f), low = n.Low(0.2f);
            for (int i = 0; i < 3; i++) { float u = t - i * 0.12f; if (u > 0f) s += (white * (0.3f + 0.7f * Mathf.Abs(Mathf.Sin(u * 210f))) + low * 0.6f) * Env(u, 34f) * (1f - 0.25f * i); }
            return s * 0.8f;
        });
        clips[(int)Sound.Gulp] = Synth("Gulp", 0.3f, 112, (t, n) => (Sine(Sweep(170, 330, t, 0.12f), Mathf.Min(t, 0.12f)) * Env(t, 16) + (t > 0.13f ? Sine(Sweep(260, 90, t - 0.13f, 0.16f), t - 0.13f) * Env(t - 0.13f, 14) : 0f)) * 0.7f + n.Low(0.15f) * Env(t, 30) * 0.2f);
        clips[(int)Sound.Burp] = Synth("Burp", 0.55f, 113, (t, n) => (Saw(Sweep(96, 68, t, 0.55f), t) * 0.5f + n.Low(0.12f) * 0.5f) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 88f))) * Mathf.Clamp01(t * 30f) * Mathf.Clamp01((0.55f - t) * 6f) * 0.75f);
        // The instant camera: the mirror goes up and down and the flash charges again, the rollers push the print out, and a magnet lands on tin.
        clips[(int)Sound.Shutter] = Synth("Shutter", 0.5f, 120, (t, n) =>
        {
            float s = n.Low(0.7f), tap = t < 0.07f ? Env(t, 90) : Env(t - 0.07f, 60) * 0.8f;
            return s * tap * 0.9f + Sine(t < 0.07f ? 420f : 260f, t) * tap * 0.35f + Sine(Sweep(3200f, 5200f, t, 0.5f), t) * 0.03f * Mathf.Clamp01((t - 0.1f) * 12f) * Mathf.Clamp01((0.5f - t) * 5f);
        });
        clips[(int)Sound.Whirr] = Synth("Whirr", 0.68f, 121, (t, n) =>
        {
            float on = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((0.68f - t) * 22f), hz = 148f + 10f * Mathf.Sin(t * 9f);
            return (Saw(hz, t) * 0.22f + Square(hz * 2.02f, t) * 0.07f + n.Low(0.35f) * 0.35f * (0.6f + 0.4f * Mathf.Sin(t * 180f))) * on * 0.8f + n.Low(0.6f) * Env(Mathf.Max(0f, t - 0.62f), 70f) * (t > 0.62f ? 0.6f : 0f);
        });
        // It rips open and hums for as long as it's there; swallows, half a second after it has the envelope; spits, half a second after it's heard to come; and snaps shut.
        clips[(int)Sound.WormOpen] = Synth("WormOpen", 4.2f, 131, (t, n) =>
        {
            float open = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((4.15f - t) / 0.45f), turn = 58f * t + 0.6f * Mathf.Sin(t * 1.7f), low = n.Low(0.22f);
            return low * Env(t, 5f) * Mathf.Clamp01(t / 0.02f) * 0.55f + open * (0.20f * Sine(1f, turn) + 0.12f * Sine(1.503f, turn) + 0.07f * Sine(4.01f, turn) * (1f + 0.35f * Sine(5.3f, t)) + 0.03f * Sine(8.03f, turn) + 0.13f * low * (0.6f + 0.4f * Sine(2.1f, t)));
        });
        clips[(int)Sound.WormTake] = Synth("WormTake", 1.5f, 132, (t, n) =>
        {
            float rise = Mathf.Clamp01(t / 0.75f), low = n.Low(0.10f), after = t - 0.75f;
            if (after < 0f) return rise * rise * (0.55f * low + 0.16f * Sine(200f + 300f * rise * rise, t));
            return 0.8f * Env(after, 5f) * Sine(1f, 38f * after + 170f * 0.05f * (1f - Mathf.Exp(-after / 0.05f)));
        });
        clips[(int)Sound.WormGive] = Synth("WormGive", 1.6f, 133, (t, n) =>
        {
            float come = Mathf.Clamp01(t / 0.5f), low = n.Low(0.12f), after = t - 0.5f;
            if (after < 0f) return come * come * 0.55f * low;
            return 0.95f * Env(after, 3.6f) * Sine(1f, 38f * after + 260f * 0.05f * (1f - Mathf.Exp(-after / 0.05f))) + 0.35f * low * Env(after, 9f);
        });
        clips[(int)Sound.WormShut] = Synth("WormShut", 0.6f, 134, (t, n) => 0.5f * n.Low(0.75f) * Env(t, 20f) + 0.5f * Env(t, 8f) * Sine(1f, 300f * t + 2200f * 0.06f * (1f - Mathf.Exp(-t / 0.06f))));
        clips[(int)Sound.Clack] = Synth("Clack", 0.22f, 122, (t, n) => (n.Low(0.75f) * Env(t, 110f) * 0.7f + (Sine(910f, t) + 0.5f * Sine(1470f, t)) * Env(t, 42f) * 0.22f + Sine(190f, t) * Env(t, 34f) * 0.5f) * Mathf.Clamp01(t * 900f));
        clips[(int)Sound.FaceChord] = Synth("FaceChord", 1.9f, 102, (t, n) =>
        {
            float s = 0f;
            for (int i = 0; i < 4; i++) { float u = t - i * 0.012f; if (u > 0f) s += Guitar(i == 0 ? 110f : i == 1 ? 164.8f : i == 2 ? 220f : 277.2f, u * (1f + 0.0012f * (i - 1.5f)), 1.7f) * Mathf.Clamp01(u * 180f); }
            return s * 0.27f * Mathf.Clamp01((1.9f - t) * 3f);
        });
    }

    static float Buzz(float hz, float t) => (Saw(hz, t) + Saw(hz * 1.013f, t) + 0.6f * Saw(hz * 2.007f, t)) * 0.38f;
    /// <summary>Electric spitting: noise that comes in ragged bursts.</summary>
    static float Crackle(float t, Noise n) => n.Low(0.9f) * (Mathf.Sin(t * 211f + 3f * Mathf.Sin(t * 67f)) * Mathf.Sin(t * 137f) > 0.12f ? 1f : 0.12f);

    /// <summary>A string through a warm amplifier: eight overtones, the high ones gone first.</summary>
    static float Guitar(float hz, float t, float decay)
    {
        float s = 0f;
        for (int i = 1; i <= 8; i++) s += Sine(hz * i, t) * Mathf.Sin(i * 0.42f) / i * Env(t, i * 1.1f);
        s *= 2.4f * Env(t, decay * 0.5f);
        return s / (1f + Mathf.Abs(s)) * Env(t, decay * 0.5f);
    }

    /// <summary>A bell that never quite settles on its note.</summary>
    static float Chime(float hz, float t) => (Sine(hz, t) + 0.6f * Sine(hz * 1.006f, t) + 0.3f * Sine(hz * 2.76f, t) * Env(t, 6)) * 0.55f;
    /// <summary>Ice giving way: a dozen or two of small cracks a second, at odd moments.</summary>
    static float Snaps(float t, Noise n, float often)
    {
        float at = t * often + 0.45f * Mathf.Sin(t * often * 1.7f), since = (at - Mathf.Floor(at)) / often;
        return n.Low(0.95f) * Env(since, 160f) * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Mathf.Floor(at) * 12.9f)));
    }

    /// <summary>A sound that goes on and on, for whoever wants to loop it: the hum of a lit blade.</summary>
    public static AudioClip Hum()
    {
        // A whole number of waves fits in, so the loop has no seam.
        return hum != null ? hum : hum = Synth("Hum", 1f, 47, (t, n) => (Saw(92, t) * 0.3f + Saw(93, t) * 0.3f + Sine(46, t) * 0.35f + Sine(184, t) * 0.18f) * (0.9f + 0.1f * Sine(5, t)), false);
    }
    static AudioClip hum;

    class Noise
    {
        readonly System.Random rng;
        float lp;
        public Noise(int seed) { rng = new System.Random(seed); }
        public float White() => (float)rng.NextDouble() * 2f - 1f;
        /// <summary>Low-passed noise; smaller k = darker/rumblier.</summary>
        public float Low(float k) { lp += (White() - lp) * k; return lp / Mathf.Sqrt(k / (2f - k)) * 0.6f; } // ~constant loudness for any k
    }

    static AudioClip Synth(string name, float duration, int seed, Func<float, Noise, float> f, bool ends = true)
    {
        int n = Mathf.CeilToInt(duration * Rate);
        var data = new float[n];
        var noise = new Noise(seed);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float edge = ends ? Mathf.Clamp01((n - i) / (Rate * 0.005f)) : 1f; // 5 ms fade-out, no clicks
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
