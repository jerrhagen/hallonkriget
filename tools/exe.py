"""
Ger ett Windowsprogram sin ikon och sin versionsinformation: det som syns i Utforskaren, i aktivitetsfältet, i
Aktivitetshanteraren och i brandväggens fråga.

    python tools/exe.py bygge/windows/Hallonkriget.exe      # visar vad programmet har
    from exe import dress; dress(exe, ico, "Hallonkriget", "0.9.0")

Godot 4.4 gör det här med rcedit, som är ett Windowsprogram och kräver wine på Linux. Det som behövs är litet: alla resurser
(ikoner, version, manifest) läses ut, ikonen och versionen byts, och allt skrivs som en ny sektion sist i filen. Den gamla
sektionen ligger kvar men används inte. Programmet får inte ha speldatan (pck) inbakad: den ligger sist i filen, och där
hamnar den nya sektionen. Därför har exporten binary_format/embed_pck=false.

Formatet: https://learn.microsoft.com/windows/win32/debug/pe-format, avsnitten "Section Table" och "The .rsrc Section".
"""
from __future__ import annotations

import struct
import sys
from array import array
from pathlib import Path

RT_ICON, RT_GROUP_ICON, RT_VERSION = 3, 14, 16
SWEDISH, UNICODE = 0x041D, 0x04B0
SECTION = b".hkres\0\0"

# Resurserna: {slag: {namn: {språk: byte}}}. Slag och namn är tal eller text.
Tree = dict


class Exe:
    """Ett 64-bitars Windowsprogram i minnet."""

    def __init__(self, data: bytes):
        self.data = bytearray(data)
        d = self.data
        pe = struct.unpack_from("<I", d, 60)[0]
        if d[:2] != b"MZ" or d[pe:pe + 4] != b"PE\0\0":
            raise ValueError("Det är inget Windowsprogram")
        self.coff, self.optional = pe + 4, pe + 24
        if struct.unpack_from("<H", d, self.optional)[0] != 0x20B:
            raise ValueError("Bara 64-bitars program")
        self.sections = self.optional + struct.unpack_from("<H", d, pe + 20)[0]
        self.count = struct.unpack_from("<H", d, self.coff + 2)[0]
        self.section_align, self.file_align = struct.unpack_from("<II", d, self.optional + 32)
        self.resource_entry = self.optional + 112 + 2 * 8

    def section(self, i: int) -> tuple[bytes, int, int, int, int]:
        """Namn, storlek i minnet, adress i minnet, storlek i filen, plats i filen."""
        at = self.sections + 40 * i
        return bytes(self.data[at:at + 8]), *struct.unpack_from("<IIII", self.data, at + 8)

    def offset(self, rva: int) -> int:
        for i in range(self.count):
            _, size, address, raw, at = self.section(i)
            if address <= rva < address + max(size, raw):
                return at + rva - address
        raise ValueError(f"Adressen {rva:#x} finns inte i filen")

    def resources(self) -> Tree:
        rva, size = struct.unpack_from("<II", self.data, self.resource_entry)
        if size == 0:
            return {}
        base = self.offset(rva)

        def name(value: int):
            if not value & 0x80000000:
                return value
            at = base + (value & 0x7FFFFFFF)
            length = struct.unpack_from("<H", self.data, at)[0]
            return self.data[at + 2:at + 2 + 2 * length].decode("utf-16-le")

        def read(at: int):
            named, ids = struct.unpack_from("<HH", self.data, at + 12)
            out = {}
            for i in range(named + ids):
                key, where = struct.unpack_from("<II", self.data, at + 16 + 8 * i)
                if where & 0x80000000:
                    out[name(key)] = read(base + (where & 0x7FFFFFFF))
                else:
                    data, length = struct.unpack_from("<II", self.data, base + where)
                    start = self.offset(data)
                    out[name(key)] = bytes(self.data[start:start + length])
            return out

        return read(base)

    def write_resources(self, tree: Tree) -> None:
        d = self.data
        last = [self.section(i) for i in range(self.count)]
        if any(s[0] == SECTION for s in last):
            raise ValueError("Programmet har redan fått sin ikon och sin version")
        if len(d) > max(at + raw for _, _, _, raw, at in last):
            raise ValueError("Det ligger något efter programmet i filen, till exempel en inbakad pck")
        header = self.sections + 40 * self.count
        if header + 40 > min(at for _, _, _, raw, at in last if raw):
            raise ValueError("Det finns inte plats för en sektion till")

        address = _round(max(a + max(s, 1) for _, s, a, _, _ in last), self.section_align)
        body = _pack(tree, address)
        at = _round(len(d), self.file_align)
        raw = _round(len(body), self.file_align)
        d.extend(bytes(at - len(d)) + body + bytes(raw - len(body)))
        struct.pack_into("<8sIIIIIIHHI", d, header, SECTION, len(body), address, raw, at, 0, 0, 0, 0, 0x40000040)
        struct.pack_into("<H", d, self.coff + 2, self.count + 1)
        self.count += 1
        struct.pack_into("<I", d, self.optional + 56, _round(address + len(body), self.section_align))   # hela storleken i minnet
        struct.pack_into("<II", d, self.resource_entry, address, len(body))
        struct.pack_into("<I", d, self.optional + 64, 0)
        struct.pack_into("<I", d, self.optional + 64, self.checksum())

    def checksum(self) -> int:
        words = array("H", bytes(self.data) + bytes(len(self.data) % 2))
        if sys.byteorder == "big":
            words.byteswap()
        total = sum(words)
        while total >> 16:
            total = (total & 0xFFFF) + (total >> 16)
        return total + len(self.data)


def _round(value: int, step: int) -> int:
    return (value + step - 1) // step * step


def _pack(tree: Tree, address: int) -> bytes:
    """Trädet som byte: först alla kataloger, sedan namnen, sedan uppgifterna om var varje resurs ligger, och sist resurserna."""
    directories, strings, entries = [], [], []

    def visit(node):
        i = len(directories)
        directories.append(None)
        # Texterna först, i bokstavsordning, och sedan talen. Så vill Windows ha det.
        keys = sorted((k for k in node if isinstance(k, str)), key=str.upper) + sorted(k for k in node if isinstance(k, int))
        rows = []
        for key in keys:
            child = node[key]
            if isinstance(key, str):
                strings.append(key)
                key = ("text", len(strings) - 1)
            if isinstance(child, dict):
                rows.append((key, "dir", visit(child)))
            else:
                entries.append(child)
                rows.append((key, "data", len(entries) - 1))
        directories[i] = rows
        return i

    visit(tree)
    where, at = [], 0
    for rows in directories:
        where.append(at)
        at += 16 + 8 * len(rows)
    text_at = []
    for s in strings:
        text_at.append(at)
        at += 2 + 2 * len(s)
    entry_at = _round(at, 4)
    data_at, at = [], _round(entry_at + 16 * len(entries), 8)
    for data in entries:
        data_at.append(at)
        at = _round(at + len(data), 8)

    out = bytearray(at)
    for start, rows in zip(where, directories):
        named = sum(isinstance(key, tuple) for key, _, _ in rows)
        struct.pack_into("<IIHHHH", out, start, 0, 0, 0, 0, named, len(rows) - named)
        for i, (key, kind, target) in enumerate(rows):
            struct.pack_into("<II", out, start + 16 + 8 * i, text_at[key[1]] | 0x80000000 if isinstance(key, tuple) else key,
                             where[target] | 0x80000000 if kind == "dir" else entry_at + 16 * target)
    for start, s in zip(text_at, strings):
        out[start:start + 2 + 2 * len(s)] = struct.pack("<H", len(s)) + s.encode("utf-16-le")
    for i, data in enumerate(entries):
        struct.pack_into("<IIII", out, entry_at + 16 * i, address + data_at[i], len(data), 0, 0)
        out[data_at[i]:data_at[i] + len(data)] = data
    return bytes(out)


def icons(ico: bytes) -> tuple[bytes, dict[int, bytes]]:
    """En ico-fil som resurser: listan över storlekarna, och bilderna med sina nummer."""
    _, kind, count = struct.unpack_from("<HHH", ico)
    if kind != 1:
        raise ValueError("Det är ingen ikon")
    group, pictures = struct.pack("<HHH", 0, 1, count), {}
    for i in range(count):
        *look, size, at = struct.unpack_from("<BBBBHHII", ico, 6 + 16 * i)
        group += struct.pack("<BBBBHHIH", *look, size, i + 1)
        pictures[i + 1] = ico[at:at + size]
    return group, pictures


def version_info(texts: dict[str, str], version: str) -> bytes:
    """VS_VERSIONINFO: versionen som tal, och texterna i flikens Information i filens egenskaper."""
    def block(key: str, value: bytes = b"", children: bytes = b"", text: bool = True, length: int | None = None) -> bytes:
        head = key.encode("utf-16-le") + b"\0\0"
        head += bytes(-(6 + len(head)) % 4)
        body = head + value
        if children:
            body += bytes(-(6 + len(body)) % 4) + children
        return struct.pack("<HHH", 6 + len(body), len(value) if length is None else length, 1 if text else 0) + body

    def join(blocks: list[bytes]) -> bytes:
        return b"".join(b + bytes(-len(b) % 4) for b in blocks)

    a, b, c = (int(n) for n in version.split("."))
    fixed = struct.pack("<13I", 0xFEEF04BD, 0x10000, a << 16 | b, c << 16, a << 16 | b, c << 16, 0x3F, 0, 0x40004, 1, 0, 0, 0)
    strings = join([block(k, (v + "\0").encode("utf-16-le"), length=len(v) + 1) for k, v in texts.items()])
    table = block(f"{SWEDISH:04x}{UNICODE:04x}", children=strings)
    translation = block("Translation", struct.pack("<HH", SWEDISH, UNICODE), text=False)
    return block("VS_VERSION_INFO", fixed, join([block("StringFileInfo", children=table), block("VarFileInfo", children=translation)]), text=False)


def dress(path: Path, ico: Path, name: str, version: str) -> None:
    """Ger programmet ikonen, namnet och versionen."""
    exe = Exe(path.read_bytes())
    tree = exe.resources()
    group, pictures = icons(ico.read_bytes())
    names = list(tree.get(RT_GROUP_ICON, {})) or [1]
    tree[RT_GROUP_ICON] = {names[0]: {0: group}}
    tree[RT_ICON] = {i: {0: data} for i, data in pictures.items()}
    tree[RT_VERSION] = {1: {SWEDISH: version_info({
        "FileDescription": name, "FileVersion": version, "InternalName": name, "OriginalFilename": path.name,
        "ProductName": name, "ProductVersion": version}, version)}}
    exe.write_resources(tree)
    path.write_bytes(exe.data)


def main() -> None:
    exe = Exe(Path(sys.argv[1]).read_bytes())
    for kind, names in exe.resources().items():
        for name, languages in names.items():
            for language, data in languages.items():
                print(f"slag {kind}, namn {name}, språk {language:#x}, {len(data)} byte")
                if kind == RT_VERSION:
                    print("   ", " ".join(data.decode("utf-16-le", "ignore").split("\0")).encode("ascii", "ignore").decode())


if __name__ == "__main__":
    main()
