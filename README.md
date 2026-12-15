# TTH Potate FX

An add-on for the **To the Horizon** mod for From the Depths (alpha 4.4.x). Needs To the Horizon installed; it loads after it.

## Download and install

Download **[TTHPotateFX.zip](https://github.com/pavezfernando401/TTH-Potate-FX/raw/main/dist/TTHPotateFX.zip)** and extract it into your `Mods` folder.

The `Mods` folder is `%USERPROFILE%\AppData\LocalLow\Brilliant Skies\From_The_Depths\Mods\`. You should end up with `Mods\TTHPotateFX\` next to the To the Horizon folder. Requires From the Depths 4.4.2.2 and To the Horizon 0.3.0.

## What it adds

| Feature | What it does |
|---|---|
| Thunder with delay | Lightning flashes first, thunder arrives later by distance (about 3 s per km); far thunder is deeper and duller. |
| Sonic boom | A double boom when an aircraft passes within 3 km faster than 125 m/s (game feel, not real physics). |
| Long-range engines | Engines can be heard up to a set range (default 2.5 km) instead of the game's 300 m. |
| Shell whistle | Shells passing close to the camera whistle, timed so the loudest point is the moment they pass. Ten sizes in 50 mm steps up to 500 mm; CRAM shells rush like a train. |
| Distant gunfire | Cannons and CRAMs far away, where the game plays nothing: a low thump with a rolling echo, heard to 1.5 km (small guns) .. 6 km (500 mm). Follows the game's speed-of-sound option. |
| Deeper big guns | The game's own cannon sound gets deeper with the calibre (500 mm about a fifth lower). |
| Underwater ambience | With the camera under the sea: hull creaks, bubbles and a far sonar ping now and then. |
| Camera shake | Explosions close to the camera shake it; bigger and closer shake more. |
| Weather ambience | Wind, rain and surf loops that follow To the Horizon's weather; muffled underwater. |
| Kill cam | When an enemy dies within range and on screen: a slow orbit shot with the game's own slow motion, then your camera returns. Any key cancels. At most once every 20 s (configurable). |
| Moon | Opposite the sun, bright at night, pale by day, behind the clouds. |
| Rainbow | Opposite the sun when it rains and the sun is low. |
| Glowing sea | Moving ships leave a glowing blue wake at night. |
| GPU hang guard | On a long GPU stall it drops To the Horizon's frame budget to level 2 for 90 s (level 1 in storms) to avoid driver timeouts. |

All sounds are generated in code; the sky effects use procedural meshes, no textures.
Everything can be switched or tuned in **Options > TTH Potate FX**.

### Developer section

At the bottom of the options page, for testing (not saved, resets on restart): play thunder or a sonic boom now,
run the kill cam on the nearest vehicle, force clear / rain / storm weather, force the rainbow, force night effects.

## Build from source

1. Build (below) or take `TTHPotateFX.dll`.
2. Create `%USERPROFILE%\AppData\LocalLow\Brilliant Skies\From_The_Depths\Mods\TTHPotateFX\`.
3. Put `TTHPotateFX.dll` and the two files from `release/` (`plugin.json`, `header.header`) in it.

## Build

Needs the .NET SDK (netstandard2.1) and a game install. Paths to the game's `Managed` folder and to To the Horizon's DLLs are the `GameManaged` and `TthDll` properties in `TTHPotateFX.csproj`.

```
dotnet build TTHPotateFX.csproj -c Release
```

`check/` holds a small self-check of the rules and sound synthesis (`dotnet run` there); it also writes WAV previews to `preview/`.
