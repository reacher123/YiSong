[羿之歌](../README.md)　/　N 网手动安装　·　[English](nexus.en.md)

# 从 Nexus Mods 手动安装

仅适用于 **Silk YiSong 0.1.9.1 - Input Fix** 轻量插件。它不含安装器和游戏素材。第一次使用必须在本机准备资源，模组管理器下载也要完成这一步。想少装工具，选 [GitHub 安装器](install.md)。

## 1　检查环境

在 Windows x64 上安装 Steam 版《丝之歌》和《九日》，关闭两款游戏，备份存档。先用原管理器卸载已有的羿之歌安装器版。**不要让两份羿之歌同时加载。**

在《丝之歌》里装好以下前置和它们的依赖。链接指向本版使用的版本。

- [BepInExPack_Silksong 5.4.2304](https://thunderstore.io/c/hollow-knight-silksong/p/BepInEx/BepInExPack_Silksong/v/5.4.2304/)
- [SilksongPrepatcher 1.3.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/SilksongPrepatcher/v/1.3.0/)
- [UnityHelper 1.2.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/UnityHelper/v/1.2.0/)
- [ModMenu 0.8.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/v/0.8.0/)

## 2　放好插件目录

从 [Nexus Files](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files) 找到 **Silk YiSong 0.1.9.1 - Input Fix**，选择 **Manual download**。解压后将 `plugins/YiSong` 整个文件夹复制到游戏的 `BepInEx/plugins`。核对下面的目录层级，并保留 Prepare 中的全部文件。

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

## 3　准备本机资源

安装 [Python 3.14](https://www.python.org/downloads/windows/) 的 Windows 64 位版本，包含 Tk 和 `py` 启动器。提前下载下表第 4、5 项并保持原文件，**不要解压 vgmstream**。第 2、3 项来自干净的 Windows x64 BepInEx 包。

打开 `BepInEx/plugins/YiSong/Prepare`，在该文件夹中打开 PowerShell，依次运行。前两行会创建独立 Python 环境并从 PyPI 安装依赖，在同一台电脑只需执行一次。若管理器未复制辅助文件，可在原压缩包解出的完整 Prepare 文件夹内执行。

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

**第三行运行后会打开 Windows 文件选择框。** 前两行只负责安装环境。每个窗口只选一个文件，按右下角的「打开」继续。标题中的 1/5 到 5/5 表示进度。若窗口没有浮到最前，用 Alt + Tab 找到对应编号。

1. 在 Steam 库中右键《九日》，选择「管理 → 浏览本地文件」。在第一个选择框进入这个文件夹，选择 NineSols.exe。
2. 打开干净的 BepInEx x64 解压目录，进入 BepInEx → core 选择 BepInEx.dll。第三个窗口回到解压目录顶层，选择和 BepInEx 文件夹并列的 winhttp.dll。
3. 在下载目录分别选择下表的两个工具。最后一个文件直接选 ZIP。选完后回到 PowerShell，等待出现 **Ready / 准备完成** 再启动《丝之歌》。取消选择后，可重新执行第三行。

| # | 文件 / File | 位置 / Source |
| --- | --- | --- |
| 1 | `NineSols.exe` | Steam → Nine Sols |
| 2 | `BepInEx.dll` | `BepInEx/core` |
| 3 | `winhttp.dll` | BepInEx x64 ZIP → `winhttp.dll` |
| 4 | `wwiser.pyz` | [wwiser v20260808](https://github.com/bnnm/wwiser/releases/tag/v20260808) |
| 5 | `vgmstream-win64.zip` | [vgmstream r2168](https://github.com/vgmstream/vgmstream/releases/tag/r2168) |

脚本会校验两个音频工具、编译本地辅助组件，短暂启动隔离的《九日》，并在退出时移除临时放入的 Doorstop。若《九日》已有加载器，先看[排错](help.md)。使用配置管理器时，请启动装好这个插件的配置。

## 4　语言、更新与移除

- 插件的 `Auto` 在启动时读取 Windows 界面语言。关闭游戏，在 `BepInEx/config/local.yisong.cfg` 的 `[General]` 里把 `Language` 改成 `Chinese` 或 `English` 可以固定语言。重启生效。两套语言各有改键区。
- 更新前退出游戏，再更新对应的 YiSong 目录。《九日》更新或换路径后，在 Prepare 里重跑第三行命令。
- 手动移除时只处理 `BepInEx/plugins/YiSong`。其他配置可能共用 `%LOCALAPPDATA%\YiSong\Profile` 和 `%LOCALAPPDATA%\YiSong\venv`，请保留共享前置、缓存和存档。

---

[安装与更新](install.md) · **N 网手动安装** · [开荒路线](route.md) · [战斗与配装](combat.md) · [键位与手感](settings.md) · [常见问题](help.md)
