# Lifestream Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/NightmareXIV/Lifestream> (remote `upstream`, default branch `main`). The fork is <https://github.com/EnderWolf50/Lifestream> (remote `origin`).
- Base: `810b6135e96adfe5991d7770962d9f47463b1586`, tag `2.5.3.6` ("add cn login string", 2025-12-13). `Lifestream/Lifestream.csproj` there targets `net9.0-windows7.0` with `DalamudPackager` 2.1.13 and `Version` 2.5.3.6.
- Evidence: upstream `0004c9c450bf03676c1a549ecb6b1fb31f9e49d7` ("7.4", 2025-12-17) moves the project to `net10.0-windows7.0` and renames ClientStructs members for API 14. Its first parent, `8f657d399a7a134ee08db32a5d7579fd8298de87` ("add cn login string", 2025-12-17), changes no Lifestream source but moves the submodules to their API 14 revisions: ECommons `4c928cc` targets `net10.0-windows7.0`, so restore fails with `NU1201: Project ECommons is not compatible with net9.0-windows7.0`. The base is that commit's first parent, the last release whose submodules still build for API 13.
- Submodules at the base: ECommons `d5207f9`, AutoRetainerAPI `26758d2`, NightmareUI `9a697ef`, NightmareUI.OtterGuiWrapper `9302c29`, OtterGui `3ea6164`, ClickLib `a5f5809`, FFXIVClientStructs `937d4fd`. The plugin builds against the Dalamud FFXIVClientStructs (`CustomCS` is false), and ClickLib is not referenced.
- Other remotes compared:
  - `reference`: cycleapple/Lifestream `api13-tw-2.5.3.2` at `8d1b5f7`, merged from upstream `cf5bd79` (tag 2.5.3.0), ships `Version` 2.5.3.9. `api13-tw` and `api13-tw-2.5.3.1` were read too.
  - `upstream/tw13` (`5267764`, 2026-07-31): the upstream author's three commits on `8f657d3` that move the submodules to their `tw13` branches, set `DalamudLibPath` to the Taiwan launcher and add a log line. It carries no Taiwan world or text handling, and is not this branch's base.

## Changes

- Localize the shortcut, house-entry, overlay anchor and custom alias action choices, including the custom alias action headers. The native overlay button-padding label uses the `tw` catalog and is encoded as null-terminated UTF-8 for `InputInt3`.
- Traditional Chinese kept-English decisions and World glossary (2026-12-01): changed `DC World` to `資料中心` (`SearchHelperOverlay.cs`) and replaced `World` with `伺服器` across `Lifestream/Localization/zh-TW.json` and the manifest `Description` and `Punchline` in `Lifestream/Lifestream.json`.

- Combo labels and the option names of the settings, address book sort, house-entry and custom alias combos use `Loc.Label`: ECommons' `EnumCombo` uses each name as the option's `Selectable` ID and the label as the combo and search-box ID, so English keeps upstream's names and IDs and `tw` keeps the English as the ID. The custom alias kind combo keeps a `##Alias kind` ID under `tw` and draws its label beside it, because ECommons builds the search-field ID from the full label. The `InputInt3` padding label is `Loc.U8(..., stableId: true)`. "Wait for Transition" now reads 等待區域轉換 and "Enter workshop" 進入公會工坊 (the client's name for the Company Workshop).

- `Lifestream/TaiwanWorlds.cs` (new) and its call sites in `Lifestream/AtkReaders/ReaderLobbyDKTWorldList.cs`, `Lifestream/Data/AddressBookEntry.cs`, `Lifestream/Lifestream.cs`, `Lifestream/Schedulers/DCChange.cs`, `Lifestream/Systems/Legacy/DataStore.cs` and `Lifestream/Utils.cs`: public-world queries count the Taiwan production worlds. The Taiwan World sheet marks rows 4028-4035 (data center 151, 陸行鳥) `IsPublic = false`, so `ExcelWorldHelper` returned none of them: `/li <world>`, the travel window, relog and address book validation all failed. The extra rows apply only when the client language is `TraditionalChinese`. Adapted from reference `f4b088d`.
- `Lifestream/TaiwanWorlds.cs`, `Lifestream/IPC/IpcUtils.cs`, `Lifestream/GUI/Windows/SelectWorldWindow.cs`, `Lifestream/Utils.cs`: world names resolve to the Taiwan world first. `ExcelWorldHelper.Get(name)` returns the first row with the name, and Taiwan data row 1160 (no data center) is also named 巴哈姆特, ahead of Taiwan's Bahamut, 4033. Relog and character-select IPC did not find Bahamut characters, travel blocks to Bahamut never matched, and typed Bahamut addresses got world 1160.
- `Lifestream/Systems/Legacy/DataStore.cs`, `Lifestream/Utils.cs`: on the Taiwan client the Oceanian data center is no longer a destination. Upstream offers Oceania (data center region 4) from every region; Taiwan's region is 8 and the Taiwan data lists Ravana, Bismarck, Sephirot, Sophia and Zurvan as public, so the travel window, `/li` suggestions and the character-select overlay offered a data center transfer the Taiwan client cannot make. Adapted from the `DataStore` part of reference `b982d18`.
- `Lifestream/Lang.cs` `EnterWorkshop`: adds 移動到公會工坊, the Taiwan workshop door entry (`custom/001/CmnDefHousingPersonalRoomEntrance_00178` row 11). From reference `83077d0`, which replaced 移動到部隊工房 instead; that text is in no Taiwan sheet.
- `Lifestream/Lang.cs` `GoToWard`: adds 移動到指定社區（查看房屋宣傳標籤）, the Taiwan ward selection entry (`Addon` row 6349). The listed 移動到指定小區（查看房屋宣傳標籤） is in no Taiwan sheet.
- `Lifestream/Lang.cs` `TravelToMyIsland` and `TravelToYourIsland`: add 前往自己的小島 and 要前往你的小島嗎？, rows 7 and 4 of `custom/007/CtsMjiEntrance_00798`, so `/li island` gets past Baldin.
- Traditional Chinese (Taiwan) interface: `Lifestream/Loc.cs` (new) and the catalog `Lifestream/Localization/zh-TW.json` (new, embedded through `Lifestream/Lifestream.csproj`), with `Loc.Init` and `Loc.Dispose` in `Lifestream/Lifestream.cs`. The plugin's visible literals across `Lifestream/GUI`, `Lifestream/Data`, `Lifestream/Tasks`, `Lifestream/Services`, `Lifestream/Paissa`, `Lifestream/IPC` and `Lifestream/Utils.cs` go through `Loc.T` / `Loc.F`, which return Chinese only while Dalamud's language is `tw`. The static name tables `TabAddressBook.ResidentialNames`, `TabAddressBook.SortModeNames` and `Lang.WorldChangeAetherytes`, the `/lifestream` help text `Lang.Help` and the suggestion types of `SearchHelperOverlay` stay English in code and are translated where they are drawn, because the address parser, the clipboard address string and the command-description parser read the English. Hard-coded: the manifest `Description` and `Punchline` in `Lifestream/Lifestream.json`. Game terms come from the Taiwan sheets; the inventory is `docs/zh-TW-inventory.tsv`. Strings drawn by the submodules (ECommons, NightmareUI, OtterGui) stay English.

Reference changes not ported:

- Translation of the interface: `01c49d4`, `a5e47e2`, `ce5e95d`, `0601b40`, and the translated strings inside the other commits.
- Version and repository metadata: the `Version` and `RepoUrl` edits in `83077d0`, `f4b088d`, `b982d18`, `da828c5`, `851230d`, `8d1b5f7`.
- `Lifestream/CSExtensions/AddonAreaMapExtensions.cs` rewrite in `83077d0`: replaces a C# extension block with a static method for an older compiler. This build compiles the original, and the offset (1968) is unchanged.
- Behaviour changes: the Taiwan world aliases and `NormalizeTaiwanWorldName` (English and short names such as Bahamut or 巴哈 for `/li`, `b982d18`, `da828c5`); the single-column Taiwan layout of the travel window (`b982d18`, `851230d`); the retainer shortcut `/li ren` and the custom alias actions (`8d1b5f7`).
- Firmament name (2026-12-02): the aethernet name table (`Utils.KnownAetherytesByCategories`) stores the Firmament entry as upstream's English `Firmament` again. The localization had stored `Loc.T("Firmament")`, and `GetAethernetNameWithOverrides` hands that name to the `AethernetTeleportToFirmament` and `AethernetTeleportById` IPC, custom `Use_Aethernet` aliases and `/li firmament`, whose matcher (`TaskTryTpToAethernetDestination.cs`) compares with English `Firmament`: under `tw` every one failed with `No destination 蒼天街 found`, so Questionable stalled on Firmament steps. `Utils.AethernetDisplayName` translates the entry where the custom-alias tab draws and filters it.

## Build and package

`$DALAMUD_HOME` (machine-local environment variable) points at the Taiwan Dalamud API 13 injector directory. The commands pass it explicitly as `DalamudLibPath`. Restore without `--locked-mode`: the lock files committed at the base do not match the pinned submodules, and upstream deleted `Lifestream/packages.lock.json` in the next commit.

```bash
git -c url.https://github.com/.insteadOf=git@github.com: submodule update --init --recursive
dotnet restore Lifestream/Lifestream.csproj "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build Lifestream/Lifestream.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
git -C NightmareUI.OtterGuiWrapper checkout -- .
```

The last command discards the lock file a restore may rewrite inside that submodule.

Last verified build: 2026-11-27, commit `5a58a29b170f9717a74d4c34000dd1239225abd7`. The docs commit on top of it leaves the source identical.

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 2.5.3.6.
- Package: `Lifestream/bin/Release/Lifestream/latest.zip`.
- `latest.zip` SHA-256: `357f8b71f9666eafefb34496a8cf82425576ab8c2bd9a816a538b7747d9af60d`.

`python scripts/sigscan.py Lifestream` from the home repo matched all 25 byte patterns in Lifestream and ECommons against the Taiwan `ffxiv_dx11.exe`; the 534 missing patterns are all in the unused FFXIVClientStructs and ClickLib copies.

## Runtime verification

Pending (settings and aliases): with Dalamud language `tw`, check the `/li` shortcut and house-entry choices, housing override, overlay position options and button-padding field, and command labels in Custom Alias. Check the same controls after switching to English. The zone instance wording is 分流 in `tw`.

Pending (kept-English decisions): with Dalamud language `tw`, check the `/li` autocompletion overlay (`DC World` → `資料中心`, `World` → `伺服器`), settings, address book, custom alias, help tab and plugin installer description/punchline show `伺服器`; switch to English and check the original English returns.
- Firmament name: with Dalamud language `tw`, stand at the Foundation aetheryte with the Firmament enabled and run `/li firmament`, a custom alias set to 蒼天街, and a Questionable step that teleports to the Firmament; each one reaches the Firmament. The custom-alias aethernet combo shows and filters 蒼天街; in English it shows `Firmament` as upstream.

Confirmed in game: none.

Pending in the Taiwan client:

- Load Lifestream; `/li <world>` and the travel window list the eight Taiwan worlds and no Oceanian ones.
- World visit, aethernet travel, the Firmament, instance change, and housing travel (`/li home`, `/li fc`, `/li apt`, `/li ws`, `/li <district> <ward> <plot>`), which match the Taiwan menu text.
- `/li island`.
- Relog to a character, including one on 巴哈姆特, and the login confirmation.
- Map aetheryte clicks, which read `AddonAreaMap` at offset 1968, and the fixed offsets in `Lifestream/Game/InputData.cs`, `Lifestream/Game/UnknownStruct.cs`, `Lifestream/Movement/CameraEx.cs`, `Lifestream/Movement/PlayerMoveControllerFlyInput.cs`, `Lifestream/Services/MapHanderService.cs` and `Lifestream/Utils.cs` (jump flag), which the reference also left unchanged.
- World pickers that come from NightmareUI's `WorldSelector` (address book, custom alias, house registration, travel block home world) and the per-region rows of the travel block world list: both iterate the four global regions only, so Taiwan worlds may be missing there. Fixing them needs a change in the NightmareUI submodule.
- With Dalamud's language set to `tw`: the settings window tabs and sections, the address book, house registration, custom alias, travel block and help tabs, the overlay (Firmament button, instance buttons, favorite/hidden popup), the progress overlay, the `/li` chat autocompletion window, chat and notification messages, and the server info bar instance tooltip show Traditional Chinese. After switching Dalamud to English, the same places show the original English.

## Rebase policy

Do not move `api13` across `8f657d3` or `0004c9c`: the first moves the submodules to API 14 and the second the plugin, so no newer upstream revision stays on API 13. Review and cherry-pick later upstream fixes individually, only once they build against the Taiwan Dalamud with these submodules. Keep the base above when rebuilding or distributing this branch.
