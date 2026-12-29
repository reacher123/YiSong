[YiSong](../README.en.md)　/　Manual install　·　[简体中文](nexus.md)

# Manual setup from Nexus Mods

This guide covers the **Silk YiSong 0.1.9.1 - Input Fix** plugin. The lightweight package needs one local preparation pass, even with a mod manager. For guided setup use the [GitHub installer](install.en.md).

## 1　Requirements

Install both Steam games on Windows x64. Close both and back up your Silksong saves. Remove a previous standalone YiSong installation with its own manager. **Only one YiSong plugin should load.**

Install the following packages and their dependencies for Silksong. These are the versions used by this build.

- [BepInExPack_Silksong 5.4.2304](https://thunderstore.io/c/hollow-knight-silksong/p/BepInEx/BepInExPack_Silksong/v/5.4.2304/)
- [SilksongPrepatcher 1.3.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/SilksongPrepatcher/v/1.3.0/)
- [UnityHelper 1.2.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/UnityHelper/v/1.2.0/)
- [ModMenu 0.8.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/v/0.8.0/)

## 2　Copy the folder

Open [Nexus Files](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files), find **Silk YiSong 0.1.9.1 - Input Fix** and choose **Manual download**. Extract and copy the entire `plugins/YiSong` folder into `BepInEx/plugins`. Keep all the files in Prepare.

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

## 3　Prepare local resources

Install [64-bit Python 3.14](https://www.python.org/downloads/windows/) with Tk and the `py` launcher. Get files 4 and 5 below from the authors. Keep them intact, including the vgmstream ZIP. Use a clean Windows x64 BepInEx pack for files 2 and 3.

Open PowerShell in `BepInEx/plugins/YiSong/Prepare`. Run these lines in order. Lines 1 and 2 create a local Python environment and install dependencies from PyPI. Run them once per machine. If a manager omits support files, use the complete Prepare directory extracted to a writable location.

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

**The third command opens five Windows file dialogs, one at a time.** Select one file and click Open in each dialog. The title shows the step number and filename. If a window is behind the terminal, use Alt + Tab.

1. In Steam, right-click Nine Sols and choose Manage → Browse local files. Select NineSols.exe from that directory.
2. In a clean extracted BepInEx x64 pack, open BepInEx → core and choose BepInEx.dll. Go back up two folders and choose winhttp.dll next to the BepInEx folder.
3. Select the two downloaded tools in the order below. Keep the ZIP intact. Return to PowerShell and wait for **Ready** before launching Silksong. If you cancelled a dialog, rerun the third command.

| # | File | Source |
| --- | --- | --- |
| 1 | `NineSols.exe` | Steam → Nine Sols |
| 2 | `BepInEx.dll` | `BepInEx/core` |
| 3 | `winhttp.dll` | BepInEx x64 ZIP → `winhttp.dll` |
| 4 | `wwiser.pyz` | [wwiser v20260808](https://github.com/bnnm/wwiser/releases/tag/v20260808) |
| 5 | `vgmstream-win64.zip` | [vgmstream r2168](https://github.com/vgmstream/vgmstream/releases/tag/r2168) |

Preparation checks the two audio tools, builds local helpers, temporarily places Doorstop in the Nine Sols folder, starts an isolated Nine Sols session and removes the temporary loader on exit. An existing Nine Sols loader may block preparation. See [Troubleshooting](help.en.md).

## 4　Language and maintenance

- `Auto` reads the Windows display language at startup. Close the game and set `Language` under `[General]` in `BepInEx/config/local.yisong.cfg` to `Chinese` or `English` to override it. Restart after changing it. Each language has its own binding section.
- Close the game before replacing the YiSong folder. After moving or updating Nine Sols, run the third command again from Prepare.
- To uninstall a manual copy, remove only `BepInEx/plugins/YiSong`. Other profiles may share `%LOCALAPPDATA%\YiSong\Profile` and `%LOCALAPPDATA%\YiSong\venv`. Leave shared dependencies, saves and caches intact.

---

[Install and update](install.en.md) · **Manual install** · [Progression](route.en.md) · [Combat](combat.en.md) · [Settings](settings.en.md) · [Help](help.en.md)
