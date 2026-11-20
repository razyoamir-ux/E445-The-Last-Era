# E445: THE LAST ERA — Godot migration

This is a parallel port. The original Unity project on `main` is untouched. The Godot implementation is isolated on `godot-port`.

## Target
- Godot 3.6.3, GLES2 renderer, Windows x64 export.
- No Unity license, Unity Hub, or paid runtime required.
- Persian text subtitles only for all character and boss dialogue.
- Preserve the eight-chapter story, branching chapter 7/8, three weapons, parry/dodge, blood fuel, V-Credits, upgrades, echoes, checkpoints, local save, settings, stats and 10-wave survival.

## Implemented foundations
- Main menu, pause menu, chapter selection and settings entry.
- First-person keyboard/mouse controller, sprint, jump, dash and overdrive.
- Procedural low-poly arena and chapter-specific objective marker placement.
- Three weapon slots, reload, hitscan damage, parry counter and weapon upgrade damage scaling.
- Enemy chase/melee, boss ranged pressure, boss health tracking and enrage threshold.
- Blood fuel and V-Credits rewards, echo/gate/terminal/shard/choice pickups.
- Local ConfigFile save for progression and player checkpoint snapshot.
- Persian subtitles, HUD, boss health readout and a basic survival wave loop.
- Godot Windows x64 export preset and GitHub Actions build workflow.

## Migration work still in progress
This is not yet a complete feature-equivalent release. The remaining work includes unique chapter geometry and scripted encounters, full boss-specific attacks, complete projectile and weapon behavior, objective gating and persistence, full upgrade shop, echo trials and one-time rewards, survival intermissions and champion waves, detailed audio/settings/stats UI, final transformation cinematic, launcher/installer, and end-to-end gameplay QA.

## Build
The GitHub Actions workflow `.github/workflows/build-godot.yml` exports Windows x64 without a Unity license. An artifact is only considered ready after the export job succeeds and the executable is smoke-tested.
