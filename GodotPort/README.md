# E445: THE LAST ERA — Godot migration

This is a **parallel port**. Nothing under the original Unity project is deleted or overwritten.
The original source remains on `main`; this port lives on `godot-port`.

## Target
- Godot 3.6.3, GLES2 renderer, Windows 7+ export path.
- No Unity license, Unity Hub, or paid runtime is required.
- All character/boss dialogue remains Persian text subtitles only.
- Preserve the eight-chapter story, branching chapter 7/8, three weapons, parry/dodge, blood fuel, V-Credits, upgrades, echo collectibles, checkpoints, local save, settings, stats and 10-wave survival.

## Migration map
| Unity source | Godot port |
|---|---|
| E445Gameplay.cs | scripts/game.gd |
| E445Enemy.cs | scripts/enemy.gd |
| E445SaveSystem.cs | scripts/save_system.gd |
| E445Progression.cs | progress dictionary + upgrade functions (to finish) |
| E445Settings.cs | project settings + settings UI (to finish) |
| E445Audio.cs | generated audio cues (to finish) |
| E445Projectile.cs | projectile scene/script (to finish) |
| E445Menu.cs | menu layer in game.gd |

## Important
This is the initial conversion foundation, not yet a verified full feature-equivalent release. The original Unity implementation is retained intact. Remaining work includes chapter-specific geometry/objective logic, enemy/boss attack patterns and ranged projectiles, complete weapon/reload/parry/overdrive behavior, echo trials and one-time rewards, robust survival intermissions, full settings/audio/stats UI, final transformation sequence, and end-to-end testing.

## Build
The dedicated GitHub Actions workflow in `.github/workflows/build-godot.yml` exports a Windows build without a Unity license. Artifacts are not considered final until the workflow succeeds and the executable is smoke-tested.
