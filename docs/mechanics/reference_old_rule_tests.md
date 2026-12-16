# Reference: the archived build's 60 rule tests

The earlier build (`archive/v1-build`, in `tests/Ascension.Core.Tests/`) had 60 automated tests. Praj and Claude rebuilt the rules from scratch on 16 Dec 2026, using these as a checklist. This table says what became of each. **Do not copy the old tests.** Write new ones from the rule IDs.

Status: **Kept** (same idea, new rule ID) · **Changed** (rule rewritten) · **Dropped** (no longer in the game).

## Expeditions
| Old test | Status | Now |
|---|---|---|
| Phases run in order with the configured lengths | Dropped | Timed phases are gone. RUN-01, RUN-02 |
| A big tick carries over phase boundaries | Dropped | |
| Risky choices raise threat and yield | Changed | No single threat meter. Push on / hold / pull out: SUR-12, SUR-30 |
| High threat raises the odds of intelligent encounters | Dropped | Destination type is fixed by the seed: LIS-32 |
| Encounter odds match the config over many runs | Changed | ARR-10 to ARR-14 |
| No-life loop brings home knowledge only | Kept | ARR-11 |
| Non-intelligent life: observe and sample freely | Changed | Sampling now has risks: SUR-30 to SUR-33 |
| Type I diplomacy gives more knowledge, takes longer, is Mind-eligible | Changed | UND-52; pieces count the same however obtained: HOM-33 |
| Type I war is fast, costs supplies, cannot feed Mind nodes | Changed | War pieces now count the same: UND-77, UND-79, HOM-33 |
| War is not offered when the fleet cannot pay for it | Changed | War needs failed contact and hidden weapons: UND-43, UND-70 |
| Talks lost, then go home with what we have | Kept | UND-53 |
| Talks lost, then go to war | Kept | UND-53 |
| Low-threat talks are never lost | Changed | Contact odds come from understanding: UND-41 |
| Type II emergency protocol carries knowledge and samples home | Changed | Automatic; knowledge and the player's mind only: ARR-33, ARR-36 |
| Type II: ignoring the last warning destroys the fleet | Dropped | The player has no choice at Type II: ARR-31 |
| Tutorial run always meets non-intelligent life | Kept | RUN-20 |

## Gates
| Old test | Status | Now |
|---|---|---|
| New game has three gates and the first is the tutorial gate | Kept | GAT-03, GAT-12 |
| There are always three open gates and one ahead | Kept | GAT-03 |
| Warnings come in order: early, urgent, closed | Kept | GAT-10 |
| Warning levels follow the fraction of the window left | Kept | GAT-10 |
| Tutorial gate cannot close during the tutorial run | Kept | GAT-12 |
| Forced recall accepted brings the fleet home with what it has | Kept | GAT-11 |
| Forced recall refused loses the fleet | Kept | GAT-11 |

## Research and Brain
| Old test | Status | Now |
|---|---|---|
| Catalogue has five tracks of five and ten Brain nodes | Kept | HOM-10, HOM-14, HOM-30 |
| Research timers, costs, one at a time per track | Changed | In-world time: HOM-10, HOM-11, HOM-13 |
| Ship upgrades cost materials and fuel | Kept | HOM-11 |
| Mind nodes need life pieces or diplomacy knowledge | Changed | HOM-31, HOM-33 |
| Research effects change the expedition | Kept | HOM-12, LIS-40 |
| Brain nodes need their research, pieces and diplomacy | Changed | The tree: HOM-30 to HOM-33, HOM-36, HOM-37 |
| Final Brain node needs 35 hours of open time | Kept | HOM-34 |

## Save and clock
| Old test | Status | Now |
|---|---|---|
| Save round trip keeps everything | Kept | SAV-02 |
| Save file round trip | Kept | SAV-02 |
| A loaded game can keep playing the same run | Kept | SAV-02 |
| Offline catch-up advances research only | Dropped | Nothing advances while closed: TIM-04 |
| Clock moved backwards advances by zero | Changed | The system clock is not used: SAV-04 |
| Old saves run through the migration hook | Kept | SAV-03 |
| Open time advances clocks; closed time advances research only | Changed | TIM-01, TIM-04, TIM-05 |
| Debug time scale multiplies time | Changed | Now a player feature: SPC-30 |
| Same seed and same actions give the same game | Kept | SAV-06 |

## Sleeper vault and tutorial
| Old test | Status | Now |
|---|---|---|
| A new game starts with two million awake and no bonus | Kept | HOM-20, HOM-21 (number is config) |
| Waking a batch costs fuel once and speeds up research | Kept | HOM-20, HOM-21 |
| Wake bonuses diminish and stop at the cap | Kept | HOM-21 |
| Waking needs enough fuel | Kept | HOM-20 |
| Woken batches survive save and load | Kept | SAV-02 |
| A version 1 save without the vault loads | Dropped | No old saves carry over to the rebuild |
| A save with a null vault still loads | Dropped | |
| The tutorial gate leads to a plausibly habitable real planet | Kept | RUN-20, LIS-21 |
| Without a habitable planet the tutorial takes the closest one | Kept | RUN-20 |
| Refusing a recall works on the first call | Kept | GAT-11 |
| Atlas never says the forbidden words | Kept | AGENTS.md section 9 ("wormhole", "Janus") |

## Worlds and Atlas
| Old test | Status | Now |
|---|---|---|
| Worlds are deterministic | Kept | ARR-22 |
| Real planet data drives the world | Kept | ARR-20 |
| Far-galaxy worlds are procedural inside a real galaxy | Kept | ARR-20, LIS-23 |
| Catalogue reads pipeline JSON and tolerates gaps | Kept | LIS-20 |
| Catalogue falls back to the built-in list | Kept | LIS-20 |
| Fleet has the listed classes and the Ark is Atlas | Kept | `../lore/canon.md` |
| Atlas has two to four lines per event and never says the banned word | Kept | HOM-04 |
| Atlas never repeats a line until all are used | Kept | HOM-04 |
| Atlas speaks rarely on routine events | Kept | HOM-04 |

## Full playthrough
| Old test | Status | Now |
|---|---|---|
| A scripted playthrough reaches the win | Kept | Each phase adds a scripted playthrough of what exists so far |
