// The little of Unity that the game's sound files name. Nothing here is ever called: only the synthesizers are.
namespace UnityEngine
{
    public enum HideFlags { None, DontUnloadUnusedAsset }
    public sealed class AudioClip
    {
        public HideFlags hideFlags;
        public static AudioClip Create(string name, int length, int channels, int rate, bool stream) => new AudioClip();
        public bool SetData(float[] data, int from) => true;
    }
    public sealed class AudioSource
    {
        public bool loop, playOnAwake;
        public float spatialBlend, volume, pitch;
        public AudioClip clip;
        public void PlayScheduled(double when) { }
    }
    public sealed class GameObject
    {
        public T AddComponent<T>() where T : new() => new T();
    }
    public static class AudioSettings { public static double dspTime => 0; }
    public static class Time { public static float timeScale => 1f; }
}

public static class Controls { public static bool MusicPressed() => false; }
public static class Sfx { public static bool MusicOff; public static float MusicVolume => 1f; }
