using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Shared-keyboard input for two players. Every scenario uses the same 5 buttons:
/// Up / Down / Left / Right / Action.
///   Player 1: W A S D + Space
///   Player 2: Arrow keys + Enter
/// Works with either the new Input System or the legacy Input Manager.
/// </summary>
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;

#if ENABLE_INPUT_SYSTEM
    static readonly Key[,] Keys =
    {
        { Key.W, Key.S, Key.A, Key.D, Key.Space },
        { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Enter },
    };

    public static bool Held(int player, int button)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Keys[player, button]].isPressed;
    }

    public static bool Pressed(int player, int button)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Keys[player, button]].wasPressedThisFrame;
    }
#else
    static readonly KeyCode[,] Keys =
    {
        { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space },
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return },
    };

    public static bool Held(int player, int button) => Input.GetKey(Keys[player, button]);
    public static bool Pressed(int player, int button) => Input.GetKeyDown(Keys[player, button]);
#endif

    public static float Horizontal(int p) => (Held(p, Right) ? 1f : 0f) - (Held(p, Left) ? 1f : 0f);
    public static float Vertical(int p) => (Held(p, Up) ? 1f : 0f) - (Held(p, Down) ? 1f : 0f);
    public static bool ActionHeld(int p) => Held(p, Action);
    public static bool ActionPressed(int p) => Pressed(p, Action);
    public static bool UpPressed(int p) => Pressed(p, Up);

    public static string Describe(int p) => p == 0 ? "W A S D + Space" : "Arrows + Enter";
}
