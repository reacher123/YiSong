<p align="center">
  <img src="docs/media/hero-main.jpg" alt="Hollow Knight YiSong · 空洞骑士羿之歌" width="100%">
</p>

<p align="center">
  <a href="README.md">简体中文</a>　·　<strong>English</strong>　·　<a href="CHANGELOG.md">Changelog</a>　·　<a href="https://github.com/reacher123/YiSong/issues">Report a problem</a>
</p>

# Hollow Knight YiSong

Play as Yi from *Nine Sols* in *Hollow Knight: Silksong*. Face an incoming strike, parry for Qi, then detonate a talisman to cash in internal damage. Use Tai-Chi Kick to bounce between bells, buds and saws.

**0.2.0 · Bay, status effects and recovery** · Windows x64 · Steam single player · Both Silksong and Nine Sols must be installed locally

## Download and install

| Download | Choose this for | Next step |
| --- | --- | --- |
| **[English installer ↓](https://github.com/reacher123/YiSong/releases/download/v0.2.0/YiSong-0.2.0-en.zip)** | First install or an update | Extract everything and run `YiSong-Setup.exe` |
| [中文安装包 ↓](https://github.com/reacher123/YiSong/releases/download/v0.2.0/YiSong-0.2.0-zh.zip) | 中文界面与说明 | 完整解压，打开 `空洞骑士羿之歌-模组管理.exe` |
| [Nexus Mods plugin](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files) | Manual setup in an existing mod environment | Follow the [dependency and preparation guide](docs/nexus.en.md) |

Tested on Steam **1.1.33339 / 1.1.33404 / 1.1.33502**. Xbox PC users can try the [separate preview](https://github.com/reacher123/YiSong/releases/tag/v0.2.0-xgp.1) after reading the [offline check guide](docs/xbox.md). Store launch and cloud sync are still unverified.

1. Close both games and back up your Silksong saves. YiSong shares your normal saves. A free slot is a good place to start.
2. Check both paths. Choose **Install** or **Update**. The first run reads local files without launching Nine Sols. Allow a few minutes.
3. Launch Silksong through Steam. After landing, follow the prompt to heal. Walk left to meet Shanhai 9000. Press <kbd>F7</kbd> to switch between Yi and Hornet.

> [!IMPORTANT]
> Choose one installation method. Avoid installing the manager build and manual plugin together. GitHub's Code → Download ZIP and Source code links are for developers. Players upgrading from 0.1.5 can keep their saves.

[Illustrated setup and removal](docs/install.en.md) · [All releases](https://github.com/reacher123/YiSong/releases) · [Troubleshooting](docs/help.en.md)

## Which mode should I choose?

| Classic · Explore and grow | Max Yi · Try a build right away |
| --- | --- |
| ![Yi lands a charged strike in midair](docs/media/temple.jpg) | ![Yi counters Lace](docs/media/counter.jpg) |
| Start with 5 masks, 1 Qi and 4 computing units. Spend shell shards on skills. The first 28 distinct eligible tools each grant a jade. | Select Max Yi when starting a new save. All skills, 28 jades and 11 computing units are available immediately. Equip your own build. Hornet progresses normally. |
| [First steps and milestones](docs/route.en.md) | [Three talisman styles and sample builds](docs/combat.en.md) |

## Turn a parry into an opening

| Defense | Follow-up |
| --- | --- |
| ![Yi swings through a volley of needles](docs/media/duel.jpg) | ![Yi above the flames of the Pyre](docs/media/pyre.jpg) |
| Face a strike and tap <kbd>O</kbd> for Qi. After unlocking Tai-Chi Kick, use the same button in midair. To stop a grab, charge Unbounded Counter on the ground and release on impact. | Tap <kbd>J</kbd> for a combo or hold to charge. Hold <kbd>H</kbd> nearby to attach and detonate your first talisman. Use <kbd>Y</kbd> for a distant target. |

<kbd>N</kbd> Cycle style · <kbd>P</kbd> Change arrow · <kbd>U</kbd> Heal · <kbd>Esc</kbd> Open ModMenu to rebind actions and tune combat

Optional Nine Sols movement and sword rules can be enabled independently. Adjust parry timing, counter protection, knockback, sword damage and bow damage in [combat settings](docs/settings.en.md).

## Guides and reference

| Question | Guide |
| --- | --- |
| What do Silkspear, Cross Stitch, crests, spools and Craftmetal unlock? | [Progression](docs/route.en.md) · [Player handbook](PLAYING.md) |
| How do I chain counters or unlock Water Flow? | [Combat and builds](docs/combat.en.md) · [36 skills and 28 jades](SKILLS.md) |
| How do I move a crate, reach the second bell or play a music box? | [Traversal tips](docs/route.en.md#traversal-tips) |
| How does damage change with Qi, upgrades and backstabs? | [Damage tables](BALANCE.md) · [All combinations, CSV](设计/羿之歌伤害表.csv) |
| Missing UI, jade rewards or key conflicts? | [Troubleshooting and reports](docs/help.en.md) |
### What changed in 0.2.0

A Water Flow talisman stays attached through a dash or wall slide. Quick Rise returns control after a hit during a cast. Stagger and hit-stop no longer eat through counter protection. Bounce off hanging lures in the fort and finish the captain fight even after a midair stagger.

Curses, infestation and confiscation each change Yi’s abilities. Clawline keeps its original route and uses a butterfly grapple. New live poses and voice cues cover the Phantom finisher, lake entry and arena descent. Prerecorded cinematics and the middle of the dive are unchanged.

[Status effects and saves](docs/conditions.en.md) · [Changelog](CHANGELOG.md)

---

[Build instructions](BUILD.md) · [Third-party notices](NOTICE.md) · [简体中文](README.md)

Unofficial fan project, unaffiliated with Team Cherry or Red Candle Games. Game content belongs to its respective owners. Some gameplay images show a boss health bar from another mod.
