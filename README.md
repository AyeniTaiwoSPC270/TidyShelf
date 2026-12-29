# Tidyshelf

A free, open-source desktop organizer for Windows 10 and 11. No ads, accounts or telemetry.

**Status: not yet tried on Windows.** The logic has automated tests; the screens have only been
compiled. Work through [docs/PC-CHECKS.md](docs/PC-CHECKS.md) before relying on it.
[What leaves your PC](docs/PRIVACY.md) · [Credits](CREDITS.md) · [Translating](docs/TRANSLATING.md)

## Install
1. Download `Tidyshelf-win-x64.zip` and unzip it into a folder you will keep.
2. Run `Tidyshelf.App.exe`. It lives in the tray.

The app is **not signed**, so Windows SmartScreen may say "Windows protected your PC".
Choose *More info* > *Run anyway* only if you got the file from a source you trust.

## Uninstall
1. In the tray menu turn off *Start with Windows*; in Settings > Quick actions turn off the
   desktop right-click entry. Quit.
2. Delete the program folder. Settings are in `%APPDATA%\Tidyshelf`; delete that too if you
   want nothing left. **Export anything in the private box first** (it is stored there).

If desktop icons ever stay hidden, run `Tidyshelf.App.exe --restore-icons`.

## Build
```
dotnet test
dotnet publish src/Tidyshelf.App -c Release -r win-x64 --self-contained
```

MIT licence.
