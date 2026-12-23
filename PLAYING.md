# Playing YiSong 0.1.5

## Controls

| Action | Default | In play |
|---|---|---|
| Parry | O | Face the incoming hit. Hold on the ground and release at full charge for Unbounded Counter. |
| Attack | J | Tap for three cuts, hold and release for Charged Strike. Attack down in the air for Skull Kick. |
| Talisman | H | Costs 1 Qi at startup even on a miss. Channel or release according to style. |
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
