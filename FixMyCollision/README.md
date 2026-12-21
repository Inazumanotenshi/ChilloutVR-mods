# FixMyCollision

A MelonLoader mod for ChilloutVR that keeps your collision capsule at your body instead of your head.

## The problem

In VR, ChilloutVR moves the player collision capsule to wherever your head is (projected down to the floor). When you lean over a table, a railing or a couch, the whole capsule follows your head:

- Low objects (couch, bed, low tables) get stepped onto, so you suddenly "climb" the object
- Higher objects block the capsule, and you get pushed back as soon as your head leans past the edge

## What this mod does

- The collision capsule stays at your body anchor (your avatar's hips) instead of following your head
- Your view is allowed to lean away from the capsule, up to a configurable distance
- A small head sphere still stops your view at walls, so you can't lean through geometry
- If you lean further than the allowed distance, you get pushed back like in vanilla
- Desktop mode, noclip, sitting, holoporting and worlds that use a different playspace collision mode are not touched

## Settings

All settings are in `UserData/MelonPreferences.cfg` under `[FixMyCollision]`:

| Setting | Default | Description |
| --- | --- | --- |
| `Enabled` | `true` | Turns the fix on or off |
| `AnchorMode` | `Hips` | `Hips` uses your avatar's hips (best with full body tracking), `Estimated` derives the body position from your head tilt |
| `MaxLeanDistance` | `0.65` | How far (meters, scaled with your playspace) your head may lean away from the capsule |
| `HeadRadius` | `0.1` | Radius of the head sphere that stops your view at walls |
| `EstimatedTorsoLength` | `0.45` | Hips-to-head distance used by `Estimated` mode and as fallback |
| `DebugLog` | `false` | Logs lean values once per second |

## Installation

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader) for ChilloutVR
2. Put `FixMyCollision.dll` into `ChilloutVR/Mods`

## Building

The project references the game files directly. If ChilloutVR is not installed at `D:\SteamLibrary\steamapps\common\ChilloutVR`, build with:

```
dotnet build -c Release -p:CVRPath="C:\Path\To\ChilloutVR"
```

## How it works

The mod replaces `BetterBetterCharacterController.ConstrainPlayspace` with a Harmony prefix. Vanilla sweeps the capsule towards the head position and only leans the view once the capsule is blocked. This mod sweeps the capsule towards the hips and lets the view lean from there towards the head.

## Disclaimer

This mod is not affiliated with or endorsed by Alpha Blend Interactive. Use at your own risk.
