# Hex's Library 2.0: implementation plan

## What exists today (1.3)

| Part | File | What it does |
|---|---|---|
| Server, saved data, launching | `src/App.cs` | A private local web server guarded by a random token. Saves everything to `data/library.json` with a backup. Starts emulators and times them. |
| Finding games | `src/Scanner.cs` | Scans folders and RetroArch playlists, reads titles and icons from game files, downloads covers and screenshots from libretro. |
| Emulators | `src/Emulators.cs` | 21 consoles, 6 emulators, auto-detection, launch commands. |
| Interface | `src/ui.html` | One page holding all markup, styles and script. |
| Adult-content check | `src/nsfw/` | NSFWJS running offline in the window. |

There is no database engine. The library is one JSON file, which suits a single-user app and stays.

## What needs improving

- Play time is one number per game. There are no dates, no sessions, and time is lost if the library itself is closed while a game runs.
- Only one copy of each emulator can be connected, and only the six known ones.
- Games know their title and console but nothing else.
- Everything lives on one page plus pop-ups, so there is nowhere for statistics, history or collections.
- A failed launch currently counts as a play.
- Pictures are checked by content in the window, but size, type and resolution are not checked by the server.

## What will be added

1. **Profile**: gaming profile with stat cards, artwork and activity. Customize panel with live preview, save, cancel, reset, six themes plus the original gold and black, accent color, brightness, blur and opacity. A readability guard keeps text legible over any picture.
2. **Play time**: dated sessions, saved every few seconds, recovered after a crash, not counting sleep or failed launches.
3. **Completion**: four statuses on cards, game pages, filters and statistics.
4. **Details**: developer, publisher, genre and date from libretro and Wikidata, descriptions from Wikipedia. Anything edited by hand is locked against later scans.
5. **Collections**: your own, plus six automatic ones.
6. **Statistics, history, home, game pages**: each a real page in a sidebar layout.
7. **Library**: filters, sorting, grid and list, duplicate finder, automatic detection of added and removed files.
8. **Emulators**: several setups per emulator, any other emulator by hand, a default per console, clearer errors.
9. **Images**: real file-type checks, size and resolution limits, on top of the existing adult-content check, which is not weakened.

## Files

- Change: `App.cs`, `Scanner.cs`, `Emulators.cs`, `build.cmd`, `README.txt`
- New: `Library.cs` (saved data and play sessions), `Info.cs` (game details), `Guard.cs` (image validation)
- Split `ui.html` into `ui/index.html`, `ui/app.css`, `ui/app.js`, `ui/judge.js`
- Unchanged: `src/nsfw/` (the detector and its model)

## Saved data

`library.json` gains new fields and lists. Nothing is renamed or removed. The first start of 2.0 keeps a copy of the old file as `library-before-2.0.json`.

## Dependencies

None added. Still built with the compiler that comes with Windows.
