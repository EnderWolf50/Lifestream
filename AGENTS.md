# Lifestream Taiwan API 13 branch

`api13` keeps NightmareXIV/Lifestream at its last Dalamud API 13 release, tag `2.5.3.6`, for the Taiwan client (game 7.3), plus the changes in `docs/TW_API13_CHANGES.md`. Read that record before changing this branch.

## Invariants

- Query worlds through `Lifestream/TaiwanWorlds.cs`, not `ExcelWorldHelper.GetPublicWorlds`, `World.IsPublic` or `ExcelWorldHelper.Get(name)`. The Taiwan World sheet marks its production worlds non-public, and row 1160 shares the name 巴哈姆特 with Taiwan's Bahamut.
- Every Taiwan dialog or menu phrase in `Lifestream/Lang.cs` comes from the Taiwan client's own sheets. Add Taiwan text beside the existing entries rather than replacing them.
- Restore without `--locked-mode`: the committed lock files at this base are inconsistent with the pinned submodules. A restore can rewrite `NightmareUI.OtterGuiWrapper/NightmareUI.OtterGuiWrapper/packages.lock.json` inside that submodule; discard that change with `git -C NightmareUI.OtterGuiWrapper checkout -- .`.
