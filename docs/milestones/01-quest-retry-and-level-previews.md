# Milestone 01: Quest Retry and Level Previews

## Status

in-progress

## Objective

Deliver quest-aware `R` retries and richer plot labels that preview compatible upgrades and expose retained levels after regression, while keeping all placement checks side-effect-free.

## Scope

- Route `R` through the quest retry path when a quest run is active.
- Highlight same-card and wildcard-compatible upgrade targets while dragging.
- Temporarily show the resulting level/effect in target plot labels.
- Show retained/stored level information when effective card state has regressed.

## Out of scope

- Changing the game's upgrade, wildcard, or regression rules.

## Dependencies

- **Depends on:** none
- **Blocks:** none

## Acceptance criteria

- [ ] In quest mode, pressing `R` retries the current quest rather than starting a normal single-player run — verified by user playtest
- [ ] Dragging the same card or a compatible wildcard highlights only valid upgrade plots and previews the resulting level/effect — verified by user playtest
- [ ] A regressed card label distinguishes its effective/regressed value from its retained stored level — verified by user playtest
- [ ] Normal single-player `R` restart behavior remains unchanged — verified by user playtest
- [ ] Dragging and dropping cards produces no null-reference errors — verified by user playtest

## Exit condition

User retries both quest and standard runs with `R`, previews same-card/wildcard upgrades, inspects a regressed plot, and observes correct routing/labels with no placement errors.

## Test plan

These paths depend on IL2CPP runtime state that is unavailable to a standalone test runner. Build verification is automated; each acceptance criterion is explicitly verified through the user's in-game playtest after installation.

## Notes

The user explicitly chose to bundle all three requested changes and test each independently. Visual preview logic must not call `KingdomArea.CanPlace` or activate the game's internal placement indicator.
