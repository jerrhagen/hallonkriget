"""
Exporterar spelet till Windows och Mac med Godot.

    python tools/exportera.py                # båda
    python tools/exportera.py windows        # bara Windows

Speldatan (data/) ligger utanför Godot-projektet. Den kopieras in som game/data före exporten, så att
Godot packar in den i programmet (och, på Mac, signerar paketet med den i), och tas bort efteråt.
Spelet packar upp den till användarmappen vid start, se game/View/GameFiles.cs.

Kräver Godot 4.4.1 .NET och dess exportmallar (Editor > Hantera exportmallar). GODOT pekar ut Godot
om den inte ligger på standardplatsen. I GitHub Actions görs allt detta av .github/workflows/export.yml.
"""
import os
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GODOT = os.environ.get("GODOT") or str(
    Path.home() / "AppData/Local/Programs/Godot/Godot_v4.4.1-stable_mono_win64/Godot_v4.4.1-stable_mono_win64_console.exe")
OUT = ROOT / "bygge"
PACKED_DATA = ROOT / "game" / "data"
TARGETS = {
    "windows": ("Windows Desktop", OUT / "windows" / "Hallonkriget.exe"),
    "mac": ("macOS", OUT / "mac" / "Hallonkriget.zip"),
}


def export(target: str) -> bool:
    preset, out = TARGETS[target]
    if out.parent.exists():
        shutil.rmtree(out.parent)
    out.parent.mkdir(parents=True)
    print(f"Exporterar {preset} ...", flush=True)
    result = subprocess.run([GODOT, "--headless", "--path", str(ROOT / "game"), "--export-release", preset, str(out)],
                            capture_output=True, text=True, encoding="utf-8", errors="replace")
    if not out.exists():
        tail = "\n".join((result.stdout + result.stderr).splitlines()[-15:])
        print(f"  {preset} blev inte exporterat. Godot sade:\n{tail}")
        return False

    if target == "windows":
        packed = OUT / "Hallonkriget-windows.zip"
        with zipfile.ZipFile(packed, "w", zipfile.ZIP_DEFLATED) as z:
            for path in sorted(out.parent.rglob("*")):
                if path.is_file():
                    z.write(path, Path("Hallonkriget") / path.relative_to(out.parent))
    else:
        # Programpaketet är redan en zip, signerad som den är. Den får inte ändras efteråt.
        packed = OUT / "Hallonkriget-mac.zip"
        shutil.copyfile(out, packed)
    print(f"  {packed} ({packed.stat().st_size // (1024 * 1024)} MB)")
    return True


def main() -> int:
    wanted = sys.argv[1:] or list(TARGETS)
    if PACKED_DATA.exists():
        shutil.rmtree(PACKED_DATA)
    shutil.copytree(ROOT / "data", PACKED_DATA, ignore=shutil.ignore_patterns("*.md"))
    try:
        ok = all([export(t) for t in wanted])
    finally:
        shutil.rmtree(PACKED_DATA, ignore_errors=True)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
