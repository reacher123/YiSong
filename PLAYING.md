# Playing YiSong 0.2.0

[Status effects and saves](docs/conditions.en.md) · [0.2.0 changes](CHANGELOG.md) · [Xbox PC preview](docs/xbox.md)

## Interaction tips for the 0.1.9.1 revision

- Strike **rail crates** from the side to slide them across. Swing in the air just beneath a crate to push it up. Use Tai-Chi Kick or Skull Kick on top to push it down. Each crate follows its original rails.
- To **chain kicks**, bounce from a saw, fan or bell that accepts a downstrike. Steer towards the upper bell at the Citadel and kick a second time. No double jump is needed. Blooms and red bounce pods also work at close range. Approach sharp hazards from above.
- At a **music box**, stand on the switch, listen to the sequence, then use a sword swing or either kick on each note. One swing plays one note. Step on the switch again to retry a mistake. After three rounds, move to the reward pedestal and press Up.
- In the **Putrified Ducts**, a sword swing through a fishing line makes the creature retract it. Cutting the line alone leaves its owner unharmed.
- **Homing arrows** turn along solid surfaces and can reacquire a target during the remaining flight time. Each enemy has a separate hit interval. Walls block tracking.
- **Unbounded Counter** stops Trobbio's tornado grab. You still need to handle a delayed explosion separately. A bound Beastfly can resume its dive or charge after the bind ends.

To update from either earlier 0.1.9.1 build, close the game and choose Update in the new installer. Keep your settings and saves.

## Controls

| Action | Default | In play |
|---|---|---|
| Parry | O | Face the incoming hit. Hold on the ground and release at full charge for Unbounded Counter. |
| Attack | J | Tap for three cuts, hold and release for Charged Strike. Attack down in the air for Skull Kick. |
| Talisman | H | The meter updates at the end. Missing still costs 1 Qi. Channel or release according to style. |
| Cycle style | N | Switch between learned styles. |
| Heal | U | Stand still. Interruption consumes the dose. |
| Bow | Y | A tap completes the draw and shoots automatically. |
| Cycle arrow | P | Switch between unlocked types. |
| Switch hero | F7 | Hornet retains her learned abilities and bindings. |

Use Esc and ModMenu or edit BepInEx/config/local.yisong.cfg while the game is closed. Mouse0 through Mouse4 map to left, right, middle and the first two side buttons. Reusing another Yi binding swaps them. Shared actions such as jumping, movement and Needolin take priority. Tutorials read your assigned buttons.

## Classic

Start with 5 masks, 1 Qi, 2 pipe charges healing 1 mask each, 4 computing units, no jades and 2 arrows. Rest at benches to refill supplies. Use the inventory Skills and Jades tabs. Move with direction keys and confirm with Jump. Prerequisites still apply to free unlocks.

| Find | Reward |
|---|---|
| Silkspear | Tai-Chi Kick. Parry above a target to bounce. |
| Cross Stitch | Unbounded Counter. Hold your parry key and release during the tutorial. |
| Dash and double jump | Dash includes air dash. Cloud Leap follows double jump. A successful kick restores air actions. |
| Thread Storm, Sharpdart, Rune Rage or Pale Nails | Two free skill purchases per art, up to eight. |
| Needle upgrades | Automatically light the two Blade nodes on upgrades 1 and 3, then 2 and 4 respectively. |
| Mask shards | Every four add one mask, up to ten. |
| New base crests | One computing unit each, up to eleven. Crest upgrades and tool slots do not count. |
| First 28 distinct eligible tools | One jade per tool in [reward order](SKILLS.md). Tool upgrades do not count again. |
| Complete spools | Odd spools add a dose. Even spools increase healing by 0.2 masks. At ten, seven doses heal two masks each. |
| Craftmetal | Unlock Explosive and Tracking, then rotate Cloud, Explosive and Tracking up to level 3. Capacity rises at 2, 4 and 6 pieces to 5 shots. Existing saves count pickups and purchases even after the metal is spent. |

Hornet keeps tools and story rewards. Use her for gates that still require a specific native action.

## Max Yi

Choose this mode on a new save. Yi starts with all 36 skills, 28 jades, 11 computing units, 10 masks, 7 double-strength doses, all arrows at level 3 and 5 shots. Equip jades yourself. Yi also starts with dash, double jump, wall cling and Clawline. Collectibles advance Hornet normally without granting duplicate Yi rewards.

## Combat

Early physical parries gain Qi but cause internal damage. Precise parries avoid it. Ordinary parry and Tai-Chi Kick protect against physical attacks for 0.30 seconds after success. Use Unbounded Counter for grabs, magic and void attacks. Unbounded Counter protection defaults to 0.40 seconds and ranges from 0.30 to 0.52 in steps of 0.01. Both kicks rebound from downslashable spikes. Tai-Chi Kick drives Yi down after overhead strikes and diving thrusts. Countering a designated boss throw clears stagger buildup and triggers one stagger. Terrain resets still apply.

Qi Blast spends up to 3 Qi. Water Flow detonates automatically. Full Control detonates when released. Every 4 Qi spent across styles restores one dose. Drinking restores missing health first. With half a mask missing and a one-mask dose, the remaining half removes 12 points of internal damage. Reciprocation Jade transfers up to 30 points to a living attacker as space allows. Ownerless shots cannot receive a transfer.

## Updating and removing

Close both games. Rescan and choose Update in the desired edition. Use Browse to relink Nine Sols if moved. Known 0.7.2–0.7.7 builds require their original receipt. Run the new setup from the old project root or remove the old installation with its own manager first. Receipts and backups for new installations are under %LOCALAPPDATA%/YiSong/Receipts. The cache is under %LOCALAPPDATA%/NineWeave. Uninstall preserves saves and pre-existing files. Review other mods before removing shared dependencies installed by YiSong. Changed configuration is backed up. Existing third-party translations are preserved.

## Troubleshooting

- Unknown build or missing receipt — restore the matching installer and receipt. Avoid overwriting a manually installed plugin.
- Missing data — verify both game paths. Close Nine Sols and check for an existing loader. Keep the complete setup folder together.
- Mixed languages — select the matching base game language. An existing ModMenu translation remains under your control.
- Report the game and mod versions, scene, mode, equipped jades, input sequence and timestamps. Remove personal paths from logs and keep saves private.

# 0.1.8

- 仙步、三元剑可在模组设置中分别切回九日规则，默认均关闭。仙步基础冷却 1 秒，速落玉缩短至 0.75 秒并允许下冲。空冲落地刷新。地面三元剑仅保留招式踏步，空中交替前两剑，最多连击四次。剑伤倍率也适用于乾坤剑。
- 无量蓄满后可转垫步、贴符或出剑，格挡成功和符爆增加轻微震动。调整爬墙、蓬蓬裙、织忆弦针、上冲、雕像学习动作及隐藏墙交互。牢狱逻辑不变。
- Two independent Nine Sols options for dodge and sword combat are off by default. Dodge cooldown is 1 s or 0.75 s with the downward dodge jade. Landing refreshes air dodge. Ground slashes step forward without free movement. Air slashes alternate twice. The sword multiplier includes charged strikes.
- Cancel a prepared counter into a dodge, talisman or slash. Added subtle camera feedback, updated traversal and statue animations, and improved hidden-wall contacts. Prison rules are unchanged.


## 无量衔接 · Counter timing

- 缩小蓬蓬裙。三元剑按动作轨迹踏步，乾坤剑修正单位换算。原作三元剑模式支持在收招前短按跳跃。
- 从持续按住格挡算起，约 333 毫秒进入无量准备。准备第 5 帧前松手取消，第 5 至 10 帧提前松手会在蓄满时释放，第 10 帧起可保持格挡并转垫步、贴符或普攻。松手进入防御后不能立即垫步。保留本模组的无量成功硬直和神手玉接续设置。
- Smaller glider. Restored sword movement from motion tracks and fixed the charged lunge scale. Nine Sols sword mode buffers jumps through recovery.
- Hold parry for about 333 ms to start preparing Unbounded Counter. Release before frame 5 to cancel or from frame 5 to 10 to queue the counter. From frame 10, keep holding and dodge, use a talisman or slash to branch out. Releasing into defense commits to it. The existing successful counter recovery and chained counter timing remain in effect.


## Movement and aiming in 0.1.9

- Swing while holding jump and steer in the air. With Nine Sols sword mechanics enabled, a jump after the third ground strike starts the first air swing. The four-hit air limit still applies.
- Aim with movement controls during the draw. Release selects one of eight directions. Neutral fires forward, wall slides fire away from the wall, and homing arrows continue to track after release.
- With Nine Sols dodge enabled, reverse direction as a roll ends. Keep holding forward and dash to sprint if the skill is unlocked. Downward dodge requires the jade.
- Yi uses his own sword charge after gliding. The upward launch keeps the native charge audio.

## Combat and traversal in 0.2.0

- Tai-Chi Kick now pushes Yi down at 14 units per second after an overhead parry. Hits from below still bounce him up. Both kicks trigger open jaw traps and send a downward nail hit to directional receivers on Library platforms. They also bounce and restore aerial moves when Yi overlaps a red pod or a Shellwood bloom.
- The HUD stays visible during the downward Needolin performance. The upward launch keeps its throwing pose after the needle leaves Yi's hand.
- Unbounded Counter stops spinning shells in both Driller encounters and against the smaller shooters. The two Drillers share one internal damage pool. Detonating a talisman on either one settles it once. Heavy shells still require Unbounded Counter.
- All three arrows and talisman styles can hit the active lanterns and core of the Pyre encounter. Homing arrows can lock onto vulnerable parts and follow Grand Mother Silk across damageable phase transitions.
- Fixed attack attribution for detached hazards such as Widow's bells. Counter damage goes to the boss that sent the attack.
