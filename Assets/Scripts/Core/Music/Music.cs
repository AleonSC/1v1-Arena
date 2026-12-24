using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Background music: one looping song for the menu and one per game, fading from one to the next.
///
/// To use your own song, drop an audio file into Assets/Resources/Music, named after the game's class: SumoRing.mp3, Menu.ogg...
/// That's all; delete the file to get the built-in song (see Songs.cs) back.
///
/// Online, each machine plays its own.
/// </summary>
public static class Music
{
    /// <summary>0 to 1, from the settings.</summary>
    public static float Volume = 0.5f;
    /// <summary>Switched with the M key. Not remembered: the volume in the settings is.</summary>
    public static bool Muted;

    const float Loudest = 0.6f;     // at full volume; keeps the music under the sound effects
    const float FadeSeconds = 0.8f;

    static readonly Dictionary<string, AudioClip> songs = new Dictionary<string, AudioClip>();
    static AudioSource[] decks; // two, so one song can fade out while the next fades in
    static int live;
    static string playing;
    static Task<Songs.Recording> making;
    static string makingName;

    /// <summary>Call every frame with the song that should be on. `level` turns it down for a moment (1 = normal).</summary>
    public static void Play(string song, float level = 1f)
    {
        if (decks == null || decks[0] == null) SetUp();

        if (song != playing)
        {
            var clip = Find(song);
            if (clip != null)
            {
                playing = song;
                if (clip != decks[live].clip)
                {
                    live = 1 - live;
                    decks[live].clip = clip;
                    decks[live].volume = 0f;
                    decks[live].Play();
                }
            }
        }

        float full = Muted ? 0f : Volume * Loudest;
        for (int i = 0; i < decks.Length; i++)
        {
            float target = i == live && song == playing ? full * level : 0f;
            decks[i].volume = Mathf.MoveTowards(decks[i].volume, target, Loudest * Time.unscaledDeltaTime / FadeSeconds);
            if (i != live && decks[i].volume <= 0f && decks[i].isPlaying) decks[i].Stop();
        }
    }

    /// <summary>Your own song if there is one, or else the built-in one. Null while that is still being made.</summary>
    static AudioClip Find(string song)
    {
        if (songs.TryGetValue(song, out var clip) && clip != null) return clip;

        if (making == null)
        {
            clip = Resources.Load<AudioClip>("Music/" + song);
            if (clip != null) return songs[song] = clip;
            makingName = song;
            making = Task.Run(() => Songs.Make(song)); // up to a second, so not while the game waits
            return null;
        }

        if (!making.IsCompleted) return null;
        var done = making;
        making = null;
        if (done.IsFaulted) Debug.LogException(done.Exception);
        var made = done.IsFaulted ? null : done.Result;
        if (made != null)
        {
            clip = AudioClip.Create(makingName, made.Samples.Length / made.Channels, made.Channels, made.Rate, false);
            clip.SetData(made.Samples, 0);
        }
        else clip = makingName == "Menu" ? AudioClip.Create("Silence", 1000, 1, 44100, false) : Find("Menu"); // a new game without a song of its own
        if (clip != null) songs[makingName] = clip;
        return makingName == song ? clip : null;
    }

    static void SetUp()
    {
        var go = new GameObject("Music");
        Object.DontDestroyOnLoad(go);
        decks = new[] { go.AddComponent<AudioSource>(), go.AddComponent<AudioSource>() };
        foreach (var deck in decks)
        {
            deck.playOnAwake = false;
            deck.loop = true;
            deck.spatialBlend = 0f;
            deck.priority = 0; // never dropped, however many sounds there are
            deck.volume = 0f;
        }
        playing = null;
        AudioSettings.OnAudioConfigurationChanged += _ => Restart();
    }

    /// <summary>Plugging in headphones stops everything and empties songs made in code, so begin again.</summary>
    static void Restart()
    {
        songs.Clear();
        playing = null;
        if (decks[0] != null) foreach (var deck in decks) deck.clip = null;
    }
}
