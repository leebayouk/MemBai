# MemBai Changelog

All versions of MemBai, newest first. No personal names — just what
changed, in simple English.

## v1.5.10

- 🟢 Gauge track is back — the grey ring is back around the RAM circle, the same clear mid-grey #5C5C5C (92 vs the #252525 card = 55 levels, clearly grey not black) as v1.5.5, 13px, round caps, drawn as a closed ellipse (no seam) before the glow and the arc. The v1.5.8 gauge-area redesign stays: no border around the left card (BorderlessPanel), no panel-edge black line (background painted with a 1px outset, ring inset 24px from the panel edge). The % logic, GB numbers, status colours and layout are unchanged.
- 🌙 Tray menu hover fixed and the menu is smaller — the v1.5.9 hover (#2C2C2C) showed on the real PC as a clear lighter band across the whole row whenever the mouse moved over an item. The hover is now a barely-there #2A2A2A (only 5 levels above the #252525 menu background), and every hover/pressed/check colour in DarkMenuColors is set to that same colour, so no renderer path can fall back to a bright default highlight — and no border is drawn around the hovered item. The menu is also smaller: 8pt text (was 8.5pt) and tighter outer padding (1px, was 2px), so the whole menu is shorter and narrower. Every item is exactly the same as before — same order, same labels, same checked states, same click actions: Show MemBai, Clean Now (Super), Game Mode, Check for updates, Last update check, What's New, About MemBai, Check for updates automatically, the closing note, Exit. Right-click while hidden still shows only the menu (the window stays hidden), left-click still toggles, and the menu still closes after a click.
- Everything else from v1.5.9 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.9

- 🌙 Tray menu redesigned — the right-click menu in the tray is dark like the app now, not the big white Windows menu. A custom renderer (DarkTrayRenderer in Controls.cs) paints it #252525, the same dark as the dashboard cards, with light #F0F0F0 text, green checkmarks for Game Mode and "Check for updates automatically", a #2C2C2C hover, a 1px #3A3A3A border, square corners, and no light column down the left side (the check column is dark too). The two grey info lines ("Last update check: …", "Closing the window keeps MemBai in the tray — Exit to quit") are drawn in the muted #9A9A9A grey so they stay readable on dark instead of black-on-dark. The menu is also more compact: 8.5pt text instead of the default 9pt, so the longest line is 16px narrower and every item is a little shorter. Every item is exactly the same as before — same order, same labels, same checked states, same click actions: Show MemBai, Clean Now (Super), Game Mode, Check for updates, Last update check, What's New, About MemBai, Check for updates automatically, the closing note, Exit. Right-click while hidden still shows only the menu (the window stays hidden), left-click still toggles, and the menu still closes after a click.
- Everything else from v1.5.8 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.8

- 🟢 Gauge redesigned — the black line beside the RAM circle is gone by design, not by another shade fix. Pixel proof from the v1.5.7 screenshot: a 1px (19,19,19) line ran exactly along the TOP edge (y=94, x77-245) and the LEFT edge (x=76, y95-263) of the GaugePanel rectangle — and nowhere else. That is the panel control's own edge: GaugePanel suppressed its background paint (empty OnPaintBackground), so the 1px top/left edge was never painted and showed dark, while the track was already invisible (#252525) in v1.5.7 and was never the line. The redesign: the track is gone for good (no TrackPen, no track ellipse), the panel now paints its background (edges included, with a 1px outset fill), its BorderStyle is explicitly None, and the ring is inset 24px (was 16px) so the arc and glow sit further from the panel edge. The left card is now a new BorderlessPanel with no 1px #3A3A3A border at all — that rectangle was also visible as dark lines around the whole left column in the screenshot (58,58,58 at the card edges). Only the coloured arc shows now, floating on the plain #252525 card. The % logic, GB numbers, status colours and layout are unchanged.
- 🔄 New "Check for updates" button in the main window header, next to "What's new" (green outline, 140px wide). The automatic check has never reliably reached the PC, so there is now a button to click: it runs a manual check at once (bypasses the timer and the once-a-day prompt rule), is disabled and shows "Checking…" while the check runs, and always shows a result — the update prompt when one is found, "You are on the latest version (vX.Y)" when there is none, and "Could not check for updates (reason)" when it fails. The tray menu "Check for updates" item is still there too.
- Everything else from v1.5.7 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.7

- 🟢 Gauge track invisible now — the track ring is drawn in exactly the card background colour (#252525), the same `Ui.Card` the gauge background, the gauge BackColor and the left card all use, so it is invisible by construction: no shade left to read as a black line. v1.5.6 removed the track completely and the line was still reported, so the ring is back in the background colour itself, the way the user picked it — closed ellipse, same 13px width, round caps, same geometry, only the colour makes it vanish. The audit also checked every other line near the gauge: in v1.5.6 no code at all drew a ring (only the arc + glow), the gauge panel has no border, and the only other dark line nearby is the left card's 1px square border (#3A3A3A) around the whole card — a straight card edge, not the circle. A pixel render check at 0/26/50/100% shows zero grey and zero near-black pixels in the ring band. The % logic, GB numbers, status colours and layout are unchanged.
- Everything else from v1.5.6 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.6

- 🟢 Gauge track removed — only the coloured arc shows now. The track kept reading as a black line on the user's PC at every shade (#3A3A3A, #404040, #5C5C5C), so changing the shade again would not fix it: the track drawing is gone completely from `GaugePanel.OnPaint` (`Controls.cs`) — no track pen, no track ellipse, nothing to turn black. The arc (green <75%, orange 75–85%, red >85%, round caps, same 13px width, same glow) is drawn straight onto the plain #252525 card. At 0% there is no arc and no ring, just the numbers; at 100% the arc is a full closed circle with no seam. The % logic, GB numbers, status colours and layout are unchanged.
- 📝 About fixed — the credits line now shows "leebayouk & STVET". The "&" was hidden because a WinForms Label treats "&" as a shortcut marker by default; the About labels now have UseMnemonic = false, so the "&" is drawn as a normal character.
- Everything else from v1.5.5 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.5

- 🟢 Gauge ring fixed for real — the black line beside the RAM circle is gone. The track is now a clear mid-grey (#5C5C5C). Proof from the screenshot: its track pixels were 50–58, max 58 = #3A3A3A, the pre-1.5.4 colour — so v1.5.4 never reached him at all. And even the v1.5.4 softening to #404040 was only 27 levels above the #252525 card, so it still read as black next to the bright green arc (a pixel render check: old track 58 vs card 37 = 21 levels, v1.5.4 64 vs 37 = 27 levels, new 92 vs 37 = 55 levels — clearly grey now). The closed-ellipse track from v1.5.4 stays (no seam — the colour was the real problem, not the seam), and the glow is narrower now (17px instead of 19px) so the green arc and the grey track look the same width. The % logic, GB numbers, status colours and layout are unchanged.
- 🔄 Automatic updates fixed for real — three real causes, all found by reading the whole update chain: (1) an update found while the window was hidden was delivered ONLY as one 3-second balloon, at most once a day, then stashed silently — a user who lives in the tray misses a 3-second balloon almost every time, so the update was found by the code and never seen by the user. Now a found update stays in the tray menu as a bold "Update to vX.Y available — click to update" item, the tray tooltip says an update is waiting, and the balloon comes back every hour while the update waits. (2) The "failed check retries in 15 minutes" from v1.5.3 never worked: the timer interval was fixed at 6 hours, so the retry tick only arrived 6 hours later — the 15-minute branch was dead code. The timer interval now follows the last result (15 minutes after a failure, 1 hour after a success), and the check runs every hour instead of every 6 hours, so a new version is found within an hour, not half a day. Opening the window also checks again when the last check is over an hour old. (3) A failed check's reason was swallowed to a bare null ("no release info") — the checker now keeps the real reason (e.g. "no internet", "HTTP 403") and the tray menu shows it. The once-a-day rule still applies only to the dialog prompt, not to the check, the balloon, or the menu item.
- 🪟 Window pops up after an update, hardened — the pop-up no longer depends on one event only: it now runs from Shown, from a queued call in Load, and from the first time the window is opened from the tray (if the flag is still set). The update script logs the exact start line with --updated, and the new version logs "Started after update (--updated)" at startup, so the log proves the flag arrived. The Registry flag still survives a reboot.
- Everything else from v1.5.4 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.4

- 🟢 Gauge ring fixed — the black line beside the RAM circle is gone. The cause, found in `GaugePanel.OnPaint` (`Controls.cs`): the track was drawn with `DrawArc(TrackPen, ring, 0, 360)` — a full-circle arc does not join cleanly in GDI+, it leaves a hairline seam at angle 0 (3 o'clock, right side), where the card background shows through the ring as a thin black line. At 26% the green arc ends at ~3.6 degrees, right next to that seam, so the black line sat beside the end of the green arc. The track is now drawn as a closed ellipse (`DrawEllipse`), which has no start/end and no seam. The track colour is also softer now (#404040 instead of the near-black #3A3A3A, barely lighter than the #252525 card), so the unused part of the ring reads as a grey track, not a black line. The glow pen at the arc ends now has round caps (it had flat caps, a hard step where the glow met the bare track), and at 100% the coloured arc is drawn as a closed ellipse too, so it has no 360 seam either. The % logic, the GB numbers, the green / orange / red status colours and the layout are all unchanged — this is a paint-only fix.
- Everything else from v1.5.3 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.3

- 🖱️ Tray right-click really fixed — right-clicking the tray icon while the app is closed to the tray now only shows the tray menu, and the window stays hidden. The real causes, found by reading every path that can show the window: (1) closing to the tray popped up a "still running" balloon, and right-clicking the tray icon dismissed that balloon — which fired BalloonTipClicked and opened the window; that balloon is gone now, and balloon clicks are ignored for 1 second after a right-click or while the menu is open. (2) When the tray menu closes, the window is put back to hidden if it was hidden before the menu opened. (3) All window shows now go through one logged method, so the startup log proves what opened the window. The 220ms click debounce timer stays — it was not the bug. Left-click still toggles, double-click still opens at once.
- 🔄 Automatic updates really fixed — the check runs every 6 hours no matter what (before, a successful morning check stamped the day, so an update published that afternoon was never seen until tomorrow), a failed check retries in 15 minutes instead of 6 hours, the check now sets TLS 1.2 explicitly and logs the real failure reason (HTTP status + message) instead of failing silently, and the tray menu now shows "Last update check: <time> • Latest: vX.Y" (or the failure reason) so the check is provable. The once-a-day rule now applies only to the prompt, not the check. An update balloon appears at most once a day per version, and opening the window offers a stashed update at once.
- 🪟 Window pops up after an update — the update now passes a flag (--updated + a Registry flag that survives a reboot) to the new version, and the new version always opens its window and shows What's New once on first start, even from a tray start. What's New is now shown from the Shown event (when the form is visible) instead of Load. The updater script retries the file swap up to 10 times and writes a log, and only starts the new version after the swap worked.
- Everything else from v1.5.2 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.2

- 🖱️ Tray right-click fixed — right-clicking the tray icon while the app is closed to the tray no longer pops the main window up; it shows only the tray menu, as it should. The cause: the automatic update prompt forced the window forward whenever an update was found, so the window popped out of the tray about 20 seconds after startup — exactly when the app had just been closed to the tray, so it looked like the right-click did it. Now an update found while hidden shows a small balloon instead ("click here to update") — only your click on it opens the window and the prompt. Tray clicks are hardened too: a left click toggles the window (show if hidden, hide if visible), a double-click shows it at once, and a right-click or an open menu can never trigger the toggle.
- 🪶 Lighter in the tray — while the window is hidden, stats now run every 5 seconds instead of every second, with no graph, gauge, label or hogs work at all; the gauge animation timer stops when it settles and when hidden; the fullscreen check only runs while Game Mode is ON. Auto-clean, the tray icon colour and the tooltip still work in the tray. Showing the window restores full speed at once.
- 🐛 Bug fixes — the Windows desktop no longer counts as a fullscreen game (Game Mode used to pause auto-clean while you just sat on the desktop); the long status line can no longer run under the "Today / Session" totals at the smallest window size (it shortens with "…" instead); update-check dates now use a fixed format, so a region change cannot confuse the daily check.
- Everything else from v1.5.1 is unchanged: About MemBai (click the M logo), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.1

- 👆 About MemBai is here! Click the green M logo in the top-left corner (or the version number, or "About MemBai" in the tray menu) to open it. It shows who made the app and how it was built — WinForms, .NET Framework 4.8, one small exe — plus a link to the project page. Dragging the header still moves the window: only a real click on the logo opens About.
- Everything else from v1.5.0 is unchanged: green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

## v1.5.0

- 🎨 Themes removed — MemBai is green only now, simpler and lighter. Theme picker, theme setting and every colour-switching path are gone; old saved theme values from v1.2.1–v1.4.0 are ignored cleanly on upgrade. The gauge ring and tray icon keep their green / orange / red status colours — those warn you about high RAM, they are not themes.
- 🔄 Automatic update check fixed — the app never checked by itself in v1.4.0: the check only ran when the window opened visibly (Start with Windows launches with --tray, so it never ran on a normal login), a failed check used up the whole day, and there was no re-check while sitting in the tray. Now a timer started at startup checks 20 seconds in and every 6 hours after that, even hidden in the tray; a failed check does not count as checked and retries on the next tick; the prompt shows at most once per day per version, and the window is brought forward before the prompt so it can actually be seen. Every attempt and result is logged to %LocalAppData%\MemBai\startup.log.
- ⚡ Optimised without changing any function or animation — cached brushes, pens and fonts in the gauge, graph and stat-card painting; cached tray-icon bitmaps per status colour; the tray icon is only replaced when the status band changes; labels only update when the text changed; the 1-second tick no longer reads the Registry every second; the top memory hogs list skips refreshing while the window is hidden and only rewrites rows that changed; hogs list and clean history load lazily after the first paint; page size cached instead of two GetPerformanceInfo calls per tick; admin status cached once per process.
- 🐛 Bug fixes — clean-history dates now use a fixed date format, so the "Today" total works in every region (it was always 0 where the date separator is not "-"); profile buttons and the Game Mode toggle are disabled during a clean so the profile cannot change mid-clean; Clean Now from the tray no longer gets blocked by the What's New window; a crashed previous copy can no longer leave a second MemBai running next to the first one (abandoned mutex is now taken over); spamming "Check for updates" no longer launches parallel checks or double prompts; an update accepted in the middle of a clean is offered again after the clean instead of being lost.
- Everything else from v1.4.0 is unchanged: Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.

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
