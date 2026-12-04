MemBai v1.5.11 (WinForms) — how to build and release
==================================================

The easy way: GitHub cloud build
---------------------------------
Push to the main branch of leebayouk/MemBai and GitHub Actions
builds it on a Windows machine in the cloud. Download the
MemBai-WinForms-exe artifact from the Actions run page — one small
.exe, no installer needed. Just run it on Windows 10.

On your own PC (Windows, free tools)
------------------------------------
1. Install the .NET 8 SDK (free, from Microsoft) — it can build
   .NET Framework 4.8 projects using the reference-assemblies
   package, no Visual Studio needed.
2. In this folder, run:
       dotnet build MemBai.csproj -c Release
   Or open MemBai.csproj in Visual Studio 2022 and press F5.
3. The .exe is at bin\Release\net48\MemBai.exe.

Notes
-----
- Target is .NET Framework 4.8, which is built into Windows 10.
- The icon is Assets\MemBai.ico (7 sizes: 16, 24, 32, 48, 64, 128,
  256). The cloud build checks the built exe really contains the
  icon (check-icon.py) — the build fails if it does not.
- Settings live in Registry HKCU\Software\MemBai.
- Run as administrator for the full Super Clean (standby purge).

How to release a new version (so the auto-updater finds it)
-----------------------------------------------------------
1. Bump the version in ONE place each:
   - Program.cs: AppVersion ("1.5.11") and AppVersionDisplay ("v1.5.11")
   - MemBai.csproj: <Version>1.5.11</Version>
2. Write what changed in release-notes.md (this text is what the
   app shows in its What's New window) and add the same entry to
   CHANGELOG.md.
3. Commit and push to main. Wait for the build to go green.
4. Push the version tag (this creates the release):
       git tag v1.5.11
       git push origin v1.5.11
   Or create the tag through the GitHub API. The Release workflow
   (.github/workflows/release.yml) then builds the exe and creates
   the GitHub Release named "MemBai v1.5.11 (WinForms)" with
   MemBai.exe attached. The app's updater checks
   https://api.github.com/repos/leebayouk/MemBai/releases/latest
   for that release, so the asset MUST stay named MemBai.exe.
5. To release by hand instead: in the Actions tab, run the
   "Release MemBai" workflow and type the tag (e.g. v1.5.11).
