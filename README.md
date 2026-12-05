<div align="center">

# 🧹 RamBai

**An ultra-light Windows RAM cleaner built for speed, clarity, and total control.**

[![Version](https://img.shields.io/badge/version-v1.5.14-22c55e?style=for-the-badge)](../../releases/latest)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d4?style=for-the-badge&logo=windows)](../../releases/latest)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512bd4?style=for-the-badge)](https://dotnet.microsoft.com/en-us/download/dotnet-framework)
[![WinForms](https://img.shields.io/badge/UI-WinForms-41cd52?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/)
[![Size](https://img.shields.io/badge/Size-%7E130%20KB-10b981?style=for-the-badge)](#-download--install)

[⬇ Download](../../releases/latest) • [✨ Features](#features) • [🆕 What's New](#whats-new-in-v1514) • [💚 About RamBai](#about-rambai)

</div>

---

RamBai shows your memory live, then cleans it up like MemReduct — but with a modern dark dashboard instead of a plain grey window. One click, and your PC breathes again. 😌

> 🎉 **Formerly MemBai** — same app, new name. If you used MemBai before, this is the same cleaner with a new name and a green R logo. Your settings carry over automatically, nothing to set up again.

> ✨ **New in v1.5.14:** 🎉 MemBai is now RamBai — same app, new name, new green R logo, and the exe is now called RamBai.exe.

---

## ⚡ Why RamBai?

Most RAM cleaners are either ugly grey windows from 2005, or bloated apps that eat the very RAM they claim to free. RamBai is neither:

* **🪶 Tiny:** one RamBai.exe, about 130 KB. No installer, no bloat, no ads — just run it.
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
- 🤖 **Auto-clean** — cleans by itself when RAM goes over the limit you set — any whole % from 50 to 95, typed or picked in the little box in the bottom bar — or when free RAM drops below 2 GB. Set it and forget it!
- 🕒 **Clean history** — total RAM freed today and this session, in the bottom bar.
- 🔔 **Minimise to tray** — left-click the tray icon to show or hide the window, right-click it for Show RamBai / Game Mode / About RamBai / Check for updates automatically / Exit.
- 👆 **About RamBai** — click the green R logo in the top-left corner (or the version number, or About RamBai in the tray menu) to see who made RamBai and how it was built! 💚
- 🔄 **Automatic updates** — RamBai checks for new versions by itself: 5 seconds after it starts, then every 30 minutes, even while it sits in the tray — and can update itself. Opening the window or the tray menu also checks at once when the last check is over 30 minutes old. A failed check really retries in 15 minutes, and every check is logged. When an update is found while the window is hidden, the tray tooltip says an update is waiting and a balloon comes back every hour while it waits, and opening the window offers the update at once. When an update is found while the window is open, it shows a What's New prompt. When there is no update it stays silent. After an update the new version always opens its window and shows a What's New window with what changed. Click **Check for updates** in the header any time to check right now. ✨
- 🌙 **Dark, square design** — the title bar is the same dark colour as the rest of the app. Clean and modern, no clutter.
- 🪶 **Tiny and fast** — one small RamBai.exe, about 130 KB. No installer, no bloat, no ads.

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
- **Minimize to tray** 🔔 keeps RamBai running in the tray when you minimise it. The tray icon changes colour with your RAM — green 🟢, orange 🟠, red 🔴!
- **Start with Windows** 🚀 starts RamBai quietly in the tray at login.
- **Esc** minimises to the tray, **Ctrl+Q** quits. Closing the window (✕) keeps RamBai in the tray — right-click the tray icon and pick Exit to quit for real. ⌨️
- Click the **green R logo** 🟢 in the top-left corner (or the **version number**) to open **About RamBai** and meet the makers!

---

## 🆕 What's New in v1.5.14

- 🎉 **New name: MemBai is now RamBai!** — same app, same green style, just a new name. The window, the About box, the tray menu and the tray tooltip all say RamBai now, and the exe is called **RamBai.exe** (update it once and the name changes by itself).
- 🟢 **New green R logo** — the green M is now a green R, same green #22C55E, same chunky rounded style, in every size. Click the R logo in the top-left corner to open About RamBai, same as before.
- 💾 **Your settings carry over** — auto-clean %, Clean Profiles, Game Mode, clean history and Start with Windows all move over from the old MemBai settings by themselves on first run. Nothing to set up again.
- 💚 Everything else from v1.5.13 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.5.13

- 🤖 **Pick your own auto-clean %!** — the fixed 70% / 80% / 90% dropdown is gone. Type or pick any whole % from 50 to 95 in the little box in the bottom bar. It cleans when RAM goes over your number, or when free RAM drops below 2 GB, same as before. Old installs keep their 70 / 80 / 90 as the starting value; new installs start at 80%.
- 💚 Everything else from v1.5.12 is still here: About RamBai (click the R logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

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
