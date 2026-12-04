## 🎉 What's New in MemBai v1.5.0

Hi! MemBai v1.5.0 is here — simpler, faster, and the automatic update check finally works properly. 💚

### 🎨 Themes are gone — green only now
MemBai is green only now, simpler and lighter. The gauge and the tray icon still change colour with your RAM (green / orange / red), because those warn you about high RAM.

### 🔄 Automatic update check fixed!
This is the big fix. Before, MemBai only checked for updates when the window opened — and since it starts in the tray on login, it never checked by itself at all. Now it checks 20 seconds after it starts, and every 6 hours after that, even while it sits in the tray. When an update is found, it shows the What's New prompt. When there is no update, it stays silent. If the internet is down, it just retries later — never a crash, never a popup.

### ⚡ Faster and lighter
The gauge, graph and stats reuse their drawing tools instead of making new ones every second, the top memory hogs list pauses while the app is hidden in the tray, and labels only update when the text actually changes.

### 🐛 Bug fixes
- The clean-history totals now work in every region — the "Today" total was always 0 on some computers because of a date-format bug.
- The profile buttons can no longer be switched in the middle of a clean.
- Clean Now from the tray is no longer blocked by the What's New window.
- A second copy of MemBai can no longer run next to the first one after a crash.

### 💚 Everything else is still here
Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

**Download MemBai.exe below** — just run it, nothing to install. Admin rights are needed for the full Super Clean (standby purge).
