MemBai v1.0 (WinForms) — how to build
=====================================

The easy way: GitHub cloud build
---------------------------------
Push to the main branch of leebayouk/MemBai and GitHub Actions
builds it on a Windows machine in the cloud. Download the
MemBai-WinForms-exe artifact from the Actions run page — one small
.exe, no installer needed. Just run it on Windows 10.

On your own PC (Windows, free tools)
-------------------------------------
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
- The icon is Assets\MemBai.ico (embedded in the .exe).
- Settings live in Registry HKCU\Software\MemBai.
- Run as administrator for the full Super Clean (standby purge).
