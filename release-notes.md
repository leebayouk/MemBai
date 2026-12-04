## 👋 What's New in MemBai v1.5.3

Hi! MemBai v1.5.3 is here — this one fixes the three tray + update bugs properly, after v1.5.2 missed them. 💚

### 🖱️ Tray right-click really fixed!
Right-clicking the tray icon while the app is closed to the tray now only shows the tray menu — the window stays hidden, for real this time. The real causes were found this time: when the app closed to the tray it popped up a "still running" balloon, and right-clicking the icon dismissed that balloon — which opened the window. That balloon is gone now, and when the tray menu closes, the window is put back to hidden if it was hidden before. Left-click still toggles the window, double-click still opens it at once. And every time the window shows, it is written to the log, so we can prove what opened it.

### 🔄 Automatic updates really fixed!
The app checks for updates by itself now, properly: a failed check retries in 15 minutes instead of waiting 6 hours, and the check runs every 6 hours even after a morning check found nothing — so an update published later that day is found the same day. The check now uses TLS 1.2 and writes the real reason into the log when it fails, instead of failing silently. The tray menu now shows when the last check ran and what it found ("Last update check: 14:32 • Latest: v1.5.3"), so you can see the check actually happened. A balloon about an update now appears at most once a day per version.

### 🪟 Window pops up after an update!
When an update finishes, the new version now always opens its window and shows What's New once — even if it would otherwise start hidden in the tray. The update now passes a flag to the new version and writes it down, so it survives a restart too.

### 💚 Everything else is still here
About MemBai (click the M logo — leebayouk & STVET), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

**Download MemBai.exe below** — just run it, nothing to install. Admin rights are needed for the full Super Clean (standby purge).
