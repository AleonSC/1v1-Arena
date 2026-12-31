// What Until Sunrise needs of the rest of the game: see Stand.cs.

public class PostFx : UnityEngine.MonoBehaviour { }
public static class Mirror { public static void Renew(UnityEngine.GameObject go) { } }
public static class Pixel { public static UnityEngine.Color Ink, Gold, Mist; public const float Line = 3f; public static void Ring(UnityEngine.Rect r, params object[] more) { } public static void Track(UnityEngine.Rect r, params object[] more) { } }
public static class Bot
{
    public static bool Active = false;
    public static float BySkill(float a, float b) => b;
}
public static class Sfx { public static float Volume = 1f, MusicVolume = 1f; public static void Play(Sound s, float loud = 1f, float pitch = 1f) { } public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public struct FpsInput { public UnityEngine.Vector2 Move, Look; public bool Fire, Jump, Reload, Crouch; }
public static class Controls { public static string Say(string keys, string pad) => keys; public static readonly FpsInput[] Held = new FpsInput[2]; public static FpsInput Fps(int p) => Held[p]; }
public static class GameManager
{
    /// <summary>Who is looking: 0, 1, or -1 for both on one screen.</summary>
    public static int Who = 0;
    public static int LocalPlayer => Who;
    public static UnityEngine.Rect? ViewportFor(int p) => p == Who ? new UnityEngine.Rect(0f, 0f, 1f, 1f) : (UnityEngine.Rect?)null;
}
