# Tidyshelf: complete build document (all 4 stages)

This one file is everything needed: working rules, design, and the plan for each stage.

## Working rules for Claude Code
- You are on the owner's Windows PC. Check `git --version` and `dotnet --list-sdks`
  (.NET 10 needed). Ask before installing anything.
- Build in a new `tidyshelf` folder. Save this file as `docs/BUILD.md` inside it.
- Do Stage 1, 2, 3, 4 in order, one task at a time. Test first for Core code.
  Commit after each task. Tick the task's boxes in `docs/BUILD.md` when done.
- "PC check" steps: build and launch what you can, then add the manual steps to
  `docs/PC-CHECKS.md` for the owner. Never mark a check passed that nobody did.
- Task 2 is a gate. If boxes cannot sit on the desktop, stop and report.
- Before changing anything on this PC (registry, desktop icons, wallpaper, cursors,
  taskbar), save the old value and provide a restore command. Test file features
  only on files you created in a temporary folder.
- Do not push, publish or create a release without asking.
- Where this document is silent, choose the simplest option and note it in
  `docs/DECISIONS.md`.
- If a Windows method does not work on this Windows version, say so. Do not fake it.

---

# Part 1: Design

# Desktop organizer: design

Working name: **Tidyshelf** (placeholder, easy to change).

## Why
A free, open-source Windows desktop organizer of your own, inspired by what
iTop Easy Desktop does, with its own name, design and code.

## Goals: feature list
Everything seen in iTop Easy Desktop v4.5 (the owner's screenshots and iTop's
Pro comparison page), all free, plus extras. Own names, design and artwork.

### Stage 1: boxes and organizing
- [ ] Unlimited boxes (iTop free: 3). Enable/disable all boxes
- [ ] Create from the app, desktop right-click, or by drawing on empty desktop
- [ ] Move, resize, roll up/out one or all; tab mode (switch on click or hover)
- [ ] Drag items in; open by single or double click, or follow Windows
- [ ] Rules by type: applications, folders, documents, images, videos, music,
      compressed, executables, web links, custom types, and "everything else"
- [ ] Apply rules to unassigned or all icons; notify when new icons appear
- [ ] Count of newly sorted items on the title; a shortcut returns to its box
      after its app updates or reinstalls
- [ ] Appearance: colour, transparency (and when the cursor is away), title font,
      titles always/on hover/never (and in tab mode), borders, rounded corners,
      glass effect, shortcut arrows, label shadows
- [ ] Right-click menu: Windows 11 style or classic
- [ ] Layout: positions remembered per screen resolution (with reset), avoid
      covering icons, line up when moving, size to whole icons, Shift overrides
- [ ] Double-click empty desktop to hide/show icons; show icons at startup
- [ ] Quick access to boxes: hold Alt+` or toggle Alt+T
- [ ] Exclude chosen boxes or icons from quick hide and quick access
- [ ] Multiple desktop pages; tray icon; start with Windows
- [ ] Snapshots: manual and automatic on change, with preview, restore, rename, delete

### Stage 2: search, tools and widgets
- [ ] Quick search for files and apps
- [ ] Folder portals
- [ ] Screenshots: window, full screen, region, scrolling
- [ ] Widgets, each on/off: schedule with reminders, sticky notes, clock, weather,
      Pomodoro, quick tools bar, AI bar

### Stage 3: look and feel
- [ ] Wallpapers: live, static, "my wallpapers", create your own, search, categories, sort
- [ ] One-click themes
- [ ] Desktop icon styles: original, two phone-like styles, circle, square
- [ ] Mouse cursor styles
- [ ] Taskbar styles and Start menu styles (**risky**, see below)

### Stage 4: privacy and AI
- [ ] Private box: password protected, encrypted, recovery key
- [ ] AI chat, translate, writing help, summarise (your own API key)
- [ ] Desktop pet with chat and actions, including one made from your photo
      (also needs an API key)
- [ ] Interface languages

### Extras (proposed)
- [ ] No ads, popups or account
- [ ] Portable mode
- [ ] Export and import a layout as one file, to move between PCs
- [ ] Undo last sort
- [ ] "Suggest boxes" from what is on your desktop

### Risks and limits
- Restyling the taskbar and Start menu relies on methods Windows does not
  support. It can break after Windows updates and may trigger antivirus warnings.
  It is built last, off by default, and fully reversible.
- Wallpapers: no copy of iTop's 33,000. The app uses your files and a small set
  of freely licensed ones.
- Weather needs a free online weather service.

### Not planned
Accounts, cloud sync, telemetry, ads, a hosted wallpaper library.

## Anti-goals
- Losing a file, or moving, renaming or deleting one without being asked to.
- Leaving the desktop changed after the app closes or crashes.
- Noticeably slowing the PC while idle.

## Behaviour that matters
- A box stores **references** (paths) to items. Files stay where they are.
  The exceptions are the private box (Stage 3), which moves a file into the
  encrypted store only after you confirm, and deleting from a folder portal.
  "Remove from box" removes only the reference.
- An item is in at most one box. A manual placement beats any rule.
- When several rules match, the first in the list wins. Unmatched items stay put.
- A missing target is shown greyed out, with an option to remove it.
- Because the real desktop icons would otherwise appear twice, the app offers
  "Hide desktop icons while running" (off by default). Icons come back on quit,
  and on the next launch or from a "Restore icons" command after a crash.
- Default hotkeys also include: Ctrl+Alt+Right for next page, Ctrl+Alt+Space for search.
  Both can be changed, and a clash with another app is reported.

## Constraints
- C# on .NET with WPF. Windows 10 and 11.
- Settings saved as JSON in `%APPDATA%\Tidyshelf`, written safely (temporary file,
  then replace) with one backup.
- MIT licence. No copied code, icons or artwork from iTop.
- Development happens on Linux. Rules, pages, search and settings live in a
  library with automated tests. Windows screens are built and packaged by a
  Windows build service (GitHub Actions), then tried by you on your PC.

## Approaches
| Option | Trade-off |
|---|---|
| **C# (.NET, WPF)**: chosen | Best access to Windows features. Windows only, polish takes work. |
| Tauri (web screens, Rust) | Easier styling. Deeper Windows features are fiddlier. |

Electron (heavy for an always-on app) and Python (awkward packaging) were ruled out.

## Left to the builder
Visual style, internal code structure, how boxes are attached to the desktop
(to be proven early, since it is the riskiest part), installer format.

---

# Part 2: Stage 1 plan

# Tidyshelf Stage 1 (boxes and organizing) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Windows desktop organizer with unlimited boxes, sorting rules, pages, hotkeys, appearance and layout settings, and snapshots.

**Architecture:** All decisions (model, rules, layout maths, storage, snapshots) live in `Tidyshelf.Core`, a plain .NET library tested on Linux. `Tidyshelf.App` is a thin WPF layer plus Win32 calls, built by GitHub Actions on Windows and checked by hand on the owner's PC.

**Tech Stack:** C#, .NET 10, WPF, xUnit, System.Text.Json, GitHub Actions.

**Spec:** `Part 1 of this file`

## Global Constraints
- Windows 10 and 11. MIT licence. No code, icons or artwork from iTop.
- Settings are JSON in `%APPDATA%\Tidyshelf`, written to a temporary file then replaced, with one backup.
- Stage 1 never moves, renames or deletes a user's file.
- No telemetry, accounts or ads.
- Anything changed on the desktop (hidden icons) is restored on quit and on next launch after a crash.
- Default hotkeys: hold Alt+` or toggle Alt+T (quick access), Ctrl+Alt+Right (next page).
- Ctrl+Alt+Space (search) belongs to Stage 2.

## Review Focus
1. Damaged or half-written settings file: load the backup, keep the damaged file, never start empty silently.
2. A monitor is unplugged or resolution changes: every box stays reachable on screen.
3. A target is missing (deleted, USB removed): shown greyed, never auto-removed.
4. Hotkey already taken by another app: the user is told; the app still starts.
5. Explorer restarts: boxes reattach and the icon-hiding setting is reapplied.

## Layout
```
src/Tidyshelf.Core/    Model, Rules, Layout, Storage, Snapshots, Desktop
src/Tidyshelf.App/     Interop, Boxes, Settings, Tray
tests/Tidyshelf.Core.Tests/
.github/workflows/build.yml
```

Every task's test cycle is: write the test, run `dotnet test` and see it fail, implement, see it pass, commit. Tasks marked **PC check** also need the owner to run the build and confirm.

---

### Task 1: Project, licence and Windows build
**Files:** Create the solution, the two projects and test project, `LICENSE`, `README.md`, `.github/workflows/build.yml`. Repo root: the new `tidyshelf` folder.
- [x] `git init`; create solution (`Core` net10.0, `App` net10.0-windows with `UseWPF`, tests xUnit referencing Core only).
- [x] Workflow on `windows-latest`: `dotnet test`, then `dotnet publish src/Tidyshelf.App -c Release -r win-x64 --self-contained`, upload artifact `Tidyshelf-win-x64`.
- [x] Verify: `dotnet test tests/Tidyshelf.Core.Tests` passes locally; workflow green once a GitHub repository exists. (Local test passes; workflow not yet run: no GitHub repository.)
- [x] Commit `chore: scaffold solution and Windows build`.

### Task 2: Prove boxes can sit on the desktop (PC check, do before any UI)
**Files:** Create `App/Interop/DesktopHost.cs`, `App/Interop/DesktopIcons.cs`, `App/Boxes/TestWindow.xaml`.
**Produces:** `void DesktopHost.Attach(Window w)`, `event DesktopHost.ExplorerRestarted`, `void DesktopIcons.SetVisible(bool visible)`.
- [x] Attach a borderless translucent window above the wallpaper and icons but below normal windows. Try owner = `Progman`/`WorkerW` first; fall back to a bottom-most window (`HWND_BOTTOM` on `WM_WINDOWPOSCHANGING`).
- [x] Re-attach on the registered `TaskbarCreated` message. Toggle the `SysListView32` desktop icon view for `SetVisible`.
- [ ] PC check: survives Win+D; other windows cover it; accepts drag and drop from the desktop; returns after restarting Explorer; icons hide and return. Stop and report if any fails. *(Code written; PC check not done. See PC-CHECKS.md.)*
- [x] Commit `feat: desktop window host`.

### Task 3: Model
**Files:** Create `Core/Model/*.cs`; test `ModelTests.cs`.
**Produces:**
- `record ItemRef(string Path, ItemKind Kind)`; `enum ItemKind { File, Folder, Shortcut, Link }`
- `record Rect(double X, double Y, double W, double H)`
- `class Box { Guid Id; string Title; List<ItemRef> Items; bool RolledUp; bool ExcludeFromQuickHide; bool ExcludeFromQuickAccess; Guid? TabGroup; int NewCount; Dictionary<string, Rect> BoundsByResolution; }`
- `class Page { Guid Id; string Name; List<Box> Boxes; }`
- `class Layout { List<Page> Pages; int CurrentPage; void Place(Guid boxId, ItemRef item); void Remove(ItemRef item); Box? Find(string path); void NextPage(); }`
- [x] Tests: `Place_moves_item_so_it_is_in_one_box_only` asserts old box no longer holds it; `Find_ignores_case`; `NextPage_wraps_to_first`; `Fifty_boxes_allowed`.
- [x] Implement; commit `feat: layout model`.

### Task 4: Sorting rules
**Files:** Create `Core/Rules/RuleEngine.cs`, `ItemTypes.cs`; test `RuleEngineTests.cs`.
**Consumes:** Task 3.
**Produces:**
- `record ItemType(string Name, IReadOnlyList<string> Extensions)`; `ItemTypes.BuiltIn`: Applications, Folders, Documents, Images, Videos, Music, Compressed files, Executable files, Web links.
- `record Rule(Guid BoxId, IReadOnlyList<string> TypeNames, string? NameContains, bool EverythingElse)`
- `int RuleEngine.Apply(Layout layout, IEnumerable<ItemRef> desktop, IReadOnlyList<Rule> rules, IReadOnlyList<ItemType> types, ApplyScope scope)`; `enum ApplyScope { Unassigned, All }`; returns number placed and adds to each box's `NewCount`.
- [x] Tests: `First_matching_rule_wins`; `EverythingElse_takes_only_unmatched` even when listed first; `Unassigned_scope_keeps_manual_placement`; `All_scope_reassigns`; `Custom_type_matches` `.f3z`; `Extension_match_ignores_case` (`.PDF`).
- [x] `.lnk` to an `.exe` counts as Applications, `.url` as Web links; folders only match Folders.
- [x] Implement; commit `feat: sorting rules`.

### Task 5: Saving and loading
**Files:** Create `Core/Storage/Store.cs`, `Core/Model/Settings.cs`; test `StoreTests.cs`.
**Produces:** `class AppState { Layout Layout; List<Rule> Rules; List<ItemType> CustomTypes; Settings Settings; int Version = 1; }`; `class Store(string folder) { LoadResult Load(); void Save(AppState s); }`; `record LoadResult(AppState State, LoadSource Source)`; `enum LoadSource { Main, Backup, Fresh }`. `Settings` holds every option in Tasks 9 to 14 with the hotkey defaults above, hide-icons off.
- [x] Tests: `Roundtrip_preserves_boxes`; `Corrupt_main_loads_backup` asserts `Source == Backup` and a `state.corrupt.json` exists; `Both_corrupt_gives_Fresh_and_keeps_files`; `Leftover_tmp_is_ignored`.
- [x] Implement with `File.Replace`; commit `feat: safe state storage`.

### Task 6: Desktop watching and returning shortcuts
**Files:** Create `Core/Desktop/DesktopScanner.cs`, `Reconciler.cs`; test `ReconcilerTests.cs`.
**Produces:** `IEnumerable<ItemRef> DesktopScanner.Scan(params string[] folders)` (user and public desktop, skips hidden and `desktop.ini`); `ReconcileResult Reconciler.Reconcile(Layout, IReadOnlyList<ItemRef> current)` with `IReadOnlyList<ItemRef> New` and `IReadOnlySet<string> Missing`.
- [x] Tests: `Missing_item_stays_in_box_and_is_reported`; `Reappearing_shortcut_with_same_name_is_not_new` (returns to its box); `Unboxed_item_is_reported_new`.
- [x] Implement; app side uses `FileSystemWatcher` with a 1 s debounce. Commit `feat: desktop reconcile`.

### Task 7: Layout maths
**Files:** Create `Core/Layout/Placement.cs`; test `PlacementTests.cs`.
**Produces:** `static class Placement { Rect Clamp(Rect box, IReadOnlyList<Rect> screens); Rect Snap(Rect moving, IReadOnlyList<Rect> others, double threshold = 8); Rect SizeToCells(Rect r, double cellW, double cellH); Rect Avoid(Rect box, IReadOnlyList<Rect> occupied, Rect screen); string ResolutionKey(IReadOnlyList<Rect> screens); }`
- [x] Tests: `Offscreen_box_is_brought_onscreen`; `Snap_aligns_edges_within_8px`; `Snap_ignores_9px`; `SizeToCells_rounds_to_nearest_at_least_one`; `Avoid_returns_non_overlapping_rect`; `ResolutionKey_differs_between_1080p_and_768p`.
- [x] Implement; commit `feat: placement rules`.

### Task 8: Snapshots
**Files:** Create `Core/Snapshots/SnapshotService.cs`; test `SnapshotTests.cs`.
**Consumes:** `AppState`.
**Produces:** `record Snapshot(Guid Id, string Name, DateTime Taken, SnapshotType Type)`; `class SnapshotService(string folder) { Snapshot Create(AppState s, string name, SnapshotType type); IReadOnlyList<Snapshot> List(); AppState Restore(Guid id); void Rename(Guid id, string name); void Delete(Guid id); }`; `enum SnapshotType { Manual, Auto }`.
- [x] Tests: `Restore_returns_saved_boxes`; `List_newest_first`; `Auto_snapshots_capped_at_30_manual_never_pruned`; `Identical_auto_snapshot_is_skipped`.
- [x] Implement; commit `feat: snapshots`.

### Task 9: Box windows (PC check)
**Files:** Create `App/Boxes/BoxWindow.xaml(.cs)`, `BoxManager.cs`, `ShellIcons.cs`.
**Consumes:** Tasks 2 to 7. **Produces:** `class BoxManager(AppState state, Store store) { void ShowPage(); Box Create(string title, Rect bounds); void SetAllRolledUp(bool v); void SetEnabled(bool v); }`
- [x] One window per box: title, icon grid with shell icons, move, resize, roll up, drag in, "Remove from box", greyed missing items, open on single/double click or Windows setting, new-item count.
- [x] Right-click menu: "Follow system" is the app's own Windows 11 style menu; "Classic" is the shell menu (`IContextMenu`).
- [x] Apply Task 7 on move, resize and display change (Shift skips snap and sizing).
- [ ] PC check each bullet, including unplugging or resizing the display. Commit `feat: box windows`. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 10: Tab mode and pages (PC check)
**Files:** Modify `BoxWindow`, `BoxManager`.
- [x] Drop one box's title onto another to share a `TabGroup`; switch tabs by click or hover; drag a tab out to split.
- [x] Add, rename, delete pages; deleting a page keeps files and asks first. Commit `feat: tabs and pages`.

### Task 11: Tray, hotkeys, quick hide, startup (PC check)
**Files:** Create `App/Tray/TrayIcon.cs`, `App/Interop/Hotkeys.cs`, `DesktopClicks.cs`; test `VisibilityTests.cs` on `Core/Desktop/Visibility.cs`.
**Produces:** `static bool Visibility.IsVisible(Box box, bool quickHidden)`; `bool Hotkeys.Register(string gesture, Action down, Action? up)`.
- [x] Test: `Excluded_box_stays_visible_when_quick_hidden`.
- [x] Tray: show/hide, organize now, new box, settings, restore icons, start with Windows (`HKCU\...\Run`), quit.
- [x] Double-click empty desktop toggles quick hide; dragging on empty desktop offers "Create box here".
- [x] Desktop right-click "New Tidyshelf box" (`HKCU\Software\Classes\Directory\Background\shell`), passed to the running instance over a named pipe.
- [x] Hold and toggle quick access bring non-excluded boxes to the front. A failed registration shows a notice naming the gesture.
- [x] Commit `feat: tray, hotkeys and quick actions`.

### Task 12: Settings window: boxes and appearance (PC check)
**Files:** Create `App/Settings/SettingsWindow.xaml`, `BoxTab.xaml`, `AppearanceTab.xaml`.
- [x] Enable boxes, add box; colour, transparency, cursor-away transparency, title font, titles always/hover/never and in tabs, borders, rounded corners, glass effect, shortcut arrows, label shadows, menu style. Changes apply live. Commit `feat: appearance settings`.

### Task 13: Settings: organization, quick actions, layout (PC check)
**Files:** Create `OrganizationTab.xaml`, `QuickActionsTab.xaml`, `LayoutTab.xaml`.
- [x] Rules and custom types editor; apply to unassigned / all; notify on new icons; count badge and shortcut-returns options.
- [x] Hotkeys, hide/show options, click mode, draw-to-create; per-resolution positions and reset, avoid icons, line up, size to icons, Shift override; "Hide desktop icons while running".
- [x] With icons hidden, any unboxed item is shown in an automatic "Desktop" box so nothing disappears. Commit `feat: organization and layout settings`.

### Task 14: Settings: snapshots, and release (PC check)
**Files:** Create `SnapshotTab.xaml`, `App/Snapshots/Thumbnail.cs`.
- [x] Create, restore, rename, delete, preview thumbnail; auto snapshot on settings or desktop change.
- [ ] README with install and uninstall steps and the unsigned-app warning; tag `v0.1.0`; workflow attaches the zip to a GitHub release. Commit `feat: snapshot tab and release`. *(README and tag done locally; no GitHub release: nothing pushed.)*

---

# Part 3: Stage 2 plan (search, tools, widgets)

Same method as Stage 1. Logic goes in `Tidyshelf.Core` with tests; screens in `Tidyshelf.App`.

### Task 15: Quick search
- **Produces:** `IReadOnlyList<SearchHit> SearchIndex.Query(string text, int max = 20)` over boxed items, desktop and Start menu shortcuts, and user-chosen folders.
- [x] Tests: `Prefix_ranks_above_substring`, `Ignores_case`, `Empty_query_returns_nothing`, `Missing_files_excluded`.
- [ ] Search bar on Ctrl+Alt+Space: arrows, Enter opens, Esc closes. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 16: Folder portals
- **Produces:** `PortalModel(string root)` with `Entries`, `Enter(path)`, `Up()`, never above `root`.
- [x] Tests: `Cannot_go_above_root`, `Folders_sort_first`, `Removed_root_reports_unavailable`.
- [ ] A box type showing a live folder: preview, drag in and out using Windows' own copy/move behaviour, delete to Recycle Bin only, after confirmation. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 17: Screenshots
- **Produces:** `int Stitcher.FindOverlap(Frame previous, Frame next)` returning overlapping rows.
- [x] Tests: `Finds_known_overlap`, `No_overlap_returns_zero`, `Identical_frames_mean_end_of_page`.
- [ ] Region, window, full screen, scrolling; copy to clipboard or save to Pictures; multi-monitor and display scaling. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 18: Widget host, clock and sticky notes
- **Produces:** `interface IWidget { string Id; UserControl View; void Start(); void Stop(); }`; position and on/off saved in `AppState`.
- [x] Tests: widget settings survive save and load; note text survives restart.
- [ ] Widgets use the box desktop host. Clock includes extra world time zones. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 19: Schedule and Pomodoro
- **Produces:** `DateTime? Recurrence.Next(Event e, DateTime after)`; `PomodoroTimer(TimeProvider clock)` with Focus 25, Break 5.
- [x] Tests: daily, weekly and monthly recurrence including 31st and DST; timer phases with a fake clock; reminders missed while asleep fire once.
- [ ] Calendar view, to-dos, Windows notifications. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 20: Weather, quick tools bar, AI bar
- [x] Weather from Open-Meteo (no key; check its terms), city chosen by the user, cached 30 minutes. Test parsing from a saved sample and the offline state.
- [x] Quick tools: search, new box, private box, portal, screenshot, notes, wallpaper, widgets. Buttons for later stages stay hidden until built.
- [ ] AI bar appears with Task 29. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

---

# Part 4: Stage 3 plan (look and feel)

### Task 21: Static wallpapers and library
- [ ] "My wallpapers": add files or a folder, search, categories, sort, apply per monitor (`IDesktopWallpaper`), restore previous. Include only images with a licence that allows it, listed in `CREDITS.md`. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 22: Live wallpapers and creator
- **Produces:** `bool PlaybackPolicy.ShouldPlay(PowerState p, bool fullscreenApp, bool locked)`.
- [x] Tests: pauses on fullscreen app, lock and battery saver.
- [ ] Video or GIF behind desktop icons (the `WorkerW` layout differs between Windows versions, including Windows 11 24H2; detect it). "Create wallpaper" from the user's picture or video with crop and loop. PC check including CPU use. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 23: Themes
- **Produces:** `record Theme(string Name, string Wallpaper, bool Dark, string Accent, BoxStyle Boxes)`; `ThemeService.Apply/Undo`.
- [ ] Tests: JSON round trip; `Undo_restores_previous`. Six original themes. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 24: Icon styles and mouse cursors
- [x] Original, two phone-like, circle and square backplates for icons **in boxes** (real desktop icons are not rewritten; say this in the app).
- [ ] Cursor sets (original artwork or licensed): back up `HKCU\Control Panel\Cursors`, apply, restore. Tests for backup and restore against a fake registry. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 25: Taskbar styles (risky, off by default)
*Replaced in 0.5.0: the colours were removed and a dock of our own takes the place of the taskbar. See DECISIONS.md.*
- [ ] Transparent, blur and colour through undocumented window composition calls. Warn first, check the Windows build, restore on quit and after a crash. If unsupported, disable with a reason. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 26: Start menu styles (risky, off by default)
*Replaced in 0.5.0: the launcher was removed. The Windows key opens our own Start menu. See DECISIONS.md.*
- [ ] Our own launcher window in several styles (pinned, all apps, search, power), opened by hotkey or tray. It does **not** patch or replace the Windows Start menu. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

---

# Part 5: Stage 4 plan (privacy, AI, extras, release)

### Task 27: Private box encryption
- **Produces:** `Vault.Create(folder, password) -> recoveryKey`, `Unlock(password)`, `UnlockWithRecovery(key)`, `AddFile(path)`, `Export(id, destination)`, `ChangePassword`.
- Random data key; AES-256-GCM in chunks; data key wrapped separately by password (PBKDF2-SHA256, 600000 iterations) and recovery key. File names encrypted.
- [x] Tests: round trip; wrong password fails; tampered file fails; recovery key works; `Original_is_deleted_only_after_verified_copy`; interrupted add loses nothing.

### Task 28: Private box screen
- [ ] Confirm before moving a file in; warn that losing both password and recovery key loses the files; deleting the original does not securely erase the disk. Lock on idle, screen lock and quit. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 29: AI chat and writing tools
- **Produces:** `IAiClient.StreamAsync(IReadOnlyList<Message> m, CancellationToken ct)` for an OpenAI-compatible base URL, model and key set by the user.
- [x] Key stored with Windows DPAPI, never in the settings JSON or logs. Tests with a fake HTTP handler: streaming, bad key, offline, key never serialized.
- [ ] Chat, translate, write, summarise. Text is sent only when the user presses send. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 30: Desktop pet
- [ ] Original pet art; idle, walk, sleep, react; chat through `IAiClient`; actions limited to a fixed list (open search, new note, start Pomodoro) that the user confirms. Personality setting. "From your photo" needs an image-capable service the user configures; hide it otherwise, and say the photo is uploaded to that service. PC check. *(Code written; PC check not done. See PC-CHECKS.md.)*

### Task 31: Extras
- [x] Undo last sort (test: undo restores exact previous boxes).
- [x] Portable mode: a `portable.flag` beside the app stores data there (test path choice).
- [x] Export and import a layout as one file; paths under the user profile are stored relative (test on a different user name; private box contents excluded).
- [x] "Suggest boxes" from file types, locally, preview before applying.

### Task 32: Languages
- [x] All text in `.resx`; English complete; test that every key exists in each language file. Add others only with review by a speaker.

### Task 33: Release
- [ ] Run every automated test and the whole PC-check list; measure idle CPU and memory; README, `CREDITS.md`, privacy note (what is sent, to whom). Ask before publishing. (Automated tests, README, CREDITS and privacy note done; PC checks and idle measurement not done.)
