// What Moonshadow's HUD needs of the rest of the game.
using UnityEngine;

public enum Sound { Click }
public class PostFx : MonoBehaviour { }
public static class Bot { public static bool Active = true; }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class NetSession { public static bool Watching => false; }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int p) => p == 1 ? "Bot" : "Player 1";
}
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;
    public static bool OnPad;
    public static int Pressed = -1;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
    public static bool LocalPressed(int button) => button == Pressed;
}
public static class GameManager
{
    public static int Who;
    public static Rect? ViewportFor(int p) => p == Who ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null;
}
namespace Den.Sim { public enum Food : byte { None } }
namespace Moon
{
    public sealed class MoonAudio { public void Card(float pitch = 1f) { } }
    /// <summary>Somebody who stands still and looks along z.</summary>
    public sealed class MoonView
    {
        readonly Camera cam = new GameObject("Eye").AddComponent<Camera>();
        public float Smoke;
        public Vector3 Rival;
        public Camera Camera(int player) => cam;
        public float Fog(int player) => Smoke;
        public Vector3 HeadOf(int p) => Rival;
    }
}
