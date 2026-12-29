<div align="center">

<img src="assets/logo.png" width="112" alt="Tidyshelf logo">

# Tidyshelf

**Your desktop, put away.** A free, open-source desktop organizer for Windows 10 and 11.

[![build](https://github.com/AyeniTaiwoSPC270/TidyShelf/actions/workflows/build.yml/badge.svg)](https://github.com/AyeniTaiwoSPC270/TidyShelf/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)

<img src="docs/images/desktop.png" alt="Files sorted into glass boxes on a desktop, with clock and timer widgets" width="900">

</div>

> **Early version.** Every build is tested, and also opened and clicked through on a real Windows Server. On a
> normal PC it has so far been used on **one Windows 11 laptop**. The pictures here were taken running it under
> Wine on Linux, so icons and fonts look different on Windows. [Help test it](CONTRIBUTING.md).

## What it is for
A desktop fills up with files and shortcuts until nothing can be found. Tidyshelf groups them into
tidy glass boxes that sit on your desktop. Your files are never moved or deleted: a box only shows them.

No ads. No account. No telemetry.

## Features
- **Your own Start menu and dock**: a glass dock in place of the Windows taskbar, and a Start menu that opens
  with the Windows key. Off until you turn it on, and one click brings the Windows ones back
- **Scenes**: change the wallpaper, boxes, dock, widgets and mouse pointer in one click, and save your own
- **Modes**: a desktop for School, one for Work, one for Gaming, each with its own boxes, widgets and look
- **Quick preview**: click a file in a box and press Space to see a picture, PDF, text, video or song without opening it
- **Tidy my desktop**: one click sorts your icons into Programs, Folders and Files, and one click undoes it
- **Boxes** you drag files into, rename, resize, roll up and join as tabs
- **Pages** of boxes, and **folder portals** that show a folder live
- **Sorting rules**, saved layouts and snapshots
- **Quick hide**: double-click the desktop to clear it
- **Search** for apps and files
- **Widgets**: clock, schedule and reminders, sticky notes, focus timer, weather, quick tools, and
  **Now playing** for the music or video in any app
- **Wallpapers**: 12 original ones, plus your own pictures
- **Live wallpapers**: add a video or GIF and it plays behind your icons
- Icon styles and mouse pointers
- **Liquid glass** look with Clear, Frost and Night finishes
- **Private box** that encrypts files with a password

## Install
1. Get `Tidyshelf-Setup.exe` from [Releases](https://github.com/AyeniTaiwoSPC270/TidyShelf/releases).
   If there is no release yet, download it from the latest run under
   [Actions](https://github.com/AyeniTaiwoSPC270/TidyShelf/actions) (you need to be signed in to GitHub),
   or [build it yourself](#build-it-yourself).
2. Run it. It installs for you only, with no administrator password, and adds Start menu and desktop shortcuts.

The app is **not signed**, so Windows may say "Windows protected your PC".
Choose *More info* > *Run anyway* only if you got the file from a source you trust.

## How to use it
<img src="docs/images/main-window.png" alt="The Tidyshelf main window" width="720">

1. Open **Tidyshelf**. The main window opens.
2. Press **Tidy**. Your icons are sorted into Programs, Folders and Files. While Tidyshelf runs, new ones are
   sorted too and the originals are hidden behind the boxes. No file is moved. **Undo tidy** puts it all back.
3. Or press **New box** and **drag files** in yourself. Right-click a box to rename, delete or tab it.
4. Drag a box by its title to move it, and by any edge or corner to resize it. Point at it to see its menu and the arrow that rolls it up.
5. Close the main window when you are done. Tidyshelf keeps running by the clock.

### The new Start menu and dock
<img src="docs/images/start-and-dock.png" alt="The Start menu open above the glass dock" width="720">

Open **Start and dock** and press **Turn it on**. Tidyshelf asks whether it works on your PC; without an answer
the Windows taskbar comes back by itself. The Windows taskbar is only hidden, and it returns when Tidyshelf quits.

- Right-click an app to pin it, close it or open another window. Drag pinned apps to change their order.
- The small arrow shows the Windows taskbar for a moment, for icons that are only there.
- Click Wi-Fi and sound, or the clock, for the usual Windows panels.

### Scenes and modes
<img src="docs/images/scenes.png" alt="The Scenes page with six ready-made looks" width="720">

Open **Scenes** and click a look. **Undo scene** brings the old one back, and **Save my look as a scene** keeps yours.

Under **Modes**, add School, Work, Gaming or your own. A new mode starts as a copy of your desktop, and what you
change there stays there. Switch from the dock, the tray icon, or with `Ctrl` + `Alt` + `M`. No file is moved.

### Quick preview
<img src="docs/images/quick-preview.png" alt="A photo shown by Quick preview" width="720">

Click a file in a box and press `Space`, or right-click it and choose **Quick preview**. The left and right arrows
show the next file, and `Space` or `Esc` closes it. Nothing in the file is ever run.

### Live wallpapers
**Wallpapers** > **Add live wallpaper**, then choose a video (MP4, MOV, WMV, AVI, MKV) or a GIF. You can also drop
one on that page. It plays without sound on the main screen and pauses for full-screen apps.

### Shortcuts
| Shortcut | Does |
| --- | --- |
| Windows key | Open Start (with the dock on) |
| Double-click the desktop | Hide or show boxes and icons |
| Hold `Alt` + `` ` `` | Bring boxes to the front |
| `Alt` + `T` | Keep boxes in front, or send them back |
| `Ctrl` + `Alt` + `Right` | Next page |
| `Ctrl` + `Alt` + `M` | Next mode |
| `Space` on a file in a box | Quick preview |
| `Ctrl` + `Alt` + `Space` | Search |

Everything else is in the same window, down the left side:

<img src="docs/images/wallpapers.png" alt="The wallpaper gallery" width="720">

<img src="docs/images/widgets.png" alt="The widgets page, with a live preview of each widget" width="720">

## Uninstall
Windows Settings > Apps > Tidyshelf > Uninstall. Your boxes, notes and private box stay in
`%APPDATA%\Tidyshelf`. Export anything in the private box before deleting that folder.

If desktop icons ever stay hidden, run `Tidyshelf.App.exe --restore-icons`. For the taskbar it is
`Tidyshelf.App.exe --restore-taskbar`.

## Build it yourself
You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download). The installer also needs
[NSIS](https://nsis.sourceforge.io/).

```
dotnet test
dotnet publish src/Tidyshelf.App -c Release -r win-x64 --self-contained -o publish
makensis installer/tidyshelf.nsi
```

## More
[Contributing](CONTRIBUTING.md) · [Privacy](docs/PRIVACY.md) · [Checks still to do](docs/PC-CHECKS.md) ·
[Design](DESIGN.md) · [Translating](docs/TRANSLATING.md) · [Credits](CREDITS.md)

## Credits
Created by **[Ayeni Taiwo](https://github.com/AyeniTaiwoSPC270)**.

Released under the [MIT licence](LICENSE).
