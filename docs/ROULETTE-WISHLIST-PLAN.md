# Hex's Library 2.2: Game Roulette and Game Wishlist

## What they build on

| Part | Used for |
|---|---|
| `Library.cs`, `data/library.json` | Both features save here, next to games and collections. Only new fields are added. |
| `Scanner.cs` | Finds games. Not changed in how it works; the wishlist compares itself with the result. |
| `Info.cs`, `Scanner.Exhibit` | Details and covers for wishlist games, from the same places as library games. |
| `Api.cs` `Launch` | The wheel's Play button starts games the usual way, with the emulator already set up. |
| `ui/app.js` | Cards, filters, pop-ups, themes and navigation are reused. |

## Stage 1: roulette

- The game is picked first, evenly, from every game that fits, with the system's secure random numbers. The wheel then turns to it. A wheel holds 14 slices, so with more games than that it shows a sample, and the pick is always one of them.
- Few games are repeated around the wheel an equal number of times.
- Filters, exclusions and settings are saved. Games already picked are remembered until the app closes or they are reset.
- Every result is kept with its date and whether it was started. The server refuses to record a game that isn't in the library.

## Stage 2: wishlist

- Wishes are their own list and never appear among library games or on the wheel.
- A wish and a library game match when the console is the same and the titles are the same once spelling differences, numerals and words like "Version" are evened out.
- A match only leads to an offer. Moving merges the notes and details into the game that was detected, so nothing is added twice. Nothing leaves the wishlist without a click.

## Files

- New: `src/Roulette.cs`, `src/Wishlist.cs`, `src/ui/roulette.js`, `src/ui/roulette.css`, `src/ui/wishlist.js`, `src/ui/wishlist.css`
- Changed: `App.cs`, `Api.cs`, `Library.cs`, `Info.cs`, `Scanner.cs`, `ui/app.js`, `ui/museum.js`, `ui/index.html`, `build.cmd`, `README.txt`
- Dependencies: none added.
