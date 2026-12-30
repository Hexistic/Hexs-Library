# Gaming Museum: implementation plan (version 2.1)

## How the app works today

- One local server (`src/App.cs`, `src/Api.cs`) with one page (`src/ui/`). Pages are drawn by `app.js` from a saved library.
- The "database" is `data/library.json`. Each game already has a title, console, developer, publisher, genre, date, description and a matched Wikipedia article.
- `src/Info.cs` finds that article and the facts, in the background. Covers and screenshots come from libretro and are cached in `data/covers`.

## Where the museum fits

| Need | Approach |
|---|---|
| Which article belongs to a game | Reuse the match the library already made. It can be corrected by hand. |
| History, facts, reviews, timeline | Fetch the article once, when a museum page is first opened, and cache it for 90 days. |
| Turning an article into exhibits | A reader in the window (`museum.js`) picks out dated releases, credits, review tables, and sentences by topic. **Sentences are shown word for word.** Nothing is written or guessed by the app. |
| Sources | Every sentence keeps the citation it carries in the article: magazine, interview, official site, manual. Each opens in the browser. |
| Uncertainty | Sentences marked "citation needed", or worded as rumor, are labelled. Missing facts say so. |
| Artwork | Covers and screenshots already in the library, plus freely licensed photos from Wikimedia Commons with credit. Pictures Wikipedia hosts under fair use are not copied. You can add your own scans. |
| On This Day | A public-domain (CC0) list of notable releases from Wikidata, built into the app, so it is instant and works offline. |
| Personal notes and pictures | Stored with the game, in their own area, never mixed with sourced history. Pictures pass the same checks as every other upload. |

## Stages

1. Server: article lookup, cache, pictures, notes (`src/Museum.cs`), and the built-in list (`src/museum/`).
2. Game museum page, gallery and timeline.
3. Museum hall, rooms, console pages, On This Day.
4. Notes and pictures.
5. Tests, including everything the library did before.

## Saved data

`library.json` gains a list of museum notes and pictures per game, and a list of recently explored pages. Nothing is renamed or removed. Cached articles and pictures live in `data/museum` and can be deleted at any time, except `data/museum/mine`, which holds personal pictures.

## Dependencies

None added.
