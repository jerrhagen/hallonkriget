# Hörprovet som film

Tretton korta filmer ur spelet, med spelets eget ljud. Skylten i nedre hörnet säger vilken film det är och vad som hörs, så att det räcker att svara "film 2, sågen". Allt är höjt lika mycket (8 dB) för att höras i en telefon: styrkan mellan ljuden är den i spelet. Bara den sista har musik.

| Fil | Tid | Det som syns och hörs |
| --- | --- | --- |
| `01-klick-och-order.mp4` | 25 s | 0.00 klick på en bärare och en vedhuggare: ett par steg i träskor. 0.06 klick på Sixten, han jamar, och skickas iväg. 0.12 räfsgruppen får två order: skaften i marken. 0.19 klick på Major, han skäller, och skickas iväg |
| `02-bygget.mp4` | 21 s | 0.00 spaden. 0.05 stenarna läggs. 0.09 hammaren, slag för slag. 0.13 sågen, drag för drag, och hammaren bredvid |
| `03-tradet.mp4` | 13 s | 0.00 yxan, sedan knakar granen och faller: dunsen kommer när den slår i. 0.08 en björk till |
| `04-rivning-och-ras.mp4` | 15 s | 0.00 rivningen: väggen bryts, brädor och stenar landar. 0.10 raset när någon bryter sig igenom |
| `05-kafferasten.mp4` | 15 s | 0.00 kaffet hälls upp ute på fältet, sedan kopparna. 0.08 kopparna vid kafferepet |
| `06-regn-natt-gryning.mp4` | 21 s | 0.00 regnet. 0.06 natten, och ugglan efter två sekunder. 0.12 gryningen med fåglarna |
| `07-krakan-grodan-bilen.mp4` | 17 s | 0.00 kråkan kraxar och lyfter från åkern. 0.06 grodan hoppar i. 0.11 mejeribilen kör förbi |
| `08-larmet-och-porten.mp4` | 11 s | 0.00 vällingklockan när grannen är på väg in. 0.06 portarna när två hus tas |
| `09-hallonsnarets-klocka.mp4` | 13 s | 0.00 grannens klocka börjar gå: två mörka slag. 0.04 vår egen: ett ljust slag. 0.08 sista minuten tickar. Se på klockorna uppe till höger |
| `10-rafsor-och-suggor.mp4` | 16 s | 0.00 räfsor mot räfsor: träffar, och skaft mot skaft när någon parerar. 0.08 suggorna stångar |
| `11-de-nya-forbanden.mp4` | 28 s | 0.00 Rosa råmar. 0.02 Cykelkåren, klockan och räfsorna. 0.06 Rosa stångar. 0.10 Ångpiskan, maskinen och mattpiskan. 0.18 Höskrindan, hjulen, hästen och slangbellorna |
| `12-katapult-falla-sad.mp4` | 18 s | 0.00 vedkatapulten: armen slår, veden landar i muren. 0.06 råttfällorna slår igen. 0.10 säden prasslar när folk går i den |
| `13-allt-pa-en-gang.mp4` | 16 s | Åttio man slåss i regnet, med stridens musik |

I film 9 står det "Spelet står still" en stund. Det hör till provscenen, inte till spelet: klockan går.

Så här är de gjorda: Godot med `--write-movie` och `--fixed-fps 30`, spelets argument `--ljudlista` och `--pekare`, och sedan ffmpeg (H.264 och AAC, 1280×720, 30 bilder i sekunden).
