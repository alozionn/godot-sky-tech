# Volumetric Sky for Godot 4.8 (C#)

![The same sunset in the three cloud styles, top to bottom: realistic, painted, anime](docs/sunset_styles.png)

A drop-in sky drawn in 3D, in place of a panorama, for Godot 4.8 .NET (Forward+): a physically based atmosphere,
raymarched clouds you can fly up through, cirrus, stars, a moon and a ringed planet. The clouds come in three styles,
**realistic**, **painted** and **anime**, and any style works with any sky. All sky passes together take 0.8–1.1 ms at
1080p on an RX 9070 XT with clouds filling the view.

The same three styles over the `golden_towers` sky:

![The golden_towers sky in the three cloud styles, top to bottom: realistic, painted, anime](docs/golden_towers_styles.png)

Both sheets were captured in the terrain demo that uses this sky; the island and its trees are not part of this repo.

| Folder | What it is |
|---|---|
| `src/features/Sky/` | **The sky.** One `Skyscape` node, its shaders, its settings, and the presets. No UI, camera or command line. Copy this folder and you are done. |
| `src/features/Demo/` | A small scene to look at it: open sea, a fly camera, a panel with every knob (F1), an example cloud map. |
| `tests/` | The TUnit project. The tests themselves sit beside the code they test (`src/features/Sky/Core/*Tests.cs`). |
| [`docs/SKY_GUIDE.md`](docs/SKY_GUIDE.md) | How it works: every pass, every tuned value and why, what was tried and rejected, what it costs. |

## Drop-in usage

1. Copy `src/features/Sky/` into your Godot 4.8 C# project **at the same path**, `res://src/features/Sky/`: the code
   loads its shaders and presets by that path.
2. Open the project once (or run `--headless --import`) so Godot compiles the shaders.
3. Add a node with the `Skyscape.cs` script to a scene that has a `WorldEnvironment` and a `DirectionalLight3D`, and
   set its `Environment` and `Sun` to them.

It takes over the environment's sky material and adds one `CompositorEffect`; `SetActive(false)` puts the old sky back.
A preset can turn the sun, and by default the sky colours and dims the sun's light by the air it shines through.

The folder holds its own tests. The shared standard's `Godot.props` keeps `src/**/*Tests.cs` out of the game build; a
project without it adds `<Compile Remove="src/**/*Tests.cs" />` to its csproj. With `vendor.ps1`, the entry is
`"path": "src/features/Sky"`, `"dest": "src/features/Sky"`, and `src/features/Sky` goes in `standards.json` `"ignore"`.

```csharp
using Skies;

var sky = GetNode<Skyscape>("Skyscape");
sky.LoadSky(Skyscape.SkyFolder + "sunset.json");         // the light and the weather
sky.LoadClouds(Skyscape.CloudFolder + "painted.json");   // how the clouds are drawn
sky.SetCloudMap("res://levels/harbour_clouds.json");     // where the clouds are (optional)

var s = sky.Settings.Copy();                             // or change anything live
s.Coverage = 0.6f;
sky.Apply(s);
```

| API | |
|---|---|
| `Environment`, `Sun` (exports) | the scene's `WorldEnvironment` and sun light |
| `Preset`, `CloudsPreset` (exports) | the sky preset and cloud style loaded in `_Ready` |
| `DriveSunLight` (export) | the sky sets the sun light's colour and energy; on by default |
| `LoadSky(path)` / `LoadClouds(path)` | a preset file; each leaves the other as it is |
| `Settings` / `Apply(settings)` | the live `SkySettings`; copy, change, apply |
| `SetCloudMap(path)` / `CloudMap` | a painted cloud map, `null` for none |
| `SetActive(on)` / `Active` | this sky, or the environment's own |
| `Effect` | the GPU side: `Profile` and `ProfileReport()` time each pass |

## Presets

- **Skies** (`presets/skies/`): `clear_day`, `broken`, `overcast`, `golden_towers`, `sunset`, `night`, `anime`.
- **Cloud styles** (`presets/clouds/`): `realistic`, `painted`, `anime`.

They are plain JSON. A field left out keeps its default from `Core/SkySettings.cs` or `Core/CloudStyle.cs`, where each
one is described. Your own presets can live anywhere in your project.

## Painting where the clouds are

By default the clouds are random, shaped by the preset's coverage and type. A cloud map paints them in place instead: an
image laid flat over the world, seen from above with +x to the right and -z up.

| Channel | Meaning |
|---|---|
| red | coverage: how much cloud |
| green | cloud type, from flat stratus to tall cumulus |
| blue | a storm tower right there (for now it reads as a smooth pillar) |
| alpha | how far the paint replaces the preset; transparent keeps the random clouds |

A small JSON beside the image says where it lies: `image`, `center` (x, z), `size` in metres and `strength`. The map
stays put while the wind moves the cloud detail through it. Example: `src/features/Demo/cloudmaps/example.json`.

## Running the demo

```powershell
<godot> --headless --path . --import      # once per fresh checkout
<godot> --path .
<godot> --path . -- --sky sunset --clouds painted --cloudmap example
```

Right drag looks, WASD moves, Q/E go down and up, Shift is faster, the wheel sets the speed, F1 hides the panel.

## Known limits

- Reflections and the ambient light see the sky without its clouds.
- Light shafts show against the sky, not over scene geometry.
- Forward+ only: the clouds are compute passes.

## Licence

MIT, see [LICENSE](LICENSE). The papers it builds on are listed in the guide; the debug menu addon used by the demo is in
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
