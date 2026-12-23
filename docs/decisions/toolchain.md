# Toolchain

## 2026-12-23: Godot 4.7 → 4.8, .NET 10 → 11

Pins: `Godot.NET.Sdk/4.8.0`, `net11.0`, SDK 11.0.100 (`global.json`, latest feature band), `config/features` 4.8.
Migration guide: https://docs.godotengine.org/en/stable/tutorials/migrating/upgrading_to_godot_4.8.html

- The .NET 11 analyzers brought new findings: null-conditional event unsubscribes (IDE0031). No behaviour change.
- 4.8 resolves depth after the transparent pass only when `access_resolved_depth` is set. `SkyEffect` reads depth
  there, but only MSAA has a resolve, and the sky does not support MSAA (its passes fail with uniform errors on 4.7
  and 4.8 alike), so nothing changes.
- Checked: the sunset shot and the flicker measure (p99 0.3) match 4.7.
