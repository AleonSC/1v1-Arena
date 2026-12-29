using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif
using FightPad = Fighting.Pad;
using Keymap = Den.Sim.Keymap;

/// <summary>Analog input for first-person scenarios.</summary>
public struct FpsInput
{
    /// <summary>x = strafe right, y = forward. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Degrees to turn this frame: x = yaw right, y = pitch up.</summary>
    public Vector2 Look;
    public bool Fire;
    /// <summary>Jump pressed this frame.</summary>
    public bool Jump;
    /// <summary>Jump button is down (hold for a higher jump).</summary>
    public bool JumpHeld;
    public bool Reload;
    /// <summary>Held: look down the scope.</summary>
    public bool Aim;
    /// <summary>Held: duck.</summary>
    public bool Crouch;
    /// <summary>Held: run. Shares its keys with the second player's jump, so a game can use only one of the two.</summary>
    public bool Sprint;
    /// <summary>Held: one more button, for whatever a game needs it for.</summary>
    public bool Extra;
    /// <summary>Wizard Duel: spells held, and pressed this frame. A bit each, in the order of Wizardry.Spell.</summary>
    public int Spells, Cast;
}

/// <summary>Analog input for driving scenarios.</summary>
public struct DriveInput
{
    /// <summary>-1 = full left, 1 = full right.</summary>
    public float Steer;
    /// <summary>Pedals, 0 to 1.</summary>
    public float Gas, Brake;
    /// <summary>Held.</summary>
    public bool Drift, Boost, Item, Phase;
    /// <summary>Held: 1 for the next item slot, -1 for the one before.</summary>
    public int Scroll;
}

/// <summary>Skating: which way to steer, and the feet that push off this frame.</summary>
public struct SkateInput
{
    /// <summary>-1 = left, 1 = right.</summary>
    public float Steer;
    /// <summary>Pressed this frame.</summary>
    public bool Left, Right;
}

/// <summary>Drag racing: a pedal to tap, and a lever that goes up and down. Each is held, or was pressed this frame.</summary>
public struct GearInput { public bool Gas, Up, Down; }

/// <summary>The arcade cabinet in the living room: walk and shoot, seen from above.</summary>
public struct BlasterInput
{
    /// <summary>Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Which way the right stick points, or nothing.</summary>
    public Vector2 Aim;
    /// <summary>Held: fire without the mouse, and the mouse's own button.</summary>
    public bool Fire, Hold;
    /// <summary>Held: the gun's one trick.</summary>
    public bool Dump;
    /// <summary>Pressed this frame: START, and the mouse's button.</summary>
    public bool Start, Click;
    /// <summary>Where the mouse is (same units as Controls.Pointer), if it's theirs.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
}

/// <summary>A hand on the table, for games played by pointing: a mouse, or a cursor moved with a stick or keys.</summary>
public struct HandInput
{
    /// <summary>Where the mouse is (same units as Controls.Pointer), if this hand has one.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
    /// <summary>Moves a cursor without a mouse, and the view. Length ≤ 1.</summary>
    public Vector2 Nudge, Pan;
    /// <summary>Held: the button that picks up and puts down, and the one that drags the view along.</summary>
    public bool Hold, Grab;
    /// <summary>Pressed this frame: never mind, the next weapon that can fire, and the other view.</summary>
    public bool Cancel, Weapon, View;
    /// <summary>1: next tool, -1: the one before. Digit: a number key pressed this frame, or -1. Z X C V B count on from 10.</summary>
    public int Step, Digit;
    /// <summary>More than 0: closer.</summary>
    public float Zoom;
}

/// <summary>Someone with a staff in both hands, on a rope: where they lean and walk, and the side they swing at or block.</summary>
public struct StaffInput
{
    /// <summary>x = lean right, y = walk on. Length ≤ 1 on a stick, each -1 to 1 on keys.</summary>
    public Vector2 Move;
    /// <summary>Pressed this frame.</summary>
    public bool Left, Right;
    /// <summary>Held down.</summary>
    public bool BlockLeft, BlockRight;
}

/// <summary>A ninja: runs, climbs, fights and sneaks. See Controls.LocalNinja.</summary>
public struct NinjaInput
{
    /// <summary>x = right, y = forward. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Degrees to turn this frame: x = yaw right, y = pitch up.</summary>
    public Vector2 Look;
    /// <summary>Pressed this frame.</summary>
    public bool Jump, Light, Heavy, Ability, First, Second, Use, Duck;
    /// <summary>Held.</summary>
    public bool JumpHeld, Guard, Dash, Sneak, AbilityHeld;
}

/// <summary>Someone with a sword: where they point it, how they step, and the shield. See Controls.LocalSword.</summary>
public struct SwordInput
{
    /// <summary>How far to move the point this frame, in degrees as if looking around: x = right, y = up.</summary>
    public Vector2 Point;
    /// <summary>The right stick: which way to point it instead. Length ≤ 1, zero when let go.</summary>
    public Vector2 Stick;
    /// <summary>x = step right, y = hold the hand high. Each -1 to 1.</summary>
    public Vector2 Move;
    /// <summary>Held.</summary>
    public bool Shield;
    /// <summary>Pressed this frame.</summary>
    public bool Lunge;
}

/// <summary>Somebody who fights with their fists, face to face. All of it is held. See Controls.LocalFists.</summary>
public struct FistInput
{
    /// <summary>Where they dodge to if Dodge is held as well, and where they block. x = right, y = up. Length ≤ 1.</summary>
    public Vector2 Move, Guard;
    /// <summary>The two hands, and what makes something bigger of the next punch: a hook, or a kick.</summary>
    public bool Left, Right, High, Low;
    /// <summary>Another blow instead of this one; the stick counts as a dodge; and a punch that only pretends.</summary>
    public bool Fake, Dodge, Test;
}

/// <summary>Somebody on a BMX bike. All of it is held. See Controls.LocalBike.</summary>
public struct BikeInput
{
    /// <summary>x = right, y = up. Each -1 to 1.</summary>
    public Vector2 Move;
    /// <summary>Crouch and jump, the three tricks, pedal harder, and a bunny hop.</summary>
    public bool Jump, Bars, Whip, Super, Pedal, Hop;
}

/// <summary>Someone who builds a cube: a hand for the pieces, and what they do to the piece and to the cube. See Controls.LocalCube.</summary>
public struct CubeInput
{
    /// <summary>Where the mouse is (same units as Controls.Pointer), if this hand has one.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
    /// <summary>Moves a cursor without a mouse. Length ≤ 1.</summary>
    public Vector2 Nudge;
    /// <summary>The button that takes and places a piece: pressed or let go this frame, and held.</summary>
    public bool Press, Release, Hold;
    /// <summary>Pressed this frame, 1 or -1 each: spin the piece, and turn the cube to the right or up.</summary>
    public int Spin, TurnX, TurnY;
    /// <summary>Pressed this frame: thump the table, or hold on.</summary>
    public bool Act;
}

/// <summary>The left mouse button going down or up, and where the mouse was (same units as Controls.Pointer).</summary>
public struct PointerEvent
{
    public Vector2 Pos;
    public bool Down;
}

/// <summary>
/// Input for two players.
///
/// Button scenarios use 5 buttons: Up / Down / Left / Right / Action.
///   Player 1: W A S D + Space      Player 2: Arrows + Enter      (gamepads: stick/d-pad + A)
///
/// First-person scenarios use Controls.Fps(player):
///   Player 1: mouse look, W A S D move, Space jump, left click (or F) shoot, R reload,
///             right click (or E) aim, C (or Left Ctrl) crouch, Left Shift sprint, Q extra — or a gamepad
///   Player 2: a gamepad (right stick look, RT shoot, A jump, X reload, LT aim, B crouch, A or left stick press
///             sprint, Y extra), or keyboard fallback:
///             Arrows move, I J K L (or numpad 8 4 5 6) look, Enter shoot, Right Shift jump or sprint, U reload,
///             O (or numpad +) aim, H (or numpad 1) crouch, P (or numpad -) extra
///   They move and look the same way in Wizard Duel, but have a button for each spell:
///   Player 1: left click spark, right click fireball, E freeze, Q barrier, R lightning, F levitation, C vortex,
///             Space (or Left Shift) blink
///   Player 2: Enter (or Right Ctrl) spark, O fireball, U freeze, H barrier, P lightning, Y levitation, N vortex,
///             Right Shift blink
///   Gamepad:  RT spark, LT fireball, RB freeze, LB barrier, X lightning, Y levitation, B vortex, A blink
///
/// Driving scenarios use Controls.Drive(player):
///   Player 1: W A S D, Space drift, Left Shift boost, E power-up, Q (or the wheel) next power-up, F phase
///   Player 2: Arrows, Enter drift, Right Shift boost, Right Ctrl (or slash, numpad .) power-up,
///             comma (or numpad 2) next power-up, period (or numpad 1) phase
///   Gamepad: left stick, RT / LT pedals, RB or B drift, A or LB boost, X power-up, right stick next power-up, Y phase
///            (Apex Rush: LB or B drift, A or RB boost, see DriftLeft)
///
/// Thin Ice uses Controls.Skate(player):
///   Player 1: left and right click (or F and G) push with that foot, A / D steer
///   Player 2: comma and period push, Left / Right steer
///   Gamepad:  LT and RT (or LB and RB) push, left stick steers
///
/// Redline uses Controls.Gears(player):
///   Player 1: Space or left click gas, W / S the lever
///   Player 2: Enter (or Right Ctrl, numpad 0) gas, Up / Down the lever
///   Gamepad:  RT (or A) gas, left stick the lever
///
/// Point-and-click scenarios use Controls.Pointer(player), which works when each human has their own mouse.
///
/// Building games, and Floor War, use Controls.LocalHand(who):
///   Player 1: the mouse, right click cancel, Q / E tools, 1 to 0 and Z X C V B pick a tool, F next weapon
///   Player 2: Arrows move a cursor, Enter click, Right Shift cancel, comma / period tools, slash next weapon
///   Alone on this machine: W A S D or arrows (or drag with the middle button) and the wheel move the view, Space switches it
///   Gamepad: left stick cursor, A click, B cancel, LB / RB tools, X next weapon, right stick and triggers view, Y switch it
///
/// Tightrope uses Controls.LocalStaff(who):
///   Player 1: W S walk, A D lean, left click (or Z) swing left, right click (or C) swing right, Q block left, E block right
///   Player 2: Arrows, comma (or numpad 1) swing left, period (or numpad 3) swing right, K (or numpad 4) block left, L (or numpad 6) block right
///   Gamepad: left stick, LT swing left, RT swing right, LB block left, RB block right
///
/// Moonshadow uses Controls.LocalNinja(who):
///   Player 1: W A S D, mouse look, left click light, right click heavy, Q block, E ability, R (or 1) and F (or 2) tools,
///             X (or middle click) use, Space jump (again in the air), Left Shift dash, C (or Left Ctrl) sneak
///   Player 2: Arrows, I J K L look, Enter (or Right Ctrl) light, O heavy, U block, H ability, Y and P tools, N use,
///             Right Shift jump, period dash, comma sneak
///   Gamepad:  sticks, RB light, RT heavy, LT block, LB ability, X and Y tools, right stick press (or d-pad up) use, A jump,
///             left stick press dash (until the stick is let go), B sneak
///
/// Flesh Wound uses Controls.LocalSword(who):
///   Player 1: the mouse moves the point, A D step, W S hand high or low, right click (or E, Left Shift) shield,
///             left click (or Space, F) lunge
///   Player 2: I J K L (or numpad 8 4 5 6) move the point, faster the longer they're held, Arrows, O (or numpad +) shield,
///             Enter (or Right Ctrl) lunge
///   Gamepad:  right stick points, left stick steps and raises the hand, LT (or LB) shield, RT (or RB, A) lunge
///
/// Post Haste uses Controls.LocalFists(who):
///   Player 1: W A S D block, or with Space held dodge and hop (W and A or D: lift that foot), F and H punch, T and G before it for a hook or a kick, Left Shift fake out
///   Player 2: Arrows, with Right Shift held dodge and hop, J and L punch, I and K before it (or numpad 4 6, 8 5), Right Ctrl (or Enter) fake out
///   Alone on this machine: one set of keys can block while the other one dodges
///   Gamepad:  right stick blocks, left stick dodges and hops (up and to a side: lifts that foot), X and B punch, Y and A before it, RT (or RB) fake out, LT (or LB) and a punch: a test jab
///   Keys: the dodge and the fake out key together, and a punch: a test jab
///   Both punches at once: a clinch. The right stick pressed is both, as one thumb can't do X and B
///
/// Big Air uses Controls.LocalBike(who):
///   Player 1: W A S D, Left Shift pedal harder, E bunny hop, Space crouch and jump, F barspin, G tailwhip, H superman
///   Player 2: Arrows, period (or numpad 5) pedal harder, slash (or numpad 6) bunny hop, Right Shift (or Enter, numpad 0) crouch and jump,
///             J barspin, K tailwhip, L superman (or numpad 1 2 3)
///   Gamepad:  left stick, RT pedal harder, RB bunny hop, A crouch and jump, X barspin, Y tailwhip, B superman
///
/// Cube Rage uses Controls.LocalCube(who):
///   Player 1: the mouse, left click take and place, right click (or the wheel, Q / E) spin the piece, W A S D turn the cube,
///             Space thump or hold on
///   Player 2: Arrows move the hand, Enter (or Right Ctrl) take and place, comma / period spin, I J K L (or numpad 8 4 5 6)
///             turn the cube, Right Shift thump or hold on
///   Alone on this machine: the arrows turn the cube as well
///   Gamepad:  left stick hand, A take and place, LB / RB spin, right stick (or d-pad) turn the cube, Y (or RT) thump or hold on
///
/// The fighting game uses Controls.Fight(player):
///   Player 1: W A S D, F light, G heavy, H special, T throw, Left Shift (or Space) dash, Q weave
///   Player 2: Arrows, comma (or Enter) light, period heavy, slash special, semicolon throw, Right Shift dash,
///             Right Ctrl weave (or numpad 1 2 3 5, 0, 4)
///   Alone on this machine: J K L I also attack
///   Gamepad: X light, Y (or RB) heavy, B special, A (or LB) throw, RT dash, LT weave
///   In Saber Duel RT is special and B dash, and the right stick uses the Force: see TriggerSpecial and ForceStick
///   Skysunder has a layout of its own (see Flying), after the standard one of Dragon Ball: Sparking! Zero:
///   Player 1: W A S D, Space up, Left Ctrl (or C) down, left click strike (or G), right click blast (or H), Q sense, E guard, F dash,
///             Left Shift power, Z change, R revenge, V strike and dash, 3 or 4 power and blast, 5 power and sense
///   Player 2: Arrows, Enter up, quote down, comma strike, period blast, slash sense, Right Ctrl guard, Right Shift dash,
///             semicolon power, O change, P revenge (or numpad 9 6, 1 2 3, 4, 0, 5, 7, 8)
///   Gamepad:  X strike, Y blast, B sense, RB guard, A dash, RT power, LB up, LT down, d-pad up change, right stick pressed revenge;
///             the right stick looks round, the left one pressed hides the hints
///
/// The arcade in the living room uses Controls.LocalBlaster(who):
///   Player 1: W A S D move, the mouse aims, left click fires, Space fires and aims by itself, right click (or E) Mag Dump
///   Player 2: Arrows, Enter fires, Right Shift (or numpad 0) Mag Dump
///   Gamepad:  left stick, right stick aims, RT (or RB) fires, A fires and aims by itself, LT (or LB) Mag Dump, B steps away
///
/// Those are the keys everybody starts with. A player can move them, for each game apart: see Use.
///
/// What's on the screen names the keys or the buttons of whatever a player used last: see Say, OnPad and Notice.
///
/// While the game is paused every player's input stands still: see Freeze.
///
/// When there is only one human on this machine (vs bot, or online) they can use every key set,
/// the mouse and the first gamepad. Online, the joiner's input is sent to the host as Player 2.
/// Works with either the new Input System or the legacy Input Manager (no gamepads on legacy).
/// </summary>
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;
    public const int ButtonCount = 5;

    public static float MouseSensitivity = 0.1f; // degrees per pixel of mouse movement
    public static float StickLookSpeed = 220f;   // degrees per second at full stick
    public static float KeyLookSpeed = 140f;     // degrees per second for look keys

    /// <summary>True when this machine has a single human player (vs bot, hosting or joining).</summary>
    public static bool SoloMachine => Alone || Bot.Active || NetSession.Mode != NetSession.Role.Offline;
    /// <summary>On while the living room's TV explains a game to somebody who will have the machine to themselves in the match (see GameManager.DrawInfo).</summary>
    public static bool Alone;

    /// <summary>How many gamepads are plugged in.</summary>
    public static int Pads
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return Gamepad.all.Count;
#else
            return 0;
#endif
        }
    }

    // ================================================================ keys that were moved

    static Keymap keymap;                                // for the game that's on, or null
    static readonly int[] stands = new int[512];         // which key does the work of each, by their codes. 0: none
    static readonly Dictionary<string, string> said = new Dictionary<string, string>();

    /// <summary>
    /// While this is on, a key that was moved in this game does nothing any more, and another does its work. Off, every key is
    /// just itself: in the living room, in menus, and to get ready before a round.
    /// </summary>
    public static bool Remapped;

    /// <summary>The keys of the game that's on, for whoever sits at this machine. Null: none has been moved. See GameManager.Keys.cs.</summary>
    public static void Use(Keymap map)
    {
        keymap = map != null && !map.Empty ? map : null;
        said.Clear();
        if (keymap == null) return;
        for (int i = 0; i < stands.Length; i++) stands[i] = i;
        foreach (var pair in keymap.Moved) stands[CodeOf(pair.Value)] = 0; // whatever that did on the side
        foreach (var pair in keymap.Moved) stands[CodeOf(pair.Key)] = CodeOf(pair.Value);
    }

    static int Stands(int code) => Remapped && keymap != null ? stands[code] : code;

    /// <summary>What a game says about its keys, "Hold [Space]" or just "Space", with the ones that do the work now.</summary>
    public static string Say(string keys)
    {
        if (keymap == null || string.IsNullOrEmpty(keys)) return keys;
        if (!said.TryGetValue(keys, out string now)) said[keys] = now = keymap.Say(keys);
        return now;
    }

    /// <summary>What does the work of this key now, or null while it's still that one: then a game can draw it, as an arrow for instance.</summary>
    public static string Moved(string key)
    {
        string now = Say(key);
        return now == key ? null : now;
    }

    /// <summary>The key or button of the mouse that went down this frame, by its name in Keymap. "" for one that has none there, null for nothing.</summary>
    public static string AnyPressed()
    {
        foreach (string name in Keymap.Names) if (RawPressed(CodeOf(name))) return name;
        return RawAnyPressed() ? "" : null;
    }

    /// <summary>The same for one player, who may be on either set of keys or on a gamepad: whatever they used last.</summary>
    public static string Say(int player, string first, string second, string pad) => OnPad(player) ? pad : Say(SoloMachine || player == 0 ? first : second);

    // ================================================================ what they used last

    static readonly bool[] onPad = new bool[3]; // by who + 1
    static float travel, still;                 // how far the mouse went just now, and until when it doesn't count
    static CursorLockMode lockWas;

    /// <summary>Whether a player last used a gamepad, for the names of buttons on the screen, and for who points with a stick.</summary>
    public static bool OnPad(int player) => OnPadAs(SoloMachine ? -1 : player);
    /// <summary>The same for whoever has those devices. who: as in LocalHeld.</summary>
    public static bool OnPadAs(int who) => onPad[who + 1];

    /// <summary>
    /// Sees what everybody at this machine has in their hands: once a frame, before anything asks. In the pause menu and between
    /// games as well, so what's on the screen is right at once. A stick or a mouse has to move a little: neither ever lies quite still.
    /// </summary>
    public static void Notice()
    {
        const float nudge = 12f, calm = 40f; // pixels, and pixels a second that are forgotten
        float now = Time.unscaledTime;
        if (Cursor.lockState != lockWas) { lockWas = Cursor.lockState; still = now + 0.2f; } // it jumps to the middle
        travel = now < still ? 0f : Mathf.Max(0f, travel - calm * Time.unscaledDeltaTime) + MouseMoved();
        bool mouse = travel > nudge || Wheel() != 0f || MouseHeld() || AimMouseHeld() || GrabMouseHeld();
        if (travel > nudge) travel = nudge;
        for (int who = -1; who < 2; who++)
        {
            if (who != 1 && mouse || (who == -1 ? RawAnyHeld() : FpsKeyDown(who == 0 ? Own0 : Own1))) onPad[who + 1] = false;
            else if (who == -1 && !SoloMachine ? PadBusy(0) || PadBusy(1) : PadBusy(who)) onPad[who + 1] = true;
        }
    }

    // ================================================================ pause

    /// <summary>What a player was holding when the pause began.</summary>
    struct Hold
    {
        public int Buttons, Fight;
        public FpsInput Fps;
        public DriveInput Drive;
        public Vector2 Pointer;
        public bool HasPointer;
    }

    static readonly Hold[] holds = new Hold[2];
    static readonly List<PointerEvent> unused = new List<PointerEvent>();
    static readonly List<int> unusedMasks = new List<int>();
    static bool frozen;

    /// <summary>
    /// While frozen, the games see everything held just as it was, and nothing pressed: a drawn bow stays drawn, and what
    /// is typed in the pause menu stays there. Menus use the Local functions, which aren't affected.
    /// </summary>
    public static void Freeze(bool on)
    {
        if (on == frozen) return;
        for (int p = 0; on && p < holds.Length; p++)
        {
            var h = new Hold { Fps = Fps(p), Drive = Drive(p) };
            for (int b = 0; b < ButtonCount; b++) if (Held(p, b)) h.Buttons |= 1 << b;
            h.Fps.Look = Vector2.zero;
            h.Fps.Jump = false;
            h.Fps.Cast = 0;
            h.HasPointer = Pointer(p, out h.Pointer, unused);
            Fight(p, unusedMasks);
            h.Fight = unusedMasks[unusedMasks.Count - 1];
            holds[p] = h;
        }
        frozen = on;
    }

    /// <summary>For somebody who only watches: the games see no hand on anything until Freeze(false).</summary>
    public static void Idle()
    {
        holds[0] = holds[1] = default;
        frozen = true;
    }

    // ================================================================ button API

    public static bool Held(int player, int button)
    {
        if (frozen) return (holds[player].Buttons & (1 << button)) != 0;
        if (Bot.Active && player == 1) return Bot.Held(button);
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteHeld(button);
        return LocalHeld(SoloMachine ? -1 : player, button);
    }

    public static bool Pressed(int player, int button)
    {
        if (frozen) return false;
        if (Bot.Active && player == 1) return Bot.Pressed(button);
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemotePressed(button);
        return LocalPressed(SoloMachine ? -1 : player, button);
    }

    public static float Horizontal(int p) => (Held(p, Right) ? 1f : 0f) - (Held(p, Left) ? 1f : 0f);
    public static float Vertical(int p) => (Held(p, Up) ? 1f : 0f) - (Held(p, Down) ? 1f : 0f);
    public static bool ActionHeld(int p) => Held(p, Action);
    public static bool ActionPressed(int p) => Pressed(p, Action);
    public static bool UpPressed(int p) => Pressed(p, Up);

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine.</summary>
    public static bool LocalHeld(int who, int button)
    {
        bool keys = who == -1 ? KeyHeld(0, button) || KeyHeld(1, button) : KeyHeld(who, button);
        return keys || PadHeld(who, button);
    }

    public static bool LocalPressed(int who, int button)
    {
        bool keys = who == -1 ? KeyPressed(0, button) || KeyPressed(1, button) : KeyPressed(who, button);
        return keys || PadPressed(who, button);
    }

    // ================================================================ first-person API

    public static FpsInput Fps(int player)
    {
        if (frozen) return holds[player].Fps;
        if (Bot.Active && player == 1) return Bot.Fps;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteFps();
        return LocalFps(SoloMachine ? -1 : player);
    }

    /// <summary>who: 0 = mouse + WASD, 1 = look keys + arrows, -1 = everything on this machine. Gamepads are added per player.</summary>
    public static FpsInput LocalFps(int who)
    {
        var input = new FpsInput();
        float dt = Time.unscaledDeltaTime;
        bool set0 = who != 1, set1 = who != 0;

        if (set0)
        {
            input.Move += KeyAxis(0);
            input.Look += MouseDelta() * MouseSensitivity;
            input.Fire |= MouseHeld() || FpsKeyHeld(FpsFire0);
            input.Jump |= FpsKeyPressed(FpsJump0);
            input.JumpHeld |= FpsKeyHeld(FpsJump0);
            input.Reload |= FpsKeyHeld(FpsReload0);
            input.Aim |= AimMouseHeld() || FpsKeyHeld(FpsAim0);
            input.Crouch |= FpsKeyHeld(FpsCrouch0);
            input.Sprint |= FpsKeyHeld(FpsSprint0);
            input.Extra |= FpsKeyHeld(FpsExtra0);
        }
        if (set1)
        {
            input.Move += KeyAxis(1);
            input.Look += LookKeys() * KeyLookSpeed * dt;
            input.Fire |= FpsKeyHeld(FpsFire1);
            input.Jump |= FpsKeyPressed(FpsJump1);
            input.JumpHeld |= FpsKeyHeld(FpsJump1);
            input.Reload |= FpsKeyHeld(FpsReload1);
            input.Aim |= FpsKeyHeld(FpsAim1);
            input.Crouch |= FpsKeyHeld(FpsCrouch1);
            input.Sprint |= FpsKeyHeld(FpsJump1);
            input.Extra |= FpsKeyHeld(FpsExtra1);
        }
        input.Move += PadMove(who);
        var stick = PadLook(who);
        input.Look += stick * stick.magnitude * StickLookSpeed * dt; // squared response: precise near centre
        input.Fire |= PadFire(who);
        input.Jump |= PadJump(who);
        input.JumpHeld |= PadHeld(who, Action);
        input.Reload |= PadReload(who);
        input.Aim |= PadAim(who);
        input.Crouch |= PadCrouch(who);
        input.Sprint |= PadHeld(who, Action) || PadSprint(who);
        input.Extra |= PadExtra(who);
        if (set0) { SpellKeys(Spells0, ref input.Spells, ref input.Cast); SpellMouse(ref input.Spells, ref input.Cast); }
        if (set1) SpellKeys(Spells1, ref input.Spells, ref input.Cast);
        SpellButtons(who, ref input.Spells, ref input.Cast);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        return input;
    }

    /// <summary>Walking about in the living room: keys, stick or d-pad. who: as in LocalHeld. Length ≤ 1.</summary>
    public static Vector2 LocalWalk(int who)
    {
        var keys = (who != 1 ? KeyAxis(0) : Vector2.zero) + (who != 0 ? KeyAxis(1) : Vector2.zero);
        var pad = PadMove(who);
        if (pad == Vector2.zero) pad = new Vector2((PadHeld(who, Right) ? 1f : 0f) - (PadHeld(who, Left) ? 1f : 0f), (PadHeld(who, Up) ? 1f : 0f) - (PadHeld(who, Down) ? 1f : 0f));
        return Vector2.ClampMagnitude(keys + pad, 1f);
    }

    /// <summary>One of player 1's own keys is down.</summary>
    public static bool FirstKeys()
    {
        for (int b = 0; b < ButtonCount; b++) if (KeyHeld(0, b)) return true;
        return false;
    }

    static Vector2 KeyAxis(int set) => new Vector2(
        (KeyHeld(set, Right) ? 1f : 0f) - (KeyHeld(set, Left) ? 1f : 0f),
        (KeyHeld(set, Up) ? 1f : 0f) - (KeyHeld(set, Down) ? 1f : 0f));

    // ================================================================ driving API

    /// <summary>Gamepad: LB drifts and RB boosts, instead of the other way round. For Apex Rush.</summary>
    public static bool DriftLeft;

    /// <summary>Bots drive themselves, so theirs is empty.</summary>
    public static DriveInput Drive(int player)
    {
        if (frozen) return holds[player].Drive;
        if (Bot.Active && player == 1) return default;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteDrive();
        return LocalDrive(SoloMachine ? -1 : player);
    }

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine.</summary>
    public static DriveInput LocalDrive(int who)
    {
        var input = PadDrive(who);
        for (int set = 0; set < 2; set++)
        {
            if (who == 1 - set) continue;
            if (KeyHeld(set, Left) || KeyHeld(set, Right)) input.Steer = KeyAxis(set).x;
            if (KeyHeld(set, Up)) input.Gas = 1f;
            if (KeyHeld(set, Down)) input.Brake = 1f;
            input.Drift |= KeyHeld(set, Action);
            input.Boost |= FpsKeyHeld(set == 0 ? DriveBoost0 : DriveBoost1);
            input.Item |= FpsKeyHeld(set == 0 ? DriveItem0 : DriveItem1);
            input.Phase |= FpsKeyHeld(set == 0 ? DrivePhase0 : DrivePhase1);
            if (FpsKeyHeld(set == 0 ? DriveScroll0 : DriveScroll1)) input.Scroll = 1;
        }
        if (who != 1 && input.Scroll == 0) input.Scroll = WheelHeld();
        return input;
    }

    static float notchAt = -1f;
    static int notch;

    /// <summary>
    /// The wheel as a button: a notch holds it down for a moment, so that it isn't missed between two steps of the game or on
    /// its way to the host, and then lets go. A trackpad that keeps rolling gives a steady few a second.
    /// </summary>
    static int WheelHeld()
    {
        const float held = 0.06f, apart = 0.12f;
        float wheel = Wheel(), since = Time.unscaledTime - notchAt;
        if (since < 0f) since = apart; // the clock started again
        if (wheel != 0f && since >= apart)
        {
            notchAt = Time.unscaledTime;
            notch = wheel > 0f ? -1 : 1;
            since = 0f;
        }
        return since < held ? notch : 0;
    }

    public static bool MusicPressed() => FpsKeyPressed(Music);

    /// <summary>Q, or Y (triangle) on any gamepad: another game for the table in the nook.</summary>
    public static bool SwapPressed() => FpsKeyPressed(HandBack0) || PadSwapPressed();

    /// <summary>What a game on the TV is about: Q, player 2's right Shift, or Y (triangle) on a gamepad. who: as in LocalHeld.</summary>
    public static bool InfoPressed(int who) => who != 1 && FpsKeyPressed(HandBack0) || who != 0 && FpsKeyPressed(HandCancel1) || PadInfoPressed(who);

    // ================================================================ skating API

    /// <summary>
    /// Pushes count when a button goes down, so nothing is held over a pause. Bots skate by themselves, and the joiner's machine
    /// sends its own pushes (see Skate/Sim/Online.cs): theirs are empty.
    /// </summary>
    public static SkateInput Skate(int player)
    {
        if (frozen || player == 1 && (Bot.Active || NetSession.Mode == NetSession.Role.Host)) return default;
        int who = SoloMachine ? -1 : player;
        var input = PadSkate(who);
        for (int set = 0; set < 2; set++)
        {
            if (who == 1 - set) continue;
            if (KeyHeld(set, Left) || KeyHeld(set, Right)) input.Steer = KeyAxis(set).x;
            input.Left |= FpsKeyPressed(set == 0 ? SkateLeft0 : SkateLeft1);
            input.Right |= FpsKeyPressed(set == 0 ? SkateRight0 : SkateRight1);
        }
        if (who != 1) { input.Left |= SwingMousePressed(); input.Right |= CancelMousePressed(); }
        return input;
    }

    // ================================================================ drag racing API

    /// <summary>Bots drive themselves, and the joiner's machine drives its own car (see Strip/Sim/Online.cs): theirs are empty.</summary>
    public static GearInput Gears(int player)
    {
        if (frozen || player == 1 && (Bot.Active || NetSession.Mode == NetSession.Role.Host)) return default;
        int who = SoloMachine ? -1 : player;
        var input = PadGears(who);
        for (int set = 0; set < 2; set++)
        {
            if (who == 1 - set) continue;
            var pedal = set == 0 ? GearsGas0 : GearsGas1;
            input.Up |= KeyHeld(set, Up) || KeyPressed(set, Up); input.Down |= KeyHeld(set, Down) || KeyPressed(set, Down);
            input.Gas |= FpsKeyHeld(pedal) || FpsKeyPressed(pedal);
        }
        if (who != 1) input.Gas |= MouseHeld() || SwingMousePressed();
        return input;
    }

    // ================================================================ pointer API

    /// <summary>
    /// The player's mouse, measured from the middle of their screen in screen heights (so it doesn't depend on
    /// the window's shape), plus this frame's clicks and releases. False if they have no mouse of their own:
    /// the bot, and both players when they share one machine.
    /// </summary>
    public static bool Pointer(int player, out Vector2 pos, List<PointerEvent> events)
    {
        events.Clear();
        pos = Vector2.zero;
        if (frozen) { pos = holds[player].Pointer; return holds[player].HasPointer; }
        if (!SoloMachine || (Bot.Active && player == 1)) return false;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemotePointer(out pos, events);
        return LocalPointer(out pos, events);
    }

    /// <summary>This machine's mouse.</summary>
    public static bool LocalPointer(out Vector2 pos, List<PointerEvent> events)
    {
        events.Clear();
        pos = Vector2.zero;
        if (!MouseState(out var pixel, out bool down, out bool up)) return false;
        float h = Mathf.Max(1, Screen.height);
        pos = new Vector2((pixel.x - Screen.width * 0.5f) / h, pixel.y / h - 0.5f);
        if (down) events.Add(new PointerEvent { Pos = pos, Down = true });
        if (up) events.Add(new PointerEvent { Pos = pos });
        return true;
    }

    /// <summary>This machine's mouse button is down.</summary>
    public static bool LocalPointerHeld() => MouseHeld();

    static Vector2 swungFrom;
    static bool swinging;

    /// <summary>Turning the view of the living room, in degrees since the last frame: Q and E, the right stick, or a drag with the right or middle mouse button. x: to the right, y: down onto it. q: false where Q is for something else.</summary>
    public static Vector2 LocalSwing(bool q = true)
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Vector2 stick = PadLook(-1), turn = new Vector2((FpsKeyHeld(HandNext0) ? 1f : 0f) - (q && FpsKeyHeld(HandBack0) ? 1f : 0f), 0f) * (120f * dt);
        if (stick.sqrMagnitude > 0.04f) turn += new Vector2(stick.x * 140f, -stick.y * 60f) * dt;
        bool held = MouseState(out var pixel, out _, out _) && (AimMouseHeld() || GrabMouseHeld());
        if (held && swinging) { Vector2 drag = (pixel - swungFrom) / Mathf.Max(1, Screen.height); turn += new Vector2(drag.x * 200f, -drag.y * 80f); }
        swinging = held;
        swungFrom = pixel;
        return turn;
    }

    /// <summary>
    /// Looking round the living room through your own eyes, in degrees since the last frame: the mouse (or Q and E) for player 1,
    /// I J K L (or numpad 8 4 5 6) for player 2, or the right stick. who: as in LocalHeld. x: to the right, y: down.
    /// </summary>
    public static Vector2 LocalGlance(int who)
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Vector2 stick = PadLook(who), turn = stick * (stick.magnitude * StickLookSpeed * dt);
        if (who != 1) turn += MouseDelta() * MouseSensitivity + new Vector2((FpsKeyHeld(HandNext0) ? 1f : 0f) - (FpsKeyHeld(HandBack0) ? 1f : 0f), 0f) * (KeyLookSpeed * dt);
        if (who != 0) turn += LookKeys() * (KeyLookSpeed * dt);
        return new Vector2(turn.x, -turn.y);
    }

    /// <summary>The instant camera, the other way round: V, player 2's right Shift, or Y (triangle) on a gamepad. who: as in LocalHeld.</summary>
    public static bool TurnPressed(int who) => who != 1 && FpsKeyPressed(DenView) || who != 0 && FpsKeyPressed(HandCancel1) || PadInfoPressed(who);

    /// <summary>Crouching in the living room: C or left Ctrl, player 2's H or numpad 1, or B (circle) on a gamepad. Held. who: as in LocalHeld.</summary>
    public static bool LocalCrouch(int who) => who != 1 && FpsKeyHeld(FpsCrouch0) || who != 0 && FpsKeyHeld(FpsCrouch1) || PadCrouch(who);

    /// <summary>Sprinting in the living room: left Shift, player 2's right Shift or numpad 0, or a press on the left stick. Held. who: as in LocalHeld.</summary>
    public static bool LocalSprint(int who) => who != 1 && FpsKeyHeld(FpsSprint0) || who != 0 && FpsKeyHeld(FpsJump1) || PadSprint(who);

    /// <summary>The same as InfoPressed, for whoever walks about: on the way somewhere, player 2's right Shift is for sprinting.</summary>
    public static bool StandingInfoPressed(int who) => who != 1 && FpsKeyPressed(HandBack0) || who != 0 && FpsKeyPressed(HandCancel1) && LocalWalk(who) == Vector2.zero || PadInfoPressed(who);

    /// <summary>The wheel with the emotes: T, player 2's P or numpad minus, or X (square) on a gamepad. Held. who: as in LocalHeld.</summary>
    public static bool LocalEmote(int who) => who != 1 && FpsKeyHeld(DenEmote0) || who != 0 && FpsKeyHeld(FpsExtra1) || PadReload(who);

    /// <summary>V, or a press on the right stick of any gamepad: the living room through your own eyes, or from outside.</summary>
    public static bool ViewPressed() => FpsKeyPressed(DenView) || PadViewPressed();

    /// <summary>One frame of the lobby's dev mode: see GameManager.DenDev.cs.</summary>
    public struct DevInput
    {
        /// <summary>Flying: to the right, up and ahead.</summary>
        public Vector3 Fly;
        /// <summary>Looking round, in degrees: to the right, and down. With the right button held.</summary>
        public Vector2 Turn;
        /// <summary>A small step that way, with the arrows: to the right, and ahead.</summary>
        public Vector2 Nudge;
        public float Wheel;
        public bool Shift, Ctrl, Alt, Delete, Copy, Undo, Redo, Save, Snap;
    }

    /// <summary>F2 opens the lobby's dev mode, and closes it.</summary>
    public static bool DevPressed() => FpsKeyPressed(DevOpen);

    public static DevInput LocalDev()
    {
        float Way(int more, int less) => (FpsKeyHeld(DevFly[more]) ? 1f : 0f) - (FpsKeyHeld(DevFly[less]) ? 1f : 0f);
        float Tap(int more, int less) => (FpsKeyPressed(DevNudge[more]) ? 1f : 0f) - (FpsKeyPressed(DevNudge[less]) ? 1f : 0f);
        var d = new DevInput { Shift = FpsKeyHeld(DevShift), Ctrl = FpsKeyHeld(DevCtrl), Alt = FpsKeyHeld(DevAlt), Wheel = Wheel(), Nudge = new Vector2(Tap(0, 1), Tap(2, 3)) };
        if (!d.Ctrl) d.Fly = new Vector3(Way(0, 1), Way(2, 3), Way(4, 5));
        d.Delete = FpsKeyPressed(DevDelete); d.Copy = FpsKeyPressed(DevCopy); d.Undo = FpsKeyPressed(DevUndo) && !d.Shift; d.Redo = FpsKeyPressed(DevRedo) || FpsKeyPressed(DevUndo) && d.Shift; d.Snap = FpsKeyPressed(DevSnap);
        d.Save = d.Ctrl && FpsKeyPressed(DevFly[5]); // S
        bool held = MouseState(out var pixel, out _, out _) && AimMouseHeld();
        if (held && swinging) d.Turn = new Vector2(pixel.x - swungFrom.x, swungFrom.y - pixel.y) * (110f / Mathf.Max(1, Screen.height));
        swinging = held;
        swungFrom = pixel;
        return d;
    }

    // ================================================================ arcade API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine.</summary>
    public static BlasterInput LocalBlaster(int who)
    {
        var input = new BlasterInput { Move = LocalWalk(who), Fire = LocalHeld(who, Action), Start = LocalPressed(who, Action) };
        var stick = PadLook(who);
        if (stick.sqrMagnitude > 0.09f) input.Aim = stick.normalized;
        input.Fire |= PadFire(who);
        input.Dump = PadAim(who);
        if (who != 1)
        {
            input.HasMouse = LocalPointer(out input.Mouse, unused);
            foreach (var e in unused) input.Click |= e.Down;
            input.Hold = MouseHeld();
            input.Dump |= AimMouseHeld() || FpsKeyHeld(HandNext0);
        }
        if (who != 0) input.Dump |= FpsKeyHeld(FpsJump1);
        return input;
    }

    /// <summary>The gamepad's button for going back is down. On keys it's Esc, for everybody.</summary>
    public static bool LocalAway(int who) => PadCrouch(who);

    // ================================================================ hand API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused.</summary>
    public static HandInput LocalHand(int who)
    {
        var input = new HandInput { Digit = -1 };
        if (frozen) return input;
        PadHand(who, ref input);
        if (who != 1)
        {
            input.HasMouse = LocalPointer(out input.Mouse, unused);
            input.Hold |= MouseHeld();
            input.Cancel |= CancelMousePressed();
            input.Grab |= GrabMouseHeld();
            input.Zoom += Wheel();
            input.Weapon |= FpsKeyPressed(HandWeapon0);
            input.Step += (FpsKeyPressed(HandNext0) ? 1 : 0) - (FpsKeyPressed(HandBack0) ? 1 : 0);
            for (int i = 0; i < Digits.Length; i++) if (FpsKeyPressed(Digits[i])) input.Digit = i;
        }
        if (who != 0)
        {
            if (who == 1) input.Nudge += KeyAxis(1);
            input.Hold |= FpsKeyHeld(HandHold1);
            input.Cancel |= FpsKeyPressed(HandCancel1);
            input.Weapon |= FpsKeyPressed(HandWeapon1);
            input.Step += (FpsKeyPressed(HandNext1) ? 1 : 0) - (FpsKeyPressed(HandBack1) ? 1 : 0);
        }
        if (who == -1)
        {
            input.Pan += KeyAxis(0) + KeyAxis(1);
            input.View |= KeyPressed(0, Action);
        }
        input.Nudge = Vector2.ClampMagnitude(input.Nudge, 1f);
        input.Pan = Vector2.ClampMagnitude(input.Pan, 1f);
        return input;
    }

    // ================================================================ staff API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused.</summary>
    public static StaffInput LocalStaff(int who)
    {
        var input = new StaffInput();
        if (frozen) return input;
        PadStaff(who, ref input);
        if (who != 1)
        {
            input.Move += KeyAxis(0);
            input.Left |= SwingMousePressed() || FpsKeyPressed(StaffLeft0);
            input.Right |= CancelMousePressed() || FpsKeyPressed(StaffRight0);
            input.BlockLeft |= FpsKeyHeld(StaffBlockLeft0);
            input.BlockRight |= FpsKeyHeld(StaffBlockRight0);
        }
        if (who != 0)
        {
            input.Move += KeyAxis(1);
            input.Left |= FpsKeyPressed(StaffLeft1);
            input.Right |= FpsKeyPressed(StaffRight1);
            input.BlockLeft |= FpsKeyHeld(StaffBlockLeft1);
            input.BlockRight |= FpsKeyHeld(StaffBlockRight1);
        }
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ ninja API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused.</summary>
    public static NinjaInput LocalNinja(int who)
    {
        var input = new NinjaInput();
        if (frozen) return input;
        if (who != 1)
        {
            input.Move += KeyAxis(0);
            input.Look += MouseDelta() * MouseSensitivity;
            input.Light |= SwingMousePressed();
            input.Heavy |= CancelMousePressed();
            input.Use |= GrabMousePressed();
            NinjaKeys(0, ref input);
        }
        if (who != 0)
        {
            input.Move += KeyAxis(1);
            input.Look += LookKeys() * KeyLookSpeed * Time.unscaledDeltaTime;
            NinjaKeys(1, ref input);
        }
        var stick = PadLook(who);
        input.Move += PadMove(who);
        input.Look += stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        PadNinja(who, ref input);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        return input;
    }

    static void NinjaKeys(int set, ref NinjaInput input)
    {
        input.Jump |= FpsKeyPressed(set == 0 ? FpsJump0 : FpsJump1);
        input.JumpHeld |= FpsKeyHeld(set == 0 ? FpsJump0 : FpsJump1);
        input.Light |= set == 1 && FpsKeyPressed(FpsFire1);
        input.Heavy |= set == 1 && FpsKeyPressed(NinjaHeavy1);
        input.Guard |= FpsKeyHeld(set == 0 ? FpsExtra0 : NinjaGuard1);
        input.Ability |= FpsKeyPressed(set == 0 ? FpsAim0 : NinjaAbility1);
        input.AbilityHeld |= FpsKeyHeld(set == 0 ? FpsAim0 : NinjaAbility1);
        input.First |= FpsKeyPressed(set == 0 ? NinjaFirst0 : NinjaFirst1);
        input.Second |= FpsKeyPressed(set == 0 ? NinjaSecond0 : NinjaSecond1);
        input.Use |= FpsKeyPressed(set == 0 ? NinjaUse0 : NinjaUse1);
        input.Dash |= FpsKeyHeld(set == 0 ? FpsSprint0 : NinjaDash1);
        input.Duck |= FpsKeyPressed(set == 0 ? FpsCrouch0 : NinjaSneak1);
        input.Sneak |= FpsKeyHeld(set == 0 ? FpsCrouch0 : NinjaSneak1);
    }

    // ================================================================ sword API

    static float pointing; // how long the keys that move the point have been held

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused. Call once a frame.</summary>
    public static SwordInput LocalSword(int who)
    {
        var input = new SwordInput();
        if (frozen) return input;
        if (who != 1)
        {
            input.Move += KeyAxis(0);
            input.Point += MouseDelta() * MouseSensitivity;
            input.Shield |= AimMouseHeld() || FpsKeyHeld(FpsAim0) || FpsKeyHeld(FpsSprint0);
            input.Lunge |= SwingMousePressed() || FpsKeyPressed(FpsJump0) || FpsKeyPressed(FpsFire0);
        }
        if (who != 0)
        {
            input.Move += KeyAxis(1);
            // A tap is exact, and a quarter of a second is as quick as a hand with a mouse.
            var keys = LookKeys();
            pointing = keys == Vector2.zero ? 0f : pointing + Time.unscaledDeltaTime;
            input.Point += keys * Mathf.Lerp(35f, 250f, pointing * 4f) * Time.unscaledDeltaTime;
            input.Shield |= FpsKeyHeld(FpsAim1);
            input.Lunge |= FpsKeyPressed(FpsFire1);
        }
        input.Move += PadMove(who);
        input.Stick = Vector2.ClampMagnitude(PadLook(who), 1f);
        PadSword(who, ref input);
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ fists API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused. Call once a frame.</summary>
    public static FistInput LocalFists(int who)
    {
        var input = new FistInput();
        if (frozen) return input;
        if (who != 1)
        {
            Lean(FpsKeyHeld(FpsJump0), KeyAxis(0), ref input);
            input.Left |= FpsKeyDown(FistLeft0); input.Right |= FpsKeyDown(FistRight0); input.High |= FpsKeyDown(FistHigh0); input.Low |= FpsKeyDown(FistLow0);
            input.Fake |= FpsKeyHeld(FpsSprint0);
            input.Test |= FpsKeyHeld(FpsSprint0) && FpsKeyHeld(FpsJump0);
        }
        if (who != 0)
        {
            Lean(FpsKeyHeld(FpsJump1), KeyAxis(1), ref input);
            input.Left |= FpsKeyDown(CubeLeft1); input.Right |= FpsKeyDown(CubeRight1); input.High |= FpsKeyDown(CubeUp1); input.Low |= FpsKeyDown(CubeDown1);
            input.Fake |= FpsKeyHeld(FpsFire1);
            input.Test |= FpsKeyHeld(FpsFire1) && FpsKeyHeld(FpsJump1);
        }
        var stick = PadMove(who);
        input.Move += stick; input.Guard += PadLook(who);
        input.Dodge |= stick != Vector2.zero; // nothing to hold: how far it has to go is up to the game
        PadFists(who, ref input);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        input.Guard = Vector2.ClampMagnitude(input.Guard, 1f);
        return input;
    }

    /// <summary>Four keys for two sticks: they dodge as long as that is held, and block otherwise.</summary>
    static void Lean(bool held, Vector2 keys, ref FistInput input)
    {
        input.Dodge |= held;
        if (held) input.Move += keys; else input.Guard += keys;
    }

    // ================================================================ bike API

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused. Call once a frame.</summary>
    public static BikeInput LocalBike(int who)
    {
        var input = new BikeInput();
        if (frozen) return input;
        PadBike(who, ref input);
        if (who != 1)
        {
            input.Move += KeyAxis(0);
            input.Jump |= FpsKeyDown(FpsJump0); input.Bars |= FpsKeyDown(BikeBars0); input.Whip |= FpsKeyDown(BikeWhip0); input.Super |= FpsKeyDown(BikeSuper0);
            input.Pedal |= FpsKeyDown(BikePedal0); input.Hop |= FpsKeyDown(BikeHop0);
        }
        if (who != 0)
        {
            input.Move += KeyAxis(1);
            input.Jump |= FpsKeyDown(FpsJump1) || FpsKeyDown(FpsFire1); input.Bars |= FpsKeyDown(BikeBars1); input.Whip |= FpsKeyDown(BikeWhip1); input.Super |= FpsKeyDown(BikeSuper1);
            input.Pedal |= FpsKeyDown(BikePedal1); input.Hop |= FpsKeyDown(BikeHop1);
        }
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ cube API

    static readonly bool[] cubeFlick = new bool[3];

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine. Nothing while the game is paused. Call once a frame.</summary>
    public static CubeInput LocalCube(int who)
    {
        var input = new CubeInput();
        if (frozen) return input;
        PadCube(who, ref input);
        if (who != 1)
        {
            input.HasMouse = LocalPointer(out input.Mouse, unused);
            foreach (var e in unused) { input.Press |= e.Down; input.Release |= !e.Down; }
            input.Hold |= MouseHeld();
            float wheel = Wheel();
            input.Spin += (CancelMousePressed() || FpsKeyPressed(HandNext0) ? 1 : 0) - (FpsKeyPressed(HandBack0) ? 1 : 0) + (wheel > 0.01f ? 1 : wheel < -0.01f ? -1 : 0);
            input.TurnX += (KeyPressed(0, Right) ? 1 : 0) - (KeyPressed(0, Left) ? 1 : 0);
            input.TurnY += (KeyPressed(0, Up) ? 1 : 0) - (KeyPressed(0, Down) ? 1 : 0);
            input.Act |= FpsKeyPressed(FpsJump0);
        }
        if (who != 0)
        {
            if (who == 1) input.Nudge += KeyAxis(1);
            else
            {
                input.TurnX += (KeyPressed(1, Right) ? 1 : 0) - (KeyPressed(1, Left) ? 1 : 0);
                input.TurnY += (KeyPressed(1, Up) ? 1 : 0) - (KeyPressed(1, Down) ? 1 : 0);
            }
            input.Press |= FpsKeyPressed(HandHold1);
            input.Hold |= FpsKeyHeld(HandHold1);
            input.Spin += (FpsKeyPressed(HandNext1) ? 1 : 0) - (FpsKeyPressed(HandBack1) ? 1 : 0);
            input.TurnX += (FpsKeyPressed(CubeRight1) ? 1 : 0) - (FpsKeyPressed(CubeLeft1) ? 1 : 0);
            input.TurnY += (FpsKeyPressed(CubeUp1) ? 1 : 0) - (FpsKeyPressed(CubeDown1) ? 1 : 0);
            input.Act |= FpsKeyPressed(FpsJump1);
        }
        // A flick of the right stick is one turn, until it's back in the middle.
        var stick = PadLook(who);
        ref bool out_ = ref cubeFlick[who + 1];
        if (!out_ && stick.magnitude > 0.6f)
        {
            out_ = true;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) input.TurnX += stick.x > 0f ? 1 : -1; else input.TurnY += stick.y > 0f ? 1 : -1;
        }
        else if (stick.magnitude < 0.35f) out_ = false;
        input.Nudge = Vector2.ClampMagnitude(input.Nudge, 1f);
        input.Spin = Mathf.Clamp(input.Spin, -1, 1); input.TurnX = Mathf.Clamp(input.TurnX, -1, 1); input.TurnY = Mathf.Clamp(input.TurnY, -1, 1);
        return input;
    }

    // ================================================================ fighting game API

    /// <summary>
    /// The buttons (Fighting.Pad bits) a player went through this frame, oldest first, ending with what is held now.
    /// A list, so taps shorter than a frame and bursts from the joiner all count, in order.
    /// </summary>
    public static void Fight(int player, List<int> masks)
    {
        masks.Clear();
        if (frozen) masks.Add(holds[player].Fight);
        else if (Bot.Active && player == 1) masks.Add(0); // the CPU opponent presses its own
        else if (NetSession.Mode == NetSession.Role.Host && player == 1) NetSession.RemoteFight(masks);
        else LocalFight(SoloMachine ? -1 : player, masks);
    }

    /// <summary>
    /// How far a player's stick is pushed, for a fight that can use more than eight directions. Nought without one: then the
    /// buttons from Fight say where to. From a joiner their keys come as a stick too.
    /// </summary>
    public static Vector2 FightStick(int player)
    {
        if (frozen || Bot.Active && player == 1) return Vector2.zero;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteFps().Move;
        return Vector2.ClampMagnitude(PadMove(SoloMachine ? -1 : player), 1f);
    }

    /// <summary>Looking round in a fight: a gamepad's right stick, which only the picture on this machine goes by.</summary>
    public static Vector2 FightLook(int player) => frozen || Bot.Active && player == 1 ? Vector2.zero : Vector2.ClampMagnitude(PadLook(SoloMachine ? -1 : player), 1f);

    /// <summary>A gamepad's left stick was pressed in: no hints on the screen, or hints again.</summary>
    public static bool FightQuiet(int player) => !frozen && !(Bot.Active && player == 1) && PadQuiet(SoloMachine ? -1 : player);

    /// <summary>Gamepad: the right trigger is Special and B is Dash, instead of the other way round. For games where Special is held.</summary>
    public static bool TriggerSpecial;
    /// <summary>
    /// The Force has directions of its own (FightPad.Aim). On a gamepad they are the right stick, which needs no other button, and the
    /// left one only walks. On the keys they are those of walking, while Special is down.
    /// </summary>
    public static bool ForceStick;
    /// <summary>Another layout for everything (Sky0 and so on), with buttons to rise and sink. For games fought in the air.</summary>
    public static bool Flying;

    /// <summary>who: 0 / 1 = that local player's devices, -1 = everything on this machine.</summary>
    public static void LocalFight(int who, List<int> masks)
    {
        masks.Clear();
        int held = 0, pressed = 0;
        if (Flying)
        {
            if (who != 1) { FightKeys(Sky0, ref held, ref pressed); SkyMouse(ref held, ref pressed); }
            if (who != 0) FightKeys(Sky1, ref held, ref pressed);
            if (who == -1) FightKeys(SkySolo, ref held, ref pressed);
            SkyButtons(who, ref held, ref pressed);
        }
        else
        {
            if (who != 1) FightKeys(Fight0, ref held, ref pressed);
            if (who != 0) FightKeys(Fight1, ref held, ref pressed);
            if (who == -1) FightKeys(FightSolo, ref held, ref pressed);
            int keys = held | pressed;
            held |= Aimed(held); pressed |= Aimed(keys); // before the gamepad's: its left stick doesn't aim
            FightButtons(who, ref held, ref pressed);
        }
        if ((pressed & ~held) != 0) masks.Add(held | pressed); // pressed and let go within one frame
        masks.Add(held);
    }

    static int Aimed(int keys) => ForceStick && (keys & FightPad.Special) != 0 ? (keys & FightPad.Ways) << FightPad.AimBy : 0;

    // ================================================================ devices

#if ENABLE_INPUT_SYSTEM
    static readonly Key[,] Keys =
    {
        { Key.W, Key.S, Key.A, Key.D, Key.Space },
        { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Enter },
    };
    static readonly Key[] FpsFire0 = { Key.F }, FpsJump0 = { Key.Space };
    static readonly Key[] FpsFire1 = { Key.Enter, Key.NumpadEnter, Key.RightCtrl }, FpsJump1 = { Key.RightShift, Key.Numpad0 };
    static readonly Key[] FpsReload0 = { Key.R }, FpsReload1 = { Key.U, Key.NumpadPeriod };
    static readonly Key[] FpsAim0 = { Key.E }, FpsAim1 = { Key.O, Key.NumpadPlus };
    static readonly Key[] FpsCrouch0 = { Key.C, Key.LeftCtrl }, FpsCrouch1 = { Key.H, Key.Numpad1 };
    static readonly Key[] FpsSprint0 = { Key.LeftShift }, FpsExtra0 = { Key.Q }, FpsExtra1 = { Key.P, Key.NumpadMinus };
    static readonly Key[] DriveBoost0 = { Key.LeftShift }, DriveBoost1 = { Key.RightShift, Key.Numpad0 }, Music = { Key.M }, DenView = { Key.V }, DenEmote0 = { Key.T };
    static readonly Key[] DevOpen = { Key.F2 }, DevShift = { Key.LeftShift, Key.RightShift }, DevCtrl = { Key.LeftCtrl, Key.RightCtrl, Key.LeftMeta, Key.RightMeta }, DevAlt = { Key.LeftAlt, Key.RightAlt }, DevDelete = { Key.Delete, Key.Backspace }, DevCopy = { Key.C },
        DevUndo = { Key.Z }, DevRedo = { Key.Y }, DevSnap = { Key.G };
    static readonly Key[][] DevFly = { new[] { Key.D }, new[] { Key.A }, new[] { Key.E }, new[] { Key.Q }, new[] { Key.W }, new[] { Key.S } }, DevNudge = { new[] { Key.RightArrow }, new[] { Key.LeftArrow }, new[] { Key.UpArrow }, new[] { Key.DownArrow } };
    static readonly Key[] DriveItem0 = { Key.E }, DriveItem1 = { Key.RightCtrl, Key.Slash, Key.NumpadPeriod };
    static readonly Key[] DriveScroll0 = { Key.Q }, DriveScroll1 = { Key.Comma, Key.Numpad2 };
    static readonly Key[] DrivePhase0 = { Key.F }, DrivePhase1 = { Key.Period, Key.Numpad1 };
    static readonly Key[] SkateLeft0 = { Key.F }, SkateRight0 = { Key.G }, SkateLeft1 = { Key.Comma }, SkateRight1 = { Key.Period };
    static readonly Key[] GearsGas0 = { Key.Space }, GearsGas1 = { Key.Enter, Key.NumpadEnter, Key.RightCtrl, Key.Numpad0 };
    static readonly Key[] HandBack0 = { Key.Q }, HandNext0 = { Key.E }, HandWeapon0 = { Key.F, Key.Tab };
    static readonly Key[] HandHold1 = { Key.Enter, Key.NumpadEnter, Key.RightCtrl }, HandCancel1 = { Key.RightShift, Key.Numpad0 };
    static readonly Key[] HandBack1 = { Key.Comma, Key.Numpad7 }, HandNext1 = { Key.Period, Key.Numpad9 }, HandWeapon1 = { Key.Slash, Key.NumpadPeriod };
    static readonly Key[] StaffLeft0 = { Key.Z }, StaffRight0 = { Key.C }, StaffLeft1 = { Key.Comma, Key.Numpad1 }, StaffRight1 = { Key.Period, Key.Numpad3 };
    static readonly Key[] StaffBlockLeft0 = { Key.Q }, StaffBlockRight0 = { Key.E }, StaffBlockLeft1 = { Key.K, Key.Numpad4 }, StaffBlockRight1 = { Key.L, Key.Numpad6 };
    static readonly Key[] NinjaFirst0 = { Key.R, Key.Digit1 }, NinjaSecond0 = { Key.F, Key.Digit2 }, NinjaUse0 = { Key.X };
    static readonly Key[] NinjaHeavy1 = { Key.O, Key.NumpadPlus }, NinjaGuard1 = { Key.U, Key.NumpadMinus }, NinjaAbility1 = { Key.H, Key.NumpadPeriod };
    static readonly Key[] NinjaFirst1 = { Key.Y, Key.Numpad7 }, NinjaSecond1 = { Key.P, Key.Numpad9 }, NinjaUse1 = { Key.N, Key.Numpad3 }, NinjaDash1 = { Key.Period, Key.Numpad2 }, NinjaSneak1 = { Key.Comma, Key.Numpad1 };
    static readonly Key[] FistLeft0 = { Key.F }, FistRight0 = { Key.H }, FistHigh0 = { Key.T }, FistLow0 = { Key.G };
    static readonly Key[] BikeBars0 = { Key.F }, BikeWhip0 = { Key.G }, BikeSuper0 = { Key.H }, BikeBars1 = { Key.J, Key.Numpad1 }, BikeWhip1 = { Key.K, Key.Numpad2 }, BikeSuper1 = { Key.L, Key.Numpad3 };
    static readonly Key[] BikePedal0 = { Key.LeftShift }, BikeHop0 = { Key.E }, BikePedal1 = { Key.Period, Key.Numpad5 }, BikeHop1 = { Key.Slash, Key.Numpad6 };
    static readonly Key[] CubeUp1 = { Key.I, Key.Numpad8 }, CubeDown1 = { Key.K, Key.Numpad5 }, CubeLeft1 = { Key.J, Key.Numpad4 }, CubeRight1 = { Key.L, Key.Numpad6 };
    static readonly Key[][] Digits =
    {
        new[] { Key.Digit0 }, new[] { Key.Digit1 }, new[] { Key.Digit2 }, new[] { Key.Digit3 }, new[] { Key.Digit4 },
        new[] { Key.Digit5 }, new[] { Key.Digit6 }, new[] { Key.Digit7 }, new[] { Key.Digit8 }, new[] { Key.Digit9 },
        new[] { Key.Z }, new[] { Key.X }, new[] { Key.C }, new[] { Key.V }, new[] { Key.B },
    };
    static readonly (Key key, int bit)[] Fight0 =
    {
        (Key.W, FightPad.U), (Key.S, FightPad.D), (Key.A, FightPad.L), (Key.D, FightPad.R),
        (Key.F, FightPad.Light), (Key.G, FightPad.Heavy), (Key.H, FightPad.Special), (Key.T, FightPad.Throw),
        (Key.LeftShift, FightPad.Dash), (Key.Space, FightPad.Dash), (Key.Q, FightPad.Weave),
    };
    static readonly (Key key, int bit)[] Fight1 =
    {
        (Key.UpArrow, FightPad.U), (Key.DownArrow, FightPad.D), (Key.LeftArrow, FightPad.L), (Key.RightArrow, FightPad.R),
        (Key.Comma, FightPad.Light), (Key.Period, FightPad.Heavy), (Key.Slash, FightPad.Special), (Key.Semicolon, FightPad.Throw), (Key.Enter, FightPad.Light),
        (Key.Numpad1, FightPad.Light), (Key.Numpad2, FightPad.Heavy), (Key.Numpad3, FightPad.Special), (Key.Numpad5, FightPad.Throw),
        (Key.RightShift, FightPad.Dash), (Key.Numpad0, FightPad.Dash), (Key.RightCtrl, FightPad.Weave), (Key.Numpad4, FightPad.Weave),
    };
    static readonly (Key key, int spell)[] Spells0 =
    {
        (Key.E, 2), (Key.Q, 3), (Key.R, 4), (Key.F, 5), (Key.C, 6), (Key.Space, 7), (Key.LeftShift, 7),
    };
    static readonly (Key key, int spell)[] Spells1 =
    {
        (Key.Enter, 0), (Key.NumpadEnter, 0), (Key.RightCtrl, 0), (Key.O, 1), (Key.U, 2), (Key.H, 3), (Key.P, 4), (Key.Y, 5), (Key.N, 6),
        (Key.RightShift, 7), (Key.Numpad0, 7),
    };
    // For fights in the air, see Flying.
    static readonly (Key key, int bit)[] Sky0 =
    {
        (Key.W, FightPad.U), (Key.S, FightPad.D), (Key.A, FightPad.L), (Key.D, FightPad.R), (Key.Space, FightPad.Rise), (Key.LeftCtrl, FightPad.Sink), (Key.C, FightPad.Sink),
        (Key.G, FightPad.Light), (Key.H, FightPad.Special), (Key.Q, FightPad.Sense), (Key.E, FightPad.Weave), (Key.F, FightPad.Dash), (Key.LeftShift, FightPad.Throw), (Key.Z, FightPad.Change), (Key.R, FightPad.Revenge),
        (Key.V, FightPad.Light | FightPad.Dash), (Key.Digit3, FightPad.Throw | FightPad.Special), (Key.Digit4, FightPad.Throw | FightPad.Special), (Key.Digit5, FightPad.Throw | FightPad.Sense),
    };
    static readonly (Key key, int bit)[] Sky1 =
    {
        (Key.UpArrow, FightPad.U), (Key.DownArrow, FightPad.D), (Key.LeftArrow, FightPad.L), (Key.RightArrow, FightPad.R), (Key.Enter, FightPad.Rise), (Key.Quote, FightPad.Sink),
        (Key.Comma, FightPad.Light), (Key.Period, FightPad.Special), (Key.Slash, FightPad.Sense), (Key.RightCtrl, FightPad.Weave), (Key.RightShift, FightPad.Dash), (Key.Semicolon, FightPad.Throw), (Key.O, FightPad.Change), (Key.P, FightPad.Revenge),
        (Key.Numpad9, FightPad.Rise), (Key.Numpad6, FightPad.Sink), (Key.Numpad1, FightPad.Light), (Key.Numpad2, FightPad.Special), (Key.Numpad3, FightPad.Sense), (Key.Numpad4, FightPad.Weave), (Key.Numpad0, FightPad.Dash), (Key.Numpad5, FightPad.Throw), (Key.Numpad7, FightPad.Change), (Key.Numpad8, FightPad.Revenge),
    };
    static readonly (Key key, int bit)[] SkySolo = { (Key.J, FightPad.Light), (Key.K, FightPad.Special), (Key.L, FightPad.Sense), (Key.I, FightPad.Throw) };
    static readonly (Key key, int bit)[] FightSolo =
    {
        (Key.J, FightPad.Light), (Key.K, FightPad.Heavy), (Key.L, FightPad.Special), (Key.I, FightPad.Throw),
    };

    // By these it's seen who is at the keys: see Notice. H and B are either's, so they tell nothing.
    static readonly Key[] Own0 =
    {
        Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E, Key.R, Key.T, Key.F, Key.G, Key.Z, Key.X, Key.C, Key.V, Key.Space, Key.Tab, Key.LeftShift, Key.LeftCtrl,
        Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
    };
    static readonly Key[] Own1 =
    {
        Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Enter, Key.RightShift, Key.RightCtrl, Key.I, Key.J, Key.K, Key.L, Key.Y, Key.U, Key.O, Key.P, Key.N, Key.Comma, Key.Period, Key.Slash, Key.Semicolon, Key.Quote,
        Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.NumpadEnter, Key.NumpadPlus, Key.NumpadMinus, Key.NumpadPeriod,
    };

    // The buttons of the mouse are numbered on from the keys.
    const int LeftButton = 500, RightButton = 501, MiddleButton = 502, BackButton = 503, ForwardButton = 504;

    /// <summary>The number of a key by its name in Keymap: a Key, or a button of the mouse.</summary>
    static int CodeOf(string name)
    {
        char c = name[0];
        if (name.Length == 1 && c >= 'A' && c <= 'Z') return (int)Key.A + (c - 'A');
        if (name.Length == 1 && c >= '1' && c <= '9') return (int)Key.Digit1 + (c - '1');
        switch (name)
        {
            case "0": return (int)Key.Digit0;
            case "Space": return (int)Key.Space;
            case "Enter": return (int)Key.Enter;
            case "Tab": return (int)Key.Tab;
            case "Backspace": return (int)Key.Backspace;
            case "Caps": return (int)Key.CapsLock;
            case "Left Shift": return (int)Key.LeftShift;
            case "Right Shift": return (int)Key.RightShift;
            case "Left Ctrl": return (int)Key.LeftCtrl;
            case "Right Ctrl": return (int)Key.RightCtrl;
            case "Left Alt": return (int)Key.LeftAlt;
            case "Right Alt": return (int)Key.RightAlt;
            case "Up": return (int)Key.UpArrow;
            case "Left": return (int)Key.LeftArrow;
            case "Down": return (int)Key.DownArrow;
            case "Right": return (int)Key.RightArrow;
            case "`": return (int)Key.Backquote;
            case "-": return (int)Key.Minus;
            case "=": return (int)Key.Equals;
            case "[": return (int)Key.LeftBracket;
            case "]": return (int)Key.RightBracket;
            case "\\": return (int)Key.Backslash;
            case ";": return (int)Key.Semicolon;
            case "'": return (int)Key.Quote;
            case ",": return (int)Key.Comma;
            case ".": return (int)Key.Period;
            case "/": return (int)Key.Slash;
            case "Click": return LeftButton;
            case "Right click": return RightButton;
            case "Middle click": return MiddleButton;
            case "Mouse 4": return BackButton;
            case "Mouse 5": return ForwardButton;
            default: return 0;
        }
    }

    /// <summary>A key or a button of the mouse, by its number. Null if there is none.</summary>
    static ButtonControl Raw(int code)
    {
        if (code <= 0) return null;
        if (code < LeftButton) return Keyboard.current?[(Key)code];
        var m = Mouse.current;
        if (m == null) return null;
        switch (code)
        {
            case LeftButton: return m.leftButton;
            case RightButton: return m.rightButton;
            case MiddleButton: return m.middleButton;
            case BackButton: return m.backButton;
            default: return m.forwardButton;
        }
    }

    static bool RawPressed(int code) => Raw(code)?.wasPressedThisFrame ?? false;
    static bool RawAnyPressed() => Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
    static bool RawAnyHeld() => Keyboard.current != null && (Keyboard.current.anyKey.isPressed || Keyboard.current.anyKey.wasPressedThisFrame);

    /// <summary>What does its work now: every key and mouse button a game reads goes through here.</summary>
    static ButtonControl Real(int code) => Raw(Stands(code));
    static bool IsDown(int code) => Real(code)?.isPressed ?? false;
    static bool WentDown(int code) => Real(code)?.wasPressedThisFrame ?? false;

    static void FightKeys((Key key, int bit)[] map, ref int held, ref int pressed)
    {
        foreach (var (key, bit) in map) FightButton(Real((int)key), bit, ref held, ref pressed);
    }

    static void SkyMouse(ref int held, ref int pressed)
    {
        FightButton(Real(LeftButton), FightPad.Light, ref held, ref pressed);
        FightButton(Real(RightButton), FightPad.Special, ref held, ref pressed);
    }

    static void SkyButtons(int who, ref int held, ref int pressed)
    {
        var pad = Pad(who);
        if (pad == null) return;
        FightButton(pad.buttonWest, FightPad.Light, ref held, ref pressed);
        FightButton(pad.buttonNorth, FightPad.Special, ref held, ref pressed);
        FightButton(pad.buttonEast, FightPad.Sense, ref held, ref pressed);
        FightButton(pad.buttonSouth, FightPad.Dash, ref held, ref pressed);
        FightButton(pad.rightShoulder, FightPad.Weave, ref held, ref pressed);
        FightButton(pad.rightTrigger, FightPad.Throw, ref held, ref pressed);
        FightButton(pad.leftShoulder, FightPad.Rise, ref held, ref pressed);
        FightButton(pad.leftTrigger, FightPad.Sink, ref held, ref pressed);
        FightButton(pad.dpad.up, FightPad.Change, ref held, ref pressed);
        FightButton(pad.rightStickButton, FightPad.Revenge, ref held, ref pressed);
        FightStick(pad.leftStick.ReadValue(), ref held);
    }

    /// <summary>The left stick as buttons.</summary>
    static void FightStick(Vector2 s, ref int held)
    {
        if (s.x < -0.45f) held |= FightPad.L;
        if (s.x > 0.45f) held |= FightPad.R;
        if (s.y > 0.5f) held |= FightPad.U;
        if (s.y < -0.5f) held |= FightPad.D;
    }

    static void SpellKeys((Key key, int spell)[] map, ref int held, ref int pressed)
    {
        foreach (var (key, spell) in map) FightButton(Real((int)key), 1 << spell, ref held, ref pressed);
    }

    static void SpellMouse(ref int held, ref int pressed)
    {
        FightButton(Real(LeftButton), 1, ref held, ref pressed);
        FightButton(Real(RightButton), 2, ref held, ref pressed);
    }

    static void SpellButtons(int who, ref int held, ref int pressed)
    {
        var pad = Pad(who);
        if (pad == null) return;
        FightButton(pad.rightTrigger, 1, ref held, ref pressed);
        FightButton(pad.leftTrigger, 1 << 1, ref held, ref pressed);
        FightButton(pad.rightShoulder, 1 << 2, ref held, ref pressed);
        FightButton(pad.leftShoulder, 1 << 3, ref held, ref pressed);
        FightButton(pad.buttonWest, 1 << 4, ref held, ref pressed);
        FightButton(pad.buttonNorth, 1 << 5, ref held, ref pressed);
        FightButton(pad.buttonEast, 1 << 6, ref held, ref pressed);
        FightButton(pad.buttonSouth, 1 << 7, ref held, ref pressed);
    }

    static void FightButton(ButtonControl b, int bit, ref int held, ref int pressed)
    {
        if (b == null) return;
        if (b.isPressed) held |= bit;
        if (b.wasPressedThisFrame) pressed |= bit;
    }

    static void FightButtons(int who, ref int held, ref int pressed)
    {
        var pad = Pad(who);
        if (pad == null) return;
        FightButton(pad.dpad.up, FightPad.U, ref held, ref pressed);
        FightButton(pad.dpad.down, FightPad.D, ref held, ref pressed);
        FightButton(pad.dpad.left, FightPad.L, ref held, ref pressed);
        FightButton(pad.dpad.right, FightPad.R, ref held, ref pressed);
        FightButton(pad.buttonWest, FightPad.Light, ref held, ref pressed);
        FightButton(pad.buttonNorth, FightPad.Heavy, ref held, ref pressed);
        FightButton(pad.rightShoulder, FightPad.Heavy, ref held, ref pressed);
        FightButton(pad.buttonEast, TriggerSpecial ? FightPad.Dash : FightPad.Special, ref held, ref pressed);
        FightButton(pad.buttonSouth, FightPad.Throw, ref held, ref pressed);
        FightButton(pad.leftShoulder, FightPad.Throw, ref held, ref pressed);
        int flick = ForceStick ? Flick(pad.rightStick.ReadValue()) : 0;
        held |= flick;
        if (flick == 0) FightButton(pad.rightTrigger, TriggerSpecial ? FightPad.Special : FightPad.Dash, ref held, ref pressed); // a flick is the same with or without it
        FightButton(pad.leftTrigger, FightPad.Weave, ref held, ref pressed);
        FightStick(pad.leftStick.ReadValue(), ref held);
    }

    /// <summary>The one way the right stick is pushed furthest, if it's far enough.</summary>
    static int Flick(Vector2 s)
    {
        float x = Mathf.Abs(s.x), y = Mathf.Abs(s.y);
        if (Mathf.Max(x, y) < 0.55f) return 0;
        return (x > y ? s.x > 0f ? FightPad.R : FightPad.L : s.y > 0f ? FightPad.U : FightPad.D) << FightPad.AimBy;
    }

    public static bool KeyHeld(int keySet, int button) => IsDown((int)Keys[keySet, button]);
    public static bool KeyPressed(int keySet, int button) => WentDown((int)Keys[keySet, button]);

    public static bool EscapePressed()
    {
        var kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
    }

    static bool PadSwapPressed()
    {
        foreach (var pad in Gamepad.all) if (pad.buttonNorth.wasPressedThisFrame) return true;
        return false;
    }

    static bool PadViewPressed()
    {
        foreach (var pad in Gamepad.all) if (pad.rightStickButton.wasPressedThisFrame) return true;
        return false;
    }
    static bool PadInfoPressed(int who) { var pad = Pad(who); return pad != null && pad.buttonNorth.wasPressedThisFrame; }

    /// <summary>Esc, or Start on any gamepad.</summary>
    public static bool PausePressed()
    {
        foreach (var pad in Gamepad.all) if (pad.startButton.wasPressedThisFrame) return true;
        return EscapePressed();
    }

    static bool FpsKeyHeld(Key[] keys)
    {
        foreach (var k in keys) if (IsDown((int)k)) return true;
        return false;
    }

    static bool FpsKeyPressed(Key[] keys)
    {
        foreach (var k in keys) if (WentDown((int)k)) return true;
        return false;
    }

    /// <summary>At some time in this frame, however short.</summary>
    static bool FpsKeyDown(Key[] keys) => FpsKeyHeld(keys) || FpsKeyPressed(keys);

    static Vector2 LookKeys()
    {
        float x = (FpsKeyHeld(CubeRight1) ? 1f : 0f) - (FpsKeyHeld(CubeLeft1) ? 1f : 0f);
        float y = (FpsKeyHeld(CubeUp1) ? 1f : 0f) - (FpsKeyHeld(CubeDown1) ? 1f : 0f);
        return new Vector2(x, y);
    }

    static Vector2 MouseDelta() => Mouse.current != null && Cursor.lockState == CursorLockMode.Locked ? Mouse.current.delta.ReadValue() : Vector2.zero;
    /// <summary>In pixels, in this frame, whether or not it's locked.</summary>
    static float MouseMoved() => Mouse.current != null ? Mouse.current.delta.ReadValue().magnitude : 0f;
    static bool MouseHeld() => IsDown(LeftButton);
    static bool AimMouseHeld() => IsDown(RightButton);
    static bool CancelMousePressed() => WentDown(RightButton);
    static bool SwingMousePressed() => WentDown(LeftButton);
    static bool GrabMouseHeld() => IsDown(MiddleButton);
    static bool GrabMousePressed() => WentDown(MiddleButton);
    static float Wheel() => Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1f, 1f) : 0f; // one notch is 1 or 120, by version

    static bool MouseState(out Vector2 pixel, out bool down, out bool up)
    {
        var m = Mouse.current;
        pixel = m != null ? m.position.ReadValue() : Vector2.zero;
        down = m != null && WentDown(LeftButton);
        up = m != null && (Real(LeftButton)?.wasReleasedThisFrame ?? false);
        return m != null;
    }

    /// <summary>
    /// Gamepad for a player. Solo machine (-1): the first gamepad. Local split-screen: with two pads,
    /// one each; with one pad, it belongs to Player 2 (Player 1 has the mouse).
    /// </summary>
    static Gamepad Pad(int who)
    {
        var pads = Gamepad.all;
        if (who == -1) return pads.Count > 0 ? pads[0] : null;
        if (pads.Count >= 2) return pads[who];
        return who == 1 && pads.Count == 1 ? pads[0] : null;
    }

    /// <summary>Anything on it is pressed, or a stick is well away from the middle.</summary>
    static bool PadBusy(int who)
    {
        var p = Pad(who);
        if (p == null) return false;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        return p.leftStick.ReadValue().sqrMagnitude > 0.16f || p.rightStick.ReadValue().sqrMagnitude > 0.16f || p.dpad.ReadValue() != Vector2.zero
            || On(p.buttonSouth) || On(p.buttonEast) || On(p.buttonWest) || On(p.buttonNorth) || On(p.leftShoulder) || On(p.rightShoulder)
            || On(p.leftTrigger) || On(p.rightTrigger) || On(p.leftStickButton) || On(p.rightStickButton) || On(p.startButton) || On(p.selectButton);
    }

    static bool PadHeld(int who, int button)
    {
        var pad = Pad(who);
        if (pad == null) return false;
        var s = pad.leftStick.ReadValue();
        switch (button)
        {
            case Up: return pad.dpad.up.isPressed || s.y > 0.5f;
            case Down: return pad.dpad.down.isPressed || s.y < -0.5f;
            case Left: return pad.dpad.left.isPressed || s.x < -0.5f;
            case Right: return pad.dpad.right.isPressed || s.x > 0.5f;
            default: return pad.buttonSouth.isPressed;
        }
    }

    static bool PadPressed(int who, int button)
    {
        var pad = Pad(who);
        if (pad == null) return false;
        switch (button)
        {
            case Up: return pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
            case Down: return pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
            case Left: return pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
            case Right: return pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
            default: return pad.buttonSouth.wasPressedThisFrame;
        }
    }

    static Vector2 PadMove(int who) { var p = Pad(who); return p != null ? p.leftStick.ReadValue() : Vector2.zero; }
    static Vector2 PadLook(int who) { var p = Pad(who); return p != null ? p.rightStick.ReadValue() : Vector2.zero; }
    static bool PadFire(int who) { var p = Pad(who); return p != null && (p.rightTrigger.isPressed || p.rightShoulder.isPressed); }
    static bool PadJump(int who) { var p = Pad(who); return p != null && p.buttonSouth.wasPressedThisFrame; }
    static bool PadReload(int who) { var p = Pad(who); return p != null && p.buttonWest.isPressed; }
    static bool PadAim(int who) { var p = Pad(who); return p != null && (p.leftTrigger.isPressed || p.leftShoulder.isPressed); }
    static bool PadCrouch(int who) { var p = Pad(who); return p != null && p.buttonEast.isPressed; }
    static bool PadSprint(int who) { var p = Pad(who); return p != null && p.leftStickButton.isPressed; }
    static bool PadExtra(int who) { var p = Pad(who); return p != null && p.buttonNorth.isPressed; }
    static bool PadQuiet(int who) { var p = Pad(who); return p != null && p.leftStickButton.wasPressedThisFrame; }

    static DriveInput PadDrive(int who)
    {
        var p = Pad(who);
        if (p == null) return default;
        float x = Mathf.Clamp(p.leftStick.ReadValue().x + p.dpad.ReadValue().x, -1f, 1f), flick = p.rightStick.ReadValue().x;
        return new DriveInput
        {
            Steer = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.5f), // softer near the centre
            Gas = p.rightTrigger.ReadValue(),
            Brake = p.leftTrigger.ReadValue(),
            Drift = (DriftLeft ? p.leftShoulder : p.rightShoulder).isPressed || p.buttonEast.isPressed,
            Boost = p.buttonSouth.isPressed || (DriftLeft ? p.rightShoulder : p.leftShoulder).isPressed,
            Item = p.buttonWest.isPressed,
            Phase = p.buttonNorth.isPressed,
            Scroll = flick > 0.5f ? 1 : flick < -0.5f ? -1 : 0,
        };
    }

    static SkateInput PadSkate(int who)
    {
        var p = Pad(who);
        if (p == null) return default;
        return new SkateInput
        {
            Steer = Mathf.Clamp(p.leftStick.ReadValue().x + p.dpad.ReadValue().x, -1f, 1f),
            Left = p.leftTrigger.wasPressedThisFrame || p.leftShoulder.wasPressedThisFrame,
            Right = p.rightTrigger.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame,
        };
    }

    static GearInput PadGears(int who)
    {
        var p = Pad(who);
        if (p == null) return default;
        float lever = p.leftStick.ReadValue().y + p.dpad.ReadValue().y;
        return new GearInput { Gas = p.rightTrigger.ReadValue() > 0.35f || p.buttonSouth.isPressed || p.buttonSouth.wasPressedThisFrame, Up = lever > 0.45f, Down = lever < -0.45f };
    }

    static void PadHand(int who, ref HandInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        var stick = p.leftStick.ReadValue();
        input.Nudge += stick * stick.magnitude + p.dpad.ReadValue() * 0.4f; // softer near the centre
        input.Pan += p.rightStick.ReadValue();
        input.Zoom += (p.rightTrigger.ReadValue() - p.leftTrigger.ReadValue()) * 8f * Time.unscaledDeltaTime;
        input.Hold |= p.buttonSouth.isPressed;
        input.Cancel |= p.buttonEast.wasPressedThisFrame;
        input.Weapon |= p.buttonWest.wasPressedThisFrame;
        input.View |= p.buttonNorth.wasPressedThisFrame;
        input.Step += (p.rightShoulder.wasPressedThisFrame ? 1 : 0) - (p.leftShoulder.wasPressedThisFrame ? 1 : 0);
    }

    static void PadStaff(int who, ref StaffInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Left |= p.leftTrigger.wasPressedThisFrame;
        input.Right |= p.rightTrigger.wasPressedThisFrame;
        input.BlockLeft |= p.leftShoulder.isPressed;
        input.BlockRight |= p.rightShoulder.isPressed;
    }

    static readonly bool[] stickDash = new bool[3];

    static void PadNinja(int who, ref NinjaInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        // Pressing the stick and pushing it at the same time gets tiring: once is enough, until it's let go.
        ref bool dash = ref stickDash[who + 1];
        dash = (dash || p.leftStickButton.wasPressedThisFrame) && p.leftStick.ReadValue().sqrMagnitude > 0.16f;
        input.Dash |= dash;
        input.Jump |= p.buttonSouth.wasPressedThisFrame;
        input.JumpHeld |= p.buttonSouth.isPressed;
        input.Light |= p.rightShoulder.wasPressedThisFrame;
        input.Heavy |= p.rightTrigger.wasPressedThisFrame;
        input.Guard |= p.leftTrigger.isPressed;
        input.Ability |= p.leftShoulder.wasPressedThisFrame;
        input.AbilityHeld |= p.leftShoulder.isPressed;
        input.First |= p.buttonWest.wasPressedThisFrame;
        input.Second |= p.buttonNorth.wasPressedThisFrame;
        input.Use |= p.rightStickButton.wasPressedThisFrame || p.dpad.up.wasPressedThisFrame;
        input.Duck |= p.buttonEast.wasPressedThisFrame;
        input.Sneak |= p.buttonEast.isPressed;
    }

    static void PadSword(int who, ref SwordInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        input.Shield |= p.leftTrigger.isPressed || p.leftShoulder.isPressed;
        input.Lunge |= p.rightTrigger.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.buttonSouth.wasPressedThisFrame;
    }

    static void PadFists(int who, ref FistInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        bool both = On(p.rightStickButton), left = On(p.buttonWest) || both, right = On(p.buttonEast) || both, high = On(p.buttonNorth), low = On(p.buttonSouth);
        bool fake = p.rightTrigger.isPressed || p.rightShoulder.isPressed, test = p.leftTrigger.isPressed || p.leftShoulder.isPressed;
        input.Left |= left; input.Right |= right; input.High |= high; input.Low |= low; input.Fake |= fake; input.Test |= test;
    }

    static void PadBike(int who, ref BikeInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Jump |= On(p.buttonSouth); input.Pedal |= On(p.rightTrigger); input.Hop |= On(p.rightShoulder);
        input.Bars |= On(p.buttonWest); input.Whip |= On(p.buttonNorth); input.Super |= On(p.buttonEast);
    }

    static void PadCube(int who, ref CubeInput input)
    {
        var p = Pad(who);
        if (p == null) return;
        var stick = p.leftStick.ReadValue();
        input.Nudge += stick * stick.magnitude; // softer near the centre
        input.Press |= p.buttonSouth.wasPressedThisFrame;
        input.Hold |= p.buttonSouth.isPressed;
        input.Spin += (p.rightShoulder.wasPressedThisFrame ? 1 : 0) - (p.leftShoulder.wasPressedThisFrame ? 1 : 0);
        input.TurnX += (p.dpad.right.wasPressedThisFrame ? 1 : 0) - (p.dpad.left.wasPressedThisFrame ? 1 : 0);
        input.TurnY += (p.dpad.up.wasPressedThisFrame ? 1 : 0) - (p.dpad.down.wasPressedThisFrame ? 1 : 0);
        input.Act |= p.buttonNorth.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame;
    }
#else
    static readonly KeyCode[,] Keys =
    {
        { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space },
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return },
    };
    static readonly KeyCode[] FpsFire0 = { KeyCode.F }, FpsJump0 = { KeyCode.Space };
    static readonly KeyCode[] FpsFire1 = { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.RightControl }, FpsJump1 = { KeyCode.RightShift, KeyCode.Keypad0 };
    static readonly KeyCode[] FpsReload0 = { KeyCode.R }, FpsReload1 = { KeyCode.U, KeyCode.KeypadPeriod };
    static readonly KeyCode[] FpsAim0 = { KeyCode.E }, FpsAim1 = { KeyCode.O, KeyCode.KeypadPlus };
    static readonly KeyCode[] FpsCrouch0 = { KeyCode.C, KeyCode.LeftControl }, FpsCrouch1 = { KeyCode.H, KeyCode.Keypad1 };
    static readonly KeyCode[] FpsSprint0 = { KeyCode.LeftShift }, FpsExtra0 = { KeyCode.Q }, FpsExtra1 = { KeyCode.P, KeyCode.KeypadMinus };
    static readonly KeyCode[] DriveBoost0 = { KeyCode.LeftShift }, DriveBoost1 = { KeyCode.RightShift, KeyCode.Keypad0 }, Music = { KeyCode.M }, DenView = { KeyCode.V }, DenEmote0 = { KeyCode.T };
    static readonly KeyCode[] DevOpen = { KeyCode.F2 }, DevShift = { KeyCode.LeftShift, KeyCode.RightShift }, DevCtrl = { KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftCommand, KeyCode.RightCommand }, DevAlt = { KeyCode.LeftAlt, KeyCode.RightAlt }, DevDelete = { KeyCode.Delete, KeyCode.Backspace }, DevCopy = { KeyCode.C },
        DevUndo = { KeyCode.Z }, DevRedo = { KeyCode.Y }, DevSnap = { KeyCode.G };
    static readonly KeyCode[][] DevFly = { new[] { KeyCode.D }, new[] { KeyCode.A }, new[] { KeyCode.E }, new[] { KeyCode.Q }, new[] { KeyCode.W }, new[] { KeyCode.S } }, DevNudge = { new[] { KeyCode.RightArrow }, new[] { KeyCode.LeftArrow }, new[] { KeyCode.UpArrow }, new[] { KeyCode.DownArrow } };
    static readonly KeyCode[] DriveItem0 = { KeyCode.E }, DriveItem1 = { KeyCode.RightControl, KeyCode.Slash, KeyCode.KeypadPeriod };
    static readonly KeyCode[] DriveScroll0 = { KeyCode.Q }, DriveScroll1 = { KeyCode.Comma, KeyCode.Keypad2 };
    static readonly KeyCode[] DrivePhase0 = { KeyCode.F }, DrivePhase1 = { KeyCode.Period, KeyCode.Keypad1 };
    static readonly KeyCode[] SkateLeft0 = { KeyCode.F }, SkateRight0 = { KeyCode.G }, SkateLeft1 = { KeyCode.Comma }, SkateRight1 = { KeyCode.Period };
    static readonly KeyCode[] GearsGas0 = { KeyCode.Space }, GearsGas1 = { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.RightControl, KeyCode.Keypad0 };
    static readonly KeyCode[] HandBack0 = { KeyCode.Q }, HandNext0 = { KeyCode.E }, HandWeapon0 = { KeyCode.F, KeyCode.Tab };
    static readonly KeyCode[] HandHold1 = { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.RightControl }, HandCancel1 = { KeyCode.RightShift, KeyCode.Keypad0 };
    static readonly KeyCode[] HandBack1 = { KeyCode.Comma, KeyCode.Keypad7 }, HandNext1 = { KeyCode.Period, KeyCode.Keypad9 }, HandWeapon1 = { KeyCode.Slash, KeyCode.KeypadPeriod };
    static readonly KeyCode[] StaffLeft0 = { KeyCode.Z }, StaffRight0 = { KeyCode.C }, StaffLeft1 = { KeyCode.Comma, KeyCode.Keypad1 }, StaffRight1 = { KeyCode.Period, KeyCode.Keypad3 };
    static readonly KeyCode[] StaffBlockLeft0 = { KeyCode.Q }, StaffBlockRight0 = { KeyCode.E }, StaffBlockLeft1 = { KeyCode.K, KeyCode.Keypad4 }, StaffBlockRight1 = { KeyCode.L, KeyCode.Keypad6 };
    static readonly KeyCode[] NinjaFirst0 = { KeyCode.R, KeyCode.Alpha1 }, NinjaSecond0 = { KeyCode.F, KeyCode.Alpha2 }, NinjaUse0 = { KeyCode.X };
    static readonly KeyCode[] NinjaHeavy1 = { KeyCode.O, KeyCode.KeypadPlus }, NinjaGuard1 = { KeyCode.U, KeyCode.KeypadMinus }, NinjaAbility1 = { KeyCode.H, KeyCode.KeypadPeriod };
    static readonly KeyCode[] NinjaFirst1 = { KeyCode.Y, KeyCode.Keypad7 }, NinjaSecond1 = { KeyCode.P, KeyCode.Keypad9 }, NinjaUse1 = { KeyCode.N, KeyCode.Keypad3 }, NinjaDash1 = { KeyCode.Period, KeyCode.Keypad2 }, NinjaSneak1 = { KeyCode.Comma, KeyCode.Keypad1 };
    static readonly KeyCode[] FistLeft0 = { KeyCode.F }, FistRight0 = { KeyCode.H }, FistHigh0 = { KeyCode.T }, FistLow0 = { KeyCode.G };
    static readonly KeyCode[] BikeBars0 = { KeyCode.F }, BikeWhip0 = { KeyCode.G }, BikeSuper0 = { KeyCode.H }, BikeBars1 = { KeyCode.J, KeyCode.Keypad1 }, BikeWhip1 = { KeyCode.K, KeyCode.Keypad2 }, BikeSuper1 = { KeyCode.L, KeyCode.Keypad3 };
    static readonly KeyCode[] BikePedal0 = { KeyCode.LeftShift }, BikeHop0 = { KeyCode.E }, BikePedal1 = { KeyCode.Period, KeyCode.Keypad5 }, BikeHop1 = { KeyCode.Slash, KeyCode.Keypad6 };
    static readonly KeyCode[] CubeUp1 = { KeyCode.I, KeyCode.Keypad8 }, CubeDown1 = { KeyCode.K, KeyCode.Keypad5 }, CubeLeft1 = { KeyCode.J, KeyCode.Keypad4 }, CubeRight1 = { KeyCode.L, KeyCode.Keypad6 };
    static readonly KeyCode[][] Digits =
    {
        new[] { KeyCode.Alpha0 }, new[] { KeyCode.Alpha1 }, new[] { KeyCode.Alpha2 }, new[] { KeyCode.Alpha3 }, new[] { KeyCode.Alpha4 },
        new[] { KeyCode.Alpha5 }, new[] { KeyCode.Alpha6 }, new[] { KeyCode.Alpha7 }, new[] { KeyCode.Alpha8 }, new[] { KeyCode.Alpha9 },
        new[] { KeyCode.Z }, new[] { KeyCode.X }, new[] { KeyCode.C }, new[] { KeyCode.V }, new[] { KeyCode.B },
    };
    static readonly (KeyCode key, int bit)[] Fight0 =
    {
        (KeyCode.W, FightPad.U), (KeyCode.S, FightPad.D), (KeyCode.A, FightPad.L), (KeyCode.D, FightPad.R),
        (KeyCode.F, FightPad.Light), (KeyCode.G, FightPad.Heavy), (KeyCode.H, FightPad.Special), (KeyCode.T, FightPad.Throw),
        (KeyCode.LeftShift, FightPad.Dash), (KeyCode.Space, FightPad.Dash), (KeyCode.Q, FightPad.Weave),
    };
    static readonly (KeyCode key, int bit)[] Fight1 =
    {
        (KeyCode.UpArrow, FightPad.U), (KeyCode.DownArrow, FightPad.D), (KeyCode.LeftArrow, FightPad.L), (KeyCode.RightArrow, FightPad.R),
        (KeyCode.Comma, FightPad.Light), (KeyCode.Period, FightPad.Heavy), (KeyCode.Slash, FightPad.Special), (KeyCode.Semicolon, FightPad.Throw), (KeyCode.Return, FightPad.Light),
        (KeyCode.Keypad1, FightPad.Light), (KeyCode.Keypad2, FightPad.Heavy), (KeyCode.Keypad3, FightPad.Special), (KeyCode.Keypad5, FightPad.Throw),
        (KeyCode.RightShift, FightPad.Dash), (KeyCode.Keypad0, FightPad.Dash), (KeyCode.RightControl, FightPad.Weave), (KeyCode.Keypad4, FightPad.Weave),
    };
    static readonly (KeyCode key, int spell)[] Spells0 =
    {
        (KeyCode.E, 2), (KeyCode.Q, 3), (KeyCode.R, 4), (KeyCode.F, 5), (KeyCode.C, 6), (KeyCode.Space, 7), (KeyCode.LeftShift, 7),
    };
    static readonly (KeyCode key, int spell)[] Spells1 =
    {
        (KeyCode.Return, 0), (KeyCode.KeypadEnter, 0), (KeyCode.RightControl, 0), (KeyCode.O, 1), (KeyCode.U, 2), (KeyCode.H, 3), (KeyCode.P, 4), (KeyCode.Y, 5), (KeyCode.N, 6),
        (KeyCode.RightShift, 7), (KeyCode.Keypad0, 7),
    };
    // For fights in the air, see Flying.
    static readonly (KeyCode key, int bit)[] Sky0 =
    {
        (KeyCode.W, FightPad.U), (KeyCode.S, FightPad.D), (KeyCode.A, FightPad.L), (KeyCode.D, FightPad.R), (KeyCode.Space, FightPad.Rise), (KeyCode.LeftControl, FightPad.Sink), (KeyCode.C, FightPad.Sink),
        (KeyCode.G, FightPad.Light), (KeyCode.H, FightPad.Special), (KeyCode.Q, FightPad.Sense), (KeyCode.E, FightPad.Weave), (KeyCode.F, FightPad.Dash), (KeyCode.LeftShift, FightPad.Throw), (KeyCode.Z, FightPad.Change), (KeyCode.R, FightPad.Revenge),
        (KeyCode.V, FightPad.Light | FightPad.Dash), (KeyCode.Alpha3, FightPad.Throw | FightPad.Special), (KeyCode.Alpha4, FightPad.Throw | FightPad.Special), (KeyCode.Alpha5, FightPad.Throw | FightPad.Sense),
    };
    static readonly (KeyCode key, int bit)[] Sky1 =
    {
        (KeyCode.UpArrow, FightPad.U), (KeyCode.DownArrow, FightPad.D), (KeyCode.LeftArrow, FightPad.L), (KeyCode.RightArrow, FightPad.R), (KeyCode.Return, FightPad.Rise), (KeyCode.Quote, FightPad.Sink),
        (KeyCode.Comma, FightPad.Light), (KeyCode.Period, FightPad.Special), (KeyCode.Slash, FightPad.Sense), (KeyCode.RightControl, FightPad.Weave), (KeyCode.RightShift, FightPad.Dash), (KeyCode.Semicolon, FightPad.Throw), (KeyCode.O, FightPad.Change), (KeyCode.P, FightPad.Revenge),
        (KeyCode.Keypad9, FightPad.Rise), (KeyCode.Keypad6, FightPad.Sink), (KeyCode.Keypad1, FightPad.Light), (KeyCode.Keypad2, FightPad.Special), (KeyCode.Keypad3, FightPad.Sense), (KeyCode.Keypad4, FightPad.Weave), (KeyCode.Keypad0, FightPad.Dash), (KeyCode.Keypad5, FightPad.Throw), (KeyCode.Keypad7, FightPad.Change), (KeyCode.Keypad8, FightPad.Revenge),
    };
    static readonly (KeyCode key, int bit)[] SkySolo = { (KeyCode.J, FightPad.Light), (KeyCode.K, FightPad.Special), (KeyCode.L, FightPad.Sense), (KeyCode.I, FightPad.Throw) };
    static readonly (KeyCode key, int bit)[] FightSolo =
    {
        (KeyCode.J, FightPad.Light), (KeyCode.K, FightPad.Heavy), (KeyCode.L, FightPad.Special), (KeyCode.I, FightPad.Throw),
    };

    // By these it's seen who is at the keys: see Notice. H and B are either's, so they tell nothing.
    static readonly KeyCode[] Own0 =
    {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Q, KeyCode.E, KeyCode.R, KeyCode.T, KeyCode.F, KeyCode.G, KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V, KeyCode.Space, KeyCode.Tab, KeyCode.LeftShift, KeyCode.LeftControl,
        KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
    };
    static readonly KeyCode[] Own1 =
    {
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return, KeyCode.RightShift, KeyCode.RightControl, KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.Y, KeyCode.U, KeyCode.O, KeyCode.P, KeyCode.N, KeyCode.Comma, KeyCode.Period, KeyCode.Slash, KeyCode.Semicolon, KeyCode.Quote,
        KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9, KeyCode.KeypadEnter, KeyCode.KeypadPlus, KeyCode.KeypadMinus, KeyCode.KeypadPeriod,
    };

    const int LeftButton = (int)KeyCode.Mouse0, RightButton = (int)KeyCode.Mouse1, MiddleButton = (int)KeyCode.Mouse2;

    /// <summary>The KeyCode of a key by its name in Keymap.</summary>
    static int CodeOf(string name)
    {
        char c = name[0];
        if (name.Length == 1 && c >= 'A' && c <= 'Z') return (int)KeyCode.A + (c - 'A');
        if (name.Length == 1 && c >= '0' && c <= '9') return (int)KeyCode.Alpha0 + (c - '0');
        switch (name)
        {
            case "Space": return (int)KeyCode.Space;
            case "Enter": return (int)KeyCode.Return;
            case "Tab": return (int)KeyCode.Tab;
            case "Backspace": return (int)KeyCode.Backspace;
            case "Caps": return (int)KeyCode.CapsLock;
            case "Left Shift": return (int)KeyCode.LeftShift;
            case "Right Shift": return (int)KeyCode.RightShift;
            case "Left Ctrl": return (int)KeyCode.LeftControl;
            case "Right Ctrl": return (int)KeyCode.RightControl;
            case "Left Alt": return (int)KeyCode.LeftAlt;
            case "Right Alt": return (int)KeyCode.RightAlt;
            case "Up": return (int)KeyCode.UpArrow;
            case "Left": return (int)KeyCode.LeftArrow;
            case "Down": return (int)KeyCode.DownArrow;
            case "Right": return (int)KeyCode.RightArrow;
            case "`": return (int)KeyCode.BackQuote;
            case "-": return (int)KeyCode.Minus;
            case "=": return (int)KeyCode.Equals;
            case "[": return (int)KeyCode.LeftBracket;
            case "]": return (int)KeyCode.RightBracket;
            case "\\": return (int)KeyCode.Backslash;
            case ";": return (int)KeyCode.Semicolon;
            case "'": return (int)KeyCode.Quote;
            case ",": return (int)KeyCode.Comma;
            case ".": return (int)KeyCode.Period;
            case "/": return (int)KeyCode.Slash;
            case "Click": return LeftButton;
            case "Right click": return RightButton;
            case "Middle click": return MiddleButton;
            case "Mouse 4": return (int)KeyCode.Mouse3;
            case "Mouse 5": return (int)KeyCode.Mouse4;
            default: return 0;
        }
    }

    static bool RawPressed(int code) => Input.GetKeyDown((KeyCode)code);
    static bool RawAnyPressed() => Input.anyKeyDown;
    static bool RawAnyHeld() => Input.anyKey;

    // What does its work now: every key and mouse button a game reads goes through here.
    static bool IsDown(int code) => Input.GetKey((KeyCode)Stands(code));
    static bool WentDown(int code) => Input.GetKeyDown((KeyCode)Stands(code));

    static void FightKeys((KeyCode key, int bit)[] map, ref int held, ref int pressed)
    {
        foreach (var (key, bit) in map)
        {
            if (IsDown((int)key)) held |= bit;
            if (WentDown((int)key)) pressed |= bit;
        }
    }

    static void SkyMouse(ref int held, ref int pressed)
    {
        for (int b = 0; b < 2; b++)
        {
            int bit = b == 0 ? FightPad.Light : FightPad.Special;
            if (IsDown(LeftButton + b)) held |= bit;
            if (WentDown(LeftButton + b)) pressed |= bit;
        }
    }

    static void FightButtons(int who, ref int held, ref int pressed) { }
    static void SkyButtons(int who, ref int held, ref int pressed) { }

    static void SpellKeys((KeyCode key, int spell)[] map, ref int held, ref int pressed)
    {
        foreach (var (key, spell) in map)
        {
            if (IsDown((int)key)) held |= 1 << spell;
            if (WentDown((int)key)) pressed |= 1 << spell;
        }
    }

    static void SpellMouse(ref int held, ref int pressed)
    {
        for (int b = 0; b < 2; b++)
        {
            if (IsDown(LeftButton + b)) held |= 1 << b;
            if (WentDown(LeftButton + b)) pressed |= 1 << b;
        }
    }

    static void SpellButtons(int who, ref int held, ref int pressed) { }

    public static bool KeyHeld(int keySet, int button) => IsDown((int)Keys[keySet, button]);
    public static bool KeyPressed(int keySet, int button) => WentDown((int)Keys[keySet, button]);
    public static bool EscapePressed() => Input.GetKeyDown(KeyCode.Escape);
    public static bool PausePressed() => EscapePressed();
    static bool PadSwapPressed() => false;
    static bool PadViewPressed() => false;
    static bool PadInfoPressed(int who) => false;

    static bool FpsKeyHeld(KeyCode[] keys) { foreach (var k in keys) if (IsDown((int)k)) return true; return false; }
    static bool FpsKeyPressed(KeyCode[] keys) { foreach (var k in keys) if (WentDown((int)k)) return true; return false; }
    static bool FpsKeyDown(KeyCode[] keys) => FpsKeyHeld(keys) || FpsKeyPressed(keys);

    static Vector2 LookKeys()
    {
        float x = (FpsKeyHeld(CubeRight1) ? 1f : 0f) - (FpsKeyHeld(CubeLeft1) ? 1f : 0f);
        float y = (FpsKeyHeld(CubeUp1) ? 1f : 0f) - (FpsKeyHeld(CubeDown1) ? 1f : 0f);
        return new Vector2(x, y);
    }

    // Legacy "Mouse X/Y" axes are already scaled (~0.1 per pixel), so convert back to pixels.
    static Vector2 MouseDelta() => Cursor.lockState == CursorLockMode.Locked ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f : Vector2.zero;
    /// <summary>In pixels, in this frame, whether or not it's locked.</summary>
    static float MouseMoved() => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")).magnitude * 10f;
    static bool MouseHeld() => IsDown(LeftButton);
    static bool AimMouseHeld() => IsDown(RightButton);
    static bool CancelMousePressed() => WentDown(RightButton);
    static bool SwingMousePressed() => WentDown(LeftButton);
    static bool GrabMouseHeld() => IsDown(MiddleButton);
    static bool GrabMousePressed() => WentDown(MiddleButton);
    static float Wheel() => Mathf.Clamp(Input.mouseScrollDelta.y, -1f, 1f);

    static bool MouseState(out Vector2 pixel, out bool down, out bool up)
    {
        pixel = Input.mousePosition;
        down = WentDown(LeftButton);
        up = Input.GetKeyUp((KeyCode)Stands(LeftButton));
        return Input.mousePresent;
    }

    static bool PadBusy(int who) => false;
    static bool PadHeld(int who, int button) => false;
    static bool PadPressed(int who, int button) => false;
    static Vector2 PadMove(int who) => Vector2.zero;
    static Vector2 PadLook(int who) => Vector2.zero;
    static bool PadFire(int who) => false;
    static bool PadJump(int who) => false;
    static bool PadReload(int who) => false;
    static bool PadAim(int who) => false;
    static bool PadCrouch(int who) => false;
    static bool PadSprint(int who) => false;
    static bool PadExtra(int who) => false;
    static bool PadQuiet(int who) => false;
    static DriveInput PadDrive(int who) => default;
    static SkateInput PadSkate(int who) => default;
    static GearInput PadGears(int who) => default;
    static void PadHand(int who, ref HandInput input) { }
    static void PadStaff(int who, ref StaffInput input) { }
    static void PadNinja(int who, ref NinjaInput input) { }
    static void PadSword(int who, ref SwordInput input) { }
    static void PadCube(int who, ref CubeInput input) { }
    static void PadFists(int who, ref FistInput input) { }
    static void PadBike(int who, ref BikeInput input) { }
#endif
}

/// <summary>
/// Virtual input for the computer-controlled Player 2. Each frame GameManager asks the current
/// scenario's BotThink() for a button mask (and BotFps() for first-person scenarios).
/// </summary>
public static class Bot
{
    public static bool Active;
    /// <summary>0 = easy, 1 = hard. Scenarios use it to scale reaction, aim and aggression.</summary>
    public static float Skill = 0.5f;
    /// <summary>The bot's first-person input this frame.</summary>
    public static FpsInput Fps;

    static int mask, prev;

    public static void Set(int newMask) { prev = mask; mask = newMask; }
    public static void Clear() { prev = mask = 0; Fps = default; }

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

    /// <summary>For something rolled every frame: chance is how likely it is in a sixtieth of a second, whatever the frame rate.</summary>
    public static bool Chance(float chance) => Random.value < 1f - Mathf.Pow(1f - chance, Time.deltaTime * 60f);

    /// <summary>Lerp from an easy value to a hard value by Skill.</summary>
    public static float BySkill(float easy, float hard) => Mathf.Lerp(easy, hard, Skill);
}
