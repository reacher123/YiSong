# YiSong · 空洞骑士羿之歌

**Silk YiSong @VERSION@ · Offline preparation test build / 离线准备测试版**

本次测试覆盖贴符受击后的瞬起、硬直期间的格挡保护和特殊状态。首次使用本包请重新运行 Prepare.py，旧版指引里的五个选项已经改为三个。准备时不会启动《九日》或操作其存档。

This build changes Quick Rise after a hit during talisman use, parry protection during staggers and status effects. Run the included Prepare.py once, even after an upgrade. The offline reader asks for three files and never starts Nine Sols or opens its saves.

**Windows x64 · Steam · Xbox PC experimental / Xbox PC 实验支持 · English / 简体中文**

Bring Yi’s parries, talismans and bow into Silksong. Switch back to Hornet with F7. Classic ties Yi’s abilities to exploration. Max Yi unlocks Yi’s kit at the start while Hornet keeps her own progression.

在《丝之歌》中用羿格挡、贴符、射箭，按 F7 切回大黄蜂。普通档通过探索解锁经络、玉石和弓箭。满级档开局解锁羿的能力，大黄蜂仍按原流程成长。

**First launch requires local preparation, even with a mod manager. 两款游戏都要安装。管理器安装后仍需手动准备一次资源。**

## Requirements / 环境

- Install both games locally. Silksong builds 1.1.33339, 1.1.33404 and 1.1.33502 are supported on Steam. Xbox PC (Game Pass / Microsoft Store) requires accessible game files and a working Silksong mod loader. Xbox cloud saves and actual store binaries have not been tested. Do not change anything under WindowsApps or wgs.
- Close both games, back up your Silksong saves, and remove any existing standalone YiSong installation with its manager first. Load only one copy.
- 本机需安装两款游戏，关闭后备份《丝之歌》存档。Steam 版支持上述三个版本。Xbox PC 需要可读的游戏目录和能运行的《丝之歌》模组环境，尚未实测商店游戏和云存档。不要改动 WindowsApps 或 wgs。已装管理器版请先用原管理器卸载，避免重复加载。

- Install these packages and their dependencies through Thunderstore. 手动安装同样需要以下前置及其依赖。
  - [BepInExPack_Silksong 5.4.2304](https://thunderstore.io/c/hollow-knight-silksong/p/BepInEx/BepInExPack_Silksong/v/5.4.2304/)
  - [SilksongPrepatcher 1.3.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/SilksongPrepatcher/v/1.3.0/)
  - [UnityHelper 1.2.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/UnityHelper/v/1.2.0/)
  - [ModMenu 0.8.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/v/0.8.0/)

## Updating from the Nexus plugin / 从 N 网轻量版更新

Close both games. Replace the old plugins/YiSong folder, keeping your config, saves and prepared profile. Use only one copy. If resources are missing, rerun Prepare.py as described below. This package is for manual installation and does not include an installer or game assets.

关闭两款游戏，替换原 plugins/YiSong 文件夹，保留配置、存档和已准备的资源。不要同时加载两份插件。如有资源缺失，按下文重新运行 Prepare.py。本包为手动安装版，不包含安装器和游戏素材。

## Install / 安装

1. Use your mod manager or copy the entire `plugins/YiSong` directory into `BepInEx/plugins`. If your manager omits support files, extract the original ZIP outside the game and use its `Prepare` folder.
2. Install 64-bit Python 3.14 with Tk and the py launcher. Download [wwiser.pyz v20260808](https://github.com/bnnm/wwiser/releases/tag/v20260808) and [vgmstream-win64.zip r2168](https://github.com/vgmstream/vgmstream/releases/tag/r2168) from the authors. Keep both files intact.
3. Open PowerShell in `plugins/YiSong/Prepare` and run the commands below. The first two commands create a separate environment and install Python libraries from PyPI. Skip those two on subsequent runs.
4. The last command opens three dialogs. Pick the files listed below in order. Keep the ZIP intact. Wait for **Ready**. No BepInEx or Doorstop file from Nine Sols is needed. The reader checks both tools and compiles a local helper with .NET Framework.
5. Launch Silksong through its usual platform or the modded profile. Check BepInEx/LogOutput.log if YiSong is missing. Use an empty slot for your first test.

1. 用管理器安装，或手动将整个 `plugins/YiSong` 放进 `BepInEx/plugins`。若管理器没有保留脚本，另将原 ZIP 解压到可写目录，用里面的 `Prepare` 文件夹。
2. 安装带 Tk 和 py 启动器的 64 位 Python 3.14。按上方两个链接下载指定版本的 wwiser 和 vgmstream，保持原文件，不解压。
3. 在 `plugins/YiSong/Prepare` 文件夹打开 PowerShell，执行下面三行。前两行创建独立环境并从 PyPI 安装依赖，只需执行一次。
4. 第三行会依次打开三个窗口，按下表选择文件。最后一项直接选 ZIP，等待“准备完成”。脚本会核对工具并用 .NET Framework 编译辅助程序。《九日》目录无需安装 BepInEx 或 Doorstop。
5. 从原平台或已启用插件的配置启动《丝之歌》。没有羿的菜单时检查 BepInEx/LogOutput.log 和前置。初次测试请使用空槽。

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

| # | File / 文件 | Location / 来源 |
|---|---|---|
| 1 | NineSols.exe | Nine Sols / 九日安装目录，Xbox PC 选择 XboxGames/Nine Sols/Content |
| 2 | wwiser.pyz | v20260808 |
| 3 | vgmstream-win64.zip | r2168 |

## Controls / 默认按键

| F7 | J | O | H | N | U | Y | P |
|---|---|---|---|---|---|---|---|
| Switch 切换 | Sword 三元剑 | Parry 格挡 | Talisman 贴符 | Style 符法 | Heal 喝药 | Bow 射箭 | Arrow 箭种 |

Hold O on the ground and release at full charge for Unbounded Counter once learned. Equip jades and unlock skills in the inventory. Change bindings in ModMenu. Auto uses the Windows UI language at startup. Changing Silksong’s language alone does not change YiSong. Set `Language` under `[General]` in `BepInEx/config/local.yisong.cfg` to `Auto`, `Chinese` or `English` and restart. Each language has its own control section. Base-game text and third-party menus keep their own language settings.

习得无量反击后，在地面长按 O 蓄满并松开。背包可装备玉石、解锁经络。ModMenu 支持改键。默认 Auto 在启动时读取 Windows 界面语言。只修改《丝之歌》的语言不会改变羿之歌的语言。在上述配置文件的 `[General]` 下修改 `Language` 并重启。中英文各有独立按键配置。游戏本体和第三方菜单的语言由各自设置控制。

## Update and remove / 更新与卸载

Update through the manager or replace the YiSong folder while the game is closed. Run preparation again after moving or updating Nine Sols. Remove the package through the manager or remove only `BepInEx/plugins/YiSong` for a manual installation. Shared cache and Python environment remain in `%LOCALAPPDATA%\YiSong\Profile` and `%LOCALAPPDATA%\YiSong\venv`. Keep them if another profile uses them. Do not remove shared dependencies or saves.

关游戏后通过管理器更新或替换 YiSong 文件夹。移动或更新《九日》后重新准备资源。卸载时通过管理器移除，手动安装只移除 `BepInEx/plugins/YiSong`。确认其他配置不再使用后，才可另行清理上述缓存和 Python 环境。请保留存档和共用前置。

## Credits and limitations / 致谢与限制

Unofficial fan project. Nine Sols by Red Candle Games. Hollow Knight Silksong by Team Cherry. Thanks to BepInEx, Doorstop, HarmonyX, Mono.Cecil, Silksong modding contributors, MonoDetour, UnityPy, Pillow, wwiser and vgmstream. Code, translations and packaging were developed with OpenAI Codex (GPT-6). Cover adapted from the project owner's supplied image. Game rights remain with their respective owners. Other gameplay mods, long sessions and future patches may cause conflicts or stutter. Please include versions, scene and redacted logs in reports.

本项目为非官方同人模组。代码、翻译和打包使用了 OpenAI Codex 辅助。封面由项目方提供的图片调整。游戏及相关素材权利归原权利人。其他战斗模组、长时间游玩或游戏更新可能引起冲突或卡顿。反馈时请附版本号、场景及去除个人路径的日志。
