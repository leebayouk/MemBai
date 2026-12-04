# MemBai v1.1 (WinForms)

A memory cleaner like MemReduct, rebuilt in WinForms with a modern
dashboard: a big animated RAM gauge, Used / Free / Standby / Cached
cards, a live 60-second graph, and a Super Clean button.

v1.1 fixes, from Cedric's screenshot of v1.0: square corners
everywhere (no rounded corners), the top Used/Free cards no longer
cut off (the whole layout is now explicit bounds computed from the
window size), the graph draws from the first sample instead of
staying empty, and the code was double-checked before release.

This is the version Cedric wants. The WinUI 3 v1.0 build is kept for
reference in `winui-v1.0/`.

## What it does

- Shows live RAM usage: total, used, free, standby list, and file cache.
- **Super Clean** frees RAM in two full passes, like MemReduct's
  super cleaner — the second pass is what frees the big chunk:
  1. Empties the working set of every process.
  2. Clears the file system cache.
  3. Flushes the modified list, purges the standby list, and purges
     the low-priority standby list.
  4. Then the whole pass runs once more.
- The freed amount is shown BIG after a clean — "Freed 0.98 GB" —
  and in a tray balloon. It is the real measured number (free RAM
  after minus before), never a guess.
- Checkboxes choose what Super Clean includes: Working sets,
  Standby list, Modified list, File cache. All on by default.
- **Auto-clean**: when RAM usage goes over the limit you set
  (70%, 80% or 90%), it cleans by itself and shows a tray message.
- Minimizes to the system tray. Right-click the tray icon for
  Show / Clean Now / Exit.
- Remembers its window size and position.
- Start with Windows toggle (starts quietly in the tray).

## Admin note — please read this

The standby purge is the part that frees ~1 GB on a normal PC
(the standby list is usually 1-3 GB), and it needs admin rights.
Without admin, Super Clean still empties working sets and clears
the file cache, but the freed amount will be small — and the window
says so next to the button instead of claiming a full clean. Use
"Restart as administrator" (or right-click MemBai.exe and choose
"Run as administrator") for the full Super Clean.

## Tech

- WinForms + .NET Framework 4.8 (built into Windows 10, so the
  .exe just runs — no big runtime, no installer needed).
- Dark theme, green accent (#22C55E), double-buffered painting,
  WS_EX_COMPOSITED so nothing flickers.
- Settings in Registry HKCU\Software\MemBai. Log (errors only) at
  `%LocalAppData%\MemBai\startup.log`.

## Build

See `README-BUILD.txt`. The cloud build runs on GitHub Actions
(Windows runner) and uploads `MemBai-WinForms-exe` — one small
.exe, a few hundred KB.
