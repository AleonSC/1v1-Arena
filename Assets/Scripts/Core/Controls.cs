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
/// Vs bot:                  Player 1 = either key set, Player 2 = the scenario's BotThink()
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
        if (Bot.Active)
            return player == 0 ? (KeyHeld(0, button) || KeyHeld(1, button)) : Bot.Held(button);
        if (NetSession.Mode == NetSession.Role.Host)
            return player == 0 ? (KeyHeld(0, button) || KeyHeld(1, button)) : NetSession.RemoteHeld(button);
        return KeyHeld(player, button);
    }

    public static bool Pressed(int player, int button)
    {
        if (Bot.Active)
            return player == 0 ? (KeyPressed(0, button) || KeyPressed(1, button)) : Bot.Pressed(button);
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

/// <summary>
/// Virtual "keyboard" for the computer-controlled Player 2. Each frame GameManager asks the current
/// scenario's BotThink() for a button mask; Pressed = buttons that just went down this frame.
/// </summary>
public static class Bot
{
    public static bool Active;
    /// <summary>0 = easy, 1 = hard. Scenarios use it to scale reaction, aim and aggression.</summary>
    public static float Skill = 0.5f;

    static int mask, prev;

    public static void Set(int newMask) { prev = mask; mask = newMask; }
    public static void Clear() { prev = mask = 0; }

    public static bool Held(int button) => (mask & (1 << button)) != 0;
    public static bool Pressed(int button) => (mask & ~prev & (1 << button)) != 0;

    public static int Bit(int button) => 1 << button;

    /// <summary>Press a button this frame, releasing it if it was down last frame (so repeated taps register).</summary>
    public static int Tap(int button) => (mask & (1 << button)) != 0 ? 0 : 1 << button;

    /// <summary>Turn a desired direction (x = right, y = up) into Up/Down/Left/Right bits.</summary>
    public static int Dir(Vector2 v, float deadZone = 0.38f)
    {
        if (v.sqrMagnitude < 0.0001f) return 0;
        v.Normalize();
        int m = 0;
        if (v.x > deadZone) m |= Bit(Controls.Right);
        if (v.x < -deadZone) m |= Bit(Controls.Left);
        if (v.y > deadZone) m |= Bit(Controls.Up);
        if (v.y < -deadZone) m |= Bit(Controls.Down);
        return m;
    }

    /// <summary>Lerp from an easy value to a hard value by Skill.</summary>
    public static float BySkill(float easy, float hard) => Mathf.Lerp(easy, hard, Skill);
}
