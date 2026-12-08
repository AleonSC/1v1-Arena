# 1v1 Arena

Local 2-player (shared keyboard) Unity game. Each round is a different mini-game ("scenario") in any
perspective or theme. The round winner gets a point, then the game switches to a new scenario.
First to 3 wins.

## Run it
1. Unity Hub → **Add project from disk** → select this folder (Unity 6 LTS).
2. Open any scene (the empty default is fine) and press **Play**. The game boots itself — no setup.

## Controls (same 5 buttons in every scenario)
| | Move | Action |
|---|---|---|
| Player 1 | W A S D | Space |
| Player 2 | Arrow keys | Enter |

## Scenarios
| Scenario | Perspective | Win condition |
|---|---|---|
| Zombie Survival | First person, split screen | Last alive (time-out: most kills) |
| Crown Climb | 2D side-scrolling platformer | Grab the crown (time-out: highest) |
| Sumo Ring | Top-down 3D | Knock rival off (time-out: closest to center) |

## Add a scenario
1. Create a class in `Assets/Scripts/Scenarios/` that inherits `Scenario`.
2. Build the world in `BuildWorld()`, parenting everything under `transform` (auto-cleaned after the round).
3. Gate player input on `IsPlaying`. Use `Controls.Horizontal/Vertical/ActionPressed(playerIndex)`.
4. Call `DeclareWinner(0 | 1 | -1)`; override `DecideOnTimeout()` for time-outs.
5. Add the type to `ScenarioTypes` in `GameManager.cs`.

## Structure
- `Core/GameManager.cs` — round loop, scoring, scenario rotation, HUD
- `Core/Scenario.cs` — base class for all scenarios
- `Core/Controls.cs` — 2-player input (new Input System or legacy)
- `Core/Make.cs` — helpers to build worlds from primitives (swap in real art later)
