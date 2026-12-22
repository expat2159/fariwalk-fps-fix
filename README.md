# Fariwalk: The Prelude | Community patch for Windows

Unofficial patch for the tested **Steam Windows build of version 1.6**. Requires the installed game. The archive contains no game files or assets.

- **Katana:** fixes missed hits on the tree at high FPS.
- **Camera:** smooths horizontal movement while walking sideways, without changing collisions or mouse sensitivity.
- **Dialogue (new in v0.2.0):** press **Enter** or **numpad Enter** to advance one line. The key does not select answers.

## Install / roll back

1. Close the game. If you have **v0.1.0**, run **Rollback.cmd** first (either version can roll it back).
2. Download [the Windows ZIP](https://github.com/expat2159/fariwalk-fps-fix/releases/latest), not GitHub’s “Source code” archive, and extract the entire ZIP.
3. Run **Install.cmd** and launch the game normally through Steam.

Run **Rollback.cmd** while the game is closed to restore the original files. The installer does not change saves or download anything. It checks the exact Steam build before making changes and stops if files do not match.

To specify the game folder manually, run `FariwalkFPS.exe install "C:\path\to\Fariwalk - The Prelude"` (replace `install` with `check` or `rollback`).
Do not disable antivirus or bypass warnings. If you prefer not to run an unsigned executable, build it from source or cap the game at 60 FPS for the katana scene.

## Recovery

If a manual patch or another mod is already installed, restore the original files before installing. Back up your mods and use Steam’s **Properties → Installed Files → Verify integrity of game files** if needed. Steam can leave files it does not manage. Only after verifying the original DLLs, move the patcher’s leftovers out of the game’s `Managed` folder if present: `FariwalkCamera.dll`, `FariwalkFPS-installed.txt`, and the patcher’s `.fariwalkfps-original` backups. Keep other files. A Steam update may remove the fixes.

## Source and verification

`src/FariwalkFPS.cs` contains the installer, `src/FariwalkCamera.cs` the camera helper, and `src/DialoguePatch.cs` the Enter patch. `Build.ps1` takes the installed game folder and extracted Mono.Cecil NuGet folder. `Mono.Cecil.dll` is the net40 build of Mono.Cecil 0.11.6; see `Mono.Cecil.LICENSE.txt`. The camera helper references Unity assemblies without embedding them.

All three changes were tested in-game individually. The combined installer and rollback were tested against copies of the original Steam files. Other builds and platforms are untested. This is not an official AIHASTO or Volens Nolens Games release.

[Инструкция на русском](README.ru.md)
