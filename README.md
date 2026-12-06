# Archipelago Survival - 7 Days to Die

Community APWorld and Windows Steam client for 7 Days to Die 3.4.0 (b10), single-player, EAC disabled. Experimental 0.2.2 candidate; not part of the official Archipelago distribution.

## Contents
- `worlds/sdtd`: generator logic, catalog, configurable checks, goals, tests, and English/French setup guides.
- `client`: C# client source. Build with the .NET SDK and a legitimate local game installation: `dotnet build client/APSurvival.csproj -c Release -p:SevenDaysToDiePath="YOUR_GAME_PATH"`. Game binaries are not included.
- `VALIDATION.txt`: test results and limitations.

Optional voice recordings are omitted until redistribution rights are confirmed; this source builds without the recordings. The locally tested voice-enabled binary is not published. No game assets, saves, credentials, or QA robot are included.

## Gameplay
Vanilla progression remains intact. Natural container discoveries, trader quests, crafts, milestones and biome visits are joined by optional biome-tier checks, combat checks, multiple blood moons, progressive physical equipment, starting kits, slow traps, DeathLink and numbered airdrop checks. Airdrops are disabled by default; enabling them requires the matching protocol-4 client. Victory requires a Survival Permit and the configured goals. Use a fresh dedicated save for each seed.

## Validation and limitations
54 assisted native quest scenarios completed (24 quest categories and 30 biome-tier combinations on one map). 1,060 generated configurations across the two test matrices, 31 C# regression checks, 36 Python tests and 2,699 subtests on 0.6.8. Native local WS, full inventory, progressive physical delivery, airdrop ACK and bidirectional DeathLink tested. No remote DeathLink echo observed for 38 seconds. Airdrop re-opening cannot be tested because the native crate is destroyed on close; deduplication is unit-tested. A previous client was tested with hosted WSS; the new client has not repeated that hosted test. No complete human playthrough, official CI approval, or native 7DTD multiplayer validation is claimed. Vanilla crafting and skills are not AP-locked.

## Development disclosure
Substantial AI assistance (ChatGPT) was used to implement, review, test and document this integration at the owner's direction. Human review, ongoing maintenance and upstream approval are required.

See the setup documents under `worlds/sdtd/docs`. Unofficial project, not affiliated with The Fun Pimps or Archipelago.