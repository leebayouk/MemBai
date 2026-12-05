#!/usr/bin/env python3
"""Check that the built RamBai.exe really has the green R icon embedded.

The v1.0/v1.1 builds set <Win32Icon> in the project file, but the
exe still showed the default .NET icon in Explorer — the icon was
never actually embedded. This script reads the exe's PE resources
(RT_GROUP_ICON) and fails the build unless the icon group holds
exactly the 7 sizes the .ico was built with (16, 24, 32, 48, 64,
128, 256). Run in the cloud build after `dotnet build`; also usable
locally:  python check-icon.py path/to/RamBai.exe
"""
import sys

EXPECTED = {(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)}


def main():
    path = sys.argv[1]
    try:
        import pefile
    except ImportError:
        print("pefile is not installed; run: pip install pefile")
        return 2
    pe = pefile.PE(path)
    groups = []
    if hasattr(pe, "DIRECTORY_ENTRY_RESOURCE"):
        for entry in pe.DIRECTORY_ENTRY_RESOURCE.entries:
            if entry.id != 14:  # RT_GROUP_ICON
                continue
            for sub in entry.directory.entries:
                for lang in sub.directory.entries:
                    data = pe.get_data(lang.data.struct.OffsetToData,
                                       lang.data.struct.Size)
                    count = int.from_bytes(data[4:6], "little")
                    sizes = []
                    for i in range(count):
                        o = 6 + i * 14
                        w = data[o]
                        h = data[o + 1]
                        sizes.append((w or 256, h or 256))
                    groups.append(sizes)
    print("icon groups in exe:", groups)
    if not groups:
        print("FAIL: no RT_GROUP_ICON resource in the exe — Explorer will show the default .NET icon.")
        return 1
    found = set(groups[0])
    if found != EXPECTED:
        print("FAIL: icon sizes", sorted(found), "!= expected", sorted(EXPECTED))
        return 1
    print("OK: exe icon has all 7 sizes:", sorted(found))
    return 0


if __name__ == "__main__":
    sys.exit(main())
