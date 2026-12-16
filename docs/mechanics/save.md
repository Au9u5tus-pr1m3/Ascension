# Saving

- **SAV-01** The game auto-saves locally at every stage change, on returning home, and on quit. There is one save slot per fleet; the player does not manage files.
- **SAV-02** Loading a save restores the game exactly, including mid-run and mid-mini-game state at the last stage change.
- **SAV-03** The save file carries a version number. Older saves are migrated on load. A save that cannot be migrated is reported to the player and left untouched, never overwritten.
- **SAV-04** In-world time is stored in the save and does not depend on the computer's clock (TIM-04). Changing the system clock has no effect.
- **SAV-05** The open-time counter for the Brain (TIM-05) is stored and only ever increases.
- **SAV-06** The game seed is stored. The same seed and the same actions give the same game.
- **SAV-07** A corrupt or half-written save does not lose the previous good one: write to a temporary file, then replace.
