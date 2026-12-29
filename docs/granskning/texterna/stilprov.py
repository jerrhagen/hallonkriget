"""
Arket med stilprov (F47): femton av spelets texter som de stod den 26 december 2026, och var och en skriven på tre sätt.
En text per sida, i en telefons bredd. Talen är de som gällde då; i spelet skrivs de som vägen till dem.

    python3 docs/granskning/texterna/stilprov.py            # stilprov.pdf bredvid
    python3 docs/granskning/texterna/stilprov.py --png mapp # dessutom varje sida som bild

Kräver Node med Playwright (sidornas höjd mäts i Chromium) och pillow, och poppler för --png.
"""
from __future__ import annotations

import base64
import html
import io
import subprocess
import sys
import tempfile
from pathlib import Path

HAR = Path(__file__).resolve().parent
ROOT = HAR.parent.parent.parent
sys.path.insert(0, str(ROOT / "art"))

from PIL import Image  # noqa: E402

BREDD = 90      # millimeter: en telefon på högkant visar sidan i ungefär tre fjärdedelar av storleken

STILAR = [("A", "Rak och varm", "Säger vad saken är och vad den gör. Inga skämt."),
          ("B", "Kalendern 1958", "Som en lantbrukskalender från tiden. Högtidlig, och menar allvar."),
          ("C", "Bilderboken", "Korta meningar om det man ser. Det roliga kommer av vad någon gör.")]


# (slag, namn, bild, nu, a, b, c). En text är stycken; börjar ett stycke med "Sixten|" eller "Major|" är det den som talar, och
# med "#" är det en rubrik.
TEXTER = [
    ("Hus", "Kafferepet", "hus:kafferepet_torpet",
     ["Här äter alla. Bordet rymmer 40 portioner, högst 10 av varje slag.", "Kaffet är låst här från början, så att det räcker till eleverna. Ett klick på låset släpper fram det."],
     ["Här äter alla på gården. Bärarna ställer maten på bordet, som rymmer 40 portioner, högst 10 av varje slag. Sex personer kan sitta samtidigt.",
      "Kaffet är spärrat från början, eftersom det behövs till eleverna i Lillstugan. Klicka på låset om det ska serveras här också."],
     ["Gemensam matplats för gårdens hela folk. Bordet dukas med högst 40 portioner, därav högst 10 av varje slag. Sex personer äter åt gången, och övriga väntar på sin tur.",
      "Kaffet hålls inlåst, enär eleverna i Lillstugan har företräde. Önskar man servera kaffe även vid bordet, öppnar man låset."],
     ["Ute på gården står ett långt bord, och där äter alla. Det har plats för 40 portioner, högst 10 av varje slag, och för sex som sitter. Den sjunde står bredvid och tittar på brödet.",
      "Kaffet är inlåst, för det ska eleverna ha. Klicka på låset om det ska bjudas här också."]),
    ("Hus", "Brunnen", "hus:brunnen_storgarden",
     ["Ger vatten till bagarstugan, bryggstugan och ladugården.", "Ställ den där vattnet behövs. Den hämtas överallt lika bra."],
     ["Ger vatten till bagarstugan, bryggstugan och ladugården.", "Det finns vatten överallt, så ställ brunnen nära de hus som ska ha det."],
     ["Brunn med svängel, för bagarstugans, bryggstugans och ladugårdens behov.", "Vatten finns på varje plats inom gården. Brunnen bör därför grävas där bärarnas väg blir kortast."],
     ["Svängeln gnisslar, och upp kommer en hink i taget. Bagaren ska ha vatten, och bryggaren, och kon.", "Gräv nära dem. En full hink är tung att bära långt."]),
    ("Vara", "Säd", "vara:sad",
     ["Mjöl, höns, gäss, svagdricka och surrogat. Det blir aldrig för mycket."],
     ["Växer på åkern. Mals till mjöl i kvarnen och är foder åt höns och gäss. Bryggstugan gör svagdricka av den, och på Torpet rostas den till surrogatkaffe."],
     ["Gårdens viktigaste gröda. Används till mjöl, till foder åt höns och gäss, till svagdricka samt, i brist på kaffe, till surrogat. Den förutseende anlägger ännu en åker i god tid."],
     ["Mjölnaren ska ha säd. Hönsen ska ha säd, och gässen, och bryggaren, och den som rostar kaffe. Då sår bonden en åker till."]),
    ("Vara", "Surrogatkaffe", "vara:surrogatkaffe",
     ["Rostad säd. Den som får det säger inget."],
     ["Rostad säd från rosteriet. I Lillstugan räknas två koppar som en kopp kaffe. Soldaterna dricker det på rasten, men tappar 5 i humör."],
     ["Dryck av rostad säd, att bruka då kaffe ej står att få. I Lillstugan räknas två koppar som en. Vid rast i fält godtas den av manskapet, varvid dock humöret tar någon skada."],
     ["Säd som har rostats tills den ser ut som kaffe. I Lillstugan går det åt två koppar i stället för en. Soldaten smakar, tittar ner i koppen och dricker upp."]),
    ("Yrke", "Bärare", "folk:barare",
     ["Bär allt som ska någonstans. Det blir aldrig för många."],
     ["Bär varorna mellan husen och ut till byggena. Ligger det högar utanför husen räcker bärarna inte till, och då behövs det fler."],
     ["Ombesörjer gårdens samtliga transporter, till fots. Där varor blir liggande utanför husen är bärarna för få, och nya bör läras upp utan dröjsmål."],
     ["Går till sågen efter brädor och till bagaren efter bröd, fram och tillbaka på samma stig hela dagen. Växer högarna utanför husen ändå behövs det en till."]),
    ("Yrke", "Gåsvaktare", "folk:gasvaktare",
     ["Matar gässen och håller avstånd."],
     ["Sköter gåshagen och fodrar gässen med säd. Fem gäss räcker till en gåsskvadron."],
     ["Förestår gåshagen och utfodrar gässen med säd. Sysslan kräver höga stövlar och ett lugnt uppträdande."],
     ["Häller ut säden och backar tre steg med käppen framför sig. Sedan får gässen äta i fred."]),
    ("Förband", "Dörrvakten och Högaffelgardet", "par:t_hogaffelgardet,s_hogaffelgardet",
     ["Högaffel, kastrullock och mössa. Tål mest av alla som går till fots.", "Ställ dem främst och låt fienden komma. Den som stormar rakt på dem får ta emot i stället.", "Går långsamt. Kräver järn och ull i god tid."],
     ["Bär högaffel, kastrullock och stickad mössa, och tål mest av alla som går till fots.", "Ställ dem främst och låt dem stå stilla. Då tar högafflarna emot den som stormar.",
      "De går långsamt, och järnet och ullen tar tid att få fram. Börja tidigt."],
     ["Tungt rustat fotfolk. Till utrustningen hör högaffel, kastrullock och stickad mössa. Tål mest av alla till fots.", "Uppställs främst och kommenderas att stå stilla. En stormande fiende möts då av högafflarna.",
      "Marschen är långsam. Järn och ull bör anskaffas i god tid."],
     ["De ställer sig främst, drar ner mössan över öronen och håller kastrullocket framför sig. Den som kommer springande möter högafflarna först. Ingen annan till fots står kvar så länge.",
      "De går långsamt. Det tar tid att rusta dem också, för fåren ska klippas och järnet ska smältas först."]),
    ("Förband", "Kaffepysslingen och Kaffepigan", "par:t_kaffedrangen,s_kaffedrangen",
     ["Slåss inte. Bär kaffe till tio man på rasten, och mat till den som är hungrig.", "En till varje grupp som ska ut på något längre.", "Finns det kaffe över får fienden också. De stannar då och tackar."],
     ["Slåss inte, utan bär ut kaffe till tio man på rasten och mat till den som är hungrig.", "Skicka med en när en grupp ska gå långt.", "Blir det kaffe över bjuds fiender som står nära. De stannar och tackar, och slåss inte så länge."],
     ["Deltar ej i strid. Serverar vid rast kaffe till tio man, och mat till den som så behöver.", "Bör åtfölja varje styrka som ska vara borta över en rast.", "Överblivet kaffe bjuds fienden. Denne är då skyldig att stanna och tacka."],
     ["Går runt med pannan på rasten och häller upp åt tio man. Den som är hungrig får mat.", "Skicka med en när någon ska gå långt.",
      "Finns det en skvätt kvar får grannens soldat den. Han håller i koppen med båda händerna och tackar, och så länge slåss han inte."]),
    ("Handboken", "Krigets regler", "folk:hemgang",
     ["#Ingen skadas", "Man slår med räfsa, och den som blir slagen blir på sämre humör. Den som tappar allt sitt humör ger upp, lägger ifrån sig verktyget och går hem. Efter tre minuters vila arbetar hen igen. "
      "En soldat kommer tillbaka som rekryt, utan sina saker och utan medalj, och får rustas på nytt i logen. Djuren går hem till sitt hus och stannar där."],
     ["#Humöret", "Varje slag sänker humöret. Den som inte har något humör kvar ger upp och går hem. Efter tre minuters vila är det åter dags för arbete. "
      "En soldat kommer tillbaka som rekryt, utan utrustning och medalj, och rustas på nytt i logen. Djur som ger upp går hem till sitt hus och kommer inte ut igen."],
     ["#Om humör och hemgång", "Vid slagsmål används räfsa eller annat lämpligt redskap. Varje slag nedsätter humöret. Den som har förlorat sitt humör helt lägger ifrån sig redskapet och går hem, där han vilar i tre minuter "
      "och därefter återgår till sin syssla. Soldat inskrivs på nytt som rekryt. Utrustning och medalj återställs ej. Djur uppsöker sitt hus och stannar där."],
     ["#Den som har fått nog", "Varje slag med räfsan tar på humöret. Den som har fått nog lägger sina saker i gräset, går hem och drar täcket över huvudet. Efter tre minuter öppnas dörren igen. Bagaren går till sin ugn. "
      "Soldaten går till logen och ställer sig bland rekryterna, för räfsan och medaljen är borta. Gässen går hem till sitt och stannar där."]),
    ("Sixtens råd", "Kaffet i fält", "djur:sixten_sitter",
     ["#Ta med den som bär kaffet", "En armé utan kaffe är folk som sitter på en äng och är sura."],
     ["#Ta med kaffet", "Var tionde minut är det rast. Den som blir utan kaffe tappar 20 i humör. Skicka med en kaffepyssling när de ska vara ute länge."],
     ["#Kaffe i fält", "Rast infaller var tionde minut. Undertecknad har en gång iakttagit en armé utan kaffe. Den satt ner. Medtag kaffepyssling."],
     ["#Ta med kaffet", "I går glömde de kaffepysslingen hemma. När det blev rast satte sig alla på ängen och väntade. Jag satt där också. Det kom inget kaffe."]),
    ("Majors råd", "Kö på stigen", "djur:major",
     ["Kö på stigen. Det är oordning. Grusa den: en sten per ruta. Tre man möts utan att vänta, och alla går fortare."],
     ["Det är kö på stigen. Grusa den där det är trängst, en sten per ruta. Då kan tre mötas i stället för två, och alla går fortare."],
     ["Rapport: kö på stigen. Åtgärd: grusning där trängseln är störst, en sten per ruta. Därefter möts tre man utan uppehåll. Även farten ökar."],
     ["Jag har suttit vid stigen sedan i morse. De står i rad och tittar varandra i nacken. Grusa där det är trängst, en sten per ruta. Då kommer tre förbi varandra, och alla går fortare."]),
    ("Berättaren", "När vi har tagit ett hus", "hus:bagarstugan_storgarden",
     ["Bagarstugan är i våra händer. Grannen kallar det stöld."],
     ["Vi har tagit bagarstugan från grannen. Varorna som låg där är borta."],
     ["Bagarstugan har i dag övergått i våra händer. Grannen har underrättats muntligen."],
     ["Nu är det vårt folk som går ut och in genom dörren till bagarstugan. Grannens folk står på stigen och tittar på."]),
    ("Tidningen", "Notisen om stenbacken", "",
     ["#Backe borta efter tiotusen år", "Stenbacken öster om Torpet är borta. Den hade legat på platsen sedan inlandsisen och lämnade orten i lördags, i skottkärra."],
     ["#Stenbacken är bortröjd", "I lördags röjde Torpets folk stenbacken öster om gården. Arbetet tog en eftermiddag. Stenen ska användas till husgrunder, murar och vägar."],
     ["#Stenbacke bortförd", "Den stenbacke som sedan inlandsisens dagar legat öster om Torpet bortfördes i lördags. Arbetet utfördes med skottkärra och var avslutat till kvällen. Kommunalnämndens ordförande närvarade."],
     ["#Här låg en backe", "I lördags lastade Torpets folk hela stenbacken på skottkärror och körde hem den. Till kvällen var det plant. Då kom Holger från Storgården och gick runt platsen två gånger."]),
    ("Dagböckerna", "Dagen då boden togs", "",
     ["Sixten|Fyra dörrvakter tog boden på onsdagen klockan tre. Jag hade räknat med det.", "Major|Onsdag 15.00. Vi tog boden. Styrka: åtta man med räfsa. Inget att anmärka."],
     ["Sixten|Fyra dörrvakter tog boden på onsdagen klockan tre. Jag såg det från taket.", "Major|Onsdag 15.00. Åtta man med räfsa tog boden."],
     ["Sixten|Boden intogs på onsdagen, klockan tre, av fyra dörrvakter, helt enligt min plan.", "Major|Onsdag 15.00. Boden besatt av åtta man med räfsa. Allt gick ordentligt till."],
     ["Sixten|Fyra dörrvakter tog boden på onsdagen klockan tre. Jag gick in sist och valde en hylla.", "Major|Onsdag 15.00. Åtta man med räfsa tog boden. Jag sprang först. Sedan låg jag vid dörren tills det blev mörkt."]),
    ("Grannens hus", "Bagarstugan", "hus:bagarstugan_torpet",
     ["Sixten|Här luktar det gott. Mer säger jag inte. Man kan tycka om lukten utan att tycka om folket.", "Major|Bageri. Härifrån går brödet till bordet och soldaterna till oss."],
     ["Sixten|Där bakar de sitt knäckebröd. Tar vi bagarstugan får de mindre att äta.", "Major|Bageri. Brödet går till deras kafferep. Utan bröd orkar de inte arbeta länge."],
     ["Sixten|Grannens bagarstuga. Knäckebrödet är av god klass. Undertecknad har endast tagit prover.", "Major|Bageri i drift. Försörjer motpartens bord med knäckebröd. Bör beaktas vid anfall."],
     ["Sixten|Bagaren ställer plåten på trappan när brödet ska svalna. Då brukar jag gå förbi.", "Major|Deras bagare gav mig en brödkant i våras. Jag åt upp den. Det står i rapporten."]),
]

BLANDNING = [("A", "Boken", "Husen, varorna, folket, förbanden och handboken."), ("C", "Sixten och Major", "Råden, dagböckerna och raderna om grannens hus."), ("B", "Berättaren och tidningen", "Så lät journalfilmen och lokaltidningen 1958.")]
VARFOR = [
    "I dag skämtar alla på samma sätt, också uppslagsboken. Många texter slutar med en torr liten mening, och det är den som låter konstgjord.",
    "Den som slår upp bäraren vill veta när det behövs fler. Den texten ska tåla att läsas tjugo gånger, och då är A bäst.",
    "Sixten och Major är figurer. De blir roliga av vad de har gjort, och det är C. När boken runt dem är rak hörs det bättre vem som talar.",
    "Vill du ha en enda stil till allt föreslår jag C. A blir platt hos Sixten, och B blir tröttsam i en bok man slår i ofta.",
]


def bild(vad: str) -> str:
    """Bilden uppe till höger, ur spelet. Djuren och folket klipps ur samma rigg som i handboken."""
    if not vad:
        return ""
    from handbok import omslag
    from handbok.figurer import klipp
    slag, _, namn = vad.partition(":")
    if slag == "hus":
        ims = [omslag.hus(namn)]
    elif slag == "vara":
        ims = [Image.open(ROOT / "game" / "art" / "goods" / f"{namn}.png").convert("RGBA")]
    elif slag == "djur":
        ims = [klipp(namn, "vila" if namn == "sixten_sitter" else "sitta", 0)]
    elif slag == "par":
        ims = [klipp(n, "bjud" if "kaffe" in n else "vila_vapen", 0) for n in namn.split(",")]
    elif slag == "enhet":
        from handbok.hafte import _hall
        ims = [klipp(n, _hall(n), 0) for n in namn.split(",")]
    else:
        from handbok.hafte import ARBETE
        if namn == "hemgang":
            ims = [klipp("t_rafsbrigaden", "vila_vapen", 0), klipp("s_rafsbrigaden_2", "vila_vapen", 0)]
        else:
            ror, b, vara = ARBETE[namn]
            ims = [klipp(f"{l}_{namn}", ror, b, vara=vara) for l in "ts"]
    ut = Image.new("RGBA", (sum(i.width for i in ims) + 16 * (len(ims) - 1), max(i.height for i in ims)))
    x = 0
    for i in ims:
        ut.alpha_composite(i, (x, ut.height - i.height))
        x += i.width + 16
    ut.thumbnail((620, 420), Image.LANCZOS)
    buf = io.BytesIO()
    ut.save(buf, "PNG", optimize=True)
    return f'<img alt="" src="data:image/png;base64,{base64.b64encode(buf.getvalue()).decode()}">'


def text(stycken: list[str]) -> str:
    ut = []
    for s in stycken:
        vem, sep, resten = s.partition("|")
        if s.startswith("#"):
            ut.append(f"<h3>{html.escape(s[1:])}</h3>")
        elif sep:
            ut.append(f"<p><b>{vem}</b> {html.escape(resten)}</p>")
        else:
            ut.append(f"<p>{html.escape(s)}</p>")
    return "".join(ut)


def ruta(bokstav: str, stycken: list[str]) -> str:
    klass = "nu" if bokstav == "Nu" else ""
    return f'<div class="ruta {klass}"><span class="bokstav">{bokstav}</span><div>{text(stycken)}</div></div>'


def sidorna() -> list[str]:
    forst = ('<h1>Välj en stil</h1><p class="ingress">Femton texter ur spelet. Överst står varje text som den är nu, och under den samma text på tre sätt.</p>'
             + "".join(f'<div class="ruta"><span class="bokstav">{b}</span><div><h3>{n}</h3><p>{t}</p></div></div>' for b, n, t in STILAR)
             + '<p class="svar"><b>Så svarar du:</b> en bokstav för alltihop, eller en bokstav per nummer. Boken och figurerna får gärna ha olika. Min egen blandning står på sista sidan.</p>')
    ut = [forst]
    for i, (slag, namn, vad, nu, a, b, c) in enumerate(TEXTER):
        ut.append(f'<div class="huvud"><div><div class="slag">{i + 1}. {slag}</div><h2>{namn}</h2></div>{bild(vad)}</div>' + "".join(ruta(k, t) for k, t in (("Nu", nu), ("A", a), ("B", b), ("C", c))))
    ut.append('<h1>Min rekommendation: blandningen</h1><p class="ingress">Låt stilen följa den som talar.</p>'
              + "".join(f'<div class="ruta"><span class="bokstav">{b}</span><div><h3>{n}</h3><p>{t}</p></div></div>' for b, n, t in BLANDNING)
              + "".join(f"<p>{v}</p>" for v in VARFOR) + '<p class="svar"><b>Svara</b> A, B, C eller blandningen, eller en bokstav per nummer.</p>')
    return ut


STIL = """
:root { --papper: #f2ead3; --blck: #2a2420; --rott: #a3341f; --gra: #6d6253; --linje: #c9b892; }
* { box-sizing: border-box; margin: 0; padding: 0; }
html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
body { font: 500 12.5pt/16pt "Alegreya Sans", sans-serif; color: var(--blck); background: var(--papper); width: %dmm; }
section { width: %dmm; padding: 6mm 5mm 4mm; background: var(--papper); }
h1 { font: 800 22pt/23pt Alegreya, serif; color: var(--rott); margin-bottom: 3mm; }
h2 { font: 800 19pt/20pt Alegreya, serif; }
h3 { font: 700 13.5pt/16pt Alegreya, serif; margin-bottom: .6mm; }
.ingress { font: italic 14pt/18pt Alegreya, serif; margin-bottom: 4mm; }
.slag { font: 700 10.5pt/13pt "Alegreya Sans", sans-serif; color: var(--rott); margin-bottom: 1mm; }
.huvud { display: flex; justify-content: space-between; align-items: flex-end; gap: 4mm; margin-bottom: 3mm; min-height: 12mm; }
.huvud img { max-width: 28mm; max-height: 19mm; flex: none; }
.ruta { display: grid; grid-template-columns: 8.5mm 1fr; column-gap: 3mm; border-top: .3mm solid var(--linje); padding: 3mm 0 3.4mm; }
.bokstav { width: 8.5mm; height: 8.5mm; border-radius: 50%%; background: var(--rott); color: var(--papper); font: 700 14pt/8.6mm "Alegreya Sans", sans-serif; text-align: center; }
.nu { background: #e6dbbd; border: 0; margin: 0 -5mm; padding: 3mm 5mm 3.4mm; }
.nu + .ruta { border-top: 0; }
.nu .bokstav { background: var(--gra); font-size: 11pt; }
p + p { margin-top: 1.6mm; }
.ruta + p { margin-top: 3mm; }
.svar { border-top: .8mm solid var(--rott); padding-top: 2.4mm; margin-top: 4mm !important; }
""" % (BREDD, BREDD)

TYPSNITT = [("Alegreya", 400, "italic", "alegreya-latin-400-italic"), ("Alegreya", 700, "normal", "alegreya-latin-700-normal"), ("Alegreya", 800, "normal", "alegreya-latin-800-normal"),
            ("Alegreya Sans", 500, "normal", "alegreya-sans-latin-500-normal"), ("Alegreya Sans", 700, "normal", "alegreya-sans-latin-700-normal")]

# Sidorna är olika höga: Chromium mäter dem, och sedan får var och en sin egen sidstorlek.
TRYCK = """
const { chromium } = require('playwright');
(async () => {
  const [, , in_, pdf] = process.argv;
  const b = await chromium.launch(), p = await b.newPage();
  await p.goto('file://' + in_); await p.evaluate(() => document.fonts.ready);
  await p.evaluate((bredd) => {
    let css = '';
    document.querySelectorAll('section').forEach((s, i) => {
      const h = Math.ceil(s.getBoundingClientRect().height / 96 * 25.4) + 1;
      s.style.height = h - .2 + 'mm'; s.style.page = 's' + i; s.style.breakInside = 'avoid';
      css += `@page s${i} { size: ${bredd}mm ${h}mm; margin: 0 }\\n`;
    });
    const e = document.createElement('style'); e.textContent = css; document.head.append(e);
  }, %d);
  await p.pdf({ path: pdf, preferCSSPageSize: true, printBackground: true });
  await b.close();
})();
""" % BREDD


def tryck(sidor_: list[str], pdf: Path, titel: str) -> None:
    """Sidorna som en pdf, och med --png mapp också som bilder."""
    typ = "".join(f"@font-face{{font-family:'{n}';font-weight:{v};font-style:{s};src:url(data:font/woff2;base64,{base64.b64encode((ROOT / 'art/handbok/typsnitt' / (f + '.woff2')).read_bytes()).decode()})}}\n" for n, v, s, f in TYPSNITT)
    sidor = "\n".join(f"<section>{s}</section>" for s in sidor_)
    with tempfile.TemporaryDirectory() as mapp:
        fil, skript = Path(mapp) / "ark.html", Path(mapp) / "tryck.js"
        fil.write_text(f'<!DOCTYPE html><html lang="sv"><head><meta charset="utf-8"><title>{html.escape(titel)}</title><style>{typ}{STIL}</style></head><body>{sidor}</body></html>', encoding="utf-8")
        skript.write_text(TRYCK, encoding="utf-8")
        subprocess.run(["node", str(skript), str(fil), str(pdf)], check=True)
    print(f"{pdf.relative_to(ROOT)}: {pdf.stat().st_size / 1e6:.2f} MB")
    if "--png" in sys.argv:
        ut = Path(sys.argv[sys.argv.index("--png") + 1])
        ut.mkdir(parents=True, exist_ok=True)
        subprocess.run(["pdftoppm", "-r", "150", "-png", str(pdf), str(ut / "s")], check=True)


if __name__ == "__main__":
    tryck(sidorna(), HAR / "stilprov.pdf", "Stilprov för texterna")
