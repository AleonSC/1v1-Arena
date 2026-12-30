// What Cube Rage's HUD needs of the rest of the game.
using UnityEngine;

public enum Sound { Click }
public class PostFx : MonoBehaviour { }
public static class Bot { public static bool Active = true; }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int p) => p == 1 ? "Bot" : "Player 1";
}
public static class Controls
{
    public static bool OnPad;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
}
public static class GameManager { public static Rect? ViewportFor(int p) => p == 0 ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null; }
namespace Cubes
{
    public static class CubeLook
    {
        static Color C(int rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        /// <summary>As in the game's CubeLook.cs.</summary>
        public static readonly Color[] Stickers = { C(0xd42a24), C(0xff7a12), C(0xf4f4ee), C(0xffd21f), C(0x1f5fd6), C(0x18a34a) };
    }
}
