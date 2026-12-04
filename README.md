# MemBai — a fast, modern memory cleaner for Windows

Free RAM in one click. MemBai shows your memory live, then cleans it
like MemReduct — with a modern dark dashboard instead of a plain grey
window.

## What it does

| Card | What it shows |
| --- | --- |
| Used / Free | How much RAM is in use, and how much is free |
| Standby | RAM Windows keeps ready to reuse (part of the free RAM) |
| Cached | RAM used by the file cache (also part of the free RAM) |

- **Big animated RAM gauge** — green when RAM is fine, orange when it is high, red when it is very high.
- **Live 60-second graph** — RAM usage over the last minute, updating every second.
- **Top memory hogs** — the 5 processes using the most RAM, right on the dashboard.
- **Super Clean button** — frees RAM in two full passes and shows the real freed amount big, like "Freed 0.98 GB".
- **Auto-clean** — cleans by itself when RAM goes over the limit you set (70%, 80% or 90%), or when free RAM drops below 2 GB.
- **Clean history** — total RAM freed today and this session, in the bottom bar.
- **Minimise to tray** — right-click the tray icon for Show / Clean Now / Check for updates / What's New / Exit.
- **Automatic updates** — MemBai checks for new versions (once a day at most) and can update itself. After an update it shows a What's New window with what changed.
- **Dark theme, square design** — the title bar is the same dark colour as the rest of the app.
- **Tiny and fast** — one small MemBai.exe, about 100 KB. No installer.

## How Super Clean works

Super Clean runs two full passes, in this order:

1. Empties the working set of every process.
2. Clears the file system cache.
3. Flushes the modified list, purges the standby list, and purges the low-priority standby list.
4. Then the whole pass runs once more — the second pass is what frees the big chunk.

The freed amount is measured (free RAM after minus before), never guessed. Checkboxes choose what Super Clean includes: Working sets, Standby list, Modified list, File cache. All on by default.

## Admin note — please read this

The standby purge is the part that frees around 1 GB on a normal PC (the standby list is usually 1–3 GB), and it needs admin rights. Without admin, Super Clean still empties working sets and clears the file cache, but the freed amount will be small — and the window says so next to the button instead of claiming a full clean. Use "Restart as administrator" (or right-click MemBai.exe and choose "Run as administrator") for the full Super Clean.

## Download / Install

Get the latest release here: [MemBai Releases](https://github.com/leebayouk/MemBai/releases)

Download **MemBai.exe** — that is the whole app. No installer, just run it. It needs Windows 10 and .NET Framework 4.8, which is built into Windows 10.

## Usage

- Click **Super Clean** to free RAM now. The status line shows the progress ("Cleaning… Pass 1/2 — working sets…").
- Turn on **Auto-clean** and pick the limit (70%, 80% or 90%) to let it clean by itself.
- **Minimize to tray** keeps MemBai running in the tray when you minimise it.
- **Start with Windows** starts MemBai quietly in the tray at login.
- **Esc** minimises to the tray, **Ctrl+Q** quits.

## Requirements

- Windows 10 (or newer)
- .NET Framework 4.8 (built into Windows 10 — nothing to install)
- Admin rights for the full Super Clean (standby purge)

## Version history

- **v1.2** — Dark title bar, app icon fixed, automatic updates + What's New, top memory hogs, clean history, Super Clean progress, auto-clean on low free RAM, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.1** — Square corners, top cards no longer cut off, graph draws from the first sample, code audit fixes.
- **v1.0** — First WinForms release. The WinUI 3 v1.0 build is kept for reference in `winui-v1.0/`.

## Build

See [README-BUILD.txt](README-BUILD.txt). The cloud build runs on GitHub Actions (Windows runner) and uploads `MemBai-WinForms-exe` — one small .exe.
