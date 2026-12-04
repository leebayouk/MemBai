# MemBai v1.0

A memory cleaner like MemReduct, rebuilt in WinUI 3 with a modern
dashboard: a big animated RAM gauge, Used / Free / Standby / Cached
cards, a live 60-second graph, and a Clean Memory button.

## What it does

- Shows live RAM usage: total, used, free, standby list, and file cache.
- **Clean Memory** frees RAM in three steps, like MemReduct:
  1. Empties the working set of every process.
  2. Clears the file system cache.
  3. Purges the standby list (needs admin rights).
- **Auto-clean**: when RAM usage goes over the limit you set
  (70%, 80% or 90%), it cleans by itself and shows a tray message.
- Minimizes to the system tray. Right-click the tray icon for
  Show / Clean Now / Exit.
- Remembers its window size and position.
- Start with Windows toggle (starts quietly in the tray).

## Admin note

The standby list purge needs admin rights. Without admin, MemBai
still cleans working sets and the file cache, and it says so on the
screen instead of claiming a full clean. Use the
"Restart as administrator" button for a full clean.

## Tech

- WinUI 3 + .NET 8, unpackaged, single-file self-contained build.
- Mica backdrop, green accent (#22C55E).
- Settings in LocalSettings. Startup log at
  `%LocalAppData%\MemBai\startup.log`.

## Build

See `README-BUILD.txt`. The cloud build runs on GitHub Actions
(Windows runner) and uploads `MemBai-exe` and `MemBai-Setup`.
