"""
Exporterar spelet till Windows och Mac med Godot, och lägger speldatan (data/) där spelet letar efter
den: bredvid programfilen på Windows, och i programpaketet på Mac.

    python tools/exportera.py                # båda
    python tools/exportera.py windows        # bara Windows

Kräver Godot 4.4.1 .NET och dess exportmallar (Editor > Hantera exportmallar, eller filen
Godot_v4.4.1-stable_mono_export_templates.tpz från godotengine.org). GODOT pekar ut Godot om den
inte ligger på standardplatsen.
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
TARGETS = {
    "windows": ("Windows Desktop", OUT / "windows" / "Hallonkriget.exe"),
    "mac": ("macOS", OUT / "mac" / "Hallonkriget.zip"),
}


def data_files():
    for path in sorted((ROOT / "data").rglob("*.json")):
        yield path, path.relative_to(ROOT).as_posix()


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
        for path, name in data_files():
            dest = out.parent / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(path, dest)
        packed = OUT / "Hallonkriget-windows.zip"
        with zipfile.ZipFile(packed, "w", zipfile.ZIP_DEFLATED) as z:
            for path in sorted(out.parent.rglob("*")):
                if path.is_file():
                    z.write(path, Path("Hallonkriget") / path.relative_to(out.parent))
    else:
        # Programpaketet är redan en zip. Speldatan läggs i Contents/Resources/data.
        with zipfile.ZipFile(out, "a", zipfile.ZIP_DEFLATED) as z:
            app = next(n.split("/")[0] for n in z.namelist() if ".app/" in n)
            for path, name in data_files():
                z.write(path, f"{app}/Contents/Resources/{name}")
        packed = OUT / "Hallonkriget-mac.zip"
        shutil.copyfile(out, packed)
    print(f"  {packed} ({packed.stat().st_size // (1024 * 1024)} MB)")
    return True


def main() -> int:
    wanted = sys.argv[1:] or list(TARGETS)
    ok = all([export(t) for t in wanted])
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
