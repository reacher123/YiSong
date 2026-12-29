# YiSong · 空洞骑士羿之歌

**Silk YiSong @VERSION@ - Input Fix**

贴符起手时保留原来的气力显示，等动作结束再一次扣除。贴空或提前取消仍耗一气。喝药或无量反击收招时，可以提前按住格挡。等羿站稳、蓄满，再松开反击。短按后松手不会自动反击。

Qi stays visible through the talisman dash and charge. The meter updates once when the move ends. A miss or early cancel still costs one Qi. Hold Parry while healing or recovering from Unbounded Counter to start the next charge as soon as Yi is ready. Release at full charge. A quick tap during recovery will not trigger another counter.

**Windows x64 · Steam · Single player · English / 简体中文**

Bring Yi’s parries, talismans and bow into Silksong. Switch back to Hornet with F7. Classic ties Yi’s abilities to exploration. Max Yi unlocks Yi’s kit at the start while Hornet keeps her own progression.

在《丝之歌》中用羿格挡、贴符、射箭，按 F7 切回大黄蜂。普通档通过探索解锁经络、玉石和弓箭。满级档开局解锁羿的能力，大黄蜂仍按原流程成长。

**First launch requires local preparation, even with a mod manager. 两款游戏都要安装。管理器安装后仍需手动准备一次资源。**

## Requirements / 环境

- Hollow Knight Silksong 1.1.33404 or 1.1.33502 and a local Steam copy of Nine Sols. Other versions are unverified.
- Close both games and back up saves. Silksong uses normal saves. Remove a previous standalone YiSong installation with its own manager first. Never load both editions.
- 关闭两款游戏，备份正式存档。支持《丝之歌》上述两个版本，需同时安装 Steam 版《九日》。旧独立安装版请先用原管理器卸载，不能并存。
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
4. The third command opens five numbered file dialogs. Select one file and click Open in each dialog. Use Alt + Tab if a window is behind PowerShell. Use a clean Windows x64 BepInEx pack for both loader files. The script checks the two archives, compiles local helpers with Windows .NET Framework, and briefly starts Nine Sols in an isolated session. It temporarily places Doorstop in the Nine Sols folder and removes it on exit. Existing Nine Sols loaders can block this step. Keep both games closed until **Ready**.
5. Launch the modded profile or start Steam for manual installs. Check `BepInEx/LogOutput.log` if YiSong is missing.

1. 用管理器安装，或手动将整个 `plugins/YiSong` 放进 `BepInEx/plugins`。若管理器没有保留脚本，另将原 ZIP 解压到可写目录，用里面的 `Prepare` 文件夹。
2. 安装带 Tk 和 py 启动器的 64 位 Python 3.14。按上方两个链接下载指定版本的 wwiser 和 vgmstream，保持原文件，不解压。
3. 在 `plugins/YiSong/Prepare` 文件夹打开 PowerShell，执行下面三行。前两行创建独立环境并从 PyPI 安装依赖，只需执行一次。
4. 第三行运行后会弹出五个编号窗口。每个窗口选一个文件，点「打开」进入下一步。窗口被遮挡时按 Alt + Tab 找到它。两个加载器文件请来自干净的 64 位 BepInEx 包。脚本会核对音频工具，在本机编译辅助程序并短暂启动隔离的《九日》。期间会临时放置 Doorstop 加载器，结束后移除。若《九日》已有加载器，准备会停止。请勿手动启动游戏，等待显示“准备完成”。
5. 从管理器启动相应配置，手动安装可从 Steam 启动。若没有羿的菜单，检查 `BepInEx/LogOutput.log` 和前置安装情况。

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

| # | File / 文件 | Location / 来源 |
|---|---|---|
| 1 | NineSols.exe | Nine Sols / 九日安装目录 |
| 2 | BepInEx.dll | BepInEx/core |
| 3 | winhttp.dll | Next to BepInEx / 和 BepInEx 文件夹并列 |
| 4 | wwiser.pyz | v20260808 |
| 5 | vgmstream-win64.zip | r2168 |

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
