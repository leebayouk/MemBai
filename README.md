# 🧹 MemBai — Free Your RAM in One Click!

**A fast, friendly memory cleaner for Windows.** 👋

MemBai shows your memory live, then cleans it up like MemReduct — but with a modern dark dashboard instead of a plain grey window. One click, and your PC breathes again. 😌

> ✨ **New in v1.4.0:** 🧹 **Clean Profiles** and 🔴 **Tray icon that changes colour** — plus a smaller window!

---

## 💡 What does it do?

Your PC keeps a lot of RAM "on standby" — memory Windows holds onto just in case. Over time that piles up and your PC starts to feel slow. MemBai frees that RAM for you, safely, and shows you exactly how much it freed. 📊

| Card | What it shows |
| --- | --- |
| 💻 **Used / Free** | How much RAM is in use, and how much is free |
| 🗂️ **Standby** | RAM Windows keeps ready to reuse (part of the free RAM) |
| 💾 **Cached** | RAM used by the file cache (also part of the free RAM) |

---

## 🌟 Features

- 🎮 **Game Mode** — turn it on and MemBai cleans your RAM straight away, ready for your game. While a game is fullscreen, auto-clean pauses so it never stutters your game. Find it in the header or in the tray menu!
- 🧹 **Clean Profiles** — Light (working sets only, fast), Standard (working sets + file cache + modified list) or Super (everything, two passes). Pick one under the gauge — the Clean button, tray Clean Now and auto-clean all follow it!
- 🔴 **Tray icon that changes colour** — green when RAM is fine 🟢, orange when it's high 🟠, red when it's very high 🔴. See how your PC is doing at a glance, without opening the app!
- 🚪 **Close to tray** — closing the window (✕) keeps MemBai running in the tray, so auto-clean and Game Mode keep working. Right-click the tray icon and pick Exit to quit for real!
- 🎯 **Big animated RAM gauge** — green when RAM is fine, orange when it's high, red when it's very high. You can tell how your PC is doing at a glance!
- 📈 **Live 60-second graph** — your RAM usage over the last minute, updating every second.
- 😈 **Top memory hogs** — the 5 processes using the most RAM, right on the dashboard. (Look, no kill button — we just show you who's eating your RAM! 👀)
- 🧹 **Clean button** — frees RAM and shows the real freed amount BIG, like "Freed 0.98 GB". 🎉
- 🤖 **Auto-clean** — cleans by itself when RAM goes over the limit you set (70%, 80% or 90%), or when free RAM drops below 2 GB. Set it and forget it!
- 🕒 **Clean history** — total RAM freed today and this session, in the bottom bar.
- 🎨 **5 themes** — Green 💚, Purple 💜, Blue 💙, Red ❤️ and Gold 💛. Pick one from the swatches in the bottom bar — the whole window repaints instantly, no restart needed. Your pick is remembered!
- 🔔 **Minimise to tray** — right-click the tray icon for Show / Clean Now / Check for updates / What's New / Exit.
- 🔄 **Automatic updates** — MemBai checks for new versions (once a day at most) and can update itself. After an update it shows a What's New window with what changed. ✨
- 🌙 **Dark theme, square design** — the title bar is the same dark colour as the rest of the app. Clean and modern, no clutter.
- 🪶 **Tiny and fast** — one small MemBai.exe, about 110 KB. No installer, no bloat, no ads.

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

Without admin, Super Clean still empties working sets and clears the file cache, but the freed amount will be small — and the window says so next to the button instead of claiming a full clean. Use **"Restart as administrator"** (or right-click MemBai.exe and choose "Run as administrator") for the full Super Clean. 💪 Light works without admin (it only empties working sets); Standard and Super need admin for the modified/standby steps.

---

## ⬇️ Download / Install

Get the latest release here: **[MemBai Releases](https://github.com/leebayouk/MemBai/releases)** 🎉

Download **MemBai.exe** — that is the whole app. No installer, just run it! It needs Windows 10 and .NET Framework 4.8, which is built into Windows 10. 🖥️

---

## 🎮 Usage

- Pick a **Clean Profile** 🧹 (Light / Standard / Super) under the gauge, then click **Clean** to free RAM now. The status line shows the progress ("Cleaning… Super — Pass 1/2 — working sets…").
- Turn on **Game Mode** 🎮 before you play — it cleans once, then pauses auto-clean while your game is fullscreen.
- Turn on **Auto-clean** 🤖 and pick the limit (70%, 80% or 90%) to let it clean by itself.
- Pick a **theme** 🎨 from the swatches in the bottom bar — Green, Purple, Blue, Red or Gold!
- **Minimize to tray** 🔔 keeps MemBai running in the tray when you minimise it. The tray icon changes colour with your RAM — green 🟢, orange 🟠, red 🔴!
- **Start with Windows** 🚀 starts MemBai quietly in the tray at login.
- **Esc** minimises to the tray, **Ctrl+Q** quits. Closing the window (✕) keeps MemBai in the tray — right-click the tray icon and pick Exit to quit for real. ⌨️

---

## 🆕 What's New in v1.4.0

- 🧹 **Clean Profiles are here!** Pick Light (working sets only, fast), Standard (working sets + file cache + modified list) or Super (everything, two passes — the full clean that can free ~1 GB as admin). The Clean button follows your profile.
- 🔴 **The tray icon now changes colour with your RAM** — green when RAM is fine, orange when it's high, red when it's very high. See it at a glance, without opening the app!
- 🪟 **The main window is now smaller by default (800×600)** — and the tiny gaming window from v1.3 is gone, the smaller main window replaces it.
- ✨ Everything else from v1.3.0 is still here: Game Mode, themes, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.3.0

- 🎮 **Game Mode is here!** Turn it on and MemBai cleans your RAM straight away, ready for your game. While a game is fullscreen, auto-clean pauses so it never stutters your game — it starts again when you are back on the desktop. Find it in the header, or in the tray menu.
- 🪟 **A tiny gaming window arrived too!** A small window that stayed on top of your game with just your RAM % and a Clean button. (Removed in v1.4.0 — the main window is now smaller by default instead.)
- 🚪 **Closing the window now keeps MemBai running in the tray** — right-click the tray icon and pick Exit to quit for real.
- ✨ Everything else from v1.2.1 is still here: themes, dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## 🆕 What's New in v1.2.1

- 🎨 **Themes are here!** Pick Green 💚, Purple 💜, Blue 💙, Red ❤️ or Gold 💛 from the swatches in the bottom bar — the whole window repaints at once, no restart. Your pick is remembered.
- 🧪 **This update is also a test of the automatic updater:** if you are reading this after updating from v1.2, the updater worked — it found v1.2.1, showed what's new, downloaded it and swapped it in! 🔄
- 📖 **The README got a friendlier rewrite** with emojis, so the project page is easier and more fun to read. 😊
- Everything else from v1.2 is still here: dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New. ✨

## 🆕 What's New in v1.2

- 🌙 **Dark title bar** — the top bar is now the same dark colour as the rest of the app, with working minimise, maximise and close buttons. Drag the top bar to move the window.
- 🖼️ **App icon fixed** — MemBai.exe now shows the green M icon in Explorer, at every size.
- 🔄 **Automatic updates** — MemBai checks for new versions and can update itself. Use "Check for updates" in the tray menu any time.
- ✨ **What's New** — after an update, the app shows what changed. Open it any time from the tray menu or the "What's new" link in the header.
- 😈 **Top memory hogs** — the 5 processes using the most RAM, right on the dashboard.
- 🕒 **Clean history** — total RAM freed today and this session, in the bottom bar.
- 📊 **Super Clean shows its progress** — pass 1 of 2, then pass 2 of 2 — while it works.
- 🤖 **Auto-clean also runs** when free RAM drops below 2 GB.
- 🐛 **Bug fixes** — opening MemBai a second time now brings the window forward instead of doing nothing, the window size is saved correctly when you close from the tray, and small fixes to cleaning and the tray.

---

## ✅ Requirements

- 🖥️ Windows 10 (or newer)
- 📦 .NET Framework 4.8 (built into Windows 10 — nothing to install)
- 👑 Admin rights for the full Super Clean (standby purge)

---

## 📜 Version history

- **v1.4.0** — Clean Profiles (Light / Standard / Super), tray icon that changes colour, smaller window by default. See [CHANGELOG.md](CHANGELOG.md).
- **v1.3.0** — Game Mode (clean once, pause auto-clean while a game is fullscreen), a tiny always-on-top gaming window (removed in v1.4.0), see [CHANGELOG.md](CHANGELOG.md).
- **v1.2.1** — Themes (Green, Purple, Blue, Red, Gold), friendlier README, updater test release. See [CHANGELOG.md](CHANGELOG.md).
- **v1.2** — Dark title bar, app icon fixed, automatic updates + What's New, top memory hogs, clean history, Super Clean progress, auto-clean on low free RAM, bug fixes. See [CHANGELOG.md](CHANGELOG.md).
- **v1.1** — Square corners, top cards no longer cut off, graph draws from the first sample, code audit fixes.
- **v1.0** — First WinForms release. The WinUI 3 v1.0 build is kept for reference in `winui-v1.0/`.

---

## 🔨 Build

See [README-BUILD.txt](README-BUILD.txt). The cloud build runs on GitHub Actions (Windows runner) and uploads `MemBai-WinForms-exe` — one small .exe. 💻

Made with 💚 for PCs that deserve a little more free RAM.
