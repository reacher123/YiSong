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
