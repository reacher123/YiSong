[YiSong](../README.en.md)　/　Install and update　·　[简体中文](install.md)

# Install with the GitHub release

The tested Steam builds are `1.1.33339`, `1.1.33404` and `1.1.33502`.

**Xbox PC is experimental.** Browse each game in the Xbox app. Select the executable in its accessible `XboxGames` → `Content` folder. Custom libraries can be selected manually. Silksong must allow a local mod loader. Leave WindowsApps permissions unchanged. Setup reads Nine Sols assets offline without opening its game or saves. The platform handles saves and synchronization during play. Actual Store binaries, licensing and cloud saves are untested. If a conflict appears, quit without overwriting and leave `wgs` intact.

**[Download 0.2.0](https://github.com/reacher123/YiSong/releases/tag/v0.2.0)** · [Xbox PC preview and verification](xbox.md)

## Pick one installation

Use the release manager below for automatic dependency checks. If you prefer to manage BepInEx yourself, read [Manual install](nexus.en.md). When switching routes, uninstall the old YiSong build using its original method first.


## First setup

1. Save and quit both games. Back up the Silksong save directory. For Steam, paste `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong` into File Explorer and copy your saves elsewhere. The mod uses your regular saves.
2. Extract the provided `-en.zip` or `-zh.zip` into a writable folder. Run `YiSong-Setup.exe` or `空洞骑士羿之歌-模组管理.exe`.
3. Check both paths. To find an executable, browse local files for that game in your usual launcher. Use **Browse** to select `Hollow Knight Silksong.exe` in the first row and `NineSols.exe` in the second.
4. Choose **Install**. The manager adds missing prerequisites and prepares the local cache offline. Allow a few minutes on first use.
5. Launch Silksong from its usual launcher. Choose Classic or Max Yi in a free slot. Heal when prompted, then try <kbd>F7</kbd> once you have control.

![Both executable fields and the Install button](media/manager-en.png)

*Rendered from the setup window with sample paths. Your drives and folders may differ.*

The installer language sets YiSong text. English setup includes ModMenu without the Chinese add-on. Existing third-party translations are kept. Base-game language and display preferences stay under your control.

## Updating and removing

| Goal | Action |
| --- | --- |
| Upgrade from 0.1.5 or an earlier 0.1.9.1 build | Download and extract the fresh package. Open its manager and choose **Update**. Keep existing saves and settings. |
| Change language | Open the desired language package, rescan and update. Silksong menus use the game's own language setting. |
| Move Nine Sols | Browse to the new `NineSols.exe` and follow the manager's update prompt. Keep the cache. |
| Uninstall | Exit the game, choose **Uninstall** and check the path. The manager uses its installation record to remove added files. Check whether another mod now needs a shared dependency. |

Backups of the old plugin and manifest live in `%LOCALAPPDATA%\YiSong\Receipts\Backups`. Keep the local cache and the records in `%LOCALAPPDATA%\YiSong\Receipts`.

---

**Install and update** · [Manual install](nexus.en.md) · [Progression](route.en.md) · [Combat](combat.en.md) · [Settings](settings.en.md) · [Help](help.en.md)
