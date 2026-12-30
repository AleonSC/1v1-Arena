// What Broadside's HUD needs of the rest of the game.
using UnityEngine;

public enum Sound { Click }
public class PostFx : MonoBehaviour { }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class NetSession { public static bool Watching; }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static bool Bot;
    public static string PlayerName(int p) => p == 1 && Bot ? "Bot" : "Player " + (p + 1);
}
public static class Controls
{
    public static bool OnPad;
    /// <summary>What stands for a key that was moved.</summary>
    public static System.Func<string, string> Moved = k => k;
    public static string Say(string keys) => Moved(keys);
    public static string Say(string keys, string pad) => OnPad ? pad : Say(keys);
}
public static class GameManager
{
    public static int Who;
    public static bool Paused;
    public static Rect? ViewportFor(int p) => p == Who ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null;
}
namespace Den.Sim { public enum Food : byte { None } }
namespace Ships
{
    /// <summary>Only the eyes, where the game has them: see ShipView.Look.</summary>
    public sealed class ShipView
    {
        readonly Camera cam = new GameObject("Eye").AddComponent<Camera>();
        public Camera Camera(int player) => cam;
        public void Look(ShipState s, int who)
        {
            var ship = s.Ships[who]; var lie = s.Lies[who]; var at = ship.Eye; at.y -= 0.02f;
            bool gun = Sim.Hull.IsGun(ship.Post);
            if (ship.Post == Sim.Post.Wheel) at += new Vector3(0f, -0.05f, -0.28f);
            if (gun)
            {
                int n = ship.Post - Sim.Post.PortAft; float yaw = ship.LookYaw;
                at = lie.In(lie.Out(Sim.Hull.GunAt(n, ship.Manned.Swing)) - Sim.Geo.Way(ship.Yaw + yaw, 0f) * 1.4f + Vector3.up * (0.7f - 0.7f * Mathf.Sin(ship.LookPitch * Mathf.Deg2Rad)));
            }
            cam.fieldOfView = gun ? 59f : 64f;
            cam.transform.SetPositionAndRotation(lie.Out(at), Quaternion.Euler(-ship.LookPitch, ship.Yaw + ship.LookYaw, 0f));
        }
    }
}
