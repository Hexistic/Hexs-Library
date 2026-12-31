Hex's Library 3.4 for Linux: a Big Screen Mode for the TV, and support for PlayStation and Xbox controllers. **It is a beta:** it passes automatic tests, but it hasn't been used much on real desktops yet.

Looking for Windows? Get [Hex's Library 3.4](https://github.com/Hexistic/Hexs-Library/releases/tag/v3.4).

## How to start it

1. Download `Hexs-Library-x86_64.AppImage` below.
2. Allow it to run. On KDE, right-click it, choose Properties, then Permissions, and tick the box that lets it run as a program. Or use a terminal: `chmod +x Hexs-Library-x86_64.AppImage`
3. Open it. Nothing else needs installing on most systems.

It needs 64-bit Linux on an Intel or AMD processor.

## Good to know

- With Chrome, Chromium, Brave, Edge or Vivaldi it opens in a window of its own. With Firefox it opens as a page.
- The Emulator Center installs 13 of the 16 emulators. ares, Stella and ScummVM come from your app store or Flathub.
- Emulators from Flathub may need permission to see your games folder.
- If an emulator needs something your system doesn't have, the library tells you what.
- The light bar and trigger resistance of a DualSense can only be set in the Windows version.
- No commercial games or BIOS files are included.

## What was tested

Automatically, on GitHub's machines: starting, finding games, saving, and launching on Fedora, Ubuntu, Debian 12, Arch and openSUSE; the window and file pickers on Ubuntu and on Fedora with KDE Plasma's window manager; RetroArch playing a free game; and updating to a pretend newer version, and back when that one doesn't start.

Not tested: real graphics cards, controllers, sound, and the other emulators with real games. If something is wrong, please [open an issue](https://github.com/Hexistic/Hexs-Library/issues) and say which Linux you use.
