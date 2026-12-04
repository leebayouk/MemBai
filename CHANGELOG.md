# MemBai Changelog

All versions of MemBai, newest first. No personal names — just what
changed, in simple English.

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
