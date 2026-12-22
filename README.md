# Неофициальный патч для Fariwalk: The Prelude

[Русский](#русский) · [English](#english)

## Русский

Для проверенной **Steam-версии 1.6 на Windows**. Игра должна быть установлена. Оригинальных файлов и ресурсов игры в архиве нет.

- **Катана:** удары по дереву засчитываются и на высоком FPS.
- **Камера:** боковое движение стало плавнее. Столкновения и чувствительность мыши не меняются.
- **Диалоги (новое в v0.2.0):** **Enter** или **Enter на цифровом блоке** переводит к следующей реплике. Клавиша не выбирает варианты ответа.

### Установка и откат

1. Закрой игру. Если установлен **v0.1.0** или **v0.2.0**, новый установщик обновит его сам, без ручного отката.
2. Скачай [ZIP для Windows](https://github.com/expat2159/fariwalk-fps-fix/releases/latest), не архив «Source code» от GitHub, и распакуй его целиком.
3. Запусти **Install.cmd**, затем открой игру через Steam как обычно.

Для отмены закрой игру и запусти **Rollback.cmd**. Установщик не трогает сохранения и ничего не скачивает. Он проверяет версию файлов перед установкой и останавливается, если они не совпадают.

Чтобы указать папку игры вручную: `FariwalkFPS.exe install "C:\путь\к\Fariwalk - The Prelude"` (для проверки или отката замени `install` на `check` или `rollback`).
Не отключай антивирус и не обходи предупреждения. Если не хочешь запускать неподписанный EXE, собери установщик из исходников. Для сцены с катаной есть обходной вариант: ограничить игру до 60 FPS.

### Восстановление

Если уже установлен ручной патч или другой мод, перед установкой восстанови оригинальные файлы. Сохрани копии модов и при необходимости запусти проверку в Steam: **Свойства → Установленные файлы → Проверить целостность файлов игры**. Steam может оставить файлы, которыми он не управляет. Только после проверки оригинальных DLL перенеси из папки игры `Managed` остатки патча, если они есть: `FariwalkCamera.dll`, `FariwalkFPS-installed.txt` и резервные копии с окончанием `.fariwalkfps-original`. Другие файлы не трогай. Обновление игры через Steam может убрать исправления.

### Исходники и проверка

`src/FariwalkFPS.cs` содержит установщик, `src/FariwalkCamera.cs` код плавной камеры, а `src/DialoguePatch.cs` правку для Enter. Для `Build.ps1` нужны папка установленной игры и папка с распакованным NuGet-пакетом Mono.Cecil. В комплекте `Mono.Cecil.dll` для net40 из Mono.Cecil 0.11.6; лицензия в `Mono.Cecil.LICENSE.txt`. Код камеры ссылается на сборки Unity, но не включает их в архив.

Все три изменения по отдельности проверены в игре. Установка и откат полного набора проверены на копиях оригинальных файлов Steam. Другие сборки и платформы не проверены. Это не официальный релиз AIHASTO или Volens Nolens Games.

---

## English

Unofficial patch for the tested **Steam Windows build of version 1.6**. Requires the installed game. The archive contains no game files or assets.

- **Katana:** fixes missed hits on the tree at high FPS.
- **Camera:** smooths horizontal movement while walking sideways, without changing collisions or mouse sensitivity.
- **Dialogue (new in v0.2.0):** press **Enter** or **numpad Enter** to advance one line. The key does not select answers.

### Install / roll back

1. Close the game. If **v0.1.0** or **v0.2.0** is already installed, the new installer upgrades it directly; no manual rollback is needed.
2. Download [the Windows ZIP](https://github.com/expat2159/fariwalk-fps-fix/releases/latest), not GitHub’s “Source code” archive, and extract the entire ZIP.
3. Run **Install.cmd** and launch the game normally through Steam.

Run **Rollback.cmd** while the game is closed to restore the original files. The installer does not change saves or download anything. It checks the exact Steam build before making changes and stops if files do not match.

To specify the game folder manually, run `FariwalkFPS.exe install "C:\path\to\Fariwalk - The Prelude"` (replace `install` with `check` or `rollback`).
Do not disable antivirus or bypass warnings. If you prefer not to run an unsigned executable, build it from source or cap the game at 60 FPS for the katana scene.

### Recovery

If a manual patch or another mod is already installed, restore the original files before installing. Back up your mods and use Steam’s **Properties → Installed Files → Verify integrity of game files** if needed. Steam can leave files it does not manage. Only after verifying the original DLLs, move the patcher’s leftovers out of the game’s `Managed` folder if present: `FariwalkCamera.dll`, `FariwalkFPS-installed.txt`, and the patcher’s `.fariwalkfps-original` backups. Keep other files. A Steam update may remove the fixes.

### Source and verification

`src/FariwalkFPS.cs` contains the installer, `src/FariwalkCamera.cs` the camera helper, and `src/DialoguePatch.cs` the Enter patch. `Build.ps1` takes the installed game folder and extracted Mono.Cecil NuGet folder. `Mono.Cecil.dll` is the net40 build of Mono.Cecil 0.11.6; see `Mono.Cecil.LICENSE.txt`. The camera helper references Unity assemblies without embedding them.

All three changes were tested in-game individually. The combined installer and rollback were tested against copies of the original Steam files. Other builds and platforms are untested. This is not an official AIHASTO or Volens Nolens Games release.
