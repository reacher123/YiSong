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
