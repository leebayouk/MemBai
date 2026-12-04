# MemBai Changelog

All versions of MemBai, newest first. No personal names — just what
changed, in simple English.

## v1.4.0 — WinForms

- Clean Profiles are here! Pick Light (working sets only, fast), Standard (working sets + file cache + modified list) or Super (everything, two passes — the full clean that can free ~1 GB as admin). The Clean button, tray Clean Now and auto-clean all follow your profile, and the "includes" checkboxes show what each profile does.
- The tray icon now changes colour with your RAM — green when RAM is fine, orange when it's high, red when it's very high. You can see how your PC is doing at a glance, without opening the app.
- The main window is now smaller by default (800×600, minimum 780×580) — and the tiny gaming window from v1.3 is gone, the smaller main window replaces it.
- Everything else from v1.3.0 is still here: Game Mode, themes, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.3.0 — WinForms

- Game Mode is here! Turn it on and MemBai cleans your RAM straight away, ready for your game. While a game is fullscreen, auto-clean pauses so it never stutters your game — it starts again when you are back on the desktop.
- A tiny always-on-top gaming window arrived too! A small window that stayed on top of your game with just your RAM % and a Clean button. (Removed in v1.4.0 — the main window is now smaller by default instead.)
- Closing the window now keeps MemBai running in the tray — right-click the tray icon and pick Exit to quit for real.
- Everything else from v1.2.1 is still here: themes, dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.2.1 — WinForms

- Themes are here! Pick Green, Purple, Blue, Red or Gold from the swatches in the bottom bar — the whole window repaints at once, no restart. Your pick is remembered.
- This update is also a test of the automatic updater: if you are reading this after updating from v1.2, the updater worked — it found v1.2.1, showed what's new, downloaded it and swapped it in.
- The README got a friendlier rewrite with emojis, so the project page is easier to read.
- Everything else from v1.2 is still here: dark title bar, Super Clean, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.2 — WinForms

- Dark title bar — the top bar is now the same dark colour as the rest of the app, with working minimise, maximise and close buttons. Drag the top bar to move the window.
- App icon fixed — MemBai.exe now shows the green M icon in Explorer, at every size.
- Automatic updates — MemBai checks for new versions and can update itself. Use "Check for updates" in the tray menu any time.
- What's New — after an update, the app shows what changed. Open it any time from the tray menu or the "What's new" link in the header.
- Top memory hogs — the 5 processes using the most RAM, right on the dashboard.
- Clean history — total RAM freed today and this session, in the bottom bar.
- Super Clean shows its progress — pass 1 of 2, then pass 2 of 2 — while it works.
- Auto-clean also runs when free RAM drops below 2 GB.
- Bug fixes — opening MemBai a second time now brings the window forward instead of doing nothing, the window size is saved correctly when you close from the tray, and small fixes to cleaning and the tray.

## v1.1 — WinForms

- Square corners everywhere — no rounded corners.
- The top Used/Free cards no longer cut off at the top.
- The graph draws from the first sample instead of staying empty.
- The gauge background no longer shows as a black square.
- Code audit — the admin privilege check, a handle leak, and the window opening off-screen after a monitor change were fixed.

## v1.0 — WinForms

- First WinForms release: dark dashboard, big RAM gauge, Used / Free / Standby / Cached cards, live 60-second graph, Super Clean button, auto-clean, minimise to tray, Start with Windows.
- Super Clean frees RAM in two full passes (working sets, file cache, modified list, standby list) and shows the real freed amount big.
- The WinUI 3 v1.0 build is kept for reference in `winui-v1.0/`.
