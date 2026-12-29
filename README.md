<p align="center">
  <img src="docs/media/hero-main.jpg" alt="空洞骑士羿之歌 · Hollow Knight YiSong" width="100%">
</p>

<p align="center">
  <strong>简体中文</strong>　·　<a href="README.en.md">English</a>　·　<a href="CHANGELOG.md">更新日志</a>　·　<a href="https://github.com/reacher123/YiSong/issues">反馈问题</a>
</p>

# 空洞骑士羿之歌

在《空洞骑士：丝之歌》里扮演《九日》的羿。迎着剑锋格挡，在敌人身上留下内伤，再贴一张符，把伤害一次引爆。遇见熟悉的铃铛、花苞和电锯，试试用太极踢借力。

**0.1.9.1 · 贴符与无量修复**　·　Windows x64　·　Steam 单人游戏　·　须在本机安装《丝之歌》和《九日》

## 下载与安装

| 下载 | 适合谁 | 下一步 |
| --- | --- | --- |
| **[中文安装包 ↓](https://github.com/reacher123/YiSong/releases/latest/download/YiSong-0.1.9.1-zh.zip)** | 第一次安装，或从旧版更新 | 完整解压，打开 `空洞骑士羿之歌-模组管理.exe` |
| **[English installer ↓](https://github.com/reacher123/YiSong/releases/latest/download/YiSong-0.1.9.1-en.zip)** | English UI and guide | Extract the whole ZIP and open `YiSong-Setup.exe` |
| [Nexus Mods 手动版](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files) | 已有模组环境，愿意手动准备资源 | 先看[前置清单与准备命令](docs/nexus.md) |

1. 关闭两款游戏，备份《丝之歌》存档。安装器会使用正式档，建议第一次用空槽开局。
2. 核对两个游戏的路径，点击 **一键安装**。已有管理器版就选 **一键更新**。首次准备会短暂启动隔离的《九日》，请等待完成。
3. 从 Steam 启动《丝之歌》。落地按提示喝药，向左走找山海 9000。默认按 <kbd>F7</kbd> 切换羿和大黄蜂。

> [!IMPORTANT]
> 两种安装方式选一种。仓库的 Code → Download ZIP 和 Release 里的 Source code 只含源码。安装前先看[版本与存档说明](docs/install.md)，从 0.1.5 升级可保留原档。

[看图安装与卸载](docs/install.md)　·　[所有版本](https://github.com/reacher123/YiSong/releases)　·　[启动排错](docs/help.md)

## 第一次玩，怎么选？

| 经典模式 · 跟着探索成长 | 满级羿 · 直接研究打法 |
| --- | --- |
| ![羿在钟楼空中释放乾坤剑](docs/media/temple.jpg) | ![羿与蕾丝交锋](docs/media/counter.jpg) |
| 从 5 格血、1 格气、4 点算力起步。用甲壳碎片学经络，前 28 件不同的计数工具各送一枚玉。 | 在新档模式页选择。羿开局拥有全部经络、28 枚玉和 11 点算力，自行配装。大黄蜂照常成长。 |
| [新手路线与收集收益](docs/route.md) | [三种符法与配装示例](docs/combat.md) |

## 一挡，一贴，一爆

| 迎击 | 追击 |
| --- | --- |
| ![羿在针阵之间挥剑](docs/media/duel.jpg) | ![羿在炽焰之父的火焰上方腾空](docs/media/pyre.jpg) |
| 面朝来招，按 <kbd>O</kbd> 格挡攒气。学会太极踢后，在空中按同一个键。遇到投技，站稳蓄满无量再松手。 | 按 <kbd>J</kbd> 连斩，长按蓄力。靠近敌人按住 <kbd>H</kbd> 贴符引爆，远处用 <kbd>Y</kbd> 射箭。 |

<kbd>N</kbd> 切符法　·　<kbd>P</kbd> 换箭　·　<kbd>U</kbd> 喝药　·　<kbd>Esc</kbd> 打开 ModMenu 调整键位和手感

想试试《九日》的地面出剑步法或仙步冷却？两项开关可以分别打开。还可调节格挡窗口、无量保护时间、格挡击退、剑伤和箭伤。[查看默认值和改键规则](docs/settings.md)

## 攻略与资料

| 想了解什么 | 从这里看 |
| --- | --- |
| 丝之矛、十字绣、纹章、丝轴和制造金属给羿什么？ | [开荒路线](docs/route.md) · [完整成长表](空洞骑士羿之歌-使用说明.md#探索与成长) |
| 什么时候能连放无量？行云流水怎么解锁？ | [战斗与配装](docs/combat.md) · [36 项经络和 28 枚玉](空洞骑士羿之歌-技能与玉石.md) |
| 能踢哪些机关？滑箱、双钟、钓索和音乐盒怎么过？ | [机关速查](docs/route.md#机关速查) |
| 不同气力、强化和背袭各有多少伤害？ | [伤害对照](设计/羿之歌伤害表.md) · [完整组合 CSV](设计/羿之歌伤害表.csv) |
| 游戏里看不到羿、没有新玉，或者按键冲突？ | [常见问题与反馈](docs/help.md) |

### 0.1.9.1 · 贴符与无量修复

贴符起手时保留原来的气力显示，等动作结束再一次扣除。贴空或提前取消仍耗一气。喝药或无量反击收招时，可以提前按住格挡。等羿站稳、蓄满，再松开反击。短按后松手不会自动反击。

已经装过 0.1.9.1 的玩家，下载新安装包后仍可点**一键更新**。使用 N 网轻量版时，请选 **Silk YiSong 0.1.9.1 - Input Fix**。[完整更新记录](CHANGELOG.md)

---

[玩家手册](空洞骑士羿之歌-使用说明.md)　·　[代码与构建](BUILD.md)　·　[第三方组件](NOTICE.md)　·　[English guide](README.en.md)

非官方同人模组，与 Team Cherry 和赤烛游戏无隶属关系。游戏内容归各自权利人所有。实机画面中可能包含其他模组的首领血条。
