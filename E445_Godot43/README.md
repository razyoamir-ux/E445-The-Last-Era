# E445: The Last Era — Godot 4.3

An early 3D first-person action prototype built for Godot 4.3 Standard using the Compatibility renderer. Open this folder in Godot and run `scenes/Main.tscn`.

## Current playable prototype
- First-person camera, hitscan weapon, ammo and reload.
- Sprint-like movement, short forward dash (Q), slide (hold Shift), jump (Space).
- Industrial foundry arena built from low-cost procedural meshes.
- Armored sentry robots with a glowing core and simple chase/melee behavior.
- Three enemy waves, health/ammo HUD, pause and end-of-operation flow.
- Persian-first menu and mission UI, with an English menu toggle.
- Very Low and Low graphics profiles in the menu.

## Controls
- WASD: move
- Mouse: look
- Left mouse: fire
- Q: dash
- Hold Shift while moving: slide
- Space: jump
- R: reload
- Esc: pause

## Performance target
Godot 4.3 Compatibility renderer. The scene uses primitive meshes, unshadowed lights and small material counts to keep the prototype suitable for older hardware. Very Low and Low are starting profiles, not measured performance guarantees.

## Honest status
This is still a prototype, not a finished ULTRAKILL-scale game. The arena and enemies are procedural blockout assets. Custom character/weapon models, authored textures and normal maps, animations, sound, campaign levels, save/checkpoints, accessibility testing, runtime QA and final Windows exports are still outstanding. Export templates are required to produce EXE files.
