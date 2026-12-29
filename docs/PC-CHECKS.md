# PC checks

**Most of this has not been performed by a person.** The app is built on Linux. Each build is also opened on a real
Windows Server, which checks by itself: the dock and taskbar, the Windows key, resizing and raising a box, scenes and
modes with undo, Quick preview, and Now playing. On the owner's Windows 11 PC, version 0.5.1 showed boxes, widgets and
the dock with the Windows taskbar hidden. Tick a box only after you have seen it work on your PC.

Everything is in the main window: open Tidyshelf, or double-click the tray icon.

## Getting back to normal
| If this is wrong | Do this |
|---|---|
| Desktop icons stay hidden | `Tidyshelf.App.exe --restore-icons` |
| The Windows taskbar stays hidden | `Tidyshelf.App.exe --restore-taskbar`, or Windows Settings > Personalisation > Taskbar > Taskbar behaviours, and sign in again |
| Cursors | Style > Mouse > Restore my cursors, or Windows Settings > Mouse > Additional mouse settings > Pointers > Scheme: "Windows Default" |
| Wallpaper | Wallpapers > Gallery > Restore previous wallpaper |
| Start with Windows | the switch on Home, or delete `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value `Tidyshelf` |
| Desktop right-click entry | `reg delete HKCU\Software\Classes\Directory\Background\shell\Tidyshelf /f` |

Before testing cursors you can also save a copy of them yourself:
`reg export "HKCU\Control Panel\Cursors" cursors-backup.reg`

Test file features (portals, private box) only on files you made for the test, in a temporary folder.

## Task 2: boxes on the desktop (gate: do this first)
Quit Tidyshelf, then run `Tidyshelf.App.exe --desktop-test`.
- [ ] The test box stays visible after Win+D
- [ ] Other windows cover it
- [ ] A file dragged from the desktop onto it is listed, and the file is not moved
- [ ] It returns after restarting Explorer (Task Manager > Windows Explorer > Restart)
- [ ] "Hide or show desktop icons" hides the icons and brings them back
- [ ] "Quit test" leaves the desktop icons visible

**If any of these fails, stop and report it:** boxes and widgets are all built on this.

## Stage 1: boxes
- [ ] Task 9: create, rename, move, resize, roll up and out (one and all), delete a box
- [ ] Task 9: drag desktop files in; the originals stay on the desktop
- [ ] Task 9: open by single and double click, and "follow Windows"
- [ ] Task 9: both right-click menu styles; submenus such as "Send to" work in Classic
- [ ] Task 9: delete a boxed test file: it shows greyed and can be removed from the box
- [ ] Task 9: change resolution or unplug a monitor: every box and widget stays reachable
- [ ] Task 9: moving snaps to other boxes; holding Shift does not
- [ ] Task 10: drop a title on a title to make tabs; switch by click and hover; drag a tab out
- [ ] Task 10: add, rename, delete pages; Ctrl+Alt+Right changes page
- [ ] Task 11: tray menu; hold Alt+` and toggle Alt+T; a taken shortcut gives a notice
- [ ] Task 11: double-click empty desktop hides and shows; excluded boxes stay
- [ ] Task 11: drawing on empty desktop offers "Create box here"
- [ ] Task 11: desktop right-click "New Tidyshelf box" (turn it on in Boxes > Shortcuts)
- [ ] Task 11: Start with Windows works after signing in again
- [ ] Task 11: restart Explorer: boxes return and icon hiding is applied again
- [ ] Task 12: every appearance option changes the boxes at once
- [ ] Task 13: rules sort new and existing icons; custom type; new-icon notice and count
- [ ] Task 13: remember positions per resolution, reset, avoid icons, size to whole icons
- [ ] Task 13: with "Hide desktop icons while running", unboxed items are in the Desktop box; icons return on Quit and after ending the process and starting again
- [ ] Task 14: create, preview, restore, rename, delete snapshots; automatic ones appear
- [ ] Task 14: damage `state.json` on a copy of your data: the backup loads and you are told

## Stage 2: search, tools, widgets
- [ ] Task 15: Ctrl+Alt+Space, arrows, Enter, Esc; chosen folders are searched
- [ ] Task 16: folder portal: browse, preview, drag in and out (copy and move), delete goes to the Recycle Bin after confirming
- [ ] Task 17: region, window, full screen and scrolling screenshots, on scaled and second monitors
- [ ] Task 18: clock with extra time zones; sticky note text is there after restarting
- [ ] Task 19: calendar, to-dos, a reminder a minute ahead, a reminder missed during sleep fires once, Pomodoro
- [ ] Task 20: weather for your city, and with the network off; quick tools buttons
- [ ] Task 20: read Open-Meteo's current terms (the page could not be opened during the build)

## Stage 3: look and feel
- [ ] Task 21: add files and a folder, search, categories, sort, apply per monitor, restore
- [ ] Task 22: video and GIF play behind the icons; pause for full screen, lock, battery saver
- [ ] Task 22: note your Windows version and whether the live layer works; check CPU use
- [ ] Task 22: "Create your own" keeps the chosen part and loops
- [ ] Task 23: each theme applies; Undo theme brings back colours and wallpaper
- [ ] Task 24: icon styles in boxes; both cursor sets apply and restore
- Tasks 25 and 26 (taskbar colours and launcher) were replaced by the dock and Start menu, see below.

## Stage 4: privacy, extras
- [ ] Task 28: create the private box, note the recovery key, add a test file, save a copy, move it out; wrong password refused; locks on Win+L, after 5 idle minutes and on Quit
- [ ] Task 31: undo last sort; portable mode; export then import; suggest boxes
- [ ] Task 32: screens show English text everywhere

## Task 33: release
- [ ] Every box above has been checked
- [ ] Idle for 10 minutes: CPU near 0% and memory noted in Task Manager (not measured in this build)
- [x] GitHub Actions workflow is green
- [ ] Publish the release only after you decide to

## What was tried without Windows

The published app was run under Wine 9 on Linux with stand-in fonts. Every screen in
`--self-check` opened, the first-start box appeared, rolled up, and showed its right-click menu.
Wine is not Windows: **no check in this file counts as passed because of it.** The wallpaper
service does not exist there, so nothing about wallpapers was tried.

On your PC, you can first run `Tidyshelf.App.exe --self-check` and send back `self-check.txt`
(written next to the program). It uses temporary data.

## Liquid glass (not seen on Windows)

- [ ] 0.4.0: boxes and widgets show the wallpaper blurred inside and bent at the edge, with smooth corners and no black. (0.3.0 had black corners on a real Windows 11 PC.)
- [ ] 0.4.0: the picture in the glass lines up with the wallpaper around it, also after changing the wallpaper and at 125% or 150% display scale.
- [ ] 0.4.0: with two monitors, glass on both shows the right part of the wallpaper.
- [ ] 0.4.0: with a live wallpaper, or a desktop program such as iTop running, the glass is plain and never shows a wrong picture.
- [ ] 0.4.0: dragging and resizing a box stays smooth, and scrolling in the main window too.
- [ ] 0.4.0: names in boxes and text in widgets are readable on a light and on a dark wallpaper.
- [ ] 0.4.0: clicking right next to a box, on its shadow, does nothing strange.
- [ ] 0.3.1: icons and labels in boxes look sharp, and Adobe Express, Dropbox and WhatsApp show their own icons.
- [ ] Clear, Frost and Night are each readable on your wallpaper.
- [ ] Menus, Settings and dialogs are light and readable; arrows in drop-down lists show properly.

A colour you mixed yourself in an earlier build is kept: press a finish button to get the clear glass.

## Installer and main window (tried only under Wine)

- [ ] `Tidyshelf-Setup.exe` installs, and the logo shows on the shortcuts, tray and Apps list.
- [ ] The main window opens from the shortcut and from the tray.
- [ ] Uninstalling while the app runs closes it, restores desktop icons and taskbar, and keeps your data.

## New in 0.3.0 (tried only under Wine)

- [ ] Home > Tidy: three boxes appear, every desktop icon is in one of them, and the real icons are hidden
- [ ] The Recycle Bin in Programs shows its icon and opens
- [ ] Undo tidy: the boxes go, the real icons come back, and no file was moved
- [ ] After Tidy, Quit brings the real icons back; opening Tidyshelf again brings the boxes back
- [ ] A new file saved to the desktop lands in Files by itself
- [ ] Icons in boxes are sharp, and pictures show a small preview
- [ ] The main window has round corners on Windows 11, snaps, resizes, and fits the screen when maximised
- [ ] Wallpapers: "Use" changes the wallpaper, and "Restore previous wallpaper" brings yours back
- [ ] The X on a widget appears when you point at it; dragging an empty part moves it
- [ ] Menus from the tray icon are dark and readable

## Dock and Start menu (0.5.0, not yet run on Windows)

Under Wine these worked: pins, marks, opening, minimising, dragging, search, the Windows key, the countdown, the
restore command and the crash guard. Wine has no real taskbar to hide and no layer for live wallpapers.

- 0.5.0 crashed here on a real PC. 0.5.1 fixes that, and the build runs it on Windows Server.
- [ ] Turn it on: the Windows taskbar goes away and stays away, and other windows get its space
- [ ] Without an answer, everything goes back after 45 seconds
- [ ] The Windows key alone opens Tidyshelf's Start and not the Windows one; Windows + E still works
- [ ] A maximised window stops above the dock; a full-screen video or game hides it
- [ ] The first pins match the old taskbar; open apps join their pin and do not get a second place
- [ ] Store apps (Photos, Calculator) show their icon, open, and are marked as open
- [ ] Typing right after the Windows key searches; Enter opens the first app
- [ ] Wi-Fi, sound, calendar and notification panels open from the dock
- [ ] The small arrow shows the Windows taskbar, and it hides again afterwards
- [ ] Menus of the dock close when you click elsewhere
- [ ] Quit, uninstall, and ending Tidyshelf in Task Manager each bring the Windows taskbar back as it was
- [ ] After a restart with "Start with Windows" on, the dock is there
- [ ] Boxes near the bottom of the screen are not under the dock

## Live wallpapers (0.5.0)
- [ ] A video keeps moving for 10 minutes, with battery saver on, and again after sleep (0.5.1)
- [ ] Add live wallpaper with an MP4 and a GIF: each plays at once, behind the icons
- [ ] It still plays with desktop icons hidden (Windows 11 24H2 had trouble with this) and after a restart
- [ ] Your own videos show a small picture in the gallery
- [ ] A video Windows cannot play gives a message, and the normal wallpaper stays

## 0.7: scenes, modes, previews and music
- [ ] Scenes: each one changes the wallpaper, boxes, dock and widgets; Lilac and Dawn also change the mouse pointer
- [ ] Undo scene brings back the old wallpaper, also a live one, and the old pointer
- [ ] Save my look as a scene, choose another, and go back to it
- [ ] With two screens, both get their wallpaper back
- [ ] Modes: add School, move a box, switch back and forth: each mode keeps its own places
- [ ] Switch modes from the dock, the tray icon and Ctrl+Alt+M
- [ ] A file saved to the desktop in one mode is sorted after switching to another
- [ ] Quick preview: photo (also one taken with the phone upright), PDF, text, video with sound, song, Word file, folder
- [ ] Space, Esc and the arrow keys work in a preview, and the box has the keyboard again afterwards
- [ ] Now playing: Spotify, YouTube in a browser: title, picture, pause, next and previous
