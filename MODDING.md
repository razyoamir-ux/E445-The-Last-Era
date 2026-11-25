# E445 mod support

E445 scans this folder on the player's machine:

`Application.persistentDataPath/Mods`

On Windows this is normally under the user's local application data folder (Unity's persistent data path). The exact path is shown in **Main Menu → مدیریت مادها**.

## Supported files

- `.e445mod` — preferred extension for an E445 mod AssetBundle.
- `.unity3d` — accepted legacy AssetBundle extension.

Bundles must be built with a compatible Unity **2020.3** editor and for the same target platform as the game. A Windows game needs Windows-compatible bundles.

## Prefab convention

1. Create the mod content as Unity prefabs.
2. Give every prefab intended to appear in-game a name beginning with `E445Mod_` (for example, `E445Mod_Statue`).
3. Assign the prefabs to an AssetBundle in the Unity Inspector.
4. Build the AssetBundle for the game's platform.
5. Copy the resulting bundle into the Mods folder.
6. Open **مدیریت مادها**, enable the mod, then restart the chapter.

Enabled bundles are loaded when a gameplay session starts. Prefabs are instantiated at the positions and rotations authored into the prefab. Keep modded content lightweight for low-spec PCs.

## Safety and limitations

- The loader does not load or execute DLL files.
- Only GameObject prefab assets with the `E445Mod_` prefix are instantiated.
- Mods are optional and disabled by default.
- A malformed, incompatible, or unsupported bundle may fail to load; the game logs a warning.
- This is an initial AssetBundle mod system, not support for arbitrary third-party scripting or workshop downloads.
