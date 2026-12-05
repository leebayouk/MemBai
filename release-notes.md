## 👋 What's New in RamBai v1.5.15

Hi! RamBai v1.5.15 is here — and Super Clean is faster. 🚀

### 🚀 Super Clean is faster
The trims now use up to 8 workers (your CPU's count) instead of a fixed 4, the file-cache clear runs at the same time as the trims instead of after them, and the second pass is skipped when the first pass freed almost nothing — so a clean on an already-clean PC finishes in about half the time. The freed amount stays the same: the second pass still runs whenever the first pass freed a lot, which is the normal dirty-PC clean.

One honest note: the standby purge itself is one Windows call and no code can make it faster — it is most of the clean's time (~620 ms of a ~1.1 s clean in testing). So the big win here is on repeat cleans, and on seeing the real time.

### ⏱️ Every clean shows how long it took
Right next to the freed amount, the big label now reads e.g. **"Freed 1.77 GB in 2.3s"** — so you can see the speed on your PC instead of guessing. The time is also written to the log.

### 💚 Everything else is still here
RamBai (click the R logo — leebayouk & STVET), green-only design, Game Mode, Clean Profiles, custom auto-clean %, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

**Download RamBai.exe below** — just run it, nothing to install. Admin rights are needed for the full Super Clean (standby purge).

**Please check the About box says v1.5.15** — that proves this build actually reached your PC.
