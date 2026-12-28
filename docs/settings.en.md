[YiSong](../README.en.md)　/　Settings　·　[简体中文](settings.md)
<img src="media/controls.jpg" alt="Chinese settings example with Parry on O and Talisman on U" width="640">

*This example uses custom bindings, both Nine Sols switches and 0.43 s of counter protection.*
# Controls and combat settings

Open **Esc → ModMenu → YiSong** and look under **Yi/Controls** and **Yi/Combat**. Try the next attack after a change. Updates keep your existing values. The defaults below apply to a fresh installation.

## Default keys

| Key | Action |
| --- | --- |
| <kbd>O</kbd> | Tap to parry. Once learned, tap in the air for Tai-Chi Kick or hold on the ground and release for Unbounded Counter. |
| <kbd>J</kbd> | Tap to slash. Hold and release for Charged Strike. |
| <kbd>H</kbd> / <kbd>N</kbd> | Apply, charge and detonate a talisman / cycle learned styles. |
| <kbd>Y</kbd> / <kbd>P</kbd> | Aim and shoot / cycle unlocked arrows. |
| <kbd>U</kbd> | Heal. The pipe restores missing health first, then internal damage. |
| <kbd>F7</kbd> | Switch between Yi and Hornet while you have control. |

### Can a key do different things for Yi and Hornet?

Yes. Say U is Hornet’s Bind key. Assign Yi’s Talisman to U and his Heal swaps to H. Switch back to Hornet and U still binds. Yi’s tutorial prompts follow his bindings.

- Use a keyboard or mouse. `Mouse0` through `Mouse6` correspond to left, right, middle, then the four side buttons.
- Movement, jump, dash, Clawline, Needolin, maps, inventory and pause are shared. If a conflict appears, choose another key. Esc and F2 are reserved.
- To edit settings manually, close the game and back up `BepInEx/config/local.yisong.cfg` first. Use the menu for a quick swap between two actions.

## Which timer should I change?

If your **parry misses**, increase the extra window. If an **Unbounded Counter connects** and a follow-up hit catches you, adjust its protection time. Neither changes the timing for chaining counters with a jade.

| Setting | Default | Range and step | Effect |
| --- | --- | --- | --- |
| Extra parry window | +0.05 s | 0–0.10 s by 0.01 | Adds time to Parry, Tai-Chi Kick and Unbounded Counter. Zero keeps the base window. |
| Unbounded Counter protection | 0.40 s | 0.30–0.52 s by 0.01 | Covers combat hits and grabs after success. Terrain resets still apply. |
| Sword damage | 1.5× | 1.0–2.0× by 0.1 | Ground and air slashes, the third slash’s wave and Charged Strike. Sprint slashes, Skull Kick and talismans are independent. |
| Bow damage | 1.5× | 1.0–2.0× by 0.1 | All three arrow types at every level. |

## Three independent switches

| Switch | Default | When enabled |
| --- | --- | --- |
| Parry knockback | On | Ground parries and counters push Yi away from the hit until he reaches a wall. A jade can soften the push on precise parries. |
| Nine Sols dash mechanics | Off | Ground dodge has a 1 s cooldown. Landing refreshes air dodge. The downward dodge jade unlocks a downward dash and cuts the cooldown to 0.75 s. |
| Nine Sols sword mechanics | Off | Ground slashes step forward and restrict free walking. You can steer in the air while alternating the first two strikes for up to four hits. |

For familiar traversal with Nine Sols sword timing, enable only the sword switch. For close-range practice, turn knockback off and gradually shorten the extra window.

---

[Install and update](install.en.md) · [Manual install](nexus.en.md) · [Progression](route.en.md) · [Combat](combat.en.md) · **Settings** · [Help](help.en.md)
