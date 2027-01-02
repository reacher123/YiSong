# 0.2.0

## 海湾、特殊状态与战斗恢复 / Bay, status effects and recovery

- 普通格挡、太极踢与无量反击的保护按战斗时间计算。敌人硬直、停帧和慢动作不再提前耗尽保护。同一道卷须持续碰到羿时不会在收招末尾再扣一次血。普通格挡和太极踢仍只保护物理伤害。
- 幽影教学与处决按场地台面逐帧对齐脚底。羿会压低身体收招、抬手挡光并起身。仪式、载具与记忆场景会跟随各自的原生动画阶段。
- 行云流水命中后，爬墙、冲刺或离开平台都能继续引爆。气力仍在贴符动作结束时结算。
- 修复贴符受击后用瞬起脱身却无法再操作的问题。现在由游戏完成受击收尾，落地后可以直接起跳、接剑。补换了独立音效表中的重伤喊声。
- 补齐劫掠者堡垒带刺悬球的反弹交互。修复蓝血船长在水面连续硬直后无法落海、低水位回不到甲板，以及场外遭受致命攻击后无法结算的情况。
- 飞针使用羿的钩索动作、蝶形索头和命中闪光。命中、牵引、耗丝和取消规则沿用原游戏。新特效需要重新准备本机素材，旧缓存仍可显示索线。
- 替换幽影处决、深渊入水及进入战场时的下落、记忆剪影、笼中挣扎和遇险回位等实时场景的人物层。两段之间的潜入动画保持原样。深渊携蕾丝起跳时保留同伴。预录视频保持原样。
- 寄生期间，喝药和弓箭上锁，气力上限最多三格。泡蛆期间每两次有效回气获得一格气，五秒内喝完两瓶药可清除泡蛆，两瓶都不回血。牢狱没收装备期间暂时停用弓箭、药瓶和玉石，普攻与乾坤剑保留六成攻击范围和一半伤害。解除对应状态后恢复能力和原配装。
- 补充实时动作、虚弱与对白语音，保留过场视频、环境声和配角声音。切回大黄蜂后恢复原有表现。
- 两种安装方式都离线读取《九日》资源。准备步骤不再启动《九日》或向其目录写入加载器。Steam 支持 1.1.33339、1.1.33404 和 1.1.33502。Xbox PC 为实验支持，尚未实测商店版本和云存档。请勿改动 wgs。

### English

- Guard, Tai-Chi Kick and Unbounded Counter protection now follows combat time through staggers, hit-stop and slow motion. An uninterrupted hit from a lingering tendril no longer deals damage again at the end of recovery. Guard and Tai-Chi Kick still only protect against physical attacks.
- Yi's feet now follow the bridge during the Phantom tutorial and finisher. He braces for the flash and rises as it fades. Ritual, travel and memory poses follow the host animation cues.
- Water Flow stays on its target after a wall slide, dash or departure from a platform. Qi is still charged when the casting motion ends.
- Fixed a loss of control when dashing out of hit recoil during a talisman cast. The game now finishes its recovery sequence before returning control. Heavy wound cries from the shared sound bank also use Yi's voice.
- Fixed bounces on spiked hanging lures in the fort. The captain can fall again after consecutive water staggers, reach the deck from low water and finish the fight on deck after a lethal hit outside the arena.
- Clawline uses Yi's grappling poses, a flying butterfly and a contact flash. Targeting, movement, silk cost and cancels are unchanged. Prepare local assets again to see the new effects. Older caches still show the tether.
- Added live character replacements for the Phantom finisher, the dive from the shore and the fall into the arena, memory silhouettes, cage escape and hazard recoveries. The underwater sequence remains unchanged on both visits. Lace stays visible during the final ascent. Pre-rendered videos are untouched.
- A curse locks the bow and pipe and caps Qi at three. While infested, every two successful Qi gains restore one charge. Finish two drinks within five seconds to clear the infestation. Neither drink heals. Confiscation temporarily disables the bow, pipe and jades and scales both sword attacks to 60% reach and 50% damage. The original loadout returns afterwards.
- Added live poses and voice cues for story actions, weakness and dialogue. Movie audio, ambience and NPC voices are preserved. Switching to Hornet restores the original presentation.
- Both installation paths now read local assets offline without launching Nine Sols or placing a loader in its folder. Steam builds 1.1.33339, 1.1.33404 and 1.1.33502 are supported. Xbox PC support is experimental. The Store binaries and Xbox cloud saves remain untested. Leave wgs untouched.

# 0.1.9.1

## 贴符与无量修复 / Combat input fix

贴符起手时保留原来的气力显示，等动作结束再一次扣除。贴空或提前取消仍耗一气。喝药或无量反击收招时，可以提前按住格挡。等羿站稳、蓄满，再松开反击。短按后松手不会自动反击。

- 一气贯通、行云流水和收放自如共用结算时机。行云流水在贴符收势时结算，无需等延迟爆炸。费用、伤害和每四气补药的规则不变。
- 长按期间保留预输入，仍须在地面蓄力。修正无量落空后残留的反击状态。神手玉的 200 至 520 毫秒接续窗口不变。
- N 网手动安装时，Prepare.py 会依次打开五个文件窗口，每次标明顺序和要选的文件。已完成资源准备的玩家可沿用缓存。
- 版本号仍为 0.1.9.1。下载新安装器后选择更新，或只替换 N 网轻量版的 plugins/YiSong 目录。请保留原配置和存档。

Qi stays visible through the talisman dash and charge. The meter updates once when the move ends. A miss or early cancel still costs one Qi. Hold Parry while healing or recovering from Unbounded Counter to start the next charge as soon as Yi is ready. Release at full charge. A quick tap during recovery will not trigger another counter.

- All three styles keep their damage, Qi costs and medicine conversion. Water Flow settles on attachment, before its delayed explosion.
- Holding Parry still requires ground contact to charge. An expired counter no longer leaves a stale counter state. The Divine Hand window remains 200–520 ms.
- The Nexus preparation tool identifies each of the five file dialogs by number and filename. Existing prepared profiles can be reused.
- Version 0.1.9.1 is unchanged. Use Update in the new installer or replace the Nexus plugins/YiSong folder. Keep your saves and configuration.

## 机关与战斗修订版 / Interaction and combat revision

版本号沿用 **0.1.9.1**。关闭游戏后运行对应语言的管理程序，选择更新。首版和补充版均可直接更新。本次无需新建存档。

- 太极踢和踢颅击可借机枢核心的电锯、滑箱和有下劈反应的风扇弹起。踢中机关后可立即衔接下一脚，圣堡钟道上方的两口钟可连续通过。踢空仍有间隔，踢机关不增加气力。
- 补上地下捷径的分离式电锯、回升中的碾压器、带轮灯、珊瑚石、音叉、吊饵和海湾孢子的原生下劈反应。孢子本体可以借力，爆炸仍有危险。
- 三元剑可推动低语书库滑箱。紧贴箱底时可用空中挥剑把箱子向上推。平砍腐殖渠的钓索会让怪物收绳，单独砍到绳子不会伤到本体。
- 用三元剑、太极踢或踢颅击敲响音乐盒。每击只奏一个音，敲错后可重新踩压板。音序、解锁动画和机心部件由游戏原本的谜题控制。
- 修复定身玉让兽蝇停在空中的问题。定身结束后恢复尚未结束的动作，换招时保留新动作的速度。
- 寻影箭接触地面后会转向，仍可重新锁敌。修复飞进大型目标后只造成一次伤害的问题。保留 5 秒追踪时限、同一目标约 0.30 秒的命中间隔和原来的每段伤害。
- 复核普通和苦痛特罗比奥的小旋风。无量反击可化解抓取，另起的延迟爆炸仍需单独应对。

This update keeps version **0.1.9.1**. Close the game, run the installer for your preferred language and choose Update. Both earlier 0.1.9.1 builds can be updated in place. Existing saves work.

- Tai-Chi Kick and Skull Kick can bounce off Cogwork saws, sliding crates and fans with a downward nail response. A successful traversal kick lets you kick the next bell immediately. A miss still has recovery. Scenery grants no Qi.
- Downward kicks also work on the split-trigger shortcut saws, rising presses, wheeled lamps, coral rocks, the tuning fork, hanging lures and saltspores. You can kick the spore itself. Its explosion is still dangerous.
- Use a sword swing on the side of a Whispering Vaults crate, or an airborne swing just below it to push it upward. Striking a hanging lure in the Putrified Ducts retracts the line without damaging its owner.
- A sword swing or either kick plays one note per attack in the music boxes. Step on the plate to retry a missed sequence. The game still handles the puzzle and Cogheart Piece reward.
- A bound Savage Beastfly can resume its dive. A new move keeps its own velocity when the previous move ends during a bind.
- Homing arrows turn on contact with solid ground and can find a target again. They can hit a large enemy repeatedly while inside its hurtbox. The five-second lifetime, per-hit damage and 0.30-second interval per target are unchanged.
- Verified Unbounded Counter against tornadoes in both Trobbio fights. A later explosion is a separate attack.

## 先前的补充版 / Earlier 0.1.9.1 update

- 补充版保留受伤后无敌期间的场景踢击，气球沿用原生牵引和上升。可从第一版 0.1.9.1 直接更新。
- This revision keeps traversal kicks active during damage immunity and uses the native balloon lift. The installer recognizes the first 0.1.9.1 build.

- 太极踢挡住上方及斜上方攻击后，下压初速度调整为每秒 14 个游戏单位。从下方袭来的攻击仍会让羿向上反弹。太极踢和踢颅击可触发张开的捕鼠夹。支持图书馆滑动平台的原生下劈判定。与猎人小径的红团子或甲木林的花苞重合时，两种踢击都能弹起并刷新空中动作。
- 下弦针演奏时保留羿的界面。上冲抛针后继续起跃，避免短暂切回蓄力姿势。
- 两场螺蝇战和普通、重型吐刺敌人都能用无量反击化解旋刃。双螺蝇共用内伤，贴中任一只都能结算，同一笔内伤只扣一次。重刺的多段抓取仍需无量反击。
- 炽焰之父的小灯和核心在可受击时接受三种弓箭、三种贴符和剑招。寻影箭能锁定亮起的受击部位，也能追踪仍处于可受击阶段的丝母。
- 修正黑寡妇召唤物等独立攻击的来源识别。格挡反击的内伤计入对应首领。

- Tai-Chi Kick now pushes Yi down at 14 units per second after an overhead parry. Hits from below still bounce him up. Both kicks trigger open jaw traps and send a downward nail hit to directional receivers on Library platforms. They also bounce and restore aerial moves when Yi overlaps a red pod or a Shellwood bloom.
- The HUD stays visible during the downward Needolin performance. The upward launch keeps its throwing pose after the needle leaves Yi's hand.
- Unbounded Counter stops spinning shells in both Driller encounters and against the smaller shooters. The two Drillers share one internal damage pool. Detonating a talisman on either one settles it once. Heavy shells still require Unbounded Counter.
- All three arrows and talisman styles can hit the active lanterns and core of the Pyre encounter. Homing arrows can lock onto vulnerable parts and follow Grand Mother Silk across damageable phase transitions.
- Fixed attack attribution for detached hazards such as Widow's bells. Counter damage goes to the boss that sent the attack.

# 0.1.9

- 修正持续跳跃反复取消空中剑的问题，补上第三剑起跳接空中普攻、上升气流、下弦织忆和上冲蓄势动作。羿的蓄剑与大黄蜂的织针蓄力分开。
- 拉弓时跟随共用方向键，离弦时确定八方向射线。仙步模式修正反向衔接与空冲结束后的下落，速落玉下冲移除宿主的冲刺光效。
- Holding jump no longer cancels air attacks. Added updraft, memory performance and charged launch poses. Yi uses his own sword charge while gliding.
- Aim with shared movement controls during the draw. Release sets the eight-way firing direction. Adjusted reversals and falling after Nine Sols dodges. Removed the duplicate host dash effect on downward dodges.

# 0.1.8

- 缩小蓬蓬裙。三元剑按动作轨迹踏步，乾坤剑修正单位换算。原作三元剑模式支持在收招前短按跳跃。
- 从持续按住格挡算起，约 333 毫秒进入无量准备。准备第 5 帧前松手取消，第 5 至 10 帧提前松手会在蓄满时释放，第 10 帧起可保持格挡并转垫步、贴符或普攻。松手进入防御后不能立即垫步。保留本模组的无量成功硬直和神手玉接续设置。
- Smaller glider. Restored sword movement from motion tracks and fixed the charged lunge scale. Nine Sols sword mode buffers jumps through recovery.
- Hold parry for about 333 ms to start preparing Unbounded Counter. Release before frame 5 to cancel or from frame 5 to 10 to queue the counter. From frame 10, keep holding and dodge, use a talisman or slash to branch out. Releasing into defense commits to it. The existing successful counter recovery and chained counter timing remain in effect.

# 0.1.7

- 仙步、三元剑可在模组设置中分别切回九日规则，默认均关闭。仙步基础冷却 1 秒，速落玉缩短至 0.75 秒并允许下冲。空冲落地刷新。地面三元剑仅保留招式踏步，空中交替前两剑，最多连击四次。剑伤倍率也适用于乾坤剑。
- 无量蓄满后可转垫步、贴符或出剑，格挡成功和符爆增加轻微震动。调整爬墙、蓬蓬裙、织忆弦针、上冲、雕像学习动作及隐藏墙交互。牢狱逻辑不变。
- Two independent Nine Sols options for dodge and sword combat are off by default. Dodge cooldown is 1 s or 0.75 s with the downward dodge jade. Landing refreshes air dodge. Ground slashes step forward without free movement. Air slashes alternate twice. The sword multiplier includes charged strikes.
- Cancel a prepared counter into a dodge, talisman or slash. Added subtle camera feedback, updated traversal and statue animations, and improved hidden-wall contacts. Prison rules are unchanged.

# 0.1.5

- Restore full gain for distinct simultaneous Yi sounds. Keep duplicate suppression for identical clips within 45 ms.
- Reuse HUD object references and cache launch flags to reduce allocations during combat. Scene changes and hit pauses can still interrupt motion.

- 恢复羿的不同音效同时播放时的音量，保留 45 毫秒内同一音效去重。
- 缓存界面对象和启动参数，减少战斗中反复分配内存。换场和命中时仍可能出现短暂停顿。

# 0.1.4

- Move Yi's peak limiting to clip preparation and suppress duplicate one-shots within 45 ms. Keep the game's sound effects bus.
- Preload frequently used falling and combat sprites. Reuse HUD scan buffers. Scene loading may still stall during garbage collection.

- 载入素材时处理羿的音效峰值，合并 45 毫秒内重复触发的同一段短音效，保留游戏音效总线。
- 预载下落和常用战斗动作，复用界面扫描缓存。换场时仍可能因内存回收短暂停顿。

# 0.1.3

- Support Silksong 1.1.33502 and retain compatibility with 1.1.33404.
- Reduce Tracking damage per hit by another 20% before rounding. Talisman styles still unlock through the skill tree.

- 兼容《丝之歌》1.1.33502，保留 1.1.33404 支持。
- 追踪箭每段伤害在取整前再降低 20%。贴符方式仍通过经络树解锁。

# 0.1.2

- Countering a designated boss throw clears stagger buildup and triggers a single stagger. Ordinary grabs retain their normal counter rewards.
- Tai-Chi Kick now drives Yi downward on overhead and diving strikes, including overlapping Lace downstabs.

- 无量反制指定首领投技时，清零累计削韧并触发一次僵直。普通抓取保留原有反制收益。
- 太极踢接住上方、斜上方攻击或蕾丝下刺时快速下落。脚下反弹保持不变。

# 0.1.1

- Tai-Chi Kick and Skull Kick can rebound off downslashable spikes. An overhead Tai-Chi parry pushes Yi down.
- Unbounded Counter protection is adjustable from 0.30 to 0.52 seconds. The default is 0.40 seconds.
- Existing saves recover bow levels from Craftmetal pickups and purchases. Explosive arrows reach farther. Tracking arrows can hit repeatedly for up to five seconds at 80% damage per hit.

- 太极踢和踢颅击可反弹原生可下劈的地刺。太极踢挡住正上方或斜上方的攻击时向下受力。
- 无量反击成功后的保护时间可单独调整，默认 0.40 秒，范围 0.30～0.52 秒。
- 旧档按制造金属拾取和购买记录补齐弓箭。爆破箭扩大范围。追踪箭可持续追击最多 5 秒，每段伤害降低 20%。

# 0.1.0

First public numbering after private 0.7.x builds. The installer recognizes the recorded hashes of 0.7.2 through 0.7.7. Unknown builds are left untouched.

- Ground parry effects follow Yi during recoil.
- Reciprocation Jade transfers internal damage on successful counters, including projectiles with a valid owner.
- Healing spends the dose on missing health before clearing internal damage.
- Sword scaling now includes Charged Strike. Arrow types have equal damage at each level.
- English and Chinese UI, guides and setup. Both executable paths are editable after installation.

## 中文

- 地面格挡特效跟随击退位移，保留原有速度。
- 修复无量反击有主投射物时奉还玉漏结算。喝药先回缺血，余量回内伤。
- 乾坤剑共用三元剑倍率，三种箭同级同伤。
- 增加英文管理器、模组设置、山海对话、教学和经络玉石说明。更新时可以重新选择《九日》路径。

## Test scope / 验证范围

Isolated Windows tests covered startup, repeat conversations, healing, recoil, chained inputs and a live enemy debt check. The two reward pages were previewed in game. Installer tests used disposable targets. All boss move sets and a second clean PC remain unverified.

隔离新档测试覆盖开场、重复交谈、喝药、击退、连招和实敌内伤结算。双栏奖励页为游戏内预览。安装更新卸载使用临时目录验证。尚未穷举所有首领招式，也未在第二台干净电脑验证。
