<div align="center">

# 🧹 RamBai

**An ultra-light Windows RAM cleaner built for speed, clarity, and total control.**

[![Version](https://img.shields.io/badge/version-v1.5.17-22c55e?style=for-the-badge)](../../releases/latest)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d4?style=for-the-badge&logo=windows)](../../releases/latest)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512bd4?style=for-the-badge)](https://dotnet.microsoft.com/en-us/download/dotnet-framework)
[![WinForms](https://img.shields.io/badge/UI-WinForms-41cd52?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/)
[![Size](https://img.shields.io/badge/Size-%7E140%20KB-10b981?style=for-the-badge)](#-download--install)

[⬇ Download](../../releases/latest) • [✨ Features](#features) • [🆕 What's New](#whats-new-in-v1517) • [💚 About RamBai](#about-rambai)

</div>

---

RamBai shows your memory live, then cleans it up like MemReduct — but with a modern dark dashboard instead of a plain grey window. One click, and your PC breathes again. 😌

> 🎉 **Formerly MemBai** — same app, new name. If you used MemBai before, this is the same cleaner with a new name and a green R logo. Your settings carry over automatically, nothing to set up again.

> ✨ **New in v1.5.17:** 🐛 Unchecking "Minimize to tray" now really quits the app when you close it — before, closing the window always hid RamBai in the tray no matter what the box said. With the box off, the X button and Alt+F4 quit RamBai completely; with it on, closing still hides it in the tray as before.

---

## ⚡ Why RamBai?

Most RAM cleaners are either ugly grey windows from 2005, or bloated apps that eat the very RAM they claim to free. RamBai is neither:

* **🪶 Tiny:** one RamBai.exe, about 140 KB. No installer, no bloat, no ads — just run it.
* **⚡ Fast:** Super Clean trims working sets 4 at a time and reads the process list once, so the full clean finishes quicker — and the freed amount it shows is **measured**, never guessed.
* **🎮 Made for gaming:** Game Mode cleans once before you play, then pauses auto-clean while your game is fullscreen so it never stutters your game.
* **🔄 Keeps itself fresh:** it checks for updates 5 seconds after startup and every 30 minutes after that, and one click updates it — with a What's New so you always know what changed.
* **🌙 Light in the tray:** while it sits hidden in the tray it checks RAM every 5 seconds and does no graph, gauge or hogs work at all — and the tray icon still changes colour with your RAM.

---

## 💡 What does it do?

Your PC keeps a lot of RAM "on standby" — memory Windows holds onto just in case. Over time that piles up and your PC starts to feel slow. RamBai frees that RAM for you, safely, and shows you exactly how much it freed. 📊

| Card | What it shows |
| --- | --- |
| 💻 **Used / Free** | How much RAM is in use, and how much is free |
| 🗂️ **Standby** | RAM Windows keeps ready to reuse (part of the free RAM) |
| 💾 **Cached** | RAM used by the file cache (also part of the free RAM) |

---

## 🌟 Features

- 🎮 **Game Mode** — turn it on and RamBai cleans your RAM straight away, ready for your game. While a game is fullscreen, auto-clean pauses so it never stutters your game. Find it in the header or in the tray menu!
- 🧹 **Clean Profiles** — Light (working sets only, fast), Standard (working sets + file cache + modified list) or Super (everything, two passes). Pick one under the gauge — the Clean button and auto-clean follow it!
- 🔴 **Tray icon that changes colour** — green when RAM is fine 🟢, orange when it's high 🟠, red when it's very high 🔴. See how your PC is doing at a glance, without opening the app!
- 🚪 **Close to tray** — closing the window (✕) keeps RamBai running in the tray, so auto-clean and Game Mode keep working. Right-click the tray icon and pick Exit to quit for real!
- 🎯 **Big animated RAM gauge** — green when RAM is fine, orange when it's high, red when it's very high. You can tell how your PC is doing at a glance!
- 📈 **Live 60-second graph** — your RAM usage over the last minute, updating every second.
- 😈 **Top memory hogs** — the 5 processes using the most RAM, right on the dashboard. (Look, no kill button — we just show you who's eating your RAM! 👀)
- 🧹 **Clean button** — frees RAM and shows the real freed amount BIG, like "Freed 0.98 GB". 🎉
- ⚠️ **Super Clean warning** — before a manual Super Clean starts, a small warning says your PC may freeze or stutter for a few seconds, so save your work first. "Clean anyway" goes ahead, "Cancel" stops it, and "Don't show this again" silences it for good. Light and Standard never show it, and auto-clean and Game Mode never show it either.
- 🤖 **Auto-clean** — cleans by itself when RAM goes over the limit you set — any whole % from 50 to 95, typed or picked in the little box in the bottom bar — or when free RAM drops below 2 GB. Set it and forget it!
- 🕒 **Clean history** — total RAM freed today and this session, in the bottom bar.
- 🔔 **Minimise to tray** — left-click the tray icon to show or hide the window, right-click it for Show RamBai / Game Mode / About RamBai / Check for updates automatically / Exit.
- 👆 **About RamBai** — click the green R logo in the top-left corner (or the version number, or About RamBai in the tray menu) to see who made RamBai and how it was built! 💚
- 🔄 **Automatic updates** — RamBai checks for new versions by itself: 5 seconds after it starts, then every 30 minutes, even while it sits in the tray — and can update itself. Opening the window or the tray menu also checks at once when the last check is over 30 minutes old. A failed check really retries in 15 minutes, and every check is logged. When an update is found while the window is hidden, the tray tooltip says an update is waiting and a balloon comes back every hour while it waits, and opening the window offers the update at once. When an update is found while the window is open, it shows a What's New prompt. When there is no update it stays silent. After an update the new version always opens its window and shows a What's New window with what changed. Click **Check for updates** in the header any time to check right now. ✨
- 🌙 **Dark, square design** — the title bar is the same dark colour as the rest of the app. Clean and modern, no clutter.
- 🪶 **Tiny and fast** — one small RamBai.exe, about 140 KB. No installer, no bloat, no ads.

---

## 🧹 How do the Clean Profiles work?

Pick a profile under the gauge — each one cleans a little differently:

| Profile | What it cleans | Passes | When to use it |
| --- | --- | --- | --- |
| 🍃 **Light** | Working sets only | 1 | A fast clean when you are in a hurry |
| 🧽 **Standard** | Working sets + file cache + modified list | 1 | A normal clean, no standby purge |
| 💪 **Super** | Everything — working sets, file cache, modified list, standby list, low-priority standby | 2 | The full deep clean, frees ~1 GB as admin |

**Super** runs **two full passes**, in this order:

1. 🧽 Empties the working set of every process.
2. 🗑️ Clears the file system cache.
3. 💨 Flushes the modified list, purges the standby list, and purges the low-priority standby list.
4. 🔁 Then the whole pass runs **once more** — the second pass is what frees the big chunk!

The freed amount is **measured** (free RAM after minus before), never guessed. In Super, the checkboxes choose what it includes: Working sets, Standby list, Modified list, File cache. All on by default. In Light and Standard the profile decides, and the boxes just show it — the ones a profile does not do are greyed out. ✅

---

## 👑 Admin note — please read this!

The standby purge is the part that frees around **1 GB** on a normal PC (the standby list is usually 1–3 GB), and it needs admin rights. 🔐

Without admin, Super Clean still empties working sets and clears the file cache, but the freed amount will be small — and the window says so next to the button instead of claiming a full clean. Use **"Restart as administrator"** (or right-click RamBai.exe and choose "Run as administrator") for the full Super Clean. 💪 Light works without admin (it only empties working sets); Standard and Super need admin for the modified/standby steps.

---

## ⬇️ Download / Install

Get the latest release here: **[RamBai Releases](https://github.com/leebayouk/RamBai/releases)** 🎉

Download **RamBai.exe** — that is the whole app. No installer, just run it! It needs Windows 10 and .NET Framework 4.8, which is built into Windows 10. 🖥️

---

## 🎮 Usage

- Pick a **Clean Profile** 🧹 (Light / Standard / Super) under the gauge, then click **Clean** to free RAM now. The status line shows the progress ("Cleaning… Super — Pass 1/2 — working sets…").
- Turn on **Game Mode** 🎮 before you play — it cleans once, then pauses auto-clean while your game is fullscreen.
- Turn on **Auto-clean** 🤖 and pick your own limit — any whole % from 50 to 95 — to let it clean by itself.
- **Minimize to tray** 🔔 keeps RamBai running in the tray when you minimise it, and when you close the window — uncheck it and closing quits RamBai for real instead. The tray icon changes colour with your RAM — green 🟢, orange 🟠, red 🔴!
- **Start with Windows** 🚀 starts RamBai quietly in the tray at login.
- **Esc** minimises to the tray while "Minimize to tray" is on (to the taskbar while it is off), **Ctrl+Q** quits. Closing the window (✕) hides RamBai in the tray while the box is on — right-click the tray icon and pick Exit to quit for real — and quits the app completely while the box is off. ⌨️
- Click the **green R logo** 🟢 in the top-left corner (or the **version number**) to open **About RamBai** and meet the makers!

---

## 🆕 What's New in v1.5.17

- 🐛 **Unchecking "Minimize to tray" now really quits the app!** — before, closing the window always hid RamBai in the tray no matter what the box said, so the checkbox did nothing for closing. Now, with the box off, the X button and Alt+F4 quit RamBai completely — no tray icon, no background timers, the process is gone. With the box on, closing still hides it in the tray as before, and tray Exit and Ctrl+Q still quit for real in both cases. Minimise and Esc are unchanged too: they go to the tray while the box is on, and to the taskbar while it is off.
- 💚 Everything else from v1.5.16 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.16

- ⚠️ **Super Clean now warns you first!** — before a manual Super Clean starts, a small warning says it is aggressive and your PC may freeze or stutter for a few seconds, so save your work first. Press "Clean anyway" to go ahead, or "Cancel" to stop — cancelling cleans nothing and starts no cool-down. Tick "Don't show this again" and it never pops up again (delete the SuperCleanWarningDismissed value in the Registry to bring it back). Light and Standard never show the warning, and auto-clean and Game Mode's clean-on-turn-on never show it either.
- 📝 **Size fixed!** — the About box and the README now say "about 140 KB" (they said 130 KB, but the exe grew a little with the new icon and features).
- 💚 Everything else from v1.5.15 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.15

- 🚀 **Super Clean is faster!** — the trims now use up to 8 workers (your CPU's count) instead of a fixed 4, the file-cache clear runs at the same time as the trims, and the second pass is skipped when the first pass freed almost nothing (under 100 MB). A clean on an already-clean PC finishes in about half the time; a dirty-PC clean still runs both passes and frees the same amount.
- ⏱️ **Every clean shows how long it took** — the big label now reads e.g. "Freed 1.77 GB in 2.3s", and the time is in the "Last cleaned" line, the tray tooltip and the log too.
- 💚 Everything else from v1.5.14 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.14

- 🎉 **New name: MemBai is now RamBai!** — same app, same green style, just a new name. The window, the About box, the tray menu and the tray tooltip all say RamBai now, and the exe is called **RamBai.exe** (update it once and the name changes by itself).
- 🟢 **New green R logo** — the green M is now a green R, same green #22C55E, same chunky rounded style, in every size. Click the R logo in the top-left corner to open About RamBai, same as before.
- 💾 **Your settings carry over** — auto-clean %, Clean Profiles, Game Mode, clean history and Start with Windows all move over from the old MemBai settings by themselves on first run. Nothing to set up again.
- 💚 Everything else from v1.5.13 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.13

- 🤖 **Pick your own auto-clean %!** — the fixed 70% / 80% / 90% dropdown is gone. Type or pick any whole % from 50 to 95 in the little box in the bottom bar. It cleans when RAM goes over your number, or when free RAM drops below 2 GB, same as before. Old installs keep their 70 / 80 / 90 as the starting value; new installs start at 80%.
- 💚 Everything else from v1.5.12 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.12

- ⚡ **Super Clean is faster!** — working sets are now trimmed 4 at a time instead of one by one, and the process list is read once per clean instead of once per pass. Same clean, same freed amount, just quicker. Light and Standard get the same speedup — and tiny processes (under 8 MB of working set) are skipped, since they have almost nothing to free.
- 🔄 **Updates are found faster!** — first check 5 seconds after startup (was 20), then every 30 minutes (was 1 hour). Opening the window or the tray menu also checks at once when the last check is over 30 minutes old. A failed check still retries in 15 minutes, and the once-a-day rule still applies only to the update prompt, not the check.
- 💚 Everything else from v1.5.11 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.11

- 📝 **About has more info!** — the About box (click the green R logo) now says more about how RamBai was made: WinForms and .NET Framework 4.8, one small exe, the real memory engine, Clean Profiles, Game Mode, the live gauge and graph, and automatic updates.
- 🖱️ **Tray menu is shorter!** — Clean Now, What's New, Check for updates, the last-check line and the closing note are gone from the right-click menu. Just Show RamBai, Game Mode, About RamBai, Check for updates automatically, and Exit. Nothing was deleted: Clean Now is still the Super Clean button, What's New is still the "What's new" link, and Check for updates is still the button in the header.
- 🐛 **Bug fixes!** — the updater no longer leaves a What's New behind for an update that never installed; a stalled update download can no longer hang forever; a manual update check while a What's New window is open no longer vanishes silently; and the tray tooltip no longer keeps saying "update available" after the update is gone.
- 💚 Everything else from v1.5.10 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.10

- 🟢 **Gauge track is back!** — the grey ring is back around the RAM circle, the same clear mid-grey (#5C5C5C) as v1.5.5, so you can see how much of the circle is still unused. The borderless gauge area from v1.5.8 stays: no border around the left card and no black panel edge.
- 🌙 **Tray menu hover fixed, and the menu is smaller!** — the hover when you move the mouse over an item is barely there now (a very dark grey, almost the same as the menu), not a bright highlight, and the whole menu is smaller (8pt text, tighter padding). Every item is exactly the same.
- 💚 Everything else from v1.5.9 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.9

- 🌙 **Tray menu redesigned!** — the right-click menu in the tray is dark like the app now, not the big white Windows menu. Same dark #252525 as the dashboard, light text, green checkmarks, dark hover, square corners, and no light column on the left. It is also a little more compact (smaller text), so the whole menu is shorter and narrower. Every item is exactly the same: Show RamBai, Clean Now, Game Mode, Check for updates, What's New, About RamBai, and Exit.
- 💚 Everything else from v1.5.8 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.8

- 🟢 **Gauge redesigned!** — the black line beside the RAM circle is gone for real this time. It was never the track: a thin dark line ran exactly along the top and left edges of the gauge panel itself. The gauge area has no border and no panel edge any more, and no track ring at all — only the green arc shows, floating on the plain dark card.
- 🔄 **New "Check for updates" button!** — in the main window, next to "What's new" at the top. Click it any time to check GitHub right now for a newer version. It always shows a result: the update when one is found, "latest version" when there is none, and the real reason when the check fails.
- 💚 Everything else from v1.5.7 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.7

- 🟢 **Gauge track invisible now!** — the track ring is drawn in exactly the same colour as the card behind it (#252525), so it cannot show as a black line any more. Removing the track in v1.5.6 did not clear it, so the ring is back — but in the background colour itself, the way you picked it. Only the green arc shows.
- 💚 Everything else from v1.5.6 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.6

- 🟢 **Gauge track removed!** — only the coloured arc shows now. The grey ring kept reading as a black line on the PC at every shade, so the track is gone completely: no ring left to turn black. At 0% there is just the number, no ring at all.
- 📝 **About fixed!** — the credits line now shows "leebayouk & STVET" properly. The "&" was hidden before, so it read as "leebayouk STVET".
- 💚 Everything else from v1.5.5 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.5

- 🟢 **Gauge ring fixed for real!** — the black line beside the RAM circle is gone. The track is a clear mid-grey now (#5C5C5C), so the unused part of the ring is clearly a grey track, not a black line. The v1.5.4 softening was barely lighter than the dark card, so it still read as black — and the screenshot proved v1.5.4 never even reached the PC, because the updater is fixed too (below).
- 🔄 **Automatic updates fixed for real!** — a found update is no longer just one 3-second balloon a day that is easy to miss: it now stays in the tray menu as a bold "Update to vX.Y available" item, the tray tooltip says an update is waiting, and the balloon comes back every hour while it waits. The check runs every hour (was every 6 hours), a failed check really retries in 15 minutes, and opening the window checks again when the last check is over an hour old. The tray menu shows the real failure reason when a check fails.
- 🪟 **Window pops up after an update!** — the pop-up is now backed up in three places, so it cannot stay silent, and the startup log proves the update flag arrived.
- 💚 Everything else from v1.5.4 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.4

- 🟢 **Gauge ring fixed!** — the black line beside the RAM circle is gone. The ring is one smooth circle now: the track is drawn as a closed ellipse (the old full-circle arc left a thin black seam at 3 o'clock, right where the green arc ends), and the track is a softer grey instead of near-black, so it reads as part of the gauge. The glow at the ends of the green arc is rounded now too, so there is no hard step where the arc meets the track. The % logic, the numbers and the green / orange / red status colours are all unchanged.
- 💚 Everything else from v1.5.3 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.3

- 🖱️ **Tray right-click really fixed!** — right-clicking the tray icon while the app is closed to the tray now only shows the tray menu, and the window stays hidden. The real causes were found this time: the "still running" balloon popped up when the app closed, and right-clicking the icon dismissed that balloon — which opened the window. That balloon is gone now, and the menu closing puts the window back to hidden. Left-click still toggles, double-click still opens it at once.
- 🔄 **Automatic updates really fixed!** — a failed check now retries in 15 minutes, and the check runs every 6 hours even after a morning check found nothing, so an update published later that day is found the same day. The tray menu now shows when the last check ran and what it found. An update balloon appears at most once a day per version.
- 🪟 **Window pops up after an update!** — when an update finishes, the new version always opens its window and shows What's New once, even if it would otherwise start hidden in the tray.
- 💚 Everything else from v1.5.2 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.2

- 🖱️ **Tray right-click fixed!** — right-clicking the tray icon while the app is closed to the tray now shows only the tray menu — the main window no longer pops up by itself. Left-click on the tray icon now toggles the window (show it when hidden, hide it when visible), and double-click shows it at once. 💚
- 🪶 **Lighter in the tray** — while the window is hidden, RamBai checks RAM every 5 seconds instead of every second, and does no graph, gauge or hogs work at all. Auto-clean, the tray icon colour and the tooltip still work. Showing the window restores full speed at once.
- 🐛 **Bug fixes** — the Windows desktop no longer counts as a fullscreen game (Game Mode used to pause auto-clean while you just sat on the desktop), the long status line can no longer run under the "Today / Session" totals at the smallest window size, and update-check dates now use a fixed format that works in every region.
- 💚 Everything else from v1.5.1 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.1

- 👆 **About RamBai is here!** — click the green R logo in the top-left corner (or the version number, or "About RamBai" in the tray menu) to open it. It shows who made the app and how it was built — WinForms, .NET Framework 4.8, one small exe — plus a link to the project page. Dragging the header still moves the window: only a real click on the logo opens About. 💚
- 💚 Everything else from v1.5.0 is still here: green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.0

- 🎨 **Themes removed** — RamBai is green only now. Simpler, lighter, one colour everywhere. The gauge and the tray icon still change colour with your RAM (green / orange / red), because those warn you about high RAM. 💚
- 🔄 **Automatic update check fixed!** — RamBai now checks for updates by itself: 20 seconds after it starts, and every 6 hours after that, even while it sits in the tray. Before, it only checked when the window opened, so it never checked on a normal login. When an update is found, it shows the What's New prompt. When there is no update, it stays silent. If the internet is down, it just retries later — never a crash, never a popup. The tray menu still has "Check for updates" if you want to check right now, and "Check for updates automatically" (on by default) to turn the automatic check off.
- ⚡ **Faster and lighter** — the gauge, graph and stats reuse their drawing tools instead of making new ones every second, the top memory hogs list pauses while the app is hidden in the tray, and labels only update when the text actually changes.
- 🐛 **Bug fixes** — the clean-history totals now work in every region (a date-format bug made "Today" always show 0 on some computers), the profile buttons can no longer be switched in the middle of a clean, Clean Now from the tray is no longer blocked by the What's New window, and a second copy of RamBai can no longer run next to the first one after a crash.
- 💚 Everything else from v1.4.0 is still here: Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.4.0

- 🧹 **Clean Profiles are here!** Pick Light (working sets only, fast), Standard (working sets + file cache + modified list) or Super (everything, two passes — the full clean that can free ~1 GB as admin). The Clean button follows your profile.
- 🔴 **The tray icon now changes colour with your RAM** — green when RAM is fine, orange when it's high, red when it's very high. See it at a glance, without opening the app!
- 🪟 **The main window is now smaller by default (800×600)** — and the tiny gaming window from v1.3 is gone, the smaller main window replaces it.
- ✨ Everything else from v1.3.0 is still here: Game Mode, themes, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.3.0

- 🎮 **Game Mode is here!** Turn it on and RamBai cleans your RAM straight away, ready for your game. While a game is fullscreen, auto-clean pauses so it never stutters your game — it starts again when you are back on the desktop. Find it in the header, or in the tray menu.
- 🪟 **A tiny gaming window arrived too!** A small window that stayed on top of your game with just your RAM % and a Clean button. (Removed in v1.4.0 — the main window is now smaller by default instead.)
- 🚪 **Closing the window now keeps RamBai running in the tray** — right-click the tray icon and pick Exit to quit for real.
- ✨ Everything else from v1.2.1 is still here: themes, dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.2.1

- 🎨 **Themes are here!** Pick Green 💚, Purple 💜, Blue 💙, Red ❤️ or Gold 💛 from the swatches in the bottom bar — the whole window repaints at once, no restart. Your pick is remembered.
- 🧪 **This update is also a test of the automatic updater:** if you are reading this after updating from v1.2, the updater worked — it found v1.2.1, showed what's new, downloaded it and swapped it in! 🔄
- 📖 **The README got a friendlier rewrite** with emojis, so the project page is easier and more fun to read. 😊
- Everything else from v1.2 is still here: dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New. ✨

## 🆕 What's New in v1.2

- 🌙 **Dark title bar** — the top bar is now the same dark colour as the rest of the app, with working minimise, maximise and close buttons. Drag the top bar to move the window.
- 🖼️ **App icon fixed** — RamBai.exe now shows the green R icon in Explorer, at every size.
- 🔄 **Automatic updates** — RamBai checks for new versions and can update itself. Use "Check for updates" in the tray menu any time.
- ✨ **What's New** — after an update, the app shows what changed. Open it any time from the tray menu or the "What's new" link in the header.
- 😈 **Top memory hogs** — the 5 processes using the most RAM, right on the dashboard.
- 🕒 **Clean history** — total RAM freed today and this session, in the bottom bar.
- 📊 **Super Clean shows its progress** — pass 1 of 2, then pass 2 of 2 — while it works.
- 🤖 **Auto-clean also runs** when free RAM drops below 2 GB.
- 🐛 **Bug fixes** — opening RamBai a second time now brings the window forward instead of doing nothing, the window size is saved correctly when you close from the tray, and small fixes to cleaning and the tray.

---

## ✅ Requirements

- 🖥️ Windows 10 (or newer)
- 📦 .NET Framework 4.8 (built into Windows 10 — nothing to install)
- 👑 Admin rights for the full Super Clean (standby purge)

---

## 📜 Version history

- **v1.5.14** — New name: MemBai is now RamBai (new R logo, RamBai.exe, settings carry over). See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.13** — Pick your own auto-clean % (any whole % from 50 to 95). See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.12** — Super Clean is faster, updates are found faster. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.11** — About has more info, tray menu is shorter, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.10** — Gauge track is back, tray menu hover fixed and menu smaller. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.9** — Tray menu redesigned (dark like the app, green checkmarks, more compact). See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.8** — Gauge redesigned (no border/panel edge around the RAM circle any more), new "Check for updates" button in the main window. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.7** — Gauge track invisible (same colour as the card). See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.6** — Gauge track removed, About "&" fixed. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.5** — Gauge ring fixed for real, automatic updates fixed for real, window pops up after an update. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.4** — Gauge ring fixed, the black line beside the RAM circle is gone. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.3** — Tray right-click really fixed, automatic updates really fixed, window pops up after an update. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.2** — Tray right-click fixed, lighter in the tray, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.1** — About RamBai (click the green R logo to meet the makers). See [CHANGELOG.md](CHANGELOG.md).
- **v1.5.0** — Themes removed (green only), automatic update check fixed, faster and lighter, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.4.0** — Clean Profiles (Light / Standard / Super), tray icon that changes colour, smaller window by default. See [CHANGELOG.md](CHANGELOG.md).
- **v1.3.0** — Game Mode (clean once, pause auto-clean while a game is fullscreen), a tiny always-on-top gaming window (removed in v1.4.0), see [CHANGELOG.md](CHANGELOG.md).
- **v1.2.1** — Themes (Green, Purple, Blue, Red, Gold — removed in v1.5.0), friendlier README, updater test release. See [CHANGELOG.md](CHANGELOG.md).
- **v1.2** — Dark title bar, app icon fixed, automatic updates + What's New, top memory hogs, clean history, Super Clean progress, auto-clean on low free RAM, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.1** — Square corners, top cards no longer cut off, graph draws from the first sample, code audit fixes.
- **v1.0** — First WinForms release. The WinUI 3 v1.0 build is kept for reference in `winui-v1.0/`.

---

## 💚 About RamBai

Open **About RamBai** inside the app — click the green R logo in the top-left corner, or the version number, or "About RamBai" in the tray menu — to see who made RamBai and how it was built, plus a link to this project page. 💚

---

## 🔨 Build

See [README-BUILD.txt](README-BUILD.txt). The cloud build runs on GitHub Actions (Windows runner) and uploads `RamBai-WinForms-exe` — one small .exe. 💻

Made with 💚 for PCs that deserve a little more free RAM.
