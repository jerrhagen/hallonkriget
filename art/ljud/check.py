"""
Kontrollerar ljuden i game/Audio/ utan att någon lyssnar. Kör: python art/ljud/check.py

Visar längd, topp, medelnivå och hörbar nivå för varje fil, och svarar med fel (kod 1) om något
klipper, saknas, är tyst, knäpper i början eller slutet, avviker mer än en dB från målet i
catalog.py, hoppar i skarven eller har fått en lång tystnad i sig. Kontrollerar också att varje original i
inspelningar/ står i kallor.json med en licens som får användas, och att de som ska nämnas i spelet nämns.
Ritar ett spektrogram per ljud till art/out/ljud/.

Jämför med en äldre uppsättning av samma mapp: python art/ljud/check.py --mot gammal/game/Audio

Ett annat ljud, till exempel en inspelning ur spelet: python art/ljud/check.py --fil bild.wav
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import signal

import catalog
import sources
from dsp import loudness, mean_loudness, read_audio

OUT = Path(__file__).resolve().parents[1] / "out" / "ljud"


def db(v):
    return 20 * np.log10(max(float(v), 1e-7))


def seam(x, sr):
    """
    Knäppen i skarven: hur skarp vågen är där slutet möter början, jämfört med det skarpaste som finns
    i resten av ljudet. Och nivåhoppet där, jämfört med det största hoppet inne i ljudet (0,1 s fönster).
    """
    y = x if x.ndim == 1 else x.mean(axis=1)
    wrap = np.concatenate([y[-64:], y[:64]])
    sharp = np.abs(np.diff(wrap, 2))[56:70].max() / (np.percentile(np.abs(np.diff(y, 2)), 99.9) + 1e-9)
    w = int(.1 * sr)
    rms = np.array([db(np.sqrt(np.mean(y[i:i + w] ** 2))) for i in range(0, len(y) - w + 1, w)])
    return sharp, abs(rms[0] - rms[-1]), np.abs(np.diff(rms)).max()


def check_sources():
    errors = []
    entries = {e["fil"]: e for e in sources.load()}
    files = {f.relative_to(sources.ORIGINALS).as_posix() for f in sources.ORIGINALS.rglob("*") if f.suffix in (".flac", ".ogg", ".wav")}
    credits = (catalog.FOLDER / "GameAudio.cs").read_text(encoding="utf8")
    listed = (sources.HERE / "KALLOR.md").read_text(encoding="utf8")
    for name in sorted(files ^ entries.keys()):
        errors.append(f"inspelningar/{name}: " + ("står inte i kallor.json" if name in files else "står i kallor.json men finns inte"))
    for name, e in entries.items():
        if e["licens"] not in sources.ALLOWED:
            errors.append(f"inspelningar/{name}: licensen {e['licens']} får inte användas")
        if not all(e.get(k) for k in ("sida", "upphov", "titel", "till", "byte")):
            errors.append(f"inspelningar/{name}: posten i kallor.json är inte fullständig")
        if "BY" in e["licens"] and e["upphov"] not in credits:
            errors.append(f"inspelningar/{name}: {e['upphov']} ska nämnas i GameAudio.Credits")
        if f"`{name}`" not in listed:
            errors.append(f"inspelningar/{name}: fattas i KALLOR.md, kör sources.py")
    print(f"{len(files)} original, {sum((sources.ORIGINALS / f).stat().st_size for f in files) / 1e6:.1f} MB")
    return errors


BANDS = (60, 125, 250, 500, 1000, 2000, 4000, 8000, 16000)


def bands(x, sr):
    """Styrkan per oktav i dB, jämfört med hela ljudet."""
    y = x if x.ndim == 1 else x.mean(axis=1)
    f, p = signal.welch(y, sr, nperseg=min(len(y), 4096))
    return [10 * np.log10(p[(f >= lo) & (f < hi)].sum() / p.sum() + 1e-9) for lo, hi in zip(BANDS, BANDS[1:])]


def compare(old):
    """Före och efter: längd och styrka per oktav för varje ljud som finns i båda."""
    print(f"{'':24} {'sek':>6}  " + " ".join(f"{b:>5}" for b in BANDS[:-1]))
    for file, *_ in catalog.files():
        name = file.relative_to(catalog.FOLDER)
        before = next((f for f in ((old / name).with_suffix(s) for s in (".wav", ".ogg")) if f.exists()), None)
        for label, f in (("före ", before), ("efter", file)):
            if f is None:
                print(f"{name.with_suffix('').as_posix():18} {label} finns inte")
                continue
            x, sr, _ = read_audio(f)
            print(f"{name.with_suffix('').as_posix():18} {label} {len(x) / sr:6.2f}  " + " ".join(f"{v:5.0f}" for v in bands(x, sr)))
    return 0


def longest_silence(x, sr):
    """Längsta tystnaden inne i ljudet, i sekunder. En bakgrund med hål i är trasig."""
    y = x if x.ndim == 1 else x.mean(axis=1)
    w = int(.05 * sr)
    quiet = np.array([db(np.sqrt(np.mean(y[i:i + w] ** 2))) for i in range(0, len(y) - w + 1, w)]) < -75
    best = run = 0
    for q in quiet:
        run = run + 1 if q else 0
        best = max(best, run)
    return best * .05


def spectrogram_image(x, sr, text, pan=560, height=190):
    """Logaritmisk frekvensaxel 50 Hz till halva samplingsfrekvensen, 70 dB djup."""
    y = x if x.ndim == 1 else x.mean(axis=1)
    if len(y) < 2048:
        y = np.pad(y, (0, 2048 - len(y)))
    nper = 2048 if len(y) > sr else 1024
    f, t, s = signal.spectrogram(y, sr, nperseg=nper, noverlap=nper * 7 // 8 if len(y) < sr * 5 else 0, nfft=4096)
    s = 10 * np.log10(s + 1e-14)
    axis_hz = np.geomspace(50, sr / 2, height)[::-1]
    row = np.clip(np.searchsorted(f, axis_hz), 0, len(f) - 1)
    cols = np.clip((np.arange(pan) * len(t) / pan).astype(int), 0, len(t) - 1)
    b = np.clip((s[row][:, cols] - s.max() + 70) / 70, 0, 1)
    image = Image.fromarray((255 - b * 255).astype("uint8")).convert("RGB")
    frame = Image.new("RGB", (pan + 44, height + 62), "white")
    frame.paste(image, (40, 18))
    d = ImageDraw.Draw(frame)
    d.text((4, 2), text, fill="black")
    for hz in (100, 300, 1000, 3000, 10000):
        if hz < sr / 2:
            r = 18 + int(np.argmin(np.abs(axis_hz - hz)))
            d.line([(36, r), (40, r)], fill="black")
            d.text((2, r - 6), f"{hz}" if hz < 1000 else f"{hz // 1000}k", fill="black")
    edge = np.linspace(0, len(y), pan + 1).astype(int)
    top = max(np.abs(y).max(), 1e-6)
    for i in range(pan):
        part = y[edge[i]:edge[i + 1] + 1]
        d.line([(40 + i, height + 40 - 20 * part.max() / top), (40 + i, height + 40 - 20 * part.min() / top)], fill=(60, 60, 60))
    return frame


def sheet(images, file, columns=3):
    b, h = images[0].size
    rows = -(-len(images) // columns)
    out = Image.new("RGB", (b * columns, h * rows), "white")
    for i, image in enumerate(images):
        out.paste(image, (i % columns * b, i // columns * h))
    out.save(file)
    print("Spektrogram:", file)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    OUT.mkdir(parents=True, exist_ok=True)
    if "--fil" in sys.argv:
        file = Path(sys.argv[sys.argv.index("--fil") + 1])
        x, sr, _ = read_audio(file)
        print(f"{file.name}: {len(x) / sr:.1f} s, topp {db(np.abs(x).max()):.1f} dB, medel {mean_loudness(x, sr):.1f} dB, starkast {loudness(x, sr, .4):.1f} dB")
        spectrogram_image(x, sr, file.name, 1500, 400).save(OUT / (file.stem + ".png"))
        print("Spektrogram:", OUT / (file.stem + ".png"))
        return 0

    if "--mot" in sys.argv:
        return compare(Path(sys.argv[sys.argv.index("--mot") + 1]))

    errors, groups, size_bytes = check_sources(), {}, 0
    print(f"{'fil':30} {'sek':>6} {'topp':>6} {'medel':>6} {'hörs':>6} {'mål':>5}  skarv")
    known = set()
    for file, _, _, target, mean, loop in catalog.files():
        name = file.relative_to(catalog.FOLDER).as_posix()
        known.add(file)
        if not file.exists():
            errors.append(f"{name}: saknas")
            continue
        x, sr, is_loop = read_audio(file)
        size_bytes += file.stat().st_size
        top, rms = db(np.abs(x).max()), db(np.sqrt(np.mean(x ** 2)))
        heard = mean_loudness(x, sr) if mean else loudness(x, sr, catalog.WINDOW)
        row = ""
        if top > -1:
            errors.append(f"{name}: toppen {top:.1f} dB är för nära taket")
        if np.any(np.abs(x) >= 1):
            errors.append(f"{name}: klipper")
        if abs(heard - target) > 1:
            errors.append(f"{name}: {heard:.1f} dB, målet är {target}")
        if file.suffix == ".wav" and is_loop != loop:
            errors.append(f"{name}: fel märkt som slinga")
        if mean and longest_silence(x, sr) > 3:
            errors.append(f"{name}: {longest_silence(x, sr):.1f} s tystnad mitt i")
        if loop:
            sharp, jump, usual = seam(x, sr)
            row = f"skärpa {sharp:.2f}, nivå {jump:.1f} dB (inne i ljudet upp till {usual:.1f})"
            if sharp > 1.5 or jump > max(3, usual):
                errors.append(f"{name}: hopp i skarven, {row}")
        else:
            edge = max(np.abs(x[0]).max(), np.abs(x[-1]).max())
            if db(edge) > top - 35:
                errors.append(f"{name}: börjar eller slutar inte i tystnad")
        print(f"{name:30} {len(x) / sr:6.2f} {top:6.1f} {rms:6.1f} {heard:6.1f} {target:5}  {row}")
        groups.setdefault(file.parent.name, []).append(spectrogram_image(x, sr, f"{file.stem}  {len(x) / sr:.2f} s"))
    for file in catalog.FOLDER.rglob("*"):
        if file.suffix in (".wav", ".ogg") and file not in known:
            errors.append(f"{file.name}: finns men står inte i katalogen")
    for name, images in groups.items():
        if len(images) > 12:
            for i in range(0, len(images), 18):
                sheet(images[i:i + 18], OUT / f"{name}_{i // 18 + 1}.png")
        else:
            sheet(images, OUT / f"{name}.png", 1)
    print(f"{len(known)} filer, {size_bytes / 1e6:.1f} MB")
    for f in errors:
        print("FEL", f)
    print("Allt stämmer." if not errors else f"{len(errors)} fel")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
