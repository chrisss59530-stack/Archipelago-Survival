# Archipelago Survival - 7 Days to Die

Community APWorld and Windows Steam client for 7 Days to Die 3.4.0 (b10), single-player, EAC disabled. Experimental 0.2.1; not part of the official Archipelago distribution.

## Contents
- `worlds/sdtd`: APWorld generator logic, catalog, options, tests and English/French setup guides.
- `client`: C# client source. Build with the .NET SDK and a legitimate local game installation: `dotnet build client/APSurvival.csproj -c Release -p:SevenDaysToDiePath="YOUR_GAME_PATH"`. Game binaries are not included.
- `VALIDATION.txt`: actual validation results and limitations (French).

The public source omits the optional voice recordings until redistribution rights are confirmed. It builds without those resources; voice announcements are unavailable in that build. The local validated binary included optional voices and is not published here. No game assets, logs, saves, credentials, or QA robot are included.

## Gameplay
45 fixed checks plus 60/120/240/500/1000/2000 cache discoveries. Vanilla progression remains intact. Goal: Survival Permit plus selected milestone. Use a fresh dedicated save for each seed.

## Validation and limitations
Tested with Archipelago 0.6.8 and main commit 8d0b720. Native single-player QA used God mode, teleport and accelerated time to validate trader fetch and blood moon checks; remaining quest types and tiers are not individually validated. A full multiworld with three human players, all client edge cases, and official review are still outstanding. The public audio-free build is not identical to the locally tested binary.

## Development disclosure
The integration was substantially developed and tested with AI assistance (ChatGPT), under the project owner's direction. Human review, ongoing maintenance and upstream approval are still required.

See the setup documents under `worlds/sdtd/docs`. Unofficial project, not affiliated with The Fun Pimps or Archipelago.