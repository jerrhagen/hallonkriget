"""
Cykelkårens rörelser: på sadeln, räfsan under armen i stormningen, och av och på cykeln.

På cykeln är höften i (0, 0), sadeln. I `kliver_av`, `hoppar_av` och `kliver_pa` är origo på marken under sadeln, och vyn flyttar det
ett kliv åt sidan medan benet svingas över (game/View/Cyclist.cs). Därför ser första bildrutan ut precis som den som satt där.
"""
from __future__ import annotations

from people.docka import Pose, Rorelse
from people.rorelser import na, nyckla, rikta

SADEL = 77                      # sadelns höjd: SADEL i art/animals/armedjur.py
VAPEN = ("vapen",)
HOG = 0.55                      # så långt fram från toppen står trampan hos den som är färdig att trampa till, i radianer


def _blanda(p: Pose, a: Pose, b: Pose, u: float) -> None:
    for k in p.v:
        p.v[k] = [x + (y - x) * u for x, y in zip(a.v[k], b.v[k])]


def _foten_uppe(p: Pose) -> None:
    """Ingen fot under marken."""
    lagst = max(p.punkt(f"ben{s}_u", 0, p.sk.matt.ben[1])[1] for s in "FB")
    if lagst > 0:
        p.v["rot"][2] -= lagst


def _av(p: Pose, t: float, rafsan: bool) -> None:
    from people import pa_ekipage
    from people.rorelser import cykla
    from people.stridsrorelser import beredd
    fran, till = Pose(p.sk, p.vy), Pose(p.sk, p.vy)
    (cykla if p.vy == "sida" else pa_ekipage.cykla)(22 if rafsan else 6, False, falld=rafsan)(fran, 0.0)
    fran.v["rot"][2] -= SADEL
    beredd(False)(till, 0.0)
    _blanda(p, fran, till, nyckla(t, (0, 0.0), (0.12, 0.0), (0.58, 1.0)))
    over = nyckla(t, (0, 0.0), (0.3, 1.0), (0.58, 0.0))
    if p.vy == "sida":
        # Benet över pakethållaren, och kroppen fram över styret så länge
        p.lagg("benB_o", 74 * over)
        p.lagg("benB_u", 16 * over)
        p.lagg("kropp", 13 * over)
        p.lagg("huvud", -9 * over)
    else:
        u = -1 if p.vy == "fram" else 1
        p.lagg("benB_o", u * 58 * over)
        p.lagg("benB_u", -u * 22 * over)
        p.lagg("kropp", u * 5 * over)
    _foten_uppe(p)
    if rafsan:
        return
    # Handen släpper styret, tar skaftet där det ligger längs ramen och lyfter det
    tar = nyckla(t, (0.42, 0.0), (0.62, 1.0), (0.7, 1.0), (0.96, 0.0))
    if tar > 0:
        hand = p.punkt("verktyg")
        mal = (24, -62) if p.vy == "sida" else (-10 if p.vy == "fram" else 10, -58)
        na(p, "F", hand[0] + (mal[0] - hand[0]) * tar, hand[1] + (mal[1] - hand[1]) * tar, boj=1 if p.vy == "sida" else (-1 if p.vy == "fram" else 1))
        p.lagg("kropp", 9 * tar if p.vy == "sida" else 0)
        if p.vy == "sida":
            rikta(p, 58 + 26 * tar)


def kliver_av(p: Pose, t: float) -> None:
    """Av cykeln, och räfsan från ramen."""
    _av(p, t, False)


def hoppar_av(p: Pose, t: float) -> None:
    """Av cykeln efter stormningen, med räfsan redan i handen."""
    _av(p, t, True)


def kliver_pa(p: Pose, t: float) -> None:
    """Räfsan tillbaka på ramen, benet över och upp på sadeln."""
    _av(p, 1 - t, False)


def rorelser() -> dict[str, Rorelse]:
    from people.rorelser import SIDA, cykla
    return {
        "cykla": Rorelse(cykla(13, True), 24, vyer=SIDA, verktyg=""),
        "cykla_storma": Rorelse(cykla(27, True, falld=True), 24, humor="arg", vyer=SIDA),
        "cykla_still": Rorelse(cykla(6, False), 24, vyer=SIDA, verktyg="", fart=8),
        "cykla_vaken": Rorelse(cykla(25, False, hog=True), 36, vyer=SIDA, verktyg=""),
        "cykla_sla": Rorelse(cykla(27, False, falld=True, stoter=True), 8, om=False, humor="arg", slag=2, vyer=SIDA),
        "kliver_av": Rorelse(kliver_av, 13, om=False, verktyg="", verktyg_till=8, hallen=VAPEN),
        "hoppar_av": Rorelse(hoppar_av, 9, om=False, humor="arg", hallen=VAPEN),
        "kliver_pa": Rorelse(kliver_pa, 13, om=False, tappar=5, hallen=VAPEN),
    }


def stot(t: float) -> float:
    """Stöten i slutet av stormningen, 0 till 1: den kommer på två bildrutor och går sakta tillbaka."""
    return nyckla(t, (0, 0.0), (0.28, 1.0), (0.5, 0.9), (1.0, 0.0))

