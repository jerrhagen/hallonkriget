# Beslut

Beslut som tagits efter designdokumentet. Nyast överst.

## 2026-12-31: Nattens arbete efter utkastet

Aron, när utkastet av 0.9.2 var byggt: "Om vi skulle försöka bygga det resterande också, nu när vi har en RC till 0.9.2?" och "antingen hinner allt klart innan mitt abonnemang går ut, och då blir det 0.9.2, eller så hinner det inte klart och då publicerar jag 0.9.2 som den är."

**De beredda vapnen.** Aron ville att fler vapen än högaffeln skulle hållas så att det syns vad de kan ("nya håll inne för vapen såsom högaffeln"). En hållning säger bara det som är sant just då, och bilden ställer samma fråga som regeln. Ångpiskan tar emot en stormning framifrån (`GameState.IsBraced`), och det syns på röken, piskorna och den som skjuter på; den vänder nosen dit gruppen är vänd. Räfsorna, gängen, Fläskkavalleriet och Cykelkåren kan storma, och de står på sin vakt när en fiende som spelaren ser är inom stormningens räckvidd och gruppen får storma (`GameState.IsPoised`: inte i vila efter en stormning, inte på rast, ingen fiende intill). Det syns också på grannen, så det går att läsa när en grupp har vilat klart. De som skjuter har ingen egen hållning, för den som ser ut att sikta ska också skjuta. Hemma, utan fiende i närheten, står alla som förut. Känt: rakt framifrån och bakifrån är räfsans och spadens hållning nästan lik den i strid på 1×, och cyklistens skillnad mot vila är liten.

**Rådgivarens tre minuter räknas från det spelaren senast hörde.** En stridsrapport som aldrig sägs flyttar inte klockan. Tre minuters tystnad när allt är gjort är meningen; räknas berättaren och larmen med var kartan aldrig fri från text i mer än 171 sekunder.

**Det som väntar på kartan läggs till ett och ett på sin egen yta,** och ritas om först när något försvinner (`StakedOut`). Klippdockans bitar går rakt till motorn, inte genom `DrawTextureRectRegion`. Mätt: en mur på 160 rutor medan man drar i paus, medel 5,3 till 3,0 ms och 99 av 100 bildrutor under 7,8 mot 17,4; torpet med 187 egna i bild 13 till 15 procent lättare i medel, de tyngsta bildrutorna lika.

**Lätt på slagfälten svarar bara med de grupper som har fienden inom tio rutor,** tills den bryter upp efter fyra minuter. Den som skickar en grupp i taget vinner då 100 av 100 med båda lägren på båda kartorna, mot 40 som Torpet på Slagfältet förut, och den som spelar rätt vinner alltid men förlorar en femtedel till hälften av armén. På Stora slaget, där arméerna börjar nära varandra (`LongMarchTiles`), tar en grupp på väg den fiende den möter, och två lätta datorer är jämna (54 mot 46; Slagfältet orört, 61). Normal och svår är oförändrade: samma kontrollsummor. Stormningen ändrades inte: mätt i hur många fiender ett förband klarar jämnt är den värd lika mycket på slagfält som hemma, på en man när (de tidigare talen, sex suggor som vann 100 av 100, sade mest vilken sida förbandet stod på). Menyn säger två och en halv minut för svår på Stora slaget, ur samma tal som regeln (`BattleWaitTicks`).

**Nätet, tredje vändan** (protokollet och meddelandena orörda). Två på samma gård som är borta samtidigt tas över på en gång, när den som försvann sist har fått sina trettio sekunder. En ny värd väntar med det en gäst säger om sin egen plats tills någon annan har sagt detsamma eller alla är framme; en överlämning till datorn går före. Den som lämnar medan en ny värd väntar in de andra tas över av datorn först när alla är framme, och den som startar om spelet under tiden får tillbaka sina listor. Turordningen för vem som blir värd är oförändrad, fast den lämnar ett sällsynt fall kvar där spelen räknas isär (punkt 10 i `docs/granskning/slutgranskning/regler.md`).

**Den som är ensam har en egen form i överblicken:** gubben rund med guldring, det som kör har hjul, Rosa en större bild, och Sixten och Major små runda porträtt som går att klicka på (inte på slagfälten) och som viker undan för alla andra: de får sin plats sist, den lediga som ligger närmast. Formen ska synas innan man hinner läsa bilden. **Larmraden behåller sin bredd och tecknen flyttar sig** under den och under lappen om snåret; det som ligger överst på skärmen står i `Hud.CoverBottom`. Berättarens rad är inte med där, för den kommer och går så ofta att tecknen skulle hoppa. **Telefonens gräns är 0,30 ut och 0,315 in** (förut 0,36 och 0,38), så att slaget syns ett steg till där också. Aron fick ett ark med samma slag på tre avstånd (`docs/granskning/slutgranskning/bilder/overblicken_telefonens_grans.jpg`) och svarade på frågan om gränsen och om rättningen i #325: "Ok men ta in de två grejerna också och bygg om då". Det är en rad i `game/View/Overview.cs`. **Tecknet för en grupp där den sista har gett upp tas bort i samma bildruta** (#325): tecknen läses annars om var femte del av en sekund, och vakten i `Siktprov.cs` ser nu efter i varje bildruta.

## 2026-12-31: Den fällda gaffeln

Aron frågade om stilla högafflar hålls framåt som pikar, och skrev sedan: "Sen nya håll inne för vapen såsom högaffeln hade varit nice ikväll! Försök!" Regeln fanns, och nu visar bilden den: ett garde som tar emot en stormning (Högaffelgardet och Dörrvakten) håller gaffeln fälld framåt när en fiende som spelaren ser är inom stormningens räckvidd. Bilden och regeln ställer samma fråga (`GameState.IsBraced`), så de säger aldrig olika. Den som har fällt gaffeln står kvar på sin plats i bild tills det smäller. Hemma, utan fiende i närheten, står gardet som förut. Med Bara det man ser fälls gaffeln först när fienden syns. Ångpiskan har ingen egen hållning. Reglerna är orörda: kontrollsummorna är lika. Sett i provet: från sidan hinner gardet ofta vända sig mot den första som kommer och tar emot just den, och bara resten slår in i ledet. Så var regeln redan.

## 2026-12-31: Gubbens kamrater

En session som spelade som ny tyckte att kriget kom sent. Aron valde att platserna ska vara det tidiga kriget, och ville ha "en liten enhet med 3-5 gubbar som mer eller mindre blir obetydlig senare i spelet, men gör att man har något att kommendera runt från start".

- **Valet Platser säger att gängen följer med.** Aron, den 1 januari, efter att ha provat ett utkast: "när man startar ett spel, stod det inget om att inställningen för platser även gäller gängen?" Raden under valet i Nytt spel och i lobbyn nämner nu gänget (`Catalog.Describe(PlaceRule)` och `Short`).
- **Namnen:** först Kortlaget och Jaktlaget. Aron samma kväll: "Funderar på det är tråkigt med laget och laget, kan vi byta till kortgänget?" Torpets heter därför Kortgänget. Jaktlaget är kvar, för det är ordet för dem som jagar ihop.
- **Kortgänget och Jaktlaget**, fyra var, är med i alla matcher med gårdar när valet Platser är på (`GameState.HasGang`), oavsett hur många som spelar. Utan platser är matchen densamma som förut, med samma kontrollsummor, samma bild och samma bildminne: gängets figurer ligger på ett eget ark, som bara läses när de är med.
- **De hör till stugan som gubben** (`UnitDef.Household`): ingen mat, inget kaffe, inga sängar, räknas inte i snåret, vilar hemma när de har gett upp. Till skillnad från gubben räknas de inte vid husen.
- **De är svaga med flit:** fyra av dem förlorar alltid mot fyra räfsor, och tolv räfsor blir inte av med någon.
- **Datorn har dem med gubben bara till platserna.** När de följde honom överallt vann den låtsade nybörjaren 76 av 100 på normal i stället för ungefär 90.
- **De är det tidiga kriget och ska inte störa det sena.** Datorns gäng är hemma när gården har soldater, och den som har vilat går ut igen bara fram till minut 30 (`gang_returns_minutes` i `data/platser.json`). När gänget kom tillbaka hela matchen blev datormatcherna längre, och med fyra datorer på Hallonbacken slutade 39 av 100 oavgjort. Nu är det 28, mot 24,5 utan gäng (408 matcher).
- **Med fyra gårdar också.** Den styrande sessionen ville först ha gänget bara när två gårdar möts, för talen från Hallonbacken. Aron: "Har svårt att se varför det inte skulle funka med fyra mänskliga spelare, och känns lite konstigt att det inte finns där" för att man är fler. Talen är mätta dator mot dator, inte med människor.
- **Vanliga räfsor från start provades och togs bort:** den som gick rakt mot grannen direkt kunde vinna på det. Att störa grannens arbetare med gänget bromsar hans bygge men lönar sig inte (81 vinster av 100 mot datorn i stället för 83).
- Talen står i `docs/granskning/slutgranskning/tidigt-krig.md`.

## 2026-12-31: En ordning bland beskeden

Berättaren, Sixten och larmen talade när de ville. I krig kom raderna upp till nio gånger så tätt som i lugn, och samma sak sades från två håll 41 gånger i sex matcher. Bara vy: reglerna är orörda.

- **Tre steg:** larm, besked och småprat (`game/Ui/Attention.cs`). Medan ett larm syns börjar inget annat. Besked kommer ett åt gången, småprat bara när det har varit lugnt i 30 sekunder. Det som inte hinner fram står i loggen, och det viktigaste väntar tills larmet är över: råd som sägs en enda gång, hur en strid gick och ett förlorat hus eller förråd försvinner aldrig.
- **Larmen har en egen rad** överst på kartan (`AlarmBar.cs`, `AlarmBook.cs`). Den ligger kvar tills läget är över eller spelaren har varit där. Datorn visar tre, telefonen en.
- **En händelse sägs en gång.** Berättaren eller larmet säger vad som händer. Rådgivaren säger vad man kan göra femton sekunder senare, och bara om ingen order har getts.
- **Samma råd högst var tredje minut** (`AdviceBook.cs`), om det inte avbröts innan det gick att läsa. Råden om gården väntar medan någon av spelarens soldater slåss.
- **Vällingklockan hör till dörren:** den ringer bara när ett hus börjar tas, som förut. De andra larmen har varningens ljud, och rådgivaren är tyst när han förklarar ett larm som redan har ljudit.
- **Larmen har tio nya korta texter.** De gamla är oförändrade.

## 2026-12-31: Överblicken, den målade marken, kritan och avslutet

**Överblicken.** På långt håll är en grupp ett tecken, eftersom figurerna där är några punkter höga. Gränsen var först 0,30. Aron samma kväll, efter att ha sett klippet: "det enda jag är lite orolig över är när enheterna blir till skyltar istället för enskilda gubbar när man zoomar ut, att det sker för tidigt och tar bort det episka och vackra i att se slaget utzoomat". På datorn och plattan tar tecknen därför över först vid 0,20, där kameran stannade i 0.9.1 (0,21 på väg in igen): allt som gick att se förut ser ut som förut, också ett slagfält när matchen börjar, och tecknen hör till det nya avståndet. Telefonen har kvar 0,36 och 0,38, för där är figurerna för små att läsa tidigare; det är inte prövat av en människa. Gränsen står bara i `game/View/Overview.cs`. Kameran går så långt ut att hela kartan ryms. Det lilla i landskapet gallras bara bortom den gamla gränsen 0,2, och längst ut ritas varken folk, djur, rök, varuhögar eller småsaker vid husen: `python tools/matspelet.py utzoomat` faller om bilden där ritar mer än en tredjedel av vad motorn tål. En fiendes tecken säger bara det som syns på figurerna. Husen har inga tecken.

**Marken målas en gång, på platta och telefon** (`game/View/PaintedGround.cs`): den del av marken som inte ändras målas till en bild i skärmens mått, i rutor om 128 punkter som går runt när kartan flyttas, och varje bildruta lägger bara på ljus, skuggor, vind och väder. På datorn är den av, och allt är som förut punkt för punkt (`--malad-mark=ja` slår på den). Går målningen sönder tar den gamla vägen över och säger det i loggen.

**All krita på kartan ritas i svep** (`Chalk`). Motorn gör ett par dussin ting av varje mjukt streck, så det som ritas sak för sak når gränsen fort. Det som ligger stilla ritas bara om när det ändras (`StakedOut`), och det som är likadant på många ställen är en form (`InkBatch.Form`), för ett svep lämnar alla hörn på nytt i varje bildruta. En form får sin plats med `DrawSetTransform`: motorn räknar inte med platsen i `DrawMesh` när den avgör vad som är i bild. `python tools/slumpklick.py vag` provar vägar, gärdsgårdar, staket, snårets streck, en strid vid snåret och hus som rivs.

**Avslutet** (`game/Scenes/Farewell.cs`): när trädet är borta stänger motorn av C# och släpper allt som C# har haft, på huvudtråden, medan skräpsamlarens städare gör samma sak på sin egen tråd. Ett autoload väntar in trådarna, hämtar beställda bilder och låter städaren bli klar. Före: 41 av 130 avslut dog efter Gårdsboken på telefonen utan fönster. Efter: 0 av 230.

## 2026-12-31: Det nya i versionen står på webbsidan

Aron: "Jag tänker att en changelog som är dold men går att expandera är bra att ha direkt på hemsidan, så inte mina otekniska syskon blir rädda av att länkas till GitHub."

- **Vad som är nytt fälls ut på sidan,** ur `CHANGELOG.md`, och länken till GitHub är borta. De äldre versionerna ligger hopfällda under den nyaste. Det som inte är utgivet syns inte.
- **Det ligger under filerna att hämta,** så att en lång lista aldrig skjuter undan knapparna.
- Hur det byggs står i `webb/README.md`, och bilden är `docs/granskning/webbsidan/nyheterna.jpg`.

## 2026-12-31: Den som skjuter lyder

Aron, på frågan om slangbellorna ska lyda en order att gå direkt när ingen fiende står intill: "Ja, skytten ska lyda order att gå direkt, alternativt om det ska vara ytterligare en tid ut eller något men kanske onödigt med olika regler?" Alltså den enkla regeln, utan någon extra tid.

- **Den som skjuter går på en gång** när en spelare ger ordern, också med en fiende inom skotthåll. Den skjuter inte på vägen, utan när den är framme vid sin plats (`GameState.GoesAtOnce`). En order att anfalla eller att göra halt gäller i stället så fort den kommer. Förut stod den kvar så länge den hade någon att skjuta på: av 400 slangbellor som fick order att gå gick ingen.
- **Står någon intill är den låst som alla andra,** och då är det Reträtt som gäller. Det är samma sak om någon hinner ifatt på vägen.
- **Hus och stängsel håller inte heller kvar den.** En gärdsgård, en vedtrave eller en hundkoja inom skotthåll får stå, så länge det finns en väg. Vedkatapulten kunde annars bli stående tills veden var slut. Är vägen stängd slår den sig igenom som förut, och när det finns en lucka går den.
- **Någon som arbetar och står intill** låser den bara när ingen fiendesoldat är i sikte, och i sikte är åtta rutor för slangbellorna: så långt bort som den fortsätter att sikta på någon den redan har valt. `IsLocked` och `GoesAtOnce` räknar likadant.
- **Det kostar att gå förbi en fiende.** Den som har fått order att gå skjuter inte på vägen. Tio slangbellor och tio krattor som marscherar förbi lika många har 2,6 slangbellor kvar i snitt, mot 8,6 när de stannade och sköt (mätt i granskningen). Så är ordern Gå: den som vill slåss ger Anfall.
- **Så många av tio slangbellor kommer undan** (order efter 2, 6 och 12 sekunder, 100 strider per tal):

| Tio slangbellor mot … | Order att gå, förut | Order att gå, nu | Reträtt och sedan hem, förut | Reträtt och sedan hem, nu |
| --- | --- | --- | --- | --- |
| tio krattor | 1,3 / 1,3 / 1,3 | 6,9 / 3,8 / 2,9 | 3,5 / 2,5 / 2,0 | 8,6 / 7,2 / 5,3 |
| sex suggor | 0,9 / 0,9 / 0,9 | 4,5 / 4,3 / 3,4 | 1,3 / 0,3 / 0,8 | 7,3 / 5,9 / 4,8 |
| tio suggor | 0 / 0 / 0 | 4,9 / 3,0 / 0,4 | 0,1 / 0 / 0,4 | 7,2 / 3,4 / 0,9 |

- **Var och en av dem som skjuter:** slangbellorna, hönsen och höskrindan följer regeln rakt av. Vedkatapulten når ingen som står närmare än tre rutor och låses därför aldrig av någon: den går, så länge det finns en väg. Algot och Holger lydde redan, också med någon intill. Vedtraven och hundkojan är hus och får inga order.
- **Den som har skjutit slut** är som förut: den slår för hand och är låst när någon står intill, och katapulten går hem efter ved.
- **Bara spelarens order.** Datorn flyttar sina grupper utan kommandon, och de skjuter först, som förut. Dess matcher är desamma. Märket på ordern (`Group.AtOnce`) är nytt i tillståndet, så kontrollsummorna är andra än förut. Regelversionen är kvar på 39, som inte är utgiven. En sparfil från ett tidigare bygge av 0.9.2 går därför inte att ladda. Det gäller bara byggen som ingen har fått.
- **Två småsaker i reträtten,** ur granskningen av den. Backsteg i samma stund som knappen byter från Storma svaldes av spärren vid bytet. Den är till för knappen på skärmen, och tangenten går nu igenom. Och vyn frågar simuleringen om reträtten en gång per tick och grupp (`Locks.RetreatOf`) i stället för i varje bildruta.
- **Raden "Skjuter först. Går sedan." är borta,** och den som går sin väg står som på väg och inte som i strid.
- **Uppdragen vinns som förut,** 30 av 30. Spelplanerna för Fläskkavalleriet kommer, Kaffebrist och Mobilisering skickar grupper mitt i striden, och där går det lite annorlunda: några fler av de egna ger upp i Kaffebrist, och vinsten kommer på samma minut eller strax efter.
- **I bild:** `docs/granskning/dra-sig-ur/skytten_lyder.jpg`, fjorton slangbellor: de skjuter, får order att gå, är på väg, och är framme och skjuter igen. En hade en fiende intill sig och blev kvar.

## 2026-12-31: Slutgranskningen och dagens beslut

Den sista dagen gick sju sessioner igenom spelet var för sig (reglerna och nätet, gränssnittet, rörelserna, husen, texterna, prestandan och helheten), och varje ändring fick en egen granskare som provade den sammanslagen med `main` innan den gick in (`docs/granskning/granskare.md`). Rapporterna ligger i `docs/granskning/slutgranskning/` och helhetens i `docs/granskning/spelupplevelsen.md`. Det som är kvar står i `docs/overlamning.md`.

**Arons beslut den 31 december.**
- Normal förblir förvald svårighet.
- Sixtens och Majors andra meningar är kvar som de är: "De kan vara kvar så."
- Reträtt är en egen order, och en vanlig order att gå är som förut för den som är låst i närstrid.
- Ingen regel om att soldater behåller räfsan: "ändrar ganska mycket".
- Ett litet gäng från början, i stället för vanliga enheter: "Typ deras kompisgäng, och något man kan slå av eller på likt platserna". Det heter Kortgänget på Torpet och Jaktlaget på Storgården och följer valet Platser. Mätt med fyra datorer på Hallonbacken blev fler matcher oavgjorda med gänget, och den styrande sessionen ville därför ha det bara när två gårdar möts. Aron: "Har svårt att se varför det inte skulle funka med fyra mänskliga spelare, och känns lite konstigt att det inte finns där" för att man är fler. Gänget är med i alla matcher med gårdar.
- Skytten lyder en order att gå: "Ja, skytten ska lyda order att gå direkt, alternativt om det ska vara ytterligare en tid ut eller något men kanske onödigt med olika regler?" Den enkla regeln valdes.
- Prestandan på plattan: "om vi kan bygga det utan att det påverkar spelet negativt på något sätt vill jag att vi sätter igång ASAP".

**Kartans upplösning.** Världen kan ritas i 3/4, 2/3 eller hälften av skärmens punkter i sidled och höjdled och förstoras, medan gränssnittet är skarpt (`game/View/WorldSurface.cs`). Full är förvalet på datorn, plattan och telefonen, och då är allt som förut, punkt för punkt. Plattans förval ändras i `Tablet.WorldPoints` när någon har mätt på en riktig platta. Ytan ritar samma duk som skärmen i stället för att världen flyttas in i den: då hör kameran, musen och fingrarna kvar till skärmen.

**Proven under Inställningar** (Prova vad som tynger, och Mätaren) finns bara på platta och telefon och sparas aldrig. Pappret som färdig bild är prövat och inte taget: det gav inget mätbart och tar 10 MB.

**Planerade vägar ligger på en egen yta** (`game/Ui/StakedOut.cs`) och ritas om bara när en ruta ändras. Det som blir längre med vägen ritas i ett svep med `InkBatch`, som ritar motorns egna linjer hörn för hörn (`Stroke`, `Chain`). `python tools/slumpklick.py vag` faller om en väg på 160 rutor ger mer än en fjärdedel av det motorn tål. Före ändringen ritade 80 rutor grus i paus 32 370 ting, och motorn kraschar vid 32 768.

**Mät trängsel i en varm match.** Med 120 bildrutors uppvärmning kostade den dubbelt så mycket som med 1 500, och vinsten av en rättning såg ut som en fjärdedel när den var nästan ingen.

**Striden på slagfälten är tre, fyra minuter lång.** Alla har tre gånger så mycket humör och skott som i en vanlig match (`data/slagfalt.json`). Mer humör valdes framför svagare slag, för då slår och rör sig alla som de brukar. På lätt börjar datorns soldater med 63 procent av humöret. Det är dag hela slaget, och vädret går som vanligt. Talen ingår bara i slagfältens kontrollsumma, så andra matcher, repriser och sparfiler är desamma. Stormningens slag räknas upp lika mycket, så att förbanden är värda ungefär lika mycket mot varandra som hemma. Svår stormar en fiende som redan slåss eller själv kommer i språng, och står en halv minut längre när fienden är nära från början. Arméer i söder ställer upp som en spegelbild av dem i norr.

**Allt som rör sig, slutgranskat.** Fyra fel är rättade, och det som står kvar syns bara om man letar: `docs/granskning/slutgranskning/rorelser.md`. Kafferepets sjätte plats får sin pall av vyn (`BuildingView.Stool`), så husets bild behövde inte ritas om. Ett arbetsställe som har något i vägen anger en punkt att gå om (`Bench.Around`).

**Texterna.** Lanthandeln och Lillstugan behåller stor bokstav också i text som koden sätter ihop. Skriv "gäss och höns", inte "djuren", om det som bara gäller enheter utan folk.

**Gränssnittet.** På plattan rullar Välj alla och Fälla med armélistan när en grupp är vald, som på telefonen.

**Handboken byggs om en gång, sist.** När många grenar bygger om `docs/handbok/` samma dag krockar de i html och pdf varje gång en går in. Grenarna tar då mains filer, och den som slår ihop bygger om häftet när allt är inne.

## 2026-12-31: Reträtt

Arons bror hade svårt att styra trupperna. Mätt: tio krattor mot tio krattor som får order att gå därifrån efter två, sex och tolv sekunder får undan 3, 1 och 1. Det var så det var tänkt: under Strid, Sammanstötning, säger designdokumentet att en grupp inte kan dras tillbaka när den låst sig. Det första försöket ändrade den regeln, så att en vanlig order att gå fick loss dem. Det valdes bort för Arons idé:

"Angående regeln, skulle man kunna tänka sig en ny knapp med "reträtt" eller "bakåt", som gör att alla springer "bakåt" från fienden likt en omvänd charge, för att den gruppera sig igen? Då drar man sig ur striden så gott det går, kanske hamnar lite huller om buller för att några springer snett etc, men får möjlighet att dra sig ur en situation där man är "sax mot sten" för att kanske kunna omgruppera, få fram annat förband etc. Risken är ju att man blir jagad och huggen i ryggen i ännu mer utspridd formaigon och åker på ännu mer stryk"

- **En egen order,** `RetreatGroup`. Alla vänder ryggen till, springer tio rutor rakt bort från fienden, var och en för sig, och ställer upp sig igen med ansiktet mot den. Farten är stormningens, i högst sex sekunder. Är det vatten eller en gärdsgård bakom dem springer de snett bakåt, och går inte det heller är knappen blek. Hållet räknas ut en gång, när ordern ges. Koden ligger i `sim/Military/GameState.Retreat.cs` och siffrorna i `rules.retreat` i `data/units.json`.
- **Det kostar.** Det tar en halv sekund att vända sig om, och slagen i ryggen är dubbla. Den som träffas stannar och slåss vidare. Den som är snabbare hinner ifatt. Efteråt är de andfådda i åtta sekunder som efter en stormning, och gruppen vilar i fyrtio innan den kan göra om det, också om man delar den eller slår ihop den.
- **En vanlig order att gå är som förut.** Meningen i designdokumentet gäller, och har fått ett tillägg om reträtten.
- **Så många av tio kommer undan** (order efter 2, 6 och 12 sekunder, 100 strider per tal; med reträtten får de sedan order att gå hem när de har ställt upp sig):

| Tio … mot … | Order att gå | Reträtt |
| --- | --- | --- |
| krattor mot tio krattor | 3,0 / 1,3 / 1,4 | 6,6 / 5,0 / 4,9 |
| högafflar mot tio högafflar | 3,9 / 3,0 / 2,8 | 7,6 / 7,2 / 6,8 |
| krattor mot tio högafflar | 3,5 / 0 / 0 | 8,9 / 7,6 / 6,9 |
| krattor mot sex suggor | 2,9 / 0,1 / 0 | 5,6 / 4,9 / 4,3 |
| krattor mot tio suggor | 2,4 / 0 / 0 | 4,0 / 3,4 / 2,2 |
| högafflar mot tio krattor (de vinner om de står kvar) | 9,9 / 10 / 10 | 9,0 / 9,4 / 9,6 |
| slangbellor mot tio krattor | 1,3 / 1,3 / 1,3 | 3,5 / 2,5 / 2,0 |
| slangbellor mot sex suggor | 0,9 / 0,9 / 0,9 | 1,3 / 0,3 / 0,8 |
| slangbellor mot tio suggor | 0 / 0 / 0 | 0,1 / 0 / 0,4 |

- **Den som skjuter gör också reträtt,** så fort en fiende är inom skotthåll och inte först när någon står intill. Den slutar skjuta, vänder och springer på samma villkor som de andra. Slangbellornas rader i tabellen är mätta innan de lydde en vanlig order att gå (se Den som skjuter lyder ovanför): då stannade de på hemvägen och sköt igen.
- **Det går inte att trycka fel i bytet.** När knappen byter mellan Storma och Reträtt är den nya dämpad i en halv sekund och tar inte emot något, med mus eller finger (`OrderSwap` i `game/Ui/GroupOrders.cs`). Den som väljer en annan grupp får dess knapp direkt, och tangenterna är olika: Y gör aldrig reträtt och Backsteg stormar aldrig.
- **Hos den som skjuter ligger Reträtt framme jämt,** och hos traktorn och de andra som aldrig stormar, grå när ingen är nära nog. Annars hade knapparna vid tummen flyttat sig varje gång en fiende kom eller gick.
- **Är gruppen låst går det att göra reträtt.** Vem som är låst avgörs på ett enda ställe (`GameState.IsLocked`). Knappen, raden om gruppen, ordet över den och krysset på kartan frågar alla där. En arbetare intill låser också, om ingen soldat är i sikte, och då finns Reträtt också där. Ett test ställer varje slags förband framför soldater och arbetare på alla avstånd och ser att den som sägs vara låst står kvar och att alla andra går. Vilan, rasten och kyrktiden gäller som förut.
- **Reträtten räddar ingen ensam.** Fienden kommer efter, och den som bara står kvar där de ställde upp sig förlorar striden som förut. Den ger några sekunder till att skicka fram någon annan eller gå vidare.
- **Avståndet och tiden är provade.** Med nio rutor och fem sekunder kom 5,8 / 4,3 / 4,1 krattor undan från tio andra. Med tolv rutor och sju sekunder hann inte ens suggorna ifatt: 6,0 / 6,0 / 5,0 av tio kom undan.
- **Knappen** ligger på Stormas plats så länge gruppen är låst (`GameState.IsLocked`), i arméfliken och vid tummen, så inget flyttar sig. Är flera grupper valda, och någon som inte har låst sig kan storma, ligger Storma kvar. En grupp där bara de främsta slogs kunde förut storma med resten; det går inte längre från knappen. Tangenten är Backsteg, för alla bokstäver är tagna. Den står i rutan och inte på knappen, för ordet ryms inte i hörnet. Rutan säger hur länge gruppen vilar. Algot, Holger, kaffedrängen och det som sitter i vedtraven och hundkojan har den inte.
- **Det går inte** under kafferasten, i kyrktiden eller med ett fordon utan bensin. Gässen och hönsen går inte i kyrkan och slåss vidare då, så de kan göra reträtt också på söndag förmiddag.
- **Datorn använder den inte,** så dess matcher är desamma som förut. Det gick att se i det första försöket vad det annars gör: med regeln också för datorn avgjorde snåret 36,5 procent av matcherna på grannarna i stället för 50.
- **Kommandot är nytt** i repriser, sparfiler och nätet (nummer 32). Regelversionen är kvar på 39, som inte är utgiven, och nätets protokoll på 10: olika regler säger redan nej till varandra i lobbyn.
- **I bild:** `docs/granskning/dra-sig-ur/retratten.jpg`, tio krattor mot tio: när ordern ges, två och fem sekunder senare. En blev kvar.

## 2026-12-31: Slagfälten vägda om

Den styrande sessionen mätte dator mot dator efter att Slagfältet hade kommit in: med två arméer på Stora slaget vann Torpet 67 av 100, och på Slagfältet vann en svår dator bara 35 av 100 mot en normal. Min mätning i det förra steget hade bara provat Stora slaget med fyra arméer och aldrig nivåerna mot varandra.

- **Felet var att storma.** I en stor strid löser den som stormar upp sina led och blir andfådd. Lätt stormade aldrig, och slog därför normal 60 gånger av 100. Hur det går till att storma är oförändrat, för det delas med vanliga matcher.
- **Svår** stormar inte på ett slagfält. Är det långt till fienden stannar den på vägen, ordnar leden och går sedan till anfall med alla på en gång. Den vinner nu 66 av 100 mot normal på Slagfältet och 60 på Stora slaget (200 slag var, ±7).
- **Lätt** ger nya order en gång i minuten i stället för varje sekund. Normal vinner 57 och 55 av 100 mot lätt. Att låta några grupper komma efter gjorde lätt svagare, men gav ett av lägren åtta slag av tio.
- **Normal** är oförändrad, och väntetiderna likaså.
- **Stora slaget:** Storgården har en slangbellepojke och en cyklist till, 66 i stället för 64, och Torpet är kvar på 68. Med två arméer vinner Torpet 50 av 100 på normal (1 200 slag, ±3), med fyra 45 (1 020 slag, ±3). På svår med fyra vinner Torpet 40 (240 slag, ±6). Slagfältets arméer är orörda: 50 av 100 på normal (800 slag).
- **Regelversionen är kvar på 39,** för den är inte utgiven. Kontrollsummorna på slagfälten är nya, i vanliga matcher är de desamma.

## 2026-12-31: Trupperna från tangentbordet

Arons bror har spelat 0.9.1 på en dator. Arons sammanfattning: "det negativa jag snappat upp är typ att det är svårt att på en överblick av allt som händer överallt, och att det är lite svårt att styra och kontrollera trupperna". Bara vy: `sim/` och `net/` är orörda. Koden ligger i `game/Ui/GroupKeys.cs`.

- **Ctrl och 1–9 sparar de valda grupperna,** siffran väljer dem och en gång till visar dem, och skift lägger till. Siffran står vid gruppens bild i arméfliken och vid flaggan på kartan. Det sparade finns bara i vyn och följer inte med i sparfilen.
- **1 och 2 blev F,** som växlar mellan vanlig och dubbel fart. Farten låg på siffrorna. Plus och minus var tänkta, men de zoomar redan och gör det som förut. I en repris finns inga grupper att välja, så där är 1–4 farten som förut, och F gör detsamma som i en match. Rådgivarens mening om Tvåan säger nu F (`data/radgivare.json`).
- **Tab** går till nästa grupp i arméflikens ordning och skift och Tab till den förra. Kameran följer med.
- **R** visar det som är inringat på minikartan, ett ställe per tryck: först det man inte har sett. Det valda är valt ändå, så ett högerklick skickar dit dem.
- **Var sin plats också där det är trångt.** Flera grupper på ett klick har länge ställt sig bredvid varandra (`sim/Military/Lineup.cs`), men den vars plats var ett träd, ett hus eller vatten fick rutan man klickade på, och där stod det redan någon. Med fem grupper blev det en hög vid 17 procent av alla klick på Grannarna innan någon har byggt, och på gården står det hus i vägen också. Nu tar den närmaste lediga ruta som man kommer till, utan att gå förbi dem bredvid (`game/Ui/StandingRoom.cs`). Det räknas ut där klicket blir order, så en ensam grupp, datorn och reglerna är som förut.
- **Ett kryss där var och en ska stå** så länge gruppen är vald och på väg, och ett rött hos den som anfalls. Svaret på en order var ett enda kryss i en dryg sekund, lika stort på marken hur långt ifrån man än tittade: på slagfältens avstånd var det 13 punkter brett. Nu blir det aldrig mindre på skärmen än i den närhet en match börjar i (`MapOverlay.DrawGoals`).
- **Hungern syns innan det är för sent.** Gränsen är den som raden om gruppen redan hade, 35 procent av humöret (`GroupStatus.IsTired`). I listan såg en utsvulten grupp ut som en som satt och åt, samma skål, så nu ligger den på en lapp med röd kant som skylten på kartan. Uteblivet kaffe gick före hungern i en minut eller mer, mitt i den stund då gruppen borde matas. I strid går det inte att mata, och då är skylten en varning. En order att anfalla får muttret till svar (rösten fanns) och ett ord över gruppen, en gång per order. Inget hindras, och bara egna grupper räknas.
- **Efter Dela har båda halvorna siffran.** Och Anfall eller Gå som väntar på ett klick släpps när man väljer en annan grupp, också med musen. Med ett finger är det som förut, för där är trycket på kartan själva ordern.
- **Gruppens order har var sin tangent:** T anfall, Y storma, U gå, N halt, J och K vänder, O och P rader, L dela, I slå ihop, M mata. Den gör precis det knappen gör.
- **Bokstaven står på knappen,** i övre vänstra hörnet (`IconButton.KeyName`), för Aron frågade hur man ska lära sig dem. Förut stod den bara i rutan när man pekade och i Gårdsboken. Den finns på orderna, Mata, gubbens knappar, flikarna och dubbel fart. Den är i bläck och inte röd som gruppens siffra, för mössorna på Fler rader och Dela är röda i just det hörnet. Plattan och telefonen har inga tangenter att visa och är lika punkt för punkt.
- **Låst i närstrid syns** (`game/Ui/Locks.cs`). Mätt i simuleringen: av räfsor och högafflar som fick order att gå stod alla 886 som hade en fiende intill sig kvar, och 310 av de 314 andra gick. En arbetare intill låser också, när ingen soldat är i sikte, men vedkatapulten når ingen som står så nära och går. Därför räknas det per soldat, och raden säger Låsta i närstrid eller En del är låsta i närstrid. Får gruppen order att gå muttrar den och ordet står över den, högst en gång var tredje sekund, för den som klickar runt i en strid ska inte få det för varje klick. Krysset kommer inte när alla är låsta, och är öppet i mitten när bara en del går.
- **Logen från arméfliken** (`Hud.OpenLodge`, tangenten F6). En session som spelade en hel match fick lämna hallonsnåret varje gång den skulle beställa folk. Knappen öppnar logens sida utan att kameran flyttar sig, och när sidan stängs är samma grupper valda. Den öppnar den loge där en ny beställning kan bli av först (`LodgeChoice`): med det som är inne, sedan med det som är på väg dit. Är det lika avgör rekryterna som är över när kön har fått sina, och sist kortast kö. Den finns inte utan en färdig loge och inte i en repris. På datorn ligger den bredvid fällan, och i ett lågt fönster med en grupp vald rullar den med listan som fällan gör. Med fingrarna står den först på Sixtens eller Majors rad, där platsen var tom. Alla bokstäver var upptagna, så det blev F6, bredvid flikarnas tangenter.
- **Lappen Paus säger att man kan ge order under tiden.** Den står under berättarens rad så länge den syns, som på telefonen, för annars täcktes den. Det gäller mot datorn och i uppdragen, där orderna ligger i kö tills spelet går igen (`LocalMatch`). Får båda meningarna inte plats blir det två rader, och är det trångt ändå står bara hur man fortsätter. Mot andra är lappen en annan (`NetSign`), och den är oförändrad.
- **Flikarna på datorn har ord,** som Aron valde den 31 december ("Ja, kör nedersta raden med orden under flikarna", `docs/granskning/truppstyrning/flikarna.jpg`). Bilderna är 28 i stället för 38 och ordet står en enhet högre, så att orden är fria i alla gränssnittets storlekar, och ringen som pekar ut en flik går runt hela knappen med ordet inuti. Plattan har samma mått; telefonen hade redan orden.

## 2026-12-30: Slagfältet, regelversion 39

Aron, den 28 december: "en bana utan stad där man bara möts för stor strid till sista man. Två till fyra stora arméer med blandade enheter prydligt uppställda en bra bit ifrån varandra så att man själv har tid att ställa upp och arrangera så som man vill, innan striden börjar." Reglerna står i `sim/Battlefield/README.md`, och bilderna ligger i `docs/granskning/slagfaltet/`.

- **Kartan säger att det är ett slagfält,** inget nytt val. Två kartor: Slagfältet för två arméer och Stora slaget för fyra. De står sist bland kartorna i Nytt spel och i lobbyn. Arméerna står i kartans fil. Valen Start, Så vinner man och Platser gäller inte där, och då står det i stället hur man vinner. Sikt gäller som vanligt.
- **Arméerna:** på Slagfältet har Torpet 91 och Storgården 99, på Stora slaget 68 och 64 (66 sedan den 31 december). Räfsor, högafflar, slangbellor och gäss har båda. Torpet har dessutom höns, två vedkatapulter, Rosa och Ångpiskan, och Storgården fläskkavalleri, cyklister, höskrindan och traktorn. De är olika många men lika starka: dator mot dator på normal vinner Torpet 52 av 100 på båda kartorna (240 och 180 slag), och startplatserna 49 till 51 och 22 till 28. Två mot två på Stora slaget blev 48 mot 52 (240 slag). På svår vinner Torpet 53 och 54, på lätt 41 och 48. Inget slag har blivit oavgjort. Ett slag tar fem till sju minuter.
- **Sista man:** en armé är ute när den inte har någon kvar som slåss, också djur, maskiner och gubben räknas. Lag vinner tillsammans. Tar de sista slut i samma ögonblick lottas segern, så inget slag blir oavgjort.
- **Den som ger upp går av planen,** till kanten där armén kom in, och försvinner där.
- **Hungern och kafferasterna är avstängda,** hellre än kaffedrängar med brickor. Då finns det inget att sköta utom striden, och humöret säger bara hur det går för gruppen. Bensinen räcker hela slaget.
- **Algot och Holger är med,** för de är lägrens ansikten och har något eget att göra. De har sina skott och slår sedan med käppen. Vedmangeln och termosen kostar varor och går att göra en gång, skolklockan och visselpipan som vanligt. Hem finns inte.
- **Ingen kan hämta fler skott.** Slangbellorna slår för hand när de har skjutit slut, och en vedkatapult utan ved går av planen.
- **Sixten och Major är inte med.** De springer mellan gårdar.
- **Datorn står still i ungefär fyra, tre eller två minuter** (lätt, normal, svår), och går till anfall direkt om någon kommer inom fjorton rutor. Sedan slutar den inte förrän det är avgjort. Den ordnar inte om sina led: de står redan som de ska. (Ändrat den 31 december: svår gör det på vägen.)
- **I spelet:** bara arméfliken, utan flikrad på datorn. Överst står hur många som är kvar på varje sida, och med Bara det man ser bara de egna. H visar armén. Rådgivaren är inte med, för alla hans råd handlar om en gård. Berättaren säger till när den andra armén bryter upp. Slutscenen och dagboken har egna rader, och Statistik finns inte, för den handlar om husen.
- **Regelversion 39.** Vanliga matcher ger samma summor som förut. Nätets protokoll är oförändrat (10): olika regler säger redan nej till varandra i lobbyn.

## 2026-12-30: Det nya trädet i filmen (F8)

Kafferepets träd ritades om den 29 december (#260), och i filmen om spelet syntes den gamla stammen nära i ett klipp.

- **Bara `bordet` är omspelad,** 18,8 till 22,3 sekunder, med samma kamera och längd. Trädets stam är det enda som skiljer: bordet är dukat som förut.
- **Resten är förra filmen, orörd.** Biten 11,6 till 28,3 sekunder (mellan två nyckelbilder) är packad på nytt och inlagd i den gamla filen. Alla andra bildrutor och hela ljudet är desamma.
- **Trädet skymtar litet** i `torpet` och `omstallningen`. Där syns inga skarvar, så de är kvar. De korta filmerna och journalfilmen visar det inte nära.

## 2026-12-30: Putsat i arméfliken och kring Sixten

Bara gränssnitt och vy. I bild, före och efter: `docs/granskning/skicka/datorn2.jpg` och `telefonen2.jpg`.

- **Sixtens och Majors rad ligger utanför det som rullar,** så den syns också när en grupp är vald och listan har rullat till den. Det gäller mus och fingrar.
- **Den soldat man klickar på ligger i listan** också på datorn, som den redan gjorde med fingrar. Orderknapparna ligger då på samma ställe som när bara gruppen är vald.
- **Två rader är kortare,** så att sekunderna får plats: "Under stugan. Kommer fram om …" och "Låtsas sova. Är i tjänst igen om …".
- **Ringen kring den valda Sixten** ligger under tassarna också när han är uppe på veden eller på bordet. Förut låg den kvar på marken nedanför. På marken ritas den som förut (`Mascot.ShowRing`).

## 2026-12-29: Rösten hör till slaget

Aron, efter att ha spelat på telefonen: rösterna på bärarna och de andra är "väldigt låg[a] och lite tråkiga och enformiga", småfolket borde ha en ljusare röst, och på Storgården borde kvinnor och män låta olika. Enheter av samma typ ska däremot låta lika, "så att man lär [sig] höra vilken enhet man klickar på". Bara ljud och vy: `sim/`, `net/` och `data/` är orörda. Det ersätter det som står om vem som har vilken röst i avsnittet om F40.

**Varför det lät lågt och lika:** Torpet hade tre röster, alla tre män kring 110 Hz, och vem som fick vilken gick efter personens nummer. Bärare, hantlangare, yrken och soldater delade alltså på samma tre, och tonen skilde som mest drygt ett halvt tonsteg mellan två som delade. Storgårdens två män var en och samma man i två storlekar.

- **Varje slag har sin röst,** och den är likadan för alla av slaget. Slaget känns igen på sättet det låter, som är detsamma på båda gårdarna, och på vem som gör det: på Torpet en pyssling med liten kropp, på Storgården en vuxen.
- **Egen röst:** bäraren (två toner), hantlangaren (trallar), rekryten (kort och ivrig), Räfsbrigaden, Högaffelgardet (mörkast och långsammast), Slangbellepojkarna (ljusast, fnissar), kaffedrängen och kaffepigan, vedkatapulten och den som sitter i vedtraven, traktorn och Ångpiskan (brummar), Cykelkåren (visslar), Algot och Holger.
- **De andra yrkena delar på tre röster per gård:** de grova (skogshuggaren, vedhuggaren, stenröjaren, slaktaren, smeden, garvaren, bryggaren, fiskaren, skrotsamlaren, grisskötaren och maskinisten), de lätta, och kvinnorna.
- **Kvinna och man** går efter bilden. De yrken som har en kvinna på bilden på Storgården (hönsvakterskan, ladugårdspigan, kokerskan, stickerskan och bärplockaren) har kvinnornas röst på båda gårdarna. På Torpet är det en pyssling i kjol och förkläde. Bärarna är ritade på ett enda sätt på var gård och har därför en röst.
- **Tonen,** ungefär och i hertz, Torpet och Storgården: bäraren 245 och 175, hantlangaren 260 och 200, kvinnorna 325 och 245, de lätta 200 och 175, de grova 160 och 135, Räfsbrigaden 140 och 120, Högaffelgardet 90 och 85. Algot och Holger ligger kvar på sina 110 och 105.
- **Variationen finns i det som sägs, inte i rösten:** fyra eller fem läten när man klickar, två till fem för de andra svaren, och högst två procent upp eller ner i ton varje gång.
- **Hur starkt och hur ofta de låter är som förut.** Djuren svarar som djur, som förut.
- **Inga nya inspelningar.** Det är samma sju personer ur MoTT. `art/ljud/tone.py` flyttar tonen och kroppens klang var för sig, så att en röst kan bli ljusare utan att låta som ett band som går för fort.
- **Vad det kostar:** 293 filer i stället för 104. De skrivs i halva takten, så i repot blir det 10,5 MB i stället för 8,4.

## 2026-12-29: Tyst när spelet inte är framme (Android)

Aron: "när jag startar appen ... och ångrat mig och direkt gått bakåt/bytt app så har ett fågelkvitter fastnat, trots att jag är i annan app, och går jag tillbaka till appen var den nog bara svart och spelade fågelkvitter."

- **Två hål i motorn,** inte i spelet: beskedet att spelet har lämnats kastas innan något är ritat, och en yta som försvann och kom tillbaka under samma långa bildruta märks aldrig. Hur, och vad som är kvar: [surfplatta.md](surfplatta.md#den-som-lämnar-spelet-medan-det-startar).
- **Spelet hjälper motorn** (`game/Scenes/Foreground.cs`) i stället för att vi bygger om den. Bara på Android: på en dator läggs noden aldrig till, och ett fönster som tappar fokus låter som förut.
- **Provet visar först felen.** `surfplatta_prov.py starten --bada` startar spelet utan hjälpen också, så att det syns att provet hittar dem.

## 2026-12-29: Sixten och Major i arméfliken, och Skicka vid porträttet

Aron: "En sista grej ... det är Sixtens styrning. Han finns ju inte under armé, kanske med all rätt då han är en mer fri varelse, men den där lilla tassikonen, är den verkligen logisk, sammanhängande och intuitiv? Känns ju som att om vi ska ändra något med den är det nu." I bild: `docs/granskning/skicka/`.

- **Skicka:** med fingrar ligger tassen fast ovanför porträttet, med ordet Skicka under, vare sig rådet är framme eller inte. Den ligger kvar också när en grupp är vald, för orderna ligger till vänster om porträttet. Ett tryck till släpper honom. Den är borta bara medan ett hus ska ställas ut, och blek när han har dragit sig tillbaka.
- **Raden i arméfliken:** Sixten eller Major står först i listan, med det han gör just nu. Ett klick väljer honom och visar honom på kartan. Välj alla tar inte med honom.
- **Fler order** står det på den valda gruppens porträtt vid tummen på telefonen. Där stod Armé, och Aron undrade om det betydde att kaffepysslingen går med kaffe till armén.
- **Porträttet i hörnet** är som förut: på telefonen läser man rådet där, och på datorn väljer klicket honom.

## 2026-12-29: Hela gården

Aron ville ha både den lilla listan och den stora statistiksidan. Listan Hus som står still är som den var, och bredvid den ligger knappen Hela gården. I bild: `docs/granskning/statistiken/`.

- **Husen:** alla egna hus som gör varor, det som har arbetat minst först. Tiden delas i arbetar, väntar på varor, har fullt, utan arbetare, och äter eller vilar. Den som är ute och hämtar arbetar, och det gör huset också medan en gröda växer. Har gården nog av det huset gör räknas det som fullt. Söndagen och en handel där ingen har valt ett byte räknas inte alls. Ett klick visar huset på kartan. Vedtraven och hundkojan är inte med, för de gör inga varor.
- **Varorna:** gjort eller fått, gått åt och det som ligger i förråden. Det som gått åt räknas fram: det som fanns, plus det som gjordes, minus det som finns kvar. Bärs en vara till ett bygge har den gått åt. Följer varor med ett hus som grannen tar har de inte det.
- **Slut, Slut om 4 min, Fullt i sågboden, Nog i förråden.** Tiden tills en vara är slut räknas på de senaste tio minuterna. Fullt i sågboden står det när huset har haft fullt av varan i en tredjedel av tiden fast det finns plats i förråden: då fattas det oftast bärare. Nog i förråden står det när bodarna har så mycket som de tar emot av just den varan (högst 25 var): då står huset med fullt utan att något är fel. Är förråden själva fulla står det inte på varje rad. Först stod det Får inte plats på nästan varje rad, och Aron undrade vad det betydde.
- **En rad överst på alla tre flikarna** säger om det beror på förråden eller bärarna när husen har fullt (Aron: "då förstår man ju om det står still pga fullt förråd eller pga att bärare inte hinner hämta"). Är förråden fulla: bygg en bod till. Har de plats men färre än en av tio bärare i snitt är ledig: utbilda fler. Annars står det bara hur mycket som ligger i förråden, så raden finns alltid och bladet ligger still.
- **Kurvorna:** folk, soldater, mat, kaffe, timmer, brädor, ved och verktyg, var och en med sin egen skala. På en gård som kan rosta surrogat heter kaffets kurva Kaffe och surrogat och räknar båda, för där dricker de båda. Annars räknar den bara kaffe. Kurvan slutar alltid på samma tal som tabellen (rättat 30 december).
- **Matchen står still medan bladet är framme**, som med Gårdsboken. Mot andra går den vidare, och talen följer med.
- **Räkningen är gränssnittets** (`game/Ui/Bottlenecks.cs`, `game/Ui/FarmBooks.cs`), en gång i sekunden. Den börjar tom i en ny match och efter en laddning. Bara det egna räknas, också med Allt syns.
- **Efter matchen** (Aron: "kan ju vara intressant att kolla in efter matchen i lugn och ro") står knappen Statistik bredvid Dagboken på slutscenen, och på sidan efter ett uppdrag. Där säger namnet Hela gården inget, för då är det matchen man vill se, så bladet heter Statistik också i rubriken. Bladet öppnas då på hela matchen, husen som blev tagna är med, och raderna ger inga råd och går inte att klicka på. Räkningen stannar när det är avgjort eller man är ute, också mot andra, där matchen annars går vidare bakom. Krysset och Escape går tillbaka till slutscenen.

## 2026-12-28: Mata går att ångra, regelversion 38

Aron: "Om man trycker mata, borde man inte kunna klicka ut den för att avbryta/ångra matningen? (Bärare vänder hem med maten igen eller går till annan som begärt matning)."

- **Knappen Mata är vald så länge matningen går att ångra,** och ett tryck till ångrar den för de valda grupperna. På datorn säger rutan vid knappen det. Med fingrarna står det Ångra på knappen. I paus gäller det sista trycket.
- **Den som skickades till kafferepet** går tillbaka till sin plats, också den som står i kö vid bordet. En trött soldat går hela vägen tillbaka innan hungern får bestämma igen, annars skulle den som är nästan framme vända om på stället. Den som redan äter äter klart, och den som gick för att den själv var hungrig går vidare.
- **Kaffedrängen** går till någon annan som har bett om mat, och annars hem till sin plats med brickan. Soldater som är riktigt trötta och står nära bjuder han som förut, utan att någon har bett om det.
- **I reglerna:** kommandot `CancelFeeding` (31) och `Person.MealTrip`, regelversion 38. Nätets protokoll är oförändrat (10), för olika regler säger redan nej till varandra i lobbyn. Datorspelaren använder inte kommandot, och en match utan det ger samma summor som förut.

## 2026-12-28: Armén på datorn

Samma genomgång som på telefonen, med mus och tangenter. I bild: `docs/granskning/armen/datorn2.jpg`.

- **Dubbelklick i listan** visar gruppen på kartan, som porträttet högst upp gör. När en grupp valdes bytte sidan innehåll under musen, och det andra klicket tog en orderknapp. Nu når det aldrig knappen.
- **Knappar som gruppen aldrig har nytta av** är borta också på datorn: antal rader, Dela och Slå ihop för traktorn och vedkatapulten. Där Storma skulle ha legat är det tomt för den som aldrig stormar, så att de andra knapparna ligger på samma ställe för alla.
- **Kaffedrängen** får ingen anfallsorder när han är vald ihop med soldater. Han står kvar, och är han vald ensam går han till platsen. Soldaterna anfaller som förut. Detsamma gäller med fingrar.
- **Listan ligger still när man kryssar i flera.** Orderna till de valda visas när skift släpps, och med fingrar med knappen Fler order. Anfall, Storma, Halt och Släpp ligger vid tummen hela tiden.
- **En lagkamrat som datorn spelar** heter Lagkamraten och inte Grannen. En order till lagkamratens grupp eller hus betyder gå dit.

## 2026-12-28: Armén på telefonen

Aron har spelat på telefonen och undrade varför någon bor i bagarstugan, varför fällan ligger på två ställen, varför Algot har antal och rader, hur man ska veta att arméfliken finns, och var en grupp är. Det här gäller:

- **Raden Bor** är borta från personens sida. Reglerna räknar bara sängar, så den gissade (`PersonTexts.Home` finns inte längre). Husets sida har aldrig sagt vem som bor där.
- **Fällan** ligger bara längst ner i arméfliken, vad som än är valt. I ett lågt fönster, som på telefonen, rullar den med listan när en grupp är vald.
- **Algot, Holger och kaffedrängen** har bara de order de har nytta av: Gå och Halt, för gubben också Anfall på datorn. Att vända på en ensam gör ingen skillnad i striden, och kaffedrängen vänder sig inte alls. Är kaffedrängarna flera går de att dela och slå ihop. Gubben har ingen Mata, för husbonden äter hemma.
- **Med fingrarna** ligger bara det som den valda kan ta emot: ingen Storma för dem som aldrig stormar, ingen Anfall för kaffedrängen, inga rader för traktorn och vedkatapulten. Hem och egenskaperna ligger vid tummen och inte i fliken också.
- **Porträttet** är vägen dit. Vid tummen på telefonen öppnar det arméfliken, som ett dubbeltryck på gruppen, och i fliken visar det gruppen på kartan. Lådan ligger kvar då.
- Stegen `trupp` och `valda` i `--klicka` ställer upp en armé att prova med (`game/Scenes/ArmyTrial.cs`).

## 2026-12-28: Så vinner man och Bara det man ser är egna delar i boken

Aron: "Borde inte gårdsboken innehålla en specifik del om hur spelet vinns, som beskriver de två sätten?" Det gäller både Gårdsboken och häftet. I bild: `docs/granskning/gardsboken/`.

- **Så vinner man** (id `vinna`) står direkt efter råden, före tangenterna. Där står allt om snåret: minuterna och burkarna räknas var för sig, klockan börjar vid den första burken, varje gård har sin egen, och den går bakåt i halv fart när grannen är ensam där. Krigets regler har humöret, arbetet och kafferasten kvar. I häftet står de på samma sida som berättelsen. `--bok=snaret` slår upp Så vinner man.
- **Bara det man ser** (id `sikten`) står bredvid Platserna, för båda är val man gör när matchen startas. I häftet ligger den efter kartorna, där den fick plats.
- **Hur många matcher datorn har spelat står inte i boken längre.** Mätningen med platser på regelversion 36, 100 matcher per karta och svårighet: nybörjaren vann på normal och lätt 94 och 97 på Grannarna, 72 och 94 på Slätten, 63 och 88 på Skogstjärnen och 86 och 95 på Myrbäcken. En svår dator vann 82 procent mot en normal, och en normal 80 procent mot en lätt (200 matcher på Grannarna).

## 2026-12-28: Hem-knappen, och gubben som vilar syns

Aron på telefonen: "Borde det inte finnas en 'gå hem och ladda om' knapp då? Och sen tappade jag bort honom, dog han permanent? Eller var han bara o vilade?"

- **Hem** ligger sist bland gubbens knappar, på datorn också på V. Den ger samma order som ett högerklick på stugans dörr, bara till honom. På knappen står Hem, Ladda om (skotten är slut), Fyll på (termosen är tom), eller Hemma och Laddar när han är där.
- **Vilan:** den som ger upp lämnar sin grupp, och därför försvann han ur arméfliken. Nu står han kvar överst: "Går hem" och sedan "Vilar, 2 min kvar". Ett tryck på raden visar stugan med en skylt vid dörren.
- Med platser på kartan är knapparna fyra i rad på datorn, och därför smalare. Reglerna är orörda. Koden är `game/Ui/HeroHome.cs`, och stegen `gubben` i `--klicka` provar den.

## 2026-12-28: Hus som står still

Aron: "hade man kunnat tänka sig någon slags statistiksida? ... Som visar hur mycket arbetare inte kan arbeta pga brist på in eller fullt på ut, flaskhalsar osv". Det blev den lilla varianten: de högst fem egna hus som har stått still mest de senaste tio minuterna, med orsaken och hur länge. I bild: `docs/granskning/flaskhalsar/`.

- **Listan öppnas överst i förrådsfliken.** Talet på knappen är hur många av husen på listan som står still just nu. Ett klick på en rad visar huset på kartan och väljer det, och listan ligger kvar när huset stängs.
- **Orsaken är husets egen.** Husets sida och listan frågar samma kod (`game/Ui/Idleness.cs`). Det som har gått över står i dåtid: "väntade på mjöl".
- **Det här räknas inte:** den som är ute, äter eller vilar, ett bygge, en gröda som växer, det gården har nog av, en vara som sparas åt andra hus, stängt på söndagen och ett byte som ingen har valt. Kortare än en minut är vanlig väntan mellan två lass.
- **Räkningen är gränssnittets** (`game/Ui/Bottlenecks.cs`) och rör inte reglerna. Den börjar om när en match laddas.

## 2026-12-28: Vedtraven är utkik bara när den är bemannad (F50), regelversion 37

Aron, som spelar på telefonen: "vedtraven borde inte se långt om den är obemannad?" Så är det nu, i matcher med Bara det man ser. I bild: `docs/granskning/sikten/utkiken.jpg`.

- **Med vedkastaren på plats ser den fjorton rutor, annars åtta** som alla andra hus. Den som är på väg dit, äter eller vilar hemma ser inget därifrån, fast platsen är vedkastarens. Om det finns ved spelar ingen roll. `GameState.SightOf` svarar på hur långt ett hus ser just nu.
- **Rådet säger båda sakerna på en gång:** ställ en vedtrave vid landsvägen, halvvägs till grannen, och utbilda en vedkastare. Det gäller tills båda är gjorda. Rådgivaren och fliken Folk säger också till när en färdig vedtrave saknar vedkastare, som för andra hus.
- **Ringen på marken och minikartan syns när vedkastaren är där,** och då står det *Vedkastaren håller utkik* vid huset. Är den tom står det *Ingen vedkastare* i rött. När man ställer ut den visar ringen hur långt den kommer att se, och raden säger att det krävs en vedkastare.

**Varslet kommer lika tidigt som förut.** Den låtsade nybörjaren gör som rådet säger och möter datorn på normal med Bara det man ser, i samma matcher före och efter. Grannen kom till gården i drygt en tredjedel av dem på Grannarna, och det är de som räknas i raderna om varslet.

| | Före, tom vedtrave | Efter, med vedkastare |
| --- | --- | --- |
| Grannarna: varslet minst en kvart minut före det första slaget | 93 % | 93 % |
| Grannarna: minst en halv minut | 47 % | 52 % |
| Grannarna: hälften av gångerna, i 400 och 1 200 matcher | 31 och 26 s | 32 och 31 s |
| Grannarna: nybörjaren vinner (1 600 matcher) | 81,6 % | 79,0 % |
| Myrbäcken: minst en kvart minut | 92 % | 91 % |
| Myrbäcken: hälften av gångerna | 92 s | 90 s |
| Myrbäcken: nybörjaren vinner (400 matcher) | 76,3 % | 74,3 % |

- **Nybörjaren bemannar den i tid.** Traven är klar i mitten av minut 35 och vedkastaren står där en dryg minut senare, i 97 matcher av 100. När varslet kom var den bemannad i 93 fall av 100. Utan vedtraven hade varslet kommit minst en kvart minut före i hälften av matcherna.
- **Den kostar lite.** En vedkastare tar ett verktyg, en kopp kaffe och en som kunde ha blivit rekryt. Nybörjaren vinner två eller tre matcher färre av 100, och det är på gränsen till vad slumpen gör (±2,8).
- **Tre sätt att säga det** gav samma varsel och samma vinster (400 matcher var): bara varningen om att den saknar vedkastare, ett råd om båda sakerna, eller två råd i följd. Med bara varningen kom vedkastaren tre minuter senare. Det blev ett råd om båda, för då är det en text att läsa och inte två.
- **Med Allt syns är allt som förut:** alla 25 raderna med kontrollsummor ur `prestanda summor` är desamma som på main. Där är vedtraven ingen utkik.

Mätt med `dotnet run --project sim.cli -c Release -- nyborjare 400 normal --sikt=ser --karta=grannarna`, och 1 200 till med `--fro=400`.

## 2026-12-28: Algots mangel, dansbanan och visselpipan i filmen (F8)

Aron: "Borde vi få in något om platser och gubbarnas nya hjälte funktioner i trailern ändå?" Huvudfilmen blir 9,5 sekunder längre, 198,6 i stället för 189,1, och den korta är lika lång som förut. Ingen regel förklaras. Alla filmerna är omspelade samma dag, med utsnitten nedan.

- **Algot ställer upp mangeln vid Torpets smedja, efter suggorna.** Aron ville ha den vid en mer "högteknologisk" byggnad än vedboden, och skylten är Arons: "En vedmangel kan komma väl till pass." Marschens två sista takter spelas en gång till, så att bilden får plats.
- **Dansbanan ligger i skymningen före slaget,** utan skylt och utan filmens musik: man hör spelmannens dragspel medan vimpeln byts. Den är ett eget stycke och går att lyfta ut.
- **I slaget byts två tagningar mot samma slag med gubbarna i,** så att musiken där är orörd: mangeln kastar in i grannens led, och Holger blåser innan kameran backar.
- **Där mangeln syns i slaget möts leden från sidan.** Då syns både rännan och var vedträna landar.
- **Den korta filmens sista tagning av slaget är mangelns.** Klippningen är densamma.
- **Där skylten säger Mössor ska det finnas mössor.** Varorna vid husen följer numera lagret, och i en match bärs de iväg direkt. Fårhagen, ladugården och snickarboden filmas därför först när det finns något framme (`arbete:farhagen:4:ull`), och stickstugan är uppställd med en full stång.

## 2026-12-27: Hela huset i filmen, eller inget av det (F8)

Aron tyckte att filmen ibland var för inzoomad, så att byggnader klipptes, "men det är ju en avvägning mot att man ska se gubbar osv utan att de blir för små". Kameran är ändrad i 17 tagningar, före och efter i `docs/granskning/filmens-utsnitt.md`. Klippningen, skyltarna och musiken är desamma.

- **Är huset motivet syns hela huset,** med tak och skorsten. Är folket motivet sticker inget hus in i överkanten.
- **Figurerna får bli mindre, men den som gör något är minst 50 punkter hög i 1280×720.** Då ser man fortfarande vad händerna gör.
- **Kameran står nästan still i de korta klippen.** Att börja vitt och gå nära på två sekunder blev oroligt, och då hade huset klippts på slutet ändå.
- **Hönsens anfall och Ångpiskan är närmare,** för där är det figurerna man ska se.
- **Suggorna och sågaren är också närmare.** Aron om första förslaget: "Gå närmare på suggorna och sågaren, resten är bra." Suggorna rider på en rad förbi låga hus i stället för i två led förbi ladugården, så att taken ryms ändå.
- **Stickstugan och snickarboden är filmade med ett annat frö.** Den ena låg i skogsbrynet och den andra bakom träd.

## 2026-12-28: Ett tryck tar bort det som är utlagt

Aron på telefonen: "Hade velat kunna klicka på utlagd väg för att ta bort den, kanske bara med samma verktyg som markerar för byggande?" Med stigen i handen tar ett tryck på en ruta som bara är utlagd bort den, och likadant med gruset (stigen ligger kvar), gärdet och staketet. Ett drag som börjar där lägger ut som förut. Mus och finger gör lika. Det upptrampade, det grusade och det färdigbyggda rör bara kofoten. Kommandona är de som kofoten redan använder, så reglerna är orörda, och Ångra lägger ut rutan igen. I paus går en borttagen stigruta att lägga ut på nytt. `stigprov` i `--klicka` provar det (`TakeBackTrial.cs`).

## 2026-12-28: Ett bygge som rivs faller från där det står

Aron i sin testmatch: "jag rev en byggnad som inte börjat byggas än för att jag ångrade mig, och då ploppade den upp och revs. Den bör ju alltid rivas från sitt nuvarande stadie?" I bild, förut och nu: `docs/granskning/rivning/bygget-som-angras.jpg`.

- **Reglerna är som förut:** ett bygge försvinner genast och materialet är borta. Bara det färdiga huset tar en halv minut att riva.
- **I bild börjar raset där bygget var.** En tomt där ingen har börjat bleknar bort med pinnarna och virket. En stomme faller som en stomme. Är mindre byggt går det fortare. Likadant när någon bryter sig igenom ett bygge.
- **Ljudet följer med:** inget alls från en orörd tomt, och braket hörs bara när något står på grunden.
- **Gärdsgården och staketet** kastade stenar och spjälor omkring sig också när de bara var planerade. Nu är det så många som var lagda.

## 2026-12-28: Datorerna lottar vem som tänker först (F53), regelversion 36

**Vad som var fel.** I dator mot dator vann den första spelaren i listan 46,6 matcher av 100, och på alla kartor för två står den i väster. Därför såg det ut som en fördel för öster. Kartornas session visade att det inte var sidan: på en helt spegelvänd karta vann spelare 0 46,8 av 100 (3 200 matcher), lika ofta i väster som i öster.

**Orsaken.** Datorerna tänker en gång i sekunden, var och en på sitt tick, och spelare 0 alltid på samma tick som logens kö betas av. Den första truppen är "en räfsa mer än grannen har" (`SquadWanted`), och den som hade det ticket fick sin sjätte soldat tolv sekunder före den andra. Då gick dess vakt först till hallonsnåret, i 64 matcher av 100, och den som kommer först dit förlorar den första striden 59 gånger av 100 (720 matcher). När turerna byttes med varandra bytte fördelen också plats.

**Rättningen.** Turerna är desamma som förut, men vem som får vilken följer datorns smak (`Taste`), som lottas när matchen börjar. En ensam dator behåller sin tur, så en match med en människa mot en dator, nybörjaren och kampanjen spelas precis som förut. Med två datorer spelas ungefär hälften av matcherna precis som förut (1 632 av 3 200), och resten med turerna bytta.

| Spelare 0 vinner, av 100 | Matcher | Före | Efter |
| --- | --- | --- | --- |
| **Reglerna som de är nu**, med 60 sekunder för att ta ett hus (F55) och datorns gubbe (F54) | | | |
| Normal, Grannarna med exakt spegelvänd mark, utan platser | 3 200 | 47,4 (±2,0) | 49,9 (±2,0) |
| Svår mot svår, Grannarna med platser | 800 | 47,1 (±3,5) | 49,1 (±3,5) |
| **Reglerna innan dess**, utan platser | | | |
| Normal, fyra kartor | 3 200 och 12 800 | 46,6 (±2,2) | 49,4 (±1,1) |
| Normal, Grannarna med exakt spegelvänd mark (kartornas session) | 3 200 | 46,8 (±2,4) | 49,3 (±2,4) |
| Svår mot svår, fyra kartor | 3 200 | 48,4 (±2,0) | 51,4 (±1,7) |

Lägren, startplatserna och numren är lika ofta kombinerade på alla sätt i mina rader. Marginalen är räknad per frö: matcher med samma frö delar lottningen och hänger ihop, så den är större än antalet matcher låter. Vid minut 45 hade spelare 0 på normal utbildat 0,9 soldater färre än spelare 1 (±0,2), och nu är det lika.

**Gäller det människor?** Inget tyder på det. Skevheten satt i datorns tänkande: när turen lottas är spelarna lika, trots att listornas ordning (folket, grupperna, vems kommando som räknas först) finns kvar i reglerna. Den ordningen märks bara när två precis lika grupper av samma slag går till anfall samtidigt. Tio räfsor mot tio vinner då 32 eller 68 av 100, beroende på vilken grupp som blev till först, inte på vem som är spelare 0. Matcher med två människor är inte mätta, bara striden för sig.

**Provat och uteslutet:** kafferasten, varannan sekund i försvaret (`Defend`), och själva striden (två lika blandade arméer: 49,3 och 50,3 av 100, tusen strider var). Med jämna avstånd mellan turerna, fem tick i stället för tre, var fördelen kvar, så avståndet är inte ändrat.

**Turordningen är inte det enda som är ojämnt.** Det här är likadant med och utan ändringen, och är inte rättat:

- På Grannarna med platser, svår mot svår, vinner gården i öster 60 av 100 (800 matcher). Utan platser var det jämnt.
- På Grannarna på normal vinner Torpet lite mer sällan: 44,7 av 100 (±2,4) med de nya reglerna och spegelvänd mark, och 46,9 (±2,5) med de gamla och kartan som den är. Skillnaden är inom slumpen. På de fyra kartorna ihop var det jämnt med de gamla reglerna, 50,8 (±1,3).

**Också ojämnt, mätt före F54 och F55:** på Skogstjärnen vinner gården i väster 60 av 100 när två svåra datorer möts (800 matcher utan platser), men bara 52 på normal. Det är marken: 656 rutpar skiljer sig mellan kartans halvor. Speglas marken vinner öster i stället (54 av 100), och med exakt samma mark på båda sidor är det 52 mot 48, inom slumpen. På samma karta vinner Storgården 62 av 100 på svår, också med spegelvänd mark.

**Bra att veta, inte ändrat:** en grupp som står utan order slåss sämre än en som anfaller. På öppen mark slår nio anfallande räfsor så gott som alltid tio som står kvar (400 strider), och åtta slår dem i 29 fall av 100. Går de tio själva till anfall när fienden är åtta rutor bort förlorar nio alltid, och tio mot tio är jämnt. Med högafflar är det tvärtom bra att stå kvar: där krävs tio för att det ska bli jämnt.

## 2026-12-28: Det tar en minut att ta ett hus (F55)

Aron tyckte att husen togs för fort, och att man inte hann hem från snåret. Det stämde: en räfsa behöver 30 till 38 sekunder för att gå hem, och ett hus togs på 20. Mätningen och förslaget står i `docs/forslag/att-ta-hus.md`. Aron svarade: "Gällande att ta hus, så håller jag med om din förslag i stort. Gillar dock inte att det blir olika tid för 2 och 4 spelare. Kan vi inte bara ta konsekvensen att matcherna (simulerat) blir lite längre med fyra spelare? Alternativt hitta något av en medelväg då, men viktigaste läget är ändå 2 spelare."

- **60 sekunder vid dörren för alla hus, på alla kartor.** Förut 20. Det går inte fortare när fler står där, och en enda av ägarens egna inom fyra rutor stoppar det, som förut.
- **Sitt eget hus tar man tillbaka på 20 sekunder.** Gäss och höns skrämmer ut den som arbetar i ett hus lika fort som förut, också 20.
- **Förråden fick inte 120 sekunder, som förslaget var.** För två gick det bra, men på Hallonbacken blev var sjätte match inte avgjord på två och en halv timme. Den styrande sessionen satte gränsen vid ungefär var tionde, och bara 60 klarade den. Tiderna för vanliga hus och förråd är ändå två tal i `data/units.json`, så det går att ändra.
- **Rådet kommer i tid.** Rådgivaren säger till efter sex sekunder, och då är det nästan en minut kvar. Nedräkningen vid huset och flaggan som hissas följer den nya tiden.

**Hallonbacken, fyra gårdar** (200 matcher per rad, ±7):

| Vanligt hus / förråd | Avgörs vid snåret | Längd | Över 90 min | Inte avgjord efter 150 min |
| --- | --- | --- | --- | --- |
| 20 / 20 s (förut) | 48 % | 92 min | 47 % | 1 % |
| **60 / 60 s** | **66 %** | **102 min** | **68 %** | **8 %** |
| 60 / 90 s | 60 % | 102 min | 70 % | 15 % |
| 60 / 120 s | 62 % | 105 min | 76 % | 16 % |

**De fyra kartorna för två,** dator mot dator på normal med #226 inne (400 matcher per rad, ±5):

| | Avgörs vid snåret | Längd | Över 90 min | Torpet vinner |
| --- | --- | --- | --- | --- |
| 20 s | 34 % | 60 min | 4 % | 51 % |
| **60 s** | **42 %** | **63 min** | **6 %** | **47 %** |

- **Med platserna** (#223) blir det detsamma: 40 av 100 avgörs vid snåret mot 32 med de gamla tiderna, längden är 64 minuter mot 60, och Torpet vinner 48 mot 51 (400 matcher).
- **Torpet vinner lite mer sällan,** 47 av 100 mot 51. Lägst är Skogstjärnen: 41,3 av 100 med 60 sekunder mot 47,1 med 20 (800 matcher med samma frön, ±3,5, utan #226). Tappet sitter mest i matcherna som avgörs med förråden, där Torpet vinner 37 av 100 mot 45. Målet är 40 till 60, så det är i nederkanten.
- **Svår mot normal** är oförändrat: den svåra vinner 80 av 100 med båda tiderna (240 matcher, ±6).
- **Nybörjaren** som gör som rådgivaren säger vinner 78 av 100 mot normal, mot 70 med de gamla tiderna, och 97 av 100 mot lätt (400 matcher på Grannarna och Slätten, ±5). Den som ändå förlorar sina förråd får 7 minuter från varningen till slutet i stället för 4.
- **Kampanjen:** spelplanerna vinner alla tio uppdragen med tre frön var. Den som inte gör något förlorar Kalla nätter efter 28 minuter i stället för 15 och Kaffebrist efter 23 i stället för 15. I Mobilisering går det åt andra hållet, 17 till 20 minuter i stället för 27: den första vågen slår de sex soldaterna i båda fallen, men nu går den till stugan medan Algot är borta i stället för att ta husen runt omkring.

**Inte gjort, tänkt så här: hus som slås sönder.** Aron: "En annan idé är också att det ska vara en inställning, om byggnader förstörs eller bara tas?" Det hann inte bli granskat före utgåvan och är inte byggt i spelet. Tanken är ett val Hus bredvid Sikt och Platser när en match startar, Tas (från början) eller Slås sönder. Med det andra rasar ett vanligt hus när minuten vid dörren är ute, och ägaren får bygga det igen. Förråden tas alltid, så matchen vinns på samma sätt, och kampanjen använder alltid Tas. Det svåra är datorn: den behöver gå ut för att slå sönder hus och bygga upp sina egna. Rådgivaren, handboken, berättaren och dagboken behöver nya rader. Valet ska in i reprisen och i nätets protokoll. Raset finns redan i bild (`Vyprov --scen=ras`). I mätningen inför förslaget blev matcherna mellan två datorer ungefär tio minuter längre när datorn gick ut för att slå sönder hus.

## 2026-12-28: Varuräkningen var för snäv (F54)

De långa proven av datorns gubbe gav två fel i varuräkningen (`sim.tests/Stability/GoodsLedger.cs`): varor försvann när ett hus togs, fler än det låg i huset ticket före. Det var kontrollen som var för snäv, inte spelet som tappade varor.

- **De två fallen.** På Grannarna (match 5, tick 42151) fick brunnen upp en hink i samma tick som den togs: 4 vatten borta, och kontrollen godtog 3. I en lagmatch på Hallonbacken (lag 3, tick 29701) kom ett lass på 10 från en lagkamrat fram till boden i samma tick som den togs: 35 borta, och kontrollen godtog 25. Produktionen och lassen går före striden i ett tick, så varorna stod i huset när det plundrades.
- **Det händer också utan datorns gubbe.** Main (`50a24872`) gav samma sorts larm tre gånger i 100 matcher och 20 lagmatcher: en gris på Skogstjärnen (match 47, tick 36211), 4 vatten mot 3 (lag 13, tick 45941) och på pricken samma lass som ovan (lag 3). Lika många matcher med samma frön på grenen, med datorns gubbe och rättningen, gav inget.
- **Bara det som bevisligen hände i just det huset i just det ticket godtas.** Husets egen klocka för arbetet är nere på noll, eller så säger händelsen att lasset ställdes in där. En vara som försvinner utan orsak i samma tick hittas fortfarande, också när en annan brunn fick upp en hink då. Det provar `LedgerScenarioTests`.

## 2026-12-27: Datorns gubbe och platserna (F54)

Datorn spelar om platserna med Algot eller Holger (`sim/Ai/GameState.ComputerHero.cs`, ordningen han går efter står i `sim/Ai/README.md`). Utan platser spelar den exakt som förut.

- **Svårighetsgraderna skiljer sig i hur väl han gör det, inte i vad han får.** En lätt dator väntar åtta minuter, tänker om var åttonde sekund, bryr sig inte om klockslagen, ställer ingen vakt och klättrar inte upp i tornet. En svår tänker om varje sekund, ställer sig vid platsen 25 sekunder före klockslaget och går hem så fort de är fler än han klarar. Talen står i `ComputerHeroPlan.cs` och inte i `data/ai/dator.json`, för den filens kontrollsumma gäller också matcher utan platser.
- **Grannens gubbe är ingen armé.** I en match med platser kommer han ofta ensam förbi. Då går några räfsor ut mot honom, och resten av gården arbetar vidare. Husen kan han inte ta.
- **Han låter grannens platser vara tills de snart betalar.** Först tog han allt han kom åt, och då bytte platserna ägare nästan en gång i minuten på Grannarna utan att någon fick ut något av det.
- **Egenskaperna använder han där de är värda något** (mätningen i F53 nedan). Klockan ringer han i när många vuxna är nära, mot en stormning eller för att komma undan. Mangeln bygger han när de är på väg, och pipan blåser han i när de egna är ett språng från fienden.
- **Han springer inte efter grannens gubbe.** Den som står still och slåss följer efter den som går, och en gubbe som går slår inte tillbaka. På Skogstjärnen gick Algot efter Holger ända hem till Storgården. Datorn kallar tillbaka den som är mer än fem rutor från sin plats, och låter den som blir slagen i ryggen vända sig om.
- **Gubben går inte längre till snåret i nödfall.** Där räknas han inte, och i en match med platser har han annat att göra.
- **Vakten vid en plats är bara de som gården har över:** åtta räfsor ska finnas kvar hemma, och vakten går hem när gården anfalls.
- **Lägren är ungefär lika jämna som utan platser.** Med kartornas platser vinner Torpet 48–55 av 100 på normal, 46–57 i svår mot normal och 42–55 när båda är svåra, på de fem kartorna. Utan platser är det 45–51 på normal och 45–54 i svår mot normal. Snåret avgör i svår mot normal 65 av 100 med platser och 61 utan, och på normal ungefär lika många som utan (44 och 46). Mätt på regelversion 36 med de nya lägena på Slätten och Myrbäcken, 400 till 1 200 matcher per tal, på Hallonbacken med två gårdar.
- **Provat och bortvalt, för det flyttade inte lägren:** att aldrig skicka några mot grannens gubbe, att inte ställa någon vakt, att bjuda ur termosen dubbelt så ofta, att Algot inte ringer för att komma undan och att Holger går hem tidigare.

## 2026-12-28: Vedslungan heter Vedmangeln (F53)

Aron valde namnet: "Ta vedmangeln". En stor slangbella var för vanlig: "Algot ska väl vara en lite tokig uppfinnare". Det är en stor tvättmangel som skjuter ut vedträn mellan valsarna, driven av ett stenlod som sjunker i en minut.

- **Reglerna är desamma,** och id:t är kvar: `vedslungan` i `data/gubbarna.json`, `Sling` i koden. Namnet ingår inte i speldatans summa, så det är ingen ny regelversion.
- **Boken säger vad skolklockan gör för spelaren.** Aron undrade om den inte lika gärna kunde gynna motståndaren. Grannens soldater slutar slåss och står på led i sju sekunder, och under tiden slår Algots folk fritt utan att ledet slår tillbaka.

## 2026-12-27: Texterna om platserna och gubbarna (F53)

- **Boken har två nya avsnitt,** Platserna och Algot och Holger, och häftet fyra nya sidor (`docs/stilprov/platserna-texterna.jpg`). Kartorna fick ett uppslag i stället för en sida, med en bokstav där varje plats ligger.
- **En rad om något som är avstängt syns inte.** Den börjar med `{finns:gubbarna.skolklockan}` och kommer med av sig själv när `"off"` tas bort ur datan (`sim/Handbook/README.md`). Då behöver bara häftet byggas om.
- **Rådet om en plats sägs en gång och håller inte upp bygget.** Det går att klara sig utan platserna. Sades det två gånger, som de andra, kom Kafferepet, Fiskeboden och Lillstugan tre minuter senare för den som inte brydde sig. Det gäller den närmaste platsen som ger något, och är följt när gubben är på väg.
- **Rådet om att vara där** kommer högst en och en halv minut innan platsen ger något, bara om gubben hinner dit och fickan är tom.
- **Berättaren säger till när en vimpel byts och när fickan fylls.** Tar grannen en plats som ingen hade står det bara i loggen.
- Gåvan heter gåva, och en plats ger. Den betalar inte.

Så många av 100 matcher vinner den låtsade nybörjaren på normal (200 per ruta, ±7), med reglerna på ca1b5a5, kartornas platser och datorns gubbe som går till dem (F54). I snitt är det 68 utan platser, 68 med platser och 74 med råden om dem. Med råden vinner den mer än en av tre överallt:

| Karta | Utan platser | Med platser, utan råden om dem | Med platser och råden |
| --- | --- | --- | --- |
| Grannarna | 69 | 78 | 79 |
| Slätten | 72 | 71 | 82 |
| Skogstjärnen | 55 | 40 | 52 |
| Myrbäcken | 78 | 84 | 82 |

På Skogstjärnen kostar platserna mest för den som inte bryr sig om dem, 40 mot 55. Med regeln Bara det man ser är det 44 där utan platser och 52 med platser och råden.

På telefonen säger rådgivaren lika mycket som förut de första femton minuterna: 18 gånger på Grannarna (18 utan råden), 20 på Slätten (19) och 20 på Hallonbacken (19).

## 2026-12-27: Platserna i panelen (F54)

Valet, märkena och knapparna till reglerna i F53. I bild: `docs/granskning/platserna/`.

- **Valet heter Platser** och står bredvid Sikt under Regler, i Nytt spel och i lobbyn. En sparad match, en omstart och listan över vunna matcher minns det.
- **Med platser är förvalet,** i Nytt spel och när någon öppnar en lobby (Arons beslut). Utan finns ett tryck bort. Uppdragen har inga platser, och en gård som startas med `--karta` har dem bara med `--platser`.
- **Vimpeln på stången säger vems platsen är.** Skylten ovanför kommer bara fram när det finns något att veta: någon tar platsen (ett streck som fylls i gårdens färg), den betalar inom en minut (sekunderna), eller Algot eller Holger är vald och kan skickas dit. Då är också rutorna där gubben ska stå inringade.
- **En rad innan den betalar,** i hörnet på datorn: "Gåva från Hållplatsen om en minut", och bara för våra egna vimplar. Samma rad säger i rött när någon håller på att ta en av dem. På telefonen finns den inte, för där är texten redan mycket: där räknar skylten, och Kartknappen ringas in.
- **På minikartan är platserna stänger,** med gårdens vimpel eller tomma. Den som håller på att förloras, eller just är förlorad, har samma röda ring som ett hus.
- **Rådets plats är inringad** med rödpenna på kartan och minikartan, som husen rådet handlar om, tills Algot eller Holger är på väg dit. På telefonen ringas Kartknappen in när platsen inte syns på skärmen.
- **Knapparna läses ur reglerna.** En egenskap som inte är byggd har ingen knapp, och utan platser finns ingen ficka. Går den inte att använda står det på knappen vad som fattas: "42 s", "Fattas ved", "Fylls hemma", "Tom ficka". Gör den ingen nytta där gubben står är knappen blek men har namnet kvar, för så är det för det mesta. Ett tryck säger varför: "Ingen nära", "Ingen är trött". På en skärm med fingrar öppnar trycket rutan om den i stället.
- **Gubben går till grannens hus men tar det inte.** Är bara Algot eller Holger vald är huset inget mål: handen visas i stället för räfsan, och raden säger "Algot tar inga hus. Det gör folket." Högerklicket är en vanlig order att gå dit. Är andra också valda tar de huset, och gubben går med till dörren.
- **Så långt den når syns på kartan** medan man pekar på knappen, eller håller fingret på den.
- **På telefonen ersätter de Anfall, Storma och Halt** när gubben är vald ensam: ett tryck på en fiende är redan anfall. På surfplattan ligger de bredvid, och på datorn i arméfliken.
- **Z och X är egenskaperna och C fickan.** De gäller också när något annat är valt, för i en strid är det soldaterna man har valt. Går det inte just då står skälet ovanför gubben.
- **Vad grannens gubbe har i fickan får man inte veta.** Tecknet som stiger när fickan eller termosen fylls syns bara för den egna.

## 2026-12-27: Flera på samma gård (F52)

Aron vill spela med familjen, där inte alla klarar en hel gård. Två eller fler kan därför dela en: en sköter ekonomin och en armén, eller ett barn tar hand om djuren medan en vuxen bygger. "När du sa att flera kan styra samma, jag tycker det är en bra idé! Skulle vilja ha in det." (27 december 2026)

- **En plats är en människa, en gård är en spelare i simuleringen.** Förut var de samma sak. Nu vet lobbyn och låsteget vem som sitter var, och simuleringen vet det inte: den får gårdens order i en lista, som förut. Reglerna, kontrollsummorna, regelversionen och reprisens format är desamma. Bara nätets protokoll höjs.
- **I lobbyn trycker man på Dela gård på Arons rad.** Då flyttar sig ingenting annat på bladet, och på telefonen får allt plats utan att rulla. Den som hade gården först väljer läger, lag och färg, och alla på den trycker på Klar. Går den som hade gården blir den nästas. Man tar en egen gård igen med en knapp. Ingen behöver säga ja: det är kompisar och familj, och värden kan ta bort vem som helst.
- **Åtta människor och datorer ryms i en lobby, på högst fyra gårdar.** Är alla gårdar tagna får den som kommer dela med värden i stället för att mötas av nej. En datorspelares gård går inte att dela.
- **Ingen upptäcker först i matchen att någon annan styr gården.** Raden bredvid Klar och Starta säger vem man delar med så länge man gör det, hos båda. Den som hamnar hos värden för att gårdarna är slut får veta varför, och värden får en rad i pratet. Det första som sägs i matchen är "Du sköter gården med Aron." Flytta sig gör man med ett tryck: Dela gård på en annans rad, eller Egen gård om det finns en. Har datorerna alla de andra gårdarna får värden ta bort en först.
- **Kartan går tillbaka när gården delas.** Har en förälder valt Grannarna och lagt till en dator byts kartan till Hallonbacken när barnet kommer, för att alla ska få en egen gård. Sätter sig barnet på förälderns gård är det Grannarna igen. Förut blev de kvar på den stora kartan, mot en dator.
- **Alla på gården får göra allt.** Inga roller och inga lås: de kommer överens själva. Säger två olika saker om samma grupp eller hus gäller det som sades sist, och i samma ögonblick den som har den högre platsen, lika hos alla.
- **Man ser vad den andra håller på med.** Det den har valt får en ram och namnet på kartan. När den ger en order står namnet en kort stund där det händer. Det som försvinner (ett hus som rivs, varor som skickas) får också en rad i pratet. Att peka med E når den man delar gård med, och laget. Var och en har sin egen kamera, sitt eget val, sin flik och sin rådgivare.
- **Faller den ena ifrån spelar den andra vidare med gården.** Matchen väntar 30 sekunder som förut, för den som kommer tillbaka inom den tiden slipper räkna om matchen från början. Datorn tar över först när ingen är kvar på gården. Den som kommer tillbaka får sin plats på samma gård, också om datorn har hunnit ta den.
- **Blir den som delar gård värd** händer ingenting med gården. Ordningen är platsernas, som förut.
- **Paus, fart, spara och ladda** är som mellan spelare i dag: alla får pausa, och det finns varken fart, spara eller ladda.
- **Med Bara det man ser** ser alla på gården samma sak, för sikten hör till gården. Den andras val och namn syns som vanligt, för de är på den egna gårdens folk och hus.
- **Gården heter Aron och Lina** överallt där det förut stod ett namn: listan, slutet, dagboken och repriserna. Är de fler än tre heter den Aron och de andra. Tidningen kommer bara i kampanjen, och där delar ingen gård.

I bild: `docs/granskning/samma-gard/ark.jpg`. Så här är det provat:

- **Utan en delad gård är allt som förut.** Kontrollsummorna ur 20 matcher är lika main. Elva bilder av datorn, plattan och telefonen är lika main punkt för punkt: gården, armén, sikten, lobbyn, menyn, slutet och dagboken.
- **Nätet:** 960 slumpade matcher med avbrott och värdbyten, hälften med delade gårdar (`ChaosTests`), och alla tretton fall i `natprov.py`, med Allt syns och med Bara det man ser. Två är nya: `delad`, där två ger order på samma gård hela tiden, och `deladdod`, där den som är värd och delar gård dödas mitt i.
- **Lobbyn:** en värd och två gäster klickade på måfå i samma lobby och sedan i matchen, tio omgångar var på datorn, plattan och telefonen. På vägen visade det sig att `slumpklick.py sidor --telefon` aldrig hade öppnat flikarna i telefonens lobby, bara mätt den första fem gånger. Nu öppnar det dem, och ett steg som inte hittar sin knapp är ett fel.
- **Dator och telefon ihop:** en hel match i två fönster, med lobbyn, valen, pratet, ett avbrott, slutet, dagboken och tillbaka till lobbyn. Telefonen var låtsad.
- **Ett barn på en platta till en förälders gård**, från huvudmenyn till första huset: sex tryck på plattan och sju på telefonen. Flera spelare, Gå med (plattan hittar själv matchen i samma hem), Dela gård, Klar, skogshuggarkojan och Bygg här. På telefonen öppnar man Bygg först. Första gången skriver man också sitt namn. Klistra in en inbjudan är lika många tryck som Gå med.
- **Inte provat:** två riktiga apparater, en riktig telefon, och hur det känns att vara två på en gård. Det kan bara de som spelar svara på. Fem steg att göra med familjen: `docs/granskning/samma-gard/provlista.md`.

## 2026-12-27: Vägen ut ur en repris

Aron på telefonen: "Sen kollade jag en repris, lite konstigt att det inte finns alternativ tillbaka till huvudmenyn mm där, hittade knappt ut." Före och efter i bild: `docs/granskning/repris/ark.jpg`.

- **Menyn i en repris har Till huvudmenyn och Avsluta**, under Till repriserna. Förut gick det bara till listan. Lika på dator, platta och telefon.
- **Reprisens rad har en knapp Meny.** De tre strecken sitter kvar överst, mellan klockan och kartan, men där tittar ingen som ser på en repris: farten, tiden och ögonen är i raden nere. När reprisen är slut är det också där det står.
- **Raden går att träffa på telefonen.** Knapparna var 5 mm och är nu minst 7. Med lådan framme låg raden över den, och nu håller den sig bredvid. Den går undan medan menyn är öppen.
- Med fyra gårdar är namnen i raden en aning smalare än förut på datorn, för att knappen ska få plats.

## 2026-12-27: Ett tryck säger vad huset är, och strecket får börja på en stig

Två saker som Aron saknade på telefonen. Reglerna är orörda. Före och efter i bild: `docs/granskning/bygga-med-fingrar/ark.jpg`.

- **Ett vanligt tryck på ett hus i byggfliken visar rutan om det.** Aron: "Nu måste man veta exakt vad byggnaden är när man trycker på den med enkelklick och det vet man kanske efter ett tag, men inte som nybörjare." Rutan ligger kvar tills man trycker på samma hus igen, som då väljs bort, eller rör vid kartan. Ett annat hus byter den. Huset ställs bredvid rutan, och `rutprov` trycker på alla 33 och kontrollerar att varken platsen, krysset eller bocken skyms.
- **Kartan gör plats för huset.** Bredvid lådan och rutan är det smalt på en telefon, och åt andra hållet ligger lådan, så rutan kan inte flytta sig. Har man tittat nära backar kartan i stället så mycket att huset, Avbryt och Bygg här får plats, nästan aldrig längre bort än den vanliga zoomen, och glider åt sidan när det behövs. Den går inte närmare igen av sig själv. I den största storleken på gränssnittet, med kameran i telefonens kant, är också rutan lite smalare.
- **Lappen uppe till höger går före.** Ett tryck på den på en telefon lägger undan rutan, som ett tryck på porträttet gör. Krysset, bocken och den röda raden håller sig undan den.
- **På telefonen ligger lådan kvar lika länge.** Förut sköts den in vid första trycket, och då gick det inte att titta på nästa hus utan att öppna den igen. Första fingret på kartan skjuter in den. Bubblan får inte plats samtidigt: ett tryck på porträttet lägger undan rutan och visar rådet, och en varning som kommer under tiden väntar tills rutan är borta.
- **Verktygen gör som förut** (stig, grus, gärde, staket, riv). De har namnet på knappen, raden vid tummen säger vad man ska göra, och man drar med dem direkt. En ruta där hade tagit plats från kartan varje gång man lägger en stig.
- **Strecket får börja och gå var som helst, med fingrar och mus.** Aron: "jag hade velat börja dra ett streck från en befintlig väg". Det gick redan att börja där, men strecket syntes först på rutan bredvid. Nu syns det hela vägen, blekare där det redan finns något, och bara det som saknas byggs och kostar. Det bleknar en dryg sekund efter släppet, för fingret skymmer rutan det slutar på.
- **Gärdsgård och staket likadant.** Där stod ett rött kryss och "Det står redan något här." på varje ruta man just hade lagt. Landsvägen räknas som en stig att börja på, och där visade stigen också ett kryss.
- **Ångra tar med den första rutan av en gärdsgård.** Den blev kvar förut.

## 2026-12-27: Det som ligger på vattnet ligger på sin plats

Aron på telefonen: "En liten detalj, men borde inte ringarna på vattnet hos fiskaren vara bakom vassen?" Bilden före och efter är `docs/granskning/vatten/flotet-och-vassen.jpg`.

- **Ringar, solglimtar och fisken som hoppar sorteras på djupet** med vassen, folket och husen (`game/View/Afloat.cs`). Förut låg de i ett lager ovanpå allt, och en ring kunde hamna på fiskebodens tak. Nytt som ligger på en tjärn ska dit. Ringarna i ett kar vid ett hus hör till husets bild och ligger kvar i effekterna. Regnets ringar och näckrosorna är målade på marken och låg redan rätt, och grodan också.
- **Fiskaren väljer sida om vassen.** En vassrugg sorteras vid sin mitt, men stråna går ner i vattnet i flera led. Ett flöte mitt i den låg ovanpå strån som stod framför det. Nu flyttar hen sig högst tolv punkter, helst framåt, tills flötet är tydligt framför ruggen eller bakom den. Det gällde 13 av de 706 strandrutorna på de sju kartorna, och nu ingen.
- **Ringen ligger på flötets höjd.** Stranden är upp till fyra punkter högre än vattnet, och då hängde flötet ovanför sin ring.
- **Med Bara det man ser syns de bara när någon ser dem.** Ringarna runt flötet följer fiskaren: går hen ur sikte slocknar de med hen. Annars hade de berättat att någon står vid grannens tjärn. Fisken, grodan, glimtarna och det andra syns där någon av de egna ser vattnet. Steget `siktprov` letar efter ringar som blir kvar. I bild: `docs/granskning/vatten/flotet-och-sikten.jpg`.

## 2026-12-27: Råden väntar medan man ger order på telefonen (F45)

- **Med en grupp vald kommer inga råd av sig själva.** Orderna ligger vid tummen, där bubblan annars är, och tillsammans täckte de nästan hela nedre högra fjärdedelen av kartan. Råden kommer när gruppen är släppt. Porträttet har sina prickar så länge, och ett tryck tar fram rådet ändå.
- **Varningarna väntar fortfarande aldrig,** och inte hur striden gick. De kommer utan tassen och utan raden om vad ett tryck gör, och tar ungefär en femtedel mindre plats än förut.
- **Varje order räknas** när raden om vad ett tryck gör ska försvinna, också den som ges genom att hålla kvar eller på minikartan. Det gäller plattan också.
- **Den man har valt hålls fri från lådan** också när den går, tills man själv flyttar kartan.
- **`--mus-som-finger`** gör musen till ett finger på en dator. Med guiden Rätta ett litet fel själv i `docs/surfplatta.md` går det att ändra i telefonens gränssnitt utan en session.

## 2026-12-28: Allt är på från början också på plattan

Aron: "vore kul om all grafik var på som default och bara det inte kraschar kan man då ställa ner den".

- **Träden i vinden är Löv för löv från början på plattan**, som på datorn och telefonen. Det var det enda som var nedställt där: bilderna är Fulla sedan den 27 december.
- **Den som har valt Enkelt får behålla det**, men valet sparas under ett nytt namn på plattan (`[platta] traden`). Det gamla läses inte där: det skrevs som nej så fort någon ändrade vilken inställning som helst, så det säger inget om vad någon har valt. Datorn och telefonen läser det som förut.
- **Kartans bilder och Träden i vinden står bredvid varandra** under Inställningar på plattan, med raden "Hackar spelet? Välj Lätta och Enkelt."
- **Ingen har mätt det på en riktig platta.** Utan grafikkort kostade löven ungefär tre procent mer ritning i plattans läge när halva skärmen var skog. De tar inget extra minne.

## 2026-12-28: Lappen om hallonsnåret säger vad som gäller (F45)

Aron efter sin första match på telefonen: "när det började komma meddelanden om hallonsylt osv så kände jag att det var ganska abstrakt hur fiendens progress mot vinst såg ut, hur ser man det? Och vad är det som gäller egentligen, bara hålla snåret, eller koka sylt? Och hur kokar man ens sylt?"

- **På lappen, inte i nya meddelanden.** Berättaren säger inget mer än förut. På telefonen och plattan står det Vi och Grannen på raderna, och under dem hur man vinner och var sylten kommer ifrån. Den sista raden försvinner när vår första burk är kokt.
- **Datorn är som förut.** Där kommer förklaringen när man pekar på lappen.

## 2026-12-27: Telefonen provad från början till slut (F45)

En genomgång som ny spelare, bara med fingrar: menyn, kampanjens första uppdrag till vinst, tidningen, en snabbstart, en sen strid och en match mot en dator i lobbyn. Allt gick att göra. Det som skavde är rättat, och datorn är lika punkt för punkt.

- **Det man trycker på syns bredvid lådan.** Lådan täcker vänstra halvan av kartan, så den som tryckte på ett hus eller någon där fick lådan ovanpå just det. Nu glider kartan åt sidan tills det valda syns. Den som tar i kartan under tiden bestämmer själv, och ligger det redan fritt rör sig ingenting. Vid kartans kant glider den tillbaka när lådan stängs.
- **Den röda ringen på fliken är borta medan man håller i ett hus.** Den sade att man skulle trycka på Bygg en gång till, när det var på kartan man skulle trycka.
- **Berättarens rad får plats bredvid lådan** också när den dras ut medan raden är framme. Förut lade den sig över lappen uppe till höger.
- **Rutorna i lådan är ett finger breda också med storleken Liten.** Då är det färre i rad.

## 2026-12-27: Dagboken säger en sak en gång

Aron efter sin första hela match på telefonen: "lite väl upprepande med vilka som gick hem osv". Algot hade gått ensam mot åtta, och det hette "Det stora slaget. Vi var en och de var åtta. Av våra gick en hem, och av deras en. De stod kvar, och vi gick hem." Fyra dagböcker före och efter: `docs/stilprov/dagboken.jpg`.

- **Den som står ensam nämns vid namn.** "På förmiddagen stod Algot ensam mot åtta av dem." Det stora slaget är när minst sexton är med och minst fem på varje sida. Däremellan är det ett bråk.
- **Varje rad har sina egna ord.** Upp till sex står på samma sida, och åtta av Sixtens rader kunde sluta med att någon gick hem. Nu sägs det bara om den största striden. Testet `NoLineBorrowsAnotherLinesWords` stoppar en ny rad som lånar fyra ord i följd, eller sina två sista, av en annan som kan stå på samma sida.
- **Sidan minns vad den har sagt** (`DiaryWriter.Page`). Dagen står överst och nämns bara när det gäller en annan dag. Samma plats blir "på samma ställe", och de som just har nämnts blir "de" eller "vi".
- **Sixten går efter ljuset och inte efter klockan:** "på förmiddagen", "natten till söndagen", "en stund senare". Det ändrar beslutet från den 23 december. Med tolv timmar på klockan kom "kvart över fem" efter "kvart över sex", för det ena var på morgonen. Major skriver klockslag och siffror som förut.
- **"Vår sista soldat" är den det var.** Hade gården aldrig haft några soldater var det Algot eller Holger, och då står det så.

## 2026-12-27: Grållen, Vita divisionen och Chockhönsen

Arons namn på tre förband. Id:na (`traktorn`, `gasskvadronen`, `honschocktruppen`) och reglerna är desamma, och namnen ingår inte i speldatans summa, så sparfiler, repriser och matcher över nätet påverkas inte. I bild: `docs/stilprov/namnen.jpg`.

| Förut | Nu |
| --- | --- |
| Traktorn (Storgården) | **Grållen** |
| Gåsskvadronen (Storgårdens gäss) | **Vita divisionen** |
| Mårtensgässen (Torpets gäss) | **Gåsskvadronen** |
| Höns-chocktruppen (Torpet) | **Chockhönsen** |

- **Traktor är fortfarande ett vanligt ord.** Varan heter Traktor, den byggs i Maskinhallen, hönsen är rädda för den, och berättaren räknar "två traktorer". Rutan om Grållen börjar med att det är en grå traktor, för namnet säger det inte.
- **Där båda gårdarnas gäss menas står det gässen,** och fem gäss är en grupp. "Skvadron" är Torpets nu.
- **Ett egennamn behåller sin stora bokstav mitt i en mening:** "Krattkompaniet mötte Grållen". Det gäller Grållen, Vita divisionen och Rosa, som förut blev "rosa" hos berättaren (`proper` under `camps` i `data/units.json`).
- **Dörrvakten behåller sitt namn.** Aron: "Dörrvakten kan vara kvar, är faktiskt bra vid närmare eftertanke."
- **Designdokumentet och Produktionskedjor har kvar de gamla namnen.**

## 2026-12-27: Platserna, jakttornet och gubbarna (F53)

Aron har sagt ja till förslaget i `docs/forslag/platserna-och-gubbarna.md`, till den första utgåvan: "håller jag med om att förslagen är bra, med förbehåll att jag också vill ha jakttornen för det låter väldigt intressant. Att styra striden till ett jakttorn där Algot ser längre OCH skjuter längre kan bli avgörande vid en jämn strid." Om gubben: "tycker jag han ska slåss själv, eller möjligtvis tillfälligt med en egenskap", inte "bara ha en passiv + x % bonus". Om var platserna låg i det första utkastet: "lite tråkigt symmetriskt".

**Grunden är inne** (`sim/Places/README.md`): vimplarna, gåvorna, fickan och valet för matchen, med platser på Grannarna. Valet är av och syns inte i menyn förrän reglerna, bilden och panelen finns. Man klättrar inte upp i jakttornet med en egen knapp: gubben är uppe när han står på dess ruta och gårdens vimpel hänger där.

**Lagningarna, tornet och snåret är också inne** (`sim/Military/GameState.Hero.cs`). De gäller alla matcher, utom tornet som kräver valet. Mätt med spelets egna regler:

- Gubben står sig mot två räfsor i 92 strider av 100, mot tre i 67, mot fyra i 33 och mot fem i 12 (1 000 strider var). Målet var 91, 66, 35 och 13.
- Åtta räfsor håller platsen mot elva i 52 av 100 med gubben bredvid sig och i 80 med honom i tornet (400 strider, ±5). I det grova provet var det 54 och 88.
- Snåret avgör 32 matcher av 100 på Grannarna med platser och 34 utan. På Slätten är det 27 mot 34 (200 matcher, ±7), så den mäts om när platserna där är färdiga och datorn själv går till dem.

Fem saker bestämdes under bygget:

- *Käppen håller honom kvar.* Förut gick han hem av sig själv så fort skotten var slut, också mitt i en order. Nu gör han det bara när han inte har något att göra, ingen fiende syns, han inte står vid en plats och stugan är högst 25 rutor bort, som slangbellorna med sin loge. Sedan går han tillbaka.
- *Hemma laddar han om också när det finns skott kvar,* och varken laddar eller vilar medan han slåss där.
- *I tornet stannar han* tills någon säger till, också när en fiende går förbi eller skotten är slut. Där uppe slår han med käppen på den som kommer intill.
- *Kyrktiden gäller honom som alla andra.* Då står han still, också med en order.
- *Varslet tiger om gubben i en match med platser,* så länge han inte ska ta ett hus. Annars sa det till varje gång grannens gubbe gick förbi på väg till en plats.

**Egenskaperna och fickan är inne** (`GameState.Tricks.cs`, `GameState.Slings.cs`). Så mycket är var och en värd i rätt ögonblick, för gubben och tio räfsor mot räfsor (400 strider per tal), räknat i räfsor till som de klarar i snitt:

| Egenskap | Värd | |
| --- | --- | --- |
| Termosen | 1,0 | För tidigt: 0,2 |
| Visselpipan | 0,8 | Med en hund 1,0 och med tre 1,5 |
| Vedslungan | 0,7 | 15 kast, varav 5 träffar |
| Skolklockan | 0,7 | Mot en stormning 1,2 |

Beslutet säger ungefär en man för varje. **Skolklockan når fem rutor och de står på led i sju sekunder**, i stället för fyra och fem som i förslaget. Med de talen var den värd noll: Algot måste lämna sin plats bakom de sina för att ringa, och det kostade lika mycket som det gav. Den styrande sessionen bestämde det den 27 december 2026, medan Aron sov; de första talen stod i förslaget han godkände. Mätt med `platserna skolklockan` (200 strider per tal, ±0,1):

| Rutor | Sekunder | Jämn strid, ringer där han står | Fienden stormar, ringer där han står | Fienden stormar, ringer bredvid främsta raden |
| --- | --- | --- | --- | --- |
| 4 | 5 | 0,1 | 0,4 | 1,0 |
| 5 | 5 | 0,5 | 1,1 | 1,1 |
| **5** | **7** | **0,7** | **1,2** | **1,1** |
| 6 | 7 | 0,9 | 0,7 | 1,8 |

Sex rutor når nio eller tio på en gång i en jämn strid och är värda nästan två man mot en stormning, och det är för mycket. Med fem är det ungefär fem av tolv till sjutton stormare som ställer upp, resten slår till, och klockan går att använda igen först efter 90 sekunder.

Sju saker bestämdes under bygget:

- *Vedslungan* når sju rutor, kastar var tredje sekund och träffar ungefär en gång av tre. Den kastar bara på soldater, och den är inte i vägen för någon. En fiende som står intill välter den, och då får Algot bygga en ny direkt.
- *Visselpipan* hörs fyrtio rutor. Är Holger hos grannen stannar hundarna hemma och vaktar. Annars springer Major till fienden närmast Holger, och de biter soldater i femton sekunder. Gruppens egen stormning har de kvar.
- *På led* står bara de som går, rider eller kör: soldater, kaffedrängar och Holger. Den som arbetar på gården bryr sig inte. Den som blir slagen står ändå kvar, och Holger kan inte blåsa eller bjuda på kaffe medan han står där.
- *Smällarna* kostar djuren 15 humör, och hönsen det dubbla. Suggorna, Rosa och hästen räknas som djur.
- *Dragspelet* gäller alla egna omkring honom, också bärarna, och också i en marsch där grupperna håller samma takt.
- *Det han tappade* får hans egen gubbe också ta upp. Den som redan har något i fickan låter det ligga.
- *Ingen går hem bara för att gubben gör det:* den som har mindre än tio humör kvar har ett kvar efteråt.

Trycker man när ingen har nytta av den händer inget, och knappen säger varför.

**Ett gammalt fel rättades på vägen:** ett hus med stig på alla sidor om dörren gick inte att ta. Soldater ställer sig inte på stigar, så hela gruppen stannade två rutor bort, och där tar ingen ett hus. Nu ställer sig en av dem intill dörren ändå.

**Gubben tar inte grannens hus.** Han försvarar och återtar gårdens egna, som förut. Det är samma regel som i snåret: gubben tar platser, folket tar hus. Utan den gick matchen att vinna på två och en halv minut: skicka gubben rakt på datorns stuga, slå den andra gubben vid dörren och stå där i 20 sekunder. Så ofta lyckades det inom en kvart, i 120 matcher mot normal och svår på Slätten, Skogstjärnen och Grannarna:

| | Vunna genom rusningen |
| --- | --- |
| Före F53, när gubben gick hem efter sex skott | 5 av 120 |
| Med käppen (1a) | 74 av 120 |
| Med regeln | 0 av 120 |

Den styrande sessionen sade ja till regeln den 27 december 2026. **Aron har inte sett den än.**

**Den som har skjutit slut följer inte med en fiende över kartan.** Gubben och slangbellepojkarna som stod på vakt utan skott följde efter så länge fienden var inom det skotthåll de inte hade. Nu släpper de den efter åtta rutor, som räfsorna.

**Reglerna**

- **Algot och Holger tar platserna, ingen annan.** Gubben står där i 20 sekunder utan någon fiende inom sex rutor. Då hissar han gårdens vimpel, och den hänger kvar tills grannens gubbe byter den. Soldater kan vakta men inte ta.
- **Tre slags platser betalar litet, en gång om dagen.** Kvarndammen klockan 5 (4 abborrar), Hållplatsen klockan 9 utom på söndagen (3 koppar kaffe) och Dansbanan klockan 19 (3 humör till alla). Är gubben där just då får han en sak i fickan: en rökt abborre, en påse smällare eller dragspelet.
- **Jakttornet betalar inget, men gubben skjuter därifrån.** Det tas som de andra. Den gubbe vars vimpel hänger där kan klättra upp: 8 rutor i stället för 5, och ett nytt skott var femte sekund. Bara gubben får stå där, lika för båda. Med Bara det man ser är vimpelns synvidd 14 rutor, som vedtravens, och vid de andra platserna 6. När allt syns är det skotten som är nyttan. Åtta räfsor med gubben bredvid håller mot elva i 54 strider av 100, och i 88 med honom i tornet.
- **Gubben är värd ungefär tre räfsor.** Ett salthagelskott kostar den andra gubben 30 humör i stället för allt, han går alltid när man säger till, han får tillbaka sitt humör på farstukvisten på en minut, och han har en käpp när skotten är slut. Går han hem sur är han borta som i dag.
- **Fyra egenskaper som man trycker på.** Algot har skolklockan och vedslungan, Holger visselpipan och termosen. Inga påslag som bara finns där, inga poäng och inga nivåer.
- **Ett val för matchen, på från början.** Kampanjens kartor har inga platser. Lagningarna och egenskaperna gäller alltid.

**Var platserna ligger**

- **En i var fjärdedel av kartan:** två som betalar och två jakttorn. Varje gård har en av varje nära sig och en av varje snett emot, på grannens sida. Ingen ligger på mittlinjen. Hallonbacken, för fyra, har fyra av varje.
- **Aron valde par snett emot varandra och platser med lika lång marsch.** Det andra gick inte ihop med att komma bort från mittlinjen: våra kartor är speglade, så där lika långt är lika långt hamnar platsen alltid på den, också ute vid kanterna. Med två sådana platser låg 29 av 100 möten mellan gubbarna en bit från mittlinjen, och med en i var fjärdedel 65. Därför är alla platser par.
- **Rättvisan mäts på två sätt.** `SkirmishMapTests` får kräva att gubbens väg till alla platser tillsammans är lika lång för alla gårdar, på tio procent när. Sedan ska `startplatser` ge 45–55 procent per startplats och 40–60 för Torpet, som i dag. I det grova provet vann gården i väster 51 av 100 på Grannarna, 50 på Slätten och 57 på Myrbäcken (±7), så Myrbäckens lägen ska mätas om. Skogstjärnen och Hallonbacken är inte mätta.

**Snåret ska avgöra lika ofta som förut**

- **Gubben räknas inte alls i snåret.** I dag kan han inte hålla det, men tiden stannar när han står där. Med det första utkastet avgjordes 18 matcher av 100 där i stället för 36. När gubben inte räknades blev det 29, och med de nya lägena 38 (200 matcher var på Grannarna, ±7). Djuren står i vägen som förut.

Mätt med `dotnet run --project sim.cli -c Release -- platserna`, som inte ändrar något i spelet.

## 2026-12-27: Sikten, ett val för matchen (F50)

Aron den 27 december: "terrängen och ursprungs gårdarna syns från början, men att nu byggnader och väg syns först när dom setts [...] Enheter syns bara när man ser dom och några sekunder efteråt. Det man inte ser ska då alltså inte vara svart, utan bara lite skuggat". Så här fungerar det. Talen står i `data/sikt.json`. Med och utan i bild: `docs/granskning/sikten/ark.jpg`.

- **Valet heter Sikt:** *Allt syns* (som i dag, förvalt) eller *Bara det man ser*. Det står under Nytt spel och Regler, och i lobbyn väljer värden för alla. Kampanjen har alltid Allt syns.
- **Vem som ser:** folk, soldater och djur sex rutor, färdiga hus åtta, Sixten och Major tolv och vedtraven fjorton. Lagkamrater delar sikt. Den som är inomhus ser inget själv, det gör huset. Skog och höjder skymmer inte.
- **Marken minns man:** allt som stod på kartan när matchen började syns från början. Det som någon annan bygger, trampar, odlar eller river syns när någon av mina ser rutan, och står sedan kvar i bilden som det såg ut då. Varorna i husets bild och högarna på gården är likadana: de visar det man såg sist, och ingenting i ett hus man bara vet finns.
- **Folk minns man inte:** den som går ur sikte syns i fyra sekunder till. Den som slåss med någon av mina syns alltid.
- **Det man inte ser är skuggat,** inte svart: en tunn, blek lavering över kartan. **Kanten är skarp,** med ett smalt mörkare streck som där akvarell har torkat. Först var den mjuk, och då gick det inte att säga vad som var osett och vad som var ett moln: båda var mörkare fläckar med luddig kant, och marken har egna. Kanten ligger stilla när molnen driver, och glider undan när någon kommer gående. Skuggan är grå och inte blå, för då såg den ut som en sjö. `docs/granskning/sikten/gransen.jpg` visar den i fyra ljus, och `tools/siktkant.py` mäter den. Ur skorstenarna hos någon annan ryker det bara medan man ser huset, och ljud därifrån hörs inte.
- **Skuggan är 38 procent.** Aron samma dag, om tre styrkor bredvid varandra (`docs/granskning/sikten/styrkor.jpg`): "Kör på 38." Den var 51 först. Kanten är nästan lika tydlig: färgskillnaden tvärs över den är 22,4 på dagen, 23,5 på kvällen, 10,5 på natten och 16,8 i regn, mot 23,8, 25,7, 11,9 och 18,9 vid 51. Ett molns kant är mellan 1,1 och 3,7. Talet är `shade_percent` i `data/sikt.json`, och det går att ändra utan att gamla matcher slutar gå att öppna.
- **Order:** man kan inte anfalla den man inte ser, och inte ett hus man aldrig har sett. Är huset man minns borta går de dit och tittar. Försvinner gruppen de följer efter går de dit den sågs sist.
- **Hallonsnåret är för alla:** vem som håller det och hur lång tid som är kvar syns alltid, för det kan man förlora på. Vilka som står där syns först när man ser dit.
- **Valet är kvar.** Aron den 27 december: "Behåll valet för sikten med, med Allt syns som förval".
- **Vedtraven är utkiken.** Aron samma dag: "Ja, låt vedtraven vara utkik". Den ser fjorton rutor (`per_house` i `data/sikt.json`), längre än alla andra, och kostar tre brädor och en sten. Båda gårdarna får ha hur många de vill. Hundkojan hade passat sämre, för Torpet får ha en och Storgården tre. I bild: `docs/granskning/sikten/utkiken.jpg`.
- **Ändrat den 28 december: bara medan vedkastaren är på plats** (överst i filen). Så här var det först:
- **Den ser lika långt utan vedkastare,** och därför säger rådgivaren inte att det fattas en. En vedkastare kostar ett verktyg, en kopp kaffe och en som kunde ha blivit rekryt. Den låtsade nybörjaren som skaffade en vann 63 procent av 200 matcher på Grannarna, och 72 utan. Vill man att den ska kasta också utbildar man en från vedtravens egen sida.
- **Rådet säger att den ska stå vid landsvägen, halvvägs till grannen.** Det kommer efter rådet om rekryterna. Kom det före vann den som struntade i vedtraven 44 procent av matcherna på Grannarna, och nu 65: medan ett råd väntar på att bli gjort säger rådgivaren inte nästa.
- **Man ser hur långt den ser** när man ställer ut den eller väljer den: en streckad ring på marken och på minikartan, och en rad vid huset. På telefonen är det raden som syns, för där är ringen större än skärmen.
- **Varslet om anfall kommer när någon av mina ser armén,** och det är sent, för arméerna springer på landsvägen: ungefär tjugofem sekunder från gård till gård på Grannarna. Så lång tid är det från varslet till det första slaget, i 400 matcher på varje karta där en låtsad nybörjare möter datorn på normal och bygger vedtraven när rådet säger det. Grannen kom till gården i ungefär var tredje match på Grannarna och var fjärde på Myrbäcken, och det är de som räknas. De två högra spalterna är samma matcher: där räknas ut när varslet hade kommit om vedtraven inte hade stått där.

| | Allt syns | Med vedtraven | Samma matcher utan den |
| --- | --- | --- | --- |
| Grannarna, hälften av gångerna | 67 s | 26 s | 11 s |
| Grannarna, minst en kvart minut | 100 % | 85 % | 37 % |
| Grannarna, minst en halv minut | 98 % | 38 % | 35 % |
| Myrbäcken, hälften av gångerna | 95 s | 84 s | 83 s |
| Myrbäcken, minst en kvart minut | 100 % | 80 % | 70 % |
| Myrbäcken, minst en halv minut | 100 % | 71 % | 66 % |

- **Vedtraven tar bort de riktigt korta varslen, men ger sällan en halv minut.** En fjärdedel av varslen på Grannarna kom mindre än fyra sekunder före det första slaget utan den, och mindre än arton med. Längre än så går det inte att komma med synvidden: grannen har inte långt att springa. Tio rutor närmare hemmet ger den ungefär lika mycket (22 sekunder), så det är inte noga var den står. Den togs av grannen före anfallet i sju matcher av hundra.
- **Storgården får kortast tid.** På Grannarna får den en halv minut i 23 procent av gångerna och Torpet i 67. En kvarts minut får den i 93 procent, mot 24 utan vedtraven.
- **Sixten eller Major hemma ändrar inte varslet.** Husen runt omkring ser redan lika långt, så varslet kommer inte senare när de är ute och går.
- **En ny spelare har en rimlig chans med regeln på.** Den låtsade nybörjaren vinner 70 procent mot 73 med Allt syns på Grannarna, och 81 mot 83 på Myrbäcken. Det är inom slumpen. Den bryr sig inte om varslen, så det säger inget om hur bråttom det känns.
- **Den som tar ett förråd får veta hur många grannen har kvar,** också de som ingen har sett. Annars vet man inte att det finns något att leta efter.
- **Datorn ser allt** i den här versionen, och det står i Gårdsboken. Den spelar precis som förut.
- **Vilda djur, det gömda och vädret** är som vanligt. Lyfter kråkorna i skogen kan det vara någon där.
- **I en repris** visar Byta ögon den spelarens sikt, och den som bara tittar ser allt. När matchen är avgjord syns allt.
- **Med Allt syns räknas och sparas ingenting.** Kontrollsummorna är desamma som förut, så gamla sparfiler och repriser går att öppna. Därför ingår `sikt.json` i summan bara när regeln är på.

## 2026-12-27: Gårdsboken, kampanjen och slutet på telefonen (F45, del sex)

- **Gårdsboken har kvar listan och sidan bredvid varandra.** I förslaget skulle listan komma först och sidan sedan, för att två spalter skulle bli för smala. Bladet är 753 enheter brett på måltelefonen, och det räcker till fem bilder i rad och en sida som går att läsa. Då ser man vad man slog upp och kan trycka på nästa.
- **Slutscenens text står bredvid bilden.** Under bilden krympte allt till två tredjedelar. Nu är texten lika stor som på en dator, och bilden är nästan lika stor som den var.
- **Dagboken rullar** i stället för att delas i två blad. Då syns det som hände och siffrorna samtidigt.
- **Tidningens knapp har en egen rad under arket**, som på berättelsens sidor. Först låg den kvar ovanpå, för raden tar en sjundedel av höjden, men då skymde den en annons tills man rullade.

## 2026-12-27: Flera spelare på telefonen (F45, del fem)

Lobbyn är 1 000 enheter bred på en dator. Telefonens skärm är 898, så den krymptes, och då var knapparna 3 till 5 mm höga.

- **En flik för varje sak, och hela skärmen.** Spelare, Karta, Regler, Bjud in och Prata. Ett steg i taget, som i en guide, hade gömt vem som sitter vid bordet medan man väljer karta. Det som startar matchen är inte en flik: Lämna och Starta, eller Klar, syns alltid.
- **Fliken Prata räknar det man inte har sett,** för på telefonen syns inte raderna bredvid bordet.
- **Ett val visas aldrig för den som inte får göra det.** Gästen har inga flikar för reglerna och inbjudan. Kartan får gästen titta på.
- **Lådan går in när man skriver.** Bägge ryms inte, och det är det de andra säger man vill se just då. Rådgivaren går undan på samma sätt för rutan med varor till laget.
- **Datorns lobby är orörd,** punkt för punkt. Samma bord ritas av samma kod: `LobbyTable` tar emot vilka delar som ska vara med, och på en dator är det alla.

## 2026-12-27: Med fingrarna är porträttet rådet, och tassen är Sixten (F49)

Aron ville läsa rådet på telefonen, men trycket på porträttet valde också Sixten, och skylten "Tryck dit Sixten ska gå" låg kvar tills den stängdes. Före och nu i bild: `docs/stilprov/f49-portrattet.jpg`.

- **Ett tryck på porträttet visar rådet, och nästa lägger undan det.** Det väljer ingen. Är Sixten eller Major redan vald släpper trycket honom, och skylten försvinner.
- **Tassen är en flik på bubblan**, sju millimeter på telefonen. Den väljer honom, flyttar kameran till honom och lägger undan rådet. Den syns inte medan han är bortjagad. Ett tryck på figuren på kartan väljer honom som förut.
- **När ordern är given släpps han**, också från minikartan. Ett ärende i taget är det vanliga, och annars hade skylten fått stängas efter varje. En grupp är fortfarande vald tills man släpper den.
- **Den som trycker innan något har sagts får en rad ändå**, för tassen sitter på bubblan. Raderna heter `tyst` i `data/radgivare.json`. Den som själv ber om rådet får det också under en strid.
- **Datorn är som den var.** Där lägger valet ingen skylt över kartan, så ett klick kan göra båda sakerna, och vill man inte skicka honom märks det inte. Med en mus på plattan är han vald tills man släpper honom, som på datorn.
- **Rådgivaren väntar som förut** tills kartan har varit fri i tio sekunder. En bubbla som man själv tar fram räknas som text över kartan.

## 2026-12-27: Det gömda tränger sig inte på, och råden kommer glesare på telefonen (F49)

(Avslöjar en sak ur `docs/gomt.md`.) Aron spelade på sin telefon och tyckte att radions rader mest var störande, för en ny spelare på en liten skärm med mycket annan text. Så här många texter kom av sig själva under de första femton minuterna, i snitt av tolv matcher med en låtsad nybörjare som ofta tittar på stugan:

| | Texter | Text över kartan | Två på en gång | Som längst fritt |
| --- | --- | --- | --- | --- |
| Telefonen före | 52, varav 30 från radion | 40 % av tiden | 66 s | 42 s |
| Telefonen efter | 20, ingen från radion | 25 % av tiden | 4 s | 2 min 47 s |

- **Radion talar till den som lyssnar.** Man ska ha zoomat in på fönstret, inte ha något valt eller något att läsa, och vänta i tolv sekunder. Den säger två rader per speldag, tidigast efter tjugo minuter, och tystnar så fort ett råd eller en lapp kommer. Valsen hörs som förut och är ledtråden. Samma regler på datorn, plattan och telefonen.
- **Flygplanet väntar tills det är fritt** och kommer efter de första tjugo minuterna. Annonserna börjar också då.
- **Berättaren säger inget om det gömda.** Älgen som går genom en strid står bara i loggen, för raden låg över kartan mitt i striden.
- **På telefonen kommer ett råd först när kartan har varit fri från text i tio sekunder.** Varningarna väntar aldrig. Förut kom tio av de tjugo råden mindre än tio sekunder efter det förra, och nu nästan inget. Råden är i stort sett lika många, men de sista kommer senare: den som spelar snabbt har hört 18 olika efter en kvart i stället för 20. De två första minuterna är fortfarande tätast, med text över kartan ungefär halva tiden. Nybörjaren vinner lika ofta i telefonens takt (`nyborjare --telefon`, 200 matcher på Grannarna och 200 på Slätten): 70 och 84,5 % på normal mot 71,5 och 73 på datorn, 98,5 och 98 % på lätt mot 97,5 och 97,5. Datorn och plattan är som förut.
- **Ett råd som nyss sades hörs inte en gång till för att något annat kom emellan.** Rådet om brödet sades två gånger på 25 sekunder i nästan varje match. Upprepningen räknas fortfarande, men den är tyst, på alla skärmar. Först fick rådet vänta på sin tur i stället. Då kom nästa råd senare, och nybörjaren vann tre till fyra procentenheter färre på lätt. Nu är de 800 matcherna exakt desamma som före ändringen. Rådgivaren är inte en del av matchen: kontrollsummorna, reglerna (version 31) och sparfilen är också desamma.
- **Med fingrarna är det första trycket på ett hus spelets, och nästa på samma sak når det gömda.** Förut nådde inget tryck fram på plattan och telefonen. Reglerna står i `docs/gomt.md`.
- **Orden i råden är orörda.** De är desamma på telefonen som på datorn, och kortas inte. Aron, om förslaget i `docs/stilprov/f49-raden-korta.jpg`: "Råden vet jag inte vad du rekommenderade men de ska vara samma tycker jag."

## 2026-12-27: Skarpa hus på plattan och telefonen

Aron om telefonen: "Tycker att byggnader ser rätt suddigs och oixlihs ut när man zoomar in, mr bärare och vedtravar som är tillfälliga skarpa? Ser inte så snyggt ut, går det att ordna?" Och om vad som ska gälla från början: "Fulla ska nog vara default iaf tycker jag." Före och efter i bild: `docs/granskning/skarpa_hus/ark.jpg`. Datorn är orörd.

- **Alla bilder är hela från början**, på både plattan och telefonen. Lätta finns kvar som val. Den som hade Lätta sparat får Fulla nu, för det skrevs på varje platta utan att någon hade valt det.
- **4 GB räcker.** I den längsta matchen, med alla bilder inräknade, var 1 092 av 3 624 MB lediga i en emulator med 4 GB, och spelet gick fortfarande när 1 800 MB till hade tagits (`docs/surfplatta.md`, Bilderna och minnet). Ingen har provat det på en riktig platta.
- **Husen och träden är hela också med Lätta.** De är ritade med två punkter per enhet, och hälften räcker inte ens utan att zooma. Folket och djuren har nästan fem. Därför såg bärarna skarpa ut bredvid suddiga hus. Bara husen hade kostat 58 MB mindre, men då stod skarpa hus i en suddig skog.
- **Spelet frågar inte hur mycket minne som finns.** Godot svarar inte på det på Android: emulatorn sade noll. Ett förval efter minne hade gett telefonen de suddiga husen igen, och det syntes först i emulatorn.

## 2026-12-27: Skuggorna vid husen, och varor som bara var målade

Aron spelade på sin telefon och såg tre saker: bagarstugans skugga var bara en kontur, stolar och skottkärror hade ingen skugga alls, och bröden hängde kvar hos bagaren när det inte fanns något bröd. I bild: `docs/granskning/skuggor/` och `docs/granskning/varor-i-bilden/`.

- **Konturen var kullen.** På den sida av en kulle som solen inte når är marken redan mörkare, och en slagskugga som föll där lade inget till, utom i kanten. Det var likadant på datorn, och för alla hus och träd. Nu syns skuggan också där, tunnare än på solsidan.
- **Sakerna på gårdarna kastar skugga.** Allt som står på marken i ett hus bild mäts en gång, när bilden ritas (`art/kit/kast.py`), och blir några enkla skivor som spelet räknar skuggan ur, på samma sätt som för husen. Den vrider sig med dagen. Inget är målat, och den mjuka fläcken under sakerna är kvar: den är där de möter marken. Detsamma gäller det som sticker upp ur husen, som bakugnen, silon och klockstapeln, och varuhögarna.
- **Runda saker har skuggan runt foten.** Ett kar eller en hög står med foten mitt under sig, och skuggan räknades först som om hela saken stod bakom den. Barkhögen vid garveriet såg då ut att ha en buske bakom sig. Nu är skuggan så djup som saken är ritad. I bild: `docs/granskning/skuggor/runda-saker.jpg`.
- **Boden och kvarnen kastar sin skugga från marken.** De står på stenar och på en bock, och skuggan räknades som om loftet och kvarnhuset stod på marken bakom.
- **Kvarnens vingar har ingen skugga.** De snurrar, och en skugga som snurrar över gården drar blicken till sig mer än den säger.

**Det som ser ut som en vara är en vara.** Alla hus är genomgångna. Regeln är nu:

1. Det som ligger på en hylla, hänger på en krok eller står i en port följer lagret, en sak för varje. Högen vid dörren får det som inte ryms, så tar man ihop bilden och högen är det alltid rätt antal.
2. Säckar, bräder och annat som bara låg på gården är borta ur bilden. Där visar spelets egna högar redan vad som finns.
3. Det som såg ut som en vara huset inte har är utbytt eller borta.
4. Hinkar är tomma, och en mjölkkanna står bara där det finns mjölk. Regntunnor, krukor, verktyg och det som sitter på taket som skylt är inredning.
5. Den halva traktorn, den halva ångpiskan och stocken i sågen syns medan någon arbetar med dem.
6. Byggplatsen har inget målat virke. Det som har burits dit ritas av spelet.

| Hus | Följer lagret | Borttaget eller utbytt |
| --- | --- | --- |
| Bagarstugan | fyra knäckebröd på stången | säckarna, veden och brödet på pallen |
| Köket | fem pannkakor på fatet, fyra burkar sylt | hallonlådan, äggen och mjölkkannan på gården |
| Slakteriet | fem korvar på ställningen | veden |
| Bryggstugan | | flaskbackarna |
| Rosteriet | | säckarna och bönorna |
| Kvarnen | tre säckar mjöl i porten | säckarna på gården |
| Vedboden | fem lager ved i skjulet | den huggna veden på gården |
| Skogshuggarkojan | fem stockar | |
| Sågboden | fem stockar timmer, fem varv bräder, stocken i sågen | |
| Stenröjarboden | fem stenar, tre på släden | |
| Skrotboden | tre högar i skjulet, kugghjulet och kitteln (Storgården: sänggaveln) | |
| Smedjan | två högafflar mot väggen | skrothögen och järntackorna |
| Snickarboden | fem bräder i halvtaket, två räfsor i porten | bräderna på gården |
| Stickstugan | fem mössor på trädet | ullen (garnkorgen är inredning) |
| Garveriet | två skinn i ramarna, fem läder under taket | |
| Uppfinnarverkstan | vedkatapulten eller ångpiskan som byggs | bräderna, högaffeln |
| Maskinhallen | traktorn eller höskrindan som byggs | järnet, bräderna |
| Åkern | fem kärvar i skylen, fem säckar potatis i porten | kärvarna och säckarna inne i boden |
| Ängen | tre lager hö i boden, två på hässjan | hötappen utanför |
| Bärplockarstugan | fem hallon och tre kart i korgarna | |
| Fiskeboden | fem abborrar i lådan | |
| Hönshuset | fem ägg i korgen | säcken |
| Gåshagen | | äggen och säcken |
| Svinstian | potatisen i tråget | lådan |
| Fårhagen | hö i häcken och skjulet, fem ulltappar i korgen | |
| Ladugården | hö i krubban och luckan, fem kannor på pallen | |
| Mjölkpallen | fem kannor mjölk, två burkar kaffe | |
| Kafferepet | en portion av varje mat på bordet, dricka i tunnan | tårtan och bullarna, som inte är varor |
| Lillstugan | kannan, när det finns kaffe att betala skolan med | bullarna |
| Logen | räfsor och högafflar i halvtaket, fem lock på väggen | säckarna, veden, lösa redskap |
| Boden | hyllorna, säckarna och det på gården, en av varje sort | |
| Stugan | vedtraven och mjölkkannan | |
| Lanthandeln | | säckarna, kannorna och cykeln. Lådorna har blommor, och skyltfönstret är inredning |

Brunnen har tomma hinkar. Hundkojan, vedtraven och mangårdsbyggnaden hade inget sådant.

- **Ett hus som är taget, byggs eller rivs visar inga varor i bilden.** Det tagna är tömt, och vid en rivning ligger allt på gården. I menyerna, bilderna i byggfliken och Gårdsboken är huset fullt, så att man ser vad det gör.
- **Bilderboken och kartbordet har samma hus.** Tretton bilder i boken, tidningens bild om mobiliseringen och kartan ritar spelets egna hus och är omritade med samma kod (`husmatt.hel`), med fulla lager. Hallonlådan, äggen och mjölkkannan vid köket, lådan vid svinstian och säcken vid hönshuset är borta där också. Kvarnens vingar hör nu till husets rörliga delar, så kvarnen har dem på kartan och i häftet.
- **Reglerna är orörda.** Bara vyn läser lagren. `PaintedGoodsTests` vaktar att varje målad vara är något som huset verkligen har, och `python3 art/varuprov.py` listar dem och ritar alla hus tomma och fulla.

## 2026-12-27: Låset säger varför, och huset väntar på sin elev

Två frågor från Arons prov på telefonen: varför kaffet är spärrat på kafferepet, och om det går att se på en byggnad att den saknar arbetare. Reglerna och kartan är orörda. I bild: `docs/granskning/sparrat-kaffe/ark.jpg`.

- **En vara som är spärrad från början säger varför** tills någon har rört låset. Raden är `blocked_why` i `data/buildings.json`. Efter det står det som förut att varan är spärrad, för då är det spelarens eget val. Katapultens ved förklarade sig redan och är orörd.
- **Ingen skylt på taket.** En mössa på papper över de hus som står utan arbetare provades och ströks på Arons ord: "Vill inte förfula den vackra grafiken med en massa skyltar på byggnaderna". Det räcker att det syns när man klickar på huset. Raden "Ingen bagare" och knappen Utbilda syns på telefonen utan att rulla.
- **Står en elev i kön till huset säger dess sida "Väntar på sin elev"** i grått i stället för rött. En elev räknas till ett hus, det närmaste, för det är dit den går (`Staffing`).
- **Knappen Utbilda är grå bara när just det huset har en elev på väg.** Förut räckte det med en bagare i kön för att låsa den på alla bagarstugor. Går den som står i kön till ett närmare hus säger rutan vid knappen det.

## 2026-12-27: Menyernas sidor är delade i flikar på telefonen

Uppdraget var 7 mm att trycka på och text som går att läsa på en armlängds avstånd, med datorn och plattan som de är. Före och efter i bild: `docs/granskning/telefonens-menyer/ark.jpg`.

- **Flikar i stället för ett steg i taget.** Den som bara vill spela trycker på Nytt spel och Starta, som förut. Med steg hade det blivit fyra tryck varje gång. Starta ligger därför på samma ställe i alla flikarna.
- **Sidan tar hela skärmen, och menyn går undan.** Bredvid menyn blev det kvar drygt 500 enheter, och ett blad som ska vara 640 brett måste då krympas.
- **Provet mäter i millimeter** (`smatt`), för det är fingret som är lika stort. Det går i `slumpklick.py sidor --telefon`, så en ny knapp som är för liten märks.
- **Lika många millimeter med storleken Liten.** Där är en enhet mindre, och lådans rader var 6,4 mm. Nu räknar `Phone.Finger` med storleken, så menyerna och lådan har samma mått. Kvar i Liten: de tre knapparna i raden överst är 6,2 mm (del fem), och rutorna i Stugan och Lillstugan är höga nog men 6,1 till 6,5 mm breda, för fem i bredd får inte mer plats.
- **Raden Nya versioner finns på plattan och telefonen också,** nu när apk:n läggs i utgåvan. Mätare är kvar. Plattans blad Inställningar är därför en rad längre och knappt fem procent mindre. I övrigt är plattan och datorn lika punkt för punkt.
- **Huvudmenyn ryms utan att rulla, också med en match att fortsätta och en ny version.** Knapparna är redan så små de får vara, så skylten ger plats: den blir lägre, och med storleken Stor och en ny version är den borta. Den egna versionen står inte kvar när raden om den nya är framme. Bara raden om att spelet stängdes oväntat får menyn att rulla. `slumpklick.py sidor` provar det nu på telefonen också.
- **Fröet är borta på telefonen** (Aron, 28 december). Ingen spelare saknar det där, och varje match får ett slumpat. På datorn och plattan ligger det kvar bakom Mer.
- **Lobbyn görs om i del fem.** Den har fått de högre knapparna för kartan, starten och hur man vinner, för de byggdelarna delar den med Nytt spel. Bladet krymps därför lite mer tills dess.

## 2026-12-27: Den som ger upp är inte borta

Efter det första provet på telefonen frågade Aron vad det innebär att någon går hem och drar täcket över sig, och vem det är man förlorar. Reglerna är som förut: den som arbetar vilar i tre minuter och har yrket kvar, en soldat blir rekryt igen och ett djur kommer inte ut. Det nya är att spelet säger det. I bild: `docs/granskning/gav-upp/ark.jpg`.

- **Rådet säger vilka och vad som händer sedan.** "Bagaren och två bärare gick hem med tom mage. Om tre minuter är det arbete igen, och ingen behöver läras upp på nytt." Högst fyra yrken eller förband nämns, och resten blir ett tal. Tiden läses ur `food.mood.rest_seconds`.
- **En rad i minuten om samma sak.** Finns det ingen mat går det hem en var tjugofjärde sekund, och med ett namn i varje rad blev det fjorton i följd. Nu sägs den första direkt, och de som går den närmaste minuten samlas i nästa.
- **Den som kastades ut ur ett hus nämns inte.** Det var inte hungern, och varningarna ska alltid vara sanna.
- **Efter en strid nämns de två största förbanden,** och att det blir rekryter som ska rustas på nytt.
- **Huset väntar på den som vilar.** Där står "Vedhuggaren vilar i 3 min" i grått i stället för "är ute". Tas huset tillbaka från grannen medan arbetaren vilar står det likadant, och knappen för att lära upp en ny är borta så länge.
- **Personens sida säger när,** och raden om humöret och Gårdsboken säger att yrket finns kvar.

## 2026-12-27: Den trötta vakten

I det nionde speltestet stod vakten kvar i hallonsnåret tills den var trött, och grannen kom med utvilat folk. Reglerna är orörda, och kontrollsummorna är desamma.

- **Sixten och Major säger till när vakten i snåret har 70 procent av humöret kvar** (`TiredGuard`). Finns det utvilade hemma ber de spelaren skicka dit dem och mata de andra. Annars säger de hur man matar vakten, och nästa gång att det går att bygga ett kafferep intill. De tiger när vakten redan äter, och när kafferepet står så nära att den går dit själv.
- **70, och inte 60 som först var tänkt:** i matchen från speltestet kom rådet vid 60 en dryg halv minut före anfallet, och det tar nästan lika lång tid att gå mellan gården och snåret. Vid 70 kommer det två minuter före.
- **Den låtsade nybörjaren följer rådet, och vinner lika ofta som förut.** Med 400 matcher per läger och karta mot datorn på normal: 81 procent före och 83 efter på Myrbäcken, 74 och 73 på Grannarna. Skillnaderna ryms i slumpen. Den skickar redan allt sitt folk till snåret, och dess vakt är under 60 procent bara en sjundedel av tiden, mest just efter en strid. Rådet är alltså till för den som ställer en vakt och glömmer den, och om det hjälper en människa har ingen mätt.
- **Ett försök som såg ut att hjälpa gjorde det inte.** Med gränsen 70 och 10 sekunders väntan i stället för 20 vann nybörjaren 82 procent på Grannarna. Men väntan gällde alla råd, och utan det nya rådet blev det 83. Den vinner på att göra allt lite fortare, inte på att vakten äter.
- **Gårdsboken säger nu vad humöret är värt i en strid.** Det stod inte förut. En mätt räfsa tål tjugo slag från en annan, och en med 60 procent kvar bara tolv. I 160 slumpade slag med tjugo räfsor på var sida vann de som hade 71 procent inget mot dem som hade 86.
- **Två saker är uppskrivna och inte ändrade:** varslet som ibland kommer för sent, och att den som rustas sist vinner lite oftare (`docs/speltest.md`, Två mätningar efteråt).

## 2026-12-27: Hela huvudmenyn ryms i fönstret

Med både Fortsätt och Journalfilmen blev menyn för hög i vanlig storlek, och Avsluta och versionen hamnade utanför nederkanten. Före och efter i bild: `docs/granskning/huvudmenyn/ark.jpg`.

- **Raderna står så glest som fönstret räcker till** (`MenuFit`). Först går mellanrummen ihop, sedan blir knapparna lägre och sist skylten. Det räknas ur de rader som är framme, så en knapp till eller raden om en ny version får plats av sig själv.
- **Där allt redan rymdes är bilden lika punkt för punkt,** på datorn och plattan i alla tre storlekarna. Telefonen har sina egna mått och är orörd.
- **`menyprov` mäter menyn i Liten, Vanlig och Stor** och säger om något hamnar utanför. `python tools/slumpklick.py sidor` kör det med allt framme: en match med långt namn, raden om att spelet stängdes oväntat, filmen och en ny version.

## 2026-12-27: Handboken har fyra sidor om plattan och telefonen

Aron bestämde att Android är med i den första utgåvan. Det ändrar beslutet den 26 december att häftet inte skulle ha någon sida om fingrar.

- **Häftet är 36 sidor.** De fyra nya ligger mellan Sixtens råd och baksidan, så alla andra sidor har kvar sitt nummer. Fyra, för att ett häfte trycks med fyra sidor på arket; `BookletTests` säger till annars. I innehållet står de som en rad, för fler får inte plats.
- **Gårdsboken på datorn får en rad till under Råd,** På platta och telefon, och är annars densamma. Avsnittet Telefonen finns bara på en telefon och i häftet: med det också hade listan på datorn fått en rullist. På plattan och telefonen ligger avsnitten överst i stället för sist.
- **Greppen står i `data/handboken.json`** (`grepp`) och inte i koden, så att häftet och Gårdsboken har samma tabell.
- **Bilderna tas i plattans och telefonens egna fönster** (`FONSTER` i `art/handbok/skarmbilder.py`), 2000x1200 och 2424x1080.

## 2026-12-27: Fortsätt efter en seger, och eleverna som väntar på handeln

De två sakerna som var kvar efter det nionde speltestet. Reglerna är orörda.

- **Fortsätt erbjuder inte en match som är vunnen sedan den sparades.** Segrarna står i `vunna.txt` bland sparfilerna (`WonMatches`): uppdraget eller kartan, fröet, gårdarna och när. Ingen sparfil tas bort, de står kvar under Ladda. Den som börjar om uppdraget och går ut igen har en nyare fil, och den erbjuds.
- **En förlorad match räknas inte dit.** Där är det förra sparet just det man vill ha.
- **Rådgivaren säger till när eleverna väntar på en vara som handlaren inte kan betala** (`TradeWaits`). Förut räknades verktygen som på väg så fort bytet var valt. Handlaren lämnar den sista veden åt de andra husen, och har han väntat i 80 sekunder säger Sixten och Major vilket hus som tar den, och att den går att spärra där en stund.
- **Därför spärren, och inte en Vedbod till:** i matchen där det hände väntade vedhuggaren till den nya Vedboden i samma kö. Uppspelad igen med veden spärrad i Bagarstugan kom det första verktyget efter 45 sekunder i stället för drygt fyra minuter.
- **Den låtsade nybörjaren gör inte det här rådet,** för den kommer inte ihåg att låsa upp igen. Den vinner lika ofta som förut: 87 och 68 procent på normal (förut 88 och 68), 96 och 95 på lätt.

## 2026-12-27: Filmens femte tagning: skyltarna och tidningens bild (F8)

Aron om den fjärde: "Nu ser trailern ännu bättre ut, men vi är inte helt framme!" Klippningen är densamma. Det som är ändrat är fem skyltar och en bild.

- **En skylt till i det lugna:** *På Torpet är allt lugnt och stilla, precis som det alltid har varit.* Den ligger över stugan, efter att hallonen har visats och före gränsen. Klippet av Torpet är ett taktslag längre, så att den hinner läsas, och kafferepet ett kortare.
- **Efter kaffet:** *Efter påtåren fortsätter de som inte har tappat humöret att strida.*
- **Det som pågår samtidigt** börjar med *Under tiden skall gården skötas.* i stället för korna, och regnet har ingen skylt.
- **"Suggorna sadlas." är tillbaka,** som par till *Hönsen inkallas.* Aron: "det är lite roligt". Den går ut när suggorna har passerat. Hönsens anfall, Ångpiskan och traktorn har fortfarande ingen skylt.
- **De korta är godkända** som de är. Bara tidningens bild är ny i dem.
- **Tidningens bild under "Krig utbrutet vid hallonsnår" visar bara Storgården.** Aron: "är det torpets enheter, men dom står vid Storgården?" Fotot är en bit av bilderbokens bild. Där står vakten vid Torpets hönshus, men i utsnittet var hönshuset bortskuret, och då såg han ut att stå hos grannen. Nu är fotot ritat utan honom, och gässen, Holger, Major och hela mangårdsbyggnaden är med. Bilden i boken är orörd. Rättningen är gjord vid källan (`EGNA` i `art/berattelse/tidning.py`), så tidningen i kampanjen, journalfilmen och alla filmerna har samma bild.

## 2026-12-27: Filmens fjärde tagning: skarvarna, färre skyltar och hallonen i början (F8)

Aron om den tredje: "Trailern är bättre nu! Tycker fortfarande att det klippa lite plötsligt ibland dock och att övergångar mellan olika tempo/ljud är lite si sådär. Behöver heller inte ha skyltar för hönorna gör till anfall och ångpiskan sätts in, videon kan tala för sig själv. Gillade också förut att det var juli och hallonen vad mogna i introt eller vad man ska säga, som nu är borta." Bara filmen och verktyget: spelet är orört, utom att journalfilmen i det är den nya.

- **Varje skarv är genomgången för sig,** i bild och i ljud. Listan står i pull requesten, och reglerna i `docs/trailer/README.md` under Skarvarna.
- **Bilden och ljudet byter inte längre samtidigt.** Förut bytte låten i samma bildruta som bilden, och gårdens ljud kapades på en tjugondels sekund. Nu börjar nästa låt en till två sekunder före bilden eller klingar ut över den nya, och gården hörs en stund på båda sidor om sitt klipp. Verktyget säger till när ljudet hoppar mer än 3 dB vid en skarv.
- **Striden har fått ett lugn före sig och ett längre efter.** Leden står stilla mitt emot varandra utan musik. Klockan slår tre medan de ännu slåss, och kaffet är arton sekunder.
- **Kameran går långsammare,** och den står nästan stilla när bilden byts. Traktorn har inget eget klipp längre: den syns i uppmarschen.
- **Skyltarna i striden är borta utom en.** Hönsens anfall, Ångpiskan, suggorna och traktorn har ingen. *Slaget om hallonsnåret.* är kvar, för den är filmens kapitelrubrik.
- **Filmen börjar i hallonen:** *Småland i juli. Hallonen är mogna.* Sixten och Major sitter på var sin sida om snåret, och hallonen blir röda när färgen kommer. *Ingenting har hänt sedan midsommar.* är borta.
- **Brunnen, vedtraven och smeden är borta** för att de klipp som är kvar ska få längre tid på sig.
- **Slutskylten** har adressen till webbsidan, jerrhagen.github.io/hallonkriget.
- **I den korta är kafferasten och regnet borta.** Aron: "Kafferasten och framförallt den korta snutten med 'därefter regn' kändes konstiga". De är för korta där för att gå att förstå. Striden tonar ut i bild och ljud, och sedan kommer en enda lång bild utan skylt: Torpet fullt utbyggt, ur en riktig match, från stugan i kvällssol tills hela gården syns med lamporna tända. Den bär över till slutskylten. I huvudfilmen är kaffet och regnet kvar.
- **Huvudfilmen är 3 minuter och 9 sekunder** (förut 2.50) och den korta 57 sekunder (förut 51).

## 2026-12-27: Ett blad i menyn ligger still när man väljer

Aron spelade på telefonen och såg att hela Nytt spel ändrade storlek när svårigheten byttes. Före och efter i bild: `docs/granskning/nytt-spel/ark.jpg`.

- **Raden om det som är valt har alltid den plats som den längsta behöver.** Raderna för alla valen ligger på samma plats och bara den valdas syns (`ChoiceLine` i `game/Ui/MenuWidgets.cs`). Ingen har skrivit höjden för hand, så en ny text eller ett annat gränssnitt får rätt plats av sig själv.
- **Grannar står längst till höger,** i linje med bladets kant. Förut hoppade de undan när fröet kom fram.
- **`valprov` trycker på alla val i alla kombinationer** och säger om något på bladet flyttar sig. `python tools/slumpklick.py sidor` kör det på Nytt spel och faller om något gör det.
- **Lobbyn lämnas som den är** (Arons beslut 27 december 2026: "Det med lobbyn lät bra enligt era förslag"). Där får bladet växa när värden väljer kartan för fyra, för då kommer två platser till vid bordet. Med plats för fyra jämt vore det onödigt högt för två.

## 2026-12-27: Nionde speltestet, före en utgåva. Regelversion 31

- **Datorn bygger ingen gärdsgård som stänger in dess eget folk eller en egen soldat.** På Grannarna stängde den in sin traktor i den lediga rutan mellan Ladugården och Logen, och den stod där från minut 31 till matchens slut: en mur mitt på traktorn, som aldrig blev byggd, och en på var sida. Nu ställs ingen mur där en egen soldat står, och `WouldShutIn` räknar också soldater när datorn frågar. För spelaren är frågan densamma som förut: den som ställer sin egen traktor innanför muren kan köra ut den först. I alla matcher i `prestanda summor` är kontrollsummorna desamma som förut, men en sällsynt match blir en annan, så regelversionen är 31 och Brödgårdens repris är inspelad igen.
- **Ett hopp framåt i en repris räknas på en kopia,** som hoppen bakåt. Förut räknades den visade matchen vidare på en annan tråd, medan ljudet läste den varje bildruta. Det gav åtta fel i loggen i ett enda spel, och i de bildrutorna följde ljudet inte med. PR 185 rättade samma fel från ljudets håll, och den raden är kvar i `GameAudio`: medan hoppet räknas står gården still, och då ska den vara tyst. Den döljer inget, för `ReplayMatchTests` faller om den visade matchen rörs, vad ljudet än gör.
- **Rådgivaren ber om rekryter bara när de hjälper:** det finns en säng, och utrustningen räcker till någon som kan slåss. En slangbella utan kart räknas inte.
- **En vara som gården inte kan använda är inget att sakna.** Major sade att Ladugården stod stilla utan säd, till en häst som ingen kunde spänna för någonting: Maskinhallen fanns inte.
- **En rad böjer aldrig ett ord efter ett hus namn.** "Köket är tom" och "Ängen är tomt på folk" är omskrivna, och `HouseWordsTests` faller om det händer igen.

## Arons beslut 27 december 2026: zip-filen räcker för den första utgåvan

Frågan gällde en riktig installation för Windows. Aron svarade: "Zip-filen räcker för första utgåvan, installation kan vänta"

- **Spelet hämtas som en fil som man packar upp och startar.** Hur man gör, och hur man går förbi varningen första gången, står på webbsidan och i `docs/installera.md`.
- **En installation för Windows görs efter den första utgåvan.**

## 2026-12-27: Webbsidan där man ser filmen och hämtar spelet

Aron godkände den 27 december: "En sida för att hämta spelet är bra, jag godkänner att du fixar det!" Sidan ligger i `webb/` och läggs ut på jerrhagen.github.io/hallonkriget av flödet Webbsidan. Spelet är orört.

- **Länkarna skrivs in när sidan läggs ut,** inte av webbläsaren. Flödet frågar GitHub efter den senaste utgåvan, och går en gång till när en utgåva publiceras eller tas bort. Då fungerar knapparna utan JavaScript, besökaren frågar ingen annan server, och GitHubs gräns på 60 frågor i timmen från samma adress stoppar ingen. Priset är att sidan är ett par minuter efter.
- **Hellre den förra sidan än en som är fel.** Svarar GitHub inte, eller fattas en fil i utgåvan, stannar bygget och det som ligger ute är kvar. Bara ett klart besked om att ingen utgåva finns ger texten om den första.
- **En utgåva startar om flödet på main.** Utgåvan hör till en tagg, och Pages tar från början bara emot sidan från main.
- **Android får en knapp när apk:n ligger i utgåvan.** Då står det också att det är ett prov, att det kan gå långsamt och att det behövs minst 4 GB minne. Ligger den inte där säger sidan att det inte finns något för telefoner än.
- **Sidan hämtar inget från någon annan,** och webbläsaren vägrar om någon lägger dit det (Content-Security-Policy i `index.html`).
- **Handboken, typsnitten och filmen kopieras vid bygget** från sina platser i repot, så att de bara finns på ett ställe och sidan alltid har den senaste.
- **Filmen är huvudfilmen,** `docs/trailer/utkast.mp4`, som Aron godkände den 27 december ("Huvudfilmen är klar, slå ihop den"). Den hämtas först när någon startar den: den är på 24 MB, och många öppnar sidan på en telefon.
- **Bara det besökaren har nytta av står på sidan.** Aron om raden om filmens längd och storlek: "Behöver inte stå på hemsidan?" Den är borta, och med samma öga också utgåvans datum, handbokens storlek och en förklaring vid länken till koden. Spelets filer har kvar sin storlek på knapparna, för de är på runt 200 MB och hämtas ofta på en telefon.
- **Bilden över filmen är en ruta ur den:** Algot och Holger vid snåret, med Sixten och Major. Den visar vad kriget gäller, den har ingen skylt, och tårtan som hör till det gömda är bortskuren.

## 2026-12-26: Trädet som faller har sin skugga med sig

När ett träd fälldes försvann dess slagskugga i samma ögonblick som sista hugget föll, en knapp halv sekund innan trädet syntes luta. Det upptäcktes i filmen om spelet, där den långa morgonskuggan bara var borta.

- **Skuggan följer lutningen.** Den svänger in under trädet medan det faller, ligger längs det när det har landat och bleknar bort tillsammans med det (`FallingTree.AddCast`).
- **Det gäller varje träd och varje ljus,** också på plattan och telefonen. Så länge inget träd faller ritas precis samma sak som förut.

## 2026-12-26: Journalfilmen när spelet startas (F8)

Den korta filmen går första gången spelet startas, och sedan när man vill med knappen Journalfilmen i huvudmenyn. Ett klick, en tangent eller en handkontroll går genast vidare. Under Inställningar väljer man en gång, varje gång eller aldrig (Filmen vid start).

Fyra vägar vägdes mot varandra:

| Väg | Större att hämta | Starttid | Minne | Plattan och telefonen |
| --- | --- | --- | --- | --- |
| **Den färdiga filmen i paketet (byggd)** | 19 MB | Samma. Första bilden kommer efter 3,4 sekunder med och utan film, på en dator utan grafikkort. | Omkring 9 MB medan den går | Ingen film, ingen knapp och inget större paket |
| Spelet spelar upp scenerna själv | 0 | Varje klipp är en egen match som ska laddas, flera sekunder svart mellan klippen | Som en match, flera gånger om | Går inte |
| Hämta filmen från nätet | 0 | Väntan på nätet första gången, och ingen film utan nät | Samma | Drar surf |
| Ett bildspel av sex stillbilder med musik | 1–2 MB | Samma | Några MB | Går, men det är ingen film |

- **Menyn laddas först, och filmen läggs ovanpå.** Därför väntar den som hoppar över inte på något, och menyn är framme i samma ögonblick.
- **Att den är sedd sparas när den börjar,** inte när den är slut. Kan en dator inte visa filmen går nästa start rakt till menyn.
- **Bara när spelet startas på vanligt sätt.** Med argument (skärmbilder, prov, filmer) visas den inte, utom med `--meny=filmen`.
- **Den spelas inte på plattan och telefonen.** Paketet där är redan stort, och filmen är gjord för en bred skärm. Vill Aron ha den där är det den på höjden som ska med.
- **Den låter som menyn.** Filmens ljud är sänkt 6 dB och följer spelets volym.
- **Slutskylten i spelet har ingen adress.** Den som ser den har redan spelet.
- Filen är Ogg Theora i 1280 × 720, för det är det enda Godot spelar utan tillägg.

## 2026-12-26: Vad spelet heter när det beskrivs (Arons beslut)

Aron föreslog "värdekedjebaserad stadsbyggarstrategi i klassisk svensk akvarellidyll". Ur det kom två rader:

- **Med glimt:** Ett värdekedjebaserat grannkrig i småländsk bilderboksidyll. Den står på slutskylten i alla tre filmerna.
- **Sakligt:** Gårdsbyggarstrategi i realtid. Den står där repot beskriver spelet för någon som är ny: `README.md`, `docs/installera.md` och utgåvans text (`tools/utgava.py`).

## 2026-12-26: Filmen om spelet är tagen om (F8)

Alla tre filmerna i `docs/trailer/` visar spelet som det är nu. Bara vy och verktyg: reglerna och kontrollsummorna är som förut. Hur den görs om står i `docs/trailer/README.md`, och klippen i manusen. Det här är den tredje tagningen, efter Arons synpunkter på den andra. Den är inspelad med den lugnare vinden (F48).

- **En struntsak möts med fullt allvar.** Det är filmens bärande idé. Rösten är journalfilmens hela vägen. Ingen rad förklarar en regel och ingen blinkar åt den som tittar.
- **Idyllen är stilla.** Inget byggs, ingen klickar på någon och det regnar inte: stugan, brunnen, hönsen och kaffet, i långa klipp som tonar i varandra. Det som visade upp spelet låg där förut och ligger nu efter kaffet.
- **Gränsen visas innan den bryts.** Först en bild av snåret mellan de två gårdarna, medan musiken klingar ut, och sedan Algot som plockar och Holger som pekar. Skylten säger vem som är på fel sida, enligt vem.
- **Tidningen är vändningen.** Den landar på marschens första slag och ligger stilla i fyra och en halv sekund.
- **Omställningen är en enda scen** (`film_omstallning`): samma torp och samma kamera som i filmens början, och ett hus på varje taktslag. Därefter kedjorna led för led, ett ord i taget.
- **Slaget är en uppställd scen** (`film_storslaget`) med över trehundra man. Simuleringen är den riktiga. Hönsens anfall och Ångpiskan har var sin egen scen, för mitt i trehundra man är en höna för liten för att synas.
- **Klockan tre läggs striden ned för kaffe,** och efter påtåren fortsätter de som inte har tappat humöret och gått hem. Så är det i spelet, sagt som en journalfilm hade sagt det. Sedan syns striden igen.
- **Efter kaffet kommer det som pågår samtidigt:** mjölkningen, Sixten på vedtraven, vinden i säden, smeden, namnen, regnet med regnbågen och natten. Klippen är fler och kortare men tonar i varandra, till polskan.
- **Slutskylten:** Ett värdekedjebaserat grannkrig i småländsk bilderboksidyll. Raden om Gratis, Windows, Mac och Linux är borta. Adressen är ett fält (`adress`), så den går att byta utan att klippa om.
- **Huvudfilmen är 2 minuter och 50 sekunder** (förut 2.08) och den korta 51 sekunder (förut 43). Idyllen och delen efter kaffet är det som har tillkommit.
- **Inget "hen" i skyltar och texter.** Skriv om meningen i stället.
- **Personens sida är det enda av gränssnittet som syns** (`--film=person`, `game/Scenes/PersonCard.cs`). Den är större än i spelet, annars går namnet inte att läsa på en telefon.
- **Kafferasten är tre korta närbilder, ett led i taget.** Leden måste stå sju rutor isär för att sätta sig, och en bild som rymmer båda visar mest gräs.
- **Ingen topp i ljudet är över −1,5 dB**, mätt på den packade filen.
- **Allt spelas in med `--utan-gomt`.** Verktyget lägger till det själv, mäter gårdens ljud i varje klipp och varnar när ett är nästan tyst.
- **Ett fel i spelet hittades på vägen.** När den som rusade in gav upp i samma tick som slaget tog blev det ett fel i `PersonView.Shocked`. Spelet stängdes inte och simuleringen påverkades inte, men resten av det tickets bild och ljud föll bort. Det är rättat, och det hade kunnat hända i vilken match som helst.

## 2026-12-26: Smedjan som skulle byggas fast den stod där

- **Rådgivaren sade "Ingen här gör järn. Bygg Smedjan" om Smedjan själv.** Den stod ställd på syfingerborgar och väntade på järn, som den gör själv när den får turas om. Nu säger Sixten och Major just det, och sidan om huset likaså (`Standstill.IsItsOwn`, raden `gor_det_sjalv` i `data/radgivare.json`).
- **Han ber om att det ska turas om, inte om att järnet ska väljas.** Väljs järnet blir det bara järn, och då står det som skulle göras av järnet i stället.
- **Den som har spärrat skrotet i Smedjan får inget råd.** Det har ägaren bestämt, som med andra spärrar i huset självt.
- **Huvudmenyn kopplar in en egen metod** när fönstret byter storlek. När en meny avlöste en annan i samma bildruta fick den nya nej, och den gamla tog kopplingen med sig. Det syntes inte: ikonerna räknades om ändå, men de i den gamla storleken blev kvar i minnet, och det stod ett fel i loggen. `SignalTests` faller om någon kopplar in en statisk metod igen.

## 2026-12-26: Kraschen "rc_owner is true": en husbild släpps i två steg

Slumpklicket hittade en krasch i motorn som inte hade med klicken att göra. Bara `game/`: reglerna är orörda.

- **Orsaken:** huvudtråden avslutade en husbild i samma ögonblick som skräpsamlarens städare, på sin egen tråd, var mitt i att lämna den ifrån sig. Räknaren säger att bilden är ledig strax innan den är det.
- **Rättningen:** `HousePictures.Sweep` låter städaren bli klar först och avslutar bilden sedan. Ingen bildruta väntar på det. Det tar bort luckan, det gör den inte bara mindre.
- **Reglerna för andra trådar står på ett ställe** (`game/Scenes/Background.cs`), och allt sådant börjar där. `ThreadTests` faller om något går förbi.
- **`--skrap` är vassare:** trådarna kommer sent, och husens bilder slits så att ungefär vart femte spel dör med den gamla koden, i stället för nästan inget. Kör `python tools/slumpklick.py match --skrap 40` när något på en annan tråd ändras, och när Godot byts ut, och låt minst tolv spel gå: ett enda säger inte mycket.

Hur det är visat, och vad varje tråd gör, står överst i `docs/granskning/stabilitet.md`.

## 2026-12-26: Ibland tog kartan inte greppet

Exporten föll en gång av två på samma version: två fingrar flyttade inte kartan. Det var provet som hade fel den gången. Men när spelet fick tusentals grepp, uppdelade på bildrutorna på alla sätt, syntes tre saker som var fel i spelet, bara på plattan och telefonen. Ingen av dem kom med telefonens gränssnitt.

- **Provet var för snabbt.** Spelet läser ett finger som kommer ner per bildruta, så med två fingrar rör sig kartan först i den tredje. Provet nöjde sig med tre bilder där kartan stod på samma plats. På en långsam maskin var det de tre bilderna innan. Nu väntar det tills kartan har börjat gå (`Game.sets_off`).
- **Rutan som förklarar något fångade fingret.** Den ligger kvar över kartan i fyra sekunder efter ett tryck och ska gå att ta igenom, men raderna i den gjorde det inte. Ett drag eller ett tryck där gjorde ingenting.
- **Kartan kastades iväg när spelet hackade.** Var en bildruta längre än en tiondel räknades handens fart ut för hög, och kartan for upp till en halv skärm. Nu rullar den inte ut efter en bildruta på mer än en tjugondel, utan stannar där fingret släppte den. Det var troligen också därför kartan har stått 100 till 250 enheter fel i exporten förut, så att musen klickade bredvid stugan.
- **Ett drag som börjar på en lapp flyttar kartan.** Lapparna och rådgivaren har inget att dra i. Förut hände ingenting, eller så hoppade kartan till hallonsnåret.

`python tools/slumpklick.py grepp` gör sexhundra tryck och drag och räknar dem som inte tog. Med den gamla koden 147 fel på plattan och 127 på telefonen, nu 0. Datorn är inte rörd: musens mittknapp rullar ut som förut.

## Arons beslut 27 december 2026: Android är med i den första utgåvan

Aron skrev: "Ta med Android, tycker det kan ha samma prio med avseende på release just nu, även om det är PC-first beträffande själva spelet."

- **Apk:n till plattan och telefonen hör till den första utgåvan,** och utgåvan väntar tills Android håller. Det ändrar beslutet från den 26 december, att datorerna inte skulle vänta på dem.
- **Datorn går först** gäller oförändrat för själva spelet (`CLAUDE.md`, Konventioner).
- **Valet Android i flödet Utgåva står på ja.** Det går att välja nej, till exempel för en rättning som bara rör datorerna.
- **Fattas Android säger utkastet överst att det inte ska ges ut,** och varför, och körningen blir röd. Då görs utgåvan om. Utkastet läggs upp ändå, så att det andra går att läsa och prova under tiden.
- **Spelet frågar efter nya versioner också på Android,** nu när apk:n ligger bland utgåvorna. Bara en utgåva med en apk räknas. Hämta öppnar webbsidan, där Android har en stor knapp: på GitHub är filerna små rader längst ner.
- **En tillfällig nyckel duger aldrig i en utgåva.** Då hade nästa version inte gått att lägga in utan att ta bort spelet och det som är sparat.

## 2026-12-27: Exportens prov på en långsam maskin

- **Exporten föll en gång på "musens pil kom inte fram".** Kartan stod rätt, och spelet hade inget fel. Provet frågar Android var pilen är (`dumpsys input`), och sist i det svaret ligger en bild från när ett program inte svarade på fem sekunder. Åldrarna där är frusna. Provet tog händelsen med lägst ålder och läste därför samma gamla plats hur mycket det än knuffade på pilen. Med en sådan bild i emulatorn faller det gamla provet varje gång, och det nya aldrig.
- **Pilen får komma till ro innan den rättas.** På en lastad maskin kommer knuffen fram sekunder senare, och den som frågar för tidigt rättar samma fel två gånger. Nu går den halva vägen i taget och det sista i ett steg.
- **Provet räknar i bildrutor, inte bara i sekunder.** En körning föll på att trycket på Nytt spel "gjorde ingenting" efter 25 sekunder. I tre körningar efteråt tog svaren på ett tryck 8 till 27 sekunder, så gränsen låg bland de längsta. Nu väntar provet minst lika länge som förut, och tills spelet har hunnit rita femton. Ett tryck som försvinner faller fortfarande.
- **Fick Android vänta fem sekunder på spelet står det i provets rapport.** Provet faller inte för det: emulatorn ritar utan grafikkort.

## 2026-12-26: Sidorna i lådan på telefonen (F45, del tre)

- **Allt man trycker på i lådan är drygt 7 mm högt,** och det mäts: steget `smatt` räknar det som är mindre. Listorna blir längre och rullar mer. Det är bättre än att träffa fel.
- **Inget är uppdelat på flera sidor.** Raderna i logen, den längsta listan, är nio, och att rulla förbi fyra av dem går fortare än att välja sida.
- **Rullisten är ett streck.** En list att dra i är för smal för ett finger, och den tog plats från det man trycker på.
- **Varorna som bärs in i ett hus är rutor,** som hos Lanthandeln på en dator. Med en rad och ett lås var hade Smedjans sida blivit tre rader längre. Namnet och spärren kommer med ett tryck.

## 2026-12-26: Det som ligger över kartan på telefonen (F45, del två)

- **Lapparna uppe till höger är en rad var,** och ett tryck fäller ut dem en stund. Att bara göra dem mindre hade gjort dem oläsliga: raden säger det som gäller just nu, och resten är ett tryck bort.
- **Det första trycket fäller bara ut.** På en dator tittar ett klick på lappen mot snåret eller en spelare. Hade det gjort det direkt på telefonen hade kartan flyttat sig för den som bara ville läsa.
- **Rådgivarens bubbla går undan också när rådet inte är följt.** På datorn står det kvar, men på telefonen är det en sjättedel av kartan. Bubblan vid örat säger att han väntar, och det han talar om är inringat som förut.
- **Bubblan får skymma ett hörn av det inringade** en kort stund. Annars flyttade den sig ofta så långt att den inte såg ut att vara hans.

## 2026-12-26: Vakterna efter språkfelet

Det som stoppade gården på svenska är rättat (avsnittet nedanför). Det här ska göra att nästa fel av samma slag märks innan någon spelar, och att pynt aldrig mer kan stoppa en gård.

**Vad som är bekräftat om felet, och vad som inte är det**

| Apparat på svenska, utan rättelsen | |
| --- | --- |
| Linux | Föll. |
| Android i emulatorn | Föll. |
| Windows | Föll inte. Varför är inte utrett. |
| Mac | Inte provad utan rättelsen. Med den startar paketet på svenska. |
| Måltelefonen | Skärmbilden därifrån har bocken i hörnet och inget kryss, som på Linux, och Avsluta och Till huvudmenyn är döda där också. Inte bekräftad förrän den nya filen är provad där. |

**Genomgången.** Kompilatorn har letat i `sim/`, `net/`, `game/` och `sim.cli/` efter varje ställe där en siffra, ett datum eller en jämförelse av text kan bero på språket.

- *Farligt:* mejeribilens bild, och inget mer.
- *Fel, men rättat av samma ändring:* sparfiler och repriser får sitt namn av datumet. På en thailändsk telefon hade de fått år 2569. Listorna går efter filens tid och inte efter namnet, så mer än så hade det inte blivit.
- *Ofarligt i `sim/` och `net/`:* fyra tal skrivs utan att språket är sagt (tre antal i rådgivarens repliker och ett i `Fixed`, för felsökning), och portens nummer i en inbjudan läses likadant. Ett heltal utan minustecken skrivs lika på alla språk i .NET. Speldatan läses av JSON-läsaren, som inte har något språk, och sparfiler, repriser och näten skickar tal och inte text.
- *Ofarligt i `game/`:* de tal som visas är hela, och knapparnas minustecken är skrivet för hand. Decimaltalen på kommandoraden läses redan utan språk. Text jämförs på ungefär 140 ställen med `StartsWith` och liknande, och det som letas efter är namn på bilder, rörelser och argument, utan å, ä och ö.
- *Ordningen på å, ä och ö:* inget i spelet står i bokstavsordning utom kartorna, som först sorteras efter hur många de rymmer. Ingen av dem börjar på å, ä eller ö.

En sparfil, en repris och en inbjudan blir desamma byte för byte på svenska, engelska, turkiska, thailändska, persiska och utan språk, och går att läsa på alla. En match över nätet med svensk värd och engelsk gäst har samma kontrollsummor hela vägen, också utan rättelsen.

**Testerna går alltid på svenska** (`sim.tests/Swedish.cs`), med samma kommando som förut och på alla fyra datorerna hos GitHub. Förut hade de inget språk. `LanguageTests` jämför dessutom språken med varandra.

**Pynt fäller inte gården** (`game/View/Ornaments.cs`). Det gömda, de vilda djuren, fisken, nattfjärilarna, röken, vädret och vinden: går något av dem sönder står felet i loggen, just det är borta tills nästa gård öppnas, och resten går vidare. Slumpklicken, startprovet och emulatorn räknar det som ett fel, så det göms inte. `python tools/slumpklick.py pynt` förstör allt sådant med flit och ser att gården går ändå. Med det gamla felet tillbakalagt öppnas gården som vanligt, utan mejeribilen. Sixten och Major och allt som går att styra ligger utanför: där ska ett fel synas.

**Att spara, komma till huvudmenyn och avsluta kopplas först** när gården öppnas. Vad som än går sönder senare går det att ta sig ut.

**Bocken och krysset på surfplattan** tänds först när de har fått sin plats vid huset. Förut tändes de först och ställdes sedan, och då blev de kvar i skärmens hörn.

**Inga decimaltal visas för spelaren**, så inget behövde göras om till svenska. Lägger någon dit ett säger ett test till, och då ska det få ett ställe i `Style` som skriver det med komma.

## 2026-12-26: Gården stannade halvvägs på svenska

Aron provade på en riktig apparat och kunde varken flytta kartan med två fingrar, trycka på folk eller ställa ut hus. Minikartan och panelen fungerade. I emulatorn gick det bra på engelska, men ställd på svenska blev det precis så. Felet har alltså inget med fingrar att göra. Skärmbilden från måltelefonen stämmer med det: bocken till huset låg i skärmens hörn, och Avsluta och Till huvudmenyn gjorde ingenting. Bekräftat är det först när den nya filen är provad där.

- **Vad som hände.** Svenskans minustecken är − och inte -. Mejeribilens bild heter `bil_-36`, och på en apparat som står på svenska letade spelet efter `bil_−36`. Då avbröts gården mitt i starten. Det hände på Android och Linux. Paketet för Windows startade på svenska också före rättelsen, och hur det var på Mac är inte prövat. Rådgivaren kom aldrig fram, fingrarna fick aldrig veta vilken gård de var på, och att spara, spara av sig självt och lämna matchen kopplades aldrig. Det kom med mejeribilens mjuka svängar (#120, 25 december), och ingen utgåva har publicerats med det.
- **Varför ingen såg det.** Alla prov av spelet har gått på engelska: molnet, GitHub och emulatorn. Och testerna har inget språk alls, hur datorn än står (`InvariantGlobalization` i `Directory.Build.props`). Godot bryr sig inte om den inställningen, så spelet hade ett språk som testerna aldrig såg.
- **Spelet räknar nu med ett enda språk för siffror,** vilket apparaten än står på (`game/Scenes/Language.cs`). Det sätts innan något annat körs. Att bara rätta bildens namn hade lämnat nästa likadana fel öppet. Orden är svenska som förut, och inga tal i spelet ser annorlunda ut: svenska, engelska och thailändska ger samma bild punkt för punkt.
- **Proven kör på svenska:** slumpklicken, startprovet av paketen och emulatorn. Emulatorn spelar dessutom först som en kompis gör, från hallonet genom menyn, med fingrar som darrar och kommer ner efter varandra. Förut började provet alltid rakt i en gård, med Androids egna låtsastryck.
- **Reglerna är orörda.** Kontrollsummorna ur tjugo matcher är desamma på svenska och engelska, så ingen match mellan två datorer har gått isär av det här.
- **Mätaren säger rakt ut vad spelet tror:** dator, platta eller telefon och varför, om det är fingrarna eller musen som styr, vilket språk apparaten står på och vilket bygge det är. Versionen 0.9.0 är densamma i alla byggen, så bygget är det som säger vilken fil Aron har.

## 2026-12-26: Bilderboken på telefonen och plattan (F46, andra omgången)

Tre bilder är gjorda om en gång till: gubbarna som kryper före Hallonsnåret, prosten på soffan och den som smiter med kaffet. Sedan är alla sidor sedda i telefonens och plattans storlek. Fynden står i `docs/granskning/bilderna.md`.

- **På telefonen kommer bilden först och texten med ett tryck.** Båda på samma gång gick inte: skärmen är 400 enheter hög, och med sju rader text blev bilden mindre än halva bredden. Det kostar ett tryck per sida. Mindre text var alternativet, och den ska gå att läsa.
- **Tidningen rullar på telefonen**, i skärmens bredd. En tidning får man flytta på.
- **Bilden klipps aldrig i sidled**, inte på plattan och inte på en datorskärm i 16:10. Kanten av bilden är där bifigurerna står. Det är det enda som ändras på en dator, och bara när skärmen är högre än 16:9.
- Koden är `StoryPage`, `NewspaperPage` och `CreditsPage` i `game/Ui/`. Det som bara gäller telefonen frågar `Phone.IsOn`.

## 2026-12-26: Verktygen som kör spelet städar efter sig

Två slumpklick samtidigt delade mapp och läste varandras svar, och den som avbröts lämnade sitt spel igång. Åtta sådana spel låg kvar och drog. Bara verktygen är ändrade, inte spelet.

- **Varje körning har sin egen mapp** (`slumpklick.py`, `langkorning.py`). Den tas bort efteråt, men ligger kvar om något gick fel, och då står det var. `--mapp` väljer en själv.
- **Spelet stängs alltid med verktyget**, också vid fel, timeout och avbrott, med allt det har startat. På Linux gäller det även om verktyget dödas på fläcken. Det delade ligger i `tools/processer.py`.
- **`spela.py` startar inte ett andra spel i samma mapp**, utan säger att ett redan går. `slut` väntar tills spelet är borta och stänger det om det inte hör på, och den som spelar utan att ha startat får veta det direkt.
- **Ett tomt eller halvt svar läses igen** tills det är färdigskrivet.

`python tools/processer_prov.py` provar det med ett låtsasspel som svarar så dåligt som det går.

## 2026-12-26: Lugnare vind på ängen, pölar i skuggan och träd som rör sig (F48)

Aron spelade på sin telefon och såg tre saker: skuggor som drog över landskapet men inte över pölarna när det regnade, "vågor" över fälten som var störande tydliga och där nästan hela tiden, och träd som stod still. Bara vy.

Han förtydligade sedan att det var vindbyarna som störde, "för synliga och för vågiga", och att de "såg lite fel ut i samspelet med pölarna".

**Vad han såg.** I regnet finns inga molnskuggor. Det som drog fram var vindens krusning i gräset, som slutade vid pölens kant. Efter regnet, när solen är framme och pölarna ligger kvar, var det molnen, och då speglade pölarna lika ljus himmel i skuggan som i solen. En vanlig dag var vågorna båda delarna: tre fjärdedelar moln och resten vind. Molnen låg över 18 till 43 procent av marken, och någonstans i bild gick alltid en by.

**Skuggan ligger på allt.** Pölarna, det blöta gruset och tjärnen speglar mindre himmel i en skugga. Ett moln mörkar lika mycket på marken, på det som ligger på den och på det som står där (`MOLNSKUGGA` i `dygn.gdshaderinc`; förut var det tre olika tal).

**Molnen** är färre (5 till 22 procent av marken en vacker dag), har mjukare kant och mörkar ungefär en fjärdedel mindre.

**Byarna är något som händer.** En by är bara toppen av de fyra vågorna, och hur byigt det är går upp och ner (`Wind.Gusting`): inga när det är stilla, en eller ett par i minuten en vanlig dag, oftare när det blåser upp. Ett ställe på ängen låg förut i en by halva tiden, nu sex procent av tiden i vanlig vind och sexton i full blåst. Mellan byarna syns ingenting i gräset. I byn blir det korta drag som strån, högst 8 procent ljusare (förut 11, och ett mörkt band bakom). Säden, vassen och blommorna böjer sig efter samma byar.

**En by över en pöl krusar vattnet och ljusnar inte gräset.** Blött gräs är tungt: det ljusnar bara en tredjedel så mycket som torrt, och det som står i vatten vid pölens kant inte alls. I pölen och svagare i tjärnen drar byn i stället korta, vågräta kammar över ytan, i samma by och samma takt som resten av vinden. Kammarna följer inte vindens håll, för då skulle de rusa iväg när den vrider sig.

| Så mycket svänger ljuset i bild | Gräset före | nu | Pölarna före | nu |
| --- | --- | --- | --- | --- |
| Regn | 11,0 % | 5,5 % | 8,0 % | 8,0 % |
| Regn och blåsigt | 11,2 % | 5,0 % | 7,3 % | 7,6 % |
| Efter regnet, sol och moln | 21,1 % | 13,5 % | 22,6 % | 18,9 % |
| Vacker dag | 16,1 % | 9,3 % | | |

Mätt på samma ställe på Slätten i två minuter (blåsigt i en och en halv), med samma väder före och efter. Det som är kvar en vacker dag är molnen, som ska synas, men glesare. Efter regnet går klockan medan det mäts, så där är en del av talet kvällsljuset, både före och efter.

**Träden rörde sig redan, men så lite att det inte syntes.** Toppen av ett stort träd flyttade sig ungefär sex bildpunkter i vanlig vind vid full inzoomning, tre på halva, långsamt och lika för alla slag. Nu står det nästan still när det är lugnt (en björk en halv punkt). I vanlig vind rör sig björkens topp sex punkter och granens fyra, och när en by går igenom dem tolv till tjugo och åtta till fjorton. Löven rör sig i klungor och vänder den ljusa sidan upp. Granar, tallar och enar gungar mindre, och deras grenar går upp och ner. Stammen står vid foten, slagskuggan följer med, och skogen utanför kartan rör sig i samma vind och samma by. Folk, hus och markeringar rör sig inte, som förut.

**Folket syns lika bra** (`tools/lasbarhet.py`): den svagaste tiondelen ligger på 90 procent av dagens värde som lägst (klockan 21), för att dagen själv har blivit klarare. I sig är talet detsamma som förut, 21,7 mot 21,8.

**Inställningen Träden i vinden:** Löv för löv eller Enkelt, där trädet gungar i ett stycke. Löv för löv är valt från början på en dator och på en telefon, Enkelt på en surfplatta (ändrat den 28 december: löv för löv överallt). Utan grafikkort mätt kostar löven inget som märks på datorn, och ungefär tre procent mer ritning på plattans och telefonens läge när halva skärmen är skog. Ingen har mätt det på en riktig platta: Aron kan slå på det och titta på Mätaren.

## 2026-12-26: Hus som står stilla: rådgivaren och husets sida säger varför

I sjunde och åttonde speltestet tog veden slut, köken och Lanthandeln stod, och ingen sade varför. Bara råd, text och vy: kontrollsummorna är lika före och efter i alla matcher som `prestanda summor` spelar.

- **Rådgivaren säger till när ett hus har stått för att en vara är slut**, och vad man gör åt det: "Det är slut på ved, och Lanthandeln står still. Vedboden väntar i sin tur på timmer. Det ligger vid Skogshuggarkojan, men ingen hinner bära det. Utbilda fler bärare." Han följer varan två led bakåt, som han redan gör för ett bygge, och huset där felet sitter ringas in (`sim/Advice/Standstill.cs`, bilden `docs/granskning/bilder/s8-huset_som_star.jpg`).
- **Det gäller alla varor, inte bara veden.** I genomgången (två egna matcher och hundra med den låtsade nybörjaren på Slätten och på Grannarna) stod husen längst för ved till Lanthandeln, potatis till Grisstian (Åkern var inställd på säd), säd till Kvarnen, Ladugården och Rosteriet, hö till Ladugården, hallon till Köket, och vatten till Bagarstugan när ingen hade byggt en brunn. Alla går genom samma regel.
- **Husets sida säger det direkt**, utan att vänta: "Slut på vatten" i rött när det inte finns något på gården, och en rad under det som bärs hit om varför ("Brunnen byggs.", "Vedboden gör mer så fort det går. Bagarstugan tar av samma."). Raden vid musen säger samma sak. Saknas flera varor nämns den som är slut och inte den första i listan.
- **Han tiger** när gården har gott om det huset gör, när ett hus längre fram i kedjan säger samma sak, när ett annat råd snart ber om huset, i ett uppdrag så länge ett råd väntar, och efter två gånger om samma vara. Det blir två till tre sådana rader per match.
- **"Bygg en till när brädorna räcker"**, och för handelns skull "när det är lugnt". Först sade han bara "bygg en till". Den som lydde genast vann 84,5 procent som Torpet på Slätten, och den som lät bli 90,8. Brädorna behövs till armén, och handeln får ändå bara det som blir över. Rådet om fler bärare är det som hjälper mest: utan det vann nybörjaren tio procentenheter mer sällan än med.
- **Ett råd som sägs om väntar tolv sekunder efter en varning.** Förut kunde det ta bubblan en sekund efter att varningen kom.

Den låtsade nybörjaren på normal, samma frön före och efter, 400 matcher per karta och 1200 på Slätten. Nu görs det som rådet säger:

| Karta | Torpet | Storgården | Båda |
| --- | --- | --- | --- |
| Grannarna | 85 → 86,5 | 57 → 59 | 71 → 72,8 |
| Slätten | 87 → 88,8 | 59,5 → 64,8 | 73,3 → 76,8 |
| Myrbäcken | 75 → 76,5 | 75 → 87,5 | 75 → 82 |
| Skogstjärnen | 53 → 51,5 | 35 → 44,5 | 44 → 48 |

Torpet på Skogstjärnen är tre matcher av 200, och det är inom slumpen.

## 2026-12-26: Texterna och Gårdsbokens armésida (F47)

Aron tyckte att texterna ibland låter som en AI som försöker vara rolig, och att armésidan var konstig: alla unika förband syntes för båda gårdarna, och de gemensamma bara i det egna utseendet. Reglerna är orörda, och regelversionen är fortfarande 30.

**Arons beslut 26 december: stilen följer den som talar.** `docs/granskning/texterna/stilprov.pdf` visade samma texter i tre stilar, och han valde blandningen: *"Håller med om A till boken, var mest den jag tänkte på när jag läste. Men de andra låter bra till det du föreslog."*

| Vem talar | Stil | Var texterna står |
| --- | --- | --- |
| Boken: husen, varorna, folket, förbanden och den löpande texten | **A, rak och varm.** Säger vad saken är och vad den gör. Inga skämt | `data/handboken.json`, `line` och `story` i `data/units.json` |
| Sixten och Major: råden, dagböckerna och raderna om grannens hus | **C, bilderboken.** Korta meningar om det man ser. Det roliga kommer av vad någon gör | `data/radgivare.json`, `data/dagboken.json`, `data/grannens_hus.json`, `rad` i `data/handboken.json` |
| Berättaren och tidningen | **B, kalendern 1958.** Högtidlig, och menar allvar | `data/berattaren.json`, `data/tidningen.json`, och `before`, `task` och `say` i `data/campaign/`. Efter uppdragen talar den som skriver: Sixten, Major, Elsa eller prosten |

*Så skrivs A.* Hela meningar, som man förklarar för någon som ska sköta gården i morgon. Först vad saken är, sedan vad den är bra för eller när man behöver en till. "Du" går bra. Värmen ligger i att det är tydligt och hjälper. Texten ska tåla att läsas tjugo gånger.

*Så skrivs C.* Någon gör något, och det står vad. Sixten berättar vad han har sett från taket och tagit från trappan. Major har suttit vid stigen sedan i morse och rapporterar. Rådet, alltså vad spelaren ska göra, sägs rakt ut i samma text. Ingen av dem förklarar varför det är roligt.

*Så skrivs B.* Som journalfilmen och lokaltidningen 1958: "har i dag övergått i våra händer", "ombesörjer", "bortfördes i lördags". Allt berättas som om det vore viktigt, och ingen låtsas om att det är höns.

*Gäller alla tre*, och det är det Aron reagerade på:

- Sluta när saken är sagd. Ingen torr liten mening på slutet, och ingen som blinkar åt läsaren.
- Förklara inte varför spelet är som det är, eller varför något har ändrats.
- Lugna inte läsaren med vad som inte händer. Skriv vad som händer.
- Säg inte samma sak i två fält som visas på samma sida.
- Tal ur spelet skrivs som vägen till dem.
- Skriv om *hen* så att ordet inte behövs, och skriv *kart* om det som växer under plommonträden (se nedan).
- Lanthandeln och Lillstugan är namn och har alltid stor bokstav. Andra hus har det när spelaren ska leta upp dem i byggfliken eller klicka på dem ("Bygg Sågboden nu"), annars inte ("bärs till logen").

Det som var fel oavsett stil rättades först, och listan står i `docs/granskning/texterna/rattat.md`.

**Armésidan delas upp efter gård**, i Gårdsboken och i häftet:

- *Båda gårdarna* först. Ett förband som båda har visas en gång, med båda figurerna i samma ruta. På sidan står båda namnen lika stora och båda berättelserna. Det ersätter beslutet i F21 att bilden är den egna gårdens med grannens namn intill.
- *Bara på Torpet* och *Bara på Storgården* sedan, den egna gården först. Grannens förband finns kvar, för den som blir anfallen av en traktor ska kunna slå upp vad den tål.
- *Vaktar gården* sist: vedtraven och hundkojan.
- **Algot och Holger är ett förband**, Gubben, med båda två i rutan. Förut syntes bara den egna.

**Samma sak i Hus, Varor och Folk.** Det som bara den ena gården har får en prick i gårdens färg, med en förklaring under bilderna. Pricken har samma färg som gården har i resten av spelet. Gårdens huvudmärke provades först, men skymde bilden. Häftet skriver ut gårdens namn i stället. Vilken gård en vara hör till räknas ut av vem som kan få tag i den och har nytta av den (`Links.Owner`), så en ny vara hamnar rätt av sig själv: syfingerborgar går att smida på Storgården, men ingen där bär dem.

**Det heter kart, och vi undviker hen** (Arons svar 26 december). Frukten under plommonträden hette kårt i designdokumentet och Produktionskedjor; de är rättade, och spelet säger kart överallt. Varans id var redan `kart` och ligger ensamt i fingeravtrycket, så sparfiler och repriser är som förut. *Hen* skrivs om så att ordet inte behövs: yrket, namnet, "den som" eller flera. Inte "han eller hon". Det gäller allt som spelaren eller Aron läser, och nya kommentarer.

**På telefon tar Gårdsboken hela skärmen**, också från huvudmenyn. Där var bladet för smalt redan förut, och sidorna krymptes för att få plats. Datorns och plattans blad är lika stora som förut.

**Alla sidor ryms på varje telefon.** Bokprovet gjordes först i ett fönster utan kamera, och då syntes det inte att några sidor var för breda och sköt ut bladet i sidled. Det som inte får plats delas nu: tabellen över slagen blir två rader med figurer, husen som ska ha en vara får en egen rad, raden om skolan bryts, och bilderna intill ett långt namn blir mindre. Varje sida mäts när den läggs ut, så en sida som ryms är som förut. Undantaget är en skärm i 16:9 med både kamera och det största gränssnittet, och någon sådan telefon känner vi inte till. Hur telefonen provas står i `docs/surfplatta.md` (Prova utan platta).

## 2026-12-26: De stora bilderna ritas om (F46)

Aron tyckte att Sixtens och Majors ben såg konstiga ut på startbilden, och att midsommarbilden var svår att läsa. Alla stora bilder är genomgångna. Vad som var fel i var och en står i `docs/granskning/bilderna.md`, med ark före och efter. Bara bilder är ändrade.

- **Sixten och Major har egna figurer för stora bilder**, sittande, liggande och nosande. Riggen i spelet är orörd, och på kartan ser de ut som förut.
- **Fyra pysslingar bär majstången i stället för fem**, så att stången syns hel mellan dem.
- **Berättelsen är densamma.** Det som sker i varje bild är det texten säger, och ingen text är ändrad.
- **Husen i förgrunden är mindre än förr.** Sidan i spelet visar bara mitten av bilden, och skorstenarna klipptes av. Det var bättre att krympa husen än att ändra sidan.
- **Bilderna är lika stora som förut** (1920 × 1080), så de tar lika mycket minne.
- Reglerna för nästa stora bild står i `art/STIL.md`, De stora bilderna.

## 2026-12-26: Åttonde speltestet (F7): rådet när ringen anfalls, och stigar som inte går att lägga

Bara råd, text och vy. Inga regler är ändrade, och regelversionen är fortfarande 30.

- **"Anfallsmål: grannens bod" väntar också medan vi slåss om snåret**, inte bara medan klockan går. Klockan stannar när grannen kliver in, så rådet kom i samma sekund som störningen på halva vägen.
- **Rådgivaren ber inte om en stig som inte går att lägga.** Hamnar husets dörr på ängen, i skogen eller på stenig mark räknas rådet som följt. I stället säger raden vid musen det medan huset placeras, och det går fortfarande att ställa ut det där.
- **Raden vid musen säger när en åker tar bort en stig**, som den redan gjorde för hus.
- **Det som är beställt är tyst också i bubblan.** Rådet finns kvar och visas när man klickar på porträttet, så att ordningen på råden är densamma (se Sjunde speltestet).
- **När bärarna inte hinner säger varannan rad att staplarna i ett hus får det att gå först.** Fler bärare är fortfarande svaret. Staplarna hjälper medan man väntar.
- **Störningen på halva vägen är lagom och ändras inte.** Skälen står i `docs/speltest.md`, åttonde omgången.

Den låtsade nybörjaren på normal, 400 matcher per karta, samma frön före och efter: Skogstjärnen 52,5 → 53 procent som Torpet och 35 → 35 som Storgården, Slätten 86 → 86 och 58,5 → 58,5.

## 2026-12-26: Klockan i hallonsnåret störs på halva vägen (F7), regelversion 30

Sjunde speltestet stod arton man i ringen på normal i nio minuter utan att någon kom, och sedan kom hela armén den sista halvminuten. Orsaken: datorn går bara till snåret när den är 130 procent av dem som står där. Mot femton man är den nästan aldrig det, så ingenting hände förrän vid 90 procent, då alla går.

**När halva klockan har gått går nu en handfull räfsor dit på normal, fast de är för få för att ta det.** Det görs en gång. Går klockan tillbaka under hälften och sedan dit igen kommer en ny handfull. Det stora anfallet på slutet är kvar.

- **Fem man** (`disturb`), men högst hälften av dem som är hemma, så att gården inte står tom.
- **Högst en på tre mot dem som står i ringen** (`disturb_one_in`). Utan den gränsen störde två datorer varandras små vakter på åtta man, och på Grannarna sjönk andelen matcher som avgörs vid snåret från 38 till 30 procent (49 till 38 med snabbstart). Med den är den 36,9 (49,3 med snabbstart).
- **Lätt är orörd.** Där är det tyst länge också (strid före den sista minuten i 16 till 46 procent av matcherna), men den som väljer lätt ska få ha det lugnt.
- **Svår är orörd, efter mätning**, fast beslutet sade både normal och svår. Där är det redan strid före den sista minuten i 99 matcher av 100, för alla går när sex minuter har gått. Med en handfull vid 40 procent saknades de fem i det stora anfallet, och nybörjaren vann 48 procent mot svår på Grannarna i stället för 32,5, och 21,5 på Skogstjärnen i stället för 9,5.

Så ser det ut för den låtsade nybörjaren på normal, i de matcher där klockan har gått minst fem minuter (200 matcher per karta, samma frön):

| Karta | Strid före den sista minuten | Längsta tystnad, minuter (median) | Strid den sista minuten |
| --- | --- | --- | --- |
| Grannarna | 51,6 % → 99,5 % | 8,3 → 4,4 | 68,6 % → 70,2 % |
| Slätten | 41,5 % → 100 % | 8,3 → 4,3 | 94,4 % → 81 % |
| Myrbäcken | 43,2 % → 99,5 % | 8,2 → 4,3 | 95,5 % → 92 % |
| Skogstjärnen | 76,6 % → 97,8 % | 7,7 → 4,2 | 57,6 % → 51,1 % |

I matcherna mellan två datorer på normal går samma tal från 71 till 80 procent på Grannarna, 74 till 91 på Slätten, 72 till 84 på Myrbäcken och 88 till 89 på Skogstjärnen.

- **Besöket**, 60 matcher per karta på Grannarna och Skogstjärnen: fem man i median, när klockan står på 5,5 minuter. De är i ringen i en till en och en halv minut, och spelaren förlorar två till fem man.
- **Inte tidigare än halva klockan.** Vid 40 procent blev det lika många strider och ungefär lika många vinster för nybörjaren (71 och 46 procent på Grannarna och Skogstjärnen, mot 65,5 och 48).
- **Provat och bortvalt:** en andra handfull 20 procent senare. Det gav fler strider men ett svagare anfall på slutet (strid den sista minuten i 65 procent av matcherna i stället för 72 på Grannarna). Att de som stör går hem när de är halvslagna ändrade ingenting som syntes.

Dator mot dator, 1000 matcher per rad, förut (regelversion 29) och nu:

| Karta | Torpet vinner | Avgjort vid snåret | Minuter |
| --- | --- | --- | --- |
| Grannarna | 49 → 49,6 | 38 → 36,9 | 60 → 61 |
| Grannarna, snabbstart | 48,6 → 48,4 | 49 → 49,3 | 38 → 38 |
| Slätten | 50,9 → 51,7 | 34 → 34,1 | 60 → 60 |
| Slätten, snabbstart | 49 → 50,5 | 46,3 → 46,6 | 37 → 37 |
| Myrbäcken | 49,3 → 50,7 | 37,4 → 35,1 | 61 → 61 |
| Myrbäcken, snabbstart | 49,8 → 48,9 | 51,1 → 51,2 | 38 → 38 |
| Skogstjärnen | 51,5 → 51,6 | 23,4 → 23,1 | 61 → 61 |
| Skogstjärnen, snabbstart | 51,6 → 51,3 | 31,9 → 30 | 40 → 40 |

| Hallonbacken, 408 matcher | Plats 1 | Plats 2 | Plats 3 | Plats 4 | Torpet vinner |
| --- | --- | --- | --- | --- | --- |
| Vanlig start, förut | 25,7 | 24,5 | 24,5 | 25 | 53,7 |
| Vanlig start, nu | 23,3 | 27,2 | 24 | 25,2 | 52,2 |
| Snabbstart, förut | 25,5 | 30,4 | 25,5 | 18,4 | 44,6 |
| Snabbstart, nu | 25,2 | 29,7 | 27,7 | 17,2 | 43,4 |

Svår mot normal, 400 matcher: 82,8 → 81,3 procent. Normal mot lätt: 86 → 86,5.

| Nybörjaren på normal vinner, 1000 matcher | Båda | Torpet | Storgården |
| --- | --- | --- | --- |
| Grannarna | 71 → 71,8 | 82,8 → 84,8 | 59,2 → 58,8 |
| Slätten | 73,8 → 71,8 | 83 → 88 | 64,6 → 55,6 |
| Myrbäcken | 72,5 → 72,4 | 71,2 → 73 | 73,8 → 71,8 |
| Skogstjärnen | 39,3 → 45,5 | 40,2 → 51,6 | 38,4 → 39,4 |

På lätt vinner nybörjaren mellan 83,5 och 98,5 procent (200 matcher per karta), minst 83 i vart läger. Datorn på lätt har samma regler som förut.

- **Gränserna håller:** 48 till 52 procent per läger dator mot dator, omkring en timme, och nybörjaren minst en av tre på normal i båda lägren.
- **Skillnaden mellan lägren har ökat för nybörjaren.** På Slätten från 18 till 32 procentenheter och på Skogstjärnen från 2 till 12, med Torpet som det lättare. Troligen för att den som spelar Storgården störs av Torpets dator, som rustar fler räfsor (42 mot 31 per match i mätningen av lätt) och har fler kvar till slutet; det är inte mätt för sig. Det är inom gränserna och lämnas, men är det första att titta på om Aron tycker att Storgården är för svår.
- **Mätaren har ett nytt frö.** Matchen med frö 28 i `tools/matspelet.py` tar slut före två timmar sedan regelversion 29. Frö 59 räcker i över tre timmar och har efter två timmar 435 personer, lika många som den gamla hade.

## 2026-12-26: Grannen ska störa klockan i tid (regelversion 30), och filmen görs nu (F8)

Den styrande sessionens beslut efter det sjunde speltestet.

- **Datorn ska gå till snåret medan spelarens klocka går, också på normal och svår.** Speltestet såg samma sak i fyra matcher: ingenting i nio till elva minuter, och sedan hela armén den sista halvminuten. Slutet är matchens bästa ögonblick, men tiden före står folket och väntar. En mindre styrka ska därför gå dit när ungefär halva klockan har gått, och det stora anfallet på slutet ska finnas kvar. Lätt gör redan så och lämnas. Det är en regeländring, så balanssessionen gör den som regelversion 30 och mäter om med tusen matcher per karta. Gränserna är de vanliga: 45 till 55 procent per läger, svår över normal, nybörjaren minst en av tre på normal och två av tre på lätt.
- **Filmen om spelet (F8) görs nu och väntar inte på regelversion 30.** Allt som syns och hörs är inne: arbetet vid husen del två kom i dag. Tagningarna söker upp sina motiv, så de tål att reglerna ändras. En ny session gör den, eftersom den gamla hade minnet nästan fullt.
- **Väntan på brädor minut 5 till 12 och 19 till 22 lämnas.** Speltestet räknade om matcherna med en sågbod eller en koja till, och det blev sämre: huset kostar mer brädor än det hinner ge. Det finns alltså inget enskilt hus som håller tillbaka gården. Om väntan är tråkig får Aron säga när han har spelat.
- **Stridslåten ligger 13 decibel över slagen i ett slag med sexton man.** Det är mätt, inte lyssnat på. Aron avgör med öronen om slagen drunknar.

## 2026-12-26: Sjunde speltestet (F7): det rådgivaren säger om snåret, och musen i en repris

Bara råd, texter och vy: reglerna är orörda, så regelversionen är fortfarande 29. Omgången står i `docs/speltest.md`.

- **Rådgivaren tiger om det som redan är beställt** (`IsOnItsWay` i `sim/Advice/Lesson.cs`). Räfsorna dröjer, och under tiden sade båda "beställ". Rådet gäller ändå tills soldaterna är rustade. Jag provade först att räkna det som följt, så att nästa råd kom direkt. Då gick den låtsade nybörjaren på Slätten från 74,7 till 62,8 procent vunna (600 matcher). **Ett råd som kommer tidigare är inte alltid bättre.**
- **Rådet att ta grannens bod väntar så länge klockan vid snåret går för oss** (`var_klocka_gar` i `data/radgivare.json`).
- **Två nya lägen efter ett slag vid snåret:** `snaret_delat` när både vi och de står i ringen, och `snaret_de_bakat` när grannen håller det utan sylt och vår egen klocka går bakåt. Förut hette båda "klockan står".
- **En strid som redan är berättad berättas bara igen om någon har gått hem sedan dess**, och då med platsen där den blossade upp. Dagboken använder fortfarande platsen där den började.
- **I en repris finns ingen rådgivare i hörnet**, och `Hud.Taken` är då null. Den frågade ett hörn som aldrig blev till, så raden vid musen kastade ett undantag i varje bildruta och blev stående uppe till vänster. `tools/slumpklick.py sidor` vilar nu musen över gården i en repris.

Den låtsade nybörjaren på normal, andel vunna i procent, med samma frön förut och nu:

| | Matcher | Förut | Nu |
| --- | --- | --- | --- |
| Slätten | 600 | 74,7 | 74,7 |
| Skogstjärnen | 600 | 39,8 | 40,8 |
| Grannarna | 200 | 70,5 | 71 |
| Myrbäcken | 200 | 68 | 69 |

## 2026-12-26: Fem fel ur sjätte speltestet (F7), regelversion 29

Sjätte speltestet lämnade fyra saker som krävde en regeländring, och en skillnad mellan lägren. Alla fem är ändrade. `main` med regelversion 28 är "förut" i tabellerna.

### Hantlangarna och bygget som väntar

Hantlangaren tog det bygge som låg närmast. Nu räknas väntan som närhet: för varje tjugonde sekund som bygget har stått med allt virke framme är det en ruta närmare (`WaitPerTile` i `sim/People/GameState.People.cs`). Murar räknas inte.

Den låtsade nybörjarens första 25 minuter, alla fyra kartorna och båda lägren:

| | Förut | Nu |
| --- | --- | --- |
| Fjärde huset klart, minut | 5,75 | 5,35 |
| Åttonde huset | 10,0 | 8,65 |
| Tolfte huset | 15,8 | 14,3 |
| Väntan med allt virke framme, sekunder i snitt | 100 | 92 |
| Längsta väntan, sekunder | 365 | 264 |
| Så stor del av tiden hantlangarna går | 22 % | 19 % |
| Logen klar, minut | 20,9 | 19,9 |
| Kafferepet klart, minut | 5,5 | 6,55 |

- **De springer inte kors och tvärs**, de går mindre. Åtta takter provades. Räknas en ruta per sekund, alltså i praktiken äldst först, går de lika mycket som förut och väntan blir längre i snitt (110 sekunder). Från femtio sekunder och uppåt händer nästan ingenting i början. Mellan tio och trettio är det jämnt, och tjugo är mitt i.
- **Kafferepet blir klart en minut senare**, för det ligger nära och fick förut gå före skogshuggarkojan. Ingen hinner bli hungrig till dess.

### Ett anfall släpper den som flyr

En grupp med order att anfalla följde den som flydde hela vägen hem. Nu släpper den när hela den anfallna gruppen är mer än åtta rutor längre bort än när ordern gavs (`chase_radius` i `data/units.json`), och ställer sig där fienden stod. Den som står kvar och slåss, den som kommer emot och ett hus anfalls som förut.

Den låtsade nybörjaren på normal som anfaller grannen i hallonsnåret i stället för att gå dit, 200 matcher per ruta, andel vunna:

| | Går dit | Anfall, 4 rutor | 8 rutor | 12 rutor | 16 rutor | Släpper aldrig (förut) |
| --- | --- | --- | --- | --- | --- | --- |
| Skogstjärnen | 34,5 | 25,5 | 27 | 23 | 13 | 8,5 |
| Grannarna | 68 | 55 | 54,5 | 53,5 | 54,5 | 19,5 |

- **Åtta**, för att det är bäst på Skogstjärnen, inte sämre på Grannarna, och samma mått som för en grupp som står på sin plats.
- **Högerklicket i snåret är fortfarande en marsch** (`sim/Advice/ThicketOrders.cs`): det är bättre också med den nya regeln.
- **Anfallet följer inte med ledaren till kaffebordet.** Det siktar på någon i gruppen som är i tjänst.

### Köket och mjölet

Det minsta ingreppet: köket får mjölet sist tills någon har valt vad det ska laga (`last_until_chosen` i `data/buildings.json`). Bagaren får sitt först, och det som blir över går till köket. Att inte bära dit något alls hade gjort huset stumt för den som väntar på pannkakor utan att ha valt. Datorn väljer alltid själv och märker knappt av det.

### Grannen på lätt går till snåret

En lätt dator anfaller aldrig först, och ställde sig därför inte i snåret heller. Nu gör den det tio minuter efter sin tionde burk, med tre man (`guard_wait_minutes` i `data/ai/dator.json`). Mot någon som inte gör något, 32 matcher per karta:

| Lätt | Förut | Nu |
| --- | --- | --- |
| Snabbstart: först i snåret, minut | omkring 76, och aldrig i 12 av 16 på Grannarna | 31 till 34, alltid |
| Snabbstart: vunnit, minut | | 41 till 44, alltid vid snåret |
| Vanlig start: först i snåret, minut | | 56 till 57, alltid |
| Vanlig start: vunnit, minut | | 66 till 67, alltid vid snåret |

De nya talen är mätta med ändringarna av lätt nedan. Den som inte bryr sig om snåret förlorar alltså också på lätt. Vakten är tre man, och högst hälften fler tills grannen har hållit snåret i fyra minuter. Normal och svår står där redan före den tionde burken.

### Varför Storgården var svårare

Det var två olika fel, och inget av dem satt i kartan eller i lägrens tal.

**Nybörjaren: Major bad aldrig om kaffe.** Rådet "Byt nu till kaffe mot ved" räknades som följt så snart gården hade fått en kopp kaffe, och den kom med mejeribilen. Torpet har ingen mejeribil, så där sades rådet. Den som följde Major hade verktyg i mängd och inget kaffe vid minut 32, så rekryterna blev inte utlärda. Nu är rådet följt när handlaren är ställd på kaffe. Startplatsen och vägen till snåret spelade mindre roll: Storgården i öster var sämst, men blev lika bra som i väster när kaffet fanns.

**Datorn: köket gjorde pannkakor medan hallonen låg.** När både pannkakor och sylt är slut avgör ordningen i planen, och där stod pannkakorna först. Torpet har ingen mjölk till dem och kokade därför sylt ändå. Nu står sylten först.

Nybörjaren som följer råden, tusen matcher per karta på normal och fyra hundra på lätt, frön från 880000, förut → nu:

| Nybörjaren vinner, % | Normal, Torpet | Normal, Storgården | Lätt, Torpet | Lätt, Storgården |
| --- | --- | --- | --- | --- |
| Grannarna | 69,6 → 82,4 | 39,8 → 59,2 | 99,5 → 99 | 79 → 97 |
| Slätten | 46,2 → 82,6 | 49,4 → 64,4 | 97,5 → 98 | 78,5 → 97 |
| Myrbäcken | 35,2 → 69 | 69,4 → 73,8 | 89,5 → 94 | 84,5 → 94 |
| Skogstjärnen | 45,8 → 41,2 | 27,2 → 38 | 98,5 → 81,5 | 33 → 80,5 |

Det mesta av ökningen på Slätten och Myrbäcken är hantlangarna: med bara den regeln vann nybörjaren 64,5 och 68 procent där (200 matcher per karta), mot 46,5 och 55 förut.

| Tio burkar kokta, % av matcherna | Torpet | Storgården |
| --- | --- | --- |
| Grannarna | 88,8 → 89,7 | 68,3 → 78,8 |
| Slätten | 92,9 → 94,6 | 73,5 → 82,5 |
| Myrbäcken | 92,1 → 93,3 | 73,1 → 82,8 |
| Skogstjärnen | 85,2 → 87,5 | 59,6 → 77,2 |

**Är det samma sak som att Torpet vann två av tre vid snåret?** Delvis. Pannkakorna var skälet till att Storgårdens dator så sällan hade sina tio burkar, och Torpets andel av segrarna vid snåret har gått ner på Grannarna och Myrbäcken. Kvar är att Torpets bärplockarstuga står ett par minuter tidigare, för Storgården bygger logen först. Att vända på det prövades: då kom sylten 1,6 minuter tidigare, men armén blev svagare och Torpet vann 57,5 procent på Skogstjärnen mot 47,5 (200 matcher).

### Lätt fick ställas om

När båda de lätta datorerna går till snåret vann Torpet 97 procent av matcherna på Grannarna mot 57,5 förut: den lätta datorn på Torpet hade arton bärare och Storgården tolv, och det märktes först när de möttes före minut 75. Nu har de sjutton och sexton (`carriers` i `data/ai/dator.json`).

En lätt dator kastade dessutom in hela armén vid snåret redan när fyra minuter återstod, medan en normal väntar tills det är en minut kvar. Det är nu samma för båda (`desperate_percent` 90 och `worried_percent` 40). Svår gör det som förut.

| Lätt mot lätt, 200 matcher per karta | Torpet vinner, % | Avgjort vid snåret, % | Oavgjort, % |
| --- | --- | --- | --- |
| Grannarna, förut | 57,5 | 12 | 3,5 |
| Grannarna | 52 | 56,5 | 0 |
| Slätten | 51,5 | 55,5 | 0 |
| Myrbäcken | 55,5 | 63 | 0 |
| Skogstjärnen | 41 | 51,5 | 0 |

### Slutmätningen

Dator mot dator, `main` med regelversion 28 → nu. Tusen matcher per karta för två, 408 på Hallonbacken och 400 för svårighetsgraderna, frön från 200000 som inget tal är valt med. Tabellerna för normal är mätta före ändringarna av lätt, som inte rör normal och svår (hundra matcher på Skogstjärnen med de slutliga reglerna gav samma utskrift rad för rad).

| Karta | Torpet vinner, % | Plats 1 vinner, % | Avgjort vid snåret, % | Torpets andel där, % | Minuter | Inom 45–75 minuter, % |
| --- | --- | --- | --- | --- | --- | --- |
| Grannarna | 51,5 → 49 | 47,9 → 45,2 | 36,1 → 38 | 62,3 → 54,2 | 61 → 60 | 88 → 90,5 |
| Grannarna, snabbstart | 50,2 → 48,6 | 47,2 → 46,6 | 45,4 → 49 | 54 → 51 | 38 → 38 | – |
| Slätten | 53,8 → 50,9 | 51,2 → 46,9 | 35,1 → 34 | 59 → 58,2 | 60 → 60 | 88,6 → 88,6 |
| Slätten, snabbstart | 48,7 → 49 | 47,5 → 47,4 | 49,2 → 46,3 | 55,5 → 55,9 | 38 → 37 | – |
| Myrbäcken | 51,8 → 49,3 | 47,7 → 45,5 | 33,7 → 37,4 | 63,5 → 56,1 | 60 → 61 | 89,3 → 88,6 |
| Myrbäcken, snabbstart | 49,4 → 49,8 | 49,4 → 53,8 | 48,8 → 51,1 | 58,4 → 60,5 | 38 → 38 | – |
| Skogstjärnen | 49,3 → 51,5 | 47,9 → 50,2 | 20,6 → 23,4 | 56,3 → 62,8 | 62 → 61 | 85,7 → 86,9 |
| Skogstjärnen, snabbstart | 52,3 → 51,6 | 44,7 → 42,8 | 30,5 → 31,9 | 63,9 → 57,7 | 40 → 40 | – |

| Hallonbacken | Plats 1 | Plats 2 | Plats 3 | Plats 4 | Torpet vinner | Avgjort vid snåret | Minuter |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Vanlig start, förut | 23,8 | 27,2 | 27,7 | 21,1 | 55,6 | 44,4 | 92 |
| Vanlig start, nu | 25,7 | 24,5 | 24,5 | 25 | 53,7 | 45,6 | 92 |
| Snabbstart, förut | 27,7 | 27,9 | 23 | 21,3 | 48,5 | 45,8 | 70 |
| Snabbstart, nu | 25,5 | 30,4 | 25,5 | 18,4 | 44,6 | 43,4 | 68 |

Svår mot normal: 82,8 → 82,8. Normal mot lätt: 86 → 86 (som Torpet 98 → 85,5, som Storgården 74 → 86,5).

### Det som inte nådde målet

- **Plats 4 på Hallonbacken med snabbstart** fick 18,4 procent i slutmätningen, och målet är 20 till 30. Med andra frön (från 700000) blev det 26,7, 24,5, 25,2 och 23,5 för de fyra platserna, så tillsammans är det 26,1, 27,5, 25,4 och 21 på 816 matcher. `main` gav 29,3, 27,2, 24,3 och 19,3 med samma frön. Den är alltså fortfarande svagast, men på rätt sida av gränsen.
- **Torpet vinner fortfarande oftare vid snåret**, 51 till 63 procent på normal, och Storgården oftare med förråden. Tillsammans är det jämnt. På lätt är skillnaden stor: Torpet tar 77 till 92 procent av segrarna vid snåret och nästan inga av dem vid förråden. Det beror på vad arméerna består av, inte på sylten, som båda har vid minut 46 eller 47. Bara folk till fots med räfsa eller högaffel går i vakten (`CanGuard`), och Torpet rustar 42 räfsor per match mot Storgårdens 31, som i stället har gäss, suggor och traktor. Minut 70 på Grannarna står 10 av Torpets i snåret mot 3 av Storgårdens, fast arméerna är 27 och 30 man (100 matcher). På lätt anfaller ingen gården före minut 75, så till dess är det vakterna som avgör. Sedan går hela armén, och då är Storgårdens starkare. På normal möts arméerna långt tidigare, och där märks det mindre. Ska det jämnas ut är det vakten som ska ändras, inte sylten eller bärarna.
- **Lätt mot lätt på Skogstjärnen** är 41 mot 59, på 200 matcher.
- **Nybörjaren har det lättare som Torpet** på Grannarna (82 mot 59 procent) och Slätten (83 mot 64). Målet nås med god marginal i båda, så lägren är orörda.
- **Normal kan ha blivit för lätt.** Den låtsade nybörjaren vinner nu omkring 70 procent på alla kartor utom Skogstjärnen, där det är 40. Hen glömmer aldrig ett råd, och en människa gör det, så det är värt att känna efter innan något görs svårare.
- **Skogstjärnen har blivit något svårare som Torpet** för nybörjaren: 41 procent på normal (46 förut) och 82 på lätt (99 förut). På lätt är det priset för att båda lägren nu är jämna där.
- **Skogstjärnen** avgörs vid snåret i 23 procent av matcherna (21 förut), och plats 1 vinner 43 procent med snabbstart (45 förut).

### Provat före ihopslagningen

På grenen med `main` ihopslagen: alla tester (1 217 i `sim.tests` och 106 i `net.tests`), `dotnet build` i `game/` utan varningar, nätprovets elva fall (`--fall alla --takt 4`), 6 000 slumpade klick i matcher och 4 000 i uppdragen utan fel, handboken `--kontrollera`. Uppdragen, 30 av 30 vunna, är körda med samma regler strax före ihopslagningen. Efter det slogs `main` ihop en gång till (plattans texter): `sim.tests` med 1 229 tester, bygget och 1 500 klick med `--surfplatta` är körda på det, nätprovet är det inte.

`main` hade under tiden fått rådet om en sågbod till. Nybörjaren med det rådet, 400 matcher per karta på normal och 200 på lätt, båda lägren tillsammans: 69, 70, 68 och 42 procent på normal och 99, 98, 93 och 84 på lätt (Grannarna, Slätten, Myrbäcken, Skogstjärnen). Det är inom slumpen samma som i tabellen ovan.

## 2026-12-26: Arbetet vid husen (F43)

Aron undrade om något såg konstigt eller ologiskt ut när folk arbetar. Alla fynd står i `docs/granskning/arbetet-vid-husen.md`, med bilder före och efter. Bara vy, bilder och ljud är ändrat, och reglernas kontrollsummor är desamma.

- **Var och en arbetar vid sitt redskap.** Alla utom vedkastaren stod förut på samma fläck vid dörren och gjorde sin rörelse i luften, medan husets redskap gick av sig själva. Nu har nitton hus ett till tre arbetsställen (`game/View/WorkPlaces.cs`). Arbetet är fortfarande ritat från sidan.
- **Ett redskap rör sig bara i någons händer.** Det som drivs av något annat går när huset arbetar, som kvarnens vingar och sågklingan.
- **Slaget hörs när det tar.** Den som syns hörs efter sin rörelse. Husets eget ljud av samma slag är tyst så länge. Hyveln, klingan, slipstenen, bälgen, saxen och mjölkstrålen har fått ljud. De är gjorda i `art/ljud/effects.py` och räknas ut ur inspelningar som redan fanns.
- **Pysslingarna står på en låda.** Husen är byggda för människor, så städet och hyvelbänken är för höga för dem. I en backe, där huset står högre än marken, blir det flera lådor på varandra. I den brantaste backen är bagarens torn fem lådor högt. Det är med flit: det är så en pyssling hade löst det.
- **Djuren väntar.** En ko eller ett får går fram och står still medan någon mjölkar eller klipper, och de andra håller sig borta därifrån.
- **Varuhögarna i elva hus är flyttade** så att de inte skymmer arbetet. Varje vara ligger fortfarande på samma ställe varje gång.
- **Stenen och skrotet på kartan minskar i den takt reglerna säger.** Förut tog bilden slut halvvägs, och stenröjaren bände i tomt gräs.

**Del två.** Det som stod som kvar i granskningen:

- **De tysta husen låter.** Brödspaden, sleven, paddeln, skinnet, skiftnyckeln, tramporna och slaktarens raka har egna ljud, gjorda av inspelningar som redan fanns. De är lägre än yxan och hammaren, för de hörs vid varje varv när man är nära. Bryggstugan och garveriet delar paddeln.
- **Slaktaren har två ställen.** Han hackar, och går sedan till röktunnan och rakar i glöden (`elda` i `art/people/arbete.py`). Hellre ett arbete till än en paus där han står still. Bilan sitter i kubben så länge.
- **Taljan i maskinhallen hänger still** i stället för att få någon som drar i den. Maskinisten har redan två arbeten.
- **Röken ur något som står på gården** (`Effects.Wisp` med `low`) stiger brantare än skorstenarnas, så att den inte lägger sig framför den som arbetar bredvid.

**Arons ord om filmerna, och det som följde.** "Hinken går utanför brunnen när den sänks ner. Bagaren stod på väggen, och håller brödet 90 grader så att det ser ut som att det borde ramla av. Gässen gick på staketen och pickade utanför. Fanns lite andra liknande tendenser med, men annars bra!" Alla tre är rättade, och allt arbete är genomgånget en gång till bildruta för bildruta. Fynden, och vad som är sett hur noga, står i granskningen. Det som bestämdes:

- **Granska rörelse i rörelse.** Alla tre felen fanns i bilder jag hade tittat på. En enstaka bild visar inte att en hink går framför karmen i stället för bakom den. En ny arbetsrörelse ses bildruta för bildruta (`tools/arbetsark.py hus --bilder 36 --var 2` är varje bild figurerna har), och frågorna är tre: lämnar något det det hör till, står någon på något som inte går att stå på, hålls något så att det skulle ramla?
- **Ett redskap som svingas ses också på ark**, bildruta för bildruta utan hus omkring (`art/people/konstark.py`). Yxan, klyvyxan, hackorna och magneten täckte ansiktet i enstaka bildrutor, och det gick förbi i spelet. Regeln: redskapet lyfts framför näsan och är över axeln i nästa bildruta. Tiderna i `HUGG` och `FALLA` är valda så att ingen bildruta hamnar däremellan.
- **Den som plockar bär väljer det ställe där hen syns**, och hoppar över buskens andra ställen om en annan buske står framför dem. Hellre längre på ett ställe än försvunnen.
- **Bagaren arbetar i två varv:** degen in, brödet ut, och brödet läggs på en pall vid ugnen. Spaden är ritad från sidan, för bara så kan något ligga på den.
- **Djuren vet var gärdsgården går** (`game/View/Yard.cs`): dess lutning i bild, det som står på gården, trappan i en backe och hur långt just det djuret når åt det håll det är vänt. `Arbetsprov.tscn -- --hagar=300 --lager=torpet` räknar hur ofta något står fel, och det ska vara så gott som aldrig.
- **Inga målade djur på husen.** De tre hönsen vid hönshuset stod still bredvid dem som gick.
- **Det som hänger i något följer det** och inte sin egen klocka: brunnens stång i vipparmen (`HangFrom`), och slipstenen efter tramporna (`Drives`).
- **Det som leder upp till ett hus, som hönsens trappa, är en egen sorts bit** (`mot=True`, se Bitarna i `art/STIL.md`): foten på marken och överänden vid huset, hur brant det än är.
- **Inget verktyg går över ansiktet.** Hammaren lyfts framför näsan, och skaften på slev och paddel är korta, och den som bär en hacka, lie eller yxa på axeln har bladet bakåt.
- **Eggen går före.** Ett redskap med en egg eller tänder är vänt mot det det skär i, åt det håll det rör sig. Lien går från höger till vänster som på riktigt, alltså bort från den som tittar när bonden är vänd åt höger. Är bonden vänd åt vänster är bilden spegelvänd, och då är hen vänsterhänt. Det får vara så.
- **Den som drar i något långt tar om.** Vid brunnen följer händerna inte stången ner under kanten (`HandOverHand` i `game/View/WorkPlaces.cs`): den ena håller medan den andra flyttar sig. Ett grepp som måste gå bakom huset löses hellre så än genom att armen ritas framför stenen.
- **Den som arbetar ute på kartan står framför det hen arbetar med** och går direkt dit, inte genom buskens mitt (`FieldWork.InFront`).
- **Skrotsamlaren har en egen rörelse** (`magnet`): något fastnar, rycks loss och läggs i säcken. Ljudet är cykelstödets, lite ljusare, så ingen ny inspelning behövdes.
- **Den som sätter sig vid kaffet ställer ifrån sig oket.** Det syns ingenstans medan hen fikar, och det får vara så.

## Arons dom 26 december 2026: musiken ska inte vika undan för rösterna

Den styrande sessionen lät musiken sjunka fem decibel medan någon svarar (pull request 146). Aron hörde filmen och skrev: "Angående röster, så funderar jag på om dämpandet av musiken är lite konstigt, brukar man göra så? Blir liksom subtilt men påtagligt och musiken går från bakgrund till något som tar plats. Räcker det inte att justera nivåerna en aning? Och kanske låta spelaren sen ställa music volume? (Inte bara på/av)"

Han har rätt: när musiken rör sig hör man den, och då är den inte bakgrund längre. Det gäller:

- **Musiken viker inte undan.** Dämpningen tas bort helt.
- **Nivåerna rättas i stället, en aning:** rösterna lite upp och musiken lite ner i grundläget, så att ett vanligt svar ligger i jämnhöjd med musiken eller strax över. Golvet för den som svarar utanför bilden står kvar.
- **Spelaren ställer själv.** Musiken har redan ett reglage under Inställningar (Musik, bredvid Ljud). Rösterna får ett likadant i stället för På och Av.

## 2026-12-26: Rösternas och musikens nivåer, och ett reglage för rösterna

Det som domen ovanför ledde till. Bara ljud och en rad i inställningarna.

- **Musiken är 4 dB svagare i grundläget** (`MusicBoost` i `game/Audio/GameAudio.cs`), all musik, också i strid och i menyn. Reglaget står kvar på 60, så det gäller även den som redan har rört det, och den som vill ha musiken som förut drar det till ungefär 75. Den rör sig aldrig för något annat ljuds skull.
- **Marschen är lika stark som gårdens andra låtar.** Den låg en decibel över dem.
- **Svaren är 3 dB starkare än i F40.** De ligger 2 dB under hammaren och 3 under yxan. Muttrandet för sig själv, "oj" och hurra är som förut.

Det mittersta svaret mot mitten av hela låten, där spelet börjar (zoom 0,5):

| Mot | Nu |
|---|---|
| Marschen | +1,5 dB |
| Gårdens låtar | +1,5 till +2,5 dB |
| Stridslåten | −0,2 dB |

I filmernas klick spelas stridslåten, för där börjar numera en strid strax utanför bild. Där har samma svar gått från −7,6 dB i F40 till −0,5 i just de ögonblicken (zoom 0,5), och från −4,7 till +2,3 på filmens avstånd (zoom 0,85). Det är i jämnhöjd med vad dämpningen gav, −0,2 och +2,2.

- **Rösterna har ett reglage** som ljudet och musiken, i stället för På och Av. Det börjar på 80, och då har de nivåerna ovan. Noll är av, och då hörs träskorna som förut. "Oj" och hurra följer med. Rösterna följer också ljudets reglage. Det sparas som `volym` under `[roster]` i `user://ljud.cfg`, och en gammal inställning Av blir noll.

## Arons beslut 26 december 2026: fullt ut för platta och telefon (F44, F45)

Aron frågade hur gränssnittet och styrningen är anpassade för Android och fick svaret att plattan är gjord för mus, med det minsta av pekstyrning. Han skrev: "Kan vi försöka göra det fullt ut anpassat till platta och telefon också? Med möjlighet att koppla in mus om man vill? Just nu är jag på resa och har bara telefon och plattorna utan mus, hade varit intressant att testa." Och: "Det är ju förståeligt då att det inte går att spela lika bra med samma snabbhet och kontroll på en mobiltelefon som på dator."

Det gäller:

- **F44, pekstyrning fullt ut på plattan.** Listan i `docs/surfplatta.md` (Vad en riktig pekstyrning skulle kräva) görs: ett finger flyttar kartan, order med ett tryck när en grupp är vald, huset ovanför fingret med bock och kryss, större knappar där man trycker i brådska, förklaringar som inte kräver att man pekar, texter som säger tryck i stället för klicka, och en enklare väg in i en match än att klistra in en inbjudan. Musen fungerar som förut när den kopplas in, och spelet byter sätt efter det man senast använde.
- **F45, telefonen.** Ett eget, mindre gränssnitt för en liten skärm, byggt på greppen från F44. Det får vara långsammare och ha mindre kontroll än på en dator; det ska gå att spela, inte tävla.
- **Aron provar medan arbetet pågår.** Han har plattorna och telefonen med sig, så varje delsteg ges ut som en apk han kan lägga in, och det han ser går före gissningar. Det första han får är provet som det är, för att veta om plattan orkar.
- **Datorn går först, som en regel.** Aron skrev strax efteråt: "Men det är viktigt att datorversionen inte på något sätt påverkas negativt! Lägg in det som en regel". Den står i `CLAUDE.md` under Konventioner: allt för plattan och telefonen ligger bakom `Tablet.IsOn` eller en inställning, och inget slås ihop förrän mätning och bild visar att datorns spel är lika.
- Plattan och telefonen hör fortfarande inte till den första utgåvan för datorer, som inte väntar på dem. *Ändrat av Aron den 27 december: de är med (Android är med i den första utgåvan, ovan).*

## 2026-12-26: Telefonen får ett eget läge (F45, del ett)

- **Samma apk, och telefonen känner igen sig själv** på Androids egen gräns, 600 dp på kortsidan. Ingen inställning: mätaren säger vad spelet tog skärmen för och hur stor den är, så att fel gränssnitt går att förklara.
- **Flikarna står kvar bredvid lådan** i stället för överst i den. Höjden är det som fattas på en telefon som ligger ner, och bredden finns. Därför är det också alltid samma knapp på samma ställe som öppnar och stänger.
- **Den som väljer en grupp får inte lådan över kartan.** Orderna ligger vid högra tummen. Vill man ha uppställningen och resten trycker man på Armé.
- **Dubbel fart är kvar i raden överst,** fast underlaget sa att bara paus och menyn skulle vara det: en match tar över en timme, och farten är det man rör mest efter pausen.
- **Datorn och plattan** går samma väg genom koden som förut. Det som skiljer frågar `Phone.IsOn`.

## 2026-12-26: Mus och finger om vartannat (F44, del sex)

- **Det senast använda gäller,** utan inställning och utan omstart. Musen måste flyttas en bit eller klicka innan den tar över, så att en mus på bordet inte byter styrning mitt i en strid.
- **Så länge ett finger ligger nere når musens knappar inte spelet.** Höll ett finger kvar på minikartan medan musen höll högerknappen nere och klickade med vänster kraschade motorn. Fingret och musen är samma mus för gränssnittet, och den tappade bort vad som hölls.
- **Ett finger vars släpp tappas bort lämnar inget efter sig.** Förut gick varje tryck efter det till det som hölls sist: hölls minikartan var alla knappar döva, och kartan for iväg. Nu avbryts det gamla greppet när samma finger kommer ner igen.
- **Säkra kanter väntar till telefonen.** Mätaren säger om skärmen har några, så att det syns på Arons apparater. Att flytta hela gränssnittet för en kant som plattorna kanske inte har vore att gissa.

## 2026-12-26: Vägen in i en match på plattan (F44, del fem)

- **Plattan hittar värdar i samma hem själv.** Den skickar det första paketet i ENets anslutning till alla i hemnätet, och den som har en lobby öppen svarar. En fyr hos värden hade kunnat säga namnet också, men då måste datorn lyssna på en port till för plattans skull, och datorn går först.
- **Ingen QR-kod.** Att läsa den kräver kameran, alltså en behörighet till, och den hjälper bara den som ser värdens skärm. Den som gör det sitter i samma hem, och då finns knappen.
- **Färdiga rader i pratet,** åtta till laget och sex till alla. De är vanliga rader, så den som sitter vid en dator ser dem som om de var skrivna.

## 2026-12-26: Texterna säger tryck med fingrarna (F44, del fyra)

- **Texterna skrivs om när de visas,** i stället för att varje rad får en syster i `data/`. Den som skriver en ny rad skriver den för datorn och behöver inte tänka på plattan, och speldatan och handbokens häfte är orörda. Ett test säger till när en rad inte går att skriva om.
- **Kopplas en mus till plattan säger texterna klicka igen.** De följer det man senast pekade med.
- **Rutan säger att man kan hålla kvar,** tills man har gjort det tre gånger. Det syns ingen annanstans.
- **Häftet får ingen sida om fingrar.** Det är till för den första utgåvan, som är för datorer. (Ändrat den 27 december: Android är med i den, och häftet har fyra sidor.)

## 2026-12-26: Rutan med förklaringar får knappar (F44, del tre)

Med en mus pekar man för att få veta och klickar för att göra. Ett finger kan bara det ena, så på plattan är håll kvar att få veta. Bara plattan är ändrad.

- **Rutan stannar när man håller kvar,** och har knappar för det som annars är skift, ett klick till eller tangenten B. Ett tryck visar den i fyra sekunder som förut, utan knappar.
- **Ett tryck bredvid lägger undan rutan och gör inget mer.** Annars hade den som bara ville bli av med den skickat iväg en grupp.
- **En vara spärras i rutan och inte av trycket.** Rutorna ligger kant i kant, och en spärr som man råkat göra märks först när något står still.
- **−5, −1, +1 och +5** i stället för skift. Beställningens rad i panelen är redan full, så de ligger i rutan.
- **Namnet står på det som bara var en bild:** flikarna, verktygen, och knapparna i ett hus. Husen i byggfliken har det inte: Uppfinnarverkstan ryms inte på tio millimeter, och ett tryck säger vad det är.

## 2026-12-26: Raden överst och arméfliken med fingrar (F44, del två)

Det man trycker på i brådska. Bara plattan är ändrad, och ordrarna, rutorna och namnen bara när man inte har en mus.

- **Anfall, Storma och Halt ligger vid högra tummen** när en grupp är vald, och inte i panelen. Alla nio i samma rad hade täckt halva kartan. De tre är de som brådskar; resten (vänd, rader, dela, slå ihop, mat) ligger kvar i panelen med namnet under.
- **En ruta att kryssa i framför varje grupp** i stället för skift. Rutan är en egen knapp: ett läge där hela listan väljer flera hade krävt att man kommer ihåg vilket läge man är i.
- **Välj alla** är nytt och finns bara med fingrar. Hjälten och den som går runt med kaffet är inte med: den ena behövs ofta hemma, och den andra slutar med sitt när den får en order.
- **Texten om vad ett tryck gör försvinner efter fem order** i en match. Då kan man det, och den tar plats från kartan.
- **Paus är också en lapp att trycka på.** Knapparna i raden är 9,5 millimeter i stället för 7. Större än så, och lappen om hallonsnåret ryms sällan bredvid; den flyttar sig ner under raden när den inte gör det.
- **Plus och minus i logen och skolan väntar till nästa del.** Raderna där är redan fulla, och de passar bättre i rutan med förklaringen, som då får knappar.

## 2026-12-26: En fast nyckel för plattans apk

Aron har sagt ja till en fast nyckel, så att en ny apk går att lägga in ovanpå den förra och sparade spel är kvar. Han lägger själv in den i repots inställningar, som två hemligheter. Hur, och vad de heter, står i `docs/utgavor.md` (Nyckeln till apk:n).

- **Utan hemligheterna görs en tillfällig nyckel som förut.** Den som bygger på sin egen dator behöver ingenting.
- **En nyckel som inte går att öppna fäller bygget.** Gjordes en tillfällig i stället skulle ingen märka det förrän plattan säger nej.
- **Loggen säger vilken nyckel det blev,** med certifikatets fingeravtryck. Lösenordet skrivs aldrig ut, inte heller i ett fel.
- Bara steget som gör apk:n får se hemligheterna. Programmen för datorerna är orörda.

## 2026-12-26: Kartan med fingrar (F44, del ett)

Första delen av pekstyrningen: greppen på kartan. Alla står i `docs/surfplatta.md` (Med fingrar). Bara plattan är ändrad, och bara när man inte har en mus.

- **Med någon vald är ett tryck en order.** Undantagen är en egen grupp, som väljs, och ett eget hus, som öppnas. Dörrens ruta och åkern räknas som mark, annars släppte man gruppen när man ville ställa den hemma på gården. I en strid, där de står om varandra, går en fiende inom räckhåll före den egna gruppen som redan är vald.
- **Håll kvar betyder två saker,** efter om någon är vald: hållet gruppen ska stå åt, eller rutan runt flera grupper. Ringen är röd när det är en order och svart annars. Ett eget läge med en knapp för rutan valdes bort: det hade blivit en knapp till att hitta, och man hade glömt att stänga av det.
- **Krysset ligger vid högra tummen och inte i panelen.** Där står också med ord vad ett tryck gör just nu. Panelen är till vänster, och där når man inte krysset med handen som ger order.
- **Huset ligger på marken och inte i fingret.** Man ser var det hamnar, kan flytta kartan och zooma under tiden, och ställer ut det med bocken. Det kostar ett tryck mer än med mus, men ett felställt hus kostar mer.
- **Ångra gäller det man ritar:** stigar, grus och gärdsgårdar, och stigar man rev med kofoten, ett drag i taget så länge verktyget är valt. En riven stig läggs ut på nytt och måste trampas upp igen. Reglerna är orörda: ångra är samma kommandon som kofoten.
- **Greppen går inte längre genom en låtsad mus på kartan,** så ett finger som ligger still visar inget "under musen" och kartan rullar inte för att ett finger senast var vid kanten. I gränssnittet är fingret en mus fortfarande.

## 2026-12-26: Rådet om en sågbod till

Det som var kvar efter sjätte speltestet. Bara råd: reglerna är orörda, och `prestanda summor` ger samma summor.

- **Rådgivaren säger att det behövs en sågbod till och en sågare** när ett bygge väntar på brädor, sågboden går för fullt med fullt av timmer, och det ligger mer timmer på gården (`ShortageKind.Overloaded` i `sim/Advice/Shortage.cs`). Det ska ha varit så i drygt en minut, som med de andra varningarna om byggen. Är en sågbod redan utstakad, eller väntar den på sin sågare, sägs inget. Regeln är skriven för alla hus som gör byggmaterial av en råvara, men sågboden är det enda.
- **Bara när Lillstugan står.** Den första versionen sade det så fort det var sant, och på Grannarna är det sant redan minut fem, när skogshuggaren hinner före sågen. Då finns ingen som kan bli sågare. Nybörjaren byggde en såg som ingen stod i (i alla 24 matcher jag följde till minut fyrtio), och gav bort sex brädor och tre sten när de behövdes som mest: 36,3 procent vunna i stället för 52,5.
- **Nysågade brädor är inte kvarglömda.** Två brädor som ligger framme några sekunder räknades som att bärarna inte hinner, och väntan började om varje gång. Med den första versionen hade rådet därför inte kommit alls i min egen match, fast det var den som var skälet till det.
- **Mätt** med den låtsade nybörjaren på normal, andel vunna:

| | Förut | Den första versionen | Rådet som det är | Också om alla hus som står tomma |
|---|---|---|---|---|
| Grannarna, 400 matcher | 52,5 % | 36,3 % | 52,5 % | 46,8 % |
| Skogstjärnen, 1 000 matcher | 35,6 % | 35,6 % | 35,6 % | 31,1 % |
| Myrbäcken, 400 matcher | 50 % | 48,8 % | 49,5 % | 51,3 % |

  Rådet skadar alltså inte, men siffrorna visar inte heller att det hjälper: nybörjaren ställer ut ett hus i taget och får nästan aldrig höra det (ingen gång i hundra matcher på Grannarna, 7 av 400 på Myrbäcken). Den som ställer ut sju hus på en gång, som jag gjorde, får det. I min match på Grannarna kommer det 16:19.
- **Prövat och borttaget: att säga till om varje hus som står utan arbetare**, också när någon med yrket finns men är upptagen i ett annat hus. Det var sista spalten: sämre på två kartor av tre (Torpet på Grannarna 65 till 52 procent), och skillnaden på den tredje kan vara tur. Kaffet och verktygen gick till en bonde och en fiskare till, precis när snickaren och rekryterna behövde dem.

## Arons dom 26 december 2026: röken, rösterna och arbetet vid husen (F43)

Aron hade sett och hört filmerna från F38 till F41 och skrev:

- **Röken blir bolmarna (b).** "Det var inget lätt val med röken, men bolmarna är dina och intressanta så de går in i stilen helt, vi kör på det!" De tre andra utförandena tas bort ur koden, och röken som är målad på traktorn och ångpiskan blir av samma slag och följer vinden.
- **Rösterna fungerar.** "Rösterna funkar, jag hade dock nästan svårt att höra dom genom musiken så det var ingen stor skillnad, men kanske blir tydligare när man själv är den som klickar." Den styrande sessionen har bestämt att rösterna ska gå fram lite bättre: musiken viker undan ett par decibel medan någon svarar, hellre än att rösterna höjs.
- **Vinden** "ser bra ut", och "i övrigt verkar det bra": åskan, regnbågen, natten, vattnet, menyerna, stridens rörelser och folkets reaktioner står som de är.
- **Ett nytt steg, F43.** "Något jag funderar på är om en session ska kolla över rörelsemönster och animationer för föremål och folk i hus när arbete utförs, något som ser konstigt eller ologiskt ut? Något som går att förfina?" En session går igenom arbetet vid varje hus: vem som gör vad, var de står, vad de håller i, vart sakerna tar vägen och om ljudet stämmer, och rättar det som ser fel ut. Bara vy.

Frågan om en fast nyckel för plattans apk var inte besvarad då. Svaret kom senare samma dag (ovan).

## 2026-12-26: Musiken vek undan medan någon svarade (gäller inte längre)

Musiken gick ner 5 dB medan någon svarade (#146). Aron hörde den röra sig, och det är borttaget: se de rättade nivåerna överst. Två saker därifrån står kvar:

- **Den som svarar spelaren hörs nästan som mitt i bilden, var hen än står.** Rösterna följde zoomen som allt annat, och en order till en grupp utanför bilden gav ett svar som inte gick att höra.
- **Så mäter man:** `--stammar --ljudfro=7` till ett ljudprov sparar musiken, rösterna och resten var för sig, med samma slump varje gång.

## 2026-12-25: Sjätte speltestet: råd, order och stigar

Speltestet står i `docs/speltest.md` (sjätte omgången) och dagboken i `docs/granskning/speltest-6.md`. Bara råd, text, vy och gränssnitt är ändrat: reglerna är orörda, och `prestanda summor` ger samma summor.

- **Högerklick på en granne som står i hallonsnåret är en marsch, inte ett anfall** (`sim/Advice/ThicketOrders.cs`). Rådet säger "högerklicka mitt i ringen", och mitt i ringen står grannen. Ett anfall följer den som flyr hela vägen hem. Den låtsade nybörjaren på normal, 200 matcher per ruta, andel vunna:

| | Marsch till ringen | Anfall på grannen i ringen | Anfall, och ropas tillbaka |
|---|---|---|---|
| Skogstjärnen | 32 % | 6,5 % | 20,5 % |
| Grannarna | 47,5 % | 13,5 % | 32,5 % |

  Den som vill jaga använder knappen Anfall. Utanför snåret är högerklicket som förut. (Sedan regelversion 29 släpper anfallet den som flyr, se ovan.)
- **Rådgivaren ber om en kaffepyssling till när man är fler än tio** (`under_vapen` i `data/radgivare.json`). En räcker till tio, och det fick man veta när rasten redan var slut. Samma nybörjare:

| Normal | Förut | Med rådet |
|---|---|---|
| Grannarna, 400 matcher | 46,8 % | 52,5 % |
| Skogstjärnen, 1 000 matcher | 35,8 % | 35,6 % |

  Det syns alltså knappt i siffrorna: ingenting på Skogstjärnen (Torpet 43 till 45,8 procent, Storgården 28,6 till 25,4), och på Grannarna kan det vara tur. Rådet får stå kvar för att det svarar på något som hände mig i tre av fem matcher och inte skadar, inte för siffrornas skull.

- **Ett råd om en snickarbod till är prövat och borttaget.** Rekryter väntade på räfsor medan brädorna låg i hög i tre av mina matcher, men nybörjaren vann lika ofta med rådet som utan (46,8 mot 46,8 och 33,8 mot 33,3 procent, 400 matcher per karta). Ett råd som kostar brädor och inte ger något ska inte ges.
- **Logen tjatar inte om rekryter som är tingade.** Står det redan så många beställningar att högst en rekryt är ledig säger rådgivaren inget om att beställa.
- **Stigverktyget går fram till dörren** när det fattas några få rutor, högst sex (`sim/Advice/Roads.cs`). Tre omgångar i rad har stigen slutat en ruta för kort.
- **Berättaren säger när klockan vid snåret börjar gå**, åt vilket håll den går, och slutets kamera visar dem som står kvar i snåret i stället för mitten av ringen.
- **En order under rasten syns:** "Rast. Väntar på kaffe. Går sedan." Regeln är densamma, ordern gäller när rasten är slut.
- **Den som går ut utan skott säger det i Logen**, i rött innan man beställer. Antalet är grått som förut, för det hindrar ingen beställning.
- **Ett hus som aldrig har haft det det plockar i närheten säger vad det behöver** ("Behöver plommonträd inom 10 rutor") i stället för att det är slut.
- **Raderna efter en strid går i tur och ordning** i stället för att väljas av klockan.
- **Gräset i solen** är dämpat: det gulaste dras mot grönt i markens skuggare. Morgonens och kvällens ljus är orört.
- **Efter en förlust vid förråden** står det fortfarande ingen rad om varför på slutets bild. Jag prövade det beslutet genom att förlora så en gång (lätt, snabbstart, frö 903), och det går att förstå ändå: man har sett husen tas ett i taget.
- **`tools/spela.py`** kan låta matchen stå still mellan följderna (`--stilla`) och ritar bara bilderna som tas (`--rita` ritar allt). `--utan-gomt` gäller också matcher från menyn, lobbyn och repriserna.

## 2026-12-25: Ljuden till stridens egna rörelser (efter F39)

Åtta ljud fattades när rörelserna kom. Bara ljud och tecken i rörelserna: `sim/`, `net/` och `data/` är orörda, och samma strid ger samma rörelser som förut.

| Det som syns | Förut | Nu |
|---|---|---|
| Spottar i nävarna | tyst | ett spott, och handflatorna fyra tag mot varandra |
| Mössan | tyst | landar i gräset, dammas två gånger mot låret, svischar när segraren svingar den och sätts på igen |
| Räfsan på näsan | ett vanligt slag | ihåligt trä, ett "oj", och räfsan som faller omkull med en liten studs |
| Gåsen i byxbenet | en duns | tyget som ger sig, och sedan dunsen |
| Högaffeln som lossnar | något som bryts | rötter som slits av och jord som ramlar |
| Traktorns baktändning | bössans skott | en smäll i avgasröret, ibland två, och ett eko |
| Ångpiskans ventil | gåsens väsning | ånga som går ut med ett ryck och sinar i pustar |
| Oj och hurra | tyst | varje röst har två "oj", och den som vinner jublar |

- **Mössan kastas inte upp.** I listan stod en mössa som kastas och fångas, men i rörelsen håller hen i den hela tiden och svingar den. Ljudet följer det som syns.
- **De hörs i bildrutan där det syns.** Rörelserna har tecken med bildrutans nummer (`tecken` i `art/people/konster.py` och `art/animals/egna.py`), och `PersonView.Cued` säger vad som låter.
- **Sällan och lågt.** Tre strider med 38 personer i 80 sekunder gav två, sju och sex av dem, mot ungefär 255 slag i var och en. Bara näsan och baktändningen är nästan så starka som ett slag. Ett "oj" kommer högst var femte sekund, och högst två jublar på tjugo sekunder: först några stycken om minst tre av de egna står inom två rutor, annars en ensam, och sedan en ensam till, svagare.
- **"Oj" och hurra hör till rösterna** och stängs av med dem i inställningarna. De går vid sidan av den mun som svarar på order, så ett svar försvinner inte.
- **Oj är vokaler ur The Montreal Affective Voices** (CC BY 4.0), sju personer, en för varje röst. Hurraropen är grupper och en ensam som ropar, klippta inne i vokalen så att det inte är något ord. Ett hurra byggt av samma sju personer blev ett stön, så de som jublar är andra än de som säger oj.

## 2026-12-25: Stridens egna rörelser, och folk som märker vad som händer (F39)

Aron ville ha "lite mer speciella 'moves' i striderna", bara för synens skull och gärna lite humoristiska. Folket skulle också märka vad som händer runt omkring. Bara vyn är ändrad: `sim/`, `net/` och `data/` är orörda och alla summor lika.

**Hur ofta.** Det vanliga slaget är det vanliga. I en strid med 24 på var sida är ungefär vart sjätte slag något annat, i tre sorter (`game/View/Flourishes.cs`):

| Sort | Av slagen i den striden | Exempel |
|---|---|---|
| Ett annat slag | 13 av 100 | bakhand, med skaftet, biljardstöten, med locket, på knä, suggan slänger med trynet, två hugg av gåsen |
| En konst | ett eller två av 100 | snurrar räfsan, fintar, piruetten, trummar på locket, tittut bakom locket, "tog den?", Rosas svans, föraren hytter med näven |
| Något roligt | knappt ett av 100: några gånger per strid | volten, runt majstången, ett varv för mycket, tappar mössan, trampar på räfsan, fastnar i marken, hjälmen över ögonen, snodden på tummen, ett nytt ägg, traktorn baktänder, Brunte har fått nog |

Två roliga kommer aldrig inom åtta sekunder i samma strid, och den som står bredvid någon som gör en konst gör ingen själv. Chansen växer medan inget händer, så en liten strid får ofta också sin.

**Reglerna som gäller för den som lägger till en:**

- **Träffen flyttar sig aldrig.** Konsten börjar så mycket tidigare att den träffar när simuleringen räknar slaget. Räcker inte tiden, eller väntar sig hen själv ett slag mitt i, blir det det vanliga. Det roliga ligger helst efter träffen, i pausen, och klipps om hen ska vidare.
- **Valet räknas ur tick, person och matchens frö,** aldrig ur kameran, klockan eller figurens egen animation, och simuleringens slump rörs inte. Samma strid i 23, 30 och 60 bildrutor i sekunden och med kameran långt bort ger samma konster på samma tick.
- **Den som håller på att förlora gör inga konster.** Under 40 procents humör slår man bara som vanligt, så att det syns vem det är.
- **Ingen lämnar sin ruta,** och ansiktet, vapnet och färgen är desamma. Volten görs på stället.

**Pareringar och seger.** Ibland går pareringen nästan fel, någon duckar, och locket darrar eller snurrar. När de andra har gett upp jublar ungefär varannan av segrarna: räfsan i vädret, en snurr till, mössan. Den som är slut som artist pustar ut som förut.

**Djuren och ekipagen** har fått varsin egen sak eller två. Pojkarna på vedkatapulten håller för öronen, och ibland glömmer den ene att släppa armen och åker med upp.

**Det folket märker** (`game/View/Notices.cs` läser händelserna och vädret, `PersonView.Marker.cs` säger vad var och en gör):

- **Regnet:** någon känner efter med handen, någon drar upp kragen, och den som går håller i mössan. När det slutar skakar de av sig.
- **Ett färdigt hus:** hantlangarna rätar på ryggen med en hand i korsryggen och nickar åt det. De står kvar två sekunder längre än förut, om de inget annat har att göra.
- **En strid intill:** den som inget har för sig vänder sig dit och tittar, och rycker till när det smäller. Vinner det egna lägret åker mössan upp, annars skakar hen på huvudet. Den som går förbi sneglar.
- **Ett taget hus:** den som såg det tar sig för munnen. De som tog det jublar.
- **Den slagne på väg hem** ser sig om en gång och skakar på huvudet. De som står bredvid lyfter på mössan i stället för att vinka.
- **Den som kör förbi på vägen** får en vink, eller en nick av den som har händerna fulla.

Ingen syssla tar längre tid: allt görs i väntan, eller med bara huvudet och en ledig hand ovanpå gången. `art/people/vantark.py` mäter alla på alla kroppar, och ingen är så stor eller snabb att den ser ut som ett slag.

**Riggen läses rörelse för rörelse.** Med de nya rörelserna växte `folk_rig.json` från 15 till 23 MB, och C#-minnet gick från 203 till 355 MB i menyn. Rörelserna själva var bara en tiondel av det: resten var arbetsminnet för att läsa filen som ett enda dokument, och det blev kvar. Nu läses en rörelse i taget, och en rörelses bildrutor ligger i en enda lista i stället för en var. C#-minnet efteråt, före och efter steget:

| | Menyn | En ny match | Efter två timmar |
|---|---|---|---|
| Före | 203 MB | 213 MB | 85 MB |
| Efter | 102 MB | 112 MB | 114 MB |

Efter två timmar har .NET själv lämnat tillbaka det gamla arbetsminnet, och då syns vad rörelserna kostar: 29 MB. Bildminnet är detsamma på megabytet (346, 368 och 533 MB), och det längsta stoppet för skräpsamlaren också.

**Läsbarheten mäts nu också i rörelse.** `tools/lasbarhet.py` tog bilder av en stillastående strid, och där syns ingen ny rörelse. Med `--bilder=16 --mot=…/game` går striden, och samma ögonblick mäts i två versioner:

| | Folk mot mark | Svagast | Yta | Minst yta |
|---|---|---|---|---|
| Före | 26,9 | 20,5 | 63 % | 44 % |
| Efter | 26,9 | 20,4 | 63 % | 45 % |
| Om nästan varje slag vore en konst: före | 25,2 | 20,6 | 66 % | 52 % |
| Om nästan varje slag vore en konst: efter | 25,2 | 20,3 | 65 % | 47 % |

**Det som inte är perfekt:** på långt håll ser man att någon gör något annat, men inte vad. Mössan som åker av och hötjugan som fastnar behöver man vara ganska nära för att uppfatta. I en trång strid täcker folk varandra, och då kan en volt gömma sig bakom ryggen på någon.

Ark: `docs/stilprov/f39-rorelser.jpg` och `docs/stilprov/f39-marker.jpg`.

## 2026-12-25: Surfplattan, vad provet blev (F42)

Spelet går att bygga till Android och startar där. **Ingen har kört det på en riktig platta:** det är provat i Androids emulator, som har en vanlig datorprocessor, och på en dator med `--surfplatta`. Farten på plattan vet vi alltså inget om. Vad som är gjort var, och hur man provar, står i `docs/surfplatta.md`. Hur man installerar står i `docs/installera.md`.

**C# på Android** körs i Mono och inte i samma .NET som på datorn.

- **Reglerna blir desamma.** Samma matcher i Mono och i .NET på samma dator, alla uppdrag och alla kartor, gav samma kontrollsummor. Testerna går nu också på en ARM-maskin i flödet Tester, med samma jämförelse där.
- **Det går långsammare.** Ett tick tar 2,7 gånger så lång tid i Mono: 0,53 ms i medel och 14 ms som sämst, i en match med fyra gårdar i två timmar på byggdatorn. Taket är 100 ms, så också en mycket långsammare platta hinner med reglerna. Det som kan bli för mycket är bilden.
- **Bara arm64.** Plattor från före ungefär 2017 går bort. Det finns ingen förkompilering (ReadyToRun) för Mono, så den är avstängd för Android och bara där.

**Minnet** var det farligaste, för Android stänger den app som tar för mycket.

- **Kartans bilder läses i halva upplösningen** på plattan. Ingen egen uppsättning bilder: Godots bildfiler har redan de mindre storlekarna i sig, och den största packas aldrig upp. Bildminnet efter en halvtimme på Hallonbacken gick från 464 till 154 MB, och i menyn från 354 till 103. Hela spelet från 1610 till 1416 MB på datorn; i emulatorn tar en gård ungefär 700.
- På kartan syns det knappt. En skärm på elva tum med 2000 punkter visar ett hus i ungefär den storleken. Texten, gränssnittet, porträtten och berättelsen är i full upplösning.
- **Det går att ändra** på plattan under Inställningar, Kartans bilder, och gäller nästa gång spelet startar. På datorn finns raden inte: där är det alltid fulla (`--latta-bilder` provar de lätta).

**Marken var osynlig på Android.** Dess skuggare läste sjutton bilder, och en platta lovar bara sexton. På plattan ligger de nio mönstren i lager i en enda bild, och samma skuggare läser dem därifrån (`GroundPatterns.cs`). På datorn är den oförändrad, eftersom bilden ska vara lika på punkten.

**Musen först.** Den fungerar som på en dator, och allt som har en tangent går att klicka på. Undantagen är genvägar: fem på en gång med skift, och H. Gränssnittet är Stort från början på plattan, så att en knapp är 8 till 10 mm.

**Fingrarna blir en mus** på ett enda ställe (`Fingers.cs`): tryck, håll, dra, två fingrar, nyp. Resten av spelet vet inget om fingrar. Det är med flit det minsta: en riktig pekstyrning är ett eget gränssnitt, och listan över den står i `docs/surfplatta.md`. Jag skulle inte börja på den förrän provet har visat att plattan orkar.

**Hemknappen.** Android stannar den som inte syns, också nätet. I en match mot datorn sparas spelet och står i paus. I en match mot andra gäller det som redan fanns för den som tappar nätet: de andra väntar i trettio sekunder, sedan tar datorn över gården, och den som kommer tillbaka får den igen. Provat med hemknappen mitt i en match, i tolv sekunder: samma kontrollsummor hos bägge efteråt. En platta som är **värd** och läggs undan lämnar över värdskapet på samma sätt, men låt datorn vara värd. Skärmen slocknar inte av sig själv.

**Nyckeln** som apk:n är signerad med görs vid varje bygge och kastas. Repot är publikt, så den får aldrig ligga där. Priset är att en ny apk inte går att lägga över en gammal: den gamla ska bort först, och då försvinner sparade spel. Det går att slippa med en fast nyckel som ligger utanför repot, och det blev så (26 december, ovan).

**Utgåvan är orörd.** Flödet Export gör apk:n när någon kör det för hand. Utgåva frågar inte efter den.

**Datorn är oförändrad.** `sim/`, `net/` och `data/` är inte rörda. Skärmbilder från main och från grenen är lika på varje punkt.

## 2026-12-25: Den sista balansen (F7a, tredje delen), regelversion 28

Fyra saker bestämdes i slutrundan (nedan): den som följer rådgivaren ska kunna vinna, en grupp ska stanna där den ställts, småreglerna ur femte speltestet, och Hallonbackens svaga plats. Här står vad det blev och vad mätningarna gav.

### Den som följer rådgivaren

`sim.cli -- nyborjare` spelar en gård som gör det rådgivaren säger, ett råd i taget, med en nybörjares takt (`sim/Ai/AdvicePlayer.cs`). Det är inte en människa, men den gör samma misstag som femte speltestet: fem man vid minut 31.

- **Klockan vid snåret går för en gård först när den har kokat sin första burk** (`jars_to_start` i `data/snaret.json`). Den som står där utan sylt vrider ändå tillbaka grannens klocka och bestämmer vem som plockar.
- **Datorns första trupp är en man större än grannens** och inte alltid åtta: minst fyra och högst åtta på normal, fyra på lätt, minst tio på svår. Åtta man stod i snåret strax efter att en ny spelare hade byggt sin loge.
- **Normal kastar in hela armén vid snåret först när en minut återstår** (`desperate_percent` 90, förut 60). Lätt och svår gör det som förut efter sex minuter.
- Rådgivaren, tidningen, handboken, rutan uppe till höger och ringen på kartan säger nu när klockan väntar på den första burken.
- I vilken ordning råden kommer spelade nästan ingen roll: sju olika ordningar gav samma vinst inom fem procentenheter.

| Nybörjaren vinner, % | Normal, förut | Normal, nu | Lätt, förut | Lätt, nu |
| --- | --- | --- | --- | --- |
| Grannarna | 17 | 47 | 71,5 | 85 |
| Slätten | 17 | 35,5 | 70 | 82,5 |
| Myrbäcken | 17 | 38 | 78 | 83,5 |
| Skogstjärnen | 13,5 | 32 | 53 | 65 |

Två hundra matcher per karta och svårighet, frön från 880000. Efter den mätningen ändrades bara Hallonbacken och Torpets bärare på gårdar med fler än 54 hus.

Minuten är vald efter nybörjaren. Med en vakt på 200 procent och 150 matcher per karta vann hen på Grannarna och Skogstjärnen 59 och 52 procent när normal aldrig kastade in allt, 52 och 35 när den gjorde det vid 90 procent av tiden, 37 och 35 vid 80, och 25 och 34 vid 70. Utan den sista stöten blev Myrbäcken för lätt (74 procent).

### En grupp stannar där den ställts

- Utan order att anfalla släpper gruppen en fiende som är mer än åtta rutor från platsen (`hold_radius` i `data/units.json`) och går tillbaka. Den som har fått ett anfall jagar som förut (ändrat i regelversion 29).
- Vid snåret går högst hälften och äter åt gången. Hur långt man går till ett kafferep är oförändrat, trettio rutor: kortare gjorde att vakten svalt på de kartor där bordet står långt bort.

### Småreglerna

- **Låset ärvs.** En vara som spelaren har spärrat i alla hus som tar den är spärrad också i ett nytt hus. Förfining: bara om minst ett av dem är av samma slag, och förråden räknas inte. Annars ärver ett nytt kafferep att kaffet är spärrat i köket.
- **Handlaren har nog** vid 40 koppar kaffe och en till per man, 5 verktyg och 12 dunkar bensin, och lämnar 4 vedträn åt husen som eldar. Han kan turas om mellan verktyg och kaffe. Med 20 koppar vann Torpet ungefär tio procentenheter oftare, för Storgården köper allt sitt kaffe.
- **Logens kö går runt**: en av varje i tur och ordning. Det som inte kostar en rekryt går först, och rekryterna sparas till en maskin som har allt annat klart.
- **"Turas om" hoppar över** den utrustning som ingen i logens kö väntar på, medan någon väntar på något annat som huset kan göra.

### Ett tidigt anfall

Förr byggde datorn sin loge efter grannens, men beställde lika många räfsor som vanligt och lärde upp folk först när den stod klar.

- **Är det minst tre steg kvar till den egna logen när grannens står är gården överrumplad.** Då är första truppen större (`squad_behind`: fyra på lätt, tolv på normal och svår), rekryterna lärs upp medan logen byggs, och ingen går till snåret förrän truppen är fulltalig. Två datorer överrumplar i praktiken aldrig varandra, så vanliga matcher är som förut.
- **De som är svagare väntar vid logen** med gubben i stället för att gå emot en och en.

Tio räfsor mot en gård på Grannarna, med logen byggd åtta minuter före (frön från 61000):

| Datorn slagen, % av 256 | minut 26 | minut 28 | minut 29 | minut 31 | minut 32 | minut 34 | minut 31, tolv minuters försprång |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Normal, förut | 26 | 11 | 9 | 41 | 27 | 7 | 5 |
| Normal, nu | 1 | 1 | 0 | 2 | 2 | 0 | 2 |
| Svår, förut | 47 | 29 | 3 | 29 | 23 | 3 | 5 |
| Svår, nu | 3 | 4 | 1 | 1 | 1 | 2 | 9 |

**Rättelse av ett äldre tal.** "Tio räfsor vid minut 30 slår en normal dator i 56 procent" (nedan) mättes på minut 30 jämnt, när kafferasten börjar. Provet ställde ut räfsorna ett ögonblick efter att rasten hade börjat, så de slapp den och gick rakt mot en gård där soldaterna satt med sitt kaffe. Dessutom rustade ingen före anfallet, så datorn såg en tom loge. Nu växer truppen fram vid logen, som i en riktig match, och provet går minuterna före och efter rasten.

### Snabbstarten och vakten vid snåret

Med reglerna ovan hade snabbstarten blivit en kapplöpning: den som kom först till snåret vann oftast, matcherna tog 34 minuter i stället för 44, och två av tre avgjordes där. Förut tappade den som höll snåret det när vakten gick hem och åt. Nu gör den inte det, och den andra gården skickade aldrig mer än sex räfsor mot fem.

- **Vakten får vara en och en halv gång så stor** när någon redan står där (`most_percent` 150 i `data/ai/dator.json`, förut 120). Snåret byter ägare fyra till fem gånger i en snabbstart (med de gamla reglerna fem till sex). På vanlig start märks det inte. Med 200 procent avgjorde snåret mer än varannan vanlig match, för då räckte armén inte till något anfall.
- **Storgården har fyra gäss i boden** i en snabbstart (`data/snabbstart.json`), förut inga. Hönsen i Torpets hönshus blir soldater, men det blir inte kon. Gässen går fem och fem, så skvadronen väntar på den första ungen. Med fem stod den klar med logen, och Torpet vann bara 35 och 38 av hundra (Grannarna och Slätten).

### Kartorna

Startplatserna mäts också med snabbstart, och där syntes skillnader som en vanlig match gömmer.

- **Hallonbacken.** Dörren sitter mitt under huset. På en karta som är speglad också uppifrån och ned har de två i söder därför längre från dörren till mitten: 38 och 40 sekunder mot 31 och 34. Snåret ligger nu två rutor åt öster och sex åt söder, och vägen är 34–37 sekunder för alla (`startplatser --marscher`). Kartans prov kräver det i stället för att snåret ligger mitt på kartan. Äng, skog, sten och sjöar mellan gårdarna ligger också lika långt bort från alla fyra; förut hade de i norr sin äng betydligt närmare.
- **Plommonträden på Hallonbacken** står nu lika långt från snåret för alla fyra. Tre av gårdarna nådde sina träd från hallonkanten, och bärplockarna lade halva tiden på kart: 9 hallon mot 14 för plats 1 vid minut 48. Nu plockar alla 12 till 15.
- **Torpets extra bärare på en stor gård** är tre i stället för tolv (`big_farm`). Tolv valdes när Torpet var svagt på Hallonbacken. Med de nya reglerna gav tolv Torpet 64 procent där, och tre ger 55 (408 matcher, frön från 900000).
- **Myrbäcken.** Landsvägen går över södra vadet i stället för rakt igenom hallonsnåret. Torpet vann 61 procent med den gamla vägen och lika många utan väg, men 54 med den nya (600 matcher var). Varför vägen spelar så stor roll vet jag inte. Plommonträden på östra sidan har flyttats: bärplockarna från plats 2 nådde dem från snåret och plockade kart halva tiden.
- **Skogstjärnen.** Tjärnen ligger mitt emellan gårdarna. Den bredde ut sig åt öster och skyddade plats 2, som vann 57 av hundra. En skogsudde väster om snåret är borta, så att vägen dit är lika lång för båda.

**Prövat och förkastat:**

- Att datorn plockar kart bara när logen behöver det. Det gjorde ingen nytta på Myrbäcken och gav Torpet sex procentenheter till på Skogstjärnen.
- Att flytta plommonträden på Skogstjärnen också. Där plockar båda gårdarna lika mycket kart. Utan den kokar de tolv burkar i stället för åtta till minut 48, men snåret avgjorde ändå bara 22 procent av matcherna och Torpet vann 58.
- Att flytta en hallonkant på Hallonbacken närmare plats 4. En ruta gav antingen ingen skillnad eller dubbelt så många hallon som de andra.

### Slutmätningen

Dator mot dator, `main` med regelversion 27 → nu. Tusen matcher per karta för två, 408 på Hallonbacken och 400 för svårighetsgraderna, frön från 200000 som inget tal är valt med.

| Karta | Torpet vinner, % | Plats 1 vinner, % | Avgjort vid snåret, % | Minuter | Inom 45–75 minuter, % |
| --- | --- | --- | --- | --- | --- |
| Grannarna | 47,5 → 51,5 | 45,3 → 47,9 | 33 → 36,1 | 64 → 61 | 83,3 → 88 |
| Grannarna, snabbstart | 54,5 → 50,2 | 48,1 → 47,2 | 35,5 → 45,4 | 44 → 38 | – |
| Slätten | 52,7 → 53,8 | 47,2 → 51,2 | 38,5 → 35,1 | 62 → 60 | 85,6 → 88,6 |
| Slätten, snabbstart | 56,9 → 48,7 | 52,7 → 47,5 | 37,4 → 49,2 | 44 → 38 | – |
| Myrbäcken | 52,3 → 51,8 | 47,1 → 47,7 | 35,7 → 33,7 | 61 → 60 | 87,6 → 89,3 |
| Myrbäcken, snabbstart | 56,7 → 49,4 | 48,7 → 49,4 | 38,8 → 48,8 | 41 → 38 | – |
| Skogstjärnen | 54,5 → 49,3 | 46,7 → 47,9 | 29,2 → 20,6 | 67 → 62 | 73,4 → 85,7 |
| Skogstjärnen, snabbstart | 54 → 52,3 | 43,4 → 44,7 | 28,6 → 30,5 | 46 → 40 | – |

| Hallonbacken | Plats 1 | Plats 2 | Plats 3 | Plats 4 | Torpet vinner | Avgjort vid snåret | Minuter |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Vanlig start, förut | 33,1 | 27,5 | 18,6 | 20,8 | 59,3 | 39,7 | 92 |
| Vanlig start, nu | 23,8 | 27,2 | 27,7 | 21,1 | 55,6 | 44,4 | 92 |
| Snabbstart, förut | 37,5 | 28,4 | 20,1 | 14 | 58,8 | 43,9 | 74 |
| Snabbstart, nu | 27,7 | 27,9 | 23 | 21,3 | 48,5 | 45,8 | 70 |

Svår mot normal: 78,5 → 82,8. Normal mot lätt: 87 → 86.

### Det som inte nådde målet

- **Skogstjärnen avgörs vid snåret i var femte match**, inte var tredje. Målet är minst en fjärdedel. Båda gårdarna plockar mycket kart där, och att flytta träden hjälpte inte.
- **Nybörjaren på Skogstjärnen** vinner 32 procent på normal och 65 på lätt. Målen är en tredjedel och två tredjedelar, så det är på gränsen.
- **En snabbstart avgörs vid snåret nästan varannan gång** och tar 38 till 40 minuter i stället för 41 till 46. Den som står kvar i snåret håller det. Det finns inget mål för den siffran, men det är värt att känna efter när Aron spelar.
- **Plats 1 på Skogstjärnen med snabbstart** vinner 45 procent. Med vanlig start är det 48.
- **Hallonbacken tar en och en halv timme.** Så var det förut också.
- **Lätt mot lätt** slutar oavgjort efter två timmar i 3,5 procent av matcherna (200 matcher). Målet är att någon alltid vinner. På `main` var det 3 procent.

## 2026-12-25: Vädrets ögonblick, natten, vattnet och menyerna (F41)

Aron ville ha mer liv i bilden och ljudet. Det här är det som händer sällan eller syns i ögonvrån. Bara vyn är ändrad: summorna är desamma.

**Åskan** (`game/View/Storm.cs`). Den kommer bara i de hårdaste skurarna, ungefär var tredje, och följer matchens frö och klocka som allt väder, så en repris har samma blixt på samma ställe. En blixt är ett enda mjukt sken: det tilltar på en tiondel, klingar av på en knapp sekund och ger skuggor från det håll det slog ner. Det blir aldrig vitt, det blinkar aldrig två gånger, och det går minst fem sekunder på väggklockan till nästa, också i en repris i åtta gångers fart. Det är för den som är känslig för blinkande ljus. Mullret kommer efter 0,7 till 6,5 sekunder, senare och dovare ju längre bort det var. Den som har valt alltid dagsljus får ingen åska.

**Regnbågen** (`Rainbow.cs`) står mitt emot solen när regnet drar bort och solen är låg, i sju skurar av tio där det går. Den är målad i vattenfärg, ligger under gränssnittet och är borta efter en halv minut.

**Marken torkar.** Efter regnet är den mörkare och blank, och pölarna på stigar och gårdar krymper. Regnet hörs över skogen innan det når gården och när det har dragit bort, och det droppar från taken så länge det är blött.

**Natten.** Fönstren fladdrar som fotogenlampor, och skuggaren och lampskenet på marken räknar med samma formel, så att de går i takt. Lampan skruvas ner innan den släcks, i stället för att fönstret slocknar på en gång. En fjärdedel av fönstren lyser hela natten (förut en tredjedel). Nattfjärilarna är en till fyra vid varje lykta och en vid vart tredje fönster, inte i regn och inte när man ser gården på långt håll. De ligger under pratbubblorna.

**Vattnet** speglar himlen efter klockslag och väder, mest i gryningen och skymningen, och skogen mörknar i kanten. Stranden är mjuk: blöt sand, grunt vatten och ett litet svall. Vassen har en egen skuggare (`vass.gdshader`) där varje strå rör sig för sig. Vinden (F38) lutar den i vågor som i säden, och en stilla kväll rör den sig bara av krusningarna. Fisken som vakar (`Fish.cs`) är som humlorna: den finns där kameran är och hör inte till matchens frö.

**Menyerna.** Ett blad vänds på 0,4 sekunder mellan menyn, kartbordet, bilderbokens sidor och tidningen, och bakåt när man går tillbaka. Papper läggs på bordet på 0,2. Det nya är på plats redan när bladet börjar vändas, och bara bilden rör sig: ett klick träffar det nya direkt, och den som klickar fort byter blad mitt i vändningen. Skärmbilder, `--spela` och spel utan fönster hoppar över alltihop.

**Ljuden** är klippta ur inspelningar som redan fanns. Åskan är hagelbössan, stockarna och stenfallet i en femtedel av farten, bladet är torrt gräs, och regnet över skogen är regnet med ljusa toner borttagna.

## 2026-12-25: Vinden och röken (F38)

Vinden fanns, men den var lika stark dygnet runt, i sol och i regn, och kom alltid från vänster. Nu har den ett väder, och mer följer den (`game/View/Wind.cs`, `game/Shaders/vind.gdshaderinc`). Bara vy: `sim/`, `net/` och `data/` är orörda.

**Vinden.**

- **Styrkan** följer klockan (mest mitt på eftermiddagen, nästan inget efter nio på kvällen), dagen (en dag blåser det mer än en annan) och vädret. Under timmen före en skur går den från omkring 0,6 till 1, i takt med att fåglarna tystnar, och i regnet lägger den sig lite. Allt räknas ur matchens frö och klocka, så alla i samma match har samma vind och inget sparas.
- **Hållet** är från vänster två dagar av tre och från höger den tredje, lite snett, aldrig rakt mot den som tittar: då syns det inte i en bild från sidan. Den vänder på natten, när den är för svag för att det ska märkas.
- **Byarna** är fyra långa vågor som driver med vinden, sju till tjugo rutor. Genom säden och det höga gräset går dessutom en kortare krusning, så att vågorna syns vandra över fältet. I den låga ängen målar byn ljusa drag i gräset. Marken själv flyttas aldrig: rör sig den ser det ut som att gården gungar.
- **Träden** står med stammen och rör sig i kronan. Tvätten och flaggorna blåser åt rätt håll, och en flagga hänger i lä och svänger runt sin stång när vinden vänder. Tuppen på hönshuset pekar mot vinden. Regnet lutar med den, och molnen driver åt samma håll.
- **Folk, hus och markeringar rör sig inte i vinden.** Gruppernas fanor hänger aldrig, för dem ska man kunna läsa.
- **Ljudet** har samma styrka som det som syns, och en by som går genom bildens mitt hörs.

**Röken.** Varje puff bärs av vinden där huset står från det att den lämnar skorstenen: rakt upp en stilla kväll, böjd på mitten när en by går förbi, nertryckt och kortare i blåst och regn. Smedjan, rökeriet och uppfinnarens verkstad ryker mörkare, och bagarugnen störst. Krutröken ritas i samma stil.

**Bolmarna valdes** (Aron, 26 december) bland fyra utföranden: en bilderboks rökmoln, med tuschkontur runt hela molnet och krumelurer inuti. Den krymper bort i stället för att tona ut. De tre andra (puffarna, laveringen och penseldragen, bilden finns i `docs/stilprov/f38-roken.jpg`) är borta ur koden och arket, och `--rok` med dem.

**Traktorn och Ångpiskan ryker likadant.** Röken var målad i deras bilder och följde med som en hatt. Nu ritas den som ur en skorsten, men mindre och kortare: den ligger kvar i luften där den släpptes, så att den drar ut sig bakåt när de kör, och vinden tar den. Avgaserna blåses upp ur röret med lite fart, och röken ligger bakom ekipaget, så att den aldrig skymmer föraren. Hur mycket det ryker följer rörelsen: lite på tomgång, mer i striden, ingenting när motorn hostar till och ett stort moln när den baktänder eller ventilen pyser. Utan bränsle ryker det inte.

## 2026-12-25: Röster utan ord, och musikens varianter (F40)

Bara ljud: `sim/`, `net/` och `data/` är orörda. Rösterna är ett prov som Aron ska lyssna på. De är på från början och stängs av med Röster i inställningarna, och då låter det som förut.

**Rösterna**

- **De är inspelade människor.** Hummandena är ur MoTT, ett forskningsmaterial med det man säger medan någon annan pratar ("mm", "mhm", "hm", en suck), CC BY 4.0. Frustningarna, harklingarna och ett brummande är ur FSD50K, CC0. Visslingarna är ur ett försök på Zenodo där folk härmade melodier, CC0. Ingenting är talsyntes.
- **De är omstämda:** en mindre kropp för Torpets pysslingar, en större för Storgårdens bönder. Storgårdens två män är samma person i två storlekar, och alla frustningar är en och samma man. Hur står i `art/ljud/voices.py`.
- **Torpet har tre röster, Storgården fyra** (två män och två kvinnor). Torpets är låga, korta och frustande. Storgårdens är bredare och hummar i två toner. Algot har den lägsta rösten på Torpet och Holger den bredaste på Storgården.
- **Var och en har samma röst hela matchen.** Den räknas ur personens nummer, som namnet, och tonen ligger lite olika för två som delar röst.
- **Tre slags svar:** vald, en order, och muttrande. Den muttrar som är hungrig, väntar på en plats vid bordet, går hem för dagen eller har slut på det hen arbetar med, och den som blir klickad på en femte gång i rad.
- **Någon muttrar av sig själv** när något just har tagit slut i ett hus i bild, svagt och högst var fyrtionde sekund, aldrig under en strid.
- **Bara en mun åt gången.** Medan någon svarar, och en tredjedels sekund till, hörs träskorna eller skaften i stället, som förut. Alla varianter av ett svar hörs innan något kommer igen.
- **En grupp svarar när den väljs,** inte bara när den får en order. Den soldat man klickar på är den som svarar.
- **Djuren är som förut:** Sixten, Major, hönsen, gässen, suggorna, Rosa och Brunte. Cykelkåren plingar på en order och hummar när den väljs.
- **"Ingen talar" i F31** gäller inte längre. Orden står fortfarande bara i panelen.

**Musiken**

- **Gårdens fem låtar har fått två dräkter till var, och natten en egen uppsättning av fyra.** Gitarr, flöjt och klarinett är nya bredvid fiolen, dragspelet och de andra. Samma melodier och tonarter, repriserna i annan ordning (`art/ljud/variations.py`).
- **Alla fem låtarna spelas innan någon kommer igen,** och då i nästa dräkt (`game/Audio/TuneOrder.cs`). Med pauserna går det nästan en timme innan samma inspelning hörs igen, mot en knapp tjugo minuter förut.
- **Natten** räknas från kvart över åtta på kvällen till halv tre på spelets klocka. Då är låtarna långsammare och glesare, 4 dB svagare och med längre pauser. Den som har valt dagsljus jämt hör dagens musik jämt.
- **Marschen** kom tillbaka som enda låt så fort det fanns en armé, resten av matchen. Nu spelas den när armén samlas och sedan var fjärde gång.
- **Stridens och snårets musik** är orörd.

**Vad det kostar:** musiken går från 12 till 27 MB och rösterna tar 7,5 MB.

## 2026-12-25: Cyklarna, ekipagen och djuren i strid (F37)

Aron såg att cyklisterna slogs från sadeln genom att studsa fram och tillbaka, och att spåren tog slut där striden började. Båda hade samma orsak: på sin plats i striden sköts alla figurer fram och tillbaka av samma kod, som är gjord för folk som tar ett steg i slaget. Ett hjul kan inte det, och därför ritades inga spår då. Bara vyn är ändrad.

**Cykelkåren.** Räfsan fälls när stormningen börjar, och den första stöten görs från sadeln i full fart. Sedan kliver cyklisten av (`game/View/PersonView.Cykel.cs`):

- Den som har räfsan fälld hoppar av med den i handen. Den som kom cyklande utan att storma ställer cykeln på stödet och tar räfsan från ramen. Det tar en knapp sekund respektive drygt en.
- Till fots är hen en räfsa bland de andra: samma ansats, slag, träff och parering, i alla fem vyerna. Slår reglerna medan hen kliver av kommer slaget när hen står på marken.
- Cykeln står kvar på stödet där den lämnades, och ingen ställer sig i den. När ingen fiende är inom tre rutor och det har varit lugnt i ett par sekunder, eller när gruppen får order att gå, springer hen till cykeln, lägger räfsan på ramen och sitter upp.
- Den som blir slagen slänger räfsan och går hem till fots. Cykeln står kvar en stund och bleknar bort, som traktorn och katapulten gör. Den som ger upp i sadeln kliver av först. Den lämnas hellre än leds hem: den som går hem ser likadan ut som alla andra slagna, och det läses på håll.

**Spåren** följer hjulen ända in i striden och ut igen. Den som står still, svänger runt på fläcken eller har klivit av lämnar inga. De räknas som förut en gång per tick ur simuleringen, och provet ger samma summa med kameran nära, långt borta och i 60 bilder i sekunden.

**De andra.** Provet `--studs` räknar hur ofta någon byter håll medan hen slåss, i vändningar per sekund:

| | Förut | Nu | Före | Efter |
|---|---|---|---|---|
| Traktorn | Knuffades fram och tillbaka i varje slag | Står emot med bakhjulen spinnande och nosen som lyfter. Var tredje stöt backar den, om det är fritt bakom, och kör på med fart | 1,26 | 0,23 |
| Höskrindan | Gled fram och tillbaka medan pojkarna sköt | Står still. Pojkarna skjuter, och hästen står | 0,80 | 0,04 |
| Ångpiskan | Gled fram i varje slag | Står still med pannan i gång. Piskan gör arbetet, och mellan slagen snurrar den sakta | 1,10 | 0,05 |
| Vedkatapulten | Gled åt sidan i trängseln | Står där den hejdades, vänd mot dem som kommer | – | – |
| Rosa | Gled mot fienden i varje stöt | Står på sina fyra ben, stångas med huvudet och krafsar i marken mellan stötarna | 1,00 | 0,00 |
| Fläskkavalleriet | Gled som Rosa | Suggan buffar med trynet och bökar emellan, och ryttaren har lansen fälld | 0,56 | 0,18 |
| Hönsen | For rakt in och ut | Springer runt den de retar, kastar ägg och nyper när äggen är slut | 0,68 | 0,38 |
| Gässen | Tog språng fram och tillbaka | Står med sträckt hals och väser, och hugger med näbben | 0,96 | 0,28 |

Cykelkåren går från 0,80 till ungefär detsamma, för nu tar de fotfolkets steg i slaget, och fotfolket ligger på 0,8–1,0. Vedkatapulten byter inte håll så ofta att provet säger något.

**Ljudet:** stödet som fälls ut med en liten skräll i ringklockan, och räfsans skaft mot ramen när den tas och läggs tillbaka. Den som slåss till fots ringer inte i klockan.

Bild: `docs/stilprov/f37-strid.jpg`.

**Det som inte är perfekt:** i en trång strid står cyklar och folk ibland framför varandra. Hönsen är så många på så liten yta att de fortfarande täcker varandra.

## 2026-12-25: Djuren åt åtta håll (F36, andra delen)

Nu vrider sig allt som går på kartan på samma sätt. Sixten, Major och vakthunden, höns, gäss, grisar, suggor, kor och får, hönschocktruppen, gässen, fläskkavalleriet och Rosa med sina ryttare, och rådjuren har fått vyerna snett framifrån och snett bakifrån. Bild: `docs/stilprov/f36-djuren.jpg`.

- **Ett sätt att vända sig.** Den gamla vändningen, där djuret trycktes ihop och bytte bild när det var som smalast, är borta ur spelet. Djuren vrids ett åttondels varv i taget som folket, och ett stort djur tar längre tid på sig än ett litet: en katt vänder om på en tredjedels sekund, en ko på det dubbla.
- **De sneda bilderna är ritade ur en modell** (`art/animals/djurmodell.py`), så att fläckar, sadlar och täcken ligger på kroppen och går över ryggen. Rörelserna räknas ut ur sidovyn: gång, språng, bete, hugg och stångning stämmer steg för steg med bilden från sidan, och en ny rörelse får sina sneda vyer av sig själv.
- **Hönorna kastar ägg åt alla håll.** Kastet fanns bara från sidan. Majors skall och det som görs sittande gör det fortfarande, och då vrider sig djuret dit först.
- **Flaggan och lansen täcker ingen.** Vimpeln ligger bara framför när djuret syns rakt bakifrån, och fläskkavalleristens resta lans lutar ut från hen i stället för att stå mitt i ansiktet.
- **Bara från sidan syns nu** haren, kråkan, svalan och grodan, som är för små eller för snabba, och skvadern, älgen och luciahönan, som bara dyker upp ibland.

**Vad det kostar.** Bilderna tar 535 MB mot 529 i en stor match, och ritade ting och ritanrop är exakt desamma. Folket syns lika bra i alla sju ljusen, kontrollsummorna ur 20 matcher och de vilda djurens är oförändrade.

## 2026-12-25: Allt folk och alla soldater åt åtta håll (F36, första delen)

Aron såg provet och gick längre än domen: "Blir det inte konstigt att ha folk som för sig olika om dom går bredvid varandra på en väg?" och "bry dig inte om kostnaden utan gör det som blir bäst." Alla 94 figurer i båda lägren har nu fem vyer, och speglade blir det åtta håll. Växeln `--riktningar` och provets egen lilla atlas är borta: det finns ett sätt. Bild: `docs/stilprov/f36-folket.jpg`.

- **Var och en vrids ett åttondels varv i taget** när hen svänger, från den vy hen är i till nästa, så att ingen byter bild i ett hopp. Rörelserna räknas ut ur sidovyn och framvyn ihop (`art/people/halvprofil.py`), så en ny rörelse får sina sneda vyer av sig själv.
- **Soldaterna vrids också i strid:** ansats, slag, träff och parering, och slangbellan siktar åt det håll stenen flyger.
- **Räfsan hoppar inte längre.** Rakt framifrån och bakifrån ligger den på axeln när soldaten går och hålls i båda händerna när hen slåss, som från sidan. Det var de gamla vyerna som ritades om.
- **Arbetet vid huset är kvar i sidovy.** Den som kommer gående snett vrider sig ett steg i taget till sidan och börjar arbeta först när hen står rätt, i stället för att slå om mitt i steget.
- **De som sitter på ett ekipage** (förare, ryttare, cyklister) vrids snett med det. Händerna följer styret och ratten. Tomtarna på julafton och mannen som jagar sin hatt har också fått vyerna.

**Vad det kostar.** Bilderna tar 524 MB mot 486 i en stor match, och rörelserna 24 MB till i minnet. Ritade ting per bildruta är desamma, och första bilden kommer lika fort.

Djuren kom i andra delen, avsnittet ovanför.

## 2026-12-25: Åtta riktningar för folket, ett prov (F33, tredje delen)

*Provets växel och atlas är borta sedan F36 (avsnittet ovanför).*

Aron frågade: "Skulle vi tjäna på att till och med ha 8 riktningar på alla enheter? Är det konventionellt i denna typen av spel?" Ja, det är det vanliga i äldre strategispel, och Knights and Merchants ritar sina figurer åt åtta håll. Hos oss har reglerna redan åtta riktningar, men folket är ritat i tre vyer (sidan, framifrån och bakifrån), och den som går snett visas från sidan.

**Provet.** Bäraren på Torpet och räfsan på Storgården är också ritade snett framifrån och snett bakifrån, för att gå, stå, springa och bära (`art/people/halvprofil.py`). Det ligger bakom en växel och syns inte i spelet: `--riktningar=8` visar provet och `--riktningar=4` samma två figurer med dagens vyer. Bild: `docs/stilprov/f33-atta-hall.jpg`.

**Hur ofta går någon snett?** Mätt i 16 matcher, dator mot dator, på de fyra kartorna för två:

| Vem | Del av tiden som är snett |
|---|---|
| Bärare på väg | 25 % |
| Annat folk på väg | 28 % |
| Soldater på väg | 35 % |
| Soldater i strid | 47 % |
| Soldater som står stilla | 16 % |

**Blir det bättre?** Ja, men olika mycket för olika folk.

- **Soldaterna: tydligt.** En kolonn i en sväng vrids ett led i taget i stället för att slå om från sidan till ryggen. I strid är nästan varannan soldat vänd snett. Det är dessutom inte bara utseende: ett slag i flanken eller ryggen gör dubbel skada, och gruppen ställs upp åt ett av åtta håll, men idag ser den som står snett likadan ut som den som står åt sidan.
- **Bärarna: lite.** De går snett i korta bitar mellan raka, och på gården får man leta efter skillnaden. Det syns i filmens sista bit.
- **Folk i arbete: inte alls.** De arbetar vända mot sitt hus, och 35 av folkets 136 rörelser finns ändå bara från sidan.

**Vad det kostar.** Det som ritas om är kroppen, ansiktet, hatten, skorna och det på ryggen. Rörelserna räknas ut ur sidovyns och behöver inte göras om, men i strid måste vapnets vinkel ställas in och granskas för hand i de tjugo rörelserna. Antalet ritade ting per figur är detsamma. De två nya vyerna tar lika stor plats som fram och bak gör idag, så resten går att räkna ut. Arbetet är tid för en session som den här, räknat från provets två figurer, som tog en dryg halvtimme:

| Vilka | Figurer | Nya delar | Bildminne | Arbete |
|---|---|---|---|---|
| Soldater till fots, båda lägren | 16 | ca 180 | 6 MB | ungefär en timme, med striden och granskningen |
| Bärare, båda lägren | 8 | ca 100 | 3 MB | en kvart till |
| Allt annat folk | 70 | ca 740 | 25 MB | två till tre timmar, mest hattar: 49 slag i två nya vyer |

För allt folk blir det alltså ungefär 35 MB till de 67 som folkets ark tar nu, och rörelsefilen växer från 6 till knappt 9 MB. Minnet avgör inte frågan.

**Min dom: gör soldaterna, i gång, stillastående och strid, och ta bärarna på köpet.** Låt resten av folket och allt arbete vara. Djuren har kvar sina tre vyer, och ekipagen har redan tio.

**Det som inte är bra i provet.** Räfsan ligger på axeln från sidan och snett, men hålls upprätt rakt framifrån och bakifrån, så den hoppar till när någon svänger förbi de hållen. Det är de gamla vyerna som ska ändras, och det hör till steget om det blir av.

Aron ser filmen först. Till dess är ingenting ändrat för den som spelar.

**Rättat i samma veva.** På ett ekipage som svängde förbi rakt framifrån bytte de två på vedkatapulten plats med varandra, för att bilden spegelvänds där. Nu har folket och flaggan egna platser i den spegelvända bilden och sitter kvar på sin sida (`speglat` i riggen). Det som är målat på själva ekipaget, som luckan på ångpiskan, byter fortfarande sida.

## 2026-12-25: Dörrar, fönster och tak i rätt ordning (F35)

Alla 37 hus i båda lägren och alla utseenden (146 bilder) är genomgångna, stängda, öppna, med någon på väg in, om natten, som tagna, under bygget och rivningen, på plan mark och i backe. Felen hade sju orsaker, och de är rättade där de uppstod:

- **Spelet la det som rör sig överst på husets bild.** En öppen dörr låg därför utanpå farstutaket, balkongen, markisen och takfoten, sågklingan utanpå bänken och stenblocket utanpå trefoten. Så hade det varit sedan delarna började röra sig. Nu göms delen där något är målat framför den. Vad det är räknas ut ur ritkoden (`art/kit/framfor.py`), inte hus för hus.
- **Öppna portblad ritades före fönstren bredvid**, så att fönstret låg på bladet: Ladugården, Bryggstugan, Uppfinnarverkstan och Logen. Bladen ritas nu sist på väggen.
- **Saker vid väggen ställdes vid övervåningens fot** i ett av utseendena på Boden och Kvarnen och svävade.
- **Uppdelningen i hus, saker och mark (F32) hade kastat om några drag.** Kökets tallrik och syltburkar låg bakom disken, och sågklingan bakom bänken i Sågbodens stomme. Dragen är nu numrerade, så att det inte kan hända igen.
- **Den som gick in gick utanpå dörrposten** och tonade bort. Nu går hen in bakom dörrposterna och in i mörkret, och kommer ut samma väg. Slakteriets korvställning sorteras bland folket, så att den som ska till dörren går bakom den.
- **Samma person syntes flera gånger i dörren.** Skogshuggare, fiskare, stenröjare och bärplockare lämnar av och är ute igen i nästa tick, hundratals gånger per match. I bild möttes den som gick in och den som kom ut, och husets arbetare blinkade till på tröskeln. Nu går en figur in, vänder innanför och kommer ut. Sedan följer hen samma väg som simuleringen gick och är ikapp efter ungefär två sekunder. Den som börjar arbeta syns vid arbetet först när hen har gått in, en knapp sekund senare.
- **Fönstrens ruta gick upp under takfoten** på Åkern, Bagarstugan, Lillstugan, Stickstugan och Stugan, så att de lyste på taket om natten och luckorna låg på det när huset var taget. Rutan är nu det av fönstret som syns.

Fyra saker som låg fel var för sig: Maskinhallens avgaser kom ur väggen och kommer nu ur taket, Lanthandelns lilla dörr för pysslingar svävade i den stora dörrens öppning, kastarmen på Uppfinnarverkstan stod ovanpå taket i stället för i hålet, och Mangårdsbyggnadens stallykta hängde utanpå balkongen och hänger nu under den.

`python3 art/ordning.py` säger till om något hamnar fel igen, och `python3 tools/husark.py` fotar alla hus i spelet. Hus som bara har öppna portar har ingen dörr att gå in genom: där slutar den som går in vid porten, som förut.

## 2026-12-25: Ekipagen vrids genom svängen (F33, andra delen)

Det som inte blev bra i F33 är gjort. Ett ekipage i en sväng bytte bild mitt i den, från sidan till framifrån. Aron sade om mejeribilen att den saknade flyt just där.

- **Traktorn, höskrindan, ångpiskan, vedkatapulten och cykelkåren är modeller i kod** (`art/animals/modell.py` och `snett.py`), på samma sätt som mejeribilen: varje del har en plats i tre led, och samma kod ritar tio vinklar runt om (10, 22, 45, 68 och 90 grader mot oss och ifrån oss) utöver bilden från sidan, som är den gamla. Speglat blir det tjugo håll. Spelet tar den närmaste vinkeln och skjuvar resten, som mest en femtedel. Hästen, föraren, hjulen, slagen och skuggan har varsin bild i varje vinkel.
- **Bortvalt: att trycka ihop bilden i svängen**, som djuren gör. Det går fort nog för en katt. Ett ekipage svänger i en båge under en dryg sekund, och då syns det att det inte vrids.
- **Den som kör snett syns snett.** I F34 syntes den från sidan, för att grannarna i ett led inte skulle visas i två vyer. Med så här många vinklar ser det ut som ett led som svänger.
- **Flaggan sitter fast i ekipaget**, i ett eget fäste baktill, och följer med runt. På Rosa och de andra djuren står den bakom ryggen när de kommer mot oss och närmast oss när de går ifrån oss.
- **Röken kommer ur röret** i alla vinklar och har farten med sig. Framifrån tar vinden den åt samma håll som flaggan, så att förarens ansikte är fritt.
- **I en riktig match** höll grisen, suggan, fåret, kon och gässen från alla håll, men två saker gjorde det inte. Djuren i en hage ställde sig i varandra, så att fyra får såg ut som ett: nu väljer var och en en ledig fläck. Vakthunden satt bakom korven och syntes knappt: nu sitter den på sin nötta fläck, och kedjan fortsätter från ringen där bildens kedja slutar.
- **Kvar från sidan** är sittandet, sömnen, hönans hugg och hundens skall. De har sin form därifrån, och i en match syns det inte att de andra hållen saknas.

Bara vy och bilder. Kontrollsummorna ur 20 matcher och de vilda djurens är desamma, och ekipagen rullar precis lika jämnt som efter F34 (`--jamnhet`). Folket syns lika bra i alla sju ljusen.

**Kostnad.** Fyra gårdar efter två timmar (`tools/matspelet.py sent`), före och efter: 7 170 ritade ting på långt håll båda gångerna, 1 699 och 1 706 ritanrop, bilderna 443 och 488 MB. Före och efter i bild: `docs/stilprov/f33-svangen.jpg`.

## 2026-12-25: Det som har hjul rullar (F34)

Aron tyckte att mejeribilen saknade flyt och att hjulspåren hackade fram ruta för ruta. Simuleringen flyttar allt från rutmitt till rutmitt i åtta riktningar, och vyn ritade det rakt av. Nu räknar vyn ut hur ett ekipage på hjul skulle ha kört samma väg. Reglerna är orörda.

- **Mejeribilen är ritad i nitton vinklar** ur en modell i kod (`art/gomt/mejeribil.py`), från 36 grader uppför bilden till 36 nedför, var fjärde grad. Spelet tar den närmaste och vrider resten, högst ett par grader. Körlinjen (`Highway` i `DairyTruck.cs`) är en mjuk kurva genom den målade vägens mitt. Den genar ungefär 20 pixlar (en ruta är 128) i de tväraste krökarna. Bilen saktar till två tredjedelar av farten i kurvorna, och båda axlarna står på marken i en backe.
- **Traktorn, cyklarna, skrindan, ångpiskan och vedkatapulten** kör med framhjulen, och bakhjulen dras efter (`game/View/Wagon.cs`). Hörnen mellan rutorna jämnas till bågar, farten växer och avtar, och den som ska tillbaka svänger runt i stället för att spegelvändas. Hur de ser ut i svängen står i avsnittet ovanför.
- **De ligger lite efter simuleringen**, ungefär en tredjedels sekund. I strid får de tränga sig fram som förut, utan spår.
- **Suggorna och Rosa har klövar** och rör sig som förut, fast de räknas som ekipage i `units.json`. **Skottkärran** finns bara i texterna: ingen kör en på kartan.
- **Hjulspåren** är sammanhängande band med ett mönster som är målat för sig (`art/terrain/hjulspar.py`), inte frimärken på rad. Det som ligger kvar läggs en gång per tick ur simuleringen, och den sista biten fram till hjulet ritas i varje bildruta. De ligger därför lika hos alla spelare och bleknar som förut. `--jamnhet` i Stridsprov och `--kontroll` i Viltprov skriver en summa av spåren som ska bli densamma var kameran än står.
- **Det nedtrampade gräset** läggs nu efter hur långt var och en har gått i varje tick, inte en gång per ruta. På film syns ingen skillnad efter trettio man: gräset ändrades för lite i taget redan förut.

Hur jämnt det går mäts med `--jamnhet` (30 bilder i sekunden, samma körning före och efter): så mycket ändras rörelsens riktning som mest från en bildruta till nästa.

| Körning | Före | Efter |
|---|---|---|
| Cykelkåren i en S-kurva | 174° | 22° |
| Traktorn i samma kurva | 84° | 34° |
| Höskrindan | 81° | 25° |
| Ångpiskan | 72° | 19° |
| Vedkatapulten | 40° | 16° |
| Fram och tillbaka, det sämsta ekipaget | 180° | 25° |

De värsta talen efteråt kommer när någon just sätter i gång och knappt rör sig.

## 2026-12-25: Djur och fordon från alla håll (F33)

Aron frågade varför katten och hunden alltid syns från sidan, och om det gällde fler. Det gjorde det: allt som inte var folk hade bara en sidovy. Förteckningen före och efter: `docs/stilprov/f33-fore.jpg` och `f33-efter.jpg`.

- **Vyer framifrån och bakifrån har nu** Sixten, Major och vakthunden, höns, gäss, grisar, suggor, kor och får, Rosa och fläskkavalleriet med ryttare, cykelkåren, traktorn, vedkatapulten, ångpiskan och höskrindan med folket på, och rådjuren. De är ritade för sig och går, springer, står, äter, skjuter och slåss från alla tre hållen.
- **Vändningen är mjuk.** Djur och fordon trycks ihop, byter vy när de är som smalast och går ut igen, medan stegen går vidare. Folket byter vy som förut. En figur byter först när den går tydligt mer åt det nya hållet, så att den som går snett inte fladdrar. Sixten och Major börjar svänga strax före hörnet.
- **Det som bara har sin form från sidan stannar där:** Sixten och Major när de sitter, ligger och sover, hönans hugg och hundens skall. Figuren vänder sig dit medan det varar och sedan tillbaka.
- **Den som skjuter vänder sig mot målet** när skottet finns framifrån. Annars vänder den sidan till, som förut.
- **Bortvalt.** Haren, kråkan, svalan och grodan är små och snabba, och det gömda (skvadern, luciahönan, älgen) går tvärs över bilden. Mejeribilen kör på en väg som aldrig lutar mer än 31 grader, så den syns från sidan hela vägen.
- **Bara vy och bilder.** Kontrollsummorna ur 20 matcher (`prestanda summor`) och de vilda djurens (`Viltprov --kontroll=10`) är desamma före och efter.

**Kostnad.** Fyra gårdar efter två timmar (`tools/matspelet.py sent`), före och efter: 7 139 och 7 169 ritade ting på långt håll, 1 698 ritanrop båda gångerna, bilderna 432 och 444 MB. Folket syns lika bra i alla sju ljusen, på tiondelen (`tools/lasbarhet.py`; det mäter folket, inte djuren).

**Det som skaver.** Ett djur har fyra vyer: sida åt två håll, fram och bak. Den som går snett visas från sidan. I Sixtens och Majors sittande bilder finns ingen vy bakifrån. Ekipagen och vimpeln rättades i andra delen, se överst.

## 2026-12-25: Bakgrundsljudet följer dygnet och vädret (efter F31)

Aron frågade om fågelkvittret är konstant: "Det borde variera lite med tid och väder, eller?" Styrkan varierade redan, men det var samma slinga från gryning till kväll. Nu byts innehållet:

- **Gryningen** (halv fyra till halv åtta): alla fåglar på en gång, med koltrasten närmast och tranorna borta vid sjön. **Förmiddagen:** bofink, lövsångare, lärka och ringduva, en i taget. **Eftermiddagen** (från ett): vinden i löven, gräshoppor, en humla, en fluga och svalorna, medan fåglarna nästan är tysta. **Kvällen** (från sju): en ensam koltrast med tystnad mellan stroferna. **Natten** (från tio): syrsor, näktergalen en gång per varv, och nattskärran långt borta. Mot morgonen är också syrsorna nästan tysta.
- **Regnet hörs innan det kommer.** Fåglarna tystnar och vinden tar i under timmen före de första dropparna, ungefär tjugo sekunder i vanlig fart. När det har slutat börjar koltrasten medan det ännu droppar. Vädret vet när skuren kommer (`Weather.Sky.Near`), så inget behöver gissas.
- **Tre nya slingor** (`gryning`, `eftermiddag`, `skymning`), och förmiddagen och natten är glesare än förut. Gräshopporna har flyttat från vinden till eftermiddagen, för vinden går hela dygnet. Slingorna tonas över i varandra under en till tre timmar på spelets klocka och börjar på ett nytt ställe varje gång, så att två morgnar inte låter likadant. Det som inte hörs spelas inte alls.
- **Göken** ropar på morgonen och framåt kvällen, inte mitt på dagen.
- **Den som har valt dagsljus jämt** hör dagen gå mellan förmiddag och eftermiddag, men aldrig natten: den syns inte.
- Tiderna och styrkorna står i `game/Audio/GameAudio.Dygnet.cs`, slingorna i `art/ljud/background.py`. `--dygnsfart=5` låter ljuset, vädret och bakgrundsljudet gå fem gånger så fort medan folket arbetar i sin vanliga takt.

## 2026-12-25: Ljudet i takt med rörelsen (efter F31)

Aron ville se bilden till ljuden, och när hörprovet blev film syntes det att en del låg fel i tiden. Slagen i en strid satt redan i rätt bildruta. Det här gjorde det inte:

- **Arbetet gick i sin egen takt.** Hammaren lät när det var dags för en hammare, inte när någon slog. Nu säger figuren till i den bildruta där yxan tar, bladet går i jorden eller koppen sänks, och ljudet är ett slag långt (`game/Audio/GameAudio.Strokes.cs`). Nära (zoom 0,8 och uppåt) hörs varje slag av högst två av samma sort. Längre ut hörs några slag från en, sedan en paus, och sedan någon annan.
- **Ljudet följer det som syns, inte yrket.** Skogshuggaren som planterar är tyst, och snickaren som sågar låter såg. Stenröjaren har fått en hacka och den som krattar en kratta. Fiskaren plaskar när hen drar upp fisken, inte annars. Den som arbetar inne i ett hus hörs som förut.
- **Skotten hörs när handen släpper.** Förut hördes slangbellan, katapulten, hagelbössan, hönsen och gässen när simuleringen räknade skottet.
- **Smällen ligger först i filen.** Mattpiskan slog 0,15 sekunder in i sitt ljud och vedkatapulten 0,3. En duns, en träff och ett vedträ hade ett svagt anslag före det riktiga. Raset har fått ett första brak när väggen släpper; förut kom kraften en halv sekund efter dammet.
- **Filmer till Aron** görs med `--write-movie`. `--ljudlista` skriver varje ljud med bildrutan och platsen i bild, så att det går att lägga dem bredvid varandra och se efter. `--pekare` ritar musen, som annars inte kommer med.

## 2026-12-25: Husen står på egen grund i backen (F32)

Det blev Arons första alternativ: bara huset är vågrätt, och allt annat ligger som det låg. Provet på tre hus i Myrbackens brantaste backar höll på nära håll, på långt håll och på natten, så alternativ 2 (marken grävd plan) behövdes inte. Före och efter: `docs/stilprov/f32-nara.jpg`, `f32-fot.jpg` (fyra höjder på foten), `f32-oppna.jpg` (de öppna skjulen), `f32-sluttningen.jpg`, `f32-gard.jpg`, `f32-natt.jpg`, `f32-bygget.jpg`, `f32-myrbacken.jpg` och `f32-skogstjarnen.jpg`. Det här går före det som står om avsatsen i kullarnas andra del (F16) och om stödmuren i Helheten (F7).

- **Marken i bild ändras aldrig.** Vyn läser marken som den låg från början (`GameMap.NaturalHeightAt`), också under tomten och på minikartan. Backen går alltså rakt genom gården, och det finns ingen kant att rita: ingen mur, ingen skuren slänt och ingen trappa i backen. `Terrace.cs`, `terrass.py` och remsorna är borttagna.
- **Huset står på en stenfot** (`game/View/HouseStand.cs`, stenen i `art/terrain/husfot.py`): huggen sten på Storgården, gråsten på Torpet. Foten är låg på ena sidan och hög där backen faller undan.
- **Foten har inget tak** (Arons beslut samma dag, längre ner). Huset står på den högsta punkten under sig, plus ett skift sten i en backe, och grävs aldrig ner. Trä möter aldrig jord, gräset kapar aldrig en dörr, och ett hus bild klipps aldrig av marken. Högst en tredjedel, halva och två tredjedelar av väggen provades först (`docs/stilprov/f32-fot.jpg`): då låg backen snett upp på väggen.
- **Öppna skjul står med öppningen i marknivå** (`f32-oppna.jpg`): vedboden, svinstian, gåshagen, fårhagen, skrotboden, ängens lada, sågboden, hundkojan, maskinhallen, logens port och skjulen intill logen och snickarboden. Golvet ligger där marken är högst längs öppningen, men högst två stenar över där den är lägst. Bakväggen och gavlarna får gå in i backen, och det syns inte som jord mot vägg, för huset ritas helt. I fem färdiga matcher efter en timme fanns 169 sådana (logens port inte räknad), och hos bara 3 skilde marken mer än två stenar längs öppningen. Måttet `oppen` i `husmatt.json` kommer ur ritkoden: en `Gate` utan dörrar, eller med `infart=True` som logens.
- **Portar och dörrar man går in genom har trappa** (hönshuset, smedjan, snickarboden, slakteriet). Ladugården också, som i bilden Aron valde ur.
- **Hus på stolpar.** Boden, kvarnen och mjölkpallen får så höga stolpstenar som backen kräver.
- **Varje hus för sig.** Ladugården och silon, kvarnen och dess bod, stugan och skjulet, logen, snickarboden, slakteriet och uppfinnarverkstan med sina utbyggnader har var sin grund på var sin höjd. Boden, kvarnen och mjölkpallen står på plintar i stället för en hel fot.
- **Allt annat står på marken just där det står:** travar, kärror, tunnor, djur, varor. Det som är brett (staket, bänkar, virke) följer marken i sidled. Långbordet vid kafferepet gör också det. På plintar såg det ut som ett hus utan väggar.
- **Farstutrappan är så lång som foten kräver,** ungefär en sten per elva världspixlar, och finns bara där dörren sitter högre än marken.
- **Bilderna är inte fler att rita, bara delade.** Ett hus är hus, saker och mark, av samma ritkod som förut (`art/kit/bitar.py`, avsnittet Bitarna i `art/STIL.md`). Kitet vet själv vad som är vad i nästan alla fall. Husen och sakerna packas i en bild, och marken är en liten bild för sig som husets alla utseenden delar på.
- **Bygget börjar med grunden.** Simuleringen jämnar marken på samma tid som förut, men i bild är det foten som muras från det lägsta hörnet tills den är plan. Texten vid musen säger "Hantlangarna lägger grunden först". Ställningen, stegen och högarna står på marken. Rivningen och raset går samma väg baklänges.
- **Det som hör till huset följer huset:** skuggan blir längre där foten är hög, lyktan och ljuset i fönstren sitter kvar, röken kommer ur skorstenen, och den som går in går uppför stenarna. Kritstrecket kring ett valt hus, den röda ramen när ett hus är på väg att tas och huset man håller på att placera följer marken.
- **Bilden och reglerna är överens.** Var det är för brant att bygga har alltid avgjorts av marken som den låg från början (`NaturalSlopeAt`), och det är nu den man ser. Förut kunde man se en brant slänt intill ett hus där det gick att bygga.
- **Reglerna är orörda.** Kontrollsummorna ur 20 matcher (`prestanda summor`) är desamma före och efter. I `data/` har bara två meningar i handboken ändrats: hantlangarna lägger en grund, de jämnar inte tomten.
- *På köpet:* trädets krona vid kafferepet försvann i bygget strax innan det var klart. Det gör den inte längre.
- *Kraschen vid avslut med `--skrap 40`* hade inget med husen att göra, fast det först stod så här. Den kom i 10 av 16 körningar på `main` före F32 och i 13 av 16 efter, och att C# släpper husens nät direkt (`HouseStand.Give`) gjorde ingen skillnad (12 av 16 utan det). Det var provets egen städare (`SlowCleaner.cs`) som gick vidare medan motorn stängdes. Nu slutar den när spelet stängs: 0 av 16. Utan `--skrap` har kraschen aldrig setts. Provet säger därmed inget om vad skräpsamlaren gör i själva avslutet.

**Kostnad.** Fyra gårdar efter två timmar (`tools/matspelet.py sent`), före och efter: en bildruta på långt håll 4,8 och 4,9 ms utan ritandet, 6 986 och 7 095 ritade ting, 1 588 och 1 697 ritanrop, bilderna 446 och 449 MB, hela programmet 1 622 och 1 615 MB. I uppföljningen packades husens ark tätare (`art/kit/packa.py`), och bilderna är nu 432 MB. Bitarna är desamma, bildpunkt för bildpunkt; det som försvann var tom yta, mest i arken med de rörliga delarna.

**Det som skaver.**

- I de allra brantaste lägena, intill ett berg, är foten högre än väggen på ett litet hus. Det är valt, och i en vanlig match är de flesta tomter så plana att foten är låg.
- Där backen faller framåt under ett öppet skjul står staketet och sakerna bakom högre än skjulet. Det syns bara om man letar.

## 2026-12-25: Ljudet för det nya (F31)

Allt som har byggts sedan F11 har fått ljud, eller ett skäl till att det är tyst. Vad som hördes före och efter står rad för rad i `docs/ljud/forteckning.md`, och hörprovet är `docs/ljud/horprov.mp3`. Reglerna är inte rörda. Ingen människa har lyssnat än.

- **Ljudet hör till bilden, inte till uträkningen.** Simuleringen räknar ett slag en stund innan det syns ta. Därför säger vyn till själv, på platsen och i den bildruta där slaget tar, fällan slår igen, plankan landar eller kråkan lyfter (`GameAudio.Hear` i `game/Audio/GameAudio.Vyn.cs`). `MatchListener` hör det som bara simuleringen vet: ett färdigt hus, ett hus som tas, snårets klocka, vem som arbetar.
- **Tre larm, och de går att skilja åt utan att titta.** Vällingklockan ringer ivrigt när någon står vid dörren till ditt hus. En väggklocka slår ett ljust slag när snårets klocka börjar gå för dig och två mörka när den går för grannen, och den tickar den sista minuten. Koskällan är som förut rådgivarens varning. Den väntar sex sekunder om vällingklockan just har ringt, och Rosa har därför ingen skälla.
- **En stor strid blir tät, inte hög.** Slagen delar ett utrymme: med många som slåss hörs fyra eller fem i sekunden, upp till sju dB svagare.
- **Ingen talar.** (Ändrat i F40: de hummar nu, fortfarande utan ord.) Den man klickar på tar ett par steg i träskor, och en grupp som får order svarar med skaften i marken eller sitt eget läte. En röst är rolig två gånger och hörs två hundra.
- **Bakgrunden följer ljuset i bilden,** inte spelets klocka, så den som har valt dagsljus jämt hör dagen jämt. Regnet tystar fåglar, syrsor och gök.
- **Tyst med flit:** gräset som viker undan, haren, rådjuren, svalorna, avsatser och stigar som trampas. De säger inget man har nytta av.
- **Sammansatta ljud.** Mattpiskan är en käpp genom luften och ett slag på en madrass. Ångpiskan är ett ånglok i sakta mak med pustarna kortade. Vedkatapulten är trä, en duns och en kvist genom luften. Raset är en stubbe som knäcks och stockar som faller. Spaden är en kolskyffel i en smedja. Mejeribilen är en lastbilsmotor och grytor som kannor.
- **Licenserna** är som i F11. CC BY 4.0 är tillåtet men används inte än. Ligger bara ett stycke av originalet i repot står sekunderna i `KALLOR.md`.

## 2026-12-25: Ett prov på Android (F42)

Aron skrev att familjen är fyra men har två datorer, och frågade hur mycket arbete det är att få spelet att gå på en platta (en Lenovo Tab P11 Plus), om gränssnittet och styrningen behöver anpassas, om det går att bygga och installera, och om flerspelarläget fungerar mellan enheter. Svaret från den styrande sessionen, och det som görs:

- **Först ett prov, inte en utgåva.** En apk som startar och går att spela med en Bluetooth-mus, så att vi vet om plattan orkar innan något läggs på pekstyrning. Den första utgåvan för Windows, Mac och Linux väntar inte på det.
- **Det som är osäkert** är C# på Android (experimentellt i Godot 4.4), bildminnet (omkring 535 MB i en dator) och farten. Ingen kan prova på en riktig platta från en molnsession: Aron installerar och berättar.
- **Datorn ändras inte.** Allt som är för plattan ligger bakom plattformen eller en inställning, och kontrollsummorna är desamma.
- **Flerspelarläget** ska gå mellan platta och dator: plattan som gäst hos en värd på en dator i samma hem. Testerna körs också på en ARM-maskin, så att kontrollsummorna är bevisat lika där.
- Miljön `hallonkriget` har fått `dl.google.com` tillagt, där Androids byggverktyg hämtas. Aron godkände det.

## Arons beslut 25 december 2026: liv i bilden och ljudet (F38–F41)

Aron frågade efter idéer som gör grafiken, upplevelsen, effekterna, animationerna och ljudet bättre utan att ändra något i hur spelet fungerar. Av den styrande sessionens förslag ville han ha alla utom ett: "Angående dina idéer så vill jag ha alla, utom den med ceremonier som jag tycker verkar onödig." Taklagskransen görs alltså inte. Han lade till två egna:

- **Stridens egna rörelser.** "om man kan få in lite mer speciella 'moves' i striderna? Inte som gör något annorlunda rent funktionellt, utan bara rent estetiskt, att någon ibland svingar sina vapen på ett annat sätt, gör en volt, snurrar runt sin räfsa, fintar lite etc, gärna lite humoristiskt, så att det ser mer levande ut."
- **Röken.** "röken ur skorstenar, den är ganska bra, men skulle den gå att få ännu bättre? Den ska ju dels se ut som rök, men också passa in i stilen så jag vet inte riktigt hur jag själv tänker mig att den ska se ut för att vara perfekt." Han får därför välja mellan varianter i film.

Allt är bara vy och ljud: reglerna, kontrollsummorna och det som spelaren kan göra är orört. Stegen:

- **F38 Vinden och röken.** En vind som går över kartan i byar: gräset, säden, träden, tvätten, flaggorna och röken följer den, och den tar i före regnet som ljudet redan gör. Röken i tre eller fyra utföranden att välja mellan.
- **F39 Stridens egna rörelser, och folk som märker vad som händer.** Ibland ett annat slag, en snurr med räfsan, en fint eller ett snubblande, sällan nog att vara en överraskning och aldrig så att ett slag syns på fel ställe. Och folket reagerar på regnet, ett färdigt hus, en strid intill och en seger.
- **F40 Röster utan ord, och musikens varianter.** Korta läten när man väljer någon eller ger en order, olika för Torpet och Storgården, först som ett prov i film. Fler varianter av den lugna musiken.
- **F41 Vädrets ögonblick, natten, vattnet och menyerna.** Åska, regnbåge och mark som torkar; nattfjärilar och fladdrande fönsterljus; vass, ringar och himlens ton i vattnet; sidor som bläddras mellan meny, match och tidning.

Det som ska undvikas står kvar: glöd, partiklar och skakande kamera av det slag som bryter tusch och akvarell eller skymmer det spelaren behöver se.

## Arons synpunkt 25 december 2026: cyklarna i strid (F37)

Aron såg filmen av djurförbanden och ekipagen i strid och skrev: "Cyklarna i strid såg lite konstiga ut, av flera anledningar. Dels så ser det ut som att de upphör att ge spår efter sig, kanske när de engagerar sig i strid? Men också att de sitter på cykel och slåss genom att studsa fram och tillbaka ser ganska konstigt ut...?"

Båda sakerna stämmer: i närstrid knuffas ekipagen fram och tillbaka som förut, och då ritas inga spår. Det gäller nu, bestämt av den styrande sessionen:

- **Cykelkåren kliver av när den slåss.** Stormningen, det första anfallet i fart, görs på cykeln med räfsan fälld. Blir det närstrid ställer cyklisten ifrån sig cykeln, tar räfsan från ramen och slåss till fots med samma slag och pareringar som Räfsbrigaden. När striden är över sitter han upp igen. Det är bara vy: reglerna och enhetens tal är desamma.
- **Hjul som rullar lämnar spår,** också på väg in i och ut ur en strid. Den som står still eller har klivit av lämnar inga.
- **De andra ekipagen och djurförbanden i strid** ses över med samma ögon: ingen ska slåss genom att studsa på stället.

## Arons beslut 25 december 2026: allt som går får sneda vyer (F36)

Aron såg ekipagen vridas genom svängen ("Tycker nya svängarna ser bra ut") och provet där en bärare och en räfsa går med fem vyer i stället för tre. Den styrande sessionen föreslog först sneda vyer bara för soldater och bärare, där vinsten per figur är störst. Aron invände: "Resten av folket, lämnar dom ändå sina byggnader för att dricka kaffe, äta etc? Blir det inte konstigt att ha folk som för sig olika om dom går bredvid varandra på en väg?" Det stämmer: det övriga folket är vänt snett 28 procent av tiden, och på en gårdsstig går bagaren bredvid bäraren. Om kostnaden sade han: "bry dig inte om kostnaden utan gör det som blir bäst."

Det gäller nu:

- **Allt som går vänder sig lika.** Allt folk och alla soldater i båda lägren får vyerna snett framifrån och snett bakifrån för att gå, bära och stå still. Soldaterna får dem också i strid, där hållet betyder något i reglerna (flank och rygg).
- **Arbetet på en fast plats** vid huset lämnas med de vyer det har.
- **Djuren** (Sixten, Major, förbanden med djur, gårdens djur) får samma sneda vyer, så att de inte är de enda som byter bild i ett hopp.
- Växeln `--riktningar` från provet tas bort när det är klart: det finns bara ett sätt.

Lärdomen för den som rekommenderar: när valet står mellan varianter ska den bästa föreslås, inte den billigaste. Steget är F36 i planen.

## Arons beslut 25 december 2026: foten har inget tak, och dörrar och fönster ses över (F35)

Aron såg fyra varianter av husens fot bredvid varandra (utan tak, högst en tredjedel av väggen, halva, två tredjedelar) och skrev: "Utan tak blir nog bra, kör enligt din rekommendation." Det gäller nu:

- **Foten har inget tak.** Huset står vågrätt på den högsta punkten under sig och grävs aldrig ner i backen. Då möter trä aldrig jord, och gräset kan aldrig skymma en dörr. Lite löjligt höga grunder hör till stilen, med Arons ord.
- **Kvar från undersökningen:** boden, kvarnen och mjölkpallen står på stolpstenar i stället för en hel mur, och farstutrappan är så lång som foten kräver.
- **Öppna bodar ska gå att nå.** Aron om vedboden vid ett berg: "där går det ju knappt att komma till timret med en så hög grund?" En bod som är öppen framåt och där någon arbetar i öppningen (vedboden, svinstian och liknande) står med öppningen i marknivå, och höjdskillnaden tas på de andra sidorna.

Aron såg också fel i hur husens delar ligger på varandra: "det finns dörrar och fönster som överlappar på fel sätt på vissa av husen, kanske en session kan se över alla byggnader för att det inte ska vara fönster utanpå öppna dörrar, dörrar utanpå tak etc?" Det är steg F35: alla hus i båda lägren, i alla utföranden, med dörrarna öppna och stängda.

## Arons synpunkter 25 december 2026: det som rör sig (F33, F34), fåglarna och foten

Aron såg de tretton filmerna med ljud och skrev att ljuden är bra, och att det han störde sig på mest var sådant som syns:

- **Katten och hunden syns alltid från sidan.** "Katten och hunden syns alltid från sidan, även när dom går 'uppåt eller nedåt', det ser lite knasigt ut? Är det så för några andra enheter?" Det stämmer: Sixten och Major har bara en sidovy när de går (`Mascot.cs`), och detsamma gäller gårdens djur (`YardAnimal.cs`) och de vilda (`Vilt/Wildlife.cs`). Folket och soldaterna har tre vyer: sida, fram och bak (`Dockrigg.cs`). Steg F33: allt som går på kartan ska gå att se framifrån och bakifrån, de viktigaste först.
- **Mejeribilen och hjulspåren.** "Mjölkbilen rörde sig lite fult på vägen men kanske är svårt när animationer bara har fyra riktningar, men inte så bra flyt där. Och att hjulspåren hackar fram ruta för ruta bakom såg inte heller så snyggt ut? Samma med spår efter cyklarna, måste bli mer flytande och följsamt." Steg F34.
- **Fågelsången.** "Är bakgrundsljud med fågelkvitter konstant? Det borde variera lite med tid och väder, eller?" Den varierar i styrka: tyst om natten, starkast i gryningen, svagare på kvällen, och regnet dämpar den (`BirdsByHour` i `GameAudio.Vyn.cs`). Men det är samma slinga hela dagen, så på en kort film låter den likadan. Ljudsessionen får låta innehållet skifta också, inte bara styrkan.
- **Husens fot.** Aron tyckte också att den höga foten (före taket) såg bäst ut: "lite löjligt höga grunder kan nästan passa vår stil". Undersökningen med tre varianter bredvid varandra går vidare som planerat, och han avgör när han har sett dem.

## 2026-12-25: Bildminnets mål är 600 MB, och det är en vakt, inte ett krav

Aron såg husen på egen grund (F32) och skrev "Blev riktigt snyggt!". Han frågade sedan om målet 450 MB för bilderna i minnet är ett viktigt krav, eftersom F32 landade på 449.

Det är det inte. Talet sattes i prestandasteget (F19) som en vakt för en bärbar dator med 8 GB minne som är några år gammal, så att någon märker när bilderna växer. Ingenting går sönder vid 451. Det som finns bakom är detta: bilderna ligger opackade i grafikkortets minne, och på en dator utan eget grafikkort är det samma minne som resten av datorn använder. Spelet tar ungefär 0,95 GB utan bilderna efter två timmar med fyra gårdar, så med 450 MB bilder är det 1,4 GB och med 600 MB är det 1,55 GB, långt under 8. Ett eget grafikkort med 2 GB rymmer det också. Trångt blir det först på ett kort med 1 GB, och ett så gammalt kort har svårare saker att klara än minnet.

Målet höjs därför till **600 MB efter två timmar** (400 i en ny match). Mätningen i `tools/matspelet.py` står kvar, så att ett steg som lägger till mycket märks och får säga varför. Men ingen session ska lägga arbete på att skala bort enstaka megabyte, och ingen ska avstå från något som gör bilden bättre för den sakens skull. Hur det går på ett riktigt grafikkort står på provlistan till Aron: det går inte att mäta i molnet.

## Arons synpunkter 25 december 2026: filmer med ljud, och sten för grunden

**Filmer med ljud.** Aron fick hörprovet för F31 som en ljudfil och skrev: "föredrar mycket om jag kan få videos med ljud istället, så jag kan se på bild och animationer vad ljudet ska matcha. Överlag får videor du skickar gärna spelas in med ljud." Det gäller från och med nu och står i `docs/arbetssatt.md`.

**Ska ett hus i backe kosta mer sten?** Aron frågade om det ger värde: det kunde göra placeringen till ett val, men kanske rubbar det balansen. Den styrande sessionens svar, som gäller tills Aron säger annat: inte i den första utgåvan. I dag kostar en backe ingenting (jämningen räknas av från husets eget arbete, se Kuperad terräng, F16), och det är för brant först där det står ett rött kryss. Bygglandet inom tjugo rutor från stugan är redan uppmjukat, så en avgift på bara de brantaste lägena skulle sällan märkas, och en avgift på alla backar skulle träffa nybörjaren, som har nio stenar från början och som femte speltestet visade är för långsam redan nu. Den skulle också göra startplatserna olika goda efter hur kuperat det är intill dem, och datorn måste lära sig väga den. Frågan står på provlistan till Aron: har han spelat och saknar valet, är det ett tal i `data/` (sten per höjdsteg över en gräns) som balansen mäter på de två mest kuperade kartorna.

## Arons synpunkter 25 december 2026: husen i backe (F32)

Aron såg avsatserna kring husen i backe (stödmuren, den skurna slänten och trappan från kullarnas andra och tredje del) och skrev:

> Husen i backe, tycker inte kalllmur och trappa såg bra ut heller, och man bygger ju sällan så för en hel tomt (en ruta med helt plant) utan bara för själva faktiska huset. Så antingen att allt annat på en byggnad (alltså prylar och verktyg etc, separata amåbyggnader, bara sprids ut. Själva byggnaden eller eventuellt byggnaderna får individuella grunder med varierande höjd. Är detta krångligt att få till var det nog bättre innan där dom grävde till marken och sen stod det plant, som det är nu ser vädligt rörigt ut visuellt.

Det gäller alltså före det som bestämdes i kullarnas andra del. Ordningen är hans:

1. **Helst:** tomten jämnas inte. Bara själva huset, eller husen om tomten har flera, står på en egen grund, och grunden är olika hög beroende på hur marken faller under just det huset. Det som hör till huset men inte är huset (vedtravar, verktyg, tunnor, hagar, små uthus) står direkt på backen, var för sig.
2. **Blir det krångligt eller rörigt:** tillbaka till hur det var efter kullarnas första del, där marken är grävd plan och huset står på den, utan mur och trappa.

Måttet är hans sista mening: det får inte se rörigt ut. Steget är F32 i planen, och det går före den nya tagningen av trailern och utkastet till utgåva.

## 2026-12-25: Slutrundan (F7), vad som bestämdes

Allt bygge i planen är inne utom ljudet för det nya (F31). Aron kan inte spela på några veckor och sade den 24 december att det som återstår är upp till den styrande sessionen. Efter planen byggs inget nytt förrän han har spelat. Slutrundan har fyra delar: femte speltestet, en granskning av helheten, långa och hårda körningar, och den sista balansen. Det här bestämde den styrande sessionen under rundan:

- **Regelversionerna i ordning.** 27 är de riktiga fel som de långa körningarna hittar. De tre första: spejaren som fastnar när ett hus byggs på hans ruta, kaffedrängen som behåller sin fiende så att grupper står fast, och höns utan skott som vänder vid gränsen till logens räckvidd. 28 är den sista balansen, som mäts ovanpå dem.
- **Den som följer rådgivaren ska kunna vinna på normal.** Femte speltestet förlorade båda matcherna på normal vid snåret: grannens åtta man stod där strax efter 31:20, nybörjaren hade högst fem, och grannens klocka gick fast han inte hade en enda burk. Målet för balansen är att nybörjaren vinner minst en match av tre på normal och två av tre på lätt. Förstahandsvalet är att klockan går för en gård först när den har kokat sin första burk. Balanssessionen väljer medlet efter mätning och skriver utfallet i ett eget avsnitt.
- **En grupp som står på en plats stannar där.** Den släpper en fiende som är mer än ungefär åtta rutor från platsen, och vid snåret äter högst hälften åt gången. En grupp som har fått order att anfalla jagar som förut.
- **Småsaker i reglerna ur speltestet.** Ett nytt hus ärver låset på en vara, Lanthandeln lämnar ved kvar, den som har allt går förbi i logens kö, och smedjans "turas om" hoppar över det ingen väntar på.
- **Matchens första bild.** Helhetsgranskningen fann att alla fem kartorna börjar med samma bild av samma stuga. En vanlig match som startas från menyn börjar med kameran vid hallonsnåret och glider hem till stugan, som uppdragen redan gör. Det är inte pynt: speltestet visar att en ny spelare inte vet var snåret ligger. Landmärken i kartfilerna görs inte, eftersom startplatserna då måste mätas om.
- **Dörren till ett hus ska alltid synas.** Träd som skymmer en dörr ritas som bara tusch. Ingen regel om var man får bygga.
- **Rådgivaren följer kedjan bakåt.** När ett bygge har väntat länge på en vara säger han vilket hus det hänger på, ett eller två led bakåt.
- **Efter rundan** spelar en ny session om som nybörjare, med de nya enheterna och de uppdrag som inte hanns med. Sedan kommer en ny tagning av trailern, ett utkast till utgåva (bara Aron publicerar) och en provlista till Aron med det bara en människa kan avgöra.

Mac: main gick grönt på macOS den 25 december med kullarna och de nya enheterna inne (`aaab5fd`). Femte speltestet slogs ihop på Windows och Linux sedan GitHub hade avbrutit Mac-jobbet två gånger, och körs om på main.

## 2026-12-24: Stabiliteten (F7)

Långa och hårda körningar av allt på en gång. Vad som kördes och vad det gav står i `docs/granskning/stabilitet.md`; här står bara det som ändrar hur vi gör.

**Reglerna (`Replay.RulesVersion` 27).** Tre fel som gjorde att någon stod fast resten av matchen, och inget annat:

- Sixten och Major går ut genom ett hus som ställs ut där de sitter, precis som folket redan gjorde.
- En kaffedräng minns inte den som slog henne. Hon slår aldrig tillbaka, men räknades som i strid så länge fienden levde, och då kom ingen av de egna förbi henne.
- Höns som är på väg till en loge efter skott går hela vägen. Förut vände de när vägen först ledde bort från logen, och så om igen.

**Filer läses på ett enda sätt.** `GD.Load` finns bara i `Pictures`, som behåller det den läser, och i `HousePictures`, som släpper de stora bilderna på huvudtråden när ingen visar dem. Skälet är ett fel i Godot 4.4: samlar skräpsamlaren en resurs medan samma fil läses in igen tappar motorn bort handtaget. `LoadingTests` faller om någon läser på egen hand.

**En nod som skapas ska läggas ut eller släppas.** Den som aldrig hamnar i trädet städas inte bort med sidan den hör till. Skapa den bara när den ska visas. `tools/slumpklick.py` letar efter dem efter varje omgång och säger vilka de är, och `slumpklick.py sidor` öppnar varje sida en gång. (Ändrat 26 december 2026: sidan Repriser gjorde en bild till varje rad och lade aldrig ut den. Provet godtog en lös nod och började utan repriser, så det märktes först när en dator var hårt belastad och klicken råkade hamna där.)

**Samma besked överallt när en sparad match inte går att öppna.** F9 och Fortsätt säger nu samma sak som listan i menyn: andra regler, en nyare version eller en trasig fil.
## 2026-12-24: Femte speltestet

Hela spelet spelat genom gränssnittet efter att balansen, måltiderna, klockan, kullarna och ljuset landat: sex uppdrag och tre matcher. Listan, tiderna och det som inte är spelat står i `docs/speltest.md` (Femte omgången), dagboken i `docs/granskning/speltest-5.md`. Bara text, råd och vy är ändrat. Det som kräver en regeländring står som förslag där, med vad som sågs.

- **Ett klick på en grupp i arméfliken flyttar inte kameran.** Förut gick kameran till gruppen om den var utanför bilden, med skälet att en grupp man inte ser inte går att ge order. Men man tittar oftast redan på platsen dit den ska, och då hamnade ordern fel, tre gånger på en kvart. Nu visar ett klick till var den är, och minikartan ringar in den valda gruppen.
- **Högerklick på minikartan ger order**, samma som på kartan. Rådet om snåret säger "mitt i ringen", och ringen finns bara där.
- **Råd om armén räknar dem som finns nu** (`under_vapen` i `data/radgivare.json`). `rustade` räknar alla som någonsin har rustats och används kvar i uppdragen, där råden följer en plan.
- **Raden efter ett slag vid snåret** följer vems klocka som går (`ThicketHolder`), inte vem som vann slaget. Den som vinner och jagar vidare står inte i snåret.
- **Yrken nämns först när skolan står.** En varning som inte går att följa är värre än ingen.
- **Ett råd står minst tolv sekunder** innan nästa kommer, förut åtta.
- **Dimman är tunnare över vatten.** Sjön speglar redan himlen i samma ton, och båda på en gång blev en platt grå yta.

## 2026-12-25: Det som var kvar efter femte speltestet

Listan under Kvar i `docs/speltest.md`, utom det som är regler. Bara vy, text och rådgivare.

- **Rådgivaren följer kedjan bakåt högst två led** (`sim/Advice/Shortage.cs`). Han säger ett hus, det som det hänger på, och varför: spärrat, slut i marken, delas, hinner inte eller ligger färdigt utan att någon hämtar. Längre bak än så blir det en föreläsning. Varningen väntar tills orsaken själv har hållit i sig i 45 sekunder. Att räkna tiden sedan den senaste leveransen gick inte, för hantlangarna gör brädor för hand under tiden och då såg allt ut att röra sig. I tolv datormatcher på 40 minuter sade han det aldrig i onödan.
- **Bubblan står aldrig på det han talar om.** Den prövar ovanför porträttet, bredvid, högre upp och längre åt vänster, och tar den första platsen där det inringade är fritt.
- **En ruta när man pekar i panelen.** Lappen med namnet ovanför knappen är borta i Lillstugan och byggfliken, och namnet och kostnaden står i rutan. I Gårdsboken finns lappen kvar, för där visas ingen ruta.
- **Målet som röjer mark räknas i turer** ("36 turer kvar"). En ruta är tolv turer, och i rutor stod talet still i flera minuter.
- **Uppdrag 10 har ett råd på lördagen** i stället för en ny gräns i varningen. Uppdraget börjar med 38 koppar och dricker upp dem på söndagen, så inget rimligt tal hade varnat i tid.
- **Efter en förlust vid snåret säger rådgivaren en enda sak** (`BattleReport.WhyLost`, raderna i `snaret_forlorat`). Det är alltid något som har hänt, med ett råd till nästa gång. Efter andra förluster står det som förut: där är det tydligt vad som togs.
- **Skräpsamlarens långa bildruta är inte rättad.** Den värsta på 85 ms efter två timmar kommer av serverns stora cacheminne, som .NET går efter. Med en bärbar dators gräns är den 21 ms. `System.GC.Gen0Size` i `runtimeconfig` gör ingen skillnad i .NET 8; det gör bara miljövariabeln `DOTNET_GCgen0size`, och den bör användas när hack mäts på en server.

## 2026-12-24: Helheten (F7)

Hela spelet granskat med färska ögon, med före och efter i bild: `docs/granskning/helheten.md`. Bara vy och text är ändrade. `sim/` och `net/` är orörda.

- **En stödmur bara där den behövs.** Är fallet lägre än ett stenskift ligger det lösa stenar där i stället, och framför dörren går stigen fri. Trappan finns kvar där det är högt på båda sidor om den (`Terrace.cs`).
- **Grått, vitt och bar jord håller sin färg om natten.** Bara det gröna blir blått. En ny skuggare som använder `pa_marken` får det med sig (`dygn.gdshaderinc`).
- **Skuggor av låga ting ligger ner.** Stenar, djur och maskiner får en ihoptryckt skugga från foten. Hus, träd och folk är som förut (`skuggbild.gdshader`).
- **Träden framför dörren till varje hus blir tusch,** på samma sätt som framför folk, och framför hela det hus som är valt (`Undergrowth.Uncover`, `Undergrowth.Chosen`).
- **Raden vid musen ritas överst** av det som ligger över kartan.
- **En match från menyn börjar vid hallonsnåret** och kameran glider hem på drygt fyra sekunder (`OpeningView`). Tiden står stilla så länge, och ett klick går hem direkt. Mot andra finns ingen öppning: där går tiden, och den som startar långsammare ser den ändå inte. `--oppning` visar den när spelet startas med argument.
- **Folkfliken har samma rubriker som byggfliken** (`Catalog.ProfessionGroups`). Bäraren, hantlangaren och rekryten står först under Grunden.
- **Vattnet är gråare och grönare** än den målade förlagan (`mark.gdshader`), så att det inte är starkare än gräset.
- **De sex första timmarna är torra i varje match och uppdrag** (`Weather.Shower`). Regeln fanns, men räknades från måndag, och uppdragen börjar på andra veckodagar.
- **Texter som visas medan man spelar stämmer med klockan. Sidorna mellan uppdragen följer almanackan 1958,** även om klockan i uppdraget har hunnit längre. Tidningen och nästa uppdrag hänger på de dagarna.
- **Kaffebrist säger som det är:** kaffet räcker till sex koppar, och mejeribilen kommer klockan åtta varje morgon och inte om femtio minuter. Designdokumentets enda böna är kvar som den sista.

## 2026-12-24: Naturen, de vilda djuren och spåren (F15, andra delen)

Landskapet är Småland 1958 och inte bara gräs och gran, det bor djur i det, och det som har hänt syns i marken en stund. Bara vyn är ändrad: `sim/`, `net/`, `data/` och `Hash()` är orörda. Allt nytt räknas ur kartans id, matchens frö och rutan (`TileRandom`), och djuren och spåren dessutom ur ticket och var folk är. Därför ser samma match likadan ut varje gång och hos alla i en nätmatch.

**Skogen (`Woods.cs`).** Björk, asp, rönn och tall växer bland granarna, i dungar efter ett lugnt brus: björkar mest i brynen och vid vattnet, tallar där det är torrt och på myren. Granen är fortfarande vanligast, så att skogen läses som skog på långt håll. Varje träd behåller sina fyra stadier, så skogshuggaren fäller och planterar som förut.

**Det som ligger och står i landskapet (`Countryside.cs`).** Hällar, blåbärsris, mossiga stockar och myrstackar, enbuskar i den steniga marken, stenrösen i åkerhörnen, kabbleka och älgört vid stränderna, vass i ruggar och näckrosor i flak. En gammal ek står på en kulle, en på varje karta. Stengärdsgården går i brynet mellan skog och äng.

- *Inget av det är ett hinder, och inget får se ut som ett.* Det mesta ligger platt. Det som står är sådant som viker undan för folk (`Undergrowth.cs`), och där någon bygger, plöjer eller går upp en stig försvinner det. Röset ligger på åkerns runda hörn, som aldrig plöjs.
- *Diket* följer landsvägen. Första försöket var en bit per ruta, och på nära håll syntes varje skarv. Nu följs linjen genom hela kartan en gång, slätas ut och delas i lika långa bitar som ligger omlott och tonar ut mot ändarna. Det är glipor där en stig går ut på vägen.

**Kartans kant (`ForestWall.cs`)** är skog i stället för ett slut. Gården ligger i en glänta: skogen börjar precis där kartan slutar, så att det syns vart man kan gå, och två rutor ut tar målningen slut. Först är träden bara tusch, sedan är det tomt papper. Landsvägen, vattnet och myren fortsätter ut. Inget träd utanför når in över kartan i söder: de närmaste är buskar och ungskog, och kameran når nu 2,4 rutor utanför kanten. Den räknas i nät om sexton rutor, så hela skogen är ett par ritanrop.

**Djuren (`game/View/Vilt/`)** är vardagen; överraskningarna finns i `docs/gomt.md`.

| Djur | Vad det gör | När någon kommer |
| --- | --- | --- |
| Haren | Betar i ängen, två skutt och en paus. Tre till tolv på en karta, två av tre nära en gård | Lyssnar på fem rutor, trycker på fyra, sätter av i sicksack på knappt tre, gärna in i skogen |
| Rådjuren | Kommer ut ur brynet i gryningen och skymningen och betar, minst nio rutor från husen | Lyfter huvudet på nio rutor, är borta i några språng på sex |
| Kråkorna | En flock på tre till fem går på åkern när jorden är öppen, eller i gräset intill | Lyfter en efter en när bonden kommer, och slår sig ner någon annanstans |
| Svalorna | Tre jagar kring varje färdig ladugård och loge, från fyra på morgonen till nio på kvällen | Bryr sig inte |
| Grodan | Sitter i strandkanten | Två rutor ifrån: ett hopp och ett plums, och upp igen efter en halv minut |

- *De räknas en gång per tick*, ur simuleringens platser, och ritas däremellan. En sparad match som laddas börjar om från det djuren brukar göra vid den tiden.
- *De kan aldrig stå fel.* Varje steg frågar om rutan är fri från vatten, berg och hus. `res://Scenes/Viltprov.tscn -- --kontroll=10` spelar tio minuter och kontrollerar varje djur i varje tick.
- *De liknar ingen enhet.* På långt håll saknar de den mörka ytterkontur som folket har, de har inga lägerfärger, och de håller sig undan folk och ännu längre undan strid.
- *Inga ljud.* Det är F31.

**Spåren (`Traces.cs`).** Gräset ligger ner där soldater har gått och där det var slagsmål. En ensam man syns knappt, trettio i rad gör en bred gata, och gräset reser sig på drygt fyra minuter. De tunga ekipagen lämnar hjulspår som bleknar på knappt tre, och mejeribilen två rader i landsvägens grus. Förut låg hjulspåren i sexton sekunder, och bara där kameran råkade titta. De nya räknas ur simuleringens steg. Första försökets nedtrampade gräs var avgränsade fläckar och såg ut som löv; nu är kanterna mjuka så att de flyter ihop. Spåren sparas inte: den som laddar en match börjar med rent gräs.

**I dygnets ljus.** Skogen utanför kartan lyses som träden, spåren som marken, buskar och enar kastar skugga också på ängen, och fåglarnas skugga faller så långt bort som höjden och solen säger. De vilda djuren har en egen ton (`vilt.gdshader`), mellan folkets och trädens: med folkets lyste rådjuren orange i skymningen.

**Prestandan**, mätt mot main med F19:s andra del, utan grafikkort. Matchen efter två timmar är fyra datorer på hallonbacken, frö 6.

| | Main | Med naturen |
| --- | --- | --- |
| Ritanrop: menyn / ny match | 97 / 290 | 97 / 290 |
| Ritanrop efter två timmar, zoom 1,7 / 1,0 / 0,5 / 0,2 | 193 / 230 / 477 / 1 598 | 193 / 230 / 478 / 1 609 |
| Ritade ting efter två timmar, samma zoom | 695 / 1 405 / 2 498 / 6 682 | 696 / 1 405 / 2 505 / 6 927 |
| Ritningen av kartans hörn, zoom 0,4 / 0,7 | 54 / 82 ms | 76 / 94 ms |
| Första bilden i en ny match, mitten av sex starter | 2 975 ms | 2 994 ms |
| Bilder i minnet: menyn / ny match / två timmar | 209 / 236 / 404 MB | 242 / 269 / 438 MB |

- *Allt nytt ligger i bitarna i `Standing.cs` och i nät,* så ritanropen står kvar.
- *Kartans hörn* är det enda ställe där ritningen märks. Skogens skuggare hoppar över det tomma i trädens rutor, som är ungefär två tredjedelar, och räknar tuschen bara där träden är tusch. Det halverade skogens del.
- *Starten* tog först 0,2–0,3 sekunder längre: dikena följs genom hela kartan (80 ms), och utanför den ska några tusen träd få sin plats (60 ms). Nu räknas det på andra trådar medan huset och folket ställs dit (`TerrainProps.Survey`).
- *Bildminnet* är nära målet på 450 MB efter två timmar. Trädens ark är det största, 33 MB.

## 2026-12-24: Rosa, Ångpiskan, Höskrindan och Cykelkåren är med (F7a, andra delen)

De fyra som ritades i F13 är påslagna. `"off": true` finns kvar i koden för nästa gång, men ingenting i speldatan använder det nu. `Replay.RulesVersion` är 26.

| | Strid | Kostar | Ändrat sedan F13 |
| --- | --- | --- | --- |
| **Rosa** | anfall 8, försvar 5, humör 220 | rekryt och ko. Kon: 4 hö och 3 vatten | Höet är borta ur utrustningen: det ligger i kons recept, och Logen skulle annars hämta foder. En per gård |
| **Ångpiskan** | anfall 12, försvar 5, humör 110 | 2 rekryter, ångpiska, 2 ved. Ångpiskan: 3 järn och 2 brädor | Inget läder: Torpet får sitt garveri så sent att den aldrig hann bli av |
| **Höskrindan** | anfall 20 på sex rutor, försvar 3, humör 130 | 2 rekryter, häst och skrinda, kart | 2 rekryter i stället för 3, anfall 20 i stället för 16, inga slangbellor (Storgården gör inga i tid). En per gård |
| **Cykelkåren** | anfall 4, storm +10, humör 50 | rekryt, räfsa och cykel | Cykeln kostar 3 mjölk eller 2 korv i stället för 5 eller 3 |

- **En per gård** (`most_per_farm` i `units.json`): det går att ställa en till i kö, och hon kommer när den första har gått hem. Ladugården gör ingen ko till så länge en står i logen eller Rosa är ute.
- **Ladugården visar bara lägrets egna recept.** Båda gör mjölk, Torpet kon och Storgården hästen.
- **Rosa stannar för hö** som suggan för potatis. Regeln är en lista nu (`treats` i `humor.json`), och händelsen heter `AteTreat`.
- **Ett hus som väljer recept själv** gör klart en maskin åt gången, och `gear_enough` säger hur många av varje som får ligga på lager: en katapult (förut två), en traktor, en av varje ny maskin och fyra cyklar.
- **I vyn:** kon och hästen bärs i en kont, maskinerna står parkerade vid huset, cykeln gör ett spår i gräset, och Rosa äter och vägrar som hon ritades. Ljuden är de inspelningar som finns: kons råmande till Rosa, kvarnen till Ångpiskan och slangbellan till Höskrindan. Egna ljud hör till F31.
- **Häftet** är fortfarande 32 sidor. Det som bara den ena gården har och Sixten och Major delar sida 25.

### Datorn

- **Beställer och bygger** dem i `army`, `stock` och `steps` i `dator.json`. Torpets uppfinnarverkstad och ladugård, och Storgårdens hönshus, kommer tidigare än förut.
- **En maskin går före.** Huset som samlar till en maskin får hög prioritet hos bärarna tills allt är där, och rekryter sparas till dess besättning.
- **Bensinen köps i tid.** Datorn valde bensin också när den inte hade ägg eller korv att betala med, och då stod handlaren stilla över hela söndagen. Nu väljer den bara byten den har råd med, och köper den första dunken medan traktorn byggs. Traktorn är med i 61 procent av matcherna på Grannarna, mot 45 förut.
- **Cyklisterna väntar.** Storgårdens dator gjorde först cyklister av sina första rekryter. De har anfall 4 och inget försvar, och tolv räfsor vid minut 35 slog ut den i 47 procent av 1024 matcher mot 30 på main. Nu gör den räfsor tills gården har åtta soldater, lika många som i den första truppen (`after` i `army`). Cyklarna köps tidigt som förut: hindrades också köpet var cykelkåren med i var tionde match i stället för sex av tio.
- **Snabbstarten:** Torpet börjar med tolv bärare i stället för fjorton. Med fjorton vann Torpet 60,5 procent på Grannarna och Myrbäcken och 61,5 på Slätten: Rosa och räfsorna var framme innan Storgården hade sina maskiner. Elva gav samma sak som tolv (52,9 mot 53,6 procent, 800 matcher var).
- **Lätt** gör 47 steg i stället för 48, så att Torpet inte får någon gåshage, och Torpet har arton bärare i stället för fjorton. Utan det vann Torpet 86 procent av lätt mot lätt.

### Före och efter

Dator mot dator, högst 120 minuter. Före är main med kullarna (324e915, regelversion 25) och efter är den här grenen, mätta parvis med samma frön från 80000. Inget tal i datan är valt med de fröna. Osäkerheten är ungefär ±3,5 procentenheter på 200 matcher och ±2,5 på 400.

| | Matcher | T/S före | T/S efter | Vid snåret före → efter | 45–75 min före → efter |
| --- | --- | --- | --- | --- | --- |
| Grannarna | 400 | 48,5/51,5 | **50/50** | 39 → 30 % | 78 → 81 % |
| Slätten | 200 | 44/56 | **53/47** | 42 → 42 % | 86,5 → 84 % |
| Myrbäcken | 200 | 56/44 | **58,5/41,5** | 38,5 → 34,5 % | 87 → 91 % |
| Skogstjärnen | 200 | 54,5/45,5 | **57,5/42,5** | 27 → 29 % | 73,5 → 77 % |
| Hallonbacken, fyra gårdar | 200 | 47,5/52,5 | **48,5/51,5** | 44 → 37 % | 81 → 81,5 % |
| Grannarna, snabbstart | 200 | 55/45 | **57/43** | 34 → 30 % | – |
| Slätten, snabbstart | 200 | 51,5/48,5 | **52,5/47,5** | 35 → 37 % | – |
| Myrbäcken, snabbstart | 200 | 49,5/50,5 | **59,5/40,5** | 38,5 → 35,5 % | – |
| Skogstjärnen, snabbstart | 200 | 55/45 | **57/43** | 29,5 → 34 % | – |
| Grannarna, `--bara-bodarna` | 200 | 48/52 | **53/47** | – | 85 → 85,5 % |

Grenen fick 800 matcher till från 100000 på varje start: Grannarna 50,5, Slätten 61,5, Myrbäcken 46 och Skogstjärnen 53 procent till Torpet, och med snabbstart 47, 52,5, 60,5 och 54,5. Med allt ihop vinner Torpet **53,4 procent** på kartorna för två (1800 matcher) och **55,1** med snabbstart (1600).

| Grannarna | Före | Efter | Mål |
| --- | --- | --- | --- |
| Första anfallet med över 20 soldater | 99 % | 99 % (26 i snitt) | alla |
| Svår mot normal, 400 (frön från 80000 och 100000) | svår 85 % | svår 80 % | klart |
| Normal mot lätt, 200 | normal 98,5 % | normal 88 % | fyra av fem |
| Svår mot svår, 200 | 47/53, 66 % vid snåret | 49,5/50,5, 60,5 % vid snåret | – |
| Lätt mot lätt, 200 | 61,5/36,5, 2 % oavgjort | 47/52, 1 % oavgjort | alltid en vinnare |

Så ofta är de med på Grannarna: Rosa i 65 procent av matcherna, Ångpiskan i 83, Höskrindan i 85 och Cykelkåren i 64. Kampanjens tio spelplaner vinner med tre frön var, 30 av 30, och Brödgården svarar ja.

**Ett tidigt anfall med räfsor**, 512 matcher per ruta med samma frön i alla tre, hälften mot varje läger. "Försprång" är hur länge människans loge har stått färdig när räfsorna kommer. Siffran är hur ofta datorn slås ut:

| Räfsor | Minut | Försprång | Balansen (#83) | Main | Nu |
| --- | --- | --- | --- | --- | --- |
| 6 | 20 | 8 min | 15 % | 15 % | 11 % |
| 8 | 25 | 8 min | 3 % | 4 % | 5 % |
| 10 | 30 | 8 min | 53 % | 56 % | 56 % |
| 10 | 30 | 12 min | 8 % | 11 % | 9 % |
| 12 | 35 | 8 min | 26 % | 25 % | 24 % |

**Rättelse av tabellen från balansens första del.** Raden "Tio räfsor minut 30: 5 %" gällde tolv minuters försprång, medan de andra raderna och siffran före hade åtta. Det stod inte där. Med åtta minuter slog tio räfsor datorn i ungefär hälften av matcherna redan då.

**Det som inte nådde målet:**

- *Tio räfsor vid minut 30* slår en normal dator i 56 procent, om logen byggs åtta minuter innan. Datorns egen loge står klar minut 26, och då hinner den ha fem soldater. Så var det också före de nya enheterna. Det är det största hålet som är kvar i datorns försvar, och hör till F7.
- *Torpet har ett litet övertag* på alla kartorna för två, ungefär tre procentenheter mer än på main. Myrbäcken med snabbstart är utanför 45–55 i båda omgångarna (59,5 och 60,5). Slätten, Myrbäcken och Skogstjärnen, och Grannarna och Skogstjärnen med snabbstart, är utanför i den ena omgången och innanför i den andra.
- *Gässen på Torpet* är med i 56 procent av matcherna mot 94 på main: ladugården byggs före gåshagen, och armén har Rosa och Ångpiskan i stället.
- *Lätt mot lätt* saknar vinnare efter två timmar i en match av hundra (två på main).
- *Slangbellepojkarna på Storgården* är med i en procent av matcherna eller färre. Så var det förut också.
- *Mätt mellan två datorer.* Ingen människa har spelat med eller mot de nya enheterna.

**Provat och bortvalt:** svagare Rosa (humör 100–180, försvar 3–5, anfall 6, fart 8) flyttade snabbstarten högst sex procentenheter av de arton som behövdes: det var tiden som avgjorde, inte styrkan. Ladugården tre steg senare än nu gav Rosa i bara hälften av matcherna. Tre rekryter i höskrindan med anfall 26 och humör 150 hjälpte inte Storgården på någon av starterna. En bärare till för Storgården på normal slog över: Torpet vann då 39 procent på Grannarna.

## 2026-12-24: Prestanda, storlek och minne (F19), andra delen

Första delen (23 december, längre ner) gällde simuleringen, sparfilen och vyn. Den här gäller det en kompis märker: hur stort paketet är, hur fort det startar, hur mycket minne det tar, och om det håller hela vägen. `sim/` och `data/` är inte rörda, så reglerna och de två GoldenHash är desamma som på main.

**En lång match kraschade.** Godot 4.4 går sönder när en bildruta ritar precis så många ting som motorns buffert rymmer, 16 384 eller en jämn multipel: partierna blir kvar och ritas ur nästa bildrutas buffert. Det går att visa i ett projekt med en enda nod (16 383 och 16 385 går bra, 16 384 kraschar varje gång). På `hallonbacken` med fyra gårdar låg spelet på 18 000 till 22 000 efter en timme och passerade gränsen på vägen dit, och båda långa körningarna, med och utan grenens ändringar, föll efter 40 till 60 minuter. Nästan allt var minikartans stigar: motorns egna mjuka streck blir tre ting var. Nu ritas de i ett svep (`InkBatch`), en bildruta har som mest haft 7 200 ting, och bufferten rymmer 32 768 (`item_buffer_size` i `project.godot`). `tools/matspelet.py` säger till om det närmar sig hälften.

Före är main (`8e6ba153`, med första delen, kullarna och dygnets ljus), efter är grenen, mätt med samma verktyg på samma dator: Linux, fyra kärnor, inget grafikkort. Matchen är fyra datorer på `hallonbacken`, frö 6.

| | Före | Efter |
| --- | --- | --- |
| Paketet att hämta, Windows / Mac / Linux | 226 / 276 / 218 MB | 170 / 211 / 163 MB |
| Från start till menyns första bild, i det färdiga spelet | 2 378 ms | 2 061 ms |
| Från Fortsätt till att gården syns, en timme in, medel av åtta | 3 810 ms | 2 748 ms |
| Eget arbete i en bildruta, ny match: medel / 99 % / sämsta | 4,2 / 14,8 / 22,0 ms | 4,2 / 14,0 / 20,0 ms |
| Efter två timmar, nära (1,7) | 5,8 / 11,2 / 19,0 ms | 6,5 / 12,2 / 13,4 ms |
| Efter två timmar, helt utzoomat (0,2) | 8,8 / 16,4 / 18,2 ms | 9,1 / 14,8 / 15,8 ms |
| Ritningen av en bildruta utan grafikkort: ny match / nära / utzoomat | 530 / 450 / 782 ms | 271 / 285 / 455 ms |
| Ritade ting i en bildruta efter två timmar: nära / utzoomat | 23 912 / 30 147 | 513 / 6 730 |
| Bilder i minnet: menyn / ny match / två timmar | 243 / 266 / 441 MB | 205 / 229 / 404 MB |
| Bilder i menyn efter en spelad match | 310 MB | 217 MB |

- *Det egna arbetet i en bildruta är inte bättre än förut.* Det är 3 till 12 procent dyrare i medel efter två timmar, och det sämsta är lägre. Ritningen är det som har blivit billigare: minikartans streck och markens shader.
- *Datorn i molnet byttes under arbetet, mot en som är ungefär hälften så snabb.* Jämför därför bara inom en rad. På den första var Fortsätt 2 043 ms före och 1 562 efter, och det egna arbetet 99 bildrutor av 100 under 9 ms; då var dygnets ljus inte med. På den långsamma klaras inte målen för Fortsätt (2 s) och för det egna arbetet (12 ms). Hur en vanlig bärbar dator ligger till vet vi först när någon provar.
- Paketens "före" är `0702a28`, före F19. Tiden till menyn och minnet i menyn är mätta på den första datorn, innan kullarna kom in.
- Före F19 spelades reprisen upp när man tryckte på Fortsätt, och då tog samma sak 15–16 sekunder.
- 75 minuters match i ett fönster, fyra datorer på `hallonbacken`, med kullarna och dygnets ljus: inga fel i loggen. C# ligger på 48–53 MB från minut 10. Bilderna växer med husen, från 236 MB till 422 efter 70 minuter.

**Storleken.**

- *Bilderna* var två tredjedelar av paketet. Husen, marken och de stora menybilderna packas nu med hög kvalitet i stället för förlustfritt (`tools/bildformat.py`): 143 blev 91 MB. Skillnaden syns inte ens tre gånger förstorad (`docs/stilprov/f19-packning.jpg`). Figurernas ark är kvar förlustfritt (19 MB). Med samma packning skulle det bli hälften så stort, men felet i de tunna tuschlinjerna är två till tre gånger så stort som i husen, och arket tar 150 ms längre att läsa.
- *Ramverket:* bara det av .NET som spelets kod når följer med (`game/Ramverket.targets`), 60–63 filer i stället för 188. Koden är i gengäld översatt i förväg (ReadyToRun). Det kostar 5–9 MB per paket och är skälet till att menyn kommer 0,3 s tidigare.
- *Ljudet* är inte rört. Det är 18,4 MB i paketet: 16,4 MB ogg och 2,0 MB korta ljud.
- `tools/exportera.py` varnar när ett paket blir större än 200 MB (Mac 250) eller när en bild är packad på fel sätt.

**Vad som händer när en match öppnas.** Bara det som är i bild räknas innan gården visas: marken, det som står på den och husen. Resten kommer i bildrutorna efter, och den egna gårdens hus läses först. De första fyra sekunderna kostar en bildruta därför 7 ms i medel i stället för 5.

**Minnet.**

- *Murarnas ark* var till 94 procent tomt och tog 39 MB. Det är ihoplagt på nytt, bild för bild detsamma, och tar 5.
- *Husens stomme och tidkarta* behövs bara medan ett hus byggs, rivs eller rasar. De låg kvar för alltid; nu släpps de när ingen behöver dem, och resten av husen när man lämnar gården. Bilderna hör till filen (`game/View/HousePictures.cs`), för två varianter kan ha samma stomme.
- *Husens varianter (frågan från F27):* de delar stommen och kvarnens vingar med grundhuset, och en variant läses först när det står ett sådant hus på kartan. Alla på en gång är som mest 106 MB varianter till 110 MB grundhus. Två varianter är exakt lika sitt grundhus och kan ritas om eller tas bort: `kafferepet_storgarden_b` och `maskinhallen_storgarden_b`.
- *Två fällor i Godot 4.4.* Efter `Dispose()` på en resurs som någon fortfarande har ger `GD.Load` tillbaka samma döda objekt. Och samlas en bild som skräp i samma stund som filen läses in igen kommer felet `Handle is not initialized`, i ett litet prov också en krasch. Grenen tvingade först fram en samling när bilderna skulle bort, och slumpklicken fångade felet. Nu avslutas en husbild på huvudtråden när ingen annan har den. Efter det: 56 000 slumpade klick utan ett fel, med samma frön.
- *Felet kom tillbaka en gång,* när det färdiga paketet provades på Mac med Intel (körning 51656325769): `Handle is not initialized` i loggen vid den andra starten. Spelet gick vidare och slutade som det skulle. Det gick inte att få fram här, varken på grenen (162 starter) eller på main (30), också när skräpsamlingen var inställd att gå mycket oftare än vanligt. Orsaken är alltså inte bevisad. Men byggflikens ikoner läste husens filer, släppte dem till skräpsamlaren och lät dem läsas igen när husen byggdes, och det är just vad som utlöser felet. Nu går de genom `HousePictures.Look`, och varor, symboler, pekare och markens brus hålls kvar av `Pictures`. Paketet har sedan startat utan fel på alla fyra systemen, två gånger på vart och ett. Kommer det igen skriver `tools/provstart.py` nu när varje rad kom.

**Vad kullarna (F16) kostar.** Mätt på grenen strax före och strax efter sammanslagningen, på samma dator.

- *Mätaren såg dem inte.* Noderna lyfts efter marken strax innan bilden ritas, och `Matare.cs` ritar inte medan den räknar. Nu gör den lyftet själv. Det kostar 0,06 ms i en ny match och 0,28 ms med 860 noder efter en timme.
- *Ritanropen* är nästan desamma: 415, 167, 186 och 1 072 blev 416, 172, 194 och 1 191.
- *Ritningen* blev 45–76 procent dyrare utan grafikkort. Markens shader slog upp höjden tjugo gånger i varje bildpunkt för att räkna ut lutningen. Nu ligger lutningen färdig i höjdbilden och det räcker med fyra. Kvar är 14–41 procent, troligen mest nätets punkter, som ett grafikkort ritar nästan gratis.
- *Varje gång ett bygge jämnade marken* gjordes nätet för hela kartan om, och bildrutan tog 10 ms extra. Nu flyttas bara punkterna som ändrats, och det tar 2–4. 21 omgrävningar på tre kartor gav exakt samma nät som ett nybyggt.
- *Ticket* är oförändrat på regelversion 25: 32, 184, 265 och 308 µs per halvtimme i två timmar, det dyraste 7,6 ms.
- *Avsatserna och berget (andra delen)* kostar 0–5 procent i ritningen och 5–20 procent i det egna arbetet efter en timme.
- *Höjdbilden åt markens shader* har bytt innehåll: rött och grönt är lutningen, blått krökningen och alfa höjden (`Relief.HeightImage`).
- *En sammanslagning kan ta sönder en shader utan att git, bygget eller testerna märker det.* Båda grenarna hade ändrat `mark.gdshader`, och marken försvann. Titta på en bild efter varje sammanslagning som rör en shader. `tools/slumpklick.py` och `tools/provstart.py` säger också till.

**Vad dygnets ljus (F15) kostar,** mätt på samma sätt: 19–30 procent i ritningen och 0,7–1,6 ms av det egna arbetet i en bildruta, 4 ritanrop och 3–7 MB bilder. Markens shader frågar ljuskartan nio gånger i varje bildpunkt. Känns spelet trögt på en dator med svagt grafikkort är det där man ska börja. Mätaren såg inte heller det här, för ljuskartan görs strax före ritningen; nu skickar `Matare.cs` motorns egen signal.

*Ett fel som långkörningen fångade:* `Parameter "mesh" is null` en gång på 75 minuter. Husens skuggor och himlens yta fick ett nytt nät strax före ritningen, när noderna redan var ritade. Noden pekade då på det gamla en bildruta till, och hann skräpsamlaren ta det ritades ett nät som inte fanns. Med en skräpsamling efter varje byte gav 25 byten 23 fel. Nu behåller noden sitt nät och får nytt innehåll (`LightMap.Reshape`), och samma prov ger inget. Regeln: byt aldrig ut en resurs på en nod i `FramePreDraw`, ändra i den.

**Efter de nya enheterna och naturen** (main `2c5a0786`, regelversion 26, den långsamma datorn). Fröt som mättes, 6, är nu avgjort före två timmar, och då mäts slutscenen. Mätaren säger till när det händer, och `tools/matspelet.py` har bytt till frö 24. Talen går därför inte att jämföra med tabellen ovanför:

| Frö 24 | Ny match | Två timmar, nära | Två timmar, utzoomat |
| --- | --- | --- | --- |
| Eget arbete i en bildruta: medel / 99 % / sämsta | 3,7 / 10,8 / 16,0 ms | 6,1 / 11,9 / 18,3 ms | 9,8 / 19,2 / 21,1 ms |
| Ritanrop / ritade ting | 400 / 1 010 | 172 / 556 | 1 514 / 5 863 |
| Bilder i minnet | 263 MB | 439 MB | 444 MB |

Ett tick kostar i medel 54, 288, 440 och 478 µs per halvtimme, och det dyraste 9,1 ms. Bilderna är 6 MB under målet efter två timmar: nästa stora ark tar det över. Att rita marken med färre trianglar på långt håll är inte gjort. Det gav kullsteget halva den extra tiden när processorn ritar, men för ett grafikkort är nätet litet.

**Efter den sista balansen** (main `52ef149e`, regelversion 28, molnets dator utan grafikkort). Matcherna på Hallonbacken avgörs fortare: fröt som mättes, 13, är slut efter 79 minuter i stället för över tre timmar, och av frö 1 till 48 räcker sju förbi två timmar. `tools/matspelet.py` har bytt till frö 28, som pågår i 149 minuter och har 435 personer och 260 hus efter två timmar. Det är färre än förut (466 och 310), så talen går inte att jämföra med de äldre:

| Frö 28 | Ny match | En timme, nära | En timme, utzoomat | Två timmar, nära | Två timmar, utzoomat |
| --- | --- | --- | --- | --- | --- |
| Eget arbete i en bildruta: medel / 99 % / sämsta | 3,2 / 8,8 / 10,9 ms | 4,8 / 12,7 / 22,6 ms | 4,5 / 12,4 / 14,1 ms | 5,9 / 13,9 / 70,7 ms | 5,1 / 12,8 / 16,0 ms |
| Ritanrop / ritade ting | 289 / 951 | 175 / 561 | 1 546 / 5 554 | 191 / 683 | 1 712 / 5 647 |
| Bilder i minnet | 368 MB | 519 MB | 519 MB | 532 MB | 532 MB |
| C# i minnet | 112 MB | 117 MB | 118 MB | 114 MB | 115 MB |
| Hela programmet | 1 293 MB | 1 795 MB | 1 797 MB | 1 851 MB | 1 816 MB |

I menyn är bilderna 346 MB, C# 102 och hela programmet 1 035. Bilderna är under vakten på 600 MB. Från en timme och framåt tar en bildruta av hundra 12 till 14 ms eller mer, alltså strax över målet 12 ms, på den här datorn. Det längsta stoppet (70,7 ms) kommer en enda gång; vad det är har inte undersökts den här gången. Långkörningens exempel i `CLAUDE.md` har bytt till samma frö.

**Målen**, på en bärbar dator med 8 GB minne som är några år gammal:

| | Mål | Var det kontrolleras |
| --- | --- | --- |
| Ett tick sent i en stor match | under 2 ms i medel, det värsta under 16 | `SpeedTests` |
| Matchen står still när den sparas | under 60 ms | `SpeedTests` |
| Öppna en sparad match | under 200 ms utan vyn | `SpeedTests` |
| Från Fortsätt till att gården syns | under 2 s | `--meny --ladda=fil.hkr` skriver tiden |
| Spelets eget arbete i en bildruta | 99 av 100 under 12 ms | `tools/matspelet.py` |
| Ritade ting i en bildruta | under 16 000 | `tools/matspelet.py` säger till |
| Bilder i minnet | under 300 MB i en ny match, 450 MB efter två timmar | `tools/matspelet.py` |
| Paketet | under 200 MB, Mac 250 | `tools/exportera.py` varnar |

Testernas gränser är fem till tjugo gånger högre än det som mäts (0,22, 0,8, 12 och 13 ms), och den bästa av fem omgångar räknas: de ska bli röda när något har blivit en annan storleksordning, inte när datorn är långsam.

**Provat och förkastat:** att skära bort tomrummet kring träd och småsaker (10 MB, men lövens shader läser utanför kanten), bilder i grafikkortets eget format (sämre utseende, större filer och osäkert stöd på Mac), och att skära husens bilder (12 procent). Buskarna som viker undan (F30) är inte rörda: ritanropen är desamma efter två timmar, och de kostar bara där någon står i snåret.

**Det som inte gick att mäta här:** det finns inget grafikkort och ingen bärbar dator. Ritningens tal säger bara förhållandet mellan före och efter, inte hur många bilder per sekund en kompis får. Hela programmets minne är 0,8 GB i menyn och 1,1–1,6 GB i en match här, men då ritar processorn och har alla bilder och hela grafikdrivrutinen hos sig. Utan ritning är det 0,5 GB i menyn, 0,75 i en ny match och 0,95 efter två timmar, och bilderna i tabellen kommer till på grafikkortet. Det ryms på 8 GB. Paketen startade i GitHub Actions på Windows, Linux, Mac med Intel och Mac med Apple-processor (körning 51662055707, `5da3fc18`), men ingen har spelat en lång match i dem på ett riktigt grafikkort.

## 2026-12-24: Dygnets ljus och vädret (F15, första delen)

Solen går över gården, och natten kommer var åttonde minut. Bara vyn är ändrad: `sim/`, `net/`, `data/` och `Replay.RulesVersion` är desamma. Naturen och de vilda djuren är den andra delen.

**Ingen hinna över bilden.** En blå ruta över allt gör natten till en mörk dag och folket till siluetter. I stället får var sak sin egen ton efter klockan (`Daylight.cs`, en rad per klockslag med tretton rader på dygnet):

- *Marken* får två laveringar som flyter i varandra i stora fläckar, gul och rosa på kvällen, blå och grön på natten. Grönt tappar mättnad i mörkret, som för ögat.
- *Kullarnas* ljusa och mörka sida, husens slagskugga och molnens är samma lavering med kant och pigmentrand, och den mörkaste gäller. Två skuggor på varandra blir inte dubbelt så mörka.
- *Hus och träd* är varmare på sidan mot solen, och när den står lågt når den bara topparna.
- *Folk, djur och vimplar* behåller sin färg och lyfts lite när marken mörknar: tygerna ljusnar, bläcket är lika svart.
- *Stödmurar och slänter* kring ett hus i en backe tar samma skugga, lampsken och ton som marken intill (`avsats.gdshader`).
- *Markeringar och skyltar på kartan* tar ingen ton alls (`Daylight.Untouched`). Gränssnittet ligger ovanför allt detta.

**Skuggorna räknas ut och målas inte.** Husens form tas ur måtten i `husmatt.json` (väggar, takfot, nock, skorsten), trädens ur bilderna och folkets är en enkel figur med benen i takt. Allt ritas en gång per bildruta på en liten platt karta av marken (`LightMap.cs`): slagskuggor, lampsken, moln och dis i var sin färgkanal. Markens skuggare frågar kartan efter läget på marken, och därför faller skuggorna över backarna av sig själva. De är högst två och en halv gånger så långa som det som kastar dem: med solens riktiga höjd klockan åtta på kvällen låg halva gården under dem.

**Solen** går som över Småland i slutet av juni: upp i nordost före fyra, i söder halv ett, ner i nordväst före nio. Kullarnas sidor byter alltså plats mellan morgon och kväll. För marken räknas den aldrig lägre än ungefär 40 grader, annars blev hela den bortvända sidan av varje kulle en mörk fläck.

**Fönstren** tänds ett och ett när det skymmer, i olika ordning i varje hus, och släcks när folk lägger sig; i vart tredje lyser det hela natten. Vid dörren hängs en stallykta ut. Ett taget hus är släckt. Skenet på marken målas med kant det också.

**Det gömda** (F12) har fått sitt mörker: `Glow.Darkness` läser klockan, och tomtarna och Lucia väntar tills det är natt.

**Vädret** följer av matchens frö och klockan (`Weather.cs`), så alla i samma match har samma väder och en sparad match fortsätter i samma regn utan att något behöver sparas. Drygt varannan dag kommer en skur på en dryg halvminut till en minut, aldrig före klockan tolv den första dagen. Regnet är glesa streck, gräset mörknar, pölar står på stigarna och torkar på några timmar i spelet. Regnet har inget ljud än; det hör till F31, som väntar på nätet.

**Kameran** (`CameraGlide.cs`) tar fart på 45 millisekunder och bromsar på 85, zoomen glider till sitt mål på 60 med punkten under pekaren kvar, och kartan som man släpper med mittenknappen rullar ut en bit. Farten är densamma som förut. Minikartan och hemknappen hoppar som de gjorde. I skärmbilder och prov (Regi) är allt framme direkt.

**Inställningen** heter Dygnets ljus: På eller Alltid dag. Alltid dag är solen från den riktning husen är målade för, utan moln och regn. Handbokens bilder tas i det ljuset (`--timme=dag`).

**Syns folket lika bra?** `python3 tools/lasbarhet.py` tar en strid vid snåret med och utan folk och räknar avståndet mellan figurens färg och marken bakom den (CIELAB, medel över samma bildpunkter). "Svagast" är den tiondel av de 19 personerna som syns sämst, från hatten till stövlarna:

| | Folk mot mark | Mot klockan 12 | Svagast | Mot klockan 12 |
| --- | --- | --- | --- | --- |
| Klockan 12 | 27,7 | 100 % | 25,5 | 100 % |
| 6 | 28,6 | 103 % | 27,4 | 107 % |
| 19.30 | 28,1 | 102 % | 25,6 | 100 % |
| 21 | 25,8 | 93 % | 23,6 | 93 % |
| 23 | 31,8 | 115 % | 27,1 | 106 % |
| 15 i regn | 26,5 | 96 % | 23,3 | 92 % |
| 23 i regn | 33,8 | 122 % | 30,4 | 119 % |

I det första försöket var det 66 procent klockan nio och 74 på natten: Storgårdens grå och blå kläder sjönk in i den blå marken. Marken blev ljusare och folkets tyger lyftes.

*Byxorna.* Först räknade verktyget rutor i bilden och inte personer, och sade att de sämsta låg på 70 procent på natten. Det var rutor med bara stövlar och byxben i. Per person var det 86 procent klockan nio och 93 på natten, men byxorna var på riktigt lika ljusa som marken. Nu lyfts de mörkare mellantonerna för sig (`folk.gdshader`). Ett lyft av alla mellantoner gav högre tal men bleka ansikten och vita skjortor på Storgården. Räknat i de gamla rutorna är det 87 procent på natten, men fortfarande 74 klockan nio.

**Mätt** mot main före F15 (`tools/matspelet.py timme`: fyra gårdar på Hallonbacken efter en timme, 391 personer och 224 hus, bästa av två varv, utan grafikkort):

| Inzoomning | Ritanrop, före och nu | Kod per bildruta | Kod och omritning |
| --- | --- | --- | --- |
| 1,7 | 189 och 193 | 1,7 och 2,0 ms | 2,5 och 2,9 ms |
| 1,0 | 212 och 216 | 1,1 och 1,6 ms | 2,0 och 2,5 ms |
| 0,2 | 1 185 och 1 190 | 1,3 och 2,0 ms | 3,0 och 3,9 ms |

Ritningen är dyrare, men hur mycket går inte att säga säkert här: utan grafikkort ritar processorn, och en mätning gav 14, 11 och 9 procent i de tre vyerna och nästa 0, 13 och 17. Inget är provat på ett riktigt grafikkort. Bilderna tar 5–7 MB mer, och hela programmet ungefär 50–75 MB mer (1 570 mot 1 619 i den senaste mätningen). Skuggorna själva tar 0,2 ms. Natten med alla lyktor och regnet kostar inga fler ritanrop än dagen (Vyprov på Grannarna, före sammanslagningen med kullarna: 96 på dagen, 96 på natten, 89 i regn).

**Titta på:** `docs/stilprov/f15-dygnet.jpg` (sex klockslag), `f15-dygnet.mp4` (ett dygn på Myrbacken), `f15-skymning.mp4` och `f15-regn.mp4` (strid vid snåret).

## 2026-12-24: Kullarna, andra delen: avsatsen, backens form och berget (F16)

Aron frågade om kullarna ser bra ut, om husen påverkas och vad som händer med ett hus i souterräng. Tre saker i första delen var inte bra nog: huset stod på en avsats utan synlig slänt, en backe i öppen äng var på nära håll bara en toning, och branten var en mossig häll. Den här delen rör bara vyn. Reglerna och regelversionen är desamma; kartan lämnar ut hörnens höjd före grävandet (`GameMap.NaturalHeightAt`) åt vyn.

**Huset i backen (`game/View/Terrace.cs`).** På en småländsk gård löses en sluttning med sten. Där marken föll undan under huset står en stödmur av kallmurad gråsten, hög på nedsidan och låg där backen tar vid, och där marken reste sig är slänten skuren med spaden och gräset hänger över kanten. Mitt för dörren går en trappa genom muren.

- *Ur höjdskillnaden, inte en bild per hus.* Murens och släntens höjd i varje hörn är skillnaden mellan husets nivå och marken som den låg före jämningen, sex världspixlar per steg som resten av landskapet. Samma kod för alla hus, och tre remsor som går kant i kant (`art/terrain/terrass.py`): muren, slänten och gräskanten.
- *Muren växer fram* i takt med att hantlangarna jämnar marken, så att arbetet syns.
- *Bara det som vetter mot den som tittar.* Stödmuren ritas framför tomten och slänten bakom den. En mur bakom huset, där marken faller bort från betraktaren, ritas inte: den står vänd åt andra hållet, och ett streck där såg ut som ett fel.
- *Slänten är en enda mjuk form.* Först var den en trapets med raka kanter, och längs tomtens sidor smalnade muren och slänten av till långa kilar. Det såg ut som ett lock över tomten, och kilarna drog en rak linje runt gårdsplanen. Nu har slänten runda hörn och löper ut i en rundad flik längs sidan, krönet buktar, foten mot gårdsplanen är ojämn med en skugga framför, under gräskanten ligger skugga, och överkanten bryts av tuvor, en rot och en sten. Muren viker runt hörnet och slutar i en kort stenhög.
- *Inget mot grannen.* Där tomten gränsar till ett annat hus, till vatten eller till berg ritas ingenting, så två hus intill varandra står på samma avsats med en mur runt båda.
- *Marken under är densamma.* Simuleringen jämnar ut slänten över två rutor, och muren ritas ovanpå den. Nätet har alltså inget steg vid muren. Att ge marken ett riktigt steg hade krävt att höjderna runt huset inte följde med, och det är en regeländring som fick vänta.

**Backens form (`game/View/SlopeMarks.cs`).** Skraffering, som en tecknare skuggar en slänt och som på en gammal ekonomisk karta: grupper av två till sex korta, lätt böjda tuschstreck nedför backen, bredvid varandra längs höjdkurvan, tjocka upptill där pennan sätts an och tunna nedtill. Brantare mark får fler, längre och mörkare streck, och mark som lutar mindre än tre steg per ruta inga. Mest ritas de på den sida som vetter från ljuset; solsidan får ett streck här och där. Vid en del grupper står en grästuva vars strån lutar nedför backen. Strecken ligger på marken, under allt som står, glesas ut på längre håll och är borta vid zoom 0,5: på långt håll säger laveringen redan allt. Där en backe bryter mot plan mark ligger sten och högt gräs (`TerrainProps.SlopeFoot`).

- *Nedför backen och inte längs höjdkurvan.* Först följde strecken höjdkurvan, med små hack under. Det gav form åt en backe som faller mot eller från betraktaren, men en höjdkurva ser likadan ut i bild som på plan mark, eftersom hela kurvan lyfts lika mycket. I en sidobacke, som åsens sidor vid snåret på Grannarna, syntes då inte åt vilket håll det bar. Ett streck nedför backen lutar i bild, eftersom dess nedre ände lyfts mindre än den övre, och på åsen faller strecken nu åt var sitt håll på de två sidorna.
- *Också mellan buskarna.* Aron frågade om buskarna i snåret alls följer marken. Det gör de, men det syntes inte. Strecken ritas därför också i hallonsnåret, bland plommonträden och på stenig mark, inte bara på gläntan och ängen.
- *Inga långa linjer.* De första strecken lästes som sprickor i torr jord. Ett streck är nu högst 38 världspixlar, inget grenar sig, och inga två i en grupp är lika långa eller går åt precis samma håll.
- *Skuggsidan följer solen.* Med dygnets ljus (F15) byter backens skugga sida under dagen. Först stod strecken kvar på den sida som vetter från ljuset som husen är målade i, och då låg de på solsidan på eftermiddagen. Nu räknas skuggsidan ur `Sun.Direction` i fyrtioåtta lägen runt horisonten, och eftersom varje grupp har sin egen tröskel byter de sida några i taget: ett dygn är åtta och en halv minut, och med sexton lägen bytte upp till var sjätte grupp sida på en gång. Åsen klockan 7, 12, 18 och 23 står i `docs/stilprov/kullar2-dygn.jpg`.
- *Glesare på håll, inte svagare.* Från zoom 0,85 ritas alla grupper, under den sex av tio och under 0,7 var tredje, lika mörka. Först alldeles innan de är borta vid 0,5 tonas de bort. Solsidan har färre streck men lika mörka.
- *Ingen storleksändring med höjden.* Det som står högre är inte större. Det är marken omkring som säger var det står.
- *Ett nät per bit om sex gånger sex rutor*, ritat om bara där marken eller det som står på den har ändrats.

**Berget (`mark_berg`, `mark.gdshader`).** Branten är berg i tusch: stora oregelbundna hällar med sprickor emellan, en ljus sida åt vänster och en mörk åt höger, streck efter skiktningen, lav och mossa. Första försöket var block i rader och såg ut som en murad vägg.

- *Bilden ligger i bildens plan, inte i markens.* En brant sida lyfts mycket, och en bild som ligger på marken drogs ut till långa skivor. Shadern drar därför av lyftet när den läser bilden.
- *Sten tar ljuset blekare än gräs*, annars blev berget sandgult på solsidan.

**Kontrollerat.** `dotnet test -c Release`: 1081 + 106 gröna, med samma regelversion och samma kontrollsummor som main, så reglerna är orörda. Spelet bygger. `python tools/slumpklick.py match --klick 6000`: tre matcher utan fel. Granskat i bild i zoom 0,5, 1,0 och 1,7 på Grannarna och Myrbäcken: hus i en backe som faller åt söder, åt norr och åt väster, två hus på samma avsats, ett bygge medan marken jämnas, och datorns gård efter 44 minuter. Där syntes låga avsatser först som tunna mörka ramar runt tomterna; därför ritas ingen mur och ingen slänt under drygt två steg.

**Mätt mot main före andra delen** (`ee42cfe`, `python tools/matspelet.py timme --mot …`, Hallonbacken efter en timme, bästa av två varv, mjukvarurendering). Ritanrop före och efter: i den vanliga vyn 189 och 189 i zoom 1,7, 212 och 212 i zoom 1,0 och 1124 och 1124 i zoom 0,2. Vid en kulle med hus tio rutor från stugan (`--kamera=47,30`) 178 och 194 i zoom 1,7, 602 och 618 i zoom 1,0 och 1061 och 1061 i zoom 0,2. Tiden per bildruta (kod och omritning) är 1,8–2,7 ms före och 1,7–2,7 efter, noderna 65 fler av 21 400, och programmet tar 15–18 MB mer av 1 550, varav sex eller sju är de nya bilderna.

- *Första mätningen visade två fel.* Med hela kartan i bild var ritanropen hälften fler (1689 mot 1124), och vid kullen dubbelt så många (369 mot 178): varje liten yta i en avsats var ett eget ritanrop. Nu ritas en avsats som sex nät, ett per lager (skuggan på gårdsplanen, slänten, muren, tusch och skuggor, gräskanten, småsakerna), och under zoom 0,3 ritas den inte alls.
- *Streckens nät finns bara för det som är i bild.* Först hade hela kartan sina nät hela tiden, och programmet tog 55–90 MB mer. Bitarna ritas nu när de kommer in i bilden, högst sex per bildruta, och släpps när de har lämnat den.

**Mätt mot main före kullarna** (`639ab58` mot `b5bf367`: alla tre delarna, före dygnets ljus och före prestandans andra del; bästa av två varv, mjukvarurendering). Prestandasteget (F19) har mätt samma sak och rättat det som gick att rätta; det står under F19, *Vad kullarna (F16) kostar*. Det här är vad den här mätningen lade till.

- *Timmen gick inte att jämföra över kullarna.* I bygget före dem var mätverktygets match (frö 13) avgjord efter en timme, så där mättes slutscenen, där ingenting rör sig. De 0,6 ms mot 1,8 och 84 ritanrop mot 189 som den jämförelsen gav var alltså inte en skillnad mellan byggena. Efter kullarna var samma match avgjord efter två timmar. F19 har bytt till frö 6.
- *I lägen som är lika i båda var ritanropen och tiden i koden desamma.* En ny match, och en färdig gård ur snabbstarten, på Hallonbacken. Lyftet av noderna efter marken är inte med i tiden: mätaren körde det inte då (F19 mätte det till 0,06–0,28 ms).

| Före och efter | zoom 1,7 | zoom 1,0 | zoom 0,2 |
| --- | --- | --- | --- |
| Ritanrop, ny match | 159 och 160 | 175 och 176 | 765 och 761 |
| Ritanrop, snabbstart | 163 och 164 | 189 och 188 | 829 och 833 |
| Kod och omritning i ms, ny match | 2,2 och 2,2 | 1,8 och 1,7 | 1,8 och 1,8 |
| Kod och omritning i ms, snabbstart | 2,2 och 2,3 | 1,6 och 1,7 | 2,5 och 2,4 |
| Ritning i ms utan grafikkort, ny match | 118 och 160 | 116 och 164 | 136 och 248 |
| Ritning i ms utan grafikkort, snabbstart | 120 och 157 | 114 och 155 | 133 och 250 |

- *Ritningen utan grafikkort tog längre tid:* 1,3–1,4 gånger på nära håll och 1,8–1,9 gånger med hela kartan i bild. Det kom ur första delen; den andra och tredje ändrade inte den tiden. I ett prov med två trianglar per ruta i markens nät i stället för åtta försvann ungefär hälften av ökningen (151, 153 och 201 ms i de tre zoomerna), så nätet och skuggaren stod för ungefär hälften var. Skuggarens del har F19 sedan tagit bort. Nätets del är kvar, och vad den betyder med ett grafikkort är inte mätt.

**Kvar.** Marken har inget riktigt steg vid muren (se ovan). Avsatsen försvinner när huset rivs, fast marken är jämnad. Buskarna på åsens krön står alla lika högt, så där är det strecken på åsens sidor som visar formen. På plan mark syns ingenting av det här, och på Slätten nästan ingenting.

Bilder, före och efter: `docs/stilprov/kullar2-ang-zoom10.jpg` och `kullar2-ang-zoom17.jpg` (öppen äng öster om åsens krön, utan gränssnitt), `kullar2-hus-zoom10.jpg`, `kullar2-hus-zoom17.jpg`, `kullar2-backe-zoom10.jpg`, `kullar2-backe-zoom17.jpg`, `kullar2-snar-zoom10.jpg`, `kullar2-snar-zoom17.jpg` och `kullar2-berg-zoom10.jpg`. Åsen med vakten i snåret: `kullar-arme.jpg`.

## 2026-12-24: Kuperad terräng (F16)

Aron minns kullarna i Knights and Merchants och frågade om spelet kan få dem. Nu har kartan höjd, marken ritas efter den, och ett hus vill stå plant.

**Höjden i reglerna.** Kartan har ett heltal per hörn i rutnätet, 0–255 steg. Det ingår i `Hash()`, följer med i reprisfilerna (format 8; lagen tog 7) och ändras under matchen bara när marken jämnas. Reglerna har version 25: felsökningen (#73) tog 24.

- *Jämn mark.* Skiljer hörnen under ett hus högst 2 steg börjar bygget direkt. Annars jämnar hantlangarna tomten först, i fyra omgångar som syns, och marken två hörn utanför huset följer med så att slänten blir mjuk.
- *Jämningen är byggets första del, inte ett tillägg.* Sex tick per steg och hörn, högst 30 sekunder, och arbetet räknas av från husets eget: bygget går dubbelt så fort tills det är avräknat. Ett hus i en backe kostar hantlangarna lika mycket som ett på plan mark. Utan avräkningen blev hela den sena ekonomin fyra procent långsammare.
- *För brant.* Lutar någon ruta under huset mer än 12 steg går det inte att bygga där, och rutan får ett rött kryss när man håller huset över den. Gränsen var först 8. Då räknades kullarnas sidor som för branta, datorns gård glesades ut och Storgården hade 15,0 soldater vid minut 50 mot 17,3 på main. Med 12 är det 16,9.
- *Det är marken som den låg från början som räknas.* Ett hus som jämnas in i en backe gör slänten intill brantare än backen var, och mätt på marken som den ligger blev tomten bredvid för brant. Då stängde varje hus i en backe platsen intill sig. Kartan minns därför hur marken låg innan någon grävde (`GameMap.NaturalSlopeAt`), och huset bredvid ställer sig på samma avsats.
- *Berg i dagen.* 20 steg eller mer när kartan läses blir terrängen `Cliff`: ingen går över och inget byggs. En platå som bara gränsar till branter blir berg den också.
- *Ingen fördel.* Höjden ändrar varken var man går, hur fort eller hur hårt man slår. Att jämna marken kan därför aldrig stänga in någon eller öppna ett pass.
- *Datorn* bygger i backen som på plan mark. Att välja jämnare mark en bit bort provades med två vikter och gav båda gångerna en glesare gård och färre soldater, så det är borta.

**Kartorna.** Höjderna beskrivs i kartfilen (`heights`, se `sim/Map/README.md`) och räknas ut i heltal av `MapHeights`: ett böljande brus, småkullar strödda av ett frö (`knolls`), och kullar, åsar, sänkor och backar ovanpå. Gårdsplanen läggs plan. Sjöar och bäckar ligger åtta steg under sin lägsta strand, så att det går en brink runt dem.

- *Småkullarna är det som syns.* De första landskapen hade bara stora, flacka kullar längs kanterna, och i bild var de inte mer än en toning. En kulle på fyra till sju rutor och tio till tjugo steg ger en gård i en sluttning.
- *Rättvist som terrängen.* Bruset och kullarna är speglade inom tjugo rutor från stugan och fria längre bort. En sjö som bara finns hos en gård drar ner marken lika mycket hos de andra. Testerna kräver att höjderna nära stugan är speglade, att lika stor del av gläntan är jämn där gården byggs och att lika stor del går att bygga på.
- *Bygglandet går alltid att jämna.* Inom tjugo rutor från stugan mjukar `MapHeights` upp varje glänta som lutar mer än ett hus tål, tills den går att bygga på. Kullen är kvar, bara dess brantaste sida blir flackare. Datorn lägger nio hus av tio inom sexton rutor och nästan inget längre bort än tjugo, så gården byggs på samma platser som på en platt karta. Det var skälet: en för brant kulle elva rutor från stugan på Grannarna flyttade datorns Lillstuga, folket kom senare, och datorn klarade sex tidiga räfsor i 78 procent av 256 matcher mot 86 på main. Nu är det 85. Det som är för brant att bygga på hör till landskapet längre ut: åsarna på Myrbäcken, Skogstjärnen och Hallonbacken. Grannarna och Slätten har ingen sådan mark. Ett test håller varje karta till det, och till att inget berg står inom sexton rutor från en stuga.
- *Myrbäcken* har fått ett riktigt pass: åsen i sydväst är två ryggar med en lucka emellan. Förut var passet stängt av en enda brantruta.
- *Kampanjen, Brödgården och Hemmanet* har småkullar de också.

**Vyn.** All kod i vyn räknar på marken som om kartan vore platt. `game/View/Lay.cs` är det enda stället där en punkt på marken blir en punkt i bild och tillbaka; `Relief` håller talen.

- Noderna i världens lager har sitt läge på marken och lyfts strax innan bilden ritas. Det som står still (träd, säd, stenar) ställs en gång. Den som ritar hela kartan själv frågar `Lay.Point` för varje punkt, och musen går tillbaka genom `Lay.Ground`. Det valdes framför att ge varje nod ett lyft läge, för då hade varje avstånd och varje fråga om vilken ruta något står på behövt räknas om.
- Marken är ett nät som följer hörnen, sex världspixlar per steg. Stigar, åkrar, strandlinjer och tomtgränser målas på det och böjer sig med det. Sädesrader och gärdsgårdens armar skjuvas efter lutningen.
- *Skuggan är en lavering med kant.* En mjuk toning efter lutningen gick inte att skilja från gräsets egna solfläckar. Nu är sidan som vetter mot ljuset och den som vetter bort två former med kant, som allt annat i målningen, och krönen bleks.
- *Ljuset kommer från sydväst*, snett framifrån vänster. Sidan mot betraktaren ligger då i ljus och baksidan i skugga, och husen, som är målade med ljuset från vänster, stämmer med marken. Riktning, färg och styrka sätts bara i `game/View/Sun.cs`: dygnets ljus och molnskuggorna (F15) ändrar värdena där.
- Minikartan och handbokens kartor har en svag skuggning efter höjderna.

**Mätt** mot main efter balansändringen i F7a (`dator 200 normal --minuter=120` på Grannarna, samma frön):

| | Main | F16 |
| --- | --- | --- |
| Torpet vann | 48 % | 48 % |
| Startplats 1 och 2 | 46 och 54 % | 42 och 58 % |
| Matchlängd | 64 minuter | 64 minuter |
| Avgjorda inom 45–75 minuter | 83 % | 80 % |
| Avgjorda vid snåret | 31,5 % | 37,5 % |
| Soldater vid minut 50, Torpet och Storgården | 17,4 och 16,9 | 18,9 och 16,6 |
| Hus vid minut 50, Torpet och Storgården | 44 och 44 | 44 och 44 |
| Hönstruppen syns | 78,5 % | 78,5 % |
| Datorn klarar sex räfsor minut 20 (256 matcher) | 86 % | 85 % |

Slumpen ensam ger ±7 procentenheter med 200 matcher. De andra kartorna (`startplatser alla 200`, main och F16):

| | Första startplatsen | Torpet vann | Matchlängd |
| --- | --- | --- | --- |
| Slätten | 52 och 45 % | 55,5 och 55 % | 62 och 64 minuter |
| Skogstjärnen | 45 och 46 % | 57 och 53 % | 66 och 66 minuter |
| Myrbäcken | 44 och 46 % | 49 och 46 % | 62 och 62 minuter |
| Hallonbacken, fyra gårdar | 28,9, 22,1, 16,2 och 16,2 % mot 24,5, 20,6, 18,6 och 21,6 % | 37,7 och 44,6 % | 87 och 88 minuter |

Main är här läget efter F7a (#83). Det som slogs ihop senare (lag och F29) ändrar inte en match mellan två datorer: 200 matcher på Grannarna ger samma utskrift rad för rad före och efter. Efter felsökningen (#73), som ändrar reglerna, är samma mätning på Grannarna 47 procent för Torpet, 64 minuter och 30 procent vid snåret på main, och 48,5 procent, 64 minuter och 36 procent med F16. Brödgården svarar ja, och alla tio uppdrag vinns av sina spelplaner med tre frön, 30 av 30.

**Det som mättes först och rättades.** Före bygglandet och regeln om marken från början var matcherna på Grannarna tre minuter kortare än på main, hönstruppen syntes i 31 procent mot 41, och ett golv i testet för lägrens egna enheter fick sänkas. Det testet är nu mains igen, orört.

**Kvar** när den här delen slogs ihop, och rättat i andra delen ovan: en sluttning i öppen äng var på nära håll bara en toning, husen stod på en avsats utan synlig slänt eller stödmur, och branten var målad som mossig häll. Fortfarande kvar: sågklingan och annat som hör till husets saker syns på tomten redan medan marken jämnas (det gäller bygget i stort, F14).

Bilder: `docs/stilprov/kullar-gard.jpg`, `kullar-aker.jpg`, `kullar-pass.jpg`, `kullar-tjarn.jpg`, `kullar-arme.jpg` och `kullar-brant.jpg`.

## 2026-12-24: Felsökningen (F24)

Hela rapporten står i `docs/granskning/felsokning.md`. Det som är beslut, först från den andra omgången efter snåret, stormningen och närstriden:

- **Det som räknas om i varje tick räknas om först i ticket.** Räkningen av gårdens utrustning (`_gear`) står inte i `Hash()`, och lästes av bärarna innan produktionen hade räknat om den. Nu räknas den före folket. Det som står utanför `Hash()` med skälet att det räknas om ska stå i `ScratchTests`, som fyller det med skräp mellan tickarna.
- **Vägen får sluta på ett hus eller en mur, men inte i vatten**, och inte i myr för den som kör. Vägsökningen tog emot vilket mål som helst som låg intill en öppen ruta, och då gick en soldat ut i sjön när gruppens samlingsplats hamnade där.
- **Den som står på en ruta där ett hus eller en mur har ställts ut får gå ut snett**, också mellan två stängda hörn. Annars stod den som blev inmurad kvar för alltid. Alla andra går snett bara mellan öppna hörn, som förut.
- **Speldatan vägrar fem tal till:** noll sekunder för att ta ett hus, pris på noll eller mindre i lanthandeln och Lillstugan, en fart som blir noll i heltal, och ammunition som ger noll skott.
- **Rådgivaren:** varningen om snåret räknar bara minuter som finns kvar; bara strider där vi är med tystar hungern; inkallade är de som är soldater och rekryter nu, utom dem som stod där när uppdraget började; gubben och djuren räknas inte som hungriga, och gränserna är andelar av fullt humör; lördagskaffet sägs inte i ett uppdrag utan lanthandel.
- **Gränssnittet:** under avgörandet syns bara kartan och berättaren; matchens minne lyssnar till uppdragets slut; fällverktyget visar grannens dolda fälla som en ledig ruta.
- **Speldatans kontrollsumma täcker hela speldatan**, och det prövas: `FingerprintCoverageTests` ändrar varje tal i datafilerna och i uppdragen. Det som är avstängt (`"off": true`) och enheternas utseende per läger hör inte dit.
- **Sparfilen och nätet:** en ögonblicksbild vars längd inte ryms i filen är en trasig bild, och då gäller reprisen. Inget steg efter två dygn i ett sträck tas emot i ett nätspel (`Lockstep.LastStep`). Nätreprisen har spelarens nummer i filnamnet, och märket om en pågående match tas bort innan menyn visas.
- **Inte ändrat, och lämnat vidare:** `SplitGroup` lägger den nya halvans samlingsplats utan att fråga om någon kan stå där, datorn murar igen en glugg utan att se efter om någon står i den, och `JarsMade` och `ThicketTicksLeft` kastar för en spelare som inte finns. De står i rapporten med fil och rad.

Efter sammanslagningen med balansen (main vid `be7242d`), när vakterna hade gått över måltiden, klockan och bärarnas stig:

- **Sixten bär en sak i taget.** Den som skickade honom vidare till grannens hus medan han bar hem något fick honom att ta en sak till, och den första var borta. Nu sitter han av tiden och går hem med det han har.
- **Rådgivaren säger inget till den som är ute**, varken i hörnet eller som ljud. Frågan ställs i `Advisor.Update`, inte av var och en som lyssnar.
- **Det som bärs in i ett hus i samma tick som huset tas, tas med resten.** Så var det redan, och varuräkningen godtar det nu.

Efter sammanslagningen med flerspelarläget (main vid `62ad80d`), när vakterna hade gått över lagen och lassen:

- **Bara den som var människa när matchen började får gården tillbaka av datorn.** `HumanReturns` stängde annars av en datorspelare som alltid hade varit dator. Spelaren minns hur den började (`Player.StartedAsHuman`). Det står inte i `Hash()`, för det ändras aldrig: det är `IsComputer` vid tick 0.
- **Snåret vi själva håller är vårt, också i ett lag.** Bevakaren sade annars att lagkamraten höll det.
- **Den som inte finns är ingens lagkamrat.** `AreEnemies` och `AreTeammates` svarar för vilket nummer som helst i stället för att kasta.
- **Inget steg efter två dygn tas emot i nätet**, inte heller i det nya protokollet, som hade en egen gräns på en halv miljard steg. Ett steg är ett tick där, så `Lockstep.LastStep` räknas i tick.
- **Nätreprisens filnamn med spelarens nummer utgår.** Flerspelarläget skriver en fil per match, och då behövs det inte.
- **Vakterna letar själva upp matcher med strid** (`LongMatchTests.MatchesWithFighting`). Vilka det är ändras med balansen och med kommandona, och två gånger samma dag föll proven på att de inskrivna matcherna hade blivit lugna.

`Replay.RulesVersion` är 24, ett steg över main. Brödgårdens repris är inspelad igen, och de två `GoldenHash` är oförändrade. Balansen är inte ändrad: 200 matcher dator mot dator på Grannarna ger Torpet 47 procent och 64 minuter i snitt på grenen, mot 48 procent och 64 minuter på main vid `be7242d`, och samma tal på båda sidor efter flerspelarläget (main vid `62ad80d`). Före balansen (main vid `8604479`) var det 58,5 mot 59 procent och 68 minuter i båda.

Från den första omgången (main vid `2c7f99a`):

- **Den som ger upp på väg hem från skogen har gjort sin vara.** Stocken, höet eller fisken som samlaren bär hem till stugan räknas som tillverkad (`Player.Produced`), så att uppdragens mål och dagboken räknar den. Förut fanns den i förrådet utan att någon hade gjort den.
- **Det som ligger på marken där ett hus ställs ut flyttas till dörren.** Under en mur får det ligga: den nås från sidan.
- **Sylten hör till pannkakorna hela måltiden**, inte bara när pannkakorna var det sista man åt.
- **En sparfil ska gå ihop innan den spelas upp.** `Replay.Read` vägrar en karta som inte är 1–128 rutor, platser utanför kartan, kommandon och kontrollsummor i fel ordning och ett slut som inte följer av dem. Sparfiler som spelet har skrivit läses som förut.
- **Listan över dem som ska bort töms sist i ticket.** Datorn rustar efter striden, och den som då gick upp i en katapult låg kvar i en lista som inte står i `Hash()`.
- **Gränssnittet:** en vald grupp släpper Sixten, rivfrågan gäller bara medan panelen är öppen, grus och fälla hör till sin flik, och fällan visas grön bara där kärnan tar emot den.
- **Inte ändrat, Arons att avgöra:** varan som bärs hem av den som ger upp är borta om stugan är full (453 varor i 20 långa matcher), stenen som ligger framme är borta när grusbeställningen tas tillbaka, och en planerad stig gör marken till spelarens för gott.

Efter den första omgången var `Replay.RulesVersion` 21.

## 2026-12-24: Balansen efter snåret, närstriden och lägrens starter (F7a)

### Varför den rubbades

Mätt på Grannarna, normal, frö 0–199, 200 matcher per rad, högst 120 minuter. Osäkerheten är ungefär ±3,5 procentenheter.

| | Torpet / Storgården | Vid snåret (Torpet där / med förråden) | 45–75 min | Snåret bytte ägare | Första stora anfallet |
| --- | --- | --- | --- | --- | --- |
| Före F9, med snåret | 52,5 / 47,5 | 43 % (62 / 46) | 75,5 % | 10,4 ggr | i 94 %, 21,9 soldater |
| Main | 59 / 41 | 73 % (61 / 54) | 70 % | 7,6 ggr | i 77 %, 26,8 soldater |
| Main, `--bara-bodarna` | 56 / 44 av dem som avgjordes | – | 74,5 % | – | i 100 %, 24,9 soldater |
| Main, `--snabb` | 62,5 / 37,5 | 65 % (60 / 67) | – | 7,9 ggr | i 78,5 %, 27,3 soldater |

- **Snåret avgör så ofta för att den som vinner en skärmytsling behåller nästan alla.** Fem räfsor mot fyra lämnar nu 4,5 kvar, före F9 3,0. Den som håller snåret blir därför sällan av med det, klockan går ostört, och var fjärde match tar slut innan någon har anfallit en gård.
- **Vakten kom fram i marschordning och slog inte först.** Fem mot fem med anfallsorder är nästan jämnt (58/42 för den som står där), men kommer de gående vinner den som står där 96 av 100. En man mer vinner alltid.
- **Torpet leder också med förråden och i snabbstart**, så det är inte bara snåret. Att Torpet har fem i vakten och Storgården fyra är en del av det.
- **Varslet var inte trasigt.** "Inget varsel: 98,5 %" var mätverktygets fel: det räknade skärmytslingar vid snåret och kaffedrängar på väg dit som ett anfall mot gården. Utkiken bortser från dem med flit. Med bara bodarna saknades varslet i 1,5 procent. Verktyget räknar nu bara slag på gården medan grannens armé är ute på anfall.
- **Grusgatan** fick ett hål där folk genade över gräset i ett hörn utan stig. Datorn lägger nu stigen först.

### Före och efter

Dator mot dator, högst 120 minuter, normal om inget annat står. Före är main med regelversion 22. Frön från 20000 om inget annat står, samma före och efter, och inga av dem har använts för att välja siffrorna. T/S är Torpet/Storgården i procent. Osäkerheten är ungefär ±3,5 procentenheter på 200 matcher, ±2,5 på 400 och ±1,8 på 800.

| | Matcher före / efter | T/S före | T/S efter | Vid snåret före → efter | 45–75 min före → efter |
| --- | --- | --- | --- | --- | --- |
| Grannarna | 400 / 800 | 57/43 | **45/55** | 72 → 35,5 % | 72 → 84,5 % |
| Slätten | 200 / 200 | 64/36 | **55/45** | 77 → 39,5 % | 81,5 → 82 % |
| Myrbäcken | 200 / 200 | 52/48 | **54,5/45,5** | 73 → 35,5 % | 84 → 89 % |
| Skogstjärnen (efter: frön från 40000) | 200 / 400 | 67/33 | **56/44** | 62 → 25 % | 75,5 → 71,5 % |
| Grannarna, snabbstart | 200 / 400 | 56,5/43,5 | **46/54** | 67,5 → 41 % | – |
| Slätten, snabbstart | – / 200 | – | **47/53** | – → 43 % | – |
| Myrbäcken, snabbstart | – / 200 | – | **58/42** | – → 45 % | – |
| Skogstjärnen, snabbstart (frön från 40000) | – / 200 | – | **59/41** | – → 33,5 % | – |
| Grannarna, `--bara-bodarna` (före: frö 0–199) | 200 / 200 | 56/44 | **54/45,5** | – | 74,5 → 91,5 % |
| Hallonbacken, fyra gårdar, 180 min | – / 204 | 28/72 | **49,5/50,5** | – → 42 % | – |

Raden för Hallonbacken före är den siffra steget började med, inte en egen mätning, och efteråt är fröna delvis de som `big_farm` valdes med.

| Grannarna | Före | Efter | Mål |
| --- | --- | --- | --- |
| Första anfallet kommer | i 82 %, minut 54 | i 93 %, minut 50 | – |
| Första anfallet med över 20 soldater | 97 % | 99 % (27 i snitt) | alla |
| Anfall utan varsel | 97 % (mätfel) | 1,4 % | – |
| Svår mot normal, 200 | svår 85,5 % | svår 89,5 % | klart |
| Normal mot lätt, 200 (frön från 40000) | – | normal 99 % | – |
| Svår mot svår, 200 | 61/39, 95 % vid snåret (100 matcher) | 47,5/52,5, 69 % vid snåret | – |
| Lätt mot lätt, 200, 180 min (frön från 40000) | – | 49,5/50,5, alltid en vinnare | alltid en vinnare |
| Sex räfsor minut 20 slår datorn, 128 | 100 % | 12 % | – |
| Tio räfsor minut 30 (rättat, stod 5 %: det gällde tolv minuters försprång, se delen överst) | 100 % | 53 % | – |
| Tolv räfsor minut 35 | 94 % | 27 % | – |

Kampanjens tio spelplaner vinner med tre frön var, 30 av 30, och Brödgården svarar ja.

**Det som inte nådde målet:**

- *Skogstjärnen* är 56/44 i stället för högst 55/45, och 71,5 procent slutar i tid i stället för 75. Två tidigare omgångar på 200 med samma karta gav 50,5 och 52,5 procent, och 78 i tid.
- *Snabbstarten på Myrbäcken och Skogstjärnen* är 58/42 och 59/41. Fyra försök med skogen en ruta närmare (200 matcher var) gav Torpet 56, 59, 54,5 och 60,5 procent, alltså ingen säker skillnad. På Grannarna och Slätten vinner Storgården lite oftare, så inget läger kan få mer utan att de två blir sämre. Det är kartan som skiljer, och jag har inte hittat vad.
- *Svår mot svår* avgörs i 69 procent vid snåret. Målet på 25–50 gällde normal.
- *Tolv räfsor vid minut 35* slår fortfarande en normal dator i var fjärde match.
- *Mätt mellan två datorer.* De har olika många bärare. En människa på Storgården har långsammare drängar än förut och får själv skaffa de två extra.

**Provat och bortvalt:** höns från första minuten på Torpet (ett järn i startförrådet flyttade Myrbäcken och Skogstjärnen lika mycket), högst tio höns, fler plommonträd och glesare skog på Skogstjärnen, gränsen 52 hus och högst sex extra bärare för `big_farm` (Torpet 35 procent på Hallonbacken), tio sekunder per portion och åtta platser vid bordet.

### Vad som ändrades

**Datorn försvarar sig med folk.** Ser den en färdig loge hos en granne bygger den sin egen före allt annat och beställer en trupp räfsor i logens kö: 4 på lätt, 8 på normal och 10 på svår (`squad` i `data/ai/dator.json`, `sim/Ai/GameState.ComputerAlarm.cs`). Förut stod den utan soldater till minut 40, och sex räfsor vid minut 20 vann matchen.

**Armén håller ihop.** Datorn delar den inte mellan anfallet och snåret, blåser inte av ett anfall medan det börjar, och möter fienden vid snåret i anfallsordning i stället för i marschordning.

**Snåret:** båda lägren har fem man i vakten (förut fem på Torpet och fyra på Storgården). När någon annan tar över snåret går klockan bakåt med halva farten i stället för 70 procent, så att det går att komma tillbaka till sitt.

**Enheterna i tid.** Varje läger bygger det som är dess eget före det andra: Storgården gäss, grisar och traktor, Torpet syfingerborgar till hönsen. Maskinhallen kom först för sent: traktorn var med i 41 procent av matcherna, och är det nu i 47. Första anfallet kommer med 21 man på normal (förut 24, men då kom det ofta aldrig).

**Drängen går 1,15 rutor per sekund igen**, som designdokumentet säger (förut 1,40). I gengäld har datorn på Storgården två bärare fler än på Torpet på normal, mot fyra färre förut. På lätt har Torpet två fler: med en fler vann Storgården 62 procent av 200 matcher, med två 52. En gård på Torpet med fler än 54 hus får en bärare till per hus, högst tolv (`big_farm`): vägarna är långa, och pysslingen går dem dubbelt så ofta som drängen.

**Kartorna.** Skog nära stugan gynnar Storgården. På Myrbäcken började den fyra rutor från dörren och på Skogstjärnen åtta, och där vann Torpet 38 och 61 procent. Nu börjar den sex rutor bort på alla kartor för två, och närmaste skrothög ligger 15–21 rutor bort (på Skogstjärnen låg den på nio, och hönsen behöver järn). Det är små flyttningar: en eller två rutor på Myrbäcken och Slätten, en ny dunge och en flyttad skrothög på Skogstjärnen.

**Kaffebrist** vaktas av elva i stället för femton vid mjölkpallen. Den nya spelaren vann alltid men tappade mer än hälften av sitt folk i 7 av 80 matcher, och nu i 2.

**En speglad karta är speglad.** Dörren sitter inte mitt på huset, så vid en strand kunde ett hus stå på ena sidan men inte på den andra. Datorn väljer nu bara platser där också den spegelvända dörren går att nå.

### Bärarna håller sig på stigen

En ruta utan stig, grus eller landsväg räknas som 8 dyrare när en bärare letar väg (`off_path` i `data/professions.json`; gräs kostar 8, stig 4). Hen går inte långsammare där för det. Gäller inte soldater och hantlangare.

- Det räckte inte: vart femte hus hos datorn saknade en hel stig hem. Stigen ritades över en äng, en åker eller en skrothög, där ingen stig får läggas, och hålet lagades aldrig. Datorn drar den nu runt, och lagar ett hus i taget.
- Bärarna är på stig eller väg 92–94 procent av tiden de går (förut 80–82). Ekonomin mättes med regeln på och av: lika många hus, soldater och varor inom slumpen.
- `sim.cli -- dator` skriver andelen i varje mätning.

### Klockan

En match börjar klockan sex på måndag morgon, ett uppdrag på sin veckodag och en rimlig timme (`weekday` och `hour` i uppdragets fil). Ett test räknar ut veckodagen ur uppdragets datum, så att de inte kan säga olika.

- **Mejeribilen kommer klockan åtta** i stället för sex. Annars kom den i samma sekund som matchen började, innan någon hade hunnit bära ut en kanna.
- **Den första söndagen** börjar efter 49 minuter (förut 51), så Storgården förlorar inget på det.
- **Prästen kommer** började egentligen på en söndag och hade en lanthandel som måste vara öppen. Det börjar nu torsdagen den 26 juni och slutar på söndagen efter högmässan, när prästen kommer. Lanthandeln är öppen i tjugo minuter, och uppdraget säger att den stänger.
- Berättarens rad om söndagen och kyrkklockorna kommer till högmässan klockan tio, inte vid midnatt.

### Måltiden

Att äta tar 15 sekunder per portion (`portion_seconds` i `data/food.json`), och kafferepet har sex platser (`seats` i `data/buildings.json`). En vanlig måltid är en eller två portioner, alltså 15–30 sekunder.

- Är det fullt väntar man, eller går till ett annat bord när det går fortare. Kafferepets rad säger hur många som väntar.
- De som sitter står inte i vägen för den som bär dit maten. Humöret sjunker inte under måltiden.
- En soldat som blir slagen reser sig genast. Får gruppen en order reser hen sig efter portionen, om hen inte är riktigt hungrig.
- Mätt på 24 matcher sitter två eller tre vid bordet i snitt från minut 40, med ett eller två kafferep och 80–100 personer. Någon väntar på en plats några procent av tiden, mest när armén ska äta. Tio sekunder och åtta platser provades först: då väntade ingen någonsin.
- Vyn låtsades förut att de satt i två sekunder. Nu sitter de på bänken och stolarna så länge de äter. Platserna bakom bordet är tomma, för dit skulle man få gå genom kaffepannan.
- Spelplanen för Kalla nätter utbildar en rekryt till. Den femte högaffeln stod annars utan man i tio minuter.

## Arons synpunkter 24 december 2026

Aron har gått igenom det som har visats för honom till och med den 23 december. Två saker ville han ha ändrade:

- *Klippet "villa"* (ett hus som byggs): "några stod och bankade med hammare medan andra väntade (på sitt material?) och såg ut att bli bankade av de andra byggarna". De som väntar står för nära dem som hamrar. Det blir steg F29. Jag läste först "vila" och trodde att det gällde småsakerna hos den som står stilla; Aron rättade det samma dag.
- *Buskarna:* "buskarna som studsar/plattas ihop ser rätt konstiga ut, kan man få dom att skingras eller på något sätt se lite bättre ut?" Det blir steg F30.

Det var det enda konkreta han hade att invända mot. Båda stegen är bara vy: reglerna rörs inte.

## 2026-12-24: Ingen blir hamrad på (F29)

Aron såg det på klippet av huset som byggs: några stod och bankade med hammare medan andra väntade, och de som väntade såg ut att bli bankade på. Bara vyn är ändrad; reglerna och `Replay.RulesVersion` är desamma. Före och efter: `docs/stilprov/bygget-fore-efter.mp4` och bildarken `bygget-*.jpg`.

**Vad som såg ut som slag på bygget:**

- *När virket var slut.* Då tillverkar hantlangarna plankor för hand vid förrådet (`GameState.HandWork`), hur många som helst på samma ruta. Vyn ställde dem två och två med hammaren mot varandra, mitt bland bärarna som väntade. Det är tydligast av allt, och troligen det Aron såg.
- *På tomten.* De två som bygger följde samma punkt längs väggen, den ena tätt bakom den andra. De gick mest fram och tillbaka, och när de väl slog hade den bakre den främre framför hammaren. På taket slog den ena under den andras fötter.
- *De som väntade* stod kvar vid dörren, där de andra arbetade.

**Så är det nu:**

- *Fasta platser.* Den ena bygger det som växer fram, den andra hjälper till från motsatt håll. Var och en står kvar ett par sekunder på varje plats, vänd mot huset. Finns ingen plats utom räckhåll för hammaren sågar den andra vid bocken eller hämtar virke (`BuildSite.Place`). Den som var där först behåller sin plats.
- *Den som slår håller inne* medan en annan byggare går förbi framför.
- *Den som väntar går åt sidan*, bredvid tomten, vänd mot bygget. Efter en stund lutar hen sig mot spaden, och varannan sätter sig till slut (`Crew.Wait`).
- *För hand vid förrådet* har var och en sin egen plats på gräset, på var sin sida om gången, med en bunt framför sig. De sågar brädor eller hugger sten.
- *Hantlangaren sågar med en bågsåg*, också vid bocken på bygget. Förut var det med spaden.
- *Grävarna syns.* På stora hus stod de förut bakom den nya marken de första sekunderna.

**Mätt.** `--hammare` i Vyprov räknar hur ofta någon står inom räckhåll framför den som slår, gräver eller sågar:

| | Före | Efter |
| --- | --- | --- |
| Virket ligger framme, 12 byggen | 28 % | 0 % |
| Virket bärs dit i omgångar, 12 byggen | 22 % | 0 % |
| Virket tar slut, 12 byggen | 79 % | 0 % |
| Vanlig match dator mot dator, minut 2 till 17, tre frön | 38–49 % | 0 % |

De tolv byggena är vedboden, köket och logen, på båda gårdarna, med det vanliga antalet hantlangare och med sex.

**Småsakerna hos den som står stilla.** Steget började där, eftersom synpunkten först lästes som klippet "vila". Några av dem såg verkligen ut som slag, så de rättningarna är kvar. I spelets vanliga avstånd är en dräng 50 bildpunkter hög och handen fyra: man ser att handen rör sig, åt vilket håll och hur fort, men inte vad den gör.

| Småsak | Vad man såg |
| --- | --- |
| Prata | Underarmen pumpade tre gånger mot den andre, som ofta stod med ryggen till |
| Prata med spade | Skaftet pekade 28 bildpunkter fram i midjehöjd, nästan fram till grannen |
| Nicka | Ett ryck i huvudet strax efter att den andre hade pumpat |
| Räfsan i backen (soldat) | Tre dunk på två sekunder |
| Vinka | 171 bildpunkter i sekunden och elva vändningar. Ett riktigt slag med räfsan går i 181 för en pyssling |
| Vända sig om | Den som bar spaden på axeln svepte skaftet förbi grannen |

- *Två som pratar vänder sig mot varandra först.* En berättar med en öppen hand vid magen, den andre lyssnar, och sedan byter de.
- *Den som håller ett verktyg eller ett vapen rör det inte.* Soldaten lutar sig mot räfsan.
- *Färre och lugnare:* 23 småsaker mot 35 i samma tio sekunder av samma klunga. Borta är att gnugga händerna, stampa, nicka, titta upp med handen för ögonen och dunka räfsan i backen.
- *Gränserna är mätta* i `art/people/vantark.py`: en hand går högst 95 bildpunkter i sekunden, når högst 24 fram och byter håll högst fyra gånger (vinkningen, som är ovanför mössan, får sju).

Före och efter står i `docs/stilprov/vantan-*.jpg` och `vantan-fore-efter.mp4`. Kafferasten och gruppen som väntar hemma på gården sitter med sina koppar, och där fanns inget att ändra. Rekryterna väntar inne i logen och eleverna i Lillstugan, så där syns ingen kö.

## 2026-12-24: Det som växer viker undan (F30)

Syftet är detsamma som förut: ingen som går eller slåss ska döljas av det som växer framför. Bara sättet är nytt, och bara vyn är ändrad.

**Vad som såg konstigt ut** (filmat i inzoomning 1 till 2,6):

- Busken trycktes ihop till en platt kaka på marken, medan skuggan under den låg kvar i full storlek.
- Säden försvann en hel ruta i taget, så att det blev bruna rektanglar i åkern.
- Av två buskar bredvid varandra kunde den ena bli tusch och den andra platt.
- Lutningen bytte håll tvärt när den som gick passerade mitten (läst ur koden, inte sett på filmen).

**Fyra sätt provades på film** (`docs/stilprov/f30-satten.jpg`):

- *a. Busken delar sig på mitten.* Halvorna blir tårtbitar med raka snitt, och i säden syns snittet på långt håll.
- *b. Hela busken lutar undan.* Bladen töjs som gummi, och en bred buske döljer ändå den som står bakom.
- *c. Färgen bleknar till tusch.* Lugnast av alla, men folk ser ut att stå framför busken i stället för i den. Granarna behåller det sättet: de är för höga för att vika undan.
- *d. Varje reva för sig, och säden i en fåra.* Valt. Det enda som ser ut som något som växer.

**Så blev det.**

- *Hallonsnåret* ritas som sina egna revor när någon tränger sig igenom. Varje reva böjs åt sitt håll, de närmaste mest. Revorna kommer ur samma teckning som busken i arket (`art/terrain/revor.py`), så ingenting byts synligt när det börjar. Får en reva inte plats viks den ner, och då göms bären under bladen.
- *Mogen säd* läggs ner åt det håll man går och reser sig sakta efteråt, så att fåran syns en stund med strå på marken. Under den mogna säden ligger nu stubb i stället för bar jord.
- *Blast och brodd* når bara till knäna och sjunker därför bara lite. När de trycktes lika långt ner som säden blev blommorna utsmetade streck.
- *Ingenting studsar.* Rörelsen går fram till sitt läge och stannar. Växten följer inte små rörelser i ett slag och väntar en tredjedels sekund innan den reser sig, så att den står still medan någon slåss i den.

**Vad det kostar.** Tjugo räfsor i snåret, utan grafikkort (allt ritas av processorn), i optimerat bygge:

| Bilder per sekund | Före | Efter |
| --- | --- | --- |
| Snåret i 1280×720, två mätningar | 8 och 8 | 7 och 8 |
| Snåret i 320×180, tre mätningar | 52, 56, 60 | 47, 51, 51 |
| Säden i 320×180, tre mätningar | 68, 69, 72 | 48, 50, 58 |

I den lilla bilden är det spelets eget arbete och ritanropen som syns, och där är det nya dyrare. Det mesta är ritanropen: varje buske och rad som viker undan ritas för sig, för att folk ska kunna stå mellan dem (122 ritanrop i stället för 81 i snåret, 140 i stället för 53 i säden). C#-koden tar ungefär en millisekund per bildruta. Ett riktigt grafikkort är inte mätt.

I vanligt spel märks det inte. Efter en timme med fyra gårdar (`tools/matspelet.py timme`, tre varv, mot main) är ritanropen desamma:

| Inzoomning | Ritanrop före / efter | Spelets eget arbete per bildruta före / efter |
| --- | --- | --- |
| 1,7 | 180 / 180 | 3,0 / 3,0 ms |
| 1,0 | 204 / 204 | 2,4 / 2,5 ms |
| 0,2 | 1 622 / 1 624 | 3,2 / 3,4 ms |

## 2026-12-23: Flera spelare på riktigt (F20)

Målet är fyra kompisar på fyra olika uppkopplingar en kväll. **Ingen människa har spelat en match mot en annan än.** Allt nedan är prövat i minnet, mellan processer på samma maskin och över ett låtsat internet på samma maskin. Ingenting är prövat mellan två riktiga hem.

**Försprånget.** Ett steg är nu ett tick, och tiden från klick till handling följer nätet i stället för att vara fast.

- Värden mäter hur sent listorna kommer och väljer ett försprång för alla, 30–1000 ms. Det växer genast och krymper långsamt, så att det inte hoppar.
- Varje lista skickas en gång säkert och sex gånger fort. Ett tappat paket märks därför inte.
- Uppmätt i minnet: 85 ms försprång och 137 ms i snitt från klick till handling på ett bra nät (förut 300–500), omkring 510 ms med 100–300 ms åt vart håll och 3 procent förluster.
- *Det syns och hörs genast att en order är hörd:* klicket låter, gruppens vimpel nickar och målet får sin markör innan något har skickats. Det ligger i vyn och rör inte simuleringen.

**När någon försvinner.**

- Matchen väntar 30 sekunder. De tre första säger spelet ingenting mer än en rad, för det mesta går över. Sedan kommer en nedräkning, och vem som helst kan ge en minut till eller låta datorn ta över genast.
- *Den som kommer tillbaka får alltid sin gård åter*, också efter att datorn har tagit över (`HumanReturns`). Matchen räknas om från början hos den som varit borta, medan de andra spelar vidare.
- *Försvinner värden* blir en av de andra värd. Når ingen någon annan frågar spelet innan datorn får de andras gårdar. Annars skulle ett dåligt nät ge fyra olika fortsättningar av samma kväll.
- *Vem som helst får pausa och sätta igång*, och alla ser vem. Mellan kompisar behövs ingen regel mot den som pausar för ofta.

**Anslutningen över internet.**

- *Inbjudan* är en rad att klistra in i chatten. I den ligger alla värdens adresser (utifrån, privat nät, hemma), och gästen provar alla på en gång. Den som sitter i samma hem kan därför använda samma rad.
- *Routern får frågan om att öppna porten* med UPnP. Porten lånas i en timme, förnyas, och stängs när värden slutar.
- *Går det inte säger spelet varför*: routern svarade inte, den sa nej, eller det sitter en router till hos leverantören. Då är ett privat nät (Tailscale, ZeroTier) den väg som fungerar, och guiden beskriver den steg för steg. Spelet installerar eller kräver inget sådant.
- *Hålslagning utan server är inte med.* Provat: det fungerar bara när bägge routrarna behåller portnumret, och inte alls när värdens router byter det eller sitter bakom leverantörens. Bägge måste dessutom veta sin adress utifrån, och den vet ingen utan att fråga en tjänst. Vi vill inte ha en server, så det blev inte värt det.

**Lag.** Två lag, som lobbyn delar upp. Lagkamrater slåss inte, kan titta i varandras hus, vinner tillsammans och kan skicka varor (högst 25 åt gången, framme efter en halv minut).

- *Den vars gård har fallit vinner ändå* om laget gör det.
- *Laget håller snåret ihop:* de räknas som en vid snåret, och sylten räknas ihop.
- `sim/` är rörd för att lagen kräver det. En match utan lag spelas precis som förut, reprisen och kontrollsummorna i testerna var desamma före och efter, så lagen höjde inte regelversionen. Protokollet är 6 och reprisformatet 7. Äldre sparfiler går att läsa.

**Lobbyn och matchen.**

- *Blir ni fler än kartan rymmer byter lobbyn själv karta*, till nästa med plats. Förut fick den tredje kompisen nej för att förvalet är en karta för två.
- *Datorspelare fyller tomma platser*, och kan vara med i ett lag.
- *Peka på kartan* (E): spelet väljer själv om det är "anfall här", "hjälp här" eller "titta här", efter vems mark det är. Det ska gå fortare än att skriva det.
- *Spelarnas lista uppe till höger* säger vem som är vem, vem som har dåligt nät, och visar snårets klocka. Mätaren för två gårdar visas bara i matcher mot datorn.
- *Efter matchen* går hela gruppen tillbaka till samma lobby med Spela igen.

**Repriser.** Varje avgjord match läggs under Repriser i menyn, och en match mot andra också om den avbryts eller spelet kraschar. De 30 senaste ligger kvar. En match på 51 minuter mellan fyra datorspelare blev 8 kB.

- *Att hoppa framåt är att räkna vidare, och bakåt att räkna från en ögonblicksbild.* En bild sparas i minnet var femte minut i matchen (samma bilder som i en sparfil). Uppmätt på fyra lagmatcher om 52 minuter med fyra gårdar: högst 2 sekunder bakåt, mot 13–17 när allt räknades om. En bild tar runt 10 ms och 1,2 MB.
- *Byta ögon* visar den spelarens förråd, folk och besked. Kartan är densamma, för spelet har ingen dimma.

## 2026-12-24: Det gömda (F12)

Ett tjugotal små saker belönar den som klickar, väntar och tittar. Vilka de är och hur de hittas står i `docs/gomt.md`, med en varning överst, och bilderna heter `docs/stilprov/gomt-*`. Ändringsloggen säger bara att det finns något.

**Bara vy och ljud.** Inget av det finns i reglerna, kontrollsumman, reprisen eller nätspelet. Matchens frö bestämmer vad som händer och när, så samma match har samma saker gömda, men mot andra får var och en sina egna. Ett klick på något gömt gör också det som klicket annars skulle ha gjort.

**Får aldrig vara i vägen.**

- *Ingen skylt för den som bygger nära.* Radion sade en rad var elfte sekund så länge man var inzoomad på sin egen stuga. Nu växer pausen för den som sitter kvar, upp till fyrtiofem sekunder.
- *Aldrig bakom papper.* Det som kommer fram i bilden väljer en plats där topplisten, ställningen och rådgivarens bubbla inte ligger över (`Secrets.InTheClear`).
- *Tröttnar gör man på riktigt.* Den som har klickat bort Sixten eller Major får klara sig utan honom en dryg minut, också när rådgivaren varnar för något. Bara riktig fara går före.
- *De gamla tomtarna* är figurerna som spelet hade innan de ritades om (F10), med bollnäsa och toppluva. De kommer på julafton, ställer ner gröten och går hem. Resten av året är de borta, som bestämt.

**Radion står i fönstret** på det egna huset, vilken gård man än spelar, också för den som inte lyssnar. Det som bara finns som text är ingen upptäckt.

**Årets dagar följer datorns klocka**, inte spelets. Kriget pågår i juli, men den som spelar på julafton är den som ska få besök. Matcher som startas från kommandoraden har alltid en vanlig måndag: annars hade handbokens bilder och trailern fått tomtar när de togs om i dag.

**Natten är förberedd men inte byggd.** Det som ska lysa har ett sken som är osynligt tills någon säger att det är mörkt. Vad F15 behöver göra står under På natten i `docs/gomt.md`.

## 2026-12-24: Styrningen flyttar till molnet

Arons dator kraschade natten mot den 24 december medan han var bortrest. Sessionen som styrde gick på den datorn, liksom tre agenter (påskäggen, ljudet för det nya och det femte speltestet). Sju molnsessioner hade stannat på användningstaket kvällen före och blev aldrig väckta.

- En molnsession styr nu, med samma uppdrag och samma regler som förut. Reglerna står i `docs/styrning.md`, så att de inte ligger i en enda session igen.
- Alla sessioner arbetar i molnet, på Linux. Därför kör flödet Tester på GitHub Windows igen, tillsammans med macOS och Linux: ingen kör längre testerna på en Windows-dator före en sammanslagning, och kontrollsummorna ska stämma där också.
- Det som låg opushat på datorn räknas som borta tills datorn är igång. Påskäggen fortsätter från det som är pushat (`claude/f12-paskagg`). Ljudet för det nya och det femte speltestet börjar om när en plats blir ledig.
- Pulsen går en gång i timmen i stället för var femtonde minut. En molnsession kan inte läsa av användningen, så taket märks på att sessionerna stannar.

## 2026-12-23: Prestanda och laddtider (F19), första delen

Mål: spelet ska ladda fort och aldrig hacka på en vanlig bärbar dator som är några år gammal. Reglerna är orörda: de två GoldenHash är desamma som på main, och `sim.cli prestanda summor` ger samma kontrollsummor som main i 20 matcher och uppdrag.

Före är main (vyn mot `0702a28`, resten mot `8604479`; `sim/` skiljer inte i det som mäts), efter är grenen, mätt med samma verktyg på samma dator (Linux, fyra kärnor, inget grafikkort). Tiderna i ett tick och i striden är mikrosekunder; ett tick får ta högst 100 000. En bildruta är spelets eget arbete, utan grafikkortets; i 60 bilder per sekund får allt tillsammans ta 16,7 ms.

| | Före | Efter |
| --- | --- | --- |
| Ladda en match på `hallonbacken` i ett nystartat program, 30 / 60 / 120 minuter | 1 971 / 8 883 / 32 638 ms | 68 / 66 / 72 ms |
| Samma match sparad av en annan version av spelet (reprisen spelas) | samma som ovan | 934 / 4 671 / 15 446 ms |
| Matchen står still när den sparas | 0,1–0,3 ms | 7 / 9 / 9 ms |
| Sparfilens storlek | 7 / 9 / 13 kB | 40 / 64 / 78 kB |
| Tick med fyra gårdar, medel per halvtimme i två timmar | 87, 295, 459, 558 | 37, 193, 259, 305 |
| Sista halvtimmen: 99 % / sämsta | 3 760 / 32 570 | 1 095 / 7 200 |
| Strid 60 mot 60, första minuten: medel / 99 % / sämsta | 106–148 / 642–802 / 2 088–2 448 | 92–93 / 391–419 / 1 162–1 267 |
| En bildruta i en ny match, inzoomning 0,7: medel / 99 % / sämsta | 4,1 / 26,1 / 28,0 ms | 2,0 / 6,6 / 8,0 ms |
| Efter en timme med fyra gårdar, nära (1,7) | 4,6 / 22,2 / 25,3 ms | 2,4 / 8,1 / 8,7 ms |
| Efter en timme, normalt (1,0) | 4,6 / 21,8 / 30,4 ms | 2,5 / 9,1 / 13,9 ms |
| Efter en timme, helt utzoomat (0,2) | 5,0 / 21,9 / 25,2 ms | 3,3 / 9,5 / 13,0 ms |
| Ritanrop efter en timme, inzoomning 1,7 / 1,0 / 0,2 | 1 101 / 1 122 / 3 151 | 177 / 203 / 1 620 |

- **Sparfilen är reprisen och en ögonblicksbild** (`sim/Replay/Snapshot.cs`, `game/Net/SaveFile.cs`). Bilden gäller bara samma bygge av spelet. I ett annat bygge spelas reprisen, precis som förut, så en gammal sparfil slutar aldrig att fungera av att bilden inte går att läsa. Nätmatcher sparar bara reprisen.
- **Det kostar att spara:** matchen står still medan den skrivs av, 9 ms efter en timme med fyra gårdar. Det är en halv bildruta var femte minut. Packningen och skrivningen till disken görs på en egen tråd, också när spelet sparar av sig självt.
- **Det som växer i en lång match** är folket, husen och de tomma grupperna: 472 grupper efter två timmar, varav 25 lever. De tomma räknas inte längre med i marschen. Resten av tillväxten är att gårdarna är större, och den planar ut.
- **Sökvägarna** använder fack per kostnad i stället för en hög. Spejarens omväg räknas med två genomgångar av kartan i stället för med femtio sökvägar.
- **Striden** nollställer bara de rutor där någon har stått, och datorn räknar inte ut en väg när svaret redan är givet.
- **Det som står på marken ritas i bitar** (`game/View/Standing.cs`), så att ett träd som växer inte kostar en hel bildruta.
- **Granarnas ton skickas med i ritkommandot** (`game/View/TintedSprite.cs`). Motorn ritar grannar ur samma ark i ett svep, men inte när deras `Modulate` skiljer sig. Den som lägger till många bilder med egen ton gör likadant.
- **Minikartan ritas i ett svep per lager** (`game/Ui/InkBatch.cs`). Den stod för 923 av de 1 083 ritanropen vid normal inzoomning.
- **Personerna i vyn minns sin plats själva**, och den som är långt utanför bilden är gömd i motorn. En fråga till motorn kostar mycket mer än ett fält.
- Ett nytt fält i tillståndet följer med i bilden av sig självt. `SaveFileTests` sparar mitt i en stormning, i närstriden och vid snåret, laddar, och jämför `Hash()` i varje tick i 100 tick.

Resten står under andra delen, den 24 december.

## 2026-12-23: Trailern (F22)

Manusen, bruksanvisningen och utkastet ligger i `docs/trailer/`. Filmen är ett skript: `python tools/trailer.py` spelar in den om när spelet har blivit snyggare.

- *Huvudfilmen är idyllen som glider över i mobilisering* (85 sekunder), inte det rena reportaget. Den visar gården växa, som är det en van KaM-spelare vill se, och vändningen gör skämtet starkare. Reportagets titelkort och ton följde med. Den korta (30 sekunder) är nedklippt till vändningen.
- *Toppen är kaffet, inte slaget.* Musiken tystnar tvärt, klockan slår och två arméer sätter sig.
- *Musiken bär klippningen.* Klippens längd räknas i taktslag, så varje hårt klipp sitter på ett slag. Huvudfilmen går från gånglåten på ensamt dragspel till samma låt som marsch, i moll, tystnad, visan på nyckelharpa och gånglåten med hela kapellet. Den korta har schottisen.
- *Tagningarna söker upp sitt motiv* i stället för att stå på en ruta: "smedjan när någon arbetar där", "logen medan den byggs". Då överlever de att regler och byggordningar ändras.
- *Mönstringen, slaget och kafferasten är uppställda* (`game/Scenes/Stridsprov.Film.cs`), men det som händer sedan är spelets egna regler. Soldater med en fiende inom sex rutor sätter sig inte på rasten, så leden i filmen stannar sju rutor isär.
- *Inget gränssnitt i bild.* Det säljer ingen på 85 sekunder.
- *Den 14 juli står utan veckodag.* Designdokumentet säger tisdag, men 1958 var det en måndag.
- *Skyltarna* är husens papper och satta med Alegreya som berättaren, och namnet är huvudmenyns skylt. De ritas av `art/film/skyltar.py`.
- *Tvisten och krigsförklaringen är hämtade ur kampanjens bilderbok:* bilden av Algot och Holger på var sin sida om snåret, och tidningens förstasida. Det är enda gången figurerna syns stort, och de är spelets egna bilder.
- *Bygget spolas* sexton gånger så fort (`--hastighet`), så att väderkvarnen reser sig från pinnar till vingar på åtta taktslag.
- *Adressen* på slutskylten står öppen (`(adressen kommer här)`) tills Aron har bestämt var filmen ska peka.

## 2026-12-23: Gränssnittets finish (F25)

Punkterna 5, 6 och 8 i `docs/granskning/toppklass.md`, och det i rapportens tabeller som är gränssnittets. Bara vyn och texterna; reglerna och `Replay.RulesVersion` är desamma. Före och efter står i `docs/stilprov/finish-*.jpg`.

**Typsnitten** ligger i `game/Ui/typsnitt/` med sina licenser och sätts på ett ställe, temat i `game/Ui/Style.cs`. Ingen annan kod väljer typsnitt; den säger vilken sorts text det är (`Style.Head`, `Story`, `Report`, `Hand`). Kampanjens bok och tidning (F18) sätts av `Typeface`, som hämtar sina typsnitt ur samma tema.

| Typsnitt | Används till |
| --- | --- |
| Alegreya | Rubriker, berättaren, uppdragens texter, slutscenen och rådgivarens bubbla |
| Alegreya Sans | Allt kort: raden överst, flikarna, husens sidor, knapparna och rutorna vid musen. Siffrorna är lika breda, så de står i kolumn |
| Courier Prime | Rapporterna från fronten |
| Caveat | Det som är skrivet för hand: dagboken, lapparna på kartbordet, brev och Sixtens underskrift |

- *Dagboken är i Caveat* och inte i Alegreya som det var tänkt: den är skriven för hand av en katt, på linjerat papper.
- *Bubblan är i Alegreya* och inte i Caveat: råden läses i farten.

**Skärpan.** Ramar, knappar och mätare ritas i fyra gånger storleken och räknas om till skärmens punkter, som ikonerna redan gjorde. Därför är de skarpa också i 2560 × 1440 och med `--storlek=130`.

**Folk går att klicka på.** Sidan säger namn och yrke, vad hen gör och är på väg, vad hen bär, humör, när hen blir hungrig, och var hen bor eller arbetar. En knapp låter kameran följa med. Den som klickar på en soldat får gruppens sida med soldaten på en egen rad. Grannens folk har namn och yrke, men säger inte vad de gör. Namnen står i `data/namn.json` och räknas ur personens nummer i vyn, så de är inte med i tillståndet. Kaffepigan heter som en kvinna så länge hon bär brickan.

**Byggfliken** har sex grupper med rubrik: Grunden, Mat och foder, Djur, Hantverk, Armé och Försvar. Det rapporten föreslog (en rubrik per rad) tog för mycket plats. Överst står bräderna och stenen som inte är lovade till något bygge, och hus de inte räcker till är bleka. De går att ställa ut ändå, för bygget väntar. Namn och pris står vid musen, och rutan säger vad som fattas.

**Rådgivarens bubbla** går åt sidan när den skulle täcka huset den handlar om.

**Resten av rapportens punkter om gränssnittet:**

- Husens sidor visar receptet med tid. Logen visar alltid *har/behöver*. Handelns knappar visar bytet, till exempel *2 ved → 1 kaffe*.
- Sidorna krymper inte längre. Den som är för lång rullar.
- Förrådet börjar med det som finns på gården. Resten står litet under *Inte på gården än*.
- Grannens hus har en bild och en rad i Sixtens eller Majors röst (`data/grannens_hus.json`).
- Muspekaren är en hand, en spade när man bygger, en kofot när man river och en räfsa när ett klick anfaller.
- *Paus* står på en lapp under raden överst.
- Inställningarna har fått kartans fart, rullning mot kanten och textens storlek. Det sista gäller berättaren, rådgivaren och förklaringarna.
- Sparlistan har en bild av gården (`<sparfilen>.jpg` bredvid), också för det som sparas av sig självt.
- Fortsätt syns först när det finns något att fortsätta, och fröet ligger bakom *Mer*. Kartan i Nytt spel har små hus och orden *du* och *snåret*.
- Mellan meny och gård vänds en sida på en halv sekund.
- Uppdrag 7 visar snåret i två sekunder innan kameran går hem. Matchen står stilla så länge, och ett klick hoppar över det. Det gäller varje uppdrag där en plats utanför bilden ska hållas.
- Gårdsboken (F21) hämtar sina typsnitt ur temat. Med stort gränssnitt har den sex bilder i rad i stället för åtta, så att kedjorna får plats.
- Arméflikens kommandon står sex i bredd och är lite mindre när gränssnittet är 115 procent eller större, så att listan över grupperna får plats. Listan rullar till den grupp man väljer.
- Rödpennans ring visar vilken knapp man står på med tangentbordet i menyerna.
- Ett blad som är högre än fönstret ritas mindre, så att knapparna längst ner alltid syns.

**Inte här**, för att andra steg har det: det automatiska sparandet och startbilden (F23), paus mot andra (F20), rött och grönt på marken, skyltar på hus som står stilla (husens rörelser), epilogen (kampanjen) och klockan (F28).

## 2026-12-23: Snåret, kritan, kartorna och husens varianter (F14, andra delen)

**Det som växer döljer ingen.** Hallonbuskar, säd och högt gräs trycks ner framför den som går eller slåss bakom dem, precis så mycket att hen syns från knäna, och reser sig på en dryg sekund. Ett träd går inte att trycka ner. Av det blir bara tuschen kvar, som en bild ingen har hunnit måla. Reglerna är desamma.

**Varje karta har sitt eget småkrafs.** Stenar, blommor, vagnar och markens fläckar räknas nu ur kartans id och matchens frö tillsammans med rutan. Samma match ser likadan ut på alla datorer, men en ny match på samma karta får nya blommor.

**Hjälpen på marken är krita, pinnar och snöre** i stället för genomskinliga fyrkanter. En planerad stig är ett snöre mellan pinnar, en planerad grusväg streckad krita längs kanterna, och ett hus som ska ställas ut får sin tomt kritad. Där det inte går står ett rött kryss, så att den som inte ser skillnad på rött och grönt också förstår.

**Husen har två eller tre utseenden** ur samma källa och med samma mått. Vilket ett hus får följer ordningen det byggdes i på gården, inte platsen som granskningen föreslog: då står aldrig två likadana kojor i rad, och huset ser ändå likadant ut hela matchen. Bilderna av husen växte från 40 till 62 megabyte. Vill vi ha tillbaka dem är `looks` stället.

**Hantlangaren målar med pensel,** och stegen står kvar tills alla är nere.

**Gässen i gåshagen är gårdens egna.** På Torpet är de grå och bruna lantgäss, samma fåglar som Mårtensgässen men utan halsduk, och på Storgården vita med sidenband.

## 2026-12-23: Handboken och Gårdsboken (F21)

Aron frågade om det fanns någon manual. Nu finns två, med samma innehåll: **handboken**, ett häfte på 32 sidor i A5 (`docs/handbok/hallonkriget-handbok.pdf`, och samma sak som en enda html-fil), och **Gårdsboken** inne i spelet.

**Ett innehåll, en källa.** Texterna står i `data/handboken.json` och läses av `sim/Handbook`. Var varorna kommer ifrån, vart de går och hur hela kedjan ser ut räknas ur recepten, så det går inte att rita en kedja som inte stämmer. Ett tal ur spelet får inte skrivas för hand i en text: där står vägen till talet, `{units.rafsbrigaden.attack}`, och ett test faller på den siffra eller det räkneord som är skrivet rakt ut. Ett hus utan text faller också.

**Häftet** byggs med `python tools/handbok.py`, som en webbsida som Chrome trycker till pdf. Satt för hand i ett layoutprogram hade siffrorna glidit ifrån spelet samma vecka. Tonen är en instruktionsbok från 1958, skriven med fullt allvar.

- *Häftet checkas in.* Då kan Aron skicka det utan att bygga något, och utgåvan har det med. Priset är 14 MB per gång det ändras, så bygg om det när ett steg har landat, inte vid varje ändring.
- *En stämpel* i filen säger vilken data det byggdes av. Är den gammal säger `--kontrollera`, testerna och exporten till, men inget stoppas: en balansändring ska inte kräva att den som gör den har Chrome.
- *Ett test* läser det färdiga häftet och jämför varje tal i tabellerna och varje pil i kedjorna med JSON-filerna, utan att gå genom samma kod som byggde det.
- *Kampanjen* beskrivs utan att slutet avslöjas.

**Gårdsboken** är ett blad bredvid panelen, med fem flikar: Hus, Varor, Folk, Armé och Råd. Bilderna till vänster, sidan till höger. Allt som har en egen sida är en knapp, så att mjölet går att följa från bagarstugan till åkern och tillbaka.

| Så öppnas den | |
| --- | --- |
| B | på sidan om det musen pekar på: ett hus, en person eller en vara på marken, eller en bild i panelen. Annars där man var sist |
| Skift och klick på ett hus i byggfliken | på husets sida |
| Boken i topplisten, Gårdsboken i menyn och i huvudmenyn | där man var sist |

- *Spelet står still* medan boken är uppe, som för menyn. I en match mot andra går det vidare.
- *Topplisten och rådgivaren går undan* medan man läser. De låg annars halvt bakom bladet.
- *Båda gårdarnas hus och enheter* finns i boken, också det man själv inte kan bygga: den som blir anfallen av en traktor ska kunna slå upp vad den tål. Recepten är den egna gårdens, och det båda har visas med båda gårdarnas utseende (F47). Häftet visar båda, och vilka de är står på sidan Två gårdar (`story` i `units.json`).
- *Hela kedjan* står på varans sida och på husets om det gör högst två saker. Smedjan hade annars fått fyra under varandra.
- *Ingen sökruta och inget bokmärke.* Alla 39 husen syns på en gång, och B hittar det man undrar över.

**Typsnitten** är desamma som i resten av gränssnittet (F25): Alegreya till det som berättas och till rubrikerna, Alegreya Sans till korta texter, tabeller och tal, Courier Prime till bildtexterna i häftet och Caveat till Sixtens råd. Spelets filer ligger i `game/Ui/typsnitt`, och Gårdsboken hämtar sina ur temat i `Style.cs`, genom `BookText.cs`. Häftet har mindre filer med bara de tecken det behöver, i `art/handbok/typsnitt`.

**Handboken i paketen.** Windows och Linux får `Handboken.pdf` bredvid programmet. På Mac får det inte plats i ett signerat program på ett sätt som någon hittar, så där ligger den bredvid i utgåvan.

**När reglerna ändras.** Siffror, kostnader och kedjor följer med av sig själva. Det som är skrivet i ord gör det inte: striden (`avsnitt` striden, armen och forsvaret), hur kriget tar slut (regler), de första minuterna (`steg`), Två gårdar, Kartorna och Spela tillsammans. Den som ändrar de reglerna läser de avsnitten. Bilderna ur spelet tas om med `python tools/handbok.py --bilder`.

## 2026-12-23: Kampanjen som berättelse (F18)

Kampanjen är en bilderbok mellan uppdragen: en bild före, uppdraget, en bild efter, bygdens tidning, och tillbaka till kartbordet. Efter det tionde kommer tre sidor till och eftertexterna. Uppdragens mål, siffror, terräng och frön är orörda; det som har flyttats är husen på Torpet, se nedan.

**Bågen** hänger på ett brev. Holger skriver den 18 juni *"Algot. Vi har sill över till midsommar. Det finns stolar. Holger."* och får det aldrig ur handen. Kuvertet syns i bilderna hela sommaren, utan att texten säger det.

| Del | Uppdrag | Vad som händer mellan gubbarna |
| --- | --- | --- |
| Början | 1–4, 20 juni–12 juli | Holger har dukat för två, letar ärenden, och köper verktyg i stället för att fråga |
| Kriget | 5–8, 14 juli–17 augusti | Major biter Sixten i svansen, utan order. Båda går längre än de tänkt, och till slut rider suggorna ner det de slåss om |
| Vändpunkten | 9, 29 augusti | Hönsen tar mjölkpallen, och på den ligger brevet |
| Slutet | 10, 6 september | Kriget är för sent att ställa in, så Algot packar termosen |

- *Algot var Holgers lärare.* Det står i designdokumentet att Algot har varit småskollärare; resten är nytt, och det sägs bara i förbifarten, av systern Elsa.
- *Major skäms över bettet*, Sixten sparar allt han läser, och ingen av dem säger något till husbonden. Därför är det de två som ser snåret flytta sig i sista bilden.
- *Bygden har egna röster:* prosten (inte prästen, för han heter så i texterna sedan förut), Elsa i Norrköping, handlaren och Evert Blom med mejeribilen.
- *En text är högst omkring 60 ord*, och det prövas av testerna. Uppgiften står för sig på kartbordets blad (`task`), så att berättelsen (`before`) slipper förklara vad man ska göra.

**Torpet står inte längre på hyllor** (punkt 3 i `docs/granskning/toppklass.md`). Gården är densamma i alla tio uppdragen och växer, så den är ritad en gång: en gårdsplan nedanför trappan med bod, brunn och kafferep omkring, hönshuset bakom stugan, veden och sågen mot skogen, hantverkarna i söder och åkrarna utåt. Stigarna svänger. De får ha flera punkter och gå snett i uppdragets fil (`paths`).

- *Storgården behåller sina raka rader.* Holger har räta gångar och Algot slingriga.
- *Spelplanerna vinner alla tio med tre frön*, på ungefär samma tid som förut. Det första uppdraget tar 7,8 minuter i stället för 6,5, för det är lite längre att gå.
- *Den som har sparat mitt i ett uppdrag* får börja om det uppdraget, för husen står på andra platser. Vilka uppdrag som är klarade påverkas inte.

**Tidningen** heter *Tre Socknars Allehanda* och kommer ut måndag, onsdag och fredag. Notisen, insändaren och vädret är skrivna för varje nummer; de två sista av fyra småannonser byts efter hur det gick: tiden, hur många som gick hem på var sida, hus som togs och förlorades. Den påstår aldrig något som inte har hänt, och det prövas.

- *Resultatet sparas i en egen fil*, `user://tidningen.json`. `kampanj.json` har samma format som förut, så den som är mitt i kampanjen fortsätter där. För uppdrag som klarades innan tidningen fanns trycks bara numrets egna annonser.
- *Texterna räknas inte i uppdragets kontrollsumma*, inte de nya fälten heller.

**Kartbordet:** ett streckat blyertsstreck visar resten av sommaren med datumen, och det röda snöret det som är gjort. Träpjäserna har en ställning inför varje uppdrag (`table` i `kampanj.json`) och flyttas en i taget när man kommer från ett klarat uppdrag. Den som spelar om ett gammalt uppdrag ändrar inte kriget. Det klarade går att läsa om från bladet.

**Boken:** ett klick, mellanslag eller Enter vänder blad, vänsterpilen går tillbaka, Escape eller *Hoppa över* går direkt till det som kommer sedan. Texten står i en sidfot och bilden skjuts upp, så att ingen tappar fötterna. Den som försöker igen eller börjar om hamnar direkt i gården, utan bilden.

- *Typsnitten är de fyra som granskningen valde*, i samma filer som resten av gränssnittet får i F25 (`game/Ui/typsnitt/`), och en kursiv Alegreya till. Berättaren, tidningen och eftertexterna är Alegreya. Dagboken, breven, almanackan och datumen på kartbordet är skrivna för hand (Caveat), Majors rapporter och vädertelegrammet på maskin (Courier Prime). Tidningens notiser är tryckta och inte maskinskrivna: i den smala spalten blev det för glest.
- *Bilderna är WebP i 1920 × 1080*: tjugotre stycken på 6 megabyte, mot omkring 45 som PNG. De ritas av `python3 art/render.py berattelse`, på drygt två minuter.
- *Bort:* papperen på kartbordet, den gamla skördefesten och midsommarbordet. Bilderna i boken har tagit över.

## 2026-12-23: Lägrens arméer skiljs åt (F13)

Aron: gubben på torpet är en enstöring, så hans armé borde vara småfolk, höns och uppfinningar. Grannen har samlat alla från granngårdarna. Så var det bara delvis: fem enheter var gemensamma och såg likadana ut i båda lägren.

**Tanken.** Torpet slåss med det som blev över, och inga två har likadan hjälm. Storgården är ett uppbåd: folk från fem gårdar i sina egna kläder, men med samma mössa, samma vita armbindel och samma räfsa. På håll skiljer storlek och färg (små i rött, senap och brunt mot långa i blått och grått), och på nära håll skiljer oordningen från ordningen.

| Reglernas enhet | Torpet | Storgården |
| --- | --- | --- |
| `rafsbrigaden` | **Krattkompaniet.** Krattan är en krokig gren, en bit linjal och tre matgafflar. Kaffekopp, tesil eller sockerskålens lock på huvudet | **Räfsbrigaden.** Drängar med båtmössa, armbindel och riktig räfsa |
| `hogaffelgardet` | **Dörrvakten.** Var och en bakom sin dörr, den ena från hemlighuset med hjärta i, den andra från skafferiet. Kastrullocket sitter mitt på dörren | **Högaffelgardet.** Kommunens brandhjälmar ovanpå den stickade mössan, och sållet ur tröskverket på bröstet |
| `slangbellepojkarna` | **Gummibandet.** Slangbellan har blivit ett armborst: en klyka, en stekspade och en klädnypa till avtryckare | **Slangbellepojkarna.** Grannarnas pojkar, med armbindlar sydda åt vuxna |
| `gasskvadronen` | **Mårtensgässen.** Bruna och grå lantgäss som skulle ha blivit middag i november. En del har såssnipan på huvudet | **Gåsskvadronen.** Vita prydnadsgäss med sidenband och rosett från lantbruksutställningen |
| `kaffedrangen` | **Kaffepysslingen.** Pannan på ryggen är större än han, och han häller genom att buga | **Kaffepigan.** Bricka, panna och koppar. Hon niger |
| `gubben` | **Algot** | **Holger** |

- *Reglerna är desamma.* Namn, figur, antal utseenden och text per läger står under `camps` i `data/units.json` och läses till `UnitLook`. De ingår inte i `Fingerprint`, så `Hash()`, repriserna och `RulesVersion` är orörda. Enhetens id är kvar: det är det som reglerna, datorn och uppdragen använder.
- *Flera utseenden per enhet* (`looks`): tre för räfsorna, två för gardet och skyttarna, tre för Torpets gäss. Vem som ser ut hur räknas ur personens nummer.
- *Texterna följer med:* raden vid musen, arméfliken, Logen, berättaren ("Krattkompaniet mötte räfsbrigaden"), dagboken, Sixtens och Majors råd och målen i kampanjen. Beskrivningarna flyttade från `Catalog.cs` till datan, så att handboken kan läsa dem.
- *Ikonerna* är klippdockorna. De som bär räfsa eller högaffel visas framifrån, för då syns redskapet, dörren och bröstplåten.
- *Det som blir kvar i gräset* när någon ger upp är det hen bar: krattan, dörren, kaffepannan.
- Slutscenens folk och gäss är också olika per läger.

**Fyra nya enheter, avstängda.** (Påslagna i F7a den 24 december, med ändrade siffror: se överst.) Varje läger saknade något. De är ritade med rörelser och ikoner, och ligger i datan med `"off": true`. Då finns de inte: varken i `GameData.Units`, hos datorspelaren, i Logen eller i kontrollsumman. Detsamma gäller deras varor (`goods.json`), recept (`buildings.json`) och byte (`trade.json`).

| | Vad de gör i strid | Kostar | Kommer från |
| --- | --- | --- | --- |
| **Rosa** (Torpet) | En ko. Går långsamt rakt igenom gärdsgårdar och tål mest i spelet. En pyssling på ryggen styr med en hötapp på ett metspö | rekryt, ko, 2 hö. Kon: 4 hö och 3 vatten | Ladugården |
| **Ångpiskan** (Torpet) | Fyra mattpiskor drivna av brygghuspannan. Den som stormar rakt på den får det dubbelt tillbaka: Torpets svar på suggorna. Långsam, eldas med ved | 2 rekryter, ångpiska, 2 ved. Ångpiskan: 3 järn, 2 brädor, läder | Uppfinnarverkstan |
| **Höskrindan** (Storgården) | Hästen Brunte drar två pojkar med slangbella uppe på lasset. En skytt som tål stryk och kan flytta sig | 3 rekryter, häst, skrinda, 2 slangbellor, kart. Hästen: 4 hö och 3 säd. Skrindan: 4 brädor och järn | Ladugården och Maskinhallen |
| **Cykelkåren** (Storgården) | Prästens cyklar med räfsan längs ramen. Fortast av allt folk och kan ta hus, men tål nästan inget | rekryt, räfsa, cykel | Lanthandeln, mot 5 mjölk eller 3 korv |

- *Valda bort:* en bikupa på hjul (gör samma sak som gässen) och en oxe (gör samma sak som Rosa).
- *Slås på* genom att ta bort `"off"` på enheten, varorna, recepten och bytet. `GameData.FromFiles(…, everything: true)` läser allt, och ett test låter de fyra slåss. Siffrorna är en första gissning och ska mätas.
- *Behövs då också:* `RulesVersion` och nya inspelningar, platser i `army` och byggordningen i `dator.json`, `gear_enough` för de nya varorna (annars gör Ladugården kor tills höet är slut), att Ladugården bara visar lägrets eget recept, en gräns på en Rosa per gård, att Rosa stannar vid hö som suggorna vid potatis (`potato` i `humor.json`, rörelsen `vagra` är ritad), platser för varorna i Förråd-fliken, ljud, och ett spår i gräset i stället för två efter en cykel.

**Titta på:** `docs/stilprov/armeer-torpet.jpg`, `armeer-storgarden.jpg`, `armeer-rorelser.jpg`, `armeer-uppstallda.jpg`, `armeer-strid.jpg` och `armeer-snaret.jpg` (ur en vanlig match). Scenen är `Stridsprov.tscn -- --visa=armeer|moter|tjugo|nya` (`Armeprov.cs`), och arken görs om med `python art/people/armeark.py`.

**Kvar:** gässen i Gåshagen är vita också på Torpet, och varan i Logen heter räfsa, högaffel och slangbella i båda lägren.

## 2026-12-23: Folk som samlas, och hur striden gick

Punkterna 1 och 10 i `docs/granskning/toppklass.md`. Bara vyn och texterna; reglerna och `Replay.RulesVersion` är desamma.

**Ingen står i en trave.** Simuleringen låter hur många som helst stå på samma ruta, och vyn ritade dem i varandra: fjorton personer på en dörrmatta när matchen börjar. Nu får var och en som står still en egen fläck (`game/View/Places.cs`), den närmaste där ingen annan är i vägen.

- Den ledige går av stigen, ut ur åkern och bort från rabatten, och håller dörren fri. Den som just har lämnat ifrån sig något står kvar en sekund, för oftast kommer nästa ärende direkt.
- Soldaterna står på sin plats i ledet. Bara den vars plats är tagen, som när två grupper tar rast på samma väg, får en bredvid.
- De tittar åt olika håll, och var femte ledig bärare eller hantlangare sätter sig i gräset efter en stund.
- De som ger sig av från samma ställe i samma stund går två och två efter varandra.
- Det kostar 1–3 procent av bildtakten (223 mot 230 och 220 mot 222 bilder per sekund i två vyer på minut 50).

**Slaget får ett besked.** "Utgången oviss" sades, och sedan aldrig hur det gick. Nu säger berättaren hur många som gick hem på var sida och vem som står kvar, rådgivaren säger vad det betyder, och det största slaget i dagboken får också veta vem som höll platsen (`game/Ui/BattleReport.cs`, `MatchMemory.JustEnded`).

- Striden är över när det har varit tyst i 6 sekunder och bara den ena sidan står kvar, eller i 30 sekunder om båda gör det.
- Strider inom 28 rutor från varandra är ett slag och ger ett besked, när alla har tystnat. Blossar det upp igen räknas bara de nya.
- Den som blir av med platsen har förlorat, också när lika många gick hem. Vid hallonsnåret handlar rådet om vem som står där.
- Beskedet går före det som väntar i berättarens kö. En varning från rådgivaren går före hans besked, och pratet kan fortfarande slås av.

**Kvar:** inne i snåret döljs de som slåss nästan helt av buskarna.

## 2026-12-23: Strid och rörelser (F9)

Arons synpunkt på filmerna: räfsbrigaderna gick igenom varandra och slog åt fel håll, och den som står stilla ska leva.

**Vad som var fel.** Bara den som slog höll sin ruta; att gå var fritt, så leden gick rakt igenom varandra. Motståndaren var den närmaste, vem som helst, så tre kunde slå på en medan två stod utan. Riktningen fanns bara på gruppen, och vyn gissade: den ställde de slagna i två täta led där ingen stod mitt emot sin motståndare. Slagen fanns bara från sidan. Storgårdens grupper ritades glest, för att vyn inte visste att de är uppställda spegelvänt.

**Närstriden nu**, som i förebilden (`sim/Military/GameState.Melee.cs`):

- En ruta rymmer en soldat i närstrid. Ingen kliver in på en fiendes ruta, byter plats med en fiende eller går snett förbi en. På vanlig marsch utan fiender i sikte får de egna fortfarande gå om varandra.
- Den som har en fiende intill sig stannar. Hen väljer helst den som redan slåss med hen, rakt framför och utan andra på sig, så leden löser upp sig i par. Två par som slår i kors byter motståndare.
- Den som inte har någon går kortaste vägen till en ledig ruta intill en fiende, runt ledet, och hamnar i flanken. Är allt fullt väntar hen bakom.
- `Person.Facing` är åt vilket håll soldaten är vänd och ingår i kontrollsumman. **Dubbel skada från sidan och ryggen räknas nu från soldaten och inte från gruppen**: den som slåss med någon framför sig har ryggen bar, och en grupp som blir anfallen bakifrån vänder sig om efter första slaget.
- Två som slåss slår varannan gång. Mellan slagen är det 1,8–2,2 sekunder, i snitt två, så att ledet inte slår i takt.
- En grupp som anfaller håller ledet tills fienden är tre rutor bort. Skyttarna söker en ruta på avstånd och går inte in i närstriden.

**I bild:** slaget börjar så långt före att träffen och det tappade humöret kommer samtidigt. Räfsan har tre slag och högaffeln tre stötar, från sidan, framifrån och bakifrån. Den slagne parerar eller rycker till, molnet över huvudet växer från 65 procents humör, och den som ger upp slänger räfsan, stampar och går. Höns och gäss rusar fram, nyper och flaxar undan.

**Den som står stilla** gör en av tjugo små rörelser (kliar sig, drar upp byxorna, gäspar, sparkar i gruset, vinkar åt den som går förbi, pratar med grannen). Den hungrige håller sig för magen, den sure står med armarna i kors och den som väntar på varor spanar längs stigen. Valet är vyns eget och räknas ur personens nummer och ticket, så en film blir densamma två gånger. Alla går med lite olika steg och hållning.

**Att storma** (Arons fråga om KaM:s stormning). En order till för räfsbrigaden, högaffelgardet och fläskkavalleriet, i arméfliken bredvid Anfall (`StormGroup`, `sim/Military/GameState.Storm.cs`). Den är ett beslut, inte ett klickande: en gång per strid, och tidpunkten avgör.

| | Siffror (`rules.storm` och `storm` i `data/units.json`) |
| --- | --- |
| Språnget | 4 sekunder, 1,9 gånger så fort, med en fiende inom 8 rutor. Var och en springer för sig, så ledet löses upp |
| Första slaget | Räfsan och högaffeln 8 mer i anfall, kavalleriet 15 mer och den träffade knuffas ett steg bakåt (är det fullt bakom tar det hårdare i stället) |
| Priset | Andfådda i 8 sekunder: 65 procent av farten och 2 sämre försvar. Gruppen kan storma igen efter 40 sekunder |
| För tidigt | Språnget tar slut på vägen, och det är bara priset kvar |
| Rakt på högafflar | Ett garde som har stått still och är vänt dit tar emot: den som springer får ett dubbelt slag och slår inte själv. Från sidan och bakifrån går det bra |
| In i en gärdsgård | 12 humör och slut på språnget |
| I en råttfälla | Dubbelt mot annars |

- *Ett garde utan order håller sin plats* tills en fiende är framme, någon har slagit det eller fienden redan slåss med andra. Annars sprang det alltid ut och fick aldrig stå med högafflarna framme. Det är "håller linjen, stoppar kavalleri" i designdokumentet.
- *Datorn* stormar när fienden är tre till fem rutor bort och halva gruppen är med, men inte mot ett garde som står och väntar. På lätt stormar den inte.
- *En stormande sugga stannar inte för potatis*, och i kyrktid stormar ingen.

**Siffrorna** (`data/units.json`). I den nya striden kommer fler åt att slå, och det gynnade traktorn och suggorna mest: de slog två till tre gånger så många slag som förut. Utan ändringar vann Torpet 30 procent.

| Enhet | Förut | Nu |
| --- | --- | --- |
| Traktorn | anfall 12, humör 150 | anfall 8, humör 120 |
| Fläskkavalleriet | anfall 8, humör 100 | anfall 7, humör 90 |
| Höns-chocktruppen | anfall 14, humör 50 | anfall 18, humör 55 |
| Gåsskvadronen | väsandet tar 3 humör i sekunden | 2 i sekunden |

Räfsorna fick stå kvar på anfall 4: med 5 klarar sex suggor inte längre sexton räfsor, och det ska de.

Uppdraget Fläskkavalleriet kommer har fem suggor i sista vågen i stället för fyra, annars gick det att vinna utan att göra något.

**Mätningarna**, dator mot dator på Grannarna, normal, med stormningen (slumpen är ungefär ±5 procentenheter på 400 matcher). Traktorns humör valdes bland fyra varianter på frö 0–399 och prövades sedan på 400 nya:

| | Före (F5, main) | Frö 0–399 | Frö 400–799 |
| --- | --- | --- | --- |
| Vanlig start, Torpet / Storgården | 47,1 / 51,8 % av 800 | 49 / 49,8 % | 48 / 51 % |
| Slut inom 45–75 minuter | 77,8 % | 75 % | 77,3 % |
| Matchlängd i snitt | 68 min | 70 min | 68 min |
| Snabbstart, Torpet / Storgården | 52,8 / 46,8 % av 400 | 45 / 54,8 % | 44 / 55,8 % |

- *Datorn stormar inte på marschen* till samlingsplatsen. Då blev marschen ett anfall, och gardet gav sig av utan de andra.
- *Den som jagar ut arbetare stänger inte en öppning* för de egna. Det gör bara den som slåss med en soldat; annars stod armén i kö i över två minuter.
- Brödgården svarar ja, alla uppdragens spelplaner vinner med tre frön, och inget uppdrag går att vinna utan att göra något.
- *Kvar till balanssteget (F7):* snabbstarten lutar åt Storgården. De andra kartorna är inte mätta.

`Replay.RulesVersion` är 21.

## 2026-12-23: Hallonsnåret som ett andra sätt att vinna, och lägrens första minuter (F3, F6b)

Granskaren fann att hallonen inte spelade någon roll utanför uppdrag 7, att de två lägren kändes lika i fyrtio minuter, och att en vanlig match saknade något att göra, hota och försvara före det stora anfallet.

**Regeln vid snåret** (`data/snaret.json`, `sim/Military/GameState.Thicket.cs`). Den vinner som har kokat tio burkar sylt under matchen och hållit snåret i tio minuter.

- *Hålla* är att ha en människa under vapen på platsen när ingen annan har någon soldat eller något djur där. Djuren står i vägen men håller det inte, som med husen. Gubben räknas inte heller: han finns från första sekunden och blir aldrig hungrig, så annars vore det bara att ställa honom där. Kaffedrängen är där för att servera.
- *Klockan går bakåt* medan grannen håller snåret, med 70 procent av farten. Är båda där, eller ingen, står den still. Det är skillnaden mot uppdrag 7, där tiden bara läggs ihop, och mot "tio minuter i sträck", där en enda gås i sista minuten hade nollat allt. Så lönar det sig att ta tillbaka det sent, men den som har slagits länge om det har inte gjort det förgäves. Med full fart bakåt gick var sextonde datormatch aldrig att avgöra.
- *Sylten räknas när den kokas*, inte när den står i förrådet. Då får folket äta den utan att någon förlorar på det. En burk som Sixten stjäl räknas hos den som får hem den (ett besök är högst en burk, och en i minuten). Major kan bita en bärplockare, men en soldat vid snåret jagar bort honom: vakten skyddar alltså också plockaren.
- *Den som håller snåret bestämmer vem som plockar.* Grannens bärplockare väntar så länge, och huset säger varför.
- *Ett snår per karta*, mitt emellan (`thicket` i kartans fil). Grannarna och Myrbäcken hade två och fyra; på Myrbäcken står det nu vid bron i mitten. Alla hallon på kartan är alltså snårets.
- *Bara bodarna* i Nytt spel och lobbyn stänger av regeln. Valet följer med i sparfiler, repriser (format 6) och nätspel (`ProtocolVersion` 5). Kampanjen är orörd.

**Det syns.** En lapp uppe till höger har en rad per gård: burkarna, tiden som ett streck och hur mycket som är kvar. Snåret har en ring på minikartan i den gårdens färg som håller det, och ett kritstreck på marken när det händer något där. Berättaren säger när snåret byter ägare (högst varannan minut), vid halva tiden, tre minuter och en minut (`ThicketWatch`). Rådgivaren säger till när grannen har fyra minuter kvar, före allt utom ett hus som faller. Den som ser grannen ställa sig där har alltså minst tio minuter på sig. Avgörandet, slutet och dagboken har egna rader för hur det gick till.

**Hallon i maten.** Sylten går på knäckebröd också, inte bara på pannkakor: det var därför ingen åt den (0 portioner per match förut). Saften är ny och görs i bryggstugan: ett hallon blir tre glas, +15 humör och tio procent fortare ben.

**Datorn** (`GameState.ComputerThicket.cs`) har fått en fjärde reflex:

- Bärplockarstugan och köket byggs strax efter logen, tjugo steg tidigare än förut.
- En vakt på fyra (Storgården) eller fem räfsor (Torpet) går till snåret så snart den finns, runt minut 35, med en kaffedräng om det finns två, och byts av när humöret är under hälften. De räknas inte in i armén, som blir lika stor som förut.
- Den räknar vad de som står där är värda och går bara om den är starkare. Är den för få går den hem och kommer tillbaka. Högst en femtedel fler än vakten skickas, tills grannen har hållit snåret i tre minuter. Utan det taket gick alla räfsor åt en och en, och Storgårdens suggor vann sedan nästan alla matcher.
- Har grannen 60 procent av tiden går alla som finns, och till sist gubben. En gård utan loge bygger den genast när grannen har 30 procent. Lätt ställer sig inte där först, för den anfaller inte först.
- Den som slåss om hallonen räknas inte som ett anfall mot gården, varken av datorn eller av utkiken.

**Lägren från första minuten** (`data/start.json`, samma form som snabbstarten):

| | Torpet | Storgården |
| --- | --- | --- |
| Står från början | Hönshuset och Rosteriet | Ladugården och Mjölkpallen |
| Första kaffet | Surrogat, genast, så länge säden räcker | Tre koppar klockan sex första morgonen, efter två minuter |
| Första bekymret | En åker: säden går till både hönsen och kaffet | Hö och vatten till kon |
| Lanthandeln | Bara för verktygen | För verktygen och det kaffe som mejeribilen inte räcker till |
| Söndagen | Ingen skillnad | Varken mejeribil eller handlare |

- Rådgivaren säger olika saker i olika ordning: Sixten vill ha åkern före Lillstugan, Major ängen och brunnen. Båda talar om hallonen när logen står.
- Datorns byggordning har fått steg som bara gäller ett läger (`for`), och snabbstarten samma hus.
- En karta för en ensam gård börjar som förut, med bara stugan.

**Mätt** dator mot dator på normal, högst 120 minuter. *Före* är main med spejarna (F4b), mätt av den sessionen; raderna med stjärna är mätta före spejarna.

| | Matcher | Torpet före | Torpet nu | Slutar vid snåret | Längd före | Längd nu | Inom 45–75 minuter, före och nu |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Grannarna | 800 | 47,1 % | 50,1 % | 48,1 % | 68 min | 70 min | 77,8 och 71 % |
| Grannarna, bara bodarna | 200 | 47,1 % | 53,5 % | | 68 min | 70 min | 77,8 och 77,5 % |
| Grannarna, snabbstart | 400 | 52,8 % | 53,8 % | 44 % | 47 min | 47 min | |
| Slätten* | 200 | 47 % | 55,5 % | 48 % | 64 min | 65 min | 89,5 och 81,5 % |
| Myrbäcken* | 200 | 41 % | 47,5 % | 56 % | 69 min | 67 min | 75,5 och 75,5 % |
| Skogstjärnen* | 200 | 45,5 % | 53 % | 33,5 % | 64 min | 66 min | 87 och 79 % |
| Hallonbacken, fyra gårdar* | 204 | 26,5 % | **28,4 %** | 52,9 % | 93 min | 93 min | |

- *Målet var att mellan en fjärdedel och hälften av matcherna slutar vid snåret.* Det gör de, i överkant: Myrbäcken och Hallonbacken ligger strax över.
- *Kriget börjar tidigare.* Den första vakten står i snåret minut 35, och det byter ägare omkring tio gånger per match. Förut var det första slaget det stora anfallet, minut 51–54.
- *Matcherna blev inte kortare*, vilket hade varit bra, utan två minuter längre, och färre slutar inom 45–75 minuter på Grannarna. De som avgörs vid snåret är de långa (72 minuter i snitt mot 67). Det som drog åt rätt håll men inte räckte: en kortare tid vid snåret (8 minuter gav 68 minuter i snitt men fler dragkamper utan slut), och en långsammare klocka bakåt (50 procent gav 77 procent inom 45–75 minuter, men då slutade två av tre matcher vid snåret).
- *Bara bodarna* är nästan samma spel som förut: första anfallet alltid med minst 24 soldater.
- *Svår mot normal* vinner 86 av 100. *Lätt mot lätt* tar slut efter 79–135 minuter (40 matcher), men där vinner Torpet bara 27,5 procent, som förut omkring en tredjedel.
- Brödgården svarar ja, och alla uppdrag vinns av sina spelplaner med tre frön, lika fort som förut.
- *Prövat och borttaget:* större eller mindre vakt på båda sidor, suggor och höns i vakten (då slutade 76–90 procent vid snåret), en katapult till, en snickarbod till åt Torpet (gjorde det sämre) och ett krav på att armén ska ha nog med folk som kan ta hus (gjorde ingen skillnad).

**Halvfärdigt.** Hallonbacken är fortfarande Storgårdens. Närstriden skrivs om (F9) och lägren får egna arméer (F13), och då mäts allt om (F7). Spakarna är `most_percent`, `guard` och `guard_torpet` i `dator.json` och `unwind_percent` i `snaret.json`. De första trettiofem minuterna är det spejarna som står för händelserna: ingen dator har soldater före det.

`Replay.RulesVersion` är 21, och äldre sparfiler går inte att ladda.

## 2026-12-23: Liv i husen, bygget och rivningen (F14)

Aron såg att flaggan på Storgården hängde still och undrade hur ett bygge ser ut. Nu rör sig gården, och bygget är det man tittar på.

**Vinden** är en enda för hela kartan. Byarna går som en våg från vänster till höger, och träden, säden, gräset, flaggan, tvätten, röken, vindflöjeln och kvarnen frågar samma formel (`Shaders/vind.gdshaderinc` och `View/Wind.cs`). Den står stilla när spelet pausas.

**Husens delar** ritas i husets egen källa men i en egen bild (`<hus>_delar.png`), och `husmatt.json` säger var de sitter och hur de rör sig. Det som hör till arbetet rör sig bara när någon är där och arbetar. Ett hus utan arbetare, utan varor eller i fiendens händer är stilla, släckt och stängt. Hur man ritar en del står i `art/STIL.md`.

**Bygget** visas i åtta skeden: marken jämnas och grunden läggs, stommen reses, takstolar och läkt, väggarna bräda för bräda (eller sten varv för varv), taket rad för rad, skorstenen, dörrar och fönster, och sist färgen från ena hörnet och sakerna på gården.

- *Ingen ny bild per skede.* En tidkarta, ritad av samma kod som huset, säger när varje bildpunkt blir klar. Alla 36 hus fick bygget på köpet, och nästa hus får det också. Åtta skeden som egna bilder hade blivit över hundra megabyte.
- *Skedena följer materialet.* Simuleringen räknar bara arbete och levererat. Vyn lägger arbetet på det första skedet som har sitt material: sten till grunden, skorstenen och stenväggar, brädor till resten. Kommer stenen sent byggs det andra klart, och skorstenen väntar.
- *Hantlangarna* går dit det byggs: gräver, hamrar längs väggen, sågar vid bocken, klättrar uppför stegen och lägger taket. I tillståndet står de vid dörren som förut.
- *Taklagskransen* sitter på nocken nio sekunder när huset är klart.

**Rivningen** är bygget baklänges på samma trettio sekunder som reglerna ger, med brädor och pannor som faller. Högen ligger kvar i tjugotvå sekunder. Ett hus som någon bryter sig igenom rasar på en och en halv sekund. Muren tappar stenar för varje skada. Ett hus som tas får luckorna för och ett lakan i fönstret.

**Stigen.** Folket gick i raka linjer mellan rutornas mitt, men stigen är målad som ett band som slingrar upp till en tredjedels ruta åt sidan. Nu går de efter bandets mitt, mjukt runt hörnen och till höger om varandra. Läget i tillståndet är detsamma. Soldater går som formationen säger.

**Ingen kväll.** Spelet har en klocka men visar inget mörker, så fönstren tänds inte.

## 2026-12-23: Utgåvor, så att en kompis kan få spelet (F23)

Hur det görs står i `docs/utgavor.md`, och för kompisen i `docs/installera.md`.

- *Versionen börjar på 0.9.0* och står bara i `config/version` i `game/project.godot`. 1.0.0 är när Aron tycker att spelet är färdigt.
- *Spela tillsammans kräver samma version*, inte bara samma regler. Båda sidor får veta vilken den andra har, och den som har den äldre får en knapp som öppnar hämtningen. Därför är nätets protokoll 4.
- *En sparfil prövas på reglerna och speldatan, inte på versionen.* Versionen står i filen (reprisformat 5), så att Ladda kan säga "Sparad i version 0.8.0" i stället för att filen försvinner ur listan. Början av filen är fryst: den ska gå att läsa i alla kommande versioner.
- *Mappen för sparade spel är Godots vanliga* (`app_userdata/Hallonkriget`). Den hänger på spelets namn och inte på var programmet ligger, så den överlever en uppdatering. Den ska aldrig byta namn.
- *En utgåva är ett utkast* tills Aron trycker på Publish release. Flödet vägrar om ett paket inte har startat på sitt system, eller om filen inte är exakt den som startades.
- *Paketen ligger som de är under en körning*, inte i en zip till (`archive: false`). Den som hämtar från Actions får alltså exakt samma fil som i utgåvan. Artefakten måste heta som filen, annars går det inte att köra om ett jobb; `tools/utgava_prov.py` ser till det.
- *Mac med Apple-processor får saknas i beviset*, men då står det i utgåvans text. GitHub har inte alltid en sådan maskin. Tre försök görs.
- *Ingen installerare.* Den hade gett samma varning från Windows, och bara lagt till en genväg och en avinstallation.
- *Ingen köpt signatur.* 99 dollar om året till Apple och en månadsavgift till Microsoft är inte värt det för fem kompisar. Guiden visar i stället vad man klickar på.
- *Ett Mac-paket för båda processorerna*, så att ingen behöver veta vilken man har.
- *Linux följer med*, för det kostade ingenting: samma maskin bygger det, och Steam Deck kan köra det.
- *Ikonen är hallonet*, ritat av samma kod som varan. Den och versionen läggs i Windowsprogrammet av `tools/exe.py`, i stället för rcedit som kräver wine. Därför ligger speldatan i en egen fil bredvid programmet.
- *Frågan om en ny version* går till GitHub en gång per start, utan något om spelaren. Svaret väntas aldrig in, knappen öppnar alltid samma sida, och det går att stänga av.
- *Spelet sparar av sig självt var femte minut* och behåller de tre senaste, bredvid dem man sparar själv. Matchen packas mellan två bildrutor (högst 9 ms för tre timmars match) och skrivs vid sidan av. Tiden tas från klockan och inte från spelet, för på en långsam dator går spelets tid långsammare.
- *Fortsätt erbjuder det bara efter en krasch.* Ett märke (`pagar.txt`) ligger i mappen så länge matchen pågår. Annars skulle en match man just har vunnit ligga under Fortsätt, fem minuter före slutet. Två spel samtidigt på samma dator räknas inte som en krasch.
- *Mot andra blir det en repris* som inte syns under Ladda, för den matchen går inte att fortsätta. Den ligger bland repriserna, en fil per match (F20).
- *Startbilden* är skylten, muren med hallonsnåret, och Sixten och Major på var sin sida. Den ritas av `art/ui/startbild.py` av samma delar som menyn och slutscenen, och pappersfärgen runt om fyller fönstret vilken form det än har. Den får inte ligga kvar längre än spelet behöver.
- *`CHANGELOG.md` är för den som spelar.* Den som ändrar något som märks skriver en rad under den översta rubriken.

## 2026-12-23: Sixten, Major och humorn i reglerna (F4b, F5)

Granskaren fann att skämten mest satt i texterna. Nu är de regler. Alla siffror står i `data/humor.json`; reglerna ligger i `sim/Scouts` och `sim/Humor`, med en README var.

**Spejarna.** Ett klick på figuren eller porträttet väljer, högerklick skickar, och de går hem av sig själva. De är inte personer i kärnan utan en egen sak (`Scout`): då slipper stridens, hungerns och räkningens alla slingor känna till dem, och ingen kan slå dem.

| | Gör | Kostar eller ger |
| --- | --- | --- |
| Sixten | Tar en vara ur ett utlager, helst fisk, högst en i minuten. Förråden är låsta | En vara till förrådet. Han är borta i en minut om han blir jagad, och tappar då varan |
| | Sitter på grannens kafferep i 30 sekunder | Ingen äter där så länge |
| | Hämtar det som ligger på marken | |
| Major | Pysslingar inom två rutor tappar det de bär och springer, höns tappar humör, andra som arbetar blir bitna en gång (5 humör) | Varan ligger kvar för vem som helst. Ingen skräms två gånger på 45 sekunder |
| | Skickad till en egen hundkoja tar han hundarna med sig | Då krävs fler soldater än hundar för att jaga honom, men kojorna står tomma |
| Båda | Jagas hem av en fientlig soldat inom två rutor eller en hund i kedja inom tre | En soldat vid Lanthandeln är alltså ett försvar |
| Varandra | Den som är på sin egen mark jagar den andra; på ingens mark jagar hunden katten. Den som jagar glömmer sitt ärende | Major hemma vaktar husen inom fyra rutor från dörren |

- *De går runt faran.* Vägen läggs förbi grannens dörr, hundkojor och soldater som står där när ordern ges. Utan det blev Sixten jagad sju gånger av tio, för den raka vägen till varje hus gick över grannens gårdsplan.
- *Ingen dimma*, så att de ser långt gör inget i reglerna. Det de gör är det som räknas.
- *Datorn* skickar sin första gången vid minut 16, 10 eller 7 och sedan ungefär var åttonde, femte eller tredje minut (lätt, normal, svår). Målet väljs på måfå: Algot stjäl i onödan, Holger skickar Major dit en bärare är på väg. En gång av fyra väljer Sixten bordet.

**Humorn:**

| Regel | Siffror |
| --- | --- |
| Drängen röker var femte minut, på en stig och aldrig framför en dörr | 8 sekunder. Han tar två personers plats: på en stig är det stopp, på en grusväg kommer en i taget förbi. De bakom väntar högst 5 sekunder |
| Den som bär pannkakor är lycklig | 10 procent långsammare, men tappar inget humör så länge |
| Pysslingen tappar varan av gäss, traktor, hund i kedja och Major | Närmaste lediga bärare inom 14 rutor hämtar den, vems hen än är |
| Suggan på väg förbi mogen potatis, en potatislåda eller en potatis på marken stannar och äter | 10 sekunder, 5 humör, sedan mätt i en minut. Också sin egen gårds potatis. Inte mitt i en strid |
| Hönan under 35 procent av sitt humör somnar på stående fot | 12 sekunder. Får hon sova ut är hon 8 gladare |

Räfsan och högaffeln som läggs i gräset när någon ger upp, och det hängande huvudet, fanns redan och syns.

**Tre egna:**

- *Katten på bordet*, ovan.
- *Kyrktid*, söndag klockan tio till tolv (43 sekunder, första gången vid minut 55): ingen soldat slår, vedtraven tiger och inga hus tas. Djuren är inte troende. Den som har gäss kan alltså utnyttja det, och den som är på väg att förlora ett hus får en frist.
- *Kaffet bjuds över gränsen*: en kaffedräng som har kaffe kvar när alla egna har fått bjuder fienden inom tre rutor. Gästen slipper surna, men hans grupp står kvar och tackar i 30 sekunder efter rasten. En bricka kaffe kan stoppa ett anfall.

Tvättlinan prövades i tanken och blev bara en bild, så den står över.

**Det man ser och hör:** Sixten bär varan i munnen, det tappade ligger i gräset, Major skäller åt rätt håll, noterna stiger över den som bär pannkakor. Musen säger varför någon står still. Berättaren säger en rad per sak och minut, resten hamnar i loggen; rådgivaren förklarar varje sak en gång per match (`FirstTimes`), och säger vid minut fyra att han går att skicka.

**Mätt.** Efter 40 matcher dator mot dator på Grannarna, i snitt:

| Före minut 45 | Hos Torpet | Hos Storgården |
| --- | --- | --- |
| Det första som händer | minut 13 | minut 12 |
| Längsta uppehållet sedan | 7 minuter | 7 minuter |
| Vad | 8 besök av Major, omkring 27 tappade varor, nästan alla upplockade av de egna | 8 besök av Sixten, 4 stölder, 3 gånger bortjagad |

Granskaren hade 26–37 minuter utan en enda händelse.

**Balansen**, dator mot dator på normal. *Före* är main med O8 och F1, som F1 mätte det:

| | Matcher | Före | Nu |
| --- | --- | --- | --- |
| Grannarna, Torpet och Storgården | 800 | 46,9 och 52,8 % | 47,1 och 51,8 % |
| Startplats 1 och 2 | 800 | | 45,1 och 53,8 % |
| Matchens längd i snitt, slut inom 45–75 minuter | 800 | 68 minuter, 77 % | 68 minuter, 77,8 % |
| Snabbstart, Torpet och Storgården, längden | 400 | 45,5 och 54,5 % (200, bara O8), 45 minuter | 52,8 och 46,8 %, 47 minuter |

- *Drängen går 1,40 rutor per sekund* i stället för 1,43. Med 1,43 blev det 45,3 och 54 procent av 400 matcher, just innanför kanten.
- *Snabbstarten:* Storgårdens extra järn och läder är borta, som O8 föreslog. Med dem vann Torpet 35 procent av 200.
- *Ingen hämtar det som ligger på marken medan fienden står där.* Utan den regeln gick Torpets bärare en och en in bland gässen, och nybörjaren i uppdrag 5 förlorade två man av åtta.
- *Uppdrag 10* hängde på fröet: av sexton frön slutade spelplanen i sex med färre soldater kvar än förlorade, redan på main. Nu vaktar elva man boden i stället för femton, och den sista vågen har en sugga och en ur gardet mindre. Då är det två av sexton.
- *Två tester är omskrivna*, för med sexton matcher avgjorde fröna: minst tio av sexton ska sluta inom 45–75 minuter (förut tolv, när 93 procent gjorde det), och snabbstartade matcher ska i snitt vara minst tio minuter kortare än de vanliga (förut två av tre inom 45 minuter, vilket ingen version efter O8 klarar).
- *Varslet och djurregeln* (F1) rör dem inte: en katt eller hund på tomten ger inget varsel, tar inget hus och jagar inte ut någon.
- De andra kartorna är inte mätta efter att O8 och F1 slogs ihop. Allt mäts om efter närstriden (F9, F7).

Brödgården svarar ja, och alla uppdrag vinns av sina spelplaner med tre frön. `Replay.RulesVersion` är 20.

## 2026-12-23: Det som kändes orättvist (F1)

Underlaget är de tre dagböckerna (`docs/granskning/dagbocker.md`) och det som stabilitetsgranskningen lämnade att avgöra.

**Varsel om anfall.** När en grannes armé bryter upp mot vår gård säger berättaren att damm syns i öster, en ring på minikartan följer den, och rådgivaren säger hur många de är och när de är framme. När den går mot ett visst hus sägs det också, och huset är inringat på kartan.

- Utkiken (`sim/Advice/Lookout.cs`) läser bara tillståndet, så varje spelare får sitt eget varsel och ingen annans. En människas armé räknas när den har lämnat sin gård och har fått order att ta något av våra hus, slå våra soldater hemma eller ställa sig hos oss. En människa som flyttar soldater på sin egen mark röjer inget. Färre än tre är en utflykt, om de inte ska ta ett hus. Av datorns våg räknas alla med när de första har gått, också de snabba som väntar hemma.
- *Hur lång tid före:* mot en människa som bara står och tittar minst 55 sekunder före det första slaget (test, tre matcher). Dator mot dator, där den anfallna går ut och möter, 68 sekunder i snitt före matchens första slag på gården, hälften över 70 och en tiondel under 49 (100 matcher; `sim.cli -- dator` skriver ut det). Den som själv har varit ute och förlorat får ett motanfall av dem som redan står utanför: där får var femtonde inget varsel alls. Det är så det ska vara, för den striden har redan börjat.
- I ett uppdrag finns redan rader om vågorna. Där kommer ringen och rådgivarens rad, men inte berättarens.

**Djur tar inga hus.** Det krävs en människa vid dörren, för att ta ett hus och för att ta tillbaka det (`UnitDef.TakesHouses`: räfsor, garde, pojkar, kaffedrängar, ryttare, traktorn, katapulten och gubben). Gäss och höns skrämmer folk som förut, försvarar ett hus och hindrar att det tas tillbaka. Har de stått vid en dörr i tjugo sekunder utan att någon försvarar går den som arbetar där hem. Lagren rör de inte, och rekryterna i logen är inte rädda för gäss.

- *Uppdrag 5* går att förlora ändå: `animals_seconds` på målet `keep`. Har gässen hållit hönshusets dörr i fyrtio sekunder räknas det som förlorat, tjugo tills folket går och tjugo till. Den röda ramen och nedräkningen visar den tiden. Sidan efteråt säger att huset står kvar men att fåglarna bestämmer där.
- Den som gör ingenting i uppdrag 5 förlorar efter 8,1 minuter i stället för 7,8.

**Samma sak högst två gånger.** Det gäller råden och varningarna. Efter andra gången står rådet kvar i en halv minut och viks sedan undan. Ringen är kvar, och ett klick på honom säger det igen. En varning får komma tillbaka när läget har varit borta i tre minuter. Undantagen är sådant som är nytt varje gång: någon gav upp, eller en armé är på väg.

**Under en strid talar han om striden**, från varslet till en kvart minut efter det sista slaget: varslet, huset som håller på att falla, och vad som står i logen ("I logen står elva rekryter, och där finns utrustning till tolv"). Logen ringas in. Allt annat väntar.

**Köerna.**

- *Lillstugan:* den som väntar på ett verktyg som inte finns någonstans på gården släpper förbi dem som inget saknar, och står kvar. Är verktyget på väg behåller alla sin plats.
- *Logen har en kö* (kommandot `OrderUnits`). Ett klick beställer en, skift fem. Kön står överst i logen med antalet per enhet, ett klick där tar bort en. Den första i kön går först, men fattas något till den görs det som går. Högst fyrtio per enhet. Tas logen är kön borta. `Equip` finns kvar för datorn och spelplanerna.

**Starten:** 12 sten, 4 kaffe och 4 verktyg i stället för 9, 2 och 2. Stenen räcker till de sex första husen med två över (förut nio stenar till hus för tio), så ordningen är inte ett prov längre, och fyra elever kan läras upp innan Lanthandeln står. Stugan rymmer 50 och börjar på 46.

**Småsakerna.**

- *Spärren i Förråd* kräver två klick: det första frågar och ringar in varan. Berättaren säger vad som är spärrat. Ett klick släpper den.
- *Ett hus som inte får plats* får ett rött kryss där man klickade, och berättaren säger att det inte ställdes ut och varför.
- *Folkets knappar* är större, har huset där yrket arbetar i hörnet, och namnet på en lapp alldeles ovanför när man pekar.
- *Uppdrag 3* röjer tre rutor i stället för sex. Spelplanen tar 7,3 minuter i stället för 12.
- *Holger mäter* hemma hos sig, enligt vad han själv skriver i tidningen, och varken måttbandet eller stolen vid gränsen nämns längre. Ingen ska leta efter någon som inte finns på kartan.

**Ur stabilitetsgranskningen.**

- *Den som bygger in sig* får veta det: vid musen innan huset ställs ut, av berättaren när det görs och av rådgivaren om det står kvar. Det gäller en dörr, eget folk och hela gården. Det är inte förbjudet, för det kan vara meningen. En gärdsgård tvärs över kartan ger ingen varning vid musen.
- *Lätt mot lätt tar slut.* En lätt dator som inte har blivit anfallen anfaller ändå efter 75 minuter (`attacks_after_minute`). 60 matcher fick alla en vinnare, efter 79–116 minuter. Torpet vinner bara en tredjedel av dem: lätt mot lätt har aldrig varit mätt, för den tog aldrig slut. Det hör till F7.
- *En rad hus stänger inte ute alla längre.* Katapulten, traktorn och fläskkavalleriet bryter sig igenom ett hus (150 i hållfasthet, en gärdsgård har 60), men bara när det inte finns någon väg till det de är på väg till, och bara det hus som står på den kortaste vägen dit. Huset är sedan borta. Det valdes för att det inte går att missbruka: den som anfaller kan inte välja att riva, och den som försvarar sig slipper det genom att lämna en lucka. Stugan går aldrig sönder, så ingen förlorar sitt sista förråd så. Räfsor och gäss blir kvar utanför tills någon har öppnat.

**Mätt** dator mot dator på Grannarna, normal, 400 matcher, högst 120 minuter. O8 slogs ihop under tiden, så jämförelsen görs två gånger. Med 800 matcher är två omgångar om 400.

| Mått | F0 | F0 och F1 (800) | O8 (800) | O8 och F1, som det är nu (800) |
| --- | --- | --- | --- | --- |
| Torpet, Storgården | 51,8 och 48,3 % | 50 och 49,8 % | 53,6 och 46 % | 46,9 och 52,8 % |
| Slut inom 45–75 minuter | 94,5 % | 93,1 % | 80,9 % | 77 % |
| Matchens längd i snitt | 60 minuter | 60 minuter | | 68 minuter |
| Matchens första anfall | minut 48, 27,5 soldater | minut 48, 27,5 | minut 51, 24,9 | minut 51, 25,2 |

- Djurregeln för sig, med den gamla starten: Torpet 45,3 och Storgården 54,8 procent av 400. Troligen är det Torpets höns, som ofta var de första vid dörren. Med den mildare starten blev det jämnt igen.
- *Marginalen är liten på matchlängden.* De två omgångarna gav 75,5 och 78,5 procent inom 45–75 minuter, och gränsen är 75. De långa matcherna är dragkamper där båda arméerna tar slut i varje anfall. F9 skriver om närstriden, och då mäts det om (F7).
- Brödgården svarar ja (18–21 bröd per fem minuter). Uppdragens tio spelplaner vinner med tre frön. Uppdrag 10 med frö 7 tar 43 minuter i stället för 34, men det gjorde det redan efter O8.

## 2026-12-23: Ljudet med riktiga inspelningar (F11)

Aron sade att filer får laddas ner. Allt som förut räknades fram av kod är nu klippt ur inspelningar, och musiken
spelas på inspelade instrument. Det ersätter första punkten under "Ljud och musik (L1)"; resten där gäller.

- **Källorna** är CC0, public domain och CC BY 3.0, 139 filer på 44 MB. De ligger i `art/ljud/inspelningar/` och står
  en och en i `art/ljud/KALLOR.md`. Det mesta är ur FSD50K på Zenodo, som är klipp från Freesound med licens per
  klipp och går att hämta utan konto. Instrumenten är från FreePats och Versilian Studios.
- **De som ska nämnas** enligt CC BY står längst ner i Inställningar. `check.py` klagar om någon fattas.
- **Används inte:** BigSoundBank, vars ägare inte vill att program hämtar ljudfilerna, soundfonter som GeneralUser GS,
  där upphovspersonen själv inte vet var alla ljud kommer ifrån, och klipp som är gjorda av andras klipp.
- **Sammansatta ljud.** Det finns ingen fri inspelning av en lie, en kvarnsten, en slangbella, en gås som väser eller
  ett salthagelskott. Lien är en kvist genom luften och gräs. Kvarnen är ett kugghjul och en handvevad kaffekvarn i halv
  fart. Slangbellan är ett gummiband och ett vin. Gåsen är en människa som väser. Skottet är ett hagelgevär, en plåt
  och salt.
- **Fem låtar på gården:** gånglåten, en polska i e-moll, en vals i G, en schottis i A och en visa i a-moll. Alla är
  skrivna för spelet (`tunes.py`). Gånglåten kommer först i varje match, sedan alla i slumpad ordning. Marschen och
  stridslåten är fortfarande gånglåten.
- **Instrumenten** är ett durspel (Hohner i G och D), fiol, kontrabas, stor trumma och en marschtrumma med repspända skinn.
  Fiolens vibrato är nedtonat till en tredjedel. Nyckelharpan är fiolen helt utan vibrato, i en mörkare låda och med
  resonanssträngar, eftersom det inte finns någon fri inspelad nyckelharpa.
- **Fåglarna** är bofink, koltrast, talgoxe, gransångare, taltrast och lärka, var för sig och på olika avstånd.
- **Nytt:** om kvällen (21 till 4 i spelets timmar) tystnar fåglarna och syrsor och en näktergal tar vid. Göken ropar någon
  gång om dagen. Tuppen gal klockan fem hos den som har hönshus. En dörr hörs när folk går ut och in, högst var femte
  sekund, och steg i grus på landsvägen och grusvägarna.
- **Musiken och bakgrunden är OGG**, effekterna WAV. Mappen blev 26 MB i stället för 29, med dubbelt så mycket musik.
- **Kontrollen** mäter nivå, toppar, kanter, skarvar, hål och licenser. Ingen människa har lyssnat.

## 2026-12-23: Datorn med fyra gårdar (O8)

På Hallonbacken vann Torpet 33–36 procent, trots att lägren är jämna med två gårdar. Målet är 40–60. **Det är inte nått: 35,5 procent av 408 matcher.** Orsaken är känd och till en del rättad, startplatserna är jämna och kartorna för två är kvar inom sina mål.

**Så går en match med fyra.** Den kommer alltid i samma tre steg (204 matcher före ändringarna, `startplatser hallonbacken 204 --minuter=180 --forlopp`): de som är grannar i sidled slåss först (nio av tio gårdar gör sitt första besök där), den som vinner tidigt faller sedan in hos grannen i höjdled medan den slåss med sin, och minut 61 i snitt är två kvar. I 162 av 204 matcher ligger de två snett mitt emot varandra. **Där avgörs lägret:** är de sista ett Torp och en Storgård vann Torpet 17 procent, fast arméerna var lika stora (13 mot 11 soldater). De första två utslagna var lika ofta Torp som Storgårdar (44 och 43 procent Torp). Det var alltså varken lägret, platsen eller ordningen i den första striden.

**Orsaken är tre saker som märks mer ju längre bort fienden är och ju längre kriget varar**, prövade en i taget, 160–200 matcher var (slumpen ±7):

| Prov | Torpet vinner |
| --- | --- |
| Bara två gårdar på Hallonbacken, 32–37 sekunders marsch isär (i sidled) | 64 % |
| 54–58 sekunder (i höjdled) | 52 % |
| 72–75 sekunder (snett över) | 29 % |
| Snett över, ingen hunger under marschen (något överskattat: de var mätta en stund efteråt också) | 46 % |
| Snett över, hungern i andel av humöret | 42 % |
| Grannarna, ingen får anfalla före minut 62 (35 soldater mot 27) | 28 % |
| Samma, hungern i andel av humöret | 68 % |

1. *Hungern tog lika många humör av alla.* En gås har 40 och en traktor 150. Torpets arméer är många små, så de var halvt uppgivna när de kom fram, och en armé som väntade hemma åt upp maten: 57 procents humör vid minut 62, mot Storgårdens 72.
2. *Torpet hade lika många bärare som Storgården, men en pyssling bär en vara och en dräng två.* När kriget blev långt gjorde Torpet hälften så mycket: 21 bröd per tio minuter mot 42 och 2,8 järn mot 6,9, med brädor, timmer och skrot liggande i boden. I matcher som gick över minut 70 vann Torpet 31–35 procent.
3. *Datorn anföll rakt in i kafferasten.* Mot grannen i sidled vann Torpet 30 av 38 när det gick först vid minut 42–46, 15 av 45 vid 47–49 och 16 av 20 vid 50–53. Snett över gällde det alla anfall från minut 45. Räfsorna stod still framför fienden, och gässen gick vidare ensamma.

Det som *inte* var orsaken: att armén går direkt till nästa granne (33 procent också när den går hem emellan), att de snabba väntar in katapulten (31 mot 29 snett över), eller fler soldater före anfallet (36 och 46 man i stället för 26 gav 14 och 4 procent: en större svärm svälter mer).

**Ändrat i reglerna:** en soldat tappar humör i andel av sitt fulla, 50 procent fortare än den som arbetar. Så läser vi designdokumentet, där alla har humör från 0 till 100. En gås håller lika länge som en traktor.

**Ändrat i datorn:**

- Ett anfall gäller en granne tills hen är ute, också när bara soldaterna är kvar. Sedan går armén hem, äter och samlar sig. Förut kunde en granne utan hus glömmas bort.
- Ingen våg går om den inte hinner fram och slåss i två minuter före nästa rast, utom mot den som är hälften så stark.
- De långsamma går först och de snabba när de hinner ikapp, och alla äter innan de går. Vågen väntar in de sista så länge vägen kräver; förut gick den efter 90 sekunder, halvvägs.
- Samlingsraden ställs tvärs över vägen. Förut stod den alltid i höjdled, och på väg söderut stod de sista mitt i fiendens gård.
- Torpet får 24 bärare i stället för 20 på normal, och en katapult i stället för två. Två vedbodar byggs strax efter logen, och högafflar och kastrullock går före syfingerborgar.
- Armén går vid 24 man i stället för 26. Med en katapult blir anfallet annars fyra minuter senare.
- *Drängen går 1,43 rutor per sekund* i stället för 1,18, för att Grannarna ska vara jämn när Torpet har maten med sig.

**Marschen** (`GameState.March.cs`), för spelaren, datorn och vågorna. Två fel från fjärde speltestet:

- Grupper som får samma order på en gång följer en gemensam väg.
- Skickas de till samma plats får de tunga mitten, och djuren står på flanken tre steg bakom. De som skjuter står där spelaren satte dem.
- Till ett anfall går de i bredd och väntar in varandra vid var åttonde ruta. I ett led på landsvägen nådde bara de första fram: 26 man förlorade 23 på tio sekunder mot 21, för gåsen skrämmer alla inom två rutor.
- En marsch tar inte slut för att alla i gruppen ser en fiende på vägen.

Datorns anfall blev varken bättre eller sämre av marschen, så långt det går att mäta: på Grannarna vann den som anföll först 45,9 procent av 400 matcher med den och 48,5 utan (slumpen ±5), med 24,9 soldater i båda. Matcherna blev två minuter längre. Den är alltså till för att det ska se ut och kännas rätt, inte för balansen.

**Hallonbacken** har nya vägar: en ring runt hallonsnåret i stället för två långa vägar ute i kanterna och en i norr och söder. Till den snett över är det 64 sekunder i stället för 75, till grannen i sidled 50 i stället för 32, och i höjdled 44 i stället för 58. Alla är alltså ungefär lika långt bort, som på kartorna för två. Bara vägarna, med den gamla hungern och de gamla bärarna, hjälpte inte: 28 procent.

**Från stabilitetsgranskningen**, det som låg i `sim/Military`: lagning, råttfällor, logen och platsen intill fienden väljs bara om de går att nå. Den som kommer till en dörr efter en annan får börja om på de tjugo sekunderna. Faller de sista gårdarna i samma sekund vinner den som har tagit flest hus.

**Mätt**, normal. *Före* är O7, och för Grannarna och Hallonbacken också F0, som låg på main när detta slogs ihop:

| Karta | Matcher | Torpet före (O7 / F0) | Torpet nu | Startplatser före (O7) | Startplatser nu | Slut inom 45–75 min |
| --- | --- | --- | --- | --- | --- | --- |
| Grannarna, snabbstart | 400 | 52,3 % (F0) | **41,5 %** | 56,8 och 43,3 (F0) | 50 och 50 | |
| Grannarna | 800 | 50,2 / 51,8 % | 53,6 % | 47,6 och 52 | 48,8 och 51,1 | 80,9 % (förut 92,6) |
| Slätten | 200 | 49,5 / 56 % | 48,5 % | 48 och 51,5 | 45,5 och 54,5 | 89,5 % |
| Myrbäcken | 200 | 48,5 / 52 % | 54 % | 48,5 och 51,5 | 51 och 49 | 80 % |
| Skogstjärnen | 200 | 56 / 53 % | 56 % | 51 och 47,5 | 47 och 52 | 90,5 % |
| Hallonbacken, fyra gårdar | 408 | 33 / 36 % | **35,5 %** | 26,5, 22,5, 19,6 och 27 | 25,5, 25,2, 23,8 och 24,3 | 18,6 % |

På Grannarna är det första anfallet minut 51 i snitt, tidigast minut 44, med 24,9 soldater och minst 24. På Hallonbacken går 1,2 procent av matcherna tiden ut på 180 minuter, och snittet är 89. En liten rättelse av marschen kom efter den mätningen; 400 matcher på Grannarna med den gav 53,8 mot 46.

**Så nära var det.** Med 26 bärare på Torpet, 26 man till anfallet och drängen på 1,33 vann Torpet 48,5 procent av 204 matcher på Hallonbacken, med 21–30 procent per plats, men då också 57 procent av 200 på Grannarna. Allt som provades flyttar båda kartorna åt samma håll. Skillnaden mellan dem är vad som händer när kriget blir långt: är ett Torp och en Storgård kvar vinner Torpet nu 22 procent (förut 17), och i provet 38.

**Halvfärdigt.** Närstriden skrivs om efter Arons synpunkter (F9), och då mäts allt om. Siffrorna ovan är därför inte finslipade:

- *Hallonbacken.* Det jag skulle ha provat härnäst: 26 bärare och 1,33 igen, och sänka Torpet på Grannarna med något som bara märks tidigt, till exempel att logen byggs ett steg senare. Drängens fart är fel spak för det: den ger Storgården 5,6 kavallerister per tio minuter i slutstriden mot 4,1.
- *Snabbstarten är inte jämn längre:* Torpet 41,5 procent av 400 matcher (förut 52,3), och snittet är 45 minuter mot 37. Järnet och lädret som Storgården får i `snabbstart.json` var satt för den gamla drängen och är det första att ta bort.
- *Bärarna* är den starkaste spaken och den grövsta: från 24 till 26 bärare på Torpet gick Grannarna från 45 till 57 procent, och 28 gav 76–88. Därför är det drängens fart som finställer, med 1–5 procentenheter per steg.
- *Katapulten* gör den första striden men inte det långa kriget: tak 2, 3 och 4 gav Torpet 42, 60 och 78 procent när ingen anföll före minut 62. Taket 1 är satt för balansens skull och är snålt. Nästa prov: tak 2 och 22 bärare.
- *Anfallet i bredd* håller bara ihop på öppen mark. I skog och mellan hus faller raden tillbaka till vägen, och en grupp på fem i bredd får sex rutor. Gässen skrämmer fortfarande en hel klunga på en gång.
- *Storgården vinner fortfarande det långa kriget* oftare än Torpet. Per tio minuter gör den 5,6 kavallerister och 1,5 traktorer i slutstriden; Torpet har inget lika tungt utom gardet, och gör 1,8 sådana och en katapult. Nästa prov: en smedja till åt Torpet, eller billigare hjälmar.
- *Matcherna på Hallonbacken är långa*, en och en halv timme i snitt.
- *Datorn på normal har inga soldater före minut 35–40.* Den som anfaller tidigt vinner (granskningens dagbok). Orört här. Den första räfsbrigaden är klar vid minut 40 i alla mätningar.

Den nya i uppdrag 10 tittar till armén var 35:e sekund i stället för var 30:e. Med 30 vann hen också, men förlorade fler än hen hade kvar på ett frö av fem. I uppdrag 5 räcker det nu med sju räfsor kvar av åtta. Alla uppdrag vinns av sina spelplaner med tre frön, och Brödgården svarar ja. `Replay.RulesVersion` är 18, så äldre sparfiler går inte att ladda.

## Arons synpunkter på filmerna (23 december 2026)

Aron såg fyra klipp ur spelet på mobilen, utan ljud. Det han sade, och vad det leder till:

- **Striden var det sämsta.** Räfsbrigaderna går in i och igenom varandra och slår åt fel håll. Närstriden görs om så att var och en söker upp en motståndare och står man mot man (F9). Balansen mäts om efteråt.
- **Folk som står stilla ska leva.** I dag finns en enda vilorörelse. Det blir ett tiotal små rörelser som väljs slumpvis i vyn (F9).
- **Figurerna ritas om** (F10): mindre trädgårdstomte med bollnäsa, mer svensk bilderbok. Regeln från omtaget står kvar: inget lånas från någon annans figurer. Först ett prov med sex figurer som Aron får se, sedan alla.
- Ljudet har han inte hört än.

## 2026-12-23: Figurerna ritas om (F10)

Alla människor, pysslingar och soldater är omritade så att de hör till samma bok som husen. Stilen står i `art/STIL.md` under Figurerna. Provet med de sju första ligger i `docs/stilprov/omritning-prov.jpg`; pysslingens ansikte gjordes sedan om.

- *Människorna* är fem huvuden höga i stället för tre, med krum rygg, stora händer och egna ansikten. Lika höga som förut, så att de får plats vid husen. De små husens dörrar är fortfarande för låga för dem; figurerna skulle bli oläsliga om de krympte.
- *Pysslingarna* är barn i för stora kläder som bor under golvet: runda kinder, stora ögon, barfota. Alla på Torpet utom Algot är pysslingar, i alla yrken. Det är också det som skiljer lägren åt på håll.
- *Huvudbonaden är något som blivit över* och hör till yrket: kotte, valnötsskal, kapsyl, mutter, konservburk, hallon. Ingen toppluva och ingen röd bollnäsa någonstans, inte heller i ikonerna och på kartbordet.
- *Kökshjälmarna* är bara utseende. Räfsbrigaden har kaffekopp eller durkslag, gardet en grytlapp eller bakplåt på bröstet. Reglerna och utrustningen i `units.json` är orörda.
- *Åtta människokroppar och fyra pysslingkroppar* i stället för en av varje. Var och en har sitt skelett i riggen, som är 2,9 MB mot 1,3 förut. Atlasen är 3072 punkter bred.
- *Mörk ytterkontur på håll.* Under zoom 0,85 ritas figurens siluett i bläck bakom den. Spelet börjar i zoom 0,5, och där försvann pysslingarna annars mot gruset.
- *Djuren* har fått samma linje. Kon är omritad och Sixtens svans har fått en spets; resten passade ihop som de var.

## 2026-12-23: Snabbstart och grusväg (F0)

Aron bad om två saker: ett läge där en match går fortare, och en bättre väg som kostar.

**Snabbstart** är ett val när matchen sätts upp, i Nytt spel och i lobbyn, för alla i matchen. Kampanjen har sin egen början.

| | Vanlig start | Snabbstart |
| --- | --- | --- |
| Hus | Stugan | Stugan och 17 till: tre skogshuggarkojor, två vedbodar, två åkrar, och en var av sågbod, stenröjarbod, fiskebod, brunn, kvarn, bagarstuga, kafferep, boden, Lanthandeln och Lillstugan |
| Folk | 5 bärare, 2 hantlangare, 7 med yrke | 14 bärare, 4 hantlangare och en arbetare i varje hus som har en |
| I förråden | 16 brädor, 9 sten, 4 ved, 2 kaffe, 2 verktyg | 42 brädor, 30 sten, 21 ved, 18 kaffe, 15 verktyg. Storgården också 6 järn och 4 läder |
| Stigar | Inga | Från varje dörr till stugan |
| Lanthandeln | | Köper kaffe för ved |

- *Allt står i `data/snabbstart.json`*, per läger. Husen ställs ut av datorns egen kod (`FindSpot`), så de får plats på alla fem kartorna och står spegelvänt i öster. En människas gård har ingen egen smak, så den ser likadan ut varje gång på samma karta.
- *Datorn* räknar av husen mot sin byggordning, som när den tar över efter en människa.
- *Järnet och lädret* till Storgården är balansen. Med lika förråd vann Torpet 62 procent av 400 matcher; hönorna och katapulten går fortare att komma i gång med än traktorn och sadlarna. En grisstia eller mer brädor, kaffe och verktyg hjälpte inte.
- *Folket är olika hungrigt*, jämnt spritt, annars gick 32 personer till kafferepet på en gång.
- *Rådgivaren* har egna råd för en snabbstartad gård (`start` i `radgivare.json`) och börjar med Logen.
- Valet ingår i `MatchSetup` och i reprisfilen (format 4), så sparfiler och nätspel har det med sig. `NetCodec.ProtocolVersion` är 3.

**Grusväg.** En stig kan grusas för en sten per ruta. Verktyget ligger bredvid Stig (G på tangentbordet). Bärare bär dit stenen, högst tre åt gången och efter byggplatserna, och en hantlangare lägger den på sex sekunder.

- *Farten* är landsvägens: en ruta tar en fjärdedel kortare tid än på stig, så man går en tredjedel fortare. Exakt en fjärdedel fortare går inte att få utan att göra om alla stegkostnader (stig 4, grus 3).
- *Tre ryms* på en ruta i stället för två.
- *Riv* tar bort grusvägen helt, som en stig. Väntar rutan fortfarande på grus tas bara beställningen tillbaka och stigen ligger kvar, så att den som ångrar sig inte mister stigen. Stenen kommer inte tillbaka.
- *Hus:* en stig får ge plats åt ett hus, som förut. En grusväg får det inte.
- *Datorn* grusar vägen från stugan till den stigruta där flest går, med minst 16 stenar i förråden, och låter 8 vara kvar (`gravel` i `dator.json`). Först grusade den där folk fick vänta mest, men det var nästan bara rutan utanför dörren.
- *Rådet* kommer när folk har fått stå och vänta på en stig en stund och det finns tio stenar.
- *I kampanjen* från uppdrag 3, Stenbacken, där stenen ändå måste någonstans. Målen är orörda.
- *Drängen går 1,18 rutor per sekund* i stället för 1,15, ett steg av dem som farten avrundas till. Med grusvägar och den gamla farten vann Torpet 56,6 procent av 800 matcher, och 64 procent av 200 på Myrbäcken. Pysslingarna är nästan aldrig lediga, så de har mest nytta av att gå fortare.

**Mätt** dator mot dator på Grannarna, normal, 400 matcher, högst 120 minuter:

| Mått | Förut | Nu | Med snabbstart |
| --- | --- | --- | --- |
| Torpet, Storgården, oavgjort | 53,3, 46,5, 0,3 % | 51,8, 48,3, 0 % | 52,3, 47,8, 0 % |
| Samma, 800 andra frön | | 49,3, 50,5, 0,3 % | 47,8, 52,1, 0,1 % |
| Startplats 1 och 2 | 45 och 54,8 % | 46,3 och 53,8 % | 56,8 och 43,3 % |
| Samma, 800 andra frön | | 52,5 och 47,3 % | 50,9 och 49 % |
| Matchens längd i snitt | 62 minuter | 60 minuter | 37 minuter |
| Slut inom 45–75 minuter | 92,5 % | 94,5 % | |
| Slut inom 30–40 minuter, 25–45 minuter | | | 64,8 %, 86,3 % |
| Matchens första anfall | 27,7 soldater, minst 26, tidigast minut 42 | 27,5, minst 26, tidigast minut 42 | 26,9, minst 26, tidigast minut 25 |
| Grusväg i slutet, Torpet och Storgården | | 49 och 44 rutor | 72 och 61 rutor |

En snabbstartad match varar i snitt 37 minuter, men var sjunde tar mer än 45 och den längsta tog 102. Det första anfallet kommer nästan alltid minut 25, för tidigare får datorn inte (`not_before_minute`).

**Grusvägen lönar sig mycket.** Får bara den ena gården grusa vinner den 281 av 400 matcher (70 procent). Den som aldrig grusar hamnar alltså efter datorn, och därför säger rådgivaren till. Är det för mycket är priset (`gravel` i `buildings.json`) rätt ställe att ändra.

**De andra kartorna**, 200 matcher var, slumpen ±7:

| Karta | Plats 1 / 2 | Torpet | Snabbstart: plats 1 / 2 | Torpet |
| --- | --- | --- | --- | --- |
| Slätten | 41 / 59 | 56 % | 46,5 / 53,5 | 48,5 % |
| Myrbäcken | 54 / 46 | 52 % | 58,5 / 41,5 | 42,5 % |
| Skogstjärnen | 47 / 52 | 53 % | 48,5 / 51,5 | 46,5 % |
| Hallonbacken, fyra gårdar | 34, 22, 16 och 26 | 36 % | inte mätt | |

Slätten och Myrbäcken ligger utanför det jämna på var sin mätning, och Torpet har det fortfarande för svårt på Hallonbacken (33 procent i O7). Det är inte rättat här.

Brödgården svarar ja, och alla uppdrag vinns av sina spelplaner med tre frön. `Replay.RulesVersion` är 17, så äldre sparfiler går inte att ladda.

## 2026-12-23: Slutet minns matchen (F6a)

- *Två bilder i stället för en.* Efter en vinst serverar grannen, den egna gubben dricker och folket som är kvar står bakom, mitt på dagen. Efter en förlust häller grannen upp åt sina egna medan den egna gubben sitter med tom kopp, på kvällen. Ingen ser glad eller ledsen ut. Den som är ute medan kriget pågår sitter ensam vid termosen. Bilden läggs i lager av spelet (`EndPicture`), så att den går att spegla mellan lägren och fylla efter hur många som är kvar: en kopp per man, ett fat per fågel.
- *Fåglarna räknas*, i bild och i text. De dricker inte kaffe, så de får ett fat. Gubben räknas inte, och inte de som sitter i vedtraven och hundkojan.
- *Ögonblicket före* (`EndMoment`): gränssnittet går undan, kameran går till förrådet på en och en halv sekund, och berättaren säger vem som stod vid dörren. Matchen står stilla tills man har hunnit se dem, för datorns gäss går vidare genast. Efter sju sekunder, eller ett klick, kommer bilden. I ett uppdrag är ögonblicket med bara när ett hus avgjorde det.
- *Minnet* (`MatchMemory`) läser kärnans händelser efter varje tick och ägs av matchen, som rådgivaren. Vid laddning följer det med i reprisen från början. Ingenting i `sim/` är ändrat, och sparfilerna är desamma. Det slutar lyssna när matchen har en vinnare.
- *Dagboken är ett uppslag*: det skrivna till vänster och siffrorna till höger. Varje rad finns bara om det den säger har hänt. De tyngsta väljs, högst fem, varav högst tre om kriget, och skrivs i den ordning det hände. Sist står hur det gick.
- *Tyngden*, från störst: det sista förrådet, det stora slaget (minst sex med), det första huset vi tog och det första vi blev av med, att det inte blev någon strid alls, första sammanstötningen, det vi tog tillbaka, kafferaster utan kaffe, råttfällorna. Det som nästan alltid finns att säga (det dyraste som aldrig användes, hallonen, maten) turas om, så att två matcher inte får samma sida.
- *Sixten och Major* har var sin röst i `data/dagboken.json`, med samma nycklar. Ett test kräver att ingen rad är lika. Sixten säger "klockan halv tre", Major skriver "14.30". Egna avslut mot datorn, mot en människa, med fler än två gårdar och för den som är ute.
- *Noll mot noll jämförs inte.* En sak som ingen gård har gjort får ingen rad bland siffrorna, och pannkaksfrågan ställs bara när någon har ätit en.
- *Midsommarbordet* visas bredvid Sixtens dagbok efter uppdrag 1. En fil som heter `efter_<uppdragets id>.png` räcker för att ett annat uppdrag ska få en bild. Uppdragsfilerna är orörda, så sparade spel går att ladda.
- Förkastat: en egen sida för berättelsen med en knapp till siffrorna (ett klick till, och siffrorna var det granskaren tyckte bäst om), och att låta fåglarna dricka kaffe.
## 2026-12-23: Sixten och Major på kartan (F4a)

Granskaren tittade efter Major vid snåret, och där satt ingen. Nu sitter han där. Inga regler är ändrade: de två finns bara i vyn (`game/View/Mascots.cs` väljer vad de gör, `Mascot.cs` går och ritas), går inte att välja och kan inte skadas.

- *En katt per Torp och en hund per Storgård*, i alla matcher och uppdrag där lägret är med. Där Holger bara skickar folk har Major ingen gård, och håller till på sin sida av snåret.
- *Det viktigaste först*: förlusten, faran, en varning, kafferasten, snåret, rådet i uppdraget, och sist livet på gården. En syssla varar i 65 sekunder, sömnen i två omgångar. En katt som springer runt hela tiden är inte en katt.
- *Rådet får en avsändare.* Är ett hus inringat med rödpenna sitter hen vid det huset. En varning gäller i 40 sekunder också om felet hinner rättas till på vägen, annars vänder de i dörren. Gäller rådet något som inte är byggt finns ingen plats att gå till, och då lever de sitt liv.
- *Snåret* är var tolfte omgång i en vanlig match, första gången efter sex och en halv minut, och varannan i uppdrag 7. De sitter vid snårets nedre kant, där det är smalast. Drängar som bara väntar på bussen stör inte; slagsmål gör det.
- *Lika varje gång.* Platsen följer av tillståndet, ticket och matchens frö, och de går ett steg per tick. Ett laddat spel ställer dem på plats direkt, så just den omgången kan bli en annan än när det sparades.
- *Lite större än de andra djuren* (skala 0,74 och 0,66 mot 0,42), annars är Sixten tretton punkter hög i normal zoom. Sittande, liggande och sovande är egna figurer på samma rigg (`art/animals/sixten_major.py`).
- *Ett klick på den egna* gör samma sak som ett klick på porträttet. Soldater går före, så att en grupp aldrig blir svår att välja.
- Uppdrag 7 har en rad till, när de två sätter sig. Sparade spel i det uppdraget går inte att ladda.

## 2026-12-23: Förädlingen

- Aron bad om en genomgång när spelet var klart första gången: fel, om det kan bli bättre, om det är roligt, och ändringar utanför designdokumentet. Han kan inte speltesta själv på länge.
- Tre spelare i dagboksform (`docs/granskning/dagbocker.md`) fann att en vanlig match är tom i 26–37 minuter och sedan avgörs på en till två minuter, att en gåsräd vid minut 29 vinner mot datorn på svår, att hallonen inte spelar någon roll, att Sixten och Major bara är porträtt, och att lägren känns lika i fyrtio minuter. Rösten och kafferasten är det som fungerar bäst, och uppdrag 7 (Hallonsnåret) är spelets bästa stund.
- Stegen F0–F8 står i implementationsplanen. Ordningen: först det som känns orättvist och är billigt (F1), sedan det som gör en vanlig match levande (F2, F3), sedan spelets ansikte och humor (F4, F5), slutet och lägren (F6), och sist mätning, speltest och film.
- Det som inte ändras: reglerna för ekonomin, stridens grund och kampanjens uppdrag, som speltesten har fått att fungera.

## 2026-12-23: Efter fjärde speltestet

Uppdrag 7, 9 och 10 spelade genom gränssnittet sedan de gjordes om. De gick att vinna, men 9 och 10 kostade den som följde råden hela armén en gång på vägen. Spelningarna står i `docs/speltest.md` (Fjärde omgången).

| | 7 Hallonsnåret | 9 Kaffebrist | 10 Total mobilisering |
| --- | --- | --- | --- |
| Vågor, minut | 0, 9, 14 och 17 (förut 16) | 8, 13 och 17 (förut 8, 14 och 19) | 12, 17 och 25 (förut 10, 19 och 28) |
| Vågornas storlek | 5, 5, 5 och 7 (förut 5, 5, 6 och 8) | som förut | som förut |
| Vakt | | 8 räfsor, 5 ur gardet, 2 slangbellor (förut 8, 8 och 3) | 8 räfsor, 4 ur gardet, 3 slangbellor, en vedtrave (förut 8, 6, 3 och två) |
| Från början | räfsorna står vid Logen | utrustning till fyra ur gardet, tio bröd till | 18 kaffe, 20 ved och 40 bröd till |

- *Anfallet kommer sist.* Rådet att gå mot pallen och boden sägs först när den sista vågen är borta, och spelplanerna anfaller tidigast minut 18 och 27. Den som följde det gamla rådet mötte vakten och en våg på samma gång, och gården stod tom.
- *Därför är vågorna tätare* i 9 och 10: tiden efter den sista vågen är till för att samla sig, inte för att vänta.
- *Nybörjarplanen turas om* i smedjan och snickarboden, bygger en smedja till (9) och en bod till (10), för det säger råden nu. `CampaignTests` kräver att den har mer än hälften av sitt folk kvar med de tre fröna.
- *Högst sexton råd* i uppdrag 9 och 10 i stället för tretton.

Regler och enheters värden är orörda, och `RulesVersion` också. Sparade spel i de tre uppdragen går inte att ladda.

## 2026-12-23: Actions där det ger något

- Aron: minuterna är gratis (repot är publikt), så Actions får användas om det ger fördel i fart eller täckning.
- Testerna körs nu också på macOS, och på main efter en sammanslagning. Spelet ska gå mellan Windows och Mac, och kontrollsummorna hade aldrig räknats på en Mac.
- Exporten körs i Actions (`.github/workflows/export.yml`, för hand): Godot och exportmallarna hämtas till Actions maskin, programmen för Windows och Mac byggs med `tools/exportera.py` och provstartas utan fönster på var sin plattform.
- Windows-körningen av testerna är fortfarande borta: den gör samma sak som de lokala.

## 2026-12-23: Tester lokalt, så lite GitHub Actions som möjligt

- Aron vill undvika Actions-minuter och köra testerna lokalt. Repot är publikt, så minuterna har inte kostat något, men det senaste dygnet gick 58 körningar med Linux och Windows var.
- Alla tester körs lokalt på Windows innan något slås ihop. Actions kör nu bara testerna på Linux, och bara för pull requests som rör `sim/`, `net/`, `data/` eller testerna, eftersom det är det enda som inte går att köra lokalt: att kontrollsummorna stämmer mellan plattformarna.
- Borta: körningen vid push till main, Windows-körningen och bygget av spelets C#-kod (det byggs lokalt).

## 2026-12-23: Efter tredje speltestet (O7)

Felen utanför gränssnittet som tredje speltestet hittade, och ett till som syntes på vägen.

**Uppdrag 7, 9 och 10** var vunna innan motståndet kom. Nu kommer vågorna medan man bygger, vakten är starkare, och det uppdragen inför står bland målen:

| | 7 Hallonsnåret | 9 Kaffebrist | 10 Total mobilisering |
| --- | --- | --- | --- |
| Mål | tio burkar sylt, snåret i 12 minuter (förut 8), tio rutor gärdsgård | tio höns ur logen, mjölkpallen | en vedkatapult, fem gäss, tre anfall tillbakaslagna, boden |
| Vågor, minut | 0, 9, 14 och 16 (förut 0, 18 och 28) | 8, 14 och 19 (förut 14 och 28) | 10, 19 och 28 (förut 26, 40 och 54) |
| Vågornas storlek | 5, 5, 6 och 8 man | 4 och 7 räfsor, sedan 2 ur gardet och 2 ryttare | 8 räfsor; 5 ryttare; traktor, 6 ryttare och 6 ur gardet (som förut) |
| Vakt | | 8 räfsor, 8 ur gardet, 3 slangbellor, vedtrave och hund (förut 6 räfsor, 4 ur gardet och hunden) | 8 räfsor, 6 ur gardet, 3 slangbellor, två vedtravar och hund (förut 8 räfsor) |
| Spelplanen, före | 12 minuter, 13 kvar, 4 förlorade | 18, 15–21 och 6–12 | 16–17, 17–22 och 1–6 |
| Spelplanen, nu | 18 minuter, 16 kvar, 4 förlorade | 22–32, 24–28 och 16–24 | 29–33, 28–38 och 23–28 |
| Den nya spelaren (`_ny`), nu | 20 minuter, 15 kvar, 9 förlorade | 25–32, 15–20 och 40–48 | 33–42, 28–33 och 20–61 |

- *Bäcken i uppdrag 7* är ny. Den stänger öster om snåret utom på gräset, som tio rutor gärdsgård räcker över, och på bron där landsvägen går. Bron går inte att stänga: fienden får gå runt. Gärdsgården är alltså till nytta på riktigt, men den vinner inte uppdraget ensam.
- *Målen räknas upp rent ut* i stället för att det nya bara lönar sig. Övervägt och inte gjort: grannens bod inne i en stängd gärdsgård, så att bara katapulten kommer åt den. Muren stänger också för grannens egna bärare.
- *Uppdrag 10 går inte att vinna före minut 28*, när den tredje vågen kommer. Den ska slås tillbaka också av den som tar boden tidigt.
- Grannen i uppdrag 10 blir inte hungrig (`fed`), annars hade vakten gett upp av sig själv runt minut 25. Mjölkpallens vakt får inget kaffe, och efter tre raster är den svag. Det är meningen: det är kaffebrist, och den som väntar får det lättare.
- Gårdarna i 9 och 10 har fått en bagarstuga, en åker och en vedbod till, 9 ett kafferep vid fronten och två bärare, och 10 en skogshuggarkoja och sex bärare till. Uppdragen är längre, och maten tog slut runt minut 15.
- *Den som skyndar sig* i uppdrag 9 och går med 16 man vinner tidigast efter 16–17 minuter och förlorar fler än hen har kvar, eller får försöka igen. Två vågor har kommit då.
- Spelplanerna går till anfall strax efter kafferasten, och Sixten säger det. Den som går två minuter före rasten blir stående framför vakten.

**Nog av utrustning.** `gear_enough` i `units.json` säger hur mycket som får ligga färdigt på gården, räknat i logen, förråden, husen och hos bärarna: sex av varje sak som en rekryt bär och en till för varje rekryt som väntar, tjugo syfingerborgar, två katapulter och en traktor. Sedan gör husen inga fler, och de begär inte heller järnet och brädorna till dem. Panelen säger "Väntar tills fler behövs". Förkastat: att bara sänka `logen_stock`. Då fylls verkstan och boden i stället. Det ett uppdrags mål räknar har ingen gräns.

**Veden i logen** släpps in när den första katapulten bärs dit, så att den rullar ut laddad. Förut släppte spärren först när katapulten rustades. Den som själv har klickat på låset får ha det som hen vill, också med ägg och kart.

**Surrogat på rasten.** Finns inget kaffe på gården tar kaffedrängen surrogat. Den som får det tappar 5 i humör (`surrogate_mood`) i stället för 20 och står inte still en minut till. Kaffet räcks först. Bara kaffedrängen bär surrogatet, det ställs inte på kafferepet.

**Kaffedrängen** äter ur sin egen bricka vid 60 procent av humöret, som han bjuder de andra. O1:s beslut gällde bara vid 30. Han går inte hem långväga när en enda portion fattas, bara när hälften är borta.

**Marschen.** Grupper som får samma order i samma tick går i den långsammastes takt. Den som ser en fiende springer fram, och en ny order bryter upp marschen. Det gäller spelaren, datorn och vågorna. Ordern i sig är oförändrad.

**Hönorna fastnade vid logens dörr.** De gick hem när hälften av skotten var borta, men ett ägg är tio skott och fick plats först när alla var slut. De stod kvar tills de gav upp av hunger. Nu tar de ett ägg och låter resten vara.

**Mätt** dator mot dator på Grannarna, normal, högst 120 minuter, ovanpå K1c:

| Mått | K1c, 400 matcher | Nu, `dator 400 normal --minuter=120` | Nu, 2 400 matcher |
| --- | --- | --- | --- |
| Torpet, Storgården, oavgjort | 50,3, 49,5, 0,3 % | 53,3, 46,5, 0,3 % | 50,2, 49,4, 0,4 % |
| Startplats 1 och 2 | 49,3 och 50,5 % | 45 och 54,8 % | 47,6 och 52 % |
| Slut inom 45–75 minuter | 90,3 % | 92,5 % | 92,6 % |
| Matchens första anfall | 28,1 soldater, minst 26, tidigast minut 42 | 27,7, minst 26, tidigast minut 42 | 27,7, minst 26, tidigast minut 40 |

**Drängen går 1,15 rutor per sekund** i stället för 1,1. Med 1,1 vann Torpet 56,8 procent av 800 matcher: kavalleriet är Storgårdens och kommer inte längre fram före de andra, och hönorna och surrogatet är Torpets.

**Marschen för sig**, 1 600 matcher med samma frön och samma regler i övrigt: den som anföll först vann 38,8 procent utan den och 41,9 med den, så datorns anfall blev inte sämre. Torpet vann 44,2 procent utan den och 50,6 med.

**De andra kartorna** (`startplatser alla 200`):

| Karta | Plats 1 / 2 | Torpet |
| --- | --- | --- |
| Slätten | 48 / 51,5 | 49,5 % |
| Myrbäcken | 48,5 / 51,5 | 48,5 % |
| Skogstjärnen | 51 / 47,5 | 56 % |
| Hallonbacken, fyra gårdar | 26,5, 22,5, 19,6 och 27 | 33 % |

På Hallonbacken har Torpet det svårare än förut: 33 procent av 204 matcher mot 40 i K1c, utanför de 40–60 som gäller där. Mätt med `--minuter=120` i stället för 180, och 4 procent blev oavgjorda. En snabbare dräng hjälper Storgården på alla kartor. Det är inte rättat.

Brödgården svarar ja, och alla uppdrag vinns av sina spelplaner med tre frön. `Replay.RulesVersion` är 15, så äldre sparfiler går inte att ladda.

## 2026-12-23: Lika bra från båda sidor (K1c)

**Datorn, folket och soldaterna räknar spegelvänt i kartans östra halva** (`GameState.IsInTheEast`). Där två rutor eller vägar är lika bra tog alla förut den västra. Det gäller nu gårdens egen sida:

- *Husen:* `FindSpot` letar från öster till väster i öster, och avståndet räknas till mitten av huset och åkerns rutor i stället för till det övre vänstra hörnet. På en speglad karta hamnar alla byggordningens hus spegelvänt (`MirroredComputerTests`). Åkerns rutor och dörrarna ligger kvar till höger; det är reglerna.
- *Striden:* placeringen räckte inte. Med spegelvända hus vann den östra gården fortfarande 53 procent, och två lika arméer på ett tomt fält gav 57,5 procent åt den västra (400 strider). En soldat tog alltid den västra av två lika nära rutor intill fienden, och ledaren stod alltid på samma flank. Nu ger 3 000 strider 50,1 procent (`MirroredBattleTests`).
- *Vägarna och samlarna:* `Pathfinder` och `NearestTile` tar emot `mirrored`.

**Datorn har en egen smak.** Bland platser där den ena är högst en ruta sämre väljer ett slumptal som dras när matchen börjar (`ComputerState.Taste`). Utan den var gården likadan i varje match på en karta, och en flyttad ruta avgjorde i stället vilket läger som vann där: Torpet fick mellan 30 och 72 procent på samma karta med en äng flyttad. En människas gård har ingen smak.

**Lika nära grannar** avgörs av ett slumptal per spelare (`Grudges`). Datorn står fast vid sitt val hela matchen.

**Provet:** de gamla, exakt speglade kartorna, och en dunge, äng, stenbacke eller tjärn flyttad två till tre rutor på båda sidor. 200 matcher var, samma frön, slumpen ±7.

| Karta | Varianter | Plats 1 före | Plats 1 nu | Torpet före | Torpet nu |
| --- | --- | --- | --- | --- | --- |
| Slätten | orörd och 7 flyttar | 30–54 % | 51–61 % | 41–57 % | 44–55 % |
| Myrbäcken | orörd och 7 flyttar | 34–64 % | 42–48 % | 39–57 % | 45–54 % |
| Skogstjärnen | orörd och 7 flyttar | 42–66 % | 46–55 % | 36–62 % | 54–59 % |

En flyttad form ändrade förut vinstandelen per plats med upp till 20 procentenheter, nu med högst 9. Skillnaden mellan två mätningar på 200 matcher är av slumpen upp till 10. Snittet för plats 1 över alla 24 är 49,8 procent. Den som låg längst från mitten, Slätten med tjärnen flyttad och 61 procent, gav 49 procent på 400 nya matcher, och den orörda Myrbäcken gav 49 i stället för 42.

**Kartorna är landskap igen.** En form i kartfilen kan ha en egen `symmetry`, och `none` ritar den en enda gång. Marken inom tolv rutor från varje stuga är speglad ruta för ruta, och skogen, stenen, ängen och tjärnen som gården börjar med likaså. Mitten, kanterna och hörnen är olika. `SkirmishMapTests` kräver det, och att ingen gård har mer än en tredjedel mer glänta, skog, sten eller skrot än en annan, att gränsen ligger mitt på vägen till grannen (45–55 procent) och att det är lika långt till hallonen (10 procent).

**Mätt** dator mot dator på normal med `RulesVersion` 14:

| Karta | Matcher | Plats 1 / 2, K1b | Plats 1 / 2 | Torpet | Större mätning, plats 1 / 2 | Torpet |
| --- | --- | --- | --- | --- | --- | --- |
| Slätten | 200 | 51 / 49 | 46,5 / 53 | 50 % | 52 / 47,4 (800) | 51 % |
| Myrbäcken | 200 | 50 / 50 | 45,5 / 54,5 | 52,5 % | 50,1 / 49,1 (800) | 54,3 % |
| Skogstjärnen | 200 | 48 / 52 | 50 / 49,5 | 53,5 % | 51,8 / 47,9 (800) | 53,1 % |

| Fyra gårdar | Matcher | Nordväst | Nordost | Sydost | Sydväst | Torpet |
| --- | --- | --- | --- | --- | --- | --- |
| Hallonbacken, K1b | 120 | 18 % | 33 % | 28 % | 21 % | 43 % |
| Hallonbacken | 120 | 34 % | 18 % | 22 % | 26 % | 43 % |
| Hallonbacken, andra frön | 240 | 31 % | 18 % | 25 % | 26 % | 38 % |

Kommandona är `startplatser alla 200` och `startplatser hallonbacken 120 --minuter=180`.

**Grannarna** (`dator 400 normal --minuter=120`; terrängen är orörd):

| Mått | Frö 0 | Frö 700000 |
| --- | --- | --- |
| Torpet, Storgården, oavgjort | 50,3, 49,5, 0,3 % | 48,8, 50,8, 0,5 % |
| Startplats 1 och 2 | 49,3 och 50,5 % | 48,3 och 51,3 % |
| Slut inom 45–75 minuter | 90,3 % | 90,8 % |
| Matchens första anfall | 28,1 soldater, minst 26, tidigast minut 42 | 27,9 soldater, minst 26, tidigast minut 41 |

**Mjölkpallen** byggs strax efter ladugården i `dator.json`. Med den och de andra ändringarna här vann Storgården 54 mot 45,5 procent på Grannarna och 55,5 mot 44,5 på Slätten, så drängen går 1,1 rutor per sekund igen i stället för 1,13. Farten avrundas till hela steg per tick: 110 till 112 i `professions.json` är samma fart, och 113 och 114 nästa. Ett steg är ungefär fem procentenheter, så lägren går inte att ställa finare med den.

**Det som är kvar:**

- Vinstandelen per läger följer fortfarande kartan. Tre rutor närmare äng på Skogstjärnen och två rutor på Myrbäcken sänkte Torpet från 60 och 59 procent till omkring 54.
- På Hallonbacken vinner Torpet 40 procent räknat på alla 360 matcherna, precis på gränsen. Närmare eller längre till skogen, stenen, ängen och grannen gav 34–42 procent, så det beror troligen på matcher med fyra gårdar och inte på kartan. Nordost vinner också minst ofta, inom det tillåtna.
- Dörren på ett hus som är två rutor brett ligger till höger om mitten på båda sidor. Dörrarna i öster ligger därför en tredjedels ruta längre från grannen i snitt. Det syns inte i vinstandelen.

Alla uppdrag vinns av sina spelplaner med tre frön. Minst marginal har Kaffebrist: 15–24 soldater kvar och 4–15 förlorade. Brödgården svarar ja. `Replay.RulesVersion` är 14, så äldre sparfiler går inte att ladda.

## 2026-12-23: Tredje speltestet

Vad som rättades står i `docs/speltest.md` (Tredje omgången). Besluten bakom:

- **Målets plats syns på kartan.** Ett hus som ska tas är inringat med rödpenna och en plats som ska hållas har ett streck runt sig, på kartan och på minikartan, från början till dess det är gjort. Det är målet och inget råd, så det syns också med pratet avslaget.
- **Ett råd är följt för gott** när det en gång har varit följt, också om det var gjort innan rådgivaren hann säga det.
- **Uppmaningen att anfalla** räknar alla soldater som har fått utrustning (`rustade`), inte bara räfsorna.
- **Råden viker undan för en strid** som syns på skärmen. Varningarna gör det inte.
- **Närmaste råvara** är inringad på minikartan bara medan man håller i ett hus som behöver den.

## 2026-12-23: Efter andra speltestet (O6)

De fyra felen utanför gränssnittet som andra speltestet hittade, och rådgivarens minne.

**Hus som turas om** gör bara det gården har nytta av, och det som behövs först (`sim/Buildings/GameState.Turns.cs`):

- *Nytta*: varan går till ett hus, en enhet eller ett yrke som lägret får och uppdraget har låst upp, till ett av uppdragets mål, eller in i ett annat recept som är till nytta. Torpets snickarbod gör inga trälansar, Storgårdens smedja inga syfingerborgar, och i uppdrag 6 gör ingen det. Huset begär inte heller varorna till de andra recepten.
- *Behövs*: det finns färre än fem på gården, eller mindre än husen och byggena väntar på. Målens varor behövs alltid.
- Det som det finns nog av görs bara när inget av det som behövs kan göras. Ligger brädan till högaffeln i boden väntar smeden på den i stället för att göra lock av det sista järnet.
- Samma regel gäller för bärplockaren och för vad bonden sår. Den som själv väljer ett recept får det, också om det är onödigt.
- Panelen låter en välja "turas om" i alla hus med fler än ett recept igen.

**Mjölkpallen:** mejeribilen kommer klockan sex varje morgon utom på söndagen och köper all mjölk som står på pallen, högst tio, en kopp per mjölk (`morning_trades` i `buildings.json`). Förut var det en kopp för två mjölk, en gång om dagen. Lanthandeln vill fortfarande ha två mjölk för koppen och kräver en handlare. En pall ger upp till 60 koppar i veckan (en timme) i stället för sex; en gård dricker runt hundra på en match. Bilen väntar inte: mjölken ska stå där klockan sex. Ändrar beslutet från fas 2 om "när dagen börjar", eftersom bilen annars åkte med den första flaskan.

**Kaffedrängen** räcker till tio man, och två till tjugo:

| | Före | Nu |
| --- | --- | --- |
| Koppar på brickan | 4 | en till var och en i armén som ingen annan dräng bär till, minst 4 och högst 10 (`tray_coffee`) |
| Portioner mat | 4 | 4 |
| Räcker till dem som står | intill | inom två rutor (`serve_radius`) |
| Två drängar | gick till samma man | går åt var sitt håll |
| Hungrig dräng mitt i rasten | gick och åt | bjuder först |
| Sista minuten före rasten | gick hem efter mer | stannar om han har kaffe |
| Hämtar kaffe | i förråden | i förråden, Lanthandeln och på mjölkpallen |

Rasten är fortfarande en minut. Tio koppar till en ensam dräng från början vore fel: kaffet betalar också eleverna, så han tar inte mer än det finns soldater. Designdokumentet säger fyra koppar; det är ändrat här och i `produktionskedjor.md`.

**Värden kan försvinna.** Den första av de andra blir värd och matchen går vidare från samma steg, med datorn på den gamla värdens gård. Hur det går till står i `net/README.md`. Säger värden hej då tar det någon sekund. Dör värdens dator väntar de andra först i 30 sekunder, lika länge som värden väntar på dem, så att den som bara har ett dåligt nät inte tappar sin plats. Provat med 1 600 slumpade matcher i minnet, där värden försvann mitt i ett steg, och i vissa av dem den nya värden också, och med tre riktiga processer (`natprov.py --fall vardgar` och `varddod`). `NetCodec.ProtocolVersion` är 2.

- *Det som krävs:* de andra måste nå den nya värden på port 7958 plus dess plats i lobbyn. I Tailscale, ZeroTier och på samma hemmanät går det. Har bara den första värden öppnat en port i sin router når ingen någon annan; då spelar var och en vidare för sig själv mot datorn, från samma läge. Att ta sig förbi det kräver en server mellan spelarna, och det är förkastat.
- *Med två spelare* spelar den som är kvar vidare mot datorn, som när gästen går.
- Tar matchen ändå slut för att förbindelsen gör det sparas reprisen (`avbruten_…`), och beskedet säger var.

**Rådgivaren minns efter en laddning.** Att ladda är att spela upp reprisen, och rådgivaren lyssnar nu medan det sker. Sparfilen är oförändrad.

**Mätt** dator mot dator på Grannarna, normal, högst 120 minuter:

| Mått | Före, 800 matcher | Nu, 800 matcher | `dator 400 normal --minuter=120` |
| --- | --- | --- | --- |
| Torpet, Storgården, oavgjort | 47,6, 52,1, 0,2 % | 48,4, 51,5, 0,1 % | 49,8, 50,3, 0 % |
| Slut inom 45–75 minuter | 91,8 % | 92,8 % | 92,5 % |
| Soldater utan kaffe per match, Torpet | 1,1 (6 % av dem som hade rast) | 0,9 (5 %) | |
| Soldater utan kaffe per match, Storgården | 2,9 (15 %) | 1,3 (7 %) | |
| Kaffe från pallen per match | 0,8 | 2,2 | |
| Matchens första anfall | | | 27,7 soldater, minst 26, tidigast minut 41 |

På de andra kartorna vann Storgården 55,5 procent på Slätten, 51 på Myrbäcken och 52,5 på Skogstjärnen (200 matcher var, slumpen ±7).

De två första kolumnerna är mätta med delvis olika frön. Slumpen ensam ger ungefär ±3,5 procentenheter på 800 matcher. Datorn har sällan nytta av pallen: den bygger den runt minut 55, och matchen är slut runt 60. Pallen är till för den som spelar. Vill man att Storgårdens dator också ska använda den ska den flyttas till strax efter ladugården i `dator.json`, och lägren mätas om.

Brödgården svarar ja, och alla uppdrag vinns av sina spelplaner med tre frön. Minst marginal har Kaffebrist: 15–21 soldater kvar och 6–12 förlorade. `Replay.RulesVersion` är 13, så äldre sparfiler går inte att ladda.

## 2026-12-23: Rättvisa startplatser (K1b)

**Speglade i stället för vridna.** Marken var redan lika för alla, men husens dörrar vetter alltid åt söder. På en vriden karta hade den ena gården dörrarna mot grannen och den andra bort från den. Slätten, Myrbäcken och Skogstjärnen är nu speglade i sidled (`mirror`) och Hallonbacken i sidled och i höjdled (`mirror_both`). `half_turn` och `quarter_turn` finns kvar i formatet. Grannarna har fått namn och beskrivning i menyn; terrängen är orörd.

**Mätt** dator mot dator på normal, lägren lika ofta på varje plats, med `RulesVersion` 12 (före: 10):

| Karta | Matcher | Före, plats 1 / 2 | Nu, plats 1 / 2 | Torpet före | Torpet nu |
| --- | --- | --- | --- | --- | --- |
| Slätten | 200 | 70 / 30 | 51 / 49 | 58 % | 45 % |
| Myrbäcken | 200 | 79 / 20 | 50 / 50 | 57 % | 55 % |
| Skogstjärnen | 200 | 41 / 59 | 48 / 52 | 65 % | 48 % |
| Grannarna (orörd) | 200 | 49 / 51 | 46 / 54 | 52 % | 46 % |

| Fyra gårdar | Matcher | Nordväst | Nordost | Sydost | Sydväst | Torpet |
| --- | --- | --- | --- | --- | --- | --- |
| Hallonbacken före | 120 | 10 % | 10 % | 43 % | 37 % | 33 % |
| Hallonbacken nu | 120 | 18 % | 33 % | 28 % | 21 % | 43 % |

Kommandot är `dotnet run --project sim.cli -c Release -- startplatser alla 200` (Hallonbacken med `--minuter=180`). Slumpen ensam ger ungefär ±7 procentenheter på 200 matcher. Siffrorna är mätta med andra frön än de som kartorna valdes med, och på nyare regler. `RulesVersion` är oförändrad: en repris har kartan med sig.

**Spegling räckte inte ensam.** Den första speglade Myrbäcken gav 65 mot 35 (400 matcher), och det var den västra platsen som vann, oavsett vilken spelare som stod där. Datorn placerar nämligen inte husen spegelvänt:

- `FindSpot` och `NearestTile` letar från väster till öster och behåller den första av två lika bra platser. Den västra gården får då husen bort från grannen, den östra mot grannen.
- Åkerns odlingsrutor ligger alltid till höger om huset, och `CanPlace` och `Roomy` räknar med det.
- Avståndet räknas till husets övre vänstra ruta och inte till dess mitt, och dörren på ett hus med jämn bredd ligger till höger om mitten.

Därför hamnar till exempel logen på olika ställen i väster och öster. Det är den troliga förklaringen till att några rutors flytt av en skog, en äng eller landsvägen ändrade vinstandelen med tio procentenheter eller mer. I värsta fall räckte en ruta: på en provad version av Myrbäcken gav stugan på x 15 i stället för x 14 17 mot 82 i stället för 53 mot 47 (120 matcher var). Kartorna är valda bland slumpade varianter tills de var jämna. **De är alltså jämna med dagens regler och dagens datorspelare, och ska mätas om när någon av dem ändras.** Marken är lika för båda oavsett.

**Förslag, inte gjort här** (det ändrar reglerna och hör till `sim/Ai`): låt datorn räkna i gårdens egna riktningar. Är stugan i kartans östra halva letar `FindSpot` och `NearestTile` från öster till väster, avståndet räknas till husets mitt, och jämna bredder avrundas åt andra hållet. Åkern behöver kunna ha sina rutor till vänster om huset, som ett val när den ställs ut. Ett test kan då bygga en gård på varje sida av en speglad karta och kräva att husen står spegelvänt. Med fyra gårdar finns ett fel till: är två grannar lika nära anfaller datorn alltid den med lägst nummer (`EnemyBuildingToTake`). På den vridna Hallonbacken var alla lika nära, så de två norra blev allas mål och vann tio procent var. Nu är det kortare i sidled än i höjdled, så att gårdarna möts två och två. Lika avstånd borde ändå avgöras med slumpgeneratorn.

**Lägren:** Torpet vinner oftare när skogen och ängen ligger långt från stugan. På Grannarna steg andelen från 52 till 69 procent med Slättens glesa skog och till 66 med dess ängar (400 matcher var, `RulesVersion` 11). Båda finns nu inom tio rutor från stugan på de tre kartorna.

## 2026-12-23: Efter speltestet (O5)

Det som hittades i kärnan, datan och uppdragen när någon spelade spelet för första gången.

**Utebliven kaffe** kostar 20 humör och gruppen står still en minut till, som förut, men räknas inte längre som strid: ingen dubbel hunger och ingen medalj.

**Kafferasten kommer med kaffedrängen.** I uppdrag 5–7 är han låst, och ingen annan kan bära kaffet. Då är det ingen rast. Den visade sig vara det som avgjorde uppdrag 5: andra vågen kom klockan tio, mitt i rasten, när ingen fick gå och alla just hade tappat en tredjedel av sitt humör.

**Stigarna och byggena delar på hantlangarna.** Finns det en planerad stig trampar en av dem den, närmaste rutan först, och de andra bygger. Sju rutor stig som drogs medan elva hus väntade var klara efter 43 sekunder i stället för 8–15 minuter.

**Turordningen hos bärarna** (ändrar O4): betalningen för *nästa* elev i Lillstugan, kaffet och verktyget, går före byggplatserna. Det är två turer per elev, så byggena märker det knappt. Resten av kön betalas efter byggena som förut. Handlaren börjar 25–41 sekunder efter att hen har beställts, i stället för 79–149, och Lillstugan står inte tom mellan eleverna. Det gäller så länge spelaren inte har valt en prioritet för huset. Att låta alla höga hus gå före byggena är fortfarande förkastat.

**Vem som valde prioriteten:** `Building.IsPriorityChosen`. Staplarna är bleka när huset har sin egen och fyllda när spelaren har valt. Det första klicket ger alltid hög, och sedan låg, vanlig och hög igen.

**Man kan inte bygga fast sig.** Den som började med logen och sågboden hade noll brädor och noll sten efter en timme. Två regler:

- Väntar en byggplats på brädor eller sten som gården varken har eller gör, gör en ledig hantlangare det för hand vid förrådet, en minut styck (`hand_seconds` i `buildings.json`). Bara det som saknas, så det lönar sig aldrig att hoppa över sågboden. I samma läge är kojan nu klar efter 8,5 minuter och stenröjarboden efter 9.
- Den första handlaren kommer utan betalning när kaffet eller verktygen är slut, och går då först i kön. Den som gav startförrådets två koppar till bärare kunde annars aldrig köpa mer.

Rådgivaren säger till i båda fallen, och vad som behövs. Förkastat: att bara varna innan det sista materialet går åt (den som inte lyssnar sitter ändå fast), och material tillbaka vid rivning (emot O4 och förebilden).

**Uppdragen.** En spelplan som vinner knappt betyder att en människa förlorar. `CampaignTests` kräver nu fler soldater kvar än förlorade, och uppdrag 5, 8 och 10 har en andra spelplan (`gassen_ny` och så vidare) som följer Sixtens råd sent och tittar till armén var tjugonde eller trettionde sekund. Den ska också vinna, med tre frön.

| Uppdrag | Före | Nu | Spelplanen: kvar och förlorade | Den nya spelaren |
| --- | --- | --- | --- | --- |
| 5 Gässen | 20, 20 och 15 + 10 gäss | 10, 15 och 10 + 5, minut 7, 10 och 13 | 12 och 24 → 15 och 1 | 8 kvar, 1 förlorad, med bara tio räfsor |
| 8 Fläskkavalleriet | 2, 3 och 4 ryttare, minut 11, 18 och 26 | samma antal, den första minut 12 | 7 och 20 → 18–21 och 2–5 | 13–15 kvar, 2–4 förlorade |
| 10 Total mobilisering | granne på normal | granne på lätt, samma förstärkningar | 18 och 5 → 19–20 och 3–4 | vinner på 37–39 minuter, 13–23 kvar och 9–18 förlorade |

- I 8 och 10 låg mer i boden än den rymmer (219 och 284 av 200), så gården stannade av sig själv efter tio minuter: inget överskott fick plats. Förråden är nu under taket, uppdrag 10 har två bodar, och båda har ett kafferep nära fronten och en vedbod till. Tidigare gick soldaterna hem av hunger innan sista vågen kom.
- Uppdrag 10 väntar inte: en långsam spelare mötte förut en full armé vid minut 35. Sixten säger nu till om mer mat, och att gå till anfall med ett tjugotal man i stället för trettio.
- Den som inte gör något förlorar fortfarande: uppdrag 5 efter 7,8 minuter, 8 efter 20 och 10 efter ungefär 50.

**Balansen:** kaffet före byggena hjälpte Torpet lite (54 procent av 1 200 matcher mot 52 före). Drängarna går därför 1,13 rutor per sekund i stället för 1,1. Mätt med `dator 400 normal --minuter=120`:

| Mått | Före | Nu |
| --- | --- | --- |
| Torpet, Storgården, oavgjort | 52,5, 47, 0,5 % | 49, 50,8, 0,3 % |
| Slut inom 45–75 minuter | 90 % | 91,5 % |
| Matchens första anfall | 28,1 soldater, minst 26, tidigast minut 40 | 27,5 soldater, minst 26, tidigast minut 40 |

Brödgården svarar ja, och de första bröden kommer i minut 26 i stället för 31. `Replay.RulesVersion` är 12, så äldre sparfiler går inte att ladda.

## 2026-12-23: Puts av vyn

**Minikartan** är en skifteskarta: laveringar på papper målade av en shader (`skifteskarta.gdshader`), och tecken, stigar och tomtgränser i bläck (`MapSheet`). Egna hus är knappnålar, grannens kryss i blyerts, varje grupp har en vimpel. Kartbilden i Nytt spel och i lobbyn ligger på samma blad. Marken ses över var 25:e tick och målas bara om när den har ändrats.

**Gången räknas på sträckan, inte på klockan.** Allt annat är tecknat i tolv bilder i sekunden, men en fot som står still i bilden medan kroppen rör sig glider. Därför får benen byta bild så ofta som sträckan kräver. Det finns tre gångarter, `ga`, `lunka` och `spring`, och figuren tar den första där benen inte går fortare än två och ett halvt varv i sekunden. På en stig springer pysslingen och drängen lunkar. Hönsen är för snabba för sina ben och får glida lite.

**Den som arbetar ute** ställs av vyn där arbetet görs (`FieldWork`): vid stammen, stenen, busken eller strandkanten, upp till en ruta från rutans mitt. Simuleringen vet inget om det. En gran som fälls faller från den som högg.

**Efter ett tick** flyttas folket i samma bildruta. Marken och husen tas i nästa, och högar och djur ses över var tredje tick, så de kan släpa några tiondelar. Husens bilder läses i bakgrunden när bygget ställs ut.

**Stigar och murar.** Varje upptrampad ruta ritas som stig. Två stigar tätt intill varandra blir en bred. Det glesa nätet från V1 är borta: stigar nära nätet blev osynliga, och den som hade dragit dem såg pinnar och sedan ingenting. Kring en tät gård ser det nästan likadant ut som förut. Stengärdsgården ritas bara mellan två ägares mark, inte mot mark utan ägare; en planerad stig byter ägare och fick annars en mur runt sig.

**Husen som liknade varandra:** snickarboden är omålad med tegeltak och en jättestor stol på nocken, skrotboden på Storgården har rostigt tak med ett kugghjul. Stommarna har fått en sak från det färdiga huset, som markisen, sågklingan eller en höna på nocken.

## 2026-12-22: Speltestet

Vad som hittades står i `docs/speltest.md`.

- **Rådet står kvar tills det är följt**, och det rådet handlar om är inringat med rödpenna: knappen, fliken eller huset. Ett klick på Sixten viker undan bubblan eller tar fram den. Pratet slås av i inställningarna, inte genom att klicka på honom: den som ville höra rådet igen stängde av sin lärare.
- **En vanlig match har också råd**, för båda lägren, fram till de första soldaterna. De hör till pratet och tystnar med det.
- **Ett råd som har sagts två gånger släpper fram nästa**, så att den som inte vill dra en stig ändå får höra resten.
- **Varningar ska gå att göra något åt.** Fler bärare nämns inte där ingen kan utbildas, och ett fullt förråd inte medan ett annat har plats.
- **Raden vid musen** på kartan säger varför ett hus inte går att ställa där, och annars vad huset under musen heter och hur det är med det.

## 2026-12-22: Kommandon och händelser (O4)

**Riva.** Som i Knights and Merchants: inget material tillbaka. Byggplatser, gärdsgårdar, staket och stigrutor försvinner genast. Ett färdigt hus tar en halv minut och ritas som ett bygge baklänges. Arbetaren går genast till ett annat hus av sitt slag eller väntar, och bärarna går före allt annat och hämtar det som ligger kvar. Det de inte hinner med är borta. Den som redan bär något till huset bär det till ett förråd. Stugan och mangårdsbyggnaden går inte att riva, och inte heller ett hus som fienden har tagit. En stigruta som någon planerar blir hens egen mark, annars kunde en granne riva den.

**Prioritet** i tre steg, både för varor och för byggmaterial. Turordningen (`Building.Turn`):

1. det spelaren själv har satt högt
2. byggplatser, i den ordning de ställdes ut
3. färdiga hus som är höga från början (`high_priority`: kafferepet, logen, Lillstugan, lanthandeln, uppfinnarverkstan, maskinhallen)
4. andra hus
5. det spelaren har satt lågt

Ett hus som är högt från början går alltså inte före byggplatserna förrän spelaren säger det, och en byggplats är alltid vanlig från början. Provat och förkastat: logens och kafferepets byggplatser först (brädorna gick till kafferepet, sågboden blev aldrig klar och brödgården stannade), och färdiga höga hus före byggplatserna (Torpet vann 57 procent i stället för 52).

**Spärrar i förråd**, per vara: "ta inte emot" (`BlockGood`, som förut inte gjorde något där) och "lämna inte ut" (`HoldGood`). Kaffedrängen följer dem också. En vara som redan är på väg och inte får plats någon annanstans läggs i förrådet ändå, så att bäraren inte blir stående. Låset i förrådsfliken är kvar som det var: det spärrar varan i alla hus som använder den.

**Mata en grupp:** finns det en kaffedräng med mat, på brickan eller i ett förråd, går han till dem med en portion var. Annars går de själva till närmaste kafferep och kommer tillbaka till sin plats. Djuren går alltid själva. Gubben matas inte.

**Kön i Lillstugan:** ett klick tar bort just den platsen. Den som redan lärs upp står kvar. Logen har ingen kö, för en beställning utförs genast, så där finns inget att ta bort.

**Överskottet** hämtas från husen i tur och ordning i alla matcher, inte bara i kampanjen. Bara de egna husen räknas i turordningen.

**Halt** får inte längre gruppen att kliva åt sidan: ankaret sätts mitt i främsta raden och inte hos ledaren på flanken.

**Händelserna** (`GameState.Events`, `sim/Events/README.md`) säger vad som hände i det senaste ticket. De är inte en del av tillståndet och inte med i `Hash()`, men lika på alla datorer. Vem som står vid dörren till ett hus som håller på att tas är däremot tillstånd (`Building.CaptureBy`), för den som laddar ett sparat spel ska också se det.

**Den som äter** sitter kvar vid kafferepet i drygt två sekunder i vyn och kommer sedan ikapp. I simuleringen tar måltiden ingen tid, som förut.

**Mätt efter ändringarna** (`dator 200 normal --minuter=120`): Torpet 54, Storgården 45,5, oavgjort 0,5 procent, 62 minuter i snitt, 92,5 procent inom 45–75 minuter. Brödgården svarar ja, och alla tio uppdragen vinns med tre frön. I Prästen kommer sätter spelplanen lanthandeln lågt när kaffet är köpt; annars tar den veden som köket behöver. `Replay.RulesVersion` är 11, så äldre sparfiler går inte att ladda.

## 2026-12-22: Balansen och datorspelaren (O3)

**Läget, mätt på `grannarna`** (`dotnet run --project sim.cli -c Release -- dator …`, högst 120 minuter):

| Mått | Mål | Resultat |
| --- | --- | --- |
| Vinstandel på normal, 1000 matcher | 45–55 % per läger | Torpet 52,4 %, Storgården 47,4 %, oavgjort 0,2 % |
| Slut inom 45–75 minuter | tre av fyra | 91,8 %, snitt 62 minuter |
| Matchens första anfall | över 20 soldater, efter minut 25 | minst 26 soldater av 4,0 sorter, tidigast minut 42 |
| Lägrets egna enheter | rimlig andel | höns 93 %, katapult 94 %, kavalleri 78 %, traktor 81 % av matcherna |
| Svår mot normal, 400 matcher | fyra av fem | 83,3 % |
| Normal mot lätt, 400 matcher | fyra av fem | 99,8 % |
| Ger upp av hunger före minut 40 | ingen | 0 |

**Fel i striden som avgjorde mer än siffrorna.** De låg i kärnan och är rättade med tester:

- Soldater jagade bärare runt hela gården i stället för att ta den. Nu slås folk bara av den de står intill. Före rättningen slutade 29 procent av 48 matcher inom 45–75 minuter, efter den alla.
- En hel grupp kunde stå på samma ruta och slå. Nu slåss en soldat per ruta, så bredden på en grupp betyder något.
- Skrämsel lades ihop per gås. Nu räknas den värsta källan.
- Den som skjutit slut stod still vid logen. Nu slåss höns och slangbellepojkar på nära håll, och hämtar skott bara om logen är nära och har några.
- Katapultens andra man kunde få en räfsa i samma tick och lämnade en död själ i gruppen.
- Den som kan slå sönder murar stod still när en fiende syntes bakom en stängd mur. Nu går den till muren.
- En grupps riktning räknades från ledaren, som står på flanken. Nu räknas den från mitten.
- Bärare som inte hittade någon väg kunde låsa simuleringen i en evig slinga.

**Datorspelaren:**

- Hus med flera recept gör det som det är ont om, räknat i andel av ett mål per vara (`stock` i `dator.json`), och stannar när det räcker. Samma regel för alla hus. Lanthandeln betalar med det gården har mest av.
- Armén har ett tak per enhet, så att räfsorna inte tar alla rekryter. Taket gäller inte när fem rekryter står tomhänta.
- Anfallet samlas utom synhåll och går mot den närmaste grannens loge först, sedan förråden: utan loge kommer inga nya soldater. En egen loge som är tagen återtas av en grupp hemma, eller av gubben.
- Datorn bygger också vedtravar, hundkojor och en rad gärdsgård och staket med luckor.
- Svårighetsgraderna skiljer sig i takt, antal bärare, hur många hus som byggs medan armén rustar, och om datorn räknar fiendens soldater före anfallet. Ingen får varor gratis.

**Ändrat mot designdokumentet**, med skälet. Alla siffror ligger i `data/`:

| Ändring | Före | Nu | Varför |
| --- | --- | --- | --- |
| Humöret sjunker en enhet per | 9 s (spec 6) | 12 s | Armén begränsades av maten. En arbetare äter nu ungefär så ofta som balansprincip 4 säger |
| Startfolk | 3 bärare | 5 bärare och en fiskare | Tre bärare var flaskhalsen de första 20 minuterna; fiskeboden mättar startfolket |
| Startfolkets humör | alla 100 | 100, 98, 96 … | Annars äter alla samtidigt, och alla går hem samtidigt om bordet är tomt |
| Sängar i stugan och mangårdsbyggnaden | 4 och 6 | 14 och 16 | De som finns från start ska ha en säng |
| Stugans förråd | 30 | 50 | Startförrådet låg över taket, så varningen kom innan spelaren gjort något |
| Kafferepet | 40 av vad som helst | högst 10 av varje sort | Abborren fyllde bordet, och pannkakorna kom aldrig fram |
| Pannkakor och korv per omgång | 2 | 3 | Den bättre maten ska löna sig: 180 humör per omgång pannkakor mot 90 för knäckebröd |
| Surrogatkaffe per omgång | 2 | 4 | Rosteriet kostade mer än det gav. Torpet ska klara sig utan lanthandeln |
| Bärare | alla 1,2 rutor/s, en vara | pyssling 1,5 och en, dräng 1,1 och två | Lägrens olika bärare enligt designdokumentet. Farterna är högre än där, och ställda så att lägren vinner lika ofta |
| Ved per timmer, verktygets pris | 3, 3 ved | 4, 2 ved | Kaffet och verktygen tog all ved efter minut 50 |
| Sågboden, stenröjaren, skrotboden | 25, 30, 30 s | 20, 25, 25 s | Brädor och sten höll tillbaka bygget minut 20–35 |
| En ruta sten, skrot | 6, 12 | 12, 20 | Stenen nära gården tog slut vid minut 60 |
| Granar per fälld | en per två | en per en | Skogen drog sig undan och timret halverades |
| Smedjan | 35 och 30 s | 25 och 20 s | Smedjan är fortfarande flaskhalsen, men gardet och hjälmarna hinner fram |
| Snickarboden (utom verktyg) | 30 s | 20 s | Rekryterna väntade på räfsor |
| Skinn per gris, slangbellor per läder | 1, 1 | 2, 2 | Läder till både sadlar och slangbellor |
| Grisstian, garveriet | 45, 40 s | 30, 25 s | Längsta kedjan i spelet |
| Hönor | en för 3 säd, 30 s | två för 2 säd, 20 s | En trupp är tio hönor |
| Vedkatapult, traktor | 90 s; 6 järn, 120 s | 60 s; 4 järn, 90 s | De kom aldrig med i en match |
| Logens lager | 20 av varje | 12 | Tjugo ved och kart låste varor som gården behövde |

**Enheterna** (anfall/försvar/humör; de andra är oförändrade):

| Enhet | Före | Nu | Varför |
| --- | --- | --- | --- |
| Högaffelgardet | 6/4/90 | 7/4/90 | Ska stoppa kavalleriet |
| Slangbellepojkarna | 3 | 13, och 3 utan skott | Ett skott av nio träffade det man siktade på |
| Höns-chocktruppen | 2/1/30 | 14/1/50, och 2 utan ägg | Tjugo hönor föll för sexton räfsor, som nästan alla stod kvar |
| Gåsskvadronen | skräms 5, läggs ihop | skräms 3, läggs inte ihop | Billigast och starkast på samma gång |
| Vedkatapulten | 20 mot en, fart 0,4 | 20 mot alla inom en ruta, inget närmare än 3 rutor, fart 0,5 | Två rekryter och två järn ska märkas. Den som når fram till den är säker |
| Traktorn | 15/8/150 | 12/6/150 | Slog allt i närheten |

Räfsbrigaden är oförändrad. Den är fortfarande den vanligaste enheten, men en grupp gardister, kavallerister eller höns för samma arbete slår den. `BattleRulesTests` håller fast vem som slår vem.

**Bärarna:** soldater som står hemma äter vid 60 procent i stället för 30, så att de är mätta när ordern kommer. Hus kan ha hög prioritet (`high_priority`), som designdokumentet säger om logen och kafferepet. Två färdiga varor får ligga kvar vid huset i stället för att bäras till boden och tillbaka.

**Brödgården** har fått en tjärn och en fiskebod. Kontrollfrågan svarar ja, och ingen ger upp av hunger på 90 minuter (förut 24 före minut 40).

**Kampanjen** följde med: uppdrag 3 räknar sex rutor sten i stället för tolv, eftersom en ruta ger dubbelt så mycket, och gässen i uppdrag 5 är 4, 4 och 3 + 2 i stället för 2, 2 och 2 + 1.

**Det som inte är jämnt:** på de vridna kartorna har en startplats en fördel, eftersom dörrarna alltid vetter åt söder. Av 200 matcher på varje karta vann plats 1 70 procent på Slätten, 79 på Myrbäcken och 41 på Skogstjärnen. Torpet vann 58, 57 och 65 procent på dem; lägren är inställda på `grannarna`. Den kartan är speglad i sidled i stället för vriden, och där vinner platserna 49 och 51 procent, så en spegling av de andra bör ta bort skillnaden mellan platserna.

## 2026-12-22: Kampanjen (K3)

- **Uppdragen är data** (`data/campaign/`, formatet i `sim/Campaign/README.md`). Målen och händelserna räknas i simuleringen. Uppdragets kontrollsumma är för sig och läggs till speldatans bara när uppdraget spelas, så att en rättning i ett uppdrag inte gör andra sparfiler ogiltiga. Vanliga matcher är oförändrade.
- **Ändrat mot designdokumentets tabell:**
  - 1 Midsommar går inte att förlora. Åkrarna, kvarnen, brunnen och en bod står från början, så att det är fem hus att bygga.
  - 2 Prästen kommer: de tjugo pannkakorna räknas när de gräddas, inte i förrådet. Kaffet ska finnas i förrådet.
  - 3 Stenbacken: en bod till, eftersom den första blir full. Prioriteter finns inte i spelet och är inte med. Trettio minuter.
  - 4 Skrothögen: lanthandeln har slut på verktyg, annars går de att köpa. Trettio minuter.
  - 6 Kalla nätter: kylan är struken. Målet är fem man högaffelgarde ur logen, med mössor av egen ull. Gardet kommer alltså här och inte i 7.
  - 7 Hallonsnåret: tomtgränsen flyttas inte. Snåret hålls genom att ha folk där när grannen inte har det, i åtta minuter sammanlagt.
  - 9 Kaffebrist: grannens gård sköter sig själv men bygger inte. Femtio minuter.
  - 10 Total mobilisering: Storgården är datorspelaren på normal med en färdig gård, och får förstärkning tre gånger.
- **I ett uppdrag bär bärarna undan målens varor först**, och husen turas om. I vanliga matcher töms de äldsta husen alltid först; det bör prövas där också.
- **Ett uppdrag har alltid samma frö**, så att det som är bevisat vinnbart är det som spelas.
- **Sixten är läraren.** Hans råd går igenom uppdraget steg för steg och upprepas tills det är gjort. De tystnar med pratet. Varningen om hunger kommer inte medan någon slåss.
- **Kartbordet** har en nål per klarat uppdrag och ett snöre mellan dem. Klarade uppdrag sparas i `user://kampanj.json`.
- **Texterna** är högst nittio ord. Efter ett förlorat uppdrag kommer bara beskedet, inte texten.

## 2026-12-22: Skirmishkartorna (K1)

- **Fyra nya kartor:** Slätten (96×64, öppen, ont om skog), Skogstjärnen (80×80, två gläntor med en tjärn emellan och en smal väg på var sida), Myrbäcken (96×72, en bäck med myr och tre vägar över) och Hallonbacken (128×128, fyra gårdar och ett hallonsnår i mitten). De för två är mindre än designdokumentets 96×96: då är det ungefär lika långt till grannen som på Grannarna (kortare på Skogstjärnen), och de flesta matcher mellan två datorer tar 45 till 75 minuter.
- **Formerna:** en kartfil får ha ellipser och slingrande band med ojämn kant. De räknas om till rektanglar när filen läses, så att reprisfiler och nätspel är oförändrade och gamla kartor är exakt som förut.
- **Rättvisan** (ändrad i K1b: kartorna är speglade): kartan vrids runt mitten i stället för att speglas. Då har alla exakt lika mycket, men det syns inte som ett mönster. Husens dörrar är alltid åt söder, så vägen till vattnet eller skogen kan ändå skilja några rutor. Datorn har fått spela 40 minuter åtta gånger på varje karta, och kartorna har justerats tills gårdarna växer ungefär lika fort. Gårdarna ligger i väster och öster: låg de i norr och söder vann den södra nästan alltid, eftersom husen byggs söder om stugan och den norra då bygger mot fienden.
- **Fler än två:** alla är varandras grannar, inga lag. I Nytt spel väljer man en till tre grannar på en karta för fyra. Den som är ute får en egen slutscen och kan titta på medan de andra gör upp.
- **Färgerna:** med två gårdar är minikartan som förut, egna hus i rött och grannens i bläck. Med fler har varje gård flaggornas färg, på minikartan, i lobbyn och i dagboken.
- **Ett taget hus är taget:** datorn och de grupper som är på väg till ett hus ger upp det när någon annan har tagit det. Den som är ute ger inga fler order.
- **Landsvägen** ritas lika bred på snedden som rakt fram.

## 2026-12-22: Menyn, slutscenen och armén (U2)

- **Spelet börjar i en meny.** Panelen står till vänster som i spelet och sidorna öppnas bredvid. Bilden bakom är byggd av spelets mark, hus och figurer utan simulering: hallonsnåret mellan gårdarna.
- **Nytt spel** visar kartorna med två startplatser. En karta heter det som står i `name` i filen, annars id:t. Fröet är slumpat men går att skriva in.
- **Sparfiler:** Spara i menyn gör en ny fil varje gång. F5 skriver över snabbsparet. En match som man lämnar sparas av sig själv, så ingen fråga behövs. En fil från en äldre version syns i listan men går inte att öppna. Det man tar bort hamnar i papperskorgen. En laddad match börjar i paus.
- **Styrningen är förebildens:** vänster väljer, höger ger order. Förut gav vänster order när en grupp var vald. Flera grupper ställer sig bredvid varandra.
- **Paus:** det man klickar syns genast fast det körs först när spelet går igen (`game/Ui/Waiting.cs`): hus, stigar, fällor, order, recept, spärrar, kön i Lillstugan och beställningar i logen. Det som inte går att räkna ut utan kärnan, som hur grupperna ser ut efter en delning, syns på knappen.
- **Slutscenen:** gubbarna sitter på gärdsgården med termosen och dricker. Kopparna är vinnarens soldater, utan djuren och gubben. Samma bild för vinst och förlust, men olika text.
- **Dagboken** är Sixtens för Torpet och Majors för Storgården. Flest pannkakor vinner moraliskt.
- **Loggen** ligger bakom tidningen i raden överst. Den sparas inte, så den är tom efter en laddning.
- **Gränssnittets storlek** är 85, 100 eller 115 %. På 115 % i ett litet fönster rullar en del sidor.
- **Flera spelare:** den som blir värd ser sin adress på nätet att läsa upp. I en match mot andra finns varken fart, spara eller ladda. Beskedet "Väntar på Kalle, 22 s" står mitt på kartan.

## 2026-12-22: Striden i vyn (V2)

- **Uppställningen** räknas ut av `game/View/BattleOrder.cs` och bara ur tillståndet. En grupp ritas i sina rader och kolumner (`Group.SlotTile`), men tätare än en ruta per man, med ledaren och flaggan ett halvt steg framför. Soldater som slår på varandra ställs i två led: fronten går mitt emellan de två sidornas rutor, och ingen ritas längre bort än 1,6 rutor från sin egen.
- **Skotten** ritas när simuleringen redan har räknat dem. Vem som träffades står inte i tillståndet; vyn gissar på den intill målet som tappade humör i samma tick, annars slår skottet ner bredvid. Murens skada visas först när vedträet har landat.
- **Lägren** skiljs åt på både färg och form: Torpet har en trekantig vimpel, Storgården en tvåtungad fana. Stridsgässen har en halsduk i spelarens färg. När kartan ses på långt håll växer flaggorna, och varje soldat får en färgdutt under fötterna.
- **Humöret:** under 35 procent slokar huvudet och ett litet moln hänger över soldaten. Den som ger upp släpper sitt verktyg i gräset och går hem; djuren springer och maskinen blir stående en stund.
- **Ett hus som tas:** fienden hissar sin flagga vid dörren i takt med simuleringens räkning. I toppen är huset taget. När ägaren tar tillbaka det går den ner.
- **Gärdsgård och staket** går sönder i tre steg före ruinen. **Katapulten** har armen uppe efter skottet och dras ner och laddas medan nästa slag räknas ner.
- **Effekterna** ligger i `art/effekter/` och i en egen atlas. Inget blod och inga mätare. Provscenen `Scenes/Stridsprov.tscn` ställer upp alla slags strider.

## 2026-12-22: Läget efter andra omgången

- Sammanslaget: O2 (synligt arbete), G3 (alla 36 hus), U1 (gränssnittet), V1 (byggnadsvyn) och L1 (ljud och musik).
- Ljudet är syntetiserat av kod i `art/ljud/` och har bara kontrollerats med mätningar och spektrogram. Ingen har lyssnat på det. Aron behöver lyssna; det som låter fel sänks i `art/ljud/catalog.py` eller stängs av i `game/Audio/GameAudio.cs`.
- Kärnan saknar kommandon som gränssnittet har knappar för: riv, prioritet per hus, spärr i förråd, mata en grupp, ta bort en viss i Lillstugans kö. De läggs till när O3 är sammanslaget.

## 2026-12-22: Ljud och musik (L1)

- Allt ljud görs av kod i `art/ljud/` (numpy och scipy), inget är inspelat eller hämtat. Designdokumentets förslag om Freesound används inte. Filerna är WAV, eftersom numpy och scipy inte kan skriva OGG; Godot packar dem till QOA vid importen.
- Varje ljud har ett mål för hur starkt det ska höras i `art/ljud/catalog.py`. Det som hörs ofta är svagare än det som hörs sällan. Salthagelbössan är starkast.
- Gånglåten är egen, i D-dur med höjd kvart på väg upp. De tre lägena är samma melodi.
- Musiken går inte hela tiden. Gånglåten och marschen spelas ett varv och sedan är det tyst i 100 till 190 sekunder, så att gården hörs. I strid går stridslåten så länge striden varar och 15 sekunder till.
- Strid är minst tre slag på åtta sekunder där spelarens folk slår eller blir slagna. Gubben räknas inte som armé, eftersom han finns från start.
- Högst fyra ljud från arbete och djur åt gången, och varje slag av ljud har sin egen takt: tio yxor låter som en eller två. Ju fler slags ljud i bilden, desto glesare kommer vart och ett.
- Ljud utanför bilden tystnar inom en halv skärm. Spelarens egna färdiga byggen och de som ger upp hörs svagt ändå.
- Kaffepannan hörs vid rasten bara om spelaren har soldater som dricker kaffe.
- Rådgivarens varning klämtar högst var 20:e sekund.

## 2026-12-22: Multiplayerns kärna (M1, M3, delar av M2 och M4)

- Låstegslogiken ligger i ett eget projekt, `net/`, utan Godot. `game/Net` har bara ENet och matchen som spelscenen kör.
- Ett kommando som ges medan steg N pågår skickas när steg N är kört och körs i steg N+2. Listan har alltså 300 ms på sig, och spelaren väntar 300–500 ms på sin order.
- Datorns övertagande är ett kommando, `ComputerTakeover`, i den försvunna spelarens namn. Husen som redan står räknas av mot byggordningen, så att datorn inte bygger gården en gång till. Datorn spelar på normal svårighet.
- De 30 sekunderna räknas från det att matchen stannar och gäller också den som är ansluten men inte svarar. Den som lämnar med flit tas över genast. Efter övertagandet går det inte att komma tillbaka.
- Den som har startat om spelet känns igen på namnet. Därför får två i samma lobby inte heta lika.
- Försvinner värden är matchen slut. Ingen annan tar över som värd.
- Ett spel som gått isär går inte att fortsätta. Alla sparar sin repris, med en kontrollsumma var 10:e tick.

## 2026-12-22: Byggnadsvyn (V1)

- **Skalan:** alla figurer ritas i 0,42 av klippdockans storlek. En dräng blir så hög som en dörr och en pyssling ungefär hälften, toppluvan oräknad.
- **Byggen:** tomten är utstakad tills någon bygger. Halva byggtiden reser sig stommen, andra halvan kläs den nerifrån. Material som inte är inbyggt än ligger framför.
- **Varorna vid husen:** inlagret till vänster om dörren och utlagret till höger, en hög per vara och en ikon per sak, högst fem. Bodens och stugans förråd visas inte. Levande varor (höns, gäss, grisar) går omkring i stället för att ligga i hög.
- **Arbetet:** den som är inne i sitt hus syns vid dörren, i arbete när ett recept pågår och stilla när något fattas eller utlagret är fullt. Skorstenen ryker medan receptet pågår, och alltid hemma i stugan och mangårdsbyggnaden.
- **Djuren:** hela flocken är ute när djurhuset arbetar, två djur när det väntar och ett när ingen sköter det, plus de djur som är färdiga att hämta.
- **Taget hus:** färgen går ur bilden och den nya ägarens vimpel står vid dörren. **Valt hus:** ett kritstreck runt fotavtrycket.
- **Stigarna:** vyn väljer ett glest nät, från varje dörr den kortaste vägen längs stigrutorna, och ritar det som en smal stig. De andra stigrutorna är slitet gräs. Reglerna är oförändrade: alla stigrutor är lika snabba att gå på.

## 2026-12-22: Steg G3b, husen för odling och djur

- Varje hus har en stor sak som skiljer det från de andra: fågelskrämman och skylarna (åkern), hässjan (ängen), vingarna (kvarnen), bakugnen med skorsten (bagarstugan), jättetunnan (bryggstugan), baljan och risgården (gåshagen), lerpölen (grisstian), silon (ladugården), vindskyddet och gärdsgården (fårhagen), ekan som är tak (fiskeboden) och bärkorgarna (bärplockarstugan).
- Kvarnen är en stubbkvarn. Vingarna är ritade i husbilden och står stilla.
- Hagarnas öppna grind sitter i dörrutans kolumn. Djuren ritas av spelet; hagarna är tomma.
- Fiskeboden har ingen brygga, eftersom sjön kan ligga åt vilket håll som helst.
- Delarna som bara de här husen använder ligger i `art/husdelar_g3b.py`.

## 2026-12-22: Husen för mat, hantverk och lägrens egna hus (G3c)

Vad man känner igen varje hus på:

- **Köket:** öppen lucka med järnspis, en hög pannkakor på disken och syltkok i kopparkittel på gården.
- **Slakteriet:** högt rökhus med rökhuv bredvid boden, och korv på tork.
- **Skrotboden:** plåtskjul fullt av rost. Torpet har en cykel på taket, Storgården sorterar rören.
- **Smedjan:** bred stenskorsten, glöd i ässjan och ett stort städ. Grästak på Torpet, plåt på Storgården.
- **Stickstugan:** en mösstork, en kvistad gran med en mössa på varje kvist.
- **Garveriet:** högt och smalt med hudar i det öppna torkloftet och på spännramar.
- **Uppfinnarverkstan:** tak av gamla fönster, där katapultens arm sticker upp ur en öppen ruta.
- **Rosteriet:** en kaffepanna till skorstenshatt och en kulrost över elden.
- **Maskinhallen:** välvt plåttak, det enda på gårdarna, med traktorn i porten.
- **Mjölkpallen:** bara pallen och kannorna, inget tak, så att den inte blir en vedbod till.

Glöd i ässjan och under grytorna är målad som liggande kol. Lågor och rök är inte ritade, så spelet kan lägga dem ovanpå.
## 2026-12-22: G3a, husen i gruppen hem, trä och sten

- Varje hus har en stor sak som skiljer det från de andra: boden står på stenar och har loft med hissbom, Lillstugan har vällingklocka på nocken, lanthandeln markis och skyltfönster, sågboden en sågklinga, skogshuggarkojan är nästan bara tak, stenröjarboden har en stenbock med ett block i kedja, brunnen en vipp, vedtraven är ett runt torn.
- Kafferepet är inget hus: ett dukat långbord under ett träd, äppelträd på Torpet och lind på Storgården. Trädet finns redan i stommen.
- Bensinpumpen står bara vid Storgårdens lanthandel, eftersom bara de köper bensin. Torpets har en cykel.
- Vedkastaren och hunden ritas av spelet. Mått från bildens underkant, i pixlar vid 128 px per ruta: vedkastaren står i (64, 110) på vedtraven, hundens plats är runt (80, 32) vid hundkojan.
- Småsaker som bara de här husen använder ligger i `art/husdelar_g3a.py`. Kitet är oförändrat.

## 2026-12-22: Omtaget

Aron gick igenom läget den 22 december och gav mandat att frångå tidigare beslut där det behövs. Målet är tre saker: spelmekaniken ska vara så lik Knights and Merchants att den som har spelat det känner igen sig direkt (utan att vara en kopia), gränssnittet ska vara bra och enkelt, och gården ska kännas som en svensk bilderboksgård där man bygger ut med uthus och småhus. Där det här avsnittet säger emot designdokumentet, Produktionskedjor eller äldre beslut gäller det här.

**Det som var fel.** Samlarna stod inne i husen och varan dök upp. Trädet (54 varor, 45 byggnader) var större än förebildens och datorn använde 19 av varorna. Gränssnittet var en rullista med 45 textknappar utan minikarta och ikoner. Bara hönshuset var ritat. Ingen hade spelat spelet på riktigt.

**Trädet krymps till 36 byggnader och runt 40 varor.**

- Strukna byggnader: kolmilan, mejeristugan, syltkoket, rökeriet, plåtslageriet, spinnstugan, sadelmakeriet, bikuporna, hundgården.
- Strukna varor: träkol, honung, socker, kött, hårdkokta ägg, smör, bricka, hjul, garn, lovikkavantar, sadel, salt, saltpatroner. Vete och råg blir en vara, säd (`sad`), och mjöl och rågmjöl blir mjöl (`mjol`).
- Nya varor: vedkatapult och traktor, som görs i uppfinnarverkstan och maskinhallen och blir enheter i logen.
- Bygdegården heter Lillstugan (`lillstugan`): en liten stuga på gården, inte en samlingslokal i bygden.
- Recept som ändras:
  - Smedjan: skrot + ved → järn. Järn + brädor → högaffel. Järn → kastrullock. Järn → syfingerborgar ×10.
  - Slakteriet: gris + ved → korv ×2 + skinn.
  - Köket: mjöl + ägg + mjölk + ved → pannkakor ×2. Hallon ×2 + ved → sylt ×2.
  - Stickstugan: ull → stickad mössa.
  - Garveriet: skinn + ved → läder.
  - Snickarboden: verktyg, räfsa, trälans, slangbella.
  - Åkern: säd eller potatis. Kvarnen: säd → mjöl. Bagarstugan: mjöl + vatten + ved → knäckebröd ×3. Bryggstugan och rosteriet tar säd. Hönshuset och gåshagen tar säd.
  - Uppfinnarverkstan (Torpet): brädor ×3 + järn ×2 → vedkatapult. Maskinhallen (Storgården): järn ×6 + brädor ×2 → traktor.
- Lanthandeln: kaffe för 3 ägg, 2 ved, 1 korv eller 2 mjölk. Bensin (Storgården) för 4 ägg eller 2 korv. Verktyg för 3 ved.
- Enheternas utrustning:
  - Räfsbrigaden: rekryt + räfsa.
  - Högaffelgardet: rekryt + högaffel + kastrullock + mössa.
  - Slangbellepojkarna: rekryt + slangbella, skjuter kart.
  - Gåsskvadronen: gås ×5.
  - Kaffedrängen: rekryt, ingen bricka.
  - Höns-chocktruppen (Torpet): höna ×10 + syfingerborgar ×10, kastar ägg (ett ägg räcker till tio kast).
  - Vedkatapulten (Torpet): vedkatapult + 2 rekryter, skjuter ved.
  - Fläskkavalleriet (Storgården): rekryt + sugga + trälans + läder + mössa.
  - Traktorn (Storgården): traktor + rekryt, går på bensin.
  - Gubben laddar om hemma i stugan utan patroner.
  - Hundkojan: Torpet får bygga en, Storgården tre. Hunden äter korv.
- Kylan stryks.

**Steg O1, det som avgjordes när trädet krymptes (22 december):**

- Det blev 41 varor. Byggnaderna är 36 med stugan och mangårdsbyggnaden på en rad, plus gärdsgård och staket.
- Åkern odlar säd om spelaren inte väljer potatis. Förut turades den om mellan alla grödor.
- Tiderna som beslutet inte sa något om: järn och högaffel 35 sekunder, kastrullock och syfingerborgar 30, korv 30, sylt 30, mössa 30, vedkatapulten 90 och traktorn 120.
- Ett inlager rymmer alltid en hel omgång av ett recept: maskinhallen tar sex järn, fast gränsen annars är fem.
- Utrustningen i logen är bara det som står i beslutet. Ammunitionen (kart, ägg, ved) ligger för sig i logen och fylls på när soldaten ställer upp eller har skjutit slut. Utan ammunition väntar hen vid logen. Traktorn får en dunk bensin med sig från början.
- Logen begär bara varor som ägarens läger har användning för. Veden är spärrad tills Torpet har fått en vedkatapult; då hävs spärren av sig själv.
- Gubben laddar om vid stugans dörr på 30 sekunder och får sex skott. Han kan inte ladda om medan stugan är tagen.
- Gränsen för hundkojor står i `buildings.json` (`max_per_player`), och byggplatser räknas.
- Räfsbrigaden behöver ingen mössa, så datorn bygger inte längre äng, fårhage och stickstuga. Den gör räfsbrigaden, gåsskvadronen och kaffedrängar; resten av trädet är steg O3.
- 200 matcher dator mot dator på normal, högst 120 minuter: Torpet 52 %, Storgården 47 %, inga oavgjorda. En match tar i snitt 67 minuter (48–96), och 90 % slutar inom 45–75.

**Synligt arbete.** Skogshuggaren, stenröjaren, slåtterkarlen, fiskaren, bärplockaren och skrotsamlaren går ut till sin ruta, arbetar där och bär hem varan. Bonden sår åkerns rutor, grödan växer i steg och skördas. Träd växer i steg från planta till gran. Vyn ritar varorna som ligger vid husen, byggena i faser och arbetet.

**En gård, inte en by.** På Torpet gör småfolket (pysslingarna) allt arbete, med yrkeshatt och verktyg. Storgården har drängar och pigor. Husen ritas som uthus i gårdsskala med bråte omkring.

**Egna figurer.** Stämning, material och myller hämtas från svenska bilderböcker om livet på landet, men Algot, Sixten, Holger, Major och pysslingarna har egen form. Inget lånas från någon annans figurer: ingen katt i randiga byxor, ingen gubbe som går att förväxla med en känd bilderboksgubbe.

**Gränssnittet** får förebildens layout: minikarta överst till vänster, under den ett ikonrutnät per kategori, varuikoner i alla lager, kostnad och beskrivning när man håller musen över. Inga namnskyltar på husen. Ingenting som bara är pynt.

**Ordningen** står i implementationsplanen under Omtaget: mekanik och balans, gränssnitt, grafik, datorspelare med kartor och kampanj, multiplayer, ljud och export. Kontrollfrågan för fas 3 besvaras i steg O3.

**Arbetssättet.** Claude kör självständigt: en session styr och startar andra sessioner för avgränsade steg, högst en som skriver per mapp åt gången. Varje steg är en gren och en pull request. Den styrande sessionen slår ihop till `main` när testerna är gröna, datormatcherna ser rimliga ut och skärmbilderna är granskade. Aron godkände detta den 22 december.

## 2026-12-22: Synligt arbete (O2)

- Skogshuggaren, stenröjaren, slåtterkarlen, fiskaren, bärplockaren, skrotsamlaren och bonden går ut till en ruta, arbetar där och bär hem varan (`sim/People/GameState.Outdoor.cs`). Huset står med receptet som pågående tills arbetaren är hemma, och äter gör hen mellan två turer.
- Receptets sekunder är hela turen. Arbetet på rutan kortas med gångtiden fram och tillbaka, men är aldrig kortare än 3 sekunder, så en samlare nära sin terräng gör lika mycket som förr och en som har långt att gå gör mindre.
- En skogsruta har fyra granar, var och en planta, ungträd, fullvuxen eller stubbe. Bara fullvuxna fälls. En gran växer ett steg per 150 sekunder, och varje ruta har sin egen tur inom perioden. Skogen på en karta börjar med blandade åldrar, mest fullvuxna.
- Bonden sår en ruta i taget och skördar de mogna först. Grödan växer ett steg per 30 sekunder (sådd, växande, mogen), och en skördad ruta är stubb tills den sås igen. Bonden gör två turer per skörd, så varje tur är halva receptets tid.
- Fiskaren står på närmaste strandkant inom 3 rutor. Två samlare går aldrig till samma ruta.
- Reglerna står under `outdoor` i `data/buildings.json`.
- 200 matcher dator mot dator efter ändringen: Torpet 52 %, Storgården 48 %, snitt 67 minuter, 90 % inom 45–75. Samma som före.

## 2026-12-22: Första omgången i omtaget sammanslagen

- O1, G1, G2, G4 och G5 är sammanslagna i `main`. Trädet har 36 byggnader och 41 varor.
- Marken målas av en shader över hela kartan i stället för rutbilder, och stigarna är ett sammanhängande band, inte 16 stigrutor. Träd, åkrar, murar och smått står som egna bilder ovanpå.
- Byggnader ritas med kitet i `art/kit/`, en fil per hus i `art/buildings/`, i två lägerfärger och som stomme. `art/STIL.md` är stilguiden.
- Figurerna är klippdockor ur `art/people/` och `art/animals/`. Torpets folk är pysslingar, Storgårdens drängar och pigor.
- Varuikoner, symboler och gränssnittets material ligger i `game/art/goods/` och `game/art/ui/`, med måtten i `art/ui/MATERIAL.md`.
- Kvar att rätta, sett vid granskningen: människorna är för stora mot husen, stigarna flyter ihop till jordytor kring en tät gård, och räfsbrigaden dominerar eftersom den bara kostar en bräda.

## 2026-12-22: Gränssnittet (steg U1)

- **Panelen** är 288 enheter bred längs hela vänsterkanten: minikartan, fyra flikar och innehållet. Den är gjord så att varje sida får plats utan rullist i 1280×720. Armélistan kan rulla när grupperna är många.
- **Byggfliken** har fem rutor per rad och ett slags hus per rad, utan rubriker. Rosteriet och mjölkpallen står i hemmets rad, för de ger kaffe.
- **Husens ikoner** är husens egna bilder, förminskade. Ett nytt hus utan bild visas som en blek ritning tills `<id>_<läger>.png` finns.
- **Spärren i förrådsfliken** spärrar varan i alla hus som använder den, så att den blir kvar i förrådet. Byggplatser får den ändå. Kärnan kan inte spärra vad ett förråd tar emot.
- **Sängar:** rött tal när folket är minst lika många som sängarna. Förklaringen står i rutan: alla får bo kvar, men ingen ny kan utbildas.
- **Humöret** räknas i procent av vad var och en kan ha, så att gubben (120) inte drar snittet över 100.
- **Knapparna för prioritet och riv** har sin plats men är avstängda tills kommandona finns (`game/Ui/Missing.cs`).
- **Ett klick på ett valt recept** gör att huset turas om mellan alla, och ett klick på ett valt byte slutar handla.
- **Papperslagret** ligger under gränssnittet i stället för över det. Panelens material har eget papper, och texten blir lättare att läsa.
- **Escape** öppnar menyn när det inte finns något att avbryta. Spelet står still medan menyn är öppen.
- **Ny symbol:** `sang`, för sovplatserna.

## 2026-10-08: Snabbare ekonomi och större startförråd (fas 3)

- **Aron valde snabbare ekonomi (8 oktober)** efter att tusen matcher dator mot dator med specens tider tog runt två timmar och tre av fyra blev oavgjorda. Ändrat mot designdokumentet och Produktionskedjor:
  - Humöret sjunker en enhet var 9:e sekund i stället för var 6:e. Maten räcker alltså en och en halv gång så länge; det var den enskilt största bromsen, eftersom soldaterna svalt innan armén blev stor nog.
  - Kortare tider: åkern 25 s (40), kvarnen 12 s (20), bagarstugan 18 s (30), fiskeboden 20 s (35), brunnen 10 s (15), rosteriet 18 s (30), skogshuggarkojan 20 s (30), lanthandelns byten 12 s (20). Veden och timret är med eftersom kaffet köps för ved.
- **Startförrådet (Aron gick på rekommendationen 8 oktober):** 16 brädor och 9 sten i stället för 10 och 6, precis ett kafferep till, så att kafferepet kan byggas direkt efter sågboden. Stugan och mangårdsbyggnaden rymmer fortfarande 30, så startförrådet ligger nio över och inget tas emot förrän det har gått åt. (Ett förråd på 40 provades, men gav Storgården 79 % av vinsterna på tusen matcher.)
- Tusen matcher dator mot dator på normal efter ändringen: Torpet 42 %, Storgården 57 %, 3 oavgjorda. En match tar i snitt 77 minuter (56–108), och hälften slutar inom 45–75.
- Datorn bygger kafferepet direkt efter sågboden, och ullen, snickarboden och logen tidigare i byggordningen. Tiden mellan två byggen varierar en fjärdedel hit eller dit med spelets slump, så att två datorer inte spelar samma match varje gång; utan det blev tusen matcher i praktiken två.

## 2026-10-08: Datorspelaren och kartan grannarna (fas 3)

- Datorspelaren står i `data/ai/dator.json`: en byggordning för båda lägren, svårighetsgraderna, armén och vilka yrken som kommer först. Den tänker en gång i sekunden och gör bara sådant en spelare kan göra.
- Byggordningen placerar varje byggnad på närmaste lediga plats med en ruta fritt runt om (samlare nära sin terräng) och lägger stig till stugan. Högst en byggplats per tre bärare. Den väntar när två färdiga byggnader saknar arbetare, eller när maten står kvar i bagarstugorna medan borden är tomma. När sängarna nästan är slut byggs ett bod först.
- Bygdegården: handlaren först (kaffet sparas åt honom medan lanthandeln byggs), sedan matens yrken (fiskare, mjölnare, bagare, bonde, vattenbärare), hälften av bärarna, övriga arbetare, rekryter och resten av bärarna (högst 20). En kopp kaffe sparas till nästa arbetare, och fyra till rasten när armén är halvstor. Lanthandeln turas om mellan verktyg och kaffe för ved.
- Reflex 1 räknar maten på borden och den som ligger färdig i förråd och bagarstugor: under 10 utbildas inga rekryter.
- Kaffedrängen äter själv ur brickan. Logen gör drängar först när det finns fem soldater per dräng.
- Logen spärrar brädor och ved från början, så att den inte tömmer förråden på byggmaterial. Spelaren kan häva spärren när katapulten eller vedtraven ska utrustas.
- Anfallsgränsen är sänkt till 10 (lätt), 12 (normal) och 15 (svår) soldater, mot designdokumentets 20 och 40. Med ekonomins takt får datorn sällan ihop mer än 15 soldater åt gången, eftersom soldaterna äter fortare än gården hinner baka. Aron avgör vid fasens kontrollfråga.
- Kartan `grannarna` är 96 × 48 rutor, spegelvänd, med var sin tomt. Skog, sten, äng, vatten och landsväg ligger inom 15 rutor från gårdarna.

## 2026-10-08: Kafferasten och kaffedrängen (fas 3)

- Kafferasten kommer var tionde minut i verklig tid (minut 10, 20, 30 ...) och varar en minut. Alla soldater i fält sätter sig där de står. Djuren, gubben och kaffedrängen dricker inget kaffe.
- En soldat får sin kopp av en kaffedräng, eller hämtar den själv på ett eget kafferep inom 8 rutor om det finns kaffe på bordet (kaffet är spärrat där från början, så spelaren måste häva spärren). Den som inte har fått kaffe när rasten är slut tappar 20 humör, och gruppen står still en minut till.
- Kaffedrängen hämtar kaffe och den bästa maten (utom sylt, som bara äts med pannkakor) i närmaste förråd, högst 4 av varje. Under rasten går han till närmaste soldat som väntar på kaffe, annars bjuder han hungriga soldater inom 20 rutor på mat. Han fyller inte på skott; den som har skjutit slut går själv till logen.
- Rasten och straffet står i `units.json` (`coffee_break_minutes`, `coffee_break_seconds`, `no_coffee_mood`, `tray`).

## 2026-10-08: Försvar, belägring och seger (fas 3)

- Gärdsgård (1 sten, 20 sekunder, hållfasthet 60) och staket (1 bräda, 10 sekunder, hållfasthet 30) byggs ruta för ruta som små byggplatser. De står i `buildings.json` med `wall`, men räknas inte till de 45 byggnaderna. Utflyttning av tomtgränsen väntar till kampanjen.
- Bara vedkatapulten, traktorn och fläskkavalleriet slår på gärdsgårdar och vedtravar. En grupp som inte kommer fram går mot närmaste fiendegärdsgård om den kan slå sönder den, annars står den kvar. En sönderslagen gärdsgård eller vedtrave blir en ruin som man kan gå över; man bygger en ny.
- Hantlangare lagar skadade gärdsgårdar och vedtravar, 10 per 10 sekunder, efter byggen men före stigar.
- Vedtraven kastar ett vedträ var 2:a sekund på närmaste fiende inom 5 rutor, så länge vedkastaren är där och det finns ved.
- Hundkojan har sin hund från början. Hunden biter allt inom 2 rutor och skäller på höns och pysslingar. Alla kan slå på hunden; den som ger upp går hem och kommer tillbaka efter tre minuter. Den äter en korv när den har tappat minst 45. Torpet får en hundkoja (den lånade hunden), Storgården en till för varje hundgård.
- Råttfällor: spelaren lägger ut, en hantlangare gillrar. Högst 10 per spelare.
- En byggnad tas när en fiendesoldat står vid dörren i 20 sekunder och ingen egen soldat, vedtrave eller hund finns inom 4 rutor. Allt i lagren är borta. Byggnaden blir ägarens igen när en egen soldat har stått inom 4 rutor i 20 sekunder utan att någon fiende syns där.
- Segern: en spelare har förlorat när alla förråd (bodarna och stugan) är tagna och inga soldater finns kvar som inte är på väg hem. Gubben räknas som soldat.

## 2026-10-08: Logen, grupperna och striden (fas 3)

- Enheterna står i `data/units.json` med siffrorna från designdokumentet. Fart i tiondels rutor per sekund på gräs.
- Rekryten är ett yrke i bygdegården (kaffe, inget verktyg). Rekryten går till logen och väntar där. Spelaren beställer en enhet i logen, som förbrukar rekryter och utrustning ur logens lager. Logen rymmer 20 av varje vara.
- Utrustningen i logen gäller per figur. En höns-chocktrupp är tio hönor, var och en med en höna, en syfingerborg, en mössa och ett hårdkokt ägg. En gåsskvadron är fem gäss.
- Ett hårdkokt ägg räcker till tio kast, en kart och ett vedträ till ett skott. Varje figur bär högst 10 skott (gubben 6). Den som har skjutit slut går själv till logen och fyller på; gubben går hem till stugan och hämtar saltpatroner.
- Vedkatapulten och traktorn görs i logen av sina delar (brädor, hjul, järn), inte i uppfinnarverkstan och maskinhallen, så att all utrustning går till samma ställe. Katapultens två rekryter blir en enhet.
- Traktorn får en dunk bensin med sig och tankar i en egen loge inom tre rutor, högst tre dunkar. Utan bensin står den still.
- Gubben finns från start som en grupp för sig. Han bor i stugan, räknas inte i befolkningen och äter hemma: hans humör sjunker bara av fienden. Djuren behöver inga sovplatser.
- En soldat letar fiender inom 6 rutor. En grupp som står still anfaller fiender inom synhåll; en grupp som marscherar bryr sig bara om dem som står intill. Soldater slår helst soldater, annars folk.
- Soldater ställer sig inte på stigar och dörrar, så att bärarna kommer fram.
- Hungriga soldater går själva till kafferepet när gruppen står still och ingen fiende syns.
- En soldat som ger upp blir en rekryt utan utrustning och vilar hemma. Djur som ger upp går hem och syns inte mer. Medaljen kommer efter tre sammanstötningar.
- Spejarna Sixten och Major i fält (stjäla, bita) väntar till fas 5; de är inte med i fasens lista.

## 2026-10-08: Fas 2 är klar

- Kontrollfrågan för fas 2 ("är det roligt att bygga gården i 30 minuter utan strid?") är besvarad ja. Aron hann inte spela så mycket men tycker att det fungerar och att vi kan gå vidare. Fas 3 börjar, i en egen tråd i projektet.
- Startförrådet (10 brädor, 6 sten) är oförändrat, så alla ger fortfarande upp av hunger en gång runt minut 10. Om startförrådet ska ändras är en öppen fråga till Aron.

## 2026-10-08: Gården i Godot (fas 2)

- Spelet startar på kartan `hemmanet` som Torpet. Byggnader utom hönshuset är platshållare: ett hus i byggnadens färggrupp med namnskylt, falurött tak för Torpet och grått för Storgården. Personerna är pysslingen, tonad efter roll, med en lapp för varan de bär.
- Gränssnittet är tills vidare papper och bläck: en rad överst med klocka, hastighet och folk, och en panel till vänster med flikarna Bygg, Förråd och Folk. En vald byggnad visar recept, lager med spärrar, bygdegårdens utbildning eller lanthandelns byten. Den slitna trälådan med emaljskyltar kommer i fas 5.
- Sixten (Torpet) eller Major (Storgården) sitter i nedre högra hörnet. Han varnar när ett läge har hållit i sig i 20 sekunder: inget kafferep, tomt bord, folk nära att ge upp, lite kaffe på lördagen, en byggnad utan arbetare, inga eller för få bärare, fullt förråd, inga sängar. Den som ger upp sägs direkt. Var tredje minut upprepar han det viktigaste som gäller, annars pratar han, om pratet är på. Replikerna står i `data/radgivare.json`.
- Spara och ladda är reprisfilen: snabbsparet ligger i Godots användarmapp under `spara/snabbspar.hkr` och laddas genom att matchen spelas upp till samma tick. Ett laddat spel börjar pausat.

## 2026-10-08: Alla byggnader och hela matkedjan (fas 2)

- Alla 45 byggnader står i `buildings.json` och alla yrken i `professions.json`. Logen, vedtraven, hundkojan och hundgården, uppfinnarverkstans katapult och maskinhallens traktor gör inget förrän striden kommer i fas 3; rekryten och kaffedrängen kommer då också.
- Åkerns sex odlingsrutor ligger 3×2 till höger om huset. Man kan gå över dem men inte bygga eller lägga stig där. Brödgårdens byggordning flyttades så att åkrarna får plats; kontrollfrågan för fas 1 håller fortfarande.
- Det som tar slut, eftersom designdokumentet inte säger hur mycket: en ruta stenig mark ger 6 sten, en ruta skog 4 träd, en skrothög 12 skrot. Sedan blir rutan glänta. Skogshuggaren planterar en gran per två fällda, först i glesnad skog, annars på en glänta intill skogen.
- Byggnader med recept man sällan vill turas om mellan börjar med ett valt: hönshuset ägg, grisstian grisar, köket pannkakor, smedjan järn, snickarboden verktyg. Spelaren kan byta.
- Mjölkpallen byter 2 mjölk mot 1 kaffe en gång per speldag, när dagen börjar, inte på söndagar.
- Matens bonusar verkar nu: pannkakor ger 10 procent fart och svagdricka 10 procent arbetstakt i tre minuter. Syltens anfallsbonus räknas men används först i fas 3.
- Ny karta `hemmanet` (64×48) för att bygga en hel gård: skog, äng, hallonsnår, plommonträd, sjön, stenig mark, skrothögar, myr och landsväg. Ett test visar att all mat kommer fram till kafferepet där.
- En gård med 55 personer, en kvarn och fem åkrar föder inte sig själv: kvarnen och åkrarna är flaskhalsen. Det är balans, och prövas i speltestet.

## 2026-10-08: Fas 1 är klar

- Kontrollfrågan för fas 1 är besvarad ja: Aron godkände att gården i `sim.cli` bakar knäckebröd i jämn takt i 30 minuter utan att bärarna fastnar. Fas 2 börjar, i en egen tråd i projektet.

## 2026-10-08: sim.cli och kontrollfrågan för fas 1

- `dotnet run --project sim.cli` spelar upp en byggordning från `data/ai/` på dess karta i `data/maps/` och skriver produktion per minut. Kontrollfrågan räknas på de sista 30 minuterna: knäckebröd i sex fönster om 5 minuter, inget fönster under hälften av det bästa, och ingen som ger upp av hunger.
- Byggordningen `brodgarden` utbildar sitt folk i bygdegården och köper verktyg och kaffe för ved i lanthandeln, omväxlande. Efter en timme bakar gården 27–39 knäckebröd per 5 minuter, och ingen leverans tar mer än en minut.
- Den som ger upp tar varan med sig hem och lägger den i stugan, i stället för att den försvinner. Varor som ligger kvar på marken kommer med pysslingarna som tappar dem.
- En byggnad som ingen arbetare har tagit begär inga varor. Annars samlades veden i bagarstugorna innan det fanns en bagare, och lanthandeln fick ingen ved att köpa verktyg för.
- Ett steg i en byggordning väntar på sin minut, på att en byggnad är färdig eller på att något är tillverkat, och håller kvar stegen efter sig. Det är så datorspelarens byggordningar kommer att fungera i fas 3.
- Matchens början är hård: ingen mat kommer på bordet förrän kafferepet står, och det kan inte byggas före sågboden med startförrådets brädor. Alla ger upp en gång runt minut 10. Det följer av designdokumentets siffror och får prövas när spelet går att spela.

## 2026-10-08: Mat, humör, bygdegården och lanthandeln

- **Starten (Aron valde den 8 oktober).** Designdokumentets start går inte ihop: varje arbetare kostar en kopp kaffe och ett verktyg i bygdegården, startförrådet har 2 kaffe och inga verktyg, och verktyg kommer bara från snickarboden eller lanthandeln, som båda behöver en utbildad arbetare. Aron valde att matchen börjar med sex arbetare utöver bärarna och hantlangarna (skogshuggare, sågare, vedhuggare, stenröjare, bonde, vattenbärare) och 2 verktyg i startförrådet. Bygdegården byggs vid minut 5–12 som i tidslinjen. Allt står i `start_people` och `start_stock` i `buildings.json`.
- På kafferepet äter man det bästa som finns först, en portion av varje sort, tills humöret är fullt (som värdshuset i KaM). Sylt räknas bara ihop med pannkakor. Med bara knäckebröd går en person från 30 till 60 och äter igen efter tre minuter, så en person äter ett knäckebröd var tredje minut.
- Kaffet är spärrat på kafferepet från början, så att det inte äts upp innan bygdegården fått sitt. Spelaren kan häva spärren (`BlockGood`), som kommer att finnas för alla varor.
- Arbetare äter mellan två omgångar, aldrig mitt i en, och går tillbaka till samma arbetsplats. Bärare äter när de lämnat det de bär. Finns ingen mat arbetar man vidare tills humöret tar slut.
- Den som ger upp vilar tre minuter i stugan och kommer tillbaka med fullt humör och samma yrke.
- Bonusarna (pannkakor, sylt, svagdricka) står i `food.json` men verkar inte än. De kommer när köket och bryggstugan finns.
- Bygdegården begär bara det kön behöver: kaffe eller surrogat för dem som väntar och ett verktyg i taget. Kön rymmer sex. Ingen utbildning börjar om alla sovplatser är tagna; en byggnad ger en sovplats om inget annat står (stugan 4, mangårdsbyggnaden 6, boden 10).
- Lanthandeln gör ingenting förrän spelaren valt vad som ska köpas och med vad. Varje byte tar 20 sekunder. Den ska ligga intill landsvägen (diagonalt räknas).
- Spelets klocka: en vecka per timme, matchen börjar en måndag. Söndagen är sista sjundedelen av varje timme.
- Rosteriet är med i datan, eftersom bygdegården tar surrogat. Mjölkpallen kommer med korna.
- Brödgården i testet behöver tre åkrar och två bagarstugor för att föda sina 19 personer. Byggordningen spelar roll: startförrådets sten räcker till fyra hus, och stenröjarboden måste vara ett av dem.

## 2026-10-08: Personer och leveranser i fas 1

- 1,2 rutor per sekund är farten på upptrampad stig. På gräs går det hälften så fort, i skog en fjärdedel. Då hinner en bärare ungefär 3 leveranser per minut på en tät gård, som designdokumentet räknar med.
- Alla går lika fort tills vidare. Drängarnas 0,8 rutor per sekund och två varor i taget kommer med humöret och lägren.
- Två på samma stigruta, den tredje väntar. Efter en sekund tränger den sig förbi, så att möten ger köer men aldrig låser gården.
- Byggplatser får material i den ordning de placerades. Utan det sprids brädorna ut på alla byggen och inget blir klart.
- Färdiga byggnader delar på knappa varor: begäran tas i omgångar. Annars tar sågboden allt timmer och vedboden får inget.
- Ett förråd tar emot överskott av en vara bara upp till en fjärdedel av sin plats (boden 50, stugan 7). Annars fyller vatten och sten upp boden så att inget annat får plats. Det som en byggnad begär går alltid fram.
- Tester får skapa arbetare direkt tills bygdegården finns.

## 2026-10-08: Byggnaderna i fas 1

- Byggtid när materialet finns: 60, 90 och 120 sekunder för 1×1, 2×2 och 3×3 ("en liten byggnad tar ungefär en minut"). Kan sättas per byggnad med `build_seconds`.
- Hantlangarna bygger medan materialet kommer: halva materialet räcker till halva bygget, som i KaM.
- Dörren är rutan mitt under byggnaden. Ingen byggnad får stå på en annans dörr.
- Utlagret rymmer 5 av varje vara, men ett recept som ger fler (knäckebröd ×3, hårdkokta ägg ×10) får starta när utlagret är tomt nog för en omgång.
- Data för fas 1: alla 54 varor, och de byggnader som behövs för knäckebröd (stugan, mangårdsbyggnaden, boden, skogshuggarkojan, sågboden, vedboden, stenröjarboden, brunnen, åkern, kvarnen, bagarstugan). Stenröjarboden och brunnen är med fast planen bara räknar upp åtta, eftersom knäckebröd behöver vatten och byggena behöver mer sten än startförrådet har.
- Speldatan har en kontrollsumma som ingår i `Hash()`.

## 2026-10-08: Publikt repo och CI

- Repot är publikt sedan den 8 oktober, så Actions-minuterna kostar inget. Varje pull request kör Linux (tester och spelbygge) och Windows (determinismen jämförs mellan plattformarna). En ny push avbryter en körning som inte är klar, och ändringar som bara rör grafik eller dokument kör inga tester.

## 2026-10-08: Stilprovet

- Kontrollfrågan för fas 0 är besvarad ja: Aron tycker att stilprovet "ser fint ut". Stilen gäller, fas 1 börjar.

- Renderaren är `gl_compatibility`, så att spelet går på äldre datorer och utan grafikkort i CI.
- Grafiken renderas i 1× (128 px per ruta) och 2×. Spelet använder 2× nerskalad till hälften, med mipmaps, så att den är skarp både inzoomad och utzoomad.
- Klippdockor byggs som platta `Node2D`-delar med pivotpunkter från `*_rig.json`, inte med `Skeleton2D`. Animationerna nycklas i kod i 12 bilder per sekund.
- Pysslingarna i stilprovet går bara i vyn, inte genom simuleringen. Kopplingen sim–vy kommer i fas 1.
- Stigen i stilprovet är en enda dekal. De riktiga stigarna (16 rutvarianter) kommer i fas 2.

## 2026-10-08: Fas 0 startar

- Repot är `jerrhagen/hallonkriget`, privat. Grundstrukturen läggs direkt på `main`, resten kommer som pull requests.
- Godot-versionen låses till 4.4.1 .NET. Simuleringskärnan är .NET 8.
- Dokumenten i `docs/` är exporterade från designdokumentet den 8 oktober 2026. Originalet (med diagrammen) är Claude-dokumentet "Hallonkriget – designdokument och implementationsplan".
