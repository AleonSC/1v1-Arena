// The little of Unity that the game's sound files name. Nothing here is ever called: only the synthesizers are.
using System;

namespace UnityEngine
{
    public static class SystemInfo { public static int processorCount => 4; }
    public enum RuntimePlatform { LinuxPlayer, WebGLPlayer }
    public static partial class Application { public static RuntimePlatform platform => RuntimePlatform.LinuxPlayer; }
    public static partial class Debug { public static void LogException(Exception e) => Console.WriteLine(e); }
    public enum HideFlags { None, DontUnloadUnusedAsset }
    public sealed class AudioClip
    {
        public HideFlags hideFlags;
        public static AudioClip Create(string name, int length, int channels, int rate, bool stream) => new AudioClip();
        public bool SetData(float[] data, int from) => true;
    }
}
