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
    /// <summary>Held: duck, like Crouch, but on one key only (C): Left Ctrl does nothing unless a player moves it there.</summary>
    public bool Duck;
    /// <summary>Held: run. On a gamepad it shares its button with the jump, so a game can use only one of the two.</summary>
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

/// <summary>The pool table in the living room's garage.</summary>
public struct CueInput
{
    /// <summary>How far the cue turns this frame, in radians: to the right on the screen. And how far the camera goes up.</summary>
    public float Turn, Tilt;
    /// <summary>Moves the cue ball while it's in hand. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Draws the cue back while it's held, and shoots when it's let go. Without the mouse, and the mouse's own button.</summary>
    public bool Draw, Hold;
    /// <summary>Pressed this frame: what draws it back, and the mouse's button.</summary>
    public bool Press, Click;
    /// <summary>Held: the tip goes elsewhere on the ball instead, by Tip.</summary>
    public bool Spins;
    public Vector2 Tip;
    /// <summary>Pressed this frame: not that shot after all.</summary>
    public bool Drop;
    /// <summary>Where the mouse is (same units as Controls.Pointer), if there's a cursor.</summary>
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
    /// <summary>The d-pad, pressed this frame: 1 to the right, -1 to the left. Only for a game that asks LocalHand() for it.</summary>
    public int Cross;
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

/// <summary>A child on the moon, and at the controls of a lander. See Controls.LocalMoon.</summary>
public struct MoonInput
{
    /// <summary>Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Degrees this frame.</summary>
    public Vector2 Look;
    /// <summary>Held down.</summary>
    public bool Burn, Gentle, Use, Drop;
}

/// <summary>A football that would rather not be kicked. See Controls.LocalBall.</summary>
public struct BallInput
{
    /// <summary>Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Held down.</summary>
    public bool Dash;
}

/// <summary>A burglar, seen from above. See Controls.LocalThief.</summary>
public struct ThiefInput
{
    /// <summary>Length ≤ 1. Aim: the same on a gamepad's right stick, which moves a spot over the house.</summary>
    public Vector2 Move, Aim;
    /// <summary>Held down.</summary>
    public bool Run, Take, Shove, Throw, Phone, Light, Tip, Poke;
    /// <summary>Where the mouse is (same units as Controls.Pointer), if there is one.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
}

/// <summary>Somebody with a bag that four things fit in. See Controls.LocalShopper.</summary>
public struct ShopperInput
{
    /// <summary>Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Held down.</summary>
    public bool Do, Shove, One, Two, Three, Four;
}

/// <summary>Somebody who swings on lines. See Controls.LocalHang.</summary>
public struct HangInput
{
    /// <summary>-1 to 1: left, right.</summary>
    public float Steer;
    /// <summary>Held down.</summary>
    public bool Swing, Kick, Yank, Dodge, Dive;
}

/// <summary>A guest who wants to get out, or the house that won't let them. See Controls.LocalManor.</summary>
public struct ManorInput
{
    /// <summary>x = right, y = forward: of the guest, or of the house's pointer. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>The pointer, as in Controls.LocalPointer.</summary>
    public Vector2 Mouse;
    public bool HasMouse;
    /// <summary>Held.</summary>
    public bool Run, Aim, Fire;
    /// <summary>Pressed in this frame. Go: use or fire, whichever makes sense, or to the room where the bell rings.</summary>
    public bool Use, Go, Drink, About, Map, Toggle, Cancel;
    /// <summary>0 to 7: this card, or -1. Step: the next (1) or the one before (-1). Turn: the same for the angle.</summary>
    public int Card, Step, Turn;
}

/// <summary>Somebody who mustn't be heard. See Controls.LocalQuiet.</summary>
public struct QuietInput
{
    /// <summary>x = right, y = forward. Length ≤ 1: a stick that is pushed a little sneaks.</summary>
    public Vector2 Move;
    /// <summary>Degrees to turn this frame: x = yaw right, y = pitch up.</summary>
    public Vector2 Look;
    /// <summary>Held.</summary>
    public bool Take, Hold, Throw, Run, Sneak;
    /// <summary>1 to 3: this pocket. Turn: the next one (1) or the one before (-1).</summary>
    public int Pocket, Turn;
}

/// <summary>Somebody who picks a lock, and looks up now and then. See Controls.LocalWatch.</summary>
public struct WatchInput
{
    /// <summary>Degrees to turn this frame: x = yaw right, y = pitch up.</summary>
    public Vector2 Look;
    /// <summary>Head down, at the lock. Held.</summary>
    public bool Down;
}

/// <summary>A hand over a lawn. See Controls.LocalPicnic.</summary>
public struct PicnicInput
{
    /// <summary>Where the mouse is (same units as Controls.Pointer), if this hand has one.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
    /// <summary>Moves a cursor without a mouse. Length ≤ 1.</summary>
    public Vector2 Nudge;
    /// <summary>Held.</summary>
    public bool Click;
    /// <summary>Pressed this frame.</summary>
    public bool Cancel, Stronger, Remove, Send;
    /// <summary>0 to 5: a key that picks something to build, or that sends something. -1: none.</summary>
    public int Build, Bug;
    /// <summary>The next one to build (1) or the one before (-1), and the same for what to send.</summary>
    public int Step, Cross;
}

/// <summary>A soldier with two guns and two gadgets. See Controls.LocalStand.</summary>
public struct StandInput
{
    /// <summary>x = right, y = forward. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Degrees to turn this frame: x = yaw right, y = pitch up.</summary>
    public Vector2 Look;
    /// <summary>Held.</summary>
    public bool Fire, Aim, Jump, Crouch, Dive, Sprint, Reload, Punch, First, Second;
    /// <summary>1 to 3: take this weapon. Turn: the next one (1) or the one before (-1).</summary>
    public int Slot, Turn;
}

/// <summary>Somebody who fights in a robe of light. See Controls.LocalDress.</summary>
public struct DressInput
{
    /// <summary>x = right, y = towards the rival. Length ≤ 1.</summary>
    public Vector2 Move;
    /// <summary>Held down.</summary>
    public bool Light, Heavy, Guard, Dodge, Focus, Take;
}

/// <summary>A god with a galaxy. See Controls.LocalCrunch.</summary>
public struct CrunchInput
{
    /// <summary>Length ≤ 1. Aim: the same on a gamepad's right stick.</summary>
    public Vector2 Move, Aim;
    /// <summary>Held down.</summary>
    public bool Throw, Halo, Swift, White, Famine, Lead, Quake;
    /// <summary>Where the mouse is (same units as Controls.Pointer), if there is one.</summary>
    public bool HasMouse;
    public Vector2 Mouse;
}

/// <summary>Somebody who shoots on the beat. See Controls.LocalSector.</summary>
public struct SectorInput
{
    /// <summary>Held down. Only the moment it goes down counts.</summary>
    public bool Fire, Left, Right, Up, Down;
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
    /// <summary>Uses the tool that is picked. First and Second use theirs at once, picked or not.</summary>
    public bool Tool;
    /// <summary>Which tool to pick from now on, 0 or 1; -1 for no change.</summary>
    public int Pick;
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

/// <summary>Somebody on a mechanical bull, who has to do whatever it asks. All of it is held. See Controls.LocalRodeo.</summary>
public struct RodeoInput
{
    /// <summary>A bit each: E, Left Shift, Space, F; and the arrows up, right, down, left.</summary>
    public int Keys, Arrows;
    /// <summary>The left stick, for the arrows as well. Length ≤ 1.</summary>
    public Vector2 Stick;
    /// <summary>-1 = left, 1 = right.</summary>
    public float Lean;
    /// <summary>How far the mouse went this frame, and where the right stick is. Both can go round.</summary>
    public Vector2 Mouse, Round;
}

/// <summary>A hand on a fingerboard. All of it is held. See Controls.LocalWheels.</summary>
public struct WheelsInput
{
    /// <summary>x = right, y = up. Each -1 to 1.</summary>
    public Vector2 Move;
    /// <summary>The tricks by themselves, half turns to the left and to the right, and back to the checkpoint.</summary>
    public bool Jump, Kick, Heel, Shove, Left, Right, Grab, Manual, Reset;
    /// <summary>Tricks are being flicked with the mouse, which has gone so many pixels since the last frame; or on a stick, which is there.</summary>
    public bool Drag;
    public Vector2 By, Tilt;
}

/// <summary>Somebody who takes photos with their phone. See Controls.LocalPhone.</summary>
public struct PhoneInput
{
    /// <summary>Degrees to turn this frame, right and up. OnStick: a stick did it, which can't start gently by itself.</summary>
    public Vector2 Look;
    public bool OnStick;
    /// <summary>Closer (more than 0) or further this frame, in notches of the wheel.</summary>
    public float Zoom;
    /// <summary>Held.</summary>
    public bool Shoot;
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
/// Input for the one player at this machine. The other one is at theirs (see NetSession), or a bot.
///
/// Button scenarios use 5 buttons: Up / Down / Left / Right / Action.
///   W A S D + Space, or a gamepad's stick / d-pad + A. The arrows and Enter always do the same.
///
/// First-person scenarios use Controls.Fps(player):
///   Mouse look, W A S D move, Space jump, left click (or F) shoot, R reload, right click (or E) aim, C (or Left Ctrl) crouch,
///   Left Shift sprint, Q extra
///   Gamepad:  right stick look, RT shoot, A jump, X reload, LT aim, B crouch, A or left stick press sprint, Y extra
///   They move and look the same way in Wizard Duel, but have a button for each spell:
///   Left click spark, right click fireball, E freeze, Q barrier, R lightning, F levitation, C vortex, Space (or Left Shift) blink
///   Gamepad:  RT spark, LT fireball, RB freeze, LB barrier, X lightning, Y levitation, B vortex, A blink
///
/// Driving scenarios use Controls.Drive(player):
///   W A S D, Space drift, Left Shift boost, E power-up, Q (or the wheel) next power-up, F phase
///   Gamepad:  left stick, RT / LT pedals, RB or B drift, A or LB boost, X power-up, right stick next power-up, Y phase
///             (Apex Rush: LB or B drift, A or RB boost, see DriftLeft)
///
/// Thin Ice uses Controls.Skate(player):
///   Left and right click (or F and G) push with that foot, A / D steer
///   Gamepad:  LT and RT (or LB and RB) push, left stick steers
///
/// Redline uses Controls.Gears(player):
///   Space or left click gas, W / S the lever
///   Gamepad:  RT (or A) gas, left stick the lever
///
/// Point-and-click scenarios use Controls.Pointer(player).
///
/// Building games, Floor War and Split the Party use Controls.LocalHand():
///   The mouse, right click cancel, Q / E tools, 1 to 0 and Z X C V B pick a tool, F next weapon,
///   W A S D (or drag with the middle button) and the wheel move the view, Space switches it
///   Gamepad:  left stick cursor, A click, B cancel, LB / RB tools, X next weapon, right stick and triggers view, Y switch it
///   Castle Siege has its tools on tabs: Q / E (LB / RB) open the next one, 1 to 4 (d-pad left / right) pick a tool on it
///   In Split the Party Q / E turn the view, and Space (Y) ends the turn or, held down, hurries the others: HandHurries()
///
/// Tightrope uses Controls.LocalStaff():
///   W S walk, A D lean, left click (or Z) swing left, right click (or C) swing right, Q block left, E block right
///   Gamepad:  left stick, LT swing left, RT swing right, LB block left, RB block right
///
/// Moonshadow uses Controls.LocalNinja():
///   W A S D, mouse look, left click light, right click heavy, Q block, E ability, 1 and 2 (or the wheel) pick a tool, F uses it,
///   X (or middle click) use, Space jump (again in the air), Left Shift dash, C (or Left Ctrl) sneak
///   Gamepad:  sticks, RB light, RT heavy, LT block, LB ability, X and Y tools, right stick press (or d-pad up) use, A jump,
///             left stick press dash (until the stick is let go), B sneak
///
/// Flesh Wound uses Controls.LocalSword():
///   The mouse moves the point, A D step, W S hand high or low, right click (or E, Left Shift) shield, left click (or Space, F) lunge
///   Gamepad:  right stick points, left stick steps and raises the hand, LT (or LB) shield, RT (or RB, A) lunge
///
/// Post Haste uses Controls.LocalFists():
///   W A S D block, or with Space held dodge and hop (W and A or D: lift the other foot), left and right arrow punch, up or down arrow before it for a hook or a kick, Left Shift fake out
///   Gamepad:  right stick blocks, left stick dodges and hops (up and to a side: lifts the other foot), X and B punch, Y and A before it, RT (or RB) fake out, LT (or LB) and a punch: a test jab
///   Keys: the dodge and the fake out key together, and a punch: a test jab
///   Both punches at once: a clinch. On a gamepad too, so that it takes some doing
///
/// Big Air uses Controls.LocalBike():
///   W A S D, Left Shift pedal harder, E bunny hop, Space crouch and jump, F barspin, G tailwhip, H superman
///   Gamepad:  left stick, RT pedal harder, RB bunny hop, A crouch and jump, X barspin, Y tailwhip, B superman
///
/// No Picnic uses Controls.LocalPicnic():
///   The mouse points, left click builds and slaps, right click lets go, 1 to 6 pick what to build, Q W E R T Y send bugs, F makes stronger, X takes away
///   Gamepad:  left stick cursor, A click, B let go, LB / RB pick what to build, d-pad left / right pick bugs and up (or RT) sends them, X stronger, Y take away
///
/// Say Cheese uses Controls.LocalPhone():
///   The mouse aims, the wheel (or W / S) zooms, left click (or F) takes the photo
///   Gamepad:  right stick aims, left stick up and down zooms, RT takes the photo
///
/// Cube Rage uses Controls.LocalCube():
///   The mouse, left click take and place, right click (or the wheel, Q / E) spin the piece, W A S D turn the cube, Space thump or hold on
///   Gamepad:  left stick hand, A take and place, LB / RB spin, right stick (or d-pad) turn the cube, Y (or RT) thump or hold on
///
/// Robbers and Robbers uses Controls.LocalThief(), and so does Wish You Were Here (run, take, the paddle for shove or throw, and Q or Y to puncture):
///   W A S D, Left Shift run, Space take, E shove, the mouse points and left click (or F) throws, 1 telephone, 2 lights, 3 tip-off
///   Gamepad:  left stick, LT run, A take, X shove, right stick points, RT throw, LB telephone, RB lights, Y tip-off
///
/// Shotgun uses Controls.LocalShopper():
///   W A S D, Space take and jump, E or left click (or F) shove, 1 to 4 use what is in the bag
///   Gamepad:  left stick, A take and jump, X (or RT) shove, LB, Y, B and RB use what is in the bag
///
/// Moon Race uses Controls.LocalMoon():
///   W A S D, the mouse looks, Space burn and hop, Left Shift soft burn, E dig and climb in, Q drop
///   Gamepad:  left stick, right stick looks, A burn and hop, LT soft burn, X dig and climb in, B drop
///
/// Tin Bull uses Controls.LocalRodeo():
///   E, Left Shift, Space and F; W A S D or the arrows for the arrows, A / D lean, and the mouse goes round
///   Gamepad:  X, LT, A and RT, left stick (or d-pad) for the arrows and to lean, right stick goes round
///
/// Loose Ball uses Controls.LocalBall():
///   W A S D, Space dash
///   Gamepad:  left stick, A dash
///
/// Hang Time uses Controls.LocalHang():
///   Space swing, A D steer, S drop faster, left click (or F) kick, right click (or E) yank, Left Shift dodge
///   Gamepad:  A swing, left stick steer and drop faster, X (or RT) kick, Y (or LT) yank, B (or RB) dodge
///
/// Small Wheels uses Controls.LocalWheels():
///   W A S D, left click held and dragged flicks tricks, Space ollie, J kickflip, H heelflip, K shove-it, Q E rotate, right click (or L) grab, Left Shift manual, R checkpoint
///   Gamepad:  left stick, right stick flicks tricks, A ollie, LB RB rotate, RT grab, B manual, Y checkpoint
///
/// Quiet Please uses Controls.LocalQuiet():
///   W A S D, the mouse looks, Left Shift run, C sneak (on, off), Space hold your breath, E take and stamp,
///   left click (or F) held and let go throws, 1 2 3 or the wheel what
///   Gamepad:  left stick (a little: sneak), right stick looks, RB run, B sneak, LB (or LT) hold your breath, A (or X) take and stamp, RT throw, d-pad what
///
/// You Watch It uses Controls.LocalWatch():
///   Space (or left click, or F) held: head down and pick the lock. Let go: look up. The mouse looks a little to the sides
///   Gamepad:  A (or RT, or X), right stick looks
///
/// Guest of Horror uses Controls.LocalManor(), for two very different pairs of hands:
///   The guest:  W S walk, A D turn, Left Shift run, E use, F (or right click) aim, Space (or left click) fire, Q turn around, H tonic, M map, T tank controls (on, off)
///   Gamepad:    left stick, X run, A use and fire, LT aim, RT fire, B turn around, Y tonic, View map, right stick pressed: tank controls
///   The house:  the mouse points, left click places and goes, right click puts a card back, 1 to 8 cards, Q E (or the wheel) angle, Space to the bell
///   Gamepad:    left stick points, A (or RT) places and goes, B puts back, LB RB cards, d-pad angle, X to the bell
///
/// Last Two Standing uses Controls.LocalStand():
///   W A S D, the mouse looks, Left Shift sprint, Space jump, C slide and crouch, V dive, left click fire, right click aim,
///   R reload, F punch, Q and E gadgets, 1 2 3 or the wheel weapons
///   Gamepad:  left stick (pressed: sprint), right stick looks (pressed: dive), A jump, B slide and crouch, X reload, Y next weapon,
///             RT fire, LT aim, LB and RB gadgets, d-pad up punch
/// Hard Shoulder uses it too:
///   W A S D steer, climb and walk, left click fire, right click clipboard or aim, Space dodge and roll, Q bandage, E gas, F charge,
///   C lie flat, crouch and jump off, Left Shift run, R reload, V punch, 1 2 3 or the wheel weapons
///
/// Dress Code uses Controls.LocalDress():
///   W A S D, left click (or J) light, right click (or K) heavy, Space guard and parry (with a direction: duck, weave, hop),
///   Left Shift dash and run, F focus, X take down
///   Gamepad:  left stick, X light, Y heavy, LB guard and parry, RT (or A) dash and run, LT focus, B (or Y and B) take down
///
/// Big Crunch uses Controls.LocalCrunch():
///   W A S D, the mouse aims, left click (or Space) held and let go throws, Q E R F C V the six powers
///   Gamepad:  left stick, right stick aims, RT (or A) held and let go throws, X Y B LB LT RB the six powers
///
/// Double Time uses Controls.LocalSector():
///   Space (or left click, F) shoot, fire and load, W A S D or the arrows pull the sights
///   Gamepad:  A (or X, RT) shoot, fire and load, d-pad or left stick pull the sights
///
/// The fighting game uses Controls.Fight(player):
///   W A S D, F light, G heavy, H special, T throw (or J K L I), Left Shift (or Space) dash, Q weave
///   Gamepad:  X light, Y (or RB) heavy, B special, A (or LB) throw, RT dash, LT weave
///   In Splash Page LT guards (down on the stick doesn't) and LB is weave, its Splash: see TriggerGuard
///   In Saber Duel RT is special and B dash, and the right stick uses the Force: see TriggerSpecial and ForceStick
///   Skysunder has a layout of its own (see Flying), after the standard one of Dragon Ball: Sparking! Zero:
///   W A S D, Space up, Left Ctrl (or C) down, left click strike (or G, J), right click blast (or H, K), Q sense (or L), E guard, F dash,
///   Left Shift power (or I), Z change, R revenge, V strike and dash, 3 or 4 power and blast, 5 power and sense
///   Gamepad:  X strike, Y blast, B sense, RB guard, A dash, RT power, LB up, LT down, d-pad up change, right stick pressed revenge;
///             the right stick looks round, the left one pressed hides the hints
///
/// The arcade in the living room uses Controls.LocalBlaster():
///   W A S D move, the mouse aims, left click fires, Space fires and aims by itself, right click (or E) Mag Dump
///   Gamepad:  left stick, right stick aims, RT (or RB) fires, A fires and aims by itself, LT (or LB) Mag Dump, B steps away
///
/// The pool table in the garage uses Controls.LocalCue():
///   The mouse (or A D, slower with Left Shift) turns the cue, W S tilt the view, hold left click (or Space) and let go to shoot,
///   right click and the mouse moves the tip on the ball, V from above, Q calls a bot over
///   Gamepad:  left stick turns the cue, right stick tilts, hold A (or RT) and let go to shoot, LT and the left stick move the tip,
///             right stick press from above, Y calls a bot over, B steps away
///
/// That table flips over: F, or X on a gamepad. Held, it goes on to the next game, and the next. The air hockey on its other side uses Controls.LocalMallet():
///   The mouse moves the mallet, or W A S D or the arrows. Gamepad: the left stick. The rest is as at pool
/// The foosball after that uses Controls.LocalRods():
///   A man goes where the mouse is, or W S (or the arrows) slide the rods. Hold left click (or Space) to draw back and let go to kick,
///   hold right click (or Left Shift) to keep the ball under a foot. Gamepad: left stick, A (or RT), LT
///
/// Those are the keys everybody starts with. A player can move them, for each game apart: see Use.
///
/// What's on the screen names the keys or the buttons, whichever were used last: see Say, OnPad and Notice.
///
/// While the game is paused every player's input stands still: see Freeze.
///
/// The Local functions read this machine's own devices. Online, the joiner sends theirs to the host, which has them as player 2's.
/// Works with either the new Input System or the legacy Input Manager (no gamepads on legacy).
/// </summary>
public static class Controls
{
    public const int Up = 0, Down = 1, Left = 2, Right = 3, Action = 4;
    public const int ButtonCount = 5;

    public static float MouseSensitivity = 0.1f; // degrees per pixel of mouse movement
    public static float StickLookSpeed = 220f;   // degrees per second at full stick
    public static float KeyLookSpeed = 140f;     // degrees per second for Q and E, in the living room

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

    /// <summary>The key or button of the mouse that went down this frame, by its name in Keymap. "" for one that has none there, null for nothing.</summary>
    public static string AnyPressed()
    {
        foreach (string name in Keymap.Names) if (RawPressed(CodeOf(name))) return name;
        return RawAnyPressed() ? "" : null;
    }

    /// <summary>The same for somebody who may be on the keys or on a gamepad: whatever they used last.</summary>
    public static string Say(string keys, string pad) => OnPad ? pad : Say(keys);

    // ================================================================ what they used last

    /// <summary>Whether a gamepad was used last, for the names of buttons on the screen, and for who points with a stick.</summary>
    public static bool OnPad { get; private set; }
    static float travel, still;                 // how far the mouse went just now, and until when it doesn't count
    static CursorLockMode lockWas;

    /// <summary>
    /// Sees what the player has in their hands: once a frame, before anything asks. In the pause menu and between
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
        if (mouse || RawAnyHeld()) OnPad = false;
        else if (PadBusy()) OnPad = true;
    }

    /// <summary>A key or a button of a gamepad went down this frame. OnPad says which of the two.</summary>
    public static bool AnyWentDown() => RawAnyPressed() || PadAnyPressed();

    /// <summary>From one tab to the next: Tab, or LB (-1) and RB (1) on a gamepad. 0: neither. 2: whichever isn't open.</summary>
    public static int TabPressed() => RawPressed(CodeOf("Tab")) ? 2 : PadTab();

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
        return LocalHeld(button);
    }

    public static bool Pressed(int player, int button)
    {
        if (frozen) return false;
        if (Bot.Active && player == 1) return Bot.Pressed(button);
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemotePressed(button);
        return LocalPressed(button);
    }

    public static float Horizontal(int p) => (Held(p, Right) ? 1f : 0f) - (Held(p, Left) ? 1f : 0f);
    public static float Vertical(int p) => (Held(p, Up) ? 1f : 0f) - (Held(p, Down) ? 1f : 0f);
    public static bool ActionHeld(int p) => Held(p, Action);
    public static bool ActionPressed(int p) => Pressed(p, Action);
    public static bool UpPressed(int p) => Pressed(p, Up);

    /// <summary>This machine's devices, whoever the player is.</summary>
    public static bool LocalHeld(int button) => KeyHeld(button) || PadHeld(button);
    public static bool LocalPressed(int button) => KeyPressed(button) || PadPressed(button);

    // ================================================================ first-person API

    public static FpsInput Fps(int player)
    {
        if (frozen) return holds[player].Fps;
        if (Bot.Active && player == 1) return Bot.Fps;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteFps();
        return LocalFps();
    }

    public static FpsInput LocalFps()
    {
        var stick = PadLook();
        var input = new FpsInput
        {
            Move = Vector2.ClampMagnitude(KeyAxis() + PadMove(), 1f),
            Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime, // squared response: precise near centre
            Fire = MouseHeld() || FpsKeyHeld(FpsFire) || PadFire(),
            Jump = FpsKeyPressed(FpsJump) || PadJump(),
            JumpHeld = FpsKeyHeld(FpsJump) || PadHeld(Action),
            Reload = FpsKeyHeld(FpsReload) || PadReload(),
            Aim = AimMouseHeld() || FpsKeyHeld(FpsAim) || PadAim(),
            Crouch = FpsKeyHeld(FpsCrouch) || PadCrouch(),
            Duck = FpsKeyHeld(FpsDuck) || PadCrouch(),
            Sprint = FpsKeyHeld(FpsSprint) || PadHeld(Action) || PadSprint(),
            Extra = FpsKeyHeld(FpsExtra) || PadExtra(),
        };
        SpellKeys(ref input.Spells, ref input.Cast);
        SpellMouse(ref input.Spells, ref input.Cast);
        SpellButtons(ref input.Spells, ref input.Cast);
        return input;
    }

    /// <summary>Walking about in the living room: keys, stick or d-pad. Length ≤ 1.</summary>
    public static Vector2 LocalWalk()
    {
        var pad = PadMove();
        if (pad == Vector2.zero) pad = new Vector2((PadHeld(Right) ? 1f : 0f) - (PadHeld(Left) ? 1f : 0f), (PadHeld(Up) ? 1f : 0f) - (PadHeld(Down) ? 1f : 0f));
        return Vector2.ClampMagnitude(KeyAxis() + pad, 1f);
    }

    static Vector2 KeyAxis() => new Vector2(
        (KeyHeld(Right) ? 1f : 0f) - (KeyHeld(Left) ? 1f : 0f),
        (KeyHeld(Up) ? 1f : 0f) - (KeyHeld(Down) ? 1f : 0f));

    /// <summary>The same with W A S D alone, for a game that has something else on the arrows.</summary>
    static Vector2 LetterAxis() => new Vector2(
        (FpsKeyHeld(Letters[Right]) ? 1f : 0f) - (FpsKeyHeld(Letters[Left]) ? 1f : 0f),
        (FpsKeyHeld(Letters[Up]) ? 1f : 0f) - (FpsKeyHeld(Letters[Down]) ? 1f : 0f));

    // ================================================================ driving API

    /// <summary>Gamepad: LB drifts and RB boosts, instead of the other way round. For Apex Rush.</summary>
    public static bool DriftLeft;

    /// <summary>Bots drive themselves, so theirs is empty.</summary>
    public static DriveInput Drive(int player)
    {
        if (frozen) return holds[player].Drive;
        if (Bot.Active && player == 1) return default;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteDrive();
        return LocalDrive();
    }

    public static DriveInput LocalDrive()
    {
        var input = PadDrive();
        if (KeyHeld(Left) || KeyHeld(Right)) input.Steer = KeyAxis().x;
        if (KeyHeld(Up)) input.Gas = 1f;
        if (KeyHeld(Down)) input.Brake = 1f;
        input.Drift |= KeyHeld(Action);
        input.Boost |= FpsKeyHeld(DriveBoost);
        input.Item |= FpsKeyHeld(DriveItem);
        input.Phase |= FpsKeyHeld(DrivePhase);
        if (FpsKeyHeld(DriveScroll)) input.Scroll = 1;
        if (input.Scroll == 0) input.Scroll = WheelHeld();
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
    public static bool SwapPressed() => FpsKeyPressed(HandBack) || PadSwapPressed();

    /// <summary>What a game on the TV is about: Q, or Y (triangle) on the gamepad.</summary>
    public static bool InfoPressed() => FpsKeyPressed(HandBack) || PadInfoPressed();

    /// <summary>Puts a heart on a game on the TV, or takes it off: F, or X (square) on the gamepad.</summary>
    public static bool FavoritePressed() => FpsKeyPressed(DenHeart) || PadHeartPressed();

    // ================================================================ skating API

    /// <summary>
    /// Pushes count when a button goes down, so nothing is held over a pause. Bots skate by themselves, and the joiner's machine
    /// sends its own pushes (see ThinIce/Sim/Online.cs): theirs are empty.
    /// </summary>
    public static SkateInput Skate(int player)
    {
        if (frozen || player == 1 && (Bot.Active || NetSession.Mode == NetSession.Role.Host)) return default;
        var input = PadSkate();
        if (KeyHeld(Left) || KeyHeld(Right)) input.Steer = KeyAxis().x;
        input.Left |= SwingMousePressed() || FpsKeyPressed(SkateLeft);
        input.Right |= CancelMousePressed() || FpsKeyPressed(SkateRight);
        return input;
    }

    // ================================================================ drag racing API

    /// <summary>Bots drive themselves, and the joiner's machine drives its own car (see Redline/Sim/Online.cs): theirs are empty.</summary>
    public static GearInput Gears(int player)
    {
        if (frozen || player == 1 && (Bot.Active || NetSession.Mode == NetSession.Role.Host)) return default;
        var input = PadGears();
        input.Up |= KeyHeld(Up) || KeyPressed(Up);
        input.Down |= KeyHeld(Down) || KeyPressed(Down);
        input.Gas |= KeyHeld(Action) || KeyPressed(Action) || MouseHeld() || SwingMousePressed();
        return input;
    }

    // ================================================================ pointer API

    /// <summary>
    /// The player's mouse, measured from the middle of their screen in screen heights (so it doesn't depend on
    /// the window's shape), plus this frame's clicks and releases. False if they have no mouse: the bot.
    /// </summary>
    public static bool Pointer(int player, out Vector2 pos, List<PointerEvent> events)
    {
        events.Clear();
        pos = Vector2.zero;
        if (frozen) { pos = holds[player].Pointer; return holds[player].HasPointer; }
        if (Bot.Active && player == 1) return false;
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
        Vector2 stick = PadLook(), turn = new Vector2((FpsKeyHeld(HandNext) ? 1f : 0f) - (q && FpsKeyHeld(HandBack) ? 1f : 0f), 0f) * (120f * dt);
        if (stick.sqrMagnitude > 0.04f) turn += new Vector2(stick.x * 140f, -stick.y * 60f) * dt;
        bool held = MouseState(out var pixel, out _, out _) && (AimMouseHeld() || GrabMouseHeld());
        if (held && swinging) { Vector2 drag = (pixel - swungFrom) / Mathf.Max(1, Screen.height); turn += new Vector2(drag.x * 200f, -drag.y * 80f); }
        swinging = held;
        swungFrom = pixel;
        return turn;
    }

    /// <summary>
    /// Looking round the living room through your own eyes, in degrees since the last frame: the mouse, Q and E,
    /// or the right stick. x: to the right, y: down. mouse: false where the mouse is for something else.
    /// </summary>
    public static Vector2 LocalGlance(bool mouse = true)
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Vector2 stick = PadLook(), turn = stick * (stick.magnitude * StickLookSpeed * dt);
        turn += (mouse ? MouseDelta() * MouseSensitivity : Vector2.zero) + new Vector2((FpsKeyHeld(HandNext) ? 1f : 0f) - (FpsKeyHeld(HandBack) ? 1f : 0f), 0f) * (KeyLookSpeed * dt);
        return new Vector2(turn.x, -turn.y);
    }

    /// <summary>How far the mouse went since the last frame while there's no cursor, in pixels. x: to the right, y: down.</summary>
    public static Vector2 LocalDrift() { var way = MouseDelta(); return new Vector2(way.x, -way.y); }

    /// <summary>The instant camera, the other way round: V, or Y (triangle) on the gamepad.</summary>
    public static bool TurnPressed() => FpsKeyPressed(DenView) || PadInfoPressed();

    /// <summary>Crouching in the living room: C or left Ctrl, or B (circle) on the gamepad. Held.</summary>
    public static bool LocalCrouch() => FpsKeyHeld(FpsCrouch) || PadCrouch();

    /// <summary>Sprinting in the living room: left Shift, or a press on the left stick. Held.</summary>
    public static bool LocalSprint() => FpsKeyHeld(FpsSprint) || PadSprint();

    /// <summary>The wheel with the emotes: T, or X (square) on the gamepad. Held.</summary>
    public static bool LocalEmote() => FpsKeyHeld(DenEmote) || PadReload();

    /// <summary>The bar that says how bright a lamp is: a right click on it. On the gamepad LT or LB, for the lamp they stand at.</summary>
    public static bool DimClicked() => CancelMousePressed();
    public static bool DimPressed() => PadAimPressed();

    static float notchedAt = -1f;

    /// <summary>One notch of the mouse's wheel, 1 up or -1 down. A trackpad that keeps rolling gives a few a second.</summary>
    public static int LocalNotch()
    {
        float wheel = Wheel(), since = Time.unscaledTime - notchedAt;
        if (wheel == 0f || since >= 0f && since < 0.05f) return 0;
        notchedAt = Time.unscaledTime;
        return wheel > 0f ? 1 : -1;
    }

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

    public static BlasterInput LocalBlaster()
    {
        var input = new BlasterInput { Move = LocalWalk(), Fire = LocalHeld(Action) || PadFire(), Start = LocalPressed(Action) };
        var stick = PadLook();
        if (stick.sqrMagnitude > 0.09f) input.Aim = stick.normalized;
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        foreach (var e in unused) input.Click |= e.Down;
        input.Hold = MouseHeld();
        input.Dump = PadAim() || AimMouseHeld() || FpsKeyHeld(HandNext);
        return input;
    }

    // ================================================================ pool API

    public static CueInput LocalCue()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Vector2 keys = KeyAxis(), stick = PadMove(), look = PadLook(), mouse = MouseDelta();
        float slow = FpsKeyHeld(FpsSprint) ? 0.12f : 1f;
        var input = new CueInput { Move = LocalWalk(), Draw = LocalHeld(Action) || PadFire(), Press = LocalPressed(Action), Hold = MouseHeld(), Spins = PadAim() || AimMouseHeld(), Drop = CancelMousePressed() };
        if (Mathf.Abs(stick.x) < 0.12f) stick.x = 0f;
        if (input.Spins) input.Tip = mouse * 0.006f + (keys + stick) * (1.6f * dt);
        else
        {
            // A little goes a long way at the end of the table: the stick is slow until it's pushed far.
            input.Turn = mouse.x * MouseSensitivity * 0.0055f * slow + keys.x * 0.55f * slow * dt + stick.x * stick.x * stick.x * 1.1f * slow * dt;
            input.Tilt = -mouse.y * MouseSensitivity * 0.012f - keys.y * 0.6f * dt - look.y * 1.0f * dt;
        }
        input.HasMouse = Cursor.lockState != CursorLockMode.Locked && LocalPointer(out input.Mouse, unused);
        if (input.HasMouse) foreach (var e in unused) input.Click |= e.Down;
        return input;
    }

    /// <summary>Air hockey: which way the mallet is pushed, or where the mouse is.</summary>
    public struct MalletInput { public Vector2 Move, Mouse; public bool HasMouse; }

    public static MalletInput LocalMallet()
    {
        var input = new MalletInput { Move = LocalWalk() };
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        return input;
    }

    /// <summary>Foosball: which way the rods are pushed, or where the mouse is. Pull: draw back, and kick once it's let go. Pin: keep the ball under a foot.</summary>
    public struct RodInput { public Vector2 Move, Mouse; public bool HasMouse, Pull, Click, Pin; }

    public static RodInput LocalRods()
    {
        var input = new RodInput { Move = LocalWalk(), Pull = LocalHeld(Action) || PadFire(), Click = MouseHeld(), Pin = PadAim() || AimMouseHeld() || FpsKeyHeld(FpsSprint) };
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        return input;
    }

    /// <summary>F, or X (square) on the gamepad: flips the table in the garage over. Held.</summary>
    public static bool LocalFlip() => FpsKeyHeld(DenFlip) || PadReload();

    /// <summary>The gamepad's button for going back is down. On keys it's Esc.</summary>
    public static bool LocalAway() => PadCrouch();

    // ================================================================ hand API

    /// <summary>Nothing while the game is paused. cross: the d-pad picks things (see HandInput.Cross) instead of moving the cursor.</summary>
    public static HandInput LocalHand(bool cross = false)
    {
        var input = new HandInput { Digit = -1 };
        if (frozen) return input;
        PadHand(ref input, cross);
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        input.Hold |= MouseHeld();
        input.Cancel |= CancelMousePressed();
        input.Grab |= GrabMouseHeld();
        input.Zoom += Wheel();
        input.Weapon |= FpsKeyPressed(HandWeapon);
        input.Step += (FpsKeyPressed(HandNext) ? 1 : 0) - (FpsKeyPressed(HandBack) ? 1 : 0);
        for (int i = 0; i < Digits.Length; i++) if (FpsKeyPressed(Digits[i])) input.Digit = i;
        input.Pan += KeyAxis();
        input.View |= FpsKeyPressed(FpsJump);
        input.Nudge = Vector2.ClampMagnitude(input.Nudge, 1f);
        input.Pan = Vector2.ClampMagnitude(input.Pan, 1f);
        return input;
    }

    /// <summary>The button that switches the view is held down: for a game where that makes the others hurry (see Split the Party).</summary>
    public static bool HandHurries() => !frozen && (FpsKeyHeld(FpsJump) || PadHurries());

    // ================================================================ staff API

    /// <summary>Nothing while the game is paused.</summary>
    public static StaffInput LocalStaff()
    {
        var input = new StaffInput();
        if (frozen) return input;
        PadStaff(ref input);
        input.Move += KeyAxis();
        input.Left |= SwingMousePressed() || FpsKeyPressed(StaffLeft);
        input.Right |= CancelMousePressed() || FpsKeyPressed(StaffRight);
        input.BlockLeft |= FpsKeyHeld(StaffBlockLeft);
        input.BlockRight |= FpsKeyHeld(StaffBlockRight);
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ ninja API

    /// <summary>Nothing while the game is paused.</summary>
    public static NinjaInput LocalNinja()
    {
        var input = new NinjaInput { Pick = -1 };
        if (frozen) return input;
        var stick = PadLook();
        input.Move = Vector2.ClampMagnitude(KeyAxis() + PadMove(), 1f);
        input.Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        input.Light = SwingMousePressed();
        input.Heavy = CancelMousePressed();
        input.Use = GrabMousePressed() || FpsKeyPressed(NinjaUse);
        input.Jump = FpsKeyPressed(FpsJump);
        input.JumpHeld = FpsKeyHeld(FpsJump);
        input.Guard = FpsKeyHeld(FpsExtra);
        input.Ability = FpsKeyPressed(FpsAim);
        input.AbilityHeld = FpsKeyHeld(FpsAim);
        input.Tool = FpsKeyPressed(NinjaTool);
        // Up is always the first and down the second, so that a quick flick can't end up back where it was.
        float wheel = Wheel();
        input.Pick = FpsKeyPressed(NinjaFirst) || wheel > 0f ? 0 : FpsKeyPressed(NinjaSecond) || wheel < 0f ? 1 : -1;
        input.Dash = FpsKeyHeld(FpsSprint);
        input.Duck = FpsKeyPressed(FpsCrouch);
        input.Sneak = FpsKeyHeld(FpsCrouch);
        PadNinja(ref input);
        return input;
    }

    // ================================================================ thief API

    /// <summary>Nothing while the game is paused.</summary>
    public static ThiefInput LocalThief()
    {
        var input = new ThiefInput();
        if (frozen) return input;
        PadThief(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Run |= FpsKeyHeld(FpsSprint);
        input.Take |= KeyHeld(Action);
        input.Shove |= FpsKeyHeld(FpsAim);
        input.Poke |= FpsKeyHeld(FpsExtra);
        input.Throw |= MouseHeld() || FpsKeyHeld(FpsFire);
        input.Phone |= FpsKeyHeld(Digits[1]); input.Light |= FpsKeyHeld(Digits[2]); input.Tip |= FpsKeyHeld(Digits[3]);
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        return input;
    }

    // ================================================================ shopper API

    /// <summary>Nothing while the game is paused.</summary>
    public static ShopperInput LocalShopper()
    {
        var input = new ShopperInput();
        if (frozen) return input;
        PadShopper(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Do |= KeyHeld(Action);
        input.Shove |= FpsKeyHeld(FpsAim) || MouseHeld() || FpsKeyHeld(FpsFire);
        input.One |= FpsKeyHeld(Digits[1]); input.Two |= FpsKeyHeld(Digits[2]); input.Three |= FpsKeyHeld(Digits[3]); input.Four |= FpsKeyHeld(Digits[4]);
        return input;
    }

    // ================================================================ moon API

    /// <summary>Nothing while the game is paused.</summary>
    public static MoonInput LocalMoon()
    {
        var input = new MoonInput();
        if (frozen) return input;
        PadMoon(ref input);
        var stick = PadLook();
        input.Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Burn |= KeyHeld(Action);
        input.Gentle |= FpsKeyHeld(FpsSprint);
        input.Use |= FpsKeyHeld(FpsAim);
        input.Drop |= FpsKeyHeld(FpsExtra);
        return input;
    }

    // ================================================================ ball API

    /// <summary>Nothing while the game is paused.</summary>
    public static BallInput LocalBall()
    {
        var input = new BallInput();
        if (frozen) return input;
        PadBall(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Dash |= KeyHeld(Action);
        return input;
    }

    // ================================================================ hang API

    /// <summary>Nothing while the game is paused.</summary>
    public static HangInput LocalHang()
    {
        var input = new HangInput();
        if (frozen) return input;
        PadHang(ref input);
        var keys = KeyAxis();
        input.Steer = Mathf.Clamp(input.Steer + keys.x, -1f, 1f);
        input.Dive |= keys.y < -0.5f;
        input.Swing |= KeyHeld(Action);
        input.Kick |= MouseHeld() || FpsKeyHeld(FpsFire);
        input.Yank |= AimMouseHeld() || FpsKeyHeld(FpsAim);
        input.Dodge |= FpsKeyHeld(FpsSprint);
        return input;
    }

    // ================================================================ quiet API

    /// <summary>Nothing while the game is paused.</summary>
    public static QuietInput LocalQuiet()
    {
        var input = new QuietInput();
        if (frozen) return input;
        PadQuiet(ref input);
        var stick = PadLook();
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        input.Throw |= MouseHeld() || FpsKeyHeld(FpsFire);
        input.Take |= FpsKeyHeld(FpsAim);
        input.Hold |= FpsKeyHeld(FpsJump);
        input.Run |= FpsKeyHeld(FpsSprint);
        input.Sneak |= FpsKeyHeld(FpsCrouch);
        for (int i = 1; i <= 3; i++) if (FpsKeyHeld(Digits[i])) input.Pocket = i;
        float wheel = Wheel();
        if (wheel != 0f) input.Turn = wheel > 0f ? -1 : 1;
        return input;
    }

    // ================================================================ watch API

    /// <summary>Nothing while the game is paused: whoever pauses looks up.</summary>
    public static WatchInput LocalWatch()
    {
        var input = new WatchInput();
        if (frozen) return input;
        PadWatch(ref input);
        var stick = PadLook();
        input.Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * (StickLookSpeed * 0.5f * Time.unscaledDeltaTime);
        input.Down |= FpsKeyHeld(FpsJump) || FpsKeyHeld(FpsFire) || MouseHeld();
        return input;
    }

    // ================================================================ picnic API

    /// <summary>Nothing while the game is paused.</summary>
    public static PicnicInput LocalPicnic()
    {
        var input = new PicnicInput { Build = -1, Bug = -1 };
        if (frozen) return input;
        PadPicnic(ref input);
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        input.Click |= MouseHeld();
        input.Cancel |= CancelMousePressed();
        for (int i = 0; i < 6; i++) { if (FpsKeyPressed(Digits[i + 1])) input.Build = i; if (FpsKeyPressed(PicnicSends[i])) input.Bug = i; }
        input.Stronger |= FpsKeyPressed(FpsFire);
        input.Remove |= FpsKeyPressed(Digits[11]);
        input.Nudge = Vector2.ClampMagnitude(input.Nudge, 1f);
        return input;
    }

    // ================================================================ manor API

    /// <summary>Nothing while the game is paused.</summary>
    /// <param name="guest">They are the guest, and not the house.</param>
    public static ManorInput LocalManor(bool guest)
    {
        var input = new ManorInput { Card = -1 };
        if (frozen) return input;
        PadManor(ref input, guest);
        input.Fire |= MouseHeld();
        input.Go |= FpsKeyPressed(FpsJump);
        if (guest)
        {
            input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
            input.Run |= FpsKeyHeld(FpsSprint);
            input.Aim |= FpsKeyHeld(FpsFire) || AimMouseHeld();
            input.Use |= FpsKeyPressed(FpsAim);
            input.Drink |= FpsKeyPressed(BikeSuper);
            input.About |= FpsKeyPressed(HandBack);
            input.Map |= FpsKeyPressed(Music);
            input.Toggle |= FpsKeyPressed(DenEmote);
            return input;
        }
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        input.Cancel |= CancelMousePressed();
        for (int i = 1; i <= 8; i++) if (FpsKeyPressed(Digits[i])) input.Card = i - 1;
        float wheel = Wheel();
        if (FpsKeyPressed(HandNext) || wheel < 0f) input.Turn = 1;
        if (FpsKeyPressed(HandBack) || wheel > 0f) input.Turn = -1;
        return input;
    }

    // ================================================================ standing API

    /// <summary>Nothing while the game is paused.</summary>
    public static StandInput LocalStand()
    {
        var input = new StandInput();
        if (frozen) return input;
        PadStand(ref input);
        var stick = PadLook();
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Look = MouseDelta() * MouseSensitivity + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        input.Fire |= MouseHeld();
        input.Aim |= AimMouseHeld();
        input.Jump |= FpsKeyHeld(FpsJump);
        input.Crouch |= FpsKeyHeld(FpsCrouch);
        input.Dive |= FpsKeyHeld(DenView);
        input.Sprint |= FpsKeyHeld(FpsSprint);
        input.Reload |= FpsKeyHeld(FpsReload);
        input.Punch |= FpsKeyHeld(FpsFire);
        input.First |= FpsKeyHeld(FpsExtra);
        input.Second |= FpsKeyHeld(FpsAim);
        for (int i = 1; i <= 3; i++) if (FpsKeyHeld(Digits[i])) input.Slot = i;
        float wheel = Wheel();
        if (wheel != 0f) input.Turn = wheel > 0f ? -1 : 1;
        return input;
    }

    /// <summary>Nothing while the game is paused.</summary>
    public static DressInput LocalDress()
    {
        var input = new DressInput();
        if (frozen) return input;
        PadDress(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Light |= MouseHeld() || FpsKeyHeld(DressLight);
        input.Heavy |= AimMouseHeld() || FpsKeyHeld(DressHeavy);
        input.Guard |= FpsKeyHeld(FpsJump);
        input.Dodge |= FpsKeyHeld(FpsSprint);
        input.Focus |= FpsKeyHeld(FpsFire);
        input.Take |= FpsKeyHeld(NinjaUse);
        return input;
    }

    /// <summary>Nothing while the game is paused.</summary>
    public static CrunchInput LocalCrunch()
    {
        var input = new CrunchInput();
        if (frozen) return input;
        PadCrunch(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move + KeyAxis(), 1f);
        input.Throw |= MouseHeld() || KeyHeld(Action);
        input.Halo |= FpsKeyHeld(FpsExtra);
        input.Swift |= FpsKeyHeld(FpsAim);
        input.White |= FpsKeyHeld(FpsReload);
        input.Famine |= FpsKeyHeld(FpsFire);
        input.Lead |= FpsKeyHeld(FpsDuck);
        input.Quake |= FpsKeyHeld(DenView);
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        return input;
    }

    /// <summary>Nothing while the game is paused.</summary>
    public static SectorInput LocalSector()
    {
        var input = new SectorInput();
        if (frozen) return input;
        PadSector(ref input);
        var keys = KeyAxis();
        input.Left |= keys.x < -0.5f; input.Right |= keys.x > 0.5f; input.Down |= keys.y < -0.5f; input.Up |= keys.y > 0.5f;
        input.Fire |= KeyHeld(Action) || MouseHeld() || FpsKeyHeld(FpsFire);
        return input;
    }

    // ================================================================ sword API

    /// <summary>Nothing while the game is paused.</summary>
    public static SwordInput LocalSword()
    {
        var input = new SwordInput();
        if (frozen) return input;
        var move = KeyAxis() + PadMove();
        input.Move = new Vector2(Mathf.Clamp(move.x, -1f, 1f), Mathf.Clamp(move.y, -1f, 1f));
        input.Point = MouseDelta() * MouseSensitivity;
        input.Stick = Vector2.ClampMagnitude(PadLook(), 1f);
        input.Shield = AimMouseHeld() || FpsKeyHeld(FpsAim) || FpsKeyHeld(FpsSprint);
        input.Lunge = SwingMousePressed() || FpsKeyPressed(FpsJump) || FpsKeyPressed(FpsFire);
        PadSword(ref input);
        return input;
    }

    // ================================================================ fists API

    /// <summary>Nothing while the game is paused.</summary>
    public static FistInput LocalFists()
    {
        var input = new FistInput();
        if (frozen) return input;
        // Four keys for two sticks: they dodge as long as Space is held, and block otherwise.
        bool dodge = FpsKeyHeld(FpsJump), fake = FpsKeyHeld(FpsSprint);
        var push = LetterAxis(); // the arrows are the blows
        if (dodge) input.Move = push; else input.Guard = push;
        input.Left = FpsKeyDown(FistLeft); input.Right = FpsKeyDown(FistRight); input.High = FpsKeyDown(FistHigh); input.Low = FpsKeyDown(FistLow);
        input.Fake = fake;
        input.Test = fake && dodge;
        var stick = PadMove();
        input.Move += stick; input.Guard += PadLook();
        input.Dodge = dodge || stick != Vector2.zero; // nothing to hold on a stick: how far it has to go is up to the game
        PadFists(ref input);
        input.Move = Vector2.ClampMagnitude(input.Move, 1f);
        input.Guard = Vector2.ClampMagnitude(input.Guard, 1f);
        return input;
    }

    // ================================================================ bike API

    /// <summary>Nothing while the game is paused.</summary>
    public static BikeInput LocalBike()
    {
        var input = new BikeInput();
        if (frozen) return input;
        PadBike(ref input);
        input.Move += KeyAxis();
        input.Jump |= FpsKeyDown(FpsJump); input.Bars |= FpsKeyDown(BikeBars); input.Whip |= FpsKeyDown(BikeWhip); input.Super |= FpsKeyDown(BikeSuper);
        input.Pedal |= FpsKeyDown(BikePedal); input.Hop |= FpsKeyDown(BikeHop);
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ rodeo API

    /// <summary>Nothing while the game is paused.</summary>
    public static RodeoInput LocalRodeo()
    {
        var input = new RodeoInput();
        if (frozen) return input;
        PadRodeo(ref input);
        if (FpsKeyDown(FpsAim)) input.Keys |= 1;
        if (FpsKeyDown(FpsSprint)) input.Keys |= 2;
        if (KeyHeld(Action) || KeyPressed(Action)) input.Keys |= 4;
        if (FpsKeyDown(FpsFire)) input.Keys |= 8;
        bool On(int button) => KeyHeld(button) || KeyPressed(button);
        if (On(Up)) input.Arrows |= 1;
        if (On(Right)) input.Arrows |= 2;
        if (On(Down)) input.Arrows |= 4;
        if (On(Left)) input.Arrows |= 8;
        input.Lean = Mathf.Clamp(input.Lean + KeyAxis().x, -1f, 1f);
        input.Mouse = MouseDelta();
        return input;
    }

    // ================================================================ fingerboard API

    /// <summary>Nothing while the game is paused. Call once a frame.</summary>
    public static WheelsInput LocalWheels()
    {
        var input = new WheelsInput();
        if (frozen) return input;
        PadWheels(ref input);
        input.Move += KeyAxis();
        input.Jump |= FpsKeyDown(FpsJump); input.Kick |= FpsKeyDown(WheelsKick); input.Heel |= FpsKeyDown(WheelsHeel); input.Shove |= FpsKeyDown(WheelsShove);
        input.Left |= FpsKeyDown(HandBack); input.Right |= FpsKeyDown(HandNext); input.Grab |= FpsKeyDown(WheelsGrab) || AimMouseHeld();
        input.Manual |= FpsKeyDown(BikePedal); input.Reset |= FpsKeyDown(WheelsReset);
        input.Drag = MouseHeld();
        input.By = MouseDelta();
        input.Move = new Vector2(Mathf.Clamp(input.Move.x, -1f, 1f), Mathf.Clamp(input.Move.y, -1f, 1f));
        return input;
    }

    // ================================================================ phone API

    const float ZoomKeySpeed = 6f; // notches of the wheel in a second, for a key or a stick

    /// <summary>Nothing while the game is paused. Call once a frame.</summary>
    public static PhoneInput LocalPhone()
    {
        var input = new PhoneInput();
        if (frozen) return input;
        Vector2 stick = PadLook(), mouse = MouseDelta() * MouseSensitivity;
        input.OnStick = mouse == Vector2.zero && stick != Vector2.zero;
        input.Look = mouse + stick * stick.magnitude * StickLookSpeed * Time.unscaledDeltaTime;
        input.Zoom = Wheel() + Mathf.Clamp(KeyAxis().y + PadMove().y, -1f, 1f) * ZoomKeySpeed * Time.unscaledDeltaTime;
        input.Shoot = MouseHeld() || FpsKeyDown(FpsFire) || PadFire();
        return input;
    }

    // ================================================================ cube API

    static bool cubeFlick;

    /// <summary>Nothing while the game is paused. Call once a frame.</summary>
    public static CubeInput LocalCube()
    {
        var input = new CubeInput();
        if (frozen) return input;
        PadCube(ref input);
        input.HasMouse = LocalPointer(out input.Mouse, unused);
        foreach (var e in unused) { input.Press |= e.Down; input.Release |= !e.Down; }
        input.Hold |= MouseHeld();
        float wheel = Wheel();
        input.Spin += (CancelMousePressed() || FpsKeyPressed(HandNext) ? 1 : 0) - (FpsKeyPressed(HandBack) ? 1 : 0) + (wheel > 0.01f ? 1 : wheel < -0.01f ? -1 : 0);
        input.TurnX += (KeyPressed(Right) ? 1 : 0) - (KeyPressed(Left) ? 1 : 0);
        input.TurnY += (KeyPressed(Up) ? 1 : 0) - (KeyPressed(Down) ? 1 : 0);
        input.Act |= FpsKeyPressed(FpsJump);
        // A flick of the right stick is one turn, until it's back in the middle.
        var stick = PadLook();
        if (!cubeFlick && stick.magnitude > 0.6f)
        {
            cubeFlick = true;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) input.TurnX += stick.x > 0f ? 1 : -1; else input.TurnY += stick.y > 0f ? 1 : -1;
        }
        else if (stick.magnitude < 0.35f) cubeFlick = false;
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
        else LocalFight(masks);
    }

    /// <summary>
    /// How far a player's stick is pushed, for a fight that can use more than eight directions. Nought without one: then the
    /// buttons from Fight say where to. From a joiner their keys come as a stick too.
    /// </summary>
    public static Vector2 FightStick(int player)
    {
        if (frozen || Bot.Active && player == 1) return Vector2.zero;
        if (NetSession.Mode == NetSession.Role.Host && player == 1) return NetSession.RemoteFps().Move;
        return Vector2.ClampMagnitude(PadMove(), 1f);
    }

    /// <summary>Looking round in a fight: a gamepad's right stick, which only the picture on this machine goes by.</summary>
    public static Vector2 FightLook(int player) => frozen || Bot.Active && player == 1 ? Vector2.zero : Vector2.ClampMagnitude(PadLook(), 1f);

    /// <summary>A gamepad's left stick was pressed in: no hints on the screen, or hints again.</summary>
    public static bool FightQuiet(int player) => !frozen && !(Bot.Active && player == 1) && PadQuiet();

    /// <summary>Gamepad: the right trigger is Special and B is Dash, instead of the other way round. For games where Special is held.</summary>
    public static bool TriggerSpecial;
    /// <summary>
    /// The Force has directions of its own (FightPad.Aim). On a gamepad they are the right stick, which needs no other button, and the
    /// left one only walks. On the keys they are those of walking, while Special is down.
    /// </summary>
    public static bool ForceStick;
    /// <summary>
    /// Gamepad: the left trigger is down, and nothing else is, so that a guard held with it never goes up by accident. LB is Weave then.
    /// For games that guard with down. On the keys nothing changes.
    /// </summary>
    public static bool TriggerGuard;
    /// <summary>Another layout for everything (SkyMap), with buttons to rise and sink. For games fought in the air.</summary>
    public static bool Flying;

    public static void LocalFight(List<int> masks)
    {
        masks.Clear();
        int held = 0, pressed = 0;
        if (Flying)
        {
            FightKeys(SkyMap, ref held, ref pressed);
            SkyMouse(ref held, ref pressed);
            SkyButtons(ref held, ref pressed);
        }
        else
        {
            FightKeys(FightMap, ref held, ref pressed);
            int keys = held | pressed;
            held |= Aimed(held); pressed |= Aimed(keys); // before the gamepad's: its left stick doesn't aim
            FightButtons(ref held, ref pressed);
        }
        if ((pressed & ~held) != 0) masks.Add(held | pressed); // pressed and let go within one frame
        masks.Add(held);
    }

    static int Aimed(int keys) => ForceStick && (keys & FightPad.Special) != 0 ? (keys & FightPad.Ways) << FightPad.AimBy : 0;

    // ================================================================ devices

#if ENABLE_INPUT_SYSTEM
    /// <summary>The five buttons, each on two keys.</summary>
    static readonly Key[][] Keys = { new[] { Key.W, Key.UpArrow }, new[] { Key.S, Key.DownArrow }, new[] { Key.A, Key.LeftArrow }, new[] { Key.D, Key.RightArrow }, new[] { Key.Space, Key.Enter } };
    static readonly Key[] FpsFire = { Key.F }, FpsJump = { Key.Space };
    static readonly Key[] FpsReload = { Key.R };
    static readonly Key[] FpsAim = { Key.E };
    static readonly Key[] FpsCrouch = { Key.C, Key.LeftCtrl }, FpsDuck = { Key.C };
    static readonly Key[] FpsSprint = { Key.LeftShift }, FpsExtra = { Key.Q };
    static readonly Key[] DriveBoost = { Key.LeftShift }, Music = { Key.M }, DenView = { Key.V }, DenEmote = { Key.T }, DenFlip = { Key.F }, DenHeart = { Key.F };
    static readonly Key[] DevOpen = { Key.F2 }, DevShift = { Key.LeftShift, Key.RightShift }, DevCtrl = { Key.LeftCtrl, Key.RightCtrl, Key.LeftMeta, Key.RightMeta }, DevAlt = { Key.LeftAlt, Key.RightAlt }, DevDelete = { Key.Delete, Key.Backspace }, DevCopy = { Key.C },
        DevUndo = { Key.Z }, DevRedo = { Key.Y }, DevSnap = { Key.G };
    static readonly Key[][] DevFly = { new[] { Key.D }, new[] { Key.A }, new[] { Key.E }, new[] { Key.Q }, new[] { Key.W }, new[] { Key.S } }, DevNudge = { new[] { Key.RightArrow }, new[] { Key.LeftArrow }, new[] { Key.UpArrow }, new[] { Key.DownArrow } };
    static readonly Key[] DriveItem = { Key.E };
    static readonly Key[] DriveScroll = { Key.Q };
    static readonly Key[] DrivePhase = { Key.F };
    static readonly Key[] SkateLeft = { Key.F }, SkateRight = { Key.G };
    static readonly Key[] HandBack = { Key.Q }, HandNext = { Key.E }, HandWeapon = { Key.F, Key.Tab };
    static readonly Key[] StaffLeft = { Key.Z }, StaffRight = { Key.C };
    static readonly Key[] StaffBlockLeft = { Key.Q }, StaffBlockRight = { Key.E };
    static readonly Key[] DressLight = { Key.J }, DressHeavy = { Key.K };
    static readonly Key[] NinjaFirst = { Key.Digit1 }, NinjaSecond = { Key.Digit2 }, NinjaTool = { Key.F }, NinjaUse = { Key.X };
    static readonly Key[] FistLeft = { Key.LeftArrow }, FistRight = { Key.RightArrow }, FistHigh = { Key.UpArrow }, FistLow = { Key.DownArrow };
    /// <summary>The first four of Keys, without the arrows.</summary>
    static readonly Key[][] Letters = { new[] { Key.W }, new[] { Key.S }, new[] { Key.A }, new[] { Key.D } };
    static readonly Key[] BikeBars = { Key.F }, BikeWhip = { Key.G }, BikeSuper = { Key.H };
    static readonly Key[] BikePedal = { Key.LeftShift }, BikeHop = { Key.E };
    static readonly Key[] WheelsKick = { Key.J }, WheelsHeel = { Key.H }, WheelsShove = { Key.K }, WheelsGrab = { Key.L }, WheelsReset = { Key.R };
    static readonly Key[][] PicnicSends = { new[] { Key.Q }, new[] { Key.W }, new[] { Key.E }, new[] { Key.R }, new[] { Key.T }, new[] { Key.Y } };
    static readonly Key[][] Digits =
    {
        new[] { Key.Digit0 }, new[] { Key.Digit1 }, new[] { Key.Digit2 }, new[] { Key.Digit3 }, new[] { Key.Digit4 },
        new[] { Key.Digit5 }, new[] { Key.Digit6 }, new[] { Key.Digit7 }, new[] { Key.Digit8 }, new[] { Key.Digit9 },
        new[] { Key.Z }, new[] { Key.X }, new[] { Key.C }, new[] { Key.V }, new[] { Key.B },
    };
    static readonly (Key key, int bit)[] FightMap =
    {
        (Key.UpArrow, FightPad.U), (Key.DownArrow, FightPad.D), (Key.LeftArrow, FightPad.L), (Key.RightArrow, FightPad.R),
        (Key.J, FightPad.Light), (Key.K, FightPad.Heavy), (Key.L, FightPad.Special), (Key.I, FightPad.Throw),
        (Key.W, FightPad.U), (Key.S, FightPad.D), (Key.A, FightPad.L), (Key.D, FightPad.R),
        (Key.F, FightPad.Light), (Key.G, FightPad.Heavy), (Key.H, FightPad.Special), (Key.T, FightPad.Throw),
        (Key.LeftShift, FightPad.Dash), (Key.Space, FightPad.Dash), (Key.Q, FightPad.Weave),
    };
    static readonly (Key key, int spell)[] Spells =
    {
        (Key.E, 2), (Key.Q, 3), (Key.R, 4), (Key.F, 5), (Key.C, 6), (Key.Space, 7), (Key.LeftShift, 7),
    };
    // For fights in the air, see Flying.
    static readonly (Key key, int bit)[] SkyMap =
    {
        (Key.UpArrow, FightPad.U), (Key.DownArrow, FightPad.D), (Key.LeftArrow, FightPad.L), (Key.RightArrow, FightPad.R),
        (Key.J, FightPad.Light), (Key.K, FightPad.Special), (Key.L, FightPad.Sense), (Key.I, FightPad.Throw),
        (Key.W, FightPad.U), (Key.S, FightPad.D), (Key.A, FightPad.L), (Key.D, FightPad.R), (Key.Space, FightPad.Rise), (Key.LeftCtrl, FightPad.Sink), (Key.C, FightPad.Sink),
        (Key.G, FightPad.Light), (Key.H, FightPad.Special), (Key.Q, FightPad.Sense), (Key.E, FightPad.Weave), (Key.F, FightPad.Dash), (Key.LeftShift, FightPad.Throw), (Key.Z, FightPad.Change), (Key.R, FightPad.Revenge),
        (Key.V, FightPad.Light | FightPad.Dash), (Key.Digit3, FightPad.Throw | FightPad.Special), (Key.Digit4, FightPad.Throw | FightPad.Special), (Key.Digit5, FightPad.Throw | FightPad.Sense),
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

    static void SkyButtons(ref int held, ref int pressed)
    {
        var pad = Pad();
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

    static void SpellKeys(ref int held, ref int pressed)
    {
        foreach (var (key, spell) in Spells) FightButton(Real((int)key), 1 << spell, ref held, ref pressed);
    }

    static void SpellMouse(ref int held, ref int pressed)
    {
        FightButton(Real(LeftButton), 1, ref held, ref pressed);
        FightButton(Real(RightButton), 2, ref held, ref pressed);
    }

    static void SpellButtons(ref int held, ref int pressed)
    {
        var pad = Pad();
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

    static void FightButtons(ref int held, ref int pressed)
    {
        var pad = Pad();
        if (pad == null) return;
        FightButton(pad.dpad.up, FightPad.U, ref held, ref pressed);
        if (!TriggerGuard) FightButton(pad.dpad.down, FightPad.D, ref held, ref pressed);
        FightButton(pad.dpad.left, FightPad.L, ref held, ref pressed);
        FightButton(pad.dpad.right, FightPad.R, ref held, ref pressed);
        FightButton(pad.buttonWest, FightPad.Light, ref held, ref pressed);
        FightButton(pad.buttonNorth, FightPad.Heavy, ref held, ref pressed);
        FightButton(pad.rightShoulder, FightPad.Heavy, ref held, ref pressed);
        FightButton(pad.buttonEast, TriggerSpecial ? FightPad.Dash : FightPad.Special, ref held, ref pressed);
        FightButton(pad.buttonSouth, FightPad.Throw, ref held, ref pressed);
        FightButton(pad.leftShoulder, TriggerGuard ? FightPad.Weave : FightPad.Throw, ref held, ref pressed);
        int flick = ForceStick ? Flick(pad.rightStick.ReadValue()) : 0;
        held |= flick;
        if (flick == 0) FightButton(pad.rightTrigger, TriggerSpecial ? FightPad.Special : FightPad.Dash, ref held, ref pressed); // a flick is the same with or without it
        FightButton(pad.leftTrigger, TriggerGuard ? FightPad.D : FightPad.Weave, ref held, ref pressed);
        int stick = 0;
        FightStick(pad.leftStick.ReadValue(), ref stick);
        held |= TriggerGuard ? stick & ~FightPad.D : stick;
    }

    /// <summary>The one way the right stick is pushed furthest, if it's far enough.</summary>
    static int Flick(Vector2 s)
    {
        float x = Mathf.Abs(s.x), y = Mathf.Abs(s.y);
        if (Mathf.Max(x, y) < 0.55f) return 0;
        return (x > y ? s.x > 0f ? FightPad.R : FightPad.L : s.y > 0f ? FightPad.U : FightPad.D) << FightPad.AimBy;
    }

    public static bool KeyHeld(int button) => FpsKeyHeld(Keys[button]);
    public static bool KeyPressed(int button) => FpsKeyPressed(Keys[button]);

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
    static bool PadInfoPressed() { var pad = Pad(); return pad != null && pad.buttonNorth.wasPressedThisFrame; }
    static bool PadHeartPressed() { var pad = Pad(); return pad != null && pad.buttonWest.wasPressedThisFrame; }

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

    /// <summary>The first gamepad.</summary>
    static Gamepad Pad() => Gamepad.all.Count > 0 ? Gamepad.all[0] : null;

    /// <summary>Anything on it is pressed, or a stick is well away from the middle.</summary>
    static bool PadBusy()
    {
        var p = Pad();
        if (p == null) return false;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        return p.leftStick.ReadValue().sqrMagnitude > 0.16f || p.rightStick.ReadValue().sqrMagnitude > 0.16f || p.dpad.ReadValue() != Vector2.zero
            || On(p.buttonSouth) || On(p.buttonEast) || On(p.buttonWest) || On(p.buttonNorth) || On(p.leftShoulder) || On(p.rightShoulder)
            || On(p.leftTrigger) || On(p.rightTrigger) || On(p.leftStickButton) || On(p.rightStickButton) || On(p.startButton) || On(p.selectButton);
    }

    static bool PadAnyPressed()
    {
        var p = Pad();
        return p != null && (p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame
            || p.dpad.up.wasPressedThisFrame || p.dpad.down.wasPressedThisFrame || p.dpad.left.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame
            || p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.leftTrigger.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame
            || p.leftStickButton.wasPressedThisFrame || p.rightStickButton.wasPressedThisFrame || p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame);
    }

    static int PadTab() { var p = Pad(); return p == null ? 0 : p.leftShoulder.wasPressedThisFrame ? -1 : p.rightShoulder.wasPressedThisFrame ? 1 : 0; }

    static bool PadHeld(int button)
    {
        var pad = Pad();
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

    static bool PadPressed(int button)
    {
        var pad = Pad();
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

    static Vector2 PadMove() { var p = Pad(); return p != null ? p.leftStick.ReadValue() : Vector2.zero; }
    static Vector2 PadLook() { var p = Pad(); return p != null ? p.rightStick.ReadValue() : Vector2.zero; }
    static bool PadFire() { var p = Pad(); return p != null && (p.rightTrigger.isPressed || p.rightShoulder.isPressed); }
    static bool PadJump() { var p = Pad(); return p != null && p.buttonSouth.wasPressedThisFrame; }
    static bool PadReload() { var p = Pad(); return p != null && p.buttonWest.isPressed; }
    static bool PadAimPressed() { var p = Pad(); return p != null && (p.leftTrigger.wasPressedThisFrame || p.leftShoulder.wasPressedThisFrame); }
    static bool PadAim() { var p = Pad(); return p != null && (p.leftTrigger.isPressed || p.leftShoulder.isPressed); }
    static bool PadCrouch() { var p = Pad(); return p != null && p.buttonEast.isPressed; }
    static bool PadSprint() { var p = Pad(); return p != null && p.leftStickButton.isPressed; }
    static bool PadExtra() { var p = Pad(); return p != null && p.buttonNorth.isPressed; }
    static bool PadQuiet() { var p = Pad(); return p != null && p.leftStickButton.wasPressedThisFrame; }

    static DriveInput PadDrive()
    {
        var p = Pad();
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

    static SkateInput PadSkate()
    {
        var p = Pad();
        if (p == null) return default;
        return new SkateInput
        {
            Steer = Mathf.Clamp(p.leftStick.ReadValue().x + p.dpad.ReadValue().x, -1f, 1f),
            Left = p.leftTrigger.wasPressedThisFrame || p.leftShoulder.wasPressedThisFrame,
            Right = p.rightTrigger.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame,
        };
    }

    static GearInput PadGears()
    {
        var p = Pad();
        if (p == null) return default;
        float lever = p.leftStick.ReadValue().y + p.dpad.ReadValue().y;
        return new GearInput { Gas = p.rightTrigger.ReadValue() > 0.35f || p.buttonSouth.isPressed || p.buttonSouth.wasPressedThisFrame, Up = lever > 0.45f, Down = lever < -0.45f };
    }

    static void PadHand(ref HandInput input, bool cross)
    {
        var p = Pad();
        if (p == null) return;
        var stick = p.leftStick.ReadValue();
        input.Nudge += stick * stick.magnitude; // softer near the centre
        if (cross) input.Cross += (p.dpad.right.wasPressedThisFrame ? 1 : 0) - (p.dpad.left.wasPressedThisFrame ? 1 : 0);
        else input.Nudge += p.dpad.ReadValue() * 0.4f;
        input.Pan += p.rightStick.ReadValue();
        input.Zoom += (p.rightTrigger.ReadValue() - p.leftTrigger.ReadValue()) * 8f * Time.unscaledDeltaTime;
        input.Hold |= p.buttonSouth.isPressed;
        input.Cancel |= p.buttonEast.wasPressedThisFrame;
        input.Weapon |= p.buttonWest.wasPressedThisFrame;
        input.View |= p.buttonNorth.wasPressedThisFrame;
        input.Step += (p.rightShoulder.wasPressedThisFrame ? 1 : 0) - (p.leftShoulder.wasPressedThisFrame ? 1 : 0);
    }

    static bool PadHurries() { var p = Pad(); return p != null && p.buttonNorth.isPressed; }

    static void PadStaff(ref StaffInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Left |= p.leftTrigger.wasPressedThisFrame;
        input.Right |= p.rightTrigger.wasPressedThisFrame;
        input.BlockLeft |= p.leftShoulder.isPressed;
        input.BlockRight |= p.rightShoulder.isPressed;
    }

    static bool stickDash;

    static void PadNinja(ref NinjaInput input)
    {
        var p = Pad();
        if (p == null) return;
        // Pressing the stick and pushing it at the same time gets tiring: once is enough, until it's let go.
        stickDash = (stickDash || p.leftStickButton.wasPressedThisFrame) && p.leftStick.ReadValue().sqrMagnitude > 0.16f;
        input.Dash |= stickDash;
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

    static void PadMoon(ref MoonInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Burn |= p.buttonSouth.isPressed;
        input.Gentle |= p.leftTrigger.isPressed;
        input.Use |= p.buttonWest.isPressed;
        input.Drop |= p.buttonEast.isPressed;
    }

    static void PadBall(ref BallInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Dash |= p.buttonSouth.isPressed;
    }

    static void PadThief(ref ThiefInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Aim = p.rightStick.ReadValue();
        input.Run |= p.leftTrigger.isPressed || p.leftStickButton.isPressed;
        input.Take |= p.buttonSouth.isPressed;
        input.Shove |= p.buttonWest.isPressed;
        input.Throw |= p.rightTrigger.isPressed;
        input.Phone |= p.leftShoulder.isPressed;
        input.Light |= p.rightShoulder.isPressed;
        input.Tip |= p.buttonNorth.isPressed;
        input.Poke |= p.buttonNorth.isPressed;
    }

    static void PadShopper(ref ShopperInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Do |= p.buttonSouth.isPressed;
        input.Shove |= p.buttonWest.isPressed || p.rightTrigger.isPressed;
        input.One |= p.leftShoulder.isPressed; input.Two |= p.buttonNorth.isPressed; input.Three |= p.buttonEast.isPressed; input.Four |= p.rightShoulder.isPressed;
    }

    static void PadWheels(ref WheelsInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Tilt = p.rightStick.ReadValue();
        input.Jump |= p.buttonSouth.isPressed;
        input.Left |= p.leftShoulder.isPressed; input.Right |= p.rightShoulder.isPressed;
        input.Grab |= p.rightTrigger.isPressed;
        input.Manual |= p.buttonEast.isPressed;
        input.Reset |= p.buttonNorth.isPressed;
    }

    static void PadHang(ref HangInput input)
    {
        var p = Pad();
        if (p == null) return;
        var stick = p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Steer += stick.x;
        input.Dive |= stick.y < -0.6f;
        input.Swing |= p.buttonSouth.isPressed;
        input.Kick |= p.buttonWest.isPressed || p.rightTrigger.isPressed;
        input.Yank |= p.buttonNorth.isPressed || p.leftTrigger.isPressed;
        input.Dodge |= p.buttonEast.isPressed || p.rightShoulder.isPressed;
    }

    static void PadManor(ref ManorInput input, bool guest)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue();
        if (guest)
        {
            input.Move += p.dpad.ReadValue();
            input.Run |= p.buttonWest.isPressed;
            input.Aim |= p.leftTrigger.isPressed || p.rightShoulder.isPressed;
            input.Fire |= p.rightTrigger.isPressed;
            input.Go |= p.buttonSouth.wasPressedThisFrame;
            input.Drink |= p.buttonNorth.wasPressedThisFrame;
            input.About |= p.buttonEast.wasPressedThisFrame;
            input.Map |= p.selectButton.wasPressedThisFrame;
            input.Toggle |= p.rightStickButton.wasPressedThisFrame;
            return;
        }
        input.Fire |= p.buttonSouth.isPressed || p.rightTrigger.isPressed;
        input.Cancel |= p.buttonEast.wasPressedThisFrame;
        input.Go |= p.buttonWest.wasPressedThisFrame;
        if (p.rightShoulder.wasPressedThisFrame) input.Step = 1;
        if (p.leftShoulder.wasPressedThisFrame) input.Step = -1;
        if (p.dpad.right.wasPressedThisFrame) input.Turn = 1;
        if (p.dpad.left.wasPressedThisFrame) input.Turn = -1;
    }

    static void PadQuiet(ref QuietInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue();
        input.Take |= p.buttonSouth.isPressed || p.buttonWest.isPressed;
        input.Hold |= p.leftShoulder.isPressed || p.leftTrigger.isPressed;
        input.Run |= p.rightShoulder.isPressed || p.leftStickButton.isPressed;
        input.Sneak |= p.buttonEast.isPressed;
        input.Throw |= p.rightTrigger.isPressed;
        if (p.dpad.right.wasPressedThisFrame || p.dpad.down.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame) input.Turn = 1;
        if (p.dpad.left.wasPressedThisFrame || p.dpad.up.wasPressedThisFrame) input.Turn = -1;
    }

    static void PadWatch(ref WatchInput input)
    {
        var p = Pad();
        if (p != null) input.Down |= p.buttonSouth.isPressed || p.buttonWest.isPressed || p.rightTrigger.isPressed;
    }

    static void PadPicnic(ref PicnicInput input)
    {
        var p = Pad();
        if (p == null) return;
        var stick = p.leftStick.ReadValue();
        input.Nudge += stick * stick.magnitude; // softer near the centre
        input.Click |= p.buttonSouth.isPressed;
        input.Cancel |= p.buttonEast.wasPressedThisFrame;
        input.Stronger |= p.buttonWest.wasPressedThisFrame;
        input.Remove |= p.buttonNorth.wasPressedThisFrame;
        input.Step += (p.rightShoulder.wasPressedThisFrame ? 1 : 0) - (p.leftShoulder.wasPressedThisFrame ? 1 : 0);
        input.Cross += (p.dpad.right.wasPressedThisFrame ? 1 : 0) - (p.dpad.left.wasPressedThisFrame ? 1 : 0);
        input.Send |= p.dpad.up.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame;
    }

    static bool stickSprint;

    static void PadStand(ref StandInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue();
        stickSprint = (stickSprint || p.leftStickButton.wasPressedThisFrame) && p.leftStick.ReadValue().y > 0.3f; // once is enough, until it's let go
        input.Sprint |= stickSprint;
        input.Fire |= p.rightTrigger.isPressed;
        input.Aim |= p.leftTrigger.isPressed;
        input.Jump |= p.buttonSouth.isPressed;
        input.Crouch |= p.buttonEast.isPressed;
        input.Reload |= p.buttonWest.isPressed;
        input.Dive |= p.rightStickButton.isPressed;
        input.Punch |= p.dpad.up.isPressed;
        input.First |= p.leftShoulder.isPressed;
        input.Second |= p.rightShoulder.isPressed;
        if (p.buttonNorth.wasPressedThisFrame) input.Turn = 1;
    }

    static void PadDress(ref DressInput input)
    {
        var p = Pad();
        if (p == null) return;
        var stick = p.leftStick.ReadValue();
        if (stick.magnitude > 0.25f) input.Move += stick;
        input.Move += p.dpad.ReadValue();
        input.Take |= p.buttonEast.isPressed;
        input.Light |= p.buttonWest.isPressed;
        input.Heavy |= p.buttonNorth.isPressed && !input.Take;
        input.Guard |= p.leftShoulder.isPressed;
        input.Dodge |= p.rightTrigger.isPressed || p.buttonSouth.isPressed;
        input.Focus |= p.leftTrigger.isPressed;
    }

    static void PadCrunch(ref CrunchInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Aim = p.rightStick.ReadValue();
        input.Throw |= p.rightTrigger.isPressed || p.buttonSouth.isPressed;
        input.Halo |= p.buttonWest.isPressed;
        input.Swift |= p.buttonNorth.isPressed;
        input.White |= p.buttonEast.isPressed;
        input.Famine |= p.leftShoulder.isPressed;
        input.Lead |= p.leftTrigger.isPressed;
        input.Quake |= p.rightShoulder.isPressed;
    }

    static void PadSector(ref SectorInput input)
    {
        var p = Pad();
        if (p == null) return;
        var stick = p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Left |= stick.x < -0.55f; input.Right |= stick.x > 0.55f; input.Down |= stick.y < -0.55f; input.Up |= stick.y > 0.55f;
        input.Fire |= p.buttonSouth.isPressed || p.buttonWest.isPressed || p.rightTrigger.isPressed;
    }

    static void PadSword(ref SwordInput input)
    {
        var p = Pad();
        if (p == null) return;
        input.Shield |= p.leftTrigger.isPressed || p.leftShoulder.isPressed;
        input.Lunge |= p.rightTrigger.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.buttonSouth.wasPressedThisFrame;
    }

    static void PadFists(ref FistInput input)
    {
        var p = Pad();
        if (p == null) return;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        bool left = On(p.buttonWest), right = On(p.buttonEast), high = On(p.buttonNorth), low = On(p.buttonSouth);
        bool fake = p.rightTrigger.isPressed || p.rightShoulder.isPressed, test = p.leftTrigger.isPressed || p.leftShoulder.isPressed;
        input.Left |= left; input.Right |= right; input.High |= high; input.Low |= low; input.Fake |= fake; input.Test |= test;
    }

    static void PadBike(ref BikeInput input)
    {
        var p = Pad();
        if (p == null) return;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        input.Move += p.leftStick.ReadValue() + p.dpad.ReadValue();
        input.Jump |= On(p.buttonSouth); input.Pedal |= On(p.rightTrigger); input.Hop |= On(p.rightShoulder);
        input.Bars |= On(p.buttonWest); input.Whip |= On(p.buttonNorth); input.Super |= On(p.buttonEast);
    }

    static void PadRodeo(ref RodeoInput input)
    {
        var p = Pad();
        if (p == null) return;
        bool On(ButtonControl b) => b.isPressed || b.wasPressedThisFrame;
        if (On(p.buttonWest)) input.Keys |= 1;
        if (On(p.leftTrigger) || On(p.leftShoulder)) input.Keys |= 2;
        if (On(p.buttonSouth)) input.Keys |= 4;
        if (On(p.rightTrigger) || On(p.rightShoulder)) input.Keys |= 8;
        if (On(p.dpad.up)) input.Arrows |= 1;
        if (On(p.dpad.right)) input.Arrows |= 2;
        if (On(p.dpad.down)) input.Arrows |= 4;
        if (On(p.dpad.left)) input.Arrows |= 8;
        input.Stick = p.leftStick.ReadValue();
        input.Lean = input.Stick.x + p.dpad.ReadValue().x;
        input.Round = p.rightStick.ReadValue();
    }

    static void PadCube(ref CubeInput input)
    {
        var p = Pad();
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
    /// <summary>The five buttons, each on two keys.</summary>
    static readonly KeyCode[][] Keys = { new[] { KeyCode.W, KeyCode.UpArrow }, new[] { KeyCode.S, KeyCode.DownArrow }, new[] { KeyCode.A, KeyCode.LeftArrow }, new[] { KeyCode.D, KeyCode.RightArrow }, new[] { KeyCode.Space, KeyCode.Return } };
    static readonly KeyCode[] FpsFire = { KeyCode.F }, FpsJump = { KeyCode.Space };
    static readonly KeyCode[] FpsReload = { KeyCode.R };
    static readonly KeyCode[] FpsAim = { KeyCode.E };
    static readonly KeyCode[] FpsCrouch = { KeyCode.C, KeyCode.LeftControl }, FpsDuck = { KeyCode.C };
    static readonly KeyCode[] FpsSprint = { KeyCode.LeftShift }, FpsExtra = { KeyCode.Q };
    static readonly KeyCode[] DriveBoost = { KeyCode.LeftShift }, Music = { KeyCode.M }, DenView = { KeyCode.V }, DenEmote = { KeyCode.T }, DenFlip = { KeyCode.F }, DenHeart = { KeyCode.F };
    static readonly KeyCode[] DevOpen = { KeyCode.F2 }, DevShift = { KeyCode.LeftShift, KeyCode.RightShift }, DevCtrl = { KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftCommand, KeyCode.RightCommand }, DevAlt = { KeyCode.LeftAlt, KeyCode.RightAlt }, DevDelete = { KeyCode.Delete, KeyCode.Backspace }, DevCopy = { KeyCode.C },
        DevUndo = { KeyCode.Z }, DevRedo = { KeyCode.Y }, DevSnap = { KeyCode.G };
    static readonly KeyCode[][] DevFly = { new[] { KeyCode.D }, new[] { KeyCode.A }, new[] { KeyCode.E }, new[] { KeyCode.Q }, new[] { KeyCode.W }, new[] { KeyCode.S } }, DevNudge = { new[] { KeyCode.RightArrow }, new[] { KeyCode.LeftArrow }, new[] { KeyCode.UpArrow }, new[] { KeyCode.DownArrow } };
    static readonly KeyCode[] DriveItem = { KeyCode.E };
    static readonly KeyCode[] DriveScroll = { KeyCode.Q };
    static readonly KeyCode[] DrivePhase = { KeyCode.F };
    static readonly KeyCode[] SkateLeft = { KeyCode.F }, SkateRight = { KeyCode.G };
    static readonly KeyCode[] HandBack = { KeyCode.Q }, HandNext = { KeyCode.E }, HandWeapon = { KeyCode.F, KeyCode.Tab };
    static readonly KeyCode[] StaffLeft = { KeyCode.Z }, StaffRight = { KeyCode.C };
    static readonly KeyCode[] StaffBlockLeft = { KeyCode.Q }, StaffBlockRight = { KeyCode.E };
    static readonly KeyCode[] DressLight = { KeyCode.J }, DressHeavy = { KeyCode.K };
    static readonly KeyCode[] NinjaFirst = { KeyCode.Alpha1 }, NinjaSecond = { KeyCode.Alpha2 }, NinjaTool = { KeyCode.F }, NinjaUse = { KeyCode.X };
    static readonly KeyCode[] FistLeft = { KeyCode.LeftArrow }, FistRight = { KeyCode.RightArrow }, FistHigh = { KeyCode.UpArrow }, FistLow = { KeyCode.DownArrow };
    static readonly KeyCode[][] Letters = { new[] { KeyCode.W }, new[] { KeyCode.S }, new[] { KeyCode.A }, new[] { KeyCode.D } };
    static readonly KeyCode[] BikeBars = { KeyCode.F }, BikeWhip = { KeyCode.G }, BikeSuper = { KeyCode.H };
    static readonly KeyCode[] BikePedal = { KeyCode.LeftShift }, BikeHop = { KeyCode.E };
    static readonly KeyCode[] WheelsKick = { KeyCode.J }, WheelsHeel = { KeyCode.H }, WheelsShove = { KeyCode.K }, WheelsGrab = { KeyCode.L }, WheelsReset = { KeyCode.R };
    static readonly KeyCode[][] PicnicSends = { new[] { KeyCode.Q }, new[] { KeyCode.W }, new[] { KeyCode.E }, new[] { KeyCode.R }, new[] { KeyCode.T }, new[] { KeyCode.Y } };
    static readonly KeyCode[][] Digits =
    {
        new[] { KeyCode.Alpha0 }, new[] { KeyCode.Alpha1 }, new[] { KeyCode.Alpha2 }, new[] { KeyCode.Alpha3 }, new[] { KeyCode.Alpha4 },
        new[] { KeyCode.Alpha5 }, new[] { KeyCode.Alpha6 }, new[] { KeyCode.Alpha7 }, new[] { KeyCode.Alpha8 }, new[] { KeyCode.Alpha9 },
        new[] { KeyCode.Z }, new[] { KeyCode.X }, new[] { KeyCode.C }, new[] { KeyCode.V }, new[] { KeyCode.B },
    };
    static readonly (KeyCode key, int bit)[] FightMap =
    {
        (KeyCode.UpArrow, FightPad.U), (KeyCode.DownArrow, FightPad.D), (KeyCode.LeftArrow, FightPad.L), (KeyCode.RightArrow, FightPad.R),
        (KeyCode.J, FightPad.Light), (KeyCode.K, FightPad.Heavy), (KeyCode.L, FightPad.Special), (KeyCode.I, FightPad.Throw),
        (KeyCode.W, FightPad.U), (KeyCode.S, FightPad.D), (KeyCode.A, FightPad.L), (KeyCode.D, FightPad.R),
        (KeyCode.F, FightPad.Light), (KeyCode.G, FightPad.Heavy), (KeyCode.H, FightPad.Special), (KeyCode.T, FightPad.Throw),
        (KeyCode.LeftShift, FightPad.Dash), (KeyCode.Space, FightPad.Dash), (KeyCode.Q, FightPad.Weave),
    };
    static readonly (KeyCode key, int spell)[] Spells =
    {
        (KeyCode.E, 2), (KeyCode.Q, 3), (KeyCode.R, 4), (KeyCode.F, 5), (KeyCode.C, 6), (KeyCode.Space, 7), (KeyCode.LeftShift, 7),
    };
    // For fights in the air, see Flying.
    static readonly (KeyCode key, int bit)[] SkyMap =
    {
        (KeyCode.UpArrow, FightPad.U), (KeyCode.DownArrow, FightPad.D), (KeyCode.LeftArrow, FightPad.L), (KeyCode.RightArrow, FightPad.R),
        (KeyCode.J, FightPad.Light), (KeyCode.K, FightPad.Special), (KeyCode.L, FightPad.Sense), (KeyCode.I, FightPad.Throw),
        (KeyCode.W, FightPad.U), (KeyCode.S, FightPad.D), (KeyCode.A, FightPad.L), (KeyCode.D, FightPad.R), (KeyCode.Space, FightPad.Rise), (KeyCode.LeftControl, FightPad.Sink), (KeyCode.C, FightPad.Sink),
        (KeyCode.G, FightPad.Light), (KeyCode.H, FightPad.Special), (KeyCode.Q, FightPad.Sense), (KeyCode.E, FightPad.Weave), (KeyCode.F, FightPad.Dash), (KeyCode.LeftShift, FightPad.Throw), (KeyCode.Z, FightPad.Change), (KeyCode.R, FightPad.Revenge),
        (KeyCode.V, FightPad.Light | FightPad.Dash), (KeyCode.Alpha3, FightPad.Throw | FightPad.Special), (KeyCode.Alpha4, FightPad.Throw | FightPad.Special), (KeyCode.Alpha5, FightPad.Throw | FightPad.Sense),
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

    static void FightButtons(ref int held, ref int pressed) { }
    static void SkyButtons(ref int held, ref int pressed) { }

    static void SpellKeys(ref int held, ref int pressed)
    {
        foreach (var (key, spell) in Spells)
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

    static void SpellButtons(ref int held, ref int pressed) { }

    public static bool KeyHeld(int button) => FpsKeyHeld(Keys[button]);
    public static bool KeyPressed(int button) => FpsKeyPressed(Keys[button]);
    public static bool EscapePressed() => Input.GetKeyDown(KeyCode.Escape);
    public static bool PausePressed() => EscapePressed();
    static bool PadSwapPressed() => false;
    static bool PadViewPressed() => false;
    static bool PadInfoPressed() => false;
    static bool PadHeartPressed() => false;

    static bool FpsKeyHeld(KeyCode[] keys) { foreach (var k in keys) if (IsDown((int)k)) return true; return false; }
    static bool FpsKeyPressed(KeyCode[] keys) { foreach (var k in keys) if (WentDown((int)k)) return true; return false; }
    static bool FpsKeyDown(KeyCode[] keys) => FpsKeyHeld(keys) || FpsKeyPressed(keys);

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

    static bool PadBusy() => false;
    static bool PadAnyPressed() => false;
    static int PadTab() => 0;
    static bool PadHeld(int button) => false;
    static bool PadPressed(int button) => false;
    static Vector2 PadMove() => Vector2.zero;
    static Vector2 PadLook() => Vector2.zero;
    static bool PadFire() => false;
    static bool PadJump() => false;
    static bool PadReload() => false;
    static bool PadAimPressed() => false;
    static bool PadAim() => false;
    static bool PadCrouch() => false;
    static bool PadSprint() => false;
    static bool PadExtra() => false;
    static bool PadQuiet() => false;
    static DriveInput PadDrive() => default;
    static SkateInput PadSkate() => default;
    static GearInput PadGears() => default;
    static void PadHand(ref HandInput input, bool cross) { }
    static bool PadHurries() => false;
    static void PadStaff(ref StaffInput input) { }
    static void PadNinja(ref NinjaInput input) { }
    static void PadMoon(ref MoonInput input) { }
    static void PadBall(ref BallInput input) { }
    static void PadThief(ref ThiefInput input) { }
    static void PadShopper(ref ShopperInput input) { }
    static void PadHang(ref HangInput input) { }
    static void PadWheels(ref WheelsInput input) { }
    static void PadManor(ref ManorInput input, bool guest) { }
    static void PadQuiet(ref QuietInput input) { }
    static void PadWatch(ref WatchInput input) { }
    static void PadPicnic(ref PicnicInput input) { }
    static void PadStand(ref StandInput input) { }
    static void PadDress(ref DressInput input) { }
    static void PadCrunch(ref CrunchInput input) { }
    static void PadSector(ref SectorInput input) { }
    static void PadSword(ref SwordInput input) { }
    static void PadCube(ref CubeInput input) { }
    static void PadFists(ref FistInput input) { }
    static void PadBike(ref BikeInput input) { }
    static void PadRodeo(ref RodeoInput input) { }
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
