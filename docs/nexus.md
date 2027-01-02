[羿之歌](../README.md)　/　N 网手动安装　·　[English](nexus.en.md)

# 从 Nexus Mods 手动安装

**[在 N 网下载 Silk YiSong 0.2.0](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files)**　·　[直接查看准备命令和三个文件](#prepare)

Steam 版已验证 `1.1.33339`、`1.1.33404` 和 `1.1.33502`。

## 1　检查环境

先关闭两款游戏，备份《丝之歌》存档。已装独立版请用原管理器卸载，避免两份羿之歌同时加载。

**Xbox PC 实验支持**　可在 Xbox 应用中打开两款游戏的安装目录，选择 `XboxGames` 下各自 `Content` 文件夹中的程序。自定义库请手动选择。《丝之歌》需支持本机模组加载。无需修改 WindowsApps 权限。准备时仅从本机读取《九日》资源，不启动游戏，也不读写其存档。实际游玩由原平台负责保存与同步。商店版程序、授权及云存档尚未实机验证。遇到云存档冲突时，请先退出，勿覆盖或手动改动 `wgs`。

在《丝之歌》里装好以下前置和它们的依赖。链接指向本版使用的版本。

- [BepInExPack_Silksong 5.4.2304](https://thunderstore.io/c/hollow-knight-silksong/p/BepInEx/BepInExPack_Silksong/v/5.4.2304/)
- [SilksongPrepatcher 1.3.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/SilksongPrepatcher/v/1.3.0/)
- [UnityHelper 1.2.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/UnityHelper/v/1.2.0/)
- [ModMenu 0.8.0](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/ModMenu/v/0.8.0/)

## 2　放好插件目录

解压本次提供的轻量包，将整个 `plugins/YiSong` 复制到 `BepInEx/plugins`，保留 Prepare 里的所有文件。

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

## 3　准备本机资源

安装带 Tk 和 py 启动器的 [Python 3.14 x64](https://www.python.org/downloads/windows/)，下载下表第 2、3 项，保持原文件，不解压。

打开 `BepInEx/plugins/YiSong/Prepare`，在该文件夹中打开 PowerShell，依次运行。前两行会创建独立 Python 环境并从 PyPI 安装依赖，在同一台电脑只需执行一次。若管理器未复制辅助文件，可在原压缩包解出的完整 Prepare 文件夹内执行。

```powershell
py -3.14 -m venv "$env:LOCALAPPDATA\YiSong\venv"
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -m pip install UnityPy==1.25.2 Pillow==13.0.0
& "$env:LOCALAPPDATA\YiSong\venv\Scripts\python.exe" -B -X utf8 .\Prepare.py
```

第三条命令依次打开三个窗口。每次选中一个文件并点击「打开」。若看不到窗口，用 Alt + Tab 切换。最后直接选择 ZIP。等待终端显示 **Ready / 准备完成**。

| # | 文件 / File | 位置 / Source |
| --- | --- | --- |
| 1 | `NineSols.exe` | Nine Sols game directory / 九日安装目录 |
| 2 | `wwiser.pyz` | [wwiser v20260808](https://github.com/bnnm/wwiser/releases/tag/v20260808) |
| 3 | `vgmstream-win64.zip` | [vgmstream r2168](https://github.com/vgmstream/vgmstream/releases/tag/r2168) |

只在《丝之歌》安装前置。新版准备流程不再要求选择 BepInEx.dll 和 winhttp.dll。

## 4　语言、更新与移除

- 插件的 `Auto` 在启动时读取 Windows 界面语言。关闭游戏，在 `BepInEx/config/local.yisong.cfg` 的 `[General]` 里把 `Language` 改成 `Chinese` 或 `English` 可以固定语言。重启生效。两套语言各有改键区。
- 更新前退出游戏，再更新对应的 YiSong 目录。《九日》更新或换路径后，在 Prepare 里重跑第三行命令。
- 手动移除时只处理 `BepInEx/plugins/YiSong`。其他配置可能共用 `%LOCALAPPDATA%\YiSong\Profile` 和 `%LOCALAPPDATA%\YiSong\venv`，请保留共享前置、缓存和存档。

---

[安装与更新](install.md) · **N 网手动安装** · [开荒路线](route.md) · [战斗与配装](combat.md) · [键位与手感](settings.md) · [常见问题](help.md)
