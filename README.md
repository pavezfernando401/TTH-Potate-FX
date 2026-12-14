# TTH Fercho FX

An add-on for the **To the Horizon** mod for From the Depths (alpha 4.4.x). Needs To the Horizon installed; it loads after it.

## What it adds

| Feature | What it does |
|---|---|
| Thunder with delay | Lightning flashes first, thunder arrives later by distance (about 3 s per km); far thunder is deeper and duller. |
| Sonic boom | A double boom when an aircraft passes close faster than sound. |
| Weather ambience | Wind, rain and surf loops that follow To the Horizon's weather; muffled underwater. |
| Kill cam | When an enemy dies within range and on screen: a slow orbit shot with the game's own slow motion, then your camera returns. Any key cancels. At most once every 20 s (configurable). |
| Moon | Opposite the sun, bright at night, pale by day, behind the clouds. |
| Rainbow | Opposite the sun when it rains and the sun is low. |
| Glowing sea | Moving ships leave a glowing blue wake at night. |
| GPU hang guard | On a long GPU stall it drops To the Horizon's frame budget to level 2 for 90 s (level 1 in storms) to avoid driver timeouts. |

All sounds are generated in code; the sky effects use procedural meshes, no textures.
Everything can be switched or tuned in **Options > TTH Fercho FX**.

## Install

1. Build (below) or take `TTHFerchoFX.dll`.
2. Create `%USERPROFILE%\AppData\LocalLow\Brilliant Skies\From_The_Depths\Mods\TTHFerchoFX\`.
3. Put `TTHFerchoFX.dll` and the two files from `release/` (`plugin.json`, `header.header`) in it.

## Build

Needs the .NET SDK (netstandard2.1) and a game install. Paths to the game's `Managed` folder and to To the Horizon's DLLs are the `GameManaged` and `TthDll` properties in `TTHFerchoFX.csproj`.

```
dotnet build TTHFerchoFX.csproj -c Release
```

`check/` holds a small self-check of the rules and sound synthesis (`dotnet run` there); it also writes WAV previews to `preview/`.
