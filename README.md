# Hex's Library

One place for all your emulator games.

Hex's Library is a Windows launcher that finds your games, adds covers and details, and starts each one in the right emulator. It can also get you the emulators, and free games to go with them. Your library is saved on your own PC, and your game files are only ever read, never changed.

## Features

- **Cinematic game pages** with large backgrounds, a screenshot gallery, trailers and sections you can rearrange
- **Character encyclopedia:** about 7,500 characters, linked to your games, with search, favorites, collections and notes
- **One library for 33 systems**, from the Atari 2600, ZX Spectrum and NES to the Wii U and 3DS
- **Emulator Center:** install, update and remove 16 emulators straight from their makers, or connect the ones you already have
- **Game Store:** about 890 free games to download, close to 800 more on their makers' own pages, and information on nearly 3,000 others, gathered from 13 sources you can switch on and off. Nothing is offered for download without a licence or permission that allows it
- **Personal goals** for each game, with suggestions, progress and dates
- **For You:** suggestions from what you play, rate, finish and wish for, each with its reason
- **Library Health:** finds missing files, broken covers and emulators that moved, and only repairs what you ask it to
- **Profile showcase:** choose, arrange and size the sections of your profile
- **Download manager** with pause, resume, checksums and virus scanning
- **Compatibility** on every game's page: what has really run, and what is only likely to
- **Covers and details** found automatically, with a plain card when there's no sure match
- **Play time and history**, with statistics, completion status and ratings
- **Collections** you make yourself, plus automatic ones like Most played and Never played
- **Gaming Museum:** the story behind each game, with sources, timelines, an On This Day calendar and an archive of about 3,250 well-known games
- **Game Roulette** for when you can't decide what to play
- **Wishlist** that tells you when a game you wanted turns up in your library
- **Profiles** for everyone who shares the PC, each with their own play time, ratings, collections and look
- **Achievements** that unlock from what you really play, finish and collect
- **Activity feed** with everything you've been up to
- **Reviews and ratings**, with rating filters in the library
- **Game comparison**, side by side
- **Soundtracks:** play music files you already have, tied to your games, with playlists
- **Gaming news** about the games you own, from the sites' own feeds
- **Help when you're stuck:** quick searches for guides, videos and manuals
- **Themes and customization**, including colors, backgrounds and a profile picture

## Requirements

- Windows 10 or 11
- Microsoft Edge or Google Chrome
- An internet connection to get emulators and games (none are included, and no commercial games are offered)

## Building

Close the app, then run `build.cmd`. It uses the C# compiler that comes with Windows, so there's nothing else to install.

See [README.txt](README.txt) for the full user guide.

## Privacy

Your library and pictures stay on your PC. To find covers and details, the app contacts GitHub, jsDelivr, Wikipedia and Wikidata, and sends game names to Wikipedia and Wikidata. You can turn automatic lookups off in the Emulator Center. Emulators come from their makers' GitHub releases, dolphin-emu.org, downloads.scummvm.org and buildbot.libretro.com; store games and their lists come from GitHub, Homebrew Hub, Universal-DB, the Open Shop Channel, the Homebrew App Store, the PSP Homebrew Database, the Internet Archive, ScummVM, WASM-4, the Arduboy Collection, MAMEdev and itch.io. No account or API key is needed. Opening a museum page or adding a wish also looks that game up online. Opening a character's page gets its description and picture from Wikipedia. Trailer thumbnails, titles and videos come from YouTube, which sees your connection when a trailer is shown or played. The news page fetches public feeds from 19 gaming sites, and matches them with your games on your PC, so those sites aren't told what you own.

## Credits

The Game Store includes data from [Universal-DB](https://db.universal-team.net). Every store game names its source and links to it. Covers and release facts come from libretro. History and descriptions come from Wikipedia (CC BY-SA 4.0), Wikidata and Wikimedia Commons. Character facts come from Wikidata (CC0); character pictures belong to their rights holders and are never included. See [LICENSES.txt](LICENSES.txt) for the software used.

## License

The code is open source under the [MIT License](LICENSE). Game names, characters and artwork belong to their owners.

This is a fan-made launcher. It is not connected to the makers of any emulator, console or game.
