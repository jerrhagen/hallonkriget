"""Lägger in tillägget i filmernas klippning. Körs en gång, från repots rot: python3 docs/trailer/tillagget/klippning.py [--utan-dansbanan]"""
import sys
P = "tools/film/huvudfilm.json"
s = open(P, encoding="utf-8").read()
def b(a, n):
    global s
    assert s.count(a) == 1, (s.count(a), a)
    s = s.replace(a, n)
dans = "--utan-dansbanan" not in sys.argv
m = 8                       # marschens två takter till
n = m + (4 if dans else 0)
b('''    {"lat": "mobilisering", "fran_takt": 24, "takter": 8, "efter": 1, "ton_ut": 0.6},
''', '''    {"lat": "mobilisering", "fran_takt": 24, "takter": 8, "slut": "tvart"},
    {"lat": "mobilisering", "fran_takt": 30, "takter": 2, "efter": 1, "ton_ut": 0.6},
''' + ('''    {"tyst": 5, "slag": 4},
''' if dans else ""))
b('"background/luft.ogg", "slag": 146,', f'"background/luft.ogg", "slag": {146 + n},')
if dans:
    b('    {"fil": "effects/kraka_1.wav"', '    {"fil": "music/dansbanan.ogg", "slag": 156, "niva": 0.8, "langd": 6, "ton_in": 0.15, "ton_ut": 1.2},\n    {"fil": "effects/kraka_1.wav"')
b('"slag": 148.9,', f'"slag": {148.9 + n:g},')
b('"slag": 182,', f'"slag": {182 + n},')
b('"slag": 189,', f'"slag": {189 + n},')
i = s.index('    {"tagning": "uppmarsch",')
s = s[:i] + '    {"tagning": "mangeln", "slag": 8, "in": 0.3, "texter": [{"text": "I vedboden byggs en vedmangel.", "fran": 0.75, "till": 6}]},\n' + s[i:]
if dans:
    b('"ur": 2.0, "in": 0.3, "ljud_efter": 1.5,', '"ur": 2.0, "in": 0.3, "ljud_efter": 0.6,')
    i = s.index('    {"tagning": "uppstallda",')
    s = s[:i] + '    {"tagning": "dansbanan", "slag": 4, "ur": 1.4, "in": 0.6, "ljud_fore": 0.2, "ljud_efter": 1.0},\n' + s[i:]
b('''{"tagning": "storslaget", "slag": 4, "ur": 7, "med": {"kamera": {"bana": [[7, -1.2, 0.2, 2.2], [10.6, -0.9, 0.2, 2.4]], "jamn": true}, "match": {"visa": "film_storslaget", "timme": 7, "tick": 1, "regn": 0}}}''',
  '''{"tagning": "slaget_gubbarna", "slag": 4, "ur": 6.2, "med": {"kamera": {"bana": [[6.2, -1.55, 1.0, 1.55], [9.8, -1.5, 1.2, 1.7]], "jamn": true}}}''')
b('''{"tagning": "storslaget", "slag": 8, "ur": 14, "in": 0.2, "med": {"kamera": {"bana": [[14, -5.0, 0, 1.8], [20, -3.2, -0.1, 0.95]]}, "match": {"visa": "film_storslaget",''',
  '''{"tagning": "slaget_gubbarna", "slag": 8, "ur": 14, "in": 0.2, "med": {"kamera": {"bana": [[14, -5.0, -0.7, 1.9], [20, -3.2, -0.1, 0.95]]}, "match": {"visa": "film_slaget_gubbarna",''')
open(P, "w", encoding="utf-8").write(s)
P = "tools/film/kort.json"
s = open(P, encoding="utf-8").read()
b('''{"tagning": "storslaget", "slag": 4, "ur": 14, "in": 0.2, "ljud_efter": 1.8, "med": {"kamera": {"bana": [[14, -5.0, 0, 1.8], [19.6, -3.2, -0.1, 0.8]]}, "staende": {"kamera": {"bana": [[14, -5.0, 0, 2.0], [19.6, -3.6, -0.3, 0.85]]}}, "match": {"visa": "film_storslaget",''',
  '''{"tagning": "slaget_gubbarna", "slag": 4, "ur": 14, "in": 0.2, "ljud_efter": 1.8, "med": {"kamera": {"bana": [[14, -1.6, 1.25, 1.75], [19.6, -2.6, -0.1, 0.8]]}, "staende": {"kamera": {"bana": [[14, -1.6, 0.9, 2.1], [18, -2.3, 0.6, 1.42]]}}, "match": {"visa": "film_slaget_gubbarna",''')
open(P, "w", encoding="utf-8").write(s)
