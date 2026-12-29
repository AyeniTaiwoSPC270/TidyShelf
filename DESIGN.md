# Tidyshelf design

Status: **D Liquid Glass is chosen and applied** (A to C were turned down). Version 0.3.0 not yet seen on Windows.

## Where this comes from
The app's current dark boxes, and Windows 11 conventions. No comparison websites: they were
blocked on the machine that wrote this, so this is judgement, not research.

## Three directions

| | A Quiet Glass (recommended) | B Paper Shelf | C Color Tabs |
|---|---|---|---|
| Mode | dark, see-through | light, solid | dark, solid |
| Box | #12161E at 80% | #FBFAF7 | #211E2E |
| Window / side | #1B1F27 / #15181F | #FFFFFF / #F5F3EE | #211E2E / #1A1826 |
| Text / muted | #F2F4F8 / #AEB6C4 | #1F2421 / #545C56 | #F6F4FB / #BBB5CC |
| Control | #262B35 | #EEEBE4 | #2E2A40 |
| Accent / on accent | #7AB7FF / #08203A | #1F6F54 / #FFFFFF | #FFC24B / #2A1C00 |
| Corners box / control | 12 / 8 | 8 / 6 | 18 / 10 |
| Box labels | plain title and count | title with shelf line | colour pill per box |

A is recommended because boxes sit on the user's own wallpaper: see-through dark stays readable
on most pictures and keeps the wallpaper visible.

## Shared rules
- Type: Segoe UI. 20 semibold headings, 14 labels, 12 hints and file names.
- Spacing: steps of 4 (4, 8, 12, 16, 20, 24). Buttons at least 44 high.
- Text contrast at least 4.5:1. Never show state by colour alone.
- Settings: one sidebar in three groups (Desktop, Extras, App) instead of two rows of tabs.
- Each setting has a name and one plain line saying what it does.
- Empty box: dashed edge, "Drag files here", "Your files stay where they are."
- Errors appear in the page where they happen, not as pop-ups.

## D Liquid Glass (asked for after A to C were turned down)

A see-through glass style in the Apple manner: blurred, colour-boosted panels with a bright
top-left edge and a soft moving highlight. Radius 28 (boxes), pill buttons, three finishes:
Clear, Frost (light, dark text) and Night. The preview is a scroll-driven web page.

The app cannot copy it exactly: Windows gives a window background blur, not light bending,
and per-window blur behaves differently between Windows versions. To be tried on a PC.

### What the app does
- **Surface**: a tint with a brighter top-left, a lit rim, corners of 22, Windows blur behind boxes and
  widgets. Windows paint a deep blue backdrop with pools of colour. Widgets are always Night.
- **Main window**: an icon rail for sections, pills for the pages in a section, dark glass cards.
  A name and one plain line on the left, its control on the right. On or off is always a switch.
- **Choices you can see**: styles, titles, themes and widgets are picked from small live pictures.
- **Boxes**: 48 px icons in 84 by 98 cells, centred title, tools shown only while pointed at.
- **Icons**: our own line set, 24 px grid, 1.8 px round strokes (`Icons.cs`).
- The moving highlight and light bending from the web preview are not in the app.
