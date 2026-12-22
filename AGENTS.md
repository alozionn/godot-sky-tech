@standards/general/AGENTS.md
@standards/csharp/AGENTS.md
@standards/godot/AGENTS.md

# Sky

Only what is specific to this repo; everything else is the shared standard above. What the sky is and how to use it is
in `README.md`; every technical choice, tuned value and rejected attempt is in `docs/SKY_GUIDE.md`. Read the guide's
section for the area you touch before changing the look or the GPU work, and keep it up to date.

## Layers (fixed; ask before changing)

| Folder | What | Ships? |
|---|---|---|
| `src/features/Sky/` | **The sky**, a drop-in folder: the `Skyscape` node, its shaders, settings and presets. No UI, camera or command line. | yes |
| `src/features/Demo/` | The showcase scene. Uses only `src/features/Sky/`'s public API; delete it and the sky still builds. | yes |
| `tests/Sky.Tests/` | The TUnit project and `GuardTests`; the tests of `Core/` sit beside it as `*Tests.cs`. | no |

- **`src/features/Sky/` is vendored by other repos** at the same path (`godot_tech/terrain` copies it with its
  `vendor.json`, for its demo only). Its public API (README "Drop-in usage"), the preset ids and the file paths a
  consumer loads are a contract: a change to them is written down in the commit message and the README.
- The sky knows nothing of its consumers: no level, terrain or ocean types. A consumer hands it paths and settings.
- `src/features/Sky/Core/` is pure C#: it compiles into the game and is linked into the tests.
- The namespace is `Skies`, since Godot already has a `Sky` class.

## Look and performance

- Three cloud styles over any sky; a change to one style must leave the others as they were. Compare same-pose shots.
- Performance first: the sky passes stay near 1 ms at 1080p (RX 9070 XT) with clouds filling the view. Measure with
  `--shot`, which prints each pass's GPU time.
- No flicker: `--flicker` p99 over the top half stays at or below about 0.5 levels of 255.

## Running it

```powershell
tools/check.ps1                                                       # fix, build, tests, report (-Strict before main)
<godot> --headless --path . --import                                  # once per fresh checkout
<godot> --path . -- --sky sunset --clouds painted --noui --shot <absolute path.png>
<godot> --path . -- --sky sunset --flicker <absolute path.png>
```

`<godot>` is the path in `local.settings.json`. **After editing a `.glslinc`**, delete `.godot/imported/clouds_*`,
`cloud_*` and `sky_*` and run `--import`: Godot does not see the change, and stale kernels read the parameters at the
wrong offsets. Deviations from the godot layer: there is no save and one scene, so no `--fresh`/`--slot` and no `--tour`;
`--shot` and `--flicker` are this repo's agent checks. **No analytics keys** (general §4): the sky has no commands,
events or session state.
