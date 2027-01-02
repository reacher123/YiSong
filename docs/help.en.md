[YiSong](../README.en.md)　/　Help　·　[简体中文](help.md)

# Troubleshooting and reports

Close the game and back up your saves. Keep the log from the failing session before restarting. Remove any account names or personal paths before sharing it.

## I only see Hornet

1. Enter a room where you have control and press <kbd>F7</kbd> or your assigned **Switch hero** key. Wait for dialogue, opening sequences and transitions to finish first.
2. Search `BepInEx/LogOutput.log` for `YiSong`, `羿之歌` or `local.yisong`. If there is no load entry, check the active profile and installation path. For a manual install, look for `BepInEx/plugins/YiSong/YiSong.dll` and check for an extra folder level.
3. If the plugin reports missing local assets, point the installer at both games and update. For the manual package, run [asset preparation](nexus.en.md) again. The DLL needs a local cache for animations and sound.

### Preparation reports a missing isolated marker

Stop using the older tool. This build neither starts Nine Sols nor places a loader in its directory. Extract the whole archive and use its installer or [preparation script](nexus.en.md). Leave existing loaders and saves in place.

**Xbox PC is experimental.** Browse each game in the Xbox app. Select the executable in its accessible `XboxGames` → `Content` folder. Custom libraries can be selected manually. Silksong must allow a local mod loader. Leave WindowsApps permissions unchanged. Setup reads Nine Sols assets offline without opening its game or saves. The platform handles saves and synchronization during play. Actual Store binaries, licensing and cloud saves are untested. If a conflict appears, quit without overwriting and leave `wgs` intact.

### I cannot find Setup or the same version still appears after updating

- Select `-zh.zip` or `-en.zip` under [Release assets](https://github.com/reacher123/YiSong/releases/latest) and extract the entire archive. The smaller Nexus package requires manual setup. Remove the old installation first when changing methods.
- Update installer builds using the 0.2.0 manager. For Nexus, replace the whole plugin folder and run the new Prepare.py. Older five-dialog scripts are obsolete.

## The same doorway always freezes

Note the room and which side you entered from. Back up saves, mods and any modified game files. Close the game and [verify the game files in Steam](https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB/). Steam may replace modified game files. Check that your mods still load and try the same entrance again.

In one case a scene bundle had the expected file size but contained a damaged chunk. Steam restored the file and the same doorway worked in both directions. If the problem persists, include the logs and any map, travel or boss rematch mods in your report.

## Progression and settings

| Symptom | Check |
| --- | --- |
| Midair parry does nothing | In Classic, Silkspear grants Tai-Chi Kick. Cross Stitch grants Unbounded Counter, which requires solid ground. |
| A Silk Heart gave no new talisman style | Buy the other two styles in the [skill tree](combat.en.md). |
| A tool gave no new jade | Upgrading the same tool counts once. After 28 jades or in Max Yi, tools continue to advance Hornet. |
| Switching character changes my upgrades | Max Yi only affects Yi. Hornet follows her own progression. Equip Yi’s jades yourself. |
| A binding is rejected | Movement, jump, map and other shared actions take priority. Yi’s own bindings can swap. [Controls](settings.en.md) |
| Changing the game language leaves Yi’s text unchanged | The installer follows its package language. The Nexus plugin follows Windows in Auto mode. [Override the language](nexus.en.md). |

## Reporting a problem

[Open an issue](https://github.com/reacher123/YiSong/issues/new). A short clip starting just before the attack or doorway helps show the order of events.

```text
Game version and YiSong version, including revision
Installation method, language and other mods with versions
Classic or Max Yi, room and entrance
Steps and frequency
Expected and actual result
Relevant log lines or video timestamps
```

Look in `BepInEx/LogOutput.log` and `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong\Player.log`. Check `Player-prev.log` if you just restarted. Keep saves, private paths and game assets out of public reports.

---

[Install and update](install.en.md) · [Manual install](nexus.en.md) · [Progression](route.en.md) · [Combat](combat.en.md) · [Settings](settings.en.md) · **Help**
