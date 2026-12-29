# Party Lyc

Animated lyrics for whatever you are playing in [Spotube](https://github.com/KRTirtho/spotube). Words move in time with the song and throw emojis, in 20 themes, in English and Arabic.

![The Flow theme](screenshots/flow.jpg)

| | |
|---|---|
| ![Liquid chrome](screenshots/chrome.jpg) | ![Liquid glass](screenshots/glass.jpg) |
| ![Neon party](screenshots/neon.jpg) | ![Swiss, in Arabic](screenshots/arabic.jpg) |

The lines in these pictures are made up for the demo.

## What it does

- Follows the song playing in Spotube and finds its lyrics online
- 20 themes, with a theme store to search, filter and pin them
- Arabic in every theme, with joined letters and right-to-left lines
- Calm motion mode
- Loads only the theme on screen, and closes together with its window

![All 20 themes](screenshots/themes.jpg)

## Install

You need 64-bit Windows 10 or 11, Chrome or Edge, and Spotube.

Download `Party Lyc.exe` from the Releases page and open it. The app is not signed, so Windows may warn about an unknown publisher.

To build it yourself, with the compiler that comes with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Install
```

This also adds Desktop and Start menu shortcuts. Leave out `-Install` to only build the `.exe`.

## Keys

| Key | Action |
|---|---|
| T | Theme store |
| 0 to 9 | Pinned themes |
| F | Full screen |
| M | Calm motion |
| [ and ] | Lyrics later or earlier |
| L | Search the web for lyrics |
| Ctrl+V | Use lyrics you copied, for this song |
| Delete | Remove the lyrics you pasted |

## Privacy

There is no account and no tracking. To find lyrics, the app sends the song's title and artist, and sometimes its album and length, to [LRCLIB](https://lrclib.net), NetEase (music.163.com) and lyrics.ovh. Fonts load from Google Fonts. Your settings and pasted lyrics stay on your PC.

Lyrics belong to their owners. None are included here.

## Licence

[MIT](LICENSE). Party Lyc is a separate program that works alongside Spotube. It contains no Spotube code and is not affiliated with it.
