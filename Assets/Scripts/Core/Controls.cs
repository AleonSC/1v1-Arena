using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Input for two players. Every scenario uses the same 5 buttons: Up / Down / Left / Right / Action.
///
/// Local (same keyboard):   Player 1 = W A S D + Space,  Player 2 = Arrows + Enter
/// Online (host):           Player 1 = either key set on the host machine, Player 2 = the remote player
/// Online (client):         the client's keys (either set) are sent to the host as Player 2
///
/// Works with either the new Input System or the legacy Input Manager.
/// </summary>
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;
    public const int ButtonCount = 5;

    // ---- Game-facing API (scenarios use these) ----

    public static bool Held(int player, int button)
    {
        if (NetSession.Mode == NetSession.Role.Host)
            return player == 0 ? (KeyHeld(0, button) || KeyHeld(1, button)) : NetSession.RemoteHeld(button);
        return KeyHeld(player, button);
    }

    public static bool Pressed(int player, int button)
    {
        if (NetSession.Mode == NetSession.Role.Host)
            return player == 0 ? (KeyPressed(0, button) || KeyPressed(1, button)) : NetSession.RemotePressed(button);
        return KeyPressed(player, button);
    }

    public static float Horizontal(int p) => (Held(p, Right) ? 1f : 0f) - (Held(p, Left) ? 1f : 0f);
    public static float Vertical(int p) => (Held(p, Up) ? 1f : 0f) - (Held(p, Down) ? 1f : 0f);
    public static bool ActionHeld(int p) => Held(p, Action);
    public static bool ActionPressed(int p) => Pressed(p, Action);
    public static bool UpPressed(int p) => Pressed(p, Up);

    // ---- Raw keyboard (keySet 0 = WASD+Space, 1 = Arrows+Enter) ----

#if ENABLE_INPUT_SYSTEM
    static readonly Key[,] Keys =
    {
        { Key.W, Key.S, Key.A, Key.D, Key.Space },
        { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Enter },
    };

    public static bool KeyHeld(int keySet, int button)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Keys[keySet, button]].isPressed;
    }

    public static bool KeyPressed(int keySet, int button)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Keys[keySet, button]].wasPressedThisFrame;
    }

    public static bool EscapePressed()
    {
        var kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
    }
#else
    static readonly KeyCode[,] Keys =
    {
        { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space },
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return },
    };

    public static bool KeyHeld(int keySet, int button) => Input.GetKey(Keys[keySet, button]);
    public static bool KeyPressed(int keySet, int button) => Input.GetKeyDown(Keys[keySet, button]);
    public static bool EscapePressed() => Input.GetKeyDown(KeyCode.Escape);
#endif
}
