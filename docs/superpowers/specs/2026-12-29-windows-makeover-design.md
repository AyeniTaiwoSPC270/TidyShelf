# Windows makeover: design

Status: approved by the owner on 2026-12-29. All steps are built (0.7.0). The dock runs on the owner's PC. The safety test became part of it: a 45 second question and a crash guard.

**Why:** make Windows look less boring and more organised, as one polished product. No AI.

**Must not happen:** the owner stuck without a taskbar or Start, files moved, or a setting that does nothing.

## Decided by the owner
- The Windows key and Start open Tidyshelf's own menu.
- Our own glass dock replaces the look of the Windows taskbar.
- No pet and no AI.
- New: Scenes, Modes, Quick preview, Now playing widget.

## Approaches for the taskbar
1. **Own glass dock (picked).** Works whatever Windows does to its own bar. Most work.
2. Restyle the Windows taskbar. Little work, but Windows 11 22H2 and later ignore it.
3. Remove taskbar styling.

## Order (each step is a version to try on a real PC)

### 0. Safety test
A small test build that hides the Windows taskbar, shows a plain dock, catches the Windows key and
puts everything back, also after a crash. If it fails on the owner's PC, stop and report.

### 1. Dock and Start (0.5, built)
- Dock: Start, pinned apps, open apps with a mark, clock. Click opens, switches or minimises.
  Right-click pins, closes or opens another window. Drag to reorder.
- The clock area opens Windows' own quick settings and notifications. A button shows the Windows bar
  for hidden icons.
- Windows make room for the dock. It hides for full-screen apps and games.
- Start: search first, pinned apps, all apps, power buttons that ask first. Esc or a click outside closes it.
- Pressing the Windows key alone opens it. Win+E and other combinations are untouched.
- Both are off until switched on. Quitting, uninstalling or a crash brings the Windows bar back.
- The old taskbar colours and the separate launcher styles are removed.

### 2. Scenes and Modes (built, 0.7)
- A Scene sets wallpaper, boxes, dock, Start, widgets' glass and cursor together, with undo.
- A Mode (School, Work, Gaming, or your own) has its own boxes, widgets and Scene.
  Switch from the dock or a shortcut. The present desktop becomes the first Mode.

### 3. Quick preview and Now playing (built, 0.7)
- Space previews the selected file in a box: pictures, PDF, text, video. Space or Esc closes it.
- Now playing shows title, cover and controls for whatever Windows reports as playing.

### Glass look
The owner says the present glass does not look like liquid glass and is sending pictures. The new look
is settled from those before the dock is drawn, then used for the boxes, widgets and windows too.

## Left out
Copies of other products' art, taskbar previews of open windows, app badges, more than one screen's dock.

## Builder's calls
Dock at the bottom centre of the main screen. Same glass, icons and text styles as today.
Behaviour is tested in Core; hiding, hooks and looks are checked on the owner's PC.
