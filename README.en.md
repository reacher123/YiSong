<p align="center">
  <img src="docs/media/hero-main.jpg" alt="Hollow Knight YiSong · 空洞骑士羿之歌" width="100%">
</p>

<p align="center">
  <a href="README.md">简体中文</a>　·　<strong>English</strong>　·　<a href="CHANGELOG.md">Changelog</a>　·　<a href="https://github.com/reacher123/YiSong/issues">Report a problem</a>
</p>

# Hollow Knight YiSong

Play as Yi from *Nine Sols* in *Hollow Knight: Silksong*. Face an incoming strike, parry for Qi, then detonate a talisman to cash in internal damage. Use Tai-Chi Kick to bounce between bells, buds and saws.

**0.1.9.1 · Combat input fix** · Windows x64 · Steam single player · Both games must be installed locally

## Download and install

| Download | Choose this for | Next step |
| --- | --- | --- |
| **[English installer ↓](https://github.com/reacher123/YiSong/releases/latest/download/YiSong-0.1.9.1-en.zip)** | First install or an update | Extract everything and run `YiSong-Setup.exe` |
| [中文安装包 ↓](https://github.com/reacher123/YiSong/releases/latest/download/YiSong-0.1.9.1-zh.zip) | 中文界面与说明 | 完整解压，打开 `空洞骑士羿之歌-模组管理.exe` |
| [Nexus Mods plugin](https://www.nexusmods.com/hollowknightsilksong/mods/1658?tab=files) | Manual setup in an existing mod environment | Follow the [dependency and preparation guide](docs/nexus.en.md) |

1. Close both games and back up your Silksong saves. YiSong shares your normal saves. A free slot is a good place to start.
2. Check the two game paths, then choose **Install** or **Update**. First setup briefly starts an isolated Nine Sols session to prepare the local cache. Let it finish.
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

### 0.1.9.1 · Combat input fix

Qi stays visible through the talisman dash and charge. The meter updates once when the move ends. A miss or early cancel still costs one Qi. Hold Parry while healing or recovering from Unbounded Counter to start the next charge as soon as Yi is ready. Release at full charge. A quick tap during recovery will not trigger another counter.

Use **Update** in the newly downloaded installer, even if your installed version also reads 0.1.9.1. On Nexus, choose **Silk YiSong 0.1.9.1 - Input Fix**. [Full changelog](CHANGELOG.md)

---

[Build instructions](BUILD.md) · [Third-party notices](NOTICE.md) · [简体中文](README.md)

Unofficial fan project, unaffiliated with Team Cherry or Red Candle Games. Game content belongs to its respective owners. Some gameplay images show a boss health bar from another mod.
