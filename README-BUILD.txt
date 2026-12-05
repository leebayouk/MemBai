RamBai v1.5.14 (WinForms) — how to build and release
==================================================

The easy way: GitHub cloud build
---------------------------------
Push to the main branch of leebayouk/RamBai and GitHub Actions
builds it on a Windows machine in the cloud. Download the
RamBai-WinForms-exe artifact from the Actions run page — one small
.exe, no installer needed. Just run it on Windows 10.

On your own PC (Windows, free tools)
------------------------------------
1. Install the .NET 8 SDK (free, from Microsoft) — it can build
   .NET Framework 4.8 projects using the reference-assemblies
   package, no Visual Studio needed.
2. In this folder, run:
       dotnet build RamBai.csproj -c Release
   Or open RamBai.csproj in Visual Studio 2022 and press F5.
3. The .exe is at bin\Release\net48\RamBai.exe.

Notes
-----
- Target is .NET Framework 4.8, which is built into Windows 10.
- The icon is Assets\RamBai.ico (7 sizes: 16, 24, 32, 48, 64, 128,
  256). The cloud build checks the built exe really contains the
  icon (check-icon.py) — the build fails if it does not.
- Settings live in Registry HKCU\Software\RamBai.
- Run as administrator for the full Super Clean (standby purge).

How to release a new version (so the auto-updater finds it)
-----------------------------------------------------------
1. Bump the version in ONE place each:
   - Program.cs: AppVersion ("1.5.14") and AppVersionDisplay ("v1.5.14")
   - RamBai.csproj: <Version>1.5.14</Version>
2. Write what changed in release-notes.md (this text is what the
   app shows in its What's New window) and add the same entry to
   CHANGELOG.md.
3. Commit and push to main. Wait for the build to go green.
4. Push the version tag (this creates the release):
       git tag v1.5.14
       git push origin v1.5.14
   Or create the tag through the GitHub API. The Release workflow
   (.github/workflows/release.yml) then builds the exe and creates
   the GitHub Release named "RamBai v1.5.14 (WinForms)" with
   RamBai.exe attached. The app's updater checks
   https://api.github.com/repos/leebayouk/RamBai/releases/latest
   for that release, so the asset MUST stay named RamBai.exe.
5. To release by hand instead: in the Actions tab, run the
   "Release RamBai" workflow and type the tag (e.g. v1.5.14).
