2026-09-21: Prepared 1.0.2 with explicit card-setup Harmony signatures and
the configurable X-to-well hotkey for hovered hand cards. The shortcut uses
the game's drag release with temporary well-only routing; the native well
handler owns removal, bonuses and turn consumption. Release build and 30
regression checks passed (including all 24 patch targets and a synthetic
SetupAsVisualOnly overload). Native gameplay still needs the checks in
tests/README.md. Existing quest/label work below is preserved.

2026-09-03: Fixed the R-restart regression. The quest detector was reading the
persisted `ChallengeSettings.lastPlayed` save flag, which stays set after a
quest ends, so every normal single-player run was treated as an active quest:
R was intercepted, the game's restart was suppressed, and `LoadChallenge` ran
on top of a live run (broken state + NRE flood in BepInEx/LogOutput.log).

Now: active-quest detection reads the live run via `Core.Wave.Data`
(`ChallengeDifficulty != NotAChallenge`, challenge resolved from
`ChallengeNameTerm` through `Game.Challenges.TryGetChallengeByNameTerm`).
Only one patch remains, a prefix on
`GameplayUI_PauseMenu_QuickRestart_AreYouSure.YesBtn_Click`. The HotkeyQol R
interception and the `QuickRestartBtn_Click` prefix were removed; the game
already routes R to its own confirmation in both modes.

Deliberately dropped: the `ChallengeManager.RegisterChallengeLoss()` call. It
writes to the save on a voluntary restart and its necessity was never verified.
Re-add it if quest loss tracking turns out to be wrong after a playtest.

Pending: playtest R in a normal run and in a quest.

Predictive labels verified earlier. Unsafe plot color override highlighting
remains removed in favor of green predictive level text.
