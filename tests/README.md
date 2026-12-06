# Regression checks

From the repository root:

```powershell
dotnet build NineQoL.csproj -c Release
dotnet run --project tests/NineQoL.SmokeTests.csproj -c Release -- "../.." "dist/NineQoL.dll"
```

For another game installation, set `NINEKINGS_PATH` (or pass `-p:GamePath=...`) and replace the first program argument with that game directory. The test harness uses the installed Harmony DLL; no test-framework packages are needed.

The checks compile the hotkey and quest restart sources against narrow game/UI doubles. They exercise pointer targeting, 20 successive discards, once-per-press behavior, key changes/conflicts, blocked states, native-error cleanup and restoration of normal mouse drops. They also verify that a completed R hold opens confirmation for local quests, that confirming uses the native Restart Quest action, and that normal and multiplayer runs stay on the game's restart path. The doubles verify routing and call counts, not Unity behavior or the game's bonus calculations.

The same harness reads the built mod's actual Harmony attributes and resolves every patch attribute against the installed interop assemblies. A synthetic target with two `SetupAsVisualOnly` overloads reproduces the old name-only exception and verifies that both fixed patches select the `CardSo` overload. It does not install native detours outside the running game.

## In-game verification

- Launch with BepInEx and confirm `9 Qualities of Life 1.0.3 loaded` appears without a Harmony exception. Check card level labels and animation speed on hand, loot and shop cards.
- In a single-player run, press Space before placing the castle and check that the game waits for placement. Place the castle and press Space while you still have placements left. The battle starts, and the end-of-battle flow continues normally.
- Move the pointer to the lower-right corner during placement in a regular run. With enough gold for the visible reroll, press F and check that the king changes and the listed cost is deducted. Press F while choosing loot and check that it leaves the offer unchanged.
- With a discard-bonus strategy and several duplicate cards in hand, hover a card and press X. Check exactly one card disappears, the same bonuses/currency/turn cost apply as a manual well drop, and the remaining hand still works.
- Repeat with 20+ cards; hold X and verify it does not repeatedly discard. Move the pointer and press again to target a different card.
- Try a protected card, an unavailable well and a run with no turns left. No card should be removed. Check a last-turn discard transitions normally.
- Check X while a pause/policy screen or text field is active, over a shop/loot card, and during an existing drag. No discard should occur.
- Rebind `DiscardCardKey`, set it to `None`, toggle Hotkeys off, and restart to check persistence.
- Manually drag cards onto a plot and into the well afterward. Both should work normally, without hotkey warnings or null-reference errors.

- In an active quest, place a card and hold R for three seconds. Choose No and confirm the board is unchanged. Hold R again and choose Yes. The same quest starts at the same difficulty with its original board. In an ordinary run, holding R still uses the game's normal restart.

Native well flow was inspected in the local game binary: `HoverCardView.DeleteCard` calls `PlaceEvent` before ending the drag, and `ThePit.PlaceEvent` handles card removal, recycler/policy effects, turn use, tutorial progress and audiovisual feedback. The shortcut temporarily routes that release only to the well and always clears its routing state afterward.
