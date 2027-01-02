[YiSong](../README.en.md)　/　Manual install　·　[简体中文](nexus.md)

# Manual setup from Nexus Mods

**[Get Silk YiSong 0.2.0 on Nexus](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files)** · [Commands and three required files](#prepare)

The tested Steam builds are `1.1.33339`, `1.1.33404` and `1.1.33502`.

## 1　Requirements

Close both games and back up Silksong saves. Remove a standalone installation using its own manager first. Load only one copy of YiSong.

**Xbox PC is experimental.** Browse each game in the Xbox app. Select the executable in its accessible `XboxGames` → `Content` folder. Custom libraries can be selected manually. Silksong must allow a local mod loader. Leave WindowsApps permissions unchanged. Setup reads Nine Sols assets offline without opening its game or saves. The platform handles saves and synchronization during play. Actual Store binaries, licensing and cloud saves are untested. If a conflict appears, quit without overwriting and leave `wgs` intact.

Install the following packages and their dependencies for Silksong. These are the versions used by this build.

- [BepInExPack_Silksong 5.4.2304](https://thunderstore.io/c/hollow-knight-silksong/p/BepInEx/BepInExPack_Silksong/v/5.4.2304/)
- [SilksongPrepatcher 1.3.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/SilksongPrepatcher/v/1.3.0/)
- [UnityHelper 1.2.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/UnityHelper/v/1.2.0/)
- [ModMenu 0.8.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/v/0.8.0/)

## 2　Copy the folder

Extract the provided manual package. Copy the entire `plugins/YiSong` folder to `BepInEx/plugins`. Keep all files in Prepare.

```text
Hollow Knight Silksong/
└─ BepInEx/
   └─ plugins/
      └─ YiSong/
         ├─ YiSong.dll
         └─ Prepare/
            ├─ Prepare.py
            └─ …
```

<a id="prepare"></a>

## 3　Prepare local resources

Install [Python 3.14 x64](https://www.python.org/downloads/windows/) with Tk and the py launcher. Download items 2 and 3 below. Keep both files intact.

Open PowerShell in `BepInEx/plugins/YiSong/Prepare`. Run these lines in order. Lines 1 and 2 create a local Python environment and install dependencies from PyPI. Run them once per machine. If a manager omits support files, use the complete Prepare directory extracted to a writable location.

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

The third command opens three numbered dialogs. Choose one file per dialog and click Open. Use Alt + Tab if needed. Select the intact ZIP last. Wait for **Ready** in PowerShell.

| # | File | Source |
| --- | --- | --- |
| 1 | `NineSols.exe` | Nine Sols game directory / 九日安装目录 |
| 2 | `wwiser.pyz` | [wwiser v20260808](https://github.com/bnnm/wwiser/releases/tag/v20260808) |
| 3 | `vgmstream-win64.zip` | [vgmstream r2168](https://github.com/vgmstream/vgmstream/releases/tag/r2168) |

Install the prerequisites only in Silksong. The new reader no longer asks for BepInEx.dll or winhttp.dll.

## 4　Language and maintenance

- `Auto` reads the Windows display language at startup. Close the game and set `Language` under `[General]` in `BepInEx/config/local.yisong.cfg` to `Chinese` or `English` to override it. Restart after changing it. Each language has its own binding section.
- Close the game before replacing the YiSong folder. After moving or updating Nine Sols, run the third command again from Prepare.
- To uninstall a manual copy, remove only `BepInEx/plugins/YiSong`. Other profiles may share `%LOCALAPPDATA%\YiSong\Profile` and `%LOCALAPPDATA%\YiSong\venv`. Leave shared dependencies, saves and caches intact.

---

[Install and update](install.en.md) · **Manual install** · [Progression](route.en.md) · [Combat](combat.en.md) · [Settings](settings.en.md) · [Help](help.en.md)
