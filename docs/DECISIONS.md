# Decisions

Choices made where `BUILD.md` was silent or could not be followed as written.

- **Where it was built.** `BUILD.md` says Claude Code runs on the owner's Windows PC. This
  build was done in a Linux cloud container, so nothing in `PC-CHECKS.md` has been run.
  `EnableWindowsTargeting` lets the Windows app compile and publish on Linux.
- **.NET SDK.** Ubuntu's `dotnet-sdk-10.0` package in the cloud container.
- **Solution file.** .NET 10 creates `Tidyshelf.slnx`.
- **Licence holder.** "Tidyshelf contributors"; change it to your name if you prefer.
- **Task 2 gate.** The gate needs a real Windows desktop, so it is *unverified*, not passed
  and not failed. Later tasks were built on top of it. Run the Task 2 checks first.
- **Screens built in code.** Apart from the Task 2 test window, windows are C# rather than the
  XAML files named in the plan.
- **Namespaces.** Layout maths is `Tidyshelf.Core.Geometry` (a `Layout` class already exists).
- **Excluding icons from quick hide.** Real desktop icons can only be hidden all together, so
  exclusion works per box: put the icon in an excluded box.
- **Desktop right-click entry** is off until you turn it on, because it writes to the registry.
- **Themes** change box colours and wallpaper only, not Windows' own light or dark setting.
- **Icon styles** apply to icons in boxes; desktop icons are not rewritten.
- **Cursor sets** replace the arrow, hand and text cursors only.
- **Live wallpaper** plays on the main monitor only.
- **Screenshots** are copied to the clipboard and saved to Pictures\Tidyshelf.
- **Snapshot preview** is a drawing of box positions, not a screen capture.
- **Layout export** leaves out options other than box style, plus notes, reminders and keys.
- **Text files.** Interface text is wrapped in `L.T`; the English wording is the key. The
  diagnostic `--desktop-test` window is left in plain English.
- **Version tag** `v0.1.0` was put on the Task 14 commit, locally. Nothing has been pushed.

## Added after trying the app under Wine

- A first start (no saved data) creates one box titled "Drag files here", so the app is not just a tray icon.
- A crash is written to `error.log` in the data folder.
- `Tidyshelf.App.exe --self-check` opens every screen on temporary data and writes `self-check.txt`.
  It finds screens that crash; it does not check looks or behaviour.
- A widget switched on for the first time is placed where it covers no box or other widget.

## The 0.3.0 redesign

- **One window.** Home and Settings became one window with sections down the side.
- **First start** no longer makes an empty box. Home offers "Tidy my desktop" instead.
- **Tidy hides the real icons**, or every icon would show twice. Windows hides the Recycle Bin with
  them, so a Recycle Bin entry goes in the Programs box. Quitting brings the real icons back.
- **The Desktop box** (unboxed items, while icons are hidden) shows only when it has something in it.
- **Five themes** use the new wallpapers; Graphite is still two colours drawn by the app.

## Sharpness and black corners (0.3.1)

- **Blur behind boxes is off** unless switched on. On a real Windows 11 PC the undocumented blur call
  first did nothing and later painted black behind the boxes. Plain see-through glass always works.
- **Icons are fetched at twice their size** and scaled down. Small icons that Windows leaves alone in
  the middle of a large picture are fetched at their normal size instead.
- **A shortcut without a usable icon** (Store apps, mostly) shows the icon of what it opens.
- **Label shadows** are a separate layer, because an effect on text blurs the letters.

## AI and pet removed (after 0.3.1)

- The owner does not want AI in Tidyshelf. The AI page, bar and tools, pet chat and pet-from-photo are gone.
- The owner then asked for the desktop pet to go as well.
- **Saved AI keys are deleted** the next time the app starts, because nothing can use them.

## Glass drawn by the app (0.4.0)

- Windows cannot bend light behind a window, but only the wallpaper is behind a box. So the app **draws the
  glass itself** from the wallpaper file, and no longer uses the undocumented blur for boxes and widgets.
- The picture is **compared with the visible desktop**. If another program paints a different one, the
  desktop is asked to draw itself; if that does not match either, plain see-through glass is used.
- **Old built-in looks are replaced once** when the settings are read (the dark default, Clear, Frost and the
  themes). A colour or opacity you chose yourself stays.
- **Windows of the app are always light**, as in the owner's picture. Widgets use dark or light text to suit
  the wallpaper.
- A box window is 26 px larger on each side for its shadow. Clicks there go to the box next to it, but not
  to the desktop below.
- **Crashes while starting are written to `error.log`** too. Before, only later ones were.

## Own dock and Start menu, no launcher (0.5.0)

- The owner wants Tidyshelf to **change the Start menu and taskbar**, not to add a launcher beside them. The
  launcher, its three styles and its shortcut are gone, and so are the taskbar colours, which newer Windows ignored.
- **One switch for both.** The dock without the Windows key, or the other way round, would leave two Start menus.
- **Off until switched on**, and then it asks "does it work?" for 45 seconds. No answer means going back.
  This replaces the separate dock test program.
- The Windows taskbar is set to hide automatically and its window is hidden. The old setting is written to
  `taskbar-before.txt` first. A second copy of the program (`--guard`) waits and restores it after a crash.
- **Restoring a snapshot does not switch the dock** on or off.
- The first pins come from the Windows taskbar's pinned shortcuts. Pinned store apps cannot be read from there,
  so a few everyday apps are added.
- Start's glass shows a **blurred picture of the screen behind it**, taken when it opens and never saved.
- **The Windows key** keeps its usual meaning in full-screen apps, and while a program that runs as administrator
  is in front, because Windows hides those keys from other programs.
- Not there: flashing or badges for new messages, previews of open windows, and a dock on a second screen.
- **Live wallpapers** have a button of their own, and adding one plays it at once. A video that cannot play is
  not kept, so it cannot leave a black screen or complain at every start.

## First run on a real PC (0.5.1)

- **The dock of 0.5.0 crashed on every real PC.** It asked Windows for the file date of an app address
  (`shell:AppsFolder\…`). Windows refuses that; Wine, where it was tested, does not. The build now also runs the
  app itself on real Windows (`--self-check --real`): dock on, Windows key, dragging a box, dock off.
- **Live wallpapers keep playing while the battery saver is on.** They used to pause without saying so, which
  looked like a fault. Pausing is now a switch on the Wallpapers page, off by default.
- **A video that stands still for some seconds is started again**, for example after sleep.
- **Boxes and widgets resize by every edge and corner.** The old handle was invisible and lay mostly outside the
  round corner. A small mark now shows in the corner under the pointer.
- **Raised boxes leave the desktop for that moment.** Windows keeps windows that belong to the desktop below all
  other programs, so holding Alt+` did nothing on a real PC. They go back to the desktop when lowered.

## Scenes, Modes, Quick preview and Now playing (0.7.0)

- **Scenes replace the old themes.** They were the same idea with less in it. A ready-made scene only brings colours,
  so icon shapes and title settings stay as chosen. A saved scene brings back the whole box style.
- **The glass of the dock, Start and widgets takes a scene's colour.** Without a scene it keeps taking its colour from
  the wallpaper.
- **A new mode is a copy of the present desktop**, not an empty one, so nothing seems to be lost. Boxes, sorting rules,
  widgets, hidden icons and the look belong to a mode. Notes, reminders, the dock's apps and all options are shared.
- **A file that arrives while another mode is on** is sorted when you next switch, by the rules of that mode.
- **With only one mode left there are no modes**, and the dock hides its button.
- **An old snapshot does not delete modes.** It goes into the mode in use.
- **Quick preview never runs anything.** Web pages and scripts are shown as text. Windows draws PDF pages (the first 40).
  Office files show the picture File Explorer has for them, or their icon.
- **Space needs a click on the box first**, because the keyboard belongs to the window in front.
- **Now playing asks Windows, not the music app.** It works for whatever Windows shows on its own media controls, and
  sends nothing anywhere.
- **After a PDF was shown, the app ends itself at the very end of quitting.** `Windows.Data.Pdf` destroys its graphics
  device while the process unloads, which crashed (c000000d) on the build server. A dump showed it. Everything is saved
  and the taskbar is back before that point.
