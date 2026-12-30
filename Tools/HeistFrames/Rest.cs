// What Heist's HUD needs of the rest of the game.
using UnityEngine;

public enum Sound { Click }
public class PostFx : MonoBehaviour { }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class NetSession { public static bool Watching; }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int p) => "Player " + (p + 1);
}
public static class Controls
{
    public static bool OnPad;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
}
public static class GameManager
{
    public static int Who;
    public static Rect? ViewportFor(int p) => p == Who ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null;
}
namespace Den.Sim { public enum Food : byte { None } }
namespace Robbery
{
    /// <summary>Only the two pairs of eyes.</summary>
    public sealed class HeistView
    {
        public sealed class Eye { public readonly Camera Cam = new GameObject("Eye").AddComponent<Camera>(); }
        public readonly Eye Thief = new Eye(), Guard = new Eye();
        public static void Look(Eye e, Vector3 from, float yaw, float pitch, float fov)
        {
            e.Cam.fieldOfView = fov;
            e.Cam.transform.SetPositionAndRotation(from, Quaternion.Euler(pitch, yaw, 0f));
        }
    }
}
