# Klippdockorna

Folk, djur och maskiner är klippdockor: varje kroppsdel ritas för sig i Python, delarna packas i en atlas och poserna
räknas ut i förväg till en rigg i JSON. Godot (`game/View/Klippdocka.cs`) spelar bara upp. Hur figurerna ska se ut står i
`art/STIL.md` under Figurerna.

```
python art/render.py folk            # game/art/people/folk@2x.png, folk_kant.png och folk_rig.json (tre minuter kallt, en halv med varm cache)
python art/render.py djur            # game/art/animals/djur@2x.png, djur_kant.png och djur_rig.json
python art/render.py ganget          # gubbens kamrater: ganget@2x.png, ganget_kant.png och ganget_rig.json (några sekunder)
python art/people/ritark.py          # docs/stilprov/figurer-ritark.jpg och figurer-rorelser.jpg
godot --path game res://Scenes/Figurprov.tscn -- --visa=arbete|gang|djur|strid|match
```

`--visa=match` spelar dator mot dator på `grannarna` och stannar vid första slaget. `--fro=2` ger en annan match.
`.import`-filen för atlaserna ska ha `mipmaps/generate=true`.

## Filerna

| Fil | Innehåll |
|---|---|
| `dockstil.py` | `Duk`: rita med tusch och akvarell runt en vridpunkt (`form`, `kontur`, `strek`, `lank`, `lurv`), plus mönster (rutigt, randigt, stickat) |
| `kroppsdelar.py` | Kropparnas mått (`Matt`), kläder (`Drakt`), ansikte (`Ansikte`) och kroppens delar |
| `hattar.py`, `pysslinghattar.py` | Huvudbonader per vy: människornas, och det pysslingarna har hittat under golvet |
| `attribut.py` | Verktyg, bördor, bröstplåtar, vimpel och medalj |
| `armedelar.py` | Det som bara arméerna har, och som skiljer lägren: hjälmar, mössor, armbindeln, krattan, armborstet, dörrarna, kaffepannan och brickan |
| `armeark.py` | Arken över arméerna i `docs/stilprov/`, med namnen ur `data/units.json` |
| `docka.py` | `Skelett`, `Pose`, `Rorelse`, `Figur` och `Rigg`: cache, packning och export. `satt_ihop` ritar en figur utan Godot |
| `rorelser.py` | Folkets skelett, gång, vila, arbete, skytte och kafferast |
| `arbete.py` | Arbetet vid husens redskap: klyva, hyvla, skjuta stocken, pumpa, veva, hissa, grädda, mjölka, klippa, trampa. Handen når redskapet i spelet, så rörelsen är bara kroppen |
| `stridsrorelser.py` | Närstriden: gard, slagen i tre varianter per vapen, parering, språnget när man stormar (`storma`, `storma_lock`) och att hämta andan efteråt (`andfadd`), uppställd vila och att slänga räfsan och ge upp. Från sidan, framifrån och bakifrån |
| `konster.py` | Stridens egna rörelser: de andra slagen, finterna, snurrarna och de roliga, pareringarna som nästan går fel, det skyttarna gör efter skottet och det vinnaren gör. I alla fem vyerna |
| `gubbarna.py` | Det Algot och Holger gör vid platserna: hissar vimpeln, slår med käppen, ringer, blåser, bjuder ur termosen, äter abborren, kastar smällarna och spelar dragspel. Sakerna de håller i ritas av `../platser/saker.py`, i platsernas ark |
| `konstark.py` | Arken över stridens egna rörelser, bildruta för bildruta och vy för vy, utan Godot |
| `pa_ekipage_egna.py` | De egna rörelserna hos dem som sitter på eller sköter ett ekipage |
| `gester.py` | Småsakerna i väntan (prata och lyssna, klia sig, gäspa, titta på molnen, luta sig mot räfsan), det folk gör när de märker något (regnet, en strid, ett taget hus, ett färdigt) och ryckningen när man får ett slag. Läggs ovanpå viloläget |
| `vantark.py` | Mäter småsakerna på alla kroppar, så att ingen av dem ser ut som ett slag, och ritar dem på ark |
| `bara_rorelser.py` | Skriver om rörelserna i `folk_rig.json` utan att röra arken. Räcker när ingen del är omritad. `bara_rorelser.py djur` gör detsamma med djurens och ekipagens `djur_rig.json`, och `ganget` med kamraternas |
| `folk.py` | Alla figurer: `t_` Torpet (pysslingar och Algot), `s_` Storgården (människor) |
| `ganget.py` | Arket med gubbens kamrater (`KAMRATER` i `folk.py`). De är bara med i matcher med platser, och spelet läser arket först när någon av dem ska synas. I filen står bara de rörelser som folkets rigg saknar för samma kropp |
| `vinklar.py` | De fem hållen (`sida`, `f45`, `fram`, `b45`, `bak`), och hur en punkt framåt, åt höger och i höjdled hamnar i bild (`bild`, `runt`) |
| `halvkropp.py` | Kropparna, kjolarna, skorna och ansiktena snett framifrån och snett bakifrån. Bålen är rund (`Bal`): så djup som från sidan och så bred som framifrån |
| `halvprofil.py` | Skelettet och rörelserna snett. `ur_sidan` tar hur långt fram och hur högt ur sidovyn och hur långt åt sidan ur framvyn, och `koppla` ger de två vyerna till varje rörelse som finns både från sidan och framifrån |
| `pa_ekipage.py` | Den som rider, cyklar, kör eller knuffar, framifrån och bakifrån. Kopplas till sidans rörelser av `koppla` |
| `pa_cykeln.py` | Cykelkåren: att cykla, storma med räfsan fälld, stöta från sadeln, kliva av (`kliver_av`), hoppa av med räfsan i handen (`hoppar_av`) och sitta upp (`kliver_pa`). Till fots har cyklisten Räfsbrigadens rörelser |
| `../animals/sixten_major.py` | Sixten och Major när de sitter, ligger, sover och kikar: egna figurer på samma rigg. Gången, smygandet och skallet står i `djur.py` |
| `../animals/djur.py`, `../animals/maskiner.py` | Djuren, katapulten och traktorn |
| `../animals/egna.py` | Det Rosa, suggorna, hönsen, gässen och ekipagen gör ibland i stället för det vanliga slaget |
| `../animals/armedjur.py` | Rosa, ångpiskan, höskrindan och cykelkåren |
| `../animals/djurmodell.py`, `../animals/djursnett.py` | Djuren snett framifrån och snett bakifrån: verktygen, och djuren |
| `../animals/vyer.py` | Det som djurens vyer framifrån och bakifrån delar på: benen som går mot och från en, `Rakt`, `haller` och `lagg_till` |
| `../animals/katt_hund.py`, `faglar.py`, `boskap.py` | Vyerna framifrån och bakifrån: Sixten och Major och vakthunden; höns och gäss; gris, sugga, ko, Rosa och får |
| `../animals/modell.py`, `snett.py` | Allt på hjul i tio vinklar runt om. `modell.py` är vinklarna och det som ritar i tre led, `snett.py` är de fem ekipagen och deras rörelser |
| `../animals/vyark.py` | Ritar en figur från alla håll i en rörelse, utan Godot: `python3 art/animals/vyark.py rosa --ror=ga,stanga --vyer=fram,bak`, eller ett ekipage varvet runt: `traktorn --varv --ror=ga` |

## Lägga till

- **Ett yrke**: rita hatten i `hattar.py` (människan) och `pysslinghattar.py` (pysslingen) och verktyget i `attribut.py`, lägg en rad i `YRKEN` i
  `folk.py` med en `Sida` (dräkt, hatt, kropp) per läger, och ett ansikte per läger i `ANSIKTEN`. Figuren heter `t_<yrkets id>` och `s_<yrkets id>`.
  Spelet hittar den på namnet; saknas den ritas en bärare.
- **En kropp**: en `Matt` i `kroppsdelar.py` med ett eget `typ`, in i `KROPPAR` i `folk.py`. `namn` är släktet, som rörelserna frågar efter
  (`pyssling` eller `manniska`), och `typ` är skelettets namn i riggen. Varje kropp har sitt eget skelett med alla rörelser, ungefär 0,2 MB i JSON.
- **En enhet**: en rad i `SOLDATER` per läger, `t_<enhetens id>` och `s_<enhetens id>`, med ett eller flera utseenden (`Soldat`). De heter `t_<id>`, `t_<id>_2` och så vidare, och antalet
  står i `looks` under `camps` i `data/units.json`, där också namnet på enheten står. Heter figuren något annat, som gässen, står det i `figure`. Ett test ser till att alla är ritade.
- **En rörelse**: en funktion `(Pose, t)` i `rorelser.py`, in i `rorelser()`. `na` lägger handen på en punkt, `rikta` vrider
  verktyget i världen och `marken` ställer fötterna på marken. Arbete ritas bara från sidan: då vänder sig figuren dit medan den varar. Allt annat ritas från sidan, framifrån och bakifrån, och de två sneda vyerna räknas ut av `halvprofil.koppla`.
  Ett annat verktyg än figurens eget lånas med `verktyg=`: hantlangaren bär på en spade men sågar (`kapa`) med bågsågen.
  Den som väntar vid ett bygge lutar sig mot spaden (`stodja`). Båda finns bara för de två kroppar som hantlangarna har.
- **Ett slag**: en rad i `SLAG` i `stridsrorelser.py`. Tabellerna anger bildrutor: ansats, träff (`slag`) och återgång. Heter det som ett annat med `_2`, `_3`
  på slutet blir det en variant av det, och vyn växlar mellan dem. Framifrån och bakifrån svänger vapnet i djupled genom skaftets skala (`hall_djupt`), och snett räknas det ut ur de två. Den som bär sköld håller aldrig om skaftet med båda händerna (`_lock`).
- **En egen rörelse i striden** (F39): en funktion i `konster.py` (folket) eller `../animals/egna.py` (djuren och ekipagen), och en rad i `game/View/Flourishes.cs` med hur sällsynt den är: `Other` är ett annat slag, `Trick` en konst
  och `Comic` något som är roligt på riktigt. Simuleringen bestämmer när slaget tar. Rörelsens `slag` är bildrutan som ska hamna där, och vyn börjar så mycket tidigare; finns inte tiden, eller väntar sig hen ett slag mitt i,
  blir det det vanliga. Det roliga ligger därför helst *efter* träffen, i pausen, och får klippas när hen ska vidare. `varv` vrider figuren ett åttondels varv i taget i spelet i stället för att rita varvet, och `tecken` är det som ska
  höras eller synas i en viss bildruta (`Cue` i `PersonView.Konster.cs`). Kroppen håller sig på sin ruta och vapnet i handen: på håll ska det fortfarande synas vem som slår vem.
  Titta med `python3 art/people/konstark.py`, `Stridsprov.tscn -- --visa=konster:rafsslag` (en och en, med skylt) och `--visa=konster_strid --konster=60` med `--headless --fixed-fps 30`, som räknar hur ofta de kommer och hur många
  bildrutor från simuleringens slag träffarna syns.
- **En gest**: en funktion i `gester.py` som börjar och slutar i vila, in i `gester()` med benen den rör (`ben`). `_f` och `_b` är vilken hand; `framfor` säger vilka
  armar som ritas framför ansiktet. Vilka gester som passar vem står i `game/View/Fidgets.cs`.
  Handen är fyra bildpunkter i spelets vanliga avstånd, och den som står bredvid är trettio bort. Därför: handen går upp intill kroppen och stannar där, den rör sig inte
  fram och tillbaka framför någon, och den som håller ett verktyg rör bara huvudet och kroppen. `python3 art/people/vantark.py` mäter det (en halv minut).
  En gest som bara rör `huvud` och `hatt` (och en arm) går att lägga ovanpå gången också. Det folk märker läses ur `game/View/Notices.cs`, och vad de gör då står i `PersonView.Marker.cs`; titta med `--visa=marker_regn`, `marker_strid` och `marker_taget`.
  Titta med `Stridsprov.tscn -- --visa=klunga --smasaker` (tätt med folk, och vad var och en gör skrivs ut) och `--visa=vila`.

- **Folket åt åtta håll**: en hatt, en börda, ett verktyg eller ett plagg som inte är likadant runt om behöver en gren för `f45` och en för `b45` (näsan pekar snett åt höger i båda; åt vänster speglas bilden).
  Det som sitter på en punkt runt kroppen får den av `vinklar.bild`. `Klippdocka` vrider figuren ett åttondels varv i taget, 0,055 sekunder per steg.
  Titta med `Stridsprov.tscn -- --visa=riktningar_slinga --figurer=t_barare,s_rafsbrigaden,t_kokerska,s_bagare` (vilka som helst i `folk.py`).

- **Ett djur framifrån och bakifrån** (`katt_hund.py`, `boskap.py`, `faglar.py`): delarna och ordningen för varje vy i en `Rakt`, som skickas med som `rakt=` till `djur.docka`. Rörelserna får en hälft till med `haller(sidan, rakt)`;
  den som inte får någon spelas bara från sidan, och då vänder sig figuren dit medan den varar. `gang`, `sprang`, `sta` och `beta` i `vyer.py` sköter benen. Ett plagg eller en sadel som ska synas i alla vyer
  läggs på med `pa_sig`.
- **Ett djur snett framifrån och snett bakifrån** (`djursnett.py`): en `Sort` med varje dels plats i sidled (`z`), delarna och ordningen. Delarna ritas som en liten modell med verktygen i `djurmodell.py`: `Kropp` är en rad
  snitt längs ryggen, `yta` lägger sidovyns fläckar på den, och `benet` är sidovyns eget ben. Rörelserna räknas ut ur sidovyn (`ur_sidan`), för varje rörelse som också finns framifrån; den som bara finns från sidan spelas därifrån.
  Det som är långt och smalt (ben, svans, hals) står i `pinnar` och kortas när det pekar mot oss. Spelet behöver ingenting: `Klippdocka` vrider figuren ett åttondels varv i taget när vyerna finns (`EightWays`), och ett stort djur
  tar längre tid på sig än ett litet.
  Titta med `Figurprov.tscn -- --visa=hall` (allt som rör sig, i spelets skala) och `--visa=varv:rosa,traktorn` (ett varv runt, med vändningarna).
- **Ett ekipage på hjul**: sidan i `maskiner.py` eller `armedjur.py`, och alla vinklarna i `snett.py`: en funktion som för varje vinkel ger delarna, benen och ordningen, och rörelserna till dem. `vyer.lagg_till_modell`
  lägger in dem, med fästet för flaggan (`flaggstang`) och skuggan i varje vinkel. Figuren blir då `AllRound` i spelet: den vrids i stället för att vändas. Hjulens plats ska också stå i `Kinds` i `game/View/Wagon.cs`, och
  `LUTNING` i `modell.py` är `Depth` där. Titta med `Stridsprov.tscn -- --visa=hjul_vander --folj=traktorn --zoom=4.6`.

- **En gångart**: `Takt` i `rorelser.py`. Foten som är nere flyttas rakt bakåt i markens fart, så att den står still när figuren går.
  `ga_`, `lunka_` och `spring_` finns för varje sätt att hålla händerna; `Klippdocka.Walk(fart)` väljer.
- **Arbete vid ett hus**: rörelsen i `arbete.py`, och en `Bench` i `game/View/WorkPlaces.cs` som säger var det görs: åt vilket håll, var slaget tar (`Hit`) eller vilken del av huset handen håller i (`Part`, `Shaft`).
  Ställ aldrig figuren för hand. `Workman.cs` räknar ut var fötterna ska stå, så att en pyssling och en människa når samma punkt, och ställer fram en låda när redskapet sitter för högt. En del i `Part` rör sig bara när någon håller i den.
  Ska det höras: en rad i `GameAudio.Strokes.cs` med bildrutan där slaget tar. Titta med `python3 tools/arbetsark.py smedjan --plats 0`, i en backe med `--mark sidled` och mot en äldre version med `--mot`.
- **Arbete ute på kartan**: rörelsen här, och i `game/View/FieldWork.cs` var figuren ställer sig och vad som händer vid slaget. Titta på det med
  `godot --path game --fixed-fps 60 res://View/Putsprov.tscn -- --yrke=skogshuggare --ark=ut.png` (argumenten står i `Putsprov.cs`).

## Riggens format

- `atlas`, `zoom` (2: atlasen är dubbelt så stor som världen) och `delar`: `{namn: [x, y, bredd, höjd, vridpunkt x, vridpunkt y]}` i atlasens pixlar.
- `kant`: `atlas`, `zoom` och `delar` som ovan, för delarnas siluetter. De ritas bakom hela figuren när kartan är utzoomad (`Klippdocka.WorldZoom`).
- `skelett`: per vy (`sida` tittar åt höger, `fram`, `bak`, och för ekipagen `f10` till `f68` mot oss och `b10` till `b68` ifrån oss, efter nosens vinkel i bild) `ben` `[namn, förälder, x, y]` och `ordning` (platserna bakifrån och fram). `plats` säger
  vilket ben en plats hänger på när namnen skiljer sig.
- `rorelser`: `bilder`; `langd` = figurens pixlar per varv (gångarter räknas på sträckan, annat på klockan); `fart` (bilder per sekund, 12 om inget står);
  `om: false` spelas en gång; `slag` = bildrutan som träffar; `tappar` = från den är handen tom; `verktyg` byter det som hålls (`""` är tom hand), tills `verktyg_till`; `andra` byter det som hålls i den andra handen;
  `ben` = rörelsen är en gest och bildrutorna gäller bara de benen, i den ordningen; `framfor` = armarna (F, B) som ritas sist, per vy;
  `humor` väljer delar som slutar på `:ledsen` eller `:arg`. Sedan bildrutorna per vy: ett värde per ben, `0` eller `[grader, dx, dy, skala x, skala y]`.
- Av gångarterna och vilan skrivs bara de som någon med skelettet behöver: `fri`, `bar` och figurernas egna `hall`.
- `figurer`: `skelett`, `hojd`, `hall` (hur verktyget hålls: `ga_<hall>` och `vila_<hall>`), `arbete`, `slag`, `gang`, `mes`, `skugga` och `delar`
  `{vy: {plats: [del, skala, x, y]}}`. `barn` är andra figurer som sitter på den här (ryttaren, föraren, katapultens två). Barnets `vyer` säger vilken av dess egna vyer som syns i var och en av ekipagets.
  `skugga_snett` är skuggan under ett ekipage per vinkel: längd, bredd, vridning och mitt.

Platserna `mes`, `rem` och `vara` syns när figuren bär något. Varan är `game/art/goods/<id>_bars.png`, annars `<id>.png`, annars säcken i atlasen.
