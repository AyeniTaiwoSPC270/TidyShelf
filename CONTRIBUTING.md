# Contributing

Thank you for helping. Tidyshelf needs testers on real Windows PCs as much as code.

## Test it
Work through [docs/PC-CHECKS.md](docs/PC-CHECKS.md) and open an issue for anything that fails.
Say your Windows version and display scale, and attach `%APPDATA%\Tidyshelf\error.log` if it closed.
Remove personal file names from screenshots and logs first.

## Change code
1. Install the .NET 10 SDK.
2. `dotnet test` must pass. Logic goes in `src/Tidyshelf.Core` with a test written first.
3. Keep pull requests small and say what you tried on Windows.

## Rules of the project
No ads, accounts or telemetry. Never move or delete a user's files. Anything changed on the PC
(icons, wallpaper, registry) must be restorable. See [docs/PRIVACY.md](docs/PRIVACY.md).
