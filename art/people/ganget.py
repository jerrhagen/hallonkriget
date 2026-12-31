"""Kortgängets och Jaktlagets ark, ganget@2x.png. Figurerna står i folk.py (KAMRATER) med alla andra.

De har ett eget ark för att de bara är med i matcher med platser: utan platser läses det aldrig, och folkets ark ändras inte när
kamraterna ritas om. Spelet läser det när den första av dem ska synas (DollLibrary i game/View/Dockrigg.cs).
"""
from people import folk


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    folk.GANGET.skriv(mapp)
