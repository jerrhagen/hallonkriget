"""Byggplatsen: utstakad mark innan något har rests. En per storlek, lika för båda lägren."""
from kit.building import draw_site

ONLY_2X = True


def build() -> dict[str, str]:
    return {f"byggplats_{n}x{n}": draw_site(n).to_svg() for n in (1, 2, 3)}
