# YiSong 0.2.0 · Xbox PC / Game Pass 测试 1

**只测 Windows PC 本地安装。云游戏和主机不适用。** 这份安装器为 [Issue #1](https://github.com/reacher123/YiSong/issues/1) 增加了离线自检。商店版实际启动、读写进度和 Xbox 云同步仍待玩家验证。

![XGP 测试包管理器，示例路径](media/xbox-zh.png)

## 第一步可以只做自检

1. 正常保存，退出《丝之歌》和《九日》。如遇平台提示存档冲突，先停下，不要覆盖、删除或替换 `wgs` 下的文件。请勿改动 WindowsApps 权限。
2. 将整个 ZIP 解压到游戏目录之外的普通文件夹。保留 `Xbox-PC-Test.flag`。打开其中的管理器，确认窗口上方有 **XGP 测试**。
3. 核对两行程序路径。默认查找常见 XboxGames 目录。自定义库或混合安装请点浏览，在各自的安装文件夹选 `Hollow Knight Silksong.exe` 和 `NineSols.exe`。Xbox 应用通常在“管理”里的“文件”页提供浏览入口，可执行程序一般在 `Content` 下。
4. 点 **离线自检**。首次读取本机资源可能需要几分钟。仅准备本地缓存，不运行任何一款游戏，不向两款游戏目录安装文件，不读取存档。报告框可以复制，程序不会自动发送。
5. 请将结果框第一行和两款游戏的版本发到 [#1](https://github.com/reacher123/YiSong/issues/1)。仅有 `Check=PASS` 代表版本和资源读取通过。此时可以关闭窗口，尚未安装。

## 自检通过后，自愿继续

- 在 Vortex 或其他配置里只保留一份羿之歌。若已有加载器，先确认它在《丝之歌》可用。缺少完整版本的 BepInEx 5 或加载器异常时，建议先反馈自检报告。遇到权限或目录冲突就停下。
- 用同一管理器点安装或更新。安装会把插件及缺少的依赖写入《丝之歌》，不会启动《九日》。从 Xbox 应用启动《丝之歌》，先查标题、设置与键位。
- **进入游戏将正常使用平台的正式存档和云同步。** 只在你愿意测试写入且有空槽时，才用空槽新建普通档。可以只测试到主菜单。若选择继续，记录在长椅休息后正常退回菜单、重新读取这个测试槽时，经络、玉石和箭种是否一致。不要在已有进度上做试验。
- 卸载时先退出游戏，用同一管理器核对路径后卸载。它会按安装记录处理本次新增且未改动的文件，保留原有模组。若后装的模组也依赖这些前置，先核对依赖。
- 请只反馈自检行、游戏版本、是否有旧加载器、停在哪一步和脱敏后的报错。无需提交账号、存档、完整日志或云存档容器。出现同步冲突时停止测试。

## Check codes / 自检提示

| Check | 对应操作 / What to check |
| --- | --- |
| close-games | 先关游戏 / Close both games |
| silksong-path, nine-sols-path | 检查 EXE 和相邻的 Data 文件夹 / Check the executable and adjacent Data folder |
| silksong-version | 核对完整版本号 / Verify the build. Expected 1.1.33339, 1.1.33404 or 1.1.33502 |
| extract-outside-games | 解压到游戏目录外 / Extract outside both game folders |
| loader | 现有加载器需要核对 / Check the existing BepInEx 5 installation |
| package | 重新完整解压测试包 / Extract the entire test archive again |
| offline-read, cache | 核对《九日》本地资源是否完整及可读，保留错误码 / Check access to Nine Sols data and report the code |
| PASS | 离线检查通过 / Offline preparation succeeded. Launch and saves remain untested |

---

# Xbox PC test 1 · English

![Xbox PC preview showing sample paths](media/xbox-en.png)

Use locally installed Windows PC games. Console and cloud streaming are outside this test. This build targets [issue #1](https://github.com/reacher123/YiSong/issues/1). Store launch, save loading and Xbox sync still need testing on real installations.

1. Save normally and close both games. Extract the entire ZIP outside both game folders. Keep `Xbox-PC-Test.flag` next to the manager. Check that its title says **Xbox PC test**.
2. Browse to `Hollow Knight Silksong.exe` and `NineSols.exe`. Common XboxGames libraries are detected first. For custom or mixed installations, select the executables manually. In the Xbox PC app, use Manage → Files → Browse to find the accessible Content folder. Leave WindowsApps permissions unchanged.
3. Select **Verify**. The reader prepares a local cache without launching either game, installing into either game folder, or reading saves. This may take several minutes. Copy the first line of the report and both game versions into [#1](https://github.com/reacher123/YiSong/issues/1). Nothing is sent automatically. You may stop here.
4. A pass only checks offline preparation. If you opt in to testing installation, keep just one copy of YiSong, check any existing BepInEx 5 installation and select **Install** or **Update**. Stop on conflicts. Only Silksong receives the plugin and missing dependencies. Launch Silksong through Xbox and check the title and controls.
5. **Gameplay uses real platform saves and cloud sync.** Testing the title screen alone is useful. Only if you accept normal writes and have a free slot, start a fresh normal-mode file, rest at a bench, return to the menu and reload that same slot. Check skills, jades and arrows. Never replace an existing save for this test. If a sync conflict appears, stop without overwriting or editing `wgs`.
6. Close the game and use the same manager to uninstall. Check whether later mods depend on prerequisites that this installer added. Share only the report line, versions, the last step reached and any redacted error. Please keep accounts, full logs, game assets and saves private.
