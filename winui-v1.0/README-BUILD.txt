MemBai v1.0 — How to build it on your Windows PC
===================================================

You need: Windows 10 or 11, Visual Studio 2022 (free Community
edition) with the ".NET desktop development" and "Windows App SDK"
parts installed, and Inno Setup (free) for the installer.

OPTION 1 — Run it from Visual Studio (quick test)
-------------------------------------------------
1. Open MemBai.csproj in Visual Studio 2022.
2. At the top, pick Release and x64.
3. Press F5. MemBai opens. Press the Clean Memory button to try it.
   If Windows asks "do you want to allow this app to make changes",
   that is the admin prompt for the standby purge — say Yes for a
   full clean, No and it still cleans working sets and the cache.

OPTION 2 — Make the standalone .exe (one file, runs anywhere)
-------------------------------------------------------------
1. In Visual Studio, right-click the project > Publish.
2. Pick the "Standalone" profile > Publish.
3. The file is in bin\Publish\MemBai.exe (about 150 MB — it has
   the .NET runtime and the Windows App SDK inside it, so it runs
   on any Windows 10/11 PC with nothing else installed).
4. Copy MemBai.exe anywhere and run it. Copy the Assets folder
   next to it too, so the tray icon shows.

OPTION 3 — Make the setup.exe installer
----------------------------------------
1. Do Option 2 first (publish the Standalone profile).
2. Install Inno Setup (free, https://jrsoftware.org/isdl.php).
3. Open setup.iss in Inno Setup Compiler and press Ctrl+F9.
4. It writes MemBai-Setup.exe next to setup.iss. Run it to install.

OPTION 4 — Cloud build (no Visual Studio needed)
-------------------------------------------------
Push this folder to GitHub (repo leebayouk/MemBai). GitHub Actions
builds it on a Windows machine and uploads two files:
MemBai-exe (the standalone .exe) and MemBai-Setup (the installer).

If the app will not open
------------------------
Open %LocalAppData%\MemBai\startup.log — it says what went wrong.
