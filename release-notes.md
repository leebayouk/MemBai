## 👋 What's New in MemBai v1.5.5

Hi! MemBai v1.5.5 is here — two real fixes, checked thoroughly before release. 💚

### 🟢 Gauge ring fixed for real!
The black line beside the RAM circle is gone. The track is a clear mid-grey now (#5C5C5C), so the unused part of the ring is clearly a grey track, not a black line. The v1.5.4 softening to #404040 was barely lighter than the dark card, so it still read as black next to the bright green arc — and the screenshot showed the old #3A3A3A track, which proved v1.5.4 never reached him at all (see the updater fix below). The glow is a little narrower now too, so the green arc and the grey track look the same width. The % number, the GB numbers and the green / orange / red colours are all exactly the same — only the ring painting changed.

### 🔄 Automatic updates fixed for real!
A found update is no longer just one 3-second balloon a day that is easy to miss. Now it stays in the tray menu as a bold "Update to vX.Y available — click to update" item you can click any time, the tray tooltip says an update is waiting, and the balloon comes back every hour while the update waits. The check now runs every hour (was every 6 hours), a failed check really retries in 15 minutes (before, the 6-hour timer made the "15-minute retry" impossible), and opening the window checks again when the last check is over an hour old. The tray menu still shows when the last check ran, what it found, and the real failure reason when it fails.

### 🪟 Window pops up after an update!
When an update finishes, the new version always opens its window and shows What's New once. That path is now backed up in three places (first shown, first load, and first time the window is opened from the tray), so it cannot stay silent, and the startup log proves the update flag arrived.

### 💚 Everything else is still here
About MemBai (click the M logo — leebayouk & STVET), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

**Download MemBai.exe below** — just run it, nothing to install. Admin rights are needed for the full Super Clean (standby purge).
