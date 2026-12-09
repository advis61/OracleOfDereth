![Downloads Count](https://img.shields.io/github/downloads/advis61/OracleOfDereth/total)

# Oracle Of Dereth

An [Asheron's Call](https://emulator.ac/how-to-play/) [Decal](https://decaldev.com/) plugin.

Download the latest version: [Download Oracle of Dereth](https://github.com/advis61/OracleOfDereth/releases/download/2.5.0/OracleOfDerethInstaller-2.5.0.0.exe)

To upgrade from a previous version, just download and re-run the .exe file.

## Getting Started
- This plugin requires the latest [Decal](https://www.decaldev.com/), v2.9.8.3

- Download the latest .exe from above.

- Run the .exe program.

- If the `Windows protected your PC` message appears, click on `More info` near the top-left corner of the window and select `Run anyway`.

- Complete the installer.

- It will automatically appear in the Decal list of plugins. You're all done!

- If the game crashes at the login screen, make sure to upgrade to latest Decal v2.9.8.3

## Features

Void Target View

![Void Target View](./docs/Void.png)

Trade Browser

![Trade Browser](./docs/Trade.png)

Status HUD

![Status HUD](./docs/Status.png)

Buffs

![Buffs List](./docs/Buffs.png)

Nearby

![Nearby](./docs/Nearby.png)

Fellowship

![Fellowship](./docs/Fellowship.png)

Inventory

![Inventory](./docs/Inventory.png)

Items

![Items](./docs/Items.png)

Augmentations

![XP Augmentations](./docs/Augmentations.png)

Cantrips

![Cantrips List](./docs/Cantrips.png)

Credits

![Cantrips List](./docs/Credits.png)

Luminance

![Luminance Augmentations](./docs/Luminance.png)

Recalls

![Recall Spells](./docs/Recalls.png)

Society

![Society](./docs/Society.png)

Quest Flags

![Flags](./docs/Flags.png)

Favorites

![Flags](./docs/Favorites.png)

John Tracker

![John Tracker](./docs/John.png)

Exploration Markers

![John Tracker](./docs/Markers.png)

Facility Hub

![Facility Hub](./docs/FacilityHub.png)

Flagging quests

![Flagging Quests](./docs/Flaggings.png)

Titles

![Titles Tracker](./docs/Titles.png)

Summon Score

![Summon Score](./docs/SummonScore.png)

Weapon Score

![Weapon Score](./docs/WeaponScore.png)

Conquest Augs

![Conquest Augs](./docs/Augs.png)

Bank

![Bank](./docs/Bank.png)

Fship List

![Fship](./docs/Fship.png)

Top Players

![Top Players](./docs/Top.png)

Decal plugins

![Decal Plugins](./docs/Decal.png)


## Quest Catalog

Oracle of Dereth uses a curator-maintained [master quest list](https://github.com/advis61/OracleOfDereth/blob/master/OracleOfDereth/Resources/quests.csv) to connect your character's quest flags with known quests. The Verified filter displays quest flags that were discovered by other players on your server.

The plugin checks for a new master list once per day, downloads it in the background and reloads it automatically. This can be disabled with the `Check For Quest Updates` setting. A bundled copy is always available if the downloaded list is missing or invalid or if you're playing Asheron's Call without internet.

The plugin also discovers flags reported by `/myquests` and `/myqstlist` that are new or not yet verified for the current server. Click `Send` to contribute your quest flags to Oracle of Dereth on Discord for review.


## Quest Directions and Wiki URLs

Click on a row's quest name to think the directions to yourself. Or the completed/uncompleted icon to think the wiki URL.

These actions will copy to windows clipboard by default. This can be disabled on the settings screen.

Hold CTRL + click to output to /cg

Hold ALT + click to output to /a

Hold SHIFT + click to output to /f


## Delete other players' summons and pets

Deletes from your game world other players' summons and pets.

Enable `Delete Other Players' Summons` in Settings, or use `/od deletesummons on`.

Enable `Delete Other Players' Pets` in Settings, or use `/od deletepets on`.

## Screenshots

Take a screenshot with `/od screenshot` and the filepath will be copied to the windows clipboard.

Use `/od vistashot` to take a screenshot with all UI hidden.

You can also bind **OracleDereth → Screenshot** and **OracleDereth → Vistashot** in Virindi Hotkey System. No keys are assigned by default.


## Details

This plugin does a lot.


### Status HUD

The HUD displays at a glance buff timers and skill level information.

This screen cannot be configured.

It will:

- Display the time remaining on your Buffs, House Buffs, Beers, Pages and Rares.
- Display your current Lockpick, Life, MeleeD and Summon skill.
- Display how many Viridian Essences are required to complete a Viridian Rise level at your current lockpick skill.
- Display your Destruction, Protection and Regen aetheria procs.

### Buffs List

Displays your buffs and debuffs with time remaining.

### Nearby List

- Displays all nearby WorldObjects, grouped by name. 
- Click to select the closest one.
- Sort by default (objectclass), name or distance.

### Fellowship

- Create a fellowship in one click with a fantasy sounding name
- AutoRecruit will send a fellowship recruit to any players in range
- Pauses around lifestones and bindstones.

### Items

- Add selected items to list.
- Add all character items to list.
- Sort by name, info, details, spells.
- Export to clipboard, text, csv and json

### Server Inventory (VGI)

- Works with Virindi Global Inventory to display all your items account wide
- Open VGI directly from the inventory toolbar; the button shows VGI's remaining item count while it identifies items
- Filter and Sort
- Save search and load search on that character to quickly retrieve items.
- Export to clipboard, text, csv and json

### XP Augmentations

- Displays your character's Blank Augmentation Gem quest timers
- Displays your character's XP Augmentations

- A green icon means you've achieved this augmentation.
- A red icon means you haven't yet earned this augmentation.

### Luminance Augmentations

Displays your character's Luminance Augmentations
Displays amount of luminance spent, remaining, and % to max.

### Recall Spells

Displays your known recall spells.

### Cantrips List

- Displays minor / moderate / epic / legendary for every cantrip. 
- Displays suit set bonuses.
- Displays Essence Glutton and Warrior's Vitality
- Displays a (2) or more if you have more than 1 of the same cantrip equipped.

Only displays cantrips for skills that you have known.

### Quest Flags

Displays your /myquests cross-referenced with every quest flag the plugin knows about, in one searchable list — the raw database behind the curated tabs below.

- A green icon means your character holds that flag. A red icon means it has never been completed.
- Ready In shows `completed` for a one-time quest, or the remaining cooldown for a repeatable one.
- Filter by flag or quest name, and narrow by Completed / Incomplete, One Time / Repeatable, Server or New.
- New means the server reported a flag that isn't in the plugin's master list yet. Please send those along to Advis Eveldan so they can be added.

Click the quest icon to /think the wiki url to yourself. Click the flag or name for its quest notes. Click Ready In or Solves to print the raw quest flag data to chat.

Click any column header to sort by it; click again to reverse.

The Copy / Text / CSV / JSON buttons export whatever the filter is currently showing.

Click Add to Favorites to add to the Favorites list. Click Send to send your quest flags to Advis Eveldan to add to the master list.

Unlike the hand-curated lists elsewhere in the plugin, this one was assembled with AI assistance and may contain errors.

### Favorites

Set up your own list of quests. Set order with up or down arrows.

### John Tracker

Displays how many legendary quests you've completed in this round of a [John](https://acportalstorm.com/wiki/John) 30 [Legendary Quests](https://acportalstorm.com/wiki/Legendary_Quests) cycle.

- A green icon means the quest has already been completed in the current John cycle. It's already counted towards your total.
- A red icon means the quest is available. Completing it will bring you 1 step closer to your goal of 30.

Displayed as well is each quest's individual quest timer and number of solves.

Click the quest icon to /think the wiki url to yourself, and copy it to the Windows clipboard.
Click the quest name to /think some handy quest notes to yourself. Use alongside GoArrow to always known the next step.

Click the Refresh button will run /myquests and refresh the quest data.

### Exploration Markers

Have you ever run the [100 Exploration Markers](https://acportalstorm.com/wiki/Dereth_Exploration/Markers_by_Efficiency) only to get to the end and realize you missed one? But which one?!?!

This plugin will display which markers you have completed and guide you to the next one.

### Facility Hub

Displays which facility hub items you've turned in.

### Flagging quests

Displays which major flagging quests you've completed.

### Society

Displays your society, number of ribbons to next rank, number of ribbons today, and available quests.

### Titles Tracker

Displays the titles you've completed.

### Trade Browser

Automatically displays whenever you open a trade window with another player or bot.

- Smart Search & Sort: Displays a searchable, sortable list of items currently in the trade window.

- Persistent ID Queue: Identifies items using a background priority queue and saves the item identification data between trades to minimize lag.

- Trade Bot Automation: Intended to work alongside the [CyTrader](https://gitlab.com/Cyprias/cytrader) bot (no affiliation). When browsing a compatible bot, the plugin will automatically calculate points per item, add items to the trade window, and balance the transaction with the correct number of MMDs (Trade Notes).

Important: Oracle of Dereth cannot automatically complete transactions. For safety, the player must always manually click the "Trade" button to finalize any deal.

### Void Target View

Only visible for characters with Void Magic.

Intended to work alongside the amazing [Target HUD](https://www.accpp.net/archive/922b4feec61670a97ef5b965092c709d) plugin (no affiliation).

Displays a target view that tracks your Corruption, Corrosion and Destructive Curse spells on each target. As well as your destruction aetheria proc.

It only tracks your own void spells, and will not display other void mage's spells.

The Corruption blast spell is tracked on 1 target only and is not aware of any splash damage targets.

If your dot was cast with the destruction proc up, it will be displayed in highlighted color.

Works for PK and PKLite.

### Summon Score

Displays a damage score and a defense score when you identify a Summons. 0% - 100%

### Weapon Score

Displays an O(Damage), % attack, % melee based on the max rolls of the weapon

### Conquest Augs

Displays advanced augmentations, costs, xp calculations and quest bonuses for players on the ConquestAC server.

### Bank

Displays your bank balance.  Auto deposit every 10 minutes. Withdraw and transfer funds.

### Fship list

Works with the `/fship list` command to browse and join server fellowships.

### Top Players

Works with the `/top` command to browse the server leaderboards.

### Decal plugins

Use this screen to set the display order of plugins on the VVS decal plugins bar.


### Commands

Type `/od` to print the version number.

See the ingame ? -> Help screen for a list of commands


## Technicals

This plugin builds against .NET Framework 4.8 and uses VirindiViewService.

### Local build and hot reload

Run `powershell -ExecutionPolicy Bypass -File scripts\Build-Oracle.ps1` from the repository root. The script builds the solution, runs the regression suite, and creates `OracleOfDerethInstaller-2.5.0.0-hotreload.exe`. NSIS is required for packaging; pass `-MakeNsisPath` when it is not on PATH, or use `-SkipInstaller` to build only the binaries.

The local installer registers `OracleOfDereth.Loader.dll` as the ordinary Oracle of Dereth plugin, using the existing plugin GUID and preserving its enabled setting. The loader reads `OracleOfDereth.dll` from bytes. Once the bootstrap is loaded, replacing that payload DLL automatically reloads Oracle after a one-second pause in file changes. Invalid or incomplete replacements leave the previous version running and are retried. Repeated file events for the same content do not reload it again.

Use `/ood reload` to force a reload and `/ood reload status` to show the loaded payload version and any pending reload or error. The existing `/od` and `/ood` version commands remain available. Reload work runs on the client thread, and earned title IDs are handed to the replacement only within the same active session. Other transient displays refresh from the current client or their normal refresh commands.

The first migration to the loader, and later changes to the loader DLL itself, require restarting affected clients. Subsequent changes to `OracleOfDereth.dll` can reload while those clients remain open. .NET Framework retains byte-loaded assembly images until the client exits, so occasional client restarts reclaim them.

For a backed-up local deployment, run `powershell -ExecutionPolicy Bypass -File scripts\Install-Oracle.ps1` from an administrator PowerShell session. It installs only the plugin and loader DLL/PDB files, preserves Oracle's registered enabled setting by default, and writes a receipt plus `Rollback-Oracle.ps1` under `artifacts\install-*`. Pass `-Enable` to explicitly enable Oracle, and `-Destination` to select a separate version directory while keeping an older runtime intact. It does not start, stop, or control game clients. Run the saved rollback script from an administrator PowerShell session with clients closed to restore the previous files and registration.


## License

MIT

## Contact

Please reach out to Advis Eveldan on the [Levistras Discord](https://discord.gg/VwbWHskR) with any feedback or bugs
