# Local build / 本机构建

Windows x64, PowerShell 7, Windows PowerShell 5.1, .NET Framework 4.x compiler and Python 3.14 with the py launcher. Build against your local Steam copies of both games and a compatible BepInEx 5 installation. Tested on Steam 1.1.33339, 1.1.33404 and 1.1.33502. Work from the repository root.

1. Provide authorized local images at 开发/山海9000.png and 开发/向导补字.png. The latter is a 128 × 128 SDF atlas with the glyph at (24, 24), size 80 × 80. These files are deliberately absent from the source archive.
2. Prepare 临时/本机安装依赖 with the BepInEx 5.4.23.4 x64 loader, core and patchers, MonoDetour, SilksongPrepatcher, UnityHelper 1.2.0 and ModMenu 0.8.0 in BepInEx/plugins/ModMenu. The Chinese build also uses ModMenu.ChineseLocalization.dll and modmenu.zhcn.localization.cfg. Use clean dependency folders only. All files in this directory are installer inputs.
3. Install UnityPy 1.25.2 and Pillow 13.0.0 with dependencies into 临时/读库. Install PyInstaller 6.17.0 into 临时/打包库. Provide the vgmstream r2168 zip in 第三方 and unpack under 临时/vgmstream-r2168. Supply wwiser.pyz v20260808 and wwiser来源.json in %LOCALAPPDATA%/NineWeave/资源验证/工具 and its README in 开发/工具/wwiser-v20260808-README.md. The local metadata JSON should identify the upstream archive and digest. Review NOTICE.md first.
4. Supply the Steam common folder to both build steps. These commands create private local artifacts. Do not commit the build tree.

```powershell
$common = Read-Host 'Steam common folder'
./开发/打包/BuildHelpers.ps1 -Common $common -RebuildImporter -ErrorAction Stop
./开发/发行构建.ps1 -Common $common -Compile
```

For plugin development alone run ./开发/build.ps1 -Installed -Common $common and add -English for English. The English generator changes display strings and config labels without changing animation names. The installer translates recognized config keys when changing editions.

## 中文

仅编译插件需要两款游戏、本地 BepInEx、编译器和上列两张自备图片。打包还需准备读取器依赖、原始许可资料和干净的前置目录。项目按清单校验版本，不会自动联网获取依赖。构建脚本拒绝覆盖已有发布目录。完整构建前确认输入文件权限和版本，详细限制见 [NOTICE.md](NOTICE.md)。

## Nexus plugin / N 网轻量版

The bilingual plugin uses the same combat sources as the installers. First compile the English sources with the command above and `-English`. Supply your own 256 × 256 PNG at `开发/Nexus/icon.png`. From the repository root run the command below. The plugin and its preparation scripts are packaged separately from the local installer.

双语插件与安装器使用同一套战斗代码。先用上面的插件编译命令加 `-English` 生成英文源文件，自备 256 × 256 的图标放在 `开发/Nexus/icon.png`。在仓库根目录运行下面的命令。资源准备方法见 [N 网安装说明](docs/nexus.md)。

```powershell
py -3.14 -X utf8 开发/Nexus/package.py $common CHANGELOG.md
```

## 0.2.0

OfflineLayout.tsv contains the numeric bindings and menu labels needed by the reader. Leave the supplied table in place. Neither installer needs to start Nine Sols. The separate Xbox PC preview includes Xbox-PC-Test.flag beside the manager to enable offline verification. Each language uses the same matching plugin as the Steam ZIP. An offline pass does not establish Xbox save or launch compatibility.

本版离线读取界面映射，不要再使用旧的注入导出脚本。打包需要把完整第三方许可文件放到临时目录下的 Licenses 文件夹，包含 UnityDoorstop 对应源码。不得提交游戏目录、用户缓存、私有授权材料或存档。
